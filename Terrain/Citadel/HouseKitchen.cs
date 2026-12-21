using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's kitchen as the game's own opening film shows it (the user, 2026-12-20: "The intro movie to the retail game features the houses
// kitchen, let's see if we can mirror the details of the kitchen in the video in our new kitchen"). INTRO.SMK (VIDEO.HQR 16), frames
// 1,440-1,730: the camera drifts past the coffee pot on the table, along a counter into a corner -- the sink on the left-hand wall, a
// shuttered window on the right-hand one -- in a low golden sun. Its things, here:
//   - the counter tiled in a mosaic of many colours (teal, blue, mauve, ochre, terracotta, olive, cream) over its top, along its front's edge
//     and two rows up the wall; under it wooden cupboard doors of upright boards, a round wooden knob on each;
//   - the sink, white and square, set in the tiles, a swan-neck tap of dark bronze; a towel rail along the counter's front under it, a
//     striped tea towel over it; a copper bowl, a blue sponge, a bottle, two pepper mills, a jar;
//   - over it on the wall a rail of ladles and spoons, a round-topped cupboard of two glass doors in a grey-teal frame (the film's frying pan
//     on a hook left out: half behind the cupboard it was a black patch);
//   - in the corner two shelves of tins and jars and a bundle in a cloth, a stone bowl of oranges on a tiled step, a wooden crock;
//   - the window: two louvred white shutters opened back, the sun through it, on its tiled sill tomatoes in a row, a cactus in a pot and a
//     leafy plant; on the counter under it a chopping board of tomatoes, a terracotta pot with a red lid, a glass jar, pears;
//   - the round table: the white enamel coffee pot with its blue bands and its painted farm, a basket of bread in a cloth, a cup; over it a
//     teal enamel lamp on its cord.
// The film's wall is a sunny plaster: the room's wallpaper bricks recoloured (CitadelHouseRooms.PlasterBlock).
// The film's corner is the room's north-west, as the game's camera looks into it: its left-hand wall the room's west wall (SinkRun), its
// right-hand one the north wall (WindowRun). The house's range and dresser stay at the north wall's east end, the chairs at the table
// (CitadelProps.KitchenFittings). At night (the evening's Tired) the window shows the dark (WindowRunNight: RaceTrackStory.Evening).
// Each body is made already turned as it stands (placed facing 0): the engine never turns an actor's box with it.
internal static class HouseKitchen
{
    private const string What = "Twinsen's kitchen, after the opening film";
    // (each counter in three bodies, drawn one after another: its cupboards (and the sink's basin, under the top), its tiles, the things on
    // it -- the tap, the sink's rim, the bowls, the window over the north one. One body each was near the most points a body may have, and
    // the tiles' bevels and the doors' boards are more)
    public const int SinkRun = 1, WindowRun = 2, Table = 3, WindowRunNight = 4, SinkWall = 5, SinkTiles = 6, SinkTop = 7, WindowCounter = 8, WindowTiles = 9;
    // (the sink's top with its tap running: Action at the sink turns it on and off -- CitadelHouseRooms, the bathroom's Toggle; the user,
    // 2026-12-21, from a friend's play: "In the kitchen the sink doesn't work")
    public const int SinkTopRunning = 10;
    // (where Action turns the tap: the counter's front before the sink, the room's x and z)
    public const int SinkFrontX = SinkX + RunFront, SinkMidZ = SinkZ + (int)((SinkA0 + SinkA1) / 2);

    // where each stands in the room (the walls' faces: the west at x 2,560, the north at z 512): the sink's run along the west wall from the
    // north wall 2,048 south, 630 deep (its top's front edge); the window's run along the north wall from there to the range (x 5,632); the
    // table where the house's own stood, the chairs either side of it (CitadelProps.KitchenChairs)
    private const int WestFace = 2560, NorthFace = 512, RunBack = 310, RunFront = 320;
    public const int SinkX = WestFace + RunBack, SinkZ = NorthFace + 1024;
    public const int WindowX = (WestFace + RunBack + RunFront + 5632) / 2, WindowZ = NorthFace + RunBack;
    private const int WindowHalf = (5632 - (WestFace + RunBack + RunFront)) / 2;
    // (the sink's wall -- its cupboard, its rail, its pan, the corner's shelves -- a body of its own where the counter stands: the two were
    // more points than a body may have. Each of a run's bodies after the first has a box a sliver over the one before it, so the engine
    // draws them in that order -- cupboards, tiles, the things on them, the wall over them: SORT.CPP TreeInsert, boxes apart in y)
    public static readonly (int Generic, int X, int Z)[] Fittings =
    {
        (SinkRun, SinkX, SinkZ), (SinkTiles, SinkX, SinkZ), (SinkTop, SinkX, SinkZ), (SinkWall, SinkX, SinkZ),
        (WindowCounter, WindowX, WindowZ), (WindowTiles, WindowX, WindowZ), (WindowRun, WindowX, WindowZ), (Table, 5888, 3072),
    };
    private static short[] SinkBox(int layer) => layer == 0 ? new short[] { -RunBack, 0, -1024, RunFront, 1000, 1024 } : new short[] { -RunBack, (short)(999 + 2 * layer), -1024, RunFront, (short)(1000 + 2 * layer), 1024 };
    private static short[] NorthBox(int layer) => layer == 0 ? new short[] { -WindowHalf, 0, -RunBack, WindowHalf, 1000, RunFront } : new short[] { -WindowHalf, (short)(999 + 2 * layer), -RunBack, WindowHalf, (short)(1000 + 2 * layer), RunFront };

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (SinkRun, "the kitchen's sink counter: its cupboards", BuildSinkRun, SinkBox(0)),
        (SinkTiles, "the kitchen's sink counter: its tiles", BuildSinkTiles, SinkBox(1)),
        (SinkTop, "the kitchen's sink counter: the sink, the tap and the things on it", BuildSinkTop, SinkBox(2)),
        (SinkWall, "the kitchen's sink wall: its cupboard, rail, pan and shelves", BuildSinkWall, SinkBox(3)),
        (WindowCounter, "the kitchen's window counter: its cupboards", BuildWindowCounter, NorthBox(0)),
        (WindowTiles, "the kitchen's window counter: its tiles", BuildWindowTiles, NorthBox(1)),
        (WindowRun, "the kitchen's window and the things on its counter", h => BuildWindowRun(h, false), NorthBox(2)),
        (Table, "the kitchen's table and its lamp", BuildTable, new short[] { -470, 0, -470, 470, 720, 470 }),
        (WindowRunNight, "the kitchen's window and the things on its counter, at night", h => BuildWindowRun(h, true), NorthBox(2)),
        (SinkTopRunning, "the kitchen's sink counter: the sink, the tap running and the things on it", h => BuildSinkTop(h, true), SinkBox(2)),
    };
    public static int Entity(string gameDirectory) => CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;
    // (each body, to look at before a build: ScriptRoundTrip kitchenpreview)
    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => Own.Select(o => (o.Item1, o.Item2, o.Item3));
    public static string Install(string gameDirectory) => CitadelProps.InstallOwn(gameDirectory, What, Own).Log;

    // ---- the finishes (a colour near its ramp's start, the light running it up light x 9 steps or so: kept inside its ramp of 16)
    private const int WaterColour = 10 * 16 + 12;    // (the running water: a pale blue, drawn as it is)
    private static readonly Finish Wood = new(1 * 16 + 6, 0.9f), WoodDark = new(1 * 16 + 2, 0.6f), WoodLight = new(1 * 16 + 9, 0.7f),
        Plinth = new(1 * 16 + 0, 0.4f), Porcelain = new(3 * 16 + 8, 0.6f), PorcelainShade = new(3 * 16 + 5, 0.6f), Drain = new(3 * 16 + 1, 0.4f),
        Bronze = new(6 * 16 + 3, 0.7f), Brass = new(6 * 16 + 5, 0.8f), Copper = new(5 * 16 + 4, 0.8f), Steel = new(3 * 16 + 5, 0.8f),
        Iron = new(3 * 16 + 1, 0.7f), Tin = new(3 * 16 + 6, 0.8f), Glass = new(3 * 16 + 9, 0.5f), BottleGlass = new(9 * 16 + 4, 0.7f),
        Cork = new(1 * 16 + 8, 0.7f), Sponge = new(12 * 16 + 6, 0.6f), Towel = new(3 * 16 + 9, 0.6f), TowelStripe = new(12 * 16 + 5, 0.6f),
        Stone = new(3 * 16 + 7, 0.6f), Orange = new(5 * 16 + 7, 0.6f), Tomato = new(4 * 16 + 9, 0.6f), Leaf = new(8 * 16 + 4, 0.8f),
        Cactus = new(8 * 16 + 3, 0.8f), Terracotta = new(5 * 16 + 3, 0.8f), RedLid = new(4 * 16 + 6, 0.8f), Pear = new(6 * 16 + 5, 0.8f),
        Earthenware = new(14 * 16 + 5, 0.8f), Cloth = new(3 * 16 + 9, 0.5f), Bread = new(6 * 16 + 5, 0.8f), Wicker = new(6 * 16 + 3, 0.8f),
        Frame = new(11 * 16 + 8, 0.6f), FrameShade = new(11 * 16 + 5, 0.6f), Shutter = new(3 * 16 + 11, 0.4f), Enamel = new(3 * 16 + 8, 0.6f), EnamelBlue = new(12 * 16 + 5, 0.6f),
        LampTeal = new(10 * 16 + 5, 0.9f), Cord = new(3 * 16 + 0, 0.3f), Field = new(8 * 16 + 4, 0.6f), Roof = new(4 * 16 + 6, 0.6f),
        Cup = new(10 * 16 + 5, 0.8f);
    // (the cupboard's glass and its things behind it; the window's light by day, its dark by night, a star)
    private const int CupboardGlass = 11 * 16 + 10, NightSky = 12 * 16 + 1, Star = 2 * 16 + 14;
    // (the garden through the window by day: the sky high up, paler at the horizon, the hills -- the palette's blues and greens, unlit)
    private const int SkyHigh = 12 * 16 + 13, SkyLow = 12 * 16 + 15, Hills = 8 * 16 + 9;

    // the mosaic's colours, the film's own dusty ones (with the tiles' light, 0.4: three or so steps up from each, the counter lit as the
    // film's sunny morning), each a colour of its own so no two tiles side by side look alike: dark teal, teal-grey, mauve-grey,
    // brown-mauve, ochre, terracotta, olive, cream; the grout between them the plaster's cream
    private static readonly int[] Tones = { 10 * 16 + 4, 11 * 16 + 5, 13 * 16 + 5, 14 * 16 + 5, 6 * 16 + 5, 5 * 16 + 4, 7 * 16 + 4, 2 * 16 + 5 };
    private const int GroutColour = 2 * 16 + 9;
    private const float TileLight = 0.4f;
    private static int Hash(int i, int j, int seed)
    {
        var h = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(seed * 83492791);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (int)(h % (uint)Tones.Length);
    }

    // The mosaic's tiles about TileSize square with GroutWide of grout between them (the user, 2026-12-20: "clean squares instead of
    // blotches" -- 100-unit tiles touching each other, a few pixels each, ran together)
    private const float TileSize = 128, GroutWide = 20;

    // A field of the mosaic from corner `a`, along a -> b and a -> d: its joints every pitchU along (the first phaseU in -- a field lined up
    // with another's joints) and every pitchV up, each joint a line of grout, a tile in each square between, no tile the colour of the one
    // before it or the one below it; the squares and grout `hole` (along, up from `a`) names left out (the sink). Its points shared (one
    // plane, one light).
    private static void Mosaic(CarMesh m, Vector3 normal, Vector3 a, Vector3 b, Vector3 d, int seed, float pitchU, float pitchV,
                               float phaseU = 0, Func<float, float, bool>? hole = null)
    {
        float lu = (b - a).Length(), lv = (d - a).Length();
        // (each joint's two edges, the ends; none a third of a tile from an end -- no sliver)
        static float[] Lines(float len, float pitch, float phase)
        {
            var lines = new List<float> { 0 };
            var first = phase - MathF.Floor(phase / pitch) * pitch;
            for (var at = first; at < len; at += pitch)
                if (at > pitch / 3 && at < len - pitch / 3) { lines.Add(at - GroutWide / 2); lines.Add(at + GroutWide / 2); }
            lines.Add(len);
            return lines.ToArray();
        }
        var us = Lines(lu, pitchU, phaseU);
        var vs = Lines(lv, pitchV, 0);
        int nu = us.Length / 2, nv = vs.Length / 2;
        var tone = new int[nu, nv];
        for (var i = 0; i < nu; i++)
            for (var j = 0; j < nv; j++)
            {
                var t = Hash(i, j, seed);
                while ((i > 0 && tone[i - 1, j] == t) || (j > 0 && tone[i, j - 1] == t)) t = (t + 1) % Tones.Length;
                tone[i, j] = t;
            }
        m.Light = TileLight;
        var g = new int[us.Length, vs.Length];
        for (var i = 0; i < us.Length; i++) for (var j = 0; j < vs.Length; j++) g[i, j] = -1;
        int P(int i, int j)
        {
            if (g[i, j] < 0) g[i, j] = m.P(0, a + (b - a) * (us[i] / lu) + (d - a) * (vs[j] / lv));
            return g[i, j];
        }
        Vector3 ud = (b - a) / lu, vd = (d - a) / lv;
        Vector3 W(float u, float v) => a + ud * u + vd * v;
        void Quad(int[] hs, int colour) => m.In(hs, colour, hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4 + normal * 1000);
        for (var ci = 0; ci + 1 < us.Length; ci++)
            for (var cj = 0; cj + 1 < vs.Length; cj++)
            {
                if (hole is not null && hole((us[ci] + us[ci + 1]) / 2, (vs[cj] + vs[cj + 1]) / 2)) continue;
                var outer = new[] { P(ci, cj), P(ci + 1, cj), P(ci + 1, cj + 1), P(ci, cj + 1) };
                if (ci % 2 != 0 || cj % 2 != 0) { Quad(outer, GroutColour); continue; }
                // (a tile: its field, and round it its bevel -- lighter on the edges toward the light, darker on those away)
                var t = Tones[tone[ci / 2, cj / 2]];
                float u0 = us[ci], u1 = us[ci + 1], v0 = vs[cj], v1 = vs[cj + 1];
                var bev = MathF.Min(Bevel, MathF.Min(u1 - u0, v1 - v0) / 4);
                var inner = new[] { m.P(0, W(u0 + bev, v0 + bev)), m.P(0, W(u1 - bev, v0 + bev)), m.P(0, W(u1 - bev, v1 - bev)), m.P(0, W(u0 + bev, v1 - bev)) };
                Quad(inner, t);
                var edges = new[] { -vd, ud, vd, -ud };
                for (var e = 0; e < 4; e++)
                {
                    var lit = Vector3.Dot(edges[e], TileSun);
                    Quad(new[] { outer[e], outer[(e + 1) % 4], inner[(e + 1) % 4], inner[e] }, lit > 0.1f ? t + 2 : lit < -0.1f ? t - 2 : t);
                }
            }
    }

    // (the tiles' bevel: Bevel wide round each; the light it shows -- as the game's own bricks are lit, from up and to the left as the
    // camera looks, -x)
    private const float Bevel = 16;
    private static readonly Vector3 TileSun = Vector3.Normalize(new Vector3(-1, 1.5f, 0));

    // a run's own axes: `a` along its wall, `y` up, `o` out from the wall into the room -- the west wall's along z facing +x, the north
    // wall's along x facing +z
    private readonly record struct Run(bool AlongZ)
    {
        public Vector3 V(float a, float y, float o) => AlongZ ? new(o, y, a) : new(a, y, o);
    }
    private static readonly Vector3 Up = Vector3.UnitY;

    // A flat field of tiles from corner `a`, nu of them along a -> b, nv along a -> d, their points shared (one plane, one light); each in
    // colour(i, j), or none there (a hole: the sink set in)
    private static void TileField(CarMesh m, float light, Vector3 normal, Vector3 a, Vector3 b, Vector3 d, int nu, int nv, Func<int, int, int?> colour)
    {
        m.Light = light;
        var g = new int[nu + 1, nv + 1];
        for (var i = 0; i <= nu; i++) for (var j = 0; j <= nv; j++) g[i, j] = -1;
        int P(int i, int j)
        {
            if (g[i, j] < 0) g[i, j] = m.P(0, a + (b - a) * ((float)i / nu) + (d - a) * ((float)j / nv));
            return g[i, j];
        }
        for (var i = 0; i < nu; i++)
            for (var j = 0; j < nv; j++)
            {
                if (colour(i, j) is not { } c) continue;
                var hs = new[] { P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1) };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, c, mid + normal * 1000);
            }
    }

    // ---- the counter: its top's tiles at TopY over its slab, the slab's front edge tiled (two rows), two rows up the wall to SplashY;
    // under it the carcass and its doors from the floor's plinth up to the slab
    private const float TopY = 880, SlabY = 760, SplashY = 1000, Carcass = 290, DoorFoot = 80;
    // (the top's tiles across its depth: five of 126)
    private const int Deep = 5;

    // A run of counter: `a0`-`a1` along its wall, its back on the wall (o = -RunBack), its top's front edge at o = RunFront; its front --
    // the tiled edge, the doors -- along `d0`-`d1` (where another run meets it, none); `hole`: the top's tiles left out there; `splash0`:
    // tiles up the wall at its a0 end too (the corner's other wall); `end1`: its a1 end seen. Its tiles (CounterTiles) a body of their own.
    private static void CounterTiles(CarMesh m, Run r, float a0, float a1, float d0, float d1, Func<float, float, bool>? hole, bool splash0, bool end1, int seed)
    {
        // (the top's joints: so many tiles along as fit about TileSize, Deep across; the front edge's and the splashback's in line with
        // them, each a row of its own, as high as the edge is)
        float pitch = (a1 - a0) / Math.Max(1, (int)MathF.Round((a1 - a0) / TileSize)), across = (RunFront + RunBack) / Deep;
        var outward = r.V(0, 0, 1);
        Mosaic(m, Up, r.V(a0, TopY, -RunBack), r.V(a1, TopY, -RunBack), r.V(a0, TopY, RunFront), seed, pitch, across,
               hole: hole is null ? null : new Func<float, float, bool>((u, v) => hole(a0 + u, -RunBack + v)));
        Mosaic(m, outward, r.V(d0, SlabY, RunFront), r.V(d1, SlabY, RunFront), r.V(d0, TopY, RunFront), seed + 40, pitch, TopY - SlabY, phaseU: a0 - d0);
        Mosaic(m, outward, r.V(a0, TopY, -RunBack + 4), r.V(a1, TopY, -RunBack + 4), r.V(a0, SplashY, -RunBack + 4), seed + 80, pitch, SplashY - TopY);
        if (splash0)
            Mosaic(m, r.V(1, 0, 0), r.V(a0 + 4, TopY, -RunBack), r.V(a0 + 4, TopY, RunFront), r.V(a0 + 4, SplashY, -RunBack), seed + 60, across, SplashY - TopY);
        if (end1)
            Mosaic(m, r.V(1, 0, 0), r.V(a1, SlabY, -RunBack), r.V(a1, SlabY, RunFront), r.V(a1, TopY, -RunBack), seed + 90, across, TopY - SlabY);
    }

    // The counter's cupboards under its tiles: a door of boards each about 480 along the front, each over its own piece of the carcass (a
    // piece each: one long face behind them all was sorted by its middle and drawn over the doors at its ends), the plinth under them; its
    // a1 end (`end1`) a panelled side
    private static void CounterCarcass(CarMesh m, Run r, float a0, float a1, float d0, float d1, bool end1)
    {
        var outward = r.V(0, 0, 1);
        if (end1)
        {
            // (the end: a frame and a raised panel, its front edge's stile round the corner)
            var side = r.V(1, 0, 0);
            HotelKit.RaisedPanel(m, r.V(a1, (DoorFoot + SlabY) / 2, (Carcass - RunBack) / 2), Vector3.Normalize(r.V(0, 0, 1)), Up, side,
                                 (Carcass + RunBack) / 2, (SlabY - DoorFoot) / 2, 60, 26, 10, WoodDark, Wood);
            HotelKit.Face(m, Plinth, side, r.V(a1 - 30, 0, -RunBack), r.V(a1 - 30, 0, Carcass - 40), r.V(a1 - 30, DoorFoot, Carcass - 40), r.V(a1 - 30, DoorFoot, -RunBack));
        }
        var doors = Math.Max(1, (int)MathF.Round((d1 - d0) / 480));
        var w = (d1 - d0) / doors;
        for (var k = 0; k < doors; k++)
        {
            float da0 = d0 + k * w, da1 = da0 + w;
            HotelKit.Face(m, WoodDark, outward, r.V(da0, DoorFoot, Carcass), r.V(da1, DoorFoot, Carcass), r.V(da1, SlabY, Carcass), r.V(da0, SlabY, Carcass));
            HotelKit.Face(m, Plinth, outward, r.V(da0, 0, Carcass - 40), r.V(da1, 0, Carcass - 40), r.V(da1, DoorFoot, Carcass - 40), r.V(da0, DoorFoot, Carcass - 40));
            PlankDoor(m, r, da0 + 11, da1 - 11, Carcass + 18, k);
            var knobA = k % 2 == 0 ? da1 - 60 : da0 + 60;
            HotelKit.Orb(m, r.V(knobA, SlabY - 120, Carcass + 40), 22, WoodDark, 6, 3);
        }
    }

    // A cupboard door of upright boards (the film's): Boards of them across da0-da1, from DoorFoot up to under the slab, their faces at o =
    // `face`; each board's long edges chamfered -- a slope each side, each its own light -- and each board a shade of its own, the grain's
    // two darker streaks down it
    private static readonly Finish[] BoardShades = { new(1 * 16 + 5, 0.9f), new(1 * 16 + 6, 0.85f), new(1 * 16 + 4, 0.9f) };
    private static void PlankDoor(CarMesh m, Run r, float da0, float da1, float face, int seed)
    {
        const int Boards = 3;
        const float Ch = 14, Thick = 18;
        float y0 = DoorFoot + 10, y1 = SlabY - 16;
        var w = (da1 - da0) / Boards;
        var outward = r.V(0, 0, 1);
        for (var k = 0; k < Boards; k++)
        {
            float b0 = da0 + k * w, b1 = b0 + w;
            var f = BoardShades[(k + seed) % BoardShades.Length];
            HotelKit.Face(m, f, outward, r.V(b0 + Ch, y0, face), r.V(b1 - Ch, y0, face), r.V(b1 - Ch, y1, face), r.V(b0 + Ch, y1, face));
            HotelKit.Face(m, f, r.V(-1, 0, 1), r.V(b0, y0, face - Ch), r.V(b0 + Ch, y0, face), r.V(b0 + Ch, y1, face), r.V(b0, y1, face - Ch));
            HotelKit.Face(m, f, r.V(1, 0, 1), r.V(b1 - Ch, y0, face), r.V(b1, y0, face - Ch), r.V(b1, y1, face - Ch), r.V(b1 - Ch, y1, face));
            HotelKit.Face(m, f, Up, r.V(b0, y1, face - Thick), r.V(b1, y1, face - Thick), r.V(b1 - Ch, y1, face), r.V(b0 + Ch, y1, face));
            // (the grain: two streaks a shade darker, a little apart, down most of the board)
            var grain = new Finish(f.Colour - 2, f.Light);
            foreach (var (t, low, high) in new[] { (0.32f + 0.08f * ((k + seed) % 2), 0.08f, 0.83f), (0.66f - 0.06f * ((k + seed) % 3), 0.2f, 0.95f) })
            {
                var ga = b0 + w * t;
                HotelKit.Face(m, grain, outward, r.V(ga - 3, y0 + (y1 - y0) * low, face + 1), r.V(ga + 3, y0 + (y1 - y0) * low, face + 1),
                              r.V(ga + 4, y0 + (y1 - y0) * high, face + 1), r.V(ga - 2, y0 + (y1 - y0) * high, face + 1));
            }
        }
    }
    private static Vector3 Abs(Vector3 v) => new(MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z));

    // A turned thing standing at `foot` (profile: radius, height), n sides, each band in finish(k)
    private static void Turn(CarMesh m, Vector3 foot, (float R, float Y)[] profile, int n, Func<int, Finish> finish) =>
        HotelKit.Lathe(m, foot, Up, Vector3.UnitX, Vector3.UnitZ, profile, n, finish);
    private static void Turn(CarMesh m, Vector3 foot, (float R, float Y)[] profile, int n, Finish finish) => Turn(m, foot, profile, n, _ => finish);

    // ---- the sink's run (the west wall): the sink set in its top at a SinkA0-SinkA1, o SinkO0-SinkO1 (on the tiles' joints: 128 along,
    // 126 across -- the first row behind it, the last in front)
    private const float SinkA0 = 0, SinkA1 = 512, SinkO0 = -RunBack + 126, SinkO1 = -RunBack + 4 * 126;
    // (the front from where the window's run's front meets it: the corner's front is that run's end)
    private const float SinkD0 = -1024 + RunBack + RunFront;
    public static Body BuildSinkRun(byte[] header)
    {
        var m = new CarMesh("the kitchen's sink counter: its cupboards", new[] { -1 }) { Limit = Body.RacingLimit };
        var r = new Run(true);
        CounterCarcass(m, r, -1024, 1024, SinkD0, 1024, end1: true);
        SinkBasin(m, r);
        return m.ToBody(header);
    }
    public static Body BuildSinkTiles(byte[] header)
    {
        var m = new CarMesh("the kitchen's sink counter: its tiles", new[] { -1 }) { Limit = Body.RacingLimit };
        CounterTiles(m, new Run(true), -1024, 1024, SinkD0, 1024, (a, o) => a > SinkA0 && a < SinkA1 && o > SinkO0 && o < SinkO1, splash0: true, end1: true, seed: 1);
        return m.ToBody(header);
    }
    public static Body BuildSinkTop(byte[] header) => BuildSinkTop(header, false);
    public static Body BuildSinkTop(byte[] header, bool running)
    {
        var m = new CarMesh(running ? "the kitchen's sink counter: the sink, the tap running and the things on it" : "the kitchen's sink counter: the sink, the tap and the things on it", new[] { -1 }) { Limit = Body.RacingLimit };
        var r = new Run(true);
        SinkRim(m, r);
        Tap(m, r, (SinkA0 + SinkA1) / 2, -258);
        if (running)
        {
            // (the stream: from the spout's mouth -- the neck's half round 160 out from its foot, 60 down -- straight down into the basin, two
            // crossed planes, each side drawn, in the water's pale blue as it is (unlit): see-through panes, as the bathroom's sink has, were
            // too thin to see in the game's picture)
            var spout = r.V((SinkA0 + SinkA1) / 2, 1086, -258 + 160);
            var bottom = r.V((SinkA0 + SinkA1) / 2, 704, -258 + 160);
            foreach (var side in new[] { new Vector3(16, 0, 0), new Vector3(0, 0, 16) })
                m.Flat(0, WaterColour, spout - side, spout + side, bottom + side, bottom - side);
        }
        TowelRail(m, r, SinkA0 + 40, SinkA1 - 40);
        // (on the counter, south of the sink: the copper bowl and a wooden spoon in it, the sponge by the sink)
        var bowl = r.V(780, TopY, -60);
        Turn(m, bowl, new[] { (0f, 0f), (70f, 0f), (120f, 30f), (160f, 90f), (166f, 112f), (150f, 108f), (100f, 62f), (0f, 50f) }, 10, Copper);
        HotelKit.Rod(m, bowl + r.V(-40, 70, 20), bowl + r.V(60, 330, -60), 11, WoodLight, 5);
        HotelKit.HardBox(m, r.V(SinkA1 + 60, TopY + 20, 120), Abs(r.V(70, 40, 110)), Sponge);
        // (north of it: a bottle, two pepper mills, a jar)
        Turn(m, r.V(-130, TopY, -200), new[] { (0f, 0f), (48f, 0f), (52f, 10f), (52f, 170f), (40f, 200f), (20f, 230f), (18f, 290f), (22f, 300f), (0f, 305f) }, 8, k => k >= 6 ? Cork : BottleGlass);
        foreach (var (a, o) in new[] { (-270f, -230f), (-350f, -150f) })
            Turn(m, r.V(a, TopY, o), new[] { (0f, 0f), (38f, 0f), (40f, 10f), (30f, 40f), (26f, 90f), (34f, 120f), (30f, 150f), (18f, 170f), (10f, 185f), (0f, 190f) }, 6, k => k >= 6 ? WoodDark : Wood);
        Jar(m, r.V(-480, TopY, -230));
        // ---- the corner: a tiled step and the stone bowl of oranges on it, the wooden crock, an apple
        const float StepA0 = -880, StepA1 = -640, StepO0 = -300, StepO1 = -60, StepY = TopY + 80;
        Mosaic(m, Up, r.V(StepA0, StepY, StepO0), r.V(StepA1, StepY, StepO0), r.V(StepA0, StepY, StepO1), 120, 120, 120);
        Mosaic(m, r.V(0, 0, 1), r.V(StepA0, TopY, StepO1), r.V(StepA1, TopY, StepO1), r.V(StepA0, StepY, StepO1), 130, 120, StepY - TopY);
        Mosaic(m, r.V(1, 0, 0), r.V(StepA1, TopY, StepO0), r.V(StepA1, TopY, StepO1), r.V(StepA1, StepY, StepO0), 140, 120, StepY - TopY);
        var fruit = r.V((StepA0 + StepA1) / 2, StepY, (StepO0 + StepO1) / 2);
        Turn(m, fruit, new[] { (0f, 0f), (60f, 0f), (128f, 40f), (150f, 92f), (140f, 94f), (110f, 62f), (0f, 52f) }, 10, Stone);
        HotelKit.Orb(m, fruit + new Vector3(0, 115, 0), 48, Orange, 6, 3);
        for (var k = 0; k < 4; k++)
        {
            var t = k * MathF.Tau / 4 + 0.4f;
            HotelKit.Orb(m, fruit + new Vector3(70 * MathF.Cos(t), 92, 70 * MathF.Sin(t)), 46, Orange, 6, 3);
        }
        Turn(m, r.V(-500, TopY, -200), new[] { (0f, 0f), (80f, 0f), (92f, 30f), (95f, 180f), (86f, 200f), (90f, 210f), (70f, 226f), (22f, 236f), (20f, 256f), (0f, 262f) }, 8, k => k >= 5 ? WoodDark : Wood);
        HotelKit.Orb(m, r.V(-600, TopY + 50, 120), 50, Tomato, 6, 3);
        return m.ToBody(header);
    }

    // The sink's wall: the rail of ladles and spoons, the round glass cupboard over the sink, the corner's shelves. The rail stands clear of
    // the cupboard (its frame's edge at a 676) -- its end bracket was on it; and no frying pan by it: half behind the cupboard, its dark iron
    // was a black patch on the wall (the user, 2026-12-20: "There's black on the wall behind this item that look totally out of place. The
    // utensil rack is too close to the blue shelving, let's either move it slightly left or remove it totally")
    public static Body BuildSinkWall(byte[] header)
    {
        var m = new CarMesh("the kitchen's sink wall", new[] { -1 }) { Limit = Body.RacingLimit };
        var r = new Run(true);
        UtensilRail(m, r, 790, 1070);
        RoundCupboard(m, r, (SinkA0 + SinkA1) / 2);
        CornerShelves(m, r);
        return m.ToBody(header);
    }

    // The sink: a white square basin set in the tiles, its walls down to a floor with the drain (SinkBasin, under the tiles), its rim a
    // little over them, rounded over at its inner and outer edges (SinkRim, over them)
    private const float SinkRimWide = 45, SinkRimY = TopY + 12;
    private static void SinkRim(CarMesh m, Run r)
    {
        const float Rim = SinkRimWide, Y = SinkRimY, R = 10;
        float a0 = SinkA0, a1 = SinkA1, o0 = SinkO0, o1 = SinkO1;
        float ia0 = a0 + Rim, ia1 = a1 - Rim, io0 = o0 + Rim, io1 = o1 - Rim;
        // (the rim's flat top, mitred at its corners: from its rounded outer edge, R in, to its rounded inner lip, R back from the basin)
        float ta0 = a0 + R, ta1 = a1 - R, to0 = o0 + R, to1 = o1 - R, ti0 = ia0 - R, ti1 = ia1 + R, tj0 = io0 - R, tj1 = io1 + R;
        HotelKit.Face(m, Porcelain, Up, r.V(ta0, Y, to0), r.V(ta1, Y, to0), r.V(ti1, Y, tj0), r.V(ti0, Y, tj0));
        HotelKit.Face(m, Porcelain, Up, r.V(ti0, Y, tj1), r.V(ti1, Y, tj1), r.V(ta1, Y, to1), r.V(ta0, Y, to1));
        HotelKit.Face(m, Porcelain, Up, r.V(ta0, Y, to0), r.V(ti0, Y, tj0), r.V(ti0, Y, tj1), r.V(ta0, Y, to1));
        HotelKit.Face(m, Porcelain, Up, r.V(ti1, Y, tj0), r.V(ta1, Y, to0), r.V(ta1, Y, to1), r.V(ti1, Y, tj1));
        // (the outer edge: a slope round from the top on each side, then down to the tiles on the two the camera sees)
        HotelKit.Face(m, Porcelain, r.V(0, 1, 1), r.V(ta0, Y, to1), r.V(ta1, Y, to1), r.V(a1, Y - R, o1), r.V(a0, Y - R, o1));
        HotelKit.Face(m, Porcelain, r.V(1, 1, 0), r.V(ta1, Y, to0), r.V(ta1, Y, to1), r.V(a1, Y - R, o1), r.V(a1, Y - R, o0));
        HotelKit.Face(m, Porcelain, r.V(0, 1, -1), r.V(ta0, Y, to0), r.V(ta1, Y, to0), r.V(a1, Y - R, o0), r.V(a0, Y - R, o0));
        HotelKit.Face(m, Porcelain, r.V(-1, 1, 0), r.V(ta0, Y, to0), r.V(ta0, Y, to1), r.V(a0, Y - R, o1), r.V(a0, Y - R, o0));
        HotelKit.Face(m, PorcelainShade, r.V(0, 0, 1), r.V(a0, TopY, o1), r.V(a1, TopY, o1), r.V(a1, Y - R, o1), r.V(a0, Y - R, o1));
        HotelKit.Face(m, PorcelainShade, r.V(1, 0, 0), r.V(a1, TopY, o0), r.V(a1, TopY, o1), r.V(a1, Y - R, o1), r.V(a1, Y - R, o0));
        // (the inner lip: a slope down into the basin on each side, to the basin's walls' top)
        HotelKit.Face(m, Porcelain, r.V(0, 1, 1), r.V(ti0, Y, tj0), r.V(ti1, Y, tj0), r.V(ia1, Y - R, io0), r.V(ia0, Y - R, io0));
        HotelKit.Face(m, PorcelainShade, r.V(0, 1, -1), r.V(ti0, Y, tj1), r.V(ti1, Y, tj1), r.V(ia1, Y - R, io1), r.V(ia0, Y - R, io1));
        HotelKit.Face(m, Porcelain, r.V(1, 1, 0), r.V(ti0, Y, tj0), r.V(ti0, Y, tj1), r.V(ia0, Y - R, io1), r.V(ia0, Y - R, io0));
        HotelKit.Face(m, PorcelainShade, r.V(-1, 1, 0), r.V(ti1, Y, tj0), r.V(ti1, Y, tj1), r.V(ia1, Y - R, io1), r.V(ia1, Y - R, io0));
    }
    private static void SinkBasin(CarMesh m, Run r)
    {
        const float Rim = SinkRimWide, Y = SinkRimY - 10, Floor = 700, Inset = 25;
        float a0 = SinkA0, a1 = SinkA1, o0 = SinkO0, o1 = SinkO1;
        float ia0 = a0 + Rim, ia1 = a1 - Rim, io0 = o0 + Rim, io1 = o1 - Rim;
        // (the basin's walls, each facing into it, and its floor)
        Vector3 In(float a, float o) => r.V(a, Y, o);
        Vector3 Low(float a, float o) => r.V(a + (a < (a0 + a1) / 2 ? Inset : -Inset), Floor, o + (o < (o0 + o1) / 2 ? Inset : -Inset));
        var centre = r.V((a0 + a1) / 2, (Y + Floor) / 2, (o0 + o1) / 2);
        void Wall(Vector3 p, Vector3 q, Vector3 pl, Vector3 ql)
        {
            m.Light = PorcelainShade.Light;
            m.In(new[] { m.P(0, p), m.P(0, q), m.P(0, ql), m.P(0, pl) }, PorcelainShade.Colour, centre);
        }
        Wall(In(ia0, io0), In(ia1, io0), Low(ia0, io0), Low(ia1, io0));
        Wall(In(ia1, io0), In(ia1, io1), Low(ia1, io0), Low(ia1, io1));
        Wall(In(ia1, io1), In(ia0, io1), Low(ia1, io1), Low(ia0, io1));
        Wall(In(ia0, io1), In(ia0, io0), Low(ia0, io1), Low(ia0, io0));
        HotelKit.Face(m, PorcelainShade, Up, Low(ia0, io0), Low(ia1, io0), Low(ia1, io1), Low(ia0, io1));
        Turn(m, r.V((a0 + a1) / 2, Floor, (o0 + o1) / 2), new[] { (0f, 0f), (30f, 0f), (30f, 2f), (0f, 3f) }, 8, Drain);
    }

    // The tap: a swan neck of dark bronze from the counter's back over the sink, its two cross handles either side
    private static void Tap(CarMesh m, Run r, float a, float o)
    {
        Turn(m, r.V(a, TopY, o), new[] { (0f, 0f), (36f, 0f), (36f, 16f), (22f, 28f), (17f, 40f), (0f, 40f) }, 8, Bronze);
        const float Top = 1150, Arc = 80;
        HotelKit.Rod(m, r.V(a, TopY + 30, o), r.V(a, Top, o), 15, Bronze, 6);
        // (the neck: over a half round to the front, then the spout down)
        var prev = r.V(a, Top, o);
        for (var k = 1; k <= 3; k++)
        {
            var t = MathF.PI * k / 3;
            var next = r.V(a, Top + Arc * MathF.Sin(t), o + Arc - Arc * MathF.Cos(t));
            HotelKit.Rod(m, prev, next, 13, Bronze, 5);
            prev = next;
        }
        HotelKit.Rod(m, prev, prev - new Vector3(0, 60, 0), 13, Bronze, 5);
        foreach (var side in new[] { -95f, 95f })
        {
            HotelKit.Orb(m, r.V(a + side, TopY + 40, o), 20, Bronze, 6, 3, 1.2f);
            HotelKit.Rod(m, r.V(a + side - 30, TopY + 62, o), r.V(a + side + 30, TopY + 62, o), 7, Bronze, 4);
        }
    }

    // The towel rail along the counter's front under the sink, two brackets back to the doors, a striped tea towel over it
    private static void TowelRail(CarMesh m, Run r, float a0, float a1)
    {
        const float Y = 690, O = 352;
        HotelKit.Rod(m, r.V(a0, Y, O), r.V(a1, Y, O), 10, Bronze, 6);
        foreach (var a in new[] { a0 + 12, a1 - 12 }) HotelKit.Rod(m, r.V(a, Y, Carcass + 16), r.V(a, Y, O), 8, Bronze, 4);
        // (the towel: over the rail's top and down its front, a band of blue every third row)
        float t0 = (a0 + a1) / 2 - 140, t1 = (a0 + a1) / 2 + 140;
        HotelKit.Face(m, Towel, Up, r.V(t0, Y + 12, O - 14), r.V(t1, Y + 12, O - 14), r.V(t1, Y + 12, O + 14), r.V(t0, Y + 12, O + 14));
        TileField(m, Towel.Light, r.V(0, 0, 1), r.V(t0, 420, O + 15), r.V(t1, 420, O + 15), r.V(t0, Y + 12, O + 15), 1, 9, (_, j) => j % 3 == 1 ? TowelStripe.Colour : Towel.Colour);
    }

    // A jar of glass with a wooden lid
    private static void Jar(CarMesh m, Vector3 foot) =>
        Turn(m, foot, new[] { (0f, 0f), (60f, 0f), (64f, 10f), (64f, 160f), (56f, 175f), (56f, 185f), (62f, 190f), (62f, 206f), (0f, 212f) }, 8, k => k >= 5 ? Wood : Glass);

    // The corner's two shelves: quarter rounds out from the corner (a -1024, o -RunBack), tins on the lower, a bundle in a cloth and two
    // jars on the upper
    private static void CornerShelves(CarMesh m, Run r)
    {
        const float R = 470, Thick = 36;
        const int N = 8;
        Vector3 At(float radius, float y, float t) => r.V(-1024 + radius * MathF.Cos(t), y, -RunBack + radius * MathF.Sin(t));
        const float Round = 12;
        foreach (var y in new[] { 1420f, 1760f })
        {
            // (its top, its front edge rounded over -- a slope, then the edge down, each facet its own light -- and a shaped corbel under it
            // out of the corner)
            m.Light = Wood.Light;
            var hub = m.P(0, At(0, y, 0));
            var top = Enumerable.Range(0, N + 1).Select(k => m.P(0, At(R - Round, y, MathF.PI / 2 * k / N))).ToArray();
            for (var k = 0; k < N; k++) m.Up(new[] { hub, top[k], top[k + 1] }, Wood.Colour);
            for (var k = 0; k < N; k++)
            {
                float t0 = MathF.PI / 2 * k / N, t1 = MathF.PI / 2 * (k + 1) / N;
                var outv = At(1, 0, (t0 + t1) / 2) - At(0, 0, (t0 + t1) / 2);
                HotelKit.Face(m, Wood, outv + Up, At(R - Round, y, t0), At(R - Round, y, t1), At(R, y - Round, t1), At(R, y - Round, t0));
                HotelKit.Face(m, WoodDark, outv, At(R, y - Thick, t0), At(R, y - Thick, t1), At(R, y - Round, t1), At(R, y - Round, t0));
            }
            foreach (var t in new[] { MathF.PI / 4 })
            {
                var side = Vector3.Normalize(At(1, 0, t + MathF.PI / 2) - At(0, 0, t + MathF.PI / 2));
                Vector3 B(float radius, float drop, float off) => At(radius, y - Thick - drop, t) + side * off;
                foreach (var off in new[] { -14f, 14f })
                {
                    HotelKit.Face(m, WoodDark, side * MathF.Sign(off), B(0, 0, off), B(260, 0, off), B(200, 60, off), B(80, 150, off));
                    HotelKit.Face(m, WoodDark, side * MathF.Sign(off), B(0, 0, off), B(80, 150, off), B(0, 200, off));
                }
                HotelKit.Face(m, Wood, Vector3.Normalize(At(1, 0, t) - At(0, 0, t)) - Up, B(260, 0, -14), B(260, 0, 14), B(200, 60, 14), B(200, 60, -14));
                HotelKit.Face(m, Wood, Vector3.Normalize(At(1, 0, t) - At(0, 0, t)) - Up * 0.6f, B(200, 60, -14), B(200, 60, 14), B(80, 150, 14), B(80, 150, -14));
                HotelKit.Face(m, WoodDark, Vector3.Normalize(At(1, 0, t) - At(0, 0, t)) - Up * 0.3f, B(80, 150, -14), B(80, 150, 14), B(0, 200, 14), B(0, 200, -14));
            }
        }
        foreach (var t in new[] { 0.25f, 0.62f, 0.98f, 1.34f })
            Turn(m, At(330, 1420, t), new[] { (0f, 0f), (52f, 0f), (52f, 150f), (54f, 156f), (54f, 172f), (0f, 175f) }, 8, k => k >= 2 ? Steel : Tin);
        HotelKit.Cushion(m, At(260, 1760 + 60, 0.45f), new Vector3(110, 60, 110), 3, Cloth, 10, 4);
        Turn(m, At(300, 1760, 1.05f), new[] { (0f, 0f), (55f, 0f), (70f, 60f), (66f, 130f), (40f, 160f), (44f, 176f), (0f, 180f) }, 8, Earthenware);
        Jar(m, At(200, 1760, 1.42f));
    }

    // The rail of utensils on the wall: an iron rod off two brackets, a ladle, a slotted spoon and a whisk hung from it
    private static void UtensilRail(CarMesh m, Run r, float a0, float a1)
    {
        const float Y = 1700, O = -RunBack + 28;
        HotelKit.Rod(m, r.V(a0, Y, O), r.V(a1, Y, O), 9, Iron, 5);
        foreach (var a in new[] { a0 + 10, a1 - 10 }) HotelKit.Rod(m, r.V(a, Y, -RunBack), r.V(a, Y, O), 7, Iron, 4);
        var step = (a1 - a0) / 4;
        for (var k = 0; k < 3; k++)
        {
            var a = a0 + step * (k + 1);
            const float Low = 1460;
            HotelKit.Rod(m, r.V(a, Y + 10, O), r.V(a, Low, O + 8), 8, Steel, 4);
            switch (k)
            {
                case 0:   // the ladle: a deep bowl
                    Turn(m, r.V(a, Low - 60, O + 36), new[] { (0f, 0f), (34f, 5f), (50f, 24f), (53f, 50f), (46f, 52f), (0f, 36f) }, 8, Steel);
                    break;
                case 1:   // the slotted spoon: a flat oval, three slots
                {
                    float w = 42, h = 110;
                    var c = r.V(a, Low - h / 2, O + 12);
                    var ring = Enumerable.Range(0, 8).Select(j => c + r.V(w * MathF.Cos(j * MathF.Tau / 8), h / 2 * MathF.Sin(j * MathF.Tau / 8), 0)).ToArray();
                    m.Light = Steel.Light;
                    var hub = m.P(0, c);
                    var hs = ring.Select(p => m.P(0, p)).ToArray();
                    for (var j = 0; j < 8; j++) m.In(new[] { hub, hs[j], hs[(j + 1) % 8] }, Steel.Colour, c + r.V(0, 0, 1000));
                    foreach (var s in new[] { -20f, 0f, 20f })
                        HotelKit.Face(m, Iron, r.V(0, 0, 1), c + r.V(s - 4, -35, 2), c + r.V(s + 4, -35, 2), c + r.V(s + 4, 35, 2), c + r.V(s - 4, 35, 2));
                    break;
                }
                default:  // the whisk
                    Turn(m, r.V(a, Low - 150, O + 20), new[] { (0f, 0f), (28f, 12f), (44f, 60f), (36f, 110f), (12f, 140f), (0f, 150f) }, 8, Steel);
                    break;
            }
        }
    }

    // The round-topped cupboard over the sink: its front a half oval (its flat foot at Foot, Wide across, High to its crown), Deep off the
    // wall, in the film's grey-teal; two glass doors either side of a middle stile, brass handles at their feet; a shelf of jars behind
    private static void RoundCupboard(CarMesh m, Run r, float a)
    {
        const float Foot = 1260, Wide = 420, High = 520, Front = -RunBack + 240, Border = 55;
        const int N = 12;
        Vector3 Arc(float radius, float height, float o, int k) { var t = MathF.PI * k / N; return r.V(a + radius * MathF.Cos(t), Foot + height * MathF.Sin(t), o); }
        var centre = r.V(a, Foot, (Front - RunBack) / 2);
        // (its round: the shell from the wall to its front, facing out)
        for (var k = 0; k < N; k++)
        {
            m.Light = Frame.Light;
            var hs = new[] { m.P(0, Arc(Wide, High, -RunBack, k)), m.P(0, Arc(Wide, High, -RunBack, k + 1)), m.P(0, Arc(Wide, High, Front, k + 1)), m.P(0, Arc(Wide, High, Front, k)) };
            m.Out(hs, Frame.Colour, centre);
        }
        // (inside, behind the glass: the back -- a fan inside the round, from its foot's middle: a four-cornered back's top corners stood out of
        // the round either side, two dark wedges on the wall by it (the user, 2026-12-20: "There's black on the wall behind this item") --
        // a shelf, three jars)
        var backFoot = r.V(a, Foot, -RunBack + 6);
        for (var k = 0; k < N; k++)
            HotelKit.Face(m, new Finish(11 * 16 + 2, 0.5f), r.V(0, 0, 1), backFoot, Arc(Wide - 30, High - 30, -RunBack + 6, k), Arc(Wide - 30, High - 30, -RunBack + 6, k + 1));
        HotelKit.Face(m, Wood, Up, r.V(a - Wide + 40, Foot + 200, -RunBack), r.V(a + Wide - 40, Foot + 200, -RunBack), r.V(a + Wide - 40, Foot + 200, Front - 40), r.V(a - Wide + 40, Foot + 200, Front - 40));
        HotelKit.Face(m, Wood, Up, r.V(a - Wide + 10, Foot + 4, -RunBack), r.V(a + Wide - 10, Foot + 4, -RunBack), r.V(a + Wide - 10, Foot + 4, Front - 10), r.V(a - Wide + 10, Foot + 4, Front - 10));
        foreach (var (da, y, f) in new[] { (-200f, Foot + 4, Earthenware), (10f, Foot + 4, Copper), (190f, Foot + 4, Earthenware), (-110f, Foot + 200, Porcelain), (120f, Foot + 200, Porcelain) })
            Turn(m, r.V(a + da, y, -RunBack + 110), new[] { (0f, 0f), (48f, 0f), (52f, 90f), (36f, 120f), (0f, 124f) }, 6, f);
        // (the front: the frame round the half oval and along its foot -- a moulding: its outer edge rounded over from the shell, its flat
        // face, its inner edge sloping in to the glass, each band its own light -- the middle stile, the glass either side, the handles)
        const float Mould = 14;
        for (var k = 0; k < N; k++)
        {
            var outv = Arc(1, 1, 0, k) - Arc(0, 0, 0, k) + Arc(1, 1, 0, k + 1) - Arc(0, 0, 0, k + 1);
            outv = Vector3.Normalize(new Vector3(outv.X, outv.Y, outv.Z) - r.V(0, 0, 0));
            HotelKit.Face(m, Frame, outv + r.V(0, 0, 1), Arc(Wide, High, Front - Mould, k), Arc(Wide, High, Front - Mould, k + 1), Arc(Wide - Mould, High - Mould, Front, k + 1), Arc(Wide - Mould, High - Mould, Front, k));
            HotelKit.Face(m, Frame, r.V(0, 0, 1), Arc(Wide - Mould, High - Mould, Front, k), Arc(Wide - Mould, High - Mould, Front, k + 1), Arc(Wide - Border + Mould, High - Border + Mould, Front, k + 1), Arc(Wide - Border + Mould, High - Border + Mould, Front, k));
            HotelKit.Face(m, FrameShade, r.V(0, 0, 1) - outv, Arc(Wide - Border + Mould, High - Border + Mould, Front, k), Arc(Wide - Border + Mould, High - Border + Mould, Front, k + 1), Arc(Wide - Border, High - Border, Front - Mould, k + 1), Arc(Wide - Border, High - Border, Front - Mould, k));
        }
        HotelKit.Face(m, Frame, r.V(0, 0, 1), r.V(a - Wide + Mould, Foot, Front), r.V(a + Wide - Mould, Foot, Front), r.V(a + Wide - Border, Foot + Border - Mould, Front), r.V(a - Wide + Border, Foot + Border - Mould, Front));
        HotelKit.Face(m, Frame, r.V(0, 1, 1), r.V(a - Wide + Border, Foot + Border - Mould, Front), r.V(a + Wide - Border, Foot + Border - Mould, Front), r.V(a + Wide - Border, Foot + Border, Front - Mould), r.V(a - Wide + Border, Foot + Border, Front - Mould));
        HotelKit.Face(m, Frame, r.V(0, -1, 1), r.V(a - Wide, Foot - 12, Front - Mould), r.V(a + Wide, Foot - 12, Front - Mould), r.V(a + Wide - Mould, Foot, Front), r.V(a - Wide + Mould, Foot, Front));
        HotelKit.BevelBox(m, r.V(a, Foot + High / 2, Front - 8), Abs(r.V(44, High - 2 * Border + 30, 24)), 8, Frame);
        var g = r.V(a, Foot + Border, Front - 4);
        for (var k = 0; k < N; k++)
        {
            // (the glass: a fan from the foot's middle out to the frame's inner round, each half its own door)
            var p = Arc(Wide - Border, High - Border, Front - 4, k);
            var q = Arc(Wide - Border, High - Border, Front - 4, k + 1);
            if (MathF.Abs(k + 0.5f - N / 2f) < 0.6f) continue;
            m.Pane(0, CupboardGlass, g, p, q);
        }
        foreach (var side in new[] { -1f, 1f })
            HotelKit.Rod(m, r.V(a + side * 50, Foot + Border + 40, Front + 22), r.V(a + side * 130, Foot + Border + 40, Front + 22), 8, Brass, 4);
    }

    // ---- the window's run (the north wall): the counter, the window over it, the things on it
    // (the window's opening along the run, its sill, its head; the shutters' width and how far they stand off the wall)
    // The shutters fold right back against the wall, hinged outside the casing: stood 20 degrees off it the right-hand one was edge on to
    // the camera, a few thin lines (the user, 2026-12-20: "the right shutter is hard to see, and the wnidow looks a bit off too") -- a
    // panel along the north wall shows the camera its whole width, one swung toward the room less and less of it
    private const float WinA0 = -600, WinA1 = 400, SillY = 1010, HeadY = 1860, Reveal = 140, ShutterWide = 500, ShutterOpen = 0.08f, ShutterOff = 30;
    public static Body BuildWindowCounter(byte[] header)
    {
        var m = new CarMesh("the kitchen's window counter: its cupboards", new[] { -1 }) { Limit = Body.RacingLimit };
        CounterCarcass(m, new Run(false), -WindowHalf, WindowHalf, -WindowHalf, WindowHalf, end1: true);
        return m.ToBody(header);
    }
    public static Body BuildWindowTiles(byte[] header)
    {
        var m = new CarMesh("the kitchen's window counter: its tiles", new[] { -1 }) { Limit = Body.RacingLimit };
        CounterTiles(m, new Run(false), -WindowHalf, WindowHalf, -WindowHalf, WindowHalf, null, splash0: false, end1: true, seed: 2);
        return m.ToBody(header);
    }
    public static Body BuildWindowRun(byte[] header, bool night)
    {
        var m = new CarMesh(night ? "the kitchen's window and the things on its counter, at night" : "the kitchen's window and the things on its counter", new[] { -1 }) { Limit = Body.RacingLimit };
        var r = new Run(false);
        Window(m, r, night);
        // (on the counter: the chopping board of tomatoes and its knife, the pears, the terracotta pot with its red lid, a jar)
        var board = r.V(-860, TopY + 12, 10);
        HotelKit.HardBox(m, board, Abs(r.V(400, 24, 260)), WoodLight);
        foreach (var (a, o) in new[] { (-90f, -40f), (10f, 50f), (100f, -30f) }) HotelKit.Orb(m, board + r.V(a, 12 + 42, o), 42, Tomato, 6, 3);
        HotelKit.Face(m, Steel, Up, board + r.V(-170, 14, 80), board + r.V(-20, 14, 95), board + r.V(-20, 14, 112), board + r.V(-170, 14, 104));
        HotelKit.HardBox(m, board + r.V(-235, 26, 98), Abs(r.V(120, 28, 30)), WoodDark);
        foreach (var (a, o) in new[] { (300f, 90f), (390f, 40f) })
        {
            Turn(m, r.V(a, TopY, o), new[] { (0f, 0f), (32f, 4f), (50f, 26f), (52f, 52f), (40f, 78f), (26f, 102f), (19f, 126f), (9f, 140f), (0f, 145f) }, 8, Pear);
            HotelKit.Rod(m, r.V(a, TopY + 140, o), r.V(a + 10, TopY + 185, o), 5, WoodDark, 4);
        }
        var pot = r.V(660, TopY, -40);
        Turn(m, pot, new[] { (0f, 0f), (110f, 0f), (150f, 30f), (172f, 92f), (178f, 112f), (170f, 118f), (142f, 168f), (84f, 204f), (30f, 214f), (26f, 232f), (32f, 246f), (0f, 252f) }, 12, k => k < 4 ? Terracotta : RedLid);
        // (the jar past the right-hand shutter's end, folded back over the counter's back)
        Jar(m, r.V(1060, TopY, -220));
        return m.ToBody(header);
    }

    // The window: an opening let into the wall (its reveal Reveal deep, the light -- or the night -- in it, a cross of glazing bars), a
    // white frame round it on the wall; two louvred shutters opened back either side; its tiled sill, and on it a row of tomatoes, a cactus
    // and a leafy plant in their pots
    private static void Window(CarMesh m, Run r, bool night)
    {
        const float O = -RunBack, Bar = 26, Casing = 60;
        float a0 = WinA0, a1 = WinA1, mid = (a0 + a1) / 2, ymid = (SillY + HeadY) / 2 + 60;
        var outward = r.V(0, 0, 1);
        // (the light: its four panes in the back of the reveal, unlit -- by day the garden out there, a blue sky paling to the horizon over a
        // line of green hills (a pane of the plaster's own cream read as more wall), by night the dark with a star or two)
        var back = O - Reveal;
        foreach (var (pa0, pa1) in new[] { (a0, mid - Bar), (mid + Bar, a1) })
            foreach (var (py0, py1) in new[] { (SillY, ymid - Bar), (ymid + Bar, HeadY) })
            {
                if (night || py0 > SillY)
                {
                    HotelKit.Unlit(m, night ? NightSky : SkyHigh, outward, r.V(pa0, py0, back), r.V(pa1, py0, back), r.V(pa1, py1, back), r.V(pa0, py1, back));
                    continue;
                }
                // (the lower panes in strips: the hills' rolling top across each, the sky over it)
                const int Strips = 6;
                float Hill(float a) => SillY + 150 + 55 * MathF.Sin(a * 0.006f + 0.8f) + 25 * MathF.Sin(a * 0.019f);
                for (var s = 0; s < Strips; s++)
                {
                    float u0 = pa0 + (pa1 - pa0) * s / Strips, u1 = pa0 + (pa1 - pa0) * (s + 1) / Strips;
                    HotelKit.Unlit(m, Hills, outward, r.V(u0, py0, back), r.V(u1, py0, back), r.V(u1, Hill(u1), back), r.V(u0, Hill(u0), back));
                    HotelKit.Unlit(m, SkyLow, outward, r.V(u0, Hill(u0), back), r.V(u1, Hill(u1), back), r.V(u1, py1, back), r.V(u0, py1, back));
                }
            }
        if (night)
            foreach (var (sa, sy) in new[] { (a0 + 130, HeadY - 160), (mid + 190, HeadY - 90), (a1 - 110, ymid + 150), (a0 + 260, ymid + 60) })
                HotelKit.Unlit(m, Star, outward, r.V(sa - 9, sy, back + 2), r.V(sa, sy - 9, back + 2), r.V(sa + 9, sy, back + 2), r.V(sa, sy + 9, back + 2));
        HotelKit.Face(m, Shutter, outward, r.V(mid - Bar, SillY, back + 4), r.V(mid + Bar, SillY, back + 4), r.V(mid + Bar, HeadY, back + 4), r.V(mid - Bar, HeadY, back + 4));
        HotelKit.Face(m, Shutter, outward, r.V(a0, ymid - Bar, back + 6), r.V(a1, ymid - Bar, back + 6), r.V(a1, ymid + Bar, back + 6), r.V(a0, ymid + Bar, back + 6));
        // (the reveal: its head, its two sides, into the wall)
        HotelKit.Face(m, Shutter, -Up, r.V(a0, HeadY, back), r.V(a1, HeadY, back), r.V(a1, HeadY, O), r.V(a0, HeadY, O));
        HotelKit.Face(m, Shutter, r.V(1, 0, 0), r.V(a0, SillY, back), r.V(a0, HeadY, back), r.V(a0, HeadY, O), r.V(a0, SillY, O));
        HotelKit.Face(m, Shutter, r.V(-1, 0, 0), r.V(a1, SillY, back), r.V(a1, HeadY, back), r.V(a1, HeadY, O), r.V(a1, SillY, O));
        // (the casing round it on the wall: its head and its two sides, each a moulding bevelled along its edges -- the head a little
        // deeper, a cap over it)
        HotelKit.BevelBox(m, r.V(mid, HeadY + Casing / 2, O + 14), new Vector3(a1 - a0 + 2 * Casing, Casing, 28), 10, Shutter);
        HotelKit.BevelBox(m, r.V(mid, HeadY + Casing + 14, O + 22), new Vector3(a1 - a0 + 2 * Casing + 40, 28, 44), 10, Shutter);
        HotelKit.BevelBox(m, r.V(a0 - Casing / 2, (SillY + HeadY) / 2, O + 12), new Vector3(Casing, HeadY - SillY, 24), 9, Shutter);
        HotelKit.BevelBox(m, r.V(a1 + Casing / 2, (SillY + HeadY) / 2, O + 12), new Vector3(Casing, HeadY - SillY, 24), 9, Shutter);
        // (the sill: tiled, its top through the reveal and out over the splashback, its front edge)
        const float SillO = O + 150;
        var sillPitch = (a1 - a0 + 2 * Casing) / MathF.Round((a1 - a0 + 2 * Casing) / TileSize);
        Mosaic(m, Up, r.V(a0 - Casing, SillY, back), r.V(a1 + Casing, SillY, back), r.V(a0 - Casing, SillY, SillO), 200, sillPitch, (SillO - back) / 2);
        Mosaic(m, outward, r.V(a0 - Casing, SillY - 40, SillO), r.V(a1 + Casing, SillY - 40, SillO), r.V(a0 - Casing, SillY, SillO), 210, sillPitch, 40);
        // (the shutters, folded back against the wall either side, each on its hinge at the casing's outer edge, just proud of it)
        Louvred(m, r, a0 - Casing, -1, O + ShutterOff);
        Louvred(m, r, a1 + Casing, 1, O + ShutterOff);
        // (on the sill: the tomatoes in a row, the cactus, the plant)
        foreach (var a in new[] { -280f, -185f, -90f, 5f }) HotelKit.Orb(m, r.V(a, SillY + 46, O + 70), 46, Tomato, 6, 3);
        Turn(m, r.V(300, SillY, O + 60), new[] { (0f, 0f), (48f, 0f), (60f, 80f), (66f, 90f), (60f, 94f), (0f, 88f) }, 8, Terracotta);
        Turn(m, r.V(300, SillY + 88, O + 60), new[] { (0f, 0f), (40f, 4f), (46f, 60f), (40f, 110f), (24f, 136f), (0f, 142f) }, 8, Cactus);
        Turn(m, r.V(-500, SillY, O + 60), new[] { (0f, 0f), (52f, 0f), (64f, 90f), (70f, 100f), (62f, 104f), (0f, 96f) }, 8, Terracotta);
        var stem = r.V(-500, SillY + 96, O + 60);
        for (var k = 0; k < 7; k++)
        {
            // (its leaves: each a pointed blade up and out from the stem, round it)
            var t = k * MathF.Tau / 7 + 0.3f;
            var outv = r.V(MathF.Cos(t), 0, MathF.Sin(t) * 0.6f);
            var tip = stem + outv * (150 + 30 * (k % 3)) + new Vector3(0, 160 + 50 * (k % 2), 0);
            var side = Vector3.Normalize(Vector3.Cross(tip - stem, Up)) * 34;
            m.Light = Leaf.Light;
            m.Both(new[] { m.P(0, stem + Up * 20), m.P(0, (stem + tip) / 2 + side), m.P(0, tip), m.P(0, (stem + tip) / 2 - side) }, Leaf.Colour);
        }
    }

    // A louvred shutter: its frame and slats, ShutterWide across and the opening's height, hinged at `hinge` along the run, opened back
    // toward the wall on the side `side` (-1 toward a0, 1 toward a1) -- it stands ShutterOpen (radians) off the wall
    private static void Louvred(CarMesh m, Run r, float hinge, int side, float o)
    {
        const int Slats = 16;
        const float Stile = 48;
        var dir = new Vector2(side * MathF.Cos(ShutterOpen), MathF.Sin(ShutterOpen));
        Vector3 At(float along, float y, float off = 0) => r.V(hinge + dir.X * along + off * -dir.Y * side, y, o + 4 + dir.Y * along + off * dir.X * side);
        m.Light = Shutter.Light;
        void Panel(float u0, float u1, float y0, float y1) =>
            m.Both(new[] { m.P(0, At(u0, y0)), m.P(0, At(u1, y0)), m.P(0, At(u1, y1)), m.P(0, At(u0, y1)) }, Shutter.Colour);
        Panel(0, Stile, SillY + 10, HeadY - 10);
        Panel(ShutterWide - Stile, ShutterWide, SillY + 10, HeadY - 10);
        Panel(Stile, ShutterWide - Stile, HeadY - 10 - Stile, HeadY - 10);
        Panel(Stile, ShutterWide - Stile, SillY + 10, SillY + 10 + Stile);
        var span = (HeadY - SillY - 20 - 2 * Stile) / Slats;
        for (var k = 0; k < Slats; k++)
        {
            // (each slat tilted, its upper edge toward the room)
            var y = SillY + 10 + Stile + span * k;
            m.Both(new[] { m.P(0, At(Stile, y + 4, -14)), m.P(0, At(ShutterWide - Stile, y + 4, -14)), m.P(0, At(ShutterWide - Stile, y + span - 4, 14)), m.P(0, At(Stile, y + span - 4, 14)) },
                   k % 2 == 0 ? Shutter.Colour : Shutter.Colour - 1);
        }
    }

    // ---- the table: round, the house's dark wood on a turned pedestal and four feet; on it the enamel coffee pot, the bread in its basket,
    // a cup; over it the teal enamel lamp on its cord
    public static Body BuildTable(byte[] header)
    {
        var m = new CarMesh("the kitchen's table and its lamp", new[] { -1 }) { Limit = Body.RacingLimit };
        const float Top = 705;
        Turn(m, Vector3.Zero + new Vector3(0, 640, 0), new[] { (0f, 0f), (480f, 0f), (515f, 18f), (522f, 40f), (512f, 60f), (488f, 65f), (0f, 65f) }, 20, k => k == 5 ? Wood : WoodDark);
        Turn(m, new Vector3(0, 60, 0), new[] { (0f, 0f), (95f, 0f), (90f, 40f), (60f, 90f), (58f, 300f), (78f, 360f), (62f, 420f), (64f, 540f), (90f, 580f), (0f, 580f) }, 8, Wood);
        foreach (var k in Enumerable.Range(0, 4))
        {
            var t = k * MathF.Tau / 4 + MathF.PI / 4;
            HotelKit.Rod(m, new Vector3(0, 90, 0), new Vector3(380 * MathF.Cos(t), 18, 380 * MathF.Sin(t)), 30, WoodDark, 5);
        }
        CoffeePot(m, new Vector3(-170, Top, 70));
        // (the bread: a wicker basket, a cloth over its edge, two loaves)
        var basket = new Vector3(210, Top, -110);
        Turn(m, basket, new[] { (0f, 0f), (120f, 0f), (150f, 30f), (170f, 90f), (176f, 104f), (160f, 104f), (0f, 90f) }, 10, Wicker);
        HotelKit.Cushion(m, basket + new Vector3(10, 100, 0), new Vector3(170, 18, 150), 4, Cloth, 10, 4);
        HotelKit.Cushion(m, basket + new Vector3(-40, 150, -30), new Vector3(110, 50, 55), 2.4f, Bread, 10, 4);
        HotelKit.Cushion(m, basket + new Vector3(50, 140, 60), new Vector3(95, 42, 50), 2.4f, Bread, 10, 4);
        // (a cup on its saucer)
        var cup = new Vector3(110, Top, 250);
        Turn(m, cup, new[] { (0f, 0f), (80f, 0f), (86f, 10f), (70f, 14f), (0f, 12f) }, 10, Enamel);
        Turn(m, cup + new Vector3(0, 12, 0), new[] { (0f, 0f), (38f, 0f), (52f, 40f), (56f, 82f), (48f, 82f), (0f, 70f) }, 10, Cup);
        HotelKit.Rod(m, cup + new Vector3(52, 70, 0), cup + new Vector3(78, 40, 0), 7, Cup, 4);
        // (the lamp: its cord up into the dark, a brass cap and neck, the teal enamel shade, its rolled brass rim)
        const float Shade = 1150;
        HotelKit.Rod(m, new Vector3(0, Shade + 250, 0), new Vector3(0, 2950, 0), 8, Cord, 4);
        Turn(m, new Vector3(0, Shade, 0), new[] { (236f, 0f), (250f, 10f), (250f, 24f), (236f, 32f), (110f, 168f), (80f, 188f), (56f, 196f), (56f, 232f), (40f, 244f), (14f, 252f), (0f, 262f) }, 14,
             k => k is < 3 or > 5 ? Brass : LampTeal);
        return m.ToBody(header);
    }

    // The coffee pot of the film's first shot: white enamel, dark blue bands at its foot, its shoulder and its lid, its spout up from its
    // belly, its handle, a little farm painted on its front (a green field, a house with a red roof)
    private static void CoffeePot(CarMesh m, Vector3 foot)
    {
        Turn(m, foot, new[] { (0f, 0f), (104f, 0f), (112f, 12f), (115f, 40f), (115f, 70f), (110f, 150f), (98f, 214f), (92f, 230f), (98f, 240f), (90f, 250f), (64f, 280f), (70f, 292f), (60f, 300f), (40f, 318f), (16f, 326f), (18f, 342f), (0f, 352f) }, 12,
             k => k is 2 or 7 or 10 or 11 ? EnamelBlue : Enamel);
        HotelKit.Rod(m, foot + new Vector3(100, 90, 0), foot + new Vector3(170, 190, 0), 22, Enamel, 6);
        HotelKit.Rod(m, foot + new Vector3(170, 190, 0), foot + new Vector3(215, 240, 0), 14, Enamel, 6);
        HotelKit.Rod(m, foot + new Vector3(-100, 225, 0), foot + new Vector3(-175, 215, 0), 13, Enamel, 5);
        HotelKit.Rod(m, foot + new Vector3(-175, 215, 0), foot + new Vector3(-180, 110, 0), 13, Enamel, 5);
        HotelKit.Rod(m, foot + new Vector3(-180, 110, 0), foot + new Vector3(-110, 60, 0), 13, Enamel, 5);
        var front = Vector3.UnitZ;
        Vector3 P(float x, float y) => foot + new Vector3(x, y, MathF.Sqrt(MathF.Max(0, 118 * 118 - x * x)));
        HotelKit.Face(m, Field, front, P(-60, 70), P(60, 70), P(60, 100), P(-60, 92));
        HotelKit.Face(m, Wood, front, P(-10, 95), P(30, 98), P(30, 130), P(-10, 130));
        HotelKit.Face(m, Roof, front, P(-18, 128), P(38, 128), P(10, 150));
    }
}

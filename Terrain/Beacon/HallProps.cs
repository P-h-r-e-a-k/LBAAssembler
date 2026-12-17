using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens' own bodies (HallOfQueens places them; the user, 2026-12-17: "statues of just the heads in glass cases ... a spooky
// corridor for Twinsen to walk through between other areas"), on an entity of the hall's own (CitadelProps.InstallOwn). Each stands on the
// floor at its origin, its front towards +z (an actor's beta 0 looks along +z); a wall piece's back on z 0. In the interiors' palette (RESS
// 42), ramp by ramp: 1 the dark browns (old wood), 2 tan to cream (wax candles), 3 the greys (iron, dust, cobwebs), 4 the reds (velvet),
// 6 the olive-golds (brass, honey wax), 8 the greens and 9 the teal greens (the glow-worms' light, the cases' ghostly glow), 11 the slate
// blue-greys (glass), 12 the blues, 13 the plum-lavender greys (the hall's stone), 14 the warm greys.
//   - the cases (HallProps.cs): CaseTall on the north wall -- a plinth of old wood with a honeycomb of wax on its front and a brass
//     plate, a case of glass in a brass frame on it, a velvet cushion in it, the back of it lit a ghostly green from a cluster of glow-worms
//     under its top, a cornice and a wax crest; CaseLow along the south side, low and glass all round (seen from behind: nothing stands
//     between the camera and him), its floor glowing; CaseGrand the eldest queen's, on a dais against the north wall at the west end, velvet drapes either
//     side of it, a brass crown on its crest;
//   - the doorways' frames inside (BeaconArch: the hall's purple stone's hexagonal pillars and lintel, as Beacon Head's doorway outside;
//     ShrineArch: wax and wicker, as the shrine on the plateau), candelabra (three bodies, their flames' flicker), glow-worm lanterns on
//     the north wall (two bodies, the worms crawling), cobwebs, honey urns, and Stops (boxes with nothing drawn);
//   - the shrine on the plateau's sand and its sign (scene 102);
//   - the queens' heads (HallProps.Queens.cs).
internal static partial class HallProps
{
    private const string What = "the Hall of Queens";
    public const int CaseTall = 1, CaseLow = 2, CaseGrand = 3, BeaconArch = 4, ShrineArch = 5, Candle = 6, Lamp = 9, Web = 11, WebWide = 12,
        Shrine = 13, Sign = 14, Urn = 15, UrnTipped = 16, StopPillar = 17, StopCandle = 18;
    // (the candelabrum's flames: Candle + 0..CandleStates-1; the lantern's worms: Lamp + 0..1)
    public const int CandleStates = 3, LampStates = 2;
    private const int BodyMax = Body.RacingLimit;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a finish's light runs its colour up to light x 9 steps of its ramp: its place in the ramp + that stays within the ramp's 16)
    internal static readonly Finish Wood = new(1 * 16 + 4, 0.8f), WoodDark = new(1 * 16 + 2, 0.7f), WoodPale = new(1 * 16 + 6, 0.9f),
        Brass = new(6 * 16 + 5, 0.9f), BrassDark = new(6 * 16 + 3, 0.8f), Wax = new(6 * 16 + 6, 0.8f), WaxDark = new(6 * 16 + 4, 0.8f),
        Tallow = new(2 * 16 + 7, 0.8f), Iron = new(3 * 16 + 2, 0.5f), Dust = new(3 * 16 + 6, 0.5f), Stone = new(13 * 16 + 4, 0.9f),
        StoneDark = new(13 * 16 + 2, 0.8f), StonePale = new(13 * 16 + 6, 0.9f), Red = new(4 * 16 + 4, 0.9f), RedDark = new(4 * 16 + 2, 0.9f),
        Plum = new(13 * 16 + 3, 0.9f), Wicker = new(1 * 16 + 7, 0.9f), WickerDark = new(1 * 16 + 5, 0.9f), Rope = new(2 * 16 + 5, 0.8f),
        Gold = new(6 * 16 + 6, 0.9f);
    // glowing things, drawn as they are: the glow-worms' greens, their hearts; the flames; the glass's glints; the dark of a doorway
    internal const int GlowWorm = 8 * 16 + 12, GlowWormBright = 8 * 16 + 14, GlowWormDim = 8 * 16 + 9, Ghost = 9 * 16 + 5, GhostDim = 9 * 16 + 3,
        GhostDeep = 9 * 16 + 1, Flame = 15 * 16 + 5, FlameOuter = 15 * 16 + 2, FlameCore = 2 * 16 + 15, Glint = 11 * 16 + 14, GlintDim = 11 * 16 + 11,
        Dark = 0;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (CaseTall, "the Hall of Queens' case on the north wall", h => BuildCase(h, false)),
            (CaseLow, "the Hall of Queens' low case on the south side", BuildLowCase),
            (CaseGrand, "the eldest queen's case on its dais", h => BuildCase(h, true)),
            (BeaconArch, "the Hall of Queens' doorway to Beacon Head, inside", BuildBeaconArch),
            (ShrineArch, "the Hall of Queens' doorway up to the shrine, inside", BuildShrineArch),
            (Web, "a cobweb", h => BuildWeb(h, 700, 9)),
            (WebWide, "a wide cobweb", h => BuildWeb(h, 1100, 11)),
            (Shrine, "the shrine of the Hall of Queens on the plateau", BuildShrine),
            (Sign, "the shrine's sign", BuildSign),
            (Urn, "a honey urn", h => BuildUrn(h, false)),
            (UrnTipped, "a honey urn on its side", h => BuildUrn(h, true)),
            (StopPillar, "a pillar's stop", BuildStop),
            (StopCandle, "a candelabrum's stop", BuildStop),
        }
        .Concat(Enumerable.Range(0, CandleStates).Select(k => (Candle + k, $"a candelabrum, its flames {k}", (Func<byte[], Body>)(h => BuildCandle(h, k)))))
        .Concat(Enumerable.Range(0, LampStates).Select(k => (Lamp + k, $"a glow-worm lantern, its worms {k}", (Func<byte[], Body>)(h => BuildLamp(h, k)))))
        .Concat(QueenBodies)
        .Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;
    // (the entity, if this build has it already: nothing made)
    public static int Have(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly: true).Entity;

    // The boxes they stand in, in the room's axes as they are placed (the engine never turns a box with its actor): the cases square
    // enough to be placed facing south or north; the eldest's facing south, its dais and its drapes; the arches a speck out of reach (backdrops:
    // Stops at their pillars); the heads a little one (nobody reaches them through the glass)
    public static short[]? Box(int generic) => generic switch
    {
        CaseTall => new short[] { -480, 0, -340, 480, 1800, 340 },
        CaseLow => new short[] { -470, 0, -330, 470, 760, 330 },
        CaseGrand => new short[] { -960, 0, -690, 960, 2300, 750 },
        Shrine => new short[] { -820, 0, -950, 820, 2700, 950 },   // (placed facing east: its depth along x)
        Sign => new short[] { -110, 0, -110, 110, 1500, 110 },
        Urn => new short[] { -170, 0, -170, 170, 420, 170 },
        UrnTipped => new short[] { -260, 0, -260, 260, 260, 260 },
        StopPillar => new short[] { -200, 0, -200, 200, 2400, 200 },
        StopCandle => new short[] { -180, 0, -180, 180, 1500, 180 },
        >= Candle and < Candle + CandleStates => new short[] { -180, 0, -180, 180, 1500, 180 },
        >= QueenFirst and <= QueenLast => new short[] { -160, 0, -160, 160, 420, 160 },
        // (the doorways, the lanterns and the cobwebs stop nobody: each a speck of a box high over the floor, where a body with none
        // would get a square one round all of it -- the doorway's across its own gap)
        BeaconArch or ShrineArch or Web or WebWide or >= Lamp and < Lamp + LampStates => new short[] { -10, 2900, -10, 10, 2910, 10 },
        _ => null,
    };

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = BodyMax };

    // ---- small helpers
    // a regular polygon's outline (anticlockwise), a flat side at the bottom when `flatBottom`
    internal static Vector2[] Polygon(float r, int n, bool flatBottom = true) =>
        Enumerable.Range(0, n).Select(k => { var a = -MathF.PI / 2 + (k + (flatBottom ? 0.5f : 0)) * MathF.Tau / n; return new Vector2(r * MathF.Cos(a), r * MathF.Sin(a)); }).ToArray();

    // a ball of faces drawn in their colours as they are (a glow-worm, a flame's heart, a glowing eye)
    internal static void UnlitOrb(CarMesh m, Vector3 c, float r, int colour, int n = 6, int rings = 3, float tall = 1)
    {
        var top = m.P(0, c + Y * r * tall);
        var bottom = m.P(0, c - Y * r * tall);
        var loops = Enumerable.Range(1, rings - 1).Select(k =>
        {
            var t = MathF.PI * k / rings;
            return m.Loop(0, c + Y * (r * tall * MathF.Cos(t)), X * (r * MathF.Sin(t)), Z * (r * MathF.Sin(t)), n);
        }).ToArray();
        m.Cap(loops[0], top, colour, c, unlit: true);
        for (var k = 0; k + 1 < loops.Length; k++)
            for (var j = 0; j < n; j++) m.Out(new[] { loops[k][j], loops[k][(j + 1) % n], loops[k + 1][(j + 1) % n], loops[k + 1][j] }, colour, c, unlit: true);
        m.Cap(loops[^1], bottom, colour, c, unlit: true);
    }

    // a flame: a teardrop of unlit faces, its outer colour round a pale heart, leaning `lean` (x) and `height` tall over `foot`
    internal static void FlameAt(CarMesh m, Vector3 foot, float height, float lean, float width = 1)
    {
        var w = 26 * width;
        var tip = m.P(0, foot + V(lean, height, lean * 0.3f));
        var ring = m.Loop(0, foot + V(lean * 0.25f, height * 0.3f, 0), X * w, Z * w, 5);
        var root = m.P(0, foot);
        m.Cap(ring, tip, FlameOuter, foot + V(lean * 0.25f, height * 0.3f, 0), unlit: true);
        m.Cap(ring, root, Flame, foot + V(lean * 0.25f, height * 0.3f, 0), unlit: true);
        UnlitOrb(m, foot + V(lean * 0.2f, height * 0.28f, 0), w * 0.55f, FlameCore, 4, 2, 1.6f);
    }

    // a strand: a thin ribbon turned to face the camera (which looks from the south-east, above) -- polygons, never a line (OpenGL draws a
    // body's lines over everything): a cobweb's thread, a cage's wire
    private static readonly Vector3 View = Vector3.Normalize(new Vector3(1, 0.9f, 1));
    internal static void Strand(CarMesh m, Vector3 a, Vector3 b, float thick, int colour)
    {
        var d = b - a;
        if (d.LengthSquared() < 1) return;
        var axis = Vector3.Normalize(d);
        var across = Vector3.Cross(axis, View);
        if (across.LengthSquared() < 1e-4f) across = Vector3.Cross(axis, X);
        var u = Vector3.Normalize(across) * thick;
        m.Both(new[] { m.P(0, a + u), m.P(0, b + u), m.P(0, b - u), m.P(0, a - u) }, colour);
    }

    // glints on a pane of glass: two thin streaks across its upper corner, drawn as they are; the plane through `o`, across `u`, up `v`
    internal static void Glints(CarMesh m, Vector3 o, Vector3 u, Vector3 v, Vector3 normal, float w, float h)
    {
        void Streak(float a, float b, float thick, int colour)
        {
            var p0 = o + u * (w * a) + v * (h * 0.95f);
            var p1 = o + u * (w * b) + v * (h * 0.45f);
            HotelKit.Unlit(m, colour, normal, p0, p0 + u * thick, p1 + u * thick, p1);
        }
        Streak(0.18f, 0.42f, 22, Glint);
        Streak(0.30f, 0.54f, 10, GlintDim);
        Streak(0.70f, 0.82f, 8, GlintDim);
    }

    // a cluster of glow-worms: little curled bodies of glowing beads, a bright one at the middle
    internal static void Worms(CarMesh m, Vector3 c, float spread, int count, int seed, int colour = GlowWorm)
    {
        var rng = new Random(seed);
        UnlitOrb(m, c, spread * 0.28f, GlowWormBright, 5, 3);
        for (var k = 0; k < count; k++)
        {
            var a = k * MathF.Tau / count + (float)rng.NextDouble() * 0.6f;
            var p = c + V(MathF.Cos(a) * spread * 0.55f, ((float)rng.NextDouble() - 0.5f) * spread * 0.5f, MathF.Sin(a) * spread * 0.55f);
            for (var s = 0; s < 3; s++)
                UnlitOrb(m, p + V(MathF.Cos(a + s * 0.9f) * spread * 0.12f * s, s * spread * 0.06f, MathF.Sin(a + s * 0.9f) * spread * 0.12f * s), spread * (0.13f - s * 0.025f), s == 0 ? colour : GlowWormDim, 4, 2);
        }
    }

    // ---- the cases
    // A case on its plinth, its middle at the origin, its glass front towards +z (the head's actor stands on its cushion, CushionTop over
    // the floor); the grand one bigger, on a dais, drapes either side
    public const int CushionTop = 830, GrandCushionTop = 1080, LowCushionTop = 300;
    private static Body BuildCase(byte[] header, bool grand)
    {
        var m = Mesh(grand ? "the eldest queen's case" : "a queen's case");
        float s = grand ? 1.2f : 1f;
        float hw = 440 * s, hd = 300 * s;                       // the case's half width and half depth
        float baseY = grand ? 140 : 0;                            // (the dais under the grand one)
        float plinthTop = baseY + (grand ? 820 : 700);
        float floor = plinthTop + 20, top = floor + (grand ? 1180 : 920);
        if (grand)
        {
            // the dais: a broad step of the hall's stone, its edge worn round
            HotelKit.BevelBox(m, V(0, 70, 30), V(1360, 140, 1440), 30, StoneDark, Stone);
        }
        // the plinth: old wood on a stone foot, a moulding round its top
        HotelKit.BevelBox(m, V(0, baseY + 40, 0), V(hw * 2 + 80, 80, hd * 2 + 80), 18, StoneDark, Stone);
        HotelKit.BevelBox(m, V(0, baseY + 80 + (plinthTop - baseY - 120) / 2, 0), V(hw * 2, plinthTop - baseY - 120, hd * 2), 26, Wood, WoodPale);
        HotelKit.BevelBox(m, V(0, plinthTop - 20, 0), V(hw * 2 + 50, 40, hd * 2 + 50), 12, WoodDark, Wood);
        // its front: a honeycomb of wax (three hexagons, the middle one a little proud), a brass plate under it
        var front = hd + 1;
        var mid = baseY + 80 + (plinthTop - baseY - 120) * 0.58f;
        foreach (var (dx, dy, r, proud) in new[] { (0f, 0f, 120f * s, 34f), (-200f * s, -60f * s, 90f * s, 22f), (200f * s, -60f * s, 90f * s, 22f) })
            ModelKit.Plate(m, Polygon(r, 6, false), V(dx, mid + dy, front), X, Y, 0, proud, 10, Wax, WaxDark, smooth: false, back: false);
        HotelKit.BevelBox(m, V(0, baseY + 170, hd + 6), V(260 * s, 70, 14), 4, Brass, Gold);
        if (grand)
        {
            // (the eldest's: a crown in brass on the middle hexagon)
            var crown = new[] { new Vector2(-70, 0), new Vector2(70, 0), new Vector2(70, 45), new Vector2(45, 75), new Vector2(28, 45), new Vector2(0, 85),
                new Vector2(-28, 45), new Vector2(-45, 75), new Vector2(-70, 45) };
            ModelKit.Plate(m, crown, V(0, mid - 40, front + 34), X, Y, 0, 14, 4, Gold, Brass, smooth: false, back: false);
        }

        // the case: its floor, four brass posts, the frame at the top, the cornice, a crest on it
        HotelKit.HardBox(m, V(0, floor - 10, 0), V(hw * 2, 20, hd * 2), BrassDark, Plum);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                ModelKit.Beam(m, V(sx * (hw - 18), floor, sz * (hd - 18)), V(sx * (hw - 18), top, sz * (hd - 18)), X, 36, 36, 8, Brass);
        HotelKit.BevelBox(m, V(0, top + 25, 0), V(hw * 2 + 10, 50, hd * 2 + 10), 10, BrassDark, Brass);
        HotelKit.BevelBox(m, V(0, top + 90, 0), V(hw * 2 + 70, 80, hd * 2 + 70), 22, Wood, WoodPale);
        // (dust on the cornice's top: a few pale patches)
        var rng = new Random(grand ? 77 : 31);
        for (var k = 0; k < 5; k++)
        {
            float px = ((float)rng.NextDouble() - 0.5f) * hw * 1.6f, pz = ((float)rng.NextDouble() - 0.5f) * hd * 1.4f, r = 40 + (float)rng.NextDouble() * 50;
            HotelKit.Face(m, Dust, Y, V(px - r, top + 131, pz - r * 0.6f), V(px + r, top + 131, pz - r * 0.6f), V(px + r * 0.7f, top + 131, pz + r * 0.6f), V(px - r * 0.8f, top + 131, pz + r * 0.5f));
        }
        // the crest: a hexagon of wax standing on the cornice's front, a brass crown on it
        var crestY = top + 130;
        ModelKit.Plate(m, Polygon(150 * s, 6, true).Select(p => p + new Vector2(0, 150 * s)).ToArray(), V(0, crestY, hd + 20), X, Y, -30, 10, 12, Wax, WaxDark, smooth: false);
        var little = new[] { new Vector2(-80, 0), new Vector2(80, 0), new Vector2(80, 55), new Vector2(50, 90), new Vector2(30, 55), new Vector2(0, 105),
            new Vector2(-30, 55), new Vector2(-50, 90), new Vector2(-80, 55) }.Select(p => p * s + new Vector2(0, 95 * s)).ToArray();
        ModelKit.Plate(m, little, V(0, crestY, hd + 30), X, Y, 0, 16, 5, Gold, Brass, smooth: false, back: false);
        HotelKit.Orb(m, V(0, crestY + 225 * s, hd + 48), 18 * s, new Finish(4 * 16 + 6, 0.8f), 6, 3);

        // inside: the back lit a ghostly green, strongest low behind the cushion; the glow-worms that light it under the top
        float bz = -hd + 30, bx = hw - 30;
        var bands = 6;
        for (var k = 0; k < bands; k++)
        {
            float y0 = floor + (top - floor) * k / bands, y1 = floor + (top - floor) * (k + 1) / bands;
            var colour = k switch { 0 => Ghost, 1 => Ghost - 1, 2 => GhostDim, 3 => GhostDim - 1, _ => GhostDeep };
            HotelKit.Unlit(m, colour, Z, V(-bx, y0, bz), V(bx, y0, bz), V(bx, y1, bz), V(-bx, y1, bz));
        }
        // (the sides inside, dark velvet: lit faintly)
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.Face(m, new Finish(13 * 16 + 1, 0.3f), -X * sx, V(sx * bx, floor, bz), V(sx * bx, floor, bz + 120), V(sx * bx, top, bz + 120), V(sx * bx, top, bz));
        Worms(m, V(0, top - 70, bz + 120), 110 * s, 5, grand ? 11 : 5);
        // the velvet cushion, its tassels at the corners
        var cushionTop = grand ? GrandCushionTop : CushionTop;
        var velvet = grand ? new Finish(13 * 16 + 3, 1f) : Red;
        HotelKit.Cushion(m, V(0, (floor + cushionTop) / 2f, 20), V(240 * s, (cushionTop - floor) / 2f, 200 * s), 3.2f, velvet, 14, 6);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                var c = V(sx * 225 * s, (floor + cushionTop) / 2f, 20 + sz * 185 * s);
                HotelKit.Orb(m, c, 18, Gold, 5, 3);
                HotelKit.Turned(m, c - Y * 70, new (float, float)[] { (0, 0), (20, 6), (12, 50), (0, 60) }, 5, Gold);
            }

        // the glass: glints on its front and on its east side (the camera's sides), the edges of the panes thin brass
        Glints(m, V(-hw + 30, floor + 40, hd - 16), X, Y, Z, hw * 2 - 60, top - floor - 80);
        Glints(m, V(hw - 16, floor + 40, hd - 30), -Z, Y, X, hd * 2 - 60, top - floor - 80);
        // a cobweb across the case's top back corner, from the cornice to the wall behind it
        if (!grand) CornerWeb(m, V(hw + 20, top + 120, -hd - 20), V(-1, 0, 0), V(0, 1, 0), 380, 6);
        else
        {
            CornerWeb(m, V(-hw - 30, top + 130, -hd - 20), V(1, 0, 0), V(0, 1, 0), 520, 7);
            // the drapes either side, from a rod over the case, tied back to its sides
            var rodY = top + 330;
            HotelKit.Rod(m, V(-hw - 420, rodY, -hd + 40), V(hw + 420, rodY, -hd + 40), 22, Brass, 6);
            foreach (var sx in new[] { -1f, 1f })
            {
                HotelKit.Orb(m, V(sx * (hw + 440), rodY, -hd + 40), 40, Gold, 6, 3);
                var a = V(sx * (hw + 380), rodY - 20, -hd + 70);
                var b = V(sx * (hw + 60), rodY - 20, -hd + 70);
                HotelKit.Drape(m, a, b, rodY - 20 - baseY - 140, 4, 60, Z, RedDark, new[] { 1f, 0.7f, 0.45f, 0.6f, 0.75f }, 0, 4);
                // (the tie-back's cord: a gold band round the drape's waist)
                HotelKit.Orb(m, V(sx * (hw + 300), baseY + 900, -hd + 120), 34, Gold, 6, 3);
            }
        }
        return m.ToBody(header);
    }

    // a cobweb in a corner: from `corner` its threads fan out between the directions `a` and `b` (a quarter turn), `size` long; a few
    // threads round them, and a grey see-through sheet where they are thickest
    internal static void CornerWeb(CarMesh m, Vector3 corner, Vector3 a, Vector3 b, float size, int spokes)
    {
        a = Vector3.Normalize(a); b = Vector3.Normalize(b);
        var tips = Enumerable.Range(0, spokes).Select(k =>
        {
            var t = (k + 0.5f) / spokes;
            var dir = Vector3.Normalize(a * MathF.Cos(t * MathF.PI / 2) + b * MathF.Sin(t * MathF.PI / 2));
            return corner + dir * size * (0.85f + 0.15f * MathF.Sin(k * 2.3f));
        }).ToArray();
        foreach (var tip in tips) Strand(m, corner, tip, 3, 3 * 16 + 11);
        foreach (var ring in new[] { 0.4f, 0.78f })
            for (var k = 0; k + 1 < tips.Length; k++)
                Strand(m, corner + (tips[k] - corner) * ring, corner + (tips[k + 1] - corner) * ring, 2, 3 * 16 + 10);
        // the sheet: the inner part, see-through grey
        for (var k = 0; k + 1 < tips.Length; k++)
        {
            var hs = new[] { m.P(0, corner), m.P(0, corner + (tips[k] - corner) * 0.45f), m.P(0, corner + (tips[k + 1] - corner) * 0.45f) };
            m.Both(hs, 3 * 16 + 12, CarMesh.SeeThrough);
        }
    }

    // A low case for the south side: glass all round on a low plinth (seen from behind and above: its back as finished as its front), the
    // cushion low, the case's floor glowing green under it
    private static Body BuildLowCase(byte[] header)
    {
        var m = Mesh("a queen's low case");
        float hw = 430, hd = 290, plinthTop = 190, floor = plinthTop + 12, top = 730;
        HotelKit.BevelBox(m, V(0, 30, 0), V(hw * 2 + 70, 60, hd * 2 + 70), 16, StoneDark, Stone);
        HotelKit.BevelBox(m, V(0, 60 + (plinthTop - 90) / 2, 0), V(hw * 2, plinthTop - 90, hd * 2), 20, Wood, WoodPale);
        HotelKit.BevelBox(m, V(0, plinthTop - 15, 0), V(hw * 2 + 40, 30, hd * 2 + 40), 10, WoodDark, Wood);
        // a honeycomb on each long side, a brass plate on the side towards the hall (its front, +z)
        foreach (var sz in new[] { -1f, 1f })
        {
            var u = sz > 0 ? X : -X;
            foreach (var dx in new[] { -220f, 0f, 220f })
                ModelKit.Plate(m, Polygon(dx == 0 ? 55f : 45f, 6, false), V(sz * dx, 115, sz * (hd + 1)), u, Y, 0, 16, 6, Wax, WaxDark, smooth: false, back: false);
        }
        // the floor glowing: unlit greens, brightest under the cushion
        HotelKit.Unlit(m, GhostDeep, Y, V(-hw + 30, floor, -hd + 30), V(hw - 30, floor, -hd + 30), V(hw - 30, floor, hd - 30), V(-hw + 30, floor, hd - 30));
        HotelKit.Unlit(m, GhostDim, Y, V(-260, floor + 2, -200), V(260, floor + 2, -200), V(260, floor + 2, 200), V(-260, floor + 2, 200));
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                ModelKit.Beam(m, V(sx * (hw - 16), floor, sz * (hd - 16)), V(sx * (hw - 16), top, sz * (hd - 16)), X, 32, 32, 7, Brass);
        // the top: a brass frame round a pane of glass (see-through: its blue-grey over what is under it)
        foreach (var sz in new[] { -1f, 1f })
            ModelKit.Beam(m, V(-hw, top + 15, sz * (hd - 16)), V(hw, top + 15, sz * (hd - 16)), Y, 32, 30, 7, BrassDark);
        foreach (var sx in new[] { -1f, 1f })
            ModelKit.Beam(m, V(sx * (hw - 16), top + 15, -hd), V(sx * (hw - 16), top + 15, hd), Y, 32, 30, 7, BrassDark);
        // a little glow-worm lamp hung under the top, over the head's crown
        Worms(m, V(0, top - 40, -hd + 70), 70, 4, 9);
        // the cushion
        HotelKit.Cushion(m, V(0, (floor + LowCushionTop) / 2f, 0), V(220, (LowCushionTop - floor) / 2f, 180), 3.2f, new Finish(12 * 16 + 3, 1f), 14, 5);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                HotelKit.Orb(m, V(sx * 205, (floor + LowCushionTop) / 2f, sz * 165), 16, Gold, 5, 3);
        // the glass's glints: on both long sides and the east end (the camera sees its back, +z placed facing north, and its east side)
        Glints(m, V(-hw + 30, floor + 20, hd - 14), X, Y, Z, hw * 2 - 60, top - floor - 40);
        Glints(m, V(hw - 30, floor + 20, -hd + 14), -X, Y, -Z, hw * 2 - 60, top - floor - 40);
        Glints(m, V(hw - 14, floor + 20, hd - 30), -Z, Y, X, hd * 2 - 60, top - floor - 40);
        Glints(m, V(-hw + 14, floor + 20, -hd + 30), Z, Y, -X, hd * 2 - 60, top - floor - 40);
        return m.ToBody(header);
    }

    // ---- the doorways inside
    // Beacon Head's: in the west wall (the body faces +z, placed turned to face east), the gap between its pillars DoorHalf either side
    // of the origin -- two hexagonal pillars of the hall's purple stone, a lintel on them with a crown of brass on its face, the dark
    // beyond (the gap is the grid's: nothing behind it), a pale lantern on each pillar, cobwebs in the top corners
    public const int DoorHalf = 512, ArchHeight = 2304;
    private static Body BuildBeaconArch(byte[] header)
    {
        var m = Mesh("the Hall of Queens' doorway to Beacon Head");
        foreach (var sx in new[] { -1f, 1f })
        {
            var at = V(sx * (DoorHalf + 190), 0, 160);
            HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (230, 0), (230, 150), (180, 220), (160, 260), (160, 2060), (180, 2100), (240, 2180), (240, 2300) }, 6,
                k => k is 0 or 1 or 5 or 6 ? StoneDark : Stone);
            // (a pale lantern on an iron bracket out of the pillar's front)
            var lamp = at + V(0, 1650, 230);
            ModelKit.Beam(m, at + V(0, 1650, 120), lamp, Y, 28, 28, 0, Iron);
            UnlitOrb(m, lamp - Y * 80, 70, 13 * 16 + 13, 6, 3);
            ModelKit.Beam(m, lamp, lamp - Y * 160, X, 16, 16, 0, Iron);
            HotelKit.Turned(m, lamp - Y * 170, new (float, float)[] { (0, 0), (60, 10), (40, 30), (0, 40) }, 6, Iron);
        }
        // the lintel
        HotelKit.BevelBox(m, V(0, 2420, 150), V((DoorHalf + 440) * 2, 240, 360), 26, StoneDark, Stone);
        var crown = new[] { new Vector2(-260, 0), new Vector2(260, 0), new Vector2(260, 150), new Vector2(180, 250), new Vector2(105, 150), new Vector2(0, 290),
            new Vector2(-105, 150), new Vector2(-180, 250), new Vector2(-260, 150) };
        ModelKit.Plate(m, crown, V(0, 2330, 331), X, Y, 0, 30, 8, Gold, Brass, smooth: false, back: false);
        foreach (var cx in new[] { -180f, 0f, 180f }) HotelKit.Orb(m, V(cx, 2330 + (cx == 0 ? 290 : 250), 345), 26, new Finish(4 * 16 + 6, 0.8f), 6, 3);
        // the reveal: the gap's sides and its soffit, dim stone going into the dark
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.Face(m, StoneDark with { Light = 0.3f }, -X * sx, V(sx * DoorHalf, 0, -10), V(sx * DoorHalf, 0, 120), V(sx * DoorHalf, 2300, 120), V(sx * DoorHalf, 2300, -10));
        HotelKit.Face(m, StoneDark with { Light = 0.2f }, -Y, V(-DoorHalf, 2300, -10), V(DoorHalf, 2300, -10), V(DoorHalf, 2300, 120), V(-DoorHalf, 2300, 120));
        HotelKit.Unlit(m, Dark, Z, V(-DoorHalf, 0, -20), V(DoorHalf, 0, -20), V(DoorHalf, 2300, -20), V(-DoorHalf, 2300, -20));
        foreach (var sx in new[] { -1f, 1f }) CornerWeb(m, V(sx * DoorHalf, 2300, 100), V(-sx, 0, 0), V(0, -1, 0), 360, 6);
        return m.ToBody(header);
    }

    // The shrine's: at the top of the stairs, in the north wall (facing +z), the gap DoorHalf either side -- wicker posts and an arch of
    // woven wicker over it, honeycomb wax piled at their feet, a queen's crest over the arch, the dark beyond
    private static Body BuildShrineArch(byte[] header)
    {
        var m = Mesh("the Hall of Queens' doorway up to the shrine");
        var w = DoorHalf + 70f;
        // the arch: a band of wicker round a half circle over the posts, its weave in two shades
        const int Segments = 12;
        float spring = 1650, radius = w;
        var outer = new List<Vector3>(); var inner = new List<Vector3>();
        for (var i = 0; i <= Segments; i++)
        {
            var a = MathF.PI * i / Segments;
            outer.Add(V(MathF.Cos(a) * (radius + 140), spring + MathF.Sin(a) * (radius + 140), 0));
            inner.Add(V(MathF.Cos(a) * radius, spring + MathF.Sin(a) * radius, 0));
        }
        for (var i = 0; i < Segments; i++)
        {
            var f = i % 2 == 0 ? Wicker : WickerDark;
            HotelKit.Face(m, f, Z, inner[i] + Z * 120, outer[i] + Z * 120, outer[i + 1] + Z * 120, inner[i + 1] + Z * 120);
            var mid = (outer[i] + outer[i + 1]) / 2;
            HotelKit.Face(m, i % 2 == 0 ? WickerDark : Wicker, Vector3.Normalize(mid - V(0, spring, 0)), outer[i], outer[i + 1], outer[i + 1] + Z * 120, outer[i] + Z * 120);
            HotelKit.Face(m, WickerDark with { Light = 0.4f }, -Vector3.Normalize((inner[i] + inner[i + 1]) / 2 - V(0, spring, 0)), inner[i], inner[i + 1], inner[i + 1] + Z * 120, inner[i] + Z * 120);
        }
        // the posts: bundles of wicker rods, bound with rope
        foreach (var sx in new[] { -1f, 1f })
        {
            for (var k = 0; k < 3; k++)
            {
                var off = V(sx * (w + 40 + k * 40), 0, 40 + (k % 2) * 40);
                HotelKit.Lathe(m, off, Y, X, Z, new (float, float)[] { (0, 0), (34, 0), (34, spring), (0, spring) }, 5, _ => k == 1 ? WickerDark : Wicker);
            }
            foreach (var by in new[] { 350f, 1200f })
                HotelKit.Lathe(m, V(sx * (w + 80), by, 60), Y, X, Z, new (float, float)[] { (110, 0), (110, 60) }, 6, _ => Rope);
            // honeycomb wax piled at its foot, a candle stuck in it
            for (var k = 0; k < 4; k++)
                ModelKit.Plate(m, Polygon(70, 6, false), V(sx * (w + 60 + (k % 2) * 110), 80 + (k / 2) * 115, 170), X, Y, -60, 0, 10, k % 2 == 0 ? Wax : WaxDark, WaxDark, smooth: false);
            HotelKit.Turned(m, V(sx * (w + 120), 300, 200), new (float, float)[] { (0, 0), (30, 0), (30, 160), (24, 175), (0, 175) }, 6, Tallow);
            FlameAt(m, V(sx * (w + 120), 475, 200), 90, sx * 6);
        }
        // the crest over the arch: a hexagon of wax, a crown on it
        var top = spring + radius + 140;
        ModelKit.Plate(m, Polygon(170, 6, false), V(0, top + 110, 150), X, Y, -40, 10, 12, Wax, WaxDark, smooth: false);
        var crown = new[] { new Vector2(-95, 0), new Vector2(95, 0), new Vector2(95, 60), new Vector2(60, 100), new Vector2(35, 60), new Vector2(0, 115),
            new Vector2(-35, 60), new Vector2(-60, 100), new Vector2(-95, 60) }.Select(p => p + new Vector2(0, -55)).ToArray();
        ModelKit.Plate(m, crown, V(0, top + 110, 161), X, Y, 0, 14, 5, Gold, Brass, smooth: false, back: false);
        // the dark beyond: the gap's back, and its reveal
        HotelKit.Unlit(m, Dark, Z, V(-DoorHalf, 0, -20), V(DoorHalf, 0, -20), V(DoorHalf, spring + radius, -20), V(-DoorHalf, spring + radius, -20));
        CornerWeb(m, V(-DoorHalf, spring + 60, 60), V(1, 0, 0), V(0, -1, 0), 300, 5);
        return m.ToBody(header);
    }

    // ---- a candelabrum: an iron stand on three feet, a dish of wax drips, three candles burning down to no one length; `state` its flames'
    // flicker (each a little taller or shorter, leaning another way)
    private static Body BuildCandle(byte[] header, int state)
    {
        var m = Mesh("a candelabrum");
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.5f;
            var foot = V(MathF.Cos(a) * 170, 0, MathF.Sin(a) * 170);
            ModelKit.Tube(m, new[] { foot + Y * 30, V(MathF.Cos(a) * 110, 90, MathF.Sin(a) * 110), V(MathF.Cos(a) * 40, 170, MathF.Sin(a) * 40) }, 16, 5, Iron);
            HotelKit.Orb(m, foot + Y * 18, 24, Iron, 5, 3);
        }
        HotelKit.Turned(m, V(0, 150, 0), new (float, float)[] { (0, 0), (40, 0), (28, 60), (22, 400), (34, 430), (22, 460), (20, 1000), (32, 1030), (22, 1060), (0, 1060) }, 6, Iron);
        // the arms and the dish
        HotelKit.Turned(m, V(0, 1180, 0), new (float, float)[] { (0, 0), (30, 0), (150, 30), (170, 60), (160, 70), (0, 70) }, 8, Iron);
        foreach (var k in new[] { -1, 0, 1 })
        {
            var at = V(k * 120, 1250, k == 0 ? 0 : 20);
            var tall = k switch { -1 => 150f, 0 => 230f, _ => 95f };
            HotelKit.Turned(m, at, new (float, float)[] { (0, 0), (32, 0), (32, tall), (26, tall + 14), (0, tall + 14) }, 6, Tallow);
            // drips of wax down its side and over the dish's edge
            HotelKit.Orb(m, at + V(28, tall * 0.6f, 10), 12, Tallow, 4, 3, 2);
            HotelKit.Orb(m, at + V(-20, tall * 0.3f, 22), 10, Tallow, 4, 3, 2.5f);
            var flick = (state * 3 + k + 3) % 3;
            FlameAt(m, at + Y * (tall + 14), 95 + flick * 28, (flick - 1) * 14 + k * 4, 1 + flick * 0.1f);
        }
        HotelKit.Orb(m, V(150, 1205, 40), 22, Tallow, 5, 3, 1.4f);
        HotelKit.Orb(m, V(-120, 1205, -70), 18, Tallow, 5, 3, 1.2f);
        // (a web from the stand to the floor: little, dusty)
        CornerWeb(m, V(0, 520, 0), V(1, -1, 0.3f), V(-0.2f, -1, 1), 300, 4);
        return m.ToBody(header);
    }

    // ---- a glow-worm lantern on the north wall: an iron bracket out of the wall (its back on z 0), a cage of six bars under a cap, the
    // glow-worms in it -- `state` where they have crawled to, and how bright; the origin on the floor under it
    public const int LampHeight = 2100;
    private static Body BuildLamp(byte[] header, int state)
    {
        var m = Mesh("a glow-worm lantern");
        var c = V(0, LampHeight, 330);
        // the bracket: a plate on the wall, an arm out and a curl under it
        HotelKit.BevelBox(m, V(0, LampHeight + 160, 15), V(130, 260, 30), 8, Iron);
        ModelKit.Tube(m, new[] { V(0, LampHeight + 250, 30), V(0, LampHeight + 300, 180), V(0, LampHeight + 270, 330) }, 16, 5, Iron);
        ModelKit.Tube(m, new[] { V(0, LampHeight + 70, 30), V(0, LampHeight + 90, 140), V(0, LampHeight + 170, 200), V(0, LampHeight + 240, 160) }, 11, 5, Iron);
        // the cap and the cage's foot
        HotelKit.Turned(m, c + Y * 160, new (float, float)[] { (0, 0), (130, 0), (100, 40), (30, 90), (14, 120), (0, 120) }, 6, Iron);
        HotelKit.Turned(m, c - Y * 170, new (float, float)[] { (0, 0), (110, 0), (120, 25), (0, 25) }, 6, Iron);
        for (var k = 0; k < 6; k++)
        {
            var a = k * MathF.Tau / 6;
            Strand(m, c + V(MathF.Cos(a) * 112, -150, MathF.Sin(a) * 112), c + V(MathF.Cos(a) * 112, 160, MathF.Sin(a) * 112), 8, 3 * 16 + 3);
        }
        // the worms: a cluster on the cage's floor and some on its bars
        Worms(m, c + V(0, -110 + state * 25, 0), 120, 5 + state, 21 + state * 7, state == 0 ? GlowWorm : GlowWorm - 1);
        var rng = new Random(40 + state);
        for (var k = 0; k < 3; k++)
        {
            var a = (float)rng.NextDouble() * MathF.Tau;
            UnlitOrb(m, c + V(MathF.Cos(a) * 112, -40 + (float)rng.NextDouble() * 160, MathF.Sin(a) * 112), 20, GlowWorm, 4, 2);
        }
        return m.ToBody(header);
    }

    // ---- a cobweb by itself (hung in a corner: its corner at the origin, fanning down and out along +x and -y, a little towards +z)
    private static Body BuildWeb(byte[] header, float size, int spokes)
    {
        var m = Mesh("a cobweb");
        CornerWeb(m, V(0, 0, 20), V(1, 0, 0.15f), V(0, -1, 0.1f), size, spokes);
        // (a dangling strand or two, and a fat spider of no harm)
        Strand(m, V(size * 0.5f, -size * 0.32f, 40), V(size * 0.52f, -size * 0.75f, 40), 2, 3 * 16 + 9);
        HotelKit.Orb(m, V(size * 0.52f, -size * 0.75f - 18, 40), 22, new Finish(3 * 16 + 1, 0.4f), 6, 3, 1.2f);
        return m.ToBody(header);
    }

    // ---- a honey urn: a bellied jar of glazed amber with a lid, cracked wax down its side; tipped, it lies on its side, its honey spilt
    private static Body BuildUrn(byte[] header, bool tipped)
    {
        var m = Mesh("a honey urn");
        var profile = new (float, float)[] { (0, 0), (90, 0), (130, 50), (165, 160), (150, 270), (95, 330), (100, 360), (0, 360) };
        if (!tipped)
        {
            HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, profile, 10, k => k < 3 ? new Finish(6 * 16 + 4, 0.9f) : new Finish(6 * 16 + 5, 0.9f));
            HotelKit.Turned(m, V(0, 360, 0), new (float, float)[] { (0, 0), (105, 0), (90, 30), (25, 50), (30, 70), (0, 80) }, 8, WaxDark);
            // the wax run down its side
            ModelKit.Tube(m, new[] { V(80, 340, 60), V(140, 250, 95), V(150, 150, 100), V(130, 60, 90) }, 14, 5, new Finish(6 * 16 + 8, 0.6f));
        }
        else
        {
            HotelKit.Lathe(m, V(-170, 160, 0), X, Y, Z, profile, 10, k => k < 3 ? new Finish(6 * 16 + 4, 0.9f) : new Finish(6 * 16 + 5, 0.9f));
            // the honey spilt from its mouth: a flat pool, glossy
            HotelKit.Cushion(m, V(330, 8, 40), V(170, 8, 140), 2.5f, new Finish(6 * 16 + 7, 0.6f), 10, 3);
        }
        return m.ToBody(header);
    }

    // a box with nothing drawn (placed invisible: it stops him where a body's own box can't -- a doorway's pillars, a candelabrum)
    private static Body BuildStop(byte[] header)
    {
        var m = Mesh("a stop");
        HotelKit.Face(m, Iron, Y, V(-1, 0, -1), V(1, 0, -1), V(1, 0, 1));
        return m.ToBody(header);
    }
}

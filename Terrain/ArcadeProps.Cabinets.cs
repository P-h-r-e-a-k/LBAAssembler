using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's cabinets: bodies 40-99 of the arcade's own entity (ArcadeProps) -- the rebuild's (2026-12-04, the user found the first
// arcade's one cabinet too plain: big flat side slabs, no side art). Each upright is built the way real ones are: two side boards (their
// outline the cabinet's profile, their edges capped in a rounded T-moulding, their outer faces carrying the game's side art -- polygons laid
// a hair proud), the body between them set back behind the boards' edges (the kick panel with its coin door and kick plate, the screen deep
// in its bezel, the speaker board, the marquee's lightbox in its retainer, the top, the back door), the control panel a chamfered block of
// its own resting in the boards' cradle with its overlay, sticks, buttons, trackball or guns, and the whole on four rubber feet. Four
// profiles (CabClassic, CabSlim, CabWide, CabCurved), each machine its own colours, side art, marquee and attract screen
// (ArcadeProps.Cabinets.Art.cs). Then the twin sit-down racer (CabBuildRacer) and the round stools (CabBuildStool).
//   - 40 Encounter HD's cabinet (its identity kept: blue enamel, the yellow T-moulding, the location picture over its lines of text on the
//     screen; its marquee "HD" by the cottage -- a whole title is too small to read at the game's scale)
//   - 41-52 the other uprights, a title each; 53 the twin racer, Twinsun Grand Prix; 54-55 the stools
// Each stands on the floor at its footprint's middle, its front towards +z; its box its footprint and height (CabinetBox). Its box is the
// same turned half round (its footprint centred), so a machine may face the other way at beta 2048.
internal static partial class ArcadeProps
{
    public const int CabinetFirst = 40, CabinetLast = 99;
    public const int CabEncounter = 40, CabSaucer = 41, CabRabbibunny = 42, CabGrobo = 43, CabMosquibee = 44, CabEsmer = 45, CabFunfrock = 46,
        CabClover = 47, CabWannie = 48, CabDinofly = 49, CabZeelich = 50, CabGazogem = 51, CabMagicBall = 52, CabRacer = 53, CabStoolRed = 54,
        CabStoolBlue = 55;
    // the racer's footprint and height, the stools'
    public const float RacerWide = 1800, RacerDeep = 2000, RacerTall = 1960, StoolWide = 380, StoolTall = 700;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> CabinetBodies =>
        CabLooks.Select(k => (k.Generic, k.Name, (Func<byte[], Body>)(h => CabBuild(h, k))))
            .Append((CabRacer, "the arcade's twin racer, Twinsun Grand Prix", (Func<byte[], Body>)CabBuildRacer))
            .Append((CabStoolRed, "an arcade stool, red", (Func<byte[], Body>)(h => CabBuildStool(h, "an arcade stool, red", 70, 59))))
            .Append((CabStoolBlue, "an arcade stool, blue", (Func<byte[], Body>)(h => CabBuildStool(h, "an arcade stool, blue", 198, 59))));

    // Each body's box (null: none of this file's)
    public static short[]? CabinetBox(int generic)
    {
        static short S(float v) => (short)MathF.Round(v);
        if (generic == CabRacer) return new[] { S(-RacerWide / 2), (short)0, S(-RacerDeep / 2), S(RacerWide / 2), S(RacerTall), S(RacerDeep / 2) };
        if (generic is CabStoolRed or CabStoolBlue) return new[] { S(-StoolWide / 2), (short)0, S(-StoolWide / 2), S(StoolWide / 2), S(StoolTall), S(StoolWide / 2) };
        return CabLooks.FirstOrDefault(k => k.Generic == generic) is { } l
            ? new[] { S(-l.W / 2), (short)0, S(-l.D / 2), S(l.W / 2), S(l.H), S(l.D / 2) } : null;
    }

    // ---- the uprights

    // What the body's edges are, round its profile (each edge from its point to the next's)
    private enum CabK { Floor, Kick, Screen, Under, Marquee, Top, Back, Plain, Hood, Speaker, Dark }

    // A profile: the side boards' outline (z, y: anticlockwise with z to the right and y up, from the back's foot along the floor), the body
    // between the boards (its points and each edge's kind), the control panel's profile (the same way round; its top -- where the controls
    // are -- from Cp[CpTop] to Cp[CpTop + 1]; its back, against the body, left open), how far up the screen's edge the glass starts (above
    // the control panel's back) and how much room the glass leaves at its top
    private sealed record CabShape(Vector2[] Board, (Vector2 P, CabK K)[] Body, Vector2[] Cp, int CpTop, float GlassFoot, float GlassHead);

    private enum CabControls { Stick, Trackball, Guns }

    // A cabinet's look: its title, its profile, its colours and its pictures
    private sealed class CabLook
    {
        public int Generic;
        public string Name = "";
        public string[] Title = Array.Empty<string>();
        public Func<float, float, float, CabShape> Style = CabClassic;
        public float W = 700, D = 860, H = 1900;
        // the boards' enamel (outside, inside), their T-moulding, the body's front and top, the dark parts (the undersides, the back, the
        // speaker board), the screen's bezel, the control panel's top and its edges, the marquee's retainer, the kick plate and coin door
        public Finish Side, Inside, Mould, Front, Top, Dark = new(49, 0.5f), Bezel = new(48, 0.45f), Cp, CpEdge, Trim = new(52, 0.8f), Steel = new(55, 0.75f);
        // drawn as they are: the marquee's backing, the title's lines' colours and their shadow (-1 none), the glass's black, the coin
        // slots' lamps, the light strip under the marquee (-1 none)
        public int MarqueeBack = 48, TitleShadow = -1, Glass = 48, Lamp = 75, Strip = -1;
        public int[] TitleInk = { 245 };
        // the controls: what they are, players, buttons each, the buttons' colours (as they are), the sticks' balls (lit)
        public CabControls Controls = CabControls.Stick;
        public int Players = 1, Buttons = 2;
        public int[] ButtonInk = { 74, 108 };
        public Finish Ball = new(69, 0.7f);
        public bool Portrait;
        // the speakers: round ones on the speaker board (else slots)
        public bool RoundSpeakers = true;
        // the pictures: the boards' sides (in z, y), the marquee's picture beside its title, the screen, the control panel's overlay (x
        // across 0-1, y up from 0; the screen's and the marquee's height Ht)
        public Action<CabSides>? SideArt;
        public Action<CabCanvas>? MarqueeArt, ScreenArt, CpArt;
        // where the marquee's title goes: its lines' middle across (0-1) and up (0-1), its pixel in units (40 or more: smaller is speckle)
        public float TitleAt = 0.5f, TitleY = 0.5f, TitlePx = 40;
    }

    private const float CabFoot = 22, CabBoard = 30, CabLip = 16;

    private static Vector3 CabV(float x, Vector2 zy) => new(x, zy.Y, zy.X);

    // ---- the profiles. zb and zf the back and the front (the footprint's), h the height; every one on feet CabFoot high

    // The classic: the kick panel, the control panel resting in the boards' cradle, the screen sloping back, the marquee overhanging it,
    // its foot lit from the strip under it
    private static CabShape CabClassic(float w, float d, float h)
    {
        float zb = -d / 2, zf = d / 2, zk = zf - 230, ys0 = 0.525f * h, ys1 = 0.76f * h, ycb = 0.4f * h, ycl = 0.455f * h;
        var board = new Vector2[]
        {
            new(zb, CabFoot), new(zk + 26, CabFoot), new(zk + 26, ycb - 40), new(zf - 70, ycl - 35), new(zf - 70, ycl + 22),
            new(zk + 26, ys0 - 8), new(zk - 124, ys1 - 4), new(zk + 2, ys1 + 46), new(zk + 32, h - 52), new(zk + 4, h),
            new(zb + 24, h), new(zb, h - 24),
        };
        var body = new (Vector2, CabK)[]
        {
            (new(zb + 14, CabFoot), CabK.Floor), (new(zk, CabFoot), CabK.Kick), (new(zk, ys0), CabK.Screen), (new(zk - 150, ys1), CabK.Under),
            (new(zk - 26, ys1 + 50), CabK.Marquee), (new(zk + 4, h - 54), CabK.Plain), (new(zk - 22, h - 6), CabK.Top), (new(zb + 14, h - 6), CabK.Back),
        };
        var cp = new Vector2[] { new(zk, ycb), new(zf - 100, ycl - 28), new(zf - 4, ycl), new(zf - 4, ycl + 52), new(zf - 30, ycl + 74), new(zk, ys0) };
        return new(board, body, cp, 4, 46, 30);
    }

    // The slim upright: a narrow cabinet, its control panel flat, its screen upright deep in a hood -- the boards' cheeks run forward past
    // it to the hood, whose front is the marquee -- its top rounded at the front
    private static CabShape CabSlim(float w, float d, float h)
    {
        float zb = -d / 2, zf = d / 2, zk = zf - 250, zs = zf - 330, ycp = 0.47f * h, ys0 = 0.53f * h, ys1 = 0.79f * h, yh = 0.81f * h;
        var board = new Vector2[]
        {
            new(zb, CabFoot), new(zk + 24, CabFoot), new(zk + 24, ycp - 70), new(zf - 60, ycp - 40), new(zf - 60, ycp + 6),
            new(zf - 150, ycp + 30), new(zf - 96, yh - 10), new(zf - 30, yh + 30), new(zf - 30, h - 130), new(zf - 52, h - 52),
            new(zf - 120, h - 8), new(zf - 170, h), new(zb + 30, h), new(zb, h - 30),
        };
        var body = new (Vector2, CabK)[]
        {
            (new(zb + 14, CabFoot), CabK.Floor), (new(zk, CabFoot), CabK.Kick), (new(zk, ycp + 20), CabK.Dark), (new(zs, ys0), CabK.Screen),
            (new(zs - 30, ys1), CabK.Hood), (new(zf - 56, yh + 24), CabK.Marquee), (new(zf - 56, h - 136), CabK.Plain),
            (new(zf - 76, h - 62), CabK.Plain), (new(zf - 132, h - 26), CabK.Plain), (new(zf - 176, h - 18), CabK.Top), (new(zb + 14, h - 18), CabK.Back),
        };
        var cp = new Vector2[] { new(zk, ycp - 40), new(zf - 90, ycp - 30), new(zf - 6, ycp - 6), new(zf - 6, ycp + 38), new(zf - 26, ycp + 52), new(zk - 10, ycp + 70), new(zk - 10, ycp - 10) };
        return new(board, body, cp, 4, 34, 34);
    }

    // The widebody: a wide two-player cabinet, its big control panel, its screen steep in a broad bezel, a speaker board over it under the
    // marquee box that stands out over the panel; its back's top corner cut away
    private static CabShape CabWide(float w, float d, float h)
    {
        float zb = -d / 2, zf = d / 2, zk = zf - 260, ys0 = 0.52f * h, ys1 = 0.74f * h, ym = 0.785f * h, ycb = 0.39f * h, ycl = 0.45f * h;
        var board = new Vector2[]
        {
            new(zb, CabFoot), new(zk + 26, CabFoot), new(zk + 26, ycb - 50), new(zf - 60, ycl - 30), new(zf - 60, ycl + 20),
            new(zk + 26, ys0 - 10), new(zk - 54, ys1 + 6), new(zk - 54, ym - 20), new(zk + 60, ym + 10), new(zk + 60, h - 40),
            new(zk + 20, h), new(zb + 250, h), new(zb, h - 300),
        };
        var body = new (Vector2, CabK)[]
        {
            (new(zb + 14, CabFoot), CabK.Floor), (new(zk, CabFoot), CabK.Kick), (new(zk, ys0), CabK.Screen), (new(zk - 80, ys1), CabK.Speaker),
            (new(zk - 80, ym - 16), CabK.Under), (new(zk + 34, ym + 14), CabK.Marquee), (new(zk + 34, h - 44), CabK.Plain), (new(zk + 4, h - 10), CabK.Top),
            (new(zb + 246, h - 10), CabK.Plain), (new(zb + 14, h - 300), CabK.Back),
        };
        var cp = new Vector2[] { new(zk, ycb), new(zf - 100, ycl - 30), new(zf - 4, ycl - 4), new(zf - 4, ycl + 50), new(zf - 34, ycl + 72), new(zk, ys0) };
        return new(board, body, cp, 4, 44, 26);
    }

    // The curved top: over the screen's hood the marquee stands upright, the boards' front straight beside it (so they hide none of it),
    // and from its head the boards' front sweeps back round a quarter circle into the top; the back's top corner rounded too
    private static CabShape CabCurved(float w, float d, float h)
    {
        float zb = -d / 2, zf = d / 2, zk = zf - 230, ys0 = 0.49f * h, ys1 = 0.665f * h, ycb = 0.39f * h, ycl = 0.44f * h;
        const float r = 270, rb = 150;
        Vector2 c0 = new(zk - r, h - r), cb = new(zb + rb, h - rb);
        Vector2 Arc(float deg, float inset) { var t = deg * MathF.PI / 180; return c0 + new Vector2(MathF.Cos(t), MathF.Sin(t)) * (r - inset); }
        Vector2 Back(float deg, float inset) { var t = deg * MathF.PI / 180; return cb + new Vector2(MathF.Cos(t), MathF.Sin(t)) * (rb - inset); }
        var board = new List<Vector2>
        {
            new(zb, CabFoot), new(zk + 26, CabFoot), new(zk + 26, ycb - 40), new(zf - 66, ycl - 34), new(zf - 66, ycl + 22),
            new(zk + 26, ys0 - 8), new(zk - 104, ys1 - 4), new(zk, ys1 + 26),
        };
        foreach (var deg in new[] { 0f, 30, 60, 90 }) board.Add(Arc(deg, 0));
        foreach (var deg in new[] { 90f, 135, 180 }) board.Add(Back(deg, 0));
        // (the body: set back off the boards' front -- the marquee upright from the hood to the curve's foot, the rest the curve's own)
        var body = new List<(Vector2, CabK)>
        {
            (new(zb + 20, CabFoot), CabK.Floor), (new(zk, CabFoot), CabK.Kick), (new(zk, ys0), CabK.Screen), (new(zk - 130, ys1), CabK.Under),
            (new(zk - 26, ys1 + 34), CabK.Marquee), (Arc(0, 26), CabK.Plain), (Arc(30, 26), CabK.Plain), (Arc(60, 26), CabK.Plain),
            (Arc(90, 26), CabK.Top), (Back(90, 26), CabK.Plain), (Back(135, 26), CabK.Plain), (Back(180, 26), CabK.Back),
        };
        var cp = new Vector2[] { new(zk, ycb), new(zf - 96, ycl - 28), new(zf - 4, ycl), new(zf - 4, ycl + 50), new(zf - 30, ycl + 72), new(zk, ys0) };
        return new(board.ToArray(), body.ToArray(), cp, 4, 40, 28);
    }

    // ---- an upright, built from its look
    private static Body CabBuild(byte[] header, CabLook k)
    {
        var m = new CarMesh(k.Name, new[] { -1 }) { Limit = 1100 };
        var s = k.Style(k.W, k.D, k.H);
        float half = k.W / 2, inner = half - CabBoard;
        CabBoards(m, s.Board, half, k.Side, k.Inside, k.Mould);
        if (k.SideArt is { } sideArt) sideArt(new CabSides(m, s.Board, half) { Light = 0.5f });
        var b = s.Body;
        for (var i = 0; i < b.Length; i++)
        {
            var (p, kind) = b[i];
            var q = b[(i + 1) % b.Length].P;
            if (kind == CabK.Floor) continue;
            CabEdge(m, p, q, len => CabDress(m, k, s, kind, inner, len));
        }
        CabControlPanel(m, k, s, inner);
        // the feet: under the boards, at the back and under the kick panel
        var zk = b.First(e => e.K == CabK.Kick).P.X;
        foreach (var x in new[] { -half + 30, half - 30 })
            foreach (var z in new[] { b[0].P.X + 40, zk - 10 })
                CabFootAt(m, new Vector3(x, 0, z));
        return m.ToBody(header);
    }

    // Built square on an edge of the profile (z, y) from p to q at x 0: x across, y along the edge from p, z out of it
    private static void CabEdge(CarMesh m, Vector2 p, Vector2 q, Action<float> build)
    {
        var d = q - p;
        var len = d.Length();
        var up = new Vector3(0, d.Y, d.X) / len;
        CabOn(m, CabV(0, p), Vector3.UnitX, up, () => build(len));
    }

    // Built square (x right, y up, z out) and then set at `origin`, its x along `right` and y along `up` (a turn: each face still faces as
    // it was built)
    private static void CabOn(CarMesh m, Vector3 origin, Vector3 right, Vector3 up, Action build)
    {
        var from = m.Count;
        build();
        var fwd = Vector3.Cross(right, up);
        m.MoveFrom(from, v => origin + right * v.X + up * v.Y + fwd * v.Z);
    }

    // A rectangle x0-x1, y0-y1 on the plane z, facing +z (its own corners): lit, or drawn as it is
    private static void CabRect(CarMesh m, Finish f, float x0, float y0, float x1, float y1, float z = 0) =>
        HotelKit.Face(m, f, Vector3.UnitZ, new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z));
    private static void CabGlow(CarMesh m, int colour, float x0, float y0, float x1, float y1, float z = 0) =>
        HotelKit.Unlit(m, colour, Vector3.UnitZ, new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z));

    // One of the body's edges, dressed by its kind (built square on it: x across, y up it from 0 to len, z out)
    private static void CabDress(CarMesh m, CabLook k, CabShape s, CabK kind, float inner, float len)
    {
        switch (kind)
        {
            case CabK.Kick:
            {
                CabRect(m, k.Front, -inner, 0, inner, len);
                // the kick plate along its foot
                CabPlate(m, 0, 46, inner - 6, 40, 7, 4, k.Steel);
                // the coin door: its steel plate, two coin entries each a raised plate with its lamp lit round its slot, the return cup
                float cy = MathF.Min(len * 0.5f, 520), dw = 150, dh = 165;
                CabPlate(m, 0, cy, dw, dh, 10, 5, k.Steel);
                CabPlate(m, 0, cy + 50, 122, 72, 13, 7, new Finish(k.Steel.Colour + 1, k.Steel.Light));
                foreach (var sx in new[] { -1f, 1f })
                {
                    var x = sx * 60;
                    CabGlow(m, k.Lamp, x - 34, cy + 2, x + 34, cy + 100, 13.6f);
                    CabGlow(m, 48, x - 8, cy + 18, x + 8, cy + 84, 14.2f);
                }
                CabGlow(m, 48, -100, cy - 140, 100, cy - 84, 12.6f);
                break;
            }
            case CabK.Screen: CabScreen(m, k, s, inner, len); break;
            case CabK.Under:
                CabRect(m, k.Dark, -inner, 0, inner, len);
                // (the light strip under the marquee, lighting the screen and the panel)
                if (k.Strip >= 0)
                {
                    CabPlate(m, 0, len * 0.55f, inner - 30, 22, 6, 4, k.Dark);
                    CabGlow(m, k.Strip, -inner + 40, len * 0.55f - 14, inner - 40, len * 0.55f + 14, 6.6f);
                }
                break;
            case CabK.Marquee: CabMarquee(m, k, inner, len); break;
            case CabK.Top: CabRect(m, k.Top, -inner, 0, inner, len); break;
            case CabK.Back:
            {
                CabRect(m, k.Dark, -inner, 0, inner, len);
                // the back door (its foot well up off the floor), its lock and the vents along its top
                float y0 = MathF.Min(140, len * 0.1f), y1 = MathF.Min(len - 80, y0 + 900);
                CabPlate(m, 0, (y0 + y1) / 2, inner - 50, (y1 - y0) / 2, 8, 6, new Finish(k.Dark.Colour + 1, k.Dark.Light));
                for (var v = 0; v < 3; v++) CabGlow(m, 48, -inner + 100, y1 - 100 - v * 70, inner - 100, y1 - 64 - v * 70, 8.6f);
                break;
            }
            case CabK.Plain: CabRect(m, k.Front, -inner, 0, inner, len); break;
            case CabK.Hood:
                CabRect(m, k.Dark, -inner, 0, inner, len);
                if (k.Strip >= 0) CabGlow(m, k.Strip, -inner + 30, len * 0.7f, inner - 30, len * 0.7f + 22, 0.8f);
                break;
            case CabK.Speaker:
                CabRect(m, k.Dark, -inner, 0, inner, len);
                CabSpeakers(m, k, inner, len);
                break;
            case CabK.Dark: CabRect(m, k.Dark, -inner, 0, inner, len); break;
        }
    }

    // The screen: the bezel round the glass (its face the edge's, a frame of four), the glass set deep in it with the walls sloping in to
    // it, the attract-mode picture on the glass
    private static void CabScreen(CarMesh m, CabLook k, CabShape s, float inner, float len)
    {
        float g0 = s.GlassFoot, g1 = len - s.GlassHead, gh = g1 - g0, gw;
        if (k.Portrait) { gw = MathF.Min(inner - 70, gh * 0.75f / 2); gh = MathF.Min(gh, gw * 2 / 0.75f); }
        else { gw = MathF.Min(inner - 56, gh * 4 / 3 / 2); gh = MathF.Min(gh, gw * 2 * 0.75f); }
        float gc = (g0 + g1) / 2, wall = 30, deep = 26;
        float ix = gw + wall, iy0 = gc - gh / 2 - wall, iy1 = gc + gh / 2 + wall;
        // (the bezel's face: four pieces round the opening, their points shared -- one plane)
        m.Light = k.Bezel.Light;
        var o = new[] { m.P(0, new(-inner, 0, 0)), m.P(0, new(inner, 0, 0)), m.P(0, new(inner, len, 0)), m.P(0, new(-inner, len, 0)) };
        var i4 = new[] { m.P(0, new(-ix, iy0, 0)), m.P(0, new(ix, iy0, 0)), m.P(0, new(ix, iy1, 0)), m.P(0, new(-ix, iy1, 0)) };
        for (var e = 0; e < 4; e++)
        {
            var hs = new[] { o[e], o[(e + 1) % 4], i4[(e + 1) % 4], i4[e] };
            var mid = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
            m.In(hs, k.Bezel.Colour, mid + Vector3.UnitZ * 1000);
        }
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, gc, 0), gw, gh / 2, new[] { (0f, -deep), (wall, 0f) }, k.Bezel);
        var art = new CabFlat(m, -deep + 0.6f, 1.1f) { Origin = new(-gw, gc - gh / 2), Scale = 2 * gw, Ht = gh / (2 * gw), L = 0 };
        art.Rect(k.Glass, 0, 0, 1, art.Ht);
        art.L = 1;
        k.ScreenArt?.Invoke(art);
    }

    // The marquee: the lightbox's panel lit (its backing, its picture, its title -- a short word in big pixels: lettering under about 40
    // units a pixel turns to speckle at the game's scale) in its retainer, rounded over its edges
    private static void CabMarquee(CarMesh m, CabLook k, float inner, float len)
    {
        CabRect(m, k.Dark, -inner, 0, inner, len);
        float mw = inner - 10, m0 = 18, mh = len - 36;
        var art = new CabFlat(m, 1.5f, 1.1f) { Origin = new(-mw, m0), Scale = 2 * mw, Ht = mh / (2 * mw), L = 0 };
        art.Rect(k.MarqueeBack, 0, 0, 1, art.Ht);
        art.L = 1;
        k.MarqueeArt?.Invoke(art);
        var lines = k.Title;
        if (lines.Length > 0)
        {
            var px = k.TitlePx / art.Scale;
            var total = (lines.Length * 9 - 2) * px;
            for (var l = 0; l < lines.Length; l++)
            {
                var foot = k.TitleY * art.Ht + total / 2 - (l * 9 + 7) * px;
                var ink = k.TitleInk[Math.Min(l, k.TitleInk.Length - 1)];
                if (k.TitleShadow >= 0) { art.L = 3; art.Text(k.TitleShadow, lines[l], px, k.TitleAt + px * 0.45f, foot - px * 0.45f); }
                art.L = 4;
                art.Text(ink, lines[l], px, k.TitleAt, foot);
            }
        }
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, m0 + mh / 2, 0), mw, mh / 2, new[] { (-5f, 6f), (2f, 10f), (10f, 0f) }, k.Trim);
    }

    // The speaker board's grilles: two round speakers (a rim, the cone, its cap) or rows of slots
    private static void CabSpeakers(CarMesh m, CabLook k, float inner, float len)
    {
        if (k.RoundSpeakers)
        {
            var r = MathF.Min(len * 0.36f, 80);
            foreach (var sx in new[] { -1f, 1f })
                CabLathe(m, new Vector3(sx * inner * 0.55f, len / 2, 0), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY,
                    new[] { (r + 12, 0f), (r, 9f), (r * 0.4f, 2f), (0f, 9f) }, 8,
                    b => b < 1 ? k.Trim : b < 2 ? new Finish(48, 0.4f) : new Finish(49, 0.5f));
        }
        else
            for (var v = 0; v < 3; v++)
            {
                var y = len * (0.25f + 0.25f * v);
                CabGlow(m, 48, -inner * 0.75f, y - 14, inner * 0.75f, y + 14, 0.8f);
            }
    }

    // The control panel: its block resting on the cradle (chamfered at its ends; its back against the body left open), its overlay's
    // picture, its controls
    private static void CabControlPanel(CarMesh m, CabLook k, CabShape s, float inner)
    {
        var cp = s.Cp;
        var n = cp.Length;
        var nr = CabNormals(cp);
        var half = inner - 1;
        CabPrism(m, cp, -half, half, 10, i =>
            i == s.CpTop ? k.Cp
            : nr[i].X < -0.7f ? null                       // (its back, against the body)
            : nr[i].Y < -0.4f ? k.Dark                     // (its underside)
            : k.CpEdge, k.CpEdge, i => nr[i].Y >= -0.4f);
        Vector2 a = cp[s.CpTop], b = cp[(s.CpTop + 1) % n];
        CabEdge(m, a, b, len =>
        {
            float w = half - 18;
            k.CpArt?.Invoke(new CabFlat(m, 0.8f) { Origin = new(-w, 12), Scale = 2 * w, Ht = (len - 24) / (2 * w) });
            var y = len * 0.48f;
            switch (k.Controls)
            {
                case CabControls.Stick:
                    for (var p = 0; p < k.Players; p++)
                    {
                        // (each player's half: the stick on the left, the buttons in a row to its right, rising a little)
                        float x0 = k.Players == 1 ? -w * 0.5f : -w + w * p + w * 0.22f;
                        CabStick(m, new Vector3(x0, y, 0), k.Ball);
                        for (var bt = 0; bt < k.Buttons; bt++)
                            CabButton(m, new Vector3(x0 + 120 + bt * 70, y - 14 + bt * 12, 0), 22, k.ButtonInk[bt % k.ButtonInk.Length]);
                    }
                    break;
                case CabControls.Trackball:
                    CabTrackball(m, new Vector3(0, y, 0), k.Ball);
                    for (var bt = 0; bt < 2; bt++) CabButton(m, new Vector3((bt * 2 - 1) * 160, y - 6, 0), 20, k.ButtonInk[bt % k.ButtonInk.Length]);
                    break;
                case CabControls.Guns:
                    foreach (var sx in new[] { -1f, 1f }) CabGun(m, new Vector3(sx * w * 0.5f, y, 0), sx, k);
                    break;
            }
            // the start buttons: one per player, small and lit, by the panel's back edge
            for (var p = 0; p < k.Players; p++)
            {
                var x = k.Players == 1 ? w * 0.75f : (p == 0 ? -46f : 46f);
                CabButton(m, new Vector3(x, len * 0.84f, 0), 15, 245, small: true);
            }
        });
    }

    // A joystick: its dust washer, the shaft, the ball on top
    private static void CabStick(CarMesh m, Vector3 at, Finish ball)
    {
        CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (28f, 0f), (7f, 10f), (7f, 100f) }, 6,
            b => b < 1 ? new Finish(49, 0.5f) : new Finish(55, 0.8f));
        // (the ball: a sphere round the stick's axis, pole to pole)
        const int rings = 3;
        const float r = 34;
        var prof = Enumerable.Range(0, rings + 1).Select(i => { var t = MathF.PI * i / rings; return (i == 0 || i == rings ? 0f : r * MathF.Sin(t), 98 + r - r * MathF.Cos(t)); }).ToArray();
        CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, prof, 6, _ => ball);
    }

    // A push button: its bezel and the lit cap (small: a lit cap alone)
    private static void CabButton(CarMesh m, Vector3 at, float r, int ink, bool small = false)
    {
        if (small)
        {
            CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (r + 3, 0f), (0f, 8f) }, 6, _ => new Finish(ink, 0), _ => ink);
            return;
        }
        CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (r + 7, 0f), (r, 8f), (0f, 14f) },
            6, b => b < 1 ? new Finish(49, 0.6f) : new Finish(ink, 0), b => b >= 1 ? ink : -1);
    }

    // A trackball: its rim and the ball's dome standing out of it
    private static void CabTrackball(CarMesh m, Vector3 at, Finish ball)
    {
        CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (76f, 0f), (62f, 12f), (52f, 10f) }, 8, _ => new Finish(56, 0.8f));
        CabLathe(m, at, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (52f, 10f), (40f, 34f), (0f, 46f) }, 8, _ => ball);
    }

    // A light gun lying in its holster on the panel, its barrel towards the screen
    private static void CabGun(CarMesh m, Vector3 at, float side, CabLook k)
    {
        // the holster: a moulded cradle
        CabPlate(m, at.X, at.Y, 48, 124, 12, 6, k.CpEdge);
        // the gun: its side's profile (along the panel, up off it), its width across
        var gun = new Vector2[] { new(-100, 0), new(-40, 0), new(-28, 40), new(130, 44), new(130, 86), new(-110, 86), new(-122, 58) };
        CabOn(m, at + new Vector3(0, 0, 12), Vector3.UnitX, Vector3.UnitY, () =>
            CabPrism(m, CabCcw(gun.Select(g => new Vector2(g.Y, g.X)).ToArray()), -24, 24, 0, _ => k.Ball, new Finish(k.Ball.Colour - 1, k.Ball.Light)));
    }

    // A rubber foot under a board: a short tapered block, its points shared (lit round)
    private static void CabFootAt(CarMesh m, Vector3 at)
    {
        m.Light = 0.5f;
        float b = 26, t = 18;
        var lo = new[] { new Vector3(-b, 0, -b), new Vector3(b, 0, -b), new Vector3(b, 0, b), new Vector3(-b, 0, b) }.Select(v => m.P(0, at + v)).ToArray();
        var hi = new[] { new Vector3(-t, CabFoot, -t), new Vector3(t, CabFoot, -t), new Vector3(t, CabFoot, t), new Vector3(-t, CabFoot, t) }.Select(v => m.P(0, at + v)).ToArray();
        for (var e = 0; e < 4; e++) m.Out(new[] { lo[e], lo[(e + 1) % 4], hi[(e + 1) % 4], hi[e] }, 49, at + new Vector3(0, CabFoot / 2, 0));
    }

    // ---- the side boards: their faces (outside and in) and the T-moulding round their edges

    private static void CabBoards(CarMesh m, Vector2[] o, float half, Finish side, Finish inside, Finish mould)
    {
        int n = o.Length;
        var nr = CabNormals(o);
        var face = CabOffset(o, Enumerable.Range(0, n).Select(i => i == 0 ? 0f : -CabLip).ToArray());
        // the moulding's section (out from the outer face along x, out from the edge): its lip on the outer face, over its crown, its lip on
        // the inner face -- the lips' feet the faces' own corners (one point each: the faces and the moulding share them)
        var sec = new (float X, float N)[] { (0, -CabLip), (4, 2), (-CabBoard - 4, 2), (-CabBoard, -CabLip) };
        var secN = Enumerable.Range(0, sec.Length - 1).Select(j => { float dx = sec[j + 1].X - sec[j].X, dn = sec[j + 1].N - sec[j].N; return Vector2.Normalize(new Vector2(dn, -dx)); }).ToArray();
        foreach (var s in new[] { -1f, 1f })
        {
            // the moulding, from the front's foot (point 1) round to the back's foot (point 0): at each point a ring of the section, shared
            // by the edges either side where the outline turns gently, one each where it turns sharply
            var path = Enumerable.Range(1, n).Select(i => i % n).ToArray();
            var rings = new (int[] In, int[] Out)[n];
            for (var k = 0; k < n; k++)
            {
                var i = path[k];
                bool hasPrev = k > 0, hasNext = k < n - 1;
                int prevE = (i + n - 1) % n, nextE = i;
                Vector2 At(float dn) =>
                    hasPrev && hasNext ? Meet(nr[prevE], Vector2.Dot(nr[prevE], o[i]) + dn, nr[nextE], Vector2.Dot(nr[nextE], o[i]) + dn)
                    : o[i] + (hasPrev ? nr[prevE] : nr[nextE]) * dn;
                int[] Ring() => sec.Select((c, j) =>
                {
                    m.Light = j == 0 ? side.Light : j == sec.Length - 1 ? inside.Light : mould.Light;
                    return m.P(0, CabV(s * (half + c.X), At(c.N)));
                }).ToArray();
                var sharp = hasPrev && hasNext && Vector2.Dot(nr[prevE], nr[nextE]) < 0.55f;
                var r1 = Ring();
                rings[k] = (r1, sharp ? Ring() : r1);
            }
            // the faces: the outer and the inner, each corner the moulding's lip's foot there
            var outer = new int[n];
            var innerH = new int[n];
            for (var k = 0; k < n; k++) { outer[path[k]] = rings[k].In[0]; innerH[path[k]] = rings[k].In[sec.Length - 1]; }
            CabFanH(m, side.Colour, s * Vector3.UnitX, outer, face);
            CabFanH(m, inside.Colour, -s * Vector3.UnitX, innerH, face);
            for (var k = 0; k + 1 < n; k++)
            {
                var e = path[k];
                var en = new Vector3(0, nr[e].Y, nr[e].X);
                int[] A = rings[k].Out, B = rings[k + 1].In;
                for (var j = 0; j + 1 < sec.Length; j++)
                {
                    var hs = new[] { A[j], A[j + 1], B[j + 1], B[j] };
                    var mid = hs.Aggregate(Vector3.Zero, (acc, h) => acc + m.At(h)) / 4;
                    var outward = s * Vector3.UnitX * secN[j].X + en * secN[j].Y;
                    m.In(hs, mould.Colour, mid + outward * 1000);
                }
            }
        }
    }

    // A flat polygon (its points shared: one plane), facing `normal`: as quads fanned from its first point if it is convex, else cut into
    // triangles
    private static void CabFan(CarMesh m, Finish f, Vector3 normal, Vector3[] pts, Vector2[] flat)
    {
        m.Light = f.Light;
        CabFanH(m, f.Colour, normal, pts.Select(p => m.P(0, p)).ToArray(), flat);
    }

    // the same on points already made (`flat` their outline in 2D)
    private static void CabFanH(CarMesh m, int colour, Vector3 normal, int[] hs, Vector2[] flat)
    {
        void Poly(params int[] ix)
        {
            var q = ix.Select(i => hs[i]).ToArray();
            var mid = q.Aggregate(Vector3.Zero, (acc, h) => acc + m.At(h)) / q.Length;
            m.In(q, colour, mid + normal * 1000);
        }
        if (CabConvex(flat))
            for (var a = 1; a + 1 < hs.Length; a += 2) { if (a + 2 < hs.Length) Poly(0, a, a + 1, a + 2); else Poly(0, a, a + 1); }
        else
            foreach (var (a, b, c) in EarClip(flat)) Poly(a, b, c);
    }

    // A prism of `profile` (z, y; anticlockwise) from x0 to x1: each edge's face in its finish (null: left open), the edges round its ends
    // chamfered `c` (but those `bevel` says not: the face whole end to end -- an underside no one sees), its ends closed in `end`
    private static void CabPrism(CarMesh m, Vector2[] profile, float x0, float x1, float c, Func<int, Finish?> edge, Finish end, Func<int, bool>? bevel = null)
    {
        var n = profile.Length;
        var nr = CabNormals(profile);
        var ins = CabOffset(profile, Enumerable.Repeat(-c, n).ToArray());
        for (var i = 0; i < n; i++)
        {
            if (edge(i) is not { } f) continue;
            var j = (i + 1) % n;
            var nn = new Vector3(0, nr[i].Y, nr[i].X);
            var cb = c > 0 && (bevel?.Invoke(i) ?? true) ? c : 0;
            HotelKit.Face(m, f, nn, CabV(x0 + cb, profile[i]), CabV(x1 - cb, profile[i]), CabV(x1 - cb, profile[j]), CabV(x0 + cb, profile[j]));
            if (cb > 0)
            {
                HotelKit.Face(m, f, nn - Vector3.UnitX, CabV(x0 + c, profile[i]), CabV(x0 + c, profile[j]), CabV(x0, ins[j]), CabV(x0, ins[i]));
                HotelKit.Face(m, f, nn + Vector3.UnitX, CabV(x1 - c, profile[i]), CabV(x1 - c, profile[j]), CabV(x1, ins[j]), CabV(x1, ins[i]));
            }
        }
        CabFan(m, end, -Vector3.UnitX, ins.Select(p => CabV(x0, p)).ToArray(), ins);
        CabFan(m, end, Vector3.UnitX, ins.Select(p => CabV(x1, p)).ToArray(), ins);
    }

    // A plate facing +z: its face hw x hh either side of (cx, cy) at z t, its edges chamfered c, its sides down to z 0 (each its own corners)
    private static void CabPlate(CarMesh m, float cx, float cy, float hw, float hh, float t, float c, Finish f, Finish? face = null)
    {
        float x0 = cx - hw, x1 = cx + hw, y0 = cy - hh, y1 = cy + hh, tc = t - c;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        HotelKit.Face(m, face ?? f, Vector3.UnitZ, V(x0 + c, y0 + c, t), V(x1 - c, y0 + c, t), V(x1 - c, y1 - c, t), V(x0 + c, y1 - c, t));
        HotelKit.Face(m, f, new(0, -1, 1), V(x0 + c, y0 + c, t), V(x1 - c, y0 + c, t), V(x1, y0, tc), V(x0, y0, tc));
        HotelKit.Face(m, f, new(0, 1, 1), V(x0 + c, y1 - c, t), V(x1 - c, y1 - c, t), V(x1, y1, tc), V(x0, y1, tc));
        HotelKit.Face(m, f, new(1, 0, 1), V(x1 - c, y0 + c, t), V(x1 - c, y1 - c, t), V(x1, y1, tc), V(x1, y0, tc));
        HotelKit.Face(m, f, new(-1, 0, 1), V(x0 + c, y0 + c, t), V(x0 + c, y1 - c, t), V(x0, y1, tc), V(x0, y0, tc));
        if (tc <= 6) return;
        HotelKit.Face(m, f, -Vector3.UnitY, V(x0, y0, 0), V(x1, y0, 0), V(x1, y0, tc), V(x0, y0, tc));
        HotelKit.Face(m, f, Vector3.UnitY, V(x0, y1, 0), V(x1, y1, 0), V(x1, y1, tc), V(x0, y1, tc));
        HotelKit.Face(m, f, Vector3.UnitX, V(x1, y0, 0), V(x1, y1, 0), V(x1, y1, tc), V(x1, y0, tc));
        HotelKit.Face(m, f, -Vector3.UnitX, V(x0, y0, 0), V(x0, y1, 0), V(x0, y1, tc), V(x0, y0, tc));
    }

    // HotelKit.Lathe, but a band may be drawn as it is: `unlit(band)` its colour (-1: lit in its finish)
    private static void CabLathe(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, Func<int, Finish> finish,
                                 Func<int, int>? unlit = null, float phase = 0.5f, bool closed = false)
    {
        // (closed: the last entry joined back to the first -- a ring's section all round, a steering wheel's rim)
        var rings = new int[profile.Length][];
        for (var k = 0; k < profile.Length; k++)
        {
            m.Light = finish(Math.Min(k, profile.Length - 2)).Light;
            var (r, y) = profile[k];
            var centre = origin + axis * y;
            rings[k] = r == 0 ? new[] { m.P(0, centre) }
                : Enumerable.Range(0, n).Select(j => { var a = (j + phase) * MathF.Tau / n; return m.P(0, centre + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var k = 0; k + (closed ? 0 : 1) < profile.Length; k++)
        {
            var k1 = (k + 1) % profile.Length;
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k1];
            if ((r0 == r1 && y0 == y1) || (r0 == 0 && r1 == 0)) continue;
            float nrm = y1 - y0, ny = -(r1 - r0);
            var f = finish(Math.Min(k, profile.Length - 2));
            var glow = unlit?.Invoke(k) ?? -1;
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f + phase) * MathF.Tau / n;
                var outward = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a)) * nrm + axis * ny;
                int[] hs = r0 == 0 ? new[] { rings[k][0], rings[k1][j], rings[k1][(j + 1) % n] }
                    : r1 == 0 ? new[] { rings[k][j], rings[k][(j + 1) % n], rings[k1][0] }
                    : new[] { rings[k][j], rings[k][(j + 1) % n], rings[k1][(j + 1) % n], rings[k1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                m.In(hs, glow >= 0 ? glow : f.Colour, mid + outward * 1000, glow >= 0);
            }
        }
    }

    // ---- 2D helpers (z, y or x, y)

    private static Vector2[] CabNormals(Vector2[] p) =>
        Enumerable.Range(0, p.Length).Select(i => { var d = p[(i + 1) % p.Length] - p[i]; return Vector2.Normalize(new Vector2(d.Y, -d.X)); }).ToArray();

    // each edge moved d[i] out along its normal (less than 0: in), the points where they meet
    private static Vector2[] CabOffset(Vector2[] p, float[] d)
    {
        var n = p.Length;
        var nr = CabNormals(p);
        return Enumerable.Range(0, n).Select(i =>
        {
            var h = (i + n - 1) % n;
            var det = nr[h].X * nr[i].Y - nr[h].Y * nr[i].X;
            return MathF.Abs(det) < 1e-3f ? p[i] + nr[i] * d[i] : Meet(nr[h], Vector2.Dot(nr[h], p[i]) + d[h], nr[i], Vector2.Dot(nr[i], p[i]) + d[i]);
        }).ToArray();
    }

    private static float CabArea(IList<Vector2> p)
    {
        var a = 0f;
        for (var i = 0; i < p.Count; i++) { var u = p[i]; var v = p[(i + 1) % p.Count]; a += u.X * v.Y - v.X * u.Y; }
        return a / 2;
    }

    private static Vector2[] CabCcw(Vector2[] p) => CabArea(p) < 0 ? p.Reverse().ToArray() : p;

    private static bool CabConvex(IList<Vector2> p)
    {
        var sign = CabArea(p) >= 0 ? 1 : -1;
        for (var i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Count], c = p[(i + 2) % p.Count];
            var cross = (b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X);
            if (cross * sign < -1e-3f) return false;
        }
        return true;
    }

    // A convex polygon clipped to a convex one (both anticlockwise)
    private static List<Vector2> CabClip(List<Vector2> poly, Vector2[] clip)
    {
        var output = poly;
        for (var i = 0; i < clip.Length && output.Count > 0; i++)
        {
            Vector2 a = clip[i], b = clip[(i + 1) % clip.Length];
            float Side(Vector2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
            var input = output;
            output = new List<Vector2>();
            for (var j = 0; j < input.Count; j++)
            {
                Vector2 p = input[j], q = input[(j + 1) % input.Count];
                float sp = Side(p), sq = Side(q);
                if (sp >= 0) output.Add(p);
                if ((sp >= 0) != (sq >= 0)) output.Add(p + (q - p) * (sp / (sp - sq)));
            }
        }
        // (points too close to the last dropped)
        var clean = new List<Vector2>();
        foreach (var p in output) if (clean.Count == 0 || Vector2.DistanceSquared(clean[^1], p) > 0.25f) clean.Add(p);
        while (clean.Count > 1 && Vector2.DistanceSquared(clean[0], clean[^1]) <= 0.25f) clean.RemoveAt(clean.Count - 1);
        return clean;
    }

    // A polygon whose every level crosses it once (its outline rising on one side and on the other) cut into convex pieces: slabs between
    // its points' heights, the slabs above one another joined while they stay convex
    private static List<Vector2[]> CabConvexPieces(Vector2[] poly)
    {
        var ys = poly.Select(p => p.Y).Distinct().OrderBy(y => y).ToList();
        var pieces = new List<Vector2[]>();
        List<Vector2>? left = null, right = null;
        static Vector2[] Close(List<Vector2> l, List<Vector2> r)
        {
            var pts = new List<Vector2> { l[0] };
            pts.AddRange(r);
            for (var i = l.Count - 1; i >= 1; i--) pts.Add(l[i]);
            var clean = new List<Vector2>();
            foreach (var p in pts) if (clean.Count == 0 || Vector2.DistanceSquared(clean[^1], p) > 0.25f) clean.Add(p);
            while (clean.Count > 1 && Vector2.DistanceSquared(clean[0], clean[^1]) <= 0.25f) clean.RemoveAt(clean.Count - 1);
            return clean.ToArray();
        }
        for (var k = 0; k + 1 < ys.Count; k++)
        {
            float y0 = ys[k], y1 = ys[k + 1];
            if (y1 - y0 < 0.5f) continue;
            var mid = (y0 + y1) / 2;
            var xs = new List<(float A, float B, float M)>();
            for (var i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                if ((a.Y - mid) * (b.Y - mid) >= 0) continue;
                float Z(float y) => a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y);
                xs.Add((Z(y0), Z(y1), Z(mid)));
            }
            if (xs.Count < 2) continue;
            var l = xs.MinBy(x => x.M);
            var r = xs.MaxBy(x => x.M);
            if (left is not null && right is not null && Vector2.DistanceSquared(left[^1], new Vector2(l.A, y0)) < 1 && Vector2.DistanceSquared(right[^1], new Vector2(r.A, y0)) < 1)
            {
                var l2 = new List<Vector2>(left) { new(l.B, y1) };
                var r2 = new List<Vector2>(right) { new(r.B, y1) };
                if (CabConvex(Close(l2, r2))) { left = l2; right = r2; continue; }
            }
            if (left is not null && right is not null) pieces.Add(Close(left, right));
            left = new List<Vector2> { new(l.A, y0), new(l.B, y1) };
            right = new List<Vector2> { new(r.A, y0), new(r.B, y1) };
        }
        if (left is not null && right is not null) pieces.Add(Close(left, right));
        return pieces;
    }

    // ---- canvases: pictures made of polygons a hair proud of a face, each layer (L) proud of the last; drawn as they are (Light < 0) or lit

    private abstract class CabCanvas
    {
        public int L = 1;
        public float Light = -1;
        // canvas (0, 0) on the face, and how many of the face's units a canvas unit is; the canvas's height (its width 1, for a picture)
        public Vector2 Origin;
        public float Scale = 1, Ht = 1;
        // (text mirrored about its middle: for a face seen from behind its canvas -- the right-hand board's)
        public bool FlipX;
        protected abstract void Emit(int colour, List<Vector2> convex);

        public void Poly(int c, params Vector2[] p)
        {
            var q = p.Select(v => Origin + v * Scale).ToList();
            var area = CabArea(q);
            if (MathF.Abs(area) < 1) return;
            if (area < 0) q.Reverse();
            Emit(c, q);
        }
        public void Rect(int c, float x0, float y0, float x1, float y1) => Poly(c, new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1));
        public void Tri(int c, float ax, float ay, float bx, float by, float cx, float cy) => Poly(c, new(ax, ay), new(bx, by), new(cx, cy));
        public void Quad(int c, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy) => Poly(c, new(ax, ay), new(bx, by), new(cx, cy), new(dx, dy));
        // a round (or oval) disc of n sides
        public void Disc(int c, float cx, float cy, float rx, float ry = -1, int n = 8, float turn = 0.5f)
        {
            if (ry < 0) ry = rx;
            Poly(c, Enumerable.Range(0, n).Select(j => { var a = (j + turn) * MathF.Tau / n; return new Vector2(cx + rx * MathF.Cos(a), cy + ry * MathF.Sin(a)); }).ToArray());
        }
        // a stroke from a to b, w wide
        public void Band(int c, float ax, float ay, float bx, float by, float w)
        {
            var d = Vector2.Normalize(new Vector2(bx - ax, by - ay));
            var n = new Vector2(-d.Y, d.X) * w / 2;
            Poly(c, new Vector2(ax, ay) - n, new Vector2(bx, by) - n, new Vector2(bx, by) + n, new Vector2(ax, ay) + n);
        }
        // a star: its middle and its points
        public void Star(int c, float cx, float cy, float r, float ri, int n = 5, float turn = 0.25f)
        {
            Vector2 At(float a, float rr) => new(cx + rr * MathF.Cos(a), cy + rr * MathF.Sin(a));
            var inner = Enumerable.Range(0, n).Select(j => At((j + 0.5f) * MathF.Tau / n + turn * MathF.Tau, ri)).ToArray();
            Poly(c, inner);
            for (var j = 0; j < n; j++) Poly(c, inner[j], At((j + 1) * MathF.Tau / n + turn * MathF.Tau, r), inner[(j + 1) % n]);
        }
        // a line of text in the arcade's pixel font (ARCADE.CPP's), centred on cx, its foot at y, each pixel px square
        public void Text(int c, string text, float px, float cx, float y)
        {
            var left = cx - (text.Length * 6 - 1) * px / 2;
            for (var k = 0; k < text.Length; k++)
            {
                if (Glyph(text[k]) is not { } g) continue;
                var used = new bool[7, 5];
                for (var r = 0; r < 7; r++)
                    for (var col = 0; col < 5; col++)
                    {
                        if (used[r, col] || (g[r] >> (4 - col) & 1) == 0) continue;
                        var c1 = col;
                        while (c1 + 1 < 5 && !used[r, c1 + 1] && (g[r] >> (4 - (c1 + 1)) & 1) == 1) c1++;
                        var r1 = r;
                        bool Row(int rr) { for (var cc = col; cc <= c1; cc++) if (used[rr, cc] || (g[rr] >> (4 - cc) & 1) == 0) return false; return true; }
                        while (r1 + 1 < 7 && Row(r1 + 1)) r1++;
                        for (var rr = r; rr <= r1; rr++) for (var cc = col; cc <= c1; cc++) used[rr, cc] = true;
                        float x0 = left + (k * 6 + col) * px, x1 = left + (k * 6 + c1 + 1) * px;
                        if (FlipX) (x0, x1) = (2 * cx - x1, 2 * cx - x0);
                        Rect(c, x0, y + (7 - r1 - 1) * px, x1, y + (7 - r) * px);
                    }
            }
        }
    }

    // A canvas on a flat face built square: x across, y up, facing +z at z0 (each layer `step` further out); its points shared
    private sealed class CabFlat(CarMesh m, float z0, float step = 1.2f) : CabCanvas
    {
        private readonly Dictionary<(int, int, int, int), int> points = new();
        protected override void Emit(int colour, List<Vector2> p)
        {
            var light = Light;
            int At(Vector2 v)
            {
                var key = (L, (int)MathF.Round(v.X * 4), (int)MathF.Round(v.Y * 4), (int)MathF.Round(light * 100));
                if (points.TryGetValue(key, out var h)) return h;
                m.Light = light < 0 ? 1 : light;
                return points[key] = m.P(0, new Vector3(v.X, v.Y, z0 + L * step));
            }
            CabEmit(m, p.Select(At).ToArray(), colour, Vector3.UnitZ, light < 0);
        }
    }

    // A canvas on both side boards' outer faces (z, y: the boards' own), clipped to their faces, on each side alike
    private sealed class CabSides : CabCanvas
    {
        private readonly CarMesh m;
        private readonly float half;
        private readonly List<Vector2[]> pieces;
        private readonly Vector2[] face;
        private readonly Dictionary<(int, int, int, int, int), int> points = new();
        // drawn on both boards (0) or one (1: the right-hand, +x; -1 the left)
        public int Only;
        public CabSides(CarMesh m, Vector2[] board, float half)
        {
            this.m = m;
            this.half = half;
            face = CabOffset(board, Enumerable.Range(0, board.Length).Select(i => i == 0 ? -20f : -(CabLip + 6)).ToArray());
            pieces = CabConvexPieces(face);
        }
        // a line of text reading rightly on both boards (seen from the right-hand board's side, its z runs leftwards)
        public void TextBoth(int c, string text, float px, float cx, float y)
        {
            Only = -1;
            Text(c, text, px, cx, y);
            Only = 1;
            FlipX = true;
            Text(c, text, px, cx, y);
            FlipX = false;
            Only = 0;
        }
        // the face's front (its furthest z) at a height, its back, its foot and its top
        public float FrontAt(float y) => Cross(y).Max();
        public float BackAt(float y) => Cross(y).Min();
        public float Bottom => face.Min(p => p.Y);
        public float TopY => face.Max(p => p.Y);
        private List<float> Cross(float y)
        {
            var list = new List<float>();
            for (var i = 0; i < face.Length; i++)
            {
                Vector2 a = face[i], b = face[(i + 1) % face.Length];
                if ((a.Y - y) * (b.Y - y) > 0 || a.Y == b.Y) continue;
                list.Add(a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y));
            }
            return list.Count > 0 ? list : new List<float> { 0f };
        }
        protected override void Emit(int colour, List<Vector2> poly)
        {
            var light = Light;
            foreach (var piece in pieces)
            {
                var c = CabClip(poly, piece);
                if (c.Count < 3 || MathF.Abs(CabArea(c)) < 4) continue;
                foreach (var s in new[] { -1, 1 })
                {
                    if (Only != 0 && s != Only) continue;
                    int At(Vector2 v)
                    {
                        var key = (s, L, (int)MathF.Round(v.X * 2), (int)MathF.Round(v.Y * 2), (int)MathF.Round(light * 100));
                        if (points.TryGetValue(key, out var h)) return h;
                        m.Light = light < 0 ? 1 : light;
                        return points[key] = m.P(0, new Vector3(s * (half + 0.8f + L * 1.3f), v.Y, v.X));
                    }
                    CabEmit(m, c.Select(At).ToArray(), colour, s * Vector3.UnitX, light < 0);
                }
            }
        }
    }

    // A flat convex polygon of points as quads fanned from its first (and a triangle to end), facing `normal`
    private static void CabEmit(CarMesh m, int[] hs, int colour, Vector3 normal, bool unlit)
    {
        for (var a = 1; a + 1 < hs.Length; a += 2)
        {
            var q = a + 2 < hs.Length ? new[] { hs[0], hs[a], hs[a + 1], hs[a + 2] } : new[] { hs[0], hs[a], hs[a + 1] };
            var mid = q.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / q.Length;
            m.In(q, colour, mid + normal * 1000, unlit);
        }
    }
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor's solid kit (2026-12-08, the user on the first farm: "The whole scene seems very flat, most of the models seem very flat, I
// know previously this was due to a lack of normals in the models"). What makes a body read solid in the engine's light, learned the hard way:
//   - hard things are boxes and bars whose every face has corners of its own (HotelKit.BevelBox, GrowBeam): each face is lit as the plane it
//     is, its edges and bevels catching the light between -- never eight shared corners (every face then shades alike);
//   - round things share their points round (CropLathe, GrowTube, GrowBlob): a smooth gradient from the lit top to the shaded east side;
//   - foliage is lumps (GrowBlob: a jittered ball, its points shared, its tiles a green each), not sheets: a sheet facing east is one dark
//     colour, a lump has a lit top, a mid-tone south and a dark east;
//   - every lit finish takes 0.8-1.0 of the light from a base low on its ramp (step 2-5: colour % 16 + light * 9 <= 15), so a top and its
//     east side are six or eight steps apart; glowing things (lamps, lenses, screens) unlit.
// Everything is built whole and the faces the room's camera never sees (facing north, west or down) are left out when the body is done
// (GrowDone: CarMesh.CullUnseen); round things only make their seen panels as they go (CropLathe, CropTube).
internal static partial class FarmProps
{
    // ---- the finishes: (colour, light) with colour % 16 + light * 9 <= 15
    private static readonly Finish
        // steel: galvanised grey, dark painted, stainless (slate-blue greys), a safety yellow, the machines' green, the drum's red oxide
        GrowGalv = new(3 * 16 + 3, 1f), GrowSteelDark = new(3 * 16 + 2, 0.9f), GrowStainless = new(11 * 16 + 4, 1f), GrowStainlessDark = new(11 * 16 + 2, 1f),
        GrowYellow = new(6 * 16 + 4, 1f), GrowMachine = new(9 * 16 + 3, 1f), GrowMachineDark = new(9 * 16 + 1, 1f), GrowOxide = new(5 * 16 + 3, 1f),
        GrowOxideDark = new(5 * 16 + 1, 1f), GrowRust = new(5 * 16 + 2, 0.9f),
        // plastics: white HDPE tanks, the supply's blue PVC, the return's grey, black rubber and plastic, a red and a blue handle
        GrowWhite = new(3 * 16 + 5, 1f), GrowBlue = new(12 * 16 + 3, 1f), GrowBlueDeep = new(12 * 16 + 2, 1f), GrowGrey = new(14 * 16 + 4, 1f),
        GrowBlack = new(3 * 16 + 1, 0.7f), GrowRubber = new(3 * 16 + 1, 0.5f), GrowRed = new(4 * 16 + 3, 1f), GrowRedDeep = new(4 * 16 + 2, 1f),
        GrowCopper = new(5 * 16 + 4, 1f), GrowBrass = new(6 * 16 + 5, 1f),
        // concrete and timber
        GrowConcrete = new(14 * 16 + 3, 1f), GrowTimber = new(1 * 16 + 3, 1f), GrowTimberDark = new(1 * 16 + 2, 0.9f), GrowBoard = new(6 * 16 + 3, 1f),
        // the muck and the compost, the tea
        GrowManure = new(1 * 16 + 2, 0.9f), GrowManureWet = new(1 * 16 + 1, 1f), GrowCompost = new(1 * 16 + 3, 1f), GrowStraw = new(6 * 16 + 4, 1f),
        // leaves (lumps): a fresh green, a deep one, a yellow-green, a blue-green, the leaves under the magenta LEDs (lavender), under the sodium
        // lamps (warm olive)
        GrowLeaf = new(8 * 16 + 3, 1f), GrowLeafDeep = new(8 * 16 + 2, 1f), GrowLeafLight = new(8 * 16 + 5, 1f), GrowLeafBlue = new(9 * 16 + 3, 1f),
        GrowLeafLed = new(13 * 16 + 4, 1f), GrowLeafSodium = new(7 * 16 + 4, 1f);
    // glows: the magenta LEDs, the sodium lamps, the lamps on the panels
    private const int GrowGlowMagenta = 15 * 16 + 10, GrowGlowViolet = 15 * 16 + 6, GrowGlowOrange = 15 * 16 + 1, GrowGlowAmber = 15 * 16 + 3,
        GrowGlowYellow = 15 * 16 + 4, GrowGlowGreen = 15 * 16 + 7, GrowGlowCyan = 15 * 16 + 8, GrowGlowRed = 15 * 16 + 9, GrowGlowWhite = 15 * 16 + 12,
        GrowGlowWarm = 15 * 16 + 11, GrowScreenDark = 9 * 16 + 1, GrowInk = 3 * 16 + 0;

    // ---- a body begun and done

    private static CarMesh GrowMesh(string name) => new(name, new[] { -1 }) { Limit = FarmProps.BodyMax };
    // (the camera's way: a hard face turned further from it than this is never drawn)
    private static bool GrowCullSeen(Vector3 normal) => normal.LengthSquared() < 1e-6f || Vector3.Dot(Vector3.Normalize(normal), CropView) > -0.03f;
    // the body: the faces nobody sees left out, then checked against the engine's 1,100 points and polygons
    private static Body GrowDone(CarMesh m, byte[] header, string name)
    {
        m.CullUnseen(GrowCullSeen);
        return CropBody(m, header, name);
    }

    // ---- hard things

    // A box, its top edges and its four upright edges bevelled `b` (every face its own corners): a cabinet, a block, a slab
    private static void GrowBox(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null)
    {
        var least = MathF.Min(size.X, MathF.Min(size.Y, size.Z));
        // (a small box: plain hard faces -- its bevels would be a pixel and cost a dozen points)
        if (least < 48 || b < 6) { HotelKit.HardBox(m, c, size, f, top); return; }
        b = MathF.Min(b, least * 0.3f);
        HotelKit.BevelBox(m, c, size, b, f, top);
    }
    // the same from its foot (x, z its middle, y its bottom)
    private static void GrowBoxOn(CarMesh m, Vector3 foot, Vector3 size, float b, Finish f, Finish? top = null)
        => GrowBox(m, foot + CropY * (size.Y / 2), size, b, f, top);

    // A bar from a to b (a steel section, a timber), `w` across along `side` and `h` deep, its four long edges chamfered `c`: eight long
    // faces and its ends, each its own corners
    private static void GrowBeam(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null)
    {
        var d = Vector3.Normalize(b - a);
        var u = side - d * Vector3.Dot(side, d);
        u = u.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY)) : Vector3.Normalize(u);
        var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        c = MathF.Min(c, MathF.Min(hw, hh) * 0.8f);
        // (a slim bar: square -- its chamfers wouldn't show)
        if (MathF.Min(w, h) < 56) c = 0;
        var sec = c > 0
            ? new[] { (hw, -hh + c), (hw, hh - c), (hw - c, hh), (-hw + c, hh), (-hw, hh - c), (-hw, -hh + c), (-hw + c, -hh), (hw - c, -hh) }
            : new[] { (hw, -hh), (hw, hh), (-hw, hh), (-hw, -hh) };
        Vector3 At(Vector3 o, (float U, float V) p) => o + u * p.U + v * p.V;
        for (var k = 0; k < sec.Length; k++)
        {
            var p = sec[k]; var q = sec[(k + 1) % sec.Length];
            var mid = new Vector2((p.Item1 + q.Item1) / 2, (p.Item2 + q.Item2) / 2);
            var edge = new Vector2(q.Item1 - p.Item1, q.Item2 - p.Item2);
            var n2 = Vector2.Normalize(new Vector2(edge.Y, -edge.X));
            if (Vector2.Dot(n2, mid) < 0) n2 = -n2;
            var normal = u * n2.X + v * n2.Y;
            if (!GrowCullSeen(normal)) continue;
            HotelKit.Face(m, f, normal, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        foreach (var (o, n) in new[] { (a, -d), (b, d) })
        {
            if (!GrowCullSeen(n)) continue;
            var pts = sec.Select(p => At(o, p)).ToArray();
            var e = ends ?? f;
            if (pts.Length == 4) HotelKit.Face(m, e, n, pts);
            else { HotelKit.Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); HotelKit.Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); HotelKit.Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
        }
    }
    // an upright post (square, chamfered) from a foot up to `top`
    private static void GrowPost(CarMesh m, Vector3 foot, float top, float w, Finish f, float c = -1)
        => GrowBeam(m, foot, new Vector3(foot.X, top, foot.Z), CropX, w, w, c < 0 ? w * 0.18f : c, f);
    // a bar along x / along z (square to the axes), its middle line at (y, z) / (y, x)
    private static void GrowAlongX(CarMesh m, float x0, float x1, float y, float z, float w, float h, Finish f, float c = -1)
        => GrowBeam(m, new Vector3(x0, y, z), new Vector3(x1, y, z), CropZ, w, h, c < 0 ? MathF.Min(w, h) * 0.18f : c, f);
    private static void GrowAlongZ(CarMesh m, float z0, float z1, float y, float x, float w, float h, Finish f, float c = -1)
        => GrowBeam(m, new Vector3(x, y, z0), new Vector3(x, y, z1), CropX, w, h, c < 0 ? MathF.Min(w, h) * 0.18f : c, f);

    // A panel (a sign, a door, a hatch) on a face: a raised bevelled plate `t` thick, (w by h) in its face's (u, v), its middle at `c`
    private static void GrowPanel(CarMesh m, Vector3 c, Vector3 normal, Vector3 u, float w, float h, float t, Finish f, Finish? face = null)
    {
        var n = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
        var v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, CropY) < 0 && MathF.Abs(n.Y) < 0.9f) v = -v;
        var b = MathF.Min(t, MathF.Min(w, h) * 0.2f);
        Vector3 P(float a, float bb, float d) => c + u * a + v * bb + n * d;
        float hw = w / 2, hh = h / 2;
        HotelKit.Face(m, face ?? f, n, P(-hw + b, -hh + b, t), P(hw - b, -hh + b, t), P(hw - b, hh - b, t), P(-hw + b, hh - b, t));
        // the four bevels round its face
        HotelKit.Face(m, f, Vector3.Normalize(n + u), P(hw - b, -hh + b, t), P(hw, -hh, 0), P(hw, hh, 0), P(hw - b, hh - b, t));
        HotelKit.Face(m, f, Vector3.Normalize(n - u), P(-hw + b, -hh + b, t), P(-hw, -hh, 0), P(-hw, hh, 0), P(-hw + b, hh - b, t));
        HotelKit.Face(m, f, Vector3.Normalize(n + v), P(-hw + b, hh - b, t), P(hw - b, hh - b, t), P(hw, hh, 0), P(-hw, hh, 0));
        HotelKit.Face(m, f, Vector3.Normalize(n - v), P(-hw + b, -hh + b, t), P(hw - b, -hh + b, t), P(hw, -hh, 0), P(-hw, -hh, 0));
    }
    // A frame on a face (a door's stiles and rails round its glass, a board's moulding, a hatch's surround): (w by h) in its face's (u, v),
    // its middle at `c`, its bars `bar` wide and `t` proud -- each side an outer bevel up from the face, its flat, an inner bevel down to what
    // it frames (set a third of `t` proud: pass that to what goes inside) -- twelve faces, each its own corners
    private static void GrowFrame(CarMesh m, Vector3 c, Vector3 normal, Vector3 u, float w, float h, float t, float bar, Finish f, Finish? flat = null)
    {
        var n = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
        var v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, CropY) < 0 && MathF.Abs(n.Y) < 0.9f) v = -v;
        var b = MathF.Min(t, bar * 0.3f);
        float hw = w / 2, hh = h / 2;
        // the four rings: the outer edge on the face, the flat's outer and inner edges, the inner edge down on what it frames
        (float In, float D)[] rings = { (0, 0), (b, t), (bar - b, t), (bar, t * 0.33f) };
        Vector3 P(int ring, int corner)
        {
            var (inset, d) = rings[ring];
            float a = (corner is 0 or 3 ? -1 : 1) * (hw - inset), bb = (corner is 0 or 1 ? -1 : 1) * (hh - inset);
            return c + u * a + v * bb + n * d;
        }
        Vector3[] outward = { -v, u, v, -u };
        for (var side = 0; side < 4; side++)
        {
            int c0 = side, c1 = (side + 1) % 4;
            HotelKit.Face(m, f, Vector3.Normalize(n + outward[side]), P(0, c0), P(0, c1), P(1, c1), P(1, c0));
            HotelKit.Face(m, flat ?? f, n, P(1, c0), P(1, c1), P(2, c1), P(2, c0));
            HotelKit.Face(m, f, Vector3.Normalize(n - outward[side]), P(2, c0), P(2, c1), P(3, c1), P(3, c0));
        }
    }

    // a glowing rectangle on a face (a screen, a label, a lamp's lens): its middle, its face's normal and across-way, its size
    private static void GrowLit(CarMesh m, int colour, Vector3 c, Vector3 normal, Vector3 u, float w, float h)
    {
        var n = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
        var v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, CropY) < 0 && MathF.Abs(n.Y) < 0.9f) v = -v;
        CropGlow(m, colour, n, c - u * w / 2 - v * h / 2, c + u * w / 2 - v * h / 2, c + u * w / 2 + v * h / 2, c - u * w / 2 + v * h / 2);
    }

    // ---- round things

    // a straight tube from a to b, tapering r0 to r1 (CropTube's path form)
    private static void CropTube(CarMesh m, Vector3 a, Vector3 b, float r0, float r1, Finish f, int sides) => CropTube(m, new[] { a, b }, r0, r1, f, sides);

    // A turned thing along any axis (CropLathe: only its seen panels)
    private static void GrowLathe(CarMesh m, Vector3 origin, Vector3 axis, (float R, float Y)[] profile, int n, Func<int, Finish> f, float phase = 0.5f)
    {
        var d = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(d, u);
        CropLathe(m, origin, d, u, v, profile, n, f, phase);
    }
    private static void GrowLathe(CarMesh m, Vector3 origin, Vector3 axis, (float R, float Y)[] profile, int n, Finish f, float phase = 0.5f)
        => GrowLathe(m, origin, axis, profile, n, _ => f, phase);
    // a cylinder from a to b, its ends' edges rounded a little (a pipe's length, a roller, a tank lying down), its ends closed
    private static void GrowCylinder(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 8, Finish? ends = null)
    {
        var len = Vector3.Distance(a, b);
        var e = MathF.Min(r * 0.2f, len * 0.1f);
        var ef = ends ?? f;
        GrowLathe(m, a, b - a, new[] { (0f, 0f), (r - e, 0f), (r, e), (r, len - e), (r - e, len), (0f, len) }, n, k => k is 0 or 4 ? ef : f);
    }
    // a pipe along a path (rings shared: lit round), `n` sides; its joints' flanges (a ring a little proud) at the path's points if asked
    private static void GrowPipe(CarMesh m, Vector3[] path, float r, Finish f, int n = 6, bool flanges = false, Finish? flange = null)
    {
        CropTube(m, path, r, r, f, n);
        if (!flanges) return;
        for (var i = 0; i < path.Length; i += path.Length - 1)
        {
            var d = i == 0 ? path[1] - path[0] : path[i] - path[i - 1];
            GrowFlange(m, path[i], d, r, flange ?? f, n);
        }
    }
    private static void GrowPipe(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 6, bool flanges = false) => GrowPipe(m, new[] { a, b }, r, f, n, flanges);
    // a flange (a joint's collar): a short ring proud of a pipe, at `at` across `along`
    private static void GrowFlange(CarMesh m, Vector3 at, Vector3 along, float r, Finish f, int n = 6)
    {
        var d = Vector3.Normalize(along);
        GrowLathe(m, at - d * r * 0.3f, d, new[] { (r * 1.02f, 0f), (r * 1.45f, r * 0.1f), (r * 1.45f, r * 0.5f), (r * 1.02f, r * 0.6f) }, n, f);
    }
    // A valve on a pipe: its body (a ball), the bonnet up `up`, a handwheel (a ring on spokes) or a lever handle across the top
    private static void GrowValve(CarMesh m, Vector3 at, Vector3 along, Vector3 up, float r, Finish handle, bool wheel = true)
    {
        var d = Vector3.Normalize(along);
        var u = Vector3.Normalize(up);
        GrowLathe(m, at - d * r * 1.4f, d, new[] { (r * 1.05f, 0f), (r * 1.5f, r * 0.15f), (r * 1.5f, r * 0.5f), (r * 1.4f, r * 1.4f), (r * 1.5f, r * 2.3f), (r * 1.5f, r * 2.65f), (r * 1.05f, r * 2.8f) }, 6, GrowBrass);
        GrowLathe(m, at + u * r * 1.1f, u, new[] { (r * 0.6f, 0f), (r * 0.6f, r * 1.2f), (r * 0.25f, r * 1.3f), (r * 0.25f, r * 1.9f) }, 5, GrowSteelDark);
        var top = at + u * r * 3f;
        if (wheel)
        {
            // the handwheel: a ring of a tube round the spindle, a spoke
            var a = Vector3.Normalize(Vector3.Cross(u, d));
            var ring = Enumerable.Range(0, 7).Select(k => { var t = k * MathF.Tau / 6; return top + (a * MathF.Cos(t) + d * MathF.Sin(t)) * r * 1.9f; }).ToArray();
            CropTube(m, ring, r * 0.25f, r * 0.25f, handle, 3);
            CropTube(m, top - a * r * 1.9f, top + a * r * 1.9f, r * 0.15f, r * 0.15f, handle, 3);
        }
        else GrowBeam(m, top, top + Vector3.Normalize(Vector3.Cross(u, d)) * r * 4, u, r * 0.5f, r * 0.35f, r * 0.08f, handle);
    }
    // A pressure gauge: a stub, the round case facing `facing`, its white dial (unlit) and needle
    private static void GrowGauge(CarMesh m, Vector3 at, Vector3 facing, float r = 50)
    {
        var n = Vector3.Normalize(facing);
        GrowLathe(m, at, n, new[] { (0f, -r * 0.4f), (r, -r * 0.35f), (r * 1.08f, r * 0.2f), (r * 0.9f, r * 0.35f) }, 6, GrowBlack);
        var u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(n, u);
        var face = at + n * (r * 0.33f);
        var dial = Enumerable.Range(0, 6).Select(k => { var t = k * MathF.Tau / 6; return face + (u * MathF.Cos(t) + v * MathF.Sin(t)) * r * 0.85f; }).ToArray();
        CropGlow(m, GrowGlowWarm, n, dial[0], dial[1], dial[2], dial[3]);
        CropGlow(m, GrowGlowWarm, n, dial[0], dial[3], dial[4], dial[5]);
        var nd = face + n * 2;
        CropGlow(m, GrowGlowRed, n, nd - u * r * 0.06f, nd + u * r * 0.06f, nd + (u * 0.5f + v * 0.6f) * r * 0.9f);
    }
    // An electric motor along `axis` from `foot` (its fan end): the cowl, the finned body (ribs proud by turns), the end shield, the shaft;
    // its terminal box on top
    private static void GrowMotor(CarMesh m, Vector3 fanEnd, Vector3 axis, float r, float len, Finish f, Finish? cowl = null)
    {
        var d = Vector3.Normalize(axis);
        // (the cowl, two fins proud, the end shield, the shaft)
        var p = new (float, float)[] { (0f, 0f), (r * 0.92f, 0f), (r * 1.02f, len * 0.2f), (r * 0.95f, len * 0.24f), (r * 1.07f, len * 0.42f), (r * 0.97f, len * 0.5f), (r * 1.07f, len * 0.68f),
            (r * 0.96f, len * 0.76f), (r * 0.7f, len), (r * 0.2f, len * 1.1f), (0f, len * 1.12f) };
        GrowLathe(m, fanEnd, d, p, r > 90 ? 8 : 6, k => k < 2 ? (cowl ?? GrowSteelDark) : f);
        var up = Vector3.Normalize(CropY - d * Vector3.Dot(CropY, d));
        HotelKit.HardBox(m, fanEnd + d * len * 0.55f + up * (r * 1.12f), new Vector3(r * 0.8f, r * 0.45f, r * 0.8f), f);
    }
    // A tank standing on its foot: its wall `r` round, `h` tall, ribbed (a hoop every `rib`), its top domed; its colour by band
    private static void GrowTank(CarMesh m, Vector3 foot, float r, float h, Finish wall, Finish? top = null, float rib = 0, int n = 12, float dome = 0.25f)
    {
        var p = new List<(float, float)> { (r * 0.96f, 0f), (r, r * 0.04f) };
        if (rib > 0)
            for (var y = rib; y < h - rib * 0.5f; y += rib) { p.Add((r, y - 30)); p.Add((r * 1.025f, y - 12)); p.Add((r * 1.025f, y + 12)); p.Add((r, y + 30)); }
        p.Add((r, h)); p.Add((r * 0.85f, h + r * dome * 0.55f)); p.Add((r * 0.45f, h + r * dome * 0.92f)); p.Add((0f, h + r * dome));
        var count = p.Count;
        GrowLathe(m, foot, CropY, p.ToArray(), n, k => k >= count - 4 ? (top ?? wall) : wall);
    }

    // A ball of foliage (a lump of leaves): a ball `r` round squashed by `tall`, its points pushed in and out a little (seeded) so its tiles
    // tilt every way, its points shared (each tile lit by its corners: the top lit, the east side dark), each tile a colour of the crop's
    // greens; only the tiles the camera sees made
    private static void GrowBlob(CarMesh m, Vector3 c, float r, int seed, Func<int, int> colour, float tall = 0.9f, float light = 1f, int n = 7, int rings = 4, float rough = 0.18f)
    {
        m.Light = light;
        var made = new Dictionary<(int, int), int>();
        Vector3 Where(int k, int j)
        {
            var t = MathF.PI * k / rings;
            var a = (j + k * 0.37f) * MathF.Tau / n;
            var jit = k == 0 || k == rings ? 0 : (CropRand(seed + k * 17, j) - 0.5f) * 2 * rough;
            var rr = r * (1 + jit);
            return c + new Vector3(MathF.Sin(t) * MathF.Cos(a) * rr, -MathF.Cos(t) * r * tall * (1 + jit * 0.5f), MathF.Sin(t) * MathF.Sin(a) * rr);
        }
        int Pt(int k, int j)
        {
            j = k == 0 || k == rings ? 0 : ((j % n) + n) % n;
            if (made.TryGetValue((k, j), out var h)) return h;
            return made[(k, j)] = m.P(0, Where(k, j));
        }
        var face = 0;
        for (var k = 0; k < rings; k++)
            for (var j = 0; j < n; j++)
            {
                int[] hs = k == 0 ? new[] { Pt(0, 0), Pt(1, j + 1), Pt(1, j) }
                    : k == rings - 1 ? new[] { Pt(k, j), Pt(k, j + 1), Pt(rings, 0) }
                    : new[] { Pt(k, j), Pt(k, j + 1), Pt(k + 1, j + 1), Pt(k + 1, j) };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                var outward = Vector3.Normalize(mid - c);
                if (!CropSeen(outward)) { face++; continue; }
                // (a quad split into two triangles where it's bent: each its own slope)
                var col = colour(face++);
                if (hs.Length == 4) { m.In(new[] { hs[0], hs[1], hs[2] }, col, mid + outward * 1000); m.In(new[] { hs[0], hs[2], hs[3] }, col, mid + outward * 1000); }
                else m.In(hs, col, mid + outward * 1000);
            }
    }
    // a green for a lump's tile: mostly the crop's `base` a step up or down, now and then a dark fold, the odd one lit by the lamps (`lit`)
    private static Func<int, int> GrowGreens(int seed, int @base, int lit = -1, float litShare = 0.12f)
        => i =>
        {
            var r = CropRand(seed, i * 7 + 3);
            if (lit >= 0 && r < litShare) return lit;
            if (r < litShare + 0.15f) return @base - 1;
            return @base + (int)(CropRand(seed + 11, i * 5 + 1) * 2.2f);
        };

    // A railing along a path of posts' feet: posts (round tubes) `h` tall, a top rail and a knee rail between them, a toe board along the
    // foot if asked; the posts' caps
    private static void GrowRailing(CarMesh m, Vector3[] feet, float h, Finish f, bool toe = false, Finish? toeFinish = null)
    {
        foreach (var p in feet) CropTube(m, p, p + CropY * h, 22, 22, f, 4);
        for (var k = 0; k + 1 < feet.Length; k++)
        {
            var (a, b) = (feet[k], feet[k + 1]);
            CropTube(m, a + CropY * (h - 20), b + CropY * (h - 20), 22, 22, f, 5);
            CropTube(m, a + CropY * (h * 0.5f), b + CropY * (h * 0.5f), 16, 16, f, 4);
            if (toe)
            {
                var side = Vector3.Normalize(Vector3.Cross(CropY, b - a));
                GrowBeam(m, a + CropY * 50, b + CropY * 50, CropY, 100, 12, 3, toeFinish ?? GrowYellow);
            }
        }
    }

    // A caged bulkhead lamp facing `facing`: its cast base, the glass dome glowing, three cage bars over it
    private static void GrowBulkhead(CarMesh m, Vector3 at, Vector3 facing, float r = 70, int glow = GrowGlowWarm)
    {
        var n = Vector3.Normalize(facing);
        GrowLathe(m, at, n, new[] { (r * 1.1f, 0f), (r * 1.15f, r * 0.2f), (r * 1.0f, r * 0.35f) }, 8, GrowSteelDark);
        var u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(n, u);
        CropLatheGlow(m, at + n * r * 0.3f, n, u, v, new[] { (r * 0.85f, 0f), (r * 0.8f, r * 0.35f), (r * 0.5f, r * 0.62f), (0f, r * 0.72f) }, 8, k => k == 0 ? glow : GrowGlowWhite);
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.PI / 3;
            var w = u * MathF.Cos(a) + v * MathF.Sin(a);
            CropTube(m, new[] { at + n * r * 0.3f + w * r * 0.95f, at + n * r * 0.75f + w * r * 0.75f, at + n * r * 0.95f, at + n * r * 0.75f - w * r * 0.75f, at + n * r * 0.3f - w * r * 0.95f }, 6, 6, GrowSteelDark, 3);
        }
    }

    // a hazard band: yellow and black diagonal stripes on a face (unlit: paint that must read)
    private static void GrowStripes(CarMesh m, Vector3 c, Vector3 normal, Vector3 u, float w, float h, int stripes)
    {
        var n = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
        var v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, CropY) < 0 && MathF.Abs(n.Y) < 0.9f) v = -v;
        var step = w / stripes;
        for (var k = 0; k < stripes; k++)
        {
            var x0 = -w / 2 + k * step;
            var colour = k % 2 == 0 ? GrowGlowYellow - 1 : GrowInk + 1;
            CropGlow(m, colour, n, c + u * x0 - v * h / 2 + n, c + u * (x0 + step) - v * h / 2 + n, c + u * (x0 + step * 0.4f) + v * h / 2 + n, c + u * (x0 - step * 0.6f) + v * h / 2 + n);
        }
    }

    // A box truss (a conveyor's gallery, a pipe bridge's span): four chords from a to b at the corners of (w across `side`, h deep), the
    // verticals every `bay`, a diagonal in each bay's sides
    private static void GrowTruss(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float bay, float chord, Finish f, bool top = true)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
        var v = Vector3.Cross(d, u);
        if (v.Y < 0) v = -v;
        var len = Vector3.Distance(a, b);
        var corners = new[] { (U: -w / 2, V: -h / 2), (U: w / 2, V: -h / 2), (U: w / 2, V: h / 2), (U: -w / 2, V: h / 2) };
        foreach (var (cu, cv) in corners)
            if (top || cv < 0) GrowBeam(m, a + u * cu + v * cv, b + u * cu + v * cv, v, chord, chord, chord * 0.15f, f);
        var bays = Math.Max(1, (int)MathF.Round(len / bay));
        for (var k = 0; k <= bays; k++)
        {
            var o = a + d * len * k / bays;
            foreach (var cu in new[] { -w / 2, w / 2 })
                CropTube(m, o + u * cu - v * h / 2, o + u * cu + v * h / 2, chord * 0.35f, chord * 0.35f, f, 3);
            if (k == bays) continue;
            var o2 = a + d * len * (k + 1) / bays;
            foreach (var cu in new[] { -w / 2, w / 2 })
                CropTube(m, o + u * cu + v * (k % 2 == 0 ? -h / 2 : h / 2), o2 + u * cu + v * (k % 2 == 0 ? h / 2 : -h / 2), chord * 0.3f, chord * 0.3f, f, 3);
        }
    }
}

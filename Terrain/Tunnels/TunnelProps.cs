using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Francos' tunnels' own bodies (the user, 2026-12-08: "We need to improve the existing tunnes on the island of the franco's also to make
// them more tunnel like"): what a real mine's or a utility tunnel's passages have, on an entity of the tunnels' own (CitadelProps.InstallOwn)
// -- FrancoTunnels places them (FrancoTunnels.Props.cs). Each stands on the floor at its origin, built as it is placed (all at beta 0: the
// engine never turns a box with its actor), its faces the camera never sees (those facing north, west or down: the interiors' camera looks
// from the south-east, 30 degrees down) left out. The families, each in a file and a range of numbers of its own:
//   - TunnelProps.Timber.cs   1-39    the square sets across the passages (posts, cap, braces, lagging, iron, a work lamp, the cable and
//                                     the pipe along the far wall), the doors' portals; TunnelProps.Stops.cs (20-29) boxes with nothing
//                                     drawn that stop him at their posts, jambs and doors
//   - TunnelProps.Rails.cs    40-59   the mine railway from the farm's gate to the refinery tunnel: straights, curves, the buffer stop
//   - TunnelProps.Dressing.cs 60-99   carts, crates, barrels, sacks, the pump, the tool rack, the cable drum, the telephone, ...
//   - TunnelProps.Signs.cs    100-119 the signposts at the junctions, the farm's gate
//   - TunnelProps.Grille.cs   120-129 the refinery's grille across its tunnel's foot, shut till Twinsen has its yard's key
internal static partial class TunnelProps
{
    private const string What = "the Francos' tunnels";

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        TimberBodies.Concat(RailBodies).Concat(DressingBodies).Concat(SignBodies).Concat(StopBodies).Concat(GrilleBodies);
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    // the bodies into the game folder, on the tunnels' own entity: its number (-1: not made) and a line for the log
    public static (int Entity, string Log) Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own);

    // The boxes they stand in (null: the body's own extent)
    public static short[]? Box(int generic) => StopBox(generic) ?? TimberBox(generic) ?? RailBox(generic) ?? DressingBox(generic) ?? SignBox(generic) ?? GrilleBox(generic);

    // (properties, not fields: the parts' static fields are set in no order the language promises, and the signposts' use these)
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // ---- the finishes (palette 42's ramps: a base low enough on its ramp that the light -- up to Light x 9 steps -- keeps it there:
    // (colour % 16) + Light * 9 <= 15). Weathered pit timber (the earth browns), its end grain (the golds), a fresher board, iron (the
    // greys), rust (the red-browns)
    private static readonly Finish Timber = new(1 * 16 + 2, 1f), TimberDark = new(1 * 16 + 1, 0.9f), EndGrain = new(6 * 16 + 4, 0.9f),
        Board = new(6 * 16 + 2, 1f), BoardOld = new(1 * 16 + 3, 1f), Iron = new(3 * 16 + 2, 0.8f), IronLight = new(3 * 16 + 4, 0.9f),
        Rust = new(5 * 16 + 2, 0.9f), Stone = new(14 * 16 + 3, 0.9f), Rubber = new(3 * 16 + 1, 0.5f), Enamel = new(8 * 16 + 3, 0.9f),
        PipeRed = new(4 * 16 + 3, 0.9f), Steel = new(3 * 16 + 4, 1f), SteelBright = new(3 * 16 + 6, 1f);
    // (glowing, drawn as they are: a lamp's bulb, its hot middle)
    private const int Bulb = 15 * 16 + 3, BulbHot = 15 * 16 + 4, Dark = 3 * 16 + 0;

    // ---- the kit: everything built square to the axes or along a line, each face its own corners (hard: lit as the plane it is)

    // (the camera's way, from the scene: south-east and 30 degrees up -- a face turned away from it is never seen)
    private static Vector3 ToCamera => Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f));
    private static bool Seen(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), ToCamera) > -0.04f;

    // a polygon of new points facing `normal`, lit; one drawn as it is
    private static void Face(CarMesh m, Finish f, Vector3 normal, params Vector3[] corners) => HotelKit.Face(m, f, normal, corners);
    private static void Glow(CarMesh m, int colour, Vector3 normal, params Vector3[] corners) => HotelKit.Unlit(m, colour, normal, corners);
    // the body finished: its hard faces the camera never sees left out (CarMesh.CullUnseen) -- once it stands as it's placed
    private static CarMesh Culled(CarMesh m)
    {
        m.CullUnseen(Seen);
        if (m.Count > 1100) throw new InvalidDataException($"{m.Count} points, of the 1,100 a body may have");
        return m;
    }

    // A timber from a to b, w across (along `side`, squared to it) and h deep, its four long edges chamfered `c` -- eight long faces and its
    // two ends, each face its own corners: each catches its own light, as a sawn and weathered baulk does
    private static void Beam(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
        var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        c = MathF.Min(c, MathF.Min(hw, hh) * 0.8f);
        // the section round: (u, v) pairs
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
            Face(m, f, normal, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        foreach (var (o, n) in new[] { (a, -d), (b, d) })
        {
            var pts = sec.Select(p => At(o, p)).ToArray();
            var e = ends ?? f;
            if (pts.Length == 4) Face(m, e, n, pts);
            else { Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
        }
    }
    // an upright post, a timber laid along x, along z: the same, square to the axes
    private static void Post(CarMesh m, Vector3 foot, float top, float w, float d, float c, Finish f) =>
        Beam(m, foot, new Vector3(foot.X, top, foot.Z), X, w, d, c, f, EndGrain);
    private static void AlongX(CarMesh m, float x0, float x1, float y, float z, float h, float d, float c, Finish f, Finish? ends = null) =>
        Beam(m, new Vector3(x0, y, z), new Vector3(x1, y, z), Z, d, h, c, f, ends ?? EndGrain);
    private static void AlongZ(CarMesh m, float z0, float z1, float y, float x, float h, float w, float c, Finish f, Finish? ends = null) =>
        Beam(m, new Vector3(x, y, z0), new Vector3(x, y, z1), X, w, h, c, f, ends ?? EndGrain);

    // a hexagonal bolt head (or a nut) standing off a face at `at` along `normal`
    private static void Bolt(CarMesh m, Vector3 at, Vector3 normal, float r = 22, Finish? f = null)
    {
        var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(normal, u);
        HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.6f), (r * 0.55f, r * 0.85f), (0f, r * 0.9f) }, 6, _ => f ?? IronLight, 0.5f);
    }

    // a ball drawn as it is (a lamp's bulb): smooth rings, unlit, its upper half the hotter colour
    private static void GlowOrb(CarMesh m, Vector3 c, float r, int colour, int colourHot, int n = 6, float tall = 1.3f)
    {
        var rings = new List<int[]>();
        var top = m.P(0, c + Y * r * tall);
        var bottom = m.P(0, c - Y * r * tall);
        foreach (var t in new[] { 0.33f, 0.66f })
        {
            var a = MathF.PI * t;
            rings.Add(Enumerable.Range(0, n).Select(j => { var b = MathF.Tau * j / n; return m.P(0, c + new Vector3(MathF.Sin(a) * r * MathF.Cos(b), MathF.Cos(a) * r * tall, MathF.Sin(a) * r * MathF.Sin(b))); }).ToArray());
        }
        for (var j = 0; j < n; j++)
        {
            var k = (j + 1) % n;
            m.Out(new[] { rings[0][j], rings[0][k], top }, colourHot, c, unlit: true);
            m.Out(new[] { rings[0][j], rings[0][k], rings[1][k], rings[1][j] }, colourHot, c, unlit: true);
            m.Out(new[] { rings[1][j], rings[1][k], bottom }, colour, c, unlit: true);
        }
    }

    // a hanging line (a cable) from a to b sagging `sag` at its middle: a tube of `n` sides, its points shared (round)
    private static void Sagging(CarMesh m, Vector3 a, Vector3 b, float sag, float r, Finish f, int segments = 6, int n = 4)
    {
        var path = Enumerable.Range(0, segments + 1).Select(i => { var t = (float)i / segments; return Vector3.Lerp(a, b, t) - Y * sag * 4 * t * (1 - t); }).ToArray();
        Tube(m, path, r, f, n);
    }
    // a tube along a path (a cable, a pipe bent round), its rings' points shared
    private static void Tube(CarMesh m, Vector3[] path, float r, Finish f, int n = 4)
    {
        m.Light = f.Light;
        var rings = new int[path.Length][];
        for (var i = 0; i < path.Length; i++)
        {
            var d = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(d, u);
            rings[i] = Enumerable.Range(0, n).Select(j => { var a = MathF.Tau * (j + 0.5f) / n; return m.P(0, path[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var i = 0; i + 1 < path.Length; i++)
            for (var j = 0; j < n; j++)
            {
                var k = (j + 1) % n;
                var hs = new[] { rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j] };
                m.Out(hs, f.Colour, (path[i] + path[i + 1]) / 2);
            }
    }
}

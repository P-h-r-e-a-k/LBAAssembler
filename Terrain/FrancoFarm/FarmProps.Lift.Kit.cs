using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's modelling kit (FarmProps.Lift*): heavy steel made to be seen from the farm's camera (high in the south-east). Hard
// things (columns, plates, sheets, beams) are faces with corners of their own, so each is lit as the plane it is and its edges show;
// round things (wheels, hubs, pins, buckets, rods) share their points round them and are lit smoothly. Everything is built in the room's
// own units (world x, y, z, where it stands) and moved to its actor's origin at the end; the faces the camera never sees are left out.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        public static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

        // ---- finishes (the interiors' palette: a base low on its ramp, so colour % 16 + light x 9 <= 15)
        // the structure: machinery green (ramp 9's teal-greens), its shaded side darker; the iron of the chains and the wheels (ramp 3);
        // the wheels' red oxide (ramp 4); the buckets' galvanised steel (ramp 11's slate blue-greys); the muck (ramp 1's earth browns, wet)
        public static readonly Finish Green = new(9 * 16 + 2, 1.0f), GreenDark = new(9 * 16 + 1, 0.9f), GreenInside = new(9 * 16 + 0, 0.7f),
            GreenLit = new(9 * 16 + 3, 1.0f),
            Iron = new(3 * 16 + 2, 1.0f), IronDark = new(3 * 16 + 1, 1.0f), IronBright = new(3 * 16 + 4, 1.0f),
            Red = new(4 * 16 + 3, 1.0f), RedDark = new(4 * 16 + 2, 0.9f),
            Galv = new(11 * 16 + 4, 1.0f), GalvDark = new(11 * 16 + 2, 0.9f), GalvInside = new(11 * 16 + 1, 0.55f),
            Muck = new(1 * 16 + 2, 0.85f), MuckWet = new(1 * 16 + 1, 1.0f), MuckDry = new(1 * 16 + 4, 0.8f), Straw = new(6 * 16 + 6, 0.9f),
            Yellow = new(6 * 16 + 5, 1.0f), Black = new(3 * 16 + 0, 0.6f), Concrete = new(3 * 16 + 4, 0.9f), Rock = new(1 * 16 + 2, 0.9f),
            Board = new(2 * 16 + 4, 0.9f), Timber = new(1 * 16 + 3, 1.0f), Rubber = new(3 * 16 + 1, 0.5f), Copper = new(5 * 16 + 4, 1.0f);
        // (drawn as they are: a lamp's glow, its hot core, a sign's ink, a pilot light)
        public const int Glow = 15 * 16 + 3, GlowCore = 15 * 16 + 11, Ink = 1 * 16 + 1, InkRed = 4 * 16 + 6, LedGreen = 15 * 16 + 7, LedRed = 15 * 16 + 9;

        // ---- the camera: south-east, 30 degrees up -- a face turned away from it is never seen
        private static readonly Vector3 ToCamera = Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f));
        public static bool Seen(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), ToCamera) > -0.04f;

        // (LIFT_POINTS set: how many points each part of a body takes, before the unseen faces go -- on the console)
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CarMesh, int[]> Marks = new();
        public static void Mark(CarMesh m, string what)
        {
            if (Environment.GetEnvironmentVariable("LIFT_POINTS") is null) return;
            if (!Marks.TryGetValue(m, out var last)) Marks.Add(m, last = new[] { 0 });
            Console.Error.WriteLine($"  {what}: {m.Count - last[0]}");
            last[0] = m.Count;
        }

        // A new body of the lift's (one bone), built in the room's units
        public static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = FarmProps.BodyMax };
        // ... finished: its unseen hard faces left out, moved to its actor's origin, within the points and polygons a farm body may have
        public static Body Done(CarMesh m, Vector3 origin, byte[] header, string name)
        {
            m.CullUnseen(Seen);
            m.MoveFrom(0, p => p - origin);
            var body = m.ToBody(header);
            if (body.Vertices.Count > BodyMax || body.Faces.Count > BodyMax)
                throw new InvalidDataException($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, of the {BodyMax} a body may have");
            DrawInOrder(body);
            // (LIFT_DUMP set: the body's points and polygons written to that folder, for checking the engine's drawing order of them)
            if (Environment.GetEnvironmentVariable("LIFT_DUMP") is { } dump)
            {
                var lines = new[] { "nosort" }.Concat(body.Vertices.Select(v => $"v {v.X:0} {v.Y:0} {v.Z:0}"))
                    .Concat(body.Faces.Select(f => $"f {f.Colour} {string.Join(' ', f.Points)}"))
                    .Concat(body.Spheres.Select(s => $"s {s.Colour} {s.Point} {s.Radius}"));
                File.WriteAllLines(Path.Combine(dump, new string(name.Where(char.IsLetterOrDigit).ToArray()) + ".txt"), lines);
            }
            return body;
        }

        // A flat face: left out if the camera never sees it; its corners shared with those of the faces before it in the same plane, lit
        // alike (a seam the light can't show costs no points: the chain's links along a run, a sign's letters, hazard stripes)
        public static void Face(CarMesh m, Finish f, Vector3 normal, params Vector3[] corners) => Flat(m, f.Colour, f.Light, false, normal, corners);
        // the same drawn in its colour as it is (paint, a glow)
        public static void Lit(CarMesh m, int colour, Vector3 normal, params Vector3[] corners) => Flat(m, colour, 0, true, normal, corners);
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CarMesh, Dictionary<(int, int, int, int, int, int, int, bool), int>> Welds = new();
        private static void Flat(CarMesh m, int colour, float light, bool unlit, Vector3 hint, Vector3[] corners)
        {
            var n = Vector3.Zero;
            for (var i = 0; i < corners.Length; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % corners.Length];
                n += new Vector3((a.Y - b.Y) * (a.Z + b.Z), (a.Z - b.Z) * (a.X + b.X), (a.X - b.X) * (a.Y + b.Y));
            }
            n = n.LengthSquared() < 1e-6f ? Vector3.Normalize(hint) : Vector3.Normalize(n);
            if (Vector3.Dot(n, hint) < 0) n = -n;
            if (!Seen(n)) return;
            var welds = Welds.GetOrCreateValue(m);
            m.Light = light;
            var hs = corners.Select(c =>
            {
                var key = ((int)MathF.Round(c.X), (int)MathF.Round(c.Y), (int)MathF.Round(c.Z), (int)MathF.Round(n.X * 100), (int)MathF.Round(n.Y * 100), (int)MathF.Round(n.Z * 100), (int)MathF.Round(light * 100), unlit);
                if (!welds.TryGetValue(key, out var h)) welds[key] = h = m.P(0, c);
                return h;
            }).ToArray();
            var centre = corners.Aggregate(Vector3.Zero, (s, c) => s + c) / corners.Length;
            m.In(hs, colour, centre + n * 1000, unlit);
        }

        // a box from lo to hi (no bottom; no top either if `lid` is false: a column's, lost in a casing), its faces as Face's; its top in
        // its own finish if given
        public static void Box(CarMesh m, Vector3 lo, Vector3 hi, Finish f, Finish? top = null, bool lid = true)
        {
            Vector3 l = Vector3.Min(lo, hi), h = Vector3.Max(lo, hi);
            Vector3 V(float x, float y, float z) => new(x, y, z);
            if (lid) Face(m, top ?? f, Y, V(l.X, h.Y, l.Z), V(h.X, h.Y, l.Z), V(h.X, h.Y, h.Z), V(l.X, h.Y, h.Z));
            Face(m, f, X, V(h.X, l.Y, l.Z), V(h.X, h.Y, l.Z), V(h.X, h.Y, h.Z), V(h.X, l.Y, h.Z));
            Face(m, f, -X, V(l.X, l.Y, l.Z), V(l.X, h.Y, l.Z), V(l.X, h.Y, h.Z), V(l.X, l.Y, h.Z));
            Face(m, f, Z, V(l.X, l.Y, h.Z), V(h.X, l.Y, h.Z), V(h.X, h.Y, h.Z), V(l.X, h.Y, h.Z));
            Face(m, f, -Z, V(l.X, l.Y, l.Z), V(h.X, l.Y, l.Z), V(h.X, h.Y, l.Z), V(l.X, h.Y, l.Z));
        }
        // the same, its top and upright edges chamfered b
        public static void Bevel(CarMesh m, Vector3 lo, Vector3 hi, float b, Finish f, Finish? top = null)
            => HotelKit.BevelBox(m, (lo + hi) / 2, Vector3.Abs(hi - lo), b, f, top);

        // A pressed panel on a sheet (the user, 2026-12-11: "A lot of the farm models look flat and need revisiting" -- the lift's casings
        // were plain sheets): its middle `c` on the sheet's face, `normal` out of it, `right` along it; w by h, standing `proud` of the sheet,
        // its four edges sloping `bevel` wide down to it -- the slope turned up catches the light, the one turned down is in shade, so the
        // sheet reads as pressed steel. Bold enough to show at the game's scale (an interior draws 21 units to a pixel).
        public static void Plate(CarMesh m, Vector3 c, Vector3 normal, Vector3 right, float w, float h, float proud, float bevel, Finish face, Finish? edge = null)
        {
            var up = Vector3.Normalize(Vector3.Cross(normal, right));
            if (up.Y < 0) up = -up;
            Vector3 O(float sx, float sy) => c + right * (sx * w / 2) + up * (sy * h / 2) + normal;
            Vector3 I(float sx, float sy) => c + right * (sx * (w / 2 - bevel)) + up * (sy * (h / 2 - bevel)) + normal * proud;
            var e = edge ?? face;
            Face(m, face, normal, I(-1, -1), I(1, -1), I(1, 1), I(-1, 1));
            Face(m, e, normal + up, O(-1, 1), O(1, 1), I(1, 1), I(-1, 1));
            Face(m, e, normal - up, O(-1, -1), O(1, -1), I(1, -1), I(-1, -1));
            Face(m, e, normal + right, O(1, -1), O(1, 1), I(1, 1), I(1, -1));
            Face(m, e, normal - right, O(-1, -1), O(-1, 1), I(-1, 1), I(-1, -1));
        }

        // A bar from a to b, w across (along `side`, squared to it) and h deep, its four long edges chamfered c: eight long faces and its
        // ends, each its own corners -- a rolled steel bar, a girder's flange, a sawn timber (an end left open where it's against something)
        public static void Beam(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null,
            bool openA = false, bool openB = false)
        {
            var d = Vector3.Normalize(b - a);
            var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
            var v = Vector3.Cross(d, u);
            float hw = w / 2, hh = h / 2;
            c = MathF.Min(c, MathF.Min(hw, hh) * 0.8f);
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
                Face(m, f, u * n2.X + v * n2.Y, At(a, p), At(a, q), At(b, q), At(b, p));
            }
            foreach (var (o, n, open) in new[] { (a, -d, openA), (b, d, openB) })
            {
                if (open) continue;
                var pts = sec.Select(p => At(o, p)).ToArray();
                var e = ends ?? f;
                if (pts.Length == 4) Face(m, e, n, pts);
                else { Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
            }
        }

        // An upright H-section column from y0 to y1 at (x, z): two flanges `w` across facing `facing` (Z: its flanges face south and north, X:
        // east and west) `d` apart, the web between them; each flange's edges chamfered -- heavy rolled steel, its recesses in shade
        public static void Column(CarMesh m, float x, float z, float y0, float y1, Vector3 facing, Finish f, float w = 190, float d = 170, float t = 34)
        {
            var across = facing == Z ? X : Z;
            var c = new Vector3(x, 0, z);
            foreach (var s in new[] { -1f, 1f })
            {
                var mid = c + facing * s * (d / 2 - t / 2);
                Beam(m, mid + Y * y0, mid + Y * y1, across, w, t, 8, f);
            }
            Beam(m, c + Y * y0, c + Y * y1, across, 26, d - 2 * t, 0, new Finish(f.Colour - 1, f.Light * 0.8f));
        }

        // A rod from a to b (round, its points shared: lit smoothly), its ends capped flat -- or open, where they go into something
        public static void Rod(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 6, bool caps = true)
        {
            var d = b - a;
            var len = d.Length();
            var axis = d / len;
            var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(axis, u);
            HotelKit.Lathe(m, a, axis, u, v, caps ? new[] { (0f, 0f), (r, 0f), (r, len), (0f, len) } : new[] { (r, 0f), (r, len) }, n, _ => f);
        }

        // A rivet or a bolt's head on a face at `at`, out along `normal`: four sides and a point (cheap; a row of them reads as a seam)
        public static void Stud(CarMesh m, Vector3 at, Vector3 normal, float r, Finish f)
        {
            var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(normal, u);
            HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.45f), (0f, r * 0.9f) }, 4, _ => f, 0.5f);
        }
        // a hexagonal nut or bolt head (six sides, a chamfered top)
        public static void Nut(CarMesh m, Vector3 at, Vector3 normal, float r, Finish f)
        {
            var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(normal, u);
            HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.7f), (0f, r * 0.7f) }, 6, _ => f, 0.5f);
        }

        // A turned thing round `axis` through `origin` (HotelKit.Lathe): a wheel's rim, a hub, a bearing, a pipe's flange
        public static void Lathe(CarMesh m, Vector3 origin, Vector3 axis, (float R, float Y)[] profile, int n, Finish f, float phase = 0)
        {
            var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(axis, u);
            HotelKit.Lathe(m, origin, axis, u, v, profile, n, _ => f, phase);
        }

        // A tube along a path (a cable, a pipe bent round, a stream of muck), its rings' points shared; its radius from r0 to r1 along it
        public static void Tube(CarMesh m, Vector3[] path, float r0, float r1, Finish f, int n = 5, bool caps = true)
        {
            m.Light = f.Light;
            var rings = new int[path.Length][];
            for (var i = 0; i < path.Length; i++)
            {
                var d = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
                var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? X : Y));
                var v = Vector3.Cross(d, u);
                var r = r0 + (r1 - r0) * i / Math.Max(1, path.Length - 1);
                rings[i] = Enumerable.Range(0, n).Select(j => { var a = MathF.Tau * (j + 0.5f) / n; return m.P(0, path[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
            }
            for (var i = 0; i + 1 < path.Length; i++)
                for (var j = 0; j < n; j++)
                {
                    var k = (j + 1) % n;
                    m.Out(new[] { rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j] }, f.Colour, (path[i] + path[i + 1]) / 2);
                }
            if (!caps) return;
            // the far end closed: a fan round its middle
            var mid = m.P(0, path[^1]);
            for (var j = 0; j < n; j++) m.Out(new[] { rings[^1][j], rings[^1][(j + 1) % n], mid }, f.Colour, path[^2]);
        }

        // A ball (squashed by `tall`), smooth
        public static void Orb(CarMesh m, Vector3 c, float r, Finish f, int n = 6, int rings = 3, float tall = 1) => HotelKit.Orb(m, c, r, f, n, rings, tall);

        // A spoked wheel in the plane across `axis` (a sprocket, a pulley): its rim (`r` its outside, its tread and sides), `spokes` spokes
        // of round bar from the hub to the rim, the hub with its boss either side; `width` its thickness along the axis
        public static void Wheel(CarMesh m, Vector3 centre, Vector3 axis, float r, float width, int spokes, Finish rim, Finish spoke, Finish hub, int n = 12, float phase = 0)
        {
            var hw = width / 2;
            // (its tread and its face towards +axis: the side the camera sees, the wheels all turning on z)
            Lathe(m, centre - axis * hw, axis, new[] { (r, 0f), (r, width), (r - 60, width) }, n, rim, phase);
            var hubR = MathF.Max(60, r * 0.15f);
            Lathe(m, centre - axis * (hw + 30), axis, new[] { (0f, 0f), (hubR, 0f), (hubR, width + 60), (0f, width + 60) }, 6, hub);
            var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(axis, u);
            for (var k = 0; k < spokes; k++)
            {
                var a = MathF.Tau * (k + phase) / spokes;
                var dir = u * MathF.Cos(a) + v * MathF.Sin(a);
                Rod(m, centre + dir * (hubR - 10), centre + dir * (r - 50), MathF.Max(16, r * 0.05f), spoke, 4, caps: false);
            }
        }

        // ---- lettering: a 3 by 5 font, each letter's pixels in as few rectangles as cover them, painted (unlit) on a plane
        private static readonly Dictionary<char, string[]> Glyphs = new()
        {
            ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" }, ['C'] = new[] { "###", "#..", "#..", "#..", "###" },
            ['E'] = new[] { "###", "#..", "##.", "#..", "###" }, ['F'] = new[] { "###", "#..", "##.", "#..", "#.." },
            ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" }, ['K'] = new[] { "#.#", "#.#", "##.", "#.#", "#.#" },
            ['L'] = new[] { "#..", "#..", "#..", "#..", "###" }, ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
            ['N'] = new[] { "##.", "#.#", "#.#", "#.#", "#.#" }, ['P'] = new[] { "##.", "#.#", "##.", "#..", "#.." },
            ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" }, ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." },
            ['U'] = new[] { "#.#", "#.#", "#.#", "#.#", "###" }, ['O'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
            ['S'] = new[] { "###", "#..", "###", "..#", "###" }, ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
            ['D'] = new[] { "##.", "#.#", "#.#", "#.#", "##." }, ['W'] = new[] { "#.#", "#.#", "###", "###", "#.#" },
            ['!'] = new[] { ".#.", ".#.", ".#.", "...", ".#." }, ['-'] = new[] { "...", "...", "###", "...", "..." },
        };
        private static IEnumerable<(int C0, int R0, int C1, int R1)> Rects(string[] g)
        {
            var used = new bool[5, 3];
            for (var r = 0; r < 5; r++)
                for (var c = 0; c < 3; c++)
                {
                    if (g[r][c] != '#' || used[r, c]) continue;
                    var c1 = c;
                    while (c1 + 1 < 3 && g[r][c1 + 1] == '#' && !used[r, c1 + 1]) c1++;
                    var r1 = r;
                    while (r1 + 1 < 5 && Enumerable.Range(c, c1 - c + 1).All(k => g[r1 + 1][k] == '#' && !used[r1 + 1, k])) r1++;
                    for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                    yield return (c, r, c1 + 1, r1 + 1);
                }
        }
        // text centred on `centre`, along `right`, its rows down `down`, pixels `px` big, facing `normal`
        public static void Text(CarMesh m, string text, Vector3 centre, Vector3 right, Vector3 down, float px, Vector3 normal, int colour)
        {
            var width = (text.Length * 4 - 1) * px;
            var pen = centre - right * (width / 2) - down * (2.5f * px);
            foreach (var ch in text)
            {
                if (Glyphs.TryGetValue(ch, out var g))
                    foreach (var (c0, r0, c1, r1) in Rects(g))
                    {
                        Vector3 P(float c, float r) => pen + right * (c * px) + down * (r * px);
                        Lit(m, colour, normal, P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1));
                    }
                pen += right * (4 * px);
            }
        }

        // Hazard stripes (yellow and black, slanting) on a face: the rectangle from `a` along `along` (its length) and `up` (its height),
        // `n` stripes, facing `normal` (painted: drawn as they are, a hair off the face)
        public static void Hazard(CarMesh m, Vector3 a, Vector3 along, float length, Vector3 up, float height, int n, Vector3 normal)
        {
            var w = length / n;
            for (var k = 0; k < n; k++)
            {
                var colour = k % 2 == 0 ? 6 * 16 + 11 : 3 * 16 + 1;
                var s0 = a + along * (k * w) + normal * 2;
                var slant = MathF.Min(w * 0.6f, height * 0.6f);
                Lit(m, colour, normal, s0, s0 + along * w, s0 + along * (w + slant) + up * height, s0 + along * slant + up * height);
            }
        }
    }
}

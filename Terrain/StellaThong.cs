using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain;

// Stella Entities' dancers' thongs (the user, 2026-12-03: "make the strippers sexier and make sure both of the strippers for the private
// show are wearing a skimpy thong"). Until then a thong was the low band of what she wore at her hips recoloured -- the bather's suit's
// lower polygons, a bikini's bottom -- and read as briefs or as a scatter of dark triangles. Now her hips are skin (her rules) and the
// thong is made on them: a string round her hips cut high at the sides, a small triangle at the front narrowing down between her legs,
// and at the back a string with a little T under the waistband.
//
// Each piece of it lies on one of her own polygons -- that polygon cut to the thong's shape (half-spaces: the triangle's sides, the
// waistband's edges, a wedge of the way round her) and lifted a little off it along its facing -- so it is inside that polygon's outline
// and nearer: the engine draws a body's polygons farthest corner first (AFF_OBJ.CPP TestZFar3/4), and the piece always after the skin
// under it. Its points go with the bone of the corner of that polygon nearest them, so the piece bends with her as her skin does.
internal static class StellaThong
{
    // Her thong's fit (body units, as she stands): the crotch's height; the waistband's middle at the front (the triangle's top), at her
    // sides (cut high) and at the back; the triangle's half width at the top and at the crotch; the waistband's half height; the back
    // string's half width and the T's (its height under the waistband); the lift off the skin. Front is +z; ZMid splits front from back
    // (the middle of her hips, front to back -- the axis the waistband goes round). Stars: three gold ones on the triangle (the wizard's).
    public sealed record Fit(float Crotch, float FrontTop, float SideTop, float BackTop, float FrontHalf, float ZMid,
                             float CrotchHalf = 14, float Band = 7, float BackHalf = 6, float TeeHalf = 26, float TeeDrop = 60, float Lift = 3,
                             bool Stars = false);

    private const int StarGold = 100;

    private sealed record Region(string Part, (Vector3 N, float D)[] Planes, Func<Vector3, bool> Takes, bool Trim);

    // Her thong made on `p` (the polygons of her hips, torso and thighs): in `colour`, the waistband in `trim`. Lines for the build's log.
    public static byte[] Dress(PalaceTorturers.Parts p, StellaPerformers.Rig rig, Fit fit, int colour, int trim, List<string>? log = null)
    {
        var world = p.World();
        var bones = new HashSet<int> { rig.Hips, rig.Torso, rig.LegA[0], rig.LegB[0] };
        if (rig.Chest >= 0) bones.Add(rig.Chest);
        // (her polygons there, as they are before anything is added: points, colour, facing)
        var skin = new List<(int[] Points, int Colour)>();
        foreach (var (type, records) in p.Blocks)
        {
            if ((type & 0x4000) != 0) continue;
            var n = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records)
            {
                var points = Enumerable.Range(0, n).Select(k => (int)BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(k * 2))).ToArray();
                if (points.Any(i => i >= p.Points.Count) || !points.Any(i => bones.Contains(p.Points[i].Bone))) continue;
                skin.Add((points, BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(8))));
            }
        }
        // (how far out her skin is round her middle, wedge by wedge, near the waistband: its edges are planes through the band's middle at
        // that distance, so the band's edges meet from one wedge to the next where her skin is)
        var used = skin.SelectMany(q => q.Points).Distinct().Select(i => world[i]).ToList();
        float Out(float deg, float y)
        {
            var near = used.Where(v => MathF.Abs(v.Y - y) < 120 && MathF.Abs(Angle(v, fit.ZMid) - deg) is var d && MathF.Min(d, 360 - d) < 25)
                           .Select(v => new Vector2(v.X, v.Z - fit.ZMid).Length()).OrderBy(r => r).ToList();
            return near.Count == 0 ? 150 : near[near.Count / 2];
        }
        var regions = Regions(fit, Out);
        var e = new GridGirl.Edit(p);
        var made = 0;
        var parts = new Dictionary<string, int>();
        var front = new List<Vector3>();
        foreach (var (points, skinColour) in skin)
        {
            var at = points.Select(i => world[i]).ToArray();
            var facing = PalaceTorturers.Newell(at);
            if (facing.LengthSquared() < 1e-6f) continue;
            facing = Vector3.Normalize(facing);
            foreach (var region in regions)
            {
                if (!region.Takes(facing)) continue;
                var piece = at.ToList();
                foreach (var (n, d) in region.Planes)
                {
                    piece = Clip(piece, n, d);
                    if (piece.Count < 3) break;
                }
                if (piece.Count < 3 || Area(piece) < 6) continue;
                // (each corner with the bone of her polygon's corner nearest it, lifted off her skin)
                var indices = piece.Select(v =>
                {
                    var nearest = points.MinBy(i => Vector3.DistanceSquared(world[i], v));
                    return e.Add(p.Points[nearest].Bone, new[] { v + facing * fit.Lift })[0];
                }).ToList();
                var c = (skinColour & 0xFF00) | (region.Trim ? trim : colour);
                // (a polygon has four corners at most: a fan of quads and a last triangle)
                for (var k = 1; k + 1 < indices.Count; k += 2)
                {
                    var corners = k + 2 < indices.Count ? new[] { indices[0], indices[k], indices[k + 1], indices[k + 2] } : new[] { indices[0], indices[k], indices[k + 1] };
                    e.Face(corners, c, facing);
                    made++;
                }
                parts[region.Part] = parts.GetValueOrDefault(region.Part) + 1;
                if (region.Part == "front") front.AddRange(piece.Select(v => v + facing * fit.Lift));
            }
        }
        // (the wizard's: three little gold stars on the triangle -- spheres, a disc each wherever she's seen from -- a little off it: one in
        // its middle, two smaller either side above)
        if (fit.Stars && front.Count > 0)
        {
            Vector3 OnFront(float x, float y) => front.MinBy(v => (v.X - x) * (v.X - x) + (v.Y - y) * (v.Y - y)) + new Vector3(0, 0, 6);
            var middle = (fit.Crotch + fit.FrontTop) / 2;
            e.AddSphere(rig.Hips, OnFront(0, middle), 9, (skin.FirstOrDefault().Colour & 0xFF00) | StarGold);
            e.AddSphere(rig.Hips, OnFront(-fit.FrontHalf * 0.5f, middle + (fit.FrontTop - middle) * 0.6f), 6, (skin.FirstOrDefault().Colour & 0xFF00) | StarGold);
            e.AddSphere(rig.Hips, OnFront(fit.FrontHalf * 0.5f, middle + (fit.FrontTop - middle) * 0.6f), 6, (skin.FirstOrDefault().Colour & 0xFF00) | StarGold);
        }
        log?.Add($"thong: {made} polygons ({string.Join(", ", parts.Select(kv => $"{kv.Key} {kv.Value}"))})");
        return e.Finish();
    }

    // The thong's shape: the waistband in wedges round her (the wedge's two sides through her middle; its band between two planes through
    // the band's middle at the wedge's sides, lifted and lowered by its half height), the triangle in front, the string and its T behind,
    // and under her, between her legs
    private static float Angle(Vector3 v, float zMid) => MathF.Atan2(v.X, v.Z - zMid) * 180 / MathF.PI;

    private static List<Region> Regions(Fit f, Func<float, float, float> radius)
    {
        var list = new List<Region>();
        var axis = new Vector3(0, 0, f.ZMid);
        // (the waistband's middle round her: flat across the triangle's top, up to her sides, down to her back)
        var frontAngle = 22f;
        float Height(float deg)
        {
            var a = Math.Abs(deg);
            if (a <= frontAngle) return f.FrontTop;
            if (a <= 90) return f.FrontTop + (f.SideTop - f.FrontTop) * Smooth((a - frontAngle) / (90 - frontAngle));
            return f.SideTop + (f.BackTop - f.SideTop) * Smooth((a - 90) / 90);
        }
        static float Smooth(float t) => t * t * (3 - 2 * t);
        static Vector3 Dir(float deg) { var r = deg * MathF.PI / 180; return new Vector3(MathF.Sin(r), 0, MathF.Cos(r)); }
        static Vector3 Tangent(float deg) { var r = deg * MathF.PI / 180; return new Vector3(MathF.Cos(r), 0, -MathF.Sin(r)); }
        const int Wedges = 32;
        for (var k = 0; k < Wedges; k++)
        {
            float a = -180 + k * 360f / Wedges, b = a + 360f / Wedges, m = (a + b) / 2;
            var pa = axis + Dir(a) * radius(a, Height(a)) + new Vector3(0, Height(a), 0);
            var pb = axis + Dir(b) * radius(b, Height(b)) + new Vector3(0, Height(b), 0);
            var n = Vector3.Normalize(Vector3.Cross(pb - pa, Dir(m)));
            if (n.Y < 0) n = -n;
            var planes = new List<(Vector3, float)>
            {
                (-Tangent(a), Vector3.Dot(-Tangent(a), axis)),
                (Tangent(b), Vector3.Dot(Tangent(b), axis)),
                (n, Vector3.Dot(n, pa) + f.Band * n.Y),
                (-n, -(Vector3.Dot(n, pa) - f.Band * n.Y)),
            };
            list.Add(new Region("waistband", planes.ToArray(), v => MathF.Abs(v.Y) < 0.75f, true));
        }
        // the triangle: from under the waistband's front down to the crotch, narrowing
        var top = f.FrontTop - f.Band;
        var slope = (f.FrontHalf - f.CrotchHalf) / Math.Max(1, top - f.Crotch);
        list.Add(new Region("front", new (Vector3, float)[]
        {
            (Vector3.UnitY, top), (-Vector3.UnitY, -f.Crotch),
            (new Vector3(1, -slope, 0), f.CrotchHalf - slope * f.Crotch), (new Vector3(-1, -slope, 0), f.CrotchHalf - slope * f.Crotch),
            (-Vector3.UnitZ, -f.ZMid),
        }, v => v.Y > -0.75f && v.Z > -0.1f, false));
        // behind: the string up from the crotch, and its T under the waistband
        var backTop = f.BackTop - f.Band;
        var teeFoot = backTop - f.TeeDrop;
        list.Add(new Region("back string", new (Vector3, float)[]
        {
            (Vector3.UnitY, teeFoot), (-Vector3.UnitY, -f.Crotch), (Vector3.UnitX, f.BackHalf), (-Vector3.UnitX, f.BackHalf), (Vector3.UnitZ, f.ZMid),
        }, v => v.Y > -0.5f && v.Z < 0.1f, false));
        var teeSlope = (f.TeeHalf - f.BackHalf) / Math.Max(1, f.TeeDrop);
        list.Add(new Region("back T", new (Vector3, float)[]
        {
            (Vector3.UnitY, backTop), (-Vector3.UnitY, -teeFoot),
            (new Vector3(1, -teeSlope, 0), f.BackHalf - teeSlope * teeFoot), (new Vector3(-1, -teeSlope, 0), f.BackHalf - teeSlope * teeFoot),
            (Vector3.UnitZ, f.ZMid),
        }, v => v.Y > -0.5f && v.Z < 0.1f, false));
        // under her: between her legs, front to back
        list.Add(new Region("under", new (Vector3, float)[]
        {
            (Vector3.UnitY, f.Crotch + 40), (Vector3.UnitX, f.CrotchHalf), (-Vector3.UnitX, f.CrotchHalf),
        }, v => v.Y <= -0.75f, false));
        return list;
    }

    // The polygon's part on the plane's side n.v <= d (Sutherland-Hodgman)
    private static List<Vector3> Clip(List<Vector3> poly, Vector3 n, float d)
    {
        var result = new List<Vector3>();
        for (var k = 0; k < poly.Count; k++)
        {
            var a = poly[k]; var b = poly[(k + 1) % poly.Count];
            float da = Vector3.Dot(n, a) - d, db = Vector3.Dot(n, b) - d;
            if (da <= 0) result.Add(a);
            if ((da < 0 && db > 0) || (da > 0 && db < 0)) result.Add(a + (b - a) * (da / (da - db)));
        }
        // (corners closer than a unit: one)
        var clean = new List<Vector3>();
        foreach (var v in result) if (clean.Count == 0 || Vector3.DistanceSquared(clean[^1], v) > 1) clean.Add(v);
        if (clean.Count > 1 && Vector3.DistanceSquared(clean[0], clean[^1]) <= 1) clean.RemoveAt(clean.Count - 1);
        return clean;
    }

    private static float Area(List<Vector3> poly)
    {
        var sum = Vector3.Zero;
        for (var k = 1; k + 1 < poly.Count; k++) sum += Vector3.Cross(poly[k] - poly[0], poly[k + 1] - poly[0]);
        return sum.Length() / 2;
    }
}

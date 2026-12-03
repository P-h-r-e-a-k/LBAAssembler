using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// stellapreview <game folder> <out folder> <scale> [key...]: Stella Entities' dancers -- the seven performers (StellaPerformers.All) and
// the private show's rabbibunny in her thong (StellaStaff) -- as the build makes them from the game folder's bodies (a retail folder will
// do), drawn from four sides (HotelPreview.Draw) into <out>/p<n>.png (the rabbibunny p7), and posed by the keys given of her own routine
// (the pole's, the stage's, the lap dance's) into <out>/p<n>_k<key>.png -- a close look before a build.
internal static class StellaPreview
{
    public static int Run(string[] args)
    {
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        var raw = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(0);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var keys = args.Skip(4).Where(a => int.TryParse(a, out _)).Select(int.Parse).ToArray();
        var only = args.Skip(4).Where(a => a.Length > 1 && a[0] == 'p' && char.IsDigit(a[1])).Select(a => int.Parse(a[1..])).ToHashSet();
        var dancers = StellaPerformers.All.Select((s, k) => (s, StellaPerformers.Make(s, bodies.Read(s.Source)), s.Pole ? StellaPerformers.PoleRoutine() : StellaPerformers.StageRoutine())).ToList();
        dancers.Add((StellaStaff.ThongSpec, StellaStaff.WithoutCorsetTrim(StellaPerformers.Make(StellaStaff.ThongSpec, bodies.Read(StellaStaff.BunnySource))), StellaStaff.LapRoutine()));
        if (args.Contains("points"))
        {
            // (one body's points of the bones named, as it stands: points <game> <out> <scale> points <BODY> bone...)
            var at = Array.IndexOf(args, "points");
            var pp = PalaceTorturers.Parts.Read(bodies.Read(int.Parse(args[at + 1])));
            var ww = pp.World();
            var pivots = pp.Bones.Select(b => b.Pivot).ToHashSet();
            foreach (var b in args.Skip(at + 2).Select(int.Parse))
                for (var i = pp.StartOf(b); i < pp.StartOf(b) + pp.Bones[b].Count; i++)
                    Console.WriteLine($"bone {b} point {i}: ({ww[i].X:0},{ww[i].Y:0},{ww[i].Z:0}){(pivots.Contains(i) ? " pivot" : "")}");
            foreach (var (type, records) in pp.Blocks)
            {
                var k = (type & 0x8000) != 0 ? 4 : 3;
                foreach (var r in records)
                {
                    var pts = Enumerable.Range(0, k).Select(j => (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(j * 2))).ToArray();
                    if (!pts.Any(i => args.Skip(at + 2).Select(int.Parse).Contains(pp.Points[i].Bone))) continue;
                    Console.WriteLine($"  poly c{System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(8)) & 0xFF} type 0x{type:X}: {string.Join(" ", pts.Select(i => $"{i}[{pp.Points[i].Bone}]"))}");
                }
            }
            return 0;
        }
        if (args.Contains("dump"))
        {
            var specs = StellaPerformers.All.Append(StellaStaff.ThongSpec).ToList();
            for (var n = 0; n < specs.Count; n++)
            {
                if (only.Count > 0 && !only.Contains(n)) continue;
                Dump(n, specs[n], StellaPerformers.Dressed(specs[n], bodies.Read(specs[n].Source)));
            }
            return 0;
        }
        for (var n = 0; n < dancers.Count; n++)
        {
            if (only.Count > 0 && !only.Contains(n)) continue;
            var (spec, bytes, routine) = dancers[n];
            var body = Body.Read(bytes, 2);
            var path = Path.Combine(args[2], $"p{n}.png");
            // (a pole dancer stands Reach beside her own spot: drawn round herself)
            HotelPreview.Draw(body, palette, path, scale);
            var w = body.World();
            Console.WriteLine($"p{n} {spec.Name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones, {body.Spheres.Count} spheres; x {w.Min(v => v.X):0}..{w.Max(v => v.X):0} y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0} z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0} -> {path}");
            if (keys.Length == 0) continue;
            var anim = StellaPerformers.Animation(spec, bytes, 0, routine);
            var frames = PalaceTorturers.ReadFrames(anim.Write(body.Bones.Count), body.Bones.Count);
            foreach (var k in keys.Where(k => k < frames.Count))
            {
                var (points, _) = PalaceTorturers.Posed(body, frames[k].Bones);
                var posed = new Body { Game = body.Game, Lit = body.Lit, LightScale = body.LightScale, Header = body.Header, Vertices = body.Vertices.ToList(), Bones = body.Bones.ToList(), Faces = body.Faces.ToList(), Lines = body.Lines.ToList(), Spheres = body.Spheres.ToList(), LimitOverride = body.LimitOverride };
                posed.SetWorld(points);
                HotelPreview.Draw(posed, palette, Path.Combine(args[2], $"p{n}_k{k}.png"), scale);
            }
        }
        return 0;
    }

    // Each bone (its parent, pivot, points' box), its polygons by colour (how many, their middles' heights), its spheres
    private static void Dump(int n, StellaPerformers.Spec spec, PalaceTorturers.Parts p)
    {
        var w = p.World();
        Console.WriteLine($"==== p{n} {spec.Name} (BODY {spec.Source}): {p.Points.Count} points, {p.Bones.Count} bones; rig hips {spec.Rig.Hips} torso {spec.Rig.Torso} chest {spec.Rig.Chest} head {spec.Rig.Head} legs {string.Join(",", spec.Rig.LegA)} / {string.Join(",", spec.Rig.LegB)}");
        var polys = new List<(int[] Pts, int Colour, int Type)>();
        foreach (var (type, records) in p.Blocks)
        {
            var k = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records) polys.Add((Enumerable.Range(0, k).Select(j => (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(j * 2))).ToArray(), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(8)), type));
        }
        string F(Vector3 v) => $"({v.X:0},{v.Y:0},{v.Z:0})";
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var pts = Enumerable.Range(p.StartOf(b), p.Bones[b].Count).Select(i => w[i]).ToList();
            var box = pts.Count == 0 ? "" : $"x {pts.Min(v => v.X):0}..{pts.Max(v => v.X):0} y {pts.Min(v => v.Y):0}..{pts.Max(v => v.Y):0} z {pts.Min(v => v.Z):0}..{pts.Max(v => v.Z):0}";
            var mine = polys.Where(q => p.Points[q.Pts[0]].Bone == b).ToList();
            var cols = string.Join(" ", mine.GroupBy(q => q.Colour & 0xFF).OrderBy(g => g.Key).Select(g =>
            {
                var ys = g.Select(q => q.Pts.Average(i => w[i].Y)).ToList();
                var joint = g.Count(q => q.Pts.Any(i => p.Points[i].Bone != b));
                return $"c{g.Key}x{g.Count()}{(joint > 0 ? $"(j{joint})" : "")}@{ys.Min():0}-{ys.Max():0}";
            }));
            Console.WriteLine($"  bone {b,2} parent {p.Bones[b].Parent,2} pivot {F(w[p.Bones[b].Pivot])} {pts.Count,3} pts {box}  {cols}");
        }
        for (var r = 0; r + 8 <= p.Spheres.Length; r += 8)
        {
            var c = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 2));
            var at = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 4));
            var size = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 6));
            Console.WriteLine($"  sphere bone {p.Points[at].Bone} colour {c & 0xFF} at {F(w[at])} r {size}");
        }
        // (her hips: the polygons with a corner on the hips' bone -- their corners' heights, the crotch (lowest within a quarter of her
        // width of her middle), front and back at her middle line, her width)
        var hipsPolys = polys.Where(q => q.Pts.Any(i => p.Points[i].Bone == spec.Rig.Hips)).ToList();
        var hv = hipsPolys.SelectMany(q => q.Pts).Distinct().Select(i => w[i]).ToList();
        if (hv.Count > 0)
        {
            var width = hv.Max(v => Math.Abs(v.X));
            var mid = hv.Where(v => Math.Abs(v.X) < width * 0.3f).ToList();
            Console.WriteLine($"  HIPS: y {hv.Min(v => v.Y):0}..{hv.Max(v => v.Y):0}, half width {width:0}, crotch {mid.Min(v => v.Y):0}, front z {mid.Max(v => v.Z):0}, back z {mid.Min(v => v.Z):0}; by height (y: half width, front, back):");
            foreach (var g in hv.GroupBy(v => (int)Math.Round(v.Y / 40) * 40).OrderBy(g => g.Key))
                Console.WriteLine($"      y~{g.Key}: x {g.Max(v => Math.Abs(v.X)):0}, z {g.Max(v => v.Z):0}..{g.Min(v => v.Z):0} ({g.Count()})");
        }
        Console.WriteLine($"  lines {p.LineCount}; polygon types {string.Join(",", p.Blocks.Select(bk => $"0x{bk.Type:X}x{bk.Records.Count}"))}");
    }
}

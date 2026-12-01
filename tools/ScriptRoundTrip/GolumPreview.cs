using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// golumpreview <game folder> <palette.bin> <out folder> [generic...]: Golum's throne room's bodies (GolumProps.Bodies) drawn as the
// game's iso camera sees them from four sides (HotelPreview.Draw) into <out>/<generic>.png, and Golum himself sitting and talking
// (GolumProps.MakeGolum, posed by his animations' first keyframes) into <out>/golum_sit.png, golum_talk.png -- a look before a build.
// The game folder's BODY.HQR and ANIM.HQR give the gloom he's made from (a retail folder will do).
internal static class GolumPreview
{
    public static int Run(string[] args)
    {
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        var header = Body.Read(bodies.Read(30), 2, allowStatic: true).Header;
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        var only = args.Skip(4).Where(a => int.TryParse(a, out _)).Select(int.Parse).ToHashSet();
        foreach (var (generic, name, build) in GolumProps.Bodies)
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            var body = build(header);
            var path = Path.Combine(args[3], $"{generic}.png");
            HotelPreview.Draw(body, palette, path);
            var w = body.World();
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons; x {w.Min(v => v.X):0}..{w.Max(v => v.X):0} y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0} z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0} -> {path}");
        }
        if (only.Count > 0 && !args.Contains("golum")) return 0;
        // Golum: his body, and posed by his animations' first keyframes
        var table = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(44);
        var gloomIndex = RaceTrackGuards.BodyOf(table, GolumProps.GloomEntity, 0) ?? 297;
        var golum = GolumProps.MakeGolum(bodies.Read(gloomIndex));
        var entity = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == GolumProps.GloomEntity);
        var basis = LBAAssembler.Terrain.Palace.PalaceTorturers.ReadFrames(HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR")).Read(entity.Anims.First(a => a.Generic == 0).Anim), golum.Bones.Count)[0].Bones;
        HotelPreview.Draw(golum, palette, Path.Combine(args[3], "golum_stand.png"));
        var (sit, talk) = GolumProps.MakeAnims(golum, basis);
        foreach (var (name, anim, frame) in new[] { ("golum_sit", sit, 0), ("golum_look", sit, 2), ("golum_talk", talk, 1) })
        {
            var f = anim.Frames[frame];
            var v = f.Bones.Select(b => b.Type == 1 ? (1, (double)b.X, (double)b.Y, (double)b.Z) : (0, b.X * 2 * Math.PI, b.Y * 2 * Math.PI, b.Z * 2 * Math.PI)).ToArray();
            var (points, _) = LBAAssembler.Terrain.Palace.PalaceTorturers.Posed(golum, v);
            var posed = Clone(golum);
            posed.SetWorld(points);
            HotelPreview.Draw(posed, palette, Path.Combine(args[3], $"{name}.png"));
            Console.WriteLine($"{name}: x {points.Min(p => p.X):0}..{points.Max(p => p.X):0} y {points.Min(p => p.Y):0}..{points.Max(p => p.Y):0} z {points.Min(p => p.Z):0}..{points.Max(p => p.Z):0}");
            // (where his parts are as he sits: hips, belly, legs' ends, feet's lowest, hands, head)
            foreach (var (part, bone) in new[] { ("hips", 2), ("leg R", 17), ("foot R", 19), ("upper L", 13), ("fore L", 14), ("hand L", 15), ("fore R", 10), ("hand R", 11), ("head", 6), ("jaw", 8) })
            {
                var b = golum.Bones[bone];
                var pts = Enumerable.Range(b.Start, b.Count).Select(i => points[i]).ToList();
                Console.WriteLine($"   {part,-8} pivot {Fmt(points[b.Pivot])}  x {pts.Min(p => p.X):0}..{pts.Max(p => p.X):0} y {pts.Min(p => p.Y):0}..{pts.Max(p => p.Y):0} z {pts.Min(p => p.Z):0}..{pts.Max(p => p.Z):0}");
            }
        }
        Console.WriteLine($"golum: {golum.Vertices.Count} points, {golum.Faces.Count} polygons; head as he sits {Fmt(GolumProps.HeadAt(golum, basis))}");
        // the throne with him sat on it, from his place: the pieces and Golum in one picture
        var all = new Body { Game = 2, Lit = true, Header = header, LimitOverride = 30000 };
        var allWorld = new List<Vector3>();
        var scales = new List<float>();
        void Add(Body b, Vector3 offset, Vector3[]? posedPoints = null)
        {
            var w = posedPoints ?? b.World();
            var start = allWorld.Count;
            allWorld.AddRange(w.Select(p => p + offset));
            scales.AddRange(b.LightScale ?? Enumerable.Repeat(1f, w.Length).ToArray());
            foreach (var f in b.Faces) all.Faces.Add(f with { Points = f.Points.Select(p => p + start).ToArray(), PointNormals = null });
        }
        foreach (var g in new[] { GolumProps.Canopy, GolumProps.Dais, GolumProps.ThroneBack, GolumProps.ThroneSeat, GolumProps.ThroneNearArm })
            Add(GolumProps.Bodies.First(b => b.Generic == g).Build(header), Vector3.Zero);
        {
            var f = sit.Frames[0];
            var v = f.Bones.Select(b => b.Type == 1 ? (1, (double)b.X, (double)b.Y, (double)b.Z) : (0, b.X * 2 * Math.PI, b.Y * 2 * Math.PI, b.Z * 2 * Math.PI)).ToArray();
            var (points, _) = LBAAssembler.Terrain.Palace.PalaceTorturers.Posed(golum, v);
            Add(golum, GolumProps.Turn(GolumProps.GolumAt, GolumProps.ThroneBeta), points.Select(p => GolumProps.Turn(p, GolumProps.ThroneBeta)).ToArray());
        }
        all.Vertices = allWorld;
        all.Bones.Add(new Bone(0, allWorld.Count, 0, -1, new byte[8]));
        all.LightScale = scales.ToArray();
        HotelPreview.Draw(all, palette, Path.Combine(args[3], "throne_golum.png"));
        return 0;
    }

    private static string Fmt(Vector3 v) => $"({v.X:0}, {v.Y:0}, {v.Z:0})";

    private static Body Clone(Body b) => new()
    {
        Game = b.Game, Lit = b.Lit, LightScale = b.LightScale, Header = b.Header, Vertices = b.Vertices.ToList(), Bones = b.Bones.ToList(),
        Faces = b.Faces.ToList(), Lines = b.Lines.ToList(), Spheres = b.Spheres.ToList(), LimitOverride = b.LimitOverride,
    };
}

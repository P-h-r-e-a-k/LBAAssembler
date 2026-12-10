using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// lokopreview <game folder> <out folder> [faces]: Rick's bar's guitarist (entity 289's body, BODY.HQR 404) as the game has him (before.png)
// and as Loko (after.png, OtringalLoko.Build), each from four sides as the game's iso camera sees him, lit the engine's way, in the interior
// palette (RESS.HQR 42, every interior's); their heads close up (head_before.png, head_after.png); and both posed in keys of his standing,
// his tune's start, his playing and his flourish (<anim>_<k>.png, Loko; <anim>_<k>_before.png, the game's), with the guitar and his hands
// close up (<anim>_<k>_hands.png). "faces": the game's body's polygons' colours bone by bone.
internal static class LokoPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        if (Environment.GetEnvironmentVariable("LOKO_PALETTE") is { Length: > 0 } palettePath) File.WriteAllBytes(palettePath, palette.SelectMany(c => new[] { c.Item1, c.Item2, c.Item3 }).ToArray());
        var bytes = HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(OtringalLoko.Retail);
        var before = Body.Read(bytes, 2);
        if (args.Length > 3 && args[3] == "faces")
        {
            int BoneOf(int p) => before.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
            foreach (var g in before.Faces.GroupBy(f => BoneOf(f.Points[0])).OrderBy(g => g.Key))
                Console.WriteLine($"bone {g.Key}: " + string.Join(" ", g.GroupBy(f => (f.Colour, f.Material)).Select(c => $"{c.Key.Colour}/t{c.Key.Material}x{c.Count()}")));
            Console.WriteLine($"lines {before.Lines.Count}: " + string.Join(" ", before.Lines.Select(l => $"{l.A}-{l.B}:{l.Colour}")));
            Console.WriteLine($"spheres {before.Spheres.Count}: " + string.Join(" ", before.Spheres.Select(s => $"{s.Point}r{s.Radius}:{s.Colour}")));
            if (before.LightScale is { } ls)
                for (var b = 0; b < before.Bones.Count; b++)
                    Console.WriteLine($"bone {b} light scales: " + string.Join(" ", Enumerable.Range(before.Bones[b].Start, before.Bones[b].Count).Select(i => $"p{i}={ls[i]:0.##}")));
        }
        if (Environment.GetEnvironmentVariable("LOKO_PIVOTS") == "1")
        {
            var w0 = before.World();
            for (var b = 1; b < before.Bones.Count; b++) Console.WriteLine($"bone {b}: parent {before.Bones[b].Parent}, pivot {Fmt(w0[before.Bones[b].Pivot])}, {before.Bones[b].Count} points");
        }
        before.Lit = true;
        HotelPreview.Draw(before, palette, Path.Combine(outDir, "before.png"));
        HotelPreview.Draw(before, palette, Path.Combine(outDir, "head_before.png"), 0.8f, null, v => v.Y > 1250);
        Body? after = null;
        after = OtringalLoko.Build(Body.Read(bytes, 2));
        Console.WriteLine("points: " + string.Join(", ", OtringalLoko.Parts.Select(p => $"{p.Part} {p.Points}")));
        Body? written = null;
        if (after is not null)
        {
            after.Lit = true;
            HotelPreview.Draw(after, palette, Path.Combine(outDir, "after.png"));
            HotelPreview.Draw(after, palette, Path.Combine(outDir, "after_big.png"), 0.45f);
            HotelPreview.Draw(after, palette, Path.Combine(outDir, "head_after.png"), 0.8f, null, v => v.Y > 1250);
            // (written and read back, as the build puts him in BODY.HQR)
            written = Body.Read(after.Write(), 2);
            written.Lit = true;
            Console.WriteLine($"Loko: {after.Vertices.Count} points, {after.Bones.Count} bones, {after.Faces.Count} polygons, {after.Lines.Count} lines, {after.Spheres.Count} spheres (limit {after.Limit})");
        }
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var keys = (Environment.GetEnvironmentVariable("LOKO_KEYS") ?? "1795,1797,1798,1799").Split(',').Select(int.Parse);
        foreach (var anim in keys)
        {
            var frames = PalaceTorturers.ReadFrames(anims.Read(anim), before.Bones.Count);
            Console.WriteLine($"ANIM.HQR {anim}: {frames.Count} keys, {frames.Sum(f => f.Time)} ms");
            // (where his hands are on the guitar at each key: each hand's middle in the guitar's own frame, as the guitar stands)
            var rest = before.World();
            var g = before.Bones[OtringalLoko.Guitar];
            foreach (var (time, key) in frames)
            {
                var (pts, m) = PalaceTorturers.Posed(before, key);
                var r = m[OtringalLoko.Guitar];
                Vector3 InGuitar(Vector3 q)
                {
                    var d = q - pts[g.Pivot];
                    return new Vector3((float)(r[0] * d.X + r[3] * d.Y + r[6] * d.Z), (float)(r[1] * d.X + r[4] * d.Y + r[7] * d.Z), (float)(r[2] * d.X + r[5] * d.Y + r[8] * d.Z)) + rest[g.Pivot];
                }
                Vector3 Mid(int bone) => Enumerable.Range(before.Bones[bone].Start, before.Bones[bone].Count).Select(i => pts[i]).Aggregate(Vector3.Zero, (s, q) => s + q) / before.Bones[bone].Count;
                var check = InGuitar(pts[g.Start]) - rest[g.Start];
                Console.WriteLine($"  {time,4} ms: fret {Fmt(InGuitar(Mid(OtringalLoko.FretHand)))}  strum {Fmt(InGuitar(Mid(OtringalLoko.StrumHand)))}  (check {check.Length():0.0}); world fret {Fmt(Mid(OtringalLoko.FretHand))} strum {Fmt(Mid(OtringalLoko.StrumHand))} head {Fmt(Mid(6))}; guitar x {Fmt(1000 * Axis(r, 0))} y {Fmt(1000 * Axis(r, 1))} z {Fmt(1000 * Axis(r, 2))}");
            }
            var step = Math.Max(1, frames.Count / 6);
            for (var k = 0; k < frames.Count; k += step)
            {
                Pose(before, bytes, frames[k].Bones, palette, Path.Combine(outDir, $"{anim}_{k}_before.png"), false);
                if (written is not null) Pose(written, after!.Write(), frames[k].Bones, palette, Path.Combine(outDir, $"{anim}_{k}.png"), true);
            }
        }
        Console.WriteLine($"guitarist: {before.Vertices.Count} points, {before.Bones.Count} bones, {before.Faces.Count} polygons -> {outDir}");
        return 0;
    }

    private static Vector3 Axis(double[] r, int k) => new((float)r[k], (float)r[3 + k], (float)r[6 + k]);
    private static string Fmt(Vector3 v) => $"({v.X:0}, {v.Y:0}, {v.Z:0})";

    // the body posed by a key (as the engine poses it), drawn from four sides, and (hands) the guitar and his hands close up from the front
    private static void Pose(Body body, byte[] bytes, (int Type, double A, double B, double C)[] key, (byte R, byte G, byte B)[] palette, string path, bool hands)
    {
        var (points, _) = PalaceTorturers.Posed(body, key);
        var posed = Body.Read(bytes, 2);
        posed.Lit = true;
        posed.SetWorld(points);
        HotelPreview.Draw(posed, palette, path);
        if (!hands) return;
        var guitar = Enumerable.Range(posed.Bones[OtringalLoko.Guitar].Start, posed.Bones[OtringalLoko.Guitar].Count).Select(i => points[i]).ToList();
        var lo = guitar.Aggregate(Vector3.Min) - new Vector3(120); var hi = guitar.Aggregate(Vector3.Max) + new Vector3(120);
        HotelPreview.Draw(posed, palette, path.Replace(".png", "_hands.png"), 0.5f, new[] { 0, 3584, 512 },
            v => v.X >= lo.X && v.Y >= lo.Y && v.Z >= lo.Z && v.X <= hi.X && v.Y <= hi.Y && v.Z <= hi.Z);
    }
}

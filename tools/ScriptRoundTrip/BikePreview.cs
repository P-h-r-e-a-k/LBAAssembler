using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// bikepreview <game folder> <out folder> [body=<BODY.HQR entry of his: 1>] [zoom=<n>] [beta=<b>]: Twinsen on his bike (Citadel/TwinsenBike:
// the Comets' riders' bike, his size) without a build -- his body on it at each of the pedalling's keyframes and still, posed as the
// engine poses it, and a Comets rider (CitadelProps.VelodromeBodies) at the same size a unit for the two side by side; each keyframe's
// feet against the pedals and the hands' distance from the drops on the console. The game folder: any with his bodies (the retail one).
internal static class BikePreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        int Arg(string name, int otherwise) => args.Where(a => a.StartsWith(name + "=")).Select(a => int.Parse(a[(name.Length + 1)..])).DefaultIfEmpty(otherwise).First();
        var index = Arg("body", 1); var zoom = Arg("zoom", 14);
        var betas = args.Any(a => a.StartsWith("beta=")) ? new[] { Arg("beta", 0) } : new[] { 1024, 3072, 0, 2560 };
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        var (riding, still, pedalling, _, report) = TwinsenBike.Preview(game, index);
        foreach (var line in report) Console.WriteLine(line);
        Console.WriteLine($"his body on the bike: {riding.Vertices.Count} points, {riding.Bones.Count} bones, {riding.Faces.Count} polygons, {riding.Lines.Count} lines, {riding.Spheres.Count} spheres (limit {riding.Limit})");
        // (a lit colour stays in its ramp of sixteen with all of its points' light: the colour's place in the ramp and nine steps of light)
        var scale = riding.LightScale;
        var over = riding.Faces.Skip(riding.Faces.Count - 0).Count();
        var bad = riding.Faces.Where(f => f.Material == -1 && f.Points.Min() >= riding.Bones[19].Start && f.Colour % 16 + 9 * f.Points.Max(i => scale is null ? 1 : scale[i]) > 15.01f).ToList();
        Console.WriteLine(bad.Count == 0 ? "the bike's colours: each in its ramp at full light" : $"WARNING: {bad.Count} of the bike's polygons leave their ramp at full light: colours {string.Join(" ", bad.Select(f => f.Colour).Distinct())}");
        var bytes = riding.Write();
        var parts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(bytes);
        var rest = parts.World();
        Vector3 Middle(IEnumerable<int> points, Vector3[] of) { var l = points.ToList(); return l.Aggregate(Vector3.Zero, (s, i) => s + of[i]) / l.Count; }
        int[] Of(int bone) => Enumerable.Range(riding.Bones[bone].Start, riding.Bones[bone].Count).ToArray();
        var cranks = Of(20);
        var widest = cranks.Max(i => MathF.Abs(rest[i].X));
        int[] rightPedal = cranks.Where(i => rest[i].X > 0.62f * widest).ToArray(), leftPedal = cranks.Where(i => rest[i].X < -0.62f * widest).ToArray();
        void Shoot(string name, byte[] anim, int frame)
        {
            var posed = CitadelHoverboard.Pose(parts, rest, anim, frame);
            Vector3 rp = Middle(rightPedal, posed), lp = Middle(leftPedal, posed);
            float Sole(int foot) => Of(foot).Min(i => posed[i].Y);
            Vector3 rf = Middle(Of(10), posed), lf = Middle(Of(13), posed);
            Console.WriteLine($"{name} {frame}: right pedal ({rp.X:0},{rp.Y:0},{rp.Z:0}) foot ({rf.X:0},{rf.Y:0},{rf.Z:0}) sole {Sole(10):0}; left pedal ({lp.X:0},{lp.Y:0},{lp.Z:0}) foot ({lf.X:0},{lf.Y:0},{lf.Z:0}) sole {Sole(13):0}; " +
                              $"y {posed.Min(v => v.Y):0}..{posed.Max(v => v.Y):0} z {posed.Min(v => v.Z):0}..{posed.Max(v => v.Z):0}");
            var shown = Body.Read(bytes, 2);
            shown.Lit = true;
            shown.SetWorld(posed);
            HotelPreview.Draw(shown, palette, Path.Combine(outDir, $"{name}_{frame}.png"), zoom * 24f / 512, betas);
        }
        Shoot("still", still, 0);
        for (var f = 0; f < 8; f++) Shoot("pedal", pedalling, f);
        // a Comets rider, the first of its bodies, a unit the same size on the picture
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var rider = CitadelProps.VelodromeBodies(game).First().Item3(header);
        rider.Lit = true;
        Console.WriteLine($"a Comets rider: {rider.Vertices.Count} points, {rider.Faces.Count} polygons, {rider.Lines.Count} lines (limit {rider.Limit})");
        HotelPreview.Draw(rider, palette, Path.Combine(outDir, "rider_0.png"), zoom * 24f / 512, betas);
        return 0;
    }
}

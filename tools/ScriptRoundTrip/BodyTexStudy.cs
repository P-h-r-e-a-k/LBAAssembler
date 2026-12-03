using System.Numerics;
using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// bodytex <OBL file> <body> ...: each textured face of the island's body -- its corners' span (width along, height), which way it faces,
// its texture table entry and the (U, V) box it takes of the object texture page (pixels) -- to pick a retail wall's brick or capping to
// build with (Citadel Island's town walls, 2026-12-03)
internal static class BodyTexStudy
{
    public static int Run(string[] args)
    {
        var obl = HqrArchive.Open(args[1]);
        foreach (var n in args.Skip(2).Where(a => !a.StartsWith("--")).Select(int.Parse))
        {
            var b = Body.Read(obl.Read(n), 2, allowStatic: true);
            Console.WriteLine($"body {n}: {b.Vertices.Count} points, {b.Faces.Count} faces, textures [{string.Join(", ", b.Textures.Select(t => $"0x{t:X8}"))}]");
            var x0 = b.Vertices.Min(v => v.X); var x1 = b.Vertices.Max(v => v.X); var y0 = b.Vertices.Min(v => v.Y); var y1 = b.Vertices.Max(v => v.Y); var z0 = b.Vertices.Min(v => v.Z); var z1 = b.Vertices.Max(v => v.Z);
            Console.WriteLine($"  box x {x0}..{x1} y {y0}..{y1} z {z0}..{z1}, flags 0x{BitConverter.ToInt32(b.Header, 0):X}, light {(b.LightScale is { } ls ? $"{ls.Min():0.##}..{ls.Max():0.##} of 10240" : "10240")}");
            foreach (var (f, i) in b.Faces.Select((f, i) => (f, i)))
            {
                var p = f.Points.Select(k => b.Vertices[k]).ToArray();
                var nrm = Vector3.Normalize(Vector3.Cross(p[1] - p[0], p[2] - p[0]));
                string Dir() => MathF.Abs(nrm.Y) > 0.7f ? (nrm.Y > 0 ? "up" : "down") : MathF.Abs(nrm.X) > MathF.Abs(nrm.Z) ? (nrm.X > 0 ? "+x" : "-x") : (nrm.Z > 0 ? "+z" : "-z");
                var span = $"x {p.Min(v => v.X)}..{p.Max(v => v.X)} y {p.Min(v => v.Y)}..{p.Max(v => v.Y)} z {p.Min(v => v.Z)}..{p.Max(v => v.Z)}";
                if (f.Texture is { } t)
                {
                    var us = t.UV.Where((_, k) => k % 2 == 0).Select(u => u / 256.0).ToArray(); var vs = t.UV.Where((_, k) => k % 2 == 1).Select(v => v / 256.0).ToArray();
                    Console.WriteLine($"  {i,4} tex type {f.Material,2} {Dir(),-4} {span}  handle {t.Handle} uv {us.Min():0.#}..{us.Max():0.#} x {vs.Min():0.#}..{vs.Max():0.#}  [{string.Join(" ", t.UV.Select(u => (u / 256.0).ToString("0.#")))}] colour {f.Colour}");
                }
                if (f.Texture is { } tt && args.Contains("--corners"))
                    for (var k = 0; k < p.Length; k++) Console.WriteLine($"         ({p[k].X},{p[k].Y},{p[k].Z}) uv ({tt.UV[2 * k] / 256.0:0.#}, {tt.UV[2 * k + 1] / 256.0:0.#})");
                else if (args.Contains("--all")) Console.WriteLine($"  {i,4} flat type {f.Material,2} {Dir(),-4} {span} colour {f.Colour}");
            }
        }
        return 0;
    }
}

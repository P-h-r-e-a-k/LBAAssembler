using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// facetally <folder with BODY.HQR> <entry>...: each body's faces tallied by their LBA2 render type, colour and material -- for checking
// which shade ramps a body's polygons use (a colour's ramp is its 16-colour block: colour / 16)
internal static class FaceTallyCommand
{
    public static int Run(string[] args)
    {
        var hqr = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        foreach (var a in args.Skip(2))
        {
            var n = int.Parse(a);
            var body = Body.Read(hqr.Read(n), 2, allowStatic: true);
            Console.WriteLine($"BODY.HQR {n}: {body.Faces.Count} faces, {body.Vertices.Count} points, {body.Bones.Count} bones");
            foreach (var g in body.Faces.GroupBy(f => (f.Lba2Type, f.Colour, f.Material)).OrderBy(g => g.Key.Colour))
                Console.WriteLine($"  type {g.Key.Lba2Type,3} colour {g.Key.Colour,4} (ramp {g.Key.Colour / 16,2} +{g.Key.Colour % 16,2}) material {g.Key.Material,4}: {g.Count()} faces");
        }
        return 0;
    }
}

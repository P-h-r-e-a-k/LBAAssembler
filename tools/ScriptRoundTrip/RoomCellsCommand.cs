using LBAAssembler;
using LBAAssembler.Grids;
using LBAAssembler.Maps;
using LBAAssembler.Lba1;

namespace ScriptRoundTrip;

// roomcells <game> <scene> <x0> <x1> <z0> <z1> [layer0]: an interior scene's grid cells there, each column's layers from layer0 up --
// block.pos and the brick's collision shape (s) -- for checking where walls stop Twinsen (shape 1 solid, others slopes/steps)
internal static class RoomCellsCommand
{
    public static int Run(string[] args)
    {
        var bkg = HqrFile.Parse(File.ReadAllBytes(Path.Combine(args[1], "LBA_BKG.HQR")));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var scene = int.Parse(args[2]);
        var raw = bkg.Read(header.Gri + table[scene * 2 + 1]);
        var library = bkg.Read(header.Bll + raw[0]);
        var cells = Lba1GridCodec.Decode(Lba2GridBackend.ToLba1Shape(raw));
        int x0 = int.Parse(args[3]), x1 = int.Parse(args[4]), z0 = int.Parse(args[5]), z1 = int.Parse(args[6]), y0 = args.Length > 7 ? int.Parse(args[7]) : 0;
        for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
            {
                var parts = new List<string>();
                for (var y = y0; y < GridPaint.Height; y++)
                {
                    var at = ((z * GridPaint.Size + x) * GridPaint.Height + y) * 2;
                    int b = cells[at], p = cells[at + 1];
                    if (b == 0 && p == 0) continue;
                    if (b == 0) { parts.Add($"{y}:inv{p}"); continue; }
                    var e = GridPaint.Entries(library, b).FirstOrDefault(q => q.Pos == p);
                    parts.Add($"{y}:{b}.{p}s{e.Shape}");
                }
                Console.WriteLine($"({x},{z}) {string.Join(" ", parts)}");
            }
        return 0;
    }
}

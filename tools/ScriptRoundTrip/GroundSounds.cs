using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// The ground's footstep sounds (the user, 2026-12-15: "where flowers were previously they had a sound effect when walked on, where we've
// removed flowers we also need to make sure the flowers sound effect is cleaned up also"). A ground triangle's SampleStep (T_HALF_POLY bits
// 8-11) is the step sample the engine plays as Twinsen walks on it outdoors (MAPTOOLS.CPP GiveTerrainCodeJeu -> OBJECT.CPP GereCodesJeu ->
// FICHE.CPP F_LEFT_STEP / F_RIGHT_STEP: sample 30 + step left, 45 + step right; 0 no sound).
//   groundsounds survey <game> <ILE name>: the island's steps -- all of them, by texture tile of the ground atlas and by flat colour bank
//   groundsounds atlas <game> <ILE name> <out.png> [step]: the ground atlas three times its size, the tiles of each step outlined (or one step's only)
//   groundsounds map <ILE> <gx0> <gz0> <gx1> <gz1>: each cell's two triangles' steps (hex; F the flowers' 9, ~ water and other game codes, . not drawn)
//   groundsounds samedraw <a ILE> <b ILE>: whether two builds of an island differ in anything but their triangles' steps (the map, the
//     texture pages, each cube's triangles less their steps, texture definitions, heights, light, decors), and how their steps differ
//   groundsounds trace <ILE> <cube x> <cube z> <engine log>: an objtrace of the hero (objtrace 0) against the ground: each frame's cell, the
//     step of the triangle under him as GiveTerrainCodeJeu picks it in the file, and the ground byte the engine had (code=) -- the runs of each
//   groundsounds decors <game> <ILE name>: the decors' own steps (standing on one), by body
//   groundsounds compare <built ILE> <retail ILE> [cells.csv]: the steps of the triangles the build changed against what they show (the step the
//     retail island gives that look, GroundStepSounds) -- above all the flowers' step (9) left where no flowers are drawn, before (retail) and after
internal static class GroundSounds
{
    public static int Run(string[] args)
    {
        if (args.Length < 4) { Console.WriteLine("groundsounds survey <game> <ILE> | atlas <game> <ILE> <out.png> [step]"); return 1; }
        return args[1] switch
        {
            "survey" => Survey(args[2], args[3]),
            "atlas" => Atlas(args[2], args[3], args[4], args.Length > 5 ? int.Parse(args[5]) : -1),
            "compare" => Compare(args[2], args[3], args.Length > 4 ? args[4] : null),
            "decors" => Decors(args[2], args[3]),
            "samedraw" => SameDraw(args[2], args[3]),
            "trace" => Trace(args[2], int.Parse(args[3]), int.Parse(args[4]), args[5]),
            "map" => Map(args[2], int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5]), int.Parse(args[6])),
            _ => 1,
        };
    }

    private static IslandFile Load(string game, string name) => IslandFile.Load(Path.Combine(game, name.EndsWith(".ILE", StringComparison.OrdinalIgnoreCase) ? name : name + ".ILE"));

    private static IEnumerable<(int Gx, int Gz, int Half, IslandCube Cube, IslandPolygon P)> Triangles(IslandFile island)
    {
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
        {
            if (!cube.HasPolygons) continue;
            for (var z = 0; z < IslandCube.Cells; z++)
                for (var x = 0; x < IslandCube.Cells; x++)
                    for (var h = 0; h < 2; h++)
                        yield return (cx * 64 + x, cz * 64 + z, h, cube, new IslandPolygon(cube.Polygon(x, z, h)));
        }
    }

    private static string Hist(Dictionary<int, int> h) => string.Join(" ", h.OrderByDescending(k => k.Value).Select(k => $"{k.Key}:{k.Value}"));

    private static int Survey(string game, string name)
    {
        var island = Load(game, name);
        var all = new Dictionary<int, int>();
        var tiles = new Dictionary<(int, int, int, int, int), Dictionary<int, int>>();
        var flats = new Dictionary<(int Bank, int Poly), Dictionary<int, int>>();
        var codes = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (_, _, _, cube, p) in Triangles(island))
        {
            if (p.TexFlag == 0 && p.PolyFlag == 0) continue;
            all[p.SampleStep] = all.GetValueOrDefault(p.SampleStep) + 1;
            if (!codes.TryGetValue(p.CodeJeu, out var c)) codes[p.CodeJeu] = c = new();
            c[p.SampleStep] = c.GetValueOrDefault(p.SampleStep) + 1;
            Dictionary<int, int> h;
            if (GroundStepSounds.TileOf(island, cube, p) is { } t) { if (!tiles.TryGetValue(t, out h!)) tiles[t] = h = new(); }
            else { if (!flats.TryGetValue((p.Bank, p.PolyFlag), out h!)) flats[(p.Bank, p.PolyFlag)] = h = new(); }
            h[p.SampleStep] = h.GetValueOrDefault(p.SampleStep) + 1;
        }
        Console.WriteLine($"{name}: drawn triangles by step: {Hist(all)}");
        foreach (var (code, h) in codes.OrderBy(k => k.Key)) Console.WriteLine($"  code {code}: {Hist(h)}");
        Console.WriteLine("textured, by atlas tile (page x0,y0-x1,y1):");
        foreach (var (t, h) in tiles.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item3).ThenBy(k => k.Key.Item2))
            Console.WriteLine($"  p{t.Item1} {t.Item2,3},{t.Item3,3}-{t.Item4,3},{t.Item5,3}  n {h.Values.Sum(),6}  steps {Hist(h)}");
        Console.WriteLine("flat, by bank/polyflag:");
        foreach (var (f, h) in flats.OrderBy(k => k.Key.Bank).ThenBy(k => k.Key.Poly))
            Console.WriteLine($"  bank {f.Bank,2} poly {f.Poly}  n {h.Values.Sum(),6}  steps {Hist(h)}");
        return 0;
    }

    private static int Compare(string builtPath, string retailPath, string? csv)
    {
        var built = IslandFile.Load(builtPath);
        var retail = IslandFile.Load(retailPath);
        var sounds = GroundStepSounds.Learn(retail);
        int changed = 0, lookChanged = 0, land = 0, wrong = 0, unknown = 0;
        int flowerLeft = 0, flowerLeftUnknown = 0, retailFlowerOdd = 0, flowerShownSilent = 0, flowersBuilt = 0, flowersRetail = 0;
        var table = new Dictionary<(int Step, string Look, string Kind), int>();
        // (over the whole island, changed or not -- an island the build made bigger has its cells elsewhere: the Francos')
        int allWrong = 0, allLand = 0; var ownLooks = new Dictionary<int, int>();
        var odd = new List<string>();
        foreach (var (id, cube) in built.Cubes)
        {
            if (!cube.HasPolygons) continue;
            var cells = built.CellsOf(id);
            if (cells.Count == 0) continue;
            var (cx, cz) = cells[0];
            retail.Cubes.TryGetValue(id, out var rcube);
            if (rcube is { HasPolygons: false }) rcube = null;
            for (var z = 0; z < 64; z++)
                for (var x = 0; x < 64; x++)
                    for (var h = 0; h < 2; h++)
                    {
                        var p = new IslandPolygon(cube.Polygon(x, z, h));
                        IslandPolygon? r = rcube is null ? null : new IslandPolygon(rcube.Polygon(x, z, h));
                        // (a flat colour is no ground: its step is the painter's -- GroundStepSounds.Retune -- and only the flowers' is wrong on it)
                        var votes = p.TexFlag == 0 ? null : sounds.VotesFor(built, cube, p);
                        var noFlowers = votes is null || !GroundStepSounds.Owns(votes, GroundStepSounds.Flowers);
                        if (p.SampleStep == GroundStepSounds.Flowers && GroundStepSounds.IsLand(p))
                        {
                            flowersBuilt++;
                            if (noFlowers)
                            {
                                flowerLeft++;
                                if (votes is null) flowerLeftUnknown++;
                                var look = p.TexFlag == 0 ? $"flat bank {p.Bank} poly {p.PolyFlag}" : GroundStepSounds.TileOf(built, cube, p) is { } t ? $"tile p{t.Page} {t.X0} {t.Y0} {t.X1} {t.Y1}" : "tile ?";
                                var was = r is { } r3 ? (r3.TexFlag == 0 ? $"flat bank {r3.Bank} step {r3.SampleStep}" : GroundStepSounds.TileOf(retail, rcube!, r3) is { } rt ? $"tile {rt.X0} {rt.Y0} {rt.X1} {rt.Y1} step {r3.SampleStep}" : "?") : "new cube";
                                odd.Add($"{cx * 64 + x},{cz * 64 + z},{h},{look},{(votes is null ? "?" : GroundStepSounds.Commonest(votes).ToString())},{was}");
                            }
                        }
                        if (r is { } r0 && r0.SampleStep == GroundStepSounds.Flowers && GroundStepSounds.IsLand(r0))
                        {
                            flowersRetail++;
                            if (sounds.VotesFor(retail, rcube!, r0) is not { } rv || !GroundStepSounds.Owns(rv, GroundStepSounds.Flowers)) retailFlowerOdd++;
                        }
                        if (GroundStepSounds.IsLand(p))
                        {
                            allLand++;
                            if (votes is not null && !GroundStepSounds.Owns(votes, p.SampleStep)) allWrong++;
                            if (votes is null) ownLooks[p.SampleStep] = ownLooks.GetValueOrDefault(p.SampleStep) + 1;
                        }
                        var same = r is { } r2 && GroundStepSounds.SameLook(built, cube, p, retail, rcube!, r2);
                        if (same && r!.Value.Raw == p.Raw) continue;
                        changed++;
                        if (!same) lookChanged++;
                        if (!GroundStepSounds.IsLand(p) || same) continue;
                        land++;
                        if (votes is null) { if (p.TexFlag != 0) unknown++; }
                        else if (!GroundStepSounds.Owns(votes, p.SampleStep)) wrong++;
                        if (votes is not null && GroundStepSounds.Owns(votes, GroundStepSounds.Flowers) && !GroundStepSounds.Owns(votes, p.SampleStep)) flowerShownSilent++;
                        var kind = p.TexFlag == 0 ? $"flat bank {p.Bank} poly {p.PolyFlag}" : $"texture {p.TexFlag}";
                        var lookSays = votes is null ? (p.TexFlag == 0 ? "the painter's" : "?") : GroundStepSounds.Owns(votes, p.SampleStep) ? "ok" : $"not its look's ({GroundStepSounds.Commonest(votes)})";
                        table[(p.SampleStep, lookSays, kind)] = table.GetValueOrDefault((p.SampleStep, lookSays, kind)) + 1;
                    }
        }
        Console.WriteLine($"{Path.GetFileName(builtPath)}: {changed} triangles changed, {lookChanged} drawn otherwise, {land} of those land (no game code)");
        Console.WriteLine($"  the flowers' step: {flowersRetail} triangles in the retail file ({retailFlowerOdd} where its look isn't flowers), {flowersBuilt} in the built one");
        Console.WriteLine($"  the flowers' step where no flowers are drawn: {flowerLeft} ({flowerLeftUnknown} of them on a look the retail island hasn't)");
        Console.WriteLine($"  flowers drawn otherwise than before without the flowers' step: {flowerShownSilent}");
        Console.WriteLine($"  textured land drawn otherwise than before: {wrong} with a step its texture hasn't on the retail island, {unknown} on textures the retail island hasn't");
        Console.WriteLine($"  all {allLand} land triangles: {allWrong} textured with a step their texture hasn't on the retail island; the build's own looks (flat colours, the road's tiles) by step: " +
                          string.Join(" ", ownLooks.OrderBy(k => k.Key).Select(k => $"{k.Key}:{k.Value}")));
        Console.WriteLine("  land drawn otherwise than before, by step and look (? = a texture the retail island hasn't):");
        foreach (var ((step, says, kind), n) in table.OrderByDescending(k => k.Value))
            Console.WriteLine($"    step {step,2}  {n,6}  {kind,-22} {says}");
        if (csv is not null)
        {
            File.WriteAllLines(csv, new[] { "gx,gz,half,look,lookstep,retail" }.Concat(odd));
            Console.WriteLine($"  {csv}: {odd.Count} triangles with the flowers' step and no flowers");
        }
        return 0;
    }

    // The decors' own steps (T_DECORS.CodeJeu's low half: what Twinsen's feet play standing on one -- INTEXT.CPP PtrWorldCodeBrick), by body.
    private static int Decors(string game, string name)
    {
        var island = Load(game, name);
        var byStep = new SortedDictionary<int, Dictionary<int, int>>();
        foreach (var (_, cube) in island.Cubes)
            foreach (var d in cube.Decors)
            {
                var step = d.CodeJeu & 15;
                if (!byStep.TryGetValue(step, out var bodies)) byStep[step] = bodies = new();
                bodies[d.Body & 0xFFFF] = bodies.GetValueOrDefault(d.Body & 0xFFFF) + 1;
            }
        foreach (var (step, bodies) in byStep)
            Console.WriteLine($"step {step,2}: {bodies.Values.Sum(),5} decors; bodies {string.Join(" ", bodies.OrderByDescending(b => b.Value).Take(25).Select(b => $"{b.Key}x{b.Value}"))}");
        return 0;
    }

    private static int SameDraw(string pathA, string pathB)
    {
        var a = IslandFile.Load(pathA); var b = IslandFile.Load(pathB);
        var other = new List<string>();
        if (!a.Map.AsSpan().SequenceEqual(b.Map)) other.Add("the cube map");
        if (!a.GroundTexture.AsSpan().SequenceEqual(b.GroundTexture)) other.Add("the ground's texture page");
        if (!a.ObjectTexture.AsSpan().SequenceEqual(b.ObjectTexture)) other.Add("the objects' texture page");
        if (a.GroundPages.Count != b.GroundPages.Count || a.GroundPages.Zip(b.GroundPages).Any(p => !p.First.AsSpan().SequenceEqual(p.Second))) other.Add("the more ground pages");
        if (!a.Cubes.Keys.SequenceEqual(b.Cubes.Keys)) other.Add("the cubes");
        const uint StepBits = 0xFu << 8;
        var steps = new Dictionary<(int, int), int>();
        foreach (var (id, ca) in a.Cubes)
        {
            if (!b.Cubes.TryGetValue(id, out var cb)) continue;
            if (ca.HasPolygons != cb.HasPolygons) { other.Add($"cube {id}: polygons"); continue; }
            for (var i = 0; i < ca.Polygons.Length && ca.HasPolygons; i++)
            {
                if ((ca.Polygons[i] & ~StepBits) != (cb.Polygons[i] & ~StepBits)) { other.Add($"cube {id}: triangle {i} drawn otherwise"); break; }
                if (ca.Polygons[i] != cb.Polygons[i])
                {
                    if (Environment.GetEnvironmentVariable("GS_LIST") is { } want && ((ca.Polygons[i] >> 8) & 15) == uint.Parse(want) && b.CellsOf(id) is { Count: > 0 } where)
                    {
                        var pa = new IslandPolygon(ca.Polygons[i]);
                        var tile = GroundStepSounds.TileOf(a, ca, pa);
                        Console.WriteLine($"    cell {where[0].X * 64 + i / 2 % 64},{where[0].Z * 64 + i / 128} half {i % 2}: step {pa.SampleStep} -> {(cb.Polygons[i] >> 8) & 15}, tex {pa.TexFlag} poly {pa.PolyFlag} bank {pa.Bank} tile {tile}");
                    }
                    var k = ((int)(ca.Polygons[i] >> 8) & 15, (int)(cb.Polygons[i] >> 8) & 15);
                    steps[k] = steps.GetValueOrDefault(k) + 1;
                }
            }
            if (!ca.TextureDefs.AsSpan().SequenceEqual(cb.TextureDefs)) other.Add($"cube {id}: texture definitions");
            if (!ca.Heights.AsSpan().SequenceEqual(cb.Heights)) other.Add($"cube {id}: heights");
            if (!ca.Intensity.AsSpan().SequenceEqual(cb.Intensity)) other.Add($"cube {id}: light");
            if (ca.Decors.Count != cb.Decors.Count || ca.Decors.Zip(cb.Decors).Any(d => !d.First.Raw.AsSpan().SequenceEqual(d.Second.Raw))) other.Add($"cube {id}: decors");
            if (!ca.Info.AsSpan().SequenceEqual(cb.Info)) other.Add($"cube {id}: info");
        }
        Console.WriteLine($"{Path.GetFileName(pathA)} / {Path.GetFileName(pathB)}: " + (other.Count == 0 ? "drawn the same" : $"{other.Count} differences besides the steps: {string.Join("; ", other.Take(12))}"));
        Console.WriteLine($"  {steps.Values.Sum()} triangles' steps differ: {string.Join(" ", steps.OrderByDescending(k => k.Value).Select(k => $"{k.Key.Item1}->{k.Key.Item2}:{k.Value}"))}");
        return other.Count == 0 ? 0 : 2;
    }

    // The triangle under a cube-local place, as the engine picks it (3DEXT/MAPTOOLS.CPP GiveTerrainCodeJeu).
    private static IslandPolygon? Under(IslandCube cube, int x, int z)
    {
        int dx = x >> 9, dz = z >> 9;
        if (dx < 0 || dx > 63 || dz < 0 || dz > 63) return null;
        x &= 511; z &= 511;
        var first = new IslandPolygon(cube.Polygon(dx, dz, 0));
        var second = first.Diagonal ? 511 - x <= z : x >= z;
        return second ? new IslandPolygon(cube.Polygon(dx, dz, 1)) : first;
    }

    private static int Trace(string path, int cubeX, int cubeZ, string log)
    {
        var island = IslandFile.Load(path);
        if (island.CubeAt(cubeX, cubeZ) is not { HasPolygons: true } cube) { Console.WriteLine("no such cube"); return 1; }
        var rx = new System.Text.RegularExpressions.Regex(@"\[obj\] t=(\d+) obj=0 pos=(-?\d+),(-?\d+),(-?\d+) .* genanim=(-?\d+) .* code=0x([0-9a-f]{2})");
        var seen = new HashSet<string>();
        string? run = null; int runFrames = 0, frames = 0, agree = 0, onGround = 0;
        void Flush() { if (run is not null) Console.WriteLine($"  {run}  x{runFrames}"); }
        foreach (var line in File.ReadLines(log))
        {
            var m = rx.Match(line);
            if (!m.Success || !seen.Add(m.Groups[1].Value)) continue;
            int x = int.Parse(m.Groups[2].Value), y = int.Parse(m.Groups[3].Value), z = int.Parse(m.Groups[4].Value);
            var code = Convert.ToInt32(m.Groups[6].Value, 16);
            var ground = IslandOps.Altitude(island, cubeX * (double)IslandFile.CubeSize + x, cubeZ * (double)IslandFile.CubeSize + z);
            var p = Under(cube, x, z);
            frames++;
            var standing = ground is { } g && Math.Abs(y - g) < 64;
            if (standing) onGround++;
            if (standing && p is { } q && (code & 15) == q.SampleStep) agree++;
            var key = $"cell {cubeX * 64 + (x >> 9)},{cubeZ * 64 + (z >> 9)}: file step {(p?.SampleStep.ToString() ?? "?")}{(p?.SampleStep == GroundStepSounds.Flowers ? " (flowers)" : "")}, engine code 0x{code:x2} (step {code & 15}){(standing ? "" : ", off the ground")}";
            if (key != run) { Flush(); run = key; runFrames = 0; }
            runFrames++;
        }
        Flush();
        Console.WriteLine($"{frames} frames, {onGround} on the ground; the engine's step is the file's under him on {agree} of them");
        return 0;
    }

    private static int Map(string path, int x0, int z0, int x1, int z1)
    {
        var island = IslandFile.Load(path);
        Console.WriteLine("      " + string.Concat(Enumerable.Range(x0, x1 - x0 + 1).Select(x => $"{x % 100,3}")));
        for (var gz = z0; gz <= z1; gz++)
        {
            var row = new System.Text.StringBuilder($"{gz,5} ");
            for (var gx = x0; gx <= x1; gx++)
            {
                row.Append(' ');
                if (island.CubeAt(gx / 64, gz / 64) is not { HasPolygons: true } cube) { row.Append("  "); continue; }
                for (var h = 0; h < 2; h++)
                {
                    var p = new IslandPolygon(cube.Polygon(gx % 64, gz % 64, h));
                    row.Append(p.TexFlag == 0 && p.PolyFlag == 0 ? '.' : p.CodeJeu != 0 ? '~' : p.SampleStep == GroundStepSounds.Flowers ? 'F' : "0123456789ABCDEF"[p.SampleStep]);
                }
            }
            Console.WriteLine(row);
        }
        return 0;
    }

    private static int Atlas(string game, string name, string outPng, int only)
    {
        var island = Load(game, name);
        var pal = IslandMapRenderer.LoadPalette(game, Path.GetFileNameWithoutExtension(name));
        var bytes = island.GroundPage(0);
        const int S = 3;
        var px = new byte[256 * S * 256 * S * 4];
        for (var y = 0; y < 256 * S; y++)
            for (var x = 0; x < 256 * S; x++)
            {
                var c = bytes[y / S * 256 + x / S];
                var at = (y * 256 * S + x) * 4;
                px[at] = pal[c * 3 + 2]; px[at + 1] = pal[c * 3 + 1]; px[at + 2] = pal[c * 3]; px[at + 3] = 255;
            }
        // the tiles' commonest step: outlined in a colour of the step's
        var tiles = new Dictionary<(int, int, int, int, int), Dictionary<int, int>>();
        foreach (var (_, _, _, cube, p) in Triangles(island))
            if (GroundStepSounds.TileOf(island, cube, p) is { Item1: 0 } t)
            {
                if (!tiles.TryGetValue(t, out var h)) tiles[t] = h = new();
                h[p.SampleStep] = h.GetValueOrDefault(p.SampleStep) + 1;
            }
        (byte R, byte G, byte B)[] colours =
        {
            (0, 0, 0), (255, 0, 0), (0, 255, 0), (0, 0, 255), (255, 255, 0), (255, 0, 255), (0, 255, 255), (255, 128, 0),
            (128, 0, 255), (255, 255, 255), (0, 128, 0), (128, 128, 255), (255, 128, 128), (128, 64, 0), (64, 64, 64), (0, 64, 128),
        };
        foreach (var (t, h) in tiles)
        {
            var step = h.OrderByDescending(k => k.Value).First().Key;
            if (only >= 0 && step != only) continue;
            var col = colours[step];
            void Put(int x, int y) { if (x < 0 || y < 0 || x >= 256 * S || y >= 256 * S) return; var at = (y * 256 * S + x) * 4; px[at] = col.B; px[at + 1] = col.G; px[at + 2] = col.R; }
            int x0 = t.Item2 * S, x1 = (t.Item4 + 1) * S - 1, y0 = t.Item3 * S, y1 = (t.Item5 + 1) * S - 1;
            for (var x = x0; x <= x1; x++) { Put(x, y0); Put(x, y1); }
            for (var y = y0; y <= y1; y++) { Put(x0, y); Put(x1, y); }
        }
        PngWriter.Write(outPng, px, 256 * S, 256 * S);
        Console.WriteLine($"{outPng}: {tiles.Count} tiles");
        return 0;
    }
}

using System.Numerics;
using LBAAssembler;
using LBAAssembler.Characters;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Moon;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// moonapron <game folder> <out folder> crew|things [scale=<s>] [betas=a,b] [frames=<n>] [tip=<bone>] [<generic>[:<animation>]]...: the Emerald Moon's crew
// outside (ApronSuit) or the things on its apron (ApronThings), straight from the code, as the game's camera sees them in the island's
// palette (RESS.HQR 30): <out>/c<generic>.png as they stand -- or, an animation asked for, c<generic>_<animation>_<nn>.png, `frames` moments
// evenly along its loop, posed the engine's way (tip: where a bone's last point is in each, a pole's end or a broom's).
// moonapron <game folder> <out folder> text <scene>...: a scene's scripts.
internal static class MoonApronPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2]; var crew = args[3] == "crew";
        Directory.CreateDirectory(outDir);
        if (args[3] == "text")
        {
            // (a built scene's scripts, an actor after another, into <out>/s<scene>.txt)
            foreach (var n in args.Skip(4).Select(int.Parse))
            {
                var store = new LBAAssembler.Scenes.SceneStore(LBAAssembler.Scenes.SceneGame.Lba2, game); var model = store.Load(n);
                var scripts = LBAAssembler.LbaScript.SceneScripts.Load(store.LoadRecord(n), n, null);
                File.WriteAllLines(Path.Combine(outDir, $"s{n}.txt"), model.Actors.Select((a, i) => $"==== actor {i}: entity {a.Entity} body {a.Body} at ({a.X},{a.Y},{a.Z}) beta {a.Beta} flags 0x{a.Flags:x} armour {a.Armor}\n{scripts.GetText(i, LBAAssembler.LbaScript.ScriptKind.Life)}\n---- track\n{scripts.GetText(i, LBAAssembler.LbaScript.ScriptKind.Track)}"));
            }
            return 0;
        }
        string? Opt(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        var scale = Opt("scale") is { } sc ? float.Parse(sc, System.Globalization.CultureInfo.InvariantCulture) : 0.16f;
        var betas = Opt("betas")?.Split(',').Select(int.Parse).ToArray();
        var frames = Opt("frames") is { } fr ? int.Parse(fr) : 8;
        var palette = MiscPreview.Palette(game, 30);
        var asked = args.Skip(4).Where(a => !a.Contains('=')).Select(a => a.Split(':')).ToList();
        foreach (var (generic, name, body, anims) in crew ? ApronCrew.Everyone(game) : ApronThings.Everything(game))
        {
            var mine = asked.Where(a => a[0] == generic.ToString()).ToList();
            if (asked.Count > 0 && mine.Count == 0) continue;
            var steps = body.Faces.Where(f => f.Material == -1).Select(f => f.Colour % 16 + 9.4f * f.Points.Max(i => body.LightScale is { } ls ? ls[i] : 1)).DefaultIfEmpty(0).Max();
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones, highest step {steps:0.0}; animations {string.Join(", ", anims.Select(a => $"{a.Generic} {a.Name} {a.TotalMilliseconds} ms"))}");
            if (mine.Count == 0 || mine.Any(a => a.Length == 1)) HotelPreview.Draw(body, palette, Path.Combine(outDir, $"{args[3][0]}{generic}.png"), scale, betas);
            foreach (var a in mine.Where(a => a.Length > 1))
            {
                var anim = anims.First(x => x.Generic == int.Parse(a[1]));
                var skeleton = ApronSuit.Bones(body);
                var rest = body.World();
                // (from the loop's first keyframe round to it again; one that ends on its last, from its start to that)
                var once = anim.LoopFrame > 0 && anim.LoopFrame == anim.Keys.Count - 1;
                var before = once ? 0 : anim.Keys.Take(anim.LoopFrame + 1).Skip(1).Sum(k => k.Milliseconds);
                var loop = once ? anim.Keys.Skip(1).Sum(k => k.Milliseconds) * frames / (double)Math.Max(1, frames - 1) : anim.Keys.Skip(anim.LoopFrame).Sum(k => k.Milliseconds);
                for (var i = 0; i < frames; i++)
                {
                    var pose = anim.PoseAt(before + loop * i / (double)frames);
                    var key = pose.Take(body.Bones.Count).Select((p, b) => p.Type != 0 || b == 0 ? (p.Type, new Vector3((float)p.X, (float)p.Y, (float)p.Z)) : (0, new Vector3((float)p.X, (float)p.Y, (float)p.Z) * 360 / 1024)).ToList();
                    var posed = skeleton.All(skeleton.Pose(key));
                    body.SetWorld(posed);
                    if (Opt("tip") is { } tip && body.Bones[int.Parse(tip)] is var on) Console.WriteLine($"  {i}: {posed[on.Start + on.Count - 1]}");
                    HotelPreview.Draw(body, palette, Path.Combine(outDir, $"{args[3][0]}{generic}_{a[1]}_{i:00}.png"), scale, betas ?? new[] { 512 });
                    body.SetWorld(rest);
                }
            }
        }
        return 0;
    }
}

using System.Numerics;
using LBAAssembler;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// posesweep <built game folder> <the game's own folder> <out folder>: everyone the story adds to the scenes (an actor the game's own scene has
// not), in the pose they stand in (their animation's first frame): how tall it is beside the same body walking, and how far its lowest point
// is from the ground -- a pose much lower than its walk is someone sitting, crouching or lying (the user, 2026-12-28, of the Temple of Bù's
// apprentice: "an NPC sitting in mid-air": his entity's standing animation is a chair's). <out>/poses_<n>.png: each kind of person once, eight a
// row, in the order of the list on the console; LOW and HIGH mark those to look at.
internal static class PoseSweepCommand
{
    public static int Run(string[] args)
    {
        string game = args[1], own = args[2], outDir = args[3];
        Directory.CreateDirectory(outDir);
        var table = Lba2EntityTable.Load(game)!;
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var store = new SceneStore(SceneGame.Lba2, game);
        var retail = new SceneStore(SceneGame.Lba2, own);
        var kinds = new Dictionary<(int Body, int Anim), (int Entity, int WalkAnim, List<string> Where)>();
        for (var scene = 0; scene < 420; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            var model = store.Load(scene);
            var was = retail.SceneExists(scene) ? retail.Load(scene).Actors : new List<SceneActorModel>();
            for (var i = 2; i < model.Actors.Count; i++)
            {
                var a = model.Actors[i];
                if ((a.Flags & (1u << 10)) != 0 || a.Body < 0 && a.Body != (sbyte)a.Body || a.Entity < 0 || was.Any(w => w.Entity == a.Entity && Math.Abs(w.X - a.X) < 60 && Math.Abs(w.Z - a.Z) < 60)) continue;
                var entity = table.Entities.FirstOrDefault(e => e.Id == a.Entity);
                if (entity is null || a.Body == -1) continue;
                var body = entity.Bodies.Where(b => b.Generic == (a.Body & 255)).Select(b => b.Body).DefaultIfEmpty(-1).First();
                var anim = entity.Anims.Where(b => b.Generic == a.Anim).Select(b => b.Anim).DefaultIfEmpty(-1).First();
                if (body < 0 || anim < 0) continue;
                var walk = entity.Anims.Where(b => b.Generic == 1).Select(b => b.Anim).DefaultIfEmpty(-1).First();
                if (!kinds.TryGetValue((body, anim), out var k)) kinds[(body, anim)] = k = (a.Entity, walk, new());
                k.Where.Add($"{scene}/{i}");
            }
        }
        var people = new List<(Body Body, Vector3[] Points, string Name)>();
        foreach (var ((bodyNumber, animNumber), (entity, walk, where)) in kinds.OrderBy(k => k.Key.Body))
        {
            Body body;
            (float Low, float High, Vector3[] At) Pose(int number)
            {
                var frames = PalaceTorturers.ReadFrames(anims.Read(number), body.Bones.Count);
                var at = PalaceTorturers.Posed(body, frames[0].Bones).Points.ToArray();
                return (at.Min(p => p.Y), at.Max(p => p.Y), at);
            }
            try
            {
                body = Body.Read(bodies.Read(bodyNumber), 2, allowStatic: true);
                if (body.Bones.Count < 8) continue;   // (a thing, not a person)
                var stands = Pose(animNumber);
                var tall = stands.High;
                if (walk >= 0) try { tall = Pose(walk).High; } catch (Exception) { }
                var mark = stands.High < tall * 0.86f ? "  LOW" : stands.Low > 60 || stands.Low < -90 ? "  HIGH" : "";
                Console.WriteLine($"{people.Count,3} (row {people.Count / 8 % 8 + 1}, {people.Count % 8 + 1}; sheet {people.Count / 64}) body {bodyNumber} anim {animNumber} entity {entity}: {stands.Low:0}..{stands.High:0}, walking {tall:0}{mark}  at {string.Join(" ", where.Take(12))}{(where.Count > 12 ? $" and {where.Count - 12} more" : "")}");
                people.Add((body, stands.At, $"{bodyNumber}/{animNumber}"));
            }
            catch (Exception e) { Console.WriteLine($"    body {bodyNumber} anim {animNumber}: {e.Message}"); }
        }
        const int W = 150, H = 190, Across = 8, Down = 8;
        for (var s = 0; s * Across * Down < people.Count; s++)
        {
            var px = new byte[W * Across * H * Down * 4];
            for (var i = 0; i < px.Length; i += 4) { px[i] = 48; px[i + 1] = 44; px[i + 2] = 40; px[i + 3] = 255; }
            for (var k = 0; k < Across * Down && s * Across * Down + k < people.Count; k++)
            {
                var (body, at, _) = people[s * Across * Down + k];
                int ox = k % Across * W + W / 2, oy = k / Across * H + H - 24;
                for (var x = ox - 40; x <= ox + 40; x++) { var o = (oy * W * Across + x) * 4; px[o] = 90; px[o + 1] = 170; px[o + 2] = 90; }
                const float yaw = 35 * MathF.PI / 180, scale = 0.085f;
                var seen = at.Select(p => { var d = p.X * MathF.Sin(yaw) + p.Z * MathF.Cos(yaw); return new Vector3(ox + (p.X * MathF.Cos(yaw) - p.Z * MathF.Sin(yaw)) * scale, oy - p.Y * scale + d * 0.02f, d); }).ToArray();
                foreach (var f in body.Faces.Where(f => f.Points.Length >= 3).OrderBy(f => f.Points.Average(i => seen[i].Z)))
                {
                    var n = Vector3.Normalize(Vector3.Cross(at[f.Points[1]] - at[f.Points[0]], at[f.Points[2]] - at[f.Points[0]]));
                    var lit = 70 + 150 * MathF.Abs(Vector3.Dot(n, Vector3.Normalize(new(0.3f, 0.6f, 0.7f))));
                    for (var i = 1; i + 1 < f.Points.Length; i++) Fill(px, W * Across, H * Down, seen[f.Points[0]], seen[f.Points[i]], seen[f.Points[i + 1]], (byte)Math.Clamp(lit, 0, 255));
                }
            }
            PngWriter.Write(Path.Combine(outDir, $"poses_{s}.png"), px, W * Across, H * Down);
        }
        return 0;
    }
    private static void Fill(byte[] px, int w, int h, Vector3 a, Vector3 b, Vector3 c, byte lit)
    {
        int x0 = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Math.Min(w - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1);
        int y0 = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), y1 = Math.Min(h - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1);
        static float E(Vector3 p, Vector3 q, float x, float y) => (q.X - p.X) * (y - p.Y) - (q.Y - p.Y) * (x - p.X);
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                float u = E(a, b, x, y), v = E(b, c, x, y), t = E(c, a, x, y);
                if (!(u >= 0 && v >= 0 && t >= 0 || u <= 0 && v <= 0 && t <= 0)) continue;
                var o = (y * w + x) * 4;
                px[o] = px[o + 1] = px[o + 2] = lit;
            }
    }
}

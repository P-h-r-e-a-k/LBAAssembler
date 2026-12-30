using System.IO;
using System.Numerics;
using System.Text;
using LBAAssembler.Terrain.Palace;
using LBAAssembler.Assets;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The arcade's own games' sprites (Island CX's cabinets: the maze game, the shooter, the mine game -- ARCGAMES in the engine), drawn
// from the game's own models -- a sphero, the School of Magic's ghost, the Esmers' saucers, Baldino's ship, the wannies -- and its own
// pictures (the kash), each sheet its own file ARCADE/<sheet>.SPR in the game's palette. Drawn at install from the player's own game
// (Install, after the arcade's room: ArcadeRoom.Install), never shipped. ScriptRoundTrip arcadesprites draws them for a look, with a
// picture of each sheet and the sprites' numbers for the games' code (ARCSPR_<prefix>.H).
//
// A sheet is groups of frames; a group's frames share one canvas and one scale (the frames of a walk stay the same size and stand in the
// same place), the group's whole box fitted into the canvas. A frame is a model (a body of BODY.HQR, an island's object, or a picture of
// SPRITES.HQR) posed by a keyframe of one of its animations, seen from a direction: turned by Yaw about its up axis (the game's beta turn:
// 0 shows its front, +Z), then tipped towards the viewer by Pitch (90: seen from straight above, its front down the screen), then rolled
// on the screen by Roll. Lit as the game lights it: a polygon's colour climbs its ramp with the light (up to nine steps), from above,
// left and in front.
//
// Each frame is drawn at Supersample times its size and each pixel takes the colour most of its samples have (a palette colour of the
// model's own, never a blend of two ramps), drawn if half its samples are; a dark outline round it when the group asks.
//
// The file: "LBRASPR1", u16 count, the palette (768 bytes, 0-255), then each sprite: u16 width, u16 height, s16 the canvas's middle
// (x, y: where the game puts the sprite's position), width * height palette indices, 0 not drawn.
public static class ArcadeSprites
{
    public enum Kind { Body, Obl, Picture, RawPicture }
    public sealed record Source(Kind Kind, int Entry, string? File = null);
    public sealed record Frame(string Name, Source From, float Yaw = 0, float Pitch = 0, float Roll = 0, int Anim = -1, int Key = 0,
        Func<int, int>? Recolour = null, Func<Context, Func<Vector3, Vector3>>? Shape = null, int[]? Hide = null);
    public sealed record Group(string Name, int Width, int Height, Frame[] Frames, bool Outline = true, int Supersample = 4, float Fill = 1f);
    public sealed record Sheet(string File, string Prefix, Group[] Groups);

    public static Source Body(int entry) => new(Kind.Body, entry);
    public static Source Obl(string island, int entry) => new(Kind.Obl, entry, island);
    public static Source Picture(int entry) => new(Kind.Picture, entry);
    public static Source RawPicture(int entry) => new(Kind.RawPicture, entry);   // (SPRIRAW.HQR: the kash, the zlito, the HUD's little pictures)

    // a ramp's colours moved to another ramp (the palette's 16 ramps of 16)
    public static Func<int, int> Ramp(params (int From, int To)[] moves) =>
        i => moves.FirstOrDefault(m => (i >> 4) == m.From) is var m && m != default ? (m.To << 4) | (i & 15) : i;

    public static IEnumerable<Sheet> Sheets => ArcadeSpritesMaze.Sheets.Concat(ArcadeSpritesShooter.Sheets).Concat(ArcadeSpritesMine.Sheets).Concat(ArcadeSpritesWack.Sheets);

    public const string Folder = "ARCADE";

    // A game file as the retail game has it: the copy the race track build keeps before its first change to the file, when it has
    // changed it (its own inventory objects in OBJFIX.HQR's slots, its bodies, the islands' objects), else the file itself
    public static string Retail(string path) => File.Exists(path + RaceTrackService.BackupSuffix) ? path + RaceTrackService.BackupSuffix : path;

    // A sprite drawn: its name in its sheet (group_frame), its size, its pixels
    public sealed record Drawn(string Name, int W, int H, byte[] Px);

    // The game's palette (RESS.HQR 0)
    public static byte[] Palette(string game)
    {
        var pal = HqrArchive.Open(Retail(Path.Combine(game, "RESS.HQR"))).Read(0);
        if (pal.Length < 768) throw new InvalidDataException("RESS.HQR entry 0 isn't a palette");
        return pal[..768];
    }

    // A sheet's sprites from a game folder (its bodies, animations and pictures) and the islands' objects' folder; zoom: every group that
    // many times as big (a closer look at a model, never for the game)
    public static List<Drawn> Draw(Context ctx, Sheet sheet, int zoom = 1)
    {
        var sprites = new List<Drawn>();
        foreach (var g0 in sheet.Groups)
        {
            var g = g0 with { Width = g0.Width * zoom, Height = g0.Height * zoom };
            foreach (var (name, px) in DrawGroup(ctx, g)) sprites.Add(new($"{g0.Name}_{name}", g.Width, g.Height, px));
        }
        return sprites;
    }

    public static void Write(string path, byte[] pal, List<Drawn> sprites)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write(Encoding.ASCII.GetBytes("LBRASPR1")); w.Write((ushort)sprites.Count); w.Write(pal);
        foreach (var s in sprites) { w.Write((ushort)s.W); w.Write((ushort)s.H); w.Write((short)(s.W / 2)); w.Write((short)(s.H / 2)); w.Write(s.Px); }
    }

    // Every sheet into the game folder's ARCADE, drawn from the game folder itself (its bodies, and the islands' objects beside them)
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try
        {
            var pal = Palette(gameDirectory);
            var ctx = new Context(gameDirectory, gameDirectory, pal);
            var dir = Path.Combine(gameDirectory, Folder);
            Directory.CreateDirectory(dir);
            foreach (var sheet in Sheets)
            {
                var sprites = Draw(ctx, sheet);
                Write(Path.Combine(dir, sheet.File), pal, sprites);
                log.Add($"The arcade's games: {sheet.File}, {sprites.Count} sprites drawn from the game's models");
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException)
        {
            log.Add($"The arcade's own games left out (their sprites: {e.Message})");
        }
        return log;
    }

    public sealed class Context(string game, string retail, byte[] pal)
    {
        public readonly byte[] Pal = pal;
        private readonly Dictionary<string, HqrArchive> archives = new();
        private GphLibrary? pictures, raws;
        internal HqrArchive Archive(string folderFile)
        {
            if (!archives.TryGetValue(folderFile, out var a)) archives[folderFile] = a = HqrArchive.Open(Retail(folderFile));
            return a;
        }
        public Body Body(Source s) => s.Kind == Kind.Body
            ? LbaBodyStudio.Body.Read(Archive(Path.Combine(game, "BODY.HQR")).Read(s.Entry), 2)
            : LbaBodyStudio.Body.Read(Archive(Path.Combine(retail, s.File!)).Read(s.Entry), 2, allowStatic: true);
        public byte[] Anim(int entry) => Archive(Path.Combine(game, "ANIM.HQR")).Read(entry);
        internal GphImage Picture(Source s) => s.Kind == Kind.RawPicture ? (raws ??= GphLibrary.Lba2RawSprites(game)).Read(s.Entry) : (pictures ??= GphLibrary.Lba2Sprites(game)).Read(s.Entry);
        private int[]? darkest;
        public int Outline => (darkest ??= new[] { Nearest(Pal, 14, 12, 18, 1) })[0];
    }

    // The nearest of the palette's colours (0 left out: it is "not drawn")
    public static int Nearest(byte[] pal, int r, int g, int b, int from = 1)
    {
        int best = from, bestD = int.MaxValue;
        for (var i = from; i < 256; i++)
        {
            int dr = pal[i * 3] - r, dg = pal[i * 3 + 1] - g, db = pal[i * 3 + 2] - b, d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    // A model's points as a frame shows them, and the light on each point's normal
    private static (Vector3[] P, Body B) Pose(Context ctx, Frame f)
    {
        var body = ctx.Body(f.From);
        Vector3[] pts;
        if (f.Anim >= 0)
        {
            var frames = PalaceTorturers.ReadFrames(ctx.Anim(f.Anim), body.Bones.Count);
            pts = PalaceTorturers.Posed(body, frames[Math.Clamp(f.Key, 0, frames.Count - 1)].Bones).Points;
        }
        else pts = body.World();
        if (f.Shape != null) pts = pts.Select(f.Shape(ctx)).ToArray();
        return (pts, body);
    }

    private static Vector3 View(Vector3 v, Frame f)
    {
        float y = f.Yaw * MathF.PI / 180, p = f.Pitch * MathF.PI / 180, r = f.Roll * MathF.PI / 180;
        var a = new Vector3(v.X * MathF.Cos(y) + v.Z * MathF.Sin(y), v.Y, -v.X * MathF.Sin(y) + v.Z * MathF.Cos(y));
        var b = new Vector3(a.X, a.Y * MathF.Cos(p) - a.Z * MathF.Sin(p), a.Y * MathF.Sin(p) + a.Z * MathF.Cos(p));
        return new Vector3(b.X * MathF.Cos(r) - b.Y * MathF.Sin(r), b.X * MathF.Sin(r) + b.Y * MathF.Cos(r), b.Z);
    }

    private static IEnumerable<(string Name, byte[] Px)> DrawGroup(Context ctx, Group g)
    {
        var ss = Math.Max(1, g.Supersample); var margin = g.Outline ? 1 : 0;
        int cw = (g.Width - 2 * margin) * ss, ch = (g.Height - 2 * margin) * ss;
        // the group's box, every frame's model as seen
        var posed = g.Frames.Select(f => f.From.Kind is Kind.Picture or Kind.RawPicture ? default : Pose(ctx, f)).ToList();
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (var i = 0; i < g.Frames.Length; i++)
        {
            if (posed[i].B == null) continue;
            var (pts, body) = posed[i];
            void Take(Vector3 v, float rad) { var s = View(v, g.Frames[i]); minX = Math.Min(minX, s.X - rad); maxX = Math.Max(maxX, s.X + rad); minY = Math.Min(minY, s.Y - rad); maxY = Math.Max(maxY, s.Y + rad); }
            var used = new HashSet<int>(body.Faces.Where(fc => !Hidden(g.Frames[i], fc)).SelectMany(fc => fc.Points)); foreach (var l in body.Lines) { used.Add(l.A); used.Add(l.B); }
            foreach (var k in used) Take(pts[k], 0);
            foreach (var s in body.Spheres) Take(pts[s.Point], s.Radius);
        }
        var scale = minX < maxX ? Math.Min(cw / (maxX - minX), ch / (maxY - minY)) * g.Fill : 1;
        float midX = (minX + maxX) / 2, midY = (minY + maxY) / 2;
        for (var i = 0; i < g.Frames.Length; i++)
        {
            var f = g.Frames[i];
            var px = new byte[g.Width * g.Height];
            if (f.From.Kind is Kind.Picture or Kind.RawPicture) DrawPicture(ctx.Picture(f.From), px, g, margin);
            else
            {
                var big = Raster(posed[i].P, posed[i].B, f, cw, ch, scale, midX, midY);
                for (var y = 0; y < g.Height - 2 * margin; y++)
                    for (var x = 0; x < g.Width - 2 * margin; x++)
                    {
                        var count = new Dictionary<int, int>(); var covered = 0;
                        for (var sy = 0; sy < ss; sy++) for (var sx = 0; sx < ss; sx++)
                        { var c = big[(y * ss + sy) * cw + x * ss + sx]; if (c == 0) continue; covered++; count[c] = count.GetValueOrDefault(c) + 1; }
                        if (covered * 2 < ss * ss) continue;
                        px[(y + margin) * g.Width + x + margin] = (byte)count.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
                    }
            }
            if (f.Recolour != null) for (var k = 0; k < px.Length; k++) if (px[k] != 0) px[k] = (byte)f.Recolour(px[k]);
            if (g.Outline)
            {
                var o = (byte)ctx.Outline; var copy = (byte[])px.Clone();
                for (var y = 0; y < g.Height; y++) for (var x = 0; x < g.Width; x++)
                {
                    if (copy[y * g.Width + x] != 0) continue;
                    bool Near(int dx, int dy) { int nx = x + dx, ny = y + dy; return nx >= 0 && ny >= 0 && nx < g.Width && ny < g.Height && copy[ny * g.Width + nx] != 0 && copy[ny * g.Width + nx] != o; }
                    if (Near(1, 0) || Near(-1, 0) || Near(0, 1) || Near(0, -1)) px[y * g.Width + x] = o;
                }
            }
            yield return (f.Name, px);
        }
    }

    private static bool Hidden(Frame f, Face face) => f.Hide != null && face.Points.Any(p => f.Hide.Contains(p));

    private static void DrawPicture(GphImage img, byte[] px, Group g, int margin)
    {
        // whole-number scaled (up or down) into the canvas, in its middle
        int aw = g.Width - 2 * margin, ah = g.Height - 2 * margin;
        float k = Math.Min(aw / (float)img.Width, ah / (float)img.Height);
        if (k >= 1) k = MathF.Floor(k);
        int w = Math.Max(1, (int)(img.Width * k)), h = Math.Max(1, (int)(img.Height * k)), ox = margin + (aw - w) / 2, oy = margin + (ah - h) / 2;
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
        {
            int sx = Math.Min(img.Width - 1, (int)(x / k)), sy = Math.Min(img.Height - 1, (int)(y / k)), s = sy * img.Width + sx;
            if (img.Opaque[s]) px[(oy + y) * g.Width + ox + x] = img.Pixels[s] == 0 ? (byte)1 : img.Pixels[s];
        }
    }

    // The model drawn at the big size: palette indices, 0 where nothing is; nearest surface wins
    private static int[] Raster(Vector3[] pts, Body body, Frame f, int w, int h, float scale, float midX, float midY)
    {
        var view = pts.Select(p => View(p, f)).ToArray();
        (float X, float Y) Scr(Vector3 v) => (w / 2f + (v.X - midX) * scale, h / 2f - (v.Y - midY) * scale);
        var depth = Enumerable.Repeat(float.NegativeInfinity, w * h).ToArray(); var px = new int[w * h];
        var normals = body.VertexNormals().Select(n => View(n, f) - View(Vector3.Zero, f)).ToArray();
        var toLight = Vector3.Normalize(new Vector3(-0.35f, 0.55f, 0.75f)); const float most = 9;   // (LBA2: up to nine steps up a ramp)
        float Light(int k) => k < normals.Length && normals[k].LengthSquared() > 1e-9f ? Math.Clamp(Vector3.Dot(Vector3.Normalize(normals[k]), toLight), 0, 1) * most : most / 2;
        static float Edge((float X, float Y) a, (float X, float Y) b, float x, float y) => (x - a.X) * (b.Y - a.Y) - (y - a.Y) * (b.X - a.X);
        foreach (var fc in body.Faces)
        {
            if (fc.Points.Length < 3 || Hidden(f, fc)) continue;
            var lit = fc.Material < 0 ? body.Lit : fc.Material is not (0 or 3);   // (LBA2: flat polygons 0 and 3 unlit)
            for (var t = 1; t < fc.Points.Length - 1; t++)
            {
                int ia = fc.Points[0], ib = fc.Points[t], ic = fc.Points[t + 1];
                var pa = Scr(view[ia]); var pb = Scr(view[ib]); var pc = Scr(view[ic]); var area = Edge(pa, pb, pc.X, pc.Y);
                if (MathF.Abs(area) < 1e-4f) continue;
                int x0 = Math.Max(0, (int)MathF.Floor(Math.Min(pa.X, Math.Min(pb.X, pc.X)))), x1 = Math.Min(w - 1, (int)MathF.Ceiling(Math.Max(pa.X, Math.Max(pb.X, pc.X))));
                int y0 = Math.Max(0, (int)MathF.Floor(Math.Min(pa.Y, Math.Min(pb.Y, pc.Y)))), y1 = Math.Min(h - 1, (int)MathF.Ceiling(Math.Max(pa.Y, Math.Max(pb.Y, pc.Y))));
                float la = lit ? Light(ia) : 0, lb = lit ? Light(ib) : 0, lc = lit ? Light(ic) : 0;
                for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++)
                {
                    float wa = Edge(pb, pc, x + .5f, y + .5f) / area, wb = Edge(pc, pa, x + .5f, y + .5f) / area, wc = 1 - wa - wb;
                    if (wa < -1e-4f || wb < -1e-4f || wc < -1e-4f) continue;
                    var z = wa * view[ia].Z + wb * view[ib].Z + wc * view[ic].Z; var i = y * w + x;
                    if (z < depth[i]) continue;
                    depth[i] = z;
                    var c = fc.Colour + (lit ? (int)MathF.Round(wa * la + wb * lb + wc * lc) : 0);
                    px[i] = Math.Clamp(c, 1, 255);
                }
            }
        }
        void Plot(int x, int y, float z, int c) { if (x < 0 || y < 0 || x >= w || y >= h) return; var i = y * w + x; if (z >= depth[i]) { depth[i] = z; px[i] = Math.Clamp(c, 1, 255); } }
        foreach (var l in body.Lines)
        {
            var a = view[l.A]; var b = view[l.B]; var pa = Scr(a); var pb = Scr(b); var rad = Math.Max(1f, (512f / 34) * scale / 2);
            var steps = Math.Max(1, (int)MathF.Ceiling(Math.Max(MathF.Abs(pb.X - pa.X), MathF.Abs(pb.Y - pa.Y))));
            for (var k = 0; k <= steps; k++)
            {
                float t = k / (float)steps, cx = pa.X + (pb.X - pa.X) * t, cy = pa.Y + (pb.Y - pa.Y) * t, z = a.Z + (b.Z - a.Z) * t;
                for (var y = (int)MathF.Floor(cy - rad); y <= (int)MathF.Ceiling(cy + rad); y++) for (var x = (int)MathF.Floor(cx - rad); x <= (int)MathF.Ceiling(cx + rad); x++)
                { float dx = x + .5f - cx, dy = y + .5f - cy; if (dx * dx + dy * dy <= rad * rad) Plot(x, y, z + 1, l.Colour); }
            }
        }
        foreach (var s in body.Spheres)
        {
            var c = view[s.Point]; var p = Scr(c); var r = Math.Max(1f, s.Radius * scale);
            for (var y = (int)MathF.Floor(p.Y - r); y <= (int)MathF.Ceiling(p.Y + r); y++) for (var x = (int)MathF.Floor(p.X - r); x <= (int)MathF.Ceiling(p.X + r); x++)
            {
                float dx = x + .5f - p.X, dy = y + .5f - p.Y, d2 = dx * dx + dy * dy; if (d2 > r * r) continue;
                // (lit as a ball: brighter towards the light)
                var nz = MathF.Sqrt(r * r - d2) / r; var n = new Vector3(dx / r, -dy / r, nz);
                var step = (int)MathF.Round(Math.Clamp(Vector3.Dot(n, toLight), 0, 1) * 4) - 2;
                Plot(x, y, c.Z + MathF.Sqrt(r * r - d2) / scale, (s.Colour & 0xF0) | Math.Clamp((s.Colour & 15) + step, 0, 15));
            }
        }
        return px;
    }
}

using System.Numerics;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's graffiti (M4.4 -- the user, 2026-12-02: "Perhaps some graffiti on the walls etc., let's make it resemble a real skatepark in
// look and feel"): drawn here, in the park's palette, words of the Wannies' mine and of skating -- no real brands or crews.
//   - A piece: a word in fat bubble letters, each letter its own black outline over the one before it, a fill fading top to bottom with
//     a light cut band and white shines, a 3D shadow down and right, a white keyline and a cloud round the whole word, a few drips.
//   - A throw-up: two or three round letters, silver with a black outline and a coloured keyline.
//   - A tag: a word in one thin quick stroke, slanted, an underline flourish, a little overspray.
// Each over its wall's own concrete (`wall`: its colour at a place on the face, in world units), so the picture's edge doesn't show; an
// old one (Fade) half gone into the wall. The letters: a skeleton of strokes each (a 6 by 10 box, y down), drawn as a distance field.
internal static class ParkGraffiti
{
    public enum Style { Piece, ThrowUp, Tag }
    public sealed record Look(Style Style, string Word, (double R, double G, double B) Top, (double R, double G, double B) Bottom,
        (double R, double G, double B) Shadow, (double R, double G, double B) Cloud, int Seed, double Fade = 0, double Size = 1);

    private static readonly (double R, double G, double B) Black = (22, 18, 16), White = (240, 236, 226);

    // ---- the letters: polylines in a 6 x 10 box (x right, y down)
    private static IEnumerable<Vector2> Arc(float cx, float cy, float rx, float ry, float from, float to, int steps = 14)
    {
        for (var k = 0; k <= steps; k++)
        {
            var t = (from + (to - from) * k / steps) * MathF.PI / 180;
            yield return new(cx + rx * MathF.Cos(t), cy + ry * MathF.Sin(t));
        }
    }
    private static Vector2[] L(params float[] xy) => Enumerable.Range(0, xy.Length / 2).Select(i => new Vector2(xy[i * 2], xy[i * 2 + 1])).ToArray();
    private static Vector2[] J(params IEnumerable<Vector2>[] parts) => parts.SelectMany(p => p).ToArray();

    private static readonly Dictionary<char, Vector2[][]> Glyphs = new()
    {
        ['A'] = new[] { L(0, 10, 3, 0, 6, 10), L(1.2f, 6.4f, 4.8f, 6.4f) },
        ['B'] = new[] { L(0, 0, 0, 10), J(L(0, 0, 3, 0), Arc(3, 2.5f, 2.7f, 2.5f, -90, 90), L(3, 5, 0, 5)), J(L(0, 5, 3.3f, 5), Arc(3.3f, 7.5f, 2.9f, 2.5f, -90, 90), L(3.3f, 10, 0, 10)) },
        ['C'] = new[] { Arc(3.4f, 5, 3.4f, 5, -45, -315, 20).ToArray() },
        ['D'] = new[] { L(0, 0, 0, 10), J(L(0, 0, 2, 0), Arc(2, 5, 4, 5, -90, 90, 18), L(2, 10, 0, 10)) },
        ['E'] = new[] { L(6, 0, 0, 0, 0, 10, 6, 10), L(0, 5, 4.6f, 5) },
        ['F'] = new[] { L(6, 0, 0, 0, 0, 10), L(0, 5, 4.6f, 5) },
        ['G'] = new[] { J(Arc(3.4f, 5, 3.4f, 5, -40, -335, 20), L(6.6f, 5.6f, 3.8f, 5.6f)) },
        ['H'] = new[] { L(0, 0, 0, 10), L(6, 0, 6, 10), L(0, 5, 6, 5) },
        ['I'] = new[] { L(1, 0, 1, 10) },
        ['K'] = new[] { L(0, 0, 0, 10), L(6, 0, 0, 6.5f), L(2.2f, 4.6f, 6, 10) },
        ['L'] = new[] { L(0, 0, 0, 10, 5.6f, 10) },
        ['M'] = new[] { L(0, 10, 0, 0, 3.5f, 6, 7, 0, 7, 10) },
        ['N'] = new[] { L(0, 10, 0, 0, 6, 10, 6, 0) },
        ['O'] = new[] { Arc(3.2f, 5, 3.2f, 5, 0, 360, 24).ToArray() },
        ['P'] = new[] { J(L(0, 10, 0, 0, 3, 0), Arc(3, 2.75f, 2.9f, 2.75f, -90, 90), L(3, 5.5f, 0, 5.5f)) },
        ['R'] = new[] { J(L(0, 10, 0, 0, 3, 0), Arc(3, 2.75f, 2.9f, 2.75f, -90, 90), L(3, 5.5f, 0, 5.5f)), L(2.6f, 5.5f, 6, 10) },
        ['S'] = new[] { J(Arc(3, 2.5f, 3, 2.5f, -25, -270, 16), Arc(3, 7.5f, 3, 2.5f, -90, 155, 16)) },
        ['T'] = new[] { L(0, 0, 6, 0), L(3, 0, 3, 10) },
        ['U'] = new[] { J(L(0, 0, 0, 7), Arc(3, 7, 3, 3, 180, 0), L(6, 7, 6, 0)) },
        ['V'] = new[] { L(0, 0, 3, 10, 6, 0) },
        ['W'] = new[] { L(0, 0, 1.75f, 10, 3.5f, 4, 5.25f, 10, 7, 0) },
        ['X'] = new[] { L(0, 0, 6, 10), L(6, 0, 0, 10) },
        ['Y'] = new[] { L(0, 0, 3, 5, 6, 0), L(3, 5, 3, 10) },
        ['Z'] = new[] { L(0, 0, 6, 0, 0, 10, 6, 10) },
        ['!'] = new[] { L(1, 0, 1, 6.4f), L(1, 9.4f, 1, 9.6f) },
    };

    // a letter's strokes (a 6 by 10 box, y down; null for one it hasn't) -- the park's neon sign bends its tubes along them
    public static Vector2[][]? Strokes(char c) => Glyphs.TryGetValue(char.ToUpperInvariant(c), out var g) ? g : null;

    // a letter set down: its strokes moved, turned and sized into the word's space (art units: a letter 10 high)
    private sealed record Placed(Vector2[][] Strokes, float Top, float Bottom, float Left, float Right);

    private static double Dist(Vector2[][] strokes, Vector2 p, out Vector2 near)
    {
        var best = double.MaxValue;
        near = p;
        foreach (var s in strokes)
            for (var i = 0; i + 1 < s.Length; i++)
            {
                Vector2 a = s[i], d = s[i + 1] - a;
                var t = Math.Clamp(Vector2.Dot(p - a, d) / Math.Max(1e-6f, d.LengthSquared()), 0, 1);
                var q = a + d * t;
                var e = Vector2.DistanceSquared(p, q);
                if (e < best) { best = e; near = q; }
            }
        return Math.Sqrt(best);
    }

    // The picture: w x h texels (row 0 the top) over a face `width` x `height` world units, the art over `wall` -- its colour at (x across,
    // y up from the face's foot). `centre`: where on the face the word goes (world units; the middle by default); `box`: the most room it
    // may take there (a side panel's solid part), else as tall as its style asks within the face.
    public static (double R, double G, double B)[] Draw(Look look, int w, int h, double width, double height,
        Func<double, double, (double R, double G, double B)> wall, (double X, double Y)? centre = null, (double W, double H)? box = null)
    {
        var rng = new Random(look.Seed);
        // the strokes' half-thickness, the outline's, the keyline's and the cloud's (art units)
        double r = look.Style switch { Style.Piece => 1.75, Style.ThrowUp => 2.3, _ => 0.34 };
        double o = look.Style == Style.Tag ? 0 : 0.7, key = look.Style == Style.Piece ? 0.55 : look.Style == Style.ThrowUp ? 0.5 : 0, cloud = look.Style == Style.Piece ? 2.2 : 0;
        var overlap = look.Style == Style.Tag ? -1.4f : look.Style == Style.ThrowUp ? 2.2f : 1.3f;
        // ---- the letters along the word, each a little turned, sized and lifted
        var placed = new List<Placed>();
        float x = 0;
        foreach (var ch in look.Word.ToUpperInvariant())
        {
            if (ch == ' ') { x += 3.5f; continue; }
            if (!Glyphs.TryGetValue(ch, out var g)) continue;
            var all = g.SelectMany(s => s).ToArray();
            float gx0 = all.Min(p => p.X), gx1 = all.Max(p => p.X);
            var c = new Vector2((gx0 + gx1) / 2, 5);
            var turn = (float)((rng.NextDouble() - 0.5) * (look.Style == Style.Tag ? 0.1 : 0.28)) + (look.Style == Style.Tag ? -0.26f : 0);
            var size = (float)(0.92 + rng.NextDouble() * 0.16);
            var lift = (float)((rng.NextDouble() - 0.5) * (look.Style == Style.Tag ? 2.4 : 1.6));
            var rot = Matrix3x2.CreateRotation(turn, c);
            var at = new Vector2(x - gx0 + (float)r, lift);
            var strokes = g.Select(s => s.Select(p => Vector2.Transform(c + (p - c) * size, rot) + at).ToArray()).ToArray();
            var pts = strokes.SelectMany(s => s).ToArray();
            placed.Add(new(strokes, pts.Min(p => p.Y), pts.Max(p => p.Y), pts.Min(p => p.X), pts.Max(p => p.X)));
            x += (gx1 - gx0) * size + 2 * (float)r - overlap;
        }
        if (placed.Count == 0) return Enumerable.Range(0, w * h).Select(i => wall((i % w + 0.5) * width / w, height - (i / w + 0.5) * height / h)).ToArray();
        float left = placed.Min(p => p.Left) - (float)(r + o + key + cloud), right = placed.Max(p => p.Right) + (float)(r + o + key + cloud);
        float top = placed.Min(p => p.Top) - (float)(r + o + key + cloud), bottom = placed.Max(p => p.Bottom) + (float)(r + o + key + cloud) + 1.2f;
        // ---- the word's size on the face: as tall as asked, narrower if the face needs it
        var tall = look.Style switch { Style.Piece => 0.62, Style.ThrowUp => 0.6, _ => 0.2 } * look.Size;
        var scale = box is { } b ? Math.Min(b.H / (bottom - top), b.W / (right - left)) : Math.Min(height * tall / (bottom - top), width * 0.94 / (right - left));
        var (cx, cy) = centre ?? (width / 2, height / 2);
        double Ax(double wx) => (wx - cx) / scale + (left + right) / 2;
        double Ay(double wy) => (cy - wy) / scale + (top + bottom) / 2;
        // ---- drips: a few off the letters' feet
        var drips = new List<(float X, float Y, float Len)>();
        if (look.Style != Style.Tag)
            foreach (var p in placed)
                if (rng.NextDouble() < 0.6)
                {
                    var dx = (float)(p.Left + (p.Right - p.Left) * (0.2 + rng.NextDouble() * 0.6));
                    drips.Add((dx, p.Bottom, (float)(1.5 + rng.NextDouble() * 4)));
                }
        var shadow = new Vector2(0.85f, 0.95f);
        var outCols = new (double R, double G, double B)[w * h];
        const int Sub = 3;
        for (var ty = 0; ty < h; ty++)
            for (var tx = 0; tx < w; tx++)
            {
                double sr = 0, sg = 0, sb = 0;
                for (var sy = 0; sy < Sub; sy++)
                    for (var sx = 0; sx < Sub; sx++)
                    {
                        double wx = (tx + (sx + 0.5) / Sub) * width / w, wy = height - (ty + (sy + 0.5) / Sub) * height / h;
                        var c = Sample(look, wall(wx, wy), new Vector2((float)Ax(wx), (float)Ay(wy)), placed, drips, shadow, r, o, key, cloud);
                        sr += c.R; sg += c.G; sb += c.B;
                    }
                outCols[ty * w + tx] = (sr / (Sub * Sub), sg / (Sub * Sub), sb / (Sub * Sub));
            }
        return outCols;
    }

    private static (double R, double G, double B) Sample(Look look, (double R, double G, double B) under, Vector2 p, List<Placed> placed,
        List<(float X, float Y, float Len)> drips, Vector2 shadow, double r, double o, double key, double cloud)
    {
        var col = under;
        var seed = look.Seed * 31;
        if (look.Style == Style.Tag)
        {
            var d = placed.Min(q => Dist(q.Strokes, p, out _));
            // (the underline: a flourish under the word)
            float x0 = placed[0].Left, x1 = placed[^1].Right, yb = placed.Max(q => q.Bottom) + 1.2f;
            var under1 = Dist(new[] { new[] { new Vector2(x0 - 0.5f, yb + 0.6f), new Vector2((x0 + x1) / 2, yb), new Vector2(x1 + 1.2f, yb - 1.0f) } }, p, out _);
            d = Math.Min(d, under1);
            if (d < r + 0.45) col = Mix(col, look.Top, 0.25 * (1 - (d - r) / 0.45));
            if (d < r) col = look.Top;
            return Faded(look, under, col, p);
        }
        // the cloud and the keyline round the whole word (the cloud's edge rough)
        var dmin = placed.Min(q => Dist(q.Strokes, p, out _));
        if (cloud > 0 && dmin < r + o + key + cloud * (0.7 + 0.6 * Noise.Value(p.X / 2.5, p.Y / 2.5, seed)))
            col = Mix(look.Cloud, Black, 0.18 * Noise.Value(p.X * 1.7, p.Y * 1.7, seed + 1));
        if (key > 0 && dmin < r + o + key) col = look.Style == Style.ThrowUp ? look.Cloud : White;
        // the letters in turn: each one's shadow, outline and fill over what's there
        foreach (var q in placed)
        {
            var ds = Dist(q.Strokes, p - shadow, out _);
            if (ds < r + o) col = look.Shadow;
            var d = Dist(q.Strokes, p, out var near);
            if (d < r + o) col = Black;
            if (d < r)
            {
                var t = Math.Clamp((p.Y - q.Top + r) / (q.Bottom - q.Top + 2 * r), 0, 1);
                var fill = Mix(look.Top, look.Bottom, t);
                // (the cut: a light band across the letters' middle; throw-ups none)
                if (look.Style == Style.Piece && Math.Abs(t - 0.52) < 0.035) fill = Mix(fill, White, 0.7);
                // (the shine: on the stroke's upper left, inside its edge)
                var away = p - near;
                if (d > r * 0.38 && d < r * 0.78 && away.LengthSquared() > 1e-6 && Vector2.Dot(Vector2.Normalize(away), Vector2.Normalize(new Vector2(-0.6f, -0.8f))) > 0.8)
                    fill = Mix(fill, White, 0.85);
                col = fill;
            }
        }
        // drips: thin runs of the fill's foot colour down from the letters
        foreach (var (dx, dy, len) in drips)
        {
            var dd = Math.Abs(p.X - dx);
            if (p.Y > dy && p.Y < dy + len && dd < 0.28) col = look.Bottom;
            if (Vector2.Distance(p, new Vector2(dx, dy + len)) < 0.42) col = look.Bottom;
        }
        return Faded(look, under, col, p);
    }

    // an old one: part of the way back to the wall, patchy
    private static (double R, double G, double B) Faded(Look look, (double R, double G, double B) under, (double R, double G, double B) col, Vector2 p)
    {
        if (look.Fade <= 0) return col;
        var f = Math.Clamp(look.Fade * (0.6 + 0.8 * Noise.Value(p.X / 1.5, p.Y / 1.5, look.Seed + 7)), 0, 0.9);
        return Mix(col, under, f);
    }

    public static (double R, double G, double B) Mix((double R, double G, double B) a, (double R, double G, double B) b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return (a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    // a picture's palette indices
    public static int[] Indices((double R, double G, double B)[] picture, byte[] palette) =>
        picture.Select(c => SnowColour.Nearest(palette, c.R, c.G, c.B)).ToArray();
}

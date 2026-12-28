using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Moon;

// The Emerald Moon's flag marshal dressed for it (the user, 2026-12-28: "anybody outside needs breathing aparatus due to the lack of
// atmosphere"): every track's marshal but the Temple's and Twinsun's is the Imperial Hotel's Sup in her bikini, and at the Moon's start line
// she stood in it on a road in the open, the only one out there with nothing to breathe -- the crew, the moon guard and the petanque player
// have the game's spacesuits, Twinsen his racing helmet with Baldino's filter, HAL no lungs. Here the same body (GridGirl.Remodel) has a
// close white suit with a red band across it where her skin was, gloves and boots, a ring at the neck, a white helmet round her head and her
// hair with a glass visor before her face, two bottles on her back and the hose from them over her shoulder to the ring. Her bones are as they were, so her flags and her
// animations are the other tracks' (Temple.TempleMarshal.MoonRig).
internal static class MoonMarshal
{
    // (her bones: GridGirl's)
    private const int Hips = 2, Torso = 3, Head = 4, LeftHand = 7, RightHand = 10, LeftFoot = 13, RightFoot = 16;
    // (the island's palette, a colour running up its ramp by the light: 3 the greys, 4 the reds, 12 the blues; Shade as GridGirl's)
    private const int Shade = 0x0A00, Suit = 3 * 16 + 5, Glove = 3 * 16 + 2, Metal = 3 * 16 + 3, Lining = 3 * 16 + 1, Red = 4 * 16 + 4, Glass = 12 * 16, Shine = 3 * 16 + 14;
    // the helmet: its middle (her hair is 995 to 1522 high, 195 either side of her, 187 behind); the ring on her shoulders it stands on
    private static readonly Vector3 Middle = new(0, 1262, 0);
    private const float RingY = 1036, Across = 0.84f;   // (Across: how wide the helmet is to its height)

    public static byte[] Remodel(byte[] retail)
    {
        var p = PalaceTorturers.Parts.Read(GridGirl.Remodel(retail));
        var e = new GridGirl.Edit(p);
        // ---- the suit: her skin, but for her face; gloves, boots
        e.EachPolygon((points, colour) =>
        {
            var bone = p.Points[points[0]].Bone;
            if (bone == Head) return colour;
            if (bone is LeftHand or RightHand or LeftFoot or RightFoot) return (colour & 0xFF00) | Glove;
            // (and what was her bikini's bottom; its top is a red band across the suit)
            return bone == Hips || (colour & 0xFF) / 16 == 2 ? (colour & 0xFF00) | Suit : colour;
        });
        // ---- the ring on her shoulders: a rounded band, on the torso, under the glass: as far out as the glass is there, which is just past
        // the furthest of her hair
        var radius = Enumerable.Range(p.StartOf(Head), p.Bones[Head].Count).Max(i => ((e.World(i) - Middle) / new Vector3(Across, 1, Across)).Length()) + 8;
        var foot = MathF.Asin((RingY - Middle.Y) / radius);
        var ringAcross = radius * Across * MathF.Cos(foot) + 12;
        Band(e, Torso, new Vector3(0, RingY, Middle.Z), new[] { (ringAcross - 34, 22f), (ringAcross, 14f), (ringAcross, -16f), (ringAcross - 60, -40f) }, 14, Metal);
        // ---- the bottles: two, their domes and a red band round each, and the block that holds them
        foreach (var side in new[] { -1f, 1f })
        {
            var under = new Vector3(side * 56, 0, -150);
            Band(e, Torso, under, new[] { (0f, 990f), (30f, 982f), (47f, 956f), (47f, 910f) }, 8, Suit);
            Band(e, Torso, under, new[] { (51f, 910f), (51f, 870f) }, 8, Red);
            Band(e, Torso, under, new[] { (47f, 870f), (47f, 730f), (30f, 704f), (0f, 696f) }, 8, Suit);
        }
        Box(e, Torso, new Vector3(0, 850, -96), new Vector3(150, 170, 76), Metal);
        // ---- the hose: from the block's side round under her arm and up her front to the ring
        Hose(e, Torso, new[] { new Vector3(74, 840, -96), new Vector3(150, 815, -70), new Vector3(186, 810, 10), new Vector3(170, 830, 110), new Vector3(128, 900, 188), new Vector3(92, 985, 178), new Vector3(84, 1030, ringAcross * 0.9f) }, 13, Red);
        // ---- the helmet: a hard white shell over the crown, the back and the sides, dark inside; before her face a glass visor, its sides tinted,
        // nothing in its middle but the light on it (glass all round, she was a blue ball on a white suit from behind)
        const int round = 14, rows = 6, visorRows = 4;
        Vector3 On(float turn, float up, float further = 0) { var r = radius + further; return Middle + new Vector3(r * Across * MathF.Cos(up) * MathF.Sin(turn), r * MathF.Sin(up), r * Across * MathF.Cos(up) * MathF.Cos(turn)); }
        float Up(int row) => foot + (MathF.PI / 2 - foot) * row / rows;
        var glass = Enumerable.Range(0, rows).Select(r => e.Add(Head, Enumerable.Range(0, round).Select(k => On(k * MathF.Tau / round, Up(r))).ToArray())).ToArray();
        var crown = e.Add(Head, new[] { On(0, MathF.PI / 2) })[0];
        // (the lining unlit: lit, its faces, on the shell's own points and turned the other way, took the light from both)
        void Shell(int[] q, Vector3 outward) { e.Face(q, Shade | Suit, outward); e.Flat(q.Reverse().ToArray(), Lining, -outward); }
        for (var k = 0; k < round; k++)
        {
            var turn = (k + 0.5f) * MathF.Tau / round;
            for (var r = 0; r + 1 < rows; r++)
            {
                var q = new[] { glass[r][k], glass[r][(k + 1) % round], glass[r + 1][(k + 1) % round], glass[r + 1][k] };
                var outward = On(turn, (Up(r) + Up(r + 1)) / 2) - Middle;
                if (r >= visorRows || MathF.Cos(turn) < 0.35f) Shell(q, outward);
                else if (MathF.Cos(turn) < 0.70f) e.Pane(q, Glass, outward);
            }
            Shell(new[] { glass[^1][k], glass[^1][(k + 1) % round], crown }, Vector3.UnitY);
        }
        foreach (var (turn, wide, from, to) in new[] { (0.62f, 0.13f, 0.02f, 0.62f), (0.86f, 0.06f, 0.10f, 0.50f) })
        {
            var q = e.Add(Head, new[] { On(turn, from, 3), On(turn + wide, from, 3), On(turn + wide, to, 3), On(turn, to, 3) });
            e.Flat(q, Shine, On(turn + wide / 2, (from + to) / 2) - Middle);
        }
        return e.Finish();
    }

    // a turned part round a line up through `at`: rings of `n` points, (how far out, how high over `at`) from the top down
    private static void Band(GridGirl.Edit e, int bone, Vector3 at, (float R, float Y)[] rings, int n, int colour)
    {
        Vector3 P(int row, int k) { var a = k * MathF.Tau / n; return at + new Vector3(rings[row].R * MathF.Sin(a), rings[row].Y, rings[row].R * MathF.Cos(a)); }
        var points = rings.Select((ring, row) => e.Add(bone, ring.R == 0 ? new[] { P(row, 0) } : Enumerable.Range(0, n).Select(k => P(row, k)).ToArray())).ToArray();
        for (var row = 0; row + 1 < rings.Length; row++)
            for (var k = 0; k < n; k++)
            {
                int[] a = points[row], b = points[row + 1];
                var face = a.Length == 1 ? new[] { a[0], b[(k + 1) % n], b[k] } : b.Length == 1 ? new[] { a[k], a[(k + 1) % n], b[0] } : new[] { a[k], a[(k + 1) % n], b[(k + 1) % n], b[k] };
                var turn = (k + 0.5f) * MathF.Tau / n;
                float fall = rings[row].Y - rings[row + 1].Y, spread = rings[row + 1].R - rings[row].R;
                e.Face(face, Shade | colour, new Vector3(MathF.Sin(turn) * fall, spread, MathF.Cos(turn) * fall));
            }
    }

    private static void Box(GridGirl.Edit e, int bone, Vector3 middle, Vector3 size, int colour)
    {
        var h = size / 2;
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitZ })
        {
            var u = MathF.Abs(n.Y) > 0 ? Vector3.UnitX : Vector3.UnitY; var v = Vector3.Cross(n, u);
            var q = e.Add(bone, new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.Select(c => middle + (n + u * c.Item1 + v * c.Item2) * h).ToArray());
            e.Face(q, Shade | colour, n);
        }
    }

    private static void Hose(GridGirl.Edit e, int bone, Vector3[] way, float r, int colour)
    {
        const int n = 5;
        var rings = way.Select((at, i) =>
        {
            var along = Vector3.Normalize(way[Math.Min(i + 1, way.Length - 1)] - way[Math.Max(i - 1, 0)]);
            var u = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.X) < 0.9f ? Vector3.UnitX : Vector3.UnitY)); var v = Vector3.Cross(along, u);
            return e.Add(bone, Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; return at + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r; }).ToArray());
        }).ToArray();
        for (var i = 0; i + 1 < way.Length; i++)
        {
            var axis = (way[i] + way[i + 1]) / 2;
            for (var k = 0; k < n; k++)
            {
                var q = new[] { rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k] };
                e.Face(q, Shade | colour, q.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / 4 - axis);
            }
        }
    }
}

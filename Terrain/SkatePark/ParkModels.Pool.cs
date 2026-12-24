using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The pool (2026-12-24, in the kidney bowl's place: "a real pool has a smooth waist, pool coping in blocks, a tile band under it, a deck,
// ... a drain"). One shape of three round lobes run into one another (ParkDesign.Pool: the deep end, the waist, the shallow end, on a
// bent line), the skate engine's skate_pool -- its field the smooth greatest of the lobes', the rim where that is 0, the wall the
// bowl's profile in from the rim all round. The model is shaped with the engine's own sums (ParkDesign.PoolField/PoolFrame): its rim
// found on rays from the waist, and each wall point put where the engine's distance in from the rim is the profile's, so the board
// rides the surface drawn. Round the rim coping blocks with a bullnose lip over the wall, a block a column; under it a band of blue
// tiles; the wall's upright foot and its circle in the transitions' concrete; the bottom is the ground itself (lit by the ground's
// light, a pool of the lamp's over it), a drain at the deep end; a trowelled deck two cells wide round it.
internal static partial class ParkModels
{
    private const int PoolPage = 2, PoolArc = 8, PoolSectors = 4;
    private const float PoolBlock = 470, CopingWide = 300, CopingProud = 12, TileBand = 160;

    private static void Pool(Dictionary<Tex, (int X, int Y)> place, byte[] palette, List<Piece> pieces, List<string> lines, List<string> log)
    {
        float floor = (float)ParkDesign.Floor, depth = (float)ParkDesign.BowlDepth, wall = (float)ParkDesign.BowlWall, deck = (float)(ParkDesign.PoolDeck * 512);
        var lobes = ParkDesign.Pool;
        // ---- the rim: on rays from the waist's middle, then points a block apart along it
        var mid = new Vector2((float)(lobes[1].Cx * 512), (float)(lobes[1].Cz * 512));
        var dense = new List<Vector2>();
        for (var k = 0; k < 1440; k++)
        {
            var dir = new Vector2(MathF.Sin(MathF.Tau * k / 1440), MathF.Cos(MathF.Tau * k / 1440));
            float r0 = 0, r1 = 0;
            for (var r = 0f; r < 20000; r += 40) { if (ParkDesign.PoolField(mid.X + dir.X * r, mid.Y + dir.Y * r) <= 0) { r1 = r; break; } r0 = r; }
            for (var it = 0; it < 30; it++) { var rm = (r0 + r1) / 2; if (ParkDesign.PoolField(mid.X + dir.X * rm, mid.Y + dir.Y * rm) > 0) r0 = rm; else r1 = rm; }
            dense.Add(mid + dir * r0);
        }
        var along = new float[dense.Count + 1];
        for (var k = 0; k < dense.Count; k++) along[k + 1] = along[k] + Vector2.Distance(dense[k], dense[(k + 1) % dense.Count]);
        var count = (int)MathF.Round(along[^1] / PoolBlock / PoolSectors) * PoolSectors;
        var rim = new Vector2[count];
        for (int k = 0, j = 0; k < count; k++)
        {
            var s = along[^1] * k / count;
            while (along[j + 1] < s) j++;
            rim[k] = Vector2.Lerp(dense[j], dense[(j + 1) % dense.Count], (s - along[j]) / Math.Max(1e-3f, along[j + 1] - along[j]));
        }
        // ---- each rim point's way in, and its line of points the wall's rows stand on: where the engine's distance in is the row's
        // (the profile: upright from the coping down to the circle's top, the circle to the bottom, a lip on under the ground)
        var rowD = new List<float>(); var rowY = new List<float>();
        foreach (var y in new[] { -34f, -34 - TileBand, -(depth - wall) }) { rowD.Add(0); rowY.Add(y); }
        for (var j = 1; j <= PoolArc; j++) { var a = MathF.PI / 2 * j / PoolArc; rowD.Add(wall - wall * MathF.Cos(a)); rowY.Add(-(depth - wall) - wall * MathF.Sin(a)); }
        rowD.Add(wall + 160); rowY.Add(-depth - 44);
        var inward = new Vector2[count];
        var at = new Vector2[count, rowD.Count];
        float worst = 0;
        for (var k = 0; k < count; k++)
        {
            // (the flow line in from the rim: steps along the field's rise)
            var path = new List<(Vector2 P, float D)>();
            var p = rim[k];
            for (var step = 0; step < 140; step++)
            {
                var (d, fx, fz) = ParkDesign.PoolFrame(p.X, p.Y);
                if (step == 0) inward[k] = new Vector2((float)fx, (float)fz);
                path.Add((p, (float)d));
                p += new Vector2((float)fx, (float)fz) * 14;
            }
            for (var r = 0; r < rowD.Count; r++)
            {
                var want = rowD[r];
                var q = path[^1].P;
                if (want <= 0.5f) q = rim[k];
                else
                    for (var i = 0; i + 1 < path.Count; i++)
                        if (path[i + 1].D >= want) { q = Vector2.Lerp(path[i].P, path[i + 1].P, Math.Clamp((want - path[i].D) / Math.Max(1e-3f, path[i + 1].D - path[i].D), 0, 1)); break; }
                at[k, r] = q;
                if (want > 0.5f && want <= wall) worst = MathF.Max(worst, MathF.Abs((float)ParkDesign.PoolFrame(q.X, q.Y).D - want));
            }
        }
        // ---- the bodies: a sector of the rim each, round the pool's middle
        var origin = new Vector3(mid.X, floor, mid.Y);
        var points = new List<int>();
        OnPage(PoolPage, () =>
        {
            for (var sector = 0; sector < PoolSectors; sector++)
            {
                var m = new Mesh(place);
                int k0 = sector * count / PoolSectors, cols = count / PoolSectors;
                Vector3 V(Vector2 q, float y) => new(q.X - origin.X, y, q.Y - origin.Z);
                Vector2 Off(int k, float d) => rim[k % count] + inward[k % count] * d;
                // the wall: rows shared (smooth round the circle); the band of tiles, then the transitions' concrete
                var ids = new int[cols + 1, rowD.Count];
                for (var c = 0; c <= cols; c++)
                    for (var r = 0; r < rowD.Count; r++) ids[c, r] = m.P(V(at[(k0 + c) % count, r], rowY[r]));
                var run = new float[rowD.Count];
                for (var r = 1; r < rowD.Count; r++) run[r] = run[r - 1] + MathF.Sqrt((rowD[r] - rowD[r - 1]) * (rowD[r] - rowD[r - 1]) + (rowY[r] - rowY[r - 1]) * (rowY[r] - rowY[r - 1]));
                for (var c = 0; c < cols; c++)
                    for (var r = 0; r + 1 < rowD.Count; r++)
                    {
                        var n = new Vector3(inward[(k0 + c) % count].X, 0.4f, inward[(k0 + c) % count].Y);
                        float u0 = PoolBlock * (k0 + c), u1 = PoolBlock * (k0 + c + 1);
                        var quad = new[] { ids[c, r], ids[c + 1, r], ids[c + 1, r + 1], ids[c, r + 1] };
                        if (r == 0) m.Textured(quad, new[] { (u0, 0f), (u1, 0f), (u1, TileBand), (u0, TileBand) }, Tex.Tile, n);
                        else m.Textured(quad, new[] { (u0, run[r]), (u1, run[r]), (u1, run[r + 1]), (u0, run[r + 1]) }, Tex.Trans, n);
                    }
                // the coping: blocks, a tile of the texture each -- the top, the bullnose's round over the wall, its underside
                var cop = new (float D, float Y)[] { (-CopingWide, CopingProud), (-40, CopingProud), (14, CopingProud - 8), (26, -12), (10, -34), (0, -34) };
                for (var c = 0; c < cols; c++)
                {
                    var a = cop.Select(q => m.P(V(Off(k0 + c, q.D), q.Y))).ToArray();
                    var b = cop.Select(q => m.P(V(Off(k0 + c + 1, q.D), q.Y))).ToArray();
                    float v = 0;
                    for (var r = 0; r + 1 < cop.Length; r++)
                    {
                        var len = MathF.Sqrt((cop[r + 1].D - cop[r].D) * (cop[r + 1].D - cop[r].D) + (cop[r + 1].Y - cop[r].Y) * (cop[r + 1].Y - cop[r].Y));
                        var up = r == 0 ? Vector3.UnitY : r < 3 ? new Vector3(inward[(k0 + c) % count].X, 0.6f, inward[(k0 + c) % count].Y) : new Vector3(inward[(k0 + c) % count].X, -1, inward[(k0 + c) % count].Y);
                        // (the top's texels from the lip back: the worn, darker lip along the nose)
                        m.Textured(new[] { a[r], b[r], b[r + 1], a[r + 1] }, new[] { (0f, CopingWide + 60 - v), (640f, CopingWide + 60 - v), (640f, CopingWide + 60 - v - len), (0f, CopingWide + 60 - v - len) }, Tex.Coping, up);
                        v += len;
                    }
                }
                // the deck: from the coping's back out, its outer edge a skirt down under the ground
                var ring = new[] { CopingWide, (CopingWide + deck) / 2, deck };
                var dk = new int[cols + 1, ring.Length];
                for (var c = 0; c <= cols; c++)
                    for (var r = 0; r < ring.Length; r++) dk[c, r] = m.P(V(Off(k0 + c, -ring[r]), 6));
                for (var c = 0; c < cols; c++)
                {
                    for (var r = 0; r + 1 < ring.Length; r++)
                    {
                        var q = new[] { (c, r), (c + 1, r), (c + 1, r + 1), (c, r + 1) };
                        m.Textured(q.Select(i => dk[i.Item1, i.Item2]).ToArray(), q.Select(i => { var w = Off(k0 + i.Item1, -ring[i.Item2]); return (w.X, w.Y); }).ToArray(), Tex.Smooth, Vector3.UnitY);
                    }
                    Vector3 pa = m.Points[dk[c, ring.Length - 1]], pb = m.Points[dk[c + 1, ring.Length - 1]];
                    var down = new Vector3(0, (float)ParkDesign.UnderFlat + 6, 0);
                    var len = Vector3.Distance(pa, pb);
                    m.Textured(new[] { m.P(pa), m.P(pb), m.P(pb - down), m.P(pa - down) }, new[] { (0f, 0f), (len, 0f), (len, down.Y), (0f, down.Y) }, Tex.Panel, new Vector3(-inward[(k0 + c) % count].X, 0, -inward[(k0 + c) % count].Y));
                }
                var body = m.Body();
                points.Add(body.Vertices.Count);
                Put(pieces, $"the pool, part {sector + 1}", body, origin.X, origin.Y, origin.Z, 0);
            }
            // the drain at the deep end's middle: a dark grate, a little domed (never level with the ground under it)
            {
                var m = new Mesh(place);
                int dark = SnowColour.Nearest(palette, 40, 40, 42), ringColour = SnowColour.Nearest(palette, 120, 122, 124);
                var centre = m.P(new Vector3(0, 16, 0));
                var inner = Enumerable.Range(0, 8).Select(k => m.P(new Vector3(70 * MathF.Sin(MathF.Tau * k / 8), 12, 70 * MathF.Cos(MathF.Tau * k / 8)))).ToArray();
                var outer = Enumerable.Range(0, 8).Select(k => m.P(new Vector3(105 * MathF.Sin(MathF.Tau * k / 8), -8, 105 * MathF.Cos(MathF.Tau * k / 8)))).ToArray();
                for (var k = 0; k < 8; k++)
                {
                    m.Plain(new[] { inner[k], inner[(k + 1) % 8], centre }, dark, Vector3.UnitY);
                    m.Plain(new[] { outer[k], outer[(k + 1) % 8], inner[(k + 1) % 8], inner[k] }, ringColour, Vector3.UnitY);
                }
                Put(pieces, "the pool's drain", m.Body(), lobes[0].Cx * 512, floor - depth, lobes[0].Cz * 512, 0);
            }
        });
        // ---- the skate engine: the pool, the deck's ground (a disc a lobe, past the deck's edge), the coping to grind in straight pieces
        lines.Add($"skate_scene={ParkIsland.East}");
        lines.Add(FormattableString.Invariant($"skate_pool={floor:0} {depth:0} {wall:0} {ParkDesign.PoolBlend:0}") +
                  string.Concat(lobes.Select(l => FormattableString.Invariant($" {(l.Cx - 64) * 512:0} {l.Cz * 512:0} {l.R * 512:0}"))));
        foreach (var l in lobes)
            lines.Add(FormattableString.Invariant($"skate_disc={(l.Cx - 64) * 512:0} {l.Cz * 512:0} {l.R * 512 + deck + 260:0} {floor:0}"));
        for (var k = 0; k < count; k += 2)
        {
            Vector2 a = rim[k], b = rim[(k + 2) % count];
            lines.Add(FormattableString.Invariant($"skate_rail={a.X - 64 * 512:0} {floor:0} {a.Y:0} {b.X - 64 * 512:0} {floor:0} {b.Y:0} 2"));
        }
        log.Add($"the pool: {lobes.Length} lobes blended over {ParkDesign.PoolBlend:0}, {depth:0} deep (a circle of {wall:0} and {depth - wall:0} upright), its rim {along[^1]:0} round in {count} coping blocks; " +
                $"{PoolSectors} bodies of {string.Join(", ", points)} points; the wall's points within {worst:0.0} of the engine's own distance in; {count / 2} pieces of coping to grind");
    }
}

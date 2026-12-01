using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Palace;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// rickpreview <game folder> <out folder> [faces]: Rick (entity 302's body, BODY.HQR 425) as the game has him (before.png) and in his
// Hawaiian shirt and shorts (after.png, OtringalRick.Build), and in that body sitting -- each key of his animations Sit, SitTalk and SitScore
// (sit_<k>.png ...) -- drawn from four sides as the game's iso camera sees him, lit the engine's way, in the interior palette (RESS.HQR 42,
// the Imperial Hotel's). "faces": each bone's polygons' colours and types too.
internal static class RickPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        var bytes = HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(OtringalRick.Retail);
        var before = Body.Read(bytes, 2);
        if (args.Length > 3 && args[3] == "faces")
        {
            int BoneOf(int p) => before.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
            foreach (var g in before.Faces.GroupBy(f => BoneOf(f.Points[0])).OrderBy(g => g.Key))
                Console.WriteLine($"bone {g.Key}: " + string.Join(" ", g.GroupBy(f => (f.Colour, f.Material)).Select(c => $"{c.Key.Colour}/t{c.Key.Material}x{c.Count()}")));
            Console.WriteLine($"lines {before.Lines.Count}: " + string.Join(" ", before.Lines.Select(l => $"{l.A}-{l.B}:{l.Colour}")));
            Console.WriteLine($"spheres {before.Spheres.Count}: " + string.Join(" ", before.Spheres.Select(s => $"{s.Point}r{s.Radius}:{s.Colour}")));
            if (before.LightScale is { } ls)
                for (var b = 0; b < before.Bones.Count; b++)
                    Console.WriteLine($"bone {b} light scales: " + string.Join(" ", Enumerable.Range(before.Bones[b].Start, before.Bones[b].Count).Select(i => $"p{i}({before.World()[i].Y:0})={ls[i]:0.##}")));
        }
        // (as the game draws him: Gouraud where his polygons are)
        before.Lit = true;
        HotelPreview.Draw(before, palette, Path.Combine(outDir, "before.png"));
        var after = OtringalRick.Build(Body.Read(bytes, 2));
        after.Lit = true;
        HotelPreview.Draw(after, palette, Path.Combine(outDir, "after.png"));
        // (written and read back, as the build puts him in BODY.HQR)
        var written = Body.Read(after.Write(), 2);
        written.Lit = true;
        // sitting: each key of his three animations, posed as the engine poses them
        var stand = HqrArchive.Open(Path.Combine(game, "ANIM.HQR")).Read(OtringalRick.StandAnim);
        var (bottom, backZ, head) = OtringalRick.SitGeometry(game);
        var at = OtringalRick.SitAt(bottom);
        var lounger = (Seat: CitadelProps.PoolDeck + CitadelProps.DeckChairSeat - at.Y, BackZ: CitadelProps.DeckChairBackZ + 512 - at.Z);
        foreach (var (name, anim) in new[] { "sit", "talk", "score" }.Zip(OtringalRick.Anims(written, stand)))
            for (var k = 0; k < anim.Frames.Count; k++)
            {
                var (points, _) = PalaceTorturers.Posed(written, OtringalRick.Values(anim.Frames[k]));
                var posed = Body.Read(after.Write(), 2);
                posed.Lit = true;
                posed.SetWorld(points);
                HotelPreview.Draw(posed, palette, Path.Combine(outDir, $"{name}_{k}.png"));
                Side(posed, palette, Path.Combine(outDir, $"{name}_{k}_side.png"), lounger);
            }
        Console.WriteLine($"placed at ({at.X}, {at.Y}, {at.Z}) beta {at.Beta}; the seat {lounger.Seat} and the back's edge {lounger.BackZ} from there");
        Console.WriteLine($"sitting: his barrel's bottom {bottom}, its back z {backZ}, his head ({head.X}, {head.Y}, {head.Z}) from his place");
        Console.WriteLine($"Rick: {before.Vertices.Count} points, {before.Bones.Count} bones, {before.Faces.Count} polygons -> {outDir}");
        return 0;
    }

    // From his right side (+x), flat: z across (ahead to the right), y up; the lounger's seat (the sling DeckChairSeat over the deck) and the
    // front edge of its raised back drawn as lines where RaceTrackStory.Eggs.Otringal puts him (RickPoolAt)
    private static void Side(Body body, (byte R, byte G, byte B)[] palette, string path, (int Seat, int BackZ) lounger)
    {
        const float Scale = 0.25f;
        const int W = 560, H = 480, OX = 300, OY = 300;
        var world = body.World();
        var normals = body.VertexNormals();
        var light = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(0.6f, 1f, 0.3f));
        var px = new byte[W * H * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 90; px[i + 1] = 70; px[i + 2] = 60; px[i + 3] = 255; }
        var depth = Enumerable.Repeat(float.NegativeInfinity, W * H).ToArray();
        (float X, float Y) S(System.Numerics.Vector3 v) => (OX + Scale * v.Z, OY - Scale * v.Y);
        void Dot(int x, int y, (byte R, byte G, byte B) c) { if (x < 0 || y < 0 || x >= W || y >= H) return; var k = (y * W + x) * 4; px[k] = c.B; px[k + 1] = c.G; px[k + 2] = c.R; }
        // the lounger, from his place: the seat's sling, the raised back's front edge going up and back from it at 45 degrees
        var (seat, backZ) = lounger;
        for (var z = backZ; z < backZ + 3 * 512; z += 4) { var (x, y) = S(new(0, seat, z)); Dot((int)x, (int)y, (255, 255, 255)); }
        for (var t = 0; t < 900; t += 4) { var (x, y) = S(new(0, seat + t, backZ - t)); Dot((int)x, (int)y, (255, 255, 255)); }
        foreach (var f in body.Faces)
            for (var t = 1; t + 1 < f.Points.Length; t++)
            {
                int ia = f.Points[0], ib = f.Points[t], ic = f.Points[t + 1];
                var (ax, ay) = S(world[ia]); var (bx, by) = S(world[ib]); var (cx, cy) = S(world[ic]);
                var area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                if (MathF.Abs(area) < 1e-3f) continue;
                float L(int i) => body.Lit && f.Material != 0 ? Math.Max(0, System.Numerics.Vector3.Dot(normals[i], light)) * 9.4f * (body.LightScale is { } ls ? ls[i] : 1) : 0;
                float la = L(ia), lb = L(ib), lc = L(ic);
                int x0 = (int)MathF.Min(ax, MathF.Min(bx, cx)), x1 = (int)MathF.Ceiling(MathF.Max(ax, MathF.Max(bx, cx)));
                int y0 = (int)MathF.Min(ay, MathF.Min(by, cy)), y1 = (int)MathF.Ceiling(MathF.Max(ay, MathF.Max(by, cy)));
                for (var y = Math.Max(0, y0); y <= Math.Min(H - 1, y1); y++)
                    for (var x = Math.Max(0, x0); x <= Math.Min(W - 1, x1); x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        var w0 = ((bx - qx) * (cy - qy) - (by - qy) * (cx - qx)) / area;
                        var w1 = ((cx - qx) * (ay - qy) - (cy - qy) * (ax - qx)) / area;
                        var w2 = 1 - w0 - w1;
                        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                        var d = w0 * world[ia].X + w1 * world[ib].X + w2 * world[ic].X;
                        var k = y * W + x;
                        if (d < depth[k]) continue;
                        depth[k] = d;
                        var (r, g, b) = palette[Math.Clamp(f.Colour + (int)(w0 * la + w1 * lb + w2 * lc), 0, 255)];
                        px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                    }
            }
        PngWriter.Write(path, px, W, H);
    }
}

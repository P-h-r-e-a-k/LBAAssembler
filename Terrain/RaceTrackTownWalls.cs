using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The town's retaining walls where a track's build raised its road beside the town's own ground: brick walls as the retail town builds
// them (its walls' brick and blue-grey coping, the same textures), not the ground stretched up a one-cell cliff. Citadel Island's town
// circuit (CITABAU) lifts its road up to 2,700 over the alley east of the shop, and the cell between the two was drawn as rock or as a
// plain grey sheet (the user, 2026-11-28: "a large flat grey block entirely out of place beside a stretched rock face ... the rocky area
// doesn't look like the retail"). Each cell the build made steep whose low corners are the retail's own ground and whose high ones the
// build raised, within reach of one of the retail's brick buildings, becomes a block of wall: its top a coping cap at the road's level,
// its open sides brick with a coping band under the cap, its foot sunk in the ground; its ground triangles no longer drawn (the
// ground's heights, codes and walls stay as they were: the cars and Twinsen meet the same ground). A cell with one raised corner (a
// notch the wall turns through) is walled across its diagonal, the ground cut along it, its flat half drawn as its town neighbour's.
// Each wall goes on along its foot while the build's cliff dies away (raised less, steeper than a path still).
internal static class RaceTrackTownWalls
{
    private const int Steep = 700;          // a cell's corners this far apart: a wall's
    private const int Same = 60;            // a low corner is the retail's own ground: within this of it
    private const int Raised = 400;         // a high corner is the build's: raised this much at least
    private const int Drop = 600;           // the high corners this much over the low ones at least
    private const int TaperRaised = 150, TaperDrop = 300;   // a cell on along a wall's foot: raised this much, its high corners this much over its low ones (steeper than a path)
    private const int Shore = 100;          // a low corner at or under this: the shore -- left as the coast's rock
    private const int Cliff = 4000;         // a drop more than this: the coast's cliffs, left as rock
    private const double Near = 8 * 512;    // a retail brick building within this of the cell: the town's
    private const int Sunk = 120;           // a wall's foot this far under the ground
    private const int Lift = 12;            // the cap this much over the road
    private const int Band = 250;           // the coping's band under the cap (the retail walls' parapet band)
    private const int MinFace = 60;         // a side under this over the ground: the road's own edge, no face
    private const float Texel = 25f;        // world units a texture pixel (the retail walls')
    private const float BrickTile = 800f, BrickCourse = 400f;   // the brick's tile, 32 x 16 pixels
    private const uint BrickEntry = 0x0F1FE040, CopingEntry = 0x1F078020;
    // POLY_TEXTURE_Z_FLAT: textured, tested against the ground (the wall's foot), lit as a whole by its own normal -- the retail walls' brick
    private const int WallType = 17;
    private const float LightLength = 1.6f; // the retail walls' normals, 16,384 long
    private const int CellsPerBody = 20;
    private const uint FaceLook = 0xFu | (3u << 4) | (3u << 6) | (0xFu << 8) | (1u << 18) | (0x1FFFu << 19);

    // a cell's corners: 0 (x, z), 1 (x+1, z), 2 (x, z+1), 3 (x+1, z+1); round the cell in this order
    private static readonly (int Dx, int Dz)[] Corner = { (0, 0), (1, 0), (0, 1), (1, 1) };
    private static readonly int[] Round = { 0, 1, 3, 2 };

    private sealed record Piece(Vector3[] Points, Vector2[] Uv, int Handle, Vector3 Out);

    public static string Build(IslandFile built, IslandFile original, string originalObl, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.NewBodyBase < 0 || !File.Exists(originalObl)) return "";
        var obl = HqrArchive.Open(originalObl);
        // (the town: the retail's decors whose bodies are built in its brick and coping)
        var known = new Dictionary<int, Body?>();
        Body? BrickBody(int n)
        {
            if (known.TryGetValue(n, out var b)) return b;
            b = null;
            if (n < obl.Count)
                try
                {
                    var x = Body.Read(obl.Read(n), 2, allowStatic: true);
                    var brick = Array.IndexOf(x.Textures, BrickEntry);
                    if (brick >= 0 && Array.IndexOf(x.Textures, CopingEntry) >= 0 && x.Faces.Any(f => f.Texture?.Handle == brick)) b = x;
                }
                catch (InvalidDataException) { }
            return known[n] = b;
        }
        var town = new List<(double X0, double Z0, double X1, double Z1)>();
        Body? source = null; var page = 0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(original))
            foreach (var d in cube.Decors)
            {
                if (BrickBody(d.Body & 0xFFFF) is not { } b) continue;
                double ox = cx * (double)IslandFile.CubeSize, oz = cz * (double)IslandFile.CubeSize;
                town.Add((ox + Math.Min(d.XMin, d.XMax), oz + Math.Min(d.ZMin, d.ZMax), ox + Math.Max(d.XMin, d.XMax), oz + Math.Max(d.ZMin, d.ZMax)));
                if (source is null) { source = b; page = IslandFile.ObjectPageOf(d); }
            }
        if (source is null) return "";
        int brickHandle = Array.IndexOf(source.Textures, BrickEntry), copingHandle = Array.IndexOf(source.Textures, CopingEntry);
        bool InTown(double x, double z) => town.Any(t =>
        {
            var dx = Math.Max(0, Math.Max(t.X0 - x, x - t.X1)); var dz = Math.Max(0, Math.Max(t.Z0 - z, z - t.Z1));
            return dx * dx + dz * dz <= Near * Near;
        });

        // (a grid point: 1 raised by the build -- a wall's top --, -1 the retail's own or the foot of a wall the build raised over it -- a
        // point the build raised a little that a raised point beside it (or across a corner) stands Drop over: at the corner of a raised block, the ground
        // the build smoothed round its foot, which made a top there stand the cap up from the block's top down to the foot -- 0 neither)
        int Built(int gx, int gz) => built.HeightAt(gx, gz) ?? 0;
        bool RaisedAt(int gx, int gz, out int b) { b = built.HeightAt(gx, gz) ?? 0; return original.HeightAt(gx, gz) is { } r && b - r >= TaperRaised; }
        (int, int)[] Around4 = { (1, 0), (-1, 0), (0, 1), (0, -1) }, Around8 = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
        var classes = new Dictionary<(int, int), int>();
        int Class(int gx, int gz)
        {
            if (classes.TryGetValue((gx, gz), out var known)) return known;
            var c = 0;
            if (built.HeightAt(gx, gz) is { } b && original.HeightAt(gx, gz) is { } r)
            {
                if (Math.Abs(b - r) <= Same) c = -1;
                else if (b - r >= TaperRaised)
                    // (and one raised only a little, under Raised, across a corner too: at a wall's jog the point diagonally below the
                    // jog's corner was raised a little with the ground round the foot, and with it counted a top the cell beside it had its
                    // tops across it -- a saddle, left unwalled under two thin fins of the walls' ends: Citadel's storm track, 2026-12-03;
                    // not a point raised more -- on a steep bank of the build's every point has one Drop over it across a corner)
                    c = (b - r < Raised ? Around8 : Around4).Any(d => RaisedAt(gx + d.Item1, gz + d.Item2, out var nb) && nb - b >= Drop) ? -1 : 1;
            }
            return classes[(gx, gz)] = c;
        }
        // a cell of the wall -- its low corners, a mask of Corner -- or -1: a cliff the build made (`taper`: or the foot of one, where it
        // dies away beside a wall's end -- the steep brown wedges left there otherwise)
        int Wall(int gx, int gz, bool taper)
        {
            var bh = new int[4]; var rh = new int[4]; var cls = new int[4];
            for (var k = 0; k < 4; k++)
            {
                int px = gx + Corner[k].Dx, pz = gz + Corner[k].Dz;
                if (built.HeightAt(px, pz) is not { } b || original.HeightAt(px, pz) is not { } r) return -1;
                bh[k] = b; rh[k] = r; cls[k] = Class(px, pz);
            }
            if (bh.Max() - bh.Min() < (taper ? TaperDrop : Steep) || rh.Max() - rh.Min() >= Steep || cls.Contains(0)) return -1;
            var lows = 0;
            for (var k = 0; k < 4; k++) if (cls[k] < 0) lows |= 1 << k;
            var n = System.Numerics.BitOperations.PopCount((uint)lows);
            if (n is 0 or 4 || lows is 0b1001 or 0b0110) return -1;   // (none, all, or a saddle: low corners across the cell)
            var lo = Enumerable.Range(0, 4).Where(k => cls[k] < 0).Select(k => bh[k]).ToArray();
            var hi = Enumerable.Range(0, 4).Where(k => cls[k] > 0).ToArray();
            if (!taper && hi.Any(k => bh[k] - rh[k] < Raised)) return -1;
            if (hi.Min(k => bh[k]) - lo.Max() < (taper ? TaperDrop : Drop) || lo.Min() <= Shore || hi.Max(k => bh[k]) - lo.Min() > Cliff) return -1;
            if (!InTown((gx + 0.5) * IslandFile.CellSize, (gz + 0.5) * IslandFile.CellSize)) return -1;
            // (under a building's box -- its footing: as it is)
            if (built.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) return -1;
            int x = gx % IslandCube.Cells, z = gz % IslandCube.Cells;
            if (cube.Decors.Any(d => d.YMax > d.YMin && x * 512 + 256 >= d.XMin && x * 512 + 256 <= d.XMax && z * 512 + 256 >= d.ZMin && z * 512 + 256 <= d.ZMax)) return -1;
            return lows;
        }
        var cells = new Dictionary<(int Gx, int Gz), int>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(built))
        {
            if (!cube.HasPolygons || original.CubeAt(cx, cz) is null) continue;
            for (var z = 0; z < IslandCube.Cells; z++)
                for (var x = 0; x < IslandCube.Cells; x++)
                    if (Wall(cx * IslandCube.Cells + x, cz * IslandCube.Cells + z, false) is var lows and >= 0) cells[(cx * IslandCube.Cells + x, cz * IslandCube.Cells + z)] = lows;
        }
        // (each wall on along its foot, cell by cell, while the build's cliff goes on lower)
        var reach = new Queue<(int, int)>(cells.Keys);
        while (reach.TryDequeue(out var at))
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var next = (at.Item1 + dx, at.Item2 + dz);
                if (cells.ContainsKey(next) || Wall(next.Item1, next.Item2, true) is not (var lows and >= 0)) continue;
                cells[next] = lows;
                reach.Enqueue(next);
            }
        if (cells.Count == 0) return "";

        // a cell's block: all of it, or with three corners low the triangle of its raised corner and the two beside it
        static (int X, int Z)[] Region((int Gx, int Gz) c, int lows)
        {
            if (System.Numerics.BitOperations.PopCount((uint)lows) < 3)
                return Round.Select(k => (c.Gx + Corner[k].Dx, c.Gz + Corner[k].Dz)).ToArray();
            var h = Enumerable.Range(0, 4).First(k => (lows & (1 << k)) == 0);
            var (hx, hz) = Corner[h];
            // (round the triangle the same way as Round)
            var a = (1 - hx, hz); var b = (hx, 1 - hz);
            var order = new[] { (hx, hz), a, b }.OrderBy(p => Array.IndexOf(Round, Array.IndexOf(Corner, p))).ToArray();
            return order.Select(p => (c.Gx + p.Item1, c.Gz + p.Item2)).ToArray();
        }
        var regions = cells.ToDictionary(kv => kv.Key, kv => Region(kv.Key, kv.Value));
        bool Holds((int, int) cell, (int X, int Z) p, (int X, int Z) q) => regions.TryGetValue(cell, out var r) && r.Contains(p) && r.Contains(q);
        // (the cell across a cell's edge p-q, or none: a diagonal)
        static (int, int)? Across((int Gx, int Gz) c, (int X, int Z) p, (int X, int Z) q)
        {
            if (p.X == q.X) return p.X == c.Gx ? (c.Gx - 1, c.Gz) : (c.Gx + 1, c.Gz);
            if (p.Z == q.Z) return p.Z == c.Gz ? (c.Gx, c.Gz - 1) : (c.Gx, c.Gz + 1);
            return null;
        }
        // the cap's height at a point: a raised point's ground; a low one's, the lowest raised point beside it along a block's edge (the
        // highest stood the cap up over the ground where a wall meets a bank going down: a fin)
        var caps = new Dictionary<(int X, int Z), int>();
        int Cap((int X, int Z) p)
        {
            if (caps.TryGetValue(p, out var known)) return known;
            var raised = Class(p.X, p.Z) > 0;
            var top = raised ? Built(p.X, p.Z) : int.MaxValue;
            if (!raised)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var q = (X: p.X + dx, Z: p.Z + dz);
                    if (Class(q.X, q.Z) <= 0) continue;
                    // (the two cells either side of the edge)
                    var sides = dx != 0 ? new[] { (Math.Min(p.X, q.X), p.Z - 1), (Math.Min(p.X, q.X), p.Z) } : new[] { (p.X - 1, Math.Min(p.Z, q.Z)), (p.X, Math.Min(p.Z, q.Z)) };
                    if (sides.Any(s => Holds(s, p, q))) top = Math.Min(top, Built(q.X, q.Z));
                }
            if (top == int.MaxValue) top = Built(p.X, p.Z);
            return caps[p] = top + Lift;
        }

        Vector3 At((int X, int Z) p, int y) => new(p.X * IslandFile.CellSize, y, p.Z * IslandFile.CellSize);
        var pieces = new Dictionary<(int, int), List<Piece>>();
        int faces = 0, hidden = 0, notches = 0;
        foreach (var (cell, region) in regions)
        {
            var list = pieces[cell] = new List<Piece>();
            var centre = region.Aggregate(Vector3.Zero, (s, p) => s + At(p, 0)) / region.Length;
            // (the sides of the block no other block shares: brick up to the coping's band, the band up to the cap)
            for (var i = 0; i < region.Length; i++)
            {
                var p = region[i]; var q = region[(i + 1) % region.Length];
                if (Across(cell, p, q) is { } next && Holds(next, p, q)) continue;
                int gp = Built(p.X, p.Z), gq = Built(q.X, q.Z), tp = Cap(p), tq = Cap(q);
                if (tp - gp < MinFace && tq - gq < MinFace) continue;
                int bp = gp - Sunk, bq = gq - Sunk, mp = Math.Max(bp, tp - Band), mq = Math.Max(bq, tq - Band);
                var mid = (At(p, 0) + At(q, 0)) / 2;
                var outward = Vector3.Normalize(new Vector3(mid.X - centre.X, 0, mid.Z - centre.Z));
                var dir = Vector3.Normalize(At(q, 0) - At(p, 0));
                float Along(Vector3 v) => Vector3.Dot(v, dir);
                var baseAlong = MathF.Floor(MathF.Min(Along(At(p, 0)), Along(At(q, 0))) / BrickTile) * BrickTile;
                float U(Vector3 v) => (Along(v) - baseAlong) / Texel;
                if (mp > bp || mq > bq)
                {
                    var k = MathF.Ceiling(Math.Max(mp, mq) / BrickCourse) * BrickCourse;
                    var pts = new List<Vector3> { At(p, bp), At(q, bq) };
                    if (mq > bq) pts.Add(At(q, mq));
                    if (mp > bp) pts.Add(At(p, mp));
                    list.Add(new Piece(pts.ToArray(), pts.Select(v => new Vector2(U(v), (k - v.Y) / Texel)).ToArray(), brickHandle, outward));
                }
                var band = new[] { At(p, mp), At(q, mq), At(q, tq), At(p, tp) };
                var tops = new[] { tp, tq, tq, tp };
                list.Add(new Piece(band, band.Select((v, j) => new Vector2(U(v), (tops[j] - v.Y) / Texel)).ToArray(), copingHandle, outward));
                faces++;
            }
            // (the cap: coping across the block, its pixels along the wall's front)
            var lows = cells[cell];
            var alongX = lows is 0b0011 or 0b1100 || System.Numerics.BitOperations.PopCount((uint)lows) != 2;
            var topPts = region.Select(p => At(p, Cap(p))).ToArray();
            float bx = MathF.Floor(topPts.Min(v => v.X) / BrickTile) * BrickTile, bz = MathF.Floor(topPts.Min(v => v.Z) / BrickTile) * BrickTile;
            Vector2 CapUv(Vector3 v) => alongX ? new((v.X - bx) / Texel, (v.Z - bz) / Texel) : new((v.Z - bz) / Texel, (v.X - bx) / Texel);
            if (topPts.Length == 3) list.Add(new Piece(topPts, topPts.Select(CapUv).ToArray(), copingHandle, Vector3.UnitY));
            else
            {
                // (two triangles, cut as the cell's ground is: region 0 (x,z) 1 (x+1,z) 2 (x+1,z+1) 3 (x,z+1))
                var cube = built.CubeAt(cell.Gx / IslandCube.Cells, cell.Gz / IslandCube.Cells)!;
                var diagonal = new IslandPolygon(cube.Polygon(cell.Gx % IslandCube.Cells, cell.Gz % IslandCube.Cells, 0)).Diagonal;
                var halves = diagonal ? new[] { new[] { 0, 1, 3 }, new[] { 1, 2, 3 } } : new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 3 } };
                foreach (var h in halves) list.Add(new Piece(h.Select(j => topPts[j]).ToArray(), h.Select(j => CapUv(topPts[j])).ToArray(), copingHandle, Vector3.UnitY));
            }
            // (the ground under the block no longer drawn; a notch's drawn as its town neighbour's)
            {
                var cube = built.CubeAt(cell.Gx / IslandCube.Cells, cell.Gz / IslandCube.Cells)!;
                int x = cell.Gx % IslandCube.Cells, z = cell.Gz % IslandCube.Cells;
                if (region.Length == 4)
                    for (var half = 0; half < 2; half++) { cube.SetPolygon(x, z, half, new IslandPolygon(cube.Polygon(x, z, half)).With(texFlag: 0, polyFlag: 0).Raw); hidden++; }
                else
                {
                    notches++;
                    // (the cell cut along the wall's front -- the engine's own diagonal for it: (x+1, z)-(x, z+1) when the raised corner is (x, z)
                    // or (x+1, z+1) -- its flat half the town's ground as its neighbour's, the half rising to the raised corner, behind the
                    // wall, not drawn: the ground's own cut across it rose in front of the wall's foot as a wedge)
                    var (hx, hz) = Corner[Enumerable.Range(0, 4).First(k => (cells[cell] & (1 << k)) == 0)];
                    var diagonal = hx == hz;
                    var rising = hx == 1 ? 1 : 0;
                    for (var half = 0; half < 2; half++) cube.SetPolygon(x, z, half, new IslandPolygon(cube.Polygon(x, z, half)).With(diagonal: diagonal).Raw);
                    foreach (var (dx, dz) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                    {
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= IslandCube.Cells || nz >= IslandCube.Cells || cells.ContainsKey((cell.Gx + dx, cell.Gz + dz))) continue;
                        var look = cube.Polygon(nx, nz, 0) & FaceLook;
                        var n = new IslandPolygon(look);
                        if (n.TexFlag == 0 && n.PolyFlag == 0) continue;
                        cube.SetPolygon(x, z, 1 - rising, (cube.Polygon(x, z, 1 - rising) & ~FaceLook) | look);
                        break;
                    }
                    cube.SetPolygon(x, z, rising, new IslandPolygon(cube.Polygon(x, z, rising)).With(texFlag: 0, polyFlag: 0).Raw);
                    hidden++;
                }
            }
        }

        // the blocks as bodies: a cube's cells together, a run at a time, each a decor drawn only (the ground under it is as it was)
        var header = (byte[])source.Header.Clone();
        int bodies = 0, left = 0;
        foreach (var cube in pieces.GroupBy(kv => (kv.Key.Item1 / IslandCube.Cells, kv.Key.Item2 / IslandCube.Cells)).OrderBy(g => g.Key.Item2).ThenBy(g => g.Key.Item1))
            foreach (var chunk in cube.OrderBy(kv => kv.Key.Item2).ThenBy(kv => kv.Key.Item1).Chunk(CellsPerBody))
            {
                var all = chunk.SelectMany(kv => kv.Value).ToList();
                if (all.Count == 0) continue;
                var lo = all.SelectMany(f => f.Points).Aggregate(Vector3.Min);
                var hi = all.SelectMany(f => f.Points).Aggregate(Vector3.Max);
                var origin = new Vector3(MathF.Round((lo.X + hi.X) / 2), MathF.Round(lo.Y), MathF.Round((lo.Z + hi.Z) / 2));
                var points = new List<Vector3>();
                var bodyFaces = new List<Face>();
                foreach (var f in all)
                {
                    var ids = Enumerable.Range(0, f.Points.Length).ToArray();
                    // (wound so that the plain cross product points the way it looks: Palace.BrickBuilding.AddBodies)
                    var nrm = Vector3.Cross(f.Points[1] - f.Points[0], f.Points[2] - f.Points[0]);
                    if (Vector3.Dot(nrm, f.Out) < 0) Array.Reverse(ids);
                    var first = points.Count;
                    points.AddRange(ids.Select(i => f.Points[i] - origin));
                    var uv = ids.SelectMany(i => new[] { (int)Math.Clamp(Math.Round(f.Uv[i].X * 256), 0, 65535), (int)Math.Clamp(Math.Round(f.Uv[i].Y * 256), 0, 65535) }).ToArray();
                    bodyFaces.Add(new Face(Enumerable.Range(first, ids.Length).ToArray(), 32, FaceNormal: first, Texture: new FaceTexture(f.Handle, uv), Lba2Type: WallType));
                }
                var body = new Body
                {
                    Game = 2, Static = true, Lit = true, Header = header, Vertices = points,
                    Bones = new List<Bone> { new(0, points.Count, 0, -1, new byte[8]) },
                    Faces = bodyFaces, Textures = (uint[])source.Textures.Clone(),
                    LightScale = Enumerable.Repeat(LightLength, points.Count).ToArray(),
                };
                var number = o.NewBodyBase + report.NewBodies.Count;
                report.NewBodies.Add(body.Write());
                bodies++;
                left += Palace.BrickBuilding.AddToCubes(built, number | page << IslandFile.DecorPageShift, 0, origin.X, (int)origin.Y, origin.Z,
                    lo.X, hi.X, (int)MathF.Floor(lo.Y), Palace.BrickBuilding.NoBoxTop, lo.Z, hi.Z, IslandDecors.MaxPerCubeRaceTrack).Full;
            }
        if (Environment.GetEnvironmentVariable("RT_TOWNWALLS") == "1")
            Console.Error.WriteLine("town walls: " + string.Join(" ", cells.OrderBy(c => c.Key.Gz).ThenBy(c => c.Key.Gx).Select(c => $"{c.Key.Gx},{c.Key.Gz}:{c.Value:X}")));
        if (Environment.GetEnvironmentVariable("RT_TOWNWALLS") == "1")
            foreach (var (c, list) in pieces.OrderBy(kv => kv.Key.Item2).ThenBy(kv => kv.Key.Item1))
                foreach (var f in list)
                    Console.Error.WriteLine($"  piece {c.Item1},{c.Item2} h{f.Handle} out ({f.Out.X:0.##},{f.Out.Y:0.##},{f.Out.Z:0.##}) y {f.Points.Min(v => v.Y):0}..{f.Points.Max(v => v.Y):0} " +
                                            string.Join(" ", f.Points.Select(v => $"({v.X / 512:0.##},{v.Y:0},{v.Z / 512:0.##})")));
        return $"the town's retaining walls: {cells.Count} cells the build raised beside the town's own ground walled in the town's brick ({notches} notches), " +
               $"{faces} sides, {bodies} bodies, {hidden} ground triangles under them no longer drawn" + (left > 0 ? $" -- {left} left out (a cube full)" : "");
    }
}

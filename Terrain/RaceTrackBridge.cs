using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace LBAAssembler.Terrain;

// A bridge off the lap, for the car driven round an island outside a race (RaceTrackPlan.Bridges): Volcano Island's, over its lava river
// -- the user, 2026-12-13: "Let's also change the island so that a car can drive around it - there's a large lava river that runs though
// the island let's add a bridge".
//
// Its deck is a floor of the race-track mode's own (RACEMOD.CPP open_area= with its seventh number 1, a bridge: level, open at its two
// ends onto the banks, walled along its sides), From..To the rectangle the car's middle is kept in (island cells, the plan's), Floor its
// height; the ground under it is left as it is -- the river runs on under the arches. What is seen is built here, of basalt: the deck
// Deck cells to each side of the rectangle's middle line, paved in bands, a parapet each side with a coping, posts along it and a taller
// pylon at each corner with a red crystal on it (the island's own: RaceTrackCrystals); under it stone arches across the river from bank
// to bank, their piers pointed against the flow, standing in the lava and lit by it from below. Two bodies (a body has 550 points and
// faces at most), each a decor at the deck's middle; their boxes ones nothing touches.
internal sealed class BridgeRun
{
    public double[] From { get; set; } = Array.Empty<double>();
    public double[] To { get; set; } = Array.Empty<double>();
    public double Floor { get; set; }
    // the deck's half width as built (cells): the rectangle's own and the car's half width and the parapet more
    public double Deck { get; set; } = 2.5;
}

// A way over the ground for the car (RaceTrackPlan.GroundWays): Points a line of [x, z] or [x, z, height] (island cells, the plan's). The
// ground's corners within Half cells of it are set to the line's height there (between two points with none, left as they are; one with
// none stands for the ground as it is at that point), eased back to the ground as it was over Feather cells more; its cells are opened
// for the car -- the rock's blocking bit and the cars' wall taken off, lava and sea left as they are -- and what the grading left steep
// beside it is walled for the cars (RaceTrackBuilder.CarWall).
internal sealed class GroundWayRun
{
    public double[][] Points { get; set; } = Array.Empty<double[]>();
    public double Half { get; set; } = 2;
    public double Feather { get; set; } = 2;
}

internal static class RaceTrackGroundWay
{
    private const double Clear = 1.0;
    public static void Carve(IslandFile island, IEnumerable<GroundWayRun> runs, int originX, int originZ, RaceTrackReport report, IEnumerable<BridgeRun>? bridges = null)
    {
        foreach (var run in runs.Where(r => r.Points.Length >= 2 && r.Points.All(p => p.Length >= 2)))
        {
            var pts = run.Points.Select(p => (X: p[0] + originX, Z: p[1] + originZ, H: p.Length >= 3 ? p[2] : (double?)null)).ToArray();
            // (a point with no height: the ground's there, as it is now)
            double At((double X, double Z, double? H) p) => p.H ?? IslandOps.Altitude(island, p.X * 512, p.Z * 512) ?? 0;
            var ends = pts.Select(At).ToArray();
            var reach = run.Half + run.Feather;
            int x0 = (int)Math.Floor(pts.Min(p => p.X) - reach) - 1, x1 = (int)Math.Ceiling(pts.Max(p => p.X) + reach) + 1;
            int z0 = (int)Math.Floor(pts.Min(p => p.Z) - reach) - 1, z1 = (int)Math.Ceiling(pts.Max(p => p.Z) + reach) + 1;
            // (the nearest place of the line to (x, z): how far, the line's height there, and whether the line has one)
            (double D, double H, bool Set) Near(double x, double z)
            {
                var best = (D: double.MaxValue, H: 0.0, Set: false);
                for (var i = 0; i + 1 < pts.Length; i++)
                {
                    double dx = pts[i + 1].X - pts[i].X, dz = pts[i + 1].Z - pts[i].Z, l2 = dx * dx + dz * dz;
                    var t = l2 <= 0 ? 0 : Math.Clamp(((x - pts[i].X) * dx + (z - pts[i].Z) * dz) / l2, 0, 1);
                    var d = Math.Sqrt(Math.Pow(x - pts[i].X - dx * t, 2) + Math.Pow(z - pts[i].Z - dz * t, 2));
                    if (d < best.D) best = (d, ends[i] + (ends[i + 1] - ends[i]) * t, pts[i].H is not null || pts[i + 1].H is not null);
                }
                return best;
            }
            bool Bridged(double x, double z) => bridges?.Any(b => b.From.Length >= 2 && b.To.Length >= 2 &&
                x >= Math.Min(b.From[0], b.To[0]) + originX - b.Deck && x <= Math.Max(b.From[0], b.To[0]) + originX + b.Deck &&
                z >= Math.Min(b.From[1], b.To[1]) + originZ - 0.5 && z <= Math.Max(b.From[1], b.To[1]) + originZ + 0.5) == true;
            var moved = new HashSet<(int, int)>();
            var targets = new List<(int X, int Z, int H)>();
            for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
            {
                if (x < 0 || z < 0 || !island.HasVertex(x, z) || island.HeightAt(x, z) is not { } was) continue;
                var near = Near(x, z);
                if (!near.Set || near.D >= reach) continue;
                var w = near.D <= run.Half ? 1 : 1 - (near.D - run.Half) / Math.Max(0.01, run.Feather);
                var to = (int)Math.Round(was + (near.H - was) * w);
                if (Math.Abs(to - was) >= 8) targets.Add((x, z, to));
            }
            foreach (var (x, z, h) in targets) { island.SetHeight(x, z, h); moved.Add((x, z)); }
            int opened = 0, burning = 0, walled = 0;
            var way = new HashSet<(int, int)>();
            for (var z = z0; z < z1; z++)
            for (var x = x0; x < x1; x++)
            {
                if (x < 0 || z < 0 || island.CubeAt(x / IslandCube.Cells, z / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                if (Near(x + 0.5, z + 0.5).D > run.Half + 0.35) continue;
                way.Add((x, z));
                for (var half = 0; half < 2; half++)
                {
                    var p = new IslandPolygon(cube.Polygon(x % IslandCube.Cells, z % IslandCube.Cells, half));
                    if (p.TexFlag == 0 && p.PolyFlag == 0) continue;
                    // (lava or sea: left as it is -- and said, unless a bridge's deck is over it, the car on that)
                    if (p.CodeJeu is 1 or 9 or 13 or 15) { if (!Bridged(x + 0.5, z + 0.5)) burning++; continue; }
                    if (!p.Col && p.CodeJeu != RaceTrackBuilder.CarWall) continue;
                    cube.SetPolygon(x % IslandCube.Cells, z % IslandCube.Cells, half, p.With(col: false, codeJeu: p.CodeJeu == RaceTrackBuilder.CarWall ? 0 : p.CodeJeu).Raw);
                    opened++;
                }
            }
            // (beside it, what the grading left steeper than one in one: a wall to the cars, as the lap's own banks are)
            for (var z = z0; z < z1; z++)
            for (var x = x0; x < x1; x++)
            {
                if (x < 0 || z < 0 || way.Contains((x, z)) || island.CubeAt(x / IslandCube.Cells, z / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                var corners = new[] { (x, z), (x + 1, z), (x, z + 1), (x + 1, z + 1) };
                if (!corners.Any(moved.Contains)) continue;
                var hs = corners.Select(c => island.HeightAt(c.Item1, c.Item2) ?? 0).ToArray();
                if (hs.Max() - hs.Min() < 600) continue;
                for (var half = 0; half < 2; half++)
                {
                    var p = new IslandPolygon(cube.Polygon(x % IslandCube.Cells, z % IslandCube.Cells, half));
                    if ((p.TexFlag == 0 && p.PolyFlag == 0) || p.Col || p.CodeJeu != 0) continue;
                    cube.SetPolygon(x % IslandCube.Cells, z % IslandCube.Cells, half, p.With(col: true, codeJeu: RaceTrackBuilder.CarWall).Raw);
                    walled++;
                }
            }
            // (and what of the island's own stands in it and stops a car -- its crystals, each a box -- is taken out: a decor whose box
            // comes within Clear cells of the line; the track's own pieces, their boxes ones nothing touches, stay)
            var out_ = new List<string>();
            foreach (var (kx, kz, kcube) in IslandOps.CubeCells(island))
            {
                var gone = kcube.Decors.Where(d =>
                {
                    if (d.YMax <= d.YMin) return false;
                    var c = RaceTrackBuilder.DecorCells(d, kx, kz);
                    if (c.X1 < x0 || c.X0 > x1 || c.Z1 < z0 || c.Z0 > z1) return false;
                    for (var i = 0; i + 1 < pts.Length; i++)
                    {
                        var n = (int)Math.Ceiling(Math.Max(Math.Abs(pts[i + 1].X - pts[i].X), Math.Abs(pts[i + 1].Z - pts[i].Z)) * 4) + 1;
                        for (var k = 0; k <= n; k++)
                        {
                            double x = pts[i].X + (pts[i + 1].X - pts[i].X) * k / n, z = pts[i].Z + (pts[i + 1].Z - pts[i].Z) * k / n;
                            double ddx = Math.Max(0, Math.Max(c.X0 - x, x - c.X1)), ddz = Math.Max(0, Math.Max(c.Z0 - z, z - c.Z1));
                            if (ddx * ddx + ddz * ddz < Clear * Clear) return true;
                        }
                    }
                    return false;
                }).ToList();
                foreach (var d in gone) { kcube.Decors.Remove(d); var c = RaceTrackBuilder.DecorCells(d, kx, kz); out_.Add($"body {d.Body & 0xFFFF} at ({(c.X0 + c.X1) / 2:0.0}, {(c.Z0 + c.Z1) / 2:0.0})"); }
            }
            for (var i = 0; i + 1 < pts.Length; i++) report.GroundWayLines.Add(new[] { pts[i].X, pts[i].Z, pts[i + 1].X, pts[i + 1].Z, run.Half });
            report.Notes.Add($"a way over the ground for the car from ({pts[0].X:0.0}, {pts[0].Z:0.0}) to ({pts[^1].X:0.0}, {pts[^1].Z:0.0}): {moved.Count} corners graded, " +
                             $"{opened} triangles opened, {walled} beside it walled, {out_.Count} of the island's own objects in it taken out" + (out_.Count > 0 ? " (" + string.Join(", ", out_) + ")" : "") + (burning > 0 ? $"; WARNING: {burning} of its triangles are lava or sea" : ""));
        }
    }
}

internal static class RaceTrackBridge
{
    private const int NoBoxTop = -32000;
    // the island palettes' ramps as the game draws them on Volcano Island (the in-game swatches, 2026-10-11): 11 grey rock, 4 its dark
    // brown rock, 6 lava, 5 the crystals' red
    private const int Grey = 11, Rock = 4, Lava = 6, Crystal = 5;
    private const float Slab = 230, ParapetWide = 190, ParapetHigh = 300, Coping = 70, PierHalf = 170;

    public static void Place(IslandFile island, IEnumerable<BridgeRun> runs, int originX, int originZ, RaceTrackOptions o, RaceTrackReport report)
    {
        foreach (var run in runs.Where(r => r.From.Length >= 2 && r.To.Length >= 2))
        {
            double x0 = Math.Min(run.From[0], run.To[0]) + originX, x1 = Math.Max(run.From[0], run.To[0]) + originX;
            double z0 = Math.Min(run.From[1], run.To[1]) + originZ, z1 = Math.Max(run.From[1], run.To[1]) + originZ;
            var floor = (int)Math.Round(run.Floor);
            // (the engine's deck: under 0, a bridge 1)
            report.OpenAreas.Add(new[] { (int)Math.Round(x0 * 512), (int)Math.Round(z0 * 512), (int)Math.Round(x1 * 512), (int)Math.Round(z1 * 512), floor, 0, 1 });
            if (o.NewBodyBase < 0) { report.Notes.Add("WARNING: the bridge: no place for new bodies -- its deck is there, nothing of it is seen"); continue; }
            var alongZ = z1 - z0 >= x1 - x0;
            double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, length = (alongZ ? z1 - z0 : x1 - x0) * 512, half = run.Deck * 512;
            // (the ground under its middle line and under each side, every quarter cell along it: the river's bed, the banks)
            double Ground(double along, double across)
            {
                double wx = alongZ ? cx * 512 + across : cx * 512 + along, wz = alongZ ? cz * 512 + along : cz * 512 - across;
                return (IslandOps.Altitude(island, wx, wz) ?? floor - 2000) - floor;
            }
            // the river: where the ground under the middle is well under the deck
            var steps = (int)Math.Round(length / 128);
            var low = Enumerable.Range(0, steps + 1).Select(i => -length / 2 + i * 128.0).Where(a => Ground(a, 0) < -(Slab + 520)).ToArray();
            if (IslandDecors.Locate(island, cx * 512, cz * 512) is not { } at || at.Cube.Decors.Count + 2 > IslandDecors.MaxPerCubeRaceTrack)
            { report.Notes.Add($"WARNING: the bridge at ({cx:0.0}, {cz:0.0}): no room for its bodies"); continue; }
            var (a0, a1) = low.Length > 0 ? (low[0], low[^1]) : (-length / 4, length / 4);
            var arches = Math.Max(1, (int)Math.Round((a1 - a0) / 1650));
            var bodies = new[] { Deck((float)half, (float)length), Arches((float)half, (float)length, (float)a0, (float)a1, arches, Ground) };
            foreach (var body in bodies)
            {
                var d = IslandDecors.Blank(o.NewBodyBase + report.NewBodies.Count, at.X, floor, at.Z, alongZ ? 0 : 1024);
                var ext = (int)Math.Ceiling(Math.Sqrt(half * half + length * length / 4)) + 400;
                d.XMin = at.X - ext; d.XMax = at.X + ext; d.ZMin = at.Z - ext; d.ZMax = at.Z + ext; d.YMin = floor - 2600; d.YMax = NoBoxTop;
                at.Cube.Decors.Add(d);
                report.NewBodies.Add(body);
            }
            report.Notes.Add($"a bridge off the lap at ({cx:0.0}, {cz:0.0}), {length / 512:0.0} cells long, its deck {floor} high and {run.Deck * 2:0.0} cells wide: {arches} arch(es) over the river " +
                             $"({(a1 - a0) / 512:0.0} cells of it, its bed {-Ground((a0 + a1) / 2, 0):0} under the deck)");
        }
    }

    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.4f));
    // a face's colour by the way it looks: `ramp`, from `dark` up `span` steps as it faces the light
    private static int Shade(Vector3 n, int ramp, int dark, int span) => ramp * 16 + Math.Clamp(dark + (int)Math.Round(span * Math.Max(0, Vector3.Dot(Vector3.Normalize(n), Sun))), 0, 15);

    // (points shared: the faces are coloured one by one, not lit by the game)
    private sealed class Shared
    {
        public readonly RaceTrackRaisedBody.Mesh M = new();
        private readonly Dictionary<(int, int, int), int> seen = new();
        public int P(float x, float y, float z)
        {
            var key = ((int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(z));
            if (!seen.TryGetValue(key, out var i)) seen[key] = i = M.P(new Vector3(key.Item1, key.Item2, key.Item3));
            return i;
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int colour, Vector3 outward) => M.Quad(P(a.X, a.Y, a.Z), P(b.X, b.Y, b.Z), P(c.X, c.Y, c.Z), P(d.X, d.Y, d.Z), colour, outward);
        public void Tri(Vector3 a, Vector3 b, Vector3 c, int colour, Vector3 outward) => M.Tri(P(a.X, a.Y, a.Z), P(b.X, b.Y, b.Z), P(c.X, c.Y, c.Z), colour, outward);
        // a box's four sides and its top, each its own shade
        public void Box(float xa, float xb, float ya, float yb, float za, float zb, int ramp, int dark, int span, bool top = true)
        {
            Quad(new(xa, ya, za), new(xb, ya, za), new(xb, yb, za), new(xa, yb, za), Shade(-Vector3.UnitZ, ramp, dark, span), -Vector3.UnitZ);
            Quad(new(xa, ya, zb), new(xb, ya, zb), new(xb, yb, zb), new(xa, yb, zb), Shade(Vector3.UnitZ, ramp, dark, span), Vector3.UnitZ);
            Quad(new(xa, ya, za), new(xa, ya, zb), new(xa, yb, zb), new(xa, yb, za), Shade(-Vector3.UnitX, ramp, dark, span), -Vector3.UnitX);
            Quad(new(xb, ya, za), new(xb, ya, zb), new(xb, yb, zb), new(xb, yb, za), Shade(Vector3.UnitX, ramp, dark, span), Vector3.UnitX);
            if (top) Quad(new(xa, yb, za), new(xb, yb, za), new(xb, yb, zb), new(xa, yb, zb), Shade(Vector3.UnitY, ramp, dark, span), Vector3.UnitY);
        }
        // a four-sided point on a square (a post's cap, a crystal)
        public void Point(float x, float z, float r, float y, float tip, int ramp, int dark, int span)
        {
            var c = new[] { new Vector3(x - r, y, z - r), new Vector3(x + r, y, z - r), new Vector3(x + r, y, z + r), new Vector3(x - r, y, z + r) };
            var apex = new Vector3(x, y + tip, z);
            for (var i = 0; i < 4; i++)
            {
                var n = Vector3.Cross(c[(i + 1) % 4] - c[i], apex - c[i]);
                if (Vector3.Dot(n, (c[i] + c[(i + 1) % 4]) / 2 - new Vector3(x, y, z)) < 0) n = -n;
                Tri(c[i], c[(i + 1) % 4], apex, Shade(n, ramp, dark, span), n);
            }
        }
    }

    // The deck (z along it, x across, y up; the origin its middle, on its surface): the paving, the parapets and their coping, the posts,
    // the corner pylons and their crystals.
    public static byte[] Deck(float half, float length)
    {
        var s = new Shared();
        float l = length / 2, inner = half - ParapetWide;
        // the paving, in bands: a darker one every other cell, a pale kerb line at each parapet's foot
        var bands = Math.Max(2, (int)Math.Round(length / 512));
        for (var i = 0; i < bands; i++)
        {
            float za = -l + length * i / bands, zb = -l + length * (i + 1) / bands;
            s.Quad(new(-inner + 90, 0, za), new(inner - 90, 0, za), new(inner - 90, 0, zb), new(-inner + 90, 0, zb), Grey * 16 + (i % 2 == 0 ? 4 : 5), Vector3.UnitY);
            foreach (var side in new[] { -1f, 1f })
                s.Quad(new(side * (inner - 90), 0, za), new(side * inner, 0, za), new(side * inner, 0, zb), new(side * (inner - 90), 0, zb), Grey * 16 + (i % 2 == 0 ? 7 : 6), Vector3.UnitY);
        }
        // the slab's edges and its underside
        s.Quad(new(-half, -Slab, -l), new(half, -Slab, -l), new(half, -Slab, l), new(-half, -Slab, l), Rock * 16 + 1, -Vector3.UnitY);
        foreach (var e in new[] { -1f, 1f })
            s.Quad(new(-half, -Slab, e * l), new(half, -Slab, e * l), new(half, 0, e * l), new(-half, 0, e * l), Shade(new Vector3(0, 0, e), Grey, 2, 4), new Vector3(0, 0, e));
        foreach (var side in new[] { -1f, 1f })
        {
            var outw = new Vector3(side, 0, 0);
            float xo = side * half, xi = side * inner;
            // the parapet: its outer face down to the slab's foot, its inner face, the coping over it -- a bevel each side and a flat top
            s.Quad(new(xo, -Slab, -l), new(xo, -Slab, l), new(xo, ParapetHigh, l), new(xo, ParapetHigh, -l), Shade(outw, Grey, 2, 5), outw);
            s.Quad(new(xi, 0, -l), new(xi, 0, l), new(xi, ParapetHigh, l), new(xi, ParapetHigh, -l), Shade(-outw, Grey, 3, 5), -outw);
            float co = side * (half + 40), ci = side * (inner - 40), ct = ParapetHigh + Coping;
            s.Quad(new(xo, ParapetHigh, -l), new(xo, ParapetHigh, l), new(co, ParapetHigh + 25, l), new(co, ParapetHigh + 25, -l), Rock * 16 + 3, -Vector3.UnitY + outw);
            s.Quad(new(co, ParapetHigh + 25, -l), new(co, ParapetHigh + 25, l), new(side * (half - 30), ct, l), new(side * (half - 30), ct, -l), Shade(outw + Vector3.UnitY, Grey, 4, 6), outw + Vector3.UnitY);
            s.Quad(new(side * (half - 30), ct, -l), new(side * (half - 30), ct, l), new(side * (inner + 30), ct, l), new(side * (inner + 30), ct, -l), Grey * 16 + 9, Vector3.UnitY);
            s.Quad(new(side * (inner + 30), ct, -l), new(side * (inner + 30), ct, l), new(ci, ParapetHigh + 25, l), new(ci, ParapetHigh + 25, -l), Shade(-outw + Vector3.UnitY, Grey, 4, 6), -outw + Vector3.UnitY);
            s.Quad(new(ci, ParapetHigh + 25, -l), new(ci, ParapetHigh + 25, l), new(xi, ParapetHigh, l), new(xi, ParapetHigh, -l), Rock * 16 + 3, -Vector3.UnitY - outw);
            foreach (var e in new[] { -1f, 1f })
                s.Quad(new(xo, 0, e * l), new(xi, 0, e * l), new(xi, ParapetHigh, e * l), new(xo, ParapetHigh, e * l), Shade(new Vector3(0, 0, e), Grey, 2, 4), new Vector3(0, 0, e));
            // the posts along it, a pointed cap on each; a pylon at each end, a red crystal standing on it
            var posts = Math.Max(1, (int)Math.Round(length / 1536) - 1);
            float px = side * (half - ParapetWide / 2);
            for (var i = 1; i <= posts; i++)
            {
                var z = -l + length * i / (posts + 1);
                s.Box(px - 130, px + 130, ct, ct + 190, z - 130, z + 130, Rock, 3, 5, top: false);
                s.Point(px, z, 130, ct + 190, 150, Grey, 5, 5);
            }
            foreach (var e in new[] { -1f, 1f })
            {
                var z = e * (l - 190);
                s.Box(px - 190, px + 190, ct, ct + 560, z - 190, z + 190, Rock, 3, 5, top: false);
                s.Box(px - 235, px + 235, ct + 560, ct + 640, z - 235, z + 235, Grey, 4, 6);
                s.Point(px, z, 120, ct + 640, 560, Crystal, 4, 7);
            }
        }
        return s.M.Write();
    }

    // The arches under it: `arches` of them from `a0` to `a1` along it (the river), the ground's height under the deck's surface asked
    // of `ground` (along, across). Each side's wall from the slab down to the arches' rings and, past the river, to the banks; the
    // vaults; the piers between them, pointed both ways, down into the lava, their feet and the vaults lit by it.
    public static byte[] Arches(float half, float length, float a0, float a1, int arches, Func<double, double, double> ground)
    {
        var s = new Shared();
        float l = length / 2, wall = half - 30, span = (a1 - a0) / arches;
        const int Segments = 6;
        var rise = MathF.Min((span - 2 * PierHalf) / 2, 720);
        float crown = -Slab - 90, spring = crown - rise;
        for (var k = 0; k < arches; k++)
        {
            float za = a0 + span * k + PierHalf, zb = a0 + span * (k + 1) - PierHalf, zc = (za + zb) / 2, r = (zb - za) / 2;
            Vector3 On(int i, float x, float grow = 0)
            {
                var th = MathF.PI * i / Segments;
                return new Vector3(x, spring + (rise + grow) * MathF.Sin(th), zc - (r + grow) * MathF.Cos(th));
            }
            for (var i = 0; i < Segments; i++)
            {
                var mid = MathF.PI * (i + 0.5f) / Segments;
                var inward = new Vector3(0, -MathF.Sin(mid), MathF.Cos(mid));
                // the vault: lit from below by the lava, most where it faces straight down at it
                s.Quad(On(i, -wall), On(i + 1, -wall), On(i + 1, wall), On(i, wall), Lava * 16 + 2 + (int)MathF.Round(3 * MathF.Sin(mid)), inward);
                foreach (var side in new[] { -1f, 1f })
                {
                    var outw = new Vector3(side, 0, 0);
                    // the ring of stones round the opening, paler, and the wall over it up to the slab
                    s.Quad(On(i, side * wall), On(i + 1, side * wall), On(i + 1, side * wall, 110), On(i, side * wall, 110), Grey * 16 + (i % 2 == 0 ? 8 : 7), outw);
                    var top0 = On(i, side * wall, 110); var top1 = On(i + 1, side * wall, 110);
                    s.Quad(top0, top1, new(side * wall, -Slab, top1.Z), new(side * wall, -Slab, top0.Z), Shade(outw, Grey, 2, 5) , outw);
                }
            }
        }
        // the piers: one between each two arches and one at each edge of the river, the arches' feet on them
        for (var j = 0; j <= arches; j++)
        {
            {
                var z = a0 + span * j;
                var foot = (float)Math.Min(ground(z, 0), Math.Min(ground(z, -half), ground(z, half))) - 120;
                foot = MathF.Min(foot, spring - 300);
                float glow = MathF.Min(spring - 100, foot + 520);
                float pa = z - PierHalf, pb = z + PierHalf;
                foreach (var (ya, yb, lit) in new[] { (glow, spring, false), (foot, glow, true) })
                {
                    foreach (var e in new[] { -1f, 1f })
                    {
                        // its faces under the vaults, and its pointed ends up and down the river
                        var zf = e < 0 ? pa : pb;
                        s.Quad(new(-wall, ya, zf), new(wall, ya, zf), new(wall, yb, zf), new(-wall, yb, zf), lit ? Lava * 16 + 5 : Shade(new Vector3(0, 0, e), Rock, 2, 4), new Vector3(0, 0, e));
                    }
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var prow = new Vector3(side * (wall + 300), 0, z);
                        foreach (var e in new[] { -1f, 1f })
                        {
                            var zf = e < 0 ? pa : pb;
                            var n = new Vector3(side * PierHalf, 0, e * 300);
                            s.Quad(new(side * wall, ya, zf), new(prow.X, ya, z), new(prow.X, yb, z), new(side * wall, yb, zf), lit ? Lava * 16 + (e < 0 ? 6 : 7) : Shade(n, Grey, 2, 6), n);
                        }
                        if (!lit)
                        {
                            // (the prow's sloped cap up to the wall)
                            var up = new Vector3(side * wall, yb + 260, z);
                            foreach (var e in new[] { -1f, 1f })
                            {
                                var zf = e < 0 ? pa : pb;
                                var n = new Vector3(side * 0.6f, 0.7f, e * 0.4f);
                                s.Tri(new(side * wall, yb, zf), new(prow.X, yb, z), up, Shade(n, Grey, 4, 6), n);
                            }
                        }
                    }
                }
            }
        }
        // past the river each way: the wall down to the bank, a cell at a time
        foreach (var (from, to) in new[] { (-l, a0), (a1, l) })
        {
            var cells = Math.Max(1, (int)Math.Ceiling((to - from) / 512));
            for (var i = 0; i < cells; i++)
            {
                float za = from + (to - from) * i / cells, zb = from + (to - from) * (i + 1) / cells;
                foreach (var side in new[] { -1f, 1f })
                {
                    var outw = new Vector3(side, 0, 0);
                    float ga = MathF.Min(-Slab - 40, (float)ground(za, side * half) - 150), gb = MathF.Min(-Slab - 40, (float)ground(zb, side * half) - 150);
                    // (at the river's edge, down to the arch's springing at least: the first arch's ring ends on it)
                    if (Math.Abs(za - a1) < 1 || Math.Abs(za - a0) < 1) ga = MathF.Min(ga, spring - 300);
                    if (Math.Abs(zb - a0) < 1 || Math.Abs(zb - a1) < 1) gb = MathF.Min(gb, spring - 300);
                    s.Quad(new(side * wall, ga, za), new(side * wall, gb, zb), new(side * wall, -Slab, zb), new(side * wall, -Slab, za), Shade(outw, Grey, 2, 5), outw);
                }
            }
        }
        return s.M.Write();
    }
}

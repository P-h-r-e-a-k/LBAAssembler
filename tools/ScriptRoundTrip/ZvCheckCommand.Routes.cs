using System.Text;
using LBAAssembler.Scenes;

namespace ScriptRoundTrip;

// zvcheck --routes: where Twinsen can walk among the actors' boxes, and the order the boxes put the actors in when drawn -- to compare a
// scene before and after its boxes change (a box that closes a doorway, a passage, the way to someone; a box that turns a chair's order with
// its sitter's).
//   - The walk: his place on a 32-unit lattice, standing on the grid's cell tops (a brick up -- the stairs -- level, or any way down: as the
//     findings' "where he can get"), his box (Twinsen sporty's) meeting no solid actor's (CheckObjCol: the boxes overlap, strictly; armour 118
//     walked through; the invisible stop him), the bricks taken at his position only (lenient: his corners not tried). From the scene's start
//     and from beside each zone that brings him in (a door's other side). A zone to another scene is reached when his place is in it, and
//     not walked on past.
//   - What he gets to: each door zone; each actor, by the nearest place he stands to its origin (flat distance, as the scripts' distance()).
//   - The draw order: SORT.CPP TreeInsert's for an interior, of each two drawn actors (a body, not INVISIBLE) whose boxes are within 2,000 of
//     each other: vb = max(dxb, dyb, dzb) - max(dxa, dya, dza), its sign which of the two comes first. Twinsen, who moves, not in it.
internal static partial class ZvCheckCommand
{
    private const int Lattice = 32;
    private const uint ObjBackgroundFlag = 1u << 13;

    private static void Routes(Context ctx, SceneModel model, List<Row> rows, Room room, StringBuilder o)
    {
        var (hx0, hy0, hz0, hx1, hy1, hz1) = ctx.Hero;
        o.AppendLine($"== scene routes: {model.Actors.Count} actors, Twinsen's box x {hx0}..{hx1} y {hy0}..{hy1} z {hz0}..{hz1}, on a {Lattice} lattice");
        var solid = room.Solid;
        var blockers = rows.Where(r => r.HasBox && !r.WalkThrough).Select(r => (r.Index, r.Box)).ToList();
        var doors = room.Doors;
        var clear = (hy1 + 255) / 256;
        bool Stand(int cx, int l, int cz)
        {
            if (solid is null) return l == 0;
            if (cx < 0 || cz < 0 || cx >= 64 || cz >= 64 || l < 0 || l >= 25 || !solid(cx, l, cz)) return false;
            for (var k = 1; k <= clear; k++) if (l + k < 25 && solid(cx, l + k, cz)) return false;
            return true;
        }
        // (his floor's y at a level: the cell's top; an exterior: the scene start's y)
        int FloorY(int l) => solid is null ? model.Hero.Y : (l + 1) * 256;
        bool Blocked(int x, int y, int z)
        {
            foreach (var (_, b) in blockers)
                if (x + hx0 < b.X1 && x + hx1 > b.X0 && z + hz0 < b.Z1 && z + hz1 > b.Z0 && y + hy0 < b.Y1 && y + hy1 > b.Y0) return true;
            return false;
        }
        int? DoorAt(int x, int y, int z)
        {
            for (var i = 0; i < doors.Count; i++)
            {
                var d = doors[i];
                if (x >= d.X0 && x <= d.X1 && z >= d.Z0 && z <= d.Z1 && y >= d.Y0 && y <= d.Y1) return i;
            }
            return null;
        }
        var seen = new HashSet<long>();
        var queue = new Queue<(int X, int Z, int L)>();
        var reached = new List<(int X, int Y, int Z)>();
        var doorReached = new bool[doors.Count];
        static long Key(int x, int z, int l) => ((long)l << 40) | ((long)(x + 4096) << 20) | (long)(z + 4096);
        void Add(int x, int z, int l, bool seed = false)
        {
            if (x < 0 || z < 0 || x >= 32768 || z >= 32768) return;
            if (!seen.Add(Key(x, z, l))) return;
            var y = FloorY(l);
            if (!seed && Blocked(x, y, z)) return;
            if (DoorAt(x, y, z) is { } d) { doorReached[d] = true; if (!seed) return; }
            reached.Add((x, y, z));
            queue.Enqueue((x, z, l));
        }
        // (the seeds: the scene's start; beside each zone that takes him away -- where its door brings him in, as near as can be told)
        int? LevelAt(int x, int y, int z)
        {
            if (solid is null) return 0;
            int cx = x >> 9, cz = z >> 9;
            for (var l = Math.Min(24, (y + 128) / 256 - 1); l >= 0; l--) if (Stand(cx, l, cz)) return l;
            return null;
        }
        var h = model.Hero;
        var seeds = new List<(int X, int Z, int L, string What)>();
        if (LevelAt(h.X, h.Y, h.Z) is { } sl) seeds.Add((h.X / Lattice * Lattice, h.Z / Lattice * Lattice, sl, "the scene's start"));
        foreach (var d in doors)
        {
            // (the ring of places 300 outside the zone, at the zone's floors)
            var best = (X: 0, Z: 0, L: -1);
            for (var x = d.X0 - 320; x <= d.X1 + 320 && best.L < 0; x += Lattice)
                foreach (var z in new[] { d.Z0 - 320, d.Z1 + 320 })
                    if (LevelAt(x, d.Y0 + 600, z) is { } l && !Blocked(x, FloorY(l), z) && DoorAt(x, FloorY(l), z) is null) { best = (x / Lattice * Lattice, z / Lattice * Lattice, l); break; }
            for (var z = d.Z0 - 320; z <= d.Z1 + 320 && best.L < 0; z += Lattice)
                foreach (var x in new[] { d.X0 - 320, d.X1 + 320 })
                    if (LevelAt(x, d.Y0 + 600, z) is { } l && !Blocked(x, FloorY(l), z) && DoorAt(x, FloorY(l), z) is null) { best = (x / Lattice * Lattice, z / Lattice * Lattice, l); break; }
            if (best.L >= 0) seeds.Add((best.X, best.Z, best.L, $"beside the zone to scene {d.Num}"));
        }
        foreach (var s in seeds) Add(s.X, s.Z, s.L, seed: true);
        while (queue.Count > 0)
        {
            var (x, z, l) = queue.Dequeue();
            foreach (var (dx, dz) in new[] { (Lattice, 0), (-Lattice, 0), (0, Lattice), (0, -Lattice) })
            {
                int nx = x + dx, nz = z + dz;
                if (nx < 0 || nz < 0 || nx >= 32768 || nz >= 32768) continue;
                int cx = x >> 9, cz = z >> 9, ncx = nx >> 9, ncz = nz >> 9;
                if (solid is null || (cx == ncx && cz == ncz)) { Add(nx, nz, l); continue; }
                // (as the findings' reach: a brick up with his head clear, level, or the first top under him going down)
                if (Stand(ncx, l + 1, ncz) && !solid(cx, l + 1 + clear, cz)) Add(nx, nz, l + 1);
                if (Stand(ncx, l, ncz)) Add(nx, nz, l);
                else if (!Enumerable.Range(l + 1, clear).Any(k => k < 25 && solid(ncx, k, ncz)))
                    for (var down = l - 1; down >= 0; down--)
                        if (solid(ncx, down, ncz)) { if (Stand(ncx, down, ncz)) Add(nx, nz, down); break; }
            }
        }
        o.AppendLine($"   seeds: {string.Join("; ", seeds.Select(s => $"{s.What} ({s.X},{FloorY(s.L)},{s.Z})"))}");
        o.AppendLine($"   places he stands: {reached.Count}");
        for (var i = 0; i < doors.Count; i++)
        {
            var d = doors[i];
            // (not stepped in -- a stairway down's gap has no floor to stand on in the zone: he drops into it -- how near he stands to it)
            var near = doorReached[i] ? 0 : reached.Count == 0 ? double.MaxValue : reached.Min(p =>
                Math.Max(Math.Max(d.X0 - p.X, p.X - d.X1), Math.Max(Math.Max(d.Z0 - p.Z, p.Z - d.Z1), 0)) + Math.Max(Math.Max(d.Y0 - p.Y, p.Y - d.Y1), 0));
            o.AppendLine($"door {i} to scene {d.Num} (x {d.X0}..{d.X1} y {d.Y0}..{d.Y1} z {d.Z0}..{d.Z1}): {(doorReached[i] ? "reached" : $"not stepped in, nearest {near:0}")}");
        }
        // (each actor: the nearest place he stands, flat distance to its origin, and that place's floor)
        foreach (var r in rows)
        {
            var a = r.Actor;
            var best = double.MaxValue;
            var at = (X: 0, Y: 0, Z: 0);
            foreach (var p in reached)
            {
                double dx = p.X - a.X, dz = p.Z - a.Z;
                var d = dx * dx + dz * dz;
                if (d < best) { best = d; at = p; }
            }
            var kind = r.Prop ? "prop" : r.WalkThrough ? "person" : "character";
            o.AppendLine(best == double.MaxValue ? $"actor {r.Index} ({kind}): no place" :
                $"actor {r.Index} ({kind}): nearest {Math.Sqrt(best):0} from ({at.X},{at.Y},{at.Z})");
        }
        // the draw order of each two near drawn actors
        var drawn = rows.Where(r => r.HasBox && (r.Actor.Flags & Invisible) == 0).ToList();
        var pairs = 0;
        for (var i = 0; i < drawn.Count; i++)
            for (var j = i + 1; j < drawn.Count; j++)
            {
                var (p, q) = (drawn[i].Box, drawn[j].Box);
                var gap = Math.Max(Math.Max(p.X0 - q.X1, q.X0 - p.X1), Math.Max(p.Z0 - q.Z1, q.Z0 - p.Z1));
                if (gap > 2000) continue;
                // (q inserted after p: dxa = q.min - p.max, dxb = p.min - q.max)
                int dxa = q.X0 - p.X1, dya = q.Y0 - p.Y1, dza = q.Z0 - p.Z1;
                int dxb = p.X0 - q.X1, dyb = p.Y0 - q.Y1, dzb = p.Z0 - q.Z1;
                var vb = Math.Max(dxb, Math.Max(dyb, dzb)) - Math.Max(dxa, Math.Max(dya, dza));
                o.AppendLine($"sort {drawn[i].Index} {drawn[j].Index} {(vb > 0 ? "+" : vb < 0 ? "-" : "0")}");
                pairs++;
            }
        o.AppendLine($"   {pairs} pairs of near drawn actors");
        // (a backdrop -- OBJ_BACKGROUND, baked into the background on a full redraw -- drawn after Twinsen takes the part of him it covers
        // into the background with it: the places he stands within 2,500 of its box where its box puts it after him; Twinsen actor 0,
        // inserted first: vb < 0 -- the backdrop after him)
        foreach (var r in rows.Where(r => r.HasBox && (r.Actor.Flags & ObjBackgroundFlag) != 0 && (r.Actor.Flags & Invisible) == 0))
        {
            var q = r.Box;
            var after = 0;
            var near = 0;
            foreach (var (x, y, z) in reached)
            {
                int p0x = x + hx0, p1x = x + hx1, p0y = y + hy0, p1y = y + hy1, p0z = z + hz0, p1z = z + hz1;
                var gap = Math.Max(Math.Max(q.X0 - p1x, p0x - q.X1), Math.Max(q.Z0 - p1z, p0z - q.Z1));
                if (gap > 2500) continue;
                near++;
                int dxa = q.X0 - p1x, dya = q.Y0 - p1y, dza = q.Z0 - p1z;
                int dxb = p0x - q.X1, dyb = p0y - q.Y1, dzb = p0z - q.Z1;
                if (Math.Max(dxb, Math.Max(dyb, dzb)) - Math.Max(dxa, Math.Max(dya, dza)) < 0) after++;
            }
            o.AppendLine($"backdrop {r.Index}: after him from {after} of the {near} places he stands near it");
        }
        DrawOrder(ctx, rows, reached, o);
        // (the places themselves, every 256: where a test in the engine stands him)
        o.AppendLine("== places, every 256: " + string.Join(" ", reached.Where(p => p.X % 256 == 0 && p.Z % 256 == 0).Select(p => $"{p.X},{p.Y},{p.Z}")));
    }
}

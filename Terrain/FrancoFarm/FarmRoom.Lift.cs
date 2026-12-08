using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift (the user, 2026-12-09: "an elevator perhaps similar to the one in the wannies mines (122: Wannies Island, the mine, 1st
// room (room #72)) that carries the manure from the animals back up to the top room where it's used to help fertilise the hydroponics"):
// a paternoster up through all three floors in their north-west corner (LiftArea, the same cells on each), its bodies FarmProps.Lift.
//   - the ant floor: its foot -- the boot, where the muck is loaded;
//   - the owl floor: its shaft passing through;
//   - the grow floor: its head, where the buckets tip into the fertiliser plant's hopper.
// Each floor shows a part of the one chain: its buckets are actors going round that floor's part of the round (FarmProps.LiftPlan.Round),
// put back at its start where they go out of sight into the floor above or below, so they come on steadily, evenly spaced, for ever.
internal static partial class FarmRoom
{
    // Where the lift hands over (agreed with the floors -- the lift's bodies reach these, the floors' meet them, at LiftArea's east edge):
    //   - the grow floor: the head's discharge chute's mouth, out over the floor east of the lift's corner (x, its height over the floor
    //     y, z), where the fertiliser plant's receiving hopper stands under it;
    //   - the ant floor: the boot's loading hopper's lip, at the lift's corner's east edge (x, z: its middle, a cell and a half wide along
    //     z), where the muck is tipped in (the mucker by it, the floor's muck brought to it).
    public static readonly (int X, int Y, int Z) LiftDischarge = (7300, 1500, 6900);
    public static readonly (int X, int Z) LiftLoading = (7200, 7200);

    // the lift's cells' ground on each floor (null: the floor's own): the plinth the lift stands on (a layer up, cells z 10-12), east of
    // it the pier (three layers: nobody climbs it, so nobody comes in beside the buckets -- no higher: the engine draws its bricks again
    // over the lift's front, which they stand behind, and a fourth layer would cover the grow floor's discharge on the screen), before
    // them washed concrete to the guard rail (the ant floor's under the loading hopper muck), the row outside the rail the floor's own
    private static Cell? LiftGround(Level level, int x, int z)
    {
        if (!LiftArea.Has(x, z)) return null;
        if (z <= 12) return x == LiftArea.X1 ? new Cell(Ground.Concrete, 3) : new Cell(Ground.Concrete, 1);
        if (z <= 14) return level == Level.Ants && x == LiftArea.X1 ? new Cell(Ground.Dung) : new Cell(Ground.Concrete);
        return null;
    }
    // its lamp's pool of light on the floor before it (the bulkhead lamp on the east leg; the ant floor's on its post by the hopper)
    private static IEnumerable<Glow> LiftGlows(Level level) => level == Level.Ants
        ? new[] { new Glow(6700, 7400, 1500, 2f) }
        : new[] { new Glow(6700, 7500, 1500, 2f) };

    private static IEnumerable<Placement> LiftPlacements(Context c)
    {
        var level = c.Level;
        // the bodies: behind the buckets (drawn into the background), in front of them, and the ant floor's feeder before its boot
        yield return new Placement(Kind.Backdrop, FarmProps.LiftBackOf(level), (int)P.BackAt.X, (int)P.BackAt.Y, (int)P.BackAt.Z);
        yield return new Placement(Kind.Prop, FarmProps.LiftFrontOf(level), (int)P.FrontAt.X, (int)P.FrontAt.Y, (int)P.FrontAt.Z);
        if (level == Level.Ants)
            yield return new Placement(Kind.Prop, FarmProps.LiftFeeder, (int)P.FeederAt.X, (int)P.FeederAt.Y, (int)P.FeederAt.Z);

        // ---- the buckets: the floor's round, its stops made track points; each bucket starts its own way along it, then goes round
        var stops = P.Round(level);
        var points = stops.Select(s => c.Point(s.X, s.Y, P.Zc)).ToArray();
        // how far along the round each stop is (a jump is no way at all)
        var at = new double[stops.Length + 1];
        for (var i = 1; i <= stops.Length; i++)
        {
            var s = stops[i % stops.Length];
            var p = stops[i - 1];
            at[i] = at[i - 1] + (s.Jump ? 0 : Math.Sqrt((double)(s.X - p.X) * (s.X - p.X) + (double)(s.Y - p.Y) * (s.Y - p.Y)));
        }
        var length = at[stops.Length];
        // going on from stop `from` to the round's end: each stop reached (by going or by jumping), its body taken on arriving
        string OnFrom(int from)
        {
            var text = new System.Text.StringBuilder();
            for (var j = from; j < stops.Length; j++)
            {
                if (stops[j].Jump) text.Append($"pos_point({points[j]});\nspeed({P.Speed});\n");
                else text.Append($"goto_point_3d({points[j]});\n");
                if (stops[j].Body is { } b) text.Append($"body({b});\n");
            }
            return text.ToString();
        }
        var round = $"label(1);\n{OnFrom(0)}goto(label_1);\n";
        var n = P.Buckets(level);
        for (var k = 0; k < n; k++)
        {
            var s = length * k / n;
            // the leg of the round it starts on (one with some way to it), where along it, the body it has there
            var i = 0;
            while (!(at[i] <= s && s < at[i + 1] && at[i + 1] > at[i])) i++;
            var a = stops[i];
            var b = stops[(i + 1) % stops.Length];
            var f = (s - at[i]) / (at[i + 1] - at[i]);
            int x = (int)Math.Round(a.X + (b.X - a.X) * f), y = (int)Math.Round(a.Y + (b.Y - a.Y) * f);
            var body = Enumerable.Range(0, i + 1).Select(j => stops[i - j].Body).First(v => v is not null)!.Value;
            var track = $"label(0);\nspeed({P.Speed});\n{OnFrom(i + 1)}{round}";
            yield return new Placement(Kind.Prop, body, x, y, P.Zc, Carrier: true, Track: track);
        }
    }
}

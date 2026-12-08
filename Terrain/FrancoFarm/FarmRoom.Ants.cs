namespace LBAAssembler.Terrain.FrancoFarm;

// The milking parlour's things (Parlour: cells x 27-40, z 10-39 -- the farm's middle, east of the aisle): its props (FarmProps.Parlour's
// ParlourModels, which has the plan) and its dairy ants (FarmAnimals.Ant), placed.
//   - the stalls: four ants a row on the platforms, each with her bell (Action near one rings it: she turns her head, her antennae
//     twitch); most are being milked (the milked body, the cluster on), the one whose cluster is parked is eating;
//   - the holding pen: two ants queueing at the ramps' gates, one drinking at the trough, one at the sugar lick, one walking round.
// 16 props and 13 ants: 29 actors.
internal static partial class FarmRoom
{
    // how near Twinsen is for Action to ring an ant's bell
    private const int BellReach = 1300;

    // Where the milker stands: in the pit at the west row's second stall, facing west to its ant's cluster under her gaster (the pit's
    // west half: the east row's milk line, jars and rails hang over its east half from the camera's side, and hide whoever stands there).
    // From the pit's middle Twinsen talks to him out of the ants' reach; nearer the stall her bell rings too
    public static readonly (int X, int Z, int Beta) MilkerSpot = (16900, 11600, 3072);

    // ---- the ant floor's ground (null: washed concrete at the main level) and its lamps' pools of light (FarmRoom.Floors.cs)
    private static Cell? AntGround(int x, int z) => null;
    private static IEnumerable<Glow> AntGlows => Array.Empty<Glow>();
    // where the mucker stands (at the lift's foot), facing (FarmRoom.People places him)
    public static readonly (int X, int Z, int Beta) MuckerSpot = (8200, 9000, 3072);

    private static IEnumerable<Placement> AntPlacements(Context c)
    {
        var floor = c.Floor;
        // ---- the props
        foreach (var g in new[] { ParlourModels.PlatformWest, ParlourModels.PlatformEast, ParlourModels.HeadsWest, ParlourModels.HeadsEast, ParlourModels.LineWest, ParlourModels.LineEast })
            yield return new Placement(Kind.Prop, g, ParlourModels.PitMid, floor, ParlourModels.RowMid);
        yield return new Placement(Kind.Backdrop, ParlourModels.PitFloor, ParlourModels.PitMid, floor, ParlourModels.RowMid);
        var (wx, wz) = ParlourModels.DairyWallAt;
        yield return new Placement(Kind.Backdrop, ParlourModels.DairyWall, wx, floor, wz);
        yield return new Placement(Kind.Backdrop, ParlourModels.DairyWallEast, wx, floor, wz);
        var (tx, tz) = ParlourModels.TankAt;
        yield return new Placement(Kind.Prop, ParlourModels.BulkTank, tx, floor, tz);
        var (bx, bz) = ParlourModels.BenchAt;
        yield return new Placement(Kind.Prop, ParlourModels.DairyBench, bx, floor, bz);
        var (yx, yz) = ParlourModels.BoardAt;
        yield return new Placement(Kind.Prop, ParlourModels.YieldBoard, yx, floor, yz, ParlourModels.BoardBeta);
        yield return new Placement(Kind.Backdrop, ParlourModels.PenNorth, ParlourModels.PenMidX, floor, ParlourModels.PenZ0);
        yield return new Placement(Kind.Prop, ParlourModels.PenWest, ParlourModels.PenX0, floor, ParlourModels.PenMidZ);
        yield return new Placement(Kind.Prop, ParlourModels.PenSouth, ParlourModels.PenMidX, floor, ParlourModels.PenZ1);
        yield return new Placement(Kind.Prop, ParlourModels.PenEast, ParlourModels.PenX1, floor, ParlourModels.PenMidZ);

        // ---- the ants in the stalls (on the platforms' deck)
        foreach (var east in new[] { false, true })
            for (var stall = 0; stall < ParlourModels.StallV.Length; stall++)
            {
                var (x, z, beta) = ParlourModels.AntAt(east, stall);
                var parked = ParlourModels.Parked(east, stall);
                // (every other milked ant chews as she is milked, the rest stand; the one whose cluster is parked eats)
                var anim = parked || (stall + (east ? 1 : 0)) % 2 == 0 ? DairyAnt.AntChew : DairyAnt.AntStand;
                yield return new Placement(Kind.Ant, parked ? DairyAnt.AntPlain : DairyAnt.AntMilked, x, floor + ParlourModels.Deck, z, beta, anim,
                    BellLife(), StandTrack(anim));
            }

        // ---- the ants in the holding pen: queueing at the ramps' gates, drinking at the trough, at the sugar lick; one walking round
        // (each standing one's box apart from the others' and from the walker's whole round: the engine sorts actors by their boxes; each
        // standing at a slant, her face to the camera's side -- her box is square, and a slanted ant's head and gaster stay nearer inside
        // it: Twinsen can't walk into them)
        var gate = ParlourModels.PenZ0 + 700;
        foreach (var (x, z, beta, anim) in new[] { (15300, gate, 1536, DairyAnt.AntStand), (19200, gate, 1536, DairyAnt.AntChew),
                                                   (14990, ParlourModels.PenMidZ - 48, 3584, DairyAnt.AntChew), (19950, ParlourModels.LickZ + 550, 1536, DairyAnt.AntChew) })
            yield return new Placement(Kind.Ant, DairyAnt.AntPlain, x, floor, z, beta, anim, BellLife(), StandTrack(anim));
        var round = new[] { (18500, 17700), (18500, 19500), (16600, 19500), (16600, 17700) }.Select(p => c.Point(p.Item1, floor, p.Item2)).ToArray();
        yield return new Placement(Kind.Ant, DairyAnt.AntPlain, 16600, floor, 17700, 1024, DairyAnt.AntWalk, BellLife(),
            "label(0);\n" + $"anim({DairyAnt.AntWalk});\n" + string.Concat(round.Select(p => $"goto_point({p});\n")) + "goto(label_0);\n\n" +
            $"label(1);\nanim({DairyAnt.AntRing});\nwait_anim();\ngoto(label_0);\n");
    }

    // An ant's life: Action near her rings her bell (its clank, and her track's ring: the head turned, the antennae twitching)
    private static string BellLife()
    {
        var sample = DairyAnt.AntBellSample >= 0 ? $"            sample({DairyAnt.AntBellSample});\n" : "";
        return $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({BellReach} > distance(0))
        {{
{sample}            set_track(label_1);
        }}
    }}
}}
";
    }

    // A standing ant's track: still in her own animation; rung, the bell's animation once, then back to her own
    private static string StandTrack(int anim) => $"label(0);\nstop();\n\nlabel(1);\nanim({DairyAnt.AntRing});\nwait_anim();\nanim({anim});\nstop();\n";
}

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor (Level.Ants, scene AntScene, the bottom): the Francos' dairy-ant byre, the whole room -- after a modern dairy farm (a
// freestall barn, a herringbone parlour, a scraped-alley manure system), its cows the dairy ants (FarmAnimals.Ant). The camera looks in from
// the south-east, so the tall things stand along the north and west rock, the low ones out towards the rims. The plan, in cells (x across
// 6-53, z down 10-45):
//   - the manure lift's boot in the north-west corner (LiftArea x 6-13, z 10-15: FarmRoom.Lift.cs); the muck brought to its loading
//     hopper (LiftLoading, its lip at the corner's east edge): the scraped alleys' cross channel (Channel, sunk a layer, z 16-17) runs west
//     along the lift's south side and into the reception pit (sunk two, x 14-15, z 12-15) against the hopper; the muck yard north-east of
//     it along the wall -- the heap (a raised bed of muck), barrows, forks, the scrapers' drive, the hose reel; the mucker at the pit's rail;
//   - the freestall barn, the west: the feed table along the west rock (raised a layer), the feed fence and its headlocks, the feed alley
//     (rubber matting, scraped north into the channel); the cubicles, two rows head to head on a raised straw bed (its brick kerb), the ants
//     resting in them; the back alley (scraped); the straw yard east of it, where the ants loaf, the brush and the trough at its crossover;
//   - the return lane from the parlour to the barn (rubber), through the footbath;
//   - the parlour, the middle: a herringbone, its milking pit sunk two layers between the two rows of stalls (the milker in it), the rows'
//     feeders out past the ants' heads, the milk lines and recorder jars over the pit's edges, lamps over it; its front gates across the
//     north end over the pit's steps; the holding pen south of it, the ants waiting, its crowd gate;
//   - the dairy along the north wall (white tiles): the wash troughs, the vacuum pump, the receiving jar, the plate cooler, the bulk tank
//     on its tiled plinth, the wash unit, the bench and churns; its floor drain;
//   - the walk from the stairs up to the owls' floor (x 48-49 in the north wall), down the east of the parlour (rubber), the cross walk along
//     the parlour's front;
//   - the nursery, the east: the larvae's cribs under heat lamps on a board floor, the egg incubator; the calving pens south of it on straw.
internal static partial class FarmRoom
{
    // how near Twinsen is for Action to ring an ant's bell (from beside her box, whichever way she faces, and over the pens' rails)
    private const int BellReach = 1500;

    // ---- the plan (cells)
    private static readonly Area Dairy = new(26, 43, 10, 15), TankPlinth = new(38, 42, 11, 13), DairyDrain = new(27, 36, 15, 15),
        MuckYard = new(14, 25, 10, 15), ReceptionPit = new(14, 15, 12, 15), MuckHeap = new(18, 20, 10, 11), Channel = new(7, 24, 16, 17),
        FeedTable = new(6, 7, 19, 43), FeedAlley = new(8, 10, 18, 44), Cubicles = new(11, 16, 19, 36), Crossover = new(11, 16, 37, 44),
        TroughBed = new(12, 15, 41, 41), BackAlley = new(17, 19, 18, 44), StrawYard = new(20, 24, 18, 44), ReturnLane = new(25, 27, 16, 44),
        Footbath = new(25, 27, 21, 22), StallsWest = new(28, 31, 18, 31), Pit = new(32, 34, 18, 31), StallsEast = new(35, 38, 18, 31),
        HoldingPen = new(28, 38, 32, 41), EastWalk = new(39, 41, 16, 44), CrossWalk = new(25, 53, 16, 17), Landing = new(46, 51, 10, 15),
        Nursery = new(42, 53, 18, 30), CalvingPens = new(42, 53, 32, 44);

    // Where the milker stands: in the pit (its floor two layers under the main level: MilkerY), its west half by its north end, facing
    // south-west to the first west stall's ant's udder over the pit's edge -- from the parlour's front gate Twinsen has a word with him
    public static readonly (int X, int Z, int Beta) MilkerSpot = (16700, 10150, 3584);
    public const int MilkerY = FloorY - 512;
    // where the mucker stands: at the reception pit's east rail, facing west across it to the lift's loading hopper
    public static readonly (int X, int Z, int Beta) MuckerSpot = (8560, 7000, 3072);

    // ---- the ant floor's ground (null: washed concrete at the main level)
    private static Cell? AntGround(int x, int z)
    {
        // the muck: the reception pit, the cross channel, the heap
        if (ReceptionPit.Has(x, z)) return new Cell(Ground.Dung, -2);
        if (Channel.Has(x, z)) return new Cell(Ground.Dung, -1);
        if (MuckHeap.Has(x, z)) return new Cell(Ground.Dung, 1);
        if (MuckYard.Has(x, z)) return new Cell(Ground.Concrete);
        // the dairy
        if (TankPlinth.Has(x, z)) return new Cell(Ground.Tiles, 1);
        if (DairyDrain.Has(x, z)) return new Cell(Ground.Grating);
        if (Dairy.Has(x, z)) return new Cell(Ground.Tiles);
        // the barn
        if (FeedTable.Has(x, z)) return new Cell(Ground.Tiles, 1);
        if (FeedAlley.Has(x, z)) return new Cell(Ground.Rubber);
        if (Cubicles.Has(x, z)) return new Cell(Ground.Straw, 1, Ground.Brick);
        if (TroughBed.Has(x, z)) return new Cell(Ground.Water, 1, Ground.Concrete);
        if (Crossover.Has(x, z) || BackAlley.Has(x, z)) return new Cell(Ground.Concrete);
        if (StrawYard.Has(x, z)) return new Cell(Ground.Straw);
        if (Footbath.Has(x, z)) return new Cell(Ground.Water);
        if (ReturnLane.Has(x, z)) return new Cell(Ground.Rubber);
        // the parlour: the pit (its drain down its middle), the stalls either side (their sides the pit's tiled walls), the pit's ends tiled
        if (Pit.Has(x, z)) return new Cell(x == 33 ? Ground.Grating : Ground.Concrete, -2);
        if (StallsWest.Has(x, z) || StallsEast.Has(x, z)) return new Cell(Ground.Rubber, 0, x == 31 || x == 35 ? Ground.Tiles : null);
        if (x >= 32 && x <= 34 && z == Pit.Z0 - 1) return new Cell(Ground.Rubber, 0, Ground.Tiles);
        if (x >= 32 && x <= 34 && z == Pit.Z1 + 1) return new Cell(Ground.Concrete, 0, Ground.Tiles);
        if (HoldingPen.Has(x, z)) return null;
        // the walks
        if (CrossWalk.Has(x, z) || EastWalk.Has(x, z)) return new Cell(Ground.Rubber);
        if (Landing.Has(x, z)) return new Cell(Ground.Checker);
        // the nursery and the calving pens
        if (Nursery.Has(x, z)) return new Cell(Ground.Planks);
        if (CalvingPens.Has(x, z)) return new Cell(Ground.Straw);
        return null;
    }

    // ---- its lamps' pools of light: one under each lamp the floor hangs (the parlour's over the pit; the barn's on the feed fence, the
    // cubicles' lamp posts and the barn's fence; the pit's, the heap's, the notice board's), a small warm one under each heat lamp
    private static IEnumerable<Glow> AntGlows => ParlourModels.Glows
        .Concat(AntBarn.Lamps.Concat(AntMuck.Lamps).Select(l => new Glow(l.X, l.Z, 2000, 1.5f)))
        .Concat(AntNursery.HeatLamps.Select(l => new Glow(l.X, l.Z, 1000, 1f)));

    private static IEnumerable<Placement> AntPlacements(Context c)
    {
        var floor = c.Floor;
        // ---- the parlour: its rows, their feeders, their milk lines; the pit's floor and its front gates; the holding pen
        foreach (var g in new[] { ParlourModels.PlatformWest, ParlourModels.PlatformEast, ParlourModels.HeadsWest, ParlourModels.HeadsEast, ParlourModels.LineWest, ParlourModels.LineEast })
            yield return new Placement(Kind.Prop, g, ParlourModels.PitMid, floor, ParlourModels.RowMid);
        yield return new Placement(Kind.Backdrop, ParlourModels.PitFloor, ParlourModels.PitMid, floor - ParlourModels.PitDepth, ParlourModels.RowMid);
        yield return new Placement(Kind.Prop, ParlourModels.PitRail, ParlourModels.PitRailAt.X, floor - ParlourModels.PitDepth, ParlourModels.PitRailAt.Z);
        // (a stop: the west milk line's north end over the steps)
        yield return new Placement(Kind.Stop, FarmProps.StopLineNorth, ParlourModels.PitMid, floor, ParlourModels.RowMid);
        yield return new Placement(Kind.Prop, ParlourModels.Front, ParlourModels.PitMid, floor, ParlourModels.FrontZ);
        // ---- the dairy
        var (wx, wz) = ParlourModels.DairyWallAt;
        yield return new Placement(Kind.Backdrop, ParlourModels.DairyWall, wx, floor, wz);
        yield return new Placement(Kind.Backdrop, ParlourModels.DairyWallEast, wx, floor, wz);
        yield return new Placement(Kind.Prop, ParlourModels.DairyEnd, ParlourModels.DairyEndAt.X, floor, ParlourModels.DairyEndAt.Z);
        var (tx, tz) = ParlourModels.TankAt;
        yield return new Placement(Kind.Prop, ParlourModels.BulkTank, tx, c.TopAt(tx / 512, tz / 512), tz);
        var (bx, bz) = ParlourModels.BenchAt;
        yield return new Placement(Kind.Prop, ParlourModels.DairyBench, bx, floor, bz);
        var (yx, yz) = ParlourModels.BoardAt;
        yield return new Placement(Kind.Prop, ParlourModels.YieldBoard, yx, floor, yz, ParlourModels.BoardBeta);
        // ---- the holding pen
        yield return new Placement(Kind.Prop, ParlourModels.PenNorth, ParlourModels.PenMidX, floor, ParlourModels.PenZ0);
        yield return new Placement(Kind.Prop, ParlourModels.PenWest, ParlourModels.PenX0, floor, ParlourModels.PenMidZ);
        yield return new Placement(Kind.Prop, ParlourModels.PenSouth, ParlourModels.PenMidX, floor, ParlourModels.PenZ1);
        yield return new Placement(Kind.Prop, ParlourModels.PenEast, ParlourModels.PenX1, floor, ParlourModels.PenMidZ);

        // ---- the barn: the feed fence (the ants eat in front of it; he can get onto the table behind it), the cubicles' dividers on their
        // bed, the alleys' scrapers (their chains painted on the floor, the background), the barn's fence, the brush, the trough; the lead's
        // straw bales and feed sacks
        foreach (var (g, z) in new[] { (AntBarn.FeedFenceNorth, AntBarn.FenceZ[0]), (AntBarn.FeedFenceMiddle, AntBarn.FenceZ[1]), (AntBarn.FeedFenceSouth, AntBarn.FenceZ[2]) })
            yield return new Placement(Kind.Prop, g, AntBarn.FenceX, floor, z);
        var bed = c.TopAt(AntBarn.CubicleX / 512, AntBarn.CubicleZ0 / 512 + 1);
        for (var k = 0; k <= AntBarn.Cubicles; k++)
            yield return new Placement(Kind.Prop, AntBarn.DividerFirst + k, AntBarn.CubicleX, bed, AntBarn.DividerZ(k));
        foreach (var x in new[] { AntBarn.FeedAlleyX, AntBarn.BackAlleyX })
        {
            yield return new Placement(Kind.Backdrop, AntBarn.ScraperChain, x, floor, AntBarn.ScraperZ, WalkOver: true);
            yield return new Placement(Kind.Prop, AntBarn.Scraper, x, floor, AntBarn.ScraperZ);
        }
        yield return new Placement(Kind.Prop, AntBarn.BarnFenceNorth, AntBarn.BarnFenceX, floor, AntBarn.BarnNorthZ);
        yield return new Placement(Kind.Prop, AntBarn.BarnFenceSouth, AntBarn.BarnFenceX, floor, AntBarn.BarnSouthZ);
        yield return new Placement(Kind.Prop, AntBarn.Brush, AntBarn.BrushAt.X, floor, AntBarn.BrushAt.Z);
        yield return new Placement(Kind.Prop, AntBarn.CrossTrough, AntBarn.TroughAt.X, floor, AntBarn.TroughAt.Z);
        yield return new Placement(Kind.Prop, FarmProps.HayBales, 11500, floor, 22500);
        yield return new Placement(Kind.Prop, FarmProps.FeedSacks, AntBarn.FeedAlleyX, floor, 22400);

        // ---- the muck: the reception pit (its body from the pit's floor), the muck yard's heap (on its bed); the notice board at the landing
        yield return new Placement(Kind.Prop, AntMuck.MuckPit, AntMuck.PitAt.X, c.TopAt(AntMuck.PitAt.X / 512, AntMuck.PitAt.Z / 512), AntMuck.PitAt.Z);
        yield return new Placement(Kind.Prop, AntMuck.MuckHeap, AntMuck.HeapAt.X, c.TopAt(AntMuck.HeapAt.X / 512, AntMuck.HeapAt.Z / 512), AntMuck.HeapAt.Z);
        yield return new Placement(Kind.Prop, AntMuck.MuckReel, AntMuck.HeapAt.X, c.TopAt(AntMuck.HeapAt.X / 512, AntMuck.HeapAt.Z / 512), AntMuck.HeapAt.Z);
        yield return new Placement(Kind.Prop, AntMuck.MuckHose, AntMuck.HeapAt.X, c.TopAt(AntMuck.HeapAt.X / 512, AntMuck.HeapAt.Z / 512), AntMuck.HeapAt.Z, WalkOver: true);
        yield return new Placement(Kind.Prop, AntMuck.LandingBoard, AntMuck.BoardAt.X, floor, AntMuck.BoardAt.Z);
        // (the channel's rails, from its floor)
        yield return new Placement(Kind.Prop, AntMuck.ChannelRails, AntMuck.ChannelAt.X, c.TopAt(AntMuck.ChannelAt.X / 512, AntMuck.ChannelAt.Z / 512), AntMuck.ChannelAt.Z);

        // ---- the nursery: the cribs, the incubator; the hatchling pens' rails, north and west, and their divider
        foreach (var (x, z) in AntNursery.CribsAt) yield return new Placement(Kind.Prop, AntNursery.Crib, x, floor, z);
        yield return new Placement(Kind.Prop, AntNursery.Incubator, AntNursery.IncubatorAt.X, floor, AntNursery.IncubatorAt.Z);
        foreach (var g in new[] { AntNursery.HatchFence, AntNursery.HatchFenceWest }) yield return new Placement(Kind.Prop, g, AntNursery.PensCorner.X, floor, AntNursery.PensCorner.Z);
        yield return new Placement(Kind.Prop, AntNursery.HatchDivider, AntNursery.DividerAt.X, floor, AntNursery.DividerAt.Z);

        // ---- the ants in the stalls (on the main level, their honeypots over the pit's edges)
        foreach (var east in new[] { false, true })
            for (var stall = 0; stall < ParlourModels.StallV.Length; stall++)
            {
                var (x, z, beta) = ParlourModels.AntAt(east, stall);
                var parked = ParlourModels.Parked(east, stall);
                // (every other milked ant chews as she is milked, the rest stand; the one whose cluster is parked eats)
                var anim = parked || (stall + (east ? 1 : 0)) % 2 == 0 ? DairyAnt.AntChew : DairyAnt.AntStand;
                yield return new Placement(Kind.Ant, parked ? DairyAnt.AntPlain : DairyAnt.AntMilked, x, floor, z, beta, anim, BellLife(), StandTrack(anim));
            }

        // ---- the ants in the holding pen: queueing at the rows' gates, drinking at the trough, at the sugar lick; one walking round
        // (each standing one's box apart from the others' and from the walker's whole round: the engine sorts actors by their boxes; each
        // standing at a slant, her face to the camera's side)
        var gate = ParlourModels.PenZ0 + 700;
        foreach (var (x, z, beta, anim) in new[] { (15300, gate, 1536, DairyAnt.AntStand), (19000, gate, 1536, DairyAnt.AntChew),
                                                   (14990, ParlourModels.PenMidZ - 48, 3584, DairyAnt.AntChew), (19300, ParlourModels.LickZ + 550, 1536, DairyAnt.AntChew) })
            yield return new Placement(Kind.Ant, DairyAnt.AntPlain, x, floor, z, beta, anim, BellLife(), StandTrack(anim));
        var round = new[] { (17900, 18450), (17900, 19950), (16550, 19950), (16550, 18450) }.Select(p => c.Point(p.Item1, floor, p.Item2)).ToArray();
        yield return new Placement(Kind.Ant, DairyAnt.AntWalker, 16550, floor, 18450, 1024, DairyAnt.AntWalk, BellLife(),
            "label(0);\n" + $"anim({DairyAnt.AntWalk});\n" + string.Concat(round.Select(p => $"goto_point({p});\n")) + "goto(label_0);\n\n" +
            $"label(1);\nanim({DairyAnt.AntRing});\nwait_anim();\ngoto(label_0);\n");

        // ---- the barn's ants: lying in four of the cubicles (on the bed; the third and the fifth left empty, the ways across it to the feed
        // alley between the ants eating there), eating at the feed fence (their heads through the headlocks), one at the brush, three
        // lying in the straw yard
        foreach (var (east, k) in new[] { (false, 0), (true, 1), (false, 3), (true, 5) })
        {
            var (x, z, beta) = AntBarn.LyingAt(east, k);
            yield return new Placement(Kind.Ant, DairyAnt.AntResting, x, bed, z, beta, DairyAnt.AntStand, BellLife(), StandTrack(DairyAnt.AntStand));
        }
        foreach (var z in new[] { 11300, 15500, 19700 })
            yield return new Placement(Kind.Ant, DairyAnt.AntPlain, AntBarn.FenceX + 680, floor, z, 3072, DairyAnt.AntChew, BellLife(), StandTrack(DairyAnt.AntChew));
        yield return new Placement(Kind.Ant, DairyAnt.AntPlain, AntBarn.BrushAt.X - 1400, floor, AntBarn.BrushAt.Z + 100, 1024, DairyAnt.AntStand, BellLife(), StandTrack(DairyAnt.AntStand));
        foreach (var (x, z, beta) in new[] { (11300, 20200, 512), (11500, 11300, 1536), (11400, 13700, 512) })
            yield return new Placement(Kind.Ant, DairyAnt.AntResting, x, floor, z, beta, DairyAnt.AntStand, BellLife(), StandTrack(DairyAnt.AntStand));
        // ---- the nursery's: a nurse at the cribs; two hatchlings in their pens
        yield return new Placement(Kind.Ant, DairyAnt.AntPlain, 22000, floor, 11700, 1024, DairyAnt.AntStand, BellLife(), StandTrack(DairyAnt.AntStand));
        yield return new Placement(Kind.Ant, DairyAnt.AntResting, 23000, floor, 19500, 512, DairyAnt.AntStand, BellLife(), StandTrack(DairyAnt.AntStand));
        yield return new Placement(Kind.Ant, DairyAnt.AntPlain, 26200, floor, 20600, 512, DairyAnt.AntChew, BellLife(), StandTrack(DairyAnt.AntChew));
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

namespace LBAAssembler.Terrain.FrancoFarm;

// The egg-laying house's things (HenHouse: cells x 6-20, z 10-39 -- the west of the farm, x 3072-10751, z 5120-20479): its props
// (FarmProps.Eggs) and its clockwork hens (FarmAnimals.Hen), placed. The camera looks in from the south-east, so the tall things stand
// along the west rock and the north wall, the low ones out in the room:
//   - along the west rock, north to south: three banks of nest boxes, the egg belt along their foot running on past them (its run: the
//     belt's drive, its control cabinet, the candling hood) into the grader's candling booth; south of the grader the crates for the
//     refinery against the rock;
//   - the scratch pen, the north of the house: its fence along its east (x PenEast) and south (z PenSouth) sides, the south side open at
//     its west end for the walk along the nest boxes; in it the feed hopper of nuts and bolts on the north wall with its chain trough, the
//     oil-can drinker line across it, the A-frame perch and its dust bath;
//   - east of the pen, by the aisle, the repair bench on the north wall;
//   - south of the pen: the winding station in the open, the grader and the packing table in a row (the egg collector's place: north of
//     the table, facing south -- the farm's Franco "with the plates", FarmRoom.People); the brooder in the south-east; the scratch yard
//     between, where a hen walks.
// Seven hens: one at the trough, one at the drinker line, one on the perch, one on the winding station's turntable, one on the repair bench,
// two walking (round the pen, round the scratch yard). Two clusters of eggs ride the belt from the first nest bank into the grader. Every
// hen answers Action from close by: her clockwork whirrs and she clucks (FarmAnimals.HenSample) and gives a little hop.
internal static partial class FarmRoom
{
    // the pen's fence lines, the belt's line
    private const int PenEast = 9300, PenSouth = 12600, PenGateWest = 5900;
    private static int BeltX => HenHouse.Left + FarmProps.BeltMid;
    // where the egg collector stands (the lead's FarmRoom.People places him: north of the packing table, facing south over it)
    public static readonly (int X, int Z, int Beta) EggCollectorSpot = (7000, 15500, 0);

    // ---- the owl floor's ground (null: washed concrete at the main level) and its lamps' pools of light (FarmRoom.Floors.cs)
    private static Cell? OwlGround(int x, int z) => HenHouse.Has(x, z) ? new Cell(Ground.Straw) : null;
    private static IEnumerable<Glow> OwlGlows => Array.Empty<Glow>();
    // where the owl mechanic stands, facing (FarmRoom.People places him)
    public static readonly (int X, int Z, int Beta) MechanicSpot = (14000, 9000, 0);

    private static IEnumerable<Placement> OwlPlacements(Context c)
    {
        int west = HenHouse.Left, north = HenHouse.Back, floor = c.Floor;

        // ---- along the west rock: the nest banks, turned to face east (their +x north), the belt's run on from the last
        var bankZ = new[] { north + 200 + FarmProps.NestBankLength / 2, 0, 0 };
        for (var k = 1; k < 3; k++) bankZ[k] = bankZ[k - 1] + FarmProps.NestBankLength + 40;
        yield return new Placement(Kind.Backdrop, FarmProps.NestBank, west, floor, bankZ[0], Beta: 1024);
        yield return new Placement(Kind.Backdrop, FarmProps.NestBankB, west, floor, bankZ[1], Beta: 1024);
        yield return new Placement(Kind.Backdrop, FarmProps.NestBankC, west, floor, bankZ[2], Beta: 1024);
        var runZ = bankZ[2] + FarmProps.NestBankLength / 2 + FarmProps.BeltRunLength / 2;
        yield return new Placement(Kind.Backdrop, FarmProps.BeltRun, west, floor, runZ, Beta: 1024);
        // the grader: its booth over the belt's end, the packing table east of it
        var beltEnd = runZ + FarmProps.BeltRunLength / 2;
        int graderX = BeltX + FarmProps.GraderHalf - 210, graderZ = beltEnd + 50 + FarmProps.GraderDepth;
        yield return new Placement(Kind.Prop, FarmProps.Grader, graderX, floor, graderZ);
        yield return new Placement(Kind.Prop, FarmProps.PackingTable, graderX + FarmProps.GraderHalf + 150 + FarmProps.PackingHalf, floor, graderZ);
        // the crates against the rock south of the grader
        var cratesZ = graderZ + FarmProps.GraderDepth + 330 + FarmProps.CratesLength / 2;
        yield return new Placement(Kind.Backdrop, FarmProps.RefineryCrates, west, floor, cratesZ, Beta: 1024);

        // ---- the scratch pen: its fence, the hopper and trough on the north wall, the drinker line, the perch and dust bath
        yield return new Placement(Kind.Prop, FarmProps.PenFenceLong, PenEast, floor, (north + 40 + PenSouth) / 2, Beta: 1024);
        yield return new Placement(Kind.Prop, FarmProps.PenFenceShort, (PenGateWest + PenEast) / 2, floor, PenSouth);
        const int hopperX = 6000, drinkerX = 5700, drinkerZ = 8600, perchX = 7000, perchZ = 11000;
        yield return new Placement(Kind.Prop, FarmProps.FeedHopper, hopperX, floor, north);
        yield return new Placement(Kind.Prop, FarmProps.OilDrinker, drinkerX, floor, drinkerZ);
        yield return new Placement(Kind.Prop, FarmProps.PerchDustBath, perchX, floor, perchZ);
        // ---- the repair bench on the north wall east of the pen; the winding station; the brooder in the south-east
        const int benchX = 10000, windX = 7400, windZ = 14200, brooderX = 8800, brooderZ = 18600;
        yield return new Placement(Kind.Backdrop, FarmProps.RepairBench, benchX, floor, north);
        yield return new Placement(Kind.Prop, FarmProps.WindingStation, windX, floor, windZ);
        yield return new Placement(Kind.Prop, FarmProps.Brooder, brooderX, floor, brooderZ);

        // ---- the eggs riding the belt: two clusters half the belt apart, each from the first bank's north end into the grader's booth
        // (where the eggs go out of sight), then back to the start
        int y = floor + FarmProps.BeltTop, start = bankZ[0] - FarmProps.NestBankLength / 2 + 320, end = graderZ - 60;
        int pStart = c.Point(BeltX, y, start), pEnd = c.Point(BeltX, y, end);
        const int speed = 420;
        yield return new Placement(Kind.Prop, FarmProps.EggRun, BeltX, y, start,
            Carrier: true, Track: $"label(0);\npos_point({pStart});\nspeed({speed});\ngoto_point_3d({pEnd});\ngoto(label_0);\n");
        yield return new Placement(Kind.Prop, FarmProps.EggRun, BeltX, y, (start + end) / 2,
            Carrier: true, Track: $"label(0);\nspeed({speed});\ngoto_point_3d({pEnd});\n\nlabel(1);\npos_point({pStart});\nspeed({speed});\ngoto_point_3d({pEnd});\ngoto(label_1);\n");

        // ---- the hens: (look, where, facing, standing height over the floor)
        var still = new (int Look, int X, int Y, int Z, int Beta)[]
        {
            (0, 7300, 0, north + FarmProps.TroughZ + 350, 2048),                                    // pecking at the trough
            (2, drinkerX + 1700, 0, drinkerZ + 250, 2048),                                          // drinking at a nipple
            (1, perchX + FarmProps.PerchX - 130, FarmProps.PerchRungY + 300, perchZ, 0),             // on the perch's top rung
            (1, windX, FarmProps.WindingPlatformY, windZ, 0),                                       // being wound
            (2, benchX + 250, FarmProps.BenchTop, north + 330, 0),                                  // on the repair bench
        };
        foreach (var (look, x, dy, z, beta) in still)
            yield return new Placement(Kind.Hen, look, x, floor + dy, z, beta, FarmAnimals.HenStand, Life: HenLife, Track: HenStillTrack);
        // the walkers: round the pen, round the scratch yard, pausing to peck at a corner
        var walks = new (int Look, (int X, int Z)[] Loop)[]
        {
            (0, new[] { (5900, 9300), (8700, 9300), (8700, 10150), (5900, 10150) }),
            (2, new[] { (4900, 17500), (7600, 17500), (7600, 19700), (4900, 19700) }),
        };
        foreach (var (look, loop) in walks)
        {
            var points = loop.Select(p => c.Point(p.X, floor, p.Z)).ToArray();
            var go = string.Concat(points.Select((p, i) => $"goto_point({p});\n" + (i == 1 ? $"anim({FarmAnimals.HenStand});\nwait_nb_dizieme(25);\nanim({FarmAnimals.HenWalk});\n" : "")));
            yield return new Placement(Kind.Hen, look, loop[0].X, floor, loop[0].Z, 1024, FarmAnimals.HenWalk, Life: HenLife,
                Track: $"label(0);\nanim({FarmAnimals.HenWalk});\n{go}goto(label_0);\n\n" + HenHop + "goto(label_0);\n");
        }
    }

    // A hen's answer to Action from close by: her whirr and cluck, her hop (track label 50), then back to what she was doing
    private const int HenReach = 1300;
    private static string HenLife => FarmAnimals.HenSample < 0 ? Still : $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({HenReach} > distance(0))
        {{
            sample({FarmAnimals.HenSample});
            set_track(label_50);
        }}
    }}
}}
";
    private static string HenHop => $"label(50);\nanim({FarmAnimals.HenHop});\nwait_nb_dizieme(12);\n";
    private static string HenStillTrack => $"label(0);\nanim({FarmAnimals.HenStand});\nstop();\n\n" + HenHop + "goto(label_0);\n";
}

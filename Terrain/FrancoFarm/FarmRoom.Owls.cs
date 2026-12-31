namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor (scene OwlScene): the egg-laying house of the game's own mechanic owls (FarmAnimals.Owl's entity: the retail owl's body and
// animations and the farm's own), its bodies (FarmProps.Eggs, .OwlsEggRoom, .OwlsWork, .OwlsYard) placed. The camera looks in from the
// south-east, so the tall things stand along the north and west rock and the low ones out in the room. Cells (x, z):
//   - the nest plinth, x 14-40 z 10-12, a layer up (straw on brick): three banks of nest boxes, seven cubbies in each of two tiers, nine
//     owls sat in them (laying, dozing), the egg belt along their foot and its drive at the east end; the belt turns at the west end and
//     runs south down x 14 to the egg room, eggs riding it;
//   - the egg room, x 6-21 z 16-28 (white tiles): the candling booth over the belt's end, the grader east of it (its five lanes), the
//     packing table before the lanes (the egg collector between them, facing south over the table), the tray trolley, the cold store and
//     the laying board on the west rock, the loading dock (x 6-8 z 24-29, a layer up, boards) with the refinery's crates, the dispatch
//     pallets before it;
//   - the litter (straw), x 15-42 z 13-41: in front of the plinth the feed hopper and its pan line (owls pecking), then the oil tank and
//     its two drinker lines (owls sipping), the two A-frame perches (owls perched, one fluttering), the dust bath (x 27-31 z 31-34, a layer
//     down: gravel; two owls bathing), the brooder of owlets under its heat lamp in the south (a hen owl by it); three owls walking;
//   - the east, by the stairs (the way up's doorway, x 44-45, and the stairwell down to the ants, x 47-48 z 12-14, and the ways to them
//     kept clear: x 43-50 z 10-16; nothing tall south-east of the stairwell, between its steps and the camera): the repair bench
//     on the north rock under its tool board (x 51-53; the opened owl on it, the owl mechanic before it on the rubber mat), the parts
//     cabinet (x 41-42), the winding station on its dais (x 46-51 z 17-20, a layer up, checker plate; an owl being wound, two queueing),
//     its lectern on the floor north of the dais, the tiered perch, the oil drums.
// Every owl answers Action from close by: its works whirr and it hoots (FarmAnimals.OwlSample), and it flutters (or, in a nest, shudders).
internal static partial class FarmRoom
{
    // ---- where things stand (units)
    private const int OwlPlinthTop = FloorY + 256, BankZ = NorthFace + 8, RunX = 7424, BeltZ = BankZ + (FarmProps.PlinthBeltNear + FarmProps.PlinthBeltFar) / 2;
    private const int LineWest = RunX + FarmProps.BeltCornerR;
    private static int BankX(int k) => LineWest + FarmProps.NestBankLength / 2 + k * FarmProps.NestBankLength;
    private const int BoothZ = BeltZ + FarmProps.BeltRunLength + 10 + FarmProps.BoothD / 2, GraderX = RunX + FarmProps.BoothW / 2 + FarmProps.GraderLength / 2;
    private const int PackingX = 9300, PackingZ = 11650, TrolleyX = 7700, TrolleyZ = 11900;
    private const int CoolerZ = 9900, BoardZ = 11600, CratesZ = 13824, PalletX = 5300, PalletZ = 13800;
    private const int HopperX = 8300, FeedZ = 7500, TankX = 11700, DrinkZ = 9300, PerchZ = 13300, PerchAX = 14000, PerchBX = 19000, TiersX = 24800, TiersZ = 19300;
    private const int DustKitX = 15100, DustKitZ = 15500, BroodX = 20000, BroodZ = 20000;
    private const int StationX = 25000, StationZ = 10100, BenchX = 26880, CabinetX = 21504, DrumsX = 25200, DrumsZ = 14600, Pallet2X = 5300, Pallet2Z = 16400;
    // the winding station's lectern: on the floor north of the dais's east end, south of the mechanic (east of the stairwell's steps'
    // line to the camera)
    private const int ControlsX = 26500, ControlsZ = 8250;
    private static int FeedLineX(int k) => HopperX + FarmProps.FeedHopperReach + FarmProps.FeedLineLength / 2 + k * FarmProps.FeedLineLength;
    private static int DrinkLineX(int k) => TankX + 700 + FarmProps.DrinkerLength / 2 + k * (FarmProps.DrinkerLength + 200);
    // the gooseneck lamps' feet (their shades FarmProps.LampReach east of them)
    private static readonly (int X, int Z)[] OwlLampFeet = { (9900, 8150), (13300, 9950), (16200, PerchZ), (13500, 16800), (8150, 11150) };

    // where the egg collector stands (FarmRoom.People): between the grader's lanes and the packing table, facing south over the table
    public static readonly (int X, int Z, int Beta) EggCollectorSpot = (PackingX, 11150, 0);
    // where the owl mechanic stands: on the mat close before the repair bench, facing the room (the winding station south-west of him; not
    // between the stairwell's steps and the camera)
    public static readonly (int X, int Z, int Beta) MechanicSpot = (26400, 6700, 0);

    // ---- the owl floor's ground (null: washed concrete at the main level) and its lamps' pools of light (FarmRoom.Floors.cs)
    private static Cell? OwlGround(int x, int z)
    {
        if (x is >= 14 and <= 40 && z is >= 10 and <= 12) return new Cell(Ground.Straw, 1, Ground.Brick);          // the nest plinth
        if (x is >= 6 and <= 8 && z is >= 24 and <= 29) return new Cell(Ground.Planks, 1, Ground.Brick);           // the loading dock
        if (x is >= 46 and <= 51 && z is >= 17 and <= 20) return new Cell(Ground.Checker, 1, Ground.Brick);        // the winding dais
        if (x is >= 27 and <= 31 && z is >= 31 and <= 34) return new Cell(Ground.Gravel, -1, Ground.Brick);        // the dust bath
        if (x is >= 6 and <= 21 && z is >= 16 and <= 28) return new Cell(Ground.Tiles);                             // the egg room
        if (x is >= 51 and <= 53 && z is >= 12 and <= 15) return new Cell(Ground.Rubber);                           // the mechanic's mat
        if (x is >= 15 and <= 42 && z is >= 13 and <= 41) return new Cell(Ground.Straw);                            // the litter
        return null;
    }
    private static IEnumerable<Glow> OwlGlows
    {
        get
        {
            for (var k = 0; k < 3; k++) yield return new Glow(BankX(k) + FarmProps.NestLampX(k), BankZ + FarmProps.NestOwlZ + FarmProps.NestFront + 600, 1900, 2);
            foreach (var (x, z) in OwlLampFeet) yield return new Glow(x + FarmProps.LampReach, z, 1900, 2.2f);
            yield return new Glow(RunX, BoothZ + FarmProps.BoothD / 2 + 300, 1000, 1);
            yield return new Glow(StationX + FarmProps.WindingLampX, StationZ + FarmProps.WindingLampZ + 300, 1800, 2.2f);
            yield return new Glow(BenchX + FarmProps.BenchLampX, NorthFace + FarmProps.BenchLampZ + 500, 1200, 1.5f);
            yield return new Glow(BroodX, BroodZ, 1300, 1.5f);
        }
    }

    private static IEnumerable<Placement> OwlPlacements(Context c)
    {
        int floor = c.Floor;

        // ---- the nest plinth: the banks, the belt along their foot (its drive at the east end), the belt's corner and run to the egg room
        var banks = new[] { FarmProps.NestBankA, FarmProps.NestBankB, FarmProps.NestBankC };
        for (var k = 0; k < 3; k++)
        {
            yield return new Placement(Kind.Backdrop, banks[k], BankX(k), OwlPlinthTop, BankZ);
            yield return new Placement(Kind.Backdrop, k == 2 ? FarmProps.NestBeltDrive : FarmProps.NestBelt, BankX(k), OwlPlinthTop, BankZ);
        }
        yield return new Placement(Kind.Prop, FarmProps.BeltRun, RunX, floor, BeltZ);

        // ---- the egg room
        yield return new Placement(Kind.Prop, FarmProps.CandlingBooth, RunX, floor, BoothZ);
        yield return new Placement(Kind.Prop, FarmProps.Grader, GraderX, floor, BoothZ);
        yield return new Placement(Kind.Prop, FarmProps.PackingTable, PackingX, floor, PackingZ);
        yield return new Placement(Kind.Prop, FarmProps.TrayTrolley, TrolleyX, floor, TrolleyZ);
        // (the cold store and the repair bench stand out from their walls: sorted with whoever is beside them, not painted into the background)
        yield return new Placement(Kind.Prop, FarmProps.EggCooler, WestFace + 8, floor, CoolerZ);
        yield return new Placement(Kind.Backdrop, FarmProps.LayingBoard, WestFace + 8, floor, BoardZ);
        yield return new Placement(Kind.Backdrop, FarmProps.RefineryCrates, WestFace + 8, floor + 256, CratesZ);
        yield return new Placement(Kind.Prop, FarmProps.DispatchPallet, PalletX, floor, PalletZ);
        yield return new Placement(Kind.Prop, FarmProps.DispatchPallet, Pallet2X, floor, Pallet2Z);

        // ---- the litter: the hopper and its pan line, the tank and its drinker lines, the perches, the dust bath's things, the lamps
        yield return new Placement(Kind.Prop, FarmProps.FeedHopper, HopperX, floor, FeedZ);
        for (var k = 0; k < 2; k++) yield return new Placement(Kind.Prop, FarmProps.FeedLine, FeedLineX(k), floor, FeedZ);
        yield return new Placement(Kind.Prop, FarmProps.OilTank, TankX, floor, DrinkZ);
        for (var k = 0; k < 2; k++) yield return new Placement(Kind.Prop, FarmProps.DrinkerLine, DrinkLineX(k), floor, DrinkZ);
        yield return new Placement(Kind.Prop, FarmProps.PerchFrame, PerchAX, floor, PerchZ);
        yield return new Placement(Kind.Prop, FarmProps.PerchFrame, PerchBX, floor, PerchZ);
        yield return new Placement(Kind.Prop, FarmProps.DustBathKit, DustKitX, floor, DustKitZ);
        foreach (var (x, z) in OwlLampFeet) yield return new Placement(Kind.Prop, FarmProps.HangingLamp, x, floor, z);

        // ---- the east: the repair bench and the parts cabinet on the north rock, the winding station on its dais, the tiers, the drums
        yield return new Placement(Kind.Prop, FarmProps.RepairBench, BenchX, floor, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.ToolBoard, BenchX, floor, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.PartsCabinet, CabinetX, floor, NorthFace);
        // (its open drawer past its box (a backdrop's: kept to the cabinet so it sorts behind him) stops him)
        yield return new Placement(Kind.Stop, FarmProps.StopCabinetDoor, CabinetX, floor, NorthFace);
        yield return new Placement(Kind.Prop, FarmProps.WindingStation, StationX, OwlPlinthTop, StationZ);
        yield return new Placement(Kind.Prop, FarmProps.WindingControls, ControlsX, floor, ControlsZ);
        yield return new Placement(Kind.Prop, FarmProps.PerchTiers, TiersX, floor, TiersZ);
        yield return new Placement(Kind.Prop, FarmProps.OilDrums, DrumsX, floor, DrumsZ);

        // ---- the eggs riding the belt: three clusters apart, from the east end of the nest line west, round the corner and south to the
        // candling booth's mouth, then back to the start
        {
            var y = OwlPlinthTop + FarmProps.BeltTopOnPlinth;
            const int r = FarmProps.BeltCornerR;
            var path = new (int X, int Z)[] { (BankX(2) + FarmProps.NestBankLength / 2 - 180, BeltZ), (LineWest, BeltZ), (RunX + r - (int)(r * 0.7071f), BeltZ + r - (int)(r * 0.7071f)),
                (RunX, BeltZ + r), (RunX, BoothZ - FarmProps.BoothD / 2 - 140) };
            var points = path.Select(p => c.Point(p.X, y, p.Z)).ToArray();
            const int speed = 420;
            var go = string.Concat(points.Skip(1).Select(p => $"goto_point_3d({p});\n"));
            yield return new Placement(Kind.Prop, FarmProps.EggRun, path[0].X, y, path[0].Z, Carrier: true,
                Track: $"label(0);\npos_point({points[0]});\nspeed({speed});\n{go}goto(label_0);\n");
            var length = path[0].X - path[1].X;
            foreach (var part in new[] { 1, 2 })
            {
                var x = path[0].X - length * part * 2 / 5;
                yield return new Placement(Kind.Prop, FarmProps.EggRun, x, y, BeltZ, Carrier: true,
                    Track: $"label(0);\nspeed({speed});\n{go}\nlabel(1);\npos_point({points[0]});\nspeed({speed});\n{go}goto(label_1);\n");
            }
        }

        // ---- the owls
        // nine sat in the nest banks' cubbies (laying, dozing, sitting)
        var nestAnims = new[] { FarmAnimals.OwlLay, FarmAnimals.OwlDoze, FarmAnimals.OwlSit };
        var n = 0;
        for (var k = 0; k < 3; k++)
            foreach (var (tier, cubby, eggs) in FarmProps.NestOwls(k))
            {
                var (ox, oy, oz) = FarmProps.NestOwlAt(tier, cubby);
                var anim = nestAnims[n++ % 3];
                yield return new Placement(Kind.Owl, eggs ? FarmAnimals.OwlInNestEggs : FarmAnimals.OwlInNest, BankX(k) + (int)ox, OwlPlinthTop + (int)oy, BankZ + (int)oz, 0,
                    anim, Life: OwlLife, Track: OwlStill(anim, FarmAnimals.OwlLay));
            }
        // at the feeder's pans (two facing out from the plinth's side, one from the room's side), under the drinker line's nipples
        foreach (var (x, z, beta) in new[] { (FeedLineX(0) - FarmProps.FeedPanPitch, FeedZ - 350, 0), (FeedLineX(0) + FarmProps.FeedPanPitch, FeedZ - 350, 0), (FeedLineX(1), FeedZ + 350, 2048) })
            yield return new Placement(Kind.Owl, FarmAnimals.Owl, x, floor, z, beta, FarmAnimals.OwlPeck, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlPeck));
        foreach (var x in new[] { DrinkLineX(0) - 600 + FarmProps.DrinkerPitch / 2, DrinkLineX(0) + 650 + FarmProps.DrinkerPitch / 2 })
            yield return new Placement(Kind.Owl, FarmAnimals.Owl, x, floor, DrinkZ + 40, 0, FarmAnimals.OwlSip, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlSip));
        // on the perches: the A-frames' front rungs (one fluttering now and then), the tiers
        var (r0, r1, r2) = (FarmProps.PerchRungs[0], FarmProps.PerchRungs[1], FarmProps.PerchRungs[2]);
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, PerchAX - 400, floor + r0.Y, PerchZ + r0.Z, 0, FarmAnimals.OwlSit, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlSit));
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, PerchAX + 400, floor + r2.Y, PerchZ + r2.Z, 0, FarmAnimals.OwlDoze, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlDoze));
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, PerchBX + 300, floor + r1.Y, PerchZ + r1.Z, 0, FarmAnimals.OwlSit, Life: OwlLife,
            Track: $"label(0);\nanim({FarmAnimals.OwlSit});\nwait_nb_dizieme(45);\nanim({FarmAnimals.OwlFlutter});\nwait_nb_dizieme(18);\ngoto(label_0);\n\n" + OwlReact(FarmAnimals.OwlFlutter) + "goto(label_0);\n");
        var (t1, t3) = (FarmProps.TierRails[1], FarmProps.TierRails[3]);
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, TiersX - 500, floor + t1.Y, TiersZ + t1.Z, 0, FarmAnimals.OwlSit, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlSit));
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, TiersX + 450, floor + t3.Y, TiersZ + t3.Z, 0, FarmAnimals.OwlDoze, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlDoze));
        // two in the dust bath, the brooder and the hen owl by it
        foreach (var (x, z) in new[] { (14600, 16500), (15700, 17300) })
            yield return new Placement(Kind.Owl, FarmAnimals.Owl, x, floor - 256, z, 0, FarmAnimals.OwlBathe, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlBathe));
        yield return new Placement(Kind.Owl, FarmAnimals.OwlBrood, BroodX, floor, BroodZ, 0, FarmAnimals.OwlStand);
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, BroodX + 1150, floor, BroodZ + 1100, 3072, FarmAnimals.OwlSit, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlSit));
        // the winding station: one on the turntable being wound, two queueing at the dais; the opened one on the repair bench
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, StationX, OwlPlinthTop + FarmProps.TurntableTop, StationZ, 0, FarmAnimals.OwlWound, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlWound));
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, 23250, floor, 9450, 1024, FarmAnimals.OwlStand, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlStand));
        yield return new Placement(Kind.Owl, FarmAnimals.Owl, 23250, floor, 10050, 1024, FarmAnimals.OwlDoze, Life: OwlLife, Track: OwlStill(FarmAnimals.OwlDoze));
        yield return new Placement(Kind.Owl, FarmAnimals.OwlOpened, BenchX + FarmProps.BenchOwlX, floor + FarmProps.BenchTop, NorthFace + FarmProps.BenchOwlZ, 0, FarmAnimals.OwlDoze);
        // three walking: round the perches, between the drinkers and the tiers, round the brooder; each stops a while at its second corner to
        // peck
        var walks = new (int X, int Z)[][]
        {
            new[] { (12500, 12200), (20600, 12200), (20600, 14600), (12500, 14600) },
            new[] { (18900, 8150), (21500, 8150), (21500, 10300), (18900, 10300) },
            new[] { (17800, 18300), (22300, 18300), (22300, 21800), (17800, 21800) },
        };
        foreach (var loop in walks)
        {
            var points = loop.Select(p => c.Point(p.X, floor, p.Z)).ToArray();
            var go = string.Concat(points.Select((p, i) => $"goto_point({p});\n" + (i == 1 ? $"anim({FarmAnimals.OwlPeck});\nwait_nb_dizieme(30);\nanim({FarmAnimals.OwlWalk});\n" : "")));
            yield return new Placement(Kind.Owl, FarmAnimals.Owl, loop[0].X, floor, loop[0].Z, 1024, FarmAnimals.OwlWalk, Life: OwlLife,
                Track: $"label(0);\nanim({FarmAnimals.OwlWalk});\n{go}goto(label_0);\n\n" + OwlReact(FarmAnimals.OwlFlutter) + "goto(label_0);\n");
        }
    }

    // An owl's answer to Action from close by: its whirr and hoot, its flutter (track label 50; a nesting owl shudders instead), then back to
    // what it was doing
    private const int OwlReach = 1300;
    private static string OwlLife => FarmAnimals.OwlSample < 0 ? Still : $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({OwlReach} > distance(0))
        {{
            sample({FarmAnimals.OwlSample});
            set_track(label_50);
        }}
    }}
}}
";
    private static string OwlReact(int anim) => $"label(50);\nanim({anim});\nwait_nb_dizieme(14);\n";
    private static string OwlStill(int anim, int react = FarmAnimals.OwlFlutter) => $"label(0);\nanim({anim});\nstop();\n\n" + OwlReact(react) + "goto(label_0);\n";
}

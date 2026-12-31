namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor (Level.Grow, scene 399, the top): the farm's hydroponics under their lamps, and the fertiliser plant at the manure lift's
// head (the user, 2026-12-08: the lift "carries the manure from the animals back up to the top room where it's used to help fertilise the
// hydroponics"). Laid out on the whole room (cells x 6-53, z 10-45); its bodies FarmProps.Crops* and FarmProps.Grow*.
// The fertiliser plant, round the lift's corner (LiftArea, x 6-13, z 10-15) in the order the muck goes (what a manure-to-nutrient plant
// has: a receiving hopper, an in-vessel composting drum with its exhaust to a biofilter, a bucket elevator and conveyor, aerated compost-tea
// brewers, bag filters, A and B stock tanks with peristaltic dosing pumps under an EC/pH controller, a nutrient reservoir, the supply pumps
// with their UV steriliser, the main out to the crops):
//   - the receiving hopper under the lift's discharge chute (FarmRoom.LiftDischarge), its grate, its rotary valve, the screw conveyor up
//     into the drum's inlet;
//   - the composting drum on its plinth along the north wall (x 16-20), turning on its rollers; its exhaust duct up into the rock;
//   - the bucket elevator at its east end, the conveyor gallery south from its head over the walk, its downspout into a brewer;
//   - the brewers' deck (x 16-20, z 17-20): two cone-bottomed tea brewers, their blower and air lines; the tea piped west to
//   - the filters and the dosing station on a tiled bund (x 12-15): A and B, the acid, the pumps, the controller; into
//   - the nutrient reservoir on its pad (x 7-11, z 17-21); the supply pumps south of it, the main's riser, and the main on its rack east
//     along the south side of the main aisle (z 23) over the whole room, a drop with a valve and a gauge to each tall bed, a branch north
//     over the aisle to the raft tank (FarmProps.Grow.Pipes.cs).
// The crops, tall to the north, low to the south (the camera looks in from the south-east):
//   - on the north wall the NFT racks under magenta LED bars (x 28-40, the third half as long: the way to the head of the stairs is past
//     its end, x 41-42), the aeroponic towers on a tiled plinth (x 47-53);
//   - the deep-water raft tank sunk in the floor (x 30-41, z 14-16: north of the main's rack, which would hide it from the camera), lettuces, basil and red lettuces on its rafts under LED gantries;
//   - east of the stairs' aisle, two ebb-and-flow tables of potted peppers and herbs (x 47-53, z 14-18);
//   - south of the main: brick raised beds of the tall crops (z 24-32), under sodium lamps but for the Zeelich pods' LEDs: tomatoes, runner
//     beans, corn, the Zeelich pods, cucumbers, peppers;
//   - towards the south rim waist-high beds of the low ones under LED bars (z 36-43): salads, roots, squash (sodium), strawberries,
//     brassicas, herbs;
//   - west of the door's aisle (x 6-21, z 24-45): two more low beds (brassicas, salads: x 16-17, 20-21), the germination cabinet against the west rock and the two propagation benches on their
//     rubber mat, the seed cart, the potting bench, the nutrient totes, an ebb table, the harvest cart, the packing table, the tools'
//     corner, the feed sacks and the wheelbarrow.
// The walks: the door's aisle south from the door (x 22-27), the north aisle (z 12-13), the main aisle (z 20-22, the rack's posts at its
// south edge in front of the beds), the beds' aisle (z 33-35), the stairs' aisle (x 43-46: the stairwell down to the owls in it, x 43-44 z 12-14, the walk past it x 45-46), the walks between the
// beds, the south rim (z 44-45).
internal static partial class FarmRoom
{
    // ---- where the plant's parts meet (units; heights over the floor): the bodies reach these
    public const int GrowHopperX = 7680, GrowHopperZ = 6912;                                         // the hopper's middle (under the chute)
    public const int GrowDrumX = 9472, GrowDrumWest = 8350, GrowDrumEast = 10200, GrowDrumAxisZ = 5880, GrowDrumAxisY = 1156, GrowDrumR = 500;
    public const int GrowElevatorX = 10550, GrowElevatorZ = 6200, GrowGalleryY = 2350, GrowGalleryEnd = 9300;
    public const int GrowDeckX = 9472, GrowDeckZ = 9728, GrowBrewerAX = 9150, GrowBrewerBX = 10250, GrowBrewerZ = 9600;
    public const int GrowFilterX = 7680, GrowDosingX = 6656, GrowBundZ = 9728, GrowTeaPipeY = 200;
    public const int GrowTankX = 4864, GrowTankZ = 9984, GrowTankR = 1000;
    public const int GrowSkidX = 4864, GrowSkidZ = 11900, GrowMainZ = 11900, GrowMainY = 2300, GrowRiserX = 6200;

    // the plant's ground: the drum's plinth, the hopper's grated apron, the brewers' deck, the dosing bund, the reservoir's pad
    private static readonly Area DrumPlinth = new(16, 20, 10, 12), HopperApron = new(14, 16, 12, 15), BrewDeck = new(16, 20, 17, 20),
        DosingBund = new(12, 15, 17, 20), TankPad = new(7, 11, 17, 21);
    // the crops' ground: the towers' plinth, the raft tank (sunk), the propagation benches' rubber mat
    private static readonly Area TowerPlinth = new(47, 53, 10, 11), RaftTank = new(30, 41, 14, 16), PropagationMat = new(8, 18, 24, 26);
    // the tall beds (rise 1) and the low beds (rise 2, waist high): their first cells x (each two wide), their rows z
    private static readonly int[] BedColumns = { 29, 33, 37, 41, 47, 51 };
    // two more low beds west of the door's aisle (x 16-17, 20-21), and their crops
    private static readonly int[] WestLowColumns = { 16, 20 };
    private static readonly int[] WestLowCrops = { FarmProps.GrowBrassicaBed, FarmProps.CropLettuceBed };
    private const int TallBedZ0 = 24, TallBedZ1 = 32, LowBedZ0 = 36, LowBedZ1 = 43;
    public static int BedMidX(int column) => (BedColumns[column] + 1) * 512;
    public const int TallBedMidZ = (TallBedZ0 * 512 + (TallBedZ1 + 1) * 512) / 2, LowBedMidZ = (LowBedZ0 * 512 + (LowBedZ1 + 1) * 512) / 2;
    // the crops in them, west to east
    private static readonly int[] TallCrops = { FarmProps.CropTomatoBed, FarmProps.CropBeanBed, FarmProps.CropCornBed, FarmProps.CropZeelichBed, FarmProps.GrowCucumberBed, FarmProps.GrowPepperBed };
    private static readonly int[] LowCrops = { FarmProps.CropLettuceBed, FarmProps.CropRootBed, FarmProps.CropSquashBed, FarmProps.GrowStrawberryBed, FarmProps.GrowBrassicaBed, FarmProps.GrowHerbBed };

    // the racks' middles on the north wall; the towers' groups' middles on their plinth; the raft tank's thirds' middles
    // (the third half as long, its west end where the long one's was: the user, 2026-12-31, of the stairs down: "There's not a big enough gap
    // to the left of these stairs for Twinsen to access them without going all the way around")
    public static readonly int[] RackXs = { 15616, 18176, 20136 };
    private static readonly int[] TowerXs = { 24944, 26768 };
    private const int TowerZ = 5632;
    private static int RaftX(int third) => 30 * 512 + 1024 + third * 2048;
    private const int RaftZ = (14 * 512 + 17 * 512) / 2;

    // where the gardener stands: in the beds' aisle at the salad bed's north end (the low beds' westmost: lettuces under the purple LEDs,
    // her line), facing south over it (nothing between her and the camera); the fertiliser mixer south of the brewers' deck on the main aisle, facing south-west down the aisle (the lift's
    // corner, the deck and the reservoir round her)
    public static readonly (int X, int Z, int Beta) GardenerSpot = (15360, 17750, 0);
    public static readonly (int X, int Z, int Beta) FertiliserSpot = (10400, 11060, 3584);

    // ---- the grow floor's ground (null: washed concrete at the main level) and its lamps' pools of light (FarmRoom.Floors.cs)
    private static Cell? GrowGround(int x, int z)
    {
        if (DrumPlinth.Has(x, z) || TankPad.Has(x, z)) return new Cell(Ground.Concrete, 1);
        if (BrewDeck.Has(x, z)) return new Cell(Ground.Grating, 1, Ground.Checker);
        if (HopperApron.Has(x, z)) return new Cell(Ground.Grating);
        if (DosingBund.Has(x, z)) return new Cell(Ground.Tiles);
        if (TowerPlinth.Has(x, z)) return new Cell(Ground.Tiles, 1);
        if (RaftTank.Has(x, z)) return new Cell(Ground.Water, -1);
        if (PropagationMat.Has(x, z)) return new Cell(Ground.Rubber);
        foreach (var bx in BedColumns)
        {
            if (x != bx && x != bx + 1) continue;
            if (z >= TallBedZ0 && z <= TallBedZ1) return new Cell(Ground.Soil, 1, Ground.Brick);
            if (z >= LowBedZ0 && z <= LowBedZ1) return new Cell(Ground.Soil, 2, Ground.Brick);
        }
        foreach (var bx in WestLowColumns)
            if ((x == bx || x == bx + 1) && z >= LowBedZ0 && z <= LowBedZ1) return new Cell(Ground.Soil, 2, Ground.Brick);
        return null;
    }

    private static IEnumerable<Glow> GrowGlows
    {
        get
        {
            // the plant's work lamps: over the hopper, the drum, the deck, the bund, the reservoir
            yield return new Glow(GrowHopperX + 300, GrowHopperZ + 200, 1500, 1.6f);
            yield return new Glow(GrowDrumX, 6700, 1800, 1.4f);
            yield return new Glow(GrowDeckX, GrowDeckZ + 300, 1900, 1.6f);
            yield return new Glow(7200, GrowBundZ + 300, 1500, 1.3f);
            yield return new Glow(GrowTankX + 600, GrowTankZ + 900, 1800, 1.2f);
            // the racks (their tiers' LEDs), the towers, the ebb tables
            foreach (var x in RackXs) yield return new Glow(x, NorthFace + 1300, 1700, 1.5f);
            foreach (var x in TowerXs) yield return new Glow(x, NorthFace + 1400, 1500, 1.4f);
            yield return new Glow(25000, 8400, 1400, 1.2f);
            yield return new Glow(26700, 8400, 1400, 1.2f);
            // the raft tank's LEDs
            for (var k = 0; k < 3; k++) yield return new Glow(RaftX(k), RaftZ, 1500, 1.6f);
            // the tall beds' lamps, two each; the low beds' LEDs
            for (var k = 0; k < BedColumns.Length; k++)
            {
                yield return new Glow(BedMidX(k), TallBedMidZ - 1150, 1300, 1.8f);
                yield return new Glow(BedMidX(k), TallBedMidZ + 1150, 1300, 1.8f);
                yield return new Glow(BedMidX(k), LowBedMidZ, 1600, 1.2f);
            }
            foreach (var bx in WestLowColumns) yield return new Glow((bx + 1) * 512, LowBedMidZ, 1600, 1.2f);
            // the propagation benches' tubes, the germination cabinet, the packing table
            yield return new Glow(5400, 13100, 1500, 1.4f);
            yield return new Glow(8000, 13100, 1500, 1.4f);
            yield return new Glow(5000, 21000, 1500, 1.2f);
        }
    }

    private static IEnumerable<Placement> GrowPlacements(Context c)
    {
        var y = c.Floor;
        // ---- the fertiliser plant
        yield return new Placement(Kind.Prop, FarmProps.GrowHopper, GrowHopperX, y, GrowHopperZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowDrum, GrowDrumX, c.TopAt(18, 11), NorthFace);
        yield return new Placement(Kind.Prop, FarmProps.GrowElevator, GrowElevatorX, y, GrowElevatorZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowGallery, GrowElevatorX, y, GrowElevatorZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowGalleryPost, GrowElevatorX, y, GrowElevatorZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowBrewers, GrowDeckX, c.TopAt(18, 18), GrowDeckZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowBrewDeck, GrowDeckX, c.TopAt(18, 18), GrowDeckZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowFilters, GrowFilterX, y, GrowBundZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowDosing, GrowDosingX, y, GrowBundZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowReservoir, GrowTankX, c.TopAt(9, 19), GrowTankZ);
        yield return new Placement(Kind.Prop, FarmProps.GrowSupply, GrowSkidX, y, GrowSkidZ);
        // ---- the main on its rack, four lengths from the riser east
        for (var k = 0; k < FarmProps.GrowMainRuns.Length; k++)
            yield return new Placement(Kind.Prop, FarmProps.GrowMainWest + k, (int)FarmProps.GrowMainRuns[k].X0, y, GrowMainZ);
        // (under its overhead box, each post and each drop to a tall bed a body of its own, boxed where it stands from the floor: it stops him
        // there, and it sorts with him by what it is -- the length's one box overhead drew a post or a drop behind him over him)
        foreach (var run in FarmProps.GrowMainRuns)
            foreach (var px in run.Posts) yield return new Placement(Kind.Prop, FarmProps.GrowMainPost, (int)px, y, GrowMainZ + FarmProps.GrowPostDz);
        foreach (var run in FarmProps.GrowMainRuns)
            foreach (var dx in run.Drops) yield return new Placement(Kind.Prop, FarmProps.GrowMainDrop, (int)dx, y, GrowMainZ);
        // ---- the north wall: the racks, the towers (nobody walks behind them)
        yield return new Placement(Kind.Backdrop, FarmProps.CropRackLettuce, RackXs[0], y, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.CropRackHerbs, RackXs[1], y, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.CropRackGreens, RackXs[2], y, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.GrowTowersGreens, TowerXs[0], c.TopAt(48, 10), TowerZ);
        yield return new Placement(Kind.Backdrop, FarmProps.GrowTowersHerbs, TowerXs[1], c.TopAt(52, 10), TowerZ);
        // ---- the raft tank's thirds, at the water
        for (var k = 0; k < 3; k++)
            yield return new Placement(Kind.Prop, FarmProps.GrowRaftsLettuce + k, RaftX(k), c.TopAt(31 + k * 4, 15), RaftZ);
        // ---- the ebb tables east of the stairs' aisle
        yield return new Placement(Kind.Prop, FarmProps.CropEbbTable, 25000, y, 8400);
        yield return new Placement(Kind.Prop, FarmProps.CropEbbTable, 26700, y, 8400);
        // ---- the beds' crops
        for (var k = 0; k < BedColumns.Length; k++)
        {
            yield return new Placement(Kind.Prop, TallCrops[k], BedMidX(k), c.TopAt(BedColumns[k], (TallBedZ0 + TallBedZ1) / 2), TallBedMidZ);
            yield return new Placement(Kind.Prop, LowCrops[k], BedMidX(k), c.TopAt(BedColumns[k], (LowBedZ0 + LowBedZ1) / 2), LowBedMidZ);
        }
        for (var k = 0; k < WestLowColumns.Length; k++)
            yield return new Placement(Kind.Prop, WestLowCrops[k], (WestLowColumns[k] + 1) * 512, c.TopAt(WestLowColumns[k], (LowBedZ0 + LowBedZ1) / 2), LowBedMidZ);
        // ---- the west end: propagation along the main's rack, the work in the middle, packing and stores to the south
        yield return new Placement(Kind.Prop, FarmProps.GrowGermination, 3460, y, 13300);
        yield return new Placement(Kind.Prop, FarmProps.GrowSeedBench, 5400, y, 13100);
        yield return new Placement(Kind.Prop, FarmProps.GrowPlugBench, 8000, y, 13100);
        yield return new Placement(Kind.Prop, FarmProps.CropSeedCart, 10300, y, 13400);
        yield return new Placement(Kind.Prop, FarmProps.CropPottingBench, 3500, y, 16600);
        yield return new Placement(Kind.Prop, FarmProps.GrowTotes, 6400, y, 16500);
        yield return new Placement(Kind.Prop, FarmProps.CropEbbTable, 9900, y, 17000);
        yield return new Placement(Kind.Prop, FarmProps.FeedSacks, 3750, y, 19300);
        yield return new Placement(Kind.Prop, FarmProps.CropHarvestCart, 6950, y, 19700);
        yield return new Placement(Kind.Prop, FarmProps.Wheelbarrow, 7300, y, 22600, 3400);
        yield return new Placement(Kind.Prop, FarmProps.GrowPacking, 5150, y, 21300);
        yield return new Placement(Kind.Prop, FarmProps.CropWorkCorner, 3600, y, 22500);
    }
}

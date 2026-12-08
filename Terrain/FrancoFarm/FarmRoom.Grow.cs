namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's things (GrowRoom: cells x 41-53, z 10-39 -- the east of the farm, x 20992-27647, z 5120-20479): its crops and lights
// (FarmProps.Crops), placed. Every body is made to be seen from the room's camera (south-east) and so stands at beta 0.
//   - along the north wall: the nutrient station (its tanks, pumps, dosing board and controller) and two vertical racks under magenta LED bars,
//     lettuces and herbs; nobody walks behind them, so they are drawn into the background;
//   - two blocks of raised beds running north-south, four beds in each: north, the tall crops under orange sodium lamps on gantries
//     (tomatoes, runner beans on canes, corn, the Zeelich bed under LEDs); south, the low ones under LED frames (salads, roots) and the squash
//     under its lamps, with the ebb-and-flow table and the potting bench west of them;
//   - along the south, before the farmyard: the propagation cart, the harvest cart with its scale, the work corner (ladder, fan, hose reel).
// Walking: the north walkway (z 6030-7200) under the racks; the cross aisle (z 11890-13300) between the blocks, open from the parlour's side
// (x 20992) to the east rim; three walkways between the bed columns (x 21980-22920, 23780-24720, 25580-26520) from the cross aisle down to the
// farmyard (z 20480); the open south-east corner. The gardener stands in the middle walkway between the salads and the roots.
internal static partial class FarmRoom
{
    // the bed columns' middles (x), the blocks' middles (z): a bed is 860 across (x) and 4690 long (z) with its posts
    private const int BedColumn0 = 21550, BedColumn1 = 23350, BedColumn2 = 25150, BedColumn3 = 26950, NorthBlockZ = 9500, SouthBlockZ = 15600;

    // where the gardener stands: the walkway between the salad bed and the root bed, facing west to the salads
    public static readonly (int X, int Z, int Beta) GardenerSpot = (24250, 15600, 3072);

    // ---- the grow floor's ground (null: washed concrete at the main level) and its lamps' pools of light (FarmRoom.Floors.cs)
    private static Cell? GrowGround(int x, int z) => GrowRoom.Has(x, z) ? new Cell(Ground.Soil) : null;
    private static IEnumerable<Glow> GrowGlows => Array.Empty<Glow>();
    // where the fertiliser mixer stands (at the lift's head), facing (FarmRoom.People places her)
    public static readonly (int X, int Z, int Beta) FertiliserSpot = (8200, 9000, 3072);

    private static IEnumerable<Placement> GrowPlacements(Context c)
    {
        var y = c.Floor;
        // the north wall
        yield return new Placement(Kind.Backdrop, FarmProps.CropNutrients, 21700, y, NorthFace + 10);
        yield return new Placement(Kind.Backdrop, FarmProps.CropRackLettuce, 23740, y, NorthFace + 30);
        yield return new Placement(Kind.Backdrop, FarmProps.CropRackHerbs, 26320, y, NorthFace + 30);
        // the north block: the tall crops
        yield return new Placement(Kind.Prop, FarmProps.CropTomatoBed, BedColumn0, y, NorthBlockZ);
        yield return new Placement(Kind.Prop, FarmProps.CropBeanBed, BedColumn1, y, NorthBlockZ);
        yield return new Placement(Kind.Prop, FarmProps.CropCornBed, BedColumn2, y, NorthBlockZ);
        yield return new Placement(Kind.Prop, FarmProps.CropZeelichBed, BedColumn3, y, NorthBlockZ);
        // the south block: the ebb-and-flow table and the potting bench in the first column, the low beds in the others
        yield return new Placement(Kind.Prop, FarmProps.CropEbbTable, BedColumn0, y, 14500);
        yield return new Placement(Kind.Prop, FarmProps.CropPottingBench, BedColumn0, y, 17100);
        yield return new Placement(Kind.Prop, FarmProps.CropLettuceBed, BedColumn1, y, SouthBlockZ);
        yield return new Placement(Kind.Prop, FarmProps.CropRootBed, BedColumn2, y, SouthBlockZ);
        yield return new Placement(Kind.Prop, FarmProps.CropSquashBed, BedColumn3, y, SouthBlockZ);
        // the south strip, before the farmyard
        yield return new Placement(Kind.Prop, FarmProps.CropSeedCart, BedColumn0, y, 19500);
        yield return new Placement(Kind.Prop, FarmProps.CropHarvestCart, BedColumn1, y, 19300);
        yield return new Placement(Kind.Prop, FarmProps.CropWorkCorner, BedColumn2, y, 19450);
    }
}

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's walls' and farmyard's things (FarmProps.Walls, FarmProps.Dressing): the door's frame in the north wall's gap, the sections'
// walls before the rock, the yard's dressing. The sections' own: FarmRoom.Hens.cs, FarmRoom.Parlour.cs, FarmRoom.Crops.cs.
//   - walls: the barn doorway in the gap (drawn as the wall is), the tool rack on the rock east of it (clear of the door's open leaf); the signpost at the aisle's head,
//     its arrows over Twinsen's head; three lamp posts down the aisle's west side, their shades hung out over the aisle; the milking bell at
//     the parlour's corner, its bell out over the parlour's side;
//   - the yard (the strip along the south, the camera's side: only low things, the aisle's line kept clear): the bales at the west end, the
//     feed sacks and the churn cart before the parlour, the pump and trough after it, the wheelbarrow before the grow room, two lamp posts
//     their shades out over the yard.
internal static partial class FarmRoom
{
    private static IEnumerable<Placement> WallPlacements(Context c)
    {
        yield return new Placement(Kind.Backdrop, FarmProps.FarmDoor, DoorX, FloorY, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.DoorLeaves, DoorX, FloorY, NorthFace);
        yield return new Placement(Kind.Backdrop, FarmProps.ToolRack, DoorX + 1900, FloorY, NorthFace);
        yield return new Placement(Kind.Prop, FarmProps.Signpost, Aisle.Right - 560, FloorY, NorthFace + 2200);
        foreach (var z in new[] { NorthFace + 3600, NorthFace + 8800, NorthFace + 14000 })
            yield return new Placement(Kind.Prop, FarmProps.LampPost, Aisle.Left + 200, FloorY, z, Beta: 1024);
        yield return new Placement(Kind.Prop, FarmProps.BellPost, Aisle.Right - 220, FloorY, NorthFace + 5900, Beta: 1024);
    }

    private static IEnumerable<Placement> YardPlacements(Context c)
    {
        int z = Yard.MidZ - 300;
        yield return new Placement(Kind.Prop, FarmProps.HayBales, HenHouse.Left + 1500, FloorY, z);
        yield return new Placement(Kind.Prop, FarmProps.FeedSacks, Parlour.Left + 1100, FloorY, z);
        yield return new Placement(Kind.Prop, FarmProps.ChurnCart, Parlour.MidX + 300, FloorY, z - 300);
        yield return new Placement(Kind.Prop, FarmProps.PumpTrough, Parlour.Right - 1100, FloorY, z);
        yield return new Placement(Kind.Prop, FarmProps.Wheelbarrow, GrowRoom.Left + 2600, FloorY, z);
        foreach (var x in new[] { HenHouse.MidX + 1200, GrowRoom.Right - 1200 })
            yield return new Placement(Kind.Prop, FarmProps.LampPost, x, FloorY, SouthEdge - 500, Beta: 2048);
    }
}

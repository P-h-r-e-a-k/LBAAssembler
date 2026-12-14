namespace LBAAssembler.Terrain.FrancoFarm;

// The doorways in the floors' north walls (FarmProps.Walls), each in its opening's gap and drawn as the wall is: the farm's barn door from
// the tunnels on the grow floor; the stairways up from the owls' and from the ants'. And the ways down from the grow floor and from the
// owls', stairwells in the floor out from the north wall (FarmRoom.Well*): their steps, their rails, the board on the wall over them.
internal static partial class FarmRoom
{
    private static IEnumerable<Placement> DoorwayPlacements(Context c)
    {
        foreach (var (what, cellX, _) in OpeningsOf(c.Level))
        {
            var mid = MidOf(cellX);
            switch (what)
            {
                case Opening.TunnelDoor:
                    yield return new Placement(Kind.Backdrop, FarmProps.FarmDoor, mid, FloorY, NorthFace);
                    yield return new Placement(Kind.Backdrop, FarmProps.DoorLeaves, mid, FloorY, NorthFace);
                    // (its posts and leaves stop him: their own boxes are behind the wall, FarmProps.Stops.cs)
                    yield return new Placement(Kind.Stop, FarmProps.StopDoorWest, mid, FloorY, NorthFace);
                    yield return new Placement(Kind.Stop, FarmProps.StopDoorEast, mid, FloorY, NorthFace);
                    break;
                case Opening.StairsDown:
                {
                    // (the steps and the board drawn into the background, as the floor and the wall are; the rails stand among the
                    // people: he walks behind them and in front)
                    var west = cellX * 512;
                    yield return new Placement(Kind.Backdrop, FarmProps.WellSteps, west, FloorY, WellHeadZ);
                    yield return new Placement(Kind.Backdrop, c.Level == Level.Grow ? FarmProps.StairsDownToOwls : FarmProps.StairsDownToAnts, west + WellWidth / 2 + 450, FloorY, NorthFace);
                    yield return new Placement(Kind.Prop, FarmProps.WellRailSide, west, FloorY, WellHeadZ);
                    yield return new Placement(Kind.Prop, FarmProps.WellRailSide, west + WellWidth, FloorY, WellHeadZ);
                    yield return new Placement(Kind.Prop, FarmProps.WellRailEnd, west, FloorY, WellHeadZ + WellLength);
                    break;
                }
                default:
                    yield return new Placement(Kind.Backdrop, c.Level == Level.Owls ? FarmProps.StairsUpToGrow : FarmProps.StairsUpToOwls, mid, FloorY, NorthFace);
                    yield return new Placement(Kind.Backdrop, FarmProps.StairPassageUp, mid, FloorY, NorthFace);
                    break;
            }
            // (a stairway's frame and its handrail's foot stop him, the gap between kept open)
            if (what == Opening.StairsUp)
            {
                yield return new Placement(Kind.Stop, FarmProps.StopStairJambWest, mid, FloorY, NorthFace);
                yield return new Placement(Kind.Stop, FarmProps.StopStairJambEast, mid, FloorY, NorthFace);
                yield return new Placement(Kind.Stop, FarmProps.StopStairRail, mid, FloorY, NorthFace);
            }
        }
    }

    // the doorways' lamps' pools of light, in front of each
    private static IEnumerable<Glow> DoorwayGlows(Level level) => OpeningsOf(level).Select(o => o.What == Opening.StairsDown
        ? new Glow(o.CellX * 512 + WellWidth / 2, WellHeadZ + WellLength / 2 - 300, 2100, 2.2f)
        : new Glow(MidOf(o.CellX), NorthFace + 300, 1700, 2.2f));
}

namespace LBAAssembler.Terrain.FrancoFarm;

// The doorways in the floors' north walls (FarmProps.Walls), each in its opening's gap and drawn as the wall is: the farm's barn door from
// the tunnels on the grow floor; the stairways, down from the grow floor and from the owls', up from the owls' and from the ants'.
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
                    yield return new Placement(Kind.Backdrop, c.Level == Level.Grow ? FarmProps.StairsDownToOwls : FarmProps.StairsDownToAnts, mid, FloorY, NorthFace);
                    yield return new Placement(Kind.Backdrop, FarmProps.StairPassageDown, mid, FloorY, NorthFace);
                    break;
                default:
                    yield return new Placement(Kind.Backdrop, c.Level == Level.Owls ? FarmProps.StairsUpToGrow : FarmProps.StairsUpToOwls, mid, FloorY, NorthFace);
                    yield return new Placement(Kind.Backdrop, FarmProps.StairPassageUp, mid, FloorY, NorthFace);
                    break;
            }
            // (a stairway's frame and its handrail's foot stop him, the gap between kept open)
            if (what != Opening.TunnelDoor)
            {
                yield return new Placement(Kind.Stop, FarmProps.StopStairJambWest, mid, FloorY, NorthFace);
                yield return new Placement(Kind.Stop, FarmProps.StopStairJambEast, mid, FloorY, NorthFace);
                yield return new Placement(Kind.Stop, FarmProps.StopStairRail, mid, FloorY, NorthFace);
            }
        }
    }

    // the doorways' lamps' pools of light, in front of each
    private static IEnumerable<Glow> DoorwayGlows(Level level) => OpeningsOf(level).Select(o => new Glow(MidOf(o.CellX), NorthFace + 300, 1700, 2.2f));
}

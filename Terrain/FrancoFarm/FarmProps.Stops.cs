using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's stops (11-29): boxes with nothing drawn, placed INVISIBLE (FarmRoom.Kind.Stop), where a drawn body's own box can't stop
// Twinsen at what it shows (the user, 2026-12-10: "Farm scene 388 can we make sure everything has collision, this appears not to, but there
// may be others. Check all farm scenes please"). A doorway's frame and a wall's end are drawn into the background (Kind.Backdrop) and
// their own boxes are kept behind the wall so they sort behind him (FarmProps.Walls.cs: a box over the frame took his legs); a length of
// the grow floor's main has its box overhead for walking under, its posts and drops coming down to the floor; one engine box (never turned,
// one to an actor) can't take a line's milking units without closing the pit's steps. An invisible actor is never drawn nor sorted (AffScene
// skips it before TreeInsert), and CheckObjCol stops him at its box all the same. Each is placed at the origin of what it stops him at
// (FarmRoom.*Placements), its box in that one's axes -- the numbers of the part of the body past its own box (zvcheck); the posts and
// drops at their own feet.
internal static partial class FarmProps
{
    public const int StopStairJambWest = 11, StopStairJambEast = 12, StopStairRail = 13, StopDoorWest = 14, StopDoorEast = 15, StopMainPost = 16,
        StopMainDrop = 17, StopCabinetDoor = 18, StopDairyEnd = 19, StopMuckTools = 20, StopPitRail = 21, StopLineNorth = 22, StopFieldGate = 23;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> StopBodies => new (int, string, Func<byte[], Body>)[]
    {
        (StopStairJambWest, "a stop at a stairway's frame, west", BuildStop),
        (StopStairJambEast, "a stop at a stairway's frame, east", BuildStop),
        (StopStairRail, "a stop at a stairway's handrail's foot", BuildStop),
        (StopDoorWest, "a stop at the tunnels' doorway's post and leaf, west", BuildStop),
        (StopDoorEast, "a stop at the tunnels' doorway's post and leaf, east", BuildStop),
        (StopMainPost, "a stop at a post of the grow floor's main", BuildStop),
        (StopMainDrop, "a stop at a drop of the grow floor's main to a tall bed", BuildStop),
        (StopCabinetDoor, "a stop at the owl parts cabinet's open drawer", BuildStop),
        (StopDairyEnd, "a stop at the dairy wall's west end", BuildStop),
        (StopMuckTools, "a stop at the muck yard's hose reel", BuildStop),
        (StopPitRail, "a stop at the milking pit's handrail by its steps", BuildStop),
        (StopLineNorth, "a stop at the west milk line's north end over the pit's steps", BuildStop),
        (StopFieldGate, "a stop across the barley field's gate", BuildStop),
    };

    private static short[]? StopBox(int generic) => generic switch
    {
        // (a stairway's frame: its posts x 454..776 either side of the gap, 210 out from the rock's face; the passage's handrail's foot)
        StopStairJambWest => new short[] { -776, 0, 0, -454, 2900, 212 },
        StopStairJambEast => new short[] { 454, 0, 0, 776, 2900, 212 },
        StopStairRail => new short[] { -392, 0, 0, -328, 900, 168 },
        // (the tunnels' doorway: a post (x 500..724, its shoe 252 out) and the leaf swung open against the rock past it (x 742..1232))
        StopDoorWest => new short[] { -1232, 0, 0, -500, 2200, 254 },
        StopDoorEast => new short[] { 500, 0, 0, 1232, 2200, 254 },
        // (the main's post, 100 square; a drop's valve and gauge, a little east of the drop's line)
        StopMainPost => new short[] { -55, 0, -55, 55, 2700, 55 },
        StopMainDrop => new short[] { -50, 0, -48, 50, 2100, 48 },
        // (the parts cabinet (a backdrop at the north wall): the drawer standing open, x 8..217, out to 780 past its box's 560)
        StopCabinetDoor => new short[] { 6, 0, 556, 220, 2100, 782 },
        // (the dairy wall's west end: its return south, x -4290..-4150 from z 700 (its box's edge) to 2300 -- its last 400 south left
        // walked through: the way round it into the muck yard, between it and the channel's rails, is no wider than that)
        StopDairyEnd => new short[] { -4292, 0, 696, -4148, 2750, 2300 },
        // (the muck yard: the hose reel on the rock west of the heap's box, from the rock (the heap's origin a brick up))
        StopMuckTools => new short[] { -2034, -256, -512, -1366, 1000, -185 },
        // (the milking pit's handrail along its steps' east side, from the pit's floor; and the west line's north end, the length of the
        // line's own box (ParlourModels.Box) left off so the steps stay open under it)
        StopPitRail => new short[] { -82, 0, -3386, 17, 1240, -2468 },
        StopLineNorth => new short[] { -848, 0, -3584, -768, 2400, -2640 },
        // (the barley field's gate: across the way between its two open halves, just inside the rim -- FarmRoom.Pistol.cs)
        StopFieldGate => new short[] { -110, 0, -545, -40, 1600, 545 },
        _ => null,
    };

    // (never drawn: the least a body may be, a small iron cube at the origin)
    private static Body BuildStop(byte[] header)
    {
        var m = new CarMesh("a stop", new[] { -1 }) { Limit = FarmProps.BodyMax };
        HotelKit.HardBox(m, new Vector3(0, 10, 0), new Vector3(20, 20, 20), Iron);
        return m.ToBody(header);
    }
}

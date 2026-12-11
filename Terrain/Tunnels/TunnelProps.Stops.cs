using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The tunnels' stops (20-29): boxes with nothing drawn, placed INVISIBLE (FrancoTunnels.Props.cs), where the timber's own box can't stop
// Twinsen at what it shows. A square set and a portal are walked through: their one box (an engine box, never turned, one to an actor) is
// the cap's slab across the passage, kept for sorting -- a solid box over the arch would close the tunnel. So the parts of them that stand
// at his height inside the passage get a box of their own: an east-west set's near post (its foot and brace, in the passage's south edge),
// the portals' jambs, the end sets' far post's sign and near post, the farm gate's two doors swung open. An invisible actor is never drawn
// nor sorted (AffScene skips it before TreeInsert), and CheckObjCol stops him at its box all the same. Each is placed at the origin of what
// it stops him at, its box in that one's axes (the numbers of the part past its own box, zvcheck), the passage between them kept open.
internal static partial class TunnelProps
{
    public const int StopSetNearPost = 20, StopPortal140West = 21, StopPortal171South = 22, StopPortal171North = 23, StopEndSign = 24,
        StopEndPost = 25, StopGateDoorNorth = 26, StopGateDoorSouth = 27;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> StopBodies => new (int, string, Func<byte[], Body>)[]
    {
        (StopSetNearPost, "a stop at an east-west set's near post", BuildStop),
        (StopPortal140West, "a stop at the refinery's lower door's west jamb", BuildStop),
        (StopPortal171South, "a stop at the west hut's door's south jamb", BuildStop),
        (StopPortal171North, "a stop at the west hut's door's north jamb", BuildStop),
        (StopEndSign, "a stop at an end set's sign on its far post", BuildStop),
        (StopEndPost, "a stop at an end set's near post", BuildStop),
        (StopGateDoorNorth, "a stop at the farm gate's north door, swung open", BuildStop),
        (StopGateDoorSouth, "a stop at the farm gate's south door, swung open", BuildStop),
    };

    public static short[]? StopBox(int generic) => generic switch
    {
        // (an east-west set: its near post's foot and brace from z 608 in the passage's south edge (the post itself at EwHalf in the near
        // wall's bricks); its far post's top, at his head on the north side, is a graze and left)
        StopSetNearPost => new short[] { -145, 0, 600, 145, 1950, (short)(EwHalf + 170) },
        // (the refinery's lower door: its west jamb out to z 310 from the end wall's face; the east one is in the rock)
        StopPortal140West => new short[] { -1348, 0, 0, -920, 2500, 312 },
        // (the west hut's door: its jambs out to x 310 from the west wall's face, the doorway z -550..550 between them)
        StopPortal171South => new short[] { 0, 0, 550, 312, 2500, 1100 },
        StopPortal171North => new short[] { 0, 0, -1100, 312, 2500, -550 },
        // (the upper refinery door's and the north hut's end sets: the sign on the far post, at his head, out to z -638; the near post's
        // inside face and its foot from z 578)
        StopEndSign => new short[] { -215, 0, -645, 190, 2100, -570 },
        StopEndPost => new short[] { -155, 0, 570, 175, 2100, 645 },
        // (the farm gate's doors, swung open east of its face against the branch's walls, the doorway between them)
        StopGateDoorNorth => new short[] { -30, 0, -1030, 260, 2000, -520 },
        StopGateDoorSouth => new short[] { -30, 0, 520, 260, 2000, 1030 },
        _ => null,
    };

    // (never drawn: the least a body may be, a small iron cube at the origin)
    private static Body BuildStop(byte[] header)
    {
        var m = new CarMesh("a stop", new[] { -1 }) { Limit = 1100 };
        HotelKit.HardBox(m, new Vector3(0, 10, 0), new Vector3(20, 20, 20), Iron);
        return m.ToBody(header);
    }
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Citadel's catalogue's stops (230-239): boxes with nothing drawn, placed INVISIBLE, where a drawn body's own box can't stop Twinsen at what it
// shows. The chair (Chair, 16) stands back behind its seat (ChairAhead) and its box is the body's square round its own place, never turned:
// turned to face north (beta 2048) its seat is all past the box, and he walked through it (zvcheck: 275 deep). A box over the seat can't
// be the chair's own -- the bowling alley's empty seats at its poker tables are Twinsen's (RACEMOD.CPP's poker: he is put on the seat,
// CitadelSpanking.StoolTop over the floor, and back where he stood when he gets up), and a box over the seat would be drawn over him, or
// hold him in it -- so a stop under the seat: never drawn nor sorted (AffScene skips an invisible actor before TreeInsert), its top under
// where he sits, CheckObjCol stops him at it when he walks (the user, 2026-12-10: "There's also an issue where a lot of items don't have
// colission").
internal static partial class CitadelProps
{
    public const int StopChairNorth = 230;

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> StopBodies() => new (int, string, Func<byte[], Body>)[]
    {
        (StopChairNorth, "a stop under a chair's seat, the chair turned to face north", BuildStop),
    };

    // (from the chair's own place, as the chair stands turned to beta 2048: its seat and legs x -205..205, z -703..-210 -- its back's posts
    // in the chair's own box; under the seat's top)
    private static short[]? StopBox(int generic) => generic switch
    {
        StopChairNorth => new short[] { -206, 0, -706, 206, (short)(CitadelSpanking.StoolTop - 40), -220 },
        _ => null,
    };

    // (never drawn: the least a body may be, a small cube at the origin)
    private static Body BuildStop(byte[] header)
    {
        var m = new CarMesh("a stop", new[] { -1 });
        HotelKit.HardBox(m, new Vector3(0, 10, 0), new Vector3(20, 20, 20), new Finish(3 * 16 + 2, 1f));
        return m.ToBody(header);
    }
}

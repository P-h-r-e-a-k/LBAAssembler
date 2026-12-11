using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's stops (210-229): boxes with nothing drawn, placed INVISIBLE (BallroomRoom.Kind.Stop), where a drawn body's own box can't
// stop Twinsen at what it shows (the user, 2026-12-10: "There's also an issue where a lot of items don't have colission"). The walls'
// dressing is drawn into the background, its boxes behind the wall so that it sorts behind whoever stands before it (BallroomProps.Walls.cs):
// what of it stands out into the room -- the doorcase's columns, the windows' drapes at his height, the pilasters' plinths, the pier glasses'
// frames, the bandstand's curtain -- is a stop each. The musicians' chairs and stands are one body each, their boxes under the bandstand's
// top so that they're drawn before the musicians: a stop at each chair (the piano's bench its own) and at each stand but the harp's, every
// musician still in reach to talk to (BallroomRoom.People: 1,300), the way up kept. An invisible actor is never drawn nor sorted (AffScene
// skips it before TreeInsert), so the order the room is drawn in is as it was; CheckObjCol stops him at its box all the same. Each is
// placed on what it stops him at, its box in the room's axes (never turned).
internal static partial class BallroomProps
{
    public const int StopPilasterNorth = 210, StopPilasterWest = 211, StopDrapeNorth = 212, StopDrapeWest = 213, StopDoorColumn = 214,
        StopPierGlassNorth = 215, StopPierGlassWest = 216, StopBandCurtain = 217, StopBandChair = 218, StopPianoBench = 219, StopMusicStand = 220;

    // (a window's drapes at his height: drawn back to the tie-backs, x 1,004-1,316 from its middle at his feet, swelling in to 520 at his
    // head -- zvcheck had him 269 into them; the drape's middle this far from the window's)
    private const int DrapeMid = 918, DrapeHalf = 398, DrapeOut = 270;
    // (the doorcase's columns on their pedestals, either side of the doors' gap, 447 out from the wall)
    private const int ColumnMid = 826, ColumnHalf = 324, ColumnOut = 447;
    // (a pier glass's frame and console at his shoulders, 120 out; a pilaster's plinth, 132 out)
    private const int GlassHalf = 590, GlassOut = 120, PilasterPlinthHalf = 232, PilasterPlinthOut = 132;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> StopBodies => new (int, string, Func<byte[], Body>)[]
    {
        (StopPilasterNorth, "a stop at a pilaster's plinth, the north wall", BuildStop),
        (StopPilasterWest, "a stop at a pilaster's plinth, the west wall", BuildStop),
        (StopDrapeNorth, "a stop at a window's drape, the north wall", BuildStop),
        (StopDrapeWest, "a stop at a window's drape, the west wall", BuildStop),
        (StopDoorColumn, "a stop at a column of the doorcase", BuildStop),
        (StopPierGlassNorth, "a stop at a pier glass, the north wall", BuildStop),
        (StopPierGlassWest, "a stop at a pier glass, the west wall", BuildStop),
        (StopBandCurtain, "a stop at the bandstand's curtain", BuildStop),
        (StopBandChair, "a stop at a musician's chair", BuildStop),
        (StopPianoBench, "a stop at the piano's bench", BuildStop),
        (StopMusicStand, "a stop at a music stand", BuildStop),
    };

    private static short[]? StopBox(int generic) => generic switch
    {
        // (the north wall's from its face, +z; the west wall's from its face, +x)
        StopPilasterNorth => new short[] { -PilasterPlinthHalf, 0, 0, PilasterPlinthHalf, 2000, PilasterPlinthOut },
        StopPilasterWest => new short[] { 0, 0, -PilasterPlinthHalf, PilasterPlinthOut, 2000, PilasterPlinthHalf },
        StopDrapeNorth => new short[] { -DrapeHalf, 0, 0, DrapeHalf, 2000, DrapeOut },
        StopDrapeWest => new short[] { 0, 0, -DrapeHalf, DrapeOut, 2000, DrapeHalf },
        StopDoorColumn => new short[] { -ColumnHalf, 0, 0, ColumnHalf, 2000, ColumnOut },
        StopPierGlassNorth => new short[] { -GlassHalf, 0, 0, GlassHalf, 2000, GlassOut },
        StopPierGlassWest => new short[] { 0, 0, -GlassHalf, GlassOut, 2000, GlassHalf },
        // (the curtain along the bandstand's back, from the floor under it to over his head on the bandstand: 190 out)
        StopBandCurtain => new short[] { 0, 0, BandCurtainFrom - BandCurtainZ, 190, 3300, BandCurtainTo - BandCurtainZ },
        // (on the bandstand's top: a chair round its legs and its back, turned whichever way; the bench across the pianist, who faces east;
        // a stand round its tripod and its desk)
        StopBandChair => new short[] { -260, 0, -260, 260, 1200, 260 },
        StopPianoBench => new short[] { -210, 0, -360, 210, 1200, 360 },
        StopMusicStand => new short[] { -200, 0, -200, 200, 1300, 200 },
        _ => null,
    };

    // The stops placed: on the walls' pieces (BallroomProps.Walls.cs's places), on the bandstand's chairs and stands (BallroomProps.Band.cs)
    internal static IEnumerable<BallroomRoom.Placement> StopPlacements()
    {
        BallroomRoom.Placement North(int generic, int x) => new(Kind.Stop, generic, x, FloorY, NorthFace);
        BallroomRoom.Placement West(int generic, int z) => new(Kind.Stop, generic, WestFace, FloorY, z);
        foreach (var x in NorthPilasterXs) yield return North(StopPilasterNorth, x);
        foreach (var z in WestPilasterZs) yield return West(StopPilasterWest, z);
        foreach (var x in new[] { 6144, 12288, 18432, 24576 })
        {
            yield return North(StopDrapeNorth, x - DrapeMid);
            yield return North(StopDrapeNorth, x + DrapeMid);
        }
        yield return West(StopDrapeWest, WestWindowZ - DrapeMid);
        yield return West(StopDrapeWest, WestWindowZ + DrapeMid);
        yield return North(StopDoorColumn, DoorX - ColumnMid);
        yield return North(StopDoorColumn, DoorX + ColumnMid);
        yield return North(StopPierGlassNorth, 9216);
        yield return North(StopPierGlassNorth, 21504);
        yield return West(StopPierGlassWest, WestMirrorZ);
        yield return West(StopBandCurtain, BandCurtainZ);
        // (but the flautist's chair, at the back row's south end: the one place Twinsen has him in reach and no one before him in the
        // actors' order -- the first in reach answers, BallroomRoom.People.cs TalkTurnVar -- is behind him by the curtain, over his chair's
        // back; with its stop one of the violinists before him, the Franco or the Rabbibunny, answers wherever he is in reach)
        foreach (var s in Seated.Where(s => s.What != Instrument.Flute))
            yield return new(Kind.Stop, s.What == Instrument.Piano ? StopPianoBench : StopBandChair, s.X, BandTop, s.Z);
        // (but the harp's stand, to the harpist's left past the harp: its stop would close the last way behind the back row, between the
        // Rabbibunny's chair and the harp, and leave the flautist out of reach -- zvcheck --routes: 1,513 from him, 535 without it -- and
        // with the flautist's chair open, the Franco's and the Rabbibunny's violins nowhere to be talked to without someone before them in reach)
        foreach (var s in WithStands.Where(s => s.What != Instrument.Harp))
        {
            var at = StandAt(s);
            yield return new(Kind.Stop, StopMusicStand, BandOrigin.X + (int)MathF.Round(at.X), BandTop, BandOrigin.Z + (int)MathF.Round(at.Z));
        }
    }

    // (never drawn: the least a body may be, a small cube at the origin)
    private static Body BuildStop(byte[] header)
    {
        var m = Mesh("a stop");
        HotelKit.HardBox(m, new Vector3(0, 10, 0), new Vector3(20, 20, 20), Gilt);
        return m.ToBody(header);
    }
}

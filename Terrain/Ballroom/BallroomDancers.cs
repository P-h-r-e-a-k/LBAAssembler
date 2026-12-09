namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's people (BallroomRoom): the dancing couples of both worlds -- Twinsun's Quetches, Grobos, Rabbibunnies, Spheros; Zeelich's
// Francos, Sups, Mosquibees, Wannies -- dressed for a ball, the orchestra on the bandstand, the master of ceremonies at the doors, the
// guests round the floor and the waiters. Install makes their bodies and animations (the game's own bodies of each kind, dressed: tail coats,
// ball gowns) and says who is who; BallroomRoom places them (the couples carried round the floor by the engine: dance_couple=, each partner an
// actor of its own at the couple's middle, its animation drawing it HoldReach out on its own side, facing its partner).
internal static partial class BallroomDancers
{
    // An actor's look: its entity, its body (the entity's body number), its animation (the entity's animation number)
    public sealed record Dancer(int Entity, int Body, int Anim);
    // A couple: who leads, who follows, the line they answer Action with, how far each stands from the couple's middle (0: the room's
    // HoldReach) -- the engine places each partner that far out, facing the other
    public sealed record Couple(Dancer Leader, Dancer Follower, BallroomRoom.BallLine Line, int Hold = 0);
    // Someone placed: who, the line they answer with, where (units; y their feet's) and facing (0 south, 1024 east, 2048 north, 3072 west)
    public sealed record Person(Dancer Who, BallroomRoom.BallLine Line, int X, int Y, int Z, int Beta);
    // What Install made: its log, the couples, the musicians (one for each of BallroomRoom.BandSeats, in its order; null: none there), the
    // people standing or sitting round the room
    public sealed record Made(List<string> Log, Couple[] Couples, Dancer?[] Musicians, Person[] People);

    // A placeholder (the dancers' maker's to make): two couples of the game's Francos as they stand, a master of ceremonies
    public static Made Install(string gameDirectory)
    {
        var log = new List<string> { "The ballroom's people: placeholders (two couples of the game's Francos)" };
        var couples = new[]
        {
            new Couple(new Dancer(194, 0, 0), new Dancer(189, 0, 0), BallroomRoom.BallLine.DancerA),
            new Couple(new Dancer(127, 0, 0), new Dancer(126, 0, 0), BallroomRoom.BallLine.DancerB),
        };
        var musicians = new Dancer?[BallroomRoom.BandSeats.Length];
        var people = new[]
        {
            new Person(new Dancer(163, 0, 0), BallroomRoom.BallLine.Mc, BallroomRoom.DoorX - 1400, BallroomRoom.FloorY, BallroomRoom.NorthFace + 1300, 1024),
        };
        return new Made(log, couples, musicians, people);
    }
}

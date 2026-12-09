namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's places that both its furniture (BallroomProps, placed by BallroomRoom.Props.cs) and its people (BallroomDancers) go by:
//   - the musicians' places on the bandstand (BandSeats): BallroomProps furnishes each -- a chair (its seat SeatTop over the bandstand's
//     top) and a music stand before it, the harp beside the harpist, the piano and its bench at the pianist's, the podium under the
//     conductor -- and BallroomDancers seats a musician of its own in each, in this order;
//   - the guests' places round the room (GuestSpots): a seat (a settee's or a gilt chair's, its top SeatTop over the floor) where Sitting,
//     else a place to stand; BallroomProps puts the seat, BallroomDancers the guest.
// The places' values are the props' modeller's to move (keeping the order, the count and the instruments; the guests' spots may be added to,
// keeping the first ones' names); their names are what the people's maker goes by.
internal static partial class BallroomRoom
{
    // a seat's top over the floor (a chair's, a settee's, the musicians' chairs over the bandstand's top), the conductor's podium's top over
    // the bandstand's
    public const int SeatTop = 420, PodiumTop = 220;

    // ---- the musicians' places on the bandstand: the conductor on his podium at its front's middle (the balustrade's opening behind him)
    // facing west, his back to the floor; the orchestra in two arcs round him facing him -- the strings near (the violins on his left,
    // south; the viola and the cello on his right), the third violin, the flute, the clarinet and the double bass (standing) beyond them;
    // the harp at the south end turned to him, the piano at the north end, its pianist facing east along it
    public static readonly (int X, int Z) Podium = (BandArea.Right - 600, BandArea.MidZ);
    public enum Instrument { Conductor, Violin, Viola, Cello, DoubleBass, Harp, Flute, Clarinet, Piano, Horn }
    public sealed record Seat(Instrument What, int X, int Z, int Beta);
    public static Seat[] BandSeats => new Seat[]
    {
        new(Instrument.Conductor, Podium.X, Podium.Z, 3072),
        Arc(Instrument.Violin, 1300, 58),
        Arc(Instrument.Violin, 1300, 20),
        Arc(Instrument.Violin, 2350, 40),
        Arc(Instrument.Viola, 1300, -20),
        Arc(Instrument.Cello, 1300, -58),
        Arc(Instrument.Flute, 2350, 12),
        Arc(Instrument.Clarinet, 2350, -12),
        Arc(Instrument.DoubleBass, 2350, -40),
        Facing(Instrument.Harp, BandArea.Right - 1350, BandArea.MidZ + 2950),
        new(Instrument.Piano, BandArea.Left + 900, BandArea.MidZ - 3350, 1024),
    };
    // (a place `reach` from the conductor, `degrees` round from straight before him -- west -- towards the south; facing him)
    private static Seat Arc(Instrument what, int reach, int degrees)
    {
        var a = degrees * Math.PI / 180;
        return Facing(what, Podium.X - (int)Math.Round(reach * Math.Cos(a)), Podium.Z + (int)Math.Round(reach * Math.Sin(a)));
    }
    private static Seat Facing(Instrument what, int x, int z)
        => new(what, x, z, ((int)Math.Round(Math.Atan2(Podium.X - x, Podium.Z - z) * 2048 / Math.PI) + 4096) % 4096);
    // (who stands: the conductor on his podium, the double bass player; the rest sit)
    public static bool Stands(Instrument i) => i is Instrument.Conductor or Instrument.DoubleBass;
    // the feet's height of whoever is at a seat (the conductor's on his podium)
    public static int FeetAt(Seat s) => BandTop + (s.What == Instrument.Conductor ? PodiumTop : 0);

    // ---- the guests' places round the room: a name, where (units), facing (0 south, 1024 east, 2048 north, 3072 west), sitting or standing
    // (a seat there, its top SeatTop over the floor)
    public sealed record Spot(string Name, int X, int Z, int Beta, bool Sitting);
    public static Spot[] GuestSpots => new Spot[]
    {
        // the settees along the north wall, west of the doors (under its west window, 6,144, and its pier glass, 9,216), facing south over the
        // floor: two to a settee, either side of its middle, on its seat's middle
        new("north settee A left", 6144 - 450, NorthFace + 430, 0, true),
        new("north settee A right", 6144 + 450, NorthFace + 430, 0, true),
        new("north settee B left", 9216 - 450, NorthFace + 430, 0, true),
        new("north settee B right", 9216 + 450, NorthFace + 430, 0, true),
        // by the refreshment table (along the north wall east of the doors): someone with a glass, the waiter behind it
        new("refreshments guest", 20800, NorthFace + 1900, 2048 + 300, false),
        new("refreshments waiter", 22600, NorthFace + 500, 0, false),
        // the master of ceremonies by the doors, facing whoever comes in
        new("master of ceremonies", DoorX - 1500, NorthFace + 1100, 1024 - 200, false),
        // the settees along the west wall, either side of the bandstand (under its window, 8,092, and its pier glass, 20,580), facing east
        new("west settee north", WestFace + 430, 8092 - 450, 1024, true),
        new("west settee south", WestFace + 430, 20580 + 450, 1024, true),
        // gilt chairs along the east side (the camera's side: low), facing west over the floor
        new("east chair 1", EastEdge - 800, 9200, 3072, true),
        new("east chair 2", EastEdge - 800, 13300, 3072, true),
        new("east chair 3", EastEdge - 800, 17400, 3072, true),
        // gilt chairs along the south side (the camera's side: low), facing north over the floor
        new("south chair 1", 10200, SouthEdge - 800, 2048, true),
        new("south chair 2", 16400, SouthEdge - 800, 2048, true),
        new("south chair 3", 21500, SouthEdge - 800, 2048, true),
        // standing about: watching the dancing by the floor's corners
        new("standing south-west", DanceFloor.Left - 700, DanceFloor.Front + 500, 2048 - 400, false),
        new("standing north-east", DanceFloor.Right + 700, DanceFloor.Back - 400, 3072 - 300, false),
    };
}

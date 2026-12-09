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

    // ---- the musicians' places on the bandstand, facing east, the conductor on the podium at the bandstand's front facing west, his back
    // to the floor
    public enum Instrument { Conductor, Violin, Viola, Cello, DoubleBass, Harp, Flute, Clarinet, Piano }
    public sealed record Seat(Instrument What, int X, int Z, int Beta);
    public static Seat[] BandSeats => new Seat[]
    {
        new(Instrument.Conductor, BandArea.Right - 300, BandArea.MidZ, 3072),
        new(Instrument.Violin, BandArea.Right - 1300, BandArea.MidZ - 1900, 1024 - 160),
        new(Instrument.Violin, BandArea.Right - 1500, BandArea.MidZ - 900, 1024 - 80),
        new(Instrument.Violin, BandArea.Right - 2500, BandArea.MidZ - 2400, 1024 - 200),
        new(Instrument.Viola, BandArea.Right - 1500, BandArea.MidZ + 900, 1024 + 80),
        new(Instrument.Cello, BandArea.Right - 1300, BandArea.MidZ + 1900, 1024 + 160),
        new(Instrument.Flute, BandArea.Right - 2700, BandArea.MidZ - 500, 1024),
        new(Instrument.Clarinet, BandArea.Right - 2700, BandArea.MidZ + 500, 1024),
        new(Instrument.DoubleBass, BandArea.Right - 2500, BandArea.MidZ + 2500, 1024 + 200),
        new(Instrument.Harp, BandArea.Left + 900, BandArea.MidZ - 3200, 1024 + 120),
        new(Instrument.Piano, BandArea.Left + 1300, BandArea.MidZ + 3300, 1024 - 120),
    };
    // (who stands: the conductor on his podium, the double bass player; the rest sit)
    public static bool Stands(Instrument i) => i is Instrument.Conductor or Instrument.DoubleBass;
    // the feet's height of whoever is at a seat (the conductor's on his podium)
    public static int FeetAt(Seat s) => BandTop + (s.What == Instrument.Conductor ? PodiumTop : 0);

    // ---- the guests' places round the room: a name, where (units), facing (0 south, 1024 east, 2048 north, 3072 west), sitting or standing
    // (a seat there, its top SeatTop over the floor)
    public sealed record Spot(string Name, int X, int Z, int Beta, bool Sitting);
    public static Spot[] GuestSpots => new Spot[]
    {
        // the settees along the north wall, west of the doors, facing south over the floor
        new("north settee A left", 4900, NorthFace + 650, 0, true),
        new("north settee A right", 5800, NorthFace + 650, 0, true),
        new("north settee B left", 8900, NorthFace + 650, 0, true),
        new("north settee B right", 9800, NorthFace + 650, 0, true),
        // by the refreshment table (along the north wall east of the doors): someone with a glass, the waiter behind it
        new("refreshments guest", 20800, NorthFace + 1900, 2048 + 300, false),
        new("refreshments waiter", 22600, NorthFace + 500, 0, false),
        // the master of ceremonies by the doors, facing whoever comes in
        new("master of ceremonies", DoorX - 1500, NorthFace + 1100, 1024 - 200, false),
        // the settees along the west wall, either side of the bandstand, facing east
        new("west settee north", WestFace + 650, 7200, 1024, true),
        new("west settee south", WestFace + 650, 20800, 1024, true),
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

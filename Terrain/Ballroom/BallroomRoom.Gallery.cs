namespace LBAAssembler.Terrain.Ballroom;

// The musicians' gallery: a balcony high on the north wall over the doors (a minstrels' gallery, where a ball's hall has one), out of
// reach, its horn players standing at its balustrade looking down on the floor -- the waltz's horns (BallroomMusic) are theirs.
//   - BallroomProps builds and furnishes it (its floor's top at GalleryFloorY, its music stands before the GallerySeats);
//   - BallroomDancers makes a horn player for each of the GallerySeats, standing, in this order; BallroomRoom.People places them, their
//     feet at GalleryFloorY.
// The values are the props' modeller's to move (keeping the count and the instruments); the names are what the people's maker goes by.
internal static partial class BallroomRoom
{
    // the gallery floor's top (units, as FloorY is the room's)
    public const int GalleryFloorY = FloorY + 2816;

    // the horn players' places on the gallery, facing south over the floor
    public static Seat[] GallerySeats => new Seat[]
    {
        new(Instrument.Horn, DoorX - 700, NorthFace + 420, 0),
        new(Instrument.Horn, DoorX + 700, NorthFace + 420, 0),
    };
}

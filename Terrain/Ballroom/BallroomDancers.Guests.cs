using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain.Ballroom;

// The guests round the room and its staff, at BallroomRoom.GuestSpots: sitting on the settees and gilt chairs (their hips at the seat's
// top, their thighs along it, shins down), standing by the refreshments and the floor's corners; the master of ceremonies in livery by the
// doors with his staff, the waiter in tails behind the refreshment table with a tray of glasses. Both worlds' kinds.
internal static partial class BallroomDancers
{
    // Someone at one of the guests' spots (by its name), the line they answer with
    public sealed record Guest(Who Who, string Spot, BallroomRoom.BallLine Line);

    public static readonly Guest[] Guests =
    {
        new(new("an old Sup lady in plum", 263, Gown(Plum, sleeves: true), Holds: Held.Fan), "north settee A left", BallroomRoom.BallLine.GuestD),
        new(new("a Wannie grandmother in wine", 329, Gown(Wine, barefoot: true)), "north settee A right", BallroomRoom.BallLine.GuestC),
        new(new("a Grobo in tails", 54, Tails(barefoot: true)), "north settee B left", BallroomRoom.BallLine.GuestA),
        new(new("a Quetch in silver", 229, Gown(Silver), Holds: Held.Fan), "north settee B right", BallroomRoom.BallLine.GuestD),
        new(new("a Rabbibunny in tails with a glass", 56, Tails(), Holds: Held.Glass), "refreshments guest", BallroomRoom.BallLine.GuestA),
        new(new("the waiter, a Franco", 186, Tails() with { Gloves = ShirtWhite }, Holds: Held.Tray), "refreshments waiter", BallroomRoom.BallLine.Waiter),
        new(new("the master of ceremonies, a Sup", 84, new Look(Dress.Livery, Crimson, Gloves: ShirtWhite), Holds: Held.Staff), "master of ceremonies", BallroomRoom.BallLine.Mc),
        new(new("a Quetch in tails", 37, Tails()), "west settee north", BallroomRoom.BallLine.GuestA),
        new(new("a Franco lady in peach", 428, Gown(Peach)), "west settee south", BallroomRoom.BallLine.GuestD),
        new(new("a Sphero in tails", 127, Tails(noShirt: true)), "east chair 1", BallroomRoom.BallLine.GuestC),
        new(new("a Mosquibee in tails", 318, Tails(barefoot: true)), "east chair 2", BallroomRoom.BallLine.GuestB),
        new(new("a Quetch in tails", 61, Tails()), "east chair 3", BallroomRoom.BallLine.GuestC),
        new(new("a Franco lady in lilac", 447, Gown(Lilac)), "south chair 1", BallroomRoom.BallLine.GuestC),
        new(new("a Sup in tails", 412, Tails()), "south chair 2", BallroomRoom.BallLine.GuestB),
        new(new("a Grobo lady in rose", 104, Gown(Rose, barefoot: true)), "south chair 3", BallroomRoom.BallLine.GuestD),
        new(new("a Mosquibee in tails", 396, Tails(barefoot: true)), "standing south-west", BallroomRoom.BallLine.GuestB),
        new(new("a Franco in tails with a glass", 424, Tails()), "standing north-east", BallroomRoom.BallLine.GuestB),
    };

    internal static BallroomRoom.Spot SpotOf(Guest g) => BallroomRoom.GuestSpots.FirstOrDefault(s => s.Name == g.Spot) ?? throw new InvalidDataException($"no guests' spot '{g.Spot}'");

    internal static (byte[] Body, CharacterAnim Anim) MakeGuest(HqrArchive bodies, Guest g)
    {
        var (p, r, _) = Source(bodies.Read(g.Who.Source), g.Who);
        var body = Body(bodies.Read(g.Who.Source), g.Who);
        return (body, CharacterAnim.Still(p.Bones.Count, 0, g.Who.Name));
    }

    // Where the guest's actor goes: its spot, its feet on the floor
    private static Person Place(Dancer d, Guest g)
    {
        var s = SpotOf(g);
        return new Person(d, g.Line, s.X, BallroomRoom.FloorY, s.Z, s.Beta);
    }
}

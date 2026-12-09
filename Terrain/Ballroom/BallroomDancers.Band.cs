using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain.Ballroom;

// The orchestra on the bandstand (BallroomRoom.BandSeats, in its order): the conductor on his podium, three violins and a viola, a cello, a
// flute and a clarinet, the double bass standing, the harpist at the harp and the pianist at the piano -- both worlds' kinds, in concert
// dress (the men in tails, the women in black gowns with sleeves).
internal static partial class BallroomDancers
{
    private static Look Concert() => Gown(Black, sleeves: true);

    // One for each of BandSeats, in its order
    public static readonly Who[] Band =
    {
        new("the conductor, a Sup", 46, Tails()),
        new("a violinist, a Quetch", 180, Tails()),
        new("a violinist, a Franco", 187, Tails()),
        new("a violinist, a Rabbibunny", 133, Tails()),
        new("the violist, a Sup", 85, Tails()),
        new("the cellist, a Grobo", 128, Tails(barefoot: true)),
        new("the flautist, a Rabbibunny", 199, Concert()),
        new("the clarinettist, a Wannie", 324, Tails(barefoot: true)),
        new("the double bass player, a Franco", 445, Tails()),
        new("the harpist, a Quetch", 172, Concert()),
        new("the pianist, a Sphero", 42, Tails(noShirt: true)),
    };

    internal static (byte[] Body, CharacterAnim Anim) MakeMusician(HqrArchive bodies, Who who, BallroomRoom.Instrument what)
    {
        var (p, r, _) = Source(bodies.Read(who.Source), who);
        var body = Body(bodies.Read(who.Source), who);
        return (body, CharacterAnim.Still(p.Bones.Count, 0, who.Name));
    }
}

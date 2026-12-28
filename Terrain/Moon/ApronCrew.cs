using System.IO;
using LBAAssembler.Characters;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// The Moon's crew outside as an entity of the game's: every body (ApronSuit) with its box, every animation (ApronMoves).
internal static class ApronCrew
{
    private const int HeaderDonor = ApronSuit.SuitBody;
    // (a person's box: the suit's own, however much he carries -- a barrow or a crank in it would have made it a square the size of a car)
    private static readonly short[] PersonBox = { -300, 0, -300, 300, 1530, 300 };

    internal static IEnumerable<(int Generic, string Name, Body Body, List<CharacterAnim> Anims)> Everyone(string gameDirectory)
    {
        var bodies = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(gameDirectory, "ANIM.HQR"));
        var suit = bodies.Read(ApronSuit.SuitBody);
        var header = Body.Read(bodies.Read(HeaderDonor), 2).Header;
        foreach (var (who, name) in Names)
        {
            var body = ApronSuit.Build(suit, header, who);
            yield return (who, name, body, ApronMoves.For(who, body, anims.Read));
        }
    }
    private static readonly (int Who, string Name)[] Names =
    {
        (ApronSuit.Marshal, "the apron marshal and her wands"), (ApronSuit.Loader, "a loader"), (ApronSuit.LoaderCrate, "a loader with a crate"),
        (ApronSuit.FuelHand, "the fuel hand"), (ApronSuit.Barrow, "the baggage driver and his barrow"), (ApronSuit.Driver, "the baggage driver"),
        (ApronSuit.LampLit, "the lamp man, his match lit"), (ApronSuit.LampPole, "the lamp man"), (ApronSuit.Surveyor, "the surveyor"),
        (ApronSuit.Mechanic, "the rover mechanic"), (ApronSuit.Runner, "the runner"), (ApronSuit.Keeper, "the X door's keeper at his crank"),
        (ApronSuit.Sweeper, "the sweeper"), (ApronSuit.PitCrew, "HAL's pit mechanic"), (ApronSuit.Electrician, "the lights' electrician"),
    };

    // (the entity in a folder this was built into, -1 in another: nothing written)
    public static int Find(string gameDirectory) => Everyone(gameDirectory).First() is var p ? ApronEntity.Find(gameDirectory, new ApronEntity.Look(p.Generic, p.Name, p.Body, PersonBox)) : -1;
    private static int entity = -1;
    private static string? madeIn;
    public static List<string> Log { get; private set; } = new();
    public static int Entity(string gameDirectory)
    {
        if (madeIn == gameDirectory) return entity;
        var all = Everyone(gameDirectory).ToList();
        // (an animation more than one of them plays -- the stand, the walk -- once)
        var anims = all.SelectMany(p => p.Anims).GroupBy(a => a.Generic).OrderBy(g => g.Key).Select(g => (g.First(), ApronMoves.AnimBones)).ToList();
        (entity, Log) = ApronEntity.Install(gameDirectory, "the Moon's crew outside", all.Select(p => new ApronEntity.Look(p.Generic, p.Name, p.Body, PersonBox)).ToList(), anims);
        madeIn = gameDirectory;
        return entity;
    }
}

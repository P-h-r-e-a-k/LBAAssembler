namespace LBAAssembler.Terrain.Heaven;

// God, sat on his throne at the head of the cloud's golden path (HeavenIsland): who he is (an entity, its body and animation), and where he
// sits -- X and Z in the cube's cells, Y in units (his origin: the ground under him, as an actor's is) -- facing south down the path.
// (A STUB until he is modelled: the Elevator Platform's monkey monster stands in.)
internal static class HeavenGod
{
    public sealed record Made(List<string> Log, int Entity, int Body, int Anim, double X, int Y, double Z);

    public static Made Install(string gameDirectory) =>
        new(new List<string> { "God: a stand-in (the monkey monster) until he is modelled" }, 275, 0, 0, HeavenDesign.Throne.X, (int)HeavenDesign.Floor, HeavenDesign.Throne.Z + 1);
}

using System.Numerics;
using static LBAAssembler.Terrain.ArcadeSprites;

namespace LBAAssembler.Terrain;

// The mine game's sprites (MINE.SPR, "Burrow Bound"): a wannie miner (Wannie guy #1: BODY.HQR 323, entity 223) crossing the Wannies' mine
// home to his family -- his walk (ANIM.HQR 1491) seen from behind, in front and from each side, his standing (1489) and his leap (1496) for
// the burrow, flattened when a wagon runs him over; the mine train (BODY.HQR 347 the engine with a wannie driving it, 348 a wagon, 349 a
// wagon of stones) side on; the standing stones in the lava (316, 317); the family in the burrows (the grandma 329, the old wannie 386,
// Wannie guy #2 324, the wannie child 327, the child who catches fireflies 331, the child with the red ball 328); the child's red ball
// (354) and the wannie's glove (355); the miner, the grandma, the child and the engine large for the title. Wannies are dark-furred: the miner's fur (ramp 13)
// is lifted four steps so he reads on the mine's floors. The lava, the rafts, the slabs, the rails, the rock, the fireflies and the lava's
// fireballs are drawn by the game itself (MINE.CPP).
internal static class ArcadeSpritesMine
{
    private const int Miner = 323, Walk = 1491, Stand = 1489, Leap = 1496;

    // one ramp's colours lifted some steps towards its lightest
    private static Func<int, int> Lift(int ramp, int by) => i => (i >> 4) == ramp ? (ramp << 4) | Math.Min(15, (i & 15) + by) : i;
    private static readonly Func<int, int> Fur = Lift(13, 4);

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("MINE.SPR", "MINE", new[]
        {
            new Group("hero", 28, 28, new[] { ("up", 180f), ("down", 0f), ("left", -90f), ("right", 90f) }
                .SelectMany(d => new[] { 0, 2, 4, 6 }.Select((k, n) => new Frame($"{d.Item1}{n}", Body(Miner), Yaw: d.Item2, Pitch: 35, Anim: Walk, Key: k, Recolour: Fur))).ToArray()),
            new Group("squash", 28, 20, new[] { new Frame("flat", Body(Miner), Pitch: 70, Recolour: Fur, Shape: _ => v => new Vector3(v.X * 1.4f, v.Y * 0.3f, v.Z * 1.4f)) }, Fill: 0.95f),
            new Group("icon", 10, 11, new[] { new Frame("life", Body(Miner), Yaw: 20, Pitch: 20, Recolour: Fur) }),
            new Group("wagon", 40, 24, new[] { ("engine", 347), ("empty", 348), ("stones", 349) }.Select(b => new Frame(b.Item1, Body(b.Item2), Yaw: 90, Pitch: 40)).ToArray()),
            new Group("stone", 22, 20, new[] { ("tall", 316), ("round", 317) }.Select(b => new Frame(b.Item1, Body(b.Item2), Pitch: 60)).ToArray()),
            new Group("family", 22, 28, new[] { ("grandma", 329), ("old", 386), ("dad", 324), ("child", 327), ("fireflies", 331), ("ball", 328) }
                .Select(b => new Frame(b.Item1, Body(b.Item2), Yaw: 0, Pitch: 15))
                .Concat(new[]
                {
                    new Frame("miner", Body(Miner), Yaw: 0, Pitch: 15, Anim: Stand, Key: 0, Recolour: Fur),
                    new Frame("cheer", Body(Miner), Yaw: 0, Pitch: 15, Anim: Leap, Key: 4, Recolour: Fur),
                }).ToArray()),
            new Group("ball", 8, 8, new[] { new Frame("red", Body(354), Pitch: 30) }),
            new Group("glove", 14, 14, new[] { new Frame("item", Body(355), Yaw: 30, Pitch: 30) }),
            new Group("big", 56, 64, new[]
            {
                new Frame("miner", Body(Miner), Yaw: 65, Pitch: 10, Anim: Stand, Key: 0, Recolour: Lift(13, 3)),
                new Frame("grandma", Body(329), Yaw: -35, Pitch: 10),
                new Frame("child", Body(327), Yaw: -35, Pitch: 10),
            }),
            new Group("bigengine", 96, 56, new[] { new Frame("side", Body(347), Yaw: 65, Pitch: 22) }),
        }),
    };
}

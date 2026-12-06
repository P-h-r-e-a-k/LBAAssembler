using static LBAAssembler.Terrain.ArcadeSprites;

namespace LBAAssembler.Terrain;

// The whack game's sprites (WACK.SPR, "Wack-a-Wannie"): the wannies who pop up out of the whack machine's nine burrows, each drawn whole
// (the game hides the lower body behind its burrow's lip), seen from a little above and a little to one side so the snout reads, at three
// sizes for the deck's three rows (the back row smallest) -- and the clover box. The cast:
//   the MINER: Wannie guy #3 in his dungarees (BODY.HQR 325, entity 223: his head and arms clear of his body, where Burrow Bound's
//     miner's robe hides them), standing (ANIM.HQR 1489), crouching as he ducks (1493);
//   the DIGGER: the wannie with the pick-axe (342, entity 233), the pick swung up over his shoulder (1553), crouching (1557);
//   the FOREMAN: the big round wannie (336, entity 228), standing tall, his paws on his belly (1542's first key: his snout and eyes
//     clear above it, where his other stances hunch his head into his shoulders), arms flung out when his hat flies (1542's fifth key);
//   the LAMP-BEARER: the wannie in the brown apron and the red glove (378, entity 265), his gloved hand up (1680) -- the lantern in it the
//     game's own -- and looking down, empty-handed, once he has dropped it (1677); seen a little more from the side than the others,
//     so his snout shows past his white cap;
//   the GRANDMA: the wannie grandma with her plate of tart (330, entity 223) held up high (1504), then without it (329) scolding: hands on
//     her hips (1503), then wagging her raised hand (1504's second and fourth keys);
//   the CLOVER BOX (220).
// The hard hats (the miner's red, the digger's green, the foreman's gold), the lantern and the tart's splat are painted by the game
// (WACK.CPP); so are the deck, the burrows, the mallet and the machine. Wannies are dark-furred: their fur (ramp 13) is lifted so they
// read on the deck's earth.
internal static class ArcadeSpritesWack
{
    private const int Miner = 325, Digger = 342, Foreman = 336, LampBearer = 378, GrandmaTart = 330, Grandma = 329, CloverBox = 220;
    private const float Yaw = 20, Pitch = 12;

    // one ramp's colours lifted some steps towards its lightest
    private static Func<int, int> Lift(int ramp, int by) => i => (i >> 4) == ramp ? (ramp << 4) | Math.Min(15, (i & 15) + by) : i;
    private static readonly Func<int, int> Fur = Lift(13, 3);

    // the deck's three rows, back to front
    private static readonly (string Name, float Scale)[] Rows = { ("b", 0.70f), ("m", 0.84f), ("f", 1.0f) };

    private static Frame Pose(string name, int body, int anim, int key, float yaw = Yaw) =>
        new(name, Body(body), Yaw: yaw, Pitch: Pitch, Anim: anim, Key: key, Recolour: Fur);

    private static IEnumerable<Group> Sized(string name, int w, int h, params Frame[] frames) =>
        Rows.Select(r => new Group($"{name}{r.Name}", (int)MathF.Round(w * r.Scale), (int)MathF.Round(h * r.Scale), frames));

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("WACK.SPR", "WACK",
        [
            .. Sized("miner", 56, 84, Pose("up", Miner, 1489, 0), Pose("duck", Miner, 1493, 0)),
            .. Sized("digger", 58, 96, Pose("up", Digger, 1553, 2), Pose("duck", Digger, 1556, 0)),
            .. Sized("foreman", 66, 92, Pose("up", Foreman, 1542, 0), Pose("wide", Foreman, 1542, 4)),
            .. Sized("lamp", 58, 96, Pose("up", LampBearer, 1680, 0, 40), Pose("drop", LampBearer, 1677, 0, 40)),
            .. Sized("grandma", 52, 84, Pose("up", GrandmaTart, 1504, 2), Pose("hips", Grandma, 1503, 0), Pose("waga", Grandma, 1504, 2),
                Pose("wagb", Grandma, 1504, 4)),
            .. Rows.Select(r => new Group($"clover{r.Name}", (int)MathF.Round(40 * r.Scale), (int)MathF.Round(40 * r.Scale),
                [new Frame("box", Body(CloverBox), Yaw: 30, Pitch: 22)])),
        ]),
    };
}

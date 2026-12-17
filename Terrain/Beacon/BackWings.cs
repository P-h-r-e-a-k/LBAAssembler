using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// Old Tock's wings on Twinsen's back on Beacon Head, once they are his (BeaconDesign.WingsMade): an entity of their own, three bodies --
// folded down his back on foot, spread in a glide, half down in a flap's beat -- and one actor of scene 408 the engine puts between his
// shoulder blades each frame, turned as he is and leaning with him in flight (RACEGLIDE.CPP glide_wings=<actor> <folded> <open> <flap>).
// ClockworkWings draws the pair with the wearer on its -z side; a character faces +z, so the pair is turned half round: the padded plate
// against his back, the drum's key behind him. The drum's middle is the body's origin.
internal static class BackWings
{
    private const string What = "Old Tock's wings on Twinsen's back";
    public const int Folded = 0, Open = 1, Flap = 2;
    // (an actor's armour that has everyone walk through it: RACEMOD.CPP RaceMod_NoCollide, RACE_WALK_OVER -- the pair is on him, not in his way)
    public const int WalkOver = 118;
    // (Twinsen's size: some 1,240 tall, the pair's open span some 1,420 at scale 1 -- a little smaller on his back)
    private const float Scale = 0.9f;

    private static Body Build(byte[] header, string name, float spread)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 2000 };
        ClockworkWings.Add(m, Vector3.Zero, spread, Scale);
        m.MoveFrom(0, v => new Vector3(-v.X, v.Y, -v.Z));
        return m.ToBody(header);
    }

    // (a small box about the drum, the same every way: the engine never turns a box with its actor, and the box is its sort box -- the
    // pair drawn as the drum lies, a little behind his middle)
    private static readonly short[] Box = { -200, -250, -200, 200, 250, 200 };
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (Folded, "Old Tock's wings on his back, folded", h => Build(h, "Old Tock's wings on his back, folded", 0f), Box),
        (Open, "Old Tock's wings on his back, spread", h => Build(h, "Old Tock's wings on his back, spread", 1f), Box),
        (Flap, "Old Tock's wings on his back, a flap's beat", h => Build(h, "Old Tock's wings on his back, a flap's beat", 0.45f), Box),
    };

    // The entity (made once a build; -1 with no BODY.HQR or RESS.HQR), its log line added
    public static int Install(string gameDirectory, List<string> log)
    {
        var (entity, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own);
        log.Add(line);
        return entity;
    }
}

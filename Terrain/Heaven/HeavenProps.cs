namespace LBAAssembler.Terrain.Heaven;

// The cloud's own bodies (HeavenIsland): the lift's top come up through the cloud, God's throne, the gates, the harp ... -- on an entity of
// the cloud's own (Citadel.CitadelProps.InstallOwn), placed by Placements. Each stands on the ground at its origin, its front towards +z
// (an actor's beta 0 looks along +z: south).
// (A STUB until the cloud is modelled: no bodies, nothing placed.)
internal static partial class HeavenProps
{
    private const string What = "the cloud over the Elevator Platform";

    // A thing placed: its body (the entity's generic number), where its origin stands (units, the scene's), facing; Invisible: a stop with
    // nothing drawn; Carrier: Twinsen may stand on its top; Tag: the one HeavenIsland's scripts name (LiftTag: the lift's cab)
    public sealed record Placement(int Generic, int X, int Y, int Z, int Beta = 0, bool Invisible = false, bool Carrier = false, string? Tag = null);

    // The lift's cab (tagged LiftTag): its track, LiftTrack -- label 0 stopped, label 1 its ride down out of sight, reaching label LiftDown
    // when it has gone (HeavenIsland then changes the scene to the platform's)
    public const string LiftTag = "lift";
    public const int LiftDown = 2;
    public const string LiftTrack = "label(0);\nstop();\nlabel(1);\nwait_nb_second(1);\nlabel(2);\nstop();\n";

    public static List<string> Install(string gameDirectory) => new() { $"{What}: no bodies of its own yet" };
    public static int Entity(string gameDirectory) => 0;
    public static IEnumerable<Placement> Placements() => Array.Empty<Placement>();
}

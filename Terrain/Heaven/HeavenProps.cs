using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Heaven;

// The cloud's own bodies (HeavenIsland): the lift's top come up through the cloud, God's throne, the pearly gates, the harp, his side
// table, loose puffs of cloud along the rim -- on an entity of the cloud's own (Citadel.CitadelProps.InstallOwn), placed by Placements.
// Each stands on the ground at its origin, its front towards +z (an actor's beta 0 looks along +z: south). Modelled round and bevelled
// (HotelKit: a hard face its own corners, a round thing sharing its points), in the cloud's palette's own ramps (HeavenPalette: Cloud,
// Gold, Pearl) -- but the platform's panel (PlatformPanel), which stands in the Elevator Platform's scene, in its palette: the brass
// and the greys every palette has. The stops (StopRun): boxes with nothing drawn along the rim, placed invisible -- the ground past
// the rim is a wall to a walker, not to a jump (sporty Twinsen jumped off it, 2026-12-12).
internal static partial class HeavenProps
{
    private const string What = "the cloud over the Elevator Platform";

    public const int LiftTop = 1, Throne = 2, GateWest = 3, GateEast = 4, Harp = 5, SideTable = 6, PuffA = 7, PuffB = 8, PuffC = 9, PlatformPanel = 10,
        StopRun = 200;
    // (the longest run of the rim's stops, in cells: a body each length, its box that long)
    private const int LongestRun = 30;
    private const short BoxTop = 900;

    // A thing placed: its body (the entity's generic number), where its origin stands (units, the scene's), facing; Invisible: a stop with
    // nothing drawn; Carrier: Twinsen may stand on its top; Tag: the one HeavenIsland's scripts name (LiftTag: the lift's cab)
    public sealed record Placement(int Generic, int X, int Y, int Z, int Beta = 0, bool Invisible = false, bool Carrier = false, string? Tag = null);

    // The lift's cab (tagged LiftTag): its track, LiftTrack -- label 0 stopped, label 1 its ride down, reaching label LiftDown when it
    // has gone (HeavenIsland then changes the scene to the platform's). (The cab stands: it doesn't sink into the cloud.)
    public const string LiftTag = "lift";
    public const int LiftDown = 2;
    public const string LiftTrack = "label(0);\nstop();\nlabel(1);\nwait_nb_second(1);\nlabel(2);\nstop();\n";

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies => new (int, string, Func<byte[], Body>)[]
    {
        (LiftTop, "the lift's top: a gold cab with a cage door, in a ring of cloud", BuildLift),
        (Throne, "God's throne: cloud and gold, a high blue back", BuildThrone),
        (GateWest, "the pearly gates: the west post and its leaf, open", h => BuildGate(h, -1)),
        (GateEast, "the pearly gates: the east post and its leaf, open", h => BuildGate(h, 1)),
        (Harp, "a golden harp on a puff of cloud", BuildHarp),
        (SideTable, "God's side table: his tea and his paper", BuildTable),
        (PuffA, "a puff of cloud", h => BuildPuff(h, 0)),
        (PuffB, "a puff of cloud, long", h => BuildPuff(h, 1)),
        (PuffC, "a puff of cloud, heaped", h => BuildPuff(h, 2)),
        (PlatformPanel, "the Elevator Platform's lift's panel: UP and DOWN", BuildPlatformPanel),
    }.Concat(Enumerable.Range(1, LongestRun).Select(n => (StopRun + n, $"a stop along the cloud's rim, {n} cell(s)", (Func<byte[], Body>)BuildStop)));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string> { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
        return log;
    }
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the scene's own axes (the engine never turns a box with its actor); null: the body's own extent
    public static short[]? Box(int generic) => generic switch
    {
        // (none higher than BoxTop: the camera, looking for its place behind him, is raised over any drawn actor's box it finds
        // itself in -- MAPTOOLS.CPP SearchCameraPos, from 950 over his feet up -- and with the cab's whole height behind him as he
        // stepped out, it looked straight down on him. His jump is 760 high.)
        // (the cab, not its ring of cloud: he wades through that)
        LiftTop => new short[] { -LiftHalf - 40, 0, -LiftHalf - 40, LiftHalf + 40, BoxTop, LiftHalf + 40 },
        Throne => new short[] { -520, 0, -430, 520, BoxTop, 400 },
        // (a gate's post and its leaf swung open to the north: placed at beta 0)
        GateWest => new short[] { -GatePost, 0, -GateLeafNorth, GateLeafIn, BoxTop, GatePost },
        GateEast => new short[] { -GateLeafIn, 0, -GateLeafNorth, GatePost, BoxTop, GatePost },
        Harp => new short[] { -200, 0, -200, 200, BoxTop, 200 },
        SideTable => new short[] { -210, 0, -210, 210, 700, 210 },
        PuffA or PuffB or PuffC => new short[] { -150, 0, -150, 150, 300, 150 },
        PlatformPanel => new short[] { -110, 0, -110, 110, BoxTop, 110 },
        > StopRun and <= StopRun + LongestRun => new short[] { 0, -400, 0, (short)((generic - StopRun) * 512), 3200, 512 },
        _ => null,
    };

    private static int U(double cells) => (int)Math.Round(cells * 512);

    public static IEnumerable<Placement> Placements()
    {
        var design = HeavenDesign.Build();
        var floor = (int)HeavenDesign.Floor;
        int Ground(double x, double z) => (int)Math.Round(design.At(x, z).Height);
        // the lift's top beside the path's foot, its door east onto it; the throne at its head, facing south
        yield return new(LiftTop, U(HeavenDesign.Lift.X), floor, U(HeavenDesign.Lift.Z), HeavenDesign.LiftBeta, Tag: LiftTag);
        yield return new(Throne, U(HeavenDesign.Throne.X), floor, U(HeavenDesign.Throne.Z));
        // the gates across the path, between them
        yield return new(GateWest, U(HeavenDesign.Gates.X) - GateApart, floor, U(HeavenDesign.Gates.Z));
        yield return new(GateEast, U(HeavenDesign.Gates.X) + GateApart, floor, U(HeavenDesign.Gates.Z));
        // the harp to the throne's west, his table at his left hand (the east)
        yield return new(Harp, U(HeavenDesign.Throne.X) - 1250, floor, U(HeavenDesign.Throne.Z) + 260, 500);
        yield return new(SideTable, U(HeavenDesign.Throne.X) + 800, floor, U(HeavenDesign.Throne.Z) + 240);
        // puffs of cloud along the rim, just past it (the stops are before them)
        const int Puffs = 13;
        for (var k = 0; k < Puffs; k++)
        {
            var angle = (k + 0.35 + 0.3 * Math.Sin(k * 2.4)) * Math.Tau / Puffs;
            var (x, z) = HeavenDesign.Rim(angle, 0.75 + 0.35 * Math.Sin(k * 1.7));
            yield return new(PuffA + k % 3, U(x), Ground(x, z) - 30, U(z), (k * 1337) % 4096);
        }
        // the stops: every cell past the rim that touches the top, in runs along x
        bool Past(int x, int z) => HeavenDesign.Blocked(x + 0.5, z + 0.5);
        bool Edge(int x, int z)
        {
            if (!Past(x, z)) return false;
            for (var a = -1; a <= 1; a++) for (var b = -1; b <= 1; b++) if (!Past(x + a, z + b)) return true;
            return false;
        }
        for (var z = 0; z < HeavenDesign.Size; z++)
            for (var x = 0; x < HeavenDesign.Size; x++)
            {
                if (!Edge(x, z)) continue;
                var n = 1;
                while (n < LongestRun && Edge(x + n, z)) n++;
                yield return new(StopRun + n, x * 512, floor, z * 512, Invisible: true);
                x += n - 1;
            }
    }

    // The throne's own shot: a camera zone before the throne -- the game's own kind (a scene's zone of type 1) -- on always: as Twinsen
    // comes up to God the view closes in on the two of them from the path, low, the sky behind the throne's back. (The island's
    // camera otherwise stays where it was until he walks out of its picture: God was a finger high, at the far end of it.)
    public static Scenes.SceneZoneModel ThroneCamera()
    {
        int x = U(HeavenDesign.Throne.X), z = U(HeavenDesign.Throne.Z), floor = (int)HeavenDesign.Floor;
        const int Alpha = 210, Beta = 0, Distance = 6400, OnAlways = 1 | 8;   // (the file's: on as the scene loads; whatever the "all cameras" setting)
        return new Scenes.SceneZoneModel
        {
            Type = 1, Num = 0, X0 = x - 1700, X1 = x + 1700, Y0 = floor - 600, Y1 = floor + 2400, Z0 = z - 200, Z1 = z + 2300,
            // (its target in the scene's cells -- x, the layer, z: his knees -- then the camera's angles and how far back it stands)
            Info = new[] { x / 512, floor / 256 + 3, (z + 500) / 512, Alpha, Beta, 0, Distance, OnAlways },
        };
    }

    // The platform's panel as an actor for the Elevator Platform's scene (RaceTrackStory.Heaven places it by the game's lift door):
    // the cloud's entity's body PlatformPanel at (x, y, z), its lamps' face turned `beta`; null when the entity isn't made
    public static Scenes.SceneActorModel? PlatformPanelActor(string gameDirectory, int x, int y, int z, int beta)
    {
        var entity = Entity(gameDirectory);
        if (entity < 0) return null;
        var a = Citadel.CitadelProps.Actor(PlatformPanel, x, y, z, beta);
        a.Entity = entity;
        return a;
    }

    // ---- the kit

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // The finishes (each base low enough on its ramp that the light's nine steps keep it there: colour % 16 + light * 9 <= 15)
    internal static readonly Finish CloudWhite = new(HeavenPalette.Cloud + 6, 1f), CloudDeep = new(HeavenPalette.Cloud + 4, 1f),
        Gilt = new(HeavenPalette.Gold + 5, 1f), GiltDeep = new(HeavenPalette.Gold + 3, 1f), GiltPale = new(HeavenPalette.Gold + 6, 1f),
        PearlWhite = new(HeavenPalette.Pearl + 6, 1f), PearlShade = new(HeavenPalette.Pearl + 4, 1f),
        Velvet = new(HeavenPalette.SkyBlue + 1, 0.8f), VelvetDeep = new(HeavenPalette.SkyBlue + 0, 0.8f), Carpet = new(4 * 16 + 2, 0.8f),
        // (every palette's: the platform's panel)
        Brass = new(6 * 16 + 5, 1f), BrassDeep = new(6 * 16 + 3, 1f), Iron = new(3 * 16 + 2, 0.8f), Paper = new(3 * 16 + 8, 0.75f);
    // (drawn as they are: the buttons' lamps, the paper's print, the strings)
    private const int LampGreen = 15 * 16 + 7, LampRed = 15 * 16 + 9, Print = 3 * 16 + 5, StringPale = HeavenPalette.Gold + 14, Tea = 1 * 16 + 10;

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = Body.RacingLimit };

    // A round lump: an ellipsoid of half sizes (rx, ry, rz) about c, its points shared (lit smoothly); `from`: the ring it starts at
    // (0 its bottom pole: more leaves its underside off -- a lump sat on the ground)
    private static void Blob(CarMesh m, Vector3 c, float rx, float ry, float rz, Finish f, int n = 8, int rings = 5, int from = 0, float turn = 0)
    {
        var profile = Enumerable.Range(from, rings - from + 1).Select(k =>
        {
            var t = MathF.PI * k / rings;
            return (k == 0 || k == rings ? 0f : MathF.Sin(t), ry * (1 - MathF.Cos(t)));
        }).ToArray();
        float cs = MathF.Cos(turn), sn = MathF.Sin(turn);
        HotelKit.Lathe(m, c - Y * ry, Y, (X * cs + Z * sn) * rx, (Z * cs - X * sn) * rz, profile, n, _ => f);
    }

    // A straight bar of four sides from a to b (a cage's bar, a gate's)
    private static void Bar(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 4)
    {
        var d = b - a;
        var len = d.Length();
        var axis = d / len;
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        HotelKit.Lathe(m, a, axis, u, Vector3.Cross(axis, u), new[] { (r, 0f), (r, len) }, n, _ => f, 0.5f);
    }

    // A tube bent along a path (FrancoFarm's: its rings shared, lit smoothly)
    private static void Tube(CarMesh m, Vector3[] path, float[] radii, int n, Finish f, float start = 0, float end = 0)
        => FrancoFarm.DairyAnt.Tube(m, 0, path, radii, n, _ => f.Colour, f.Light, start, end);
    private static void Tube(CarMesh m, Vector3[] path, float r, int n, Finish f, float start = 0, float end = 0)
        => Tube(m, path, path.Select(_ => r).ToArray(), n, f, start, end);

    // A heap of cloud: blobs round `c`, by a seed
    private static void Heap(CarMesh m, Vector3 c, float spread, float size, int count, int seed, int n = 8)
    {
        var random = new Random(seed);
        for (var k = 0; k < count; k++)
        {
            var a = k * MathF.Tau / count + (float)random.NextDouble() * 0.8f;
            var d = k == 0 ? 0 : spread * (0.55f + 0.45f * (float)random.NextDouble());
            var s = size * (k == 0 ? 1.15f : 0.7f + 0.4f * (float)random.NextDouble());
            Blob(m, c + V(MathF.Cos(a) * d, s * 0.42f, MathF.Sin(a) * d), s, s * 0.62f, s * 0.9f, CloudWhite, n, 5, 1, a);
        }
    }

    // a lamp: a flat shape drawn as it is, facing `normal`
    private static void Lamp(CarMesh m, int colour, Vector3 normal, params Vector3[] corners) => HotelKit.Unlit(m, colour, normal, corners);

    private static Body BuildStop(byte[] header)
    {
        var m = Mesh("a stop");
        HotelKit.HardBox(m, V(10, 10, 10), V(20, 20, 20), CloudWhite);
        return m.ToBody(header);
    }

    // ---- loose puffs of cloud
    private static Body BuildPuff(byte[] header, int which)
    {
        var m = Mesh("a puff of cloud");
        switch (which)
        {
            case 0: Heap(m, V(0, 0, 0), 300, 300, 4, 11); break;
            case 1:
                Blob(m, V(-260, 110, 20), 330, 200, 270, CloudWhite, 8, 5, 1);
                Blob(m, V(120, 150, -30), 380, 260, 300, CloudWhite, 8, 5, 1);
                Blob(m, V(430, 90, 60), 260, 160, 220, CloudWhite, 8, 5, 1);
                break;
            default:
                Heap(m, V(0, 0, 0), 340, 330, 5, 29);
                Blob(m, V(30, 330, -20), 250, 190, 230, CloudWhite, 8, 5, 1);
                break;
        }
        return m.ToBody(header);
    }
}

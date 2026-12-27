using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Twinsen's buggy as a prop the story can drive (BODY 219, entity 152's: the game's buggy actor is the engine's own outside, here a body
// like any other -- the game's polygons where its bones put them standing, on one bone, as StellaPosters' performers): driven out of the
// Esmers' saucer on the Emerald Moon (RaceTrackStory.Emerald), and up into the freighter's hold for a racer who comes to the Launch Bay
// on foot (RaceTrackStory.BuTemple). On an entity of its own (CitadelProps.InstallOwn): whoever places it gives it that entity, Entity.
internal static class HangarProps
{
    public const int FreighterBuggy = 87;
    private const int BuggyBody = 219;

    public static List<string> Install(string gameDirectory)
    {
        var buggy = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(BuggyBody);
        var (e, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, "the Esmers' hangar", new (int, string, Func<byte[], Body>, short[]?)[]
        {
            (FreighterBuggy, "Twinsen's buggy, to load", h => Still(h, "Twinsen's buggy", buggy, 1).ToBody(h), null),
        });
        entity = e;
        return new() { line };
    }
    private static int entity = -1;
    public static int Entity(string gameDirectory) { Install(gameDirectory); return entity; }

    // A game body's polygons, lines and spheres as it stands, on one bone
    internal static CarMesh Still(byte[] header, string name, byte[] source, float scale)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.85f;
        Stand(m, source, v => v * scale, scale);
        return m;
    }
    // The same into a mesh that has more to it, each of the body's points where `place` puts it
    internal static void Stand(CarMesh m, byte[] source, Func<System.Numerics.Vector3, System.Numerics.Vector3> place, float scale)
    {
        var body = Body.Read(source, 2, allowStatic: true);
        var handles = body.World().Select(v => m.P(0, place(v))).ToArray();
        foreach (var f in body.Faces) m.Raw(f.Points.Select(i => handles[i]).ToArray(), f.Colour & 0xFF, unlit: false);
        foreach (var l in body.Lines) m.Line(handles[l.A], handles[l.B], l.Colour & 0xFF);
        foreach (var s in body.Spheres) m.Sphere(handles[s.Point], (int)(s.Radius * scale), s.Colour & 0xFF);
    }
}

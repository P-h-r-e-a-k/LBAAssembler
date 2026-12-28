using System.IO;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoTrail;

// The two Francos of the refinery's yard, each a body of the game's in his own working clothes. The porter is the plant's old doorman: the
// game's Franco in a round hat, a sash and a waxed moustache (BODY 96, entity 56's -- whose own actors are put away till chapter 127,
// RaceTrackStory.Retired: so he has an entity of his own with its animations), his coat and hat the refinery's bottle green. The loader is the
// village's man with the ear defenders (BODY 373, entity 260's), his metal detector left at home, in blue overalls and boots.
internal static class TrailPeople
{
    // (a body number neither entity has)
    private const int Own = 45, DoormanEntity = 56, DoormanBody = 96, LoaderEntity = 260, LoaderBody = 373, Detector = 29;

    // (entity, body) of each, -1 for one that can't be made
    public static ((int Entity, int Body) Porter, (int Entity, int Body) Loader) Install(string gameDirectory, List<string> log)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var archive = HqrArchive.Open(bodyPath);
        var count = HqrArchive.CountEntries(bodyPath);
        var table = HqrArchive.Open(ressPath).Read(44);
        var entities = Lba2EntityTable.Parse(table).Entities;
        if (entities.All(e => e.Id != DoormanEntity) || entities.All(e => e.Id != LoaderEntity) || count <= LoaderBody) { log.Add("WARNING: the refinery's porter and loader left out: the game's bodies for them aren't there"); return ((-1, 0), (-1, 0)); }
        byte[] porter = Porter(archive).Write(), loader = Loader(archive).Write();
        var file = File.ReadAllBytes(bodyPath);
        int next = count, added = 0;
        bool Has(Lba2EntityTable.Entity e, byte[] bytes) => e.Bodies.FirstOrDefault(b => b.Generic == Own) is { Body: > 0 } was && was.Body < count && archive.Read(was.Body).AsSpan().SequenceEqual(bytes);
        // (a second pass over the same files finds them there)
        var porterEntity = entities.FirstOrDefault(e => e.Id > DoormanEntity && Has(e, porter))?.Id ?? -1;
        if (porterEntity < 0)
        {
            (table, porterEntity) = RaceTrackCharacterCars.WithEntityLike(table, DoormanEntity);
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(porter));
            table = RaceTrackBaldinoCar.WithBody(table, porterEntity, Own, next++); added++;
        }
        if (!Has(entities.First(e => e.Id == LoaderEntity), loader))
        {
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(loader));
            table = RaceTrackBaldinoCar.WithBody(table, LoaderEntity, Own, next++); added++;
        }
        if (added > 0) { File.WriteAllBytes(bodyPath, file); HqrWriter.ReplaceInFile(ressPath, 44, table); }
        log.Add($"the refinery's porter (entity {porterEntity}, body {Own}) and the yard's loader (entity {LoaderEntity}, body {Own}): {added} new in BODY.HQR");
        return ((porterEntity, Own), (LoaderEntity, Own));
    }

    // a body with some of its bones' polygons gone and its colours changed
    private static Body Dressed(byte[] bytes, Func<int, bool> gone, Func<int, int> dye)
    {
        var body = Body.Read(bytes, 2);
        // (a body read back is written unlit unless told)
        body.Lit = true;
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        body.Faces.RemoveAll(f => f.Points.All(p => gone(BoneOf(p))));
        body.Lines.RemoveAll(l => gone(BoneOf(l.A)) || gone(BoneOf(l.B)));
        body.Spheres.RemoveAll(s => gone(BoneOf(s.Point)));
        // (what is gone reaches nowhere: the body's box is that of what is left)
        var world = body.World();
        for (var b = 0; b < body.Bones.Count; b++)
            if (gone(b)) for (var p = body.Bones[b].Start; p < body.Bones[b].Start + body.Bones[b].Count; p++) world[p] = world[body.Bones[b].Pivot];
        body.SetWorld(world);
        for (var i = 0; i < body.Faces.Count; i++) if (body.Faces[i] is { Texture: null } f) body.Faces[i] = f with { Colour = dye(f.Colour) };
        return body;
    }

    // (each as he is drawn: ScriptRoundTrip yardpreview, too)
    private static Body Porter(HqrArchive bodies) => Dressed(bodies.Read(DoormanBody), _ => false, c => c >> 4 == 3 ? 8 * 16 + Math.Min(15, (c & 15) + 1) : c);
    private static Body Loader(HqrArchive bodies) => Dressed(bodies.Read(LoaderBody), bone => bone == Detector, c => c switch { 80 => 12 * 16 + 1, 115 => 12 * 16 + 3, _ => c });
    internal static IEnumerable<(string Name, Func<Body> Build)> Looks(string gameDirectory)
    {
        var archive = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
        yield return ("porter", () => Porter(archive));
        yield return ("loader", () => Loader(archive));
    }
}

using System.IO;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoRefinery;

// Who works in the Francos' refinery: the island's own Francos in their working clothes -- each a body of the game's with what it carries
// for its own work left out (the road gang's drill, the prospector's pick and pack, a dish) and its clothes in other colours -- as one more
// body of the entity whose animations it has. The pump man is the plant's own guard with a spanner (entity 57), as he always was.
internal static class RefineryPeople
{
    // (a body number none of these entities have)
    private const int Own = 45;
    public static readonly (int Entity, int Body) PumpMan = (57, 94), Stoker = (259, Own), EggMechanic = (203, Own), StillOperator = (189, Own), FillingHand = (261, Own), Blender = (216, Own),
        TeaDrinker = (163, Own), Napper = (127, Own);

    // whose body, what of it goes (whole bones; the colours of a bone's that go), whose clothes turn which colour (a ramp's number of the
    // interiors' palette for another's: from, to, how many steps up it)
    private sealed record Look((int Entity, int Body) Who, string What, int From, int[] Drop, (int Bone, int Ramp)[] DropRamp, (int From, int To, int Up)[] Dye);
    private static readonly Look[] Looks =
    {
        new(Stoker, "the stoker", 372, new[] { 29 }, Array.Empty<(int, int)>(), new[] { (7, 1, 0), (6, 3, -3) }),
        new(EggMechanic, "the egg mechanic", 294, Array.Empty<int>(), Array.Empty<(int, int)>(), new[] { (11, 7, 1), (2, 1, 0) }),
        new(StillOperator, "the still operator", 267, new[] { 7, 12 }, Array.Empty<(int, int)>(), new[] { (2, 11, 0), (3, 1, 0) }),
        new(FillingHand, "the filling hand", 374, new[] { 29, 28 }, new[] { (3, 7) }, new[] { (9, 12, 0), (10, 2, 0), (4, 6, 0), (14, 3, 0) }),
        new(Blender, "the blender", 310, Array.Empty<int>(), Array.Empty<(int, int)>(), new[] { (2, 14, 2) }),
        new(TeaDrinker, "the man at his tea", 233, Array.Empty<int>(), Array.Empty<(int, int)>(), new[] { (6, 11, 0), (13, 3, 0) }),
        new(Napper, "the man off shift", 187, Array.Empty<int>(), Array.Empty<(int, int)>(), new[] { (2, 7, 0) }),
    };

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string> { FrancoFarm.FarmRoom.InstallGardenerIdle(gameDirectory) };
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var archive = HqrArchive.Open(bodyPath);
        var count = HqrArchive.CountEntries(bodyPath);
        var table = HqrArchive.Open(ressPath).Read(44);
        var have = Lba2EntityTable.Parse(table).Entities.ToDictionary(e => e.Id);
        var file = File.ReadAllBytes(bodyPath);
        int next = count, added = 0;
        foreach (var look in Looks)
        {
            var body = Dressed(archive.Read(look.From), look);
            var bytes = body.Write();
            if (have.TryGetValue(look.Who.Entity, out var entity) && entity.Bodies.FirstOrDefault(b => b.Generic == Own) is { Body: > 0 } was && was.Body < count && archive.Read(was.Body).AsSpan().SequenceEqual(bytes)) continue;
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(bytes));
            table = RaceTrackBaldinoCar.WithBody(table, look.Who.Entity, Own, next++);
            added++;
        }
        if (added > 0) { File.WriteAllBytes(bodyPath, file); HqrWriter.ReplaceInFile(ressPath, 44, table); }
        log.Add($"the refinery's people: {string.Join(", ", Looks.Select(l => $"{l.What} (entity {l.Who.Entity}, body {l.Who.Body})"))} -- {added} new in BODY.HQR");
        return log;
    }

    private static Body Dressed(byte[] bytes, Look look)
    {
        var body = Body.Read(bytes, 2);
        // (a body read back is written unlit unless told)
        body.Lit = true;
        body.LimitOverride = Body.RacingLimit;
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        bool Gone(Face f) => f.Points.All(p => look.Drop.Contains(BoneOf(p))) || look.DropRamp.Any(d => f.Colour >> 4 == d.Ramp && f.Points.All(p => BoneOf(p) == d.Bone));
        body.Faces.RemoveAll(Gone);
        body.Lines.RemoveAll(l => look.Drop.Contains(BoneOf(l.A)) || look.Drop.Contains(BoneOf(l.B)));
        body.Spheres.RemoveAll(s => look.Drop.Contains(BoneOf(s.Point)));
        // (what is gone reaches nowhere: the body's box is that of what is left)
        var world = body.World();
        foreach (var b in look.Drop) for (var p = body.Bones[b].Start; p < body.Bones[b].Start + body.Bones[b].Count; p++) world[p] = world[body.Bones[b].Pivot];
        body.SetWorld(world);
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            if (f.Texture is null && f.Colour > 15 && look.Dye.FirstOrDefault(d => d.From == f.Colour >> 4) is { To: > 0 } dye)
                body.Faces[i] = f with { Colour = Math.Clamp(dye.To * 16 + (f.Colour & 15) + dye.Up, dye.To * 16, dye.To * 16 + 15) };
        }
        return body;
    }
}

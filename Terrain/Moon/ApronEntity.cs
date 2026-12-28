using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Characters;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// The Moon's crew outside (ApronSuit, ApronMoves) and the things on the apron that move (ApronThings) into the game folder: an entity of
// its own each, its bodies at BODY.HQR's end, its animations at ANIM.HQR's (as the clock tower's works: Beacon.TowerWorks) -- or, built
// into this folder already, the entity it has (known by its first body's bytes).
internal static class ApronEntity
{
    public sealed record Look(int Generic, string Name, Body Body, short[]? Box);

    public static (int Entity, List<string> Log) Install(string gameDirectory, string what, IReadOnlyList<Look> looks, IReadOnlyList<(CharacterAnim Anim, int Bones)> anims)
    {
        string bodyPath = Path.Combine(gameDirectory, "BODY.HQR"), animPath = Path.Combine(gameDirectory, "ANIM.HQR"), ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        if (Find(gameDirectory, looks[0]) is >= 0 and var there) return (there, new List<string> { $"{what}: entity {there} (this build's already)" });
        var count = HqrArchive.CountEntries(bodyPath);
        (table, var entity) = WithNewEntity(table);
        var notes = new List<string>();
        var bodies = File.ReadAllBytes(bodyPath);
        foreach (var l in looks)
        {
            bodies = HqrWriter.AppendEntry(bodies, HqrWriter.StoredEntry(l.Body.Write()));
            table = l.Box is { } box ? Citadel.CitadelProps.WithBodyBox(table, entity, l.Generic, count, box) : RaceTrackBaldinoCar.WithBody(table, entity, l.Generic, count);
            notes.Add($"{l.Generic} {l.Name} BODY.HQR {count} ({l.Body.Vertices.Count} points, {l.Body.Faces.Count} polygons)");
            count++;
        }
        File.WriteAllBytes(bodyPath, bodies);
        var animCount = HqrArchive.CountEntries(animPath);
        var animFile = File.ReadAllBytes(animPath);
        var from = animCount;
        foreach (var (anim, bones) in anims)
        {
            animFile = HqrWriter.AppendEntry(animFile, HqrWriter.StoredEntry(anim.Write(bones)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, anim.Generic, animCount++);
        }
        File.WriteAllBytes(animPath, animFile);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return (entity, new List<string> { $"{what}: entity {entity}; {string.Join("; ", notes)}; {anims.Count} animations, ANIM.HQR {from} to {animCount - 1}" });
    }

    // The entity a folder has already with this body as its first (-1: none): read only
    public static int Find(string gameDirectory, Look look)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var first = look.Body.Write();
        var have = HqrArchive.Open(bodyPath);
        var count = HqrArchive.CountEntries(bodyPath);
        foreach (var e in Lba2EntityTable.Parse(HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(44)).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == look.Generic) is { } b0 && b0.Body < count && have.Read(b0.Body).AsSpan().SequenceEqual(first)) return e.Id;
        return -1;
    }

    // The entity table with a new entity at its end, no records yet (TowerWorks')
    private static (byte[] Table, int Entity) WithNewEntity(byte[] table)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + 1];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + 1);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        result[^1] = 255;
        return (result, count);
    }
}

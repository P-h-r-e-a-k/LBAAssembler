using System.Buffers.Binary;
using System.IO;

namespace LBAAssembler.Terrain.FrancoFarm;

// The gardener's idle on the grow floor (the Franco with the bottle, entity 127). The game's own (his animation 0, ANIM.HQR 925 in the
// retail folder) pours from his bottle -- onto the salad bed in front of him, here -- then steps aside: its last three keyframes carry him 171 to his side, and it loops from its second.
// Nothing brings him back -- he slid along the grow floor's aisle, loop after loop, through whatever stood there -- the user, 2026-12-11:
// "In the farm area there's an NPC with no collision and he seems to be repeating an animation and side stepping, but he's not close to
// anything so it doesn't make sense". His others don't stand: 350 bends him over, 358 ends in a deep bow. So a copy of the pour alone,
// its first IdleFrames keyframes (the bottle tipped over the bed and back, standing) and no step, given to his entity as GardenerIdle --
// the game's Franco with the bottle elsewhere keeps his own. (The user, the same evening: "it looks like the NPC is attempting to pour
// stuff onto plants" -- a pour, not a drink.)
internal static partial class FarmRoom
{
    public const int GardenerEntity = 127, GardenerIdle = 702;
    private const int IdleFrames = 7;

    public static string InstallGardenerIdle(string gameDirectory)
    {
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entity = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == GardenerEntity);
        if (entity is null) return $"the gardener's idle left out: no entity {GardenerEntity}";
        if (entity.Anims.Any(a => a.Generic == GardenerIdle)) return $"the gardener's idle: entity {GardenerEntity} has its animation {GardenerIdle} already";
        var stand = entity.Anims.FirstOrDefault(a => a.Generic == 0);
        if (stand == default) return $"the gardener's idle left out: entity {GardenerEntity} has no standing animation";
        var game = HqrArchive.Open(animPath).Read(stand.Anim);
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(game), bones = BinaryPrimitives.ReadUInt16LittleEndian(game.AsSpan(2));
        var frameSize = 8 + bones * 8;
        if (frames <= IdleFrames || game.Length < 8 + frameSize * frames) return $"the gardener's idle left out: ANIM.HQR {stand.Anim} isn't the pour and the step ({frames} keyframes)";
        var idle = new byte[8 + frameSize * IdleFrames];
        Array.Copy(game, idle, idle.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(idle, IdleFrames);
        // (from its second keyframe again, as the game's: the first is the bottle at his side, the loop's end too)
        BinaryPrimitives.WriteUInt16LittleEndian(idle.AsSpan(4), 1);
        for (var f = 0; f < IdleFrames; f++)
            idle.AsSpan(8 + frameSize * f + 2, 6).Clear();
        var at = HqrArchive.CountEntries(animPath);
        File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(idle)));
        table = RaceTrackJumpAnim.WithAnim(table, GardenerEntity, GardenerIdle, at);
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return $"the gardener's idle: ANIM.HQR {stand.Anim}'s pour without its step to the side ({IdleFrames} of {frames} keyframes) as ANIM.HQR {at}, entity {GardenerEntity}'s animation {GardenerIdle}";
    }
}

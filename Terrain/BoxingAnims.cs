using System.IO;
using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain;

// Bruno's boxing (the user, 2026-11-30: the Casino owner's "best fighter in a boxing match" -- RACEMOD.CPP BoxFrame, box=): the monkey
// monster's (entity 275, the bowling alley's bruiser -- BowlingAnims' first rig), three animations made from his standing pose:
//   - Guard: both fists up before his face, bobbing on his feet;
//   - Wind: the right drawn back, the shoulders turned -- the tell Twinsen dodges on;
//   - Punch: the right thrown, the shoulders turning into it, a half step, back to the guard.
// His hit and his fall are his own (the game's 5 and 7).
internal static class BoxingAnims
{
    public const int Guard = 650, Wind = 651, Punch = 652, Hurt = 5, Fall = 7;
    public const int Entity = 275;
    private static BowlingAnims.Rig Rig => BowlingAnims.Rigs[0];

    // a keyframe: his standing pose with turns added (degrees about x, y, z)
    private static CharacterAnim.Key Key(CharacterAnim.Key stand, int ms, params (int Bone, float X, float Y, float Z)[] turns)
    {
        var k = stand.Copy();
        k.Milliseconds = ms; k.Step = Vector3.Zero;
        foreach (var (b, x, y, z) in turns)
            if (b > 0 && b < k.Bones.Count && k.Bones[b].Type == 0) k.Bones[b] = (0, k.Bones[b].Value + new Vector3(x, y, z));
        return k;
    }

    public static (CharacterAnim Guard, CharacterAnim Wind, CharacterAnim Punch) Make(byte[] standAnim)
    {
        var r = Rig;
        var stand = CharacterAnim.Read(standAnim, r.Bones, 0, "stand").Keys[0];
        (int, float, float, float) RFwd(float deg) => (r.RUpper, -deg, 0, 0);
        (int, float, float, float) LFwd(float deg) => (r.LUpper, -deg, 0, 0);
        (int, float, float, float) RBend(float deg) => (r.RFore, -deg, 0, 0);
        (int, float, float, float) LBend(float deg) => (r.LFore, -deg, 0, 0);
        (int, float, float, float) Chest(float x, float y) => (r.Chest, x, y, 0);
        (int, float, float, float) Head(float x) => (r.Head, x, 0, 0);
        (int, float, float, float) RLeg(float deg) => (r.RThigh, -deg, 0, 0);
        (int, float, float, float) LLeg(float deg) => (r.LThigh, -deg, 0, 0);
        // (the guard's fists: the upper arms forward and the forearms bent up to his face)
        (int, float, float, float)[] Fists(float bob) => new[] { RFwd(65 + bob), LFwd(65 - bob), RBend(115), LBend(115), Chest(10 + bob, 0), Head(8), RLeg(8), LLeg(-6) };

        var guard = new CharacterAnim { Generic = Guard, Name = "guard", LoopFrame = 0 };
        guard.Keys.Add(Key(stand, 1, Fists(0)));
        guard.Keys.Add(Key(stand, 380, Fists(6)));
        guard.Keys.Add(Key(stand, 380, Fists(-4)));
        guard.Keys.Add(Key(stand, 380, Fists(0)));

        var wind = new CharacterAnim { Generic = Wind, Name = "wind", LoopFrame = 2 };
        wind.Keys.Add(Key(stand, 1, Fists(0)));
        wind.Keys.Add(Key(stand, 300, RFwd(20), RBend(135), LFwd(70), LBend(115), Chest(14, 28), Head(12), RLeg(-10), LLeg(14)));
        wind.Keys.Add(Key(stand, 400, RFwd(15), RBend(140), LFwd(72), LBend(112), Chest(16, 32), Head(14), RLeg(-12), LLeg(16)));

        var punch = new CharacterAnim { Generic = Punch, Name = "punch", LoopFrame = 3 };
        punch.Keys.Add(Key(stand, 1, RFwd(15), RBend(140), LFwd(72), LBend(112), Chest(16, 32), Head(14), RLeg(-12), LLeg(16)));
        punch.Keys.Add(Key(stand, 120, RFwd(95), RBend(8), LFwd(60), LBend(120), Chest(18, -30), Head(4), RLeg(18), LLeg(-14)));
        punch.Keys.Add(Key(stand, 220, RFwd(92), RBend(12), LFwd(62), LBend(118), Chest(16, -26), Head(4), RLeg(16), LLeg(-12)));
        punch.Keys.Add(Key(stand, 300, Fists(0)));
        return (guard, wind, punch);
    }

    // Into the game folder: the three at ANIM.HQR's end, his entity given them (once: an entity that has them keeps them)
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var ent = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == Entity);
        if (ent is null) { log.Add($"Bruno's boxing: no entity {Entity}"); return log; }
        if (ent.Anims.Any(a => a.Generic == Guard)) return log;
        var (g, w, p) = Make(HqrArchive.Open(animPath).Read(Rig.Stand));
        var at = HqrArchive.CountEntries(animPath);
        var file = File.ReadAllBytes(animPath);
        foreach (var a in new[] { g, w, p }) file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(a.Write(Rig.Bones)));
        File.WriteAllBytes(animPath, file);
        table = RaceTrackJumpAnim.WithAnim(table, Entity, Guard, at);
        table = RaceTrackJumpAnim.WithAnim(table, Entity, Wind, at + 1);
        table = RaceTrackJumpAnim.WithAnim(table, Entity, Punch, at + 2);
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        log.Add($"Bruno's boxing: the monkey monster (entity {Entity}) guards, winds up and punches as ANIM.HQR {at}-{at + 2} (animations {Guard}-{Punch})");
        return log;
    }
}

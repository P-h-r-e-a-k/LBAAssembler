using System.IO;
using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain;

// The Casino's boxing (the user, 2026-11-30: the Casino owner's "best fighter in a boxing match"; the bout redesigned 2026-12-01 -- walking
// round the ring, A and D left and right punches, W an uppercut, S a duck: RACEMOD.CPP BoxFrame, BOXRING.TXT). Bruno, the monkey monster
// (entity 275, the bowling alley's bruiser -- BowlingAnims' first rig), animations made from his standing pose:
//   - Guard: both fists up before his face, bobbing on his feet;
//   - Wind, WindLeft: the right (the left) drawn back, the shoulders turned -- the tells Twinsen gets out of the way on;
//   - Punch, PunchLeft: the right (the left) thrown, the shoulders turning into it, back to the guard;
//   - Uppercut: a dip -- its own tell, the right fist low -- and the fist driven up;
//   - Duck: bent low under a punch, the fists still up (held: it loops on its low pose);
//   - Down: knocked down -- back onto the canvas, lying there (held); Up: up off it, back to the guard.
// His hit is his own (the game's 5).
// Twinsen's, on his rig (the hero's entities 0-3, whichever behaviour he's in), from his bones' rest -- the arms hanging:
//   - TGuard: the fists up before his chin, his left foot forward, bobbing;
//   - TUppercut: down into his knees, the right fist low, and up through it;
//   - TDuck: the hips dropped, the knees bent, the head down under the fists (held: it loops on its low pose);
//   - TDown: knocked down -- staggering back onto the canvas, lying there (held); TUp: up off it onto a knee, back to the guard.
// His left and right punches are his glove punches (the game's 37 and 36), his hit and his fall the game's.
internal static class BoxingAnims
{
    public const int Guard = 650, Wind = 651, Punch = 652, WindLeft = 653, PunchLeft = 654, Uppercut = 655, Duck = 656, Hurt = 5, Fall = 7;
    public const int Down = 670, Up = 671;
    public const int TGuard = 657, TUppercut = 658, TDuck = 659, TDown = 672, TUp = 673;
    public const int Entity = 275;
    private static readonly int[] HeroEntities = { 0, 1, 2, 3 };
    private const int HeroBones = 19;
    private static BowlingAnims.Rig Rig => BowlingAnims.Rigs[0];
    // how high his hips stand over his feet, and Twinsen's (their shift down for lying on the canvas)
    private const float BrunoHips = 560, HeroHips = 400;

    // a keyframe: his standing pose with turns added (degrees about x, y, z)
    private static CharacterAnim.Key Key(CharacterAnim.Key stand, int ms, params (int Bone, float X, float Y, float Z)[] turns)
    {
        var k = stand.Copy();
        k.Milliseconds = ms; k.Step = Vector3.Zero;
        foreach (var (b, x, y, z) in turns)
            if (b > 0 && b < k.Bones.Count && k.Bones[b].Type == 0) k.Bones[b] = (0, k.Bones[b].Value + new Vector3(x, y, z));
        return k;
    }

    public static List<CharacterAnim> Make(byte[] standAnim)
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
        // (a side's wind-up and its punch thrown; the left's the right's mirrored -- the chest's turn and the legs the other way)
        (int, float, float, float)[] Drawn(bool right, float back, float bend, float turn) => right
            ? new[] { RFwd(back), RBend(bend), LFwd(70), LBend(115), Chest(14 + turn / 16, turn), Head(12), RLeg(-10 - turn / 8), LLeg(14 + turn / 8) }
            : new[] { LFwd(back), LBend(bend), RFwd(70), RBend(115), Chest(14 + turn / 16, -turn), Head(12), LLeg(-10 - turn / 8), RLeg(14 + turn / 8) };
        (int, float, float, float)[] Thrown(bool right, float fwd, float bend) => right
            ? new[] { RFwd(fwd), RBend(bend), LFwd(60), LBend(120), Chest(18, -30), Head(4), RLeg(18), LLeg(-14) }
            : new[] { LFwd(fwd), LBend(bend), RFwd(60), RBend(120), Chest(18, 30), Head(4), LLeg(18), RLeg(-14) };

        var guard = new CharacterAnim { Generic = Guard, Name = "guard", LoopFrame = 0 };
        guard.Keys.Add(Key(stand, 1, Fists(0)));
        guard.Keys.Add(Key(stand, 380, Fists(6)));
        guard.Keys.Add(Key(stand, 380, Fists(-4)));
        guard.Keys.Add(Key(stand, 380, Fists(0)));

        CharacterAnim WindOf(int generic, bool right, string name)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 2 };
            a.Keys.Add(Key(stand, 1, Fists(0)));
            a.Keys.Add(Key(stand, 300, Drawn(right, 20, 135, 28)));
            a.Keys.Add(Key(stand, 400, Drawn(right, 15, 140, 32)));
            return a;
        }
        CharacterAnim PunchOf(int generic, bool right, string name)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 3 };
            a.Keys.Add(Key(stand, 1, Drawn(right, 15, 140, 32)));
            a.Keys.Add(Key(stand, 120, Thrown(right, 95, 8)));
            a.Keys.Add(Key(stand, 220, Thrown(right, 92, 12)));
            a.Keys.Add(Key(stand, 300, Fists(0)));
            return a;
        }

        // the uppercut: down and turned, the right fist low (the dip, 550 ms: his tell), then driven up past his face (landing ~680 ms)
        var upper = new CharacterAnim { Generic = Uppercut, Name = "uppercut", LoopFrame = 5 };
        upper.Keys.Add(Key(stand, 1, Fists(0)));
        upper.Keys.Add(Key(stand, 300, RFwd(-5), RBend(100), LFwd(70), LBend(115), Chest(30, 22), Head(16), RLeg(22), LLeg(18)));
        upper.Keys.Add(Key(stand, 250, RFwd(-10), RBend(105), LFwd(72), LBend(112), Chest(32, 26), Head(18), RLeg(24), LLeg(20)));
        upper.Keys.Add(Key(stand, 130, RFwd(118), RBend(78), LFwd(62), LBend(118), Chest(-6, -25), Head(-8), RLeg(-6), LLeg(4)));
        upper.Keys.Add(Key(stand, 200, RFwd(115), RBend(80), LFwd(62), LBend(118), Chest(-4, -22), Head(-6), RLeg(-4), LLeg(4)));
        upper.Keys.Add(Key(stand, 300, Fists(0)));

        // the duck: bent low, the fists still up, the head down -- the low pose looped while it lasts
        var duck = new CharacterAnim { Generic = Duck, Name = "duck", LoopFrame = 1 };
        (int, float, float, float)[] Low(float bob) => new[] { RFwd(75), LFwd(75), RBend(120), LBend(120), Chest(48 + bob, 0), Head(-22), RLeg(18), LLeg(14) };
        duck.Keys.Add(Key(stand, 1, Fists(0)));
        duck.Keys.Add(Key(stand, 150, Low(0)));
        duck.Keys.Add(Key(stand, 300, Low(4)));

        // down: rocked back, then flat on his back on the canvas (his hips -- bone 2 -- turned back a quarter, their shift -- bone 1 -- down
        // to the floor), the arms flung out; held there. Up: onto his knees, up, the guard
        CharacterAnim.Key Lying(int ms, float back, float drop, params (int Bone, float X, float Y, float Z)[] turns)
        {
            var k = Key(stand, ms, turns);
            k.Bones[2] = (0, k.Bones[2].Value + new Vector3(-back, 0, 0));
            if (k.Bones[1].Type == 1) k.Bones[1] = (1, k.Bones[1].Value + new Vector3(0, -drop, 0));
            return k;
        }
        (int, float, float, float)[] Flung(float arms) => new[] { (r.RUpper, 0f, 0f, arms * r.UpSign), (r.LUpper, 0f, 0f, -arms * r.UpSign), RBend(20), LBend(20), Head(-10), RLeg(20), LLeg(28) };
        var down = new CharacterAnim { Generic = Down, Name = "knocked down", LoopFrame = 3 };
        down.Keys.Add(Key(stand, 1, Fists(0)));
        down.Keys.Add(Lying(180, 30, 40, Flung(35)));
        down.Keys.Add(Lying(220, 70, BrunoHips * 0.6f, Flung(60)));
        down.Keys.Add(Lying(160, 96, BrunoHips, Flung(75)));
        down.Keys.Add(Lying(800, 96, BrunoHips, Flung(78)));
        var up = new CharacterAnim { Generic = Up, Name = "getting up", LoopFrame = 3 };
        up.Keys.Add(Lying(1, 96, BrunoHips, Flung(75)));
        up.Keys.Add(Lying(320, 45, BrunoHips * 0.7f, RFwd(30), LFwd(30), RBend(40), LBend(40), Chest(30, 0), RLeg(70), LLeg(70)));
        up.Keys.Add(Lying(300, 5, BrunoHips * 0.3f, RFwd(50), LFwd(50), RBend(90), LBend(90), Chest(24, 0), RLeg(35), LLeg(30)));
        up.Keys.Add(Key(stand, 260, Fists(0)));
        return new List<CharacterAnim>
        {
            guard, WindOf(Wind, true, "wind"), PunchOf(Punch, true, "punch"), WindOf(WindLeft, false, "wind left"), PunchOf(PunchLeft, false, "punch left"), upper, duck,
            down, up,
        };
    }

    // Twinsen's bone slots: 1 the hips' shift (raw units, -y down), 2 the hips' turn, 3 the torso, 4/5 his right arm (upper, fore), 6/7 his
    // left, 8/9/10 his right leg (thigh, shin, foot), 11/12/13 his left, 14 the head. Zero is his bones' rest: upright, the arms hanging. An
    // arm or a leg turned forward is -x about its joint, the torso and the head bent forward +x.
    private static CharacterAnim.Key HeroKey(int ms, float drop, Action<Action<int, float, float, float>> pose)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Bones = Enumerable.Range(0, HeroBones).Select(_ => (0, Vector3.Zero)).ToList() };
        k.Bones[1] = (1, new Vector3(0, drop, 0));
        pose((bone, x, y, z) => k.Bones[bone] = (0, new Vector3(x, y, z)));
        return k;
    }

    // his fists up before his chin (each arm's upper bone forward and in, the forearm folded up), the left foot forward, the knees a little bent
    private static void HeroFists(Action<int, float, float, float> set, float bob)
    {
        set(3, 10 + bob, 0, 0); set(14, -6 - bob, 0, 0);
        set(4, -52 - bob, 0, -12); set(5, -112, 0, 0);
        set(6, -58 + bob, 0, 12); set(7, -112, 0, 0);
        set(8, 10, 0, 0); set(9, 16, 0, 0); set(10, -8, 0, 0);
        set(11, -16, 0, 0); set(12, 18, 0, 0); set(13, -2, 0, 0);
    }

    public static List<CharacterAnim> MakeHero()
    {
        var guard = new CharacterAnim { Generic = TGuard, Name = "boxing guard", LoopFrame = 0 };
        guard.Keys.Add(HeroKey(1, -16, set => HeroFists(set, 0)));
        guard.Keys.Add(HeroKey(360, -26, set => HeroFists(set, 4)));
        guard.Keys.Add(HeroKey(360, -14, set => HeroFists(set, -2)));
        guard.Keys.Add(HeroKey(360, -16, set => HeroFists(set, 0)));

        // the uppercut (the right): into the knees and turned, the fist low; up through it (its top ~260 ms in), back to the guard
        var upper = new CharacterAnim { Generic = TUppercut, Name = "uppercut", LoopFrame = 4 };
        upper.Keys.Add(HeroKey(1, -16, set => HeroFists(set, 0)));
        upper.Keys.Add(HeroKey(140, -70, set =>
        {
            HeroFists(set, 0);
            set(3, 22, 18, 0); set(4, -15, 0, -6); set(5, -95, 0, 0);
            set(8, -24, 0, 0); set(9, 46, 0, 0); set(10, -22, 0, 0);
            set(11, -34, 0, 0); set(12, 50, 0, 0); set(13, -16, 0, 0);
        }));
        upper.Keys.Add(HeroKey(120, 0, set =>
        {
            HeroFists(set, 0);
            set(3, -6, -22, 0); set(14, -14, 0, 0); set(4, -122, 0, -16); set(5, -64, 0, 0);
            set(8, 4, 0, 0); set(9, 4, 0, 0); set(11, -8, 0, 0); set(12, 6, 0, 0);
        }));
        upper.Keys.Add(HeroKey(160, -4, set =>
        {
            HeroFists(set, 0);
            set(3, -4, -18, 0); set(14, -12, 0, 0); set(4, -118, 0, -16); set(5, -68, 0, 0);
            set(8, 6, 0, 0); set(9, 8, 0, 0); set(11, -10, 0, 0); set(12, 8, 0, 0);
        }));
        upper.Keys.Add(HeroKey(200, -16, set => HeroFists(set, 0)));

        // the duck: the hips dropped, the thighs forward and the shins back, bent at the waist, the head down -- looped low while it lasts
        void Low(Action<int, float, float, float> set, float bob)
        {
            HeroFists(set, 0);
            set(3, 34 + bob, 0, 0); set(14, -22 - bob, 0, 0);
            set(4, -62, 0, -12); set(5, -118, 0, 0); set(6, -66, 0, 12); set(7, -118, 0, 0);
            set(8, -58, 0, 0); set(9, 100, 0, 0); set(10, -42, 0, 0);
            set(11, -64, 0, 0); set(12, 104, 0, 0); set(13, -40, 0, 0);
        }
        var duck = new CharacterAnim { Generic = TDuck, Name = "duck", LoopFrame = 1 };
        duck.Keys.Add(HeroKey(1, -16, set => HeroFists(set, 0)));
        duck.Keys.Add(HeroKey(120, -175, set => Low(set, 0)));
        duck.Keys.Add(HeroKey(300, -168, set => Low(set, 3)));
        // knocked down: staggered back, the hips (bone 2, all of him hanging from it) turned back a quarter and dropped to the canvas, the
        // arms flung out -- held lying there; up: sitting up, onto a knee, back to the guard
        void Flat(Action<int, float, float, float> set, float back, float arms)
        {
            set(2, -back, 0, 0); set(14, -10, 0, 0);
            set(4, -10, 0, arms); set(5, -20, 0, 0); set(6, -10, 0, -arms); set(7, -20, 0, 0);
            set(8, -12, 0, 4); set(9, 14, 0, 0); set(11, -18, 0, -4); set(12, 20, 0, 0);
        }
        var down = new CharacterAnim { Generic = TDown, Name = "knocked down", LoopFrame = 3 };
        down.Keys.Add(HeroKey(1, -16, set => HeroFists(set, 0)));
        down.Keys.Add(HeroKey(180, -40, set => { HeroFists(set, 0); set(2, -24, 0, 0); set(14, -24, 0, 0); set(4, 20, 0, 40); set(6, 20, 0, -40); }));
        down.Keys.Add(HeroKey(220, -HeroHips * 0.6f, set => Flat(set, 60, 55)));
        down.Keys.Add(HeroKey(160, -HeroHips, set => Flat(set, 88, 70)));
        down.Keys.Add(HeroKey(800, -HeroHips, set => Flat(set, 88, 72)));
        var up = new CharacterAnim { Generic = TUp, Name = "getting up", LoopFrame = 3 };
        up.Keys.Add(HeroKey(1, -HeroHips, set => Flat(set, 88, 70)));
        up.Keys.Add(HeroKey(300, -HeroHips * 0.8f, set =>
        {
            set(2, -40, 0, 0); set(3, 30, 0, 0); set(4, 30, 0, 10); set(5, -30, 0, 0); set(6, 30, 0, -10); set(7, -30, 0, 0);
            set(8, -80, 0, 0); set(9, 120, 0, 0); set(11, -85, 0, 0); set(12, 125, 0, 0);
        }));
        up.Keys.Add(HeroKey(300, -190, set =>
        {
            HeroFists(set, 0);
            set(3, 30, 0, 0); set(8, -60, 0, 0); set(9, 100, 0, 0); set(10, -40, 0, 0); set(11, -64, 0, 0); set(12, 104, 0, 0); set(13, -40, 0, 0);
        }));
        up.Keys.Add(HeroKey(250, -16, set => HeroFists(set, 0)));
        return new List<CharacterAnim> { guard, upper, duck, down, up };
    }

    // Into the game folder: Bruno's at ANIM.HQR's end, his entity given them; Twinsen's likewise, given to each of his entities. Each
    // animation once: an entity that has it keeps it.
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entities = Lba2EntityTable.Parse(table).Entities;
        var ent = entities.FirstOrDefault(e => e.Id == Entity);
        var file = File.ReadAllBytes(animPath);
        var at = HqrArchive.CountEntries(animPath);
        var added = new List<string>();
        if (ent is null) log.Add($"Bruno's boxing: no entity {Entity}");
        else
        {
            foreach (var a in Make(HqrArchive.Open(animPath).Read(Rig.Stand)))
            {
                if (ent.Anims.Any(x => x.Generic == a.Generic)) continue;
                file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(a.Write(Rig.Bones)));
                table = RaceTrackJumpAnim.WithAnim(table, Entity, a.Generic, at);
                added.Add($"{a.Name} {a.Generic} (ANIM.HQR {at})");
                at++;
            }
            if (added.Count > 0) log.Add($"Bruno's boxing: the monkey monster (entity {Entity}) -- {string.Join(", ", added)}");
        }
        var hero = MakeHero();
        var heroAdded = new List<string>();
        foreach (var a in hero)
        {
            var need = HeroEntities.Where(e => entities.Any(x => x.Id == e && !x.Anims.Any(y => y.Generic == a.Generic))).ToList();
            if (need.Count == 0) continue;
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(a.Write(HeroBones)));
            foreach (var e in need) table = RaceTrackJumpAnim.WithAnim(table, e, a.Generic, at);
            heroAdded.Add($"{a.Name} {a.Generic} (ANIM.HQR {at}, entities {string.Join(", ", need)})");
            at++;
        }
        if (heroAdded.Count > 0) log.Add($"Twinsen's boxing: {string.Join("; ", heroAdded)}");
        if (added.Count + heroAdded.Count == 0) return log;
        File.WriteAllBytes(animPath, file);
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return log;
    }
}

using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Casino's boxing (the user, 2026-11-30: the Casino owner's "best fighter in a boxing match"; the bout redesigned 2026-12-01 -- walking
// round the ring, A and D left and right punches, W an uppercut, S a duck: RACEMOD.CPP BoxFrame, BOXRING.TXT). Bruno is a kangaroo (the
// user, 2026-12-01: "Bruno to be a kangaroo -- one of Celebration Island's kangaroo NPCs redressed in boxing clothes"): the kangaroos'
// entity (214) given a body of his -- the kangaroo's own (BODY.HQR 308) bare-chested in red boxing gloves and blue shorts with a white waistband (Body)
// -- and his animations, made from the kangaroo's standing pose (any rig's: Make, a Tune each):
//   - Guard: both fists up before his face, bobbing on his feet; Hop: the same, bouncing (as he moves round the ring);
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
//   - TDown: knocked down -- staggering back onto the canvas, lying there (held); TUp: up off it onto a knee, back to the guard;
//   - TFlip: over the ring's ropes, in and out -- a crouch, a somersault forward, tucked, and the landing (the user, 2026-12-26: "currently
//     Twinsen walks through the ropes ... do a flip over them"): the engine carries him over (RACEMOD.CPP BoxFlip, BOXRING.TXT's flip line).
// His left and right punches are his glove punches (the game's 37 and 36), his hit and his fall the game's.
internal static class BoxingAnims
{
    public const int Guard = 650, Wind = 651, Punch = 652, WindLeft = 653, PunchLeft = 654, Uppercut = 655, Duck = 656, Hurt = 5, Fall = 7;
    public const int Down = 670, Up = 671, Hop = 674;
    public const int TGuard = 657, TUppercut = 658, TDuck = 659, TDown = 672, TUp = 673, TFlip = 678;
    // the flip: the crouch before his feet leave the floor, the time in the air, the landing after it; how high it carries him (its middle)
    public const int FlipCrouchMs = 200, FlipAirMs = 760, FlipLandMs = 320, FlipHeight = 940;
    // Bruno: the kangaroos' entity, his body's number there (theirs is 0)
    public const int Entity = 214, BrunoBody = 1;
    private static readonly int[] HeroEntities = { 0, 1, 2, 3 };
    private const int HeroBones = 19;
    // the kangaroo's rig: its body, its standing (ANIM.HQR 1427), its bones -- the arms (upper, fore; the right +x), the head, the chest, the
    // legs (each one bone, hip to ankle)
    public static readonly BowlingAnims.Rig Rig = new("the kangaroo", Entity, 308, 1427, 30, 20, 21, 17, 18, 6, 4, 25, 23, 1);
    // A rig's guard: how far its upper arms turn forward and its forearms bend up from its standing pose for the fists before its face
    // (degrees), how high its hips stand over its feet (knocked down: their shift down), how far back it goes down (degrees: a quarter flat
    // on its back), its tail's first bone (-1 none: turned the other way as it goes down, kept along the canvas). The monkey monster's
    // (Bruno before the kangaroo) was 65, 115, 560, 96; the kangaroo stands with its arms already up and bent before it, and goes down
    // slumped back on its tail -- flat on its back, its tail went down through the canvas
    internal sealed record Tune(float Fwd, float Bend, float Hips, float DownBack = 96, int Tail = -1);
    private static readonly Tune KangarooTune = new(50, 80, -75, 58, 7);
    // Twinsen's hips over his feet
    private const float HeroHips = 400;
    // the kangaroo's bones the clothes go on: its hips (the shorts, their waistband its belly's front), its legs, its forearms and hands
    private const int KHips = 2, KChestLow = 3, KChest = 4, KArmR = 20, KArmL = 17, KBellyFront = 14, KLegR = 25, KLegL = 23, KHandR = 22, KHandL = 19;
    private const int ShortsBlue = 192 + 4, WaistWhite = 48 + 10;
    // (the kangaroo's a tourist: its shirt -- tan, 32-47, with blue spots, 96-111 -- on its chest and its arms' tops, its fur the red ramp's
    // dark end, 79: the shirt off, the chest its fur, as a boxer's; red gloves on that fur, blue shorts)
    private const int Fur = 64 + 15;
    private static readonly Finish GloveRed = new(64 + 3, 0.7f), CuffWhite = new(48 + 10, 0.45f);
    // the shorts reach this far down his legs (their polygons' middles over it), the waistband this far down his hips (theirs over it)
    private const float ShortsHem = 170, WaistLow = 300;
    // his box (from his place): the gloves out before him, his tail behind
    public static readonly short[] BrunoBox = { -300, 0, -320, 300, 1220, 400 };

    // a keyframe: his standing pose with turns added (degrees about x, y, z)
    private static CharacterAnim.Key Key(CharacterAnim.Key stand, int ms, params (int Bone, float X, float Y, float Z)[] turns)
    {
        var k = stand.Copy();
        k.Milliseconds = ms; k.Step = Vector3.Zero;
        foreach (var (b, x, y, z) in turns)
            if (b > 0 && b < k.Bones.Count && k.Bones[b].Type == 0) k.Bones[b] = (0, k.Bones[b].Value + new Vector3(x, y, z));
        return k;
    }
    // ... and its hips (slot 1, a shift) up or down
    private static CharacterAnim.Key Shifted(CharacterAnim.Key k, float up)
    {
        if (k.Bones.Count > 1 && k.Bones[1].Type == 1) k.Bones[1] = (1, k.Bones[1].Value + new Vector3(0, up, 0));
        return k;
    }

    public static List<CharacterAnim> Make(BowlingAnims.Rig r, Tune t, byte[] standAnim)
    {
        var stand = CharacterAnim.Read(standAnim, r.Bones, 0, "stand").Keys[0];
        float F = t.Fwd, B = t.Bend;
        (int, float, float, float) RFwd(float deg) => (r.RUpper, -deg, 0, 0);
        (int, float, float, float) LFwd(float deg) => (r.LUpper, -deg, 0, 0);
        (int, float, float, float) RBend(float deg) => (r.RFore, -deg, 0, 0);
        (int, float, float, float) LBend(float deg) => (r.LFore, -deg, 0, 0);
        (int, float, float, float) Chest(float x, float y) => (r.Chest, x, y, 0);
        (int, float, float, float) Head(float x) => (r.Head, x, 0, 0);
        (int, float, float, float) RLeg(float deg) => (r.RThigh, -deg, 0, 0);
        (int, float, float, float) LLeg(float deg) => (r.LThigh, -deg, 0, 0);
        // (the guard's fists: the upper arms forward and the forearms bent up to his face)
        (int, float, float, float)[] Fists(float bob) => new[] { RFwd(F + bob), LFwd(F - bob), RBend(B), LBend(B), Chest(10 + bob, 0), Head(8), RLeg(8), LLeg(-6) };
        // (a side's wind-up and its punch thrown; the left's the right's mirrored -- the chest's turn and the legs the other way)
        (int, float, float, float)[] Drawn(bool right, float back, float bend, float turn) => right
            ? new[] { RFwd(back), RBend(bend), LFwd(F + 5), LBend(B), Chest(14 + turn / 16, turn), Head(12), RLeg(-10 - turn / 8), LLeg(14 + turn / 8) }
            : new[] { LFwd(back), LBend(bend), RFwd(F + 5), RBend(B), Chest(14 + turn / 16, -turn), Head(12), LLeg(-10 - turn / 8), RLeg(14 + turn / 8) };
        (int, float, float, float)[] Thrown(bool right, float fwd, float bend) => right
            ? new[] { RFwd(fwd), RBend(bend), LFwd(F - 5), LBend(B + 5), Chest(18, -30), Head(4), RLeg(18), LLeg(-14) }
            : new[] { LFwd(fwd), LBend(bend), RFwd(F - 5), RBend(B + 5), Chest(18, 30), Head(4), LLeg(18), RLeg(-14) };

        var guard = new CharacterAnim { Generic = Guard, Name = "guard", LoopFrame = 0 };
        guard.Keys.Add(Key(stand, 1, Fists(0)));
        guard.Keys.Add(Key(stand, 380, Fists(6)));
        guard.Keys.Add(Key(stand, 380, Fists(-4)));
        guard.Keys.Add(Key(stand, 380, Fists(0)));

        // the hop: down into the legs, up off the canvas, down again -- the guard up all the while
        var hop = new CharacterAnim { Generic = Hop, Name = "hop", LoopFrame = 0 };
        hop.Keys.Add(Shifted(Key(stand, 1, Fists(0)), 0));
        hop.Keys.Add(Shifted(Key(stand, 130, Fists(3)), -12));
        hop.Keys.Add(Shifted(Key(stand, 150, Fists(-3).Concat(new[] { RLeg(10), LLeg(10) }).ToArray()), 70));
        hop.Keys.Add(Shifted(Key(stand, 150, Fists(0)), 0));

        CharacterAnim WindOf(int generic, bool right, string name)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 2 };
            a.Keys.Add(Key(stand, 1, Fists(0)));
            a.Keys.Add(Key(stand, 300, Drawn(right, F * 0.3f, B + 20, 28)));
            a.Keys.Add(Key(stand, 400, Drawn(right, F * 0.23f, B + 25, 32)));
            return a;
        }
        CharacterAnim PunchOf(int generic, bool right, string name)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 3 };
            a.Keys.Add(Key(stand, 1, Drawn(right, F * 0.23f, B + 25, 32)));
            a.Keys.Add(Key(stand, 120, Thrown(right, F + 30, 8)));
            a.Keys.Add(Key(stand, 220, Thrown(right, F + 27, 12)));
            a.Keys.Add(Key(stand, 300, Fists(0)));
            return a;
        }

        // the uppercut: down and turned, the right fist low (the dip, 550 ms: his tell), then driven up before his face (landing ~680 ms)
        var upper = new CharacterAnim { Generic = Uppercut, Name = "uppercut", LoopFrame = 5 };
        upper.Keys.Add(Key(stand, 1, Fists(0)));
        upper.Keys.Add(Key(stand, 300, RFwd(-5), RBend(B - 15), LFwd(F + 5), LBend(B), Chest(30, 22), Head(16), RLeg(22), LLeg(18)));
        upper.Keys.Add(Key(stand, 250, RFwd(-10), RBend(B - 10), LFwd(F + 7), LBend(B - 3), Chest(32, 26), Head(18), RLeg(24), LLeg(20)));
        upper.Keys.Add(Key(stand, 130, RFwd(F + 53), RBend(B - 37), LFwd(F - 3), LBend(B + 3), Chest(-6, -25), Head(-8), RLeg(-6), LLeg(4)));
        upper.Keys.Add(Key(stand, 200, RFwd(F + 50), RBend(B - 35), LFwd(F - 3), LBend(B + 3), Chest(-4, -22), Head(-6), RLeg(-4), LLeg(4)));
        upper.Keys.Add(Key(stand, 300, Fists(0)));

        // the duck: bent low, the fists still up, the head down -- the low pose looped while it lasts
        var duck = new CharacterAnim { Generic = Duck, Name = "duck", LoopFrame = 1 };
        (int, float, float, float)[] Low(float bob) => new[] { RFwd(F + 10), LFwd(F + 10), RBend(B + 5), LBend(B + 5), Chest(48 + bob, 0), Head(-22), RLeg(18), LLeg(14) };
        duck.Keys.Add(Key(stand, 1, Fists(0)));
        duck.Keys.Add(Shifted(Key(stand, 150, Low(0)), -t.Hips * 0.15f));
        duck.Keys.Add(Shifted(Key(stand, 300, Low(4)), -t.Hips * 0.15f));

        // down: rocked back, then flat on his back on the canvas (his hips -- bone 2 -- turned back a quarter, their shift -- bone 1 -- down
        // to the floor), the arms flung out; held there. Up: onto his knees, up, the guard
        CharacterAnim.Key Lying(int ms, float back, float drop, params (int Bone, float X, float Y, float Z)[] turns)
        {
            var k = Key(stand, ms, turns);
            back *= t.DownBack / 96;
            k.Bones[2] = (0, k.Bones[2].Value + new Vector3(-back, 0, 0));
            if (t.Tail > 0 && t.Tail < k.Bones.Count && k.Bones[t.Tail].Type == 0) k.Bones[t.Tail] = (0, k.Bones[t.Tail].Value + new Vector3(back, 0, 0));
            return Shifted(k, -drop);
        }
        (int, float, float, float)[] Flung(float arms) => new[] { (r.RUpper, 0f, 0f, arms * r.UpSign), (r.LUpper, 0f, 0f, -arms * r.UpSign), RBend(20), LBend(20), Head(-10), RLeg(20), LLeg(28) };
        var down = new CharacterAnim { Generic = Down, Name = "knocked down", LoopFrame = 3 };
        down.Keys.Add(Key(stand, 1, Fists(0)));
        down.Keys.Add(Lying(180, 30, 40, Flung(35)));
        down.Keys.Add(Lying(220, 70, t.Hips * 0.6f, Flung(60)));
        down.Keys.Add(Lying(160, 96, t.Hips, Flung(75)));
        down.Keys.Add(Lying(800, 96, t.Hips, Flung(78)));
        var up = new CharacterAnim { Generic = Up, Name = "getting up", LoopFrame = 3 };
        up.Keys.Add(Lying(1, 96, t.Hips, Flung(75)));
        up.Keys.Add(Lying(320, 45, t.Hips * 0.7f, RFwd(F * 0.46f), LFwd(F * 0.46f), RBend(B * 0.35f), LBend(B * 0.35f), Chest(30, 0), RLeg(70), LLeg(70)));
        up.Keys.Add(Lying(300, 5, t.Hips * 0.3f, RFwd(F * 0.77f), LFwd(F * 0.77f), RBend(B * 0.78f), LBend(B * 0.78f), Chest(24, 0), RLeg(35), LLeg(30)));
        up.Keys.Add(Key(stand, 260, Fists(0)));
        return new List<CharacterAnim>
        {
            guard, hop, WindOf(Wind, true, "wind"), PunchOf(Punch, true, "punch"), WindOf(WindLeft, false, "wind left"), PunchOf(PunchLeft, false, "punch left"), upper,
            duck, down, up,
        };
    }
    public static List<CharacterAnim> MakeBruno(byte[] standAnim) => Make(Rig, KangarooTune, standAnim);

    // Bruno's body: the kangaroo's (BODY.HQR 308), its shirt off, in blue shorts -- its hips' polygons and its legs' down to ShortsHem, the hips' top and
    // its belly's front a white waistband -- and red boxing gloves on its hands, a white cuff at each wrist (on the hand's bone: they go
    // where the hand goes)
    public static Body MakeBrunoBody(byte[] kangaroo)
    {
        var body = Body.Read(kangaroo, 2);
        body.Lit = true;
        // (more points than the classic engine's 550 -- the gloves: drawn by LBA Racing Adventure's own engine, 1,100)
        body.LimitOverride = 1100;
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            var bone = BoneOf(f.Points[0]);
            var y = f.Points.Average(p => world[p].Y);
            var clothed = bone is KHips or KChestLow or KChest or KArmR or KArmL or KBellyFront;
            if (f.Texture is not null)
            {
                // (the shirt's print is a texture: off with it -- the chest its fur, the hips the shorts below)
                if (!clothed) continue;
                f = f with { Texture = null, Material = -1, Lba2Type = -1, Colour = Fur };
                body.Faces[i] = f;
            }
            if (bone == KBellyFront || (bone == KHips && y > WaistLow)) body.Faces[i] = f with { Colour = WaistWhite };
            else if (bone == KHips || ((bone == KLegR || bone == KLegL) && y > ShortsHem)) body.Faces[i] = f with { Colour = ShortsBlue };
            else if ((bone is KChestLow or KChest or KArmR or KArmL) && f.Colour is >= 32 and < 48 or >= 96 and < 112) body.Faces[i] = f with { Colour = Fur };
        }
        foreach (var hand in new[] { KHandR, KHandL })
        {
            var b = body.Bones[hand];
            var wrist = world[b.Pivot];
            var tip = Enumerable.Range(b.Start, b.Count).Select(i => world[i]).OrderByDescending(v => Vector3.Distance(v, wrist)).First();
            var axis = Vector3.Normalize(tip - wrist);
            var u = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ));
            var w = Vector3.Cross(axis, u);
            GolumProps.AddPart(body, hand, m =>
            {
                HotelKit.Lathe(m, wrist, axis, u, w, new[] { (0f, -34f), (50f, -34f), (55f, -28f), (55f, 4f), (0f, 4f) }, 10, _ => CuffWhite);
                HotelKit.Lathe(m, wrist, axis, u, w, new[] { (0f, 2f), (58f, 2f), (76f, 26f), (86f, 70f), (82f, 118f), (62f, 152f), (32f, 170f), (0f, 174f) }, 10, _ => GloveRed);
            });
            world = body.World();
        }
        return body;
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
        // the flip: his hips (bone 2) turned once round forward, a third of it as he leaves the floor and as he opens out again, the knees
        // up to his chest and the arms round them in between. He turns about his middle, FlipMiddle over his hips: they go round it
        void Tuck(Action<int, float, float, float> set, float turned)
        {
            set(2, turned, 0, 0); set(3, 50, 0, 0); set(14, 38, 0, 0);
            set(4, -62, 0, -6); set(5, -62, 0, 0); set(6, -62, 0, 6); set(7, -62, 0, 0);
            set(8, -118, 0, 0); set(9, 128, 0, 0); set(10, 10, 0, 0); set(11, -118, 0, 0); set(12, 128, 0, 0); set(13, 10, 0, 0);
        }
        static CharacterAnim.Key Round(CharacterAnim.Key k, float turned)
        {
            const float FlipMiddle = 170;
            var (sin, cos) = MathF.SinCos(turned * MathF.PI / 180);
            k.Bones[1] = (1, k.Bones[1].Value + new Vector3(0, FlipMiddle * (1 - cos), -FlipMiddle * sin));
            return k;
        }
        void Crouch(Action<int, float, float, float> set, float lean, float arms)
        {
            set(3, lean, 0, 0); set(14, -lean * 0.6f, 0, 0);
            set(4, arms, 0, 8); set(5, -18, 0, 0); set(6, arms, 0, -8); set(7, -18, 0, 0);
            set(8, -58, 0, 0); set(9, 100, 0, 0); set(10, -42, 0, 0); set(11, -58, 0, 0); set(12, 100, 0, 0); set(13, -42, 0, 0);
        }
        var flip = new CharacterAnim { Generic = TFlip, Name = "flip over the ropes", LoopFrame = 8 };
        flip.Keys.Add(HeroKey(1, 0, set => { }));
        flip.Keys.Add(HeroKey(FlipCrouchMs, -165, set => Crouch(set, 20, 48)));
        flip.Keys.Add(HeroKey(FlipAirMs * 15 / 100, 0, set =>
        {
            set(2, 22, 0, 0); set(3, 4, 0, 0); set(14, 4, 0, 0);
            set(4, -150, 0, 6); set(5, -14, 0, 0); set(6, -150, 0, -6); set(7, -14, 0, 0);
            set(8, 6, 0, 0); set(9, 10, 0, 0); set(10, 34, 0, 0); set(11, 6, 0, 0); set(12, 10, 0, 0); set(13, 34, 0, 0);
        }));
        flip.Keys.Add(Round(HeroKey(FlipAirMs * 17 / 100, 0, set => Tuck(set, 105)), 105));
        flip.Keys.Add(Round(HeroKey(FlipAirMs * 17 / 100, 0, set => Tuck(set, 200)), 200));
        flip.Keys.Add(Round(HeroKey(FlipAirMs * 17 / 100, 0, set => Tuck(set, 285)), 285));
        flip.Keys.Add(HeroKey(FlipAirMs - FlipAirMs * 15 / 100 - 3 * (FlipAirMs * 17 / 100), 0, set =>
        {
            set(2, 350, 0, 0); set(3, 14, 0, 0); set(14, 6, 0, 0);
            set(4, -48, 0, 22); set(5, -14, 0, 0); set(6, -48, 0, -22); set(7, -14, 0, 0);
            set(8, -30, 0, 0); set(9, 24, 0, 0); set(10, 4, 0, 0); set(11, -30, 0, 0); set(12, 24, 0, 0); set(13, 4, 0, 0);
        }));
        flip.Keys.Add(HeroKey(FlipLandMs * 40 / 100, -150, set => Crouch(set, 26, -40)));
        flip.Keys.Add(HeroKey(FlipLandMs - FlipLandMs * 40 / 100, 0, set => { set(4, -6, 0, 2); set(6, -6, 0, -2); }));
        return new List<CharacterAnim> { guard, upper, duck, down, up, flip };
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
        if (ent is null) log.Add($"Bruno's boxing: no entity {Entity} (the kangaroos')");
        else
        {
            // (his body: the kangaroo's in his gloves and shorts, the entity's BrunoBody)
            if (!ent.Bodies.Any(x => x.Generic == BrunoBody))
            {
                var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
                var body = MakeBrunoBody(HqrArchive.Open(bodyPath).Read(Rig.Body));
                var bodyIndex = HqrArchive.CountEntries(bodyPath);
                HqrWriter.AppendToFile(bodyPath, body.Write());
                table = Citadel.CitadelProps.WithBodyBox(table, Entity, BrunoBody, bodyIndex, BrunoBox);
                log.Add($"Bruno: the kangaroo, its shirt off, in red boxing gloves and blue shorts -- entity {Entity}'s body {BrunoBody} (BODY.HQR {bodyIndex}, {body.Vertices.Count} points, {body.Faces.Count} polygons)");
            }
            foreach (var a in MakeBruno(HqrArchive.Open(animPath).Read(Rig.Stand)))
            {
                if (ent.Anims.Any(x => x.Generic == a.Generic)) continue;
                file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(a.Write(Rig.Bones)));
                table = RaceTrackJumpAnim.WithAnim(table, Entity, a.Generic, at);
                added.Add($"{a.Name} {a.Generic} (ANIM.HQR {at})");
                at++;
            }
            if (added.Count > 0) log.Add($"Bruno's boxing: the kangaroo (entity {Entity}) -- {string.Join(", ", added)}");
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
        if (added.Count + heroAdded.Count > 0) File.WriteAllBytes(animPath, file);
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return log;
    }
}

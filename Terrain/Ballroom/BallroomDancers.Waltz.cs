using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain.Ballroom;

// The waltz: each partner's animation made for its own body from one routine, in place -- the engine carries the couple round the floor and
// turns it, setting each partner its hold out from the couple's middle facing the other (BallroomRoom's dance_couple=) -- two bars long
// (2,400 ms, six beats at 150 a minute), looping:
//   - the box step: the leader forward on his left foot (1), side on his right (2), closing his left to it (3), back on his right (4), side
//     on his left (5), closing his right (6); the follower the same mirrored -- back on her right as he comes forward on his left -- so
//     their bodies, moving together, keep the same way apart;
//   - rise and fall: down on each first beat, knees giving, rising through the second onto the toes on the third, lowering at its end;
//   - a little sway with each bar; the heads turned a little to the left;
//   - the hold: a closed hold (his left hand raised out to the side holding her right, his right on her back at her left shoulder blade, her
//     left on his right shoulder), or -- partners too round or short in the arm to reach round one another (Grobos, Spheros, a Wannie) --
//     both hands joined between them; the Mosquibees, who have no arms, dance apart, face to face, their wings stirring.
// Each hand and foot is put where it belongs at each half beat (twelve keyframes) and the bones' turns found for it (BallroomDancers.Reach),
// the hands' places taken from both partners' bodies, so they meet whatever the pair's sizes.
internal static partial class BallroomDancers
{
    public enum Hold { Closed, Hands, Apart }

    // A body's measures for the hold, as it stands: its shoulders (the upper arms' pivots), arm's reach (shoulder to grip), its chest's
    // front and back at the shoulder blades' height, its hips' joint height, ankles (rest), the foot's length
    internal sealed class Frame
    {
        public Vector3 ShoulderL, ShoulderR, AnkleL, AnkleR;
        public float Reach, ChestFront, Back, BladeY, HipY, Height, FootLength, Belly, Top, HeadFront;
        public bool Arms, Knees;
    }

    internal static Frame FrameOf(Skeleton k, Rig r)
    {
        var f = new Frame { Height = k.Rest.Max(v => v.Y) };
        f.Arms = r.ArmL.Length == 3 && r.ArmL[1] >= 0 && r.ArmR.Length == 3 && r.ArmR[1] >= 0;
        f.HipY = k.RestPivot(r.LegL[0]).Y;
        f.Knees = r.LegL[2] >= 0;
        Vector3 Ankle(int[] leg) => leg[2] >= 0 ? k.RestPivot(leg[2]) : k.RestPivot(leg[1]);
        f.AnkleL = Ankle(r.LegL); f.AnkleR = Ankle(r.LegR);
        var foot = r.LegL[2] >= 0 ? r.LegL[2] : r.LegL[1];
        f.FootLength = MathF.Max(40, k.PointsOf(foot).Select(i => k.Rest[i].Z).DefaultIfEmpty(60).Max() - f.AnkleL.Z);
        var torso = new HashSet<int> { r.Torso, r.Hips };
        if (r.Chest >= 0) torso.Add(r.Chest);
        if (f.Arms)
        {
            f.ShoulderL = k.RestPivot(r.ArmL[0]); f.ShoulderR = k.RestPivot(r.ArmR[0]);
            f.Reach = Vector3.Distance(f.ShoulderL, k.RestPivot(r.ArmL[1])) + Vector3.Distance(k.RestPivot(r.ArmL[1]), Grip(k, r.ArmL));
        }
        else
        {
            var top = k.RestPivot(r.Head);
            f.ShoulderL = top + new Vector3(80, -60, 0); f.ShoulderR = top + new Vector3(-80, -60, 0);
        }
        f.BladeY = f.ShoulderL.Y - (f.ShoulderL.Y - f.HipY) * 0.15f;
        var near = Enumerable.Range(0, k.Rest.Length).Where(i => torso.Contains(k.Parts.Points[i].Bone) && MathF.Abs(k.Rest[i].Y - f.BladeY) < 90).Select(i => k.Rest[i]).ToList();
        if (near.Count == 0) near = Enumerable.Range(0, k.Rest.Length).Where(i => torso.Contains(k.Parts.Points[i].Bone)).Select(i => k.Rest[i]).ToList();
        f.ChestFront = near.Max(v => v.Z); f.Back = near.Min(v => v.Z);
        // (the body's front lower down -- a Grobo's belly, a Wannie's -- and the top of its shoulders)
        var body = Enumerable.Range(0, k.Rest.Length).Where(i => torso.Contains(k.Parts.Points[i].Bone) && k.Rest[i].Y > f.HipY * 0.8f).Select(i => k.Rest[i]).ToList();
        f.Belly = body.Count > 0 ? body.Max(v => v.Z) : f.ChestFront;
        // (the head's front: its snout, a Grobo's trunk)
        var head = Subtree(k, r.Head).Where(b => !r.ArmL.Contains(b) && !r.ArmR.Contains(b)).ToHashSet();
        f.HeadFront = Enumerable.Range(0, k.Rest.Length).Where(i => head.Contains(k.Parts.Points[i].Bone) && k.Rest[i].Y > f.HipY).Select(i => k.Rest[i].Z).DefaultIfEmpty(f.ChestFront).Max();
        f.Top = Enumerable.Range(0, k.Rest.Length).Where(i => torso.Contains(k.Parts.Points[i].Bone) && MathF.Abs(k.Rest[i].X - f.ShoulderR.X) < 80).Select(i => k.Rest[i].Y).DefaultIfEmpty(f.ShoulderR.Y).Max();
        return f;
    }

    // ---- the couple's hold: how far apart (each partner Hold from the middle), the hands' places --------------------------------------

    internal sealed record CoupleHold(int Hold, Vector3 Joined, Vector3 OtherJoined, Vector3 OnBack, Vector3 OnShoulder, float Step, float Down, float Up);

    // (the places are the leader's, he at the middle's -Hold facing +z, she at +Hold facing him; each partner's own: Mine/Hers)
    internal static CoupleHold HoldFor(Frame l, Frame f, Hold hold, int forced = 0)
    {
        var step = Math.Clamp(0.14f * MathF.Min(l.HipY, f.HipY), 30, 90);
        var down = l.Knees && f.Knees ? 0.05f * MathF.Min(l.HipY, f.HipY) : 0;
        var up = l.Knees && f.Knees ? 0.03f * MathF.Min(l.HipY, f.HipY) : 0;
        // (as near as their fronts let them: chest to chest, a little apart)
        var d = MathF.Max(l.ChestFront + f.ChestFront + 30, MathF.Max(l.Belly, l.ChestFront) + MathF.Max(f.Belly, f.ChestFront) + 20);
        if (hold == Hold.Apart) d = MathF.Max(MathF.Max(d, 760), (l.HeadFront + f.HeadFront) * 0.8f + 60);
        if (hold == Hold.Hands)
        {
            // (far enough for their bellies and, as far as their arms let them, for their heads -- turned aside, a Grobo's trunk or a Wannie's
            // snout passes the other's -- near enough for their hands to meet between them)
            var most = l.ShoulderL.Z + l.Reach * 0.85f + f.ShoulderL.Z + f.Reach * 0.85f;
            d = MathF.Max(d, MathF.Min(most, (l.HeadFront + f.HeadFront) * 0.75f));
        }
        if (forced > 0) d = forced * 2;
        var hy = MathF.Min(l.ShoulderL.Y, f.ShoulderR.Y);
        Vector3 joined, other = Vector3.Zero, back = Vector3.Zero, shoulder = Vector3.Zero;
        if (hold == Hold.Closed)
        {
            // his left hand and her right, raised out to the side between them: at about her shoulders' height and a little over
            var reach = MathF.Min(l.Reach, f.Reach);
            joined = new Vector3(l.ShoulderL.X + reach * 0.42f, hy + reach * 0.32f, d * 0.5f);
            // his right hand on her back, at her left shoulder blade (hers: +x, her back -z; his: -x, d - z)
            back = new Vector3(-f.ShoulderL.X * 0.45f, f.BladeY, d - (f.Back - 8));
            // her left hand on his right shoulder, its top, a little to the front
            shoulder = new Vector3(l.ShoulderR.X * 0.9f, l.Top + 10, l.ShoulderR.Z + 20);
        }
        else
        {
            // both hands joined between them, a little out to each side, lower than the shoulders
            var x = (l.ShoulderL.X + f.ShoulderL.X) * 0.5f + 25;
            var y = hy - MathF.Min(l.Reach, f.Reach) * 0.25f;
            joined = new Vector3(x, y, d * 0.5f);
            other = new Vector3(-x, y, d * 0.5f);
        }
        return new CoupleHold((int)MathF.Round(d / 2), joined, other, back, shoulder, step, down, up);
    }

    // ---- the routine --------------------------------------------------------------------------------------------------------------

    public const int WaltzKeys = 12, WaltzKeyMs = 200;

    // The box step's places at each keyframe (half beats), the leader's: his body's middle (x, z) and each foot's offset from where it
    // stands, the foot in the air (L or R: lifted half way through its step)
    private static (Vector2 Middle, Vector2 FootL, Vector2 FootR, float LiftL, float LiftR) BoxAt(int key, float a)
    {
        var h = a / 2;
        // (at each beat's end: where the feet are)
        Vector2[] footL = { new(h, -h), new(h, h), new(h, h), new(-h, h), new(-h, h), new(h, -h), new(h, -h) };
        Vector2[] footR = { new(h, -h), new(h, -h), new(-h, h), new(-h, h), new(-h, -h), new(-h, -h), new(h, -h) };
        var beat = key / 2;
        var half = key % 2 == 1;
        Vector2 Mid(int b) => (footL[b] + footR[b]) / 2;
        if (!half) return (Mid(beat), footL[beat], footR[beat], 0, 0);
        // (half way through the beat: the moving foot half way and lifted, the body half way)
        var fl = (footL[beat] + footL[beat + 1]) / 2;
        var fr = (footR[beat] + footR[beat + 1]) / 2;
        var movesL = footL[beat] != footL[beat + 1];
        return ((Mid(beat) + Mid(beat + 1)) / 2, fl, fr, movesL ? 1 : 0, movesL ? 0 : 1);
    }

    // Rise and fall at each keyframe: down on the first beat of each bar, up through the second, on the toes on the third
    private static (float Rise, float Heels) RiseAt(int key, float down, float up)
    {
        var t = key % 6;
        return t switch
        {
            0 => (-down, 0),
            1 => (-down * 0.4f, 0),
            2 => (up * 0.3f, up * 0.3f + 4),
            3 => (up * 0.8f, up * 0.8f + 8),
            4 => (up, up + 10),
            _ => (up * 0.2f, up * 0.2f + 4),
        };
    }

    // A partner's waltz: `leader` his or hers; the hold's places (the leader's, CoupleHold's) -- each partner's in its own place
    internal static CharacterAnim Waltz(Skeleton k, Rig r, Frame me, bool leader, Hold hold, CoupleHold c, int generic, string name)
    {
        var anim = new CharacterAnim { Generic = generic, Name = name };
        var d = c.Hold * 2f;
        // (a place of the leader's in this partner's own: the follower's is turned half round, from +d)
        Vector3 Mine(Vector3 his) => leader ? his : new Vector3(-his.X, his.Y, d - his.Z);
        Vector2 Mine2(Vector2 his) => leader ? his : -his;
        var gripL = r.ArmL.Length == 3 && r.ArmL[1] >= 0 ? Grip(k, r.ArmL) : Vector3.Zero;
        var gripR = r.ArmR.Length == 3 && r.ArmR[1] >= 0 ? Grip(k, r.ArmR) : Vector3.Zero;
        for (var key = 0; key < WaltzKeys; key++)
        {
            var bones = Enumerable.Range(0, k.Bones).Select(_ => (0, Vector3.Zero)).ToList();
            var box = BoxAt(key, c.Step);
            var (rise, heels) = RiseAt(key, c.Down, c.Up);
            var middle = Mine2(box.Middle);
            // (the follower's left foot does what his right does, and her right his left)
            var footL = Mine2(leader ? box.FootL : box.FootR);
            var footR = Mine2(leader ? box.FootR : box.FootL);
            var liftL = leader ? box.LiftL : box.LiftR;
            var liftR = leader ? box.LiftR : box.LiftL;
            var bar = key < 6 ? 1f : -1f;
            var swayPhase = MathF.Sin(key * MathF.PI / 6);
            // the body: shifted over its feet, up or down
            bones[r.Root] = (1, new Vector3(middle.X, rise, middle.Y));
            // its hips a little turned and swaying (the skirt with them), its upper body swaying with the bar, the follower's arched back
            // a little; heads turned to the left
            if (r.Hips != r.Head) Set(bones, r.Hips, new Vector3(0, 4 * swayPhase, 2.5f * swayPhase));
            if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(leader ? 0 : -5, 0, -3 * swayPhase));
            if (r.Chest >= 0 && r.Chest != r.Head) Set(bones, r.Chest, new Vector3(leader ? 0 : -3, 0, -1.5f * swayPhase));
            // (turned further if its head reaches past the middle: a trunk or a snout)
            var look = hold == Hold.Apart || me.HeadFront > c.Hold * 1.1f ? 30 : 16;
            if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(leader ? -3 : -8, look, leader ? 0 : 4));
            else if (r.Head == r.Hips) Set(bones, r.Head, new Vector3(0, 6 * swayPhase, 3 * swayPhase));
            // the legs: each foot where the box step has it, the swinging one lifted, heels raised on the toes
            var lift = 0.07f * me.HipY;
            Leg(k, r, me, bones, r.LegL, me.AnkleL + new Vector3(footL.X, liftL * lift + heels, footL.Y), heels, liftL);
            Leg(k, r, me, bones, r.LegR, me.AnkleR + new Vector3(footR.X, liftR * lift + heels, footR.Y), heels, liftR);
            // the arms: in the hold, its places moving with the bodies (both shifted alike), up and down with them
            var shift = new Vector3(box.Middle.X, rise, box.Middle.Y);
            if (hold == Hold.Closed && me.Arms)
            {
                if (leader)
                {
                    Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, c.Joined + shift, new Vector3(0.6f, -1, -0.5f));
                    Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, c.OnBack + shift, new Vector3(-1, 0.25f, -0.4f));
                }
                else
                {
                    Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, Mine(c.Joined + shift), new Vector3(-0.6f, -1, -0.5f));
                    Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, Mine(c.OnShoulder + shift), new Vector3(1, -0.4f, -0.3f));
                }
            }
            else if (hold == Hold.Hands && me.Arms)
            {
                // (his left with her right, his right with her left)
                var a = leader ? c.Joined : c.OtherJoined;
                var b = leader ? c.OtherJoined : c.Joined;
                Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, Mine(a + shift), new Vector3(1, -1, -0.6f));
                Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, Mine(b + shift), new Vector3(-1, -1, -0.6f));
            }
            else if (hold == Hold.Apart && me.Arms)
            {
                // (apart, as in a minuet: both hands raised a little forward and out, towards the partner, rising and falling with the step)
                foreach (var (arm, grip, side) in new[] { (r.ArmL, gripL, 1f), (r.ArmR, gripR, -1f) })
                {
                    var sh = side > 0 ? me.ShoulderL : me.ShoulderR;
                    var at = sh + new Vector3(side * (35 + me.Reach * 0.25f), -me.Reach * 0.3f, me.Reach * 0.6f) + new Vector3(middle.X, rise, middle.Y);
                    Reach(k, bones, arm[0], arm[1], grip, at, new Vector3(side, -1, -0.4f));
                }
            }
            Wings(k, r, bones, key);
            anim.Keys.Add(new CharacterAnim.Key { Milliseconds = WaltzKeyMs, Bones = bones });
        }
        anim.LoopFrame = 0;
        return anim;
    }

    private static void Set(List<(int Type, Vector3 Value)> bones, int bone, Vector3 v)
    {
        if (bone > 0 && bone < bones.Count) bones[bone] = (0, bones[bone].Value + v);
    }

    // A leg's foot to its place: the knee bent forward; the foot kept level, its toes down as the heel rises
    internal static void Leg(Skeleton k, Rig r, Frame me, List<(int Type, Vector3 Value)> bones, int[] leg, Vector3 ankle, float heels, float lift)
    {
        if (leg[1] < 0) return;
        if (leg[2] >= 0)
        {
            Reach(k, bones, leg[0], leg[1], k.RestPivot(leg[2]), ankle, new Vector3(0, 0.1f, 1));
            var pitch = MathF.Asin(Math.Clamp(heels / me.FootLength, 0, 0.8f)) * 180 / MathF.PI + lift * 8;
            var s = k.Pose(bones);
            double ca = Math.Cos(pitch * Math.PI / 180), sa = Math.Sin(pitch * Math.PI / 180);
            bones[leg[2]] = k.Frame(s, leg[2], new[] { 1, 0, 0, 0, ca, -sa, 0, sa, ca });
        }
        else
        {
            // (a leg of one bone and a foot -- a Grobo's: the leg aimed at the ankle's place, the foot kept level)
            var s = k.Pose(bones);
            bones[leg[0]] = k.Aim(s, leg[0], k.RestPivot(leg[1]) - k.RestPivot(leg[0]), ankle - s.Origin[leg[0]]);
            s = k.Pose(bones);
            bones[leg[1]] = k.Frame(s, leg[1], new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 });
        }
    }

    // A Mosquibee's wings (the bones behind its body at its sides): stirring, a beat each
    private static void Wings(Skeleton k, Rig r, List<(int Type, Vector3 Value)> bones, int key)
    {
        if (r.ArmL.Length > 0) return;
        for (var b = 2; b < k.Bones; b++)
        {
            if (k.Parent[b] != r.Hips) continue;
            var pts = k.PointsOf(b).Select(i => k.Rest[i]).ToList();
            if (pts.Count < 4 || pts.Average(v => v.Z) > -150) continue;
            var side = k.RestPivot(b).X > 0 ? 1 : -1;
            Set(bones, b, new Vector3(-10, side * (25 + 15 * MathF.Sin(key * MathF.PI / 2)), side * 10));
        }
    }

    // A bone and all below it
    internal static IEnumerable<int> Subtree(Skeleton k, int bone)
    {
        yield return bone;
        for (var b = bone + 1; b < k.Bones; b++)
        {
            var a = k.Parent[b];
            while (a > bone) a = k.Parent[a];
            if (a == bone) yield return b;
        }
    }
}

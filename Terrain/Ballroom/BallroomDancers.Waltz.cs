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
    public enum Hold { Closed, Hands, Apart, Cheek, Trunks }

    // A body's measures for the hold, as it stands: its shoulders (the upper arms' pivots), arm's reach (shoulder to grip), its chest's
    // front and back at the shoulder blades' height, its hips' joint height, ankles (rest), the foot's length
    internal sealed class Frame
    {
        public Vector3 ShoulderL, ShoulderR, AnkleL, AnkleR;
        public float Reach, ChestFront, Back, BladeY, HipY, Height, FootLength, Belly, Top, HeadFront, HeadHalf, Muzzle, HeadY;
        // (a trunk's bones, root to tip, if the head has one: a chain of bones hanging from the head's front -- the Grobos')
        public int[] Trunk = Array.Empty<int>();
        // (its root's pivot and its length along its bones to the tip)
        public Vector3 TrunkRoot;
        public float TrunkLength;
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
        // (the foot and what hangs from it: a shoe of its own)
        f.FootLength = MathF.Max(40, Subtree(k, foot).SelectMany(k.PointsOf).Select(i => k.Rest[i].Z).DefaultIfEmpty(60).Max() - f.AnkleL.Z);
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
        // (the head's own front, without what hangs from it, its pivot's height; its trunk)
        f.Muzzle = k.PointsOf(r.Head).Select(i => k.Rest[i].Z).DefaultIfEmpty(f.ChestFront).Max();
        f.HeadY = k.RestPivot(r.Head).Y;
        f.Trunk = TrunkOf(k, r);
        if (f.Trunk.Length > 0)
        {
            f.TrunkRoot = k.RestPivot(f.Trunk[0]);
            for (var j = 1; j < f.Trunk.Length; j++) f.TrunkLength += Vector3.Distance(k.RestPivot(f.Trunk[j - 1]), k.RestPivot(f.Trunk[j]));
            var last = f.Trunk[^1];
            f.TrunkLength += k.PointsOf(last).Select(i => Vector3.Distance(k.Rest[i], k.RestPivot(last))).DefaultIfEmpty(0).Max();
        }
        // (and its half width, its eyes and ears as well)
        f.HeadHalf = Enumerable.Range(0, k.Rest.Length).Where(i => head.Contains(k.Parts.Points[i].Bone) && k.Rest[i].Y > f.HipY && k.Rest[i].Z < f.HeadFront - 150).Select(i => MathF.Abs(k.Rest[i].X)).DefaultIfEmpty(100).Max();
        f.Top = Enumerable.Range(0, k.Rest.Length).Where(i => torso.Contains(k.Parts.Points[i].Bone) && MathF.Abs(k.Rest[i].X - f.ShoulderR.X) < 80).Select(i => k.Rest[i].Y).DefaultIfEmpty(f.ShoulderR.Y).Max();
        return f;
    }

    // ---- the couple's hold: how far apart (each partner Hold from the middle), the hands' places --------------------------------------

    // How a couple dances: each partner's way out from the middle (Hold) and to its own left (Offset: the partners right side to right side,
    // as a closed hold has them, when their heads are too big to pass otherwise), the hands' places, the rise and fall, one turn every
    // TurnMs as the couple goes Pace a second along the line of dance (0: turning on a spot of the floor of its own)
    internal sealed record CoupleHold(int Hold, Vector3 Joined, Vector3 OtherJoined, Vector3 OnBack, Vector3 OnShoulder, float Step, float Down, float Up,
        float Offset = 0, int TurnMs = BallroomRoom.TurnMs, float Pace = BallroomRoom.LinePace);

    // (the places are the leader's, he at the middle's -Hold facing +z, she at +Hold facing him; each partner's own: Mine/Hers)
    internal static CoupleHold HoldFor(Frame l, Frame f, Hold hold, int forced = 0, bool spot = false)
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
        // (cheek to cheek, partners with no arms -- the Mosquibees: each its head's breadth to its own left so the heads pass side by side, as
        // near as their bodies let them)
        var offset = 0f;
        if (hold == Hold.Cheek)
        {
            offset = MathF.Max(l.HeadHalf, f.HeadHalf) + 15;
            d = l.ChestFront + f.ChestFront + 60;
        }
        // (trunks linked, partners whose arms can't reach each other past their heads -- the Grobos: face to face, the trunks' roots a
        // trunk's length apart, so that the trunks rise in an arch to meet over the middle, the heads well clear of each other)
        if (hold == Hold.Trunks) d = MathF.Max(l.TrunkRoot.Z + f.TrunkRoot.Z + (l.TrunkLength + f.TrunkLength) * 0.375f, l.Muzzle + f.Muzzle + 120);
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
        else if (hold == Hold.Trunks)
        {
            // the trunks' tips meeting over the middle, raised to the eyes' height, each a little past it and to its own left so that they
            // link (his: joined; hers: the other, in his places)
            var gap = d - l.TrunkRoot.Z - f.TrunkRoot.Z;
            var len = MathF.Min(l.TrunkLength, f.TrunkLength);
            var y = MathF.Max(l.TrunkRoot.Y, f.TrunkRoot.Y) + MathF.Sqrt(MathF.Max(0, len * len - gap * gap * 0.25f)) * 0.5f;
            joined = new Vector3(30, y, d * 0.5f + 40);
            other = new Vector3(-30, y, d * 0.5f - 40);
        }
        else
        {
            // both hands joined between them, a little out to each side, lower than the shoulders
            var x = (l.ShoulderL.X + f.ShoulderL.X) * 0.5f + 25;
            var y = hy - MathF.Min(l.Reach, f.Reach) * 0.25f;
            joined = new Vector3(x, y, d * 0.5f);
            other = new Vector3(-x, y, d * 0.5f);
        }
        return new CoupleHold((int)MathF.Round(d / 2), joined, other, back, shoulder, step, down, up, offset,
            spot ? BallroomRoom.SpotTurnMs : BallroomRoom.TurnMs, spot ? 0 : BallroomRoom.LinePace);
    }

    // ---- the routine --------------------------------------------------------------------------------------------------------------

    // (the band's and the guests' loops: twelve keys of 200 ms, two bars)
    public const int WaltzKeys = 12, WaltzKeyMs = 200;
    // The waltz's own: two bars -- one turn of the couple, BallroomRoom.TurnMs -- in keys of 100 ms, so that a foot bearing weight, which
    // the engine's carrying turns and moves under the body, is followed closely between keys (the engine sets each dancer's key from its
    // couple's own clock: RACEDANCE.CPP)
    public const int DanceKeyMs = 100, DanceKeys = BallroomRoom.TurnMs / DanceKeyMs;

    // ---- the engine's carrying of a couple (RACEDANCE.CPP), the line of dance along +x: at its clock `phi` (ms) the couple's middle has
    // come `pace` a second along it, the leader at the middle + hold (cos a, sin a), a = pi + a turn every `turnMs` (he starts behind the
    // middle facing along the line), the follower opposite, each facing the other -- where each is (x, z) and its turn (theta: facing
    // (sin theta, cos theta), the engine's beta)
    internal static (Vector2 At, float Theta) Carried(bool leader, float phi, float hold, float turnMs, float pace)
    {
        var a = MathF.PI + MathF.Tau * phi / turnMs;
        var o = hold * new Vector2(MathF.Cos(a), MathF.Sin(a));
        var middle = new Vector2(pace * phi / 1000f, 0);
        var face = leader ? -o : o;
        return (leader ? middle + o : middle - o, MathF.Atan2(face.X, face.Y));
    }

    // A place in a body's own frame (x its left, z its front) on the floor, the body at `at` turned theta; and back
    internal static Vector2 ToWorld(Vector2 q, Vector2 at, float theta)
    {
        float c = MathF.Cos(theta), s = MathF.Sin(theta);
        return at + new Vector2(q.X * c + q.Y * s, -q.X * s + q.Y * c);
    }
    internal static Vector2 ToLocal(Vector2 w, Vector2 at, float theta)
    {
        float c = MathF.Cos(theta), s = MathF.Sin(theta);
        var d = w - at;
        return new Vector2(d.X * c - d.Y * s, d.X * s + d.Y * c);
    }

    // The feet: a step on every beat, the feet by turns (the leader's left on the first, the follower's right), each set down at the beat's
    // end where -- half way through the beat it then bears the weight -- it stands under its hip, and kept there on the floor however the
    // engine moves and turns the body over it; lifted off at that beat's end and swung through the next to its next place. So the steps
    // are the couple's going round and turning, as a waltz's are, and no foot slides while it bears weight.
    internal sealed class Steps
    {
        private readonly bool leader;
        private readonly CoupleHold c;
        private readonly Vector2 restL, restR;
        public Steps(bool leader, CoupleHold c, Frame me)
        {
            this.leader = leader;
            this.c = c;
            // (the feet a little nearer together than the body stands: a dancer's; under the body where its hold sets it)
            restL = new Vector2(me.AnkleL.X * 0.85f + c.Offset, me.AnkleL.Z);
            restR = new Vector2(me.AnkleR.X * 0.85f + c.Offset, me.AnkleR.Z);
        }

        private (Vector2 At, float Theta) Body(float phi) => Carried(leader, phi, c.Hold, c.TurnMs, c.Pace);
        // (does the left foot step on beat b? the leader's on the bar's first, third, then second -- every other beat; the follower's right)
        private bool LeftSteps(int beat) => ((beat % 2) + 2) % 2 == (leader ? 0 : 1);
        // the foot's place on the floor and its turn while it bears weight through beat `beat`
        private (Vector2 W, float Theta) Down(bool left, int beat)
        {
            var (at, theta) = Body((beat + 0.5f) * BallroomRoom.BeatMs);
            return (ToWorld(left ? restL : restR, at, theta), theta);
        }

        // A foot's place in the body's own frame at `phi`, how high it is lifted (0 down, 1 at the top of its swing), its turn about the
        // upright from the body's front (radians, + to the left)
        public (Vector2 Q, float Lift, float Yaw) Foot(bool left, float phi)
        {
            const float B = BallroomRoom.BeatMs;
            var beat = (int)MathF.Floor(phi / B);
            var u = phi / B - beat;
            var (at, theta) = Body(phi);
            if (LeftSteps(beat) != left)
            {
                var (w, t) = Down(left, beat);
                return (ToLocal(w, at, theta), 0, Wrap(t - theta));
            }
            // (swung from where it was lifted, as the body was then, to where it is set down, as the body will be)
            var (w0, t0) = Down(left, beat - 1);
            var (w1, t1) = Down(left, beat + 1);
            var (a0, th0) = Body(beat * B);
            var (a1, th1) = Body((beat + 1) * B);
            var q0 = ToLocal(w0, a0, th0);
            var q1 = ToLocal(w1, a1, th1);
            var e = u * u * (3 - 2 * u);
            return (Vector2.Lerp(q0, q1, e), MathF.Sin(MathF.PI * u), Wrap(t0 - th0) + (Wrap(t1 - th1) - Wrap(t0 - th0)) * e);
        }

        private static float Wrap(float a)
        {
            while (a > MathF.PI) a -= MathF.Tau;
            while (a < -MathF.PI) a += MathF.Tau;
            return Math.Clamp(a, -0.9f, 0.9f);
        }
    }

    // Rise and fall through a bar (phi, ms): down at the first beat, rising through the second, on the toes on the third, lowering at its
    // end -- the body's height and the heels'
    private static (float Rise, float Heels) RiseAt(float phi, float down, float up)
    {
        // (at each half beat through the bar)
        (float Rise, float Heels)[] at =
        {
            (-down, 0), (-down * 0.4f, 0), (up * 0.3f, up * 0.3f + 4), (up * 0.8f, up * 0.8f + 8), (up, up + 10), (up * 0.2f, up * 0.2f + 4), (-down, 0),
        };
        var t = (phi % BallroomRoom.BarMs + BallroomRoom.BarMs) % BallroomRoom.BarMs / (BallroomRoom.BeatMs / 2f);
        var i = Math.Min((int)t, 5);
        var f = t - i;
        return (at[i].Rise + (at[i + 1].Rise - at[i].Rise) * f, at[i].Heels + (at[i + 1].Heels - at[i].Heels) * f);
    }

    // A partner's waltz: `leader` his or hers; the hold's places (the leader's, CoupleHold's) -- each partner's in its own place
    internal static CharacterAnim Waltz(Skeleton k, Rig r, Frame me, bool leader, Hold hold, CoupleHold c, int generic, string name)
    {
        var anim = new CharacterAnim { Generic = generic, Name = name };
        var d = c.Hold * 2f;
        // (a place of the leader's in this partner's own: the follower's is turned half round, from +d)
        Vector3 Mine(Vector3 his) => leader ? his : new Vector3(-his.X, his.Y, d - his.Z);
        var gripL = r.ArmL.Length == 3 && r.ArmL[1] >= 0 ? Grip(k, r.ArmL) : Vector3.Zero;
        var gripR = r.ArmR.Length == 3 && r.ArmR[1] >= 0 ? Grip(k, r.ArmR) : Vector3.Zero;
        var steps = new Steps(leader, c, me);
        for (var key = 0; key < c.TurnMs / DanceKeyMs; key++)
        {
            var phi = key * (float)DanceKeyMs;
            var bones = Enumerable.Range(0, k.Bones).Select(_ => (0, Vector3.Zero)).ToList();
            var (rise, heels) = RiseAt(phi, c.Down, c.Up);
            var fl = steps.Foot(true, phi);
            var fr = steps.Foot(false, phi);
            var swayPhase = MathF.Sin(MathF.Tau * phi / BallroomRoom.TurnMs);
            // the body: over its feet where the engine sets it (its hold's way to the left), up or down -- lower still where a foot bearing
            // weight is far out from under it
            var lift = 0.11f * me.HipY;
            var footL = new Vector3(fl.Q.X, me.AnkleL.Y + fl.Lift * lift + heels, fl.Q.Y);
            var footR = new Vector3(fr.Q.X, me.AnkleR.Y + fr.Lift * lift + heels, fr.Q.Y);
            var shift = new Vector3(c.Offset, rise, 0);
            bones[r.Root] = (1, shift);
            // its hips a little turned and swaying (the skirt with them) -- not where its legs are a bone each, which couldn't keep its feet
            // on the floor under them -- its upper body swaying with the bar, the follower's arched back a little; heads turned to the left
            if (r.Hips != r.Head && me.Knees) Set(bones, r.Hips, new Vector3(0, 4 * swayPhase, 2.5f * swayPhase));
            // (a waddle where they are: the hips rocked over the foot bearing weight, lifting the other with its hip -- a leg of one bone
            // can't bend to lift its foot)
            if (r.Hips != r.Head && !me.Knees) Set(bones, r.Hips, new Vector3(0, 0, Waddle * (fl.Lift - fr.Lift)));
            if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(leader ? 0 : -5, 0, -3 * swayPhase));
            if (r.Chest >= 0 && r.Chest != r.Head) Set(bones, r.Chest, new Vector3(leader ? 0 : -3, 0, -1.5f * swayPhase));
            // (turned further if its head reaches past the middle: a trunk or a snout)
            var look = hold == Hold.Trunks ? 0 : hold == Hold.Apart || me.HeadFront > c.Hold * 1.1f ? 30 : 16;
            if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(leader ? -3 : -8, look, leader ? 0 : 4));
            else if (r.Head == r.Hips) Set(bones, r.Head, new Vector3(0, 6 * swayPhase, 3 * swayPhase));
            // (lowered as the feet bearing weight want it, from where its hips are as it sways)
            var swayed = k.Pose(bones);
            var dl = Lower(k, r.LegL, swayed.Origin[r.LegL[0]], footL, fl.Lift);
            var dr = Lower(k, r.LegR, swayed.Origin[r.LegR[0]], footR, fr.Lift);
            // (legs of a bone each: the body just as high as the foot bearing weight wants it, up or down)
            shift.Y -= me.Knees || fl.Lift == fr.Lift ? MathF.Max(dl, dr) : fl.Lift < fr.Lift ? dl : dr;
            bones[r.Root] = (1, shift);
            // the legs: each foot where the steps have it, the swinging one lifted, heels raised on the toes
            Leg(k, r, me, bones, r.LegL, footL, heels, fl.Lift, fl.Yaw);
            Leg(k, r, me, bones, r.LegR, footR, heels, fr.Lift, fr.Yaw);
            // the arms: in the hold, its places up and down with the bodies (both rise and fall alike; the hold's places are the bodies'
            // middles', not their offsets')
            shift.X = 0;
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
            else if (hold == Hold.Trunks && me.Trunk.Length > 0)
            {
                // (the trunk raised to its place by the partner's; the hands held out to the partner's, short of them)
                Curl(k, bones, me.Trunk, leader ? c.Joined + shift : Mine(c.OtherJoined + shift));
            }
            if ((hold == Hold.Apart || hold == Hold.Trunks) && me.Arms)
            {
                // (apart, as in a minuet: both hands raised a little forward and out, towards the partner, rising and falling with the step)
                foreach (var (arm, grip, side) in new[] { (r.ArmL, gripL, 1f), (r.ArmR, gripR, -1f) })
                {
                    var sh = side > 0 ? me.ShoulderL : me.ShoulderR;
                    var at = sh + new Vector3(side * (35 + me.Reach * 0.25f), -me.Reach * 0.3f, me.Reach * 0.6f) + new Vector3(0, rise, 0);
                    Reach(k, bones, arm[0], arm[1], grip, at, new Vector3(side, -1, -0.4f));
                }
            }
            Wings(k, r, bones, phi / 200f);
            anim.Keys.Add(new CharacterAnim.Key { Milliseconds = DanceKeyMs, Bones = bones });
        }
        anim.LoopFrame = 0;
        return anim;
    }

    private static void Set(List<(int Type, Vector3 Value)> bones, int bone, Vector3 v)
    {
        if (bone > 0 && bone < bones.Count) bones[bone] = (0, bones[bone].Value + v);
    }

    // A leg's foot to its place: the knee bent forward; the foot kept level, its toes down as the heel rises, turned `yaw` (radians, + to
    // the left) about the upright from the body's front -- the knee half as far
    internal static void Leg(Skeleton k, Rig r, Frame me, List<(int Type, Vector3 Value)> bones, int[] leg, Vector3 ankle, float heels, float lift, float yaw = 0)
    {
        if (leg[1] < 0) return;
        if (leg[2] >= 0)
        {
            Reach(k, bones, leg[0], leg[1], k.RestPivot(leg[2]), ankle, new Vector3(MathF.Sin(yaw / 2), 0.1f, MathF.Cos(yaw / 2)));
            // (toes down as the heel rises; a little more as the foot swings, but never so far that a long foot's toes scrape the floor)
            var pitch = MathF.Asin(Math.Clamp(heels / me.FootLength, 0, 0.8f)) * 180 / MathF.PI + lift * MathF.Min(8, 0.3f * me.HipY / me.FootLength * 8);
            var s = k.Pose(bones);
            bones[leg[2]] = k.Frame(s, leg[2], Turned(yaw, pitch));
        }
        else
        {
            // (a leg of one bone and a foot -- a Grobo's: the leg aimed at the ankle's place, the foot kept level)
            var s = k.Pose(bones);
            bones[leg[0]] = k.Aim(s, leg[0], k.RestPivot(leg[1]) - k.RestPivot(leg[0]), ankle - s.Origin[leg[0]]);
            s = k.Pose(bones);
            bones[leg[1]] = k.Frame(s, leg[1], Turned(yaw, 0));
        }
    }

    // How far a body must come down (its root shifted by `shift`) for a leg to reach its foot's place while the foot bears weight (`lift` 0):
    // a foot far out to the side or behind, as the engine's turning leaves it at the beat's end, wants the hips lower, the knees bent --
    // never more than a fifth of the hips' height
    // (the hips' rock in a waddle, degrees, a foot at the top of its lift)
    private const float Waddle = 5;

    private static float Lower(Skeleton k, int[] leg, Vector3 hip, Vector3 foot, float lift)
    {
        if (lift > 0.05f || leg[1] < 0) return 0;
        var ankle = k.RestPivot(leg[2] >= 0 ? leg[2] : leg[1]);
        // (a leg of one bone, a Grobo's, can't bend: its whole length)
        var length = leg[2] >= 0
            ? (Vector3.Distance(k.RestPivot(leg[0]), k.RestPivot(leg[1])) + Vector3.Distance(k.RestPivot(leg[1]), ankle)) * 0.97f
            : Vector3.Distance(k.RestPivot(leg[0]), ankle);
        var h = new Vector2(foot.X - hip.X, foot.Z - hip.Z).Length();
        var v = MathF.Sqrt(MathF.Max(0, length * length - h * h));
        return Math.Clamp(hip.Y - (foot.Y + v), leg[2] >= 0 ? 0 : -k.RestPivot(leg[0]).Y * 0.2f, k.RestPivot(leg[0]).Y * 0.2f);
    }

    // A head's trunk: the chain of bones from the head's child reaching furthest forward, each the only child of the one before, two bones or
    // more (none: no trunk)
    internal static int[] TrunkOf(Skeleton k, Rig r)
    {
        var front = k.PointsOf(r.Head).Select(i => k.Rest[i].Z).DefaultIfEmpty(0).Max();
        var first = Enumerable.Range(1, k.Bones - 1).Where(b => k.Parent[b] == r.Head && k.RestPivot(b).Z > front - 120 && k.PointsOf(b).Any())
            .OrderByDescending(b => k.RestPivot(b).Z).DefaultIfEmpty(-1).First();
        if (first < 0) return Array.Empty<int>();
        var chain = new List<int> { first };
        while (true)
        {
            var kids = Enumerable.Range(1, k.Bones - 1).Where(b => k.Parent[b] == chain[^1]).ToList();
            if (kids.Count != 1) break;
            chain.Add(kids[0]);
        }
        return chain.Count >= 2 ? chain.ToArray() : Array.Empty<int>();
    }

    // A chain's tip (its last bone's furthest point) brought to `target` (posed): each bone turned in its turn, from the tip back, so that the
    // tip points at the target from it, a dozen times over
    private static void Curl(Skeleton k, List<(int Type, Vector3 Value)> bones, int[] chain, Vector3 target)
    {
        var last = chain[^1];
        var tip = k.PointsOf(last).Select(i => k.Rest[i]).OrderByDescending(v => Vector3.Distance(v, k.RestPivot(last))).First();
        for (var pass = 0; pass < 12; pass++)
            for (var j = chain.Length - 1; j >= 0; j--)
            {
                var b = chain[j];
                var s = k.Pose(bones);
                var at = k.Place(s, last, tip);
                bones[b] = k.Aim(s, b, k.Standing(s, b, at) - k.RestPivot(b), target - s.Origin[b]);
            }
    }

    // The hold a couple takes: the one asked for, if both have arms; partners with no arms (the Mosquibees) cheek to cheek
    internal static Hold HoldKind(Frame l, Frame f, Hold asked) => l.Arms && f.Arms ? asked : Hold.Cheek;
    // Whether a couple dances on a spot of its own in the floor's middle, turning slowly, rather than round the line of dance: partners whose
    // legs are a bone each (the Grobos), whose steps are too short for the line's going
    internal static bool OnSpot(Frame l, Frame f) => !l.Knees || !f.Knees;

    // A foot's frame (row by row): turned `yaw` (radians) about the upright, then its toes down `pitch` (degrees)
    private static double[] Turned(float yaw, float pitch)
    {
        double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch * Math.PI / 180), sp = Math.Sin(pitch * Math.PI / 180);
        // (Ry(yaw) Rx(pitch): Rx = [1 0 0; 0 cp -sp; 0 sp cp], Ry = [cy 0 sy; 0 1 0; -sy 0 cy])
        return new[] { cy, sy * sp, sy * cp, 0, cp, -sp, -sy, cy * sp, cy * cp };
    }

    // A Mosquibee's wings (the bones behind its body at its sides): stirring, a beat each (`key`: the band's and guests' keys of 200 ms)
    private static void Wings(Skeleton k, Rig r, List<(int Type, Vector3 Value)> bones, float key)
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

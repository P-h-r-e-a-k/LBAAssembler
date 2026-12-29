using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LbaBodyStudio;
using PalaceParts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts;

namespace LBAAssembler.Terrain.Citadel;

// Getting into bed, all of it seen (the user, 2026-12-29: "5 seconds of black is far too long, we should fix this somehow, either remove the
// black totally and fully animate everything, which would be the best solution I think, but the most challenging"). Until then the screen went
// dark while he was put on the bed's edge, and Zoe in the bed. Now whoever goes to bed walks up to its side and one animation, made here for
// that bed and that sleeper, does the rest: they lean over and turn the duvet down by hand (at home; the hotel's is turned down for him),
// turn round, sit up on the mattress's edge with a hop off their hands, swing their legs up and in under the duvet and settle where lying
// down starts (HouseDuvet.Hands.cs): sitting up's own sitting.
//   - How it is made: a plan of the sleeper -- hips, back, head, hands and feet, each a way through the bed's own space by the time -- worked
// out every StepMs, their arms and legs bent to reach (two bones each: Bend). The engine goes from one keyframe to the next as it does with
// any animation, his way over the floor and onto the bed the keyframes' own steps, so nobody is ever put anywhere.
//   - The bed's space: X across from the mattress's edge at their side to its middle, Y up from the floor, Z along the bed to its foot from
// where they lie. Made for the bed's west side; for its east side the whole plan is turned over, left for right.
internal static partial class HouseDuvet
{
    // Where they get in: how high the mattress is, how far in from its edge they lie, whether it is the bed's east side; where they stand
    // first, as they come to it (Stand: from the edge, and along); the turned-down duvet's own hands (Held: where its edge is by phase and by
    // hand -- none: turned down already); and how far what lies in the bed is drawn from where the game has it (Drawn: the house's bed is
    // drawn lower than its cells -- HouseDuvet's Lift -- so someone on it is as much further from the room's camera)
    internal sealed record BedSide(string Name, float High, float In, bool East, (float X, float Z) Stand, Func<float, int, Vector3>? Held, Vector3 Drawn, bool Behind);

    // Someone's bones for it: their hips, back and head, each leg (thigh, shin, foot) and each arm (upper arm, forearm, hand -- none: the
    // forearm's end), the ones at their +x side first; how they stand, and sitting up in bed
    internal sealed record Climber(string Name, byte[] Body, short[] Stands, short[] Sits, int Hips, int Back, int Head, int[][] Legs, int[][] ArmsOf, float HandLong);

    internal static Climber HisClimb(byte[] body, short[] stands, short[] sits) => new("he", body, stands, sits, Pelvis, Chest, Head,
        new[] { new[] { 8, 9, 10 }, new[] { 11, 12, 13 } }, new[] { new[] { 4, 5, -1 }, new[] { 6, 7, -1 } }, 0);
    internal static Climber HerClimb(byte[] body, short[] stands, short[] sits) => new("she", body, stands, sits, Pelvis, Chest, ZoeHead,
        new[] { new[] { 8, 9, 19 }, new[] { 10, 11, 20 } }, new[] { new[] { 4, 5, 21 }, new[] { 6, 7, 22 } }, 70);

    // ---- turns: a bone's three by three, as the engine's (a point's column on the right)
    private readonly struct Turn3
    {
        public readonly double A, B, C, D, E, F, G, H, I;
        public Turn3(double a, double b, double c, double d, double e, double f, double g, double h, double i) { A = a; B = b; C = c; D = d; E = e; F = f; G = g; H = h; I = i; }
        public static readonly Turn3 None = new(1, 0, 0, 0, 1, 0, 0, 0, 1);
        public static Turn3 operator *(Turn3 l, Turn3 r) => new(
            l.A * r.A + l.B * r.D + l.C * r.G, l.A * r.B + l.B * r.E + l.C * r.H, l.A * r.C + l.B * r.F + l.C * r.I,
            l.D * r.A + l.E * r.D + l.F * r.G, l.D * r.B + l.E * r.E + l.F * r.H, l.D * r.C + l.E * r.F + l.F * r.I,
            l.G * r.A + l.H * r.D + l.I * r.G, l.G * r.B + l.H * r.E + l.I * r.H, l.G * r.C + l.H * r.F + l.I * r.I);
        public static Vector3 operator *(Turn3 l, Vector3 v) => new((float)(l.A * v.X + l.B * v.Y + l.C * v.Z), (float)(l.D * v.X + l.E * v.Y + l.F * v.Z), (float)(l.G * v.X + l.H * v.Y + l.I * v.Z));
        public Turn3 Back => new(A, D, G, B, E, H, C, F, I);
        // the engine's order: about x, then z, then y, in the bone's own (CitadelHoverboard.Pose's Std)
        public static Turn3 Of(double a, double b, double g)
        {
            double sa = Math.Sin(a), ca = Math.Cos(a), sb = Math.Sin(b), cb = Math.Cos(b), sg = Math.Sin(g), cg = Math.Cos(g);
            return new(cg * cb, -sg, cg * sb, sg * ca * cb + sb * sa, ca * cg, sb * sg * ca - cb * sa, sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb);
        }
        public static Turn3 Units(int a, int b, int g) => Of(a * Math.Tau / 4096, b * Math.Tau / 4096, g * Math.Tau / 4096);
        // (faced `yaw`, bowed forward `pitch`, tipped to a side `roll`: degrees, in that order from the outside in)
        public static Turn3 Facing(double yaw, double pitch, double roll) => Of(0, yaw * Math.PI / 180, 0) * Of(pitch * Math.PI / 180, 0, 0) * Of(0, 0, roll * Math.PI / 180);
        public static Turn3 Columns(Vector3 x, Vector3 y, Vector3 z) => new(x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z);
        // the engine's three numbers for it, the one of its two ways nearest `was`
        public (int A, int B, int G) Numbers((int A, int B, int G) was)
        {
            var g = Math.Asin(Math.Clamp(-B, -1, 1));
            double b, a;
            if (Math.Abs(Math.Cos(g)) > 1e-4) { b = Math.Atan2(C, A); a = Math.Atan2(H, E); }
            else { b = was.B * Math.Tau / 4096; a = Math.Atan2(-F, I); }
            (int, int, int) Whole(double x, double y, double z) => ((int)Math.Round(x * 4096 / Math.Tau) & 0xFFF, (int)Math.Round(y * 4096 / Math.Tau) & 0xFFF, (int)Math.Round(z * 4096 / Math.Tau) & 0xFFF);
            var one = Whole(a, b, g);
            var two = Whole(a + Math.PI, b + Math.PI, Math.PI - g);
            int Far((int A, int B, int G) q) => Math.Abs(Wrapped(q.A - was.A)) + Math.Abs(Wrapped(q.B - was.B)) + Math.Abs(Wrapped(q.G - was.G));
            return Far(one) <= Far(two) ? one : two;
        }
        // part of the way from this turn to `to`
        public Turn3 Toward(Turn3 to, double t)
        {
            static Quaternion Q(Turn3 m) => Quaternion.CreateFromRotationMatrix(new Matrix4x4((float)m.A, (float)m.D, (float)m.G, 0, (float)m.B, (float)m.E, (float)m.H, 0, (float)m.C, (float)m.F, (float)m.I, 0, 0, 0, 0, 1));
            var q = Quaternion.Normalize(Quaternion.Slerp(Q(this), Q(to), (float)t));
            var r = Matrix4x4.CreateFromQuaternion(q);
            return new(r.M11, r.M21, r.M31, r.M12, r.M22, r.M32, r.M13, r.M23, r.M33);
        }
    }

    // ---- a plan's numbers by the time: straight through its keys, smooth, never past them
    internal sealed class Way
    {
        private readonly float[] _t, _v, _m;
        public Way(params (float T, float V)[] keys)
        {
            _t = keys.Select(k => k.T).ToArray(); _v = keys.Select(k => k.V).ToArray(); _m = new float[keys.Length];
            var d = Enumerable.Range(0, Math.Max(0, keys.Length - 1)).Select(k => (_v[k + 1] - _v[k]) / (_t[k + 1] - _t[k])).ToArray();
            for (var k = 1; k + 1 < keys.Length; k++) _m[k] = d[k - 1] * d[k] <= 0 ? 0 : 2 * d[k - 1] * d[k] / (d[k - 1] + d[k]);
        }
        public float this[float t]
        {
            get
            {
                if (t <= _t[0]) return _v[0];
                if (t >= _t[^1]) return _v[^1];
                var k = 0;
                while (t > _t[k + 1]) k++;
                float h = _t[k + 1] - _t[k], u = (t - _t[k]) / h, u2 = u * u, u3 = u2 * u;
                return (2 * u3 - 3 * u2 + 1) * _v[k] + (u3 - 2 * u2 + u) * h * _m[k] + (3 * u2 - 2 * u3) * _v[k + 1] + (u3 - u2) * h * _m[k + 1];
            }
        }
    }
    private static float Eased(float t, float from, float to) { var u = Math.Clamp((t - from) / (to - from), 0, 1); return u * u * (3 - 2 * u); }

    // A foot's or a hand's way: at each key a place (which may itself move with the time), the way there from the key before it eased, lifted
    // in its middle by Lift
    private sealed record Reached(float From, float To, Func<float, Vector3> At, float Lift = 0);
    private static Vector3 Along(Reached[] keys, float t)
    {
        var at = keys[0].At(t);
        foreach (var k in keys.Skip(1))
        {
            if (t < k.From) break;
            var u = Eased(t, k.From, k.To);
            at = Vector3.Lerp(at, k.At(t), u) + new Vector3(0, 4 * u * (1 - u) * k.Lift, 0);
        }
        return at;
    }

    // What a getting-in comes out as: its animation; the duvet's phase by keyframe (none: not touched); the keyframe from which they lie
    // under the duvet; and which of their bones are over the bed's own drawing by then (from keyframe, bones -- the rest behind the
    // mattress), for a side the camera sees over the bed
    // (Last: the getting-in's last keyframe's number)
    internal sealed record GettingInAnim(byte[] Anim, float[] Phases, int UnderFrom, int DipFrom, List<(int From, uint Bones)> Over, int Ms, int Last);

    private const int StepMs = 70;
    // How high over what they sit on their hips' joints are
    private const float SeatHigh = 72;
    // the phase their hands let the duvet's edge go at: over its top, it falls the rest of the way to the foot by itself
    private const float DownThrown = 8.5f;

    // (`leaving`: the same way back -- from sitting up in bed, legs over its side, sat on its edge, up and stood with their back to it; the
    // hotel's mornings, whose getting up out of the game's own bed ended in the bed's bricks)
    internal static GettingInAnim GetInAnim(Climber who, BedSide side, List<string>? report = null, bool leaving = false)
    {
        var parts = PalaceParts.Read(who.Body);
        var rest = parts.World();
        Vector3 Pivot(int b) => rest[parts.Bones[b].Pivot];
        var starts = new int[parts.Bones.Count];
        for (var b = 1; b < starts.Length; b++) starts[b] = starts[b - 1] + parts.Bones[b - 1].Count;
        int bones = parts.Bones.Count, numbers = who.Stands.Length / 4;
        // (their left and right change places on the bed's east side: the plan's side 0 is the one at their +x on its west side)
        int Mine(int s) => side.East ? 1 - s : s;
        float turnedOver = side.East ? -1 : 1;
        Vector3 Flip(Vector3 v) => new(v.X * turnedOver, v.Y, v.Z);

        float hipsUp = Pivot(who.Hips).Y, seat = side.High + SeatHigh + (hipsUp - Pivot(who.Legs[0][0]).Y);
        float legLong = Vector3.Distance(Pivot(who.Legs[0][0]), Pivot(who.Legs[0][1])) + Vector3.Distance(Pivot(who.Legs[0][1]), Pivot(who.Legs[0][2]));
        float ankleUp = Pivot(who.Legs[0][2]).Y, thigh = Vector3.Distance(Pivot(who.Legs[0][0]), Pivot(who.Legs[0][1])), wide = MathF.Abs(Pivot(who.Legs[0][2]).X);
        // (sitting up in bed, from where they lie: their hips)
        var sitHips = new Vector3(who.Sits[5], who.Sits[6], who.Sits[7]) + Pivot(who.Hips);

        // ---- the plan. Its times (s): the hands at the duvet's edge, the edge let go; the turn; down to the hop; sat; legs up; in
        var turnsDown = side.Held is not null;
        float grip = turnsDown ? 0.62f : 0, letGo = turnsDown ? 1.42f : 0, turn = turnsDown ? 1.52f : 0.1f;
        float turned = turn + 0.74f, dip = turned + 0.26f, sat = dip + 0.42f, legs = sat + 0.12f, more = Math.Clamp((side.In - 520) / 300, 0, 1.2f), swung = legs + 0.72f + 0.34f * more, under = swung + 0.1f, there = swung + 0.86f + 0.3f * more, end = there + 0.2f;
        float zs = side.Stand.Z, zSeat = MathF.Min(zs, -290), stoodX = side.Stand.X, edgeX = -165, seatX = 185;
        float phaseAt(float t) => !turnsDown ? 0 : t < grip ? 0 : t < letGo ? DownThrown * MathF.Pow((t - grip) / (letGo - grip), 1.25f) : MathF.Min(Stages, DownThrown + (Stages - DownThrown) * MathF.Pow((t - letGo) / 0.36f, 1.15f));

        // hips: up to the bed and over it for the duvet; back out as they turn; a dip, a hop, down on the edge; then over to where they lie
        var leanX = turnsDown ? -262f : stoodX;
        var hipsX = turnsDown
            ? new Way((0, stoodX), (0.5f, leanX), (letGo, leanX + 6), (turn + 0.3f, -300), (turned, -262), (dip, -225), (sat, seatX), (legs + 0.2f, seatX + 8), (swung, side.In * 0.72f), (there, side.In))
            : new Way((0, stoodX), (turn + 0.35f, MathF.Min(stoodX, -290)), (turned, -262), (dip, -225), (sat, seatX), (legs + 0.2f, seatX + 8), (swung, side.In * 0.72f), (there, side.In));
        var hipsY = new Way((0, hipsUp), (turned - 0.1f, hipsUp - 6), (dip, hipsUp - MathF.Min(120, 40 + (seat - hipsUp) * 0.5f)), (sat - 0.12f, seat + 46), (sat, seat), (swung - 0.1f, seat + 14 + 24 * more), (there, side.High + sitHips.Y));
        var hipsZ = turnsDown
            ? new Way((0, zs), (grip, zs - 24), (grip + 0.3f, zs + 20), (letGo, zs + 150), (turned, zSeat), (sat, zSeat), (swung, zSeat + 8), (there, sitHips.Z))
            : new Way((0, zs), (turned, zSeat), (sat, zSeat), (swung, zSeat + 8), (there, sitHips.Z));
        // (facing: 90 the bed, 0 its foot, -90 away from it)
        var hipsYaw = new Way((0, 90), (turnsDown ? 0.3f : 0.02f, 90), (turnsDown ? letGo : 0.03f, turnsDown ? 74 : 90), (turned, -90), (legs, -90), (swung, -6), (there, 0));
        var hipsPitch = turnsDown
            ? new Way((0, 0), (grip, 16), (grip + 0.36f, 6), (letGo, 16), (turn + 0.3f, 2), (turned, 4), (dip, 24), (sat, -6), (swung - 0.3f, -34), (there, -95))
            : new Way((0, 0), (turn, 0), (turned, 4), (dip, 24), (sat, -6), (swung - 0.3f, -34), (there, -95));
        var backYaw = turnsDown
            ? new Way((0, 90), (grip, 112), (letGo, 58), (turned, -90), (legs, -90), (swung, 0), (there, 0))
            : new Way((0, 90), (turn, 88), (turn + 0.25f, 20), (turned, -90), (legs, -90), (swung, 0), (there, 0));
        var backPitch = turnsDown
            ? new Way((0, 0), (grip, 42), (grip + 0.36f, 16), (letGo, 40), (turn + 0.32f, 6), (turned, 10), (dip, 40), (sat, 6), (legs + 0.35f, -30), (there, -62))
            : new Way((0, 0), (turn, 2), (turned, 10), (dip, 40), (sat, 6), (legs + 0.35f, -30), (there, -62));
        var headPitch = turnsDown ? new Way((0, 0), (grip, 30), (grip + 0.36f, 4), (letGo, 30), (turn + 0.3f, 6), (dip, 22), (sat, 4), (legs + 0.3f, 14), (there, -10)) : new Way((0, 0), (turned, 6), (dip, 22), (sat, 4), (legs + 0.3f, 14), (there, -10));
        var headYaw = turnsDown ? new Way((0, 90), (grip, 104), (letGo, 50), (turned, -80), (dip, -96), (sat, -90), (legs + 0.3f, -50), (swung, 0)) : new Way((0, 90), (turn + 0.2f, 10), (turned, -80), (dip, -96), (sat, -90), (legs + 0.3f, -50), (swung, 0));

        // where they are at a time: the hips' place and turn, the back's
        (Vector3 Hips, Turn3 HipsTurn, Turn3 BackTurn, Vector3 BackAt) Trunk(float t)
        {
            var hips = new Vector3(hipsX[t], hipsY[t], hipsZ[t]);
            var ht = Turn3.Facing(hipsYaw[t], hipsPitch[t], 0);
            var bt = Turn3.Facing(backYaw[t], backPitch[t], 0);
            return (hips, ht, bt, hips + ht * (Pivot(who.Back) - Pivot(who.Hips)));
        }
        // a hand let hang: down beside them, a little before them
        Vector3 Hanging(int s, float t)
        {
            var (_, _, bt, at) = Trunk(t);
            var shoulder = at + bt * (new Vector3((s == 0 ? 1 : -1) * MathF.Abs(Pivot(who.ArmsOf[0][0]).X), Pivot(who.ArmsOf[0][0]).Y, Pivot(who.ArmsOf[0][0]).Z) - Pivot(who.Back));
            var arm = Vector3.Distance(Pivot(who.ArmsOf[0][0]), Pivot(who.ArmsOf[0][1])) + HandFar(0);
            return shoulder + Turn3.Facing(backYaw[t], 0, 0) * new Vector3((s == 0 ? 1 : -1) * 0.17f * arm, -0.955f * arm, 0.1f * arm);
        }
        // (from an elbow to the hand's middle)
        float HandFar(int s)
        {
            var arm = who.ArmsOf[s];
            if (arm[2] >= 0) return Vector3.Distance(Pivot(arm[1]), Pivot(arm[2])) + who.HandLong;
            var middle = Enumerable.Range(starts[arm[1]], parts.Bones[arm[1]].Count).Aggregate(Vector3.Zero, (v, i) => v + rest[i]) / parts.Bones[arm[1]].Count;
            return Vector3.Distance(Pivot(arm[1]), middle);
        }
        var bedTop = side.High + 14;
        // (where sitting up in bed has a hand -- as the plan has it, the bed's west side)
        var satPosed = CitadelHoverboard.Pose(parts, rest, OneFrame(who.Sits), 0);
        Vector3 SatHand(int s)
        {
            var bone = who.ArmsOf[Mine(s)][2] >= 0 ? who.ArmsOf[Mine(s)][2] : who.ArmsOf[Mine(s)][1];
            var v = Enumerable.Range(starts[bone], parts.Bones[bone].Count).Aggregate(Vector3.Zero, (q, i) => q + satPosed[i]) / parts.Bones[bone].Count;
            return new Vector3(side.In + v.X * turnedOver, MathF.Max(side.High + v.Y, bedTop), v.Z);
        }
        // hands. Side 0 is the bed's head end as they face it: its hand further along the edge; facing away it is the foot end's
        Vector3 Held(int s, float t) => side.Held!(phaseAt(t), s);
        var hands = new Reached[2][];
        for (var s = 0; s < 2; s++)
        {
            var n = s;
            var way = new List<Reached> { new(0, 0, t => Hanging(n, t)) };
            if (turnsDown) { way.Add(new(0.14f, grip, t => Held(n, t), 30)); way.Add(new(letGo + (n == 0 ? 0.02f : 0), turn + 0.34f, t => Hanging(n, t), 20)); }
            // (back on the mattress behind them, for the hop; the foot end's lifted out of their legs' way and set down on their far side)
            var z = zSeat + (n == 0 ? 178 : -178);
            way.Add(new(turned - 0.16f, dip - 0.03f, _ => new Vector3(96, bedTop, z), 60));
            if (n == 0) way.Add(new(sat - 0.02f, legs + 0.3f, _ => new Vector3(MathF.Min(side.In + 20, 520), bedTop, zSeat - 220), 90));
            else way.Add(new(legs + 0.3f, swung + 0.05f, _ => new Vector3(side.In - 260, bedTop, zSeat - 200), 60));
            way.Add(new(swung + (n == 0 ? 0.22f : 0.36f), swung + (n == 0 ? 0.52f : 0.66f), _ => SatHand(n), 50));
            hands[s] = way.ToArray();
        }
        // feet: up to the bed, round on the spot, off the floor with the hop, then before them -- hanging, drawn up, over the edge, straight out
        Vector3 Hung(int s, float t)
        {
            var hang = Eased(t, dip + 0.02f, sat);
            float ahead = thigh + 20 + 26 * MathF.Sin(MathF.Max(0, t - sat) * 9) * MathF.Exp(-MathF.Max(0, t - sat) * 7), down = SeatHigh - MathF.Min(0.93f * (legLong - thigh), side.High - ankleUp + 30);
            // (drawn up: the feet over the mattress, the knees before their chest)
            var up = Eased(t, legs, legs + 0.36f);
            var outFar = Eased(t, swung - 0.1f, there);
            var local = Vector3.Lerp(new Vector3(0, down - (seat - side.High), ahead), new Vector3(0, 78 - (seat - side.High), 0.60f * legLong), up);
            local = Vector3.Lerp(local, new Vector3(0, 70 - (side.High + sitHips.Y - side.High), 0.985f * legLong), outFar);
            var (hips, _, _, _) = Trunk(t);
            var out_ = Turn3.Facing(hipsYaw[t], 0, 0) * new Vector3((s == 0 ? 1 : -1) * wide * 0.9f, local.Y, local.Z);
            return hips + out_ * (0.4f + 0.6f * hang);
        }
        Vector3 Floor(float x, float z) => new(x, ankleUp, z);
        var feet = new Reached[2][];
        {
            // (standing: their feet beside each other under them, the ankles a little behind)
            float behind = -Pivot(who.Legs[0][2]).Z, x0 = stoodX - behind;
            var a = new List<Reached> { new(0, 0, _ => Floor(x0, zs - wide)) };
            var b = new List<Reached> { new(0, 0, _ => Floor(x0, zs + wide)) };
            if (turnsDown)
            {
                a.Add(new(0.10f, 0.34f, _ => Floor(-285, zs - wide - 24), 46));
                b.Add(new(0.26f, 0.50f, _ => Floor(-290, zs + wide + 10), 46));
            }
            if (turnsDown)
            {
                b.Add(new(grip + 0.22f, grip + 0.46f, _ => Floor(-292, zs + wide + 150), 40));
                a.Add(new(grip + 0.44f, grip + 0.68f, _ => Floor(-288, zs - wide + 120), 40));
            }
            a.Add(new(turn - 0.06f, turn + 0.20f, _ => Floor(-265, zs + 30), 48));
            b.Add(new(turn + 0.14f, turn + 0.40f, _ => Floor(-400, zSeat - 40), 48));
            a.Add(new(turn + 0.34f, turn + 0.56f, _ => Floor(-300, zSeat + wide + 14), 40));
            b.Add(new(turn + 0.52f, turn + 0.74f, _ => Floor(-296, zSeat - wide - 14), 40));
            a.Add(new(dip + 0.02f, dip + 0.26f, t => Hung(0, t)));
            b.Add(new(dip + 0.05f, dip + 0.29f, t => Hung(1, t)));
            feet[0] = a.ToArray(); feet[1] = b.ToArray();
        }
        // (each foot's own facing: 90 the bed, -90 away; the toes down by so much)
        var footYaw = new[]
        {
            new Way((0, 90), (turn - 0.06f, 90), (turn + 0.20f, 10), (turn + 0.34f, 10), (turn + 0.56f, -90), (legs, -90), (swung, 0)),
            new Way((0, 90), (turn + 0.14f, 90), (turn + 0.40f, -40), (turn + 0.52f, -40), (turn + 0.74f, -90), (legs, -90), (swung, 0)),
        };
        var toes = new Way((0, 0), (dip, 0), (dip + 0.12f, 40), (sat, 30), (legs, 26), (legs + 0.3f, 4), (swung, -8), (there, -40));

        // Two bones to a place: the joint between them out toward `pole`. Their turns, and where the joint comes
        static (Turn3 Upper, Turn3 Lower) Bend(Vector3 from, Vector3 to, Vector3 pole, Vector3 upper, Vector3 lower, bool kneeWay, out bool far)
        {
            float l1 = upper.Length(), l2 = lower.Length();
            var d = to - from;
            var long_ = d.Length();
            far = long_ > (l1 + l2) * 0.999f;
            var reach = Math.Clamp(long_, MathF.Abs(l1 - l2) + 6, (l1 + l2) * 0.998f);
            var dir = long_ < 1e-3f ? -Vector3.UnitY : d / long_;
            var side = Vector3.Cross(pole, dir);
            if (side.LengthSquared() < 1e-6f) side = Vector3.UnitX;
            side = Vector3.Normalize(side);
            var out_ = Vector3.Normalize(Vector3.Cross(dir, side));
            var cos = (l1 * l1 + reach * reach - l2 * l2) / (2 * l1 * reach);
            var joint = from + dir * (l1 * cos) + out_ * (l1 * MathF.Sqrt(MathF.Max(0, 1 - cos * cos)));
            var end = from + dir * reach;
            // (the hinge across them, a leg's and an arm's each its own way round: at rest both the body's x)
            var hinge = kneeWay ? side : -side;
            Turn3 Aim(Vector3 bone, Vector3 way)
            {
                Vector3 a = Vector3.Normalize(bone), x = Vector3.Normalize(Vector3.UnitX - a * a.X), c = Vector3.Cross(a, x);
                Vector3 w = Vector3.Normalize(way), h = Vector3.Normalize(hinge - w * Vector3.Dot(hinge, w)), g = Vector3.Cross(w, h);
                return Turn3.Columns(w, h, g) * Turn3.Columns(a, x, c).Back;
            }
            return (Aim(upper, joint - from), Aim(lower, end - joint));
        }

        // ---- the keyframes
        var first = leaving ? turned - 0.1f : 0;
        var count = (int)MathF.Ceiling((end - first) * 1000 / StepMs) + 1;
        float TimeOf(int f) => leaving ? MathF.Max(first, end - f * StepMs / 1000f) : MathF.Min(end, f * StepMs / 1000f);
        short[] begins = leaving ? who.Sits : who.Stands, ends = leaving ? who.Stands : who.Sits;
        var frames = new List<short[]>();
        var phases = new List<float>();
        var over = new List<(int From, uint Bones)>();
        // where the engine has them: on the floor beside the bed till they're sat, then over it, where someone in it is; facing the bed, then
        // its foot
        float lifted = swung - 0.02f, onto = legs + 0.3f;
        Vector3 Root(float t)
        {
            var x = MathF.Min(stoodX, 0) + (seatX - 20 - MathF.Min(stoodX, 0)) * Eased(t, dip, sat);
            var stand = new Vector3(x, 0, zs + (zSeat - zs) * Eased(t, turn, turned));
            var lie = new Vector3(side.In, side.High, 0);
            return Vector3.Lerp(stand, lie, Eased(t, onto, there));
        }
        float Shift(float t) => Eased(t, onto, lifted + 0.2f);
        // (leaving, turned from the bed's foot to its side the other way: away from the bed)
        float RootYaw(float t) => (leaving ? -90 : 90) * (1 - Eased(t, legs, swung + 0.2f));
        Turn3 StandsAt(int b) => Turn3.Units(who.Stands[b * 4 + 1], who.Stands[b * 4 + 2], who.Stands[b * 4 + 3]);
        Turn3 SitsAt(int b) => Turn3.Units(who.Sits[b * 4 + 1], who.Sits[b * 4 + 2], who.Sits[b * 4 + 3]);
        var world = new List<Vector3[]>();
        var worst = new float[4];
        short[]? was = null;
        for (var f = 0; f < count; f++)
        {
            var t = TimeOf(f);
            var (hips, hipsTurn, backTurn, backAt) = Trunk(t);
            hips = Flip(hips); backAt = Flip(backAt);
            Turn3 Over(Turn3 m) => side.East ? new Turn3(m.A, -m.B, -m.C, -m.D, m.E, m.F, -m.G, m.H, m.I) : m;
            hipsTurn = Over(hipsTurn); backTurn = Over(backTurn);
            var turns = new Turn3?[bones];
            turns[who.Hips] = hipsTurn; turns[who.Back] = backTurn;
            turns[who.Head] = Over(Turn3.Facing(headYaw[t], headPitch[t], 0));
            for (var s = 0; s < 2; s++)
            {
                var m = Mine(s);
                var leg = who.Legs[m];
                var hip = hips + hipsTurn * (Pivot(leg[0]) - Pivot(who.Hips));
                // (the knees ahead of them, a little out; up, as the legs are drawn up)
                var ahead = Flip(Turn3.Facing(footYaw[s][t] * 0.5f + hipsYaw[t] * 0.5f, 0, 0) * new Vector3((s == 0 ? 1 : -1) * 0.12f, 0.02f + 0.9f * Eased(t, dip + 0.1f, sat), 1));
                var (u, l) = Bend(hip, Flip(Along(feet[s], t)), ahead, Pivot(leg[1]) - Pivot(leg[0]), Pivot(leg[2]) - Pivot(leg[1]), true, out var far);
                turns[leg[0]] = u; turns[leg[1]] = l;
                turns[leg[2]] = Over(Turn3.Facing(footYaw[s][t], toes[t], 0));
                if (far) worst[s] = MathF.Max(worst[s], Vector3.Distance(hip, Flip(Along(feet[s], t))) - legLong);
                var arm = who.ArmsOf[m];
                var shoulder = backAt + backTurn * (Pivot(arm[0]) - Pivot(who.Back));
                var target = Flip(Along(hands[s], t));
                // (the elbows back and out; hanging down under the hands as they carry the duvet's edge over)
                var holding = turnsDown ? Eased(t, grip, grip + 0.2f) * (1 - Eased(t, letGo, letGo + 0.2f)) : 0;
                var pole = Flip(Turn3.Facing(backYaw[t], 0, 0) * new Vector3((s == 0 ? 1 : -1) * 0.55f, 0.1f - 1.5f * holding, -1 + 0.7f * holding));
                Vector3 fore;
                if (arm[2] >= 0) { var v = Pivot(arm[2]) - Pivot(arm[1]); fore = v + Vector3.Normalize(v) * who.HandLong; }
                else fore = Enumerable.Range(starts[arm[1]], parts.Bones[arm[1]].Count).Aggregate(Vector3.Zero, (v, i) => v + rest[i]) / parts.Bones[arm[1]].Count - Pivot(arm[1]);
                var (ua, la) = Bend(shoulder, target, pole, Pivot(arm[1]) - Pivot(arm[0]), fore, false, out far);
                turns[arm[0]] = ua; turns[arm[1]] = la;
                if (far && t >= grip && turnsDown && t <= letGo) worst[2 + s] = MathF.Max(worst[2 + s], Vector3.Distance(shoulder, target) - Vector3.Distance(Pivot(arm[0]), Pivot(arm[1])) - fore.Length());
            }
            // the bones' own turns, from standing as it starts and to sitting up in bed as it ends
            float start = 1 - Eased(t, first, first + (leaving ? 0.3f : 0.22f)), done = Eased(t, there - 0.42f, end), sitting = Eased(t, legs, there);
            var yaw = RootYaw(t) * turnedOver;
            var facing = Turn3.Of(0, yaw * Math.PI / 180, 0);
            var full = new Turn3[bones];
            var r = new short[numbers * 4];
            full[0] = facing;
            var rootAt = Flip(Root(t));
            var place = hips + side.Drawn * Shift(t);
            var rootTrue = rootAt + side.Drawn * Shift(t);
            for (var b = 1; b < bones && b < numbers; b++)
            {
                var parent = parts.Bones[b].Parent;
                if ((who.Stands[b * 4] & 1) == 1)
                {
                    // (the hips' move: from the feet's middle to where they are, in the engine's own facing)
                    r[b * 4] = who.Stands[b * 4];
                    var move = facing.Back * (place - rootTrue) - (Pivot(who.Hips) - Pivot(0));
                    move = Vector3.Lerp(move, new Vector3(who.Stands[b * 4 + 1], who.Stands[b * 4 + 2], who.Stands[b * 4 + 3]), start);
                    move = Vector3.Lerp(move, new Vector3(who.Sits[b * 4 + 1], who.Sits[b * 4 + 2], who.Sits[b * 4 + 3]), done);
                    r[b * 4 + 1] = (short)MathF.Round(move.X); r[b * 4 + 2] = (short)MathF.Round(move.Y); r[b * 4 + 3] = (short)MathF.Round(move.Z);
                    full[b] = full[parent];
                    continue;
                }
                // (the rest of them -- hair, collar -- as standing has it, then as sitting up in bed)
                var own = turns[b] is { } to ? full[parent].Back * to : StandsAt(b).Toward(SitsAt(b), sitting);
                if (start > 0) own = own.Toward(StandsAt(b), start);
                if (done > 0) own = own.Toward(SitsAt(b), done);
                full[b] = full[parent] * own;
                var near = was is null ? ((int)begins[b * 4 + 1], (int)begins[b * 4 + 2], (int)begins[b * 4 + 3]) : (was[b * 4 + 1], was[b * 4 + 2], was[b * 4 + 3]);
                var (x, y, z) = f == 0 ? near : f == count - 1 ? (ends[b * 4 + 1], ends[b * 4 + 2], ends[b * 4 + 3]) : own.Numbers(near);
                r[b * 4 + 1] = (short)x; r[b * 4 + 2] = (short)y; r[b * 4 + 3] = (short)z;
            }
            was = r;
            frames.Add(r);
            phases.Add(phaseAt(t));
            // where all of them is, in the bed's space (Drawn's shift left out), for what is over the bed's drawing and for the pictures
            var posed = CitadelHoverboard.Pose(parts, rest, OneFrame(r), 0).Select(v => facing * v + rootAt).ToArray();
            world.Add(posed);
            if (side.Behind)
            {
                // (a point hidden by the mattress: on its way to the camera -- (1, 0.8, 1) -- it comes up through the bed's top)
                uint bonesOver = 0;
                for (var b = 0; b < bones; b++)
                {
                    int hidden = 0, all = parts.Bones[b].Count;
                    for (var i = starts[b]; i < starts[b] + all; i++)
                    {
                        var v = posed[i];
                        var up = (side.High - v.Y) / 0.8f;
                        if (up > 12 && v.X + up > -70) hidden++;
                    }
                    if (all == 0 || hidden * 3 <= all) bonesOver |= 1u << b;
                }
                // (standing beside it the bed's own bricks are right about all of them)
                if (t < dip + 0.1f) bonesOver = 0;
                else if (over.Count > 0) bonesOver |= over[^1].Bones;
                if (over.Count == 0 ? bonesOver != 0 : over[^1].Bones != bonesOver) over.Add((f, bonesOver));
            }
        }
        report?.Add($"{who.Name}, {side.Name}: {count} keyframes, {end:0.00} s; past reach: feet {worst[0]:0} {worst[1]:0}, hands {worst[2]:0} {worst[3]:0}; under from {(int)MathF.Round(under * 1000 / StepMs)}; over {string.Join(", ", over.Select(o => $"{o.From}:{o.Bones:X}"))}");

        // ---- the animation: the steps from keyframe to keyframe, in the facing half-way (the engine turns them as it goes)
        int size = 8 + numbers * 8;
        var a_ = new byte[8 + frames.Count * size];
        BinaryPrimitives.WriteUInt16LittleEndian(a_, (ushort)frames.Count);
        BinaryPrimitives.WriteUInt16LittleEndian(a_.AsSpan(2), (ushort)numbers);
        BinaryPrimitives.WriteUInt16LittleEndian(a_.AsSpan(4), (ushort)(frames.Count - 1));
        var at_ = Flip(Root(TimeOf(0))) + side.Drawn * Shift(TimeOf(0));
        var yawAt = (int)MathF.Round(RootYaw(TimeOf(0)) * turnedOver * 4096 / 360);
        for (var f = 0; f < frames.Count; f++)
        {
            var t = TimeOf(f);
            var o = a_.AsSpan(8 + f * size);
            BinaryPrimitives.WriteUInt16LittleEndian(o, (ushort)(f == 0 ? 160 : StepMs));
            for (var k = 0; k < frames[f].Length; k++) BinaryPrimitives.WriteInt16LittleEndian(o[(8 + k * 2)..], frames[f][k]);
            var next = Flip(Root(t)) + side.Drawn * Shift(t);
            var yaw = (int)MathF.Round(RootYaw(t) * turnedOver * 4096 / 360);
            var by = f == 0 ? Vector3.Zero : Turn3.Units(0, (yaw + yawAt) / 2, 0).Back * (next - at_);
            short sx = (short)MathF.Round(by.X), sy = (short)MathF.Round(by.Y), sz = (short)MathF.Round(by.Z);
            BinaryPrimitives.WriteInt16LittleEndian(o[2..], sx); BinaryPrimitives.WriteInt16LittleEndian(o[4..], sy); BinaryPrimitives.WriteInt16LittleEndian(o[6..], sz);
            // (the master's: turned over the keyframe, no fall)
            BinaryPrimitives.WriteInt16LittleEndian(o[8..], 3);
            BinaryPrimitives.WriteInt16LittleEndian(o[10..], 0); BinaryPrimitives.WriteInt16LittleEndian(o[12..], (short)(f == 0 ? 0 : yaw - yawAt)); BinaryPrimitives.WriteInt16LittleEndian(o[14..], 0);
            if (f > 0) { at_ += Turn3.Units(0, (yaw + yawAt) / 2, 0) * new Vector3(sx, sy, sz); yawAt = yaw; }
        }
        LastWorld = world;
        return new GettingInAnim(a_, turnsDown ? phases.ToArray() : Array.Empty<float>(), (int)MathF.Round(under * 1000 / StepMs), (int)MathF.Round(dip * 1000 / StepMs), over, frames.Count * StepMs, (int)MathF.Floor(end * 1000 / StepMs));
    }
    // Whose getting in it is, by its name (getin's pictures, and the build's): `house` Twinsen on his own, the whole duvet; `corner` him, his
    // corner of the couple's duvet, `beside` the same with Zoe in the bed already; `zoe` her, hers, him lying there already; `classic`, `junior` and `suite` the Imperial Hotel's beds, turned
    // down for him. And the duvet as a phase of it has it, in the bed's space (the hotel's: none)
    // The house's bed's space: from the mattress's west edge as it is drawn (its east one for her), the floor, where they lie
    private const float WestDrawn = 5050, EastDrawn = 6160, FloorAt = 2048;
    internal static (Climber Who, BedSide Side, Func<float, (Body Body, Vector3[] World)>? Duvet) ClimbFor(string game, byte[] header, string name)
    {
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var table = Lba2EntityTable.Parse(HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(44));
        short[] Standing(int entity) => Record(anims.Read(table.Entities.First(e => e.Id == entity).Anims.First(a => a.Generic == 0).Anim), 0);
        var drawn = new Vector3(Aside, Lift, Aside);
        var hers = name == "zoe";
        var from = new Vector3(hers ? EastDrawn : WestDrawn, FloorAt, Bed.Z - Aside);
        var put = new Vector3(Place.X, Place.Y, Place.Z) - drawn - from;
        var cache = new Dictionary<int, (PalaceParts, Vector3[])>();
        var kept = new Dictionary<int, byte[]>();
        (Body, Vector3[]) Posed(byte[] bytes, int axis, int[] turns, float part)
        {
            var a = new byte[8 + 8 + 4 * 8];
            BinaryPrimitives.WriteUInt16LittleEndian(a, 1);
            BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), 4);
            for (var b = 0; b < 3; b++) BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(8 + 8 + (b + 1) * 8 + 2 + 2 * axis), (short)MathF.Round(turns[b] * part));
            var parts = PalaceParts.Read(bytes);
            return (Body.Read(bytes, 2), CitadelHoverboard.Pose(parts, parts.World(), a, 0).Select(v => v + put).ToArray());
        }
        // (a half at a phase, nobody under it -- or, `in_`, whoever it is over lying there; `other`: the other one in the bed)
        (Body, Vector3[]) Side(bool her, float phase, bool in_, bool other)
        {
            var stage = in_ ? 0 : phase <= 0 ? -1 : phase >= Stages ? Stages : (int)MathF.Floor(phase);
            var key = (her ? 1000 : 0) + (in_ ? 100 : 0) + (other ? 200 : 0) + stage;
            if (!kept.TryGetValue(key, out var bytes)) kept[key] = bytes = BuildCorner(header, her
                ? new CornerBody(true, stage, other || in_ ? (1, 1) : (0, 0), in_)
                : new CornerBody(false, stage, in_ ? (1, 1) : (0, 0), other)).Write();
            return Posed(bytes, CornerAxis, stage < 0 || stage >= Stages ? new[] { 0, 0, 0 } : CornerTurns(her, stage), stage < 0 ? 0 : phase - stage);
        }
        (Body, Vector3[]) Both((Body Body, Vector3[] World) a, (Body Body, Vector3[] World) b)
        {
            var m = new Body { Game = 2, Lit = true };
            foreach (var (q, world) in new[] { a, b })
            {
                var first = m.Vertices.Count;
                m.Vertices.AddRange(world);
                m.Faces.AddRange(q.Faces.Select(f => f with { Points = f.Points.Select(i => i + first).ToArray(), PointNormals = null, Texture = null }));
            }
            return (m, m.Vertices.ToArray());
        }
        (Body, Vector3[]) WholeAt(float phase)
        {
            var stage = Math.Clamp((int)MathF.Floor(phase), 0, Stages - 1);
            var st = StageList[stage] with { Head = 0, Foot = 0 };
            if (!kept.TryGetValue(stage, out var bytes)) kept[stage] = bytes = Build(header, Whole with { Over = Flat }, st).Write();
            float part = Math.Clamp(phase - stage, 0, 1);
            var at = Enumerable.Range(0, 3).Select(k => st.From[k] + (st.To[k] - st.From[k]) * part).ToArray();
            return Posed(bytes, FoldAxis, Enumerable.Range(0, 3).Select(b => (int)MathF.Round((at[b] - (b > 0 ? at[b - 1] : 0)) * 4096 / 360)).ToArray(), 1);
        }
        if (hers)
        {
            var (_, sitUp, body) = ZoeSources(game);
            // (her hands on the edge over her side: from the seam out -- turned over, as the plan has it)
            Vector3 Edge(float phase, int s) { var v = CornerEdgeAt(true, true, phase, s == 0 ? 350 : 560, true) + put; return new Vector3(-v.X, v.Y, v.Z); }
            return (HerClimb(body, Standing(ZoeEntity), Record(sitUp, Sitting)), new BedSide("the house's bed, her side", 724, EastDrawn - (ZoeBed.X - Aside), true, (-400, -215), Edge, drawn, false), phase => Both(Side(true, phase, false, true), Side(false, 0, true, false)));
        }
        var him = HisClimb(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(0), Standing(0), Record(anims.Read(SitUpAnimEntry), Sitting));
        if (name == "house") return (him, new BedSide("the house's bed", 724, Bed.X - Aside - WestDrawn, false, (-450, -330), (phase, s) => EdgeAt(header, phase, (s == 0 ? 235 : 55) - put.X, cache, Whole with { Over = Flat }) + put, drawn, true), WholeAt);
        if (name is "corner" or "beside")
        {
            var beside = name == "beside";
            return (him, new BedSide(beside ? "the house's bed, his side, Zoe in hers" : "the house's bed, his side", 724, Bed.X - Aside - WestDrawn, false, (-450, -330),
                (phase, s) => CornerEdgeAt(false, beside, phase, CornerPivot.X - ((s == 0 ? 235 : 55) - put.X), true) + put, drawn, true), phase => Both(Side(true, 0, beside, false), Side(false, phase, false, beside)));
        }
        // (the hotel's: the bed's own side toward the room, 444 high, where he lies in it 6 over; the suite's 630 and 10 -- a wide one, he
        // lies in its middle)
        var suite = name.StartsWith("suite", StringComparison.Ordinal);
        return (him, new BedSide("the hotel's bed", suite ? 630 : 444, suite ? SuiteIn : HotelIn, suite, (name.EndsWith("-out", StringComparison.Ordinal) ? -HotelUp : -HotelOut, -215), null, new Vector3(0, suite ? 10 : 6, 0), false), null);
    }

    // ---- in the game
    // the climbs: Twinsen's own animations, Zoe's; his places to stand first, facing the bed (their way there: RaceTrackStory.Evening, and
    // OtringalNight's rooms), from the bed's own (the house's in the scene, the hotel's from where he lies in it: HotelStand)
    public const int ClimbWhole = 686, ClimbCorner = 687, ClimbBeside = 688, ClimbHotel = 689, ClimbSuite = 690, ZoeClimb = 107, LeaveHotel = 691, LeaveSuite = 692;
    // (the hotel's beds: how far in from the side he gets in at he lies; how far out from it he stands first -- clear of the bed's cells, whose
    // bricks are drawn over whoever steps into them -- and stands up from it in the morning)
    private const int HotelIn = 480, SuiteIn = 810, HotelOut = 430, HotelUp = 330;
    private static readonly (string Name, int Generic, string What)[] Climbs =
    {
        ("house", ClimbWhole, "the duvet turned down, up and in"), ("corner", ClimbCorner, "his corner turned back, up and in"), ("beside", ClimbBeside, "his corner turned back, up and in beside Zoe"),
        ("classic", ClimbHotel, "into the Imperial Hotel's bed"), ("suite", ClimbSuite, "into the Imperial Suite's bed"),
        ("classic-out", LeaveHotel, "out of the Imperial Hotel's bed"), ("suite-out", LeaveSuite, "out of the Imperial Suite's bed"), ("zoe", ZoeClimb, "her corner turned back, up and in"),
    };
    // (the whole duvet's stages, and each half's, with nobody under them yet: so many bodies further on)
    internal const int EmptyAdd = 80;
    // (every group of theirs over the bed: RACEMOD.CPP RACE_CLIMB_ALL)
    private const int AllOver = 0x7FFFFFFF;
    // Where a climb starts, in the scene: beside the bed, and the way they face
    internal static (int X, int Z) ClimbStand(bool hers) => hers
        ? ((int)MathF.Round(EastDrawn + 400), (int)MathF.Round(Bed.Z - Aside - 215))
        : ((int)MathF.Round(WestDrawn - 450), (int)MathF.Round(Bed.Z - Aside - 330));
    internal static (int X, int Z, int Beta) HotelStand((int X, int Y, int Z, int Beta) him)
        => him.Beta == 1024 ? (him.X - 215, him.Z + HotelIn + HotelOut, 2048) : (him.X + SuiteIn + HotelOut, him.Z - 215, 3072);

    private static readonly Dictionary<string, GettingInAnim> climbsMade = new();
    private static GettingInAnim MadeClimb(string gameDirectory, string name, List<string>? report = null)
    {
        if (report is null && climbsMade.TryGetValue(name, out var had)) return had;
        var header = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var (who, side, _) = ClimbFor(gameDirectory, header, name);
        return climbsMade[name] = GetInAnim(who, side, report, name.EndsWith("-out", StringComparison.Ordinal));
    }
    private static string InstallClimbs(string gameDirectory)
    {
        string animPath = Path.Combine(gameDirectory, "ANIM.HQR"), ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(animPath) || !File.Exists(ressPath) || !File.Exists(Path.Combine(gameDirectory, "BODY.HQR"))) return "WARNING: climbing into bed: no ANIM.HQR, RESS.HQR or BODY.HQR -- not made";
        var table = HqrArchive.Open(ressPath).Read(44);
        var log = new List<string>();
        foreach (var (name, generic, what) in Climbs)
        {
            var entity = generic == ZoeClimb ? ZoeEntity : 0;
            var report = new List<string>();
            var made = MadeClimb(gameDirectory, name, report);
            log.AddRange(report);
            // (again on a second pass: made the same way from the game's own)
            if (Lba2EntityTable.Parse(table).Entities.First(e => e.Id == entity).Anims.Where(a => a.Generic == generic).Select(a => (int?)a.Anim).FirstOrDefault() is int had)
            { HqrWriter.ReplaceInFile(animPath, had, made.Anim); log.Add($"{generic} {what} as ANIM.HQR {had} again"); continue; }
            var at = HqrArchive.CountEntries(animPath);
            File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(made.Anim)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, generic, at);
            log.Add($"{generic} {what} as ANIM.HQR {at}");
        }
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return $"climbing into bed: {string.Join("; ", log)}";
    }
    // The race file's lines (RACEMOD.CPP climb=, pull_anim=): each climb with the duvet it goes under -- from the first on the house's west
    // side, the bed between him and the camera; from when their legs are in under it on the others, sat on the bed before the camera
    private static string ClimbKeys(string gameDirectory)
    {
        var text = new System.Text.StringBuilder();
        foreach (var (name, generic, _) in Climbs)
        {
            var entity = name switch
            {
                "house" => CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly: true).Entity,
                "corner" or "beside" => HisEntity(gameDirectory, true),
                "zoe" => HerEntity(gameDirectory, true),
                _ => HotelEntity(gameDirectory, name.StartsWith("suite", StringComparison.Ordinal), true),
            };
            if (entity < 0) continue;
            var made = MadeClimb(gameDirectory, name);
            if (name.EndsWith("-out", StringComparison.Ordinal)) { text.Append($"climb_back={entity} {generic} {(name == "suite-out" ? ClimbSuite : ClimbHotel)} {made.Last}\n"); continue; }
            var behind = made.Over.Count > 0;
            if (made.Phases.Length > 0) text.Append($"pull_anim={entity} {generic} {string.Join(" ", made.Phases.Select(p => (int)MathF.Round(p * 100)))}\n");
            text.Append($"climb={entity} {generic} {(behind ? 0 : made.UnderFrom)} {made.UnderFrom} {(made.Phases.Length > 0 ? EmptyAdd : 0)} ");
            text.Append(behind ? string.Join(" ", made.Over.Select(o => $"{o.From} {o.Bones}")) : $"{made.DipFrom} {AllOver}").Append('\n');
        }
        return text.ToString();
    }

    // (the last made one's points by keyframe, in the bed's space: getin's pictures)
    internal static List<Vector3[]> LastWorld = new();
}

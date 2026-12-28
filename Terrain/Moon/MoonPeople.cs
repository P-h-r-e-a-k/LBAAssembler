using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// The people inside the Emerald Moon's base (the plan of 2026-12-28: "make the moon more alive ... walkers moving around outside and
// inside"), as bodies and animations: the base's own grey Francos, the one in the bowler hat, the Esmer in orange and the saucer's
// hostess, each dressed for his work and doing it -- the airlock's keeper at his hand pump, the cook stirring, the card players at the
// mess's real table, the tailor sewing a suit's knee, the porter behind a trolley whose wheels turn as he walks. All of them on one entity
// of their own with the things they work at (MoonBaseProps): the game's own people keep theirs as they were.
internal static partial class MoonPeople
{
    // the bodies' numbers on the entity
    public const int Keeper = 1, Fitter = 2, Courier = 3, CourierBack = 4, Cook = 5, PlayerNorth = 6, PlayerWest = 7, Messenger = 8, Tailor = 9, TailorHelmet = 10, Laundry = 11, LaundryGloves = 12,
        Acolyte = 13, AcolyteTool = 14, CableLayer = 15, Storeman = 16, Porter = 17, PorterFizz = 18, NightPorter = 19, Cleaner = 20, Dispatcher = 21, GoingHome = 22, CupHostess = 23, TeaMan = 24;
    // an animation's: its person's number and which of his it is (0 at rest; the walkers' 1 walking)
    public static int Anim(int body, int which) => body * 10 + which;

    // how far before a pusher's feet the middle of him and what he pushes is (his actor stands there: MoonRig.Finished)
    public const float TrolleyBetween = 400, TeaBetween = 380, DrumBetween = 260;
    // how far behind his actor someone sits at the mess's table, or on Dispatch's bench: the actor stands in the cell before, so that the
    // table's bricks are drawn over his knees and the seat's aren't
    public const float SeatBehind = 307;

    public sealed record One(int Generic, string Name, Body Body, short[] Box, List<CharacterAnim> Anims);

    private static short[] Square(int half, int tall, int shiftZ = 0) => new[] { (short)-half, (short)0, (short)-half, (short)half, (short)tall, (short)half };

    private sealed class Cast(HqrArchive bodies, HqrArchive anims)
    {
        public readonly List<One> All = new();
        public MoonRig Rig(int body, string what) { var r = MoonRig.Of(bodies, body, what); r.NoteHands(); return r; }
        public CharacterAnim Anim(int entry, MoonRig rig) => CharacterAnim.Read(anims.Read(entry), rig.Body.Bones.Count, 0, "");
        public void Add(int generic, string name, MoonRig rig, short[] box, Vector3 shift, params CharacterAnim[] own) => All.Add(new(generic, name, rig.Finished(shift), box, own.ToList()));
        // the same person's body again under another number (what he carries another)
        public void Again(int generic, string name, MoonRig rig, short[] box, Vector3 shift) => All.Add(new(generic, name, rig.Finished(shift), box, new()));
    }

    // the game's own animations these are made from (ANIM.HQR): standing and walking
    private const int FrancoStand = 501, FrancoWalk = 505, EsmerStand = 310, EsmerWalk = 312, HostessStand = 750;

    private static float S(double t) => (float)Math.Sin(t * Math.Tau);
    private static float C(double t) => (float)Math.Cos(t * Math.Tau);
    // from 0 to 1 and back between `a` and `b` of the way round, eased; 0 outside
    private static float Bump(double t, double a, double b) { t -= Math.Floor(t); return t <= a || t >= b ? 0 : 0.5f - 0.5f * (float)Math.Cos((t - a) / (b - a) * Math.Tau); }
    // 0 before `a`, 1 after `b`, eased between
    private static float Ramp(double t, double a, double b) { t = Math.Clamp((t - a) / (b - a), 0, 1); return (float)(t * t * (3 - 2 * t)); }
    // up from 0 over a..b, held, down again over c..d
    private static float Hold(double t, double a, double b, double c, double d) => Ramp(t, a, b) - Ramp(t, c, d);
    private static Vector3 Mix(Vector3 a, Vector3 b, float k) => Vector3.Lerp(a, b, k);

    // an animation of `keys` keyframes, `ms` apart, round and round
    private static CharacterAnim Cycle(int generic, string name, int keys, int ms, Func<double, MoonPose> at)
    {
        var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 0 };
        for (var k = 0; k < keys; k++) a.Keys.Add(at((double)k / keys).Key(ms));
        return a;
    }

    // The game's walk with hands of its own and wheels: each of its keyframes cut in shorter ones (a small wheel turns more than half round
    // in one of the game's, and the engine would blend it backwards), the round gone over as many times as brings the wheels back to where
    // they looked the same (`same` degrees), `pace` slower. `pose`: what the hands and the things do -- the pose, how far round the walk (0-1), how far the wheels turned (degrees)
    private static CharacterAnim Walk(int generic, string name, MoonRig rig, CharacterAnim walk, double pace, double wheel, double same, Action<MoonPose, double, double> pose)
    {
        var keys = new List<CharacterAnim.Key>();
        var loop = 0;
        for (var k = 0; k < walk.Keys.Count; k++)
        {
            if (k == walk.LoopFrame) loop = keys.Count;
            // (into the loop's first keyframe from the one before it: the game's own lead-in, or the loop's last, the same place)
            var from = walk.Keys[k == 0 ? 0 : k - 1]; var to = walk.Keys[k];
            var n = Math.Max(1, (int)Math.Round(to.Milliseconds / 100.0));
            for (var s = 1; s <= n; s++)
            {
                var f = (float)s / n;
                var mid = to.Copy();
                mid.Milliseconds = (int)Math.Round(to.Milliseconds * pace / n); mid.Step = to.Step / n;
                for (var b = 0; b < mid.Bones.Count; b++)
                {
                    var (type, v) = to.Bones[b]; var u = from.Bones[b].Value;
                    float L(float x, float y) { var d = y - x; if ((type & 1) == 0) d = (d + 540) % 360 - 180; return x + d * f; }
                    mid.Bones[b] = (type, new Vector3(L(u.X, v.X), L(u.Y, v.Y), L(u.Z, v.Z)));
                }
                keys.Add(mid);
            }
        }
        var round = keys.Skip(loop).ToList();
        double length = round.Sum(k => k.Step.Z), turn = wheel > 0 ? length / wheel * 180 / Math.PI : 0;
        var times = wheel <= 0 ? 1 : Enumerable.Range(1, 4).OrderBy(r => Math.Abs(Math.Max(1, Math.Round(turn * r / same)) * same / (turn * r) - 1) + r * 0.008).First();
        var per = wheel <= 0 ? 0 : Math.Max(1, Math.Round(turn * times / same)) * same / (length * times);
        var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = loop };
        double turned = 0, gone = 0;
        foreach (var (k, i) in keys.Take(loop).Concat(Enumerable.Range(0, times).SelectMany(_ => round)).Select((k, i) => (k, i)))
        {
            turned += k.Step.Z * per;
            if (i >= loop) gone += k.Milliseconds / (double)round.Sum(q => q.Milliseconds);
            var p = new MoonPose(rig, k);
            pose(p, gone, turned);
            a.Keys.Add(p.Key(k.Milliseconds, k.Step));
        }
        return a;
    }

    // someone sitting: down (or up) onto a seat `seat` high, his short legs before him, each swung `swing` degrees from hanging
    private static void SitFranco(MoonPose p, float seat, float swing0 = 0, float swing1 = 0, float apart = 0.12f)
    {
        p.Lift(seat - 246);
        foreach (var (side, swing) in new[] { (0, swing0), (1, swing1) })
        {
            var s = side == 0 ? 1f : -1f;
            var a = swing * MathF.PI / 180;
            p.Leg(side, V(s * apart, -0.16f, 1), V(0, -MathF.Cos(a), MathF.Sin(a)), V(s * 0.2f, MathF.Sin(a) * 0.8f, 1));
        }
    }

    // every one of them, made from the game's bodies and animations (`failed`: a look at them before a build goes on past one that can't be made)
    public static List<One> Make(HqrArchive bodies, HqrArchive anims, Action<string>? failed = null)
    {
        var c = new Cast(bodies, anims);
        foreach (var make in new Action<Cast>[] { MakeKeeper, MakeFitter, MakeCourier, MakeCook, MakePlayers, MakeMessenger, MakeTailor, MakeLaundry, MakeAcolytes, MakeCableLayer, MakeStoreman, MakePorter, MakeNightPorter, MakeCleaner, MakeDispatcher, MakeGoingHome, MakeHostess, MakeTeaMan })
            try { make(c); }
            catch (Exception e) when (failed is not null) { failed($"{make.Method.Name}: {e.Message}"); }
        return c.All;
    }
}

using System.Numerics;
using LBAAssembler.Characters;

namespace LBAAssembler.Terrain.Ballroom;

// The guests round the room and its staff, at BallroomRoom.GuestSpots: sitting on the settees and gilt chairs (their hips at the seat's
// top, their thighs along it, shins down), standing by the refreshments and the floor's corners; the master of ceremonies in livery by the
// doors with his staff, the waiter in tails behind the refreshment table with a tray of glasses. Both worlds' kinds. Each keeps a small
// life going through four bars (4,800 ms, twelve keyframes): the sitters' hands in their laps or fanning, heads turning to the dancing;
// those standing shifting their weight, talking with a hand, sipping now and then; the waiter's tray held up level, the master of
// ceremonies' staff upright at his side as he looks about.
internal static partial class BallroomDancers
{
    // Someone at one of the guests' spots (by its name), the line they answer with
    public sealed record Guest(Who Who, string Spot, BallroomRoom.BallLine Line);

    public static readonly Guest[] Guests =
    {
        new(new("an old Sup lady in plum", 263, Gown(Plum, sleeves: true), Drop: new[] { 20 }, Holds: Held.Fan), "north settee A left", BallroomRoom.BallLine.GuestD),
        new(new("a Wannie grandmother in wine", 329, Gown(Wine, barefoot: true)), "north settee A right", BallroomRoom.BallLine.GuestC),
        new(new("a Grobo in tails", 54, Tails(barefoot: true)), "north settee B left", BallroomRoom.BallLine.GuestA),
        new(new("a Quetch in silver", 229, Gown(Silver), Holds: Held.Fan), "north settee B right", BallroomRoom.BallLine.GuestD),
        new(new("a Rabbibunny in tails with a glass", 56, Tails() with { Hide = new[] { 221 } }, Holds: Held.Glass), "refreshments guest", BallroomRoom.BallLine.GuestA),
        new(new("the waiter, a Franco", 186, Tails() with { Gloves = ShirtWhite, HideBones = new[] { 6, 7, 8, 18, 22, 23, 28, 29 } }, Holds: Held.Tray), "refreshments waiter", BallroomRoom.BallLine.Waiter),
        new(new("the master of ceremonies, a Sup", 84, new Look(Dress.Livery, Crimson, Gloves: ShirtWhite), Holds: Held.Staff), "master of ceremonies", BallroomRoom.BallLine.Mc),
        new(new("a Quetch in tails", 37, Tails()), "west settee north", BallroomRoom.BallLine.GuestA),
        new(new("a Franco lady in sky blue", 428, Gown(SkyBlue)), "west settee south", BallroomRoom.BallLine.GuestD),
        new(new("a Sphero in tails", 127, Tails(noShirt: true)), "east chair 1", BallroomRoom.BallLine.GuestC),
        new(new("a Mosquibee in tails", 318, Tails(barefoot: true)), "east chair 2", BallroomRoom.BallLine.GuestB),
        new(new("a Grobo in tails", 128, Tails(barefoot: true)), "east chair 3", BallroomRoom.BallLine.GuestC),
        new(new("a Franco lady in lilac", 447, Gown(Lilac)), "south chair 1", BallroomRoom.BallLine.GuestC),
        new(new("a Sup in tails", 412, Tails()), "south chair 2", BallroomRoom.BallLine.GuestB),
        new(new("a Grobo lady in rose", 104, Gown(Rose, barefoot: true)), "south chair 3", BallroomRoom.BallLine.GuestD),
        new(new("a Mosquibee in tails", 396, Tails(barefoot: true)), "standing south-west", BallroomRoom.BallLine.GuestB),
        new(new("a Franco in tails with a glass", 424, Tails()), "standing north-east", BallroomRoom.BallLine.GuestB),
    };

    internal static BallroomRoom.Spot SpotOf(Guest g) => BallroomRoom.GuestSpots.FirstOrDefault(s => s.Name == g.Spot) ?? throw new InvalidDataException($"no guests' spot '{g.Spot}'");

    public const int GuestKeyMs = 400;

    internal static (byte[] Body, CharacterAnim Anim) MakeGuest(HqrArchive bodies, Guest g)
    {
        var who = g.Who;
        var source = bodies.Read(who.Source);
        var (p, r, _) = Source(source, who);
        var k = new Skeleton(p);
        var me = FrameOf(k, r);
        var sits = SpotOf(g).Sitting;
        var basePose = sits ? Seated(k, r, me, BallroomRoom.SeatTop) : Zero(k);
        var sBase = k.Pose(basePose);
        var sc = Math.Clamp(me.Height / 1600, 0.55f, 1f);
        var shL = me.Arms ? sBase.Origin[r.ArmL[0]] : Vector3.Zero;
        var shR = me.Arms ? sBase.Origin[r.ArmR[0]] : Vector3.Zero;
        var root = basePose[r.Root].Value;
        var front = me.ChestFront + root.Z;
        var reach = me.Reach;
        // (the lap: on the thighs, a little in from the knees)
        var hipY = sits ? BallroomRoom.SeatTop + Math.Clamp(me.HipY * 0.1f, 30, 80) : me.HipY;
        var thigh = r.LegL[1] >= 0 ? Vector3.Distance(k.RestPivot(r.LegL[0]), k.RestPivot(r.LegL[1])) : 150;
        var lapZ = root.Z + thigh * 0.55f;
        var lapY = hipY + 50;
        var gripL = me.Arms ? Grip(k, r.ArmL) : Vector3.Zero;
        var gripR = me.Arms ? Grip(k, r.ArmR) : Vector3.Zero;
        var handR = me.Arms ? (r.ArmR[2] >= 0 ? r.ArmR[2] : r.ArmR[1]) : -1;
        var handL = me.Arms ? (r.ArmL[2] >= 0 ? r.ArmL[2] : r.ArmL[1]) : -1;
        var keys = new List<List<(int Type, Vector3 Value)>>();
        double[]? keepTray = null;
        for (var key = 0; key < WaltzKeys; key++)
        {
            var bones = basePose.ToList();
            var t = key * MathF.Tau / WaltzKeys;
            // the head turning slowly to watch the floor and back; the body breathing; one standing shifting its weight
            if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(2 * MathF.Sin(2 * t), 14 * MathF.Sin(t), 0));
            else if (r.Head == r.Hips && !sits) Set(bones, r.Head, new Vector3(0, 6 * MathF.Sin(t), 2 * MathF.Sin(2 * t)));
            if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(1.5f * MathF.Sin(2 * t), 0, sits ? 0 : 1.5f * MathF.Sin(t)));
            if (!sits && r.Hips != r.Head) Set(bones, r.Hips, new Vector3(0, 0, 2 * MathF.Sin(t)));
            Wings(k, r, bones, key);
            if (me.Arms)
            {
                Vector3 lapL = new(shL.X * 0.55f, lapY, lapZ), lapR = new(shR.X * 0.55f, lapY, lapZ);
                // (the arms down at the sides, a little forward: where a hand rests standing)
                Vector3 sideL = shL + new Vector3(20, -reach * 0.9f, reach * 0.25f), sideR = shR + new Vector3(-20, -reach * 0.9f, reach * 0.25f);
                Vector3 l, rr;
                switch (who.Holds)
                {
                    case Held.Fan:
                        // (the fan before the chin in the right hand, fanning: the hand to and fro; the left in the lap)
                        l = sits ? lapL : sideL;
                        rr = new Vector3(shR.X * 0.2f + 30 * MathF.Sin(4 * t) * sc, shR.Y - reach * 0.15f, front + reach * 0.3f);
                        break;
                    case Held.Glass:
                        // (the glass held before the chest, raised to the lips once in the four bars)
                        l = sits ? lapL : sideL;
                        rr = key is 4 or 5 ? new Vector3(shR.X * 0.15f, shR.Y + reach * 0.05f, front + reach * 0.22f)
                                           : new Vector3(shR.X * 0.6f, shR.Y - reach * 0.4f, front + reach * 0.35f);
                        break;
                    case Held.Tray:
                        // (the tray held up level on the left hand, out before the shoulder; the right hand behind the back)
                        l = shL + new Vector3(reach * 0.25f, -reach * 0.05f, reach * 0.55f);
                        rr = new Vector3(shR.X * 0.2f, hipY + 40, me.Back + root.Z - 40);
                        break;
                    case Held.Staff:
                        // (the staff upright at his right side, the hand on it at the chest's height; the left hand at his back)
                        l = new Vector3(shL.X * 0.2f, hipY + 40, me.Back - 40);
                        rr = shR + new Vector3(-reach * 0.25f, -reach * 0.45f, reach * 0.35f);
                        break;
                    default:
                        // (hands in the lap, or one standing talking with a hand)
                        l = sits ? lapL : sideL;
                        rr = sits ? lapR : shR + new Vector3(reach * 0.15f, -reach * (0.5f - 0.12f * MathF.Max(0, MathF.Sin(t * 2))), reach * 0.55f);
                        break;
                }
                Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, l, new Vector3(1, -0.4f, -0.8f));
                Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, rr, new Vector3(-1, -0.4f, -0.8f));
                if (who.Holds == Held.Tray && r.ArmL[2] >= 0)
                {
                    // (the tray kept level whatever the arm does: the hand's turn as on the first key, in the body's frame)
                    var sk = k.Pose(bones);
                    if (keepTray is null) keepTray = Relative(sk.M[r.ArmL[2]], sk.M[r.Root]);
                    else Keep(k, bones, r.ArmL[2], r.Root, keepTray);
                }
            }
            keys.Add(bones);
        }
        var anim = new CharacterAnim { Name = who.Name, LoopFrame = 0 };
        foreach (var b in keys) anim.Keys.Add(new CharacterAnim.Key { Milliseconds = GuestKeyMs, Bones = b });
        var body = Body(source, who, sits ? _ => basePose : null, (parts, e, k2) =>
        {
            if (!me.Arms || who.Holds == Held.Nothing) return;
            var s0 = k2.Pose(keys[0]);
            var m = new Maker(e, k2, s0);
            var gr = k2.Place(s0, r.ArmR[1], gripR);
            var gl = k2.Place(s0, r.ArmL[1], gripL);
            var elbowR = s0.Origin[r.ArmR[1]];
            switch (who.Holds)
            {
                case Held.Fan:
                    Fan(m, handR, gr, Vector3.Normalize(Vector3.Normalize(gr - elbowR) + new Vector3(0, 0.9f, 0)), new Vector3(0, 0, 1), 230 * sc, who.Look.Colour + 4);
                    break;
                case Held.Glass:
                    Glass(m, handR, gr - new Vector3(0, 70 * sc, 0), Vector3.UnitY, 170 * sc);
                    break;
                case Held.Tray:
                    Tray(m, handL, gl + new Vector3(0, 25 * sc, 0), 210 * sc, 150 * sc);
                    break;
                case Held.Staff:
                    Staff(m, handR, new Vector3(gr.X - 30 * sc, 0, gr.Z), Vector3.UnitY, me.Height * 1.15f);
                    break;
            }
        });
        return (body, anim);
    }

    // Where the guest's actor goes: its spot, its feet on the floor
    private static Person Place(Dancer d, Guest g)
    {
        var s = SpotOf(g);
        return new Person(d, g.Line, s.X, BallroomRoom.FloorY, s.Z, s.Beta);
    }
}

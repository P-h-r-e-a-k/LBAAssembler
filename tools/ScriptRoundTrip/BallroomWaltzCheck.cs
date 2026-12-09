using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain.Ballroom;
using LBAAssembler.Terrain.Palace;

namespace ScriptRoundTrip;

// The ballroom's waltz (BallroomDancers.Waltz) checked against the engine's carrying of the couples (RACEDANCE.CPP):
//   ballwaltz frames <game> <pair>...   each partner's measures for the hold (BallroomDancers.Frame) and the couple's hold
//   ballwaltz slide <game> <pair>...    each foot's way over the floor while it bears weight, the engine carrying the couple as it does:
//                                       how far a planted foot slides (the most, over each time it is down) -- near nothing is right
internal static class BallroomWaltzCheck
{
    public static int Run(string[] args)
    {
        var what = args[1];
        var bodies = HqrArchive.Open(Path.Combine(args[2], "BODY.HQR"));
        if (what == "feet")
        {
            // ballwaltz feet <game> <pair> <leader 1|0>: each key, each foot's place as the steps plan it and as the pose reaches it (the
            // body's own frame), the body's height
            var pr = BallroomDancers.Pairs[int.Parse(args[3])];
            var lead = args[4] == "1";
            var cp = BallroomDancers.MakeCouple(bodies, pr);
            var who = lead ? pr.Leader : pr.Follower;
            var (p, r, _) = BallroomDancers.Source(bodies.Read(who.Source), who);
            var k = new BallroomDancers.Skeleton(p);
            var me = BallroomDancers.FrameOf(k, r);
            var steps = new BallroomDancers.Steps(lead, cp.Hold, me);
            var waltz = lead ? cp.LeaderWaltz : cp.FollowerWaltz;
            int Ankle(int[] leg) => leg[2] >= 0 ? leg[2] : leg[1];
            for (var key = 0; key < waltz.Keys.Count; key++)
            {
                var phi = key * BallroomDancers.DanceKeyMs;
                var s = k.Pose(waltz.Keys[key].Bones);
                var fl = steps.Foot(true, phi);
                var fr = steps.Foot(false, phi);
                var al = s.Origin[Ankle(r.LegL)];
                var ar = s.Origin[Ankle(r.LegR)];
                Console.WriteLine($"key {key,2}: L plan ({fl.Q.X,5:0},{fl.Q.Y,5:0}) lift {fl.Lift:0.0} got ({al.X,5:0},{al.Y,4:0},{al.Z,5:0})   " +
                                  $"R plan ({fr.Q.X,5:0},{fr.Q.Y,5:0}) lift {fr.Lift:0.0} got ({ar.X,5:0},{ar.Y,4:0},{ar.Z,5:0})   root {waltz.Keys[key].Bones[r.Root].Value}");
            }
            return 0;
        }
        if (what == "pose")
        {
            // ballwaltz pose <game> <out> <scale> <pair> <phi ms>...: the couple as the engine has it at each time, from four sides
            var outDir = args[3];
            Directory.CreateDirectory(outDir);
            var scale = float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
            var pn = int.Parse(args[5]);
            var pr = BallroomDancers.Pairs[pn];
            var cp = BallroomDancers.MakeCouple(bodies, pr);
            var palette = BallroomPeoplePreview.Palette(args[2]);
            foreach (var phi in args.Skip(6).Select(int.Parse))
            {
                var key = phi / BallroomDancers.DanceKeyMs % cp.LeaderWaltz.Keys.Count;
                var (la, lt) = BallroomDancers.Carried(true, phi, cp.Hold.Hold, cp.Hold.TurnMs, cp.Hold.Pace);
                var (fa, ft) = BallroomDancers.Carried(false, phi, cp.Hold.Hold, cp.Hold.TurnMs, cp.Hold.Pace);
                var mid = (la + fa) / 2;
                var merged = BallroomPeoplePreview.Merge(new[]
                {
                    (cp.Leader, (List<(int Type, Vector3 Value)>?)cp.LeaderWaltz.Keys[key].Bones, new Vector3(la.X - mid.X, 0, la.Y - mid.Y), lt),
                    (cp.Follower, (List<(int Type, Vector3 Value)>?)cp.FollowerWaltz.Keys[key].Bones, new Vector3(fa.X - mid.X, 0, fa.Y - mid.Y), ft),
                });
                var path = Path.Combine(outDir, $"pose{pn}_{phi}.png");
                HotelPreview.Draw(merged, palette, path, scale);
                Console.WriteLine($"  -> {path}");
            }
            return 0;
        }
        var pairs = args.Skip(3).Select(int.Parse).ToList();
        if (pairs.Count == 0) pairs = Enumerable.Range(0, BallroomDancers.Pairs.Length).ToList();
        foreach (var n in pairs)
        {
            var pair = BallroomDancers.Pairs[n];
            switch (what)
            {
                case "frames":
                {
                    foreach (var who in new[] { pair.Leader, pair.Follower })
                    {
                        var (p, r, _) = BallroomDancers.Source(bodies.Read(who.Source), who);
                        var f = BallroomDancers.FrameOf(new BallroomDancers.Skeleton(p), r);
                        Console.WriteLine($"pair {n} {who.Name} (BODY {who.Source}): height {f.Height:0} hips {f.HipY:0} arms {f.Arms} knees {f.Knees} reach {f.Reach:0} " +
                                          $"shoulders L {f.ShoulderL} R {f.ShoulderR} blade y {f.BladeY:0} chest front {f.ChestFront:0} back {f.Back:0} belly {f.Belly:0} " +
                                          $"top {f.Top:0} head front {f.HeadFront:0} ankles {f.AnkleL} {f.AnkleR} foot {f.FootLength:0} muzzle {f.Muzzle:0} trunk {f.Trunk.Length} bones at {f.TrunkRoot} long {f.TrunkLength:0}");
                    }
                    var c = BallroomDancers.MakeCouple(bodies, pair);
                    Console.WriteLine($"pair {n}: {pair.Hold} hold -> {c.Hold.Hold} out each, step {c.Hold.Step:0}, joined {c.Hold.Joined}");
                    break;
                }
                case "slide":
                {
                    var c = BallroomDancers.MakeCouple(bodies, pair);
                    foreach (var (who, waltz, leader) in new[] { (pair.Leader, c.LeaderWaltz, true), (pair.Follower, c.FollowerWaltz, false) })
                    {
                        var (p, r, _) = BallroomDancers.Source(bodies.Read(who.Source), who);
                        var k = new BallroomDancers.Skeleton(p);
                        var foot = new[] { r.LegL[2] >= 0 ? r.LegL[2] : r.LegL[1], r.LegR[2] >= 0 ? r.LegR[2] : r.LegR[1] };
                        var keyMs = waltz.Keys[0].Milliseconds;
                        // (each foot's toes -- its lowest points at the front, which stay down as the heel rises -- at each key: posed, then where
                        // the engine has the partner then and turned as it has it; down while within 12 of the lowest they come)
                        // (a point of a foot touching the floor -- within 10 of the lowest any comes -- at two keys running: how far it went over
                        // the floor between them; the most, the foot's slide in 100 ms. And the lowest the foot comes against its rest's sole)
                        var worst = new float[2];
                        var under = new float[2];
                        for (var side = 0; side < 2; side++)
                        {
                            var pts = BallroomDancers.Subtree(k, foot[side]).SelectMany(k.PointsOf).ToList();
                            var keys = waltz.Keys.Count;
                            var world = new (Vector2 W, float Y)[keys + 1][];
                            for (var key = 0; key <= keys; key++)
                            {
                                var s = k.Pose(waltz.Keys[key % keys].Bones);
                                var (place, theta) = BallroomDancers.Carried(leader, key * keyMs, c.Hold.Hold, c.Hold.TurnMs, c.Hold.Pace);
                                world[key] = pts.Select(i => { var v = k.PointAt(s, i); return (BallroomDancers.ToWorld(new Vector2(v.X, v.Z), place, theta), v.Y); }).ToArray();
                            }
                            var floor = world.Min(w => w.Min(x => x.Y));
                            for (var key = 0; key < keys; key++)
                                for (var j = 0; j < pts.Count; j++)
                                    if (world[key][j].Y < floor + 10 && world[key + 1][j].Y < floor + 10)
                                    {
                                        var d = Vector2.Distance(world[key][j].W, world[key + 1][j].W);
                                        if (d > worst[side] && Environment.GetEnvironmentVariable("WALTZ_TRACE") == $"{n}{side}") Console.WriteLine($"  key {key} point {pts[j]}: {d:0}");
                                        worst[side] = MathF.Max(worst[side], d);
                                    }
                            under[side] = floor - pts.Min(i => k.Rest[i].Y);
                        }
                        Console.WriteLine($"pair {n} {who.Name}: hold {c.Hold.Hold} turn {c.Hold.TurnMs} pace {c.Hold.Pace}: a foot on the floor slides at most " +
                                          $"L {worst[0]:0} R {worst[1]:0} in 100 ms (the couple goes {c.Hold.Pace / 10:0}); lowest {under[0]:0} / {under[1]:0} against the sole");
                    }
                    break;
                }
            }
        }
        return 0;
    }
}

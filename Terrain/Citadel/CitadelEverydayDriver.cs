using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen at the wheel of his buggy in his everyday clothes, before the racing suit is his (the user, 2026-12-11: "Before Twinsen gets his
// racing suit when he's in the car he's wearing his tunic, we should replace this model"): until then the buggy's own driver with the
// tunic's polygons recoloured (CitadelOveralls, 2026-11-20) -- the tunic's shape still, its wide sleeves, its skirt over his lap in the
// tunic's blue and the medallion's chain on his chest. Here his everyday body itself (BODY.HQR 0: the shirt, the belt, the jeans, the
// shoes) sits in the car instead: the tunic's polygons, the medallion and its chain taken out of the buggy's driver, and the everyday body's
// pelvis, chest, arms and legs put in, posed seated -- his chest under the car's own head and neck (the buggy's bone 15, which the game
// turns as he steers), leaned back a little against the seat; his arms straight out to his hands on the wheel (the buggy's two hand
// spheres on its steering bone, 13), the sleeves from the shoulders on the torso's bone (14) to the cuffs on the steering's, so his hands
// go round with the wheel; his legs out along the car's floor, the knees a little up (the car's own bone, 2, hidden in its body but for
// the lap). The shirt's pattern is a texture of the everyday body's, which the buggy's bodies don't carry: the shirt its colour, lit.
internal static class CitadelEverydayDriver
{
    // the buggy's bones: the car (with the driver's lap), the steering (the wheel, the forearms and the hands), the driver's torso, his head
    private const int CarBone = 2, WheelBone = 13, TorsoBone = 14, HeadBone = 15;
    // the everyday body's bones
    private const int Pelvis = 2, Chest = 3, ArmR = 4, ArmL = 6, ThighR = 8, ShinR = 9, FootR = 10, ThighL = 11, ShinL = 12, FootL = 13;
    // the everyday body's points: the shirt's neck opening, the shoulders' pivots, the wrists' rings, the hips' and the knees' pivots
    private static readonly int[] NeckRing = { 28, 29, 31, 32 };
    private const int ShoulderR = 37, ShoulderL = 38, HipR = 4, HipL = 5, KneeR = 81, KneeL = 99, AnkleR = 85, AnkleL = 105;
    private static readonly int[] WristR = { 54, 55, 56, 57, 58 }, WristL = { 69, 70, 71, 72, 73 };
    // the buggy driver's: the medallion's gold and its chain's colour (lines)
    private const int Medallion = 96, Chain = 107;
    // the everyday body's colours (CitadelOveralls: Shirt 224, Jeans 194, Belt 97; the jeans' seams 176, the shoes 80)
    private const int Shirt = 224, Jeans = 194, Seam = 176, Belt = 97, Shoes = 80;
    // (and what of him is not cloth: his skin's ramp, his hair, his eyes and lashes)
    private const int Skin = 32, Hair = 218, Eyes = 197, Lashes = 35;

    // The pose (in the buggy's frame: x right, y up, z forward; its steering wheel's middle (0, 499, 166), the head's pivot (0, 678, -100))
    // where the shirt's neck opening goes, round the bottom of the car's neck
    public static Vector3 NeckAt = new(0, 644, -104);
    // leaned back from upright, degrees
    public static float Recline = 9;
    // the thighs' and the shins' slopes, degrees over the level, pointing forward: his knees up in the cockpit, his shins out along the
    // inside of the car's nose -- his hips are low in the seat, and the nose's underside over the road, so legs out level went through it
    public static float ThighRise = 34, ShinRise = 0;
    // the feet turned down from square to the shins (pointing up, out level), degrees: the toes forward along the nose, under its top
    public static float FootPoint = 82;
    // how far short of the hand sphere's middle the cuff ends, along the arm
    public static float CuffShort = 26;

    public static byte[] Build(byte[] driving, byte[] everyday)
    {
        var car = Body.Read(driving, 2);
        var man = Body.Read(everyday, 2);
        var cw = car.World();
        if (car.Bones.Count <= HeadBone || man.Bones.Count < 19) throw new InvalidDataException("not the buggy's driver and Twinsen's everyday body");
        var tunic = Tunic(car);
        var removed = tunic.Count(t => t);
        car.Faces = car.Faces.Where((_, i) => !tunic[i]).ToList();
        car.Lines.RemoveAll(l => l.Colour == Chain);

        var (place, faces, hands, dash, underBonnet) = Seat(car, man);
        var used = faces.SelectMany(f => f.Points).ToHashSet();

        // ---- in: the points each on its bone (after the bone's own), the polygons on them
        var byBone = used.OrderBy(p => p).GroupBy(p => place[p].Bone).ToDictionary(g => g.Key, g => g.ToList());
        var world = new List<Vector3>();
        var light = new List<float>();
        var oldAt = new int[cw.Length];
        var newAt = new Dictionary<int, int>();
        var bones = new List<Bone>();
        for (var b = 0; b < car.Bones.Count; b++)
        {
            var bone = car.Bones[b];
            var start = world.Count;
            for (var p = bone.Start; p < bone.Start + bone.Count; p++)
            {
                oldAt[p] = world.Count;
                world.Add(cw[p]);
                light.Add(car.LightScale is { } ls && p < ls.Length ? ls[p] : 1f);
            }
            foreach (var p in byBone.GetValueOrDefault(b) ?? new List<int>())
            {
                newAt[p] = world.Count;
                world.Add(place[p].At);
                light.Add(man.LightScale is { } ms && p < ms.Length ? ms[p] : 1f);
            }
            bones.Add(bone with { Start = start, Count = world.Count - start });
        }
        for (var b = 0; b < bones.Count; b++) bones[b] = bones[b] with { Pivot = oldAt[car.Bones[b].Pivot] };
        car.Bones = bones;
        for (var i = 0; i < car.Faces.Count; i++) car.Faces[i] = car.Faces[i] with { Points = car.Faces[i].Points.Select(p => oldAt[p]).ToArray(), PointNormals = null };
        for (var i = 0; i < car.Lines.Count; i++) car.Lines[i] = car.Lines[i] with { A = oldAt[car.Lines[i].A], B = oldAt[car.Lines[i].B] };
        for (var i = 0; i < car.Spheres.Count; i++) car.Spheres[i] = car.Spheres[i] with { Point = oldAt[car.Spheres[i].Point] };
        foreach (var (points, colour, _) in faces) car.Faces.Add(new Face(points.Select(p => newAt[p]).ToArray(), colour, Material: -1));
        if (car.LightScale is not null) car.LightScale = light.ToArray();
        car.Vertices = Enumerable.Repeat(Vector3.Zero, world.Count).ToList();
        car.SetWorld(world.ToArray());
        car.Lit = true;
        // (more than the classic engine's 550 for the firing body: a body only this engine draws)
        if (car.Vertices.Count > 550 || car.Faces.Count + car.Lines.Count + car.Spheres.Count > 550) car.LimitOverride = Body.RacingLimit;
        LastLog = $"{removed} of the tunic's and the medallion's polygons out, {faces.Count} of the everyday body's in ({used.Count} points), " +
                  $"{underBonnet} under the bonnet left out (all past the dash, z {dash:0})";
        return car.Write();
    }

    public static string LastLog { get; private set; } = "";

    // Which of the buggy's driver's polygons are his tunic and his medallion (by number)
    internal static bool[] Tunic(Body car)
    {
        int CarBoneOf(int p) => car.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        // ---- out: the tunic -- its ramp the colour most of the torso's polygons have (the tunic's blue, or the suit's on a folder built
        // before), on the torso and the steering, and on the car's bone those of that ramp all of whose points the driver's polygons use --
        // the medallion's gold on the torso, and its chain
        var torsoRamps = car.Faces.Where(f => CarBoneOf(f.Points[0]) == TorsoBone && f.Colour != Medallion && f.Colour >> 4 != 2).GroupBy(f => f.Colour >> 4)
            .OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        if (torsoRamps.Count == 0) throw new InvalidDataException("the buggy's driver has no tunic on his torso");
        var ramp = torsoRamps[0];
        bool Robe(Face f) => f.Colour >> 4 == ramp;
        bool OnDriver(Face f) => f.Points.Any(p => CarBoneOf(p) is WheelBone or TorsoBone);
        var driverPoints = car.Faces.Where(f => Robe(f) && OnDriver(f)).SelectMany(f => f.Points).ToHashSet();
        return car.Faces.Select(f => Robe(f) && (OnDriver(f) || f.Points.All(driverPoints.Contains))
                                               || f.Colour == Medallion && CarBoneOf(f.Points[0]) == TorsoBone).ToArray();
    }

    // How he sits in the buggy (`car`: one of the buggy's driving bodies, `man`: his everyday body, or his racing overalls made of it --
    // the same points): where each of his points that comes along goes and on which of the buggy's bones; his clothes' polygons on them
    // (their numbers in `man`, and what cloth each was on the everyday body: the overalls' polygons are the same ones in other colours);
    // the buggy's hands on the wheel; the dash, and how many polygons were left out under the bonnet.
    // `size`: the buggy's against the game's own (the race's small copies are half): the pose's measures with it.
    internal static (Dictionary<int, (Vector3 At, int Bone)> Place, List<(int[] Points, int Colour, int Index)> Faces, List<Vector3> Hands, float Dash, int UnderBonnet) Seat(Body car, Body man, float size = 1)
    {
        var cw = car.World();
        var mw = man.World().Select(v => v * size).ToArray();
        int CarBoneOf(int p) => car.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        int ManBoneOf(int p) => man.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        // ---- the everyday body, posed
        Vector3 Mean(IEnumerable<int> ps) => ps.Aggregate(Vector3.Zero, (s, p) => s + mw[p]) / ps.Count();
        var neck = Mean(NeckRing);
        // (his upper body: leaned back about the neck, the neck where the car's is)
        var torso = Matrix4x4.CreateTranslation(-neck) * Matrix4x4.CreateRotationX(-Recline * MathF.PI / 180) * Matrix4x4.CreateTranslation(NeckAt * size);
        Vector3 T(Vector3 v) => Vector3.Transform(v, torso);
        // (a leg: the thigh turned about the hip from where it points to ThighRise, then the shin and the foot about the knee to ShinRise --
        // each from the line its joints make, whatever slant the standing body gives it)
        Matrix4x4 About(Vector3 at, Matrix4x4 turn) => Matrix4x4.CreateTranslation(-at) * turn * Matrix4x4.CreateTranslation(at);
        Vector3 Ahead(float degrees) => new(0, MathF.Sin(degrees * MathF.PI / 180), MathF.Cos(degrees * MathF.PI / 180));
        Matrix4x4 Thigh(int hip, int knee)
        {
            Vector3 h = T(mw[hip]), k = T(mw[knee]);
            return torso * About(h, Rotation(Vector3.Normalize(k - h), Ahead(ThighRise)));
        }
        Matrix4x4 Shin(int hip, int knee, int ankle)
        {
            var thigh = Thigh(hip, knee);
            Vector3 k = Vector3.Transform(mw[knee], thigh), a = Vector3.Transform(mw[ankle], thigh);
            return thigh * About(k, Rotation(Vector3.Normalize(a - k), Ahead(ShinRise)));
        }
        Matrix4x4 Foot(int hip, int knee, int ankle)
        {
            var shin = Shin(hip, knee, ankle);
            return shin * About(Vector3.Transform(mw[ankle], shin), Matrix4x4.CreateRotationX(FootPoint * MathF.PI / 180));
        }
        // (an arm: straight from the shoulder to the hand on the wheel, the cuff CuffShort before the hand sphere's middle -- turned, then
        // stretched or shortened along its length to reach)
        var hands = car.Spheres.Where(s => CarBoneOf(s.Point) == WheelBone).Select(s => cw[s.Point]).OrderBy(v => v.X).ToList();
        if (hands.Count != 2) throw new InvalidDataException($"the buggy's driver has {hands.Count} hands on the wheel, not 2");
        Matrix4x4 Arm(int shoulder, int[] wrist, Vector3 hand)
        {
            var s = T(mw[shoulder]);
            var w = T(Mean(wrist));
            var from = w - s;
            var to = hand - s;
            var along = Vector3.Normalize(to);
            var reach = to.Length() - CuffShort * size;
            var turn = Rotation(Vector3.Normalize(from), along);
            // (stretched along the arm only: the sleeve's girth kept)
            var k = reach / from.Length();
            var stretch = Matrix4x4.Identity + Outer(along, along) * (k - 1);
            return torso * Matrix4x4.CreateTranslation(-s) * turn * stretch * Matrix4x4.CreateTranslation(s);
        }
        var right = Arm(ShoulderR, WristR, hands[1]);
        var left = Arm(ShoulderL, WristL, hands[0]);

        // each of the everyday body's points that comes along: where it goes and on which of the buggy's bones
        var place = new Dictionary<int, (Vector3 At, int Bone)>();
        var wristSet = WristR.Concat(WristL).ToHashSet();
        for (var p = 0; p < mw.Length; p++)
        {
            var bone = ManBoneOf(p);
            (Vector3, int)? to = bone switch
            {
                Pelvis => (T(mw[p]), CarBone),
                Chest => (T(mw[p]), TorsoBone),
                ArmR => (Vector3.Transform(mw[p], right), wristSet.Contains(p) ? WheelBone : TorsoBone),
                ArmL => (Vector3.Transform(mw[p], left), wristSet.Contains(p) ? WheelBone : TorsoBone),
                ThighR => (Vector3.Transform(mw[p], Thigh(HipR, KneeR)), CarBone),
                ThighL => (Vector3.Transform(mw[p], Thigh(HipL, KneeL)), CarBone),
                ShinR => (Vector3.Transform(mw[p], Shin(HipR, KneeR, AnkleR)), CarBone),
                ShinL => (Vector3.Transform(mw[p], Shin(HipL, KneeL, AnkleL)), CarBone),
                FootR => (Vector3.Transform(mw[p], Foot(HipR, KneeR, AnkleR)), CarBone),
                FootL => (Vector3.Transform(mw[p], Foot(HipL, KneeL, AnkleL)), CarBone),
                _ => null,
            };
            if (to is { } t) place[p] = t;
        }
        // its polygons all of whose points come along (not the neck's, which reach the head, nor the hands' -- the buggy's spheres are his
        // hands), each the colour its cloth is: the shirt untextured, lit from the start of its ramp as the everyday body's other polygons are
        var faces = new List<(int[] Points, int Colour, int Index)>();
        // (`man` the overalls: every polygon not his skin's, hair's or eyes' is cloth -- the suit's colour, its white, the seams, the shoes)
        for (var i = 0; i < man.Faces.Count; i++)
        {
            var f = man.Faces[i];
            if (!f.Points.All(place.ContainsKey)) continue;
            if (f.Colour is not (Skin or Hair or Eyes or Lashes)) faces.Add((f.Points, f.Colour, i));
        }
        // (what of him is under the bonnet left out: the engine draws a body's polygons by their farthest point, the farthest first, and
        // the bonnet's polygons reach back to the dash -- seen from in front they go down before any of his that lies all past it, out
        // along the inside of the nose: his shoes, the jeans' hems, the shins' ends, drawn over the bonnet in their turn (the user,
        // 2026-12-15: "Twinsen's feet are bleeding through the front of the car"). Inside the car's shell they are never to be seen;
        // the shins' polygons that reach back past the dash to his knees are drawn before the bonnet, and it covers them. The dash: the
        // car's points as high as his hands on the wheel or higher, the farthest forward of them)
        var handY = hands.Average(h => h.Y);
        var carBone = car.Bones[CarBone];
        var dash = Enumerable.Range(carBone.Start, carBone.Count).Where(p => cw[p].Y >= handY).Select(p => cw[p].Z).DefaultIfEmpty(float.MaxValue).Max();
        var underBonnet = faces.RemoveAll(f => f.Points.All(p => place[p].At.Z > dash));
        return (place, faces, hands, dash, underBonnet);
    }


    // the turn that takes unit vector a onto unit vector b (the shortest)
    private static Matrix4x4 Rotation(Vector3 a, Vector3 b)
    {
        var axis = Vector3.Cross(a, b);
        var sin = axis.Length();
        var cos = Vector3.Dot(a, b);
        if (sin < 1e-6f) return cos > 0 ? Matrix4x4.Identity : Matrix4x4.CreateFromAxisAngle(MathF.Abs(a.X) < 0.9f ? Vector3.Normalize(Vector3.Cross(a, Vector3.UnitX)) : Vector3.UnitY, MathF.PI);
        return Matrix4x4.CreateFromAxisAngle(axis / sin, MathF.Atan2(sin, cos));
    }

    // u v^T as a matrix that works on row vectors (Vector3.Transform: v * M)
    private static Matrix4x4 Outer(Vector3 u, Vector3 v) => new(
        u.X * v.X, u.X * v.Y, u.X * v.Z, 0,
        u.Y * v.X, u.Y * v.Y, u.Y * v.Z, 0,
        u.Z * v.X, u.Z * v.Y, u.Z * v.Z, 0,
        0, 0, 0, 0);
}

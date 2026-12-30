using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's racing suit on him in the game's bodies that have him with something else and in a pose of that body's own -- on the back of
// the rabbibunny's scooter, astride the Dino-Fly, in the ferryman's boat, over the crocodile's arm, looking out of a crate (CitadelDress:
// the user's words and what is done to a body). There his tunic is not his standing body's bones: its skirt and his shoes are points of
// the scooter's, the Dino-Fly's or the boat's own bone, both his arms may be one bone. So the suit is posed limb by limb from the joints
// he has there (Figure: his neck, the way his chest stands, where his hands and feet are -- read off the game's body) and each of its
// parts put on the bone that carried that part of the tunic: the chest stands on his neck, the pelvis under it, an arm from its shoulder
// to the hand's sphere bent where the tunic's elbow was, a leg from its hip to where his shoe was. His head, his hair and his hands'
// spheres are the body's own and stay.
internal static class CitadelDressPoses
{
    // an arm: the body's bones for the upper arm and the forearm (they may be one), where the hand's sphere is, a point his elbow bends towards
    internal sealed record Arm(int Upper, int Fore, Vector3 Hand, Vector3 Elbow);
    // a leg: the body's bones for thigh, shin and foot, where his ankle is, a point his knee bends towards, the way his toes point
    internal sealed record Leg(int Thigh, int Shin, int Foot, Vector3 Ankle, Vector3 Knee, Vector3 Toe);
    // (Plus: the limb on his +x side as the suit stands, bones 4-5 and 8-10; Minus: 6-7 and 11-13)
    internal sealed class Figure
    {
        public float Size = 1;                      // how big he is there beside his own body
        public int Chest; public Vector3 Neck, Up, Across;   // the chest's bone; where his head hangs; from his waist to his neck; from his -x shoulder to his +x one
        public int Pelvis = -1; public Vector3? Hips;        // the pelvis's bone (-1: left out, and his legs); the middle between his hips (null: straight under his chest)
        public Arm? ArmPlus, ArmMinus; public Leg? LegPlus, LegMinus;
        public int[] Own = [];                      // his bones: every polygon on them only goes
        public int[] Head = [];                     // his head's and hair's: they stay
        public int[] Shared = [];                   // bones of the body's own that carry parts of his tunic: polygons of its colours on them go
        public float? Floor;                        // nothing of him under this height (the crate's lid: his arms lie on it, his hands a little over it)
        public (int Bone, Vector3 Pivot)[] Check = [];  // bones' pivots as they must be: the body is the one these numbers were read from
    }

    private readonly record struct Part(Vector3 From, Matrix4x4 Turn, float Scale, Vector3 To)
    {
        public Vector3 At(Vector3 p) => To + Scale * Vector3.Transform(p - From, Turn);
    }

    // the turn that takes one direction to another the short way
    private static Matrix4x4 Arc(Vector3 from, Vector3 to)
    {
        from = Vector3.Normalize(from); to = Vector3.Normalize(to);
        var dot = Vector3.Dot(from, to);
        if (dot > 0.99999f) return Matrix4x4.Identity;
        var axis = dot < -0.99999f ? Vector3.Normalize(Vector3.Cross(from, MathF.Abs(from.X) < 0.9f ? Vector3.UnitX : Vector3.UnitY)) : Vector3.Normalize(Vector3.Cross(from, to));
        return Matrix4x4.CreateFromAxisAngle(axis, MathF.Acos(Math.Clamp(dot, -1, 1)));
    }
    private static Matrix4x4 Then(Matrix4x4 turn, Vector3 from, Vector3 to) => turn * Arc(Vector3.TransformNormal(from, turn), to);

    // the joint between two lengths from `a` to `c`, bent towards `hint`; and by how much both must grow to reach (1: they do)
    private static (Vector3 Joint, float Stretch) Bend(Vector3 a, Vector3 c, float l1, float l2, Vector3 hint)
    {
        var d = Vector3.Distance(a, c);
        var n = (c - a) / d;
        if (d >= l1 + l2) return (a + n * d * l1 / (l1 + l2), d / (l1 + l2));
        var x = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
        var h = MathF.Sqrt(MathF.Max(0, l1 * l1 - x * x));
        var pole = hint - a; pole -= n * Vector3.Dot(pole, n);
        pole = pole.LengthSquared() < 1e-6f ? Vector3.Zero : Vector3.Normalize(pole);
        return (a + n * x + pole * h, 1);
    }

    // The suit on him as `f` has him. Null: no medallion on the body (done before).
    internal static byte[]? Posed(byte[] bytes, Body suit, Figure f)
    {
        var body = RawBody.Parse(bytes);
        if (!CitadelDress.HasMedallion(body)) return null;
        if (suit.Bones.Count != CitadelDress.OwnBones) throw new InvalidDataException("not his own body's bones in the suit");
        foreach (var (bone, pivot) in f.Check)
            if (bone >= body.Bones.Count || Vector3.Distance(body.World[body.Bones[bone].Pivot], pivot) > 3) throw new InvalidDataException($"not the body the pose was read from (bone {bone})");
        var sw = suit.World();
        Vector3 Joint(int k) => sw[suit.Bones[k].Pivot];
        int SuitBone(int p) => suit.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        Vector3 HandOf(int k) => suit.Spheres.Where(s => SuitBone(s.Point) == k).Select(s => sw[s.Point]).First();

        // where each of the suit's bones goes
        var parts = new Dictionary<int, (Part Part, int Bone)>();
        var moved = new List<(int Point, Vector3 To)>();
        var waist = Joint(3); var neck = Joint(14);
        var y = Vector3.Normalize(f.Up); var z = Vector3.Normalize(Vector3.Cross(f.Across, y)); var x = Vector3.Cross(y, z);
        var stand = Arc(neck - waist, Vector3.UnitY) * new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        var chest = new Part(neck, stand, f.Size, f.Neck);
        parts[3] = (chest, f.Chest);
        var pelvis = new Part(waist, f.Hips is { } hips ? Then(stand, (Joint(8) + Joint(11)) / 2 - waist, hips - chest.At(waist)) : stand, f.Size, chest.At(waist));
        if (f.Pelvis >= 0) { parts[2] = (pelvis, f.Pelvis); parts[1] = (pelvis, f.Pelvis); }
        void Limb(int first, Part from, int[] bones, Vector3 end, Vector3 hint, Vector3? toe, Vector3 restEnd)
        {
            var a0 = Joint(first); var b0 = Joint(first + 1);
            var a = from.At(a0);
            var (b, stretch) = Bend(a, end, f.Size * Vector3.Distance(a0, b0), f.Size * Vector3.Distance(b0, restEnd), hint);
            // (out of reach by more than a little: the hand comes to the sleeve's end, not the sleeve drawn out to the hand)
            if (stretch > 1.04f) { end = a + (end - a) * 1.04f / stretch; (b, stretch) = Bend(a, end, f.Size * Vector3.Distance(a0, b0), f.Size * Vector3.Distance(b0, restEnd), hint); }
            var upper = new Part(a0, Then(from.Turn, b0 - a0, b - a), f.Size * stretch, a);
            var lower = new Part(b0, Then(upper.Turn, restEnd - b0, end - b), f.Size * stretch, b);
            parts[first] = (upper, bones[0]); parts[first + 1] = (lower, bones[1]);
            if (toe is { } t) parts[first + 2] = (new Part(restEnd, Then(lower.Turn, Vector3.UnitZ, t), f.Size, lower.At(restEnd)), bones[2]);
            else
            {
                // (his hand: the body's own sphere, at the sleeve's end)
                var hand = body.Spheres.Where(s => body.PointBone[s.Point] == bones[1]).OrderBy(s => Vector3.Distance(body.World[s.Point], end)).FirstOrDefault();
                if (hand is not null) moved.Add((hand.Point, lower.At(restEnd)));
            }
        }
        if (f.ArmPlus is { } ap) Limb(4, chest, [ap.Upper, ap.Fore], ap.Hand, ap.Elbow, null, HandOf(5));
        if (f.ArmMinus is { } am) Limb(6, chest, [am.Upper, am.Fore], am.Hand, am.Elbow, null, HandOf(7));
        if (f.Pelvis >= 0 && f.LegPlus is { } lp) Limb(8, pelvis, [lp.Thigh, lp.Shin, lp.Foot], lp.Ankle, lp.Knee, lp.Toe, Joint(10));
        if (f.Pelvis >= 0 && f.LegMinus is { } lm) Limb(11, pelvis, [lm.Thigh, lm.Shin, lm.Foot], lm.Ankle, lm.Knee, lm.Toe, Joint(13));

        // out: the medallion; all that is on his bones only; the tunic's colours on the bones he shares
        var own = f.Own.ToHashSet(); var all = f.Own.Concat(f.Shared).Concat(f.Head).ToHashSet();
        CitadelDress.TakeMedallion(body);
        body.Polys.RemoveAll(p => p.Points.All(q => own.Contains(body.PointBone[q]))
                                  || CitadelDress.IsTunic(p.Colour) && p.Points.All(q => all.Contains(body.PointBone[q])));
        CitadelDress.LastKept = body.Polys.Where(p => p.Points.Any(q => own.Contains(body.PointBone[q])) && !p.Points.Any(q => f.Head.Contains(body.PointBone[q])))
            .GroupBy(p => p.Colour & 255).Select(g => $"{g.Key}x{g.Count()}").ToList();
        foreach (var (point, to) in moved) body.World[point] = to;

        // in
        var placed = new Dictionary<int, (Vector3 At, int Bone)>();
        var sunk = new HashSet<int>();
        for (var p = 0; p < sw.Length; p++)
        {
            if (!parts.TryGetValue(SuitBone(p), out var part)) continue;
            var at = part.Part.At(sw[p]);
            if (f.Floor is { } floor && at.Y < floor) { at.Y = floor; if (SuitBone(p) is 2 or 3) sunk.Add(p); }
            placed[p] = (at, part.Bone);
        }
        var joints = parts.Keys.Where(k => k >= 2).Select(k => suit.Bones[k].Pivot).ToList();
        var got = CitadelDress.PutOn(body, suit, p => placed.TryGetValue(p, out var to) ? to : null, i => !suit.Faces[i].Points.All(sunk.Contains),
            sphere: _ => null, alsoPoints: joints);
        // (a bone that carries one part of him only turns about the suit's joint from now on)
        foreach (var (k, (_, bone)) in parts)
        {
            if (k < 3 || !own.Contains(bone) || parts.Count(o => o.Value.Bone == bone) > 1) continue;
            if (got.TryGetValue(suit.Bones[k].Pivot, out var joint) && body.PointBone[joint] < bone && body.PointBone[joint] == body.Bones[bone].Parent) body.Bones[bone].Pivot = joint;
        }
        return body.Write();
    }

    // ---- the bodies (the numbers: the game's own bodies' joints, hands' spheres and shoes)

    // On the back of the rabbibunny's scooter (BODY.HQR 149): his chest one bone with his arms' four on it; his skirt and shoes the scooter's
    internal static Figure Scooter => new()
    {
        Size = 1.03f, Chest = 21, Pelvis = 21, Neck = new(0, 1207, -350), Up = new(0, 458, 25), Across = Vector3.UnitX,
        ArmPlus = new(25, 26, new(168, 728, -285), new(300, 850, -450)), ArmMinus = new(27, 28, new(-168, 728, -285), new(-300, 850, -450)),
        LegPlus = new(2, 2, 2, new(300, 390, -300), new(330, 600, 200), new(0, -0.3f, 1)), LegMinus = new(2, 2, 2, new(-300, 390, -300), new(-330, 600, 200), new(0, -0.3f, 1)),
        Own = [21, 25, 26, 27, 28, 29], Head = [22, 23, 24], Shared = [2],
        Check = [(21, new(0, 749, -375)), (22, new(0, 1207, -350)), (26, new(276, 850, -417))],
    };

    // Astride the Dino-Fly (BODY.HQR 166): both his upper arms one bone, both forearms another, the reins from his hands; skirt and shoes the Dino-Fly's
    internal static Figure DinoFly => new()
    {
        Size = 1.08f, Chest = 25, Pelvis = 25, Neck = new(0, 2040, 0), Up = new(0, 414, 20), Across = Vector3.UnitX,
        ArmPlus = new(28, 29, new(260, 1500, -31), new(279, 1734, -30)), ArmMinus = new(28, 29, new(-260, 1500, -31), new(-279, 1734, -30)),
        LegPlus = new(2, 2, 2, new(300, 1290, -180), new(320, 1500, 300), new(0, -0.5f, 1)), LegMinus = new(2, 2, 2, new(-300, 1290, -180), new(-320, 1500, 300), new(0, -0.5f, 1)),
        Own = [25, 28, 29], Head = [26, 27], Shared = [2],
        Check = [(25, new(0, 1640, -20)), (26, new(0, 2040, 0)), (29, new(-279, 1734, 0))],
    };

    // Looking out of the crate in the undergas centre (BODY.HQR 286): his chest and arms over its lid, no more of him (the game's hands
    // are half in the lid, the tunic's wide sleeves over them: the suit's arms lie on it)
    internal static Figure Crate => new()
    {
        Chest = 3, Neck = new(44, 1065, 90), Up = new(0, 147, 68), Across = Vector3.UnitX,
        ArmPlus = new(4, 5, new(308, 974, 345), new(316, 990, 150)), ArmMinus = new(6, 7, new(-169, 974, 364), new(-221, 990, 176)),
        Own = [3, 4, 5, 6, 7], Head = [14, 15, 16], Shared = [2], Floor = 936,
        Check = [(3, new(44, 918, 22)), (14, new(44, 1065, 90)), (5, new(316, 872, 150))],
    };

    // Over the crocodile's arm (BODY.HQR 299): folded at the waist, his head and arms hanging in front of it and his legs behind
    internal static Figure Crocodile => new()
    {
        Chest = 12, Pelvis = 8, Neck = new(-821, 357, 242), Up = new(-1, -201, 366), Across = Vector3.UnitX, Hips = new(-820, 518, -287),
        ArmPlus = new(16, 16, new(-518, 21, 157), new(-500, 300, 100)), ArmMinus = new(18, 20, new(-1049, 0, -37), new(-995, 204, 56)),
        LegPlus = new(27, 27, 27, new(-719, 109, -343), new(-753, 325, -89), new(0, -1, 0)), LegMinus = new(24, 25, 26, new(-921, 109, -343), new(-887, 325, -89), new(0, -1, 0)),
        Own = [8, 12, 16, 18, 20, 24, 25, 26, 27], Head = [22, 29],
        Check = [(8, new(-820, 550, -152)), (12, new(-820, 558, -124)), (22, new(-821, 357, 242)), (26, new(-921, 109, -343))],
    };

    // Sitting in the ferryman's boat (BODY.HQR 335): each arm one bone; his skirt and shoes the boat's
    internal static Figure Boat => new()
    {
        Size = 1.07f, Chest = 26, Pelvis = 26, Neck = new(-3, 801, 1136), Up = new(-1, 408, 82), Across = Vector3.UnitX,
        ArmPlus = new(28, 28, new(312, 324, 1255), new(330, 500, 1150)), ArmMinus = new(29, 29, new(-323, 337, 1249), new(-340, 500, 1150)),
        LegPlus = new(25, 25, 25, new(90, 295, 1470), new(150, 700, 1300), new(0, 0.55f, 1)), LegMinus = new(25, 25, 25, new(-90, 295, 1470), new(-150, 700, 1300), new(0, 0.55f, 1)),
        Own = [26, 28, 29], Head = [27], Shared = [25],
        Check = [(26, new(-2, 393, 1054)), (27, new(-3, 801, 1136)), (28, new(129, 690, 1092))],
    };
}

using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's people's bones: what each bone of one of the game's bodies is (its Rig, found from the body itself -- its legs the chains
// that reach the floor, its arms the ones that hang from the body's sides, its head the central bone with most points at the top), and the
// body posed the engine's way (Pose: each bone's turn about x, then z, then y -- Lba1Pose's, the engine's AFF_OBJ.CPP -- or shift), with a
// reach for a hand or a foot (an arm's or a leg's two bones aimed so its end is at a place: the elbow or knee bent towards a side given).
// The animations (BallroomDancers.Waltz, .Band, .Guests) are made by placing hands and feet where they belong -- on a partner's back, on a
// violin's neck, in the lap -- and the routine finds each bone's turn: one routine for every body, whatever its size and shape.
internal static partial class BallroomDancers
{
    // What each bone is: the one everything hangs from (bone 1: shifted to move the whole body), the hips (the legs hang from them), the
    // torso (the spine's first bone above the hips; the chest the arms hang from, if it isn't the torso: -1), the neck (-1: none) and head;
    // the arms (L at +x, the body's left -- it faces +z -- R at -x: upper arm, forearm, hand or -1) and legs (thigh, shin, foot or -1)
    public sealed record Rig(int Root, int Hips, int Torso, int Chest, int Neck, int Head, int[] ArmL, int[] ArmR, int[] LegL, int[] LegR)
    {
        public int Shoulders => Chest >= 0 ? Chest : Torso;
        public override string ToString() =>
            $"root {Root} hips {Hips} torso {Torso} chest {Chest} neck {Neck} head {Head} arm L {string.Join(",", ArmL)} R {string.Join(",", ArmR)} leg L {string.Join(",", LegL)} R {string.Join(",", LegR)}";
    }

    // The rig of a body, found from its bones as they stand
    public static Rig FindRig(PalaceTorturers.Parts p)
    {
        var w = p.World();
        var n = p.Bones.Count;
        var pivot = Enumerable.Range(0, n).Select(b => b == 0 ? Vector3.Zero : w[p.Bones[b].Pivot]).ToArray();
        var parent = p.Bones.Select(b => b.Parent).ToArray();
        var children = Enumerable.Range(0, n).Select(b => Enumerable.Range(0, n).Where(c => parent[c] == b).ToList()).ToArray();
        var points = Enumerable.Range(0, n).Select(b => Enumerable.Range(p.StartOf(b), p.Bones[b].Count).Select(i => w[i]).ToList()).ToArray();
        List<int> Subtree(int b) { var all = new List<int> { b }; foreach (var c in children[b]) all.AddRange(Subtree(c)); return all; }
        float Low(int b) => Subtree(b).SelectMany(x => points[x]).Select(v => v.Y).DefaultIfEmpty(float.MaxValue).Min();
        float High(int b) => Subtree(b).SelectMany(x => points[x]).Select(v => v.Y).DefaultIfEmpty(float.MinValue).Max();
        int Size(int b) => Subtree(b).Sum(x => points[x].Count);
        float MeanZ(int b) { var all = Subtree(b).SelectMany(x => points[x]).ToList(); return all.Count == 0 ? pivot[b].Z : all.Average(v => v.Z); }
        var height = w.Max(v => v.Y);
        // (a chain down from a bone: each time the child reaching lowest -- or, an arm's hand, the child with most points)
        List<int> Chain(int b, int most)
        {
            var chain = new List<int> { b };
            while (chain.Count < most && children[chain[^1]].Count > 0)
                chain.Add(children[chain[^1]].OrderBy(Low).ThenByDescending(Size).First());
            return chain;
        }
        // the legs: the side chains from a central bone that reach the floor
        var legRoots = Enumerable.Range(2, Math.Max(0, n - 2))
            .Where(b => Math.Abs(pivot[b].X) > 12 && Math.Abs(pivot[parent[b]].X) <= 12 && Low(b) < 40 && pivot[b].Y < height * 0.75f && points[b].Count + Size(b) > 3)
            .ToList();
        int Side(IEnumerable<int> roots, bool left) => roots.Where(b => left ? pivot[b].X > 0 : pivot[b].X < 0).OrderByDescending(Size).DefaultIfEmpty(-1).First();
        var legL = Side(legRoots, true); var legR = Side(legRoots, false);
        if (legL < 0 || legR < 0) throw new InvalidDataException("no legs found");
        var hips = parent[legL];
        int[] LegChain(int root) { var c = Chain(root, 3); return new[] { c[0], c.Count > 1 ? c[1] : -1, c.Count > 2 ? c[2] : -1 }; }
        // the arms: side chains from a central bone above the hips (not the legs), hanging down, not far behind (a Mosquibee's wings): the
        // biggest each side; none -- a Mosquibee's -- an empty chain
        var hipZ = MeanZ(hips);
        var armRoots = Enumerable.Range(2, n - 2)
            .Where(b => parent[b] > 0 && Math.Abs(pivot[b].X) > 40 && Math.Abs(pivot[parent[b]].X) < 40 && !legRoots.Contains(b)
                        && Low(b) < pivot[b].Y - 60 && High(b) < pivot[b].Y + 100 && Math.Abs(MeanZ(b) - hipZ) < 260 && pivot[b].Y > pivot[hips].Y - 150
                        && !Subtree(legL).Contains(b) && !Subtree(legR).Contains(b))
            .ToList();
        var armL = Side(armRoots, true); var armR = Side(armRoots, false);
        int[] ArmChain(int root)
        {
            if (root < 0) return Array.Empty<int>();
            var fore = children[root].OrderBy(Low).ThenByDescending(Size).FirstOrDefault(-1);
            if (fore < 0) return new[] { root, -1, -1 };
            var hand = children[fore].Where(h => points[h].Count >= 3).OrderByDescending(h => points[h].Count).FirstOrDefault(-1);
            return new[] { root, fore, hand };
        }
        // (the bone the arms hang from -- or, armless, the one the head does)
        var arms = new HashSet<int>((armL >= 0 ? Subtree(armL) : new()).Concat(armR >= 0 ? Subtree(armR) : new()));
        // the head: of the bones above the shoulders (or the hips, armless), the central one highest at the top and on average with eight
        // points or more; then up to its parent if that has as many points as half its own (its snout, its face, are the head's)
        var top = armL >= 0 ? parent[armL] : hips;
        var heads = Subtree(top).Where(b => points[b].Count >= 8 && Math.Abs(pivot[b].X) < 40 && !arms.Contains(b) && !Subtree(legL).Contains(b) && !Subtree(legR).Contains(b)).ToList();
        var head = heads.OrderByDescending(b => points[b].Max(v => v.Y) + points[b].Average(v => v.Y)).First();
        while (head != top && parent[head] > 1 && parent[head] != top && points[parent[head]].Count * 2 >= points[head].Count && Math.Abs(pivot[parent[head]].X) < 40) head = parent[head];
        var shoulders = armL >= 0 ? parent[armL] : head;
        // the torso: the spine's bone just above the hips (or above the hips' parent, the legs hanging from a bone of their own)
        var path = new List<int>();
        for (var b = shoulders; b > 0; b = parent[b]) path.Insert(0, b);
        var torso = shoulders;
        if (path.Contains(hips) && path.IndexOf(hips) + 1 < path.Count) torso = path[path.IndexOf(hips) + 1];
        else if (path.Contains(parent[hips]) && path.IndexOf(parent[hips]) + 1 < path.Count) torso = path[path.IndexOf(parent[hips]) + 1];
        var neck = parent[head] > 1 && parent[head] != shoulders && parent[head] != torso && parent[head] != hips ? parent[head] : -1;
        if (head == shoulders) neck = -1;
        return new Rig(1, hips, torso, shoulders != torso && shoulders != head ? shoulders : -1, neck, head, ArmChain(armL), ArmChain(armR), LegChain(legL), LegChain(legR));
    }

    // ---- a body posed: each bone's frame and origin, as the engine poses it ---------------------------------------------------------

    // A pose: each bone's (type, value) -- a turn in degrees about x, y and z (type 0) or a shift in units (type 1) -- as CharacterAnim.Key's
    internal sealed class Skeleton
    {
        public readonly PalaceTorturers.Parts Parts;
        public readonly Vector3[] Rest;
        public readonly int[] Parent, PivotPoint;
        private readonly Vector3[] local;
        private readonly int[] boneOf;

        public Skeleton(PalaceTorturers.Parts p)
        {
            Parts = p;
            Rest = p.World();
            Parent = p.Bones.Select(b => b.Parent).ToArray();
            PivotPoint = p.Bones.Select(b => b.Pivot).ToArray();
            local = p.Points.Select(q => new Vector3(q.X, q.Y, q.Z)).ToArray();
            boneOf = p.Points.Select(q => q.Bone).ToArray();
        }

        public int Bones => Parent.Length;
        public Vector3 RestPivot(int b) => b == 0 ? Vector3.Zero : Rest[PivotPoint[b]];
        public IEnumerable<int> PointsOf(int b) => Enumerable.Range(Parts.StartOf(b), Parts.Bones[b].Count);

        // Each bone's frame (row by row), its origin and shift
        public sealed class Posed
        {
            public double[][] M = Array.Empty<double[]>();
            public Vector3[] Origin = Array.Empty<Vector3>(), Shift = Array.Empty<Vector3>();
            public Vector3 Apply(int b, Vector3 v) { var m = M[b]; return new((float)(m[0] * v.X + m[1] * v.Y + m[2] * v.Z), (float)(m[3] * v.X + m[4] * v.Y + m[5] * v.Z), (float)(m[6] * v.X + m[7] * v.Y + m[8] * v.Z)); }
            public Vector3 Unapply(int b, Vector3 v) { var m = M[b]; return new((float)(m[0] * v.X + m[3] * v.Y + m[6] * v.Z), (float)(m[1] * v.X + m[4] * v.Y + m[7] * v.Z), (float)(m[2] * v.X + m[5] * v.Y + m[8] * v.Z)); }
        }

        public Posed Pose(IReadOnlyList<(int Type, Vector3 Value)> bones)
        {
            var n = Bones;
            var s = new Posed { M = new double[n][], Origin = new Vector3[n], Shift = new Vector3[n] };
            for (var b = 0; b < n; b++)
            {
                var (type, v) = b > 0 && b < bones.Count ? bones[b] : (0, Vector3.Zero);
                var parentM = b == 0 ? Identity : s.M[Parent[b]];
                s.Origin[b] = b == 0 ? Vector3.Zero : PointAt(s, PivotPoint[b]);
                if (type == 1) { s.M[b] = parentM; s.Shift[b] = v; }
                else s.M[b] = Rotate(parentM, v.X, v.Y, v.Z);
            }
            return s;
        }

        // A point of the body, posed
        public Vector3 PointAt(Posed s, int i) { var b = boneOf[i]; return s.Apply(b, local[i] + s.Shift[b]) + s.Origin[b]; }
        // A place as the body stands, on bone b, posed
        public Vector3 Place(Posed s, int b, Vector3 standing) => s.Apply(b, standing - RestPivot(b) + s.Shift[b]) + s.Origin[b];
        // A posed place on bone b as the body stands (what Edit.Add takes: a thing made where the posed body has it, to go with bone b)
        public Vector3 Standing(Posed s, int b, Vector3 posed) => s.Unapply(b, posed - s.Origin[b]) - s.Shift[b] + RestPivot(b);
        // A posed direction on bone b as the body stands
        public Vector3 StandingDirection(Posed s, int b, Vector3 posed) => s.Unapply(b, posed);

        public Vector3[] All(Posed s) => Enumerable.Range(0, local.Length).Select(i => PointAt(s, i)).ToArray();

        private static readonly double[] Identity = { 1, 0, 0, 0, 1, 0, 0, 0, 1 };

        // (Lba1Pose.Rotate's: the parent's frame, turned about x, then z, then y -- degrees)
        private static double[] Rotate(double[] m, double ax, double ay, double az)
        {
            var r = (double[])m.Clone();
            if (ax != 0)
            {
                double s = Math.Sin(ax * Math.PI / 180), c = Math.Cos(ax * Math.PI / 180);
                for (var row = 0; row < 3; row++) { double a = r[row * 3 + 1], b = r[row * 3 + 2]; r[row * 3 + 1] = a * c + b * s; r[row * 3 + 2] = b * c - a * s; }
            }
            if (az != 0)
            {
                double s = Math.Sin(az * Math.PI / 180), c = Math.Cos(az * Math.PI / 180);
                for (var row = 0; row < 3; row++) { double a = r[row * 3], b = r[row * 3 + 1]; r[row * 3] = a * c + b * s; r[row * 3 + 1] = b * c - a * s; }
            }
            if (ay != 0)
            {
                double s = Math.Sin(ay * Math.PI / 180), c = Math.Cos(ay * Math.PI / 180);
                for (var row = 0; row < 3; row++) { double a = r[row * 3], b = r[row * 3 + 2]; r[row * 3] = a * c - b * s; r[row * 3 + 2] = a * s + b * c; }
            }
            return r;
        }

        // ---- reaching ------------------------------------------------------------------------------------------------------------

        // A bone's turn (degrees, its parent's frame as posed) that points its direction as it stands (`from`) along `to` (posed)
        public (int, Vector3) Aim(Posed s, int bone, Vector3 from, Vector3 to)
        {
            if (to.LengthSquared() < 1e-6f || from.LengthSquared() < 1e-6f) return (0, Vector3.Zero);
            var (_, a, b, c) = PalaceTorturers.Turn(s.M[Parent[bone]], Vector3.Normalize(from), Vector3.Normalize(to));
            return (0, new Vector3((float)(a * 180 / Math.PI), (float)(b * 180 / Math.PI), (float)(c * 180 / Math.PI)));
        }

        // A bone's turn that gives it the frame `want` (posed, row by row) -- its parent's frame undone
        public (int, Vector3) Frame(Posed s, int bone, double[] want)
        {
            var m = s.M[Parent[bone]];
            // (L = parent^T want = Rx(a) Rz(c) Ry(b) -- L01 = -sin c cos a ... read as Turn reads it)
            var l = new double[9];
            for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) l[i * 3 + j] = m[i] * want[j] + m[3 + i] * want[3 + j] + m[6 + i] * want[6 + j];
            var gamma = Math.Asin(Math.Clamp(-l[1], -1, 1));
            var beta = Math.Atan2(l[2], l[0]);
            var alpha = Math.Atan2(l[7], l[4]);
            return (0, new Vector3((float)(alpha * 180 / Math.PI), (float)(beta * 180 / Math.PI), (float)(gamma * 180 / Math.PI)));
        }
    }

    // A limb's reach: its two bones (upper, lower) aimed so that `end` (a place on the lower bone, as the body stands) comes to `target`
    // (posed), the joint between them bent towards `pole`; the keyframe's values for the two bones set in `key`. If it can't reach, it
    // points there straight. How far short it fell.
    internal static float Reach(Skeleton k, List<(int Type, Vector3 Value)> key, int upper, int lower, Vector3 end, Vector3 target, Vector3 pole)
    {
        var s = k.Pose(key);
        var shoulder = s.Origin[upper];
        var elbowRest = k.RestPivot(lower);
        float l1 = Vector3.Distance(k.RestPivot(upper), elbowRest), l2 = Vector3.Distance(elbowRest, end);
        var to = target - shoulder;
        var d = to.Length();
        var dir = d > 1e-3f ? to / d : Vector3.UnitZ;
        var reach = Math.Clamp(d, Math.Abs(l1 - l2) + 1, l1 + l2 - 0.5f);
        var cos = Math.Clamp((l1 * l1 + reach * reach - l2 * l2) / (2 * l1 * reach), -1, 1);
        var side = pole - dir * Vector3.Dot(pole, dir);
        if (side.LengthSquared() < 1e-6f) side = Vector3.Cross(dir, Vector3.UnitX);
        side = Vector3.Normalize(side);
        var elbow = shoulder + l1 * (cos * dir + MathF.Sqrt(1 - cos * cos) * side);
        key[upper] = k.Aim(s, upper, elbowRest - k.RestPivot(upper), elbow - shoulder);
        s = k.Pose(key);
        key[lower] = k.Aim(s, lower, end - elbowRest, target - s.Origin[lower]);
        s = k.Pose(key);
        return Vector3.Distance(k.Place(s, lower, end), target);
    }

    // A hand's grip (as the body stands): the middle of the hand's points, or of the forearm's lowest third if it has no hand bone
    internal static Vector3 Grip(Skeleton k, int[] arm)
    {
        if (arm[2] >= 0 && k.PointsOf(arm[2]).Any()) return k.PointsOf(arm[2]).Select(i => k.Rest[i]).Aggregate(Vector3.Zero, (a, b) => a + b) / k.PointsOf(arm[2]).Count();
        var elbow = k.RestPivot(arm[1]);
        var pts = k.PointsOf(arm[1]).Select(i => k.Rest[i]).OrderByDescending(v => Vector3.Distance(v, elbow)).ToList();
        var far = pts.Take(Math.Max(1, pts.Count / 3)).ToList();
        // (and the fingers', if they hang from the forearm: the Wannies')
        return far.Aggregate(Vector3.Zero, (a, b) => a + b) / far.Count;
    }

    // Where the hand's grip is on the arm's lower bone: the hand bone's, if it has one, is carried by the forearm from its pivot
    internal static int GripBone(int[] arm) => arm[2] >= 0 ? arm[2] : arm[1];
}

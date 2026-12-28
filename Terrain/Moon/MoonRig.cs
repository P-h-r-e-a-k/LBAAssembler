using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// One of the game's own people (a Franco, an Esmer) given clothes, something in his hands, something he pushes -- all one body, as Mr.
// Kurtz's nurse and her pram are (NursePram), so that it goes and turns with him -- and keyframes of his own, made from the game's by
// reaching: a hand is told where to be and the arm bends to it (MoonPose). For the moon base's people (the plan of 2026-12-28, the user:
// "it still feels a bit quiet and under-utilised").
//   - The engine moves 30 bones of a body and the game's people have most of them; those which move only a corner of the mouth or a pupil
//     are `spare`: what they carry is given to the bone they hang from, and they are free to be a trolley, its wheels, a mop.
internal sealed class MoonRig
{
    public readonly Body Body;
    // the arms and legs, the +x one first; the rest by name
    public readonly (int Upper, int Fore, int Hand)[] Arms;
    public readonly (int Thigh, int Shin, int Foot)[] Legs;
    public readonly int Chest, Head, Hips = 2, Bounce = 1;
    private readonly Queue<int> spare;
    private readonly string what;

    private MoonRig(string what, byte[] source, (int, int, int)[] arms, (int, int, int)[] legs, int chest, int head, int[] spare, Func<Face, bool>? strip = null)
    {
        this.what = what;
        Body = Body.Read(source, 2);
        Arms = arms; Legs = legs; Chest = chest; Head = head;
        if (strip is not null) Body.Faces.RemoveAll(f => strip(f));
        // (the game lights some of its polygons by a normal of the polygon's own, which a body read back loses: they are lit from their
        // corners here, each corner no brighter than its polygons' ramps have room for)
        var room = Enumerable.Repeat(1f, Body.Vertices.Count).ToArray();
        foreach (var f in Body.Faces.Where(f => f.Texture is null))
            foreach (var p in f.Points) room[p] = MathF.Min(room[p], MathF.Max(0.1f, (14.5f - f.Colour % 16) / 9.5f));
        Body.LightScale = room.Select((r, i) => MathF.Min(r, Body.LightScale is { } l && l[i] > 0.05f ? MathF.Min(1, l[i]) : 0.95f)).ToArray();
        Body.LimitOverride = Body.RacingLimit;
        foreach (var b in spare) Free(b);
        this.spare = new Queue<int>(spare.OrderBy(b => b));
    }

    // the grey Franco (BODY 95 and 97; 98 has a spanner in his -x hand), and the one in the bowler hat with the moustache (96)
    public const int GreyFranco = 95, FrancoWithSpanner = 98, DissidentFranco = 96, OrangeEsmer = 379, SaucerHostess = 144;
    public static MoonRig Of(HqrArchive bodies, int body, string what)
    {
        var data = bodies.Read(body);
        if (body is GreyFranco or FrancoWithSpanner or DissidentFranco)
            return new(what, data, new[] { (6, 7, 8), (9, 10, 11) }, new[] { (12, 13, 14), (16, 17, 18) }, 3, 5, body == DissidentFranco ? new[] { 20, 21, 22, 23, 24, 25 } : new[] { 20, 21, 22, 23, 24, 26, 27 });
        // (the Esmer in orange reads his paper: seven bones and the polygons over them, which go)
        if (body == OrangeEsmer)
        {
            var paper = Body.Read(data, 2).Bones[21].Start;
            return new(what, data, new[] { (7, 8, 9), (10, 11, 12) }, new[] { (13, 14, 15), (16, 17, 18) }, 4, 6, new[] { 21, 22, 23, 24, 25, 26, 27 }, f => f.Points.Any(p => p >= paper));
        }
        return new(what, data, new[] { (7, 8, 9), (10, 11, 12) }, new[] { (13, 14, 15), (16, 17, 18) }, 4, 6, new[] { 19 });
    }

    private void Moved(int at, int k)
    {
        int M(int p) => p >= at ? p + k : p;
        for (var i = 0; i < Body.Faces.Count; i++) Body.Faces[i] = Body.Faces[i] with { Points = Body.Faces[i].Points.Select(M).ToArray(), PointNormals = null, FaceNormal = -1 };
        for (var i = 0; i < Body.Lines.Count; i++) Body.Lines[i] = Body.Lines[i] with { A = M(Body.Lines[i].A), B = M(Body.Lines[i].B) };
        for (var i = 0; i < Body.Spheres.Count; i++) Body.Spheres[i] = Body.Spheres[i] with { Point = M(Body.Spheres[i].Point) };
    }

    // points put at the end of a bone's own, in the rest pose: the first one's number
    private int Insert(int bone, IReadOnlyList<Vector3> points, IReadOnlyList<float> light)
    {
        var world = Body.World().ToList();
        int at = Body.Bones[bone].Start + Body.Bones[bone].Count, k = points.Count;
        world.InsertRange(at, points);
        for (var b = 0; b < Body.Bones.Count; b++)
        {
            var bn = Body.Bones[b];
            var pivot = bn.Pivot >= at ? bn.Pivot + k : bn.Pivot;
            Body.Bones[b] = b == bone ? bn with { Count = bn.Count + k, Pivot = pivot } : bn.Start >= at ? bn with { Start = bn.Start + k, Pivot = pivot } : bn with { Pivot = pivot };
        }
        Moved(at, k);
        Body.LightScale = Body.LightScale!.Take(at).Concat(light).Concat(Body.LightScale!.Skip(at)).ToArray();
        Body.Vertices = Enumerable.Repeat(Vector3.Zero, world.Count).ToList();
        Body.SetWorld(world.ToArray());
        return at;
    }

    // A small bone made free: what is drawn from its points hangs from its parent's instead
    private void Free(int bone)
    {
        var parent = Body.Bones[bone].Parent;
        var (start, count) = (Body.Bones[bone].Start, Body.Bones[bone].Count);
        bool Its(int p) => p >= start && p < start + count;
        if (!Body.Faces.Any(f => f.Points.Any(Its)) && !Body.Lines.Any(l => Its(l.A) || Its(l.B)) && !Body.Spheres.Any(s => Its(s.Point))) return;
        var world = Body.World();
        var at = Insert(parent, Enumerable.Range(start, count).Select(i => world[i]).ToArray(), Enumerable.Range(start, count).Select(i => Body.LightScale![i]).ToArray());
        (start, count) = (Body.Bones[bone].Start, Body.Bones[bone].Count);
        int To(int p) => Its(p) ? at + p - start : p;
        for (var i = 0; i < Body.Faces.Count; i++) Body.Faces[i] = Body.Faces[i] with { Points = Body.Faces[i].Points.Select(To).ToArray() };
        for (var i = 0; i < Body.Lines.Count; i++) Body.Lines[i] = Body.Lines[i] with { A = To(Body.Lines[i].A), B = To(Body.Lines[i].B) };
        for (var i = 0; i < Body.Spheres.Count; i++) Body.Spheres[i] = Body.Spheres[i] with { Point = To(Body.Spheres[i].Point) };
    }

    // Something more on one of his bones: modelled in his rest pose (his feet at 0, he looks to +z, his arms hang)
    public void Dress(int bone, Action<CarMesh> make)
    {
        var m = new CarMesh(what, new[] { -1 }) { Limit = Body.RacingLimit };
        make(m);
        if (Environment.GetEnvironmentVariable("MOONRIG") == "1") Console.WriteLine($"      {what}, bone {bone}: {m.Count} points, on {Body.Vertices.Count}");
        var add = m.ToBody(Body.Header);
        var points = add.World();
        var at = Insert(bone, points, add.LightScale ?? Enumerable.Repeat(1f, points.Length).ToArray());
        foreach (var f in add.Faces) Body.Faces.Add(new Face(f.Points.Select(p => p + at).ToArray(), f.Colour, Material: f.Material));
        foreach (var l in add.Lines) Body.Lines.Add(new BodyLine(l.A + at, l.B + at, l.Colour));
        foreach (var s in add.Spheres) Body.Spheres.Add(new BodySphere(s.Point + at, s.Radius, s.Colour));
    }

    // Something that moves by itself -- a trolley, a wheel, a mop -- on a bone of its own hung from `parent`, which it turns about (or
    // shifts from) `pivot`: the bone's number
    public int Prop(int parent, Vector3 pivot, Action<CarMesh> make)
    {
        // (a bone hangs from one before it, about a point before its own)
        var hinge = Insert(parent, new[] { pivot }, new[] { 1f });
        var bone = -1;
        for (var n = spare.Count; n > 0 && bone < 0; n--) { var b = spare.Dequeue(); if (b > parent) bone = b; else spare.Enqueue(b); }
        if (bone < 0)
        {
            if (Body.Bones.Count >= 30) throw new InvalidDataException($"{what}: no bone left to move");
            Body.Bones.Add(new Bone(Body.Vertices.Count, 1, hinge, parent, new byte[8]));
            Body.Vertices.Add(Vector3.Zero);
            Body.LightScale = Body.LightScale!.Append(1f).ToArray();
            bone = Body.Bones.Count - 1;
        }
        else
        {
            var world = Body.World();
            for (var i = Body.Bones[bone].Start; i < Body.Bones[bone].Start + Body.Bones[bone].Count; i++) world[i] = pivot;
            Body.Bones[bone] = Body.Bones[bone] with { Parent = parent, Pivot = hinge };
            Body.SetWorld(world);
        }
        Dress(bone, make);
        return bone;
    }

    // where a bone turns, and the middle of what it carries, at rest
    public Vector3 Joint(int bone) => Body.World()[Body.Bones[bone].Pivot];
    public Vector3 Middle(int bone)
    {
        var (w, b) = (Body.World(), Body.Bones[bone]);
        var own = handPoints.TryGetValue(bone, out var n) ? n : b.Count;
        return Enumerable.Range(b.Start, own).Aggregate(Vector3.Zero, (s, i) => s + w[i]) / own;
    }
    // (a hand's own points, before anything was put in it)
    private readonly Dictionary<int, int> handPoints = new();
    public void NoteHands() { foreach (var a in Arms) handPoints.TryAdd(a.Hand, Body.Bones[a.Hand].Count); }

    // The body for the game, all of it moved by `shift` from over its feet: for one who pushes something, so that he stands over the middle
    // of the two of them (the engine never turns a box); for one who sits at a table, so that the table's bricks are drawn over his legs
    public Body Finished(Vector3 shift = default)
    {
        if (shift != default) Body.SetWorld(Body.World().Select(v => v + shift).ToArray());
        Body.Lit = true;
        Body.RawNormals = null;
        return Body;
    }
}

// A keyframe being made: one of the game's own (standing, walking) with hands put where they should be, a head turned, a prop moved.
internal sealed class MoonPose
{
    private readonly MoonRig rig;
    private readonly (int Type, double A, double B, double C)[] v;
    public MoonPose(MoonRig rig, CharacterAnim.Key from)
    {
        this.rig = rig;
        const double r = Math.PI / 180;
        v = Enumerable.Range(0, rig.Body.Bones.Count).Select(i =>
        {
            if (i == 0 || i >= from.Bones.Count) return (0, 0.0, 0.0, 0.0);
            var (type, x) = from.Bones[i];
            return (type & 1) != 0 ? (1, (double)x.X, x.Y, x.Z) : (0, x.X * r, x.Y * r, x.Z * r);
        }).ToArray();
    }
    private static double R(double degrees) => degrees * Math.PI / 180;
    // a bone's own turn in place of the game's / added to it (degrees about x -- nodding --, y -- to and fro --, z)
    public MoonPose Set(int bone, double x, double y = 0, double z = 0) { v[bone] = (0, R(x), R(y), R(z)); return this; }
    public MoonPose Add(int bone, double x, double y = 0, double z = 0) { v[bone] = v[bone].Type == 1 ? (0, R(x), R(y), R(z)) : (0, v[bone].A + R(x), v[bone].B + R(y), v[bone].C + R(z)); return this; }
    public MoonPose Shift(int bone, double x, double y, double z) { v[bone] = (1, x, y, z); return this; }
    // the whole of him up or down (the bone the game bounces him by), and along
    public MoonPose Lift(double up, double along = 0) { v[rig.Bounce] = (1, v[rig.Bounce].A, v[rig.Bounce].B + up, v[rig.Bounce].C + along); return this; }
    // (still: the bones the game's own keyframes shift -- the mouth's -- put back; every keyframe of a body must move a bone the one way)
    public MoonPose Rest(IEnumerable<int> bones) { foreach (var b in bones) v[b] = (0, 0, 0, 0); return this; }

    private (Vector3[] Points, double[][] Matrices) Now => PalaceTorturers.Posed(rig.Body, v);
    public Vector3 At(int bone) => Now.Points[rig.Body.Bones[bone].Pivot];
    private static Vector3 Apply(double[] m, Vector3 p) => new((float)(m[0] * p.X + m[1] * p.Y + m[2] * p.Z), (float)(m[3] * p.X + m[4] * p.Y + m[5] * p.Z), (float)(m[6] * p.X + m[7] * p.Y + m[8] * p.Z));
    // where a point of `bone`, given in the rest pose, is now
    public Vector3 Where(int bone, Vector3 rest)
    {
        var (points, matrices) = Now;
        return points[rig.Body.Bones[bone].Pivot] + Apply(matrices[bone], rest - rig.Joint(bone));
    }

    private void Aim(int bone, Vector3 was, Vector3 to) => v[bone] = PalaceTorturers.Turn(Now.Matrices[rig.Body.Bones[bone].Parent], Vector3.Normalize(was), Vector3.Normalize(to));
    // a frame: where rest's up goes, and (as near as that leaves it) where its forward goes
    private static double[] Frame(Vector3 up, Vector3 forward)
    {
        up = Vector3.Normalize(up);
        var z = forward - up * Vector3.Dot(forward, up);
        z = z.LengthSquared() < 1e-4f ? Vector3.Normalize(Vector3.Cross(Vector3.UnitX, up)) : Vector3.Normalize(z);
        var x = Vector3.Cross(up, z);
        return new double[] { x.X, up.X, z.X, x.Y, up.Y, z.Y, x.Z, up.Z, z.Z };
    }
    // a bone turned so that its rest frame stands as `w` in the world
    private void Orient(int bone, double[] w)
    {
        var p = Now.Matrices[rig.Body.Bones[bone].Parent];
        var l = new double[9];
        for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) l[i * 3 + j] = p[i] * w[j] + p[3 + i] * w[3 + j] + p[6 + i] * w[6 + j];
        // (as PalaceTorturers.Turn: M(Alpha) M(Gamma) M(Beta))
        v[bone] = (0, Math.Atan2(l[7], l[4]), Math.Atan2(l[2], l[0]), Math.Asin(Math.Clamp(-l[1], -1, 1)));
    }
    public MoonPose Upright(int bone, Vector3 up, Vector3 forward) { Orient(bone, Frame(up, forward)); return this; }

    // An arm (0 the +x one, 1 the other) bent so that its palm is at `grip`, its fingers pointing along `fingers`, the palm's front towards
    // `front`; the elbow goes out towards `pole`. Short of it, it reaches as far as it can: how far short
    public float Arm(int side, Vector3 grip, Vector3 fingers, Vector3? front = null, Vector3? pole = null)
    {
        var (upper, fore, hand) = rig.Arms[side];
        var s = side == 0 ? 1f : -1f;
        var w = Frame(-Vector3.Normalize(fingers), front ?? Vector3.UnitZ);
        var shoulder = At(upper);
        var wrist = grip - Apply(w, rig.Middle(hand) - rig.Joint(hand));
        float a = (rig.Joint(fore) - rig.Joint(upper)).Length(), b = (rig.Joint(hand) - rig.Joint(fore)).Length();
        var way = wrist - shoulder;
        var want = way.Length();
        var far = Math.Clamp(want, MathF.Abs(a - b) + 6, a + b - 2);
        way = Vector3.Normalize(way);
        var p = pole ?? new Vector3(s * 0.75f, -0.65f, -0.25f);
        p = Vector3.Normalize(p - way * Vector3.Dot(p, way));
        var along = (a * a - b * b + far * far) / (2 * far);
        var elbow = shoulder + way * along + p * MathF.Sqrt(MathF.Max(0, a * a - along * along));
        Aim(upper, rig.Joint(fore) - rig.Joint(upper), elbow - shoulder);
        var bent = At(fore);
        Aim(fore, rig.Joint(hand) - rig.Joint(fore), shoulder + way * far - bent);
        Orient(hand, w);
        return MathF.Max(0, want - far);
    }
    // both, the other one the mirror of it
    public MoonPose BothArms(Vector3 grip, Vector3 fingers, Vector3? front = null, Vector3? pole = null)
    {
        Vector3 F(Vector3 q) => q with { X = -q.X };
        Arm(0, grip, fingers, front, pole);
        Arm(1, F(grip), F(fingers), front is { } f ? F(f) : null, pole is { } p ? F(p) : null);
        return this;
    }

    // a leg: the thigh, the shin and the foot along these (a sitter's: forward, down)
    public MoonPose Leg(int side, Vector3 thigh, Vector3 shin, Vector3? toes = null)
    {
        var (t, s, f) = rig.Legs[side];
        Aim(t, rig.Joint(s) - rig.Joint(t), thigh);
        Aim(s, rig.Joint(f) - rig.Joint(s), shin);
        Orient(f, Frame(toes is { } d ? Vector3.Cross(d, new Vector3(1, 0, 0)) : Vector3.UnitY, toes ?? Vector3.UnitZ));
        return this;
    }

    public CharacterAnim.Key Key(int ms, Vector3 step = default)
    {
        const double d = 180 / Math.PI;
        return new CharacterAnim.Key
        {
            Milliseconds = ms, Step = step,
            Bones = v.Select((b, i) => i == 0 ? (0, Vector3.Zero) : b.Type == 1 ? (1, new Vector3((float)b.A, (float)b.B, (float)b.C)) : (0, new Vector3((float)(b.A * d), (float)(b.B * d), (float)(b.C * d)))).ToList(),
        };
    }
}

using System.IO;
using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// An LBA2 body as its file has it, for changing a part of one of the game's own bodies and leaving the rest of it exactly as it was:
// every polygon keeps the block type it was stored with (flat-lit, dithered, see-through, textured, environment-mapped), every point its
// own normal, the flat-lit polygons their face normals -- none of which LbaBodyStudio.Body keeps (read and written back, a body's flat-lit
// polygons come out smooth, its environment-mapped ones plain). What is added here -- points on a bone, after the bone's own, with their
// normals; polygons, spheres -- is added beside what is there; what is taken out is polygons, lines and spheres (the points stay: a
// point no polygon uses costs the engine a rotation and nothing else, and another bone may hang from it).
// The file: a header of 96 bytes (flags, the box, then count and place of the bones, points, point normals, face normals, polygons,
// lines, spheres, textures), each part straight after the one before. A flat-lit polygon's normal is counted on from the points' normals
// (LIB386 AFF_OBJ.CPP: ListLights + NbNormales), a smooth one's corners take their points' own.
internal sealed class RawBody
{
    public sealed class Bone { public int Parent, Pivot, Count; public ushort Word; }
    public sealed class Poly
    {
        // the block's type word: the type (0-23), bit 14 environment-mapped, bit 15 a quad
        public int TypeWord;
        public int[] Points = [];
        // (a triangle's fourth word: nothing, or its texture's handle)
        public ushort Fourth;
        public ushort Colour;
        // its normal: a face normal's number (FaceNormal) or a point's
        public int Normal; public bool FaceNormal;
        // (what follows the first twelve bytes: a textured polygon's corners in the texture, an environment-mapped one's scale)
        public byte[] Rest = [];
        public int Type => TypeWord & 255;
        public bool Quad => (TypeWord & 32768) != 0;
        public bool Env => (TypeWord & 16384) != 0;
    }
    public sealed class Line { public ushort Type, Colour; public int A, B; }
    public sealed class Sphere { public ushort Type, Colour; public int Point, Radius; }

    public byte[] Header = new byte[96];
    public List<Bone> Bones = [];
    // the points where they are with no pose, and the bone each is on
    public List<Vector3> World = [];
    public List<int> PointBone = [];
    // the points' normals as stored (their length the share of the light the point takes: 10240 is LbaBodyStudio's 1)
    public List<Vector3> Normals = [];
    // (and each normal's fourth word as stored: the bone whose turn an environment-mapped polygon takes it in -- AFF_OBJ.CPP RotateEnvNormal)
    public List<ushort> NormalWords = [];
    public List<byte[]> FaceNormals = [];
    public List<Poly> Polys = [];
    public List<Line> Lines = [];
    public List<Sphere> Spheres = [];
    public byte[] Tail = [];

    private static int U(byte[] b, int p) => BitConverter.ToUInt16(b, p);
    private static int I(byte[] b, int p) => BitConverter.ToInt32(b, p);
    private static int Stride(int typeWord) => (typeWord & 16384) != 0 ? 16 : (typeWord & 255) > 7 ? ((typeWord & 32768) != 0 ? 32 : 24) : 12;

    public static RawBody Parse(byte[] b)
    {
        if (b.Length < 96) throw new InvalidDataException("not a body");
        var m = new RawBody { Header = b[..96] };
        int bones = I(b, 32), bonesAt = I(b, 36), points = I(b, 40), pointsAt = I(b, 44), normals = I(b, 48), normalsAt = I(b, 52),
            faceNormals = I(b, 56), faceNormalsAt = I(b, 60), polysAt = I(b, 68), lines = I(b, 72), linesAt = I(b, 76),
            spheres = I(b, 80), spheresAt = I(b, 84), texturesAt = I(b, 92);
        if (bones < 1 || bones > 30 || points < 1 || points > LbaBodyStudio.Body.RacingLimit || bonesAt != 96 || pointsAt != bonesAt + bones * 8 || normals != points
            || normalsAt != pointsAt + points * 8 || faceNormals < 0 || faceNormalsAt != normalsAt + normals * 8 || polysAt != faceNormalsAt + faceNormals * 8
            || linesAt < polysAt || lines < 0 || spheres < 0 || spheresAt != linesAt + lines * 8 || texturesAt != spheresAt + spheres * 8 || texturesAt > b.Length)
            throw new InvalidDataException("a body whose parts don't follow one another");
        for (var i = 0; i < bones; i++)
        {
            var q = bonesAt + i * 8;
            m.Bones.Add(new Bone { Parent = i == 0 ? -1 : U(b, q), Pivot = U(b, q + 2), Count = U(b, q + 4), Word = (ushort)U(b, q + 6) });
        }
        if (m.Bones.Sum(x => x.Count) != points) throw new InvalidDataException("a body whose bones don't hold its points");
        var local = new Vector3[points];
        for (var i = 0; i < points; i++) local[i] = new(BitConverter.ToInt16(b, pointsAt + i * 8), BitConverter.ToInt16(b, pointsAt + i * 8 + 2), BitConverter.ToInt16(b, pointsAt + i * 8 + 4));
        var world = new Vector3[points];
        var start = 0;
        for (var i = 0; i < bones; i++)
        {
            var bone = m.Bones[i];
            if (i > 0 && (bone.Pivot >= start || bone.Parent >= i)) throw new InvalidDataException("a bone hung from a later one");
            var origin = i == 0 ? Vector3.Zero : world[bone.Pivot];
            for (var p = start; p < start + bone.Count; p++) { world[p] = local[p] + origin; m.PointBone.Add(i); }
            start += bone.Count;
        }
        m.World = world.ToList();
        for (var i = 0; i < points; i++) { m.Normals.Add(new(BitConverter.ToInt16(b, normalsAt + i * 8), BitConverter.ToInt16(b, normalsAt + i * 8 + 2), BitConverter.ToInt16(b, normalsAt + i * 8 + 4))); m.NormalWords.Add((ushort)U(b, normalsAt + i * 8 + 6)); }
        for (var i = 0; i < faceNormals; i++) m.FaceNormals.Add(b[(faceNormalsAt + i * 8)..(faceNormalsAt + i * 8 + 8)]);
        var at = polysAt;
        while (at < linesAt)
        {
            if (at + 8 > linesAt) throw new InvalidDataException("a polygon block past the lines");
            int typeWord = U(b, at), count = U(b, at + 2), stride = Stride(typeWord);
            at += 8;
            if ((typeWord & 255) > 23 || at + count * stride > linesAt) throw new InvalidDataException("a polygon block past the lines");
            var quad = (typeWord & 32768) != 0;
            for (var i = 0; i < count; i++, at += stride)
            {
                var n = U(b, at + 10);
                var poly = new Poly
                {
                    TypeWord = typeWord, Points = Enumerable.Range(0, quad ? 4 : 3).Select(k => U(b, at + k * 2)).ToArray(), Fourth = (ushort)U(b, at + 6),
                    Colour = (ushort)U(b, at + 8), FaceNormal = n >= points, Normal = n >= points ? n - points : n, Rest = b[(at + 12)..(at + stride)],
                };
                if (poly.Points.Any(p => p >= points) || poly.FaceNormal && poly.Normal >= faceNormals) throw new InvalidDataException("a polygon on a point the body hasn't");
                m.Polys.Add(poly);
            }
        }
        for (var i = 0; i < lines; i++)
        {
            var q = linesAt + i * 8;
            m.Lines.Add(new Line { Type = (ushort)U(b, q), Colour = (ushort)U(b, q + 2), A = U(b, q + 4), B = U(b, q + 6) });
        }
        for (var i = 0; i < spheres; i++)
        {
            var q = spheresAt + i * 8;
            m.Spheres.Add(new Sphere { Type = (ushort)U(b, q), Colour = (ushort)U(b, q + 2), Point = U(b, q + 4), Radius = U(b, q + 6) });
        }
        if (m.Lines.Any(l => l.A >= points || l.B >= points) || m.Spheres.Any(s => s.Point >= points)) throw new InvalidDataException("a line or a sphere on a point the body hasn't");
        m.Tail = b[texturesAt..];
        return m;
    }

    public int BoneStart(int bone) => Bones.Take(bone).Sum(b => b.Count);
    // (is `bone` the bone `of`, or hung from it, however far down)
    public bool Under(int bone, int of) { while (bone > of) bone = Bones[bone].Parent; return bone == of; }

    // More points: each on its bone, after the bone's own (in the order given), where it is with no pose, with its normal. The numbers they
    // get, in the order given; every point after them moves along, and all that names a point -- pivots, polygons, lines, spheres -- with it.
    public int[] AddPoints(IReadOnlyList<(int Bone, Vector3 World, Vector3 Normal)> added)
    {
        var byBone = Enumerable.Range(0, added.Count).GroupBy(i => added[i].Bone).ToDictionary(g => g.Key, g => g.ToList());
        var moved = new int[World.Count];
        var given = new int[added.Count];
        var world = new List<Vector3>(); var normals = new List<Vector3>(); var pointBone = new List<int>(); var words = new List<ushort>();
        var old = 0;
        for (var b = 0; b < Bones.Count; b++)
        {
            for (var k = 0; k < Bones[b].Count; k++, old++) { moved[old] = world.Count; world.Add(World[old]); normals.Add(Normals[old]); pointBone.Add(b); words.Add(NormalWords[old]); }
            if (!byBone.TryGetValue(b, out var more)) continue;
            foreach (var i in more) { given[i] = world.Count; world.Add(added[i].World); normals.Add(added[i].Normal); pointBone.Add(b); words.Add((ushort)b); }
            Bones[b].Count += more.Count;
        }
        if (byBone.Keys.Any(b => b < 0 || b >= Bones.Count)) throw new InvalidDataException("a point for a bone the body hasn't");
        World = world; Normals = normals; PointBone = pointBone; NormalWords = words;
        for (var b = 1; b < Bones.Count; b++) Bones[b].Pivot = moved[Bones[b].Pivot];
        foreach (var poly in Polys)
        {
            poly.Points = poly.Points.Select(p => moved[p]).ToArray();
            if (!poly.FaceNormal) poly.Normal = moved[poly.Normal];
        }
        foreach (var l in Lines) { l.A = moved[l.A]; l.B = moved[l.B]; }
        foreach (var s in Spheres) s.Point = moved[s.Point];
        return given;
    }

    public byte[] Write()
    {
        if (World.Count > LbaBodyStudio.Body.RacingLimit) throw new InvalidDataException($"a body of {World.Count} points: more than the engine's {LbaBodyStudio.Body.RacingLimit}");
        using var s = new MemoryStream(); using var w = new BinaryWriter(s);
        static short Short(float v) => checked((short)MathF.Round(v));
        w.Write(Header);
        var start = 0;
        var starts = new int[Bones.Count];
        for (var i = 0; i < Bones.Count; i++)
        {
            var b = Bones[i];
            if (i > 0 && (b.Pivot >= start || b.Parent >= i || b.Parent < 0)) throw new InvalidDataException("a bone hung from a later one");
            starts[i] = start; start += b.Count;
            w.Write((ushort)(i == 0 ? 65535 : b.Parent)); w.Write((ushort)b.Pivot); w.Write((ushort)b.Count); w.Write(b.Word);
        }
        if (start != World.Count) throw new InvalidDataException("a body whose bones don't hold its points");
        int bonesAt = 96, pointsAt = (int)s.Position;
        for (var i = 0; i < Bones.Count; i++)
        {
            var origin = i == 0 ? Vector3.Zero : World[Bones[i].Pivot];
            for (var p = starts[i]; p < starts[i] + Bones[i].Count; p++)
            {
                var v = World[p] - origin;
                w.Write(Short(v.X)); w.Write(Short(v.Y)); w.Write(Short(v.Z)); w.Write((ushort)i);
            }
        }
        var normalsAt = (int)s.Position;
        for (var p = 0; p < World.Count; p++)
        {
            var n = Normals[p];
            w.Write((short)Math.Clamp((int)MathF.Round(n.X), -32767, 32767)); w.Write((short)Math.Clamp((int)MathF.Round(n.Y), -32767, 32767));
            w.Write((short)Math.Clamp((int)MathF.Round(n.Z), -32767, 32767)); w.Write(NormalWords[p]);
        }
        var faceNormalsAt = (int)s.Position;
        foreach (var n in FaceNormals) w.Write(n);
        var polysAt = (int)s.Position;
        // (blocks: the polygons one after another as they are, a new block where the type changes -- the game's own order kept)
        for (var i = 0; i < Polys.Count;)
        {
            var j = i;
            while (j < Polys.Count && Polys[j].TypeWord == Polys[i].TypeWord && j - i < 65535) j++;
            var stride = Stride(Polys[i].TypeWord);
            w.Write((ushort)Polys[i].TypeWord); w.Write((ushort)(j - i)); w.Write(8 + (j - i) * stride);
            for (; i < j; i++)
            {
                var poly = Polys[i];
                if (poly.Rest.Length != stride - 12 || poly.Points.Length != (poly.Quad ? 4 : 3)) throw new InvalidDataException("a polygon that is not its block's kind");
                foreach (var p in poly.Points) w.Write((ushort)p);
                if (!poly.Quad) w.Write(poly.Fourth);
                w.Write(poly.Colour); w.Write((ushort)(poly.FaceNormal ? World.Count + poly.Normal : poly.Normal));
                w.Write(poly.Rest);
            }
        }
        var linesAt = (int)s.Position;
        foreach (var l in Lines) { w.Write(l.Type); w.Write(l.Colour); w.Write((ushort)l.A); w.Write((ushort)l.B); }
        var spheresAt = (int)s.Position;
        foreach (var sp in Spheres) { w.Write(sp.Type); w.Write(sp.Colour); w.Write((ushort)sp.Point); w.Write((ushort)sp.Radius); }
        var texturesAt = (int)s.Position;
        w.Write(Tail);
        // (the box in the header stays the body's own: he is no bigger in his suit)
        s.Position = 32;
        foreach (var v in new[] { Bones.Count, bonesAt, World.Count, pointsAt, World.Count, normalsAt, FaceNormals.Count, faceNormalsAt, Polys.Count, polysAt, Lines.Count, linesAt, Spheres.Count, spheresAt })
            w.Write(v);
        s.Position = 92; w.Write(texturesAt);
        return s.ToArray();
    }
}

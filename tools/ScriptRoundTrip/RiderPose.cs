using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Citadel;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// riderpose <retail game folder> <palette.bin> <out folder> [trick name...]: the hoverboard's rider (the racing suit, the board on its own
// bone: CitadelHoverboard.SuitRider) posed in each key of the skate park's tricks' animations (CitadelHoverboard.Tricks), drawn from four
// sides (HotelPreview.Draw) -- <out>/<trick>_<key>.png -- each bone turned as the game turns it (AFF_OBJ.CPP: a turn's matrix the parent's
// times InitMatrixStd's Rx(alpha) Rz(gamma) Ry(beta); a lift the parent's matrix on the offset), to see a pose before a build
internal static class RiderPose
{
    public static int Run(string[] args)
    {
        var game = args[1];
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        var only = args.Skip(4).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        CitadelOveralls.Colour = CitadelOveralls.Chosen();
        var suit = CitadelOveralls.WithBackPatch(CitadelOveralls.Overalls(Body.Read(bodies.Read(0), 2)));
        var riderBytes = CitadelHoverboard.SuitRider(suit.Write(), CitadelHoverboard.Plain, out var note);
        Console.WriteLine($"rider: {note}");
        var parts = PalaceTorturers.Parts.Read(riderBytes);
        var rest = parts.World();
        var standing = HqrArchive.Open(Path.Combine(game, "ANIM.HQR")).Read(104);
        if (only.Contains("bones"))
            for (var bb = 0; bb < BinaryPrimitives.ReadUInt16LittleEndian(standing.AsSpan(2)); bb++)
            {
                var at = 16 + bb * 8;
                Console.WriteLine($"standing bone {bb}: type {BinaryPrimitives.ReadInt16LittleEndian(standing.AsSpan(at))} {BinaryPrimitives.ReadInt16LittleEndian(standing.AsSpan(at + 2))} {BinaryPrimitives.ReadInt16LittleEndian(standing.AsSpan(at + 4))} {BinaryPrimitives.ReadInt16LittleEndian(standing.AsSpan(at + 6))}");
            }
        foreach (var t in CitadelHoverboard.Tricks)
        {
            if (only.Count > 0 && !only.Contains(t.Name)) continue;
            var anim = CitadelHoverboard.Trick(standing, t, parts);
            int frames = BinaryPrimitives.ReadUInt16LittleEndian(anim), bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
            for (var f = 0; f < frames; f++)
            {
                var posed = CitadelHoverboard.Pose(parts, rest, anim, f);
                var body = Body.Read(riderBytes, 2);
                body.SetWorld(posed);
                var path = Path.Combine(args[3], $"{t.Name.Replace(' ', '_')}_{f}.png");
                HotelPreview.Draw(body, palette, path);
            }
            Console.WriteLine($"{t.Gen} {t.Name}: {frames} keys, {bones} bones");
        }
        return 0;
    }

    private static Matrix4x4 Std(int a, int b, int g)
    {
        float A = a * MathF.Tau / 4096, B = b * MathF.Tau / 4096, G = g * MathF.Tau / 4096;
        float sa = MathF.Sin(A), ca = MathF.Cos(A), sb = MathF.Sin(B), cb = MathF.Cos(B), sg = MathF.Sin(G), cg = MathF.Cos(G);
        // (rows as InitMatrixStdF's M11..M33, applied to a column: p' = M p)
        return new Matrix4x4(cg * cb, -sg, cg * sb, 0,
                             sg * ca * cb + sb * sa, ca * cg, sb * sg * ca - cb * sa, 0,
                             sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb, 0,
                             0, 0, 0, 1);
    }
    private static Vector3 Apply(Matrix4x4 m, Vector3 v) =>
        new(m.M11 * v.X + m.M12 * v.Y + m.M13 * v.Z, m.M21 * v.X + m.M22 * v.Y + m.M23 * v.Z, m.M31 * v.X + m.M32 * v.Y + m.M33 * v.Z);
    private static Matrix4x4 Mul(Matrix4x4 a, Matrix4x4 b) => a * b;   // (the parent, then the bone's own turn inside it: A B, as the engine's MulMatrix)

    private static Vector3[] Pose(PalaceTorturers.Parts p, Vector3[] rest, byte[] anim, int frame, int bones)
    {
        var posed = new Vector3[p.Points.Count];
        var mats = new Matrix4x4[p.Bones.Count];
        var start = 0;
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var (parent, pivot, count, _) = p.Bones[b];
            Matrix4x4 mat;
            Vector3 origin;
            if (b == 0) { mat = Matrix4x4.Identity; origin = Vector3.Zero; }
            else
            {
                int at = 8 + frame * (8 + bones * 8) + 8 + b * 8;
                bool has = b < bones;
                int type = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at)) : 0;
                int x = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 2)) : 0, y = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 4)) : 0,
                    z = has ? BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 6)) : 0;
                var pivotAt = posed[pivot];
                if ((type & 1) == 1) { mat = mats[parent]; origin = pivotAt + Apply(mats[parent], new Vector3(x, y, z)); }
                else { mat = Mul(mats[parent], Std(x, y, z)); origin = pivotAt; }
            }
            mats[b] = mat;
            var bonePivot = b == 0 ? Vector3.Zero : rest[pivot];
            for (var i = start; i < start + count; i++) posed[i] = origin + Apply(mat, rest[i] - bonePivot);
            start += count;
        }
        return posed;
    }
}

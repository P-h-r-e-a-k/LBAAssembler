using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// What a clockwork hen bursts into, and its peck (the user, 2026-12-14: "When he shoots a chicken it should explode and scatter a mixture
// of cogs and other mechanical parts in the air"). The barley field's round is the engine's (RACEHENS.CPP): a hen hit is gone in a flash
// and its parts are thrown up as the game's own thrown things are -- models of OBJFIX.HQR, each turned as it flies -- so the parts are
// models put at OBJFIX.HQR's end, each lying flat in its x-z plane (as it comes to rest on the floor), made on both sides (it tumbles):
//   - a big brass cog and a small steel one, toothed, a hub boss on each face;
//   - a coiled mainspring's length (a helix of steel wire);
//   - a body plate, copper, bent along its middle and riveted along one edge; a tail feather's steel plate;
//   - the hen's red wind-up key: its shaft, its two wings;
//   - a hex bolt.
// HenPartModels says which entries they are and how high each one's middle lies over the floor at rest (the field's HENFIELD.TXT).
// The peck: the mechanic owl's idle (its key turning, its eyes rolling) with the body tipped down over its feet and back three times, the
// feet turned back to stay flat on the floor, the tail up -- an animation of the hens' entity's own (HenPeck). Its sound, two taps of a
// tin beak (HenSound's file).
internal static partial class FarmAnimals
{
    public const int HenPeck = 703;
    // (how far the body tips to peck, of 4096 a turn -- the owl's idle rocks it 96 this way and its feet back 128)
    private const int PeckPitch = 600;
    public static int PeckSample { get; private set; } = -1;
    public static readonly List<(int Model, int Lie)> HenPartModels = new();
    // (the parts as big as they are built, times this: seen across a field, a shower of them has to read)
    private const float PartScale = 1.8f;

    private static readonly (string Name, int Lie, Action<CarMesh> Build)[] PartKinds =
    {
        ("a big brass cog", 16, m => PartCog(m, 118, 12, 26, Brass, Copper)),
        ("a mainspring's coil", 44, PartSpring),
        ("a copper body plate", 20, PartPlate),
        ("a small steel cog", 13, m => PartCog(m, 78, 9, 20, Steel, Brass)),
        ("the wind-up key", 16, PartKey),
        ("a tail feather's plate", 10, PartFeather),
        ("a hex bolt", 26, PartBolt),
    };

    public static string InstallHenParts(string gameDirectory)
    {
        HenPartModels.Clear();
        var objfixPath = Path.Combine(gameDirectory, "OBJFIX.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        if (!File.Exists(objfixPath) || !File.Exists(bodyPath)) return "WARNING: the clockwork hens' parts: no OBJFIX.HQR or BODY.HQR -- not made";
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(30), 2, allowStatic: true).Header;
        var models = PartKinds.Select(k =>
        {
            var m = new CarMesh(k.Name, new[] { -1 }) { Limit = 600 };
            k.Build(m);
            m.ScaleAll(PartScale);
            return m.ToBody(header).Write();
        }).ToArray();
        // (this build's already: the file's last entries are they)
        var count = HqrArchive.CountEntries(objfixPath);
        var have = HqrArchive.Open(objfixPath);
        var at = count - models.Length;
        var already = at >= 0 && Enumerable.Range(0, models.Length).All(k => have.IsValid(at + k) && have.Read(at + k).AsSpan().SequenceEqual(models[k]));
        if (!already)
        {
            at = count;
            var file = File.ReadAllBytes(objfixPath);
            foreach (var model in models) file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(model));
            File.WriteAllBytes(objfixPath, file);
        }
        for (var k = 0; k < models.Length; k++) HenPartModels.Add((at + k, (int)MathF.Round(PartKinds[k].Lie * PartScale)));
        return $"the clockwork hens' parts: OBJFIX.HQR {at}-{at + models.Length - 1} ({string.Join(", ", PartKinds.Select(k => k.Name))}){(already ? ", this build's already" : "")}";
    }

    // the planes a flat part's two faces are on: its top (facing up) and its underside
    private static Frame PartTop(float y) => new(new Vector3(0, y, 0), X, -Z, Y);
    private static Frame PartUnder(float y) => new(new Vector3(0, y, 0), X, Z, -Y);

    // a cog lying flat: its teeth, its rim's wall, a hub boss and four lightening holes' dark on each face
    private static void PartCog(CarMesh m, float r, int teeth, float thick, Finish face, Finish hub)
    {
        Cog(m, 0, PartTop(thick / 2), 0, 0, r, teeth, thick, face, hub);
        Cog(m, 0, PartUnder(-thick / 2), 0, 0, r, teeth, 0, face, hub, 0.5f / teeth);
        foreach (var f in new[] { PartTop(thick / 2 + 1), PartUnder(-thick / 2 - 1) })
            for (var k = 0; k < 4; k++)
            {
                var a = (k + 0.5f) * MathF.PI / 2;
                Decal(m, 0, f, Round(MathF.Cos(a) * r * 0.52f, MathF.Sin(a) * r * 0.52f, r * 0.14f, r * 0.14f, 5), new Finish(3 * 16 + 1, 0.3f));
            }
    }

    // a length of mainspring: five turns of flat steel wire round the x axis, opening out towards one end
    private static void PartSpring(CarMesh m)
    {
        const int turns = 5, per = 8;
        const float len = 190, wire = 9;
        var f = new Finish(11 * 16 + 4, 1f);
        var path = Enumerable.Range(0, turns * per + 1).Select(i =>
        {
            float t = (float)i / (turns * per), a = i * MathF.Tau / per, r = 30 + 14 * t;
            return new Vector3(-len / 2 + len * t, MathF.Cos(a) * r, MathF.Sin(a) * r);
        }).ToArray();
        Tube(m, path, wire, f, 3);
    }

    // a body plate: copper, a shard of five sides bent along its middle (two planes, each its own light), rivets along its long edge, both
    // sides
    private static void PartPlate(CarMesh m)
    {
        var edge = new Finish(5 * 16 + 1, 0.8f);
        var left = new (float A, float B)[] { (-120, -60), (0, -78), (0, 70), (-96, 52) };
        var right = new (float A, float B)[] { (0, -78), (104, -30), (128, 44), (0, 70) };
        // (each half a plate tipped down from the fold along x = 0)
        foreach (var (outline, tip) in new[] { (left, 0.22f), (right, -0.3f) })
        {
            var r = Vector3.Normalize(new Vector3(1, tip, 0));
            var up = new Frame(new Vector3(0, 14, 0), r, -Z, Vector3.Normalize(Vector3.Cross(r, -Z)));
            Plate(m, 0, up, outline, 9, 4, Copper, edge, back: true);
            foreach (var p in outline.Where(p => p.A != 0))
                Rivet(m, 0, up.At(p.A * 0.8f, p.B * 0.8f), up.N, 9, Brass);
        }
    }

    // the wind-up key: a steel shaft along x, a boss, its two red wings standing either side of the shaft's end
    private static void PartKey(CarMesh m)
    {
        var red = new Finish(4 * 16 + 3, 0.8f);
        var redEdge = new Finish(4 * 16 + 1, 0.7f);
        Rod(m, 0, new Vector3(-130, 0, 0), new Vector3(20, 0, 0), 11, Steel, 5);
        Orb(m, 0, new Vector3(24, 0, 0), 20, Brass, 6, 3);
        foreach (var s in new[] { -1f, 1f })
        {
            var outline = Round(84, s * 52, 62, 44, 8);
            Plate(m, 0, PartTop(8), outline, 16, 5, red, redEdge);
            Plate(m, 0, PartUnder(-8), outline.Select(p => (p.A, -p.B)).ToArray(), 0, 0, red, redEdge);
            // (the wing's hole: a thumb's)
            Decal(m, 0, PartTop(9), Round(90, s * 54, 22, 16, 6), new Finish(3 * 16 + 1, 0.3f));
            Decal(m, 0, PartUnder(-9), Round(90, -s * 54, 22, 16, 6), new Finish(3 * 16 + 1, 0.3f));
        }
    }

    // a tail feather: a long steel plate, pointed, a rib down its middle, its root's rivet hole
    private static void PartFeather(CarMesh m)
    {
        var outline = new (float A, float B)[] { (-150, -26), (-60, -44), (90, -34), (160, 0), (90, 34), (-60, 44), (-150, 26) };
        var edge = new Finish(11 * 16 + 2, 0.8f);
        Plate(m, 0, PartTop(5), outline, 10, 4, HenSteel, edge);
        Plate(m, 0, PartUnder(-5), outline.Select(p => (p.A, -p.B)).ToArray(), 0, 0, HenSteel, edge);
        Rod(m, 0, new Vector3(-140, 7, 0), new Vector3(140, 7, 0), 5, Brass, 3);
        Rivet(m, 0, new Vector3(-128, 6, 0), Y, 12, Brass, 5);
    }

    // a hex bolt lying on its side: its head, its shank, a nut run half down it
    private static void PartBolt(CarMesh m)
    {
        var dark = new Finish(3 * 16 + 2, 0.9f);
        Lathe(m, 0, new Vector3(-70, 0, 0), X, Y, Z, new[] { (0f, 0f), (24f, 0f), (27f, 4f), (27f, 22f), (24f, 26f), (0f, 26f) }, 6, _ => Steel);
        Rod(m, 0, new Vector3(-46, 0, 0), new Vector3(70, 0, 0), 11, dark, 5);
        Lathe(m, 0, new Vector3(14, 0, 0), X, Y, Z, new[] { (11f, 0f), (23f, 0f), (25f, 4f), (25f, 18f), (23f, 22f), (11f, 22f) }, 6, _ => Brass, 0.5f);
    }

    // ---- the peck: the hens' entity's animation HenPeck
    public static string InstallHenPeck(string gameDirectory, int entity)
    {
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        PeckSample = HenSound.InstallPeck(gameDirectory);
        var table = HqrArchive.Open(ressPath).Read(44);
        var hen = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == entity);
        if (hen is null) return $"WARNING: the hens' peck: no entity {entity} -- not made";
        if (hen.Anims.Any(a => a.Generic == HenPeck)) return $"the hens' peck: entity {entity} has its animation {HenPeck} already; its sound SAMPLES.HQR {PeckSample}";
        var idle = HqrArchive.Open(animPath).Read(OwlIdle);
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(idle), bones = BinaryPrimitives.ReadUInt16LittleEndian(idle.AsSpan(2));
        var frameSize = 8 + bones * 8;
        float[] tip = { 0, 1, 0.5f, 1, 0.5f, 1, 0 };
        int[] time = { 150, 120, 90, 90, 90, 90, 170 };
        if (bones != HenParents.Length || frames < tip.Length || idle.Length < 8 + frameSize * frames)
            return $"WARNING: the hens' peck: ANIM.HQR {OwlIdle} isn't the owl's idle ({frames} keyframes, {bones} bones) -- not made";
        var peck = new byte[8 + frameSize * tip.Length];
        Array.Copy(idle, peck, peck.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(peck, (ushort)tip.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(peck.AsSpan(4), 0);
        for (var f = 0; f < tip.Length; f++)
        {
            var at = 8 + frameSize * f;
            BinaryPrimitives.WriteUInt16LittleEndian(peck.AsSpan(at), (ushort)time[f]);
            void Turn(int bone, int x, int y, int z)
            {
                var b = peck.AsSpan(at + 8 + bone * 8);
                BinaryPrimitives.WriteUInt16LittleEndian(b, 0);
                BinaryPrimitives.WriteInt16LittleEndian(b[2..], (short)(x & 4095)); BinaryPrimitives.WriteInt16LittleEndian(b[4..], (short)(y & 4095)); BinaryPrimitives.WriteInt16LittleEndian(b[6..], (short)(z & 4095));
            }
            var pitch = (int)MathF.Round(PeckPitch * tip[f]);
            // (the bob left level, the body tipped, the feet turned back flat, the tail up as the head goes down)
            Turn(HenBob, 0, 0, 0);
            BinaryPrimitives.WriteUInt16LittleEndian(peck.AsSpan(at + 8 + HenBob * 8), 1);
            Turn(HenTorsoBone, pitch, 0, 0);
            Turn(HenFootL, -pitch, 0, 0);
            Turn(HenFootR, -pitch, 0, 0);
            Turn(HenTailBone, -pitch / 3, 0, 0);
            Turn(HenWingL, 0, 0, 0);
            Turn(HenWingR, 0, 0, 0);
        }
        var index = HqrArchive.CountEntries(animPath);
        File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(peck)));
        table = RaceTrackJumpAnim.WithAnim(table, entity, HenPeck, index);
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return $"the hens' peck: the owl's idle (ANIM.HQR {OwlIdle}) with the body tipped {PeckPitch} of 4096 over its feet three times, as ANIM.HQR {index}, entity {entity}'s animation {HenPeck}; its sound SAMPLES.HQR {PeckSample}";
    }
}

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.DairyAnt;

namespace LBAAssembler.Terrain.HotSpring;

// The fire spirit who keeps Volcano Island's hot spring (HotSpringRoom): an entity of his own, his body and his two animations made
// here.
// Who he is: old, short-tempered and house-proud, and no danger to anyone. He stands in a stone brazier of coals -- he is the fire in
// it: a thick body of flame, orange up to cream, with a crust of dark cooled lava over his shoulders, his brow and his folded arms, the
// glow showing between its plates; a round head with a heavy brow drawn down in a scowl, two small white-hot eyes under it, a lump of a
// nose and a mouth turned down at both ends; three tongues of flame for hair, the middle one tall. Some 1,450 high to the tip of his
// flame (Twinsen is 1,240).
// His bones: the brazier and the fire's foot (0, the root: he never leaves it), his chest (1, turning at his waist), his head (2), his
// three flames (3 the middle, 4 his right, 5 his left) and his arms (6 his right, -x; 7 his left), folded across his chest.
// His animations: Idle -- arms folded, he breathes, his head shakes slowly from side to side (no, no, no), his flames sway, each in its
// own time; Stoke, while someone is in his pool -- he leans to watch, his arms come unfolded and out, palms up, fanning the heat, his
// flames lash taller and faster, his head nodding the seconds.
// His front is +z. (A colour runs up its ramp by light x 9 steps: (colour % 16) + light x 9 within 15.)
internal static class HotSpringSpirit
{
    public sealed record Made(List<string> Log, int Entity);

    public const int BodyGeneric = 0, Idle = 0, Stoke = 1;
    public const string Description = "The fire spirit, the hot spring's keeper (Volcano Island)";
    private const int Root = 0, Chest = 1, Head = 2, FlameMid = 3, FlameRight = 4, FlameLeft = 5, RightArm = 6, LeftArm = 7, Bones = 8;
    private static readonly int[] Parents = { -1, 0, 1, 2, 2, 2, 1, 1 };
    // (an animated body's header: the errands' and the salesman's donor, as God's)
    private const int HeaderDonor = 30;
    private static readonly short[] BoxOf = { -330, 0, -330, 330, 1100, 330 };

    private static readonly Finish Stone = new(13 * 16 + 4, 0.9f), StoneDark = new(13 * 16 + 2, 0.8f), Fire = new(5 * 16 + 5, 0.6f), FireDeep = new(5 * 16 + 3, 0.6f),
        Crust = new(13 * 16 + 1, 0.6f), CrustLit = new(4 * 16 + 3, 0.7f), Coal = new(3 * 16 + 1, 0.4f);
    private const int Glow = 15 * 16 + 3, GlowHot = 15 * 16 + 5, GlowRed = 15 * 16 + 1, GlowGold = 15 * 16 + 4;

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    public static Body Build(byte[] header)
    {
        var m = new CarMesh("the fire spirit", Parents) { Limit = Body.RacingLimit };

        // ---- the root: the brazier -- a foot, a stem, a wide bowl with a rolled rim -- its coals, and the fire's foot rising out of them
        HotelKit.Turned(m, Vector3.Zero, new (float, float)[] { (0, 0), (190, 0), (200, 40), (120, 90), (90, 210), (150, 270), (300, 350), (345, 430), (350, 470), (318, 480), (300, 440) }, 10, Stone);
        HotSpringProps.Disc(m, V(0, 442, 0), 300, 300, 10, null, Glow);
        for (var k = 0; k < 9; k++)
        {
            var a = k * MathF.Tau / 9 + 0.2f;
            Ellipsoid(m, Root, V(235 * MathF.Cos(a), 462, 235 * MathF.Sin(a)), X * 62, Y * 40, Z * 56, 5, 3, _ => k % 3 == 0 ? CrustLit.Colour : Coal.Colour, k % 3 == 0 ? CrustLit.Light : Coal.Light);
        }
        // (the fire's foot: wide in the coals, drawn in to his waist)
        var foot = new (float Y, float R)[] { (450, 250), (520, 215), (600, 185), (660, 180) };
        m.Light = Fire.Light;
        var footRings = foot.Select(f => m.Loop(Root, V(0, f.Y, 0), X * f.R, Z * f.R * 0.9f, 10, 0.5f)).ToArray();
        for (var i = 0; i + 1 < foot.Length; i++)
            m.Skin(footRings[i], footRings[i + 1], k => k % 2 == 0 ? FireDeep.Colour : Fire.Colour, V(0, (foot[i].Y + foot[i + 1].Y) / 2, 0));

        // ---- his chest (bone 1): a barrel of flame, a crust of cooled lava across his shoulders and down his back
        m.Pivot(Chest, m.P(Root, V(0, 640, 0)));
        Ellipsoid(m, Chest, V(0, 760, 0), X * 250, Y * 175, Z * 195, 10, 6, k => k % 5 == 2 ? FireDeep.Colour : Fire.Colour, Fire.Light);
        Ellipsoid(m, Chest, V(0, 850, -40), X * 272, Y * 96, Z * 190, 10, 4, k => k % 3 == 1 ? CrustLit.Colour : Crust.Colour, Crust.Light);
        // (plates of crust on his belly, the glow between them)
        foreach (var (px, py, w) in new[] { (-95f, 700f, 70f), (60f, 668f, 80f), (-10f, 770f, 62f) })
            Ellipsoid(m, Chest, V(px, py, 178), X * w, Y * (w * 0.6f), Z * 26, 6, 3, _ => Crust.Colour, Crust.Light);

        // ---- his head (bone 2): round, the scowl -- two slabs of brow sloping down to the middle -- his eyes white-hot under them, a
        // lump of nose, his mouth turned down
        m.Pivot(Head, m.P(Chest, V(0, 900, 0)));
        Ellipsoid(m, Head, V(0, 1020, 10), X * 185, Y * 160, Z * 172, 10, 6, k => k % 5 == 0 ? FireDeep.Colour : Fire.Colour, Fire.Light);
        // (the crust over his crown and down the back of his head)
        Ellipsoid(m, Head, V(0, 1085, -50), X * 192, Y * 112, Z * 150, 10, 4, k => k % 4 == 1 ? CrustLit.Colour : Crust.Colour, Crust.Light);
        foreach (var s in new[] { -1f, 1f })
        {
            Ellipsoid(m, Head, V(s * 82, 1072, 150), V(96, s * 36, 0), V(-s * 10, 30, 0), Z * 44, 6, 3, _ => Crust.Colour, Crust.Light);
            Ellipsoid(m, Head, V(s * 76, 1024, 164), V(36, s * 8, 0), Y * 20, Z * 14, 6, 3, _ => GlowHot, 0);
            // (the mouth's corner, down)
            Ellipsoid(m, Head, V(s * 74, 922, 150), V(30, -s * 22, 0), Y * 11, Z * 12, 5, 2, _ => Coal.Colour, 0.2f);
        }
        Ellipsoid(m, Head, V(0, 940, 170), X * 62, Y * 11, Z * 12, 6, 2, _ => Coal.Colour, 0.2f);
        Ellipsoid(m, Head, V(0, 990, 176), X * 30, Y * 34, Z * 30, 6, 3, _ => Crust.Colour, Crust.Light);

        // ---- his flames (bones 3-5): three tongues, each a cone bent to its tip, their colours the fire's own (no light on them)
        void Flame(int bone, Vector3 at, float high, float wide, float lean)
        {
            m.Pivot(bone, m.P(Head, at));
            Tube(m, bone, new[] { at - Y * 30, at + V(lean * 0.3f, high * 0.3f, -10), at + V(lean * 0.9f, high * 0.65f, 10), at + V(lean * 0.4f, high, 0) },
                new[] { wide, wide * 0.9f, wide * 0.5f, 6f }, 6, k => k % 2 == 0 ? GlowGold : Glow, 0, -1, 14);
            // (its heart, redder, low in it)
            Ellipsoid(m, bone, at + V(0, high * 0.16f, wide * 0.7f), X * (wide * 0.45f), Y * (high * 0.2f), Z * 16, 5, 3, _ => GlowRed, 0);
        }
        Flame(FlameMid, V(0, 1150, -10), 330, 96, 34);
        Flame(FlameRight, V(-118, 1120, -20), 210, 70, -52);
        Flame(FlameLeft, V(118, 1120, -20), 230, 72, 48);

        // ---- his arms (bones 6-7), folded: from the shoulder down to the elbow and across his chest, crusted; a hand of fire tucked in
        foreach (var (bone, s) in new[] { (RightArm, -1f), (LeftArm, 1f) })
        {
            var shoulder = V(s * 250, 830, 20);
            var elbow = V(s * 285, 650, 150);
            var wrist = V(-s * 60, 690 + (s > 0 ? 36 : 0), 236);
            m.Pivot(bone, m.P(Chest, shoulder));
            Tube(m, bone, new[] { shoulder, Vector3.Lerp(shoulder, elbow, 0.5f) + V(s * 24, 0, 0), elbow, Vector3.Lerp(elbow, wrist, 0.5f) + V(0, 0, 26), wrist },
                new[] { 84f, 80f, 76f, 70f, 64f }, 7, k => k % 3 == 0 ? CrustLit.Colour : Crust.Colour, Crust.Light, 30, 20);
            Ellipsoid(m, bone, wrist + V(-s * 46, 0, 6), X * 58, Y * 50, Z * 48, 6, 4, _ => Fire.Colour, Fire.Light);
        }
        return m.ToBody(header);
    }

    // ---- his animations
    private static CharacterAnim.Key Pose(int ms, Dictionary<int, Vector3> turns)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Step = Vector3.Zero, Bones = Enumerable.Range(0, Bones).Select(_ => (0, Vector3.Zero)).ToList() };
        foreach (var (b, v) in turns) k.Bones[b] = (0, v);
        return k;
    }

    public static CharacterAnim IdleAnim()
    {
        var anim = new CharacterAnim { Generic = Idle, Name = "idle", LoopFrame = 0 };
        const int Beats = 16;
        for (var k = 0; k < Beats; k++)
        {
            var f = k * MathF.Tau / Beats;
            anim.Keys.Add(Pose(190, new Dictionary<int, Vector3>
            {
                [Chest] = V(1.5f * MathF.Sin(2 * f), 2 * MathF.Sin(f), 0),
                // (no, no, no: his head from side to side, slowly, and a tilt)
                [Head] = V(2 * MathF.Sin(2 * f + 1), 9 * MathF.Sin(f), 2 * MathF.Sin(f + 0.5f)),
                [FlameMid] = V(7 * MathF.Sin(3 * f), 0, 10 * MathF.Sin(2 * f + 0.4f)),
                [FlameRight] = V(9 * MathF.Sin(2 * f + 2), 0, 12 * MathF.Sin(3 * f + 1.3f)),
                [FlameLeft] = V(8 * MathF.Sin(3 * f + 4), 0, 11 * MathF.Sin(2 * f + 2.6f)),
                [RightArm] = V(1.5f * MathF.Sin(2 * f), 0, 0),
                [LeftArm] = V(1.5f * MathF.Sin(2 * f + 0.6f), 0, 0),
            }));
        }
        return anim;
    }

    public static CharacterAnim StokeAnim()
    {
        var anim = new CharacterAnim { Generic = Stoke, Name = "stoke", LoopFrame = 0 };
        // (eight beats of 125 ms: a second, the count's; his head nods once in it, his arms fan twice)
        const int Beats = 8;
        for (var k = 0; k < Beats; k++)
        {
            var f = k * MathF.Tau / Beats;
            var fan = MathF.Sin(2 * f);
            anim.Keys.Add(Pose(125, new Dictionary<int, Vector3>
            {
                [Chest] = V(9 + 2 * MathF.Sin(f), 0, 0),
                [Head] = V(4 + 7 * MathF.Max(0, MathF.Cos(f)), 0, 0),
                [FlameMid] = V(12 * MathF.Sin(2 * f), 0, 16 * MathF.Sin(f + 0.4f)),
                [FlameRight] = V(14 * MathF.Sin(f + 2), 0, 20 * MathF.Sin(2 * f + 1.3f)),
                [FlameLeft] = V(14 * MathF.Sin(2 * f + 4), 0, 19 * MathF.Sin(f + 2.6f)),
                // his arms out of their fold and up, fanning
                [RightArm] = V(-52 + 12 * fan, -38, -24 - 6 * fan),
                [LeftArm] = V(-52 - 12 * fan, 38, 24 - 6 * fan),
            }));
        }
        return anim;
    }

    // His entity in a built game folder, known by his body's bytes; -1 when this build hasn't made him
    public static int Find(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath)) return -1;
        var bodies = HqrArchive.Open(bodyPath);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        var bytes = Build(Body.Read(bodies.Read(HeaderDonor), 2).Header).Write();
        foreach (var e in Lba2EntityTable.Parse(HqrArchive.Open(ressPath).Read(44)).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == BodyGeneric) is { } first && first.Body < bodyCount && bodies.Read(first.Body).AsSpan().SequenceEqual(bytes))
                return e.Id;
        return -1;
    }

    // ---- into the game folder: his body, his animations and his entity -- or the one this build made already
    public static Made Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) return new(new List<string> { "The fire spirit left out: no BODY.HQR, ANIM.HQR or RESS.HQR" }, -1);
        var have = Find(gameDirectory);
        if (have >= 0) return new(new List<string> { $"The fire spirit: entity {have} (this build's already)" }, have);
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(HeaderDonor), 2).Header;
        var built = Build(header);
        var bytes = built.Write();
        var table = HqrArchive.Open(ressPath).Read(44);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        (table, var entity) = WithNewEntity(table);
        File.WriteAllBytes(bodyPath, HqrWriter.AppendEntry(File.ReadAllBytes(bodyPath), HqrWriter.StoredEntry(bytes)));
        table = Citadel.CitadelProps.WithBodyBox(table, entity, BodyGeneric, bodyCount, BoxOf);
        var animIndex = HqrArchive.CountEntries(animPath);
        var anims = File.ReadAllBytes(animPath);
        anims = HqrWriter.AppendEntry(anims, HqrWriter.StoredEntry(IdleAnim().Write(Bones)));
        anims = HqrWriter.AppendEntry(anims, HqrWriter.StoredEntry(StokeAnim().Write(Bones)));
        File.WriteAllBytes(animPath, anims);
        table = RaceTrackJumpAnim.WithAnim(table, entity, Idle, animIndex);
        table = RaceTrackJumpAnim.WithAnim(table, entity, Stoke, animIndex + 1);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")),
            HqdWriter.Describe(gameDirectory, "BODY.HQR", LBAAssembler.Scenes.SceneGame.Lba2, bodyCount, Description), System.Text.Encoding.Latin1);
        return new(new List<string> { $"The fire spirit: entity {entity}, his body BODY.HQR {bodyCount} ({built.Vertices.Count} points, {built.Faces.Count} polygons, {Bones} bones), idle: ANIM.HQR {animIndex}, stoking: {animIndex + 1}" }, entity);
    }

    // The entity table with a new entity at its end, no records yet (as God's)
    private static (byte[] Table, int Entity) WithNewEntity(byte[] table)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + 1];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + 1);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        result[^1] = 255;
        return (result, count);
    }
}

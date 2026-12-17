using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// The clock tower's moving things, an entity of their own (as the fire spirit's: HotSpringSpirit), each body's parts on bones its
// animations turn:
//   - Movement (body 0, its animation Run): the tower clock's going train on the north wall -- a cast-iron plate painted green, bolted to
//     the stone, and in front of it the brass wheels on their steel arbors, each turning the next's pinion the other way: the great wheel
//     (its barrel, the weight's cable wound on it), the centre wheel, the third, the escape wheel with its hooked teeth stepping a tooth
//     each beat, the anchor over it rocking with the pendulum; the weight hanging on its cable to one side. Run is two minutes long and
//     loops (every wheel a whole number of turns in it): the escape wheel steps 24 degrees each second, the others turn on smoothly.
//   - Pendulum (body 1, Swing): its bracket out from the wall over the movement, the suspension, the long steel rod, the brass bob low
//     over the floor -- a beat a second, five degrees each way, the anchor's.
//   - WingsUnwound, WingsWound (bodies 2, 3; Rest, Flap): Tock's clockwork wings (ClockworkWings) on a body whose wings each turn on a bone
//     of their own about its hinge: on their stand without their spring, half folded; wound, spread to fly, flapping.
//   - FlatGears (body 4, Turn): two great flat wheels high under the beams, a big one and the pinion wheel half its size it drives, on
//     their upright shafts hung from an oak beam out of the north wall -- the drive to the bell, turning slowly.
// Each body's origin on the floor, its back (z 0) against the north wall, its front towards +z (the room).
internal static class TowerWorks
{
    public sealed record Made(List<string> Log, int Entity);

    public const int Movement = 0, Pendulum = 1, WingsUnwound = 2, WingsWound = 3, FlatGears = 4;
    public const int Run = 0, Swing = 1, Rest = 2, Flap = 3, Turn = 4;
    private const int HeaderDonor = 30;

    // the bones of each body (their parents)
    private static readonly int[] MovementParents = { -1, 0, 0, 0, 0, 0 }, PendulumParents = { -1, 0 }, WingParents = { -1, 0, 0 }, GearParents = { -1, 0, 0 };
    private const int Great = 1, Centre = 2, Third = 3, Escape = 4, Anchor = 5;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a colour runs up its ramp by light x 9 steps: colour % 16 + light x 9 within 15)
    private static readonly Finish Brass = new(6 * 16 + 5, 0.95f), BrassDark = new(6 * 16 + 3, 0.95f), BrassPale = new(6 * 16 + 6, 0.9f),
        Steel = new(3 * 16 + 4, 0.8f), SteelDark = new(3 * 16 + 2, 0.8f), Paint = new(9 * 16 + 3, 0.8f), PaintDark = new(9 * 16 + 2, 0.7f),
        Iron = new(3 * 16 + 2, 0.7f), Cable = new(1 * 16 + 4, 0.6f), Oak = new(1 * 16 + 5, 0.9f), OakDark = new(1 * 16 + 3, 0.8f);

    // ---- the movement's layout (body units: x along the wall, y up from the floor): each wheel's arbor
    public static readonly Vector2 GreatAt = new(-380, 1650), CentreAt = new(-46, 2048), ThirdAt = new(300, 2174), EscapeAt = new(368, 2426);
    public static readonly Vector2 AnchorAt = new(368, 2656);
    // where the pendulum hangs from (its bracket's end: in front of the movement), its bob's middle
    public static readonly Vector3 Suspension = new(368, 2728, 400);
    public const int BobY = 640;
    // the barrel's radius; the weight's top and bottom (its cable off the barrel's west side)
    private const float BarrelR = 150, WeightTop = 1000, WeightBottom = 620;

    // the wings: the drum's middle, how far spread each body draws them, how far they flap (degrees up and down about the hinges)
    public static readonly Vector3 WingsAt = new(0, 700, 0);
    public const float StandSpread = 0.3f, FlySpread = 0.8f, FlapDegrees = 30;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (Movement, "the clock's going train", BuildMovement),
            (Pendulum, "the clock's pendulum", BuildPendulum),
            (WingsUnwound, "Tock's wings, without their spring", h => BuildWings(h, false)),
            (WingsWound, "Tock's wings, wound", h => BuildWings(h, true)),
            (FlatGears, "the flat wheels of the bell's drive", BuildFlatGears),
        };

    // The boxes they stand in
    private static short[] Box(int generic) => generic switch
    {
        Movement => new short[] { -960, 0, 0, 660, 2900, 380 },
        Pendulum => new short[] { 300, 0, 330, 440, 600, 470 },
        WingsUnwound or WingsWound => new short[] { -200, 300, -120, 200, 900, 200 },
        _ => new short[] { -100, 3300, 0, 100, 3400, 100 },
    };

    // ---- the movement
    public static Body BuildMovement(byte[] header)
    {
        var m = new CarMesh("the clock's going train", MovementParents) { Limit = 2000 };
        Vector3 W(Vector2 at, float z) => new(at.X, at.Y, z);
        m.Pivot(Great, m.P(0, W(GreatAt, 0)));
        m.Pivot(Centre, m.P(0, W(CentreAt, 0)));
        m.Pivot(Third, m.P(0, W(ThirdAt, 0)));
        m.Pivot(Escape, m.P(0, W(EscapeAt, 0)));
        m.Pivot(Anchor, m.P(0, W(AnchorAt, 0)));

        // the plate: green cast iron, its top an arch, its edge bevelled, bolted to the wall at its four corners
        var outline = new List<Vector2> { new(-930, 1110), new(640, 1110), new(640, 2560) };
        for (var k = 1; k < 10; k++)
        {
            var a = MathF.PI * k / 10;
            outline.Add(new Vector2(-145 + 785 * MathF.Cos(a), 2560 + 330 * MathF.Sin(a)));
        }
        outline.Add(new Vector2(-930, 2560));
        ModelKit.Plate(m, outline, V(0, 0, 0), X, Y, 0, 46, 14, Paint, PaintDark, smooth: false, back: false);
        foreach (var (bx, by) in new[] { (-860f, 1180f), (570f, 1180f), (-860f, 2520f), (570f, 2520f) })
            TowerKit.Orb(m, 0, V(bx, by, 52), 22, Brass, 6, 2, 0.7f);
        // (a cast rib across it between the arbors, and its maker's plate)
        TowerKit.BevelBox(m, 0, V(-150, 1940, 58), V(1300, 60, 24), 8, PaintDark);
        TowerKit.BevelBox(m, 0, V(-640, 2360, 54), V(260, 110, 16), 6, BrassDark, Brass);

        // the great wheel: its barrel behind it, the cable wound on it; the wheel itself a ring on five crossings
        TowerKit.Rod(m, Great, W(GreatAt, 40), W(GreatAt, 190), 22, Steel, 6);
        TowerKit.Lathe(m, Great, W(GreatAt, 50), Z, X, Y, new[] { (BarrelR + 20, 0f), (BarrelR + 20, 12f), (BarrelR, 14f), (BarrelR - 4, 40f), (BarrelR, 66f), (BarrelR + 20, 68f), (BarrelR + 20, 80f) }, 12,
            k => k == 3 || k == 2 ? Cable : BrassDark);
        TowerKit.Gear(m, Great, W(GreatAt, 150), Z, X, 440, 470, 24, 26, Brass, BrassDark, inner: 370, spokes: 5, hub: 70, hubFinish: BrassPale);
        // the weight: its cable down off the barrel's west side, an iron bell of a weight, a brass cap
        var cableX = GreatAt.X - BarrelR - 2;
        TowerKit.Rod(m, 0, V(cableX, GreatAt.Y, 90), V(cableX, WeightTop + 40, 90), 7, Cable, 4);
        TowerKit.Lathe(m, 0, V(cableX, WeightBottom, 90), Y, X, Z,
            new[] { (0f, 0f), (88f, 0f), (104f, 20f), (104f, WeightTop - WeightBottom - 70), (92f, WeightTop - WeightBottom - 40), (40f, WeightTop - WeightBottom - 20), (0f, WeightTop - WeightBottom) }, 10,
            k => k >= 4 ? Brass : Iron);

        // the centre wheel and its pinion (in the great wheel's plane, driven by it)
        TowerKit.Rod(m, Centre, W(CentreAt, 40), W(CentreAt, 225), 18, Steel, 6);
        TowerKit.Gear(m, Centre, W(CentreAt, 150), Z, X, 52, 72, 6, 26, Steel, SteelDark);
        TowerKit.Gear(m, Centre, W(CentreAt, 205), Z, X, 300, 330, 20, 22, Brass, BrassDark, inner: 245, spokes: 4, hub: 55, hubFinish: BrassPale);
        // the third wheel and its pinion
        TowerKit.Rod(m, Third, W(ThirdAt, 40), W(ThirdAt, 270), 15, Steel, 6);
        TowerKit.Gear(m, Third, W(ThirdAt, 205), Z, X, 44, 60, 6, 22, Steel, SteelDark);
        TowerKit.Gear(m, Third, W(ThirdAt, 255), Z, X, 205, 230, 16, 20, Brass, BrassDark, hub: 45, hubFinish: BrassPale);
        // the escape wheel (hooked teeth) and its pinion
        TowerKit.Rod(m, Escape, W(EscapeAt, 40), W(EscapeAt, 320), 13, Steel, 6);
        TowerKit.Gear(m, Escape, W(EscapeAt, 255), Z, X, 36, 50, 6, 20, Steel, SteelDark);
        TowerKit.Gear(m, Escape, W(EscapeAt, 300), Z, X, 128, 176, 15, 18, BrassPale, BrassDark, pointed: true, hub: 34, hubFinish: Brass);
        // the anchor over it: steel, its two arms down either side to its pallets in the teeth, on its arbor
        TowerKit.Rod(m, Anchor, W(AnchorAt, 40), W(AnchorAt, 345), 12, Steel, 6);
        var anchor = new List<Vector2>
        {
            new(-108, -128), new(-140, -100), new(-124, -40), new(-74, 12), new(0, 42), new(74, 12), new(124, -40), new(140, -100), new(108, -128),
            new(96, -96), new(84, -58), new(44, -26), new(0, -14), new(-44, -26), new(-84, -58), new(-96, -96),
        };
        anchor.Reverse();
        ModelKit.Plate(m, anchor, W(AnchorAt, 310), X, Y, 0, 22, 5, Steel, SteelDark, smooth: false, back: false, bone: Anchor);
        TowerKit.Lathe(m, Anchor, W(AnchorAt, 300), Z, X, Y, new[] { (34f, 0f), (34f, 40f), (24f, 50f), (0f, 52f) }, 8, _ => SteelDark);
        return m.ToBody(header);
    }

    // ---- the pendulum: its bracket out from the wall (the root), the rod and bob swinging from the suspension (bone 1)
    public static Body BuildPendulum(byte[] header)
    {
        var m = new CarMesh("the clock's pendulum", PendulumParents) { Limit = 2000 };
        var s = Suspension;
        m.Pivot(1, m.P(0, s));
        ModelKit.Beam(m, V(s.X, s.Y + 60, 30), V(s.X, s.Y + 60, s.Z + 50), X, 70, 80, 12, Paint, PaintDark);
        // (the bracket's brace down to the wall)
        ModelKit.Beam(m, V(s.X, s.Y - 300, 30), V(s.X, s.Y + 30, s.Z - 40), X, 46, 40, 8, PaintDark);
        TowerKit.BevelBox(m, 0, V(s.X, s.Y + 10, s.Z), V(90, 60, 90), 10, Steel);
        // the suspension spring's chops, the rod, the bob (a lens of brass), its rating nut under it
        TowerKit.BevelBox(m, 1, V(s.X, s.Y - 40, s.Z), V(60, 70, 26), 6, BrassDark);
        TowerKit.Rod(m, 1, V(s.X, s.Y - 70, s.Z), V(s.X, BobY + 150, s.Z), 13, Steel, 6);
        TowerKit.Lathe(m, 1, V(s.X, BobY, s.Z - 42), Z, X, Y, new[] { (0f, 0f), (110f, 6f), (170f, 26f), (184f, 42f), (170f, 58f), (110f, 78f), (0f, 84f) }, 16,
            k => k == 2 || k == 3 ? BrassPale : Brass);
        TowerKit.Rod(m, 1, V(s.X, BobY - 260, s.Z), V(s.X, BobY - 150, s.Z), 13, Steel, 6);
        TowerKit.Lathe(m, 1, V(s.X, BobY - 250, s.Z), Y, X, Z, new[] { (0f, 0f), (30f, 0f), (34f, 8f), (34f, 34f), (30f, 42f), (0f, 42f) }, 6, _ => BrassDark);
        return m.ToBody(header);
    }

    // ---- the wings: the drum and its plate the root, each wing on a bone of its own turning at its hinge
    public static Body BuildWings(byte[] header, bool wound)
    {
        var m = new CarMesh(wound ? "Tock's wings, wound" : "Tock's wings", WingParents) { Limit = 2000 };
        m.Pivot(1, m.P(0, ClockworkWings.Hinge(WingsAt, -1)));
        m.Pivot(2, m.P(0, ClockworkWings.Hinge(WingsAt, 1)));
        ClockworkWings.AddJointed(m, WingsAt, wound ? FlySpread : StandSpread, 1f, 0, 1, 2, wound);
        return m.ToBody(header);
    }

    // ---- the flat wheels: the beam out of the north wall and the shafts' bearings (root), the big wheel (bone 1), the small (bone 2)
    public static readonly Vector3 BigAt = new(0, 3260, 760), SmallAt = new(800, 3260, 760);
    private const float BeamY = 3700;
    public static Body BuildFlatGears(byte[] header)
    {
        var m = new CarMesh("the flat wheels of the bell's drive", GearParents) { Limit = 2000 };
        m.Pivot(1, m.P(0, BigAt));
        m.Pivot(2, m.P(0, SmallAt));
        // the joists: oak, out from the wall over each shaft; the bearing blocks under them
        foreach (var at in new[] { BigAt, SmallAt })
            ModelKit.Beam(m, V(at.X, BeamY, 0), V(at.X, BeamY, at.Z + 200), X, 150, 170, 20, Oak, OakDark);
        foreach (var at in new[] { BigAt, SmallAt })
        {
            TowerKit.BevelBox(m, 0, V(at.X, BeamY - 110, at.Z), V(130, 70, 130), 12, Paint);
            TowerKit.Lathe(m, 0, V(at.X, BeamY - 190, at.Z), Y, X, Z, new[] { (0f, 0f), (34f, 0f), (44f, 14f), (44f, 46f), (54f, 50f), (54f, 60f), (0f, 60f) }, 8, _ => SteelDark);
        }
        // the big wheel (28 teeth, a ring on six crossings) and its shaft; the small (14) and its shaft down to the bell's bevel gear
        TowerKit.Rod(m, 1, BigAt - Y * 120, BigAt + Y * 330, 22, Steel, 6);
        TowerKit.Gear(m, 1, BigAt, Y, X, 520, 556, 28, 30, Brass, BrassDark, inner: 450, spokes: 6, hub: 72, hubFinish: BrassPale);
        TowerKit.Rod(m, 2, SmallAt - Y * 520, SmallAt + Y * 330, 18, Steel, 6);
        var half = MathF.PI / 14;
        TowerKit.Gear(m, 2, SmallAt, Y, V(MathF.Cos(half), 0, MathF.Sin(half)), 250, 286, 14, 30, Brass, BrassDark, hub: 50, hubFinish: BrassPale);
        // (the bevel gear at the small shaft's foot: the bell's drive turned off towards the wall)
        TowerKit.Gear(m, 2, SmallAt - Y * 420, -Y, X, 90, 116, 12, 26, BrassDark, BrassDark, hub: 30);
        return m.ToBody(header);
    }

    // ---- the animations
    private static CharacterAnim.Key Pose(int ms, int bones, Dictionary<int, Vector3> turns)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Step = Vector3.Zero, Bones = Enumerable.Range(0, bones).Select(_ => (0, Vector3.Zero)).ToList() };
        foreach (var (b, v) in turns) k.Bones[b] = (0, v);
        return k;
    }
    private static float Wrap(float degrees) => ((degrees % 360) + 540) % 360 - 180;

    // the swing's half-width (degrees): the anchor rocks with the pendulum, the escape wheel steps a tooth a beat (a second)
    public const float SwingDegrees = 5;
    private const int Beats = 120;

    // The train running: two keys a beat -- the step (the escape wheel's tooth let go, 120 ms) and the rest of the beat (880 ms); each wheel
    // turning the other way from the one driving it
    public static CharacterAnim RunAnim()
    {
        var anim = new CharacterAnim { Generic = Run, Name = "run", LoopFrame = 0 };
        Dictionary<int, Vector3> At(float t, int stepped) => new()
        {
            [Great] = V(0, 0, Wrap(3 * t)),
            [Centre] = V(0, 0, Wrap(-6 * t)),
            [Third] = V(0, 0, Wrap(12 * t)),
            [Escape] = V(0, 0, Wrap(-24 * stepped)),
            [Anchor] = V(0, 0, SwingDegrees * MathF.Cos(MathF.PI * t)),
        };
        for (var k = 0; k < Beats; k++)
        {
            anim.Keys.Add(Pose(120, 6, At(k + 0.12f, k + 1)));
            anim.Keys.Add(Pose(880, 6, At(k + 1, k + 1)));
        }
        return anim;
    }

    // The pendulum: a beat a second, the anchor's angle (eight keys over its two-second swing)
    public static CharacterAnim SwingAnim()
    {
        var anim = new CharacterAnim { Generic = Swing, Name = "swing", LoopFrame = 0 };
        for (var k = 0; k < 8; k++)
        {
            var t = (k + 1) * 0.25f;
            anim.Keys.Add(Pose(250, 2, new() { [1] = V(0, 0, SwingDegrees * MathF.Cos(MathF.PI * t)) }));
        }
        return anim;
    }

    public static CharacterAnim RestAnim()
    {
        var anim = new CharacterAnim { Generic = Rest, Name = "rest", LoopFrame = 0 };
        anim.Keys.Add(Pose(500, 3, new()));
        return anim;
    }

    // The wings flapping: up, level, down, level -- the -x wing and the +x wing turning opposite ways about z (two flaps a second)
    public static CharacterAnim FlapAnim()
    {
        var anim = new CharacterAnim { Generic = Flap, Name = "flap", LoopFrame = 0 };
        foreach (var a in new[] { 1f, 0.2f, -0.7f, 0.2f })
            anim.Keys.Add(Pose(125, 3, new() { [1] = V(0, 0, -FlapDegrees * a), [2] = V(0, 0, FlapDegrees * a) }));
        return anim;
    }

    // The flat wheels: the big one a turn in 24 seconds, the small one two the other way (a key a second)
    public static CharacterAnim TurnAnim()
    {
        var anim = new CharacterAnim { Generic = Turn, Name = "turn", LoopFrame = 0 };
        for (var k = 1; k <= 24; k++)
            anim.Keys.Add(Pose(1000, 3, new() { [1] = V(0, Wrap(15 * k), 0), [2] = V(0, Wrap(-30 * k), 0) }));
        return anim;
    }

    private static IEnumerable<(int Generic, CharacterAnim Anim, int Bones)> Anims() => new[]
    {
        (Run, RunAnim(), MovementParents.Length), (Swing, SwingAnim(), PendulumParents.Length), (Rest, RestAnim(), WingParents.Length),
        (Flap, FlapAnim(), WingParents.Length), (Turn, TurnAnim(), GearParents.Length),
    };

    // ---- into the game folder: the bodies, the animations and the entity -- or the one this build made already (known by its movement's bytes)
    public static int Find(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath)) return -1;
        var bodies = HqrArchive.Open(bodyPath);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        var bytes = BuildMovement(Body.Read(bodies.Read(HeaderDonor), 2).Header).Write();
        foreach (var e in Lba2EntityTable.Parse(HqrArchive.Open(ressPath).Read(44)).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == Movement) is { } first && first.Body < bodyCount && bodies.Read(first.Body).AsSpan().SequenceEqual(bytes))
                return e.Id;
        return -1;
    }

    public static Made Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) return new(new List<string> { "The clock tower's works left out: no BODY.HQR, ANIM.HQR or RESS.HQR" }, -1);
        var have = Find(gameDirectory);
        if (have >= 0) return new(new List<string> { $"The clock tower's works: entity {have} (this build's already)" }, have);
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(HeaderDonor), 2).Header;
        var table = HqrArchive.Open(ressPath).Read(44);
        (table, var entity) = WithNewEntity(table);
        var bodyBytes = File.ReadAllBytes(bodyPath);
        var bodyIndex = HqrArchive.CountEntries(bodyPath);
        var notes = new List<string>();
        foreach (var (generic, name, build) in AllBodies)
        {
            var body = build(header);
            bodyBytes = HqrWriter.AppendEntry(bodyBytes, HqrWriter.StoredEntry(body.Write()));
            table = Citadel.CitadelProps.WithBodyBox(table, entity, generic, bodyIndex, Box(generic));
            notes.Add($"{name} BODY.HQR {bodyIndex} ({body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones)");
            bodyIndex++;
        }
        File.WriteAllBytes(bodyPath, bodyBytes);
        var animIndex = HqrArchive.CountEntries(animPath);
        var anims = File.ReadAllBytes(animPath);
        foreach (var (generic, anim, bones) in Anims())
        {
            anims = HqrWriter.AppendEntry(anims, HqrWriter.StoredEntry(anim.Write(bones)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, generic, animIndex);
            notes.Add($"{anim.Name} ANIM.HQR {animIndex} ({anim.Keys.Count} keys)");
            animIndex++;
        }
        File.WriteAllBytes(animPath, anims);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return new(new List<string> { $"The clock tower's works: entity {entity}; {string.Join("; ", notes)}" }, entity);
    }

    // The entity table with a new entity at its end, no records yet (HotSpringSpirit's)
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

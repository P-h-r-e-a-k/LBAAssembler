using System.IO;
using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// (The farm's owl floor uses the game's own mechanic owls since the three-floor remake, 2026-12-08; the hens, kept for a place of their
// own, have it since 2026-12-14: the ten loose in the barley field -- FarmRoom.Field.cs, the user: "a mini-game featuring the mechanical
// chickens that we already have but aren't being used". What they burst into, and their peck: FarmAnimals.HenParts.cs.)
// The clockwork hens of the egg-laying house (the user, 2026-12-08: "an egg laying area using '375: Mechanic owl' as inspiration in place of
// hens. This NPC is mechanical so let's have it produce mechanical eggs"): an entity of their own (never the game's owl's, 262: the Francos'
// platform's own owl walks on it), its bodies hens built on the mechanic owl's own skeleton (BODY.HQR 375, 11 bones) so that the owl's
// animations, registered on the hens' entity under the owl's generic numbers, move them as they move the owl -- its idle (the key turning,
// the wings flapping open, the eyes rolling), its waddling hop of a walk, its turns and its spin when hit. Each a wind-up toy hen:
//   - a plump body of riveted plates (Lathe bands: a breastplate, the main plates, dark seams with rivets between), tilted rump up, on two
//     steel shanks from brass hip joints with a cog at each knee; three-toed steel feet (bones 5 and 6);
//   - a ribbed steel neck in a ruff of hackle plates, a round head with the owl's goggle eyes (brass cups, blue lenses, a strap round the
//     head) whose pupils roll round the lenses as the owl's do (bones 9 and 10), a beak, a serrated red comb and red wattles;
//   - wings of a riveted panel with two primary feather plates and a cog at the shoulder (bones 7 and 8: the owl's idle swings them open);
//   - a fanned tail of four plates on a geared hub (bone 4), rising from the rump;
//   - the owl's red wind-up key in its back, under the tail (bone 3: turned round its shaft by every animation).
// Three looks (generics 0-2): brass with a copper breast, copper with brass wings, steel with brass wings. Their clockwork sound is made
// here (FarmAnimals.HenSound) and put at SAMPLES.HQR's end.
internal static partial class FarmAnimals
{
    // (the game's mechanic owl: OwlEntity, OwlBody, OwlIdle -- FarmAnimals.Owl)
    // the owl's animations' generics (its entity's: 0 standing, 1 walking, 7 and 8 its turns, 5, 6 and 22 hit -- a spin with a hop)
    public const int HenStand = 0, HenWalk = 1, HenHop = 22;
    public const int HenLooks = 3;
    // the hens' clockwork sound (SAMPLES.HQR), known once InstallHen has run (FarmRoom.Install runs it before the sections' placing); -1 before
    public static int HenSample { get; private set; } = -1;

    // the owl's bones: the root, the bob, the body, the key, the tail, the left foot (+x) and the right, the left wing and the right, the
    // left eye's pupil and the right's
    private const int HenRoot = 0, HenBob = 1, HenTorsoBone = 2, HenKeyBone = 3, HenTailBone = 4, HenFootL = 5, HenFootR = 6, HenWingL = 7, HenWingR = 8,
        HenPupilL = 9, HenPupilR = 10;
    private static readonly int[] HenParents = { -1, 0, 1, 2, 2, 2, 2, 2, 2, 2, 2 };

    public static (int Entity, string Log) InstallHen(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath)) return (-1, "WARNING: the farm's clockwork hens: no BODY.HQR or RESS.HQR -- not made");
        var archive = HqrArchive.Open(bodyPath);
        var table = HqrArchive.Open(ressPath).Read(44);
        var owl = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == OwlEntity);
        if (owl is null || !owl.Anims.Any(a => a.Generic == HenStand && a.Anim == OwlIdle))
            return (-1, $"WARNING: the farm's clockwork hens: entity {OwlEntity} isn't the game's mechanic owl (standing ANIM.HQR {OwlIdle}) -- not made");
        var owlBody = Body.Read(archive.Read(OwlBody), 2);
        if (owlBody.Bones.Count != HenParents.Length) return (-1, $"WARNING: the farm's clockwork hens: BODY.HQR {OwlBody} isn't the owl's 11 bones -- not made");
        HenSample = HenSound.Install(gameDirectory);
        var bodies = Enumerable.Range(0, HenLooks).Select(k => HenBody(owlBody.Header, k).Write()).ToArray();
        var count = HqrArchive.CountEntries(bodyPath);
        foreach (var e in Lba2EntityTable.Parse(table).Entities.Where(e => e.Id > OwlEntity))
            if (e.Bodies.FirstOrDefault(b => b.Generic == 0) is { } first && first.Body < count && archive.Read(first.Body).AsSpan().SequenceEqual(bodies[0]))
                return (e.Id, $"the farm's clockwork hens: entity {e.Id} (this build's already); their sound SAMPLES.HQR {HenSample}");
        // (the owl's records but its body: its animations under their generics)
        (table, var entity) = RaceTrackCharacterCars.WithEntityLike(table, OwlEntity);
        var file = File.ReadAllBytes(bodyPath);
        for (var k = 0; k < bodies.Length; k++)
        {
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(bodies[k]));
            table = Citadel.CitadelProps.WithBodyBox(table, entity, k, count + k, HenBox);
        }
        File.WriteAllBytes(bodyPath, file);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        string? hqd = null;
        for (var k = 0; k < bodies.Length; k++)
            hqd = HqdWriter.Describe(gameDirectory, "BODY.HQR", LBAAssembler.Scenes.SceneGame.Lba2, count + k, $"Clockwork hen ({HenLookName[k]}; the Francos' farm, on the mechanic owl's bones)", hqd);
        File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")), hqd!, System.Text.Encoding.Latin1);
        return (entity, $"the farm's clockwork hens: entity {entity} (the owl's {OwlEntity} animations), BODY.HQR {count}-{count + bodies.Length - 1}; their sound SAMPLES.HQR {HenSample}");
    }

    private static readonly string[] HenLookName = { "brass, a copper breast", "copper, brass wings", "steel, brass wings" };
    // (the box the hens stand in, square: the engine never turns it with them -- and taller than the hen: Twinsen's ball leaves his hand
    // some 1,250 over the floor and flies nearly level for 2,000 before it drops, measured in the field 2026-12-14, so a box the hen's
    // own height was hit only from six or seven cells off. An aisle of three cells leaves him 806 beside a hen at a row's edge)
    private static readonly short[] HenBox = { -300, 0, -300, 300, 1330, 300 };
    // (the hens as big as they are built, times this: a toy on the owls' floor's scale is lost among the field's rows, and under the
    // ball's flight)
    private const float HenScale = 2.2f;

    // ---- the body ------------------------------------------------------------------------------------------------------------------------
    // (a hen's finishes: its main plates, its breastplate, its wings' panel and feathers, its tail's plates, its head. Each colour low enough
    // on its ramp that the light (up to 9 x its share) keeps it on the ramp)
    private sealed record HenLook(Finish Main, Finish Breast, Finish Wing, Finish Feather, Finish Feather2, Finish TailA, Finish TailB, Finish Head);
    private static readonly Finish HenRed = new(67, 0.7f), HenRedDark = new(65, 0.6f), HenBrass = new(100, 0.8f), HenBrassDark = new(103, 0.5f),
        HenSteel = new(179, 0.75f), HenSeam = new(48, 0.3f), HenLens = new(196, 0.55f), HenStrap = new(17, 0.4f), HenBeak = new(102, 0.55f);
    private static HenLook Look(int k) => k switch
    {
        1 => new(Copper, new(98, 0.8f), Brass, HenSteel, Brass, Brass, HenSteel, Copper),
        2 => new(HenSteel, Copper, Brass, Copper, Brass, Copper, Brass, HenSteel),
        _ => new(Brass, Copper, Copper, HenSteel, Copper, Copper, HenSteel, Brass),
    };

    internal static Body HenBody(byte[] header, int lookIndex)
    {
        var look = Look(lookIndex);
        var m = new CarMesh($"clockwork hen {lookIndex}", HenParents) { Limit = 1100 };
        // the skeleton's own points: the root and its bob; each bone's pivot a point of its parent
        m.P(HenRoot, Vector3.Zero);
        m.Pivot(HenBob, m.P(HenRoot, new Vector3(0, 16, 0)));
        m.Pivot(HenTorsoBone, m.P(HenBob, new Vector3(0, 49, 0)));
        var keyPivot = new Vector3(0, 205, -168);
        var tailPivot = new Vector3(0, 272, -146);
        var footL = new Vector3(48, 32, 18);
        var footR = new Vector3(-48, 32, 18);
        var wingL = new Vector3(100, 250, 50);
        var wingR = new Vector3(-100, 250, 50);
        var eyeL = new Vector3(31, 362, 214);
        var eyeR = new Vector3(-31, 362, 214);
        foreach (var (bone, at) in new[] { (HenKeyBone, keyPivot), (HenTailBone, tailPivot), (HenFootL, footL), (HenFootR, footR), (HenWingL, wingL), (HenWingR, wingR), (HenPupilL, eyeL), (HenPupilR, eyeR) })
            m.Pivot(bone, m.P(HenTorsoBone, at));

        HenParts.Clear();
        foreach (var (name, make) in new (string, Action)[]
                 {
                     ("torso", () => HenTorso(m, look)), ("head", () => HenHead(m, look)),
                     ("wings", () => { foreach (var s in new[] { 1f, -1f }) HenWing(m, s > 0 ? HenWingL : HenWingR, s, look); }),
                     ("tail", () => HenTail(m, tailPivot, look)), ("key", () => HenKey(m, keyPivot)),
                     ("legs", () => { foreach (var s in new[] { 1f, -1f }) HenLeg(m, s > 0 ? HenFootL : HenFootR, s, s > 0 ? footL : footR); }),
                     // the pupils: a dark disc a little off each lens' middle, rolled round it by the animations (as the owl's eyes roll)
                     ("pupils", () =>
                     {
                         foreach (var (bone, c, s) in new[] { (HenPupilL, eyeL, 1f), (HenPupilR, eyeR, -1f) })
                             Decal(m, bone, new Frame(c + new Vector3(0, 0, 1.5f), X, Y, Z), Round(s * 6, -6, 9, 9, 6), new Finish(48, 0), unlit: true);
                     }),
                 })
        {
            var before = m.Count;
            make();
            HenParts.Add((name, m.Count - before));
        }
        m.ScaleAll(HenScale);
        try { return m.ToBody(header); }
        catch (InvalidDataException e) { throw new InvalidDataException($"clockwork hen: {m.Count} points ({string.Join(", ", HenParts.Select(p => $"{p.Part} {p.Points}"))}) -- {e.Message}"); }
    }
    // (how many points each part of a hen took, the last one built)
    internal static readonly List<(string Part, int Points)> HenParts = new();

    // the body's plates: a lathe along its length from the breast to the rump, tilted rump up; seams with rivets; the ruff, the neck
    private static readonly Vector3 HenBreast = new(0, 172, 150);
    private static readonly Vector3 HenAxis = Vector3.Normalize(new Vector3(0, 0.3f, -1));
    private static void HenTorso(CarMesh m, HenLook look)
    {
        var up = Vector3.Normalize(Vector3.Cross(X, HenAxis));
        if (up.Y < 0) up = -up;
        var v = up * 1.05f;   // (the body's height a little more than its width)
        (float R, float Y)[] profile =
        {
            (0, 0), (50, 8), (80, 30), (98, 62), (100, 68), (108, 105), (109, 150), (103, 190), (101, 196), (88, 238), (66, 278), (42, 306), (0, 328),
        };
        Finish Band(int k) => k switch { <= 2 => look.Breast, 3 or 7 => HenSeam, 11 => look.Breast, _ => look.Main };
        Lathe(m, HenTorsoBone, HenBreast, HenAxis, X, v, profile, 10, Band, 0.5f);
        // rivets along the two seams, over the top half
        foreach (var (t, r) in new[] { (65f, 99f), (193f, 102f) })
            for (var j = 1; j <= 3; j++)
            {
                var a = j * MathF.PI / 4;
                var dir = X * MathF.Cos(a) + up * MathF.Sin(a);
                Rivet(m, HenTorsoBone, HenBreast + HenAxis * t + X * MathF.Cos(a) * r + v * MathF.Sin(a) * r, dir, 10, HenBrass, 3);
            }
        // the ruff of hackle plates round the neck's foot (over the breast and shoulders, not the back), alternating; each folded along its
        // middle (two faces catching the light apart) under a little top face
        var neckFoot = new Vector3(0, 268, 112);
        for (var k = 0; k < 5; k++)
        {
            var a = (-100 + k * 50) * MathF.PI / 180;
            var outDir = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
            var side = new Vector3(MathF.Cos(a), 0, -MathF.Sin(a));
            var top = neckFoot + Y * 40 + outDir * 30;
            var tip = neckFoot - Y * 22 + outDir * 82;
            var ridge = neckFoot + Y * 12 + outDir * 66;
            var f = k % 2 == 0 ? look.Breast : look.Main;
            m.Light = f.Light;
            int l = m.P(HenTorsoBone, top + side * 26), r = m.P(HenTorsoBone, top - side * 26), g = m.P(HenTorsoBone, ridge), t = m.P(HenTorsoBone, tip);
            m.Out(new[] { l, g, t }, f.Colour, neckFoot);
            m.Out(new[] { r, g, t }, f.Colour, neckFoot);
            m.In(new[] { l, r, g }, f.Colour, ridge + Y * 1000 + outDir * 400);
        }
        // the neck: steel rings up to the head, two of them brass
        var neckAxis = Vector3.Normalize(new Vector3(0, 1, 0.35f));
        Lathe(m, HenTorsoBone, neckFoot, neckAxis, X, Vector3.Normalize(Vector3.Cross(X, neckAxis)),
            new[] { (40f, 0f), (44f, 20f), (44f, 30f), (36f, 34f), (34f, 80f) }, 7,
            k => k == 1 ? HenBrass : HenSteel);
    }

    // the head: round, its goggle eyes (brass cups, blue lenses, a dark strap round the head), its beak, its comb and its wattles
    private static void HenHead(CarMesh m, HenLook look)
    {
        var c = new Vector3(0, 352, 142);
        // (an egg of a head, a little deeper than wide: a lathe round y; its band at the goggles' height the strap)
        Lathe(m, HenTorsoBone, c - Y * 56, Y, X * 58, Z * 62,
            new[] { (0f, 0f), (0.7f, 10f), (1f, 46f), (1f, 64f), (0.8f, 86f), (0.45f, 104f), (0f, 112f) }, 9,
            k => k == 2 ? HenStrap : look.Head);
        // the goggles: a brass cup each, its rim's lip, the lens
        foreach (var s in new[] { 1f, -1f })
            Lathe(m, HenTorsoBone, new Vector3(s * 31, 362, 188), Z, X, Y, new[] { (25f, 0f), (28f, 8f), (28f, 20f), (21f, 25f), (0f, 26f) }, 7,
                k => k >= 3 ? HenLens : k == 2 ? HenBrassDark : HenBrass);
        // the beak: a four-sided horn, its ridge on top, pointing forward and a little down, under and between the goggles
        var beakAxis = Vector3.Normalize(new Vector3(0, -0.32f, 1));
        var beakUp = Vector3.Normalize(Vector3.Cross(beakAxis, X));
        if (beakUp.Y < 0) beakUp = -beakUp;
        Lathe(m, HenTorsoBone, new Vector3(0, 334, 192), beakAxis, X * 0.85f, beakUp, new[] { (0f, -4f), (21f, 0f), (18f, 16f), (9f, 36f), (0f, 50f) }, 4, _ => HenBeak);
        // the wattles under it, red lobes
        foreach (var s in new[] { 1f, -1f }) Orb(m, HenTorsoBone, new Vector3(s * 11, 300, 200), 15, HenRed, 5, 3, 1.5f);
        // the comb: a red metal crest along the head's top -- its base, three teeth over it (each a bevelled plate of its own; a its -z)
        var side = new Frame(new Vector3(8, 0, 0), -Z, Y, X);
        Plate(m, HenTorsoBone, side, new (float, float)[] { (-98, 398), (-190, 398), (-192, 426), (-100, 430) }, 14, 14, HenRed, HenRedDark, back: true);
        foreach (var (z0, z1, zt, yt) in new[] { (-188f, -156f, -180f, 462f), (-160f, -128f, -146f, 476f), (-132f, -102f, -112f, 462f) })
            Plate(m, HenTorsoBone, side, new (float, float)[] { (z0, 424), (z1, 424), (zt, yt) }, 16, 0, HenRed, HenRedDark, back: true);
    }

    // A wing (s +1 the left, at +x; -1 the right): a riveted panel lying along the body's side, two primary feather plates along its lower
    // back edge, a cog at the shoulder -- on its own bone, its pivot at the shoulder (the owl's idle swings it open a quarter turn)
    private static void HenWing(CarMesh m, int bone, float s, HenLook look)
    {
        // (the panel's plane: along the body's side, closing in towards the rump; a across it backwards, b up)
        var back = Vector3.Normalize(new Vector3(-0.17f * s, 0, -1));
        var f = new Frame(new Vector3(s * 108, 0, 0), back, Y, Vector3.Normalize(new Vector3(s, 0.12f, -0.17f)));
        // (the primaries first, under the coverts: three long plates stacked down the wing, alternating, their tips fanning a little)
        for (var k = 2; k >= 0; k--)
        {
            float b0 = 232 - 16 * k, b1 = 222 - 10 * k, a1 = 196 + 10 * k;
            Plate(m, bone, f.Up(-4 + 3 * k), new (float, float)[] { (20, b0 + 14), (a1 - 40, b1 + 16), (a1, b1 + 4), (a1 - 10, b1 - 10), (a1 - 60, b1 - 14), (20, b0 - 14) }, 6, 6,
                k == 1 ? look.Feather2 : look.Feather, back: true);
        }
        // the coverts' panel over them at the shoulder, its rivets, the shoulder's cog
        Plate(m, bone, f.Up(6), new (float, float)[] { (-74, 236), (-52, 262), (-4, 274), (62, 266), (112, 242), (96, 208), (36, 190), (-34, 190), (-68, 208) }, 10, 10, look.Wing, back: true);
        Cog(m, bone, f.Up(7.5f), -30, 238, 24, 5, 0, HenBrass);
        foreach (var (a, b) in new[] { (30f, 258f), (80f, 244f) }) Rivet(m, bone, f.At(a, b, 7), f.N, 9, HenBrass, 3);
    }

    // the tail: four plates fanned up and back from a hub on the rump, a cog each side of it
    private static void HenTail(CarMesh m, Vector3 pivot, HenLook look)
    {
        var plates = new[] { (28f, -12f), (46f, 10f), (64f, -6f), (82f, 6f) };
        for (var k = 0; k < plates.Length; k++)
        {
            var (deg, x) = plates[k];
            var a = deg * MathF.PI / 180;
            var along = new Vector3(0, MathF.Sin(a), -MathF.Cos(a));
            var across = Vector3.Normalize(Vector3.Cross(X, along));
            var f = new Frame(pivot + X * (x + 5), along, across, X);
            Plate(m, HenTailBone, f, new (float, float)[] { (10, -12), (130, -26), (176, -16), (182, 8), (150, 26), (10, 12) }, 8, 8,
                k % 2 == 0 ? look.TailA : look.TailB, back: true);
        }
        Lathe(m, HenTailBone, pivot - X * 22, X, Y, Z, new[] { (0f, 0f), (24f, 0f), (24f, 44f), (0f, 44f) }, 6, _ => HenBrassDark);
        foreach (var s in new[] { 1f, -1f })
        {
            var f = s > 0 ? new Frame(pivot + X * 23, -Z, Y, X) : new Frame(pivot - X * 23, Z, Y, -X);
            Cog(m, HenTailBone, f, 0, 0, 32, 5, 0, HenBrass);
        }
    }

    // the wind-up key: a brass collar in the rump, a steel shaft back, the red bow (two lobes, up and down) on a brass boss -- turned round
    // the shaft by the animations
    private static void HenKey(CarMesh m, Vector3 pivot)
    {
        Lathe(m, HenKeyBone, pivot + Z * 14, -Z, X, Y, new[] { (0f, 0f), (20f, 0f), (20f, 12f), (9f, 18f), (9f, 70f), (0f, 72f) }, 6, k => k < 3 ? HenBrass : HenSteel);
        var bow = new Frame(pivot - Z * 66, -X, Y, -Z);
        foreach (var s in new[] { 1f, -1f })
            Plate(m, HenKeyBone, bow, new (float, float)[] { (-10, s * 12), (10, s * 12), (30, s * 52), (24, s * 72), (0, s * 78), (-24, s * 72), (-30, s * 52) }, 10, 10, HenRed, HenRedDark, back: true);
        Orb(m, HenKeyBone, pivot - Z * 72, 15, HenBrass, 6, 3, 1, Z);
    }

    // a leg (s +1 the left): the steel shank from the hip down to the ankle with a cog at its knee (on the body), the foot on its own bone --
    // the ankle's ball, three toes forward and one back, steel
    private static void HenLeg(CarMesh m, int bone, float s, Vector3 ankle)
    {
        Rod(m, HenTorsoBone, new Vector3(s * 50, 108, 6), ankle + Y * 4, 11, HenSteel, 5);
        Cog(m, HenTorsoBone, new Frame(new Vector3(s * 61, 0, 0), s > 0 ? -Z : Z, Y, X * s), s > 0 ? -6 : 6, 70, 18, 4, 0, HenBrass);
        Orb(m, bone, ankle, 14, HenBrass, 6, 3);
        var heel = ankle + new Vector3(0, -22, 6);
        foreach (var (dx, dz) in new[] { (-30f, 70f), (0f, 82f), (30f, 70f), (0f, -46f) })
            HenToe(m, bone, heel, new Vector3(ankle.X + dx * s, 3, ankle.Z + dz));
    }

    // a toe: a three-sided steel bar from the heel to its tip, its ridge on top, tapering
    private static void HenToe(CarMesh m, int bone, Vector3 a, Vector3 b)
    {
        var d = Vector3.Normalize(b - a);
        var side = Vector3.Normalize(Vector3.Cross(Y, d));
        var up = Vector3.Cross(d, side);
        if (up.Y < 0) up = -up;
        m.Light = HenSteel.Light;
        var mid = (a + b) / 2 - up * 6;
        int a0 = m.P(bone, a + side * 9 - up * 4), a1 = m.P(bone, a - side * 9 - up * 4), a2 = m.P(bone, a + up * 8);
        int b0 = m.P(bone, b + side * 4 - up * 2), b1 = m.P(bone, b - side * 4 - up * 2), b2 = m.P(bone, b + up * 3);
        m.Out(new[] { a0, b0, b2, a2 }, HenSteel.Colour, mid);
        m.Out(new[] { a1, a2, b2, b1 }, HenSteel.Colour, mid);
        m.Out(new[] { b0, b1, b2 }, HenSteel.Colour, a);
    }
}

// The clockwork hens' sound, played when Twinsen presses Action by one (FarmRoom.Hens): made here as the hotel lift's tune is
// (HotelLiftSounds) and put at SAMPLES.HQR's end -- where it is already, that one. 8-bit mono WAV at 22,050 Hz, as the game's own:
//   - a ratchet's clicks speeding up as a spring is wound -- each a tick through a steel part's ringing (three high partials, a low tock);
//   - under them the whirr of a gear train, its pitch rising, its teeth's buzz;
//   - then a tin hen's "bok, bok, ba-GAWK": a squeezed reed's buzz, its pitch falling on each bok and rising on the gawk, rung like tin.
internal static partial class FarmAnimals
{
    internal static class HenSound
    {
        private const int Rate = 22050;
        public const double Seconds = 1.25;

        public static int Install(string gameDirectory) => Put(gameDirectory, Make());
        public static int InstallPeck(string gameDirectory) => Put(gameDirectory, MakePeck());

        // a peck at the barley: two taps of a tin beak, a rustle of straw under them
        public static byte[] MakePeck()
        {
            var n = (int)(Rate * 0.3);
            var s = new double[n];
            uint seed = 777;
            double Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / (double)(1 << 24) * 2 - 1; }
            foreach (var (start, level) in new[] { (0.005, 1.0), (0.125, 0.8) })
            {
                var i0 = (int)(start * Rate);
                for (var i = 0; i < (int)(0.09 * Rate) && i0 + i < n; i++)
                {
                    var t = i / (double)Rate;
                    var v = 0.6 * Math.Sin(2 * Math.PI * 1750 * t) * Math.Exp(-t / 0.012) + 0.4 * Math.Sin(2 * Math.PI * 3300 * t + 1) * Math.Exp(-t / 0.007)
                          + 0.5 * Math.Sin(2 * Math.PI * 420 * t) * Math.Exp(-t / 0.02) + 0.35 * Noise() * Math.Exp(-t / 0.03);
                    s[i0 + i] += level * v;
                }
            }
            var peak = s.Max(Math.Abs);
            var pcm = s.Select(v => (byte)Math.Round(128 + Math.Clamp(v * 0.7 / peak, -1, 1) * 127)).ToArray();
            var wav = new MemoryStream();
            var w = new BinaryWriter(wav);
            w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
            w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate); w.Write((short)1); w.Write((short)8);
            w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
            return wav.ToArray();
        }

        public static byte[] Make()
        {
            var n = (int)(Rate * Seconds);
            var s = new double[n];
            // (a little noise, the same every build)
            uint seed = 12345;
            double Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / (double)(1 << 24) * 2 - 1; }
            // the ratchet: ten clicks, 70 ms apart speeding to 42
            var at = 0.01;
            for (var k = 0; k < 10; k++)
            {
                var level = k % 2 == 0 ? 0.9 : 0.75;
                var i0 = (int)(at * Rate);
                for (var i = 0; i < (int)(0.05 * Rate) && i0 + i < n; i++)
                {
                    var t = i / (double)Rate;
                    var v = 0.55 * Math.Sin(2 * Math.PI * 2350 * t) * Math.Exp(-t / 0.008)
                          + 0.35 * Math.Sin(2 * Math.PI * 4100 * t + 1) * Math.Exp(-t / 0.005)
                          + 0.25 * Math.Sin(2 * Math.PI * 6200 * t + 2) * Math.Exp(-t / 0.003)
                          + 0.45 * Math.Sin(2 * Math.PI * 650 * t) * Math.Exp(-t / 0.012);
                    if (t < 0.0015) v += 0.8 * Noise();
                    s[i0 + i] += level * v;
                }
                at += 0.070 - 0.028 * k / 9.0;
            }
            // the gear train's whirr under them: a buzz rising 90 to 160 Hz, its teeth's flutter
            double phase = 0;
            for (var i = 0; i < (int)(0.58 * Rate); i++)
            {
                var t = i / (double)Rate;
                var f = 90 + 70 * t / 0.58;
                phase += f / Rate;
                // (a sawtooth of its harmonics under 9 kHz alone: a plain ramp's higher ones fold back down at this rate, as tones of no key)
                var saw = 0.0;
                for (var k = 1; k * f < 9000; k++) saw -= Math.Sin(2 * Math.PI * k * phase) / k;
                saw *= 2 / Math.PI;
                var env = Math.Min(1, t / 0.04) * Math.Min(1, (0.58 - t) / 0.08);
                s[i] += 0.16 * env * saw * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 36 * t));
            }
            // the tin hen: bok (0.64 s), bok (0.79 s), ba (0.95 s) GAWK (1.02 s)
            void Squawk(double start, double length, double f0, double f1, double level)
            {
                var i0 = (int)(start * Rate);
                double ph = 0;
                for (var i = 0; i < (int)(length * Rate) && i0 + i < n; i++)
                {
                    var t = i / (double)Rate;
                    var u = t / length;
                    var f = f0 + (f1 - f0) * u + 12 * Math.Sin(2 * Math.PI * 9 * t);
                    ph += f / Rate;
                    // (the reed's pulse -- three tenths of each turn open -- of its harmonics under 9 kHz alone, as the whirr's)
                    var pulse = 0.0;
                    for (var k = 1; k * f < 9000; k++) pulse += Math.Sin(Math.PI * k * 0.3) / k * Math.Cos(2 * Math.PI * k * (ph - 0.15));
                    pulse *= 1.43 * 2 / Math.PI;
                    // (its buzz through a tin box: the reed's harmonics round 1.2 kHz lifted, rung by a tin's 1.7 kHz)
                    var formant = Math.Sin(2 * Math.PI * 1200 * t) * 0.35;
                    var env = Math.Min(1, t / 0.006) * Math.Pow(1 - u, 0.6);
                    s[i0 + i] += level * env * (pulse * 0.6 + formant * pulse) * (1 + 0.3 * Math.Sin(2 * Math.PI * 1700 * t));
                }
            }
            Squawk(0.64, 0.085, 480, 380, 0.8);
            Squawk(0.79, 0.085, 470, 370, 0.8);
            Squawk(0.95, 0.06, 420, 400, 0.65);
            Squawk(1.02, 0.2, 600, 700, 1.0);
            // (2026-12-13, measured -- the user: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add", the hen's sound made ready for when she
            // has a place: its loudest tenth of a second was at -19.1 dB of full scale, among the quieter fifth of the game's samples
            // (their median -12.2), because the ratchet's clicks -- a thousandth of a second each -- were its peaks and her voice no
            // louder than they; and the whirr's ramp and the reed's pulse were plain steps, their harmonics over 11 kHz folded back.
            // So: her voice over the clicks, the clicks' spikes held down (a soft limit) and the whole at -11.3 dB, by the game's own
            // middle; the two waves of their harmonics under 9 kHz alone.)
            var peak = s.Max(Math.Abs);
            for (var i = 0; i < n; i++) s[i] = Math.Tanh(1.7 * s[i] / peak);
            peak = s.Max(Math.Abs);
            for (var i = 0; i < n; i++) s[i] *= 0.85 / peak;
            var pcm = s.Select(v => (byte)Math.Round(128 + Math.Clamp(v, -1, 1) * 127)).ToArray();
            var wav = new MemoryStream();
            var w = new BinaryWriter(wav);
            w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
            w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate); w.Write((short)1); w.Write((short)8);
            w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
            return wav.ToArray();
        }

        // SAMPLES.HQR's number for `bytes`: one of its last entries already it, else appended
        private static int Put(string gameDirectory, byte[] bytes)
        {
            var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
            if (!File.Exists(path)) return -1;
            var count = HqrArchive.CountEntries(path);
            var samples = HqrArchive.Open(path);
            for (var k = Math.Max(0, count - 128); k < count; k++)
                if (samples.IsValid(k) && samples.Read(k).AsSpan().SequenceEqual(bytes)) return k;
            HqrWriter.AppendToFile(path, bytes);
            return count;
        }
    }
}

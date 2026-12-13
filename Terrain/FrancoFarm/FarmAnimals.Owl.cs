using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's layers (the user, 2026-12-08: "I like the mechanical chicken model, but I asked you to use the mechanical owls that alraedy
// existed in-game to produce the mechanical eggs"): the game's own mechanic owl (BODY.HQR 375, as the Francos' platform's owl, entity 262, is)
// on an entity of the farm's own -- never 262 itself, the platform's owl walks on it. Its records are the owl's (its idle: the key turning,
// the wings flapping open, the eyes rolling; its walk, its turns, its spin when hit), its body 0 the owl's own body, and more of its own:
//   - bodies on the owl's eleven bones, the owl in each as the game has it (read from BODY.HQR 375 as the build finds it, so the owl's own
//     animations move it) with what's round it on the root bone: the owl sat in a nest cubby -- a woven nest round its feet, the cubby's
//     front sill and posts, its rubber curtain strips gathered aside (OwlInNest; with two new eggs in the gutter, OwlInNestEggs) -- drawn
//     as one body so the nest's rim and the cubby's front hide the owl's feet as they should (a nest bank of the floor's is drawn into the
//     background, which hides no actor); the spare owl on the repair stand with its chest plate off, its works showing (OwlOpened); and the
//     brooder, a ring of owlets (the owl's body small) under a heat lamp (OwlBrood);
//   - animations made here on the owl's bones (OwlAnims): sat in the nest, laying (a squat and a shudder, the wings half open, the key
//     whirring), being wound (the key turned a quarter at a time, each turn a jolt), pecking at a pan, sipping at an oil nipple, dozing on a
//     perch, a flutter when Twinsen presses Action by one, dust-bathing in iron filings;
//   - its sound (OwlSound): a spring's ratchet, the gears' whirr and a tin hoot.
internal static partial class FarmAnimals
{
    public const int OwlEntity = 262, OwlBody = 375, OwlIdle = 1668;
    // the farm owl's bodies (generics)
    public const int Owl = 0, OwlInNest = 1, OwlInNestEggs = 2, OwlOpened = 3, OwlBrood = 4;
    // its animations: the game owl's (0 standing, 1 walking, 7 and 8 its turns, 5, 6 and 22 hit -- a spin with a hop) and the farm's own
    public const int OwlStand = 0, OwlWalk = 1, OwlSpin = 22,
        OwlSit = 40, OwlLay = 41, OwlWound = 42, OwlPeck = 43, OwlSip = 44, OwlDoze = 45, OwlFlutter = 46, OwlBathe = 47;
    // the owls' sound (SAMPLES.HQR), known once InstallOwl has run (FarmRoom.Install runs it before the floors' placing); -1 before
    public static int OwlSample { get; private set; } = -1;

    // the owl's bones: the root, the bob (a shift), the body, the key, the tail, the left foot (+x) and the right, the left wing and the right,
    // the left eye's pupil and the right's
    private static readonly int[] OwlParents = { -1, 0, 1, 2, 2, 2, 2, 2, 2, 2, 2 };
    private const int OwlTorso = 2;

    // the boxes: the owl standing (square: never turned with it); a nest cubby's owl (the cubby, out of anyone's way: the bank's plinth); the
    // repair stand's; the brooder's ring
    private static readonly short[] OwlBox = { -150, 0, -150, 150, 470, 150 };
    private static readonly short[] NestOwlBox = { -260, -40, -280, 260, 560, 300 };
    private static readonly short[] OpenedBox = { -260, 0, -260, 260, 760, 260 };
    private static readonly short[] BroodBox = { -820, 0, -820, 820, 600, 820 };

    public static (int Entity, string Log) InstallOwl(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath) || !File.Exists(animPath)) return (-1, "WARNING: the farm's owls: no BODY.HQR, RESS.HQR or ANIM.HQR -- not made");
        var archive = HqrArchive.Open(bodyPath);
        var table = HqrArchive.Open(ressPath).Read(44);
        var owl = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == OwlEntity);
        if (owl is null || !owl.Anims.Any(a => a.Generic == OwlStand && a.Anim == OwlIdle))
            return (-1, $"WARNING: the farm's owls: entity {OwlEntity} isn't the game's mechanic owl (standing ANIM.HQR {OwlIdle}) -- not made");
        var owlBody = Body.Read(archive.Read(OwlBody), 2);
        if (owlBody.Bones.Count != OwlParents.Length) return (-1, $"WARNING: the farm's owls: BODY.HQR {OwlBody} isn't the owl's 11 bones -- not made");
        OwlSample = OwlSound.Install(gameDirectory);
        var bodies = new (int Generic, string Name, byte[] Bytes, short[] Box)[]
        {
            (OwlInNest, "the mechanic owl sat in a nest cubby", OwlNested(owlBody, eggs: false).Write(), NestOwlBox),
            (OwlInNestEggs, "the mechanic owl sat in a nest cubby, two eggs laid", OwlNested(owlBody, eggs: true).Write(), NestOwlBox),
            (OwlOpened, "the spare mechanic owl on the repair stand, opened up", OwlOnStand(owlBody).Write(), OpenedBox),
            (OwlBrood, "the brooder: a ring of mechanic owlets under a heat lamp", OwlBrooder(owlBody).Write(), BroodBox),
        };
        var anims = OwlAnims().ToArray();
        var count = HqrArchive.CountEntries(bodyPath);
        // (this build's already: an entity after the owl's whose body OwlInNest is these bytes)
        foreach (var e in Lba2EntityTable.Parse(table).Entities.Where(e => e.Id > OwlEntity))
            if (e.Bodies.FirstOrDefault(b => b.Generic == OwlInNest) is { } nest && nest.Body < count && archive.Read(nest.Body).AsSpan().SequenceEqual(bodies[0].Bytes))
                return (e.Id, $"the farm's owls: entity {e.Id} (this build's already); their sound SAMPLES.HQR {OwlSample}");
        // (the owl's records but its body: its animations under their generics; its own body as body 0)
        (table, var entity) = RaceTrackCharacterCars.WithEntityLike(table, OwlEntity);
        table = Citadel.CitadelProps.WithBodyBox(table, entity, Owl, OwlBody, OwlBox);
        var file = File.ReadAllBytes(bodyPath);
        for (var k = 0; k < bodies.Length; k++)
        {
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(bodies[k].Bytes));
            table = Citadel.CitadelProps.WithBodyBox(table, entity, bodies[k].Generic, count + k, bodies[k].Box);
        }
        File.WriteAllBytes(bodyPath, file);
        var animAt = HqrArchive.CountEntries(animPath);
        var animFile = File.ReadAllBytes(animPath);
        for (var k = 0; k < anims.Length; k++)
        {
            animFile = HqrWriter.AppendEntry(animFile, HqrWriter.StoredEntry(anims[k].Write(OwlParents.Length)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, anims[k].Generic, animAt + k);
        }
        File.WriteAllBytes(animPath, animFile);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        string? hqd = null;
        for (var k = 0; k < bodies.Length; k++)
            hqd = HqdWriter.Describe(gameDirectory, "BODY.HQR", LBAAssembler.Scenes.SceneGame.Lba2, count + k, $"{bodies[k].Name} (the Francos' farm)", hqd);
        File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")), hqd!, System.Text.Encoding.Latin1);
        return (entity, $"the farm's owls: entity {entity} (the game's mechanic owl, BODY.HQR {OwlBody}, its animations), its bodies BODY.HQR {count}-{count + bodies.Length - 1}, " +
                        $"its animations ANIM.HQR {animAt}-{animAt + anims.Length - 1} ({string.Join(", ", anims.Select(a => $"{a.Generic} {a.Name}"))}); their sound SAMPLES.HQR {OwlSample}");
    }

    // ---- the bodies --------------------------------------------------------------------------------------------------------------------------

    // The owl's body with more on its root bone: `extra`'s points put after the root's own two (so every bone's points, pivots and polygons
    // after them move along), its polygons, lines and spheres with them. The owl's own polygons keep their colours; the body is written lit.
    private static Body WithRoot(Body owl, Body extra)
    {
        int rootCount = owl.Bones[0].Count, n = extra.Vertices.Count;
        int Map(int p) => p < rootCount ? p : p + n;
        var body = new Body { Game = 2, Lit = true, Header = (byte[])owl.Header.Clone(), LimitOverride = 1100, Textures = owl.Textures };
        body.Vertices.AddRange(owl.Vertices.Take(rootCount));
        body.Vertices.AddRange(extra.Vertices);
        body.Vertices.AddRange(owl.Vertices.Skip(rootCount));
        for (var b = 0; b < owl.Bones.Count; b++)
        {
            var bone = owl.Bones[b];
            body.Bones.Add(b == 0 ? bone with { Count = rootCount + n } : bone with { Start = bone.Start + n, Pivot = Map(bone.Pivot) });
        }
        body.Faces.AddRange(owl.Faces.Select(f => f with { Points = f.Points.Select(Map).ToArray() }));
        body.Faces.AddRange(extra.Faces.Select(f => f with { Points = f.Points.Select(p => p + rootCount).ToArray() }));
        body.Lines.AddRange(owl.Lines.Select(l => new BodyLine(Map(l.A), Map(l.B), l.Colour)));
        body.Lines.AddRange(extra.Lines.Select(l => new BodyLine(l.A + rootCount, l.B + rootCount, l.Colour)));
        body.Spheres.AddRange(owl.Spheres.Select(s => new BodySphere(Map(s.Point), s.Radius, s.Colour)));
        body.Spheres.AddRange(extra.Spheres.Select(s => new BodySphere(s.Point + rootCount, s.Radius, s.Colour)));
        if (owl.LightScale is not null || extra.LightScale is not null)
        {
            var ownScale = owl.LightScale ?? Enumerable.Repeat(1f, owl.Vertices.Count).ToArray();
            var extraScale = extra.LightScale ?? Enumerable.Repeat(1f, n).ToArray();
            body.LightScale = ownScale.Take(rootCount).Concat(extraScale).Concat(ownScale.Skip(rootCount)).ToArray();
        }
        body.Validate();
        return body;
    }

    // a body of one bone (what goes round the owl), its header the owl's
    private static Body Root(Body owl, string name, Action<CarMesh> make)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        make(m);
        return m.ToBody(owl.Header);
    }

    // the owl as it stands at rest, each point where the game draws it (its bones' shifts added up): for copies of it in a still body
    private static (Vector3[] World, List<Face> Faces) OwlAtRest(Body owl) => (owl.World(), owl.Faces);

    // (the nest's finishes: wicker (the earth browns), its darker weave, the cubby's steel (the slates), its brass, the curtains' red rubber)
    private static readonly Finish Wicker = new(1 * 16 + 4, 1f), WickerDark = new(1 * 16 + 2, 0.95f), WickerLight = new(1 * 16 + 5, 0.95f),
        CubbySteel = new(11 * 16 + 3, 0.95f), CubbySteelDark = new(11 * 16 + 1, 0.9f), NestBrass = new(6 * 16 + 4, 1f), CurtainRed = new(4 * 16 + 3, 0.95f),
        CurtainDark = new(4 * 16 + 1, 0.9f), Shavings = new(6 * 16 + 3, 0.9f);

    // The owl sat in its nest cubby (the floor's nest banks' cubbies: FarmProps.NestPitch across, the owl's root NestFloorUp over the
    // cubby's floor and NestFront behind its front): the woven nest round its feet (its rim hides them), the cubby's front sill with a
    // brass number plate, the two dividers' front posts, the curtain rail and the rubber strips gathered aside each side; `eggs`: two new
    // eggs rolled out into the gutter before it
    private static Body OwlNested(Body owl, bool eggs) => WithRoot(owl, Root(owl, eggs ? "a nest owl, eggs laid" : "a nest owl", m =>
    {
        const float half = FarmProps.NestPitch / 2f, front = FarmProps.NestFront, floor = -FarmProps.NestFloorUp, top = FarmProps.NestHeight - FarmProps.NestFloorUp;
        // the nest: a bowl of wicker round the owl's feet, a little wider than deep, its rim up to the owl's knees; shavings inside
        Lathe(m, 0, new Vector3(0, floor, 20), Y, X * 1.1f, Z * 0.95f,
            new[] { (150f, 0f), (206f, 34f), (220f, 92f), (204f, 158f), (176f, 166f), (140f, 118f), (80f, 68f), (0f, 58f) }, 12,
            k => k switch { 0 => WickerDark, 1 => Wicker, 2 => WickerLight, 3 => NestBrass with { Colour = 1 * 16 + 5 }, 4 => WickerDark, _ => Shavings }, 0.5f);
        // a band of darker weave round its middle
        Lathe(m, 0, new Vector3(0, floor, 20), Y, X * 1.1f, Z * 0.95f, new[] { (222f, 70f), (228f, 84f), (222f, 98f) }, 12, _ => WickerDark, 0.5f);
        // the cubby's front sill: a steel board, its top edge chamfered, a brass number plate on it
        Block(m, new Vector3(-half + 14, floor - 40, front - 46), new Vector3(half - 14, floor + 70, front), CubbySteel, Sides.Top | Sides.Front, chamfer: 18);
        Plate(m, 0, new Frame(new Vector3(0, floor + 16, front + 1), X, Y, Z), new (float, float)[] { (-56, -22), (56, -22), (56, 22), (-56, 22) }, 6, 4, NestBrass);
        foreach (var x in new[] { -24f, 0f, 24f }) Decal(m, 0, new Frame(new Vector3(0, floor + 16, front + 2), X, Y, Z), new (float, float)[] { (x - 5, -12), (x + 5, -12), (x + 5, 12), (x - 5, 12) }, new Finish(3 * 16 + 1, 0.3f));
        // the dividers' fronts: a bevelled steel post each side, from the sill's foot to the shelf over
        foreach (var s in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(s * half, (floor - 40 + top) / 2, front - 40), new Vector3(30, top - floor + 40, 80), 8, CubbySteelDark);
        // the curtain rail along the cubby's top, its strips gathered aside: two each side, each a bevelled rubber strip hanging in a curve
        Rod(m, 0, new Vector3(-half + 16, top - 30, front - 24), new Vector3(half - 16, top - 30, front - 24), 9, NestBrass, 6, false);
        foreach (var s in new[] { -1f, 1f })
            for (var j = 0; j < 2; j++)
            {
                float x0 = s * (half - 30 - j * 44), drop = 300 + j * 60;
                var f = new Frame(new Vector3(x0, top - 30, front - 16 + j * 6), -X * s, -Y, Z);
                Plate(m, 0, f, new (float, float)[] { (-18, 0), (20, 0), (30 + j * 8, drop * 0.55f), (14 + j * 8, drop), (-8 + j * 8, drop), (-14, drop * 0.5f) }, 9, 3, j == 0 ? CurtainRed : CurtainDark);
            }
        if (!eggs) return;
        // two eggs rolled out into the gutter before the sill
        Egg(m, 0, new Vector3(-90, floor, front + 52), Vector3.Normalize(new Vector3(1, 0.1f, 0.15f)), 140, 50, EggLooks[1], 0);
        Egg(m, 0, new Vector3(60, floor, front + 58), Vector3.Normalize(new Vector3(1, 0.05f, -0.25f)), 140, 50, EggLooks[2], 0);
    }));

    // The spare owl on the repair stand (OwlOpened): the owl on a turned brass stand, its belly plate off -- the dark of its inside, a coiled
    // mainspring, three gears and an escapement wheel in it -- the plate on the bench at its foot, a spanner by it
    private static Body OwlOnStand(Body owl)
    {
        // (the owl lifted onto the stand: every bone's points up by the stand's height -- the root's shift is the bob's pivot's)
        const float lift = 300;
        var raised = new Body { Game = 2, Lit = true, Header = owl.Header, LimitOverride = owl.LimitOverride, Textures = owl.Textures, LightScale = owl.LightScale };
        var world = owl.World().Select(v => v + new Vector3(0, lift, 0)).ToArray();
        raised.Vertices.AddRange(owl.Vertices);
        raised.Bones.AddRange(owl.Bones);
        raised.SetWorld(world);
        // (the root's own points stay on the floor: the stand stands there; the bob's pivot is the root's second point, lifted)
        raised.Vertices[0] = Vector3.Zero;
        // its belly plate off: the body's polygons low on its front left out
        var torso = owl.Bones[OwlTorso];
        bool Belly(Face f) => f.Points.All(p => p >= torso.Start && p < torso.Start + torso.Count) &&
                              f.Points.Average(p => world[p].Y) < lift + 300 && f.Points.Average(p => world[p].Z) > 70;
        raised.Faces.AddRange(owl.Faces.Where(f => !Belly(f)));
        raised.Lines.AddRange(owl.Lines);
        raised.Spheres.AddRange(owl.Spheres);
        return WithRoot(raised, Root(owl, "the owl's repair stand", m =>
        {
            // the stand: a cast foot, a turned brass column, a clamp ring the owl stands in
            HotelKit.Turned(m, Vector3.Zero, new[] { (190f, 0f), (190f, 26f), (150f, 44f), (70f, 70f), (54f, 110f), (60f, 150f), (46f, 170f), (46f, lift - 60), (70f, lift - 40), (150f, lift - 20), (156f, lift), (0f, lift) }, 10,
                new Finish(3 * 16 + 2, 0.9f));
            HotelKit.Lathe(m, new Vector3(0, lift - 20, 0), Y, X, Z, new[] { (176f, 0f), (184f, 14f), (184f, 46f), (176f, 60f) }, 12, k => k == 1 ? NestBrass : Brass);
            // the dark inside the opened belly, and its works: the mainspring's coil, gears, the escapement wheel
            HotelKit.Face(m, new Finish(3 * 16 + 0, 0.2f), Z, new Vector3(-96, lift + 120, 64), new Vector3(96, lift + 120, 64), new Vector3(96, lift + 300, 64), new Vector3(-96, lift + 300, 64));
            for (var k = 0; k < 4; k++)
                HotelKit.Lathe(m, new Vector3(-30, lift + 210, 66 + k * 6), Z, X, Y, new[] { (64f - k * 15, 0f), (70f - k * 15, 6f), (64f - k * 15, 12f) }, 10, _ => Steel);
            Cog(m, 0, new Frame(new Vector3(52, lift + 252, 84), X, Y, Z), 0, 0, 40, 9, 12, Brass, NestBrass);
            Cog(m, 0, new Frame(new Vector3(56, lift + 166, 80), X, Y, Z), 0, 0, 30, 7, 10, Copper, NestBrass, 0.3f);
            Cog(m, 0, new Frame(new Vector3(-36, lift + 150, 90), X, Y, Z), 0, 0, 24, 6, 8, Brass);
            // the belly plate laid on the floor before it, a spanner by it
            Plate(m, 0, new Frame(new Vector3(130, 14, 220), X, -Z, Y), Round(0, 0, 110, 80, 9), 14, 6, new Finish(6 * 16 + 4, 1f), new Finish(6 * 16 + 2, 0.9f));
            foreach (var (a, b) in new[] { (-40f, 30f), (40f, 30f), (0f, -50f) })
                Rivet(m, 0, new Vector3(130 + a, 15, 220 - b), Y, 9, Brass, 4);
            HotelKit.Rod(m, new Vector3(-220, 14, 160), new Vector3(-60, 14, 260), 11, Steel, 6);
            Plate(m, 0, new Frame(new Vector3(-236, 14, 150), X, -Z, Y), new (float, float)[] { (-26, -14), (16, -30), (30, -10), (8, 6), (-6, -4), (-22, 12) }, 12, 4, Steel);
        }));
    }

    // The brooder (OwlBrood): a ring of steel sheet with a rolled brass rim, wood shavings inside, a feed pan and an oil fount, six owlets
    // (the owl's own body, small, each turned its own way, some looking up) and the heat lamp on its stand over the middle, its hood glowing
    private static Body OwlBrooder(Body owl)
    {
        var m = new CarMesh("the owls' brooder", OwlParents) { Limit = 1100 };
        // (the owl's bones' points at rest -- nothing on them: the brooder is still, whatever animation it's given)
        var rest = owl.World();
        m.P(0, Vector3.Zero);
        var pivots = new int[OwlParents.Length];
        pivots[0] = 0;
        for (var b = 1; b < OwlParents.Length; b++)
        {
            var at = rest[owl.Bones[b].Pivot];
            m.Pivot(b, m.P(OwlParents[b], at));
            m.P(b, at);
        }
        const float r = 720;
        // the ring: a band of steel, its rolled rim
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (r, 0f), (r, 250f), (r + 16, 262f), (r + 16, 282f), (r - 16, 282f), (r - 16, 262f), (r - 14, 12f) }, 16,
            k => k is 2 or 3 or 4 ? Brass : CubbySteel);
        HotelKit.Tiles(m, Shavings, Y, new(-r * 0.7f, 14, -r * 0.7f), new(r * 0.7f, 14, -r * 0.7f), new(r * 0.7f, 14, r * 0.7f), new(-r * 0.7f, 14, r * 0.7f), 4, 4,
            (i, j) => (i * 3 + j) % 3 == 0 ? 6 * 16 + 2 : 6 * 16 + 3);
        // the feed pan (nuts and washers in it) and the oil fount
        HotelKit.Turned(m, new Vector3(-190, 14, 150), new[] { (140f, 0f), (150f, 40f), (120f, 40f), (120f, 22f), (0f, 22f) }, 10, Steel);
        for (var k = 0; k < 3; k++)
            HotelKit.Lathe(m, new Vector3(-190 + 60 * MathF.Cos(k * 2.1f), 38, 150 + 60 * MathF.Sin(k * 2.1f)), Y, X, Z, new[] { (0f, 0f), (20f, 0f), (20f, 10f), (8f, 10f), (8f, 12f) }, 6, _ => k % 2 == 0 ? Brass : Steel);
        HotelKit.Turned(m, new Vector3(230, 14, -90), new[] { (110f, 0f), (110f, 30f), (60f, 40f), (60f, 190f), (24f, 236f), (0f, 242f) }, 10, Copper);
        // the owlets: the owl's body at 0.45, each turned (a turn and a shift, no mirror: each polygon goes round as the game's does)
        m.Light = 1;
        foreach (var (x, z, turn) in new[] { (-380f, -200f, 0.6f), (380f, 180f, -1.4f), (-120f, 400f, -0.2f) })
        {
            float c = MathF.Cos(turn), s = MathF.Sin(turn);
            Vector3 Place(Vector3 v) { v *= 0.45f; return new Vector3(x + v.X * c + v.Z * s, 14 + v.Y, z - v.X * s + v.Z * c); }
            var hs = rest.Select(v => m.P(0, Place(v))).ToArray();
            foreach (var f in owl.Faces) m.Raw(f.Points.Select(p => hs[p]).ToArray(), f.Colour, false);
        }
        // the heat lamp: its foot outside the ring (north-west), its stand, the arm over the middle, the hood and its bulb glowing
        {
            var b = new Vector3(-r * 0.74f - 130, 0, -r * 0.74f - 130);
            HotelKit.Turned(m, b, new[] { (150f, 0f), (150f, 30f), (70f, 50f), (34f, 64f), (0f, 68f) }, 8, new Finish(3 * 16 + 2, 0.9f));
            HotelKit.Rod(m, b, b + Y * 1500, 20, new Finish(3 * 16 + 2, 0.9f), 6);
            HotelKit.Orb(m, b + Y * 1500, 30, Brass, 6, 3);
            var hood = new Vector3(0, 1120, 0);
            HotelKit.Rod(m, b + Y * 1490, hood + Y * 150, 14, new Finish(3 * 16 + 2, 0.9f), 6);
            HotelKit.Lathe(m, hood, -Y, X, Z, new[] { (0f, -90f), (40f, -80f), (100f, -20f), (190f, 100f), (204f, 122f), (176f, 112f), (90f, 0f), (0f, -20f) }, 12,
                k => k is 4 or 5 or 6 ? new Finish(15 * 16 + 1, 0) : Copper);
            HotelKit.Orb(m, hood - Y * 150, 62, new Finish(15 * 16 + 9, 0), 8, 4);
        }
        return m.ToBody(owl.Header);
    }

    // ---- the animations ----------------------------------------------------------------------------------------------------------------------

    // A keyframe of the owl's (degrees): the bob's shift (up), the body's turn (about x forward, y round, z rolled), the key's turn round its
    // shaft, the tail's lift, the feet's turn, the wings' opening (each swung out round y, the left to -y as the game's own opening is) and their
    // lift, the pupils rolled round the lenses (the left one way, the right the other)
    private static CharacterAnim.Key OwlKey(int ms, float bob = 0, float pitch = 0, float roll = 0, float yaw = 0, float key = 0, float tail = 0, float feet = 0,
        float wings = 0, float lift = 0, float pupils = 0)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Step = Vector3.Zero };
        k.Bones.Add((0, Vector3.Zero));
        k.Bones.Add((1, new Vector3(0, bob, 0)));
        k.Bones.Add((0, new Vector3(pitch, yaw, roll)));
        k.Bones.Add((0, new Vector3(0, 0, key)));
        k.Bones.Add((0, new Vector3(tail, 0, 0)));
        k.Bones.Add((0, new Vector3(feet, 0, 0)));
        k.Bones.Add((0, new Vector3(-feet, 0, 0)));
        k.Bones.Add((0, new Vector3(0, -wings, lift)));
        k.Bones.Add((0, new Vector3(0, wings, -lift)));
        k.Bones.Add((0, new Vector3(0, 0, pupils)));
        k.Bones.Add((0, new Vector3(0, 0, -pupils)));
        return k;
    }

    private static CharacterAnim Anim(int generic, string name, int loop, params CharacterAnim.Key[] keys)
    {
        var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = loop };
        a.Keys.AddRange(keys);
        return a;
    }

    internal static IEnumerable<CharacterAnim> OwlAnims()
    {
        // sat in the nest: breathing (the bob), rocking a little, the key turning a slow eighth at a time, the eyes rolling slowly
        yield return Anim(OwlSit, "sat in the nest", 0, Enumerable.Range(0, 8).Select(i =>
            OwlKey(420, bob: new[] { -4f, -12, -6, 0 }[i % 4], pitch: 4, roll: i % 4 < 2 ? 3 : -3, key: i * 45, tail: -6, pupils: i * 45)).ToArray());
        // laying: settled, then a squat and a shudder -- the wings half open, the key whirring round, the eyes spinning -- a pop up, settled
        yield return Anim(OwlLay, "laying", 0,
            OwlKey(500, pitch: 4, tail: -6),
            OwlKey(300, bob: -26, pitch: 10, tail: -22, wings: 14, key: 90, pupils: 60),
            OwlKey(200, bob: -40, pitch: 14, roll: 7, tail: -26, wings: 30, key: 180, pupils: 140),
            OwlKey(140, bob: -36, pitch: 12, roll: -7, tail: -24, wings: 12, key: 270, pupils: 220),
            OwlKey(140, bob: -44, pitch: 15, roll: 7, tail: -28, wings: 36, key: 360, pupils: 300),
            OwlKey(140, bob: -38, pitch: 12, roll: -7, tail: -24, wings: 14, key: 450, pupils: 380),
            OwlKey(240, bob: -48, pitch: 17, tail: -30, wings: 44, key: 540, pupils: 470),
            OwlKey(260, bob: 14, pitch: -8, tail: 12, wings: 62, lift: 10, key: 630, pupils: 560),
            OwlKey(260, bob: 0, pitch: 2, tail: -4, wings: 0, key: 700, pupils: 620),
            OwlKey(700, pitch: 4, tail: -6, key: 720, pupils: 720));
        // being wound: stood still on the turntable, the key turned a quarter at a time, each turn a jolt up and a roll, the eyes rolling on
        yield return Anim(OwlWound, "being wound", 0, Enumerable.Range(0, 8).Select(i => i % 2 == 0
            ? OwlKey(230, key: i / 2 * 90, pupils: i / 2 * 90, wings: 0)
            : OwlKey(120, bob: 10, roll: (i / 2) % 2 == 0 ? 5 : -5, key: (i / 2 + 1) * 90, pupils: (i / 2 + 1) * 90 - 30, wings: 8, tail: -10)).ToArray());
        // pecking at a pan at its feet: down, two pecks, up, a look round, down again
        yield return Anim(OwlPeck, "pecking", 0,
            OwlKey(360, pitch: 0),
            OwlKey(200, bob: -8, pitch: 36, tail: -20, key: 30),
            OwlKey(110, bob: -8, pitch: 28, tail: -16),
            OwlKey(110, bob: -10, pitch: 40, tail: -22, key: 60),
            OwlKey(110, bob: -8, pitch: 28, tail: -16),
            OwlKey(220, pitch: 4, key: 90),
            OwlKey(520, yaw: 18, pupils: 90),
            OwlKey(300, yaw: -14, pupils: 200, key: 120),
            OwlKey(200, bob: -8, pitch: 34, tail: -20, key: 150),
            OwlKey(120, bob: -10, pitch: 40, tail: -22),
            OwlKey(260, pitch: 0, key: 180, pupils: 360));
        // sipping at a nipple over its head: the head up and back, little sips, down again
        yield return Anim(OwlSip, "sipping oil", 0,
            OwlKey(400, pitch: 0),
            OwlKey(260, bob: 18, pitch: -16, tail: 8, key: 45),
            OwlKey(140, bob: 22, pitch: -20, tail: 10),
            OwlKey(140, bob: 18, pitch: -14, tail: 8, key: 90),
            OwlKey(140, bob: 22, pitch: -20, tail: 10),
            OwlKey(140, bob: 18, pitch: -14, tail: 8, key: 135),
            OwlKey(300, bob: 0, pitch: 2, pupils: 120),
            OwlKey(600, pitch: 0, key: 180, pupils: 240));
        // dozing on a perch: slumped forward a little, swaying slowly, the key ticking round an eighth every other beat, the eyes still
        yield return Anim(OwlDoze, "dozing", 0, Enumerable.Range(0, 8).Select(i =>
            OwlKey(650, bob: i % 2 == 0 ? 0 : -6, pitch: 9 + (i % 2) * 3, roll: (i / 2) % 2 == 0 ? 4 : -4, key: i / 2 * 45, tail: -4, pupils: 180)).ToArray());
        // a flutter (Action): the wings beaten open three times, up on its toes, the key spinning, the eyes rolling right round
        yield return Anim(OwlFlutter, "a flutter", 0,
            OwlKey(90, bob: 10, wings: 40, key: 45, pupils: 45),
            OwlKey(90, bob: 30, wings: 85, lift: 14, key: 90, tail: 14, pupils: 90),
            OwlKey(90, bob: 18, wings: 20, key: 135, pupils: 135),
            OwlKey(90, bob: 34, wings: 85, lift: 14, key: 180, tail: 14, pupils: 180),
            OwlKey(90, bob: 18, wings: 20, key: 225, pupils: 225),
            OwlKey(90, bob: 30, wings: 85, lift: 14, key: 270, tail: 14, pupils: 270),
            OwlKey(140, bob: 6, wings: 10, key: 315, pupils: 315),
            OwlKey(200, key: 360, pupils: 360));
        // dust-bathing in iron filings: down low, the wings out and shuffled, the body shimmying side to side
        yield return Anim(OwlBathe, "dust-bathing", 0, Enumerable.Range(0, 8).Select(i =>
            OwlKey(i % 2 == 0 ? 260 : 200, bob: -56, pitch: 14, roll: i % 2 == 0 ? 14 : -14, wings: 36 + (i % 2) * 22, lift: 8, tail: -26, key: i * 45, feet: 10, pupils: i * 30)).ToArray());
    }
}

// The owls' sound, played when Twinsen presses Action by one: made here as the hotel lift's tune is (HotelLiftSounds) and put at
// SAMPLES.HQR's end -- where it is already, that one. 8-bit mono WAV at 22,050 Hz, as the game's own:
//   - a spring's ratchet, its clicks speeding up as it's wound -- each a tick through a steel part's ringing;
//   - under them the whirr of a gear train, its pitch rising;
//   - then a tin owl's hoot, "hoo -- hoo-oo": a soft round tone falling, its second note longer, through a tin's ring, a whistle's breath.
internal static partial class FarmAnimals
{
    internal static class OwlSound
    {
        private const int Rate = 22050;
        public const double Seconds = 1.5;

        public static int Install(string gameDirectory) => Put(gameDirectory, Make());

        public static byte[] Make()
        {
            var n = (int)(Rate * Seconds);
            var s = new double[n];
            uint seed = 4242;
            double Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / (double)(1 << 24) * 2 - 1; }
            // the ratchet: eight clicks, 64 ms apart speeding to 40
            var at = 0.01;
            for (var k = 0; k < 8; k++)
            {
                var level = k % 2 == 0 ? 0.85 : 0.7;
                var i0 = (int)(at * Rate);
                for (var i = 0; i < (int)(0.045 * Rate) && i0 + i < n; i++)
                {
                    var t = i / (double)Rate;
                    var v = 0.5 * Math.Sin(2 * Math.PI * 2600 * t) * Math.Exp(-t / 0.007)
                          + 0.3 * Math.Sin(2 * Math.PI * 4300 * t + 1) * Math.Exp(-t / 0.004)
                          + 0.4 * Math.Sin(2 * Math.PI * 700 * t) * Math.Exp(-t / 0.011);
                    if (t < 0.0015) v += 0.7 * Noise();
                    s[i0 + i] += level * v;
                }
                at += 0.064 - 0.024 * k / 7.0;
            }
            // the gear train's whirr under them, rising
            double phase = 0;
            for (var i = 0; i < (int)(0.5 * Rate); i++)
            {
                var t = i / (double)Rate;
                var f = 80 + 90 * t / 0.5;
                phase += f / Rate;
                var saw = 2 * (phase - Math.Floor(phase)) - 1;
                var env = Math.Min(1, t / 0.04) * Math.Min(1, (0.5 - t) / 0.08);
                s[i] += 0.14 * env * saw * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 30 * t));
            }
            // the hoot: two notes, each a soft rounded tone with its octave a little, a breath of noise, through a tin's ring
            void Hoot(double start, double length, double f0, double f1, double level)
            {
                var i0 = (int)(start * Rate);
                double ph = 0;
                for (var i = 0; i < (int)(length * Rate) && i0 + i < n; i++)
                {
                    var t = i / (double)Rate;
                    var u = t / length;
                    var f = f0 + (f1 - f0) * Math.Pow(u, 0.7) + 6 * Math.Sin(2 * Math.PI * 6 * t);
                    ph += f / Rate;
                    var tone = Math.Sin(2 * Math.PI * ph) + 0.28 * Math.Sin(4 * Math.PI * ph) + 0.12 * Math.Sin(6 * Math.PI * ph + 0.5);
                    var env = Math.Min(1, t / 0.035) * Math.Pow(Math.Max(0, 1 - u), 0.5);
                    var tin = 1 + 0.25 * Math.Sin(2 * Math.PI * 1650 * t);
                    s[i0 + i] += level * env * (tone * tin + 0.06 * Noise());
                }
            }
            Hoot(0.58, 0.22, 470, 430, 0.5);
            Hoot(0.86, 0.55, 500, 380, 0.55);
            var peak = s.Max(Math.Abs);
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

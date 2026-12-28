using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// What the moon base's people work at, as bodies -- the suit on its stand, the mess's cooker with the stew on it, the cards on the table,
// the washing tub and line, HAL's acolytes' shrine, the Cup's case -- and all of them with the people (MoonPeople) and Dispatch's flight
// board (FlightBoard) put on one entity of their own (CitadelProps.InstallOwn). A few move by themselves: a flame leans, steam turns up
// out of the pot, the sleeper's blanket goes up and down, the washing sways: on bones of their own, with animations of theirs.
internal static class MoonBaseProps
{
    public const int SuitStand = 40, CookerCold = 41, CookerHot = 42, Cards = 43, CardsWon = 44, Sleeper = 45, WashTub = 46, WashLine = 47, WashLineGloves = 48, GlovesFloor = 49, SpareHelmets = 50,
        Shrine = 51, ShrineQuiet = 52, CableRun = 53, WetSign = 54, Bucket = 55, WetPatch = 56, Scuffs = 57, CupCase = 58, CupCaseOpen = 59, VoiceBox = 60,
        PostAll = 61, PostDispatch = 62, PostMarshal = 63, PostSurvey = 64, PostStore = 65;
    public static int Anim(int prop) => 600 + prop;

    // who has an animation of his own, and it
    private static readonly Dictionary<int, Func<CharacterAnim>> Moving = new()
    {
        [CookerHot] = () => Turning(Anim(CookerHot), "steam", 3, 24, 110, (k, a) => k.Bones[1] = (0, new Vector3(0, -360f * a, 0))),
        [Sleeper] = () => Turning(Anim(Sleeper), "asleep", 3, 20, 190, (k, a) => { k.Bones[1] = (1, new Vector3(0, 26 * Breath(a), 0)); k.Bones[2] = (0, new Vector3(-3.5f * Breath(a - 0.06f), 0, 0)); }),
        [Shrine] = () => Turning(Anim(Shrine), "a candle's flame", 2, 24, 90, (k, a) => k.Bones[1] = (0, new Vector3(7 * Sin(a * 3) + 3 * Sin(a * 7), 0, 6 * Sin(a * 2 + 0.2f) + 4 * Sin(a * 5)))),
        [WashLine] = () => Sway(Anim(WashLine)), [WashLineGloves] = () => Sway(Anim(WashLineGloves)),
    };
    private static float Sin(float a) => MathF.Sin(a * MathF.Tau);
    // (in quicker than out, a rest between)
    private static float Breath(float a) { a -= MathF.Floor(a); return a < 0.4f ? 0.5f - 0.5f * MathF.Cos(a / 0.4f * MathF.PI) : a < 0.85f ? 0.5f + 0.5f * MathF.Cos((a - 0.4f) / 0.45f * MathF.PI) : 0; }
    private static CharacterAnim Sway(int generic) => Turning(generic, "washing on a line", 4, 24, 180, (k, a) => { for (var b = 1; b <= 3; b++) k.Bones[b] = (0, new Vector3(3.4f * Sin(a + b * 0.23f) + 1.6f * Sin(a * 3 + b * 0.4f), 0, 0)); });
    private static CharacterAnim Turning(int generic, string name, int bones, int keys, int ms, Action<CharacterAnim.Key, float> at)
    {
        var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = 0 };
        for (var i = 0; i < keys; i++)
        {
            var k = new CharacterAnim.Key { Milliseconds = ms, Bones = Enumerable.Range(0, bones).Select(_ => (0, Vector3.Zero)).ToList() };
            at(k, (float)i / keys);
            a.Keys.Add(k);
        }
        return a;
    }

    private static readonly Dictionary<string, int> madeIn = new();
    public static List<string> Log = new();
    // the entity (made once a game folder)
    public static int Entity(string gameDirectory)
    {
        var key = Path.GetFullPath(gameDirectory);
        if (!madeIn.TryGetValue(key, out var e)) madeIn[key] = e = Install(gameDirectory);
        return e;
    }

    private static int Install(string gameDirectory)
    {
        string animPath = Path.Combine(gameDirectory, "ANIM.HQR"), ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        const string what = "the moon base's people and their things";
        From(gameDirectory);
        // (made from the game's own bodies and animations, wherever this build's others have gone behind them)
        var people = MoonPeople.Make(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")), HqrArchive.Open(animPath));
        var bodies = people.Select(p => (p.Generic, p.Name, (Func<byte[], Body>)(_ => p.Body), (short[]?)p.Box)).Concat(Bodies).Concat(FlightBoard.Bodies);
        var (entity, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, what, bodies);
        Log = new() { line };
        if (entity < 0) return entity;
        var table = HqrArchive.Open(ressPath).Read(44);
        var have = Lba2EntityTable.Parse(table).Entities.First(x => x.Id == entity).Anims.GroupBy(a => a.Generic).ToDictionary(g => g.Key, g => g.First().Anim);
        var archive = HqrArchive.Open(animPath);
        int count = HqrArchive.CountEntries(animPath), added = 0;
        var file = File.ReadAllBytes(animPath);
        var all = people.SelectMany(p => p.Anims.Select(a => (a.Generic, Data: a.Write(p.Body.Bones.Count))))
            .Concat(Moving.Values.Concat(FlightBoard.Anims).Select(m => m()).Select(a => (a.Generic, Data: a.Write(a.Keys[0].Bones.Count)))).ToList();
        foreach (var (generic, data) in all)
        {
            if (have.TryGetValue(generic, out var h) && h < count && archive.Read(h).AsSpan().SequenceEqual(data)) continue;
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(data));
            table = RaceTrackJumpAnim.WithAnim(table, entity, generic, count + added++);
        }
        // (a walk by the game's own number, standing still: the engine greets for Twinsen only whom it takes for a person -- an entity that walks,
        // RACEMOD.CPP OpenerPerson -- and the things among these never answer him)
        const int walk = 1;
        if (!have.ContainsKey(walk)) table = RaceTrackJumpAnim.WithAnim(table, entity, walk, have[0]);
        if (added > 0) File.WriteAllBytes(animPath, file);
        if (added > 0 || !have.ContainsKey(walk)) HqrWriter.ReplaceInFile(ressPath, 44, table);
        Log.Add($"{what}: {all.Count} animations -- {added} new in ANIM.HQR");
        return entity;
    }

    private static CarMesh New(string name, int bones = 1) => new(name, Enumerable.Range(0, bones).Select(b => b == 0 ? -1 : 0).ToArray()) { Limit = Body.RacingLimit };
    // what `make` makes, on `bone`, turning about (or shifted from) `pivot`: its points moved over from the bone they are made on
    private static Body Made(byte[] header, string name, Action<CarMesh> still, params (Vector3 Pivot, Action<CarMesh> Make)[] moving)
    {
        var rest = New(name); still(rest);
        if (moving.Length == 0) return rest.ToBody(header);
        var pivots = moving.Select(p => rest.P(0, p.Pivot)).ToArray();
        var body = rest.ToBody(header);
        foreach (var ((pivot, make), i) in moving.Select((x, i) => (x, i)))
        {
            var m = New(name); make(m);
            var part = m.ToBody(header);
            var world = body.World().Concat(part.World()).ToArray();
            var at = body.Vertices.Count;
            body.Bones.Add(new Bone(at, part.Vertices.Count, pivots[i], 0, new byte[8]));
            body.LightScale = (body.LightScale ?? Enumerable.Repeat(1f, at).ToArray()).Concat(part.LightScale ?? Enumerable.Repeat(1f, part.Vertices.Count).ToArray()).ToArray();
            body.Vertices.AddRange(part.Vertices);
            body.SetWorld(world);
            foreach (var f in part.Faces) body.Faces.Add(f with { Points = f.Points.Select(p => p + at).ToArray() });
            foreach (var s in part.Spheres) body.Spheres.Add(s with { Point = s.Point + at });
            foreach (var l in part.Lines) body.Lines.Add(l with { A = l.A + at, B = l.B + at });
        }
        body.Validate();
        return body;
    }

    private static short[] Box(int x, int y, int z) => new[] { (short)-x, (short)0, (short)-z, (short)x, (short)y, (short)z };
    public static readonly (int Generic, string Name, Func<byte[], Body> Build, short[]? Box)[] Bodies =
    {
        (SuitStand, "a suit on its stand", h => Made(h, "a suit on its stand", Suit), Box(190, 1290, 170)),
        (CookerCold, "the mess's cooker, cold", h => Made(h, "the cold cooker", m => Cooker(m, false)), Box(330, 760, 235)),
        (CookerHot, "the mess's cooker, hot", h => Made(h, "the hot cooker", m => Cooker(m, true), (V(0, 700, 0), m => Steam(m, V(0, 690, 0), 640, 70, 150)), (V(250, 640, 90), m => Steam(m, V(250, 655, 60), 300, 26, 60))), Box(330, 760, 235)),
        (Cards, "the cards on the mess's table", h => Made(h, "the cards", m => Table(m, false)), null),
        (CardsWon, "the table after the race", h => Made(h, "the table after the race", m => Table(m, true)), null),
        (Sleeper, "someone asleep in a bunk", Asleep, null),
        (WashTub, "the washing tub", h => Made(h, "the washing tub", Tub), Box(270, 640, 230)),
        (WashLine, "a washing line", h => Line(h, false), Box(860, 1300, 50)),
        (WashLineGloves, "a washing line of gloves", h => Line(h, true), Box(860, 1300, 50)),
        (GlovesFloor, "the crew's gloves", h => Made(h, "the crew's gloves", Thrown), null),
        (SpareHelmets, "two spare helmets", h => Made(h, "two spare helmets", m => { Put(m, V(-110, 0, 20), () => Helmet(m, 135), 20); Put(m, V(150, 58, -40), () => Helmet(m, 135), 70, 62); }), Box(260, 300, 170)),
        (Shrine, "the acolytes' crate", h => Made(h, "the acolytes' crate", m => Altar(m, true), (V(0, Wick, 0), m => Put(m, V(0, Wick, 0), () => FlameDrop(m, 26, 100)))), Box(250, 560, 190)),
        (ShrineQuiet, "the acolytes' crate, HAL awake", h => Made(h, "the acolytes' crate, HAL awake", m => Altar(m, false)), Box(250, 560, 190)),
        (CableRun, "a cable laid along a wall", h => Made(h, "a cable laid along a wall", Laid), null),
        (WetSign, "the cleaner's sign", h => Made(h, "the cleaner's sign", Sign), Box(120, 470, 130)),
        (Bucket, "the cleaner's bucket", h => Made(h, "the cleaner's bucket", Pail), Box(150, 330, 150)),
        (WetPatch, "a wet floor", h => Made(h, "a wet floor", Wet), null),
        (Scuffs, "scuff marks", h => Made(h, "scuff marks", Scuffed), null),
        (CupCase, "the Cup's case", h => Made(h, "the Cup's case", m => Case(m, false)), Box(260, 660, 190)),
        (CupCaseOpen, "the Cup's case, open", h => Made(h, "the Cup's case, open", m => Case(m, true)), Box(260, 800, 190)),
        (VoiceBox, "an empty voice box's case", h => Made(h, "an empty voice box's case", Boxed), Box(300, 460, 230)),
        (PostAll, "the Moon post, all four parcels", BuildPost, Box(300, 390, 280)),
        (PostDispatch, "the dispatcher's parcel", h => Made(h, "the dispatcher's parcel", MoonPost.Dispatch), Box(135, 190, 105)),
        (PostMarshal, "the apron marshal's parcel", h => Made(h, "the apron marshal's parcel", MoonPost.Marshal), Box(82, 156, 82)),
        (PostSurvey, "the surveyor's parcel", h => Made(h, "the surveyor's parcel", MoonPost.Survey), Box(284, 128, 62)),
        (PostStore, "the storeman's parcel", h => Made(h, "the storeman's parcel", MoonPost.Store), Box(185, 90, 145)),
    };

    // (the inventory's too: RaceTrackStory.MoonPost)
    public static Body BuildPost(byte[] header) => Made(header, "the Moon post", MoonPost.All);

    // ---- 15: a suit on its stand, no one in it: white, soft in rolls, orange at its joints, its boots just off the floor, a glass helmet
    private static void Suit(CarMesh m)
    {
        Finish cloth = new(56, 0.62f), trim = Orange, dark = Steel;
        HotelKit.Turned(m, default, new[] { (190f, 0f), (190f, 18f), (172f, 34f), (0f, 38f) }, 12, dark);
        Tube(m, 20, Chrome, 6, V(0, 30, -70), V(0, 1010, -70));
        Tube(m, 15, Chrome, 5, V(-170, 905, -50), V(170, 905, -50));
        // the trunk, in rolls
        HotelKit.Lathe(m, V(0, 0, 0), Y, X * 168, Z * 126, new[] { (0f, 452f), (0.72f, 452f), (0.94f, 480f), (1f, 530f), (0.93f, 575f), (0.99f, 620f), (0.92f, 665f), (0.98f, 712f), (0.94f, 770f), (1.02f, 830f), (0.98f, 895f), (0.72f, 945f), (0.5f, 962f), (0.5f, 962f), (0f, 962f) }, 14, k => k is 4 ? trim : cloth);
        // its legs and boots, its arms and gloves
        foreach (var s in new[] { -1f, 1f })
        {
            ModelKit.Tube(m, Curve(2, V(s * 78, 500, 0), V(s * 84, 400, 6), V(s * 86, 290, 8), V(s * 88, 190, 2)), k => new[] { 74f, 78, 70, 76, 68, 74, 66 }[k], 9, k => k == 3 ? trim : cloth);
            HotelKit.Turned(m, V(s * 88, 150, 2), new[] { (72f, 0f), (76f, 12f), (76f, 46f), (66f, 54f) }, 9, dark);
            HotelKit.Cushion(m, V(s * 90, 108, 34), V(70, 46, 112), 3, cloth, 9, 4);
            HotelKit.Cushion(m, V(s * 90, 72, 34), V(74, 16, 116), 4, Rubber, 9, 3);
            ModelKit.Tube(m, Curve(2, V(s * 150, 878, -6), V(s * 214, 800, 0), V(s * 232, 690, 24), V(s * 226, 590, 60)), k => new[] { 62f, 66, 58, 62, 54, 58, 50 }[k], 8, k => k == 3 ? trim : cloth);
            HotelKit.Orb(m, V(s * 226, 545, 74), 50, trim, 8, 5, 1.1f);
            for (var f = -1; f <= 1; f++) Tube(m, 14, trim, 4, V(s * 226 + 26 * f, 530, 84), V(s * 226 + 30 * f, 462, 94));
            Tube(m, 14, trim, 4, V(s * 196, 548, 90), V(s * 176, 500, 112));
        }
        // on its chest: the pack's box, a dial, two hoses round to the back; a number on its sleeve
        HotelKit.BevelBox(m, V(0, 790, 128), V(176, 116, 56), 10, new Finish(53, 0.8f));
        Round(m, V(-44, 796, 158), Z, 26, 10, Chrome, White, 9, 0);
        Mark(m, GlowRed, Z, V(-48, 796, 165), V(-40, 796, 165), V(-36, 818, 165), V(-40, 818, 165));
        foreach (var (x, c) in new[] { (12f, 139), (40f, GlowYellow), (68f, GlowRed) }) Mark(m, c, Z, V(x - 9, 806, 158), V(x + 9, 806, 158), V(x + 9, 824, 158), V(x - 9, 824, 158));
        Mark(m, 50, Z, V(2, 758, 158), V(78, 758, 158), V(78, 782, 158), V(2, 782, 158));
        foreach (var s in new[] { -1f, 1f }) Tube(m, 15, Rubber, 5, Curve(2, V(s * 84, 770, 128), V(s * 156, 720, 110), V(s * 186, 760, 0), V(s * 120, 830, -110)));
        HotelKit.BevelBox(m, V(0, 740, -150), V(250, 330, 110), 16, Grey);
        // the ring at its neck, its helmet, a tag hung from it
        HotelKit.Turned(m, V(0, 950, 0), new[] { (112f, 0f), (128f, 6f), (128f, 34f), (110f, 42f), (96f, 42f) }, 14, Chrome);
        Put(m, V(0, 988, 0), () => Helmet(m, 142), 30);
        Put(m, V(-176, 640, 92), () => { Mark(m, 61, Z, V(-30, -44, 0), V(30, -44, 0), V(30, 40, 0), V(-30, 40, 0)); for (var k = 0; k < 3; k++) Mark(m, Ink, Z, V(-20, 16 - 18 * k, 2), V(18 - 8 * k, 16 - 18 * k, 2), V(18 - 8 * k, 22 - 18 * k, 2), V(-20, 22 - 18 * k, 2)); }, -8);
    }

    // ---- 17: the cooker, a steel island: its hobs on top, on its public side HAL's eye (it is his as well), dark or lit; the stew
    private static void Cooker(CarMesh m, bool hot)
    {
        const float w = 620, d = 430, top = 540;
        HotelKit.BevelBox(m, V(0, 42, 0), V(w - 60, 84, d - 60), 6, Black);
        HotelKit.BevelBox(m, V(0, 84 + 200, 0), V(w, 400, d), 14, new Finish(56, 0.72f));
        HotelKit.BevelBox(m, V(0, top - 28, 0), V(w + 36, 56, d + 36), 12, Steel, new Finish(52, 0.75f));
        // the panel that faces the room: a sunk plate, HAL's eye in it, vents, a rail with a cloth
        HotelKit.RaisedPanel(m, V(0, 300, d / 2 + 4), X, Y, Z, 285, 165, 26, 14, 10, new Finish(53, 0.75f), new Finish(55, 0.72f));
        Round(m, V(-150, 330, d / 2 + 18), Z, 76, 22, Chrome, null, 14, 0.3f);
        Round(m, V(-150, 330, d / 2 + 28), Z, 54, 12, Black, null, 12, 0.3f);
        if (hot) { Mark(m, 66, Z, Disc(V(-150, 330, d / 2 + 36), 36, 0)); Mark(m, 66, Z, Disc(V(-150, 330, d / 2 + 36), 36, 1)); Mark(m, GlowRed, Z, Disc(V(-150, 330, d / 2 + 37), 20, 0)); Mark(m, GlowRed, Z, Disc(V(-150, 330, d / 2 + 37), 20, 1)); Mark(m, 79, Z, V(-162, 338, d / 2 + 38), V(-152, 338, d / 2 + 38), V(-152, 348, d / 2 + 38), V(-162, 348, d / 2 + 38)); }
        else HotelKit.Orb(m, V(-150, 330, d / 2 + 24), 26, new Finish(65, 0.2f), 8, 4, 1);
        for (var k = 0; k < 5; k++) HotelKit.HardBox(m, V(110, 256 + 36 * k, d / 2 + 22), V(200, 14, 16), new Finish(51, 0.8f));
        Tube(m, 11, Chrome, 5, V(-290, 470, d / 2 + 16), V(-290, 470, d / 2 + 48), V(290, 470, d / 2 + 48), V(290, 470, d / 2 + 16));
        HotelKit.Drape(m, V(-20, 482, d / 2 + 52), V(120, 482, d / 2 + 52), 190, 3, 14, Z, Red, new[] { 1f, 0.94f, 1.02f }, perPleat: 4);
        // its side: the oven's gauge and tap
        foreach (var s in new[] { -1f, 1f }) { Round(m, V(s * (w / 2 + 8), 330, 40), X, 44, 14, Chrome, White, 10, 0); Mark(m, hot ? GlowRed : Ink, X * s, V(s * (w / 2 + 17), 326, 36), V(s * (w / 2 + 17), 326, 44), V(s * (w / 2 + 17), 362, hot ? 62 : 24), V(s * (w / 2 + 17), 358, hot ? 54 : 18)); Round(m, V(s * (w / 2 + 14), 190, -90), X, 30, 30, Red, null, 8); }
        // four hobs: the two under pots, two bare
        foreach (var (x, z, r) in new[] { (0f, 0f, 176f), (250f, 90f, 74f), (-238f, 100f, 74f), (-238f, -100f, 74f) })
        {
            HotelKit.Turned(m, V(x, top, z), new[] { (r + 14, 0f), (r + 10, 8f), (r, 8f) }, 14, Black);
            HotelKit.Lathe(m, V(x, top + 8, z), Y, X, Z, new[] { (r, 0f), (0f, 1f) }, 12, _ => hot && x >= 0 ? new Finish(GlowRed, 0.1f) : new Finish(50, 0.3f));
        }
        Put(m, V(0, top + 8, 0), () => Pot(m, 168, MoonPeople.PotRim - top - 8, new Finish(187, 0.55f), hot ? new Finish(24, 0.5f) : new Finish(20, 0.35f), 0.74f));
        if (hot) foreach (var (x, z, c) in new[] { (60f, 40f, 87), (-70f, -20f, 148), (20f, -80f, 104), (-30f, 82f, 87), (96f, -40f, 148) }) HotelKit.Orb(m, V(x, top + 162, z), 20, new Finish(c, 0.5f), 6, 3);
        else { HotelKit.Orb(m, V(-40, top + 158, 50), 26, new Finish(21, 0.4f), 6, 3, 0.7f); HotelKit.Orb(m, V(74, top + 158, -40), 22, new Finish(20, 0.4f), 6, 3, 0.7f); }
        // a kettle; the ladles' jar
        Put(m, V(250, top + 8, 90), () =>
        {
            HotelKit.Turned(m, default, new[] { (62f, 0f), (74f, 14f), (72f, 60f), (50f, 92f), (22f, 98f), (16f, 104f), (18f, 118f), (0f, 122f) }, 11, new Finish(196, 0.65f));
            Tube(m, 13, new Finish(196, 0.65f), 5, V(56, 40, -20), V(92, 66, -34), V(106, 96, -40));
            Tube(m, 9, Black, 5, Curve(2, V(-54, 70, 16), V(-40, 150, 10), V(40, 150, -10), V(54, 70, -16)));
        }, 0);
        Put(m, V(-238, top + 4, -100), () => { HotelKit.Turned(m, default, new[] { (46f, 0f), (50f, 10f), (50f, 110f), (42f, 110f), (40f, 40f) }, 9, Brown); foreach (var (a, l, f) in new[] { (0.3f, 190f, Chrome), (2.2f, 170f, WoodPale), (4.2f, 200f, WoodPale) }) { var e = V(56 * MathF.Cos(a), l, 56 * MathF.Sin(a)); Tube(m, 7, f, 4, V(8 * MathF.Cos(a), 40, 8 * MathF.Sin(a)), e); HotelKit.Orb(m, e, 19, f, 6, 3); } });
    }
    // half a disc of light (a flat patch has four corners at most)
    private static Vector3[] Disc(Vector3 c, float r, int half) => new[] { 0f, 1, 2, 3 }.Select(k => c + V(r * MathF.Cos((half + k / 3) * MathF.PI), r * MathF.Sin((half + k / 3) * MathF.PI), 0)).ToArray();

    // Steam, as a bone that turns: two ribbons of see-through panes wound round each other up to `h`, wide in the middle, gone at the top --
    // turned about its upright it runs upwards like a barber's pole (nothing in it has to come down again)
    public static void Steam(CarMesh m, Vector3 at, float h, float r0, float r1, int colour = 60)
    {
        const int n = 9;
        foreach (var s in new[] { 0f, MathF.PI })
        {
            var rail = Enumerable.Range(0, n + 1).Select(k =>
            {
                float t = (float)k / n, a = s + t * MathF.Tau * 1.1f, r = r0 + (r1 - r0) * MathF.Sin(MathF.Min(1, t * 1.25f) * MathF.PI * 0.62f), wide = 0.62f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.Min(1, 0.06f + t * 0.94f) * MathF.PI)), 0.8f);
                Vector3 On(float b) => at + V(r * MathF.Cos(b), h * t, r * MathF.Sin(b));
                return (A: m.P(0, On(a - wide)), B: m.P(0, On(a) + V(0, h * 0.03f, 0)), C: m.P(0, On(a + wide)));
            }).ToArray();
            for (var k = 0; k < n; k++)
            {
                m.Both(new[] { rail[k].A, rail[k].B, rail[k + 1].B, rail[k + 1].A }, colour, CarMesh.SeeThrough);
                m.Both(new[] { rail[k].B, rail[k].C, rail[k + 1].C, rail[k + 1].B }, colour, CarMesh.SeeThrough);
            }
        }
        // (a see-through pane only greys what is behind it: three curls that show, thin and pale, going up inside)
        for (var c = 0; c < 3; c++)
        {
            const int k1 = 10;
            var curl = Enumerable.Range(0, k1 + 1).Select(k =>
            {
                float t = (float)k / k1, a = c * 2.09f + 0.7f + t * 5.2f, r = r0 * 0.35f + (r1 * 0.55f - r0 * 0.35f) * t, half = r1 * 0.075f * MathF.Sin(MathF.PI * MathF.Min(1, 0.12f + t));
                var mid = at + V(r * MathF.Cos(a), h * (0.04f + (0.62f + 0.14f * c) * t), r * MathF.Sin(a));
                return (A: m.P(0, mid - V(half * MathF.Sin(a), half, -half * MathF.Cos(a))), B: m.P(0, mid + V(half * MathF.Sin(a), half, -half * MathF.Cos(a))));
            }).ToArray();
            for (var k = 0; k < k1; k++) m.Both(new[] { curl[k].A, curl[k].B, curl[k + 1].B, curl[k + 1].A }, 61 - k / 4, 0);
        }
    }

    // ---- 18, 19: what lies on the mess's table (its top `Under` below the actor, which stands higher so that the table's own bricks aren't
    // drawn over it): the pile, the tricks, matches for stakes, two mugs; after the race the stakes in a heap, a radio
    private const float Under = -154;
    private static void Table(CarMesh m, bool won)
    {
        void At(float x, float z, float yaw, Action make) => Put(m, V(x, Under, z), make, yaw);
        void Card(float y, bool up, int suit)
        {
            m.Light = 0.3f; m.Box(0, V(0, y + 2, 0), V(68, 4, 100), 60);
            Mark(m, up ? 62 : 67, Y, V(-30, y + 5, -46), V(30, y + 5, -46), V(30, y + 5, 46), V(-30, y + 5, 46));
            if (up) { Mark(m, suit, Y, V(0, y + 6, -16), V(13, y + 6, 0), V(0, y + 6, 16), V(-13, y + 6, 0)); foreach (var s in new[] { -1f, 1f }) Mark(m, suit, Y, V(s * 20 - 5, y + 6, s * 34 - 6), V(s * 20 + 5, y + 6, s * 34 - 6), V(s * 20 + 5, y + 6, s * 34 + 6), V(s * 20 - 5, y + 6, s * 34 + 6)); }
            else Mark(m, 78, Y, V(-20, y + 6, 0), V(0, y + 6, -34), V(20, y + 6, 0), V(0, y + 6, 34));
        }
        void Matches(int n, int seed) { for (var k = 0; k < n; k++) { var a = (k * 2.4f + seed); Put(m, V(38 * MathF.Cos(k * 1.7f + seed), 5 + 5 * (k / 4), 34 * MathF.Sin(k * 1.7f + seed)), () => { m.Light = 0.5f; m.Box(0, default, V(74, 8, 8), 35); m.Box(0, V(40, 0, 0), V(12, 11, 11), 68); }, a * 57); } }
        At(60, -40, 8, () => { m.Light = 0.3f; m.Box(0, V(0, 13, 0), V(66, 26, 98), 58); Put(m, V(0, 24, 0), () => Card(0, false, 0)); });
        foreach (var (x, z, yaw, suit, k) in new[] { (-60f, -70f, 24f, 70, 0), (-40f, -40f, -12f, Ink, 1), (-86f, -30f, 58f, 70, 2), (-52f, -56f, 95f, Ink, 3) }) At(x, z, yaw, () => Card(4 * k, true, suit));
        if (!won) { At(170, -190, 0, () => Matches(7, 1)); At(-230, 120, 30, () => Matches(9, 3)); }
        else At(-250, 60, 0, () => { Matches(16, 2); Matches(10, 5); });
        At(250, -60, 40, () => Mug(m, 34, 74, White)); At(-190, -200, 200, () => Mug(m, 34, 74, BluePale));
        At(170, 150, 0, () => { Bowl(m, 84, WoodPale, 12); for (var k = 0; k < 5; k++) { var a = k * MathF.Tau / 5; HotelKit.Turned(m, V(34 * MathF.Cos(a), 18, 34 * MathF.Sin(a)), new[] { (22f, 0f), (20f, 14f), (0f, 18f) }, 6, Sand); } });
        if (!won) return;
        // the radio they listened on: a round-topped box, a cloth-covered speaker, a lit dial, its aerial up
        At(70, 280, -18, () =>
        {
            ModelKit.Plate(m, Enumerable.Range(0, 9).Select(k => { var a = k * MathF.PI / 8; return new Vector2(130 * MathF.Cos(a), 96 + 92 * MathF.Sin(a)); }).Append(new Vector2(-130, 0)).Append(new Vector2(130, 0)).ToArray(), default, X, Y, -56, 56, 10, new Finish(21, 0.8f), new Finish(19, 0.8f));
            Round(m, V(-46, 88, 60), Z, 56, 10, new Finish(36, 0.6f), new Finish(33, 0.5f), 12, 0.3f);
            for (var k = -2; k <= 2; k++) Mark(m, 20, Z, V(-46 + 20 * k - 3, 88 - 46 + 6 * Math.Abs(k), 67), V(-46 + 20 * k + 3, 88 - 46 + 6 * Math.Abs(k), 67), V(-46 + 20 * k + 3, 88 + 46 - 6 * Math.Abs(k), 67), V(-46 + 20 * k - 3, 88 + 46 - 6 * Math.Abs(k), 67));
            Mark(m, GlowYellow, Z, V(24, 104, 59), V(104, 104, 59), V(104, 138, 59), V(24, 138, 59)); Mark(m, GlowRed, Z, V(74, 104, 60), V(79, 104, 60), V(79, 138, 60), V(74, 138, 60));
            foreach (var x in new[] { 40f, 88f }) Round(m, V(x, 58, 66), Z, 17, 18, Brass, null, 8);
            Tube(m, 5, Chrome, 4, V(92, 150, -20), V(150, 420, -50)); HotelKit.Orb(m, V(150, 420, -50), 11, Chrome, 5, 3);
        });
    }

    // ---- 20: someone asleep in the lower bunk by the wall, on his back, the blanket over him up to his chin: his head is the base's Franco's
    // own (BODY 95), a nightcap on it. The body's middle is out before the bunk (its bricks are drawn over what is behind them)
    private const float BunkIn = -540, Mattress = 420;
    private static Body Asleep(byte[] header)
    {
        const float head = -330, foot = 520;
        float Half(float t) => 150 * MathF.Pow(MathF.Sin(MathF.Min(1, 0.22f + 0.78f * t) * MathF.PI * 0.72f + 0.5f), 0.7f);
        Vector3 At(float x, float y, float z) => V(x, Mattress + y, BunkIn + z);
        // the blanket: a mound from his chin to his toes, which stand up at its end; patches
        void Cover(CarMesh m, float from, float to, float proud)
        {
            const int along = 9, across = 9;
            var grid = new int[along + 1, across + 1];
            m.Light = 0.7f;
            for (var i = 0; i <= along; i++)
                for (var j = 0; j <= across; j++)
                {
                    float t = from + (to - from) * i / along, u = 2f * j / across - 1, x = head + 118 + (foot - head - 118) * t;
                    var body = 160 * MathF.Pow(MathF.Max(0, 1 - u * u * 0.86f), 0.55f) * (0.78f + 0.26f * MathF.Sin(MathF.Min(1, t * 1.5f) * MathF.PI)) + (t > 0.86f ? 40 * MathF.Cos((t - 0.94f) * 13) : 0);
                    var y = MathF.Max(6, body * (t > 0.985f ? 0.55f : 1) + proud * MathF.Sin(MathF.PI * i / along) * (1 - u * u));
                    grid[i, j] = m.P(0, At(x, y + 5 * MathF.Sin(t * 19 + j), u * (Half(t) + 44)));
                }
            var patches = new[] { 131, 134, 196, 194 };
            for (var i = 0; i < along; i++) for (var j = 0; j < across; j++) m.Up(new[] { grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1] }, i == 0 && from == 0 ? 57 : patches[(i / 2 + j / 3 * 3) % 4]);
        }
        var mine = Made(header, "someone asleep", m =>
        {
            HotelKit.Cushion(m, At(head - 20, 40, 0), V(120, 46, 190), 3, Linen, 12, 4);
            Cover(m, 0, 1, 0);
            // (a foot out at the end)
            HotelKit.Cushion(m, At(foot + 26, 92, 60), V(34, 92, 44), 2.6f, new Finish(53, 0.7f), 8, 5);
        },
        (At(80, 0, 0), m => Cover(m, 0.06f, 0.56f, 10)),
        (At(head + 60, 60, 0), m => Head(m)));
        return mine;

        // his head and shoulders off the game's body, laid on its back, its face up and a little to the room
        void Head(CarMesh m)
        {
            var franco = Body.Read(HqrArchive.Open(Path.Combine(source!, "BODY.HQR")).Read(MoonRig.GreyFranco), 2);
            var w = franco.World();
            const float cut = 930;
            var to = new Dictionary<int, int>();
            Vector3 Lay(Vector3 v)
            {
                // (up him -> towards the pillow, -x; his face, +z -> up; rolled a little towards the room, +z)
                const float roll = 0.5f;
                float a = v.X, up = v.Y - cut, f = v.Z;
                float y = f * MathF.Cos(roll) + a * MathF.Sin(roll), z = f * MathF.Sin(roll) - a * MathF.Cos(roll);
                return At(head + 230 - up, 150 + y, z);
            }
            foreach (var f in franco.Faces.Where(f => f.Points.All(p => w[p].Y > cut - 30) && f.Points.All(p => MathF.Abs(w[p].X) < 175)))
            {
                m.Light = MathF.Min(0.9f, MathF.Max(0.1f, (14.5f - f.Colour % 16) / 9.5f));
                m.Raw(f.Points.Select(p => to.TryGetValue(p, out var h) ? h : to[p] = m.P(0, Lay(w[p]))).ToArray(), f.Colour, f.Material == 0 ? 0 : -1);
            }
            // a nightcap, its end fallen over the pillow
            var cap = Curve(3, V(0, 1262, 0), V(0, 1318, 2), V(-6, 1385, 6), V(-30, 1440, 60), V(-70, 1450, 150));
            ModelKit.Tube(m, cap.Select(Lay).ToArray(), k => 134 * MathF.Pow(1 - k / (float)cap.Length, 0.8f) + 10, 10, k => (k & 1) == 0 ? Red : White);
            HotelKit.Orb(m, Lay(cap[^1]), 32, White, 7, 4);
        }
    }
    // (the game's bodies the sleeper's head is taken from: set by whoever builds them)
    private static string? source;
    public static void From(string gameDirectory) => source = gameDirectory;

    // ---- 23: the tub on its bench, suds over its rim, a washboard in it
    private static void Tub(CarMesh m)
    {
        foreach (var s in new[] { -1f, 1f }) { HotelKit.BevelBox(m, V(s * 170, 78, 0), V(44, 156, 330), 6, Wood); }
        HotelKit.BevelBox(m, V(0, 168, 0), V(500, 30, 360), 7, Wood);
        HotelKit.Lathe(m, V(0, 184, 0), Y, X * 250, Z * 200, new[] { (0f, 0f), (0.84f, 0f), (0.88f, 30f), (0.9f, 80f), (0.93f, 86f), (0.94f, 116f), (0.92f, 122f), (0.96f, 230f), (0.99f, 236f), (1f, 266f), (0.98f, 272f), (1.02f, 316f), (0.94f, 316f), (0.92f, 270f) }, 16, k => k is 4 or 9 ? Steel : k < 11 ? WoodPale : Wood);
        HotelKit.Lathe(m, V(0, 440, 0), Y, X * 236, Z * 188, new[] { (1f, 0f), (0f, 4f) }, 16, _ => Water);
        // suds
        for (var k = 0; k < 11; k++) { var a = k * 2.4f; var r = 0.34f + 0.62f * ((k * 7) % 11) / 11f; if (MathF.Sin(a) < -0.5f && MathF.Abs(MathF.Cos(a)) < 0.6f) continue; HotelKit.Orb(m, V(200 * r * MathF.Cos(a), 452 + (k % 3) * 12, 150 * r * MathF.Sin(a)), 40 + (k * 5) % 4 * 8, new Finish(60, 0.3f), 7, 4); }
        // the washboard, leaning on the far rim: a wooden frame, a ribbed zinc plate
        Put(m, V(0, 330, 40), () =>
        {
            foreach (var s in new[] { -1f, 1f }) HotelKit.BevelBox(m, V(s * 104, 170, 0), V(26, 400, 28), 5, Wood);
            HotelKit.BevelBox(m, V(0, 340, 0), V(190, 50, 30), 6, Wood);
            const int n = 9;
            var rows = Enumerable.Range(0, n * 2 + 1).Select(k => new[] { V(-92, 30 + 285f * k / (n * 2), (k & 1) == 0 ? -10 : 4), V(92, 30 + 285f * k / (n * 2), (k & 1) == 0 ? -10 : 4) }).ToArray();
            foreach (var s in new[] { 1f, -1f }) for (var k = 0; k < n * 2; k++) HotelKit.Face(m, new Finish(188, 0.5f), V(0, (k & 1) == 0 ? -0.5f * s : 0.5f * s, s), rows[k][0], rows[k][1], rows[k + 1][1], rows[k + 1][0]);
        }, 0, 24);
        // a cake of soap, a jug, a wet liner over the rim
        HotelKit.BevelBox(m, V(196, 512, 60), V(60, 24, 44), 8, new Finish(148, 0.4f));
        Put(m, V(-206, 184, 150), () => HotelKit.Turned(m, default, new[] { (0f, 0f), (40f, 0f), (52f, 30f), (48f, 100f), (34f, 130f), (42f, 160f), (34f, 158f) }, 9, Blue));
        HotelKit.Drape(m, V(-190, 506, 100), V(-60, 506, 196), 190, 3, 16, Vector3.Normalize(V(-0.5f, 0, 0.9f)), Linen, new[] { 1f, 0.9f, 1.05f }, perPleat: 4);
    }

    // ---- the line between its posts: three suit liners, or gloves by the pair, pegged on it (a bone each: they sway)
    private static Body Line(byte[] h, bool gloves)
    {
        const float half = 800, high = 1230;
        float Sag(float x) => high - 46 * (1 - x * x / (half * half));
        void Liner(CarMesh m, float x, Finish f, bool alone)
        {
            // (a one-piece, front view: sleeves out along the line, two legs down)
            var y = Sag(x) - 8;
            ModelKit.Plate(m, new[] { V(-150, 0, 0), V(-60, -4, 0), V(60, -4, 0), V(150, 0, 0), V(212, -190, 0), V(150, -212, 0), V(108, -96, 0), V(112, -330, 0), V(104, -560, 0), V(24, -560, 0), V(8, -370, 0), V(-8, -370, 0), V(-24, -560, 0), V(-104, -560, 0), V(-112, -330, 0), V(-108, -96, 0), V(-150, -212, 0), V(-212, -190, 0) }
                .Reverse().Select(p => new Vector2(p.X, p.Y)).ToArray(), V(x, y, 0), X, Y, -13, 13, 6, f, f);
            for (var k = 0; k < 4; k++) HotelKit.Orb(m, V(x, y - 70 - 66 * k, 15), 9, Grey, 5, 3);
            foreach (var s in new[] { -1f, 1f }) { Mark(m, f.Colour + 5, Z, V(x + s * 24, y - 550, 14), V(x + s * 104, y - 550, 14), V(x + s * 104, y - 520, 14), V(x + s * 24, y - 520, 14)); Peg(m, x + s * 118, y + 6); }
        }
        void Pair(CarMesh m, float x, int n)
        {
            for (var k = 0; k < n; k++)
            {
                var at = x + 130 * (k - (n - 1) / 2f);
                var f = new[] { Orange, Blue, White, Red }[(k + (int)(x + 900) / 400) % 4];
                // (hung by the cuff, its fingers down)
                Put(m, V(at, Sag(at) - 66, 0), () => Put(m, default, () => Glove(m, f), 0, 90), 180 * (k & 1));
                Peg(m, at, Sag(at));
            }
        }
        void Peg(CarMesh m, float x, float y) { m.Light = 0.6f; m.Box(0, V(x, y + 4, 0), V(15, 64, 30), 35); }
        var places = new[] { -500f, 0f, 500f };
        return Made(h, "a washing line", m =>
        {
            foreach (var s in new[] { -1f, 1f })
            {
                Tube(m, 20, Steel, 7, V(s * half, 20, 0), V(s * half, high + 40, 0));
                HotelKit.Orb(m, V(s * half, high + 46, 0), 28, Orange, 8, 4);
                foreach (var a in new[] { 0f, 1f, 2f }) { var b = a * MathF.Tau / 3 + (s > 0 ? 0.5f : 0); Tube(m, 15, Steel, 5, V(s * half, 200, 0), V(s * half + 130 * MathF.Cos(b), 8, 130 * MathF.Sin(b))); }
            }
            Tube(m, 6, White, 4, Enumerable.Range(0, 9).Select(k => { var x = -half + 2 * half * k / 8; return V(x, Sag(x), 0); }).ToArray());
        }, places.Select((x, i) => (V(x, Sag(x), 0), (Action<CarMesh>)(m => { if (gloves) Pair(m, x, 3); else Liner(m, x, new[] { Linen, new Finish(37, 0.45f), White }[i], false); }))).ToArray());
    }
    // the gloves the crew threw up, where they came down
    private static void Thrown(CarMesh m)
    {
        foreach (var (x, z, yaw, k) in new[] { (-520f, -260f, 20f, 0), (-300f, 180f, 130f, 1), (-60f, -120f, 250f, 2), (180f, 260f, 300f, 0), (330f, -200f, 60f, 3), (560f, 90f, 190f, 1), (40f, 420f, 85f, 2), (-420f, 460f, 330f, 3) })
            Put(m, V(x, 0, z), () => Glove(m, new[] { Orange, Blue, White, Red }[k]), yaw);
    }

    // ---- 24, 25: the acolytes' crate at the stairs' foot: a cloth over it, a candle, a fresh fuse on a cushion, HAL's likeness in a frame
    // (his eye). HAL awake: the candle out, a flower in a mug
    private const float Wick = 306 + 134;
    private static void Altar(CarMesh m, bool lit)
    {
        Slatted(m, 430, 286, 300);
        Mark(m, 197, Y, V(-226, 298, -100), V(226, 298, -100), V(226, 298, 100), V(-226, 298, 100));
        HotelKit.BevelBox(m, V(0, 296, 0), V(452, 14, 214), 5, Blue);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Drape(m, V(s * 228, 300, -s * -104), V(s * 228, 300, -s * 104), 130, 4, 12, X * s, Blue, new[] { 1f, 0.92f, 1.04f }, perPleat: 4);
        foreach (var s in new[] { -1f, 1f }) for (var k = 0; k < 7; k++) HotelKit.Orb(m, V(s * 230, 168, -90 + 30 * k), 8, Gold, 4, 3);
        Put(m, V(0, 304, 0), () => Candle(m, 26, 130));
        // the fuse: glass, its two caps, the wire in it, on a cushion
        HotelKit.Cushion(m, V(140, 326, 30), V(76, 24, 58), 3, Velvet, 10, 4);
        Put(m, V(140, 362, 30), () => { Round(m, default, X, 19, 74, Glass, null, 8, 0.05f); foreach (var s in new[] { -1f, 1f }) Round(m, V(s * 46, 0, 0), X, 23, 26, Brass, null, 9, 0.2f); Tube(m, 3, Red, 3, V(-36, 21, 0), V(0, 24, 0), V(36, 21, 0)); }, 24);
        // his eye in a frame, stood up
        Put(m, V(-142, 304, 6), () =>
        {
            HotelKit.BevelBox(m, V(0, 84, 0), V(130, 160, 18), 7, Gold);
            HotelKit.BevelBox(m, V(0, 84, 7), V(102, 132, 12), 3, Black);
            Round(m, V(0, 90, 14), Z, 40, 8, Chrome, Black, 12, 0.3f);
            foreach (var hf in new[] { 0, 1 }) { Mark(m, 67, Z, Disc(V(0, 90, 20), 27, hf)); Mark(m, GlowRed, Z, Disc(V(0, 90, 21), 15, hf)); }
            Mark(m, 79, Z, V(-9, 96, 22), V(-1, 96, 22), V(-1, 104, 22), V(-9, 104, 22));
        }, 14, -9);
        if (lit) return;
        Put(m, V(40, 304, 70), () =>
        {
            Mug(m, 30, 60, White);
            foreach (var (a, l, f) in new[] { (0.4f, 150f, Yellow), (2.6f, 126f, Red), (4.6f, 138f, White) })
            {
                var e = V(38 * MathF.Cos(a), l, 38 * MathF.Sin(a));
                Tube(m, 4, Green, 4, V(0, 40, 0), V(e.X * 0.4f, l * 0.7f, e.Z * 0.4f), e);
                for (var k = 0; k < 5; k++) { var b = k * MathF.Tau / 5; HotelKit.Orb(m, e + V(16 * MathF.Cos(b), 0, 16 * MathF.Sin(b)), 11, f, 5, 3, 0.6f); }
                HotelKit.Orb(m, e + V(0, 5, 0), 9, Gold, 5, 3);
            }
        });
    }

    // ---- 26: the speaking tube's cable where he has laid it: along a wall (z), clipped down, a coil left over at its end
    private static void Laid(CarMesh m)
    {
        var path = Enumerable.Range(0, 17).Select(k => V(16 * MathF.Sin(k * 1.9f), 26, -1450 + 181 * k)).ToArray();
        Tube(m, 27, Rubber, 7, path);
        for (var k = 0; k < 5; k++) { HotelKit.BevelBox(m, V(0, 27, -1250 + 620 * k), V(120, 48, 52), 9, Brass); foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, V(s * 46, 52, -1250 + 620 * k), 10, Chrome, 5, 3); }
    }

    // ---- 30: the cleaner's sign (someone slipping: no words), his bucket with its wringer, the wet floor; the marks of dancing
    private static void Sign(CarMesh m)
    {
        foreach (var s in new[] { -1f, 1f })
            Put(m, V(0, 0, s * 104), () =>
            {
                ModelKit.Plate(m, new[] { new Vector2(-112, 0), new Vector2(-74, 0), new Vector2(-66, 40), new Vector2(66, 40), new Vector2(74, 0), new Vector2(112, 0), new Vector2(74, 440), new Vector2(50, 462), new Vector2(-50, 462), new Vector2(-74, 440) }, default, X, Y, -9, 9, 5, Yellow, Yellow);
                var z = s * 12;
                Vector3 Q(float x, float y) => V(s * x, y, z);
                // (the slipping one: a head, a trunk, two legs in the air, an arm; the floor under him)
                foreach (var hf in new[] { 0, 1 }) Mark(m, Ink, Z * s, Disc(Q(-22, 338), 27, hf));
                Mark(m, Ink, Z * s, Q(-34, 300), Q(-6, 306), Q(28, 206), Q(-6, 190));
                Mark(m, Ink, Z * s, Q(20, 214), Q(6, 190), Q(66, 176), Q(70, 196)); Mark(m, Ink, Z * s, Q(4, 206), Q(-10, 184), Q(38, 124), Q(54, 138));
                Mark(m, Ink, Z * s, Q(-20, 290), Q(-14, 272), Q(-70, 236), Q(-76, 252)); Mark(m, Ink, Z * s, Q(-70, 84), Q(70, 84), Q(70, 96), Q(-70, 96));
            }, 0, -s * 12);
        foreach (var s in new[] { -1f, 1f }) Tube(m, 7, Steel, 4, V(s * 78, 150, -76), V(s * 78, 150, 76));
    }
    private static void Pail(CarMesh m)
    {
        foreach (var (x, z) in new[] { (-88f, -66f), (88f, -66f), (-88f, 66f), (88f, 66f) }) HotelKit.Orb(m, V(x, 20, z), 20, Rubber, 7, 4);
        HotelKit.Lathe(m, V(0, 30, 0), Y, X * 142, Z * 112, new[] { (0f, 0f), (0.8f, 0f), (0.86f, 20f), (0.98f, 220f), (1.05f, 226f), (1.05f, 244f), (0.95f, 244f), (0.9f, 180f) }, 14, k => k is 3 or 4 or 5 ? Chrome : Blue);
        HotelKit.Lathe(m, V(0, 200, 0), Y, X * 130, Z * 102, new[] { (1f, 0f), (0f, 3f) }, 14, _ => Water);
        for (var k = 0; k < 5; k++) HotelKit.Orb(m, V(-70 + 34 * k, 206, 46 * MathF.Sin(k * 2.1f)), 20 + 5 * (k % 3), new Finish(60, 0.3f), 6, 3);
        // the wringer over one end: two rollers in a frame; the bail
        foreach (var s in new[] { -1f, 1f }) HotelKit.BevelBox(m, V(-66 + 0 * s, 300, s * 92), V(76, 80, 14), 5, Yellow);
        foreach (var y in new[] { 280f, 318f }) Round(m, V(-66, y, 0), Z, 20, 180, new Finish(53, 0.6f), null, 8);
        Tube(m, 7, Chrome, 4, Curve(3, V(60, 268, -108), V(96, 356, -92), V(116, 396, 0), V(96, 356, 92), V(60, 268, 108)));
    }
    private static void Wet(CarMesh m)
    {
        // (a sheen: what the mop has left, see-through, the floor's joints under it -- the steel's pale row, no pond; two drops beside it, and
        // where the light catches it, a streak)
        void Patch(float cx, float cz, float rx, float rz, int n, float seed)
        {
            var rim = Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; var r = 1 + 0.16f * MathF.Sin(a * 3 + seed) + 0.09f * MathF.Sin(a * 5 + 2 * seed); return m.P(0, V(cx + rx * r * MathF.Cos(a), 3, cz + rz * r * MathF.Sin(a))); }).ToArray();
            var mid = m.P(0, V(cx, 3, cz));
            for (var k = 0; k < n; k++) m.Both(new[] { mid, rim[k], rim[(k + 1) % n] }, 186, CarMesh.SeeThrough);
        }
        Patch(-60, 0, 640, 300, 22, 0.8f); Patch(690, 210, 130, 80, 10, 2.1f); Patch(-700, -330, 90, 60, 9, 4f);
        foreach (var (x, z, l) in new[] { (-430f, -110f, 200f), (-60f, 60f, 260f), (230f, -90f, 130f) }) Mark(m, 190, Y, V(x, 5, z), V(x + l, 5, z + 36), V(x + l - 12, 5, z + 52), V(x - 12, 5, z + 16));
    }
    private static void Scuffed(CarMesh m)
    {
        // (two pairs of heels, round each other: arcs of black, footprints between)
        for (var k = 0; k < 14; k++)
        {
            float a = k * MathF.Tau / 14 * 1.8f, r = 120 + 22 * k, wide = 0.2f + 0.05f * (k % 3); var c = V(-500 + 76 * k, 0, 60 * MathF.Sin(k * 0.9f));
            Vector3 Q(float b, float rr) => c + V(rr * MathF.Cos(b) * 0.5f, 3, rr * MathF.Sin(b) * 0.5f);
            Mark(m, 50, Y, Q(a, r), Q(a + wide, r), Q(a + wide, r - 30), Q(a, r - 34));
            Mark(m, 49, Y, Q(a + wide, r), Q(a + 2.1f * wide, r - 4), Q(a + 2.1f * wide, r - 16), Q(a + wide, r - 30));
        }
    }

    // ---- 33: the Cup's own case on a folding stand: dark blue, brass-cornered, the Cup stamped in gold on its front; opened, the hollow it
    // lies in
    private static void Case(CarMesh m, bool open)
    {
        const float w = 440, d = 280, foot = 330, top = MoonPeople.CaseTop;
        foreach (var x in new[] { -160f, 160f })
        {
            Put(m, V(x, 0, 0), () => { HotelKit.BevelBox(m, V(0, 165, 0), V(26, 350, 34), 5, Wood); }, 0, 34);
            Put(m, V(x + (x > 0 ? -28 : 28), 0, 0), () => { HotelKit.BevelBox(m, V(0, 165, 0), V(26, 350, 34), 5, Wood); }, 0, -34);
        }
        foreach (var s in new[] { -1f, 1f }) { Tube(m, 12, Brass, 5, V(-176, 296, s * 104), V(176, 296, s * 104)); Tube(m, 12, Brass, 5, V(-176, 22, s * -108), V(176, 22, s * -108)); }
        var blue = new Finish(195, 0.7f);
        const float deep = 190, y0 = foot - 12;
        if (!open)
        {
            HotelKit.BevelBox(m, V(0, y0 + deep / 2, 0), V(w, deep, d), 12, blue);
            HotelKit.HardBox(m, V(0, y0 + deep + 3, 0), V(w + 4, 7, d + 4), Brass);
            HotelKit.BevelBox(m, V(0, y0 + deep + 7 + (top - y0 - deep - 7) / 2, 0), V(w, top - y0 - deep - 7, d), 18, blue);
        }
        else
        {
            // (the bottom half, its velvet with the Cup's hollow in it; the lid stood up behind)
            foreach (var s in new[] { -1f, 1f }) { HotelKit.HardBox(m, V(s * (w / 2 - 14), y0 + deep / 2, 0), V(28, deep, d), blue, Brass); HotelKit.HardBox(m, V(0, y0 + deep / 2, s * (d / 2 - 14)), V(w - 56, deep, 28), blue, Brass); }
            HotelKit.HardBox(m, V(0, y0 + deep - 42, 0), V(w - 56, 40, d - 56), Velvet);
            Hollow(m, y0 + deep - 20);
            Put(m, V(0, y0 + deep, -d / 2), () =>
            {
                HotelKit.BevelBox(m, V(0, d / 2, -60), V(w, d, 118), 14, blue);
                HotelKit.RaisedPanel(m, V(0, d / 2, 1), X, Y, Z, w / 2 - 8, d / 2 - 8, 20, 22, 12, Brass, new Finish(66, 0.6f));
                for (var i = -2; i <= 2; i++) for (var j = -1; j <= 1; j++) HotelKit.Orb(m, V(i * 72, d / 2 + j * 66, 14), 9, Gold, 5, 3);
            }, 0, -14);
        }
        // corners, latches, a handle at each end, the Cup stamped on its front
        foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) HotelKit.BevelBox(m, V(x * (w / 2 - 18), y0 + 24, z * (d / 2 - 18)), V(46, 48, 46), 6, Brass);
        foreach (var x in new[] { -130f, 130f }) HotelKit.BevelBox(m, V(x, y0 + deep - 10, d / 2 + 5), V(40, 54, 14), 4, Brass);
        foreach (var s in new[] { -1f, 1f }) Tube(m, 10, Leather, 5, Curve(2, V(s * (w / 2), y0 + 130, -50), V(s * (w / 2 + 34), y0 + 112, -30), V(s * (w / 2 + 34), y0 + 112, 30), V(s * (w / 2), y0 + 130, 50)));
        Put(m, V(0, y0 + 30, d / 2 + 2), () =>
        {
            Mark(m, 106, Z, V(-34, 8, 0), V(34, 8, 0), V(28, 20, 0), V(-28, 20, 0)); Mark(m, 106, Z, V(-7, 20, 0), V(7, 20, 0), V(7, 52, 0), V(-7, 52, 0));
            Mark(m, 107, Z, V(-16, 52, 0), V(16, 52, 0), V(42, 84, 0), V(-42, 84, 0)); Mark(m, 107, Z, V(-42, 84, 0), V(42, 84, 0), V(48, 126, 0), V(-48, 126, 0));
            foreach (var s in new[] { -1f, 1f }) { Mark(m, 105, Z, V(s * 44, 114, 0), V(s * 76, 114, 0), V(s * 76, 104, 0), V(s * 44, 104, 0)); Mark(m, 105, Z, V(s * 76, 114, 0), V(s * 66, 114, 0), V(s * 58, 72, 0), V(s * 68, 72, 0)); Mark(m, 105, Z, V(s * 68, 72, 0), V(s * 58, 72, 0), V(s * 30, 68, 0), V(s * 34, 78, 0)); }
        });
    }
    // (the Cup lying in the velvet: only its shape)
    private static void Hollow(CarMesh m, float y)
    {
        void Q(float x0, float x1, float z0, float z1, float z2, float z3) => Mark(m, 65, Y, V(x0, y, z0), V(x1, y, z2), V(x1, y, z3), V(x0, y, z1));
        Q(-170, -140, -52, 52, -46, 46); Q(-140, -60, -12, 12, -12, 12); Q(-60, -10, -14, 14, -66, 66); Q(-10, 130, -66, 66, -84, 84);
        foreach (var s in new[] { -1f, 1f }) { Mark(m, 65, Y, V(10, y, s * 72), V(30, y, s * 72), V(30, y, s * 104), V(10, y, s * 104)); Mark(m, 65, Y, V(30, y, s * 90), V(112, y, s * 98), V(112, y, s * 110), V(30, y, s * 104)); }
    }

    // ---- 27: the spare voice box's crate, open and empty: straw, the hollow it lay in, the form on its lid (signed with a red eye)
    private static void Boxed(CarMesh m)
    {
        Slatted(m, 420, 250, 320);
        HotelKit.HardBox(m, V(0, 254, 0), V(380, 12, 280), new Finish(36, 0.7f));
        for (var k = 0; k < 16; k++) { var a = k * 2.4f; var r = 60 + 7f * k; Put(m, V(r * 1.15f * MathF.Cos(a), 262, r * 0.75f * MathF.Sin(a)), () => Tube(m, 7, new Finish(k % 2 == 0 ? 37 : 35, 0.6f), 3, V(-46, 0, 0), V(0, 14, 0), V(46, 0, 0)), k * 41); }
        // the hollow: a round one for the horn, a square one for the box
        HotelKit.Lathe(m, V(-60, 263, 10), Y, X, Z, new[] { (84f, 0f), (70f, -3f), (0f, -4f) }, 12, _ => new Finish(50, 0.3f)); Mark(m, 51, Y, V(20, 262, -54), V(126, 262, -54), V(126, 262, 70), V(20, 262, 70));
        // the lid against its side, the form pinned to it
        Put(m, V(0, 0, 196), () =>
        {
            for (var k = -2; k <= 2; k++) HotelKit.BevelBox(m, V(k * 78, 150, 0), V(72, 300, 18), 4, new Finish(229, 0.85f));
            foreach (var y in new[] { 60f, 240f }) HotelKit.BevelBox(m, V(0, y, -14), V(390, 34, 14), 4, new Finish(227, 0.85f));
            Mark(m, 61, Z, V(-60, 80, 12), V(70, 74, 12), V(76, 250, 12), V(-54, 256, 12));
            for (var k = 0; k < 6; k++) Mark(m, Ink, Z, V(-40, 226 - 18 * k, 14), V(k % 3 == 1 ? 20f : 54f, 226 - 18 * k, 14), V(k % 3 == 1 ? 20f : 54f, 232 - 18 * k, 14), V(-40, 232 - 18 * k, 14));
            foreach (var hf in new[] { 0, 1 }) { Mark(m, 50, Z, Disc(V(38, 106, 14), 17, hf)); Mark(m, GlowRed, Z, Disc(V(38, 106, 15), 10, hf)); }
        }, 0, -10);
    }
}

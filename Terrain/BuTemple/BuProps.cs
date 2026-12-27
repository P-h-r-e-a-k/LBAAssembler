using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.BuTemple;

// What moves in the Temple of Bù's three rooms, as bodies on an entity of their own (CitadelProps.InstallOwn): doors' leaves, barriers,
// the cargo lift, the gantry crane's bridge with the engine on its hook, the cargo tug and its trolleys, the saucer on bay 2's hoist
// (the game's, as it stands, dark and lit), the conveyor's crate, a sun plate's light. The rooms themselves are bricks (BuTemple).
internal static class BuProps
{
    public const int HoldLeaf = 1, BoomDown = 2, BoomUp = 3, StoneLeaf = 4, BlastLeaf = 5, Bars = 6, Lift = 7, Crane = 8, Tug = 9, SaucerDark = 10, SaucerLit = 11,
        PlateLit = 12, Crate = 13, Coupling = 14, Cart = 15, Broom = 16, BoomDownZ = 17, BoomUpZ = 18;
    private const int SaucerOff = 70, SaucerOn = 72;
    private static int entity = -1;
    private static string? madeIn;
    // (made once a game folder; again in another)
    public static int Entity(string gameDirectory) { if (madeIn != gameDirectory) { Log = Install(gameDirectory); madeIn = gameDirectory; } return entity; }
    public static List<string> Log = new();

    // each one's box: what of it stops a walker or the car (null: its body's own)
    private static short[] BoxOf(int x, int y, int z) => new short[] { (short)-x, 0, (short)-z, (short)x, (short)y, (short)z };

    public static List<string> Install(string gameDirectory)
    {
        var palette = HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(0);
        var bodies = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
        int Col(int r, int g, int b) => Citadel.CitadelMuseum.Nearest(palette, r, g, b);
        int steel = Col(104, 112, 124), dark = Col(52, 58, 68), yellow = Col(214, 176, 52), black = Col(30, 30, 34), red = Col(200, 50, 40), white = Col(220, 220, 214),
            stone = Col(186, 160, 116), stoneDark = Col(140, 118, 84), wood = Col(150, 120, 70), teal = Col(74, 116, 128), amber = Col(255, 190, 90), brass = Col(190, 150, 60),
            green = Col(110, 140, 100);
        CarMesh New(string name) => new(name, new[] { -1 }) { Light = 0.9f };
        Body Boom(byte[] h, bool up, bool alongZ)
        {
            var m = New("boom");
            Vector3 T(float x, float y, float z) => alongZ ? new(z, y, x) : new(x, y, z);
            for (var k = 0; k < 10; k++)
                m.Box(0, up ? T(-1400 + k * 30, 460 + k * 250, 0) : T(-1150 + k * 256, 330, 0), up ? T(70, 256, 50) : T(256, 70, 50), (k & 1) == 0 ? red : white);
            m.Box(0, T(-1400, 330, 0), T(240, 200, 160), dark);
            return m.ToBody(h);
        }
        var list = new List<(int, string, Func<byte[], Body>, short[]?)>
        {
            // the hold's door's leaf: 1330 wide, seven layers high, ribbed, a warning band along its foot
            (HoldLeaf, "a leaf of the freighter's hold's door", h =>
            {
                var m = New("hold leaf");
                m.Box(0, new(0, 896, 0), new(1330, 1792, 50), teal);
                for (var k = -2; k <= 2; k++) m.Box(0, new(k * 260, 960, 34), new(60, 1500, 24), dark);
                for (var k = -4; k <= 4; k++) m.Box(0, new(k * 148, 90, 36), new(74, 150, 16), (k & 1) == 0 ? yellow : black);
                return m.ToBody(h);
            }, null),
            // a barrier's boom across a five-cell lane (down: it stops the car), and lifted on its post; along x, and along z
            (BoomDown, "a barrier's boom, down", h => Boom(h, false, false), new short[] { -1300, 0, -120, 1300, 700, 120 }),
            (BoomUp, "a barrier's boom, up", h => Boom(h, true, false), new short[] { -1500, 0, -60, -1300, 400, 60 }),
            (BoomDownZ, "a barrier's boom, down (along z)", h => Boom(h, false, true), new short[] { -120, 0, -1300, 120, 700, 1300 }),
            (BoomUpZ, "a barrier's boom, up (along z)", h => Boom(h, true, true), new short[] { -60, 0, -1500, 60, 400, -1300 }),
            // the Great Doors' leaf: stone, 1300 long (along z), eight layers high, a sun cut in it
            (StoneLeaf, "a leaf of the Great Doors", h =>
            {
                var m = New("stone leaf");
                m.Box(0, new(0, 1024, 0), new(220, 2048, 1290), stone);
                m.Box(0, new(120, 1024, 0), new(30, 1800, 1050), stoneDark);
                m.Box(0, new(140, 1250, 0), new(24, 420, 420), brass);
                foreach (var a in Enumerable.Range(0, 8)) m.Box(0, new(140, 1250 + 360 * MathF.Sin(a * MathF.PI / 4), 360 * MathF.Cos(a * MathF.PI / 4)), new(20, 90, 90), brass);
                m.Box(0, new(0, 60, 0), new(260, 120, 1290), stoneDark);
                return m.ToBody(h);
            }, new short[] { -160, 0, -645, 160, 2048, 645 }),
            // the Blast Door's leaf: steel, 1300 long (along x), eight layers high
            (BlastLeaf, "a leaf of the Blast Door", h =>
            {
                var m = New("blast leaf");
                m.Box(0, new(0, 1024, 0), new(1290, 2048, 160), steel);
                for (var k = -1; k <= 1; k++) m.Box(0, new(0, 1024 + k * 600, 90), new(1200, 90, 30), dark);
                for (var k = -4; k <= 4; k++) m.Box(0, new(k * 143, 110, 92), new(72, 220, 16), (k & 1) == 0 ? yellow : black);
                return m.ToBody(h);
            }, new short[] { -645, 0, -120, 645, 2048, 120 }),
            // the Sanctum's gate: bronze bars three cells wide (along x)
            (Bars, "the Sanctum's gate", h =>
            {
                var m = New("bars");
                for (var k = -5; k <= 5; k++) m.Box(0, new(k * 140, 700, 0), new(44, 1400, 44), brass);
                foreach (var y in new[] { 120f, 700, 1340 }) m.Box(0, new(0, y, 0), new(1536, 60, 60), brass);
                return m.ToBody(h);
            }, new short[] { -768, 0, -80, 768, 1400, 80 }),
            // the cargo lift's platform, a pallet of crates on it
            (Lift, "the cargo lift's platform", h =>
            {
                var m = New("lift");
                m.Box(0, new(0, -40, 0), new(1900, 80, 2300), steel, yellow);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) m.Box(0, new(sx * 900, 300, sz * 1100), new(60, 600, 60), yellow);
                m.Box(0, new(-300, 30, -300), new(900, 60, 900), wood);
                m.Box(0, new(-480, 250, -480), new(440, 380, 440), wood); m.Box(0, new(-40, 230, -420), new(400, 340, 400), green); m.Box(0, new(-300, 600, -420), new(420, 320, 400), wood);
                return m.ToBody(h);
            }, new short[] { -100, -80, -100, 100, 0, 100 }),
            // the gantry crane's bridge (nine cells across, along x) with its trolley, cable and hook, a saucer's engine hanging from it
            (Crane, "the gantry crane's bridge", h =>
            {
                var m = New("crane");
                m.Box(0, new(0, 60, 0), new(4700, 160, 220), yellow);
                foreach (var s in new[] { -1, 1 }) m.Box(0, new(s * 2300, 0, 0), new(180, 120, 420), dark);
                m.Box(0, new(300, -80, 0), new(420, 200, 360), dark);
                m.Box(0, new(300, -700, 0), new(30, 1100, 30), black);
                m.Box(0, new(300, -1300, 0), new(160, 120, 60), steel);
                m.Box(0, new(300, -1650, 0), new(420, 520, 420), steel); m.Box(0, new(300, -1980, 0), new(520, 160, 520), dark); m.Box(0, new(300, -1500, 0), new(470, 70, 470), brass);
                return m.ToBody(h);
            }, new short[] { -100, 0, -100, 100, 100, 100 }),
            // the cargo tug with its driver's seat and lamp, three trolleys of crates behind it (it heads towards -z, north)
            (Tug, "the cargo tug and its trolleys", h =>
            {
                var m = New("tug");
                m.Box(0, new(0, 170, -1100), new(420, 220, 620), yellow); m.Box(0, new(0, 330, -960), new(360, 200, 240), dark); m.Box(0, new(0, 300, -1380), new(300, 60, 60), amber);
                foreach (var (sx, sz) in new[] { (-1, -1300), (1, -1300), (-1, -900), (1, -900) }) m.Box(0, new(sx * 220, 70, sz), new(70, 140, 140), black);
                // (its driver: an Esmer's green head and shoulders over the seat)
                m.Box(0, new(0, 520, -940), new(240, 240, 180), green); m.Box(0, new(0, 720, -940), new(160, 160, 160), Col(150, 190, 120));
                for (var t = 0; t < 3; t++)
                {
                    var z = -420 + t * 560;
                    m.Box(0, new(0, 120, z), new(400, 60, 480), steel); m.Box(0, new(0, 60, z - 270), new(30, 30, 80), dark);
                    foreach (var (sx, sz) in new[] { (-1, -160), (1, -160), (-1, 160), (1, 160) }) m.Box(0, new(sx * 200, 50, z + sz), new(50, 100, 100), black);
                    m.Box(0, new(-70 + t * 30, 300, z), new(300 - t * 20, 300, 380), t == 1 ? green : wood);
                    if (t != 2) m.Box(0, new(60, 540, z + 40), new(220, 180, 240), t == 0 ? Col(60, 100, 150) : wood);
                }
                return m.ToBody(h);
            }, new short[] { -100, 0, -100, 100, 100, 100 }),
            (SaucerDark, "the saucer on bay 2's hoist, dark", h => HangarProps.Still(h, "the hoist's saucer", bodies.Read(SaucerOff), 0.9f).ToBody(h), new short[] { -100, 0, -100, 100, 100, 100 }),
            (SaucerLit, "the saucer on bay 2's hoist, lit", h => HangarProps.Still(h, "the hoist's saucer", bodies.Read(SaucerOn), 0.9f).ToBody(h), new short[] { -100, 0, -100, 100, 100, 100 }),
            // a sun plate's light: a ring and a disc of bright stone just over the floor
            (PlateLit, "a sun plate's light", h =>
            {
                var m = New("plate lit");
                m.Up(new[] { m.P(0, new(-420, 12, -420)), m.P(0, new(-420, 12, 420)), m.P(0, new(420, 12, 420)), m.P(0, new(420, 12, -420)) }, amber, unlit: true);
                foreach (var (x, z, w, d) in new[] { (0f, -640f, 1380f, 60f), (0, 640, 1380, 60), (-640, 0, 60, 1220), (640, 0, 60, 1220) })
                    m.Up(new[] { m.P(0, new(x - w / 2, 12, z - d / 2)), m.P(0, new(x - w / 2, 12, z + d / 2)), m.P(0, new(x + w / 2, 12, z + d / 2)), m.P(0, new(x + w / 2, 12, z - d / 2)) }, amber, unlit: true);
                return m.ToBody(h);
            }, new short[] { -50, 0, -50, 50, 20, 50 }),
            (Crate, "a crate on the conveyor", h => { var m = New("crate"); m.Box(0, new(0, 160, 0), new(330, 320, 330), wood); m.Box(0, new(0, 160, 0), new(346, 60, 346), dark); return m.ToBody(h); }, new short[] { -60, 0, -60, 60, 100, 60 }),
            (Coupling, "the flux coupling", h => { var m = New("coupling"); m.Box(0, new(0, 60, 0), new(90, 120, 90), brass); m.Box(0, new(0, 60, 0), new(200, 50, 50), steel); m.Box(0, new(0, 130, 0), new(50, 30, 50), red); return m.ToBody(h); }, null),
            // the miner's cart, stranded: a tub on four wheels (the miner stands in it)
            (Cart, "the miner's cart", h =>
            {
                var m = New("cart");
                foreach (var s in new[] { -1, 1 }) { m.Box(0, new(s * 260, 300, 0), new(40, 360, 760), Col(110, 80, 60)); m.Box(0, new(0, 300, s * 380), new(560, 360, 40), Col(110, 80, 60)); }
                m.Box(0, new(0, 130, 0), new(520, 40, 720), dark);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) m.Box(0, new(sx * 290, 70, sz * 240), new(50, 140, 140), black);
                m.Box(0, new(0, 480, 0), new(600, 30, 800), brass);
                return m.ToBody(h);
            }, new short[] { -300, 0, -400, 300, 500, 400 }),
            (Broom, "a broom's worth of nothing", h => { var m = New("nothing"); m.Box(0, new(0, 5, 0), new(4, 4, 4), dark); return m.ToBody(h); }, new short[] { -20, 0, -20, 20, 20, 20 }),
        };
        var (e, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, "the Temple of Bù's moving things", list);
        entity = e;
        return new() { line };
    }

    // one of them as an actor: nothing walks into it unless `stops`; `moves`: its track carries it (goto_point_3d)
    public static Scenes.SceneActorModel Actor(string gameDirectory, int generic, int x, int y, int z, int beta = 0, bool stops = false, bool moves = false)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z, beta);
        a.Entity = Entity(gameDirectory); a.Move = 3; a.HitForce = 0;
        if (!stops) a.Armor = RaceTrackStory.WalkOverArmour;
        if (moves) a.Flags |= (1u << 14) | (1u << 19);
        return a;
    }
}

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
    public const int CrateUp = 256;
    private const int SaucerOff = 70, SaucerOn = 72, TugDriver = 46;
    private static int entity = -1;
    private static string? madeIn;
    // (made once a game folder; again in another)
    public static int Entity(string gameDirectory) { if (madeIn != gameDirectory) { Log = Install(gameDirectory); madeIn = gameDirectory; } return entity; }
    public static List<string> Log = new();

    // each one's box: what of it stops a walker or the car (null: its body's own)
    private static short[] BoxOf(int x, int y, int z) => new short[] { (short)-x, 0, (short)-z, (short)x, (short)y, (short)z };

    public static List<string> Install(string gameDirectory)
    {
        var (e, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, "the Temple of Bù's moving things", Bodies(gameDirectory));
        entity = e;
        return new() { line };
    }

    // each of them: its number, what it is, its model, its box
    internal static List<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> Bodies(string gameDirectory)
    {
        var bodies = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
        // (the ramps of the interiors' palette, each from low down it: these rooms are lit by their lamps, and a prop at a colour's full
        // brightness stood out of them as if it glowed -- the bricks' own tones, 2026-12-27)
        const int steel = 13 * 16 + 4, dark = 13 * 16 + 1, yellow = 6 * 16 + 5, black = 13 * 16, red = 4 * 16 + 6, white = 14 * 16 + 8, stone = 2 * 16 + 1, stoneDark = 1 * 16 + 9,
            wood = 1 * 16 + 6, woodDark = 1 * 16 + 2, teal = 11 * 16 + 4, amber = 6 * 16 + 11, gold = 6 * 16 + 6, brass = 6 * 16 + 4, green = 7 * 16 + 4, blue = 12 * 16 + 3;
        // (every box bevelled, each face with corners of its own: CarMesh.Rounded)
        CarMesh New(string name, float light = 0.6f) => new(name, new[] { -1 }) { Light = light, Rounded = true, Limit = Body.RacingLimit };
        // small flat things: a hard-edged box
        void Hard(CarMesh m, Vector3 c, Vector3 size, int colour, float light = 0.6f) => HotelKit.HardBox(m, c, size, new Finish(colour, light));
        // a crate: planed boards, a darker band round its middle, its lid a little proud of them -- one on top of the other, none laid over
        // another: a body's polygons are drawn farthest corner first, and a band laid round a box had the box's side drawn over it
        void Packed(CarMesh m, Vector3 c, Vector3 size, int colour)
        {
            float y0 = c.Y - size.Y / 2, band = size.Y * 0.1f, low = size.Y * 0.4f, lid = size.Y * 0.18f, up = size.Y - low - band - lid;
            void Part(float from, float tall, float proud, int col, float light, bool top)
            {
                var at = new Vector3(c.X, y0 + from + tall / 2, c.Z);
                var s = new Vector3(size.X + proud, tall, size.Z + proud);
                if (top) HotelKit.BevelBox(m, at, s, MathF.Min(tall * 0.35f, 16), new Finish(col, light));
                else HotelKit.HardBox(m, at, s, new Finish(col, light));
            }
            var trim = colour == wood ? woodDark : dark;
            Part(0, low, 0, colour, 0.6f, false); Part(low, band, 12, trim, 0.5f, false); Part(low + band, up, 0, colour, 0.6f, false); Part(size.Y - lid, lid, 12, colour, 0.65f, true);
        }
        // something round on `axis`, `r` its radius and `w` its length, its ends flat (a small one, of eight sides, a plain drum)
        void Round(CarMesh m, Vector3 c, Vector3 axis, float r, float w, int side, int end, int n = 10, float light = 0.6f)
        {
            var u = axis == Vector3.UnitY ? Vector3.UnitX : Vector3.UnitY;
            var v = axis == Vector3.UnitX ? Vector3.UnitZ : axis == Vector3.UnitY ? Vector3.UnitZ : Vector3.UnitX;
            float h = w / 2, b = MathF.Min(r * 0.18f, h * 0.5f);
            if (n <= 8) HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r, -h), (r, h), (0f, h) }, n, k => new Finish(k == 1 ? side : end, light));
            else HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r - b, -h), (r - b, -h), (r, b - h), (r, h - b), (r - b, h), (r - b, h), (0f, h) }, n, k => new Finish(k is 0 or 6 ? end : side, light));
        }
        Body Boom(byte[] h, bool up, bool alongZ)
        {
            var m = New("boom");
            Vector3 T(float x, float y, float z) => alongZ ? new(z, y, x) : new(x, y, z);
            for (var k = 0; k < 10; k++)
                m.Box(0, up ? T(-1400 + k * 30, 460 + k * 250, 0) : T(-1150 + k * 256, 330, 0), up ? T(70, 256, 50) : T(256, 70, 50), (k & 1) == 0 ? red : white);
            m.Box(0, T(-1400, 330, 0), T(240, 200, 160), dark);
            return m.ToBody(h);
        }
        return new()
        {
            // the hold's door's leaf: 1330 wide, seven layers high, ribbed, a warning band along its foot
            (HoldLeaf, "a leaf of the freighter's hold's door", h =>
            {
                var m = New("hold leaf");
                m.Box(0, new(0, 896, 0), new(1330, 1792, 50), teal);
                for (var k = -2; k <= 2; k++) m.Box(0, new(k * 260, 960, 34), new(60, 1500, 24), dark);
                for (var k = -8; k <= 8; k++) Hard(m, new(k * 78, 90, 36), new(78, 150, 16), (k & 1) == 0 ? yellow : black);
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
                var m = New("stone leaf", 0.62f);
                m.Box(0, new(0, 1024, 0), new(220, 2048, 1290), stone);
                // (a panel sunk in a border of the darker stone, and Bù's sun on it: a disc, a ring and its rays)
                HotelKit.RaisedPanel(m, new(112, 1070, 0), Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, 560, 900, 70, 40, 26, new Finish(stoneDark, 0.6f), new Finish(stone, 0.55f));
                Round(m, new(146, 1250, 0), Vector3.UnitX, 190, 40, brass, brass, 16, 0.7f);
                Round(m, new(170, 1250, 0), Vector3.UnitX, 120, 24, gold, gold, 16, 0.8f);
                for (var a = 0; a < 12; a++)
                {
                    var (sin, cos) = MathF.SinCos(a * MathF.Tau / 12);
                    Vector3 At(float r, float side, float x) => new(x, 1250 + r * sin + side * cos, r * cos - side * sin);
                    var tip = (a & 1) == 0 ? 400 : 330;
                    HotelKit.Face(m, new Finish(brass, 0.75f), new Vector3(1, cos, -sin), At(225, 34, 140), At(tip, 0, 142), At(235, 0, 164));
                    HotelKit.Face(m, new Finish(brass, 0.6f), new Vector3(1, -cos, sin), At(225, -34, 140), At(235, 0, 164), At(tip, 0, 142));
                }
                m.Light = 0.55f;
                m.Box(0, new(0, 60, 0), new(260, 120, 1290), stoneDark);
                return m.ToBody(h);
            }, new short[] { -160, 0, -645, 160, 2048, 645 }),
            // the Blast Door's leaf: steel, 1300 long (along x), eight layers high
            (BlastLeaf, "a leaf of the Blast Door", h =>
            {
                var m = New("blast leaf");
                m.Box(0, new(0, 1024, 0), new(1290, 2048, 160), steel);
                for (var k = -1; k <= 1; k++) m.Box(0, new(0, 1024 + k * 600, 90), new(1200, 90, 30), dark);
                for (var k = -8; k <= 8; k++) Hard(m, new(k * 75, 110, 92), new(75, 180, 16), (k & 1) == 0 ? yellow : black);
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
                var m = New("lift", 0.5f);
                m.Box(0, new(0, -40, 0), new(1900, 80, 2300), steel);
                // (a warning edge round its top, inside it the chequer plate's two halves)
                foreach (var t in new[] { -1, 1 })
                {
                    for (var k = -6; k <= 6; k++) Hard(m, new(k * 142, 3, t * 1100), new(142, 6, 70), (k & 1) == 0 ? yellow : black, 0.5f);
                    Hard(m, new(0, 2, t * 520), new(1700, 5, 990), dark, 0.55f);
                }
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { m.Light = 0.55f; m.Box(0, new(sx * 900, 300, sz * 1100), new(60, 600, 60), yellow); }
                for (var k = -1; k <= 1; k++) Hard(m, new(-300, 24, -300 + k * 340), new(960, 48, 180), woodDark);
                Packed(m, new(-480, 240, -480), new(440, 380, 440), wood); Packed(m, new(-10, 220, -420), new(400, 340, 400), green); Packed(m, new(-440, 590, -460), new(400, 300, 380), wood);
                return m.ToBody(h);
            }, new short[] { -100, -80, -100, 100, 0, 100 }),
            // the gantry crane's bridge (nine cells across, along x) with its trolley, cable and hook, a saucer's engine hanging from it
            (Crane, "the gantry crane's bridge", h =>
            {
                var m = New("crane", 0.5f);
                // (a girder: two flanges and the web between them, its stiffeners; an end carriage at each rail)
                m.Box(0, new(0, 130, 0), new(4700, 34, 220), yellow); m.Box(0, new(0, 0, 0), new(4700, 34, 220), yellow);
                Hard(m, new(0, 65, 0), new(4680, 110, 60), yellow, 0.4f);
                for (var k = -7; k <= 7; k++) Hard(m, new(k * 300, 65, 0), new(24, 100, 180), yellow, 0.45f);
                m.Light = 0.5f;
                foreach (var t in new[] { -1, 1 }) m.Box(0, new(t * 2300, -30, 0), new(180, 120, 420), dark);
                m.Box(0, new(300, -90, 0), new(420, 180, 360), dark);
                Round(m, new(300, -200, 0), Vector3.UnitX, 90, 260, steel, dark);
                foreach (var t in new[] { -1, 1 }) Hard(m, new(300 + t * 40, -740, 0), new(16, 1100, 16), black);
                m.Box(0, new(300, -1310, 0), new(170, 130, 70), yellow);
                // (a saucer's engine on the hook: its bell, its throat and the ring it is slung by)
                HotelKit.Lathe(m, new(300, -1650, 0), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
                    new[] { (0f, -360f), (230f, -360f), (270f, -350f), (240f, -200f), (170f, -80f), (170f, -80f), (225f, -60f), (225f, 170f), (225f, 170f), (170f, 200f), (110f, 260f), (0f, 262f) },
                    14, k => k <= 1 ? new Finish(dark, 0.4f) : k is 6 or 7 ? new Finish(brass, 0.6f) : new Finish(steel, 0.6f));
                foreach (var t in new[] { -1, 1 }) Hard(m, new(300 + t * 60, -1380, 0), new(14, 90, 14), black);
                return m.ToBody(h);
            }, new short[] { -100, 0, -100, 100, 100, 100 }),
            // the cargo tug, its driver standing at the wheel, and its lamp, three trolleys of crates behind it (it heads towards -z, north)
            (Tug, "the cargo tug and its trolleys", h =>
            {
                var m = New("tug", 0.55f);
                // (the bonnet and its grille, the dashboard and its wheel, the step the driver stands on between two low sides)
                m.Box(0, new(0, 190, -1215), new(420, 220, 390), yellow);
                for (var k = -2; k <= 2; k++) Hard(m, new(k * 56, 200, -1414), new(26, 110, 14), black);
                foreach (var t in new[] { -1, 1 }) Round(m, new(t * 165, 200, -1412), Vector3.UnitZ, 34, 24, steel, gold, 8, 0.8f);
                m.Light = 0.5f;
                m.Box(0, new(0, 350, -1030), new(380, 360, 60), dark);
                Round(m, new(0, 540, -975), Vector3.UnitY, 105, 24, black, black);
                Hard(m, new(0, 90, -895), new(420, 50, 220), steel);
                foreach (var t in new[] { -1, 1 }) Hard(m, new(t * 200, 200, -895), new(24, 190, 220), yellow, 0.55f);
                foreach (var (sx, sz) in new[] { (-1, -1310), (1, -1310), (-1, -890), (1, -890) }) Round(m, new(sx * 215, 75, sz), Vector3.UnitX, 75, 70, black, steel);
                // (its driver: the game's Esmer in light green, facing the way it goes)
                m.Light = 0.85f;
                HangarProps.Stand(m, bodies.Read(TugDriver), v => new(-v.X, 115 + v.Y, -880 - v.Z), 1);
                for (var t = 0; t < 3; t++)
                {
                    var z = -420 + t * 560;
                    Hard(m, new(0, 125, z), new(400, 44, 480), steel, 0.5f); Hard(m, new(0, 110, z - 270), new(30, 24, 90), dark);
                    foreach (var (sx, sz) in new[] { (-1, -160), (1, -160), (-1, 160), (1, 160) }) Round(m, new(sx * 180, 52, z + sz), Vector3.UnitX, 52, 44, black, dark, 8);
                    Packed(m, new(-60 + t * 30, 297, z), new(270 - t * 20, 300, 380), t == 1 ? green : wood);
                    if (t != 2) Packed(m, new(-40 + t * 60, 537, z + 40), new(220, 180, 240), t == 0 ? blue : wood);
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
            // (its place a layer over the belt it rides on, itself that much lower: the belt's own bricks in front of it, of its place's layer
            // and up, were drawn over it)
            (Crate, "a crate on the conveyor", h => { var m = New("crate"); Packed(m, new(0, 160 - CrateUp, 0), new(330, 320, 330), wood); return m.ToBody(h); }, new short[] { -60, -CrateUp, -60, 60, 100 - CrateUp, 60 }),
            (Coupling, "the flux coupling", h =>
            {
                var m = New("coupling", 0.75f);
                Round(m, new(0, 60, 0), Vector3.UnitY, 50, 120, brass, brass, 12, 0.75f); Round(m, new(0, 60, 0), Vector3.UnitX, 28, 200, steel, dark, 10, 0.75f); Round(m, new(0, 130, 0), Vector3.UnitY, 26, 30, red, red, 10, 0.8f);
                return m.ToBody(h);
            }, null),
            // the miner's cart, stranded: a tub on four wheels (the miner stands in it)
            (Cart, "the miner's cart", h =>
            {
                var m = New("cart", 0.7f);
                foreach (var t in new[] { -1, 1 })
                {
                    m.Box(0, new(t * 260, 300, 0), new(40, 360, 760), woodDark + 2); m.Box(0, new(0, 300, t * 380), new(560, 360, 40), woodDark + 2);
                    // (iron straps down its sides, and its rim)
                    foreach (var k in new[] { -1, 1 }) { Hard(m, new(t * 284, 300, k * 230), new(10, 340, 50), dark); Hard(m, new(k * 170, 300, t * 404), new(50, 340, 10), dark); }
                    Hard(m, new(t * 275, 486, 0), new(60, 24, 820), brass); Hard(m, new(0, 486, t * 385), new(500, 24, 50), brass);
                }
                Hard(m, new(0, 130, 0), new(520, 40, 720), dark);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) Round(m, new(sx * 290, 72, sz * 240), Vector3.UnitX, 72, 50, black, steel);
                return m.ToBody(h);
            }, new short[] { -300, 0, -400, 300, 500, 400 }),
            (Broom, "a broom's worth of nothing", h => { var m = New("nothing"); Hard(m, new(0, 5, 0), new(4, 4, 4), dark); return m.ToBody(h); }, new short[] { -20, 0, -20, 20, 20, 20 }),
        };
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

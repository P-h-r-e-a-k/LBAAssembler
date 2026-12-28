using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Coffee at the Imperial Hotel (the user, 2026-12-28: "look for places we can add a source of coffee for Twinsen to refil his flask with,
// perhaps a complimentary coffee machine in the Imperial hotel lobby, or a small coffee machine in each hotel room for example"): the
// lobby's, a brass tower with its eagle's ball on a marble-topped console, cups stacked either side and the house's card; and each
// room's, a small one in black lacquer on a cabinet, a cup under its spout. In the hotel's own finishes (HotelProps.Rooms), their backs to
// a wall at -z. What they do: RaceTrackStory.CoffeeStops.
internal static partial class HotelProps
{
    public const int CoffeeConsole = 203, RoomCoffee = 204;
    // (half their width and half their depth)
    public const int ConsoleWide = 480, ConsoleDeep = 225, RoomCoffeeWide = 235, RoomCoffeeDeep = 215;

    private static readonly Finish Copper = new(2 * 16 + 0, 0.8f), CoffeeRed = new(4 * 16 + 2, 0.85f), CoffeeBrown = new(1 * 16 + 1, 0.4f);

    // a cup on its foot, its coffee in it if `full`; on a saucer if `saucer`
    private static void Cup(CarMesh m, Vector3 at, bool full = false, bool saucer = false)
    {
        if (saucer)
        {
            HotelKit.Turned(m, at, new[] { (34f, 2f), (58f, 12f), (0f, 9f) }, 7, WhitePorcelain);
            at += Up * 8;
        }
        HotelKit.Lathe(m, at, Up, Right, Ahead, new[] { (22f, 0f), (37f, 20f), (42f, 60f), (0f, 48f) }, 7, k => full && k == 2 ? CoffeeBrown : WhitePorcelain);
        HotelKit.HardBox(m, at + new Vector3(50, 36, 0), new(28, 26, 10), WhitePorcelain);
    }
    // cups one in another, `high` of them
    private static void CupStack(CarMesh m, Vector3 at, int high) =>
        HotelKit.Turned(m, at, new[] { (22f, 0f), (37f, 20f) }.Concat(Enumerable.Range(0, high).SelectMany(k => new[] { (42f, 58f + k * 36), (36f, 60f + k * 36) })).Append((0f, 14f + high * 36)).ToArray(), 7, WhitePorcelain);

    // ---- the lobby's: a console of the hotel's marble and teal between gunmetal posts, two panelled doors; on it the tower -- a drum of
    // copper between brass collars, its dome and ball -- two spouts with their black handles, a gauge, steam's arms at its sides
    private static Body BuildCoffeeConsole(byte[] header)
    {
        var m = new CarMesh("the lobby's coffee", new[] { -1 }) { Limit = 1400 };
        const float W = ConsoleWide, D = ConsoleDeep, H = 640;
        HotelKit.BevelBox(m, new(0, H - 28, 0), new(2 * W, 56, 2 * D), 20, DarkStone, StoneTop, marbled: (7, 0), seed: 11);
        HotelKit.HardBox(m, new(0, H - 78, 0), new(2 * W - 70, 44, 2 * D - 60), GunMetal);
        HotelKit.HardBox(m, new(0, 330, -10), new(2 * W - 110, 460, 2 * D - 100), DeepTeal);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.RaisedPanel(m, new(s * 185, 330, D - 58), Right, Up, Ahead, 178, 218, 34, 26, 16, TealCloth);
            HotelKit.Orb(m, new(s * 32, 350, D - 32), 16, GiltLeaf, 5, 3);
        }
        HotelKit.HardBox(m, new(0, 70, 0), new(2 * W - 70, 60, 2 * D - 60), GunMetal);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            HotelKit.Post(m, new(sx * (W - 46), 0, sz * (D - 40)), H - 56, 26, 1, GunMetal, 5);

        // the tower
        var foot = new Vector3(0, H, -40);
        HotelKit.Turned(m, foot, new[] { (150f, 0f), (150f, 26f), (132f, 40f), (118f, 52f) }, 10, GiltLeaf);
        HotelKit.Turned(m, foot + Up * 50, new[] { (112f, 0f), (112f, 300f) }, 10, Copper);
        HotelKit.Turned(m, foot + Up * 180, new[] { (112f, 0f), (124f, 8f), (124f, 28f), (112f, 36f) }, 10, GiltLeaf);
        HotelKit.Turned(m, foot + Up * 345, new[] { (112f, 0f), (138f, 10f), (138f, 34f), (120f, 44f) }, 10, GiltLeaf);
        HotelKit.Turned(m, foot + Up * 388, new[] { (120f, 0f), (112f, 40f), (84f, 84f), (44f, 112f), (22f, 120f), (18f, 142f), (0f, 143f) }, 10, Copper);
        HotelKit.Orb(m, foot + Up * 562, 34, GiltLeaf, 8, 4);
        HotelKit.Rod(m, foot + Up * 590, foot + Up * 640, 9, GiltLeaf, 4);
        // (its gauge: a white dial in a gilt ring)
        HotelKit.Lathe(m, foot + new Vector3(0, 300, 104), Ahead, Right, Up, new[] { (44f, 0f), (44f, 18f), (32f, 22f), (0f, 20f) }, 8, k => k == 2 ? WhitePorcelain : GiltLeaf);
        HotelKit.Unlit(m, 3 * 16 + 1, Ahead, foot + new Vector3(-4, 296, 126), foot + new Vector3(4, 296, 126), foot + new Vector3(20, 320, 126), foot + new Vector3(14, 324, 126));
        // (the two spouts, their holders' handles out to the front, a cup under one)
        foreach (var s in new[] { -1f, 1f })
        {
            var group = foot + new Vector3(s * 58, 200, 96);
            HotelKit.Rod(m, group, group + new Vector3(0, 0, 66), 22, GiltLeaf, 6);
            HotelKit.Turned(m, group + new Vector3(0, -52, 58), new[] { (0f, 0f), (28f, 6f), (32f, 52f), (0f, 58f) }, 6, GunMetal);
            HotelKit.Rod(m, group + new Vector3(0, -26, 84), group + new Vector3(s * 22, -36, 172), 13, BlackLacquer, 5);
            HotelKit.Rod(m, group + new Vector3(0, -48, 58), group + new Vector3(0, -74, 58), 8, GiltLeaf, 4);
            // (the steam's arm at the side, its knob)
            HotelKit.Rod(m, foot + new Vector3(s * 108, 250, 20), foot + new Vector3(s * 176, 262, 40), 10, GiltLeaf, 4);
            HotelKit.Rod(m, foot + new Vector3(s * 172, 262, 40), foot + new Vector3(s * 186, 96, 72), 8, GunMetal, 4);
            HotelKit.Orb(m, foot + new Vector3(s * 184, 268, 42), 20, BlackLacquer, 5, 3);
        }
        HotelKit.HardBox(m, new(0, H + 16, 118), new(250, 32, 130), GunMetal, BlackLacquer);
        Cup(m, new(-58, H + 32, 118), full: true);
        // the cups stacked by it, a bowl of sugar, the house's card on its stand
        foreach (var (x, z, high) in new[] { (-262f, -80f, 4), (-352f, -40f, 3), (-268f, 20f, 2) })
            CupStack(m, new(x, H, z), high);
        HotelKit.Turned(m, new(262, H, -80), new[] { (0f, 0f), (30f, 2f), (54f, 34f), (52f, 68f), (30f, 92f), (0f, 98f) }, 7, WhitePorcelain);
        HotelKit.Orb(m, new(262, H + 104, -80), 12, GiltLeaf, 5, 3);
        Vector3 Card(float x, float y, float off = 0) => new Vector3(340, H, 70) + Vector3.Transform(new Vector3(x, y * 0.96f, -y * 0.28f + off), Matrix4x4.CreateRotationY(-0.25f));
        var facing = Vector3.Normalize(new Vector3(-0.2f, 0.28f, 0.95f));
        HotelKit.Face(m, GiltLeaf, facing, Card(-88, 0), Card(88, 0), Card(88, 150), Card(-88, 150));
        HotelKit.Face(m, GiltLeaf, -facing, Card(-88, 0), Card(88, 0), Card(88, 150), Card(-88, 150));
        HotelKit.Unlit(m, 3 * 16 + 14, facing, Card(-78, 10, 5), Card(78, 10, 5), Card(78, 140, 5), Card(-78, 140, 5));
        foreach (var (y, half) in new[] { (112f, 40f), (84f, 56f), (60f, 50f), (36f, 26f) })
            HotelKit.Unlit(m, y > 100 ? 4 * 16 + 5 : 3 * 16 + 3, facing, Card(-half, y - 5, 9), Card(half, y - 5, 9), Card(half, y + 6, 9), Card(-half, y + 6, 9));
        return m.ToBody(header);
    }

    // ---- a room's: a cabinet of the same marble and teal, its drawer and its door; the machine black, a red front, its water behind
    // glass, a green light on; a cup under the spout, one on its saucer, a dish of capsules
    private static Body BuildRoomCoffee(byte[] header)
    {
        var m = RoomMesh("a room's coffee");
        const float W = RoomCoffeeWide, D = RoomCoffeeDeep, H = 600;
        HotelKit.BevelBox(m, new(0, H - 25, 0), new(2 * W, 50, 2 * D), 18, DarkStone, StoneTop, marbled: (5, 0), seed: 17);
        HotelKit.HardBox(m, new(0, 322, -8), new(2 * W - 60, 456, 2 * D - 56), DeepTeal);
        HotelKit.RaisedPanel(m, new(0, 478, D - 34), Right, Up, Ahead, W - 48, 58, 18, 14, 10, TealCloth);
        HotelKit.RaisedPanel(m, new(0, 254, D - 34), Right, Up, Ahead, W - 48, 150, 30, 22, 14, TealCloth);
        HotelKit.Orb(m, new(0, 478, D - 14), 14, GiltLeaf, 6, 3);
        HotelKit.Orb(m, new(W - 82, 300, D - 14), 14, GiltLeaf, 6, 3);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            HotelKit.Turned(m, new(sx * (W - 46), 0, sz * (D - 44)), new[] { (0f, 0f), (22f, 0f), (34f, 30f), (24f, 60f), (34f, 96f), (0f, 98f) }, 6, GunMetal);

        // the machine: its base with the drip tray, its back, its head over the cup, its tank
        const float X = -55;
        HotelKit.BevelBox(m, new(X, H + 22, 6), new(210, 44, 280), 12, BlackLacquer);
        HotelKit.HardBox(m, new(X, H + 47, 84), new(150, 8, 104), GunMetal);
        HotelKit.BevelBox(m, new(X, H + 170, -72), new(210, 260, 124), 20, BlackLacquer);
        HotelKit.BevelBox(m, new(X, H + 262, 22), new(210, 118, 230), 26, CoffeeRed);
        HotelKit.HardBox(m, new(X, H + 160, 82), new(66, 90, 60), GunMetal);
        HotelKit.Rod(m, new(X, H + 116, 82), new(X, H + 98, 82), 10, GiltLeaf, 5);
        HotelKit.Rod(m, new(X - 60, H + 322, 40), new(X + 60, H + 322, 40), 13, GunMetal, 6);
        HotelKit.HardBox(m, new(X + 128, H + 160, -72), new(44, 220, 110), WhiteGlass, GunMetal);
        HotelKit.Unlit(m, 7 * 16 + 11, Ahead, new(X + 52, H + 258, 139), new(X + 74, H + 258, 139), new(X + 74, H + 280, 139), new(X + 52, H + 280, 139));
        HotelKit.Unlit(m, 6 * 16 + 12, Ahead, new(X - 74, H + 262, 139), new(X + 14, H + 262, 139), new(X + 14, H + 274, 139), new(X - 74, H + 274, 139));
        Cup(m, new(X, H + 51, 84), full: true);
        Cup(m, new(145, H, 90), saucer: true);
        // (the capsules in their dish)
        HotelKit.Turned(m, new(-190, H, 130), new[] { (0f, 0f), (20f, 0f), (36f, 26f), (30f, 26f), (0f, 14f) }, 7, WhitePorcelain);
        foreach (var (x, z, f) in new[] { (-200f, 126f, CoffeeRed), (-180f, 122f, GiltLeaf), (-188f, 144f, TealCloth) }) HotelKit.Orb(m, new(x, H + 30, z), 14, f, 5, 3);
        return m.ToBody(header);
    }
}

using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// The Moon post's four parcels (RaceTrackStory.MoonPost; the user, 2026-12-28, of the plan "make the moon more alive": "Let's make all of
// the moon changes. Go with all of your suggestions for it"): each of a shape of its own, so that the one by whoever has had his is the
// one that is gone from the quartermaster's floor -- the dispatcher's box, tied with a bow; the apron marshal's, small, square and heavy;
// the surveyor's, a roll twisted shut at both ends; the storeman's, flat and wide, stamped all over. All four together: by the counter,
// and, in Twinsen's inventory, as he carries them.
internal static class MoonPost
{
    private static readonly Finish Brown = new(36, 0.62f), Dark = new(34, 0.62f), Sand = new(229, 0.72f);
    private const int Cord = 23, Stamp = 70;
    private static void Oblong(CarMesh m, int colour, float x, float y, float z, float w, float d) => Mark(m, colour, Y, V(x - w / 2, y, z - d / 2), V(x + w / 2, y, z - d / 2), V(x + w / 2, y, z + d / 2), V(x - w / 2, y, z + d / 2));

    public static void Dispatch(CarMesh m) => Parcel(m, 270, 150, 210, Brown, Cord, false);

    // (square and heavy: a tape round it, and the two marks of what is in it)
    public static void Marshal(CarMesh m)
    {
        HotelKit.BevelBox(m, V(0, 76, 0), V(164, 152, 164), 14, Dark, null);
        HotelKit.Face(m, Dark, -Y, V(-82, 0, -82), V(82, 0, -82), V(82, 0, 82), V(-82, 0, 82));
        Oblong(m, Cord, 0, 154, 0, 140, 26);
        foreach (var s in new[] { -1f, 1f })
        {
            Mark(m, Cord, X * s, V(s * 84, 14, -13), V(s * 84, 138, -13), V(s * 84, 138, 13), V(s * 84, 14, 13));
            // (a plus and a minus)
            Mark(m, s > 0 ? GlowRed : Ink, Z * s, V(-30, 70, s * 84), V(30, 70, s * 84), V(30, 84, s * 84), V(-30, 84, s * 84));
            if (s > 0) Mark(m, GlowRed, Z, V(-7, 47, 85), V(7, 47, 85), V(7, 107, 85), V(-7, 107, 85));
        }
        Oblong(m, 61, 34, 156, 44, 56, 40);
        for (var k = 0; k < 2; k++) Oblong(m, Ink, 34, 157, 38 + 12 * k, 40, 4);
    }

    // (lying along x, a hand's breadth off its middle where the paper is twisted and tied)
    public static void Survey(CarMesh m)
    {
        const float r = 62, half = 210, lying = r + 5;
        HotelKit.Lathe(m, V(0, lying, 0), X, Z, Y, new[] { (0f, -half - 74), (46f, -half - 70), (17f, -half - 22), (r * 0.8f, -half), (r, -half + 26), (r, -half + 26), (r, half - 26), (r, half - 26), (r * 0.8f, half), (17f, half + 22), (46f, half + 70), (0f, half + 74) }, 12, k => k is 0 or 10 ? Dark : Sand);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Lathe(m, V(s * (half + 22), lying, 0), X, Z, Y, new[] { (16f, -9f), (25f, -5f), (25f, 5f), (16f, 9f) }, 8, _ => new Finish(Cord - 3, 0.6f));
            HotelKit.Lathe(m, V(s * 96, lying, 0), X, Z, Y, new[] { (r + 1, -7f), (r + 5, -4f), (r + 5, 4f), (r + 1, 7f) }, 12, _ => new Finish(Cord - 3, 0.6f));
        }
        Put(m, V(0, lying, 0), () => { Mark(m, 61, Y, V(-52, r - 2, -26), V(52, r - 2, -26), V(52, r + 3, 0), V(-52, r + 3, 0)); Mark(m, 61, Y, V(-52, r + 3, 0), V(52, r + 3, 0), V(52, r - 2, 26), V(-52, r - 2, 26)); for (var k = 0; k < 2; k++) Mark(m, Ink, Y, V(-38, r + 4, -12 + 14 * k), V(30, r + 4, -12 + 14 * k), V(30, r + 4, -7 + 14 * k), V(-38, r + 4, -7 + 14 * k)); }, 0, 16);
    }

    // (flat, wide, and everything on it that can be stamped)
    public static void Store(CarMesh m)
    {
        const float w = 370, h = 84, d = 290;
        HotelKit.BevelBox(m, V(0, h / 2, 0), V(w, h, d), 12, Sand, null);
        HotelKit.Face(m, Sand, -Y, V(-w / 2, 0, -d / 2), V(w / 2, 0, -d / 2), V(w / 2, 0, d / 2), V(-w / 2, 0, d / 2));
        foreach (var x in new[] { -96f, 96f })
        {
            Oblong(m, Cord, x, h + 2, 0, 10, d - 20);
            foreach (var s in new[] { -1f, 1f }) Mark(m, Cord, Z * s, V(x - 5, 8, s * (d / 2 + 2)), V(x + 5, 8, s * (d / 2 + 2)), V(x + 5, h - 8, s * (d / 2 + 2)), V(x - 5, h - 8, s * (d / 2 + 2)));
        }
        Oblong(m, 61, 0, h + 2, 40, 130, 90);
        for (var k = 0; k < 4; k++) Oblong(m, Ink, -8 + (k == 3 ? -20 : 0), h + 3, 12 + 18 * k, k == 3 ? 60 : 98, 5);
        foreach (var (x, z, t) in new[] { (-140f, 84f, 20f), (142f, -70f, -14f), (20f, -80f, 34f) })
            Put(m, V(x, h + 2, z), () => { Oblong(m, Stamp, 0, 0, 0, 62, 44); Oblong(m, Sand.Colour, 0, 1, 0, 48, 30); Oblong(m, Stamp, 0, 2, 0, 34, 8); }, t);
    }

    // the four of them, as they came off the lighter
    public static void All(CarMesh m)
    {
        Put(m, V(0, 0, -10), () => Store(m), 6);
        Put(m, V(-36, 85, -24), () => Dispatch(m), -12);
        Put(m, V(-22, 236, -20), () => Marshal(m), 24);
        Put(m, V(20, 0, 214), () => Survey(m), -8);
    }
}

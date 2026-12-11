using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's plants (180-209):
//   - kentia palms in great urns (two of them, each fronds its own way): a cream porcelain urn on a foot, gilt bands round its belly and
//     lip, the earth in it; three stems, a crown of arching fronds, each frond a rib with its leaflets folded down either side of it in
//     two greens -- at the room's back corners, the south-west corner and the bandstand's two back corners;
//   - roses on a pedestal (by the doors, either side): a fluted cream column with a gilt capital, a gilt vase on it, a dome of roses --
//     crimson, pink and white -- among their leaves.
// Their boxes: a palm's over its urn and out into its fronds at his height as far as the order it's drawn in with its neighbours allows
// (one box to a body, never turned, the same box wherever the palm stands): the first palm's 400 west of its urn's middle, east and north
// to its fronds' tips, 420 south -- further and the musicians' chairs would be drawn under the bandstand's back palm; the second's 950
// all round, short of its tips (1,180) -- further and the bandstand's front palm would be drawn over the settee below it; the roses' out
// to the dome of roses (the user, 2026-12-10: "There's also an issue where a lot of items don't have colission").
internal static partial class BallroomProps
{
    public const int PalmA = 180, PalmB = 181, RosesPedestal = 182;

    private static readonly Finish Porcelain = new(2 * 16 + 10, 0.55f), Earth = new(1 * 16 + 1, 0.6f), Frond = new(8 * 16 + 3, 1f), FrondPale = new(8 * 16 + 5, 1f),
        Stem = new(7 * 16 + 3, 0.9f), Leaf = new(8 * 16 + 2, 0.9f);

    // (where they stand: the room's back corners and its south-west corner on the floor, the bandstand's back corners on it; the roses
    // either side of the doors)
    private static IEnumerable<(int Generic, int X, int Y, int Z, int Beta)> PlantSpots => new[]
    {
        (PalmA, WestFace + 620, FloorY, NorthFace + 640, 0),
        (PalmB, EastEdge - 760, FloorY, NorthFace + 660, 1024),
        (PalmB, WestFace + 620, FloorY, SouthEdge - 700, 2048),
        (PalmA, WestFace + 520, BandTop, BandArea.Back + 520, 3072),
        (PalmB, WestFace + 520, BandTop, BandArea.Front - 520, 0),
        (RosesPedestal, DoorX - 2110, FloorY, NorthFace + 460, 0),
        (RosesPedestal, DoorX + 2110, FloorY, NorthFace + 460, 0),
    };

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> PlantsBodies => new (int, string, Func<byte[], Body>)[]
    {
        (PalmA, "a palm in its urn", h => BuildPalm(h, 1)),
        (PalmB, "a palm in its urn", h => BuildPalm(h, 2)),
        (RosesPedestal, "roses on a pedestal", BuildRoses),
    };

    private static short[]? PlantsBox(int generic) => generic switch
    {
        PalmA => new short[] { -400, 0, -1124, 1124, 1500, 420 },
        PalmB => new short[] { -950, 0, -950, 950, 1500, 950 },
        RosesPedestal => new short[] { -420, 0, -428, 420, 1500, 428 },
        _ => null,
    };

    internal static IEnumerable<Placement> PlantPlacements() => PlantSpots.Select(p => new Placement(Kind.Prop, p.Generic, p.X, p.Y, p.Z, p.Beta));

    // ---- a palm in its urn (seed: how its fronds fall)
    private static Body BuildPalm(byte[] header, int seed)
    {
        var m = Mesh("a palm in its urn");
        // the urn: a foot, a swelling belly, a waist, a rolled lip; gilt bands; the earth
        HotelKit.Turned(m, Vector3.Zero, new[]
        {
            (150f, 0f), (150f, 40f), (100f, 70f), (110f, 110f), (110f, 110f), (220f, 250f), (262f, 380f), (262f, 380f), (240f, 470f), (200f, 520f),
            (200f, 520f), (270f, 570f), (270f, 610f), (230f, 610f), (0f, 590f),
        }, 8, Porcelain);
        HotelKit.Lathe(m, Y * 360, Y, X, Z, new[] { (264f, 0f), (268f, 20f), (264f, 40f) }, 8, _ => Gilt);
        HotelKit.Lathe(m, Y * 560, Y, X, Z, new[] { (272f, 0f), (276f, 30f), (272f, 54f) }, 8, _ => GiltPale);
        HotelKit.Face(m, Earth, Y, new(-180, 592, -180), new(180, 592, -180), new(180, 592, 180), new(-180, 592, 180));
        // the stems, leaning out a little from the earth
        var rnd = new Random(seed * 31 + 7);
        var crowns = new List<Vector3>();
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + seed;
            var top = new Vector3(MathF.Cos(a) * 140, 1200 + k * 160, MathF.Sin(a) * 140);
            Tube(m, new[] { new Vector3(MathF.Cos(a) * 40, 590, MathF.Sin(a) * 40), (new Vector3(0, 900, 0) + top) / 2, top }, i => 28 - i * 6, 4, Stem);
            crowns.Add(top);
        }
        // the fronds: from each crown, arching out and down, each its own way round
        var fronds = 13;
        for (var k = 0; k < fronds; k++)
        {
            var crown = crowns[k % 3];
            var a = k * MathF.Tau / fronds + seed * 0.4f + (float)(rnd.NextDouble() - 0.5) * 0.3f;
            var reach = 820 + (float)rnd.NextDouble() * 300;
            var lift = 180 + (float)rnd.NextDouble() * 220;
            PalmFrond(m, crown, new Vector3(MathF.Cos(a), 0, MathF.Sin(a)), reach, lift, k);
        }
        return Done(m, header);
    }

    // A frond from `foot` out along `way` `reach` far, rising `lift` and drooping past it: its rib, its leaflets folded down either side
    // (the upper faces lit in two greens by turns -- the leaflets -- the undersides a shade darker)
    private static void PalmFrond(CarMesh m, Vector3 foot, Vector3 way, float reach, float lift, int seed)
    {
        const int Stations = 9;
        var side = Vector3.Normalize(Vector3.Cross(way, Y));
        var rib = Enumerable.Range(0, Stations).Select(i =>
        {
            var t = i / (float)(Stations - 1);
            return foot + way * (reach * t) + Y * (lift * MathF.Sin(t * MathF.PI * 0.8f) - reach * 0.6f * t * t);
        }).ToArray();
        // (its leaflets: the edge in and out by turns along it, so it reads as a comb of narrow leaves, not one paddle)
        float Width(int i) => i == 0 ? 16 : (i % 2 == 1 ? 1f : 0.5f) * 170 * MathF.Sin(MathF.PI * (i / (float)(Stations - 1)) * 0.9f + 0.15f);
        foreach (var under in new[] { false, true })
        {
            var f = under ? Leaf : Frond;
            m.Light = f.Light;
            var mid = rib.Select(p => m.P(0, p + Y * (under ? -6 : 0))).ToArray();
            var left = rib.Select((p, i) => m.P(0, p - side * Width(i) - Y * (Width(i) * 0.55f + (under ? 6 : 0)))).ToArray();
            var right = rib.Select((p, i) => m.P(0, p + side * Width(i) - Y * (Width(i) * 0.55f + (under ? 6 : 0)))).ToArray();
            for (var i = 0; i + 1 < Stations; i++)
            {
                var colour = (i + seed) % 2 == 0 ? f.Colour : under ? Leaf.Colour : FrondPale.Colour;
                var c = (rib[i] + rib[i + 1]) / 2;
                var up = under ? -Y : Y;
                m.In(new[] { mid[i], mid[i + 1], left[i + 1], left[i] }, colour, c + up * 1000 - side * 400);
                m.In(new[] { mid[i], right[i], right[i + 1], mid[i + 1] }, colour, c + up * 1000 + side * 400);
            }
        }
    }

    // ---- roses on a pedestal: a fluted cream column on a square plinth, a gilt capital, a gilt vase, a dome of roses among their leaves
    private static Body BuildRoses(byte[] header)
    {
        var m = Mesh("roses on a pedestal");
        HotelKit.BevelBox(m, Y * 70, new Vector3(380, 140, 380), 16, CreamMarble);
        HotelKit.Turned(m, Y * 140, new[]
        {
            (150f, 0f), (150f, 30f), (126f, 50f), (126f, 50f), (118f, 120f), (106f, 760f), (106f, 760f), (130f, 790f), (124f, 800f),
        }, 8, CreamMarble);
        // (its flutes: gilt lines up the column's front faces)
        for (var k = 0; k < 4; k++)
        {
            var a = (k - 1.5f) * 0.42f + MathF.PI / 4;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            HotelKit.Face(m, GiltPale, d, d * 121 + Y * 280 - Vector3.Cross(d, Y) * 8, d * 121 + Y * 280 + Vector3.Cross(d, Y) * 8, d * 109 + Y * 880 + Vector3.Cross(d, Y) * 8, d * 109 + Y * 880 - Vector3.Cross(d, Y) * 8);
        }
        HotelKit.BevelBox(m, Y * 975, new Vector3(320, 50, 320), 10, Gilt);
        HotelKit.Turned(m, Y * 1000, new[] { (90f, 0f), (60f, 40f), (60f, 70f), (130f, 150f), (150f, 230f), (126f, 280f), (150f, 300f) }, 8, Gilt);
        // the roses: a dome of blooms over the vase's mouth, leaves between them
        var rnd = new Random(11);
        var colours = new[] { new Finish(4 * 16 + 3, 1f), new Finish(5 * 16 + 9, 0.6f), new Finish(4 * 16 + 3, 1f), new Finish(2 * 16 + 11, 0.45f) };
        var blooms = 0;
        for (var ring = 0; ring < 3; ring++)
        {
            var n = ring == 0 ? 1 : ring == 1 ? 6 : 10;
            var r = ring * 120f;
            var y = 1360 - ring * ring * 34f;
            for (var k = 0; k < n; k++)
            {
                var a = k * MathF.Tau / n + ring * 0.4f;
                var c = new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
                var outward = ring == 0 ? Y : Vector3.Normalize(new Vector3(MathF.Cos(a), 1.1f - ring * 0.3f, MathF.Sin(a)));
                Rose(m, c, outward, 56, colours[(blooms++ + rnd.Next(2)) % colours.Length]);
                if (ring > 0)
                {
                    var l = c + new Vector3(MathF.Cos(a + 0.3f), 0, MathF.Sin(a + 0.3f)) * 70 - Y * 50;
                    HotelKit.Face(m, (k % 2 == 0) ? Leaf : Frond, Vector3.Normalize(outward + Y), l, l + new Vector3(MathF.Cos(a + 0.6f), -0.4f, MathF.Sin(a + 0.6f)) * 110, l + new Vector3(MathF.Cos(a), -0.2f, MathF.Sin(a)) * 120);
                }
            }
        }
        return Done(m, header);
    }

    // A rose at `c` looking `facing`: a cup of petals round a tight heart -- five round, rolled at its rim
    private static void Rose(CarMesh m, Vector3 c, Vector3 facing, float r, Finish f)
    {
        var u = Vector3.Normalize(Vector3.Cross(facing, MathF.Abs(facing.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(facing, u);
        HotelKit.Lathe(m, c - facing * r * 0.6f, facing, u, v, new[] { (0f, 0f), (r * 0.8f, r * 0.3f), (r, r * 0.75f), (r * 0.55f, r * 0.85f), (0f, r * 0.7f) }, 5, _ => f, 0.3f);
    }
}

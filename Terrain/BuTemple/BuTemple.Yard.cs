using System.Numerics;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 12, Bù Yard and the Launch Bay: the Esmers' repair yard in a cavern, built round the freighter Moonhauler. In on a gallery over
// the yard, down past the repair bays (the Bay Road), west along the Yard Road, north across the Launch Bay, past the loadmaster's
// barrier, up the cargo ramp and into the hold.
//   - The freighter: 32 cells by 15, its belly three layers off the deck on its legs, nose west, three engine bells east, the bridge's
//     blister on top at the nose, its hold a recess in its south side behind a door five cells wide.
//   - Bay 1 (a saucer stripped to its ribs under the gantry crane), bay 2 (the hoist), the engine test stand, down the Bay Road's west
//     side; the paint bay, the workshop's benches, the canteen and the cargo store along the south edge, all low: nothing before the road
//     stands higher than a car is hidden by.
internal static partial class BuTemple
{
    public const int YardL = 1, GalleryL = 5, HoldL = 5;
    // the north portal: cells x 52-56 of the north edge; where he comes in from the Undercroft
    public const int YardPortalX0 = 52, YardPortalX1 = 56, YardArrivalZ = 1150;
    // the staff door to the baths' passage: cells x 16-18 of the south edge; where he comes in from the passage (its zone four cells
    // wide and one deep) and from the game's spaceship's inside
    public const int StaffX0 = 16, StaffX1 = 18;
    public static readonly (int X, int Y, int Z) PassageArrival = (7936, BuRoom.TopOf(YardL), 31089), SpaceshipArrival = (9984, BuRoom.TopOf(YardL), 17408);
    // the freighter: its hull's cells, its hold's (a recess in its south side), the cargo ramp's
    public const int HullX0 = 2, HullX1 = 33, HullZ0 = 4, HullZ1 = 18, HullTop = 23, BellyL = 4;
    public const int HoldX0 = 16, HoldX1 = 22, HoldZ0 = 14, HoldZ1 = 18, HoldClear = 7;
    public const int CargoX0 = 17, CargoX1 = 21, CargoZ0 = 19, CargoZ1 = 22;
    // the loadmaster's barrier across the Launch Bay (cell row); the black car's box; the bays' middles (units); the crane's rails' top
    public const int BarrierZ = 30;
    public const int YardY = (YardL + 1) * 256, HoldY = (HoldL + 1) * 256, CraneY = 17 * 256;
    public static readonly (int X, int Z) BlackBox = (25 * 512 + 256, 37 * 512), Bay1 = (44 * 512 + 256, 8 * 512 + 256), Bay2 = (44 * 512 + 256, 23 * 512 + 256);

    private static readonly Vector3 Yellow = new(214, 176, 52), White = new(200, 200, 194), Black = new(34, 34, 38);

    // what is painted on the deck at (x, z): the lanes' edges and middle dashes, the barrier's line, the bays' boxes and numbers
    private static Vector3? DeckPaint(float x, float z)
    {
        bool Line(float v, float at) => v >= at && v < at + 44;
        bool In(float v, float a, float b) => v >= C(a) && v < C(b);
        // the Bay Road, the Yard Road, the Launch Bay: their edges
        if (In(z, 10, 42) && (Line(x, C(52) + 30) || Line(x, C(57) - 74))) return Yellow;
        if (In(z, 42, 47) && Line(x, C(57) - 74)) return Yellow;
        if (In(x, 17, 57) && Line(z, C(47) - 74)) return Yellow;
        if (In(x, 22, 52) && Line(z, C(42) + 30)) return Yellow;
        if (In(z, 24, 42) && Line(x, C(22) - 74)) return Yellow;
        if (In(z, 24, 47) && Line(x, C(17) + 30)) return Yellow;
        // their middles, dashed
        if (In(z, 10, 44) && MathF.Abs(x - C(54.5f)) < 16 && Tex.Wrap((int)z, 512) < 256) return White;
        if (In(x, 20, 54) && MathF.Abs(z - C(44.5f)) < 16 && Tex.Wrap((int)x, 512) < 256) return White;
        if (In(z, 24, 44) && MathF.Abs(x - C(19.5f)) < 16 && Tex.Wrap((int)z, 512) < 256) return White;
        // the barrier's line, and the chevrons at the cargo ramp's foot
        if (In(x, 17, 22) && z >= C(BarrierZ + 1) && z < C(BarrierZ + 1) + 90) return White;
        if (In(x, 17, 22) && In(z, 23, 24)) return Tex.Wrap((int)MathF.Floor((x + z) / 80), 2) == 0 ? Yellow : Black;
        // the black car's box, and the oil it left
        float bx = x - BlackBox.X, bz = z - BlackBox.Z;
        if (MathF.Abs(bx) < 800 && MathF.Abs(bz) < 1100)
        {
            var blot = MathF.Sqrt(bx * bx * 0.8f + (bz + 150) * (bz + 150)) + 90 * MathF.Sin(MathF.Atan2(bz, bx) * 5);
            if (blot < 300) return new Vector3(24, 22, 26);
            if (MathF.Abs(bx) > 756 || MathF.Abs(bz) > 1056) return White;
        }
        // the bays: a box round each, its number at its south-east corner
        foreach (var (x0, x1, z0, z1, n) in new[] { (40f, 49f, 4f, 13f, "1"), (40f, 49f, 19f, 28f, "2"), (39.5f, 48f, 33f, 39f, "3") })
        {
            if (x < C(x0) || x >= C(x1) || z < C(z0) || z >= C(z1)) continue;
            if (x < C(x0) + 36 || x >= C(x1) - 36 || z < C(z0) + 36 || z >= C(z1) - 36) return White;
            if (Ink(n, x - (C(x1) - 330), C(z1) - 90 - z, 44)) return White;
        }
        return null;
    }

    private static BuRoom Yard(Cast cast)
    {
        var r = new BuRoom(YardScene, "Yard") { SkyPart = 0.52f, KeyPart = 0.46f };
        var steel = Tex.Rgb(108, 112, 122);
        var plates = Tex.Steel(steel, 512, 6, 2);
        var side = Tex.Steel(steel * 0.8f, 512, 6, 2);
        var deck = Tex.TopSide(Painted(plates, DeckPaint), side);
        r.Floor(2, 61, 1, 61, YardL, deck);
        r.Floor(49, 60, 1, 5, GalleryL, deck);
        r.Floor(YardPortalX0, YardPortalX1, 0, 0, GalleryL, deck);
        r.Floor(StaffX0, StaffX1, 62, 63, YardL, deck);
        r.RampSouth(52, 56, 6, 9, GalleryL, deck);
        Cheeks(r, 52, 56, 6, 9, GalleryL, deck);
        Parapet(r, 49, 50, 5, GalleryL, deck); Parapet(r, 58, 60, 5, GalleryL, deck);
        // (the gallery's west edge: a rail, and nobody off it)
        Rail(r, V(C(49) + 30, BuRoom.TopOf(GalleryL), C(1)), V(C(49) + 30, BuRoom.TopOf(GalleryL), C(6) - 40), Yellow * 0.9f);
        r.Block(48, 48, YardL + 1, GalleryL + 2, 1, 5);

        Cavern(r);
        Moonhauler(r, deck);
        Bays(r);
        SouthSide(r);

        // the Launch Bay: the barrier's posts and the loadmaster's hut, the masts
        var post = Tex.Stripes(Yellow, Black, 70);
        foreach (var x in new[] { 16, 22 })
        {
            r.Add(post, PBox.Of(C(x) + 170, YardY, C(BarrierZ) + 170, C(x) + 342, YardY + 420, C(BarrierZ) + 342, 10));
            r.Glow(Tex.Plain(Red * 255), 1.5f, PBall.Of(V(C(x) + 256, YardY + 460, C(BarrierZ) + 256), 46));
            r.Block(x, x, YardL + 1, YardL + 2, BarrierZ, BarrierZ);
        }
        var hut = Tex.Steel(Tex.Rgb(170, 150, 80), 256, 4, 2);
        r.Lit(hut, (p, n) => p.Y > YardY + 420 && p.Y < YardY + 740 && MathF.Abs(n.Y) < 0.5f && Tex.Wrap((int)(p.X + p.Z), 512) > 90, new Vector3(255, 226, 150), 1.1f,
            new Prim[] { PBox.Of(C(23) + 60, YardY, C(29) + 40, C(25) - 60, YardY + 900, C(30) + 440, 16) });
        r.Add(Tex.Plain(70, 74, 82), PBox.Of(C(23) + 20, YardY + 900, C(29), C(25) - 20, YardY + 960, C(31) - 30, 10));
        r.Block(23, 24, YardL + 1, YardL + 4, 29, 30);
        Mast(r, 15, 26, YardY, 1700, Cold, 2800, 0.9f, 1);
        Mast(r, 15, 38, YardY, 1700, Cold, 2800, 0.8f, 1);
        Mast(r, 58, 14, YardY, 1500, Warm, 2600, 0.8f);
        Mast(r, 58, 30, YardY, 1500, Warm, 2600, 0.8f);
        Mast(r, 58, 45, YardY, 1500, Warm, 2600, 0.8f);
        Mast(r, 34, 48, YardY, 1300, Warm, 2400, 0.7f, 0, -1);
        // the yard hand's bucket by the black car's box
        Drum(r, BlackBox.X - 1000, YardY, BlackBox.Z + 500, Tex.Rgb(150, 60, 50), 80, 150);
        Seal(r);

        r.Start = (BuRoom.Mid(54), BuRoom.TopOf(GalleryL), YardArrivalZ + 300, 0);
        // back to the Undercroft: he comes out north of its Blast Door's zone
        r.Door(UndercroftScene, YardPortalX0 * 512, (YardPortalX1 + 1) * 512 - 1, 0, 2 * 512 - 1, BuRoom.TopOf(GalleryL), (BlastX0 * 512, BuRoom.TopOf(UndercroftLowerL), 62 * 512 - 150 - 1023));
        // the staff door, on foot: the passage to the baths, at its own north end
        r.Door(PassageScene, StaffX0 * 512, (StaffX1 + 1) * 512 - 1, 63 * 512, 64 * 512 - 1, BuRoom.TopOf(YardL), (8704, 256, 512));
        return r;
    }

    // the cavern's two back walls: rock, steel ribs bolted to it, a pipe run, the control tower against the north wall with its board
    private static void Cavern(BuRoom r)
    {
        var rock = Tex.Stone(Tex.Rgb(112, 102, 92), 1536, 768, 14, 0.2f, 0, 0.16f);
        float high = 25 * 256, portalTop = BuRoom.TopOf(GalleryL) + 8 * 256;
        r.Add(rock, PBox.Of(512, 0, 0, C(YardPortalX0), high, 512, 30));
        r.Add(rock, PBox.Of(C(YardPortalX1 + 1), 0, 0, C(62), high, 512, 30));
        r.Add(rock, PBox.Of(C(YardPortalX0), portalTop, 0, C(YardPortalX1 + 1), high, 512, 30));
        r.Add(rock, PBox.Of(512, 0, 512, 1024, high, C(62), 30));
        var rib = Tex.Steel(Tex.Rgb(82, 88, 98), 256, 5, 2);
        for (var x = 43; x <= 61; x += 6) if (x < YardPortalX0 - 1 || x > YardPortalX1 + 1) r.Add(rib, PBox.Of(C(x) + 150, YardY, 512, C(x) + 362, high, 640, 10));
        for (var z = 21; z <= 61; z += 8) r.Add(rib, PBox.Of(1024, YardY, C(z) + 150, 1152, high, C(z) + 362, 10));
        // the portal's frame, and the yard's name over it
        var frame = Tex.Stripes(Yellow, Black, 80);
        r.Add(frame, PBox.Of(C(YardPortalX0) - 90, BuRoom.TopOf(GalleryL), 430, C(YardPortalX0), portalTop, 560, 8));
        r.Add(frame, PBox.Of(C(YardPortalX1 + 1), BuRoom.TopOf(GalleryL), 430, C(YardPortalX1 + 1) + 90, portalTop, 560, 8));
        r.Add(Words(Tex.Plain(60, 66, 78), "BU YARD", 2, C(YardPortalX0) + 380, portalTop + 110, 44, White), PBox.Of(C(YardPortalX0) - 90, portalTop, 470, C(YardPortalX1 + 1) + 90, portalTop + 520, 560, 8));
        Pipe(r, V(C(40), 3900, 600), V(C(62), 3900, 600), 60, Tex.Rgb(140, 96, 60), 5);
        Pipe(r, V(1110, 3300, C(20)), V(1110, 3300, C(62)), 60, Tex.Rgb(140, 96, 60), 6);
        Strip(r, V(1180, 2500, C(40)), V(1180, 2500, C(44)), Cold, 2600, 0.6f);

        // the control tower: a shaft, the cabin's lit windows all round, the flight board on its south face
        var shaft = Tex.Steel(Tex.Rgb(120, 126, 132), 512, 6, 2);
        r.Add(shaft, PBox.Of(C(37) + 60, YardY, 560, C(39) - 60, 3700, C(3) - 60, 14));
        r.Lit(Tex.Steel(Tex.Rgb(150, 132, 70), 512, 6, 2), (p, n) => p.Y > 4000 && p.Y < 4420 && MathF.Abs(n.Y) < 0.5f && Tex.Wrap((int)(p.X + p.Z), 256) > 30, new Vector3(255, 226, 150), 1.3f,
            new Prim[] { PBox.Of(C(37) - 120, 3700, 540, C(39) + 120, 4700, C(3) + 120, 60) });
        r.Add(Tex.Plain(60, 64, 72), PRound.Of(V(C(38), 4700, C(2)), 20, 700, 8));
        r.Glow(Tex.Plain(Red * 255), 1.6f, PBall.Of(V(C(38), 5420, C(2)), 40));
        string[] board = { "MOON RUN   LOADING", "BAY 1      SPINE", "BAY 2      WAITS PART", "POD        SEE FITTER" };
        for (var k = 0; k < board.Length; k++)
        {
            var (line, foot) = (board[k], 2420 - k * 260);
            r.Lit(Tex.Plain(26, 28, 34), (p, n) => n.Z > 0.5f && Ink(line, p.X - (C(37) - 10), p.Y - foot, 13), k == 0 ? Amber * 255 : new Vector3(120, 220, 140), k == 0 ? 2.2f : 1.6f,
                new Prim[] { PBox.Of(C(37) - 60, foot - 90, C(3) - 70, C(40) + 240, foot + 170, C(3) - 20, 0) });
        }
        r.Block(37, 40, YardL + 1, 18, 1, 2);
    }

    // ---- the freighter
    private static void Moonhauler(BuRoom r, Surface deck)
    {
        float x0 = C(HullX0), x1 = C(HullX1 + 1), z0 = C(HullZ0), z1 = C(HullZ1 + 1), belly = BuRoom.TopOf(BellyL), top = 5380;
        float holdFloor = HoldY, holdTop = holdFloor + HoldClear * 256;
        var mid = V((x0 + x1) / 2, (belly + top) / 2, (z0 + z1) / 2);
        var paint = Tex.Rgb(74, 116, 128);
        var panels = Tex.Steel(paint, 1024, 8, 1, 0.1f);
        var inside = Tex.Steel(Tex.Rgb(150, 152, 140), 512, 6, 2);
        var stripes = Tex.Stripes(Yellow, Black, 90);
        var cream = Tex.Rgb(216, 204, 170);
        Surface skin = (p, n) =>
        {
            // the hold's inside: pale panels, a warning band along the foot of its walls
            if (p.X > C(HoldX0) + 2 && p.X < C(HoldX1 + 1) - 2 && p.Z > C(HoldZ0) - 2 && p.Z < z1 - 40 && p.Y < holdTop + 2)
                return n.Y < 0.5f && p.Y < holdFloor + 150 ? stripes(p, n) : n.Y < -0.5f ? inside(p, n) * 1.15f : inside(p, n);
            // the door's reveal
            if (p.X > C(CargoX0) - 2 && p.X < C(CargoX1 + 1) + 2 && p.Z >= z1 - 40 && p.Y < holdTop + 2 && MathF.Abs(n.Z) < 0.5f) return stripes(p, n);
            var c = panels(p, n);
            if (n.Y < -0.4f) return c * 0.55f;
            if (n.Z > 0.5f)
            {
                // round the door; the band; the name, the number, the Cup's chequered roundel
                if (p.X > C(HoldX0) - 100 && p.X < C(HoldX1 + 1) + 100 && p.Y < holdTop + 240 && p.Y > holdFloor - 130) return stripes(p, n);
                if (p.Y > 4050 && p.Y < 4190) return cream;
                if (Ink("MOONHAULER", p.X - C(24.4f), p.Y - 4350, 44) || Ink("MH-7", p.X - C(5.5f), p.Y - 4350, 44)) return cream;
                float dx = p.X - C(12.5f), dy = p.Y - 4560;
                if (dx * dx + dy * dy < 300 * 300)
                    return dx * dx + dy * dy > 262 * 262 ? cream : (((int)MathF.Floor(dx / 105) + (int)MathF.Floor(dy / 105)) & 1) == 0 ? Black : cream;
                // streaks of rust and soot down from the band
                c *= 0.9f + 0.14f * Tex.Noise(V(p.X, 0, 0), 70);
            }
            return c;
        };
        r.Cut(skin, new Prim[] { PBox.Of(x0, belly, z0, x1, top, z1, 420), PBall.Of(mid, V(9300, 2500, 5000)) }, new Prim[]
        {
            PBox.Of(C(HoldX0), holdFloor, C(HoldZ0), C(HoldX1 + 1), holdTop, z1 - 200, 0),
            PBox.Of(C(CargoX0), holdFloor, z1 - 400, C(CargoX1 + 1), holdTop, z1 + 300, 0),
        });
        r.Block(HullX0, HullX1, YardL + 1, HullTop, HullZ0, HullZ1);
        r.Floor(HoldX0, HoldX1, HoldZ0, HoldZ1, HoldL, Tex.TopSide(Painted(Tex.Steel(Tex.Rgb(120, 124, 128), 512, 6, 2), (x, z) =>
            x >= C(CargoX0) && x < C(CargoX1 + 1) && (z < C(HoldZ0) + 560 && z > C(HoldZ0) + 480 || MathF.Abs(x - C(CargoX0)) < 40 || MathF.Abs(x - C(CargoX1 + 1)) < 40) ? Yellow : null), deck), BellyL + 1);
        r.Open(HoldX0, HoldX1, HoldL + 1, HoldL + HoldClear, HoldZ0, HoldZ1);
        r.Block(HoldX0, HoldX0, HoldL + 1, HoldL + HoldClear, HoldZ1, HoldZ1);
        r.Block(HoldX1, HoldX1, HoldL + 1, HoldL + HoldClear, HoldZ1, HoldZ1);
        // the hold's lamps, and what is lashed down in it already (against its west wall)
        r.Lamp(C(19.5f), holdTop - 200, C(16), Warm * 1.1f, 2300);
        r.Glow(Tex.Plain(Warm * 255), 1.5f, PBox.Of(C(18), holdTop - 40, C(15), C(21), holdTop - 4, C(15) + 90, 6));
        Crate(r, C(16) + 40, holdFloor, C(14) + 40, 380, 300, 380, Tex.Rgb(150, 120, 70));
        Crate(r, C(16) + 40, holdFloor + 300, C(14) + 60, 340, 260, 340, Tex.Rgb(130, 136, 96));
        Drum(r, C(16) + 230, holdFloor, C(15) + 300, Tex.Rgb(60, 100, 150));
        r.Block(HoldX0, HoldX0, HoldL + 1, HoldL + 3, HoldZ0, HoldZ0 + 1);
        // the cargo ramp, a kerb's worth of nothing either side to keep the car on it
        r.RampSouth(CargoX0, CargoX1, CargoZ0, CargoZ1, HoldL, Tex.TopSide(Painted(Tex.Steel(Tex.Rgb(120, 124, 128), 256, 6, 2),
            (x, z) => MathF.Abs(x - C(CargoX0)) < 60 || MathF.Abs(x - C(CargoX1 + 1)) < 60 ? Yellow : null), deck));
        r.Block(CargoX0 - 1, CargoX0 - 1, YardL + 1, HoldL + 5, CargoZ0, CargoZ1);
        r.Block(CargoX1 + 1, CargoX1 + 1, YardL + 1, HoldL + 5, CargoZ0, CargoZ1);
        // the door's rail over it, outside (its two leaves run along it: BuProps)
        var dark = Tex.Plain(52, 58, 68);
        r.Add(dark, PBox.Of(C(14), holdTop + 250, z1 + 6, C(25), holdTop + 330, z1 + 110, 10));

        // the belly's ribs and its legs' struts and pads (the south ones: the others are behind it)
        for (var x = HullX0 + 2; x <= HullX1 - 1; x += 2)
            r.Add(dark, PBox.Of(C(x) - 50, belly - 90, z0 + 700, C(x) + 50, belly + 60, z1 - 260, 10), PBall.Of(mid - V(0, 60, 0), V(9300, 2500, 5000)));
        foreach (var x in new[] { 6.5f, 13.5f, 25.5f, 31f })
        {
            var foot = V(C(x), YardY, z1 - 300);
            r.Add(Tex.Plain(150, 152, 150), PRound.Along(foot + V(0, 60, 0), V(C(x), belly + 240, z1 - 900), 105, 150));
            r.Add(dark, PRound.Of(foot, 300, 70, 240));
        }
        // lit portholes, either side of the door
        foreach (var x in new[] { 7f, 8, 9, 10, 11, 12, 13, 14, 24.5f, 25.5f, 26.5f, 27.5f, 28.5f })
        {
            r.Add(dark, PRound.Along(V(C(x), 3700, z1 - 20), V(C(x), 3700, z1 + 6), 104));
            r.Glow(Tex.Plain(255, 226, 150), 1.5f, PRound.Along(V(C(x), 3700, z1 - 20), V(C(x), 3700, z1 + 14), 76));
        }
        // the gantry along the south side east of the door
        r.Add(Tex.Steel(Tex.Rgb(96, 100, 104), 256, 4, 2), PBox.Of(C(25), 3300, z1 - 10, C(31), 3340, z1 + 260, 4));
        Rail(r, V(C(25), 3340, z1 + 240), V(C(31), 3340, z1 + 240), Yellow * 0.9f, 200, 6);
        // on top: the bridge's blister at the nose with its band of windows, the spine, hatches, the aerial, the beacons
        var blister = V(x0 + 2900, top - 260, mid.Z);
        r.Lit((p, n) => skin(p, n) * 1.08f, (p, n) => p.Y > top + 150 && p.Y < top + 380 && Tex.Wrap((int)(MathF.Atan2(p.Z - blister.Z, p.X - blister.X) * 1200), 300) > 40,
            new Vector3(255, 226, 150), 1.4f, new Prim[] { PBall.Of(blister, V(1700, 900, 1900)) });
        r.Add(dark, PBox.Of(x0 + 4800, top - 40, mid.Z - 200, x1 - 1500, top + 90, mid.Z + 200, 30));
        foreach (var x in new[] { 13f, 19.5f, 26f })
            r.Add(Tex.Steel(paint * 1.12f, 512, 6, 1), PBox.Of(C(x) - 500, top - 30, mid.Z + 700, C(x) + 500, top + 40, mid.Z + 2100, 20));
        r.Add(dark, PRound.Of(V(x0 + 2900, top + 600, mid.Z), 18, 420, 6));
        r.Glow(Tex.Plain(Red * 255), 1.7f, PBall.Of(V(x0 + 2900, top + 1030, mid.Z), 44));
        r.Glow(Tex.Plain(Red * 255), 1.7f, PBall.Of(V(x1 - 900, top - 120, z1 - 900), 50));
        // the three engine bells at the east end, a dull glow in each
        foreach (var k in new[] { -1, 0, 1 })
        {
            var a = V(x1 - 500, mid.Y, mid.Z + k * 1500);
            var b = a + V(1500, 0, 0);
            r.Lit((p, n) => new Vector3(88, 84, 86) * (0.85f + 0.3f * Tex.Noise(p, 80)),
                (p, n) => Vector3.Dot(n, Vector3.Normalize(new Vector3(0, p.Y - a.Y, p.Z - a.Z) + V(0, 0.001f, 0))) < -0.3f, Amber * 200, 0.6f,
                new Prim[] { PRound.Along(a, b, 400, 640) }, new Prim[] { PRound.Along(a + V(500, 0, 0), b + V(40, 0, 0), 250, 580) });
        }
        r.Block(HullX1 + 1, HullX1 + 3, YardL + 1, 18, HullZ0 + 1, HullZ1 - 1);
        // the yard's lamps on her: two floods on the deck before her
        r.Lamp(C(10), 2300, C(22), Cold * 0.8f, 4200);
        r.Lamp(C(28), 2300, C(22), Cold * 0.8f, 4200);

        // the fuel tanks against the west wall, the hose across to her belly
        foreach (var z in new[] { 23.5f, 27f })
        {
            var tank = (Surface)((p, n) => (p.Y > 2300 && p.Y < 2450 ? Yellow : Tex.Rgb(150, 70, 56)) * (0.9f + 0.2f * Tex.Noise(p, 90)));
            r.Add(tank, PRound.Of(V(C(4.5f), YardY + 120, C(z)), 640, 2500));
            r.Add(tank, PBall.Of(V(C(4.5f), YardY + 2620, C(z)), V(640, 260, 640)));
            r.Add(Tex.Plain(60, 64, 72), PRound.Of(V(C(4.5f), YardY, C(z)), 700, 120));
        }
        r.Block(3, 5, YardL + 1, 13, 22, 28);
        Pipe(r, V(C(5.6f), 1500, C(22.6f)), V(C(7), 1420, C(19) + 40), 50, Tex.Rgb(40, 42, 48), 3);
        Pipe(r, V(C(5.6f), 700, C(23.4f)), V(C(5.6f), 1500, C(22.6f)), 50, Tex.Rgb(40, 42, 48), 1);
    }

    // ---- the repair bays down the Bay Road's west side
    private static void Bays(BuRoom r)
    {
        var dark = Tex.Plain(58, 62, 70);
        var hullPaint = Tex.Steel(Tex.Rgb(126, 150, 120), 400, 5, 2);
        // the gantry crane's rails over bays 1 and 2, on posts (its bridge and hook travel them: BuProps)
        foreach (var x in new[] { 39.5f, 48.5f })
        {
            r.Add(Tex.Steel(Tex.Rgb(170, 140, 50), 512, 5, 2), PBox.Of(C(x) - 60, CraneY - 130, C(3), C(x) + 60, CraneY, C(29), 10));
            foreach (var z in new[] { 3, 15, 28 })
            {
                r.Add(dark, PBox.Of(C(x) - 50, YardY, C(z) + 200, C(x) + 50, CraneY - 130, C(z) + 300, 8));
                r.Block((int)x, (int)x, YardL + 1, 16, z, z);
            }
        }
        // bay 1: a saucer stripped to its ribs on three stands, its plates stacked by it, its engine half out, a scaffold behind
        var c1 = V(Bay1.X, YardY + 620, Bay1.Z);
        r.Add(hullPaint, PBall.Of(c1, V(1750, 420, 1750)), PHalf.Of(c1 - V(0, 60, 0), Vector3.UnitY));
        for (var k = 0; k < 6; k++)
            r.Cut(Tex.Plain(150, 110, 70), new Prim[] { PBox.At(c1 + V(0, 300, 0), V(3500, 900, 46), 0).Turn(k * MathF.PI / 6), PBall.Of(c1, V(1700, 760, 1700)), PHalf.Of(c1 - V(0, 80, 0), -Vector3.UnitY) },
                new Prim[] { PBall.Of(c1, V(1610, 690, 1610)) });
        r.Cut(Tex.Plain(150, 110, 70), new Prim[] { PRound.Of(c1 + V(0, 250, 0), 1500, 50), }, new Prim[] { PRound.Of(c1 + V(0, 200, 0), 1420, 200) });
        r.Add(Tex.Plain(80, 84, 96), PBall.Of(c1 + V(0, 60, 0), V(520, 300, 520)));
        foreach (var a in new[] { 0.5f, 2.6f, 4.7f }) r.Add(dark, PRound.Of(V(c1.X + 1150 * MathF.Cos(a), YardY, c1.Z + 1150 * MathF.Sin(a)), 90, 280, 50));
        r.Add(Tex.Plain(92, 96, 104), PRound.Along(c1 + V(900, 150, 900), c1 + V(1750, 330, 1650), 240, 300));
        for (var k = 0; k < 5; k++) r.Add(hullPaint, PBox.Of(C(41) - 100 + k * 14, YardY + k * 46, C(12) - 60 + k * 9, C(41) + 560 + k * 14, YardY + k * 46 + 40, C(12) + 400 + k * 9, 16));
        var plank = Tex.Stone(Tex.Rgb(150, 120, 76), 700, 120, 5, 0.12f);
        foreach (var y in new[] { 1500f, 2400f }) r.Add(plank, PBox.Of(C(41), y, C(4) + 20, C(48), y + 40, C(4) + 330, 4));
        foreach (var x in new[] { 41f, 44.5f, 48 }) { r.Add(dark, PRound.Of(V(C(x), YardY, C(4) + 40), 22, 2500)); r.Add(dark, PRound.Of(V(C(x), YardY, C(4) + 310), 22, 2500)); }
        r.Block(41, 47, YardL + 1, YardL + 6, 5, 11);
        r.Block(41, 48, YardL + 1, YardL + 9, 4, 4);
        r.Lamp(Bay1.X, 2700, Bay1.Z + 600, Warm * 0.9f, 3300);

        // bay 2: the hoist's four posts and head frame (the saucer on it is the story's: it goes up and down)
        foreach (var x in new[] { 41, 47 })
            foreach (var z in new[] { 20, 26 })
            {
                r.Add(Tex.Stripes(Yellow, Black, 120), PBox.Of(C(x) + 190, YardY, C(z) + 190, C(x) + 322, YardY + 420, C(z) + 322, 8));
                r.Add(dark, PBox.Of(C(x) + 206, YardY + 420, C(z) + 206, C(x) + 306, 3100, C(z) + 306, 8));
                r.Block(x, x, YardL + 1, 11, z, z);
            }
        foreach (var z in new[] { 20, 26 }) r.Add(dark, PBox.Of(C(41) + 206, 3000, C(z) + 216, C(47) + 306, 3100, C(z) + 296, 8));
        r.Add(Tex.Plain(70, 60, 50), PBox.Of(C(43), YardY, C(22), C(46), YardY + 24, C(25), 10));
        r.Block(42, 46, YardL + 1, YardL + 8, 21, 25);
        r.Lamp(Bay2.X, 2800, Bay2.Z + 900, Warm * 0.9f, 3300);
        // (the customer's bench between the bay and the road)
        r.Add(Tex.Stone(Tex.Rgb(150, 120, 76), 400, 100, 5, 0.1f), PBox.Of(C(50) + 100, YardY + 150, C(22), C(50) + 330, YardY + 190, C(24), 8));
        foreach (var z in new[] { 22.2f, 23.8f }) r.Add(dark, PBox.Of(C(50) + 130, YardY, C(z) - 30, C(50) + 300, YardY + 150, C(z) + 30, 6));
        r.Block(50, 50, YardL + 1, YardL + 1, 22, 23);

        // the engine test stand: an engine on its bench running at a scorched plate, the lamp it burns by
        float ey = YardY + 720, ez = C(35.5f);
        r.Add(Tex.Steel(Tex.Rgb(96, 100, 108), 256, 5, 2), PBox.Of(C(42.5f), YardY, ez - 420, C(46), YardY + 330, ez + 420, 14));
        r.Add(dark, PBox.Of(C(43), YardY + 330, ez - 300, C(43.3f), ey - 200, ez + 300, 8)); r.Add(dark, PBox.Of(C(45.2f), YardY + 330, ez - 300, C(45.5f), ey - 200, ez + 300, 8));
        r.Add(Tex.Plain(120, 124, 130), PRound.Along(V(C(42.8f), ey, ez), V(C(45.8f), ey, ez), 300));
        r.Add(Tex.Plain(150, 110, 70), PRound.Along(V(C(43.6f), ey, ez), V(C(43.9f), ey, ez), 330)); r.Add(Tex.Plain(150, 110, 70), PRound.Along(V(C(44.8f), ey, ez), V(C(45.1f), ey, ez), 330));
        r.Add(Tex.Plain(80, 78, 82), PRound.Along(V(C(42.8f), ey, ez), V(C(42), ey, ez), 240, 420));
        r.Glow(Tex.Plain(255, 190, 90), 1.8f, PRound.Along(V(C(42), ey, ez), V(C(40.7f), ey, ez), 300, 70));
        r.Glow(Tex.Plain(160, 200, 255), 1.9f, PRound.Along(V(C(42), ey, ez), V(C(41.5f), ey, ez), 150, 60));
        r.Add((p, n) => Tex.Rgb(70, 66, 66) * (0.5f + 0.5f * MathF.Min(1, MathF.Sqrt((p.Y - ey) * (p.Y - ey) + (p.Z - ez) * (p.Z - ez)) / 600)), PBox.Of(C(40) + 40, YardY, ez - 700, C(40) + 130, YardY + 1300, ez + 700, 10));
        r.Lamp(C(41.2f), ey + 100, ez + 200, Amber * 1.1f, 2400);
        r.Add(Tex.Steel(Tex.Rgb(150, 132, 70), 256, 4, 2), PBox.Of(C(47) + 40, YardY, C(37) + 60, C(48) - 40, YardY + 400, C(38) - 60, 14));
        r.Block(40, 45, YardL + 1, YardL + 5, 34, 36);
        r.Block(47, 47, YardL + 1, YardL + 2, 37, 37);
    }

    // ---- along the south edge, all of it low: the paint bay, the workshop's benches, the canteen by the staff door, the cargo store
    private static void SouthSide(BuRoom r)
    {
        var dark = Tex.Plain(58, 62, 70);
        // the paint bay: screens on two sides, a runabout on trestles half in the Cup's blue
        var screen = Tex.Steel(Tex.Rgb(170, 172, 160), 512, 5, 2);
        r.Add(screen, PBox.Of(C(46), YardY, C(58) + 200, C(53), YardY + 560, C(58) + 260, 6));
        r.Add(screen, PBox.Of(C(46), YardY, C(53), C(46) + 60, YardY + 560, C(58) + 260, 6));
        var craft = V(C(49.5f), YardY + 430, C(55.5f));
        r.Add((p, n) => p.X > craft.X + 60 + 70 * MathF.Sin(p.Z / 60) ? Tex.Rgb(150, 150, 144) : MathF.Abs(p.Y - craft.Y - 40) < 26 ? Tex.Rgb(224, 210, 160) : Tex.Rgb(40, 84, 170), PBall.Of(craft, V(820, 240, 460)));
        r.Glow(Tex.Plain(120, 190, 220), 0.5f, PBall.Of(craft + V(-180, 200, 0), V(300, 160, 250)));
        foreach (var x in new[] { -450f, 450 }) r.Add(Tex.Plain(150, 120, 76), PBox.Of(craft.X + x - 40, YardY, craft.Z - 380, craft.X + x + 40, YardY + 220, craft.Z + 380, 8));
        Drum(r, C(47), YardY, C(57.3f), Tex.Rgb(40, 84, 170), 90, 200); Drum(r, C(47.6f), YardY, C(57.5f), Tex.Rgb(214, 176, 52), 90, 200);
        r.Add(Words(Tex.Plain(Yellow), "WET PAINT", 2, C(50.3f), YardY + 250, 9, Black), PBox.Of(C(50.2f), YardY + 200, C(52.4f), C(51.4f), YardY + 360, C(52.4f) + 30, 4));
        r.Add(dark, PRound.Of(V(C(50.8f), YardY, C(52.4f) + 15), 14, 220));
        r.Block(46, 52, YardL + 1, YardL + 3, 58, 58); r.Block(46, 46, YardL + 1, YardL + 3, 53, 57); r.Block(48, 50, YardL + 1, YardL + 3, 54, 56);
        r.Lamp(craft.X, 1700, craft.Z, Cold * 0.8f, 2200);

        // the workshop: two benches, a one-man pod in pieces on one, a rack of tools
        var bench = Tex.Stone(Tex.Rgb(140, 112, 72), 600, 120, 5, 0.12f);
        foreach (var z in new[] { 52f, 56 })
        {
            r.Add(bench, PBox.Of(C(27), YardY + 250, C(z), C(37), YardY + 300, C(z) + 480, 6));
            for (var x = 27f; x <= 36.6f; x += 3.1f) r.Add(dark, PBox.Of(C(x) + 20, YardY, C(z) + 60, C(x) + 80, YardY + 250, C(z) + 420, 6));
            r.Block(27, 36, YardL + 1, YardL + 2, (int)z, (int)z);
        }
        var pod = V(C(31), YardY + 300, C(52.5f));
        r.Cut(Tex.Plain(190, 120, 60), new Prim[] { PBall.Of(pod + V(0, 20, 0), V(330, 300, 330)), PHalf.Of(pod + V(0, 20, 0), -Vector3.UnitY) }, new Prim[] { PBall.Of(pod + V(0, 20, 0), 280) });
        r.Add(Tex.Plain(190, 120, 60), PBall.Of(pod + V(900, 120, 30), V(300, 120, 300)));
        r.Add(Tex.Plain(120, 124, 130), PRound.Of(pod + V(-800, 0, 40), 110, 230, 60)); r.Add(Tex.Plain(90, 94, 100), PRound.Of(pod + V(1700, 0, 0), 70, 150));
        r.Add(Tex.Plain(200, 60, 50), PBox.At(pod + V(2300, 50, 60), V(260, 100, 180), 20));
        r.Add(Tex.Plain(120, 124, 130), PBall.Of(V(C(34), YardY + 340, C(56.5f)), 60));
        r.Add(dark, PBox.Of(C(38), YardY, C(52), C(38) + 70, YardY + 620, C(57), 8));
        r.Block(38, 38, YardL + 1, YardL + 3, 52, 56);
        r.Lamp(C(32), 1600, C(54.5f), Warm * 0.9f, 2400);

        // the canteen: the cook's range with its lit hatches, a round table and stools, the lockers by the staff door, a sign to it
        var tin = Tex.Steel(Tex.Rgb(160, 164, 168), 256, 4, 2);
        r.Lit(tin, (p, n) => n.Z < -0.5f && p.Y > YardY + 140 && p.Y < YardY + 330 && Tex.Wrap((int)p.X, 512) > 150 && Tex.Wrap((int)p.X, 512) < 400, Amber * 255, 1.2f,
            new Prim[] { PBox.Of(C(21), YardY, C(60), C(25), YardY + 500, C(61), 12) });
        r.Add(Tex.Plain(60, 64, 70), PRound.Of(V(C(24.5f), YardY + 500, C(60.5f)), 50, 500));
        // (the coffee's urn on the range, its lid and its tap over a mug on the cook's side, more mugs by it, and the word on the range's
        // back, to the camera: the cook fills Dottie's flask -- RaceTrackStory.CoffeeStops, 2026-12-28)
        {
            float ux = C(21.8f), uz = C(60.5f), top = YardY + 500;
            var steel = Tex.Steel(Tex.Rgb(196, 198, 202), 128, 6, 2, 0.05f);
            r.Add(dark, PRound.Of(V(ux, top, uz), 118, 40)); r.Add(steel, PRound.Of(V(ux, top + 40, uz), 122, 300));
            r.Add(Tex.Plain(176, 128, 60), PRound.Of(V(ux, top + 96, uz), 127, 22)); r.Add(Tex.Plain(176, 128, 60), PRound.Of(V(ux, top + 300, uz), 127, 22));
            r.Add(steel, PBall.Of(V(ux, top + 340, uz), V(118, 62, 118))); r.Add(dark, PBall.Of(V(ux, top + 414, uz), 26));
            foreach (var s in new[] { -1f, 1f }) r.Add(dark, PBox.At(V(ux + s * 140, top + 230, uz), V(34, 26, 90), 8));
            r.Add(dark, PRound.Along(V(ux, top + 120, uz - 110), V(ux, top + 120, uz - 190), 18)); r.Add(Tex.Plain(190, 50, 40), PBox.At(V(ux, top + 152, uz - 182), V(52, 16, 16), 4));
            foreach (var (mx, mz, ink) in new[] { (22.6f, 60.35f, Tex.Rgb(200, 190, 160)), (22.95f, 60.65f, Tex.Rgb(70, 120, 160)), (23.3f, 60.4f, Tex.Rgb(180, 66, 50)) })
            {
                r.Add(Tex.Plain(ink), PRound.Of(V(C(mx), top, C(mz)), 44, 92, 48)); r.Add(Tex.Plain(48, 28, 16), PRound.Of(V(C(mx), top + 90, C(mz)), 40, 5));
            }
            r.Add(Words(Tex.Plain(40, 84, 170), "COFFEE", 2, C(22) + 20, YardY + 190, 13, White), PBox.Of(C(21.9f), YardY + 140, C(61), C(23.15f), YardY + 330, C(61) + 26, 4));
        }
        r.Block(21, 24, YardL + 1, YardL + 3, 60, 60);
        r.Add(bench, PRound.Of(V(C(23), YardY + 240, C(57)), 330, 36)); r.Add(dark, PRound.Of(V(C(23), YardY, C(57)), 50, 240));
        foreach (var a in new[] { 0.4f, 2.2f, 4.2f }) r.Add(Tex.Plain(170, 60, 50), PRound.Of(V(C(23) + 520 * MathF.Cos(a), YardY, C(57) + 520 * MathF.Sin(a)), 90, 150));
        r.Block(22, 23, YardL + 1, YardL + 1, 56, 57);
        for (var x = 12; x <= 14; x++) r.Add(Tex.Steel(Tex.Rgb(70, 110, 120), 256, 4, 2), PBox.Of(C(x) + 20, YardY, C(61) + 100, C(x) + 492, YardY + 640, C(61) + 420, 10));
        r.Block(12, 14, YardL + 1, YardL + 3, 61, 61);
        r.Add(Words(Tex.Plain(40, 84, 170), "BATHS >", 2, C(19) + 40, YardY + 470, 12, White), PBox.Of(C(19), YardY + 420, C(61) + 300, C(20) + 60, YardY + 600, C(61) + 330, 4));
        r.Add(dark, PRound.Of(V(C(19.5f), YardY, C(61) + 315), 14, 420));
        r.Lamp(C(22), 1500, C(58), Warm * 0.9f, 2200);

        // the cargo store: crates in stacks, the wreck robbed for spares
        Stack(r, 3, 5, 52, 60, YardL, 4, Tex.Rgb(150, 120, 70), 1);
        Stack(r, 10, 12, 57, 60, YardL, 3, Tex.Rgb(130, 136, 96), 2);
        var wreck = V(C(11.5f), YardY + 260, C(52.5f));
        r.Cut(Tex.Steel(Tex.Rgb(120, 110, 96), 300, 5, 3, 0.2f), new Prim[] { PBall.Of(wreck, V(900, 330, 800)).Turn(0.3f, 0, 0.12f) },
            new Prim[] { PBox.At(wreck + V(500, 300, 300), V(700, 500, 700), 0).Turn(0.5f), PBall.Of(wreck + V(-200, 200, -100), V(380, 300, 380)) });
        r.Add(Tex.Plain(50, 52, 58), PBall.Of(wreck + V(-200, 60, -100), V(360, 200, 360)));
        r.Block(10, 12, YardL + 1, YardL + 3, 51, 53);
        r.Lamp(C(8), 1700, C(55), Warm * 0.8f, 2400);
    }

    // What the rooms' people and things are made with: the game folder, its scenes, the build's log
    internal sealed class Cast(string gameDirectory, Scenes.SceneStore store, List<string> log)
    {
        public readonly string GameDirectory = gameDirectory;
        public readonly Scenes.SceneStore Store = store;
        public readonly List<string> Log = log;
    }
}

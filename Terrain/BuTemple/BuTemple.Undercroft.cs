using System.Numerics;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 11, the Undercroft: the Esmers' cargo road under the temple. In from the Lower Gate by the west portal, through the sand blower,
// over the weighbridge at customs, south down two flights with the cargo lift behind the road and the conveyor working beside it, past
// the stores in the Old Crypt, and out by the Blast Door. Old stone, steel bolted to it: cable trays, strip lamps, warning stripes.
internal static partial class BuTemple
{
    public const int UndercroftUpperL = 13, LandingL = 7, UndercroftLowerL = 1;
    public const int ShedY = (UndercroftUpperL + 1) * 256, LandingY = (LandingL + 1) * 256, HallY = (UndercroftLowerL + 1) * 256;
    // the west portal: cells z 7-11 of the west edge; where he comes in from the Temple Road (a little past the portal's own zone)
    public const int UndercroftDoorZ0 = 7, UndercroftDoorZ1 = 11, UndercroftArrivalX = 1150;
    // the Blast Door: cells x 50-54 of the south edge, its leaves' line (units)
    public const int BlastX0 = 50, BlastX1 = 54, BlastZ = 61 * 512 + 140;
    // the weighbridge's plate (cells x), the barrier after it; the lift's middle and travel; the conveyor's line (units x)
    public const int WeighX0 = 20, WeighX1 = 25, CustomsBoomX = 28;
    public static readonly (int X, int Z) CargoLift = (46 * 512 + 256, 19 * 512 + 256);
    public const int ConveyorX = 56 * 512 + 300;

    private static Vector3? UndercroftPaint(float x, float y, float z)
    {
        bool Line(float v, float at) => v >= at && v < at + 44;
        if (y > ShedY - 10)
        {
            // the lane's edges, the weighbridge's plate, chevrons at the flight's head
            if (x >= C(WeighX0) && x < C(WeighX1 + 1) && z >= C(7) && z < C(12))
                return x < C(WeighX0) + 50 || x >= C(WeighX1 + 1) - 50 || z < C(7) + 50 || z >= C(12) - 50 ? Yellow : Tex.Wrap((int)(x + z), 128) < 16 ? new Vector3(70, 74, 82) : new Vector3(120, 124, 130);
            if (x >= C(50) && x < C(55) && z >= C(16) && z < C(17)) return Tex.Wrap((int)MathF.Floor((x + z) / 80), 2) == 0 ? Yellow : Black;
            if (x >= C(1) && x < C(49) && (Line(z, C(7) + 20) || Line(z, C(12) - 64))) return Yellow;
            if (x >= C(55) - 64 && x < C(55) - 20 && z >= C(7) && z < C(16)) return Yellow;
        }
        else if (x >= C(50) && x < C(55))
        {
            if (z >= C(33) && z < C(34) && y > LandingY - 10) return Tex.Wrap((int)MathF.Floor((x + z) / 80), 2) == 0 ? Yellow : Black;
            if ((Line(x, C(50) + 20) || Line(x, C(55) - 64)) && (z >= C(23) && z < C(33) || z >= C(40))) return Yellow;
            if (MathF.Abs(x - C(52.5f)) < 16 && Tex.Wrap((int)z, 512) < 256 && z >= C(40)) return White;
        }
        return null;
    }

    private static BuRoom Undercroft(Cast cast)
    {
        var r = new BuRoom(UndercroftScene, "Undercroft") { SkyPart = 0.58f, KeyPart = 0.5f };
        var stone = Tex.Rgb(150, 140, 122);
        var slabs = Tex.Stone(stone, 1024, 256, 10, 0.06f, 2, 0.06f);
        Surface top = (p, n) => UndercroftPaint(MathF.Round(p.X), p.Y, MathF.Round(p.Z)) is { } c ? c * (0.9f + 0.1f * Tex.Rand(Tex.Wrap((int)p.X >> 4, 32), Tex.Wrap((int)p.Z >> 4, 32))) : slabs(p, n);
        var pave = Tex.TopSide(top, Tex.Stone(stone * 0.85f, 768, 256, 9, 0.10f, 4));
        r.Floor(1, 60, 3, 16, UndercroftUpperL, pave);       // the Customs Shed
        r.Floor(44, 60, 17, 33, LandingL, pave);             // the Landing
        r.Floor(22, 43, 17, 33, LandingL, pave);             // the Old Crypt
        r.Floor(44, 60, 34, 62, UndercroftLowerL, pave);     // the Lower Hall
        r.Floor(0, 0, UndercroftDoorZ0, UndercroftDoorZ1, UndercroftUpperL, pave);
        r.Floor(BlastX0, BlastX1, 63, 63, UndercroftLowerL, pave);
        r.RampSouth(50, 54, 17, 22, UndercroftUpperL, pave);
        r.RampSouth(50, 54, 34, 39, LandingL, pave);
        Cheeks(r, 50, 54, 17, 22, UndercroftUpperL, pave);
        Cheeks(r, 50, 54, 34, 39, LandingL, pave);
        Parapet(r, 1, 48, 16, UndercroftUpperL, pave); Parapet(r, 56, 60, 16, UndercroftUpperL, pave);
        Parapet(r, 22, 48, 33, LandingL, pave); Parapet(r, 56, 60, 33, LandingL, pave);
        var wall = Tex.Stone(stone * 0.9f, 768, 256, 9, 0.10f, 4);
        var steel = Tex.Steel(Tex.Rgb(96, 102, 112), 256, 5, 2);
        var dark = Tex.Plain(56, 60, 68);
        float y = ShedY;

        // the north wall, the old tombs' niches in it (pigeon-holes now: a lit shelf of boxes in each), the west wall and its portal
        var niches = Enumerable.Range(0, 5).Select(k => (Prim)PBox.Of(C(34 + k * 3), y + 200, C(3) - 330, C(36 + k * 3), y + 900, C(3) + 40, 30)).ToArray();
        r.Cut((p, n) => p.Z < C(3) - 10 && p.Y > y + 190 && p.Y < y + 910 && p.X > C(34) && p.X < C(48) ? Tex.Rgb(92, 84, 76) : wall(p, n), new Prim[] { PBox.Of(0, 0, 2 * 512, 61 * 512, 25 * 256, 3 * 512) }, niches);
        for (var k = 0; k < 5; k++)
        {
            float x0 = C(34 + k * 3) + 60;
            r.Add(steel, PBox.Of(x0, y + 520, C(3) - 300, x0 + 900, y + 545, C(3) - 20, 2));
            for (var j = 0; j < 4; j++)
                r.Add(Tex.Plain(new[] { Yellow, new Vector3(130, 136, 96), new Vector3(150, 120, 70), new Vector3(60, 100, 150) }[(k + j) % 4]), PBox.Of(x0 + 30 + j * 215, y + (j % 2 == 0 ? 200 : 545), C(3) - 260, x0 + 200 + j * 215, y + (j % 2 == 0 ? 200 : 545) + 150 + 20 * ((k + j) % 3), C(3) - 60, 6));
            r.Glow(Tex.Plain(Cold * 255), 1.5f, PBox.Of(x0 + 100, y + 870, C(3) - 200, x0 + 800, y + 892, C(3) - 160, 4));
        }
        r.Lamp(C(41), y + 700, C(4), Cold * 0.7f, 2600);
        r.Add(wall, PBox.Of(0, 0, 3 * 512, 512, 25 * 256, UndercroftDoorZ0 * 512));
        r.Add(wall, PBox.Of(0, 0, (UndercroftDoorZ1 + 1) * 512, 512, 25 * 256, 17 * 512));
        r.Add(wall, PBox.Of(0, y + 8 * 256, UndercroftDoorZ0 * 512, 512, 25 * 256, (UndercroftDoorZ1 + 1) * 512));
        // the cable tray along the north wall, strip lamps under it
        r.Add(dark, PBox.Of(C(1), y + 1500, C(3), C(61), y + 1560, C(3) + 150, 4));
        for (var x = 4; x <= 58; x += 9) Strip(r, V(C(x), y + 1440, C(3) + 90), V(C(x + 2), y + 1440, C(3) + 90), Cold, 2700, 0.75f);
        for (var x = 2; x <= 60; x += 2) r.Add(Tex.Plain(new[] { new Vector3(170, 60, 50), new Vector3(60, 100, 150), Yellow }[x % 3]), PRound.Along(V(C(x), y + 1580, C(3) + 40 + x % 3 * 36), V(C(x + 2), y + 1580, C(3) + 40 + x % 3 * 36), 12));

        // the sand blower: fan housings on the north side, an arch of ducts over the road seven layers clear, a slim leg south of it
        float duct = y + 7 * 256;
        var housing = Tex.Steel(Tex.Rgb(150, 132, 70), 512, 6, 2);
        r.Add(Words(housing, "NO SAND", 2, C(8) + 180, y + 1250, 20, Black), PBox.Of(C(8), y, C(3), C(13), duct + 240, C(6), 20));
        foreach (var x in new[] { 9.25f, 11.75f })
        {
            r.Add(dark, PRound.Along(V(C(x), y + 620, C(6) - 10), V(C(x), y + 620, C(6) + 50), 470));
            r.Add((p, n) => Tex.Wrap((int)(MathF.Atan2(p.Y - y - 620, p.X - C(x)) * 400), 260) < 150 ? new Vector3(120, 124, 130) : new Vector3(40, 42, 48), PRound.Along(V(C(x), y + 620, C(6) + 40), V(C(x), y + 620, C(6) + 70), 410));
            r.Add(Tex.Plain(Yellow), PRound.Along(V(C(x), y + 620, C(6) + 60), V(C(x), y + 620, C(6) + 90), 80));
        }
        r.Add(housing, PBox.Of(C(9), duct, C(6), C(12), duct + 240, C(13) + 300, 30));
        for (var z = 7; z <= 11; z++) r.Add(dark, PRound.Of(V(C(10.5f), duct - 90, C(z) + 256), 150, 90, 200));
        r.Add(housing, PBox.Of(C(10) + 130, y, C(13) + 130, C(11) - 130, duct, C(13) + 382, 14));
        r.Add(Tex.Stripes(Yellow, Black, 80), PBox.Of(C(10) + 110, y, C(13) + 110, C(11) - 110, y + 330, C(13) + 402, 10));

        // customs: the booth on the north side of the weighbridge, its lit window and board, the barrier's post (the boom is a body)
        r.Lit(Tex.Steel(Tex.Rgb(74, 116, 128), 256, 4, 2), (p, n) => n.Z > 0.5f && p.Y > y + 380 && p.Y < y + 700 && p.X > C(21) + 160 && p.X < C(24) - 160, new Vector3(255, 226, 150), 1.1f,
            new Prim[] { PBox.Of(C(21), y, C(4), C(24), y + 900, C(6), 16) });
        r.Add(dark, PBox.Of(C(21) - 50, y + 900, C(4) - 20, C(24) + 50, y + 960, C(6) + 200, 8));
        r.Add(Words(Tex.Plain(26, 28, 34), "CUSTOMS", 2, C(21) + 120, y + 740, 13, Yellow), PBox.Of(C(21) + 60, y + 720, C(6), C(24) - 60, y + 860, C(6) + 24, 4));
        r.Add(Tex.Stripes(Yellow, Black, 70), PBox.Of(C(CustomsBoomX) + 170, y, C(6) + 170, C(CustomsBoomX) + 342, y + 420, C(6) + 342, 10));
        r.Glow(Tex.Plain(Red * 255), 1.5f, PBall.Of(V(C(CustomsBoomX) + 256, y + 460, C(6) + 256), 46));
        Stack(r, 30, 31, 4, 5, UndercroftUpperL, 2, Tex.Rgb(150, 120, 70), 3);
        Drum(r, C(16), y, C(5), Tex.Rgb(214, 186, 130), 130, 250); Drum(r, C(16.7f), y, C(5.3f), Tex.Rgb(214, 186, 130), 130, 250);
        r.Add((p, n) => Tex.Rgb(214, 186, 130) * (0.88f + 0.16f * Tex.Noise(p, 100)), PBall.Of(V(C(15), y - 20, C(4.6f)), V(520, 190, 360)), PHalf.Of(V(0, y, 0), -Vector3.UnitY));

        // the Landing: the cargo lift's frame against the shed's wall (its platform is a body), the conveyor down the flights' east side
        float lx = CargoLift.X, lz = CargoLift.Z, liftTop = y + 900;
        foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
            r.Add(sz < 0 ? steel : Tex.Stripes(Yellow, Black, 120), PBox.Of(lx + sx * 1010 - 50, LandingY, lz + sz * 1210 - 50, lx + sx * 1010 + 50, liftTop, lz + sz * 1210 + 50, 8));
        r.Cut(steel, new Prim[] { PBox.Of(lx - 1060, liftTop - 100, lz - 1260, lx + 1060, liftTop, lz + 1260, 10) }, new Prim[] { PBox.Of(lx - 960, liftTop - 200, lz - 1160, lx + 960, liftTop + 100, lz + 1160, 0) });
        r.Add(dark, PRound.Of(V(lx, liftTop, lz - 1200), 160, 200)); r.Glow(Tex.Plain(Amber * 255), 1.6f, PBall.Of(V(lx + 900, liftTop + 60, lz + 1210), 50));
        r.Block(44, 48, LandingL + 1, LandingL + 10, 17, 21);
        r.Lamp(lx, LandingY + 1500, lz + 1500, Warm * 0.8f, 2800);
        // (the conveyor: a belt on trestles, level with each floor and sloping with each flight)
        var belt = (Surface)((p, n) => n.Y > 0.5f ? (Tex.Wrap((int)MathF.Round(p.Z), 128) < 12 ? new Vector3(30, 30, 34) : new Vector3(58, 58, 64)) : new Vector3(170, 140, 50));
        void Belt(float z0, float y0, float z1, float y1)
        {
            var d = Vector3.Normalize(V(0, y1 - y0, z1 - z0));
            r.Add(belt, PBox.At(V(ConveyorX, (y0 + y1) / 2 + 170, (z0 + z1) / 2), V(360, 60, (V(0, y1 - y0, z1 - z0)).Length() + 40), 6).Turn(0, MathF.Atan2(-(y1 - y0), z1 - z0)));
            for (var t = 0.1f; t < 1; t += 0.4f) r.Add(dark, PBox.Of(ConveyorX - 150, 0, z0 + (z1 - z0) * t - 30, ConveyorX + 150, y0 + (y1 - y0) * t + 150, z0 + (z1 - z0) * t + 30, 4));
        }
        Belt(C(12), y, C(17), y); Belt(C(17), y, C(23), LandingY); Belt(C(23), LandingY, C(34), LandingY); Belt(C(34), LandingY, C(40), HallY); Belt(C(40), HallY, C(46), HallY);
        r.Add(steel, PBox.Of(ConveyorX - 330, HallY, C(46), ConveyorX + 330, HallY + 300, C(47) + 300, 14));
        Stack(r, 58, 59, 46, 47, UndercroftLowerL, 2, Tex.Rgb(150, 120, 70), 9);

        // the Old Crypt, the stores: its west wall, tombs as parts bins (lids off, parts in them), racks along the shed's wall, the
        // storekeeper's counter facing the Landing, its lamps
        r.Add(wall, PBox.Of(C(21), 0, C(17), C(22), LandingY + 2200, C(34), 16));
        var tomb = Tex.Stone(Tex.Rgb(170, 160, 140), 600, 300, 8, 0.1f);
        for (var k = 0; k < 6; k++)
        {
            float tx = C(24 + (k % 3) * 5), tz = C(k < 3 ? 22 : 27);
            r.Cut(tomb, new Prim[] { PBox.Of(tx, LandingY, tz, tx + 1300, LandingY + 400, tz + 800, 24) }, new Prim[] { PBox.Of(tx + 80, LandingY + 150, tz + 80, tx + 1220, LandingY + 500, tz + 720, 0) });
            r.Add(tomb, PBox.Of(tx - 100, LandingY, tz + 880, tx + 1200, LandingY + 90, tz + 1500, 16).Turn(0.12f * (k % 2 == 0 ? 1 : -1)));
            for (var j = 0; j < 4; j++)
                r.Add(Tex.Plain(new[] { new Vector3(120, 124, 130), new Vector3(190, 150, 60), new Vector3(170, 60, 50), new Vector3(60, 100, 150) }[(k + j) % 4]), j % 2 == 0
                    ? PBall.Of(V(tx + 220 + j * 280, LandingY + 290, tz + 300 + (j * 137 + k * 71) % 250), 100 + (k + j) % 3 * 16)
                    : PRound.Of(V(tx + 220 + j * 280, LandingY + 180, tz + 300 + (j * 137 + k * 71) % 250), 80, 230));
            r.Add(Words(Tex.Plain(Yellow), ((char)('A' + (k * 5 + 2) % 26)).ToString(), 2, tx + 40, LandingY + 150, 22, Black), PBox.Of(tx + 20, LandingY + 120, tz + 800, tx + 190, LandingY + 330, tz + 814, 2));
        }
        for (var x = 23; x <= 41; x += 3)
        {
            r.Add(steel, PBox.Of(C(x), LandingY, C(17) + 20, C(x + 2), LandingY + 1500, C(17) + 300, 6));
            for (var j = 0; j < 9; j++)
                r.Add(Tex.Plain(new[] { new Vector3(150, 120, 70), new Vector3(130, 136, 96), new Vector3(60, 100, 150), Yellow }[(x + j) % 4]), PBox.Of(C(x) + 50 + (j % 3) * 320, LandingY + 60 + (j / 3) * 480, C(17) + 290, C(x) + 310 + (j % 3) * 320, LandingY + 330 + (j / 3) * 480, C(17) + 330, 6));
        }
        r.Add(Tex.Stone(Tex.Rgb(150, 120, 76), 600, 120, 5, 0.12f), PBox.Of(C(42) + 60, LandingY, C(29), C(43) - 20, LandingY + 300, C(33), 10));
        r.Add(Words(Tex.Plain(26, 28, 34), "STORES", 0, C(32) + 420, LandingY + 90, 13, Yellow, true), PBox.Of(C(43) - 24, LandingY + 60, C(30), C(43), LandingY + 230, C(32) + 440, 2));
        Strip(r, V(C(26), LandingY + 1400, C(18)), V(C(29), LandingY + 1400, C(18)), Warm, 3000, 0.8f);
        Strip(r, V(C(36), LandingY + 1400, C(18)), V(C(39), LandingY + 1400, C(18)), Warm, 3000, 0.8f);
        r.Lamp(C(40), LandingY + 900, C(30), Warm * 0.8f, 2400);
        r.Lamp(C(53), LandingY + 1500, C(27), Cold * 0.7f, 2800);

        // the Lower Hall: the porters' nook (a bench, a stove, crates), the Blast Door's frame eight layers clear (its leaves are bodies)
        r.Add(Tex.Stone(Tex.Rgb(150, 120, 76), 400, 100, 5, 0.1f), PBox.Of(C(58), HallY + 150, C(41), C(60), HallY + 190, C(42) - 100, 8));
        foreach (var x in new[] { 58.1f, 59.8f }) r.Add(dark, PBox.Of(C(x) - 30, HallY, C(41) + 40, C(x) + 30, HallY + 150, C(42) - 140, 6));
        r.Lit(Tex.Plain(60, 60, 66), (p, n) => n.Z > 0.5f && p.Y > HallY + 90 && p.Y < HallY + 220, Amber * 255, 1.4f, new Prim[] { PRound.Of(V(C(59.3f), HallY, C(43.5f)), 130, 330) });
        r.Add(dark, PRound.Of(V(C(59.3f), HallY + 330, C(43.5f)), 40, 900));
        r.Lamp(C(58.6f), HallY + 400, C(44), Amber * 0.9f, 1800);
        var frame = Tex.Stripes(Yellow, Black, 90);
        float lintel = HallY + 8 * 256;
        foreach (var x in new[] { BlastX0 - 4, BlastX1 + 3 })
            r.Add(Tex.Steel(Tex.Rgb(96, 102, 112), 512, 6, 2), PBox.Of(C(x), HallY, C(60), C(x + 2), lintel + 500, C(61), 16));
        r.Add(Tex.Steel(Tex.Rgb(96, 102, 112), 512, 6, 2), PBox.Of(C(BlastX0 - 4), lintel, C(60), C(BlastX1 + 5), lintel + 500, C(61), 16));
        r.Add(frame, PBox.Of(C(BlastX0 - 2), lintel - 40, C(61) - 30, C(BlastX1 + 3), lintel + 60, C(61) + 20, 6));
        r.Add(Words(Tex.Plain(26, 28, 34), "BU YARD", 2, C(51) + 100, lintel + 170, 26, Yellow), PBox.Of(C(50), lintel + 120, C(61), C(55), lintel + 420, C(61) + 24, 4));
        r.Glow(Tex.Plain(Red * 255), 1.6f, PBall.Of(V(C(BlastX0 - 2) - 100, lintel + 250, C(61) + 30), 50)); r.Glow(Tex.Plain(Red * 255), 1.6f, PBall.Of(V(C(BlastX1 + 3) + 100, lintel + 250, C(61) + 30), 50));
        r.Lamp(C(52.5f), HallY + 1700, C(56), Cold * 0.8f, 3200);
        r.Lamp(C(52.5f), HallY + 1500, C(44), Cold * 0.7f, 2800);
        Seal(r);

        r.Start = (UndercroftArrivalX + 300, BuRoom.TopOf(UndercroftUpperL), BuRoom.Mid(9), 1024);
        // back to the Temple Road: he comes out west of its Lower Gate's zone, as far along the gate as he was along the portal
        r.Door(RoadScene, 0, 2 * 512 - 1, UndercroftDoorZ0 * 512, (UndercroftDoorZ1 + 1) * 512 - 1, BuRoom.TopOf(UndercroftUpperL), (62 * 512 - 150 - 1023, BuRoom.TopOf(LowerL), LowerGateZ0 * 512));
        // on to the yard
        r.Door(YardScene, BlastX0 * 512, (BlastX1 + 1) * 512 - 1, 62 * 512, 64 * 512 - 1, BuRoom.TopOf(UndercroftLowerL), (YardPortalX0 * 512, BuRoom.TopOf(GalleryL), YardArrivalZ));
        return r;
    }
}

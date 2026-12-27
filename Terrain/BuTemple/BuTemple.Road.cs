using System.Numerics;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 10, the Temple Road: the old temple itself, three terraces stepping down towards the camera. In by the Desert's door in the west
// wall of the Upper Terrace, east along the Painted Colonnade to the seated Bù, down the first ramp, back west through the Sand Court and
// the Great Doors and the Offering Hall, down the second ramp, east past the cistern and the Esmers' first cabin and out by the Lower Gate.
//   - The road's lane is five cells wide and clear of everything; what stands tall stands north of it, against a wall.
//   - The painting on the Colonnade's wall tells Bù's day in three suns, each over its sign; the same three signs are cut into the three
//     sun plates in the Offering Hall's floor, in another order: the Sanctum's riddle (RaceTrackStory.BuTemple).
internal static partial class BuTemple
{
    // the terraces' floor layers; the road's rows on each
    public const int UpperL = 13, MiddleL = 7, LowerL = 1;
    public const int UpperY = (UpperL + 1) * 256, MiddleY = (MiddleL + 1) * 256, LowerY = (LowerL + 1) * 256;
    // the Desert's door: cells z 8-10 of the west wall; where he comes in from the Desert (scene 67's door's Info: its zone is one cell
    // deep and two wide, so he lands within a cell east and two south of this), and from the well in the roof (its zone four cells square)
    public const int DesertDoorZ0 = 8, DesertDoorZ1 = 10;
    public static readonly (int X, int Y, int Z) DesertArrival = (1700, BuRoom.TopOf(UpperL) + 256, 4352), WellArrival = (1100, 5632, 6400);
    // the Lower Gate: cells z 50-54 of the east edge
    public const int LowerGateZ0 = 50, LowerGateZ1 = 54;
    // the Great Doors (their wall's cells x 30-31, the doorway z 26-30), the plates before them east and west (cells, inclusive);
    // the three sun plates (their west cells; each three cells square from z 33), west to east: noon's sign, sunrise's, sunset's;
    // the Sanctum's gate (its middle), the Sanctum's relief
    public const int DoorsX = 30, DoorsZ0 = 26, DoorsZ1 = 30, PlateEastX0 = 34, PlateWestX0 = 25, SunPlateZ0 = 33;
    public static readonly int[] SunPlateX0 = { 12, 17, 22 };
    public static readonly (int X, int Z) SanctumGate = (5 * 512 + 256, 24 * 512 + 256), SanctumRelief = (5 * 512 + 256, 18 * 512 + 300), MinerCart = (52 * 512, 34 * 512 + 256);

    private static readonly Vector3 Ochre = new(196, 150, 70), Rust = new(168, 78, 52), Lapis = new(52, 92, 150), Cream = new(226, 214, 176), Gold = new(232, 190, 80);

    // one of the three signs at (u, v) from its middle: 0 noon's ring, 1 sunrise's triangle, 2 sunset's three bars
    private static bool Sign(int which, float u, float v, float size)
    {
        float d = MathF.Sqrt(u * u + v * v);
        return which switch
        {
            0 => d < size && d > size * 0.7f,
            1 => v > -size * 0.8f && v < size * 0.9f && MathF.Abs(u) < (size * 0.9f - v) * 0.6f && !(v > -size * 0.55f && MathF.Abs(u) < (size * 0.55f - v) * 0.6f - size * 0.12f),
            _ => MathF.Abs(u) < size && (MathF.Abs(v) < size * 0.14f || MathF.Abs(MathF.Abs(v) - size * 0.6f) < size * 0.14f),
        };
    }

    // the Colonnade's painting on the north wall's face, x from cell 12 to 42: sunrise, noon, sunset -- a sun over its sign in each
    // panel, the sun-chariot's wheels along the foot, a border
    private static Vector3? Painting(float x, float y)
    {
        float left = C(12), wide = C(30), foot = UpperY + 330, tall = 1500;
        float u = x - left, v = y - foot;
        if (u < 0 || u >= wide || v < 0 || v >= tall) return null;
        if (u < 40 || u >= wide - 40 || v < 40 || v >= tall - 40) return Rust;
        if (v < 100 || v >= tall - 100) return Tex.Wrap((int)(u / 60), 2) == 0 ? Lapis : Cream;
        var panel = Math.Min(2, (int)(u / (wide / 3)));
        float pu = u - panel * wide / 3 - wide / 6;
        if (MathF.Abs(MathF.Abs(pu) - wide / 6) < 30) return Rust;
        // the wheels along the foot
        if (v < 420)
        {
            float wu = Tex.Wrap((int)u, 640) - 320, wv = v - 260;
            float d = MathF.Sqrt(wu * wu + wv * wv);
            if (d < 130 && (d > 100 || d < 26 || MathF.Abs(wu) < 9 || MathF.Abs(wv) < 9 || MathF.Abs(wu - wv) < 12 || MathF.Abs(wu + wv) < 12)) return Rust;
            return v < 130 ? Ochre : Cream;
        }
        // the sign under the sun: sunrise's, noon's, sunset's
        if (Sign(panel == 0 ? 1 : panel == 1 ? 0 : 2, pu, v - 620, 120)) return Lapis;
        // the sun: low at the left, high, low at the right and red
        float sx = panel == 0 ? -900 : panel == 1 ? 0 : 900, sy = panel == 1 ? 1180 : 900;
        float su = pu - sx, sv = v - sy, sd = MathF.Sqrt(su * su + sv * sv);
        var sun = panel == 2 ? Rust : Gold;
        if (sd < 150) return sun;
        if (sd < 290 && Tex.Wrap((int)(MathF.Atan2(sv, su) * 5.1f + 100), 2) == 0 && sd > 180) return sun;
        // the land the sun crosses, the sky over it
        if (v < 800 + 60 * MathF.Sin(u / 300)) return panel == 2 ? Ochre * 0.8f : Ochre;
        return panel == 1 ? new Vector3(150, 190, 210) : panel == 0 ? new Vector3(222, 196, 160) : new Vector3(200, 140, 110);
    }

    // what is laid in the floors at (x, z): the Great Doors' plates, the three sun plates with their signs, the cart's rails, the lane's kerb line
    private static Vector3? RoadPaint(float x, float y, float z)
    {
        if (y > MiddleY - 10 && y < MiddleY + 10)
        {
            var bronze = new Vector3(150, 116, 60);
            foreach (var x0 in new[] { PlateEastX0, PlateWestX0 })
                if (x >= C(x0) && x < C(x0 + 3) && z >= C(DoorsZ0) && z < C(DoorsZ1 + 1))
                    return x < C(x0) + 50 || x >= C(x0 + 3) - 50 || z < C(DoorsZ0) + 50 || z >= C(DoorsZ1 + 1) - 50 || Tex.Wrap((int)(x + z), 256) < 24 ? bronze * 0.7f : bronze;
            for (var k = 0; k < 3; k++)
            {
                float u = x - C(SunPlateX0[k]) - 768, v = z - C(SunPlateZ0) - 768;
                if (MathF.Abs(u) >= 768 || MathF.Abs(v) >= 768) continue;
                if (MathF.Abs(u) > 700 || MathF.Abs(v) > 700) return bronze * 0.7f;
                return Sign(k, u, -v, 400) ? Lapis : bronze * 1.05f;
            }
            // the miner's rails, ending at his cart
            if (x >= MinerCart.X - 200 && z > C(34) + 30 && z < C(35) - 30)
            {
                if (MathF.Abs(MathF.Abs(z - MinerCart.Z) - 170) < 16) return new Vector3(70, 66, 70);
                if (Tex.Wrap((int)x, 256) < 50) return new Vector3(110, 80, 56);
            }
        }
        return null;
    }

    private static BuRoom Road(Cast cast)
    {
        var r = new BuRoom(RoadScene, "Temple Road") { SkyPart = 0.9f, KeyPart = 0.85f };
        var stone = Tex.Rgb(196, 172, 128);
        var slabs = Tex.Stone(stone, 1024, 256, 10, 0.06f, 2, 0.06f);
        var courses = Tex.Stone(stone * 0.86f, 768, 256, 9, 0.10f, 4);
        // the Sand Court's sand over the middle terrace's east half, off the lane; what is laid in the floors
        var sand = (Surface)((p, n) => Tex.Rgb(214, 186, 130) * (0.93f + 0.07f * MathF.Sin(MathF.Round(p.Z) * MathF.PI / 64 + MathF.Sin(MathF.Round(p.X) * MathF.PI / 128))));
        Surface top = (p, n) =>
        {
            if (RoadPaint(MathF.Round(p.X), p.Y, MathF.Round(p.Z)) is { } c) return c;
            if (p.Y > MiddleY - 10 && p.Y < MiddleY + 10 && p.X > C(33) && (p.Z < C(25) + 256 || p.Z > C(31) + 256 || p.X > C(58))) return sand(p, n);
            return slabs(p, n);
        };
        // the terraces' faces: a painted frieze under each one's edge
        Surface face = (p, n) =>
        {
            var c = courses(p, n);
            foreach (var t in new[] { UpperY, MiddleY })
                if (n.Z > 0.5f && p.Y < t - 70 && p.Y > t - 250)
                    return p.Y > t - 100 || p.Y < t - 220 ? Rust : ((Tex.Wrap((int)p.X, 256) < 128) ^ (p.Y > t - 160)) ? Lapis : Cream;
            return c;
        };
        var pave = Tex.TopSide(top, face);
        // the three terraces, the door cells in the grid's edges; the cistern's basin a layer down in the lowest
        r.Floor(1, 62, 2, 17, UpperL, pave);
        r.Floor(1, 62, 18, 39, MiddleL, pave);
        r.Floor(1, 11, 40, 62, LowerL, pave); r.Floor(51, 62, 40, 62, LowerL, pave); r.Floor(12, 50, 47, 62, LowerL, pave);
        r.Floor(12, 50, 40, 46, LowerL - 1, pave);
        r.Floor(0, 0, DesertDoorZ0, DesertDoorZ1, UpperL, pave);
        r.Floor(63, 63, LowerGateZ0, LowerGateZ1, LowerL, pave);
        // the two ramps, each between cheek walls
        r.RampSouth(53, 57, 18, 23, UpperL, pave);
        r.RampSouth(3, 7, 40, 45, MiddleL, pave);
        Cheeks(r, 53, 57, 18, 23, UpperL, pave);
        Cheeks(r, 3, 7, 40, 45, MiddleL, pave);
        Walls(r, pave);

        UpperTerrace(r, pave);
        MiddleTerrace(r, pave);
        CisternCourt(r, pave);
        Seal(r);

        r.Start = (2000, BuRoom.TopOf(UpperL), BuRoom.Mid(9), 1024);
        // out to the Desert: before the door, three cells deep (the car's middle never comes nearer the wall than its nose is long)
        r.Door(DesertScene, 0, 3 * 512 - 1, (DesertDoorZ0 - 1) * 512, (DesertDoorZ1 + 2) * 512 - 1, BuRoom.TopOf(UpperL), (25345, 256, 12032));
        // on to the Undercroft: the last two cells before the east edge
        r.Door(UndercroftScene, 62 * 512, 64 * 512 - 1, LowerGateZ0 * 512, (LowerGateZ1 + 1) * 512 - 1, BuRoom.TopOf(LowerL), (UndercroftArrivalX, BuRoom.TopOf(UndercroftUpperL), UndercroftDoorZ0 * 512));
        return r;
    }

    // ---- the Upper Terrace: the Hall of Arrival and the keeper's lodge, the Painted Colonnade, Bù seated at its east end
    private static void UpperTerrace(BuRoom r, Surface pave)
    {
        var stone = Tex.Stone(Tex.Rgb(206, 184, 142), 768, 256, 8, 0.08f, 4);
        var dark = Tex.Plain(96, 78, 56);
        float y = UpperY;
        // the lodge against the north wall: a stone booth, its counter, an awning, the postcards' rack
        r.Cut(stone, new Prim[] { PBox.Of(C(3), y, C(2), C(6), y + 760, C(4), 14) }, new Prim[] { PBox.Of(C(3) + 150, y + 300, C(3), C(6) - 150, y + 650, C(4) + 50, 6) });
        r.Add((p, n) => Tex.Wrap((int)p.X, 300) < 150 ? Rust : Cream, PBox.Of(C(3) - 60, y + 760, C(2), C(6) + 60, y + 800, C(4) + 420, 6), PHalf.Of(V(0, y + 800, C(2)), Vector3.Normalize(V(0, 1, 0.25f))));
        foreach (var x in new[] { 3f, 6f }) r.Add(dark, PRound.Of(V(C(x) - 30 * (x < 4 ? 1 : -1), y, C(4) + 380), 18, 700));
        for (var k = 0; k < 6; k++) r.Add(Tex.Plain(k % 2 == 0 ? Lapis : Gold), PBox.Of(C(6) + 150 + (k % 3) * 100, y + 300 + (k / 3) * 150, C(4) + 90, C(6) + 230 + (k % 3) * 100, y + 420 + (k / 3) * 150, C(4) + 104, 2));
        r.Add(dark, PBox.Of(C(6) + 120, y, C(4) + 60, C(6) + 470, y + 620, C(4) + 90, 4));
        r.Lamp(C(4.5f), y + 600, C(5), Warm * 0.7f, 1500);
        // the light well's pool of light where the roof is open
        r.Lamp(WellArrival.X + 200, y + 1700, WellArrival.Z, Warm * 1.0f, 2600);

        // the Colonnade: columns against the north wall, stumps along the south side, one fallen
        for (var x = 10; x <= 46; x += 4) Column(r, x, 3, y, 2560, stone);
        foreach (var (x, tall) in new[] { (12, 420f), (20, 700), (36, 300), (44, 560) }) Column(r, x, 15, y, tall, stone, 190, false);
        r.Add(Fluted(stone, 0, 0), PRound.Along(V(C(24), y + 180, C(14) + 300), V(C(28), y + 180, C(15) + 100), 180, 160));
        r.Add(stone, PRound.Along(V(C(28) + 120, y + 190, C(15) + 130), V(C(28) + 230, y + 190, C(15) + 150), 240, 240));
        // the students' scaffold before the painting's middle panel, their paint pots
        var plank = Tex.Stone(Tex.Rgb(160, 126, 80), 700, 120, 5, 0.12f);
        foreach (var h in new[] { 700f, 1400f }) r.Add(plank, PBox.Of(C(24), y + h, C(2) + 20, C(30), y + h + 36, C(2) + 380, 4));
        foreach (var x in new[] { 24f, 27f, 30f }) foreach (var z in new[] { 40f, 360f }) r.Add(dark, PRound.Of(V(C(x) + (x > 29 ? -20 : 20), y, C(2) + z), 18, 1700));
        r.Add(dark, PRound.Along(V(C(24) + 20, y, C(2) + 360), V(C(27), y + 1400, C(2) + 360), 12));
        foreach (var (x, c) in new[] { (30.6f, Lapis), (31.1f, Rust), (30.9f, Gold) }) Drum(r, C(x), y, C(4) + 200 + (x * 977 % 200), c, 60, 110);

        // Bù, seated, at the terrace's east end, looking south down the ramp: eleven layers of him
        var skin = (Surface)((p, n) => Tex.Rgb(214, 190, 142) * (0.9f + 0.2f * Tex.Noise(p, 120)));
        var gold = (Surface)((p, n) => Gold * (0.85f + 0.3f * Tex.Noise(p, 60)));
        float bx = C(60), bz = C(3.5f);
        r.Add(Tex.Stone(Tex.Rgb(186, 160, 116), 512, 256, 8), PBox.Of(C(58), y, C(2), C(62), y + 500, C(7), 20));          // the plinth
        r.Add(skin, PBox.Of(bx - 760, y + 500, bz - 500, bx + 760, y + 1200, bz + 500, 120));                                 // the seat and lap
        foreach (var s in new[] { -1, 1 })
        {
            r.Add(skin, PBox.Of(bx + s * 420 - 250, y + 500, bz + 300, bx + s * 420 + 250, y + 1250, bz + 1150, 110));        // a shin
            r.Add(skin, PBox.Of(bx + s * 420 - 270, y + 500, bz + 1000, bx + s * 420 + 270, y + 660, bz + 1560, 60));         // a foot
            r.Add(skin, PRound.Along(V(bx + s * 720, y + 2000, bz), V(bx + s * 640, y + 1320, bz + 620), 170, 150));          // an arm
            r.Add(skin, PBall.Of(V(bx + s * 600, y + 1290, bz + 760), V(190, 130, 230)));                                     // a hand on a knee
        }
        r.Add(skin, PBox.Of(bx - 640, y + 1150, bz - 420, bx + 640, y + 2150, bz + 330, 200));                                 // the trunk
        r.Add(gold, PBox.Of(bx - 500, y + 1900, bz + 250, bx + 500, y + 2100, bz + 360, 40));                                  // his collar
        r.Add((p, n) => n.Z > 0.3f && MathF.Abs(p.Y - (y + 2440)) < 34 && MathF.Abs(MathF.Abs(p.X - bx) - 170) < 80 ? new Vector3(60, 46, 40) : skin(p, n), PBall.Of(V(bx, y + 2400, bz), V(400, 380, 380)));
        r.Add(gold, PBall.Of(V(bx, y + 2380, bz - 300), V(620, 410, 70)));                                  // the sun behind his head
        r.Add(gold, PRound.Of(V(bx, y + 2670, bz), 300, 120, 360));                                                            // his crown
        r.Lamp(C(57), y + 1500, C(8.5f), Warm * 0.9f, 3000);
    }

    // ---- the middle terrace: the Sand Court and the dig, the Great Doors, the Offering Hall, the Sanctum
    private static void MiddleTerrace(BuRoom r, Surface pave)
    {
        var stone = Tex.Stone(Tex.Rgb(200, 176, 132), 768, 256, 8, 0.08f, 4);
        var dark = Tex.Plain(96, 78, 56);
        var sandy = (Surface)((p, n) => Tex.Rgb(214, 186, 130) * (0.88f + 0.16f * Tex.Noise(p, 140)));
        float y = MiddleY;
        // dunes blown in along the east wall and the south edge, a stone head half buried in one
        foreach (var (x, z, rx, ry, rz) in new[] { (60.5f, 28f, 900f, 260f, 2600f), (61f, 21f, 700, 330, 1500), (50f, 38f, 3000, 230, 700), (40f, 38.3f, 1800, 170, 500), (59f, 37f, 1500, 330, 1100) })
            r.Add(sandy, PBall.Of(V(C(x), y - 30, C(z)), V(rx, ry, rz)), PHalf.Of(V(0, y, 0), -Vector3.UnitY));
        var head = V(C(46), y + 120, C(36.6f));
        r.Add((p, n) => MathF.Abs(p.Y - head.Y - 130) < 30 && n.Z > 0.2f && MathF.Abs(MathF.Abs(p.X - head.X + 60) - 150) < 70 ? new Vector3(70, 56, 46) : stone(p, n), PBall.Of(head, V(420, 400, 380)).Turn(0, 0, 0.35f), PHalf.Of(V(0, y, 0), -Vector3.UnitY));
        // the students' dig against the terrace wall: two tents, a table of finds, crates, a pegged trench painted in the sand
        foreach (var (x, c) in new[] { (41f, Rust), (44.5f, Lapis) })
        {
            var ridge = V(C(x) + 500, y + 620, C(19) + 400);
            r.Add((p, n) => Tex.Wrap((int)p.Z, 200) < 20 ? Cream : c * (0.9f + 0.1f * Tex.Noise(p, 50)), PBox.Of(C(x), y, C(18) + 60, C(x) + 1000, y + 640, C(20) + 300, 0),
                PHalf.Of(ridge, Vector3.Normalize(V(1, 0.8f, 0))), PHalf.Of(ridge, Vector3.Normalize(V(-1, 0.8f, 0))));
        }
        var wood = Tex.Stone(Tex.Rgb(160, 126, 80), 600, 120, 5, 0.12f);
        r.Add(wood, PBox.Of(C(47.5f), y + 250, C(19), C(50), y + 290, C(20), 6));
        foreach (var x in new[] { 47.6f, 49.8f }) r.Add(dark, PBox.Of(C(x), y, C(19) + 60, C(x) + 50, y + 250, C(20) - 60, 4));
        Urn(r, C(48), y + 290, C(19.5f), 200, Tex.Rgb(170, 110, 70), Lapis); Urn(r, C(49.2f), y + 290, C(19.4f), 150, Tex.Rgb(190, 150, 100), Rust);
        Stack(r, 51, 52, 18, 19, MiddleL, 2, Tex.Rgb(150, 120, 70), 5);
        r.Lamp(C(46), y + 1100, C(21), Warm * 0.8f, 2400);

        // the Great Doors: the wall's north half, the lintel on its south pier, a broken low wall on to the terrace's edge with a gap
        // for walkers (its leaves are bodies, sliding along the wall's east face: BuProps)
        float lintel = y + 8 * 256, wallTop = y + 10 * 256;
        var gate = (Surface)((p, n) => n.X > 0.5f && p.Y > lintel + 60 && p.Y < lintel + 460 && Sign(((int)MathF.Floor((p.Z - C(18)) / 800)) % 3, Tex.Wrap((int)(p.Z - C(18)), 800) - 400, p.Y - lintel - 260, 150) ? Lapis : stone(p, n));
        r.Add(gate, PBox.Of(C(DoorsX), y, C(18), C(DoorsX + 2), wallTop, C(DoorsZ0), 16));
        r.Add(gate, PBox.Of(C(DoorsX), lintel, C(DoorsZ0), C(DoorsX + 2), wallTop, C(DoorsZ1 + 1), 16));
        r.Add(stone, PBox.Of(C(DoorsX), y, C(DoorsZ1 + 1), C(DoorsX + 2), wallTop, C(DoorsZ1 + 2), 16));
        r.Add(Tex.Plain(Gold), PBox.Of(C(DoorsX + 2), wallTop - 40, C(18), C(DoorsX + 2) + 40, wallTop + 30, C(DoorsZ1 + 2), 8));
        foreach (var (z0, z1, tall) in new[] { (32, 33, 520f), (36, 37, 420), (38, 39, 600) })
            r.Add(stone, PBox.Of(C(DoorsX) + 60, y, C(z0), C(DoorsX + 2) - 60, y + tall, C(z1 + 1), 40), PHalf.Of(V(0, y + tall, C(z0)), Vector3.Normalize(V(0, 1, z0 == 36 ? 0.2f : -0.15f))));

        // the Offering Hall: great urns along the terrace wall, small ones along the edge, the gong
        for (var x = 11; x <= 28; x += 3) if (x != 20) Urn(r, C(x) + 256, y, C(19) + 100, 760, Tex.Rgb(176, 112, 70), x % 2 == 0 ? Lapis : Cream);
        for (var x = 10; x <= 28; x += 6) Urn(r, C(x) + 256, y, C(38) + 256, 330, Tex.Rgb(190, 150, 100), Rust);
        foreach (var s in new[] { -1, 1 }) r.Add(dark, PRound.Of(V(C(20.5f) + s * 620, y, C(19)), 40, 1500));
        r.Add(dark, PRound.Along(V(C(20.5f) - 680, y + 1480, C(19)), V(C(20.5f) + 680, y + 1480, C(19)), 40));
        r.Add((p, n) => Gold * (0.75f + 0.25f * MathF.Cos(MathF.Sqrt((p.X - C(20.5f)) * (p.X - C(20.5f)) + (p.Y - y - 820) * (p.Y - y - 820)) / 22)), PRound.Along(V(C(20.5f), y + 820, C(19) - 20), V(C(20.5f), y + 820, C(19) + 20), 520));
        r.Lamp(C(18), y + 1300, C(30), Warm * 0.7f, 3000);

        // the Sanctum in the north-west corner: its east wall, its front with the gate's opening (the bars are a body), the sun-chariot
        // in relief on the terrace wall inside, a lamp that burns for nobody
        float wall = y + 1400;
        r.Add(stone, PBox.Of(C(9), y, C(18), C(10), wall, C(25), 16));
        r.Add(stone, PBox.Of(C(1), y, C(24), C(4), wall, C(25), 16));
        r.Add(stone, PBox.Of(C(7), y, C(24), C(9), wall, C(25), 16));
        r.Add(Tex.Plain(Gold), PBox.Of(C(1), wall, C(24) - 30, C(10) + 30, wall + 60, C(25) + 30, 10));
        r.Open(4, 6, MiddleL + 1, MiddleL + 6, 24, 24);
        float cx = SanctumRelief.X, cy = y + 700;
        r.Add((p, n) =>
        {
            if (n.Z < 0.5f) return Tex.Rgb(150, 116, 60);
            float u = p.X - cx, v = p.Y - cy;
            foreach (var w in new[] { -520f, 520 })
            {
                float d = MathF.Sqrt((u - w) * (u - w) + (v + 330) * (v + 330));
                if (d < 250 && (d > 200 || d < 40 || MathF.Abs(u - w) < 14 || MathF.Abs(v + 330) < 14 || MathF.Abs(u - w - v - 330) < 18 || MathF.Abs(u - w + v + 330) < 18)) return Gold;
            }
            if (MathF.Abs(u) < 820 && v > -200 && v < -110) return Gold;                    // the chariot's bed
            if (MathF.Sqrt(u * u + (v - 220) * (v - 220)) < 230) return Gold * 1.1f;        // the sun riding in it
            if (MathF.Sqrt(u * u + (v - 220) * (v - 220)) < 430 && Tex.Wrap((int)(MathF.Atan2(v - 220, u) * 5.1f + 100), 2) == 0) return Gold;
            return Tex.Rgb(150, 116, 60) * (0.9f + 0.2f * Tex.Noise(p, 70));
        }, PBox.Of(cx - 1100, y + 150, C(18), cx + 1100, y + 1300, C(18) + 60, 10));
        r.Glow(Tex.Plain(Amber * 255), 1.5f, PBall.Of(V(C(2.5f), y + 420, C(19)), 60)); r.Add(dark, PRound.Of(V(C(2.5f), y, C(19)), 50, 370, 20));
        r.Lamp(C(3.5f), y + 700, C(20.5f), Amber * 0.9f, 2000);
    }

    // ---- the Cistern Court: the cistern and its island shrine, the Esmers' cabin and lamps, the Lower Gate
    private static void CisternCourt(BuRoom r, Surface pave)
    {
        var stone = Tex.Stone(Tex.Rgb(200, 176, 132), 768, 256, 8, 0.08f, 4);
        float y = LowerY;
        // the water, a kerb's edge round it, the island and the stepping stone to it; nobody into the water
        r.Glow((p, n) => new Vector3(60, 130, 150) * (0.85f + 0.15f * MathF.Sin(MathF.Round(p.X) * MathF.PI / 128 + MathF.Round(p.Z) * MathF.PI / 64)), 0.55f, PBox.Of(C(12), y - 256, C(40), C(51), y - 70, C(47), 0));
        r.Block(12, 50, LowerL, LowerL + 3, 40, 46);
        r.Floor(29, 33, 42, 45, LowerL, pave); r.Open(29, 33, LowerL + 1, LowerL + 3, 42, 45);
        r.Floor(31, 31, 46, 46, LowerL, pave); r.Open(31, 31, LowerL + 1, LowerL + 3, 46, 46);
        r.Add(stone, PBox.Of(C(30) + 100, y, C(42) + 100, C(32) - 100, y + 260, C(43) + 300, 20));
        r.Glow(Tex.Plain(Amber * 255), 1.6f, PBall.Of(V(C(31), y + 330, C(43)), V(120, 70, 120)));
        r.Lamp(C(31), y + 500, C(43.5f), Amber * 0.9f, 1800);
        foreach (var x in new[] { 30, 32 }) Column(r, x, 42, y, 900, stone, 120, false);
        // broken columns along the court's south rim
        foreach (var (x, tall) in new[] { (14, 500f), (24, 300), (38, 620), (46, 380) }) Column(r, x, 60, y, tall, stone, 190, false);

        // the Esmers' first things, against the terrace wall east of the cistern: a site cabin, crates, floodlights
        var cabin = Tex.Steel(Tex.Rgb(170, 150, 80), 512, 5, 2);
        r.Lit(cabin, (p, n) => n.Z > 0.5f && p.Y > y + 330 && p.Y < y + 600 && Tex.Wrap((int)p.X, 700) > 200 && p.X > C(53) + 100, new Vector3(255, 226, 150), 1.1f,
            new Prim[] { PBox.Of(C(53), y, C(40) + 30, C(57), y + 780, C(42), 14) });
        r.Add(Tex.Plain(70, 74, 82), PBox.Of(C(53) - 40, y + 780, C(40), C(57) + 40, y + 830, C(42) + 60, 8));
        Stack(r, 59, 61, 40, 41, LowerL, 3, Tex.Rgb(130, 136, 96), 7);
        Mast(r, 52, 43, y, 1500, Cold, 2600, 0.8f, 0, 1);
        Mast(r, 58, 43, y, 1500, Cold, 2600, 0.8f, 0, 1);
        // the Lower Gate: two obelisks and the Esmers' steel lintel between them, eight layers clear
        foreach (var z in new[] { LowerGateZ0 - 1, LowerGateZ1 + 1 })
        {
            r.Add(stone, PRound.Of(V(C(62) + 256, y, C(z) + 256), 230, 2300, 120));
            r.Add(Tex.Plain(Gold), PRound.Of(V(C(62) + 256, y + 2300, C(z) + 256), 120, 200, 4));
        }
        r.Add(Tex.Stripes(Yellow, Black, 100), PBox.Of(C(62) + 180, y + 2060, C(LowerGateZ0) - 100, C(62) + 330, y + 2240, C(LowerGateZ1 + 1) + 100, 8));
    }

    // a ramp's cheek walls: a wall either side of it, a layer higher than its slope all the way down
    private static void Cheeks(BuRoom r, int x0, int x1, int z0, int z1, int high, Surface skin)
    {
        var cells = z1 - z0 + 1;
        float top = BuRoom.TopOf(high) + 256, low = top - cells * 256, north = z0 * 512, south = (z1 + 1) * 512;
        var slant = Vector3.Normalize(new Vector3(0, south - north, top - low));
        foreach (var x in new[] { x0 - 1, x1 + 1 })
        {
            r.Add(skin, PBox.Of(x * 512 + 60, 0, north, (x + 1) * 512 - 60, top, south + 200, 14), PHalf.Of(new Vector3(0, top, north), slant));
            for (var i = 0; i < cells; i++) r.Block(x, x, 0, high - i + 1, z0 + i, z0 + i);
        }
    }

    // the room's edges: nobody out of it but by its doors
    private static void Walls(BuRoom r, Surface skin)
    {
        var plain = Tex.Stone(Tex.Rgb(186, 160, 116), 768, 256, 9, 0.10f, 4);
        Surface wall = (p, n) => n.Z > 0.5f && Painting(p.X, p.Y) is { } c ? c * (0.86f + 0.14f * Tex.Noise(p, 40)) * (Tex.Noise(p + new Vector3(9, 9, 9), 260) > 0.78f ? 0.7f : 1) : plain(p, n);
        // the back walls, north and west, to the grid's top
        r.Add(wall, PBox.Of(0, 0, 512, 64 * 512, 25 * 256, 2 * 512));
        r.Add(plain, PBox.Of(0, 0, 2 * 512, 512, 25 * 256, DesertDoorZ0 * 512));
        r.Add(plain, PBox.Of(0, 0, (DesertDoorZ1 + 1) * 512, 512, 25 * 256, 63 * 512));
        // (over the Desert's doorway: its lintel eight layers up)
        r.Add(plain, PBox.Of(0, BuRoom.TopOf(UpperL) + 8 * 256, DesertDoorZ0 * 512, 512, 25 * 256, (DesertDoorZ1 + 1) * 512));
        // the terraces' edges: a parapet a layer high, open at each ramp's head
        Parapet(r, 1, 52, 17, UpperL, skin); Parapet(r, 58, 62, 17, UpperL, skin);
        Parapet(r, 1, 2, 39, MiddleL, skin); Parapet(r, 8, 62, 39, MiddleL, skin);
    }

    // a parapet along a terrace's south edge: cells x0-x1 of row z, a layer high on the floor at `layer`
    private static void Parapet(BuRoom r, int x0, int x1, int z, int layer, Surface skin)
    {
        float y = BuRoom.TopOf(layer);
        r.Add(skin, PBox.Of(x0 * 512, y, z * 512 + 200, (x1 + 1) * 512, y + 200, (z + 1) * 512 - 40, 14));
        r.Add(skin, PBox.Of(x0 * 512, y + 200, z * 512 + 170, (x1 + 1) * 512, y + 256, (z + 1) * 512 - 10, 20));
        r.Block(x0, x1, layer + 1, layer + 1, z, z);
    }

    // every column with nothing in it stops whoever would step into it, to the grid's top (the open sides, the edges)
    private static void Seal(BuRoom r)
    {
        for (var z = 0; z < BuRoom.Size; z++)
            for (var x = 0; x < BuRoom.Size; x++)
            {
                var empty = true;
                for (var y = 0; y < BuRoom.Height && empty; y++) empty = r.Col[BuRoom.At(x, y, z)] == 0;
                if (empty) r.Block(x, x, 0, BuRoom.Height - 1, z, z);
            }
    }
}

using System.Numerics;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.FrancoRefinery.RefineryKit;

namespace LBAAssembler.Terrain.FrancoRefinery;

// The two small rooms of the refinery, each at the end of a crawl-hole (the plan of 2026-12-28):
//   - the mess room (scene 145, under the Boiler House's terrace): a table with its benches, a pot-bellied stove, coats on their pegs,
//     mugs on a shelf with the boss's own among them, two men off shift. The game's three finds of this room are where
//     anybody would look: the clover in a tea tin in the locker whose door stands open, life in a lunch box on the coats' bench, magic in
//     a flask on a crate.
//   - the sample store (scene 146, off the filling hall's gallery): a bottle of every batch on its racks, each with its paper tag, one of
//     them in red ink; the game's life and magic in the first-aid case in the cupboard.
// Both come in at their south side, by a hatchway in the kerb, and stand clear of the grid's edge.
internal static partial class Refinery
{
    private const int RoomFloor = 4, AtRacks = 1;
    // (the hatchways: the first of their three cells along x, the row of the zone out)
    private const int MessHatch = 14, SampleHatch = 13, MessOut = 22, SampleOut = 20;
    private static readonly Vector3 Enamel = new(226, 222, 206), Lino = new(150, 60, 44), LinoLight = new(206, 188, 150), Panel = new(92, 104, 74), Rail = new(196, 182, 146);

    // where the two halls' crawl-holes put him down: just inside the hatchway, walking north as he was
    private static int[] IntoMess => new[] { MessHatch * 512, RoomFloor * 256, (MessOut - 2) * 512 - 256, 0, 0, 0, 0, 1 };
    private static int[] IntoSamples => new[] { SampleHatch * 512, RoomFloor * 256, (SampleOut - 2) * 512 - 256, 0, 0, 0, 0, 1 };

    // ---- a small room's shell: a floor with a wall north and west of it and a kerb with its railing south and east, a hatchway in the south one
    private static void Shell(RefineryRoom r, int x0, int x1, int z0, int z1, int hatch, int to, int top, int leaveTo, int[] landing)
    {
        const int F = RoomFloor, Foot = 1;
        r.Floor(x0, x1, z0, z1, F, foot: Foot);
        r.WallNorth(x0, x1, z0 - 1, F - 1, top); r.WallWest(x0 - 1, z0, z1, F - 1, top); r.Pillar(x0 - 1, z0 - 1, F - 1, top);
        r.Pillar(x1 + 1, z0 - 1, Foot, top); r.Pillar(x0 - 1, z1 + 1, Foot, top);
        r.RimX(x0, hatch - 1, z1 + 1, F, Foot); r.RimX(hatch + 3, x1, z1 + 1, F, Foot); r.RimCorner(x1 + 1, z1 + 1, F, Foot); r.RimZ(x1 + 1, z0, z1, F, Foot);
        r.RailAlongX(x0, hatch - 1, z1 + 1, F); r.RailAlongX(hatch + 3, x1, z1 + 1, F); r.RailAlongZ(x1 + 1, z0, z1 + 1, F);
        // (the way out: a dark strip between two painted edges, its end unseen)
        r.Floor(hatch, hatch + 2, z1 + 1, to, F, dark: true, foot: Foot);
        // (the west one 60 in, the depth it is sunk by: nearer the edge a few of its dots stayed in a brick of the hatchway's first cell, and stopped
        // whoever came to it by that side)
        foreach (var x in new[] { C(hatch) + 60, C(hatch + 3) - 88 }) Hazard(r, x, x + 86, C(z1 + 1) + 8, C(to + 1) - 8, L(F));
        r.Stop(hatch - 1, hatch - 1, F, F + 6, z1 + 2, to + 1); r.Stop(hatch + 3, hatch + 3, F, F + 6, z1 + 2, to + 1); r.Stop(hatch, hatch + 2, F, F + 6, to + 1, to + 1);
        WayOut(r, leaveTo, hatch * 512, (hatch + 3) * 512, F * 256, F * 256 + 1024, to * 512, (to + 1) * 512, landing);
    }
    // a lamp with an enamel shade hung from a pipe out of the north wall, its light on what is under it
    private static void Shade(RefineryRoom r, float x, float z, float wall, float y, float high, float glow = 1700)
    {
        Pipe(r, 26, Iron * 1.2f, false, false, V(x, high, wall), V(x, high, z), V(x, y + 300, z));
        r.Add(Tex.Plain(Iron), PRound.Along(V(x, high, wall), V(x, high, wall + 34), 78));
        r.Cut(Tex.Plain(new Vector3(40, 86, 74)), new Prim[] { PRound.Of(V(x, y, z), 330, 210, 90) }, PRound.Of(V(x, y - 4, z), 312, 190, 74));
        r.Add(Tex.Plain(Brass), PRound.Of(V(x, y + 200, z), 60, 110)); r.Add(Tex.Plain(Enamel), PRound.Of(V(x, y - 6, z), 336, 14));
        r.Glow(Tex.Plain(255, 226, 160), 1.2f, PBall.Of(V(x, y + 40, z), 110));
        r.Lamps.Add(new BrickBake.PointLamp(V(x, y - 60, z), new Vector3(0.95f, 0.8f, 0.5f), glow));
    }
    // a mug: enamel with its rim and its ear, tea in it
    private static void Mug(RefineryRoom r, float x, float y, float z, Vector3 colour, float turn = 0, bool tea = true)
    {
        var (s, c) = MathF.SinCos(turn);
        r.Add(Tex.Plain(colour), PRound.Of(V(x, y, z), 46, 96, 50)); r.Add(Tex.Plain(tea ? new Vector3(96, 48, 20) : colour * 0.45f), PRound.Of(V(x, y + 96, z), 40, 3)); r.Add(Tex.Plain(Blue), PRound.Of(V(x, y + 84, z), 52, 10));
        foreach (var k in new[] { 0.24f, 0.72f }) r.Add(Tex.Plain(colour), PRound.Along(V(x + c * 40, y + 96 * k, z + s * 40), V(x + c * 82, y + 96 * k, z + s * 82), 11));
        r.Add(Tex.Plain(colour), PRound.Along(V(x + c * 80, y + 20, z + s * 80), V(x + c * 80, y + 72, z + s * 80), 12));
    }

    // ==== scene 145
    private static RefineryRoom Mess(Works w)
    {
        var r = new RefineryRoom(MessRoom, "mess room", w.Library);
        const int F = RoomFloor, X0 = 11, X1 = 20, Z0 = 11, Z1 = 19, Top = 15;
        Shell(r, X0, X1, Z0, Z1, MessHatch, MessOut, Top, BoilerHouse, new[] { 17408, 768, 25088, 0, 0, 0, 0, 1 });
        float y = L(F), north = C(Z0), west = C(X0);

        // ---- lino in two colours over the plates, a painted dado round the walls
        r.OnFloor(() => r.Add((p, n) =>
        {
            float u = p.X / 256, v = p.Z / 256, fu = u - MathF.Floor(u), fv = v - MathF.Floor(v);
            var on = (((int)MathF.Floor(u) + (int)MathF.Floor(v)) & 1) == 0;
            return (on ? Lino : LinoLight) * (MathF.Min(MathF.Min(fu, 1 - fu), MathF.Min(fv, 1 - fv)) < 0.03f ? 0.7f : 1) * (0.86f + 0.2f * Tex.Noise(p, 70));
        }, PBox.Of(C(12), y, C(12) + 256, C(20), y + 5, C(19), 0)));
        var boards = (Surface)((p, n) => { var u = MathF.Abs(n.X) > MathF.Abs(n.Z) ? p.Z : p.X; var f = u / 128 - MathF.Floor(u / 128); return Panel * (f < 0.07f ? 0.6f : 0.92f + 0.12f * Tex.Rand((int)MathF.Floor(u / 128), 7)) * (0.94f + 0.1f * Tex.Noise(p, 50)); });
        r.OnWall(() =>
        {
            r.Add(boards, PBox.Of(west, y, north, C(X1 + 1), y + 1000, north + 22, 0)); r.Add(boards, PBox.Of(west, y, north, west + 22, y + 1000, C(Z1 + 1), 0));
            r.Add(Tex.Plain(Rail), PBox.Of(west, y + 1000, north, C(X1 + 1), y + 1056, north + 40, 12)); r.Add(Tex.Plain(Rail), PBox.Of(west, y + 1000, north, west + 40, y + 1056, C(Z1 + 1), 12));
            r.Add(Tex.Plain(Panel * 0.55f), PBox.Of(west, y, north, C(X1 + 1), y + 90, north + 34, 8)); r.Add(Tex.Plain(Panel * 0.55f), PBox.Of(west, y, north, west + 34, y + 90, C(Z1 + 1), 8));
        });

        // ---- the dart board in the corner, three darts in it
        r.OnWall(() =>
        {
            var c = V(C(12.05f), y + 1560, north);
            r.Add(Tex.Plain(Wood * 0.6f), PRound.Along(c, c + V(0, 0, 30), 300));
            r.Add((p, n) =>
            {
                float dx = p.X - c.X, dy = p.Y - c.Y, d = MathF.Sqrt(dx * dx + dy * dy), a = (MathF.Atan2(dy, dx) / MathF.Tau + 1) * 20 + 0.5f;
                var odd = ((int)a & 1) == 0;
                return d < 22 ? Red : d < 46 ? Green : d is > 128 and < 150 or > 212 and < 236 ? odd ? Red : Green : d > 236 ? Black : odd ? Bone * 0.9f : Black;
            }, PRound.Along(c + V(0, 0, 30), c + V(0, 0, 52), 268));
            foreach (var (dx, dy, k) in new[] { (30f, 60f, 0), (-90f, 20f, 1), (60f, -140f, 2) }) { r.Add(Tex.Plain(Brass), PRound.Along(c + V(dx, dy, 50), c + V(dx + 10, dy + 22, 150), 9)); r.Add(Tex.Plain(k == 1 ? Yellow : Red), PBox.At(c + V(dx + 13, dy + 30, 176), V(46, 46, 50), 4)); }
        });

        // ---- the lockers: five of sheet steel with their vents and their cards, the fourth one's door open
        for (var k = 0; k < 5; k++)
        {
            float a = C(13.2f) + k * 394, b = a + 384, z = north + 330, mid = (a + b) / 2;
            var paint = new Vector3(66, 92, 104) * (0.94f + 0.12f * Tex.Rand(k, 5));
            if (k == 3)
            {
                r.Cut(Brushed(paint), new Prim[] { PBox.Of(a, y, north + 24, b, y + 1500, z, 10) }, PBox.Of(a + 26, y + 50, north + 60, b - 26, y + 1460, z + 40, 0));
                r.Add(Brushed(paint * 0.8f), PBox.Of(a + 26, y + 1080, north + 60, b - 26, y + 1104, z - 20, 4)); Mug(r, mid - 60, y + 1104, north + 200, Yellow, 0.6f, false);
                r.Add(Tex.Plain(Tan * 0.8f), PRound.Along(V(mid + 40, y + 1140, north + 200), V(mid + 150, y + 1140, north + 200), 40));
                // (its door, hinged on its west side, right back against the next one: a leaf over the floor would stand in the way)
                var swing = 2.88f; var (s, c) = MathF.SinCos(swing); float dx = c * 186, dz = s * 186;
                r.Add(Brushed(paint * 1.08f), PBox.At(V(a + 6 + dx, y + 755, z + 8 + dz), V(372, 1430, 26), 8).Turn(-swing));
                r.Add(Tex.Plain(Bone), PBox.At(V(a + 6 + dx * 1.0f + s * 15, y + 1130, z + 8 + dz - c * 15), V(170, 210, 6), 2).Turn(-swing));
            }
            else
            {
                r.Add(Brushed(paint), PBox.Of(a, y, north + 24, b, y + 1500, z, 14)); r.Add(Brushed(paint * 1.12f), PBox.Of(a + 20, y + 60, z, b - 20, y + 1450, z + 14, 8));
                for (var v = 0; v < 4; v++) r.Add(Tex.Plain(Black), PBox.Of(mid - 90, y + 1270 + v * 36, z + 12, mid + 90, y + 1284 + v * 36, z + 18, 0));
                r.Add(Tex.Plain(Bone), PBox.Of(mid - 70, y + 1110, z + 12, mid + 70, y + 1190, z + 19, 2)); r.Add(Tex.Plain(Black * 1.4f), PBox.Of(mid - 48, y + 1142, z + 18, mid + (k % 2 == 0 ? 20 : 44), y + 1156, z + 21, 0));
                r.Add(Brushed(Brass), PRound.Along(V(b - 70, y + 760, z + 12), V(b - 70, y + 760, z + 50), 20)); r.Add(Tex.Plain(Iron), PBox.Of(b - 86, y + 660, z + 12, b - 54, y + 740, z + 34, 8));
            }
        }
        r.Stop(13, 14, F, F + 6, Z0, Z0); r.Stop(16, 16, F, F + 6, Z0, Z0); r.Stop(15, 15, F, F + 6, Z0, Z0);
        // (a kit bag and somebody's old cap on top of them)
        r.Add(Tex.Plain(Olive), PRound.Along(V(C(13.4f), y + 1610, north + 180), V(C(14.5f), y + 1610, north + 180), 110)); r.Add(Tex.Plain(Tan), PRound.Along(V(C(13.9f), y + 1610, north + 180), V(C(13.98f), y + 1610, north + 180), 116));
        r.Add(Tex.Plain(Blue), PBall.Of(V(C(16.4f), y + 1510, north + 190), V(130, 96, 130))); r.Add(Tex.Plain(Black), PBox.At(V(C(16.4f), y + 1512, north + 320), V(170, 16, 120), 8));

        // ---- the shelf over the dado with its mugs, the boss's own (brass, and nobody else's) at the end of it, his name under it
        r.OnWall(() =>
        {
            r.Add(Planks(Wood), PBox.Of(C(17.25f), y + 1230, north, C(18.95f), y + 1262, north + 170, 6));
            foreach (var x in new[] { 17.45f, 18.75f }) r.Add(Tex.Plain(Iron), PBox.Of(C(x) - 14, y + 1090, north, C(x) + 14, y + 1232, north + 130, 5));
            for (var k = 0; k < 4; k++) Mug(r, C(17.42f) + k * 150, y + 1262, north + 100, k == 1 ? new Vector3(172, 60, 48) : k == 2 ? Teal * 1.6f : Enamel, 0.5f + k, false);
            Mug(r, C(18.72f), y + 1262, north + 100, Brass * 1.25f, 0.7f, false);
            r.Add(Tex.Plain(Bone), PBox.Of(C(18.72f) - 110, y + 1150, north, C(18.72f) + 110, y + 1226, north + 8, 2));
        });
        WallWords(r, "BOSS", C(18.72f) - 23 * 7 / 2f - 4, y + 1163, north + 8, 7, Red);

        // ---- the stove in the corner: pot-bellied, on three feet and a sheet of iron, its door's bars bright; its flue up the wall, a kettle on it
        {
            float x = C(19.75f), z = north + 420;
            r.OnFloor(() => r.Add(Plates(Iron * 0.8f, 300, 300), PBox.Of(x - 460, y, north + 20, x + 440, y + 6, z + 470, 0)));
            foreach (var a in new[] { 0.6f, 2.7f, 4.7f }) r.Add(Tex.Plain(Iron), PRound.Of(V(x + MathF.Cos(a) * 190, y, z + MathF.Sin(a) * 190), 34, 150, 44));
            r.Add(Plates(IronDark, 260, 1000, (x, z, 260)), PRound.Of(V(x, y + 130, z), 210, 150, 290)); r.Add(Plates(IronDark, 260, 1000, (x, z, 290)), PRound.Of(V(x, y + 280, z), 290, 260, 280)); r.Add(Plates(IronDark, 260, 1000, (x, z, 260)), PRound.Of(V(x, y + 540, z), 280, 170, 200));
            foreach (var (h, rad) in new[] { (270f, 304f), (530f, 294f), (700f, 236f) }) r.Add(Tex.Plain(Iron * 1.3f), PRound.Of(V(x, y + h, z), rad, 28));
            r.Glow(Tex.Plain(Fire), 1.5f, PBox.At(V(x, y + 400, z + 262), V(210, 170, 60), 10)); for (var k = 0; k < 4; k++) r.Add(Tex.Plain(Black), PBox.At(V(x - 78 + k * 52, y + 400, z + 298), V(18, 190, 16), 4));
            r.Add(Tex.Plain(Iron * 1.2f), PBox.At(V(x, y + 500, z + 290), V(280, 26, 26), 6)); r.Add(Tex.Plain(Iron * 1.2f), PBox.At(V(x, y + 300, z + 290), V(280, 26, 26), 6));
            Pipe(r, 74, IronDark * 1.2f, false, false, V(x, y + 700, z - 90), V(x, y + 1500, z - 90), V(x, y + 1500, north - 40)); r.Add(Tex.Plain(Iron * 1.3f), PRound.Along(V(x, y + 1500, north), V(x, y + 1500, north + 36), 130));
            r.Add(Brushed(Teal * 1.5f), PRound.Of(V(x + 60, y + 728, z + 60), 118, 120, 88)); r.Add(Tex.Plain(Teal), PRound.Of(V(x + 60, y + 848, z + 60), 70, 22)); r.Add(Tex.Plain(Black), PBall.Of(V(x + 60, y + 884, z + 60), 22));
            r.Add(Brushed(Teal * 1.5f), PRound.Along(V(x + 140, y + 780, z + 110), V(x + 232, y + 860, z + 168), 26, 16));
            r.Add(Tex.Plain(Black), PRound.Along(V(x - 30, y + 960, z + 60), V(x + 150, y + 960, z + 60), 15)); foreach (var k in new[] { -30f, 150 }) r.Add(Tex.Plain(Black), PRound.Along(V(x + k, y + 960, z + 60), V(x + 60 + (k > 0 ? 100 : -100), y + 810, z + 60), 9));
            // (and the coffee: a red enamel pot beside the kettle, its rims black, its lid, its spout to the room and its ear -- Dottie's
            // flask is filled from it, RaceTrackStory.CoffeeStops, 2026-12-28)
            {
                float cx = x - 142, cz = z + 78, top = y + 728; var red = new Vector3(184, 50, 40);
                r.Add((p, n) => red * (0.9f + 0.16f * Tex.Noise(p, 26)), PRound.Of(V(cx, top, cz), 82, 176, 56)); r.Add(Tex.Plain(Black * 1.5f), PRound.Of(V(cx, top, cz), 85, 12)); r.Add(Tex.Plain(Black * 1.5f), PRound.Of(V(cx, top + 172, cz), 60, 12));
                r.Add(Tex.Plain(red), PBall.Of(V(cx, top + 184, cz), V(52, 26, 52))); r.Add(Tex.Plain(Black), PBall.Of(V(cx, top + 220, cz), 17));
                r.Add(Tex.Plain(red), PRound.Along(V(cx + 10, top + 74, cz + 60), V(cx + 34, top + 170, cz + 128), 25, 15));
                foreach (var (a, b) in new[] { (V(cx - 62, top + 150, cz - 18), V(cx - 122, top + 138, cz - 34)), (V(cx - 122, top + 138, cz - 34), V(cx - 118, top + 54, cz - 32)), (V(cx - 118, top + 54, cz - 32), V(cx - 74, top + 36, cz - 20)) }) r.Add(Tex.Plain(Black * 1.5f), PRound.Along(a, b, 12));
            }
            r.Lamps.Add(new BrickBake.PointLamp(V(x, y + 380, z + 420), new Vector3(1.2f, 0.6f, 0.2f), 1300));
            r.Stop(19, 20, F, F + 6, Z0, Z0 + 1);
        }

        // ---- the coats on their pegs down the west wall, a bench under them with boots; the men's own caps over two
        r.OnWall(() =>
        {
            r.Add(Planks(Wood), PBox.Of(west, y + 1330, C(12.6f), west + 34, y + 1450, C(17.6f), 8));
            var stuff = new[] { new Vector3(48, 74, 128), Yellow * 0.95f, new Vector3(110, 78, 52), new Vector3(48, 74, 128) * 1.1f, Olive * 0.9f };
            for (var k = 0; k < 5; k++)
            {
                float z = C(13.1f) + k * 500;
                r.Add(Brushed(Brass), PRound.Along(V(west + 30, y + 1390, z), V(west + 110, y + 1412, z), 15)); r.Add(Tex.Plain(Brass), PBall.Of(V(west + 112, y + 1414, z), 24));
                if (k == 3) { r.Add(Tex.Plain(Red), PRound.Of(V(west + 100, y + 1360, z), 120, 60, 96)); r.Add(Tex.Plain(Black), PBox.At(V(west + 200, y + 1366, z), V(100, 14, 150), 6)); continue; }
                var cloth = stuff[k]; Surface folds = (p, n) => cloth * (0.78f + 0.3f * MathF.Abs(MathF.Sin((p.Z - z) / 34 + 2 * Tex.Noise(p, 160)))) * (0.92f + 0.12f * Tex.Noise(p, 30));
                float low = y + (k is 1 or 2 ? 560 : 640);
                // (shoulders, the skirt wider than they are, two sleeves hanging, a collar, a row of buttons)
                r.Add(folds, PBall.Of(V(west + 96, y + 1290, z), V(80, 84, 150)));
                r.Add(folds, PRound.Along(V(west + 92, y + 1280, z), V(west + 100, low, z), 132, 178));
                foreach (var side in new[] { -1, 1 }) { r.Add(folds, PRound.Along(V(west + 100, y + 1286, z + side * 120), V(west + 124, y + 760, z + side * 178), 52, 58)); r.Add(Tex.Plain(cloth * 0.6f), PRound.Along(V(west + 123, y + 790, z + side * 175), V(west + 125, y + 756, z + side * 179), 61)); }
                r.Add(Tex.Plain(cloth * 1.15f), PRound.Along(V(west + 80, y + 1340, z - 70), V(west + 80, y + 1340, z + 70), 40));
                for (var b = 0; b < 4; b++) r.Add(Tex.Plain(k == 1 ? Black : Brass), PBall.Of(V(west + 100 + 134 + b * 9, y + 1180 - b * 140, z + 8), 15));
            }
        });
        r.Add(Planks(Wood * 1.1f), PBox.Of(west + 60, y + 400, C(12.7f), west + 420, y + 440, C(17.4f), 10));
        foreach (var z in new[] { 12.95f, 15.0f, 17.1f }) r.Add(Planks(Wood * 0.8f), PBox.Of(west + 100, y, C(z) - 30, west + 380, y + 402, C(z) + 30, 8));
        for (var k = 0; k < 3; k++) foreach (var side in new[] { 0, 1 }) { float z = C(13.5f) + k * 760 + side * 120; r.Add(Tex.Plain(Black * 1.6f), PBox.At(V(west + 250, y + 46, z), V(270, 90, 92), 30)); r.Add(Tex.Plain(Black * 1.6f), PRound.Of(V(west + 170, y + 40, z), 52, 220, 58)); }
        r.Stop(X0, X0, F, F + 6, 12, 17);

        // ---- the table with its cloth's worth of things, a bench either side
        {
            float x0 = C(14.1f), x1 = C(17.9f), z0 = C(14.85f), z1 = C(16.45f), h = 520;
            r.Add(Planks(Wood * 1.25f), PBox.Of(x0, y + h - 50, z0, x1, y + h, z1, 12)); r.Add(Planks(Wood * 0.9f), PBox.Of(x0 + 70, y + h - 130, z0 + 60, x1 - 70, y + h - 50, z1 - 60, 6));
            foreach (var x in new[] { x0 + 170, x1 - 170 }) { foreach (var z in new[] { z0 + 110, z1 - 110 }) r.Add(Planks(Wood * 0.95f), PBox.Of(x - 40, y, z - 40, x + 40, y + h - 60, z + 40, 12)); r.Add(Planks(Wood * 0.8f), PBox.Of(x - 26, y + 130, z0 + 110, x + 26, y + 190, z1 - 110, 8)); }
            foreach (var (a, b) in new[] { (C(14.04f), C(14.44f)), (C(16.86f), C(17.26f)) })
            {
                r.Add(Planks(Wood * 1.1f), PBox.Of(x0 + 60, y + 290, a, x1 - 60, y + 330, b, 10));
                foreach (var x in new[] { x0 + 240, x1 - 240 }) r.Add(Planks(Wood * 0.8f), PBox.Of(x - 34, y, a + 30, x + 34, y + 292, b - 30, 8));
            }
            float t = y + h;
            // (the pot, its spout and its ear; mugs; a loaf and its knife on a board; a hand of cards laid down; the paper)
            r.Add(Tex.Plain(new Vector3(120, 56, 36)), PBall.Of(V(C(15.9f), t + 104, C(15.5f)), V(136, 106, 136))); r.Add(Tex.Plain(new Vector3(120, 56, 36)), PRound.Of(V(C(15.9f), t, C(15.5f)), 90, 24)); r.Add(Tex.Plain(new Vector3(140, 68, 44)), PRound.Of(V(C(15.9f), t + 196, C(15.5f)), 60, 20)); r.Add(Tex.Plain(Brass), PBall.Of(V(C(15.9f), t + 232, C(15.5f)), 24));
            r.Add(Tex.Plain(new Vector3(120, 56, 36)), PRound.Along(V(C(15.9f) + 110, t + 90, C(15.5f) + 40), V(C(15.9f) + 224, t + 176, C(15.5f) + 80), 32, 18));
            foreach (var (a, b) in new[] { (150f, 60f), (150, 160), (-150, -1) }) if (b > 0) r.Add(Tex.Plain(new Vector3(120, 56, 36)), PRound.Along(V(C(15.9f) - 110, t + b, C(15.5f) - 40), V(C(15.9f) - 196, t + 110, C(15.5f) - 72), 16));
            Mug(r, C(14.75f), t, C(15.95f), Enamel, 2.4f); Mug(r, C(16.6f), t, C(15.1f), new(172, 60, 48), 0.2f); Mug(r, C(15.25f), t, C(15.05f), Teal * 1.6f, 4.0f); Mug(r, C(17.35f), t, C(15.95f), Enamel, 1.0f);
            r.Add(Planks(Wood * 1.5f), PBox.Of(C(16.85f), t, C(15.2f), C(17.65f), t + 20, C(15.62f), 8)); r.Add((p, n) => new Vector3(176, 116, 58) * (0.8f + 0.35f * Tex.Noise(p, 34)), PBall.Of(V(C(17.15f), t + 66, C(15.4f)), V(130, 74, 84))); r.Add(Tex.Plain(214, 190, 140), PBox.At(V(C(17.45f), t + 60, C(15.4f)), V(16, 96, 130), 8)); r.Add(Tex.Plain(Enamel), PBox.At(V(C(17.5f), t + 26, C(15.55f)), V(200, 10, 26), 2));
            for (var k = 0; k < 7; k++) r.Add(Tex.Plain(k % 3 == 2 ? new Vector3(186, 60, 50) : Bone), PBox.At(V(C(15.2f) + k * 58, t + 5 + k, C(16.0f) + (k % 2) * 30), V(62, 5, 88), 0).Turn(0.35f * (k - 3)));
            r.Add((p, n) => ((int)MathF.Floor(p.Z / 14) & 1) == 0 && Tex.Rand((int)(p.X / 24), (int)(p.Z / 14)) > 0.25f ? new Vector3(120, 116, 106) : Bone, PBox.At(V(C(14.65f), t + 8, C(15.3f)), V(250, 14, 330), 2).Turn(0.3f));
            r.Stop(14, 17, F, F + 6, 14, 17);
            Shade(r, C(16.0f), C(15.4f), north, y + 1750, y + 2350);
        }
        // ---- a crate of tea by the kerb, a coal scuttle; the wall's lamp
        Crate(r, C(19.55f), y, C(19) - 500, 560, 420, 480, Wood * 1.1f); FloorWordsOnCrate(r, "TEA", C(19.55f) + 150, y + 160, C(19) - 8, 14);
        r.Stop(19, 20, F, F + 5, 18, 18);
        r.Add(Brushed(Black * 2.2f), PRound.Of(V(C(18.62f), y, C(11.62f)), 120, 230, 150)); for (var k = 0; k < 9; k++) r.Add(Tex.Plain(44, 44, 50), PBall.Of(V(C(18.62f) + 90 * MathF.Cos(k * 2.4f) * (k / 9f), y + 230, C(11.62f) + 90 * MathF.Sin(k * 2.4f) * (k / 9f)), V(56, 44, 50)));
        r.Stop(18, 18, F, F + 3, 11, 11);
        WallLamp(r, V(west, y + 1900, C(18.6f)), false, new Vector3(255, 214, 140));

        r.Start = (C(MessHatch + 1.5f) is var sx ? (int)sx : 0, F * 256, (int)C(19), 2048);

        // ---- the three boxes (once the clover has been had they are gone the next time, as they were)
        Prize(r, w, 2, RefineryProps.CloverTin, C(13.2f) + 3 * 394 + 192, y + 50, C(12) + 10, true); Prize(r, w, 3, RefineryProps.LunchBox, C(12) + 10, y + 440, C(15.9f)); 
        // (from either side of its crate: from the table's he can't get at it)
        Prize(r, w, 4, RefineryProps.Flask, C(20.1f), y + 420, C(19) + 10, within: 900);

        // ---- the two of them (the second one pours himself a mug: the farm's gardener's pour, the game's own steps aside each time round)
        Somebody(r, "tea", RefineryPeople.TeaDrinker, C(13.5f), y, C(15.6f), 1024, Either($"6 <= var_game({Plant})", Say(w, RefineryLine.MessAfter, 4), Say(w, RefineryLine.MessTea, 4)));
        // (not while Twinsen is at the stove, two steps from him: Action there is the coffee's)
        const int AtStove = 7;
        Somebody(r, "napper", RefineryPeople.Napper, C(18.6f), y, C(15.4f), 3072, $"            if ({AtStove} != zone_obj(0))\n            {{\n{Either($"6 <= var_game({Plant})", Say(w, RefineryLine.MessNap, 5), Say(w, RefineryLine.MessWindow, 5), 4)}            }}\n", FrancoFarm.FarmRoom.GardenerIdle);
        // ---- the stove's coffee, from its front or its side: into Dottie's flask, or a mug (RaceTrackStory.CoffeeStops)
        r.Sense(AtStove, C(18), C(21) - 1, y - 100, y + 1500, C(11), C(14.1f));
        r.Put(RaceTrackScenes.InvisibleHelper((int)C(19.75f), (int)y + 780, (int)north + 500), $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({AtStove} == zone_obj(0))
        {{
{RaceTrackStory.PotOfCoffee(w.Say(RefineryLine.MessPotFill), w.Say(RefineryLine.MessPotCup))}        }}
    }}
}}
", null, "coffee");
        View(r, 1, X0 - 1, X1 + 2, F - 1, Top + 2, Z0 - 1, MessOut + 2, 16, F + 2, 16);
        return r;
    }
    // one of the game's finds of the room `r` was -- its actor `a`, what is in it as it was -- in a thing that belongs where it stands now
    private static void Prize(RefineryRoom r, Works w, int a, int body, float x, float y, float z, bool clover = false, int within = 0)
    {
        var was = w.Store.Load(r.Scene).Actors[a];
        if (RefineryProps.Actor(w.Game, body, x, y, z, stops: true) is not { } box) return;
        (box.OptionFlags, box.NbBonus) = (was.OptionFlags, was.NbBonus);
        var tag = $"box{a}";
        r.Put(box, $@"void comportement_0()
{{
{(r.Scene == MessRoom ? "    if (1 == var_game(120))\n    {\n        suicide();\n    }\n" : "")}    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({{a:{tag}}} == col_obj(0){(within > 0 ? $" || {within} > distance(0)" : "")})
    {{
        give_bonus(0);
{(clover ? "        set_var_game(120, 1);\n" : "")}        suicide();
    }}
}}
", null, tag);
    }
    // (letters on a crate's south side)
    private static void FloorWordsOnCrate(RefineryRoom r, string words, float x, float y, float z, float dot)
    {
        for (var row = 0; row < 7; row++) for (var c = 0; c < words.Length * 6; c++)
                if (Kit.Ink(words, c * dot + dot / 2, row * dot + dot / 2, dot)) r.Add(Tex.Plain(Black), PBox.Of(x + c * dot, y + row * dot, z - 4, x + (c + 1) * dot, y + (row + 1) * dot, z + 3, 0));
    }

    // ==== scene 146
    private static RefineryRoom Samples(Works w)
    {
        var r = new RefineryRoom(SampleStore, "sample store", w.Library);
        const int F = RoomFloor, X0 = 11, X1 = 17, Z0 = 11, Z1 = 17, Top = 14;
        Shell(r, X0, X1, Z0, Z1, SampleHatch, SampleOut, Top, BlendingHall, new[] { 16384, 2816, 26624, 0, 0, 0, 0, 1 });
        float y = L(F), north = C(Z0), west = C(X0);
        // the fuels' colours: what the vats hold, and what came of it
        var fuels = new[] { new Vector3(236, 90, 60), new(90, 170, 230), new(244, 196, 80), new(120, 210, 130), new(200, 120, 220), new(240, 150, 60), new(110, 220, 210), new(226, 226, 180) };
        // a bottle on its shelf: glass with its batch in it, a neck, a cork, a paper tag on a string (`red`: the one in red ink)
        void Bottle(float x, float at, float z, int k, bool south, bool red = false)
        {
            float full = 60 + 66 * Tex.Rand(k, 13), wide = 40 + 6 * Tex.Rand(k, 17);
            var fuel = fuels[(int)(Tex.Rand(k, 19) * fuels.Length) % fuels.Length];
            r.Glow(Tex.Plain(fuel), 0.72f, PRound.Of(V(x, at, z), wide, full)); r.Add(Tex.Plain(fuel * 0.35f + new Vector3(110, 130, 130) * 0.65f), PRound.Of(V(x, at + full, z), wide, 142 - full)); r.Add(Tex.Plain(150, 170, 166), PRound.Of(V(x, at + 142, z), wide, 40, 18));
            r.Add(Tex.Plain(150, 170, 166), PRound.Of(V(x, at + 180, z), 18, 34)); r.Add(Tex.Plain(Tan), PRound.Of(V(x, at + 212, z), 17, 22));
            Vector3 n = south ? Vector3.UnitZ : Vector3.UnitX, u = south ? Vector3.UnitX : Vector3.UnitZ;
            r.Add(Tex.Plain(red ? new Vector3(226, 60, 44) : Bone), PBox.At(V(x, at + 96, z) + n * (wide + 6) + u * 8, u * 50 + V(0, 74, 0) + n * 8, 2));
            if (!red) r.Add(Tex.Plain(90, 88, 84), PBox.At(V(x, at + 104, z) + n * (wide + 11) + u * 8, u * 34 + V(0, 8, 0) + n * 4, 0));
        }
        // ---- the racks: oak uprights and four shelves along the north wall and the west one
        var high = new[] { 90f, 430, 770, 1110 };
        void Rack(float a, float b, bool south, int seed, bool mark)
        {
            void Slab(Surface skin, float u0, float y0, float n0, float u1, float y1, float n1, float round) => r.Add(skin, south ? PBox.Of(u0, y0, north + n0, u1, y1, north + n1, round) : PBox.Of(west + n0, y0, u0, west + n1, y1, u1, round));
            var skins = Planks(Wood * 0.85f);
            for (var k = 0; k <= 3; k++) { var u = a + 30 + (b - a - 60) * k / 3; Slab(skins, u - 30, y, 10, u + 30, y + 1500, 350, 8); }
            foreach (var h in high) { Slab(Planks(Wood), a, y + h - 34, 10, b, y + h, 340, 6); Slab(Tex.Plain(Wood * 0.6f), a, y + h, 326, b, y + h + 36, 346, 5); Slab(Tex.Plain(Bone), a + 90, y + h - 30, 338, a + 230, y + h - 4, 345, 0); }
            Slab(Planks(Wood * 0.7f), a - 20, y + 1490, 10, b + 20, y + 1540, 370, 10);
            for (var s = 0; s < high.Length; s++)
                for (float u = a + 110; u < b - 90; u += 122)
                {
                    var k = seed + s * 97 + (int)(u - a) / 7;
                    // (a gap here and there, a bay's upright kept clear)
                    if (Tex.Rand(k, 23) > 0.9f && !(mark && s == 2 && u > a + 1000 && u < a + 1122) || Enumerable.Range(1, 2).Any(q => MathF.Abs(u - (a + 30 + (b - a - 60) * q / 3)) < 72)) continue;
                    var red = mark && s == 2 && u > a + 1000 && u < a + 1122;
                    if (south) Bottle(u, y + high[s], north + 230, k, true, red); else Bottle(west + 230, y + high[s], u, k, false);
                }
        }
        Rack(C(11.85f), C(15.4f), true, 3, true); r.Stop(X0, 15, F, F + 6, Z0, Z0);
        Rack(C(12.2f), C(17.6f), false, 500, false); r.Stop(X0, X0, F, F + 6, Z0, Z1);
        r.OnWall(() => { r.Add(Tex.Plain(Black), PBox.Of(C(12.2f), y + 1680, north, C(15.2f), y + 1920, north + 20, 8)); });
        WallWords(r, "SAMPLES", C(13.7f) - 41 * 24 / 2f, y + 1716, north + 20, 24, Yellow);
        // ---- the cupboard in the corner, its door open, a list on the inside of it, jars on its shelf, a cross over it
        {
            float a = C(16.6f), b = C(17.7f), z = north + 380;
            var paint = new Vector3(204, 200, 182);
            r.Cut(Brushed(paint, 0.05f), new Prim[] { PBox.Of(a, y, north + 14, b, y + 1420, z, 14) }, PBox.Of(a + 40, y + 60, north + 60, b - 40, y + 1370, z + 40, 0));
            foreach (var h in new[] { 640f, 1000 }) r.Add(Tex.Plain(paint * 0.8f), PBox.Of(a + 40, y + h, north + 60, b - 40, y + h + 26, z - 30, 4));
            for (var k = 0; k < 3; k++) { r.Add(Tex.Plain(k % 2 == 0 ? new Vector3(150, 90, 50) : Enamel), PRound.Of(V(a + 130 + k * 150, y + 666, north + 220), 52, 170)); r.Add(Tex.Plain(k % 2 == 0 ? Bone : Red), PRound.Of(V(a + 130 + k * 150, y + 836, north + 220), 40, 36)); }
            for (var k = 0; k < 2; k++) r.Add(Tex.Plain(k == 1 ? Red * 0.9f : new Vector3(70, 100, 120)), PBox.Of(a + 90 + k * 200, y + 1026, north + 120, a + 260 + k * 200, y + 1150 + k * 40, north + 300, 10));
            {
                // (its door, back against the rack's end)
                var (s, c) = MathF.SinCos(2.95f); float dx = c * 262, dz = s * 262;
                r.Add(Brushed(paint, 0.05f), PBox.At(V(a + 10 + dx, y + 715, z + 16 + dz), V(524, 1330, 26), 8).Turn(-2.95f)); r.Add(Tex.Plain(Bone), PBox.At(V(a + 10 + dx * 1.05f, y + 1000, z + 32 + dz), V(210, 260, 6), 2).Turn(-2.95f));
            }
            r.OnWall(() => { r.Add(Tex.Plain(Enamel), PBox.Of(C(17.15f) - 130, y + 1560, north, C(17.15f) + 130, y + 1820, north + 16, 6)); r.Add(Tex.Plain(Red), PBox.Of(C(17.15f) - 90, y + 1662, north, C(17.15f) + 90, y + 1718, north + 24, 2)); r.Add(Tex.Plain(Red), PBox.Of(C(17.15f) - 28, y + 1600, north, C(17.15f) + 28, y + 1780, north + 24, 2)); });
            r.Stop(16, 17, F, F + 6, Z0, Z0);
        }
        // ---- the bench where a batch is looked at: zinc-topped, a tall glass with its float, a lamp, a ledger lying open, tags and a pen
        {
            float x0 = C(15.7f), x1 = C(17.8f), z0 = C(14.3f), z1 = C(15.7f), h = 560, t = y + h;
            r.Add(Brushed(new(136, 142, 144), 0.06f), PBox.Of(x0, t - 44, z0, x1, t, z1, 10)); r.Add(Planks(Wood * 0.8f), PBox.Of(x0 + 50, y + 60, z0 + 50, x1 - 50, t - 44, z1 - 50, 8)); r.Add(Tex.Plain(Black * 1.6f), PBox.Of(x0 + 80, y, z0 + 80, x1 - 80, y + 60, z1 - 80, 0));
            for (var k = 0; k < 3; k++) { r.Add(Planks(Wood * 1.05f), PBox.Of(x0 + 90 + k * 310, y + 330, z1 - 52, x0 + 370 + k * 310, t - 70, z1 - 34, 8)); r.Add(Brushed(Brass), PBall.Of(V(x0 + 230 + k * 310, y + 420, z1 - 24), 24)); }
            r.Glow(Tex.Plain(244, 196, 80), 0.8f, PRound.Of(V(x0 + 200, t + 20, z0 + 230), 62, 250)); r.Add(Tex.Plain(170, 190, 186), PRound.Of(V(x0 + 200, t + 270, z0 + 230), 62, 90)); r.Add(Tex.Plain(150, 170, 166), PRound.Of(V(x0 + 200, t, z0 + 230), 110, 22)); r.Add(Tex.Plain(Red), PRound.Of(V(x0 + 200, t + 250, z0 + 230), 14, 200));
            r.Add(Brushed(Brass), PRound.Of(V(x1 - 200, t, z0 + 220), 100, 30)); r.Add(Brushed(Brass), PRound.Of(V(x1 - 200, t, z0 + 220), 18, 340)); r.Glow(Tex.Plain(120, 220, 170), 1.0f, PBall.Of(V(x1 - 200, t + 380, z0 + 220), V(140, 90, 110))); r.Lamps.Add(new BrickBake.PointLamp(V(x1 - 200, t + 330, z0 + 380), new Vector3(0.6f, 0.8f, 0.55f), 900));
            foreach (var side in new[] { -1, 1 }) r.Add((p, n) => n.Y > 0.5f && ((int)MathF.Floor(p.Z / 26) & 1) == 0 ? new Vector3(130, 126, 116) : Bone, PBox.At(V(C(16.7f) + side * 112, t + 26, z1 - 240), V(220, 22, 300), 6).Turn(0, 0, -side * 0.07f));
            r.Add(Tex.Plain(120, 40, 34), PBox.At(V(C(16.7f), t + 8, z1 - 240), V(470, 14, 320), 4)); r.Add(Tex.Plain(Red), PRound.Along(V(C(16.7f) + 60, t + 48, z1 - 300), V(C(16.7f) + 230, t + 60, z1 - 200), 9));
            for (var k = 0; k < 5; k++) r.Add(Tex.Plain(Bone), PBox.At(V(x0 + 380 + k * 30, t + 4 + k * 3, z0 + 170 + (k % 3) * 40), V(60, 5, 100), 0).Turn(k * 0.5f));
            r.Stop(16, 17, F, F + 5, 14, 15); r.Stop(15, 15, F, F + 5, 14, 15);
        }
        // ---- cases of empties by the rack, the lamps
        Crate(r, C(17.0f), y, C(17.05f), 420, 260, 440); for (var k = 0; k < 6; k++) r.Add(Tex.Plain(140, 166, 160), PRound.Of(V(C(17.0f) + 80 + (k % 3) * 130, y + 240, C(17.05f) + 120 + k / 3 * 190), 40, 110, 20));
        r.Stop(17, 17, F, F + 3, 17, 17);
        r.Lamps.Add(new BrickBake.PointLamp(V(C(14.4f), y + 1900, C(13.6f)), new Vector3(0.7f, 0.66f, 0.5f), 2200));
        WallLamp(r, V(west, y + 1960, C(15.5f)), false);

        r.Start = ((int)C(SampleHatch + 1.5f), F * 256, (int)C(17), 2048);
        Prize(r, w, 2, RefineryProps.FirstAid, C(17.15f), y + 60, C(12) + 10, within: 640);
        r.Sense(AtRacks, C(X0), C(16), y, y + 1200, north, C(13.4f)); r.Sense(AtRacks, C(X0), C(13.4f), y, y + 1200, C(13.4f) + 1, C(Z1 + 1));
        r.HeroLife = $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({AtRacks} == zone_obj(0))
        {{
            message_obj(0, {w.Say(RefineryLine.SampleTags)});
        }}
    }}
}}
";
        View(r, 1, X0 - 1, X1 + 2, F - 1, Top + 2, Z0 - 1, SampleOut + 2, 14, F + 2, 15);
        return r;
    }
}

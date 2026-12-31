using System.Numerics;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.FrancoRefinery.RefineryKit;

namespace LBAAssembler.Terrain.FrancoRefinery;

// Hall 4, the Blending and Filling Hall (scene 143): stop the belt without popping the safety. De La Fontaine's blends are mixed in three
// vats under the deck on the north side and run into drums on a line that crosses the floor; the stair to the deck, the staff door and his
// office are all on the far side of it, and the only way over is a gap in its guard.
//   - The belt runs at the start: whoever steps on it is thrown back by it.
//   - Its lever stops it (when no drum is in the gap), and starts it. The filler is still under steam then: its safety jets blow across
//     the gap for as long as the belt stands.
//   - Wheel Z sends the filler's steam to the roof. Z and the lever, whichever first: the belt stands, no jet.
//   - Once over (401 = 4) the next visit finds the filling hand's plank across it, and the belt standing for good.
// On the deck, by the office's door, the Nose: De La Fontaine's own blend tester. With the can of gazogem (item 15, not used up) Action at
// it puts a drop in: it sniffs, its lamp goes red, its bell rings, he speaks down the tube, and his door opens and stays open (401 = 5).
internal static partial class Refinery
{
    // (the scene's variables: the filler's steam sent to the roof; the belt asked to stop, and standing; the plank laid; the Nose tried)
    private const int FillerVented = 40, StopAsked = 41, BeltStands = 42, PlankLaid = 43, NoseTried = 44, BlenderHeard = 45;
    private const int OverTheBelt = 1, OnDeck = 2, BeltZone = 20, SafetyJet = 21, RoofVent = 22, OfficeSwitch = 8, Can = 15, NoseReach = 1150;
    private const int FillGallery = 11, FillFloor = 6, BlendDeck = 13;
    // the belt: its middle, where a drum comes from and goes to, and the gap's two sides (the drums run west)
    private static readonly float BeltZ = C(52), BeltFrom = C(62.1f), GapEast = C(52.7f), GapWest = C(49.3f), BeltTo = C(39.1f);
    private const int Drums = 5;
    // (the wheel and the lever stand three cells apart: whoever is right before one isn't within reach of the other)
    private const int LineReach = 950;

    private static IEnumerable<SteamJet> BlendingJets() => new[]
    {
        new SteamJet(BeltZone, C(50), C(52) - 1, L(FillFloor), L(FillFloor) + 1500, C(51) + 40, C(53) - 41, true, 0, 0, false, 0),
        new SteamJet(SafetyJet, C(50), C(52) - 1, L(FillFloor), L(FillFloor) + 3300, C(50), C(54) - 1, false, 0, 0, false, 35,
            (C(50.45f), L(FillFloor) + 30, C(50.5f)), (C(51.55f), L(FillFloor) + 30, C(50.5f)), (C(50.45f), L(FillFloor) + 30, C(53.5f)), (C(51.55f), L(FillFloor) + 30, C(53.5f))),
        // (over the roof: only to be seen and heard)
        new SteamJet(RoofVent, C(43.4f), C(43.6f), L(24.5f), L(24.6f), C(44.4f), C(44.6f), false, 0, 0, false, 30, (C(43.5f), L(20.4f), C(44.5f))),
    };

    private static RefineryRoom Blending(Works w)
    {
        var r = new RefineryRoom(BlendingHall, "Blending and Filling Hall", w.Library);
        var old = w.Old(BlendingHall);
        var sounds = RefinerySounds.Install(w.Game);
        const int G = FillGallery, F = FillFloor, D = BlendDeck, Foot = 4;

        // ---- the west gallery: the Cracking Hall's door in its west wall, the hole to the sample store in its north one
        r.Floor(32, 38, 50, 60, G, foot: Foot);
        r.WallWest(31, 50, 53, G - 1, 22); r.WallWest(31, 59, 60, G - 1, 18); r.Copy(old, 30, 31, G - 1, 23, 54, 58);
        r.Pillar(31, 49, G - 1, 22); r.Pillar(31, 61, G - 1, 18);
        r.WallNorth(32, 38, 49, G - 1, 20); r.WallNorth(39, 42, 49, Foot, 16);
        r.RimX(32, 38, 61, G, Foot); r.RimCorner(39, 61, G, Foot); r.RimZ(39, 50, 55, G, Foot); r.RimZ(39, 58, 60, G, Foot); r.FaceEast(39, 56, 57, Foot, G - 2);
        r.RailAlongX(32, 38, 61, G); r.RailAlongZ(39, 50, 55, G); r.RailAlongZ(39, 58, 61, G);
        r.Lamp(39, G, 61);
        r.Clear(33, 35, G, G + 3, 49, 49);
        r.Floor(33, 35, 49, 49, G, dark: true, foot: Foot);
        r.Pass(33, 35, G, G + 3, 48, 49); r.Stop(33, 35, G - 1, G - 1, 48, 48); r.Stop(33, 35, G, G + 3, 47, 47);
        r.Add(Tex.Plain(Deep), PBox.Of(C(33) + 2, L(G), C(49) + 6, C(36) - 2, L(G + 4) - 6, C(49) + 40, 0));
        foreach (var x in new[] { C(33) + 40, C(36) - 40 }) r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(x - 38, L(G), C(49) + 40, x + 38, L(G + 4) - 96, C(50) - 4, 12));
        r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(C(33) + 2, L(G + 4) - 126, C(49) + 40, C(36) - 2, L(G + 4) - 2, C(50) - 4, 12));

        // ---- the stair down, falling east
        r.Floor(40, 62, 50, 60, F, foot: Foot); r.Floor(44, 62, 40, 49, F, foot: Foot);
        r.StairsEast(39, 43, 56, 57, G, F);
        CheekX(r, C(40), C(44), L(G - 1), L(F), C(58) + 96, L(F)); CheekX(r, C(40), C(44), L(G - 1), L(F), C(56) - 96, L(F));
        for (var x = 39; x <= 43; x++) { r.Stop(x, x, G - 1 - (x - 39), G + 5 - (x - 39), 58, 58); r.Stop(x, x, G - 1 - (x - 39), G + 5 - (x - 39), 55, 55); }

        // ---- the filling floor's edges; the staff door in the east one
        r.RimX(40, 62, 61, F, Foot); r.RimCorner(63, 61, F, Foot); r.RimZ(63, 40, 46, F, Foot); r.RimZ(63, 52, 60, F, Foot);
        r.Copy(old, 63, 63, Foot, 15, 47, 51);
        r.RailAlongX(40, 62, 61, F); r.RailAlongZ(63, 40, 46, F); r.RailAlongZ(63, 52, 61, F);
        r.Lamp(63, F, 61);
        r.WallWest(43, 39, 48, Foot, 18); r.Pillar(43, 49, Foot, 18);

        // ---- the blending deck along the north side, its stair falling south; the office's door in its wall
        r.Floor(44, 62, 35, 38, D, foot: Foot);
        r.WallWest(43, 35, 38, D - 1, 22); r.Pillar(43, 34, D - 1, 22);
        r.WallNorth(44, 62, 34, D - 1, 22); r.Pillar(63, 34, Foot, 22);
        r.RimX(44, 57, 39, D, F); r.RimX(60, 62, 39, D, F); r.RimCorner(63, 39, D, Foot); r.RimZ(63, 35, 38, D, Foot);
        r.RailAlongX(44, 57, 39, D); r.RailAlongX(60, 62, 39, D); r.RailAlongZ(63, 35, 39, D);
        r.Lamp(63, D, 39);
        r.StairsSouth(58, 59, 39, 45, D, F);
        CheekZ(r, C(40), C(46), L(D - 1), L(F), C(58) - 96, L(F)); CheekZ(r, C(40), C(46), L(D - 1), L(F), C(60) + 96, L(F));
        for (var z = 39; z <= 45; z++) { r.Stop(57, 57, D - 1 - (z - 39), D + 5 - (z - 39), z, z); r.Stop(60, 60, D - 1 - (z - 39), D + 5 - (z - 39), z, z); }

        // ---- the office's doorway: two cells of the wall, a moulded frame of dark wood round it, his name over it, a red runner going in
        r.Clear(55, 56, D, D + 6, 34, 34); r.Floor(55, 56, 33, 34, D, dark: true, foot: Foot);
        r.Stop(54, 57, D, D + 7, 32, 32); r.Stop(54, 54, D, D + 7, 33, 33); r.Stop(57, 57, D, D + 7, 33, 33);
        var frame = Planks(Wood * 0.62f);
        r.OnFloor(() => r.Add((p, n) => new Vector3(122, 24, 26) * (0.8f + 0.3f * Tex.Noise(p, 30)), PBox.Of(C(55) + 150, L(D), C(33), C(57) - 150, L(D) + 5, C(35), 0)));
        r.Add(Tex.Plain(Deep), PBox.Of(C(55), L(D), C(33) + 4, C(57), L(D + 7), C(33) + 40, 0));
        r.Add(Tex.Plain(Wood * 0.5f), PBox.Of(C(55) + 2, L(D) + 1612, C(34) + 20, C(57) - 2, L(D + 7) - 2, C(35) - 6, 6));
        r.OnWall(() =>
        {
            foreach (var x in new[] { C(55) - 96, C(57) + 96 })
            {
                r.Add(frame, PBox.Of(x - 90, L(D), C(35), x + 90, L(D) + 1640, C(35) + 46, 10)); r.Add(Tex.Plain(Wood * 0.85f), PBox.Of(x - 44, L(D) + 220, C(35), x + 44, L(D) + 1560, C(35) + 62, 10));
                r.Add(Tex.Plain(Wood * 0.5f), PBox.Of(x - 94, L(D), C(35), x + 94, L(D) + 180, C(35) + 70, 10));   // (no wider: 10 further in it stood in the doorway's own cell, and a brick there stops whoever walks in)
            }
            r.Add(frame, PBox.Of(C(55) - 200, L(D) + 1630, C(35), C(57) + 200, L(D) + 1960, C(35) + 54, 10)); r.Add(Tex.Plain(Wood * 0.85f), PBox.Of(C(55) - 240, L(D) + 1950, C(35), C(57) + 240, L(D) + 2030, C(35) + 100, 14));
            r.Add(Brushed(Brass), PBox.Of(C(56) - 480, L(D) + 1700, C(35), C(56) + 480, L(D) + 1890, C(35) + 66, 8));
        });
        WallWords(r, "R. DE LA FONTAINE", C(56) - 17 * 6 * 9 / 2f, L(D) + 1764, C(35) + 66, 9, Black);

        // ---- three blending vats before the deck, each its own colour, their pipes along the wall and to the filler
        foreach (var (x, a, b, film, turn) in new[] { (47.1f, new Vector3(120, 30, 24), new Vector3(66, 20, 34), new Vector3(244, 150, 90), 0.5f), (51.2f, new(30, 62, 110), new(26, 34, 70), new(140, 210, 240), -0.3f), (55.3f, new(150, 104, 26), new(96, 60, 20), new(250, 226, 130), 0.9f) })
        {
            Vat(r, C(x), C(42.05f), L(F), 960, 1480, Teal, a, b, film, true, turn);
            Pipe(r, 70, Red, true, true, V(C(x) + 330, L(F) + 330, C(42.05f) + 830), V(C(x) + 330, L(F) + 330, C(44.4f)), V(C(x) + 330, L(F), C(44.4f)));
            r.Add(Brushed(Brass), PRound.Along(V(C(x) - 380, L(F) + 900, C(42.05f) + 850), V(C(x) - 380, L(F) + 900, C(42.05f) + 910), 130)); r.Glow(Tex.Plain(film), 0.8f, PRound.Along(V(C(x) - 380, L(F) + 900, C(42.05f) + 910), V(C(x) - 380, L(F) + 900, C(42.05f) + 918), 98));
        }
        r.Stop(45, 57, F, F + 6, 40, 43);
        foreach (var x in new[] { 45.9f, 48.7f, 60.8f }) WallLamp(r, V(C(x), L(D + 5), C(35)), true);
        Pipe(r, 90, Red, true, true, V(C(44.2f), L(D + 7.6f), C(35) + 110), V(C(53.2f), L(D + 7.6f), C(35) + 110));
        foreach (var x in new[] { 34.0f, 37.0f }) WallLamp(r, V(C(x), L(G + 6.4f), C(50)), true);
        WallLamp(r, V(C(41.5f), L(F + 6), C(50)), true); WallLamp(r, V(C(32), L(G + 5), C(51.5f)), false);

        // ---- the belt, flush with the floor: slats on the run, a steel curb either side; the hatch it goes into under the gallery, the cowl
        // it comes out of; the guard's rails, the gap painted
        r.OnFloor(() =>
        {
            r.Add((p, n) => { var u = p.X - MathF.Floor(p.X / 128) * 128; return u < 14 ? Iron * 0.9f : u < 24 ? Black : new Vector3(40, 40, 44) * (0.85f + 0.3f * Tex.Noise(p, 40)); }, PBox.Of(C(40), L(F), C(51) + 40, C(63), L(F) + 5, C(53) - 40, 0));
            foreach (var z in new[] { C(51), C(53) - 40 }) r.Add(Tex.Plain(Iron * 1.35f), PBox.Of(C(40), L(F), z, C(63), L(F) + 6, z + 40, 0));
        });
        r.RailAlongX(40, 49, 50, F); r.RailAlongX(52, 54, 50, F); r.RailAlongX(58, 60, 50, F);
        r.RailAlongX(40, 45, 53, F); r.RailAlongX(47, 48, 53, F); r.RailAlongX(52, 60, 53, F);
        Hazard(r, C(50), C(52), C(50) + 330, C(51) - 4, L(F)); Hazard(r, C(50), C(52), C(53) + 4, C(53) + 180, L(F));
        foreach (var x in new[] { 50.45f, 51.55f }) foreach (var z in new[] { 50.3f, 53.68f }) Nozzle(r, C(x), C(z), L(F), 130);
        r.Clear(39, 39, F, F + 2, 51, 52); r.Stop(39, 39, F, F + 2, 51, 52);
        r.Add(Tex.Plain(Deep), PBox.Of(C(39) - 40, L(F), C(51), C(39) + 6, L(F + 3), C(53), 0));
        foreach (var z in new[] { C(51) + 34, C(53) - 34 }) r.Add(Tex.Stripes(Yellow, Black, 80), PBox.Of(C(40) - 60, L(F), z - 32, C(40) - 2, L(F + 3) - 60, z + 32, 6));
        r.Add(Tex.Stripes(Yellow, Black, 80), PBox.Of(C(40) - 60, L(F + 3) - 100, C(51) + 2, C(40) - 2, L(F + 3) - 4, C(53) - 2, 6));
        for (var k = 0; k < 8; k++) r.Add(Tex.Plain(new Vector3(52, 50, 48) * (k % 2 == 0 ? 1 : 0.8f)), PBox.Of(C(40) - 44, L(F) + 190, C(51) + 72 + k * 111, C(40) - 26, L(F + 3) - 90, C(51) + 176 + k * 111, 4));
        // (the guard goes on over the belt at the gap's two sides: a bar the drums pass under and he doesn't -- along the standing belt he
        // came out behind the rails, and there the belt that started again had him for good)
        foreach (var x in new[] { C(49) + 330, C(52) + 182 })
        {
            foreach (var z in new[] { C(51) + 18, C(53) - 18 }) { r.Add(Tex.Plain(Iron), PRound.Of(V(x, L(F), z), 62, 30)); r.Add(Tex.Plain(Iron * 1.35f), PRound.Of(V(x, L(F), z), 34, 640)); }
            r.Add(Tex.Stripes(Yellow, Black, 100), PBox.Of(x - 40, L(F) + 552, C(51) - 10, x + 40, L(F) + 660, C(53) + 10, 14));
            for (var k = 0; k < 7; k++) r.Add(Tex.Plain(new Vector3(52, 50, 48) * (k % 2 == 0 ? 1 : 0.8f)), PBox.Of(x - 8, L(F) + 512, C(51) + 62 + k * 128, x + 8, L(F) + 556, C(51) + 178 + k * 128, 4));
        }
        r.Stop(49, 49, F, F + 5, 51, 52); r.Stop(52, 52, F, F + 5, 51, 52);
        // (the cowl over its other end: clear of the row north of the belt, where the yard's door puts him down)
        {
            float x0 = C(61) + 60, x1 = C(63) - 20, z0 = C(51) + 4, z1 = C(53) + 40, y1 = L(F) + 700;
            r.Cut(Plates(Olive, 420, 420), new Prim[] { PBox.Of(x0, L(F), z0, x1, y1, z1, 24) }, PBox.Of(x0 - 60, L(F) - 40, z0 + 60, x1 - 90, y1 - 90, z1 - 70, 0));
            r.Add(Tex.Stripes(Yellow, Black, 90), PBox.Of(x0 - 20, y1 - 96, z0 + 10, x0 + 20, y1 - 10, z1 - 10, 8));
            r.Add(Tex.Plain(Iron), PRound.Of(V((x0 + x1) / 2, y1 - 10, (z0 + z1) / 2), 170, 60)); r.Add(Brushed(Brass), PRound.Of(V((x0 + x1) / 2, y1 + 40, (z0 + z1) / 2), 60, 120)); r.Add(Tex.Plain(Red), PBall.Of(V((x0 + x1) / 2, y1 + 180, (z0 + z1) / 2), 74));
            r.Stop(61, 62, F, F + 5, 51, 53);
        }
        // ---- the filler: its column and tank north of the belt, its spout over it, fed from the vats overhead
        {
            float x = C(56.5f), z = C(50) + 200;
            r.Add(Plates(IronDark, 420, 420), PBox.Of(x - 620, L(F), z - 230, x + 620, L(F) + 300, z + 210, 18));
            foreach (var k in new[] { -1, 1 }) r.Add(Plates(Olive, 300, 420), PBox.Of(x + k * 470 - 110, L(F) + 300, z - 150, x + k * 470 + 110, L(F) + 980, z + 130, 16));
            r.Add(Plates(Teal * 1.1f, 420, 420, null), PRound.Along(V(x - 640, L(F) + 1180, z), V(x + 640, L(F) + 1180, z), 270)); foreach (var k in new[] { -1, 0, 1 }) r.Add(Tex.Plain(Iron), PRound.Along(V(x + k * 440 - 30, L(F) + 1180, z), V(x + k * 440 + 30, L(F) + 1180, z), 290));
            foreach (var k in new[] { -1, 1 }) r.Add(Brushed(Teal), PBall.Of(V(x + k * 640, L(F) + 1180, z), V(130, 262, 262)));
            Pipe(r, 72, Copper, false, true, V(x, L(F) + 1180, z + 200), V(x, L(F) + 1180, BeltZ), V(x, L(F) + 760, BeltZ)); r.Add(Brushed(Brass), PRound.Of(V(x, L(F) + 660, BeltZ), 52, 120, 96));
            r.Add(Brushed(Brass), PRound.Along(V(x + 250, L(F) + 1250, z + 230), V(x + 250, L(F) + 1250, z + 300), 118)); r.Glow(Tex.Plain(Bone), 0.8f, PRound.Along(V(x + 250, L(F) + 1250, z + 300), V(x + 250, L(F) + 1250, z + 306), 94)); r.Add(Tex.Plain(Red), PBox.At(V(x + 268, L(F) + 1270, z + 310), V(14, 84, 6), 0).Turn(0, 0, -0.7f));
            Pipe(r, 84, Red, true, true, V(C(55.3f) + 200, L(F) + 1180, C(42.9f)), V(C(55.3f) + 200, L(F) + 1980, C(42.9f)), V(C(55.3f) + 200, L(F) + 1980, z), V(x - 250, L(F) + 1980, z), V(x - 250, L(F) + 1400, z));
            r.Stop(55, 57, F, F + 5, 50, 50);
        }
        // (the filler's steam: up the west wall to its vent on the roof, a pipe from under wheel Z)
        Pipe(r, 80, Red, true, false, V(C(44) + 130, L(F), C(44.5f)), V(C(44) + 130, L(18.8f), C(44.5f)), V(C(43.5f), L(18.8f), C(44.5f)), V(C(43.5f), L(20.2f), C(44.5f)));
        r.Stop(44, 44, F, F + 6, 44, 44);

        // ---- wheel Z and the lever in the guard's place; full drums waiting for the tanker, crates of bungs, the ways painted
        Stand(r, C(46.5f), L(F), C(53.5f), Copper); r.Stop(46, 46, F, F + 6, 53, 53); r.Stop(49, 49, F, F + 6, 53, 53);
        for (var k = 0; k < 7; k++) Keg(r, C(60.6f) + (k % 3) * 400 + (k >= 5 ? 190 : 0), C(57.9f) + k / 3 * 400 + (k >= 5 ? -190 : 0), L(F) + (k >= 5 ? 470 : 0), k % 2 == 0 ? Teal : Olive, k % 2 == 0 ? Yellow : Red);
        r.Stop(60, 62, F, F + 5, 57, 60);
        Crate(r, C(40.3f), L(F), C(59.2f), 560, 460, 520); Crate(r, C(40.4f), L(F) + 460, C(59.3f), 400, 340, 380); Crate(r, C(41.7f), L(F), C(59.4f), 460, 380, 440);
        Keg(r, C(61.6f), C(41.0f), L(F), Teal, Yellow); Keg(r, C(62.4f), C(41.4f), L(F), Teal, Yellow); Keg(r, C(61.5f), C(41.9f), L(F), Olive, Red);
        Way(r, L(F), 60, Yellow, (C(44.4f), C(57)), (C(51), C(57)), (C(51), C(54.2f))); Way(r, L(F), 60, Yellow, (C(51), C(50)), (C(51), C(47.6f)), (C(59), C(47.6f)), (C(59), C(46.2f))); Way(r, L(F), 60, Yellow, (C(59), C(48.6f)), (C(59), C(49.5f)), (C(62.6f), C(49.5f)));
        // (his speaking tube, down the wall by his door: a brass mouth on a bracket)
        r.OnWall(() => { r.Add(Brushed(Brass), PRound.Of(V(C(58.3f), L(D) + 1060, C(35) + 40), 34, 1500)); r.Add(Tex.Plain(Iron), PBox.Of(C(58.3f) - 90, L(D) + 1500, C(35), C(58.3f) + 90, L(D) + 1580, C(35) + 60, 8)); });
        r.Add(Brushed(Brass), PRound.Along(V(C(58.3f), L(D) + 1060, C(35) + 40), V(C(58.3f), L(D) + 1000, C(35) + 220), 40, 130)); r.Add(Tex.Plain(Black), PRound.Along(V(C(58.3f), L(D) + 1000, C(35) + 220), V(C(58.3f), L(D) + 999, C(35) + 224), 108));

        // ---- the ways out
        WayOut(r, CrackingHall, 15872, 16384, 2816, 4608, 28160, 29696, 22016, 3328, 9728, 0, 0, 0, 0, 1);
        WayOut(r, Outside, 32256, 32768, 1536, 3584, 24576, 26112, 21504, 3365, 27300, 1, 1, 0, 0, 1);
        WayOut(r, Office, 28160, 29184, D * 256, D * 256 + 1500, 17408, 17920, 15872, 768, 18688, 0, OfficeSwitch, 0, 0, 1);
        Leaves(r, w, 15, 16, false); Leaves(r, w, 19, 20, false);
        r.Start = (16640, G * 256, 28928, 1024);

        // ---- the belt's jets, the places asked for
        foreach (var j in BlendingJets()) r.Add(j);
        r.Sense(OverTheBelt, C(44), C(63), L(F), L(F) + 1500, C(44), C(51) - 1);
        r.Sense(OnDeck, C(44), C(63), L(D) - 100, L(D) + 1500, C(34), C(39));

        // ---- the wheel, the lever, the filler's lamp, the plank
        WheelAt(r, w, "z", C(46.5f), L(F), C(53.5f));
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.LeverRun, C(49.5f), L(F), C(53.5f)), $@"void comportement_0()
{{
    if (1 == var_cube({StopAsked}) || 1 == var_cube({PlankLaid}))
    {{
        body({RefineryProps.LeverStop});
    }}
    else
    {{
        body({RefineryProps.LeverRun});
    }}
}}
", "label(0);\nstop();\n\nlabel(10);\nwait_nb_dizieme(8);\nsample(362);\n\nlabel(11);\nstop();\n", "lever");
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.LampRed, C(56.5f), L(F) + 1455, C(50) + 200), $@"void comportement_0()
{{
    if (1 == var_cube({FillerVented}) || 1 == var_cube({PlankLaid}))
    {{
        body({RefineryProps.LampGreen});
    }}
    else
    {{
        body({RefineryProps.LampRed});
    }}
}}
");
        // ---- the drums: each round and round, the belt's three stretches a label each -- to the gap, over it, on to the hatch -- standing
        // where it is when the belt does (a label and a step before each stretch's own: a track's goto goes past the label it is given, and l_track()
        // stays as it was)
        int gapEast = r.Point(GapEast, L(F), BeltZ), gapWest = r.Point(GapWest, L(F), BeltZ), away = r.Point(BeltTo, L(F), BeltZ), again = r.Point(BeltFrom, L(F), BeltZ);
        float apart = (BeltFrom - BeltTo) / Drums;
        for (var k = 0; k < Drums; k++)
        {
            float x = BeltFrom - 60 - apart * k;
            var on = x > GapEast ? 1 : x > GapWest ? 2 : 3;
            r.Put(RefineryProps.Actor(w.Game, RefineryProps.Drum, x, L(F) + 6, BeltZ, k * 700, moves: true), $@"void comportement_0()
{{
    if (1 == var_cube({BeltStands}))
    {{
        if (1 == l_track())
        {{
            set_track(label_11);
        }}
        if (2 == l_track())
        {{
            set_track(label_12);
        }}
        if (3 == l_track())
        {{
            set_track(label_13);
        }}
    }}
    else
    {{
        if (11 == l_track())
        {{
            set_track(label_1);
        }}
        if (12 == l_track())
        {{
            set_track(label_2);
        }}
        if (13 == l_track())
        {{
            set_track(label_3);
        }}
    }}
}}
", $"label(0);\ngoto(label_{on + 60});\n\nlabel(61);\nspeed(640);\nlabel(1);\nspeed(640);\ngoto_point_3d({gapEast});\n\nlabel(62);\nspeed(640);\nlabel(2);\nspeed(640);\ngoto_point_3d({gapWest});\n\nlabel(63);\nspeed(640);\nlabel(3);\nspeed(640);\ngoto_point_3d({away});\npos_point({again});\ngoto(label_61);\n\n" +
                string.Concat(new[] { 11, 12, 13 }.Select(l => $"label({l + 60});\nspeed(0);\n\nlabel({l});\nwait_nb_dizieme(2);\ngoto(label_{l + 60});\n\n")), $"drum{k}");
        }
        // (over the belt with nobody having stopped it: in by the staff door -- the plank is there for him)
        var clear = string.Join(" && ", Enumerable.Range(0, Drums).Select(k => $"2 != l_track_obj({{a:drum{k}}})"));
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Plank, C(51), L(F) - 500, C(52)), $@"void comportement_0()
{{
    if (4 <= var_game({Plant}))
    {{
        set_var_cube({PlankLaid}, 1);
        set_var_cube({BeltStands}, 1);
        set_track(label_10);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (0 == var_cube({PlankLaid}))
    {{
        if (1 == var_cube({StopAsked}))
        {{
            if (0 == var_cube({BeltStands}) && {clear})
            {{
                set_var_cube({BeltStands}, 1);
            }}
        }}
        else
        {{
            set_var_cube({BeltStands}, 0);
        }}
    }}
    if (4 > var_game({Plant}))
    {{
        if ({OverTheBelt} == zone_obj(0) || {OnDeck} == zone_obj(0))
        {{
            set_var_game({Plant}, 4);
            if (0 == var_cube({BeltStands}))
            {{
                set_var_cube({PlankLaid}, 1);
                set_var_cube({BeltStands}, 1);
                set_track(label_10);
            }}
        }}
    }}
    if (5 <= var_game({Plant}))
    {{
        set_change_cube({OfficeSwitch}, 1);
    }}
{JetFollows(BeltZone, $"0 == var_cube({BeltStands})")}{JetFollows(SafetyJet, $"1 == var_cube({BeltStands}) && 0 == var_cube({FillerVented}) && 0 == var_cube({PlankLaid})")}{JetFollows(RoofVent, $"1 == var_cube({FillerVented}) || 1 == var_cube({PlankLaid})")}}}
", $"label(0);\nstop();\n\nlabel(10);\npos_point({r.Point(C(51), L(F) + 6, C(52))});\n\nlabel(11);\nstop();\n", "mind");

        // ---- the Nose, De La Fontaine's voice in the tube, his door
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Nose, C(53.0f), L(D), C(35.6f), stops: true), $@"void comportement_0()
{{
    if ({NoseRang} <= var_game({Plant}))
    {{
        body({RefineryProps.NoseRung});
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == var_cube({NoseTried}))
    {{
        set_var_cube({NoseTried}, 0);
        if ({NoseRang} <= var_game({Plant}))
        {{
            message_obj(0, {w.Say(RefineryLine.NoseHad)});
        }}
        else if (0 < var_game({Can}))
        {{
            cinema_mode(1);
            set_dir_obj(0, NO_MOVE);
            message_obj(0, {w.Say(RefineryLine.NoseDrop)});
            set_track(label_10);
            set_comportement(comportement_2);
        }}
        else
        {{
            message_obj(0, {w.Say(RefineryLine.NoseNone)});
        }}
    }}
}}

void comportement_2()
{{
    if (11 == l_track())
    {{
        message_obj({{a:tube}}, {w.Say(RefineryLine.FontaineTube)});
        set_var_game({Plant}, {NoseRang});
        set_track_obj({{a:office}}, label_10);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
", $"label(0);\nstop();\n\nlabel(10);\n{(sounds.Sniff >= 0 ? $"sample({sounds.Sniff});\n" : "")}wait_nb_dizieme(18);\nbody({RefineryProps.NoseRung});\n{(sounds.Bell >= 0 ? $"sample({sounds.Bell});\n" : "")}wait_nb_dizieme(24);\n\nlabel(11);\nstop();\n", "nose");
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Mind, C(58.3f), L(D), C(35) + 200), tag: "tube");
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.OfficeDoor, C(55) + 4, L(D), C(34) + 420, stops: true), $@"void comportement_0()
{{
    if ({NoseRang} <= var_game({Plant}))
    {{
        set_armure({RaceTrackStory.WalkOverArmour});
        set_track(label_20);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (11 == l_track())
    {{
        set_armure({RaceTrackStory.WalkOverArmour});
        set_track(label_12);
    }}
}}
", $"label(0);\nstop();\n\nlabel(10);\nsample(770);\n{string.Concat(Enumerable.Range(1, 16).Select(k => $"beta({k * 60});\nwait_nb_dizieme(1);\n"))}\nlabel(11);\nstop();\n\nlabel(12);\nstop();\n\nlabel(20);\nbeta(960);\n\nlabel(21);\nstop();\n", "office");

        string Unless(string done) => $"                if (0 == var_cube({PlankLaid}))\n                {{\n{done}                }}\n";
        (r.HeroLife, r.HeroTrack) = Hands(new (string, int, string?, string)[]
        {
            ("z", LineReach, null, Unless(Flip(FillerVented))), ("lever", LineReach, null, Unless(Flip(StopAsked))),
            ("nose", NoseReach, null, $"                set_var_cube({NoseTried}, 1);\n"),
        });

        // ---- the filling hand by the stair's foot, the blender on the deck over the vats
        Somebody(r, "hand", RefineryPeople.FillingHand, C(46.4f), L(F), C(58.6f), 1536, Either($"1 == var_cube({PlankLaid})", Say(w, RefineryLine.HandPlank, 4), Say(w, RefineryLine.HandBelt, 4)));
        Somebody(r, "blender", RefineryPeople.Blender, C(49.2f), L(D), C(37.2f), 512, Either($"{NoseRang} <= var_game({Plant})", Say(w, RefineryLine.BlenderRung, 4), Say(w, RefineryLine.BlenderNose, 4)));

        CrawlHole(r, G, SampleStore);

        // ---- one view for the hall, one nearer the deck
        View(r, 1, 32, 64, F - 1, 12, 44, 62, 49, 8, 50);
        View(r, 2, 44, 64, 12, 24, 34, 45, 52, 11, 43);
        View(r, 3, 32, 40, 10, 24, 49, 62, 46, 9, 51);
        return r;
    }
}

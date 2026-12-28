using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using LBAAssembler.Terrain.BuTemple;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's two caves as they are drawn: the rock (Cavern), its floor's colours, and the plain things in them that do nothing -- the lanterns,
// the coffee crates, the barrels, the sacks -- modelled with it and drawn into its bricks, in its light and shadow. What Twinsen uses is a body
// still (DottieCaves.Scenes).
//   - The grotto: a worn sandstone floor, sand blown in over it from the mouth and lying along the walls, duckboards before the valve wall;
//     the causeway wet and dark, daylight down it from the mouth; still water beyond the lip, going out into the dark.
//   - The camp: packed sand, boards along the north wall before the chest and the stove, a red rug under the map table; nothing beyond its
//     lip but the dark.
internal static partial class DottieCaves
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 LampLight = new(1.0f, 0.74f, 0.44f), DayLight = new(0.80f, 0.92f, 1.0f);
    private static readonly Vector3 WoodBrown = new(142, 100, 62), WoodOld = new(118, 88, 60), Burlap = new(176, 146, 98), IronGrey = new(76, 60, 46), LampRed = new(168, 40, 30);

    // the camp's rug (under the map table and its chair) and its boards (along the north wall), the grotto's duckboards (cells, inclusive)
    private static readonly (int X0, int X1, int Z0, int Z1) CampRug = (19, 23, 21, 26), CampBoards = (22, 33, 18, 19), Duckboards = (17, 27, 21, 22);

    // ---- the grounds
    private static Vector3 Rock(float x, float z)
    {
        var c = Tex.Mix(V(150, 118, 88), V(124, 97, 74), Smooth(0.25f, 0.75f, Grain.Flat(x, z, 760, 2)));
        // (the beds the floor is worn down through: wide faint bands, winding)
        var bed = Grain.Flat(x + 0.35f * z, z, 1500, 9) * 7;
        c *= 0.95f + 0.09f * Smooth(0.0f, 0.5f, bed - MathF.Floor(bed));
        // (damp in the low places)
        c *= 1 - 0.09f * Smooth(0.55f, 0.80f, Grain.Flat(x, z, 900, 17));
        return c * (0.96f + 0.08f * Grain.Flat(x, z, 60, 18));
    }
    private static Vector3 Sand(float x, float z)
    {
        var c = Tex.Mix(V(196, 160, 112), V(178, 142, 98), Grain.Flat(x, z, 620, 19));
        var ripple = MathF.Sin((x * 0.35f + z + 190 * Grain.Flat(x, z, 700, 20)) * 0.052f);
        return c * (0.985f + 0.03f * ripple) * (0.975f + 0.05f * Grain.Flat(x, z, 40, 21));
    }
    // boards, their length along z or along x, `wide` units each, laid a little apart
    private static Vector3 Boards(float x, float z, bool alongX, float wide, Vector3 wood)
    {
        float u = alongX ? z : x, v = alongX ? x : z;
        var n = (int)MathF.Floor(u / wide);
        var f = u - n * wide;
        var length = 1500 + 500 * Tex.Rand(n, 3);
        var m = (int)MathF.Floor((v + Tex.Rand(n, 9) * length) / length);
        var g = v + Tex.Rand(n, 9) * length - m * length;
        var c = wood * (0.84f + 0.32f * Tex.Rand(n, m, 4)) * (0.92f + 0.16f * Grain.At(u, n * 77, v * 0.12f, 34));
        var gap = MathF.Min(MathF.Min(f, wide - f), MathF.Min(g, length - g) * 1.4f);
        return c * (0.42f + 0.58f * Smooth(3, 13, gap));
    }
    private static float Over((int X0, int X1, int Z0, int Z1) a, float x, float z) =>
        MathF.Min(MathF.Min(x - a.X0 * 512, (a.X1 + 1) * 512 - x), MathF.Min(z - a.Z0 * 512, (a.Z1 + 1) * 512 - z));

    private static Vector3 GrottoGround(float x, float z, float inside)
    {
        var p = GrottoPlan;
        if (z < p.NorthFace - 60) return Boards(x, z, true, 128, WoodOld * 0.9f);   // (the way through to the camp)
        var duck = Over(Duckboards, x, z);
        if (duck > 0 && MathF.Abs((z - Duckboards.Z0 * 512) / 512 - 1) > 0.02f) return Boards(x, z, false, 170, WoodOld) * (0.6f + 0.4f * Smooth(0, 14, duck));
        if (z > p.SouthEdge + 40)
        {
            // (the causeway: worn rock, wet at its sides, a line of sand trodden down its middle)
            var side = Smooth(40, 330, inside);
            var c = Rock(x, z) * (0.62f + 0.38f * side);
            c = Tex.Mix(c * V(0.90f, 1.0f, 1.0f), c, side);
            return Tex.Mix(c, Sand(x, z) * 0.94f, 0.75f * Smooth(300, 480, inside + 160 * (Grain.Flat(x, z, 330, 22) - 0.5f)));
        }
        // (sand from the mouth, thinning out into the cave; and swept up along the walls)
        var from = MathF.Sqrt(MathF.Pow((x - p.PassMidX) * 0.8f, 2) + MathF.Pow(p.SouthEdge + 400 - z, 2)) + 1500 * (Grain.Flat(x, z, 1100, 23) - 0.5f) + 420 * (Grain.Flat(x, z, 330, 24) - 0.5f);
        var sand = 1 - Smooth(1700, 3500, from);
        if (x < p.WestFace + 900 || z < p.NorthFace + 900) sand = MathF.Max(sand, 0.7f * (1 - Smooth(60, 520, inside + 460 * (Grain.Flat(x, z, 520, 25) - 0.4f))));
        return Tex.Mix(Rock(x, z), Sand(x, z), sand);
    }

    private static Vector3 CampGround(float x, float z, float inside)
    {
        if (Over(CampRug, x, z) > 0) return RugAt(x - CampRug.X0 * 512, z - CampRug.Z0 * 512);
        var board = Over(CampBoards, x, z);
        if (board > 0) return Boards(x, z, true, 128, WoodBrown) * (0.6f + 0.4f * Smooth(0, 14, board));
        // (sand trodden hard, the rock showing through it here and there)
        var bare = Smooth(0.62f, 0.80f, Grain.Flat(x, z, 1200, 26) + 0.12f * (Grain.Flat(x, z, 300, 27) - 0.5f));
        return Tex.Mix(Sand(x, z) * V(0.93f, 0.92f, 0.92f), Rock(x, z), bare * 0.85f);
    }
    // the rug: a red field, a gold border with a blue line inside it, three medallions down its middle, a fringe at its two ends
    private static Vector3 RugAt(float x, float z)
    {
        float wide = (CampRug.X1 - CampRug.X0 + 1) * 512, deep = (CampRug.Z1 - CampRug.Z0 + 1) * 512;
        float end = MathF.Min(z, deep - z), edge = MathF.Min(MathF.Min(x, wide - x), end - 50);
        var weave = 0.95f + 0.10f * Grain.Flat(x, z, 22, 28);
        if (end < 50) return ((int)(x / 22) & 1) == 0 ? V(206, 186, 140) * weave : Sand(x, z) * 0.7f;
        if (edge < 40) return V(120, 24, 22) * weave;
        if (edge < 150) return V(196, 154, 76) * weave * (0.88f + 0.12f * MathF.Sin((x + z) * 0.06f));
        if (edge < 190) return V(44, 60, 104) * weave;
        var part = (deep - 100) / 3;
        var mz = (z - 50) % part - part / 2;
        var d = MathF.Abs(x - wide / 2) * 0.72f + MathF.Abs(mz);
        var c = d < 90 ? V(206, 168, 90) : d < 190 ? V(44, 60, 104) : d < 250 ? V(206, 168, 90) : d < 330 ? V(104, 20, 20) : V(150, 34, 30);
        return c * weave;
    }

    // ---- the plain things
    // a hurricane lantern hung from a crook on a post: the post at (x, z), the lamp 260 out from it along (ax, az); its light
    private static void HungLamp(BuRoom r, float x, float z, int ax, int az, float strength = 1.15f, float reach = 5400)
    {
        var y = (float)FloorY;
        var from = r.Shapes.Count;
        Surface post = (p, n) => WoodOld * (0.86f + 0.28f * Grain.At(p.X, p.Y * 0.15f, p.Z, 30));
        r.Add((p, n) => V(140, 116, 92) * (0.9f + 0.2f * Grain.At(p.X, p.Y, p.Z, 60)), PRound.Of(V(x, y - 10, z), 150, 80, 110));
        r.Add(post, PBox.Of(x - 42, y, z - 42, x + 42, y + 1590, z + 42, 12));
        var lamp = V(x + ax * 260, y + 1300, z + az * 260);
        r.Add(Tex.Plain(IronGrey), PRound.Along(V(x, y + 1550, z), V(lamp.X, y + 1550, lamp.Z), 14));
        r.Add(Tex.Plain(IronGrey), PRound.Along(V(x, y + 1390, z), V(x + ax * 150, y + 1550, z + az * 150), 11));
        r.Add(Tex.Plain(IronGrey), PRound.Along(V(lamp.X, y + 1550, lamp.Z), lamp + V(0, 160, 0), 7));
        r.Add(Tex.Plain(LampRed), PRound.Of(lamp + V(0, 88, 0), 84, 74, 26));
        r.Glow((p, n) => Tex.Mix(V(255, 236, 170), V(255, 176, 80), Smooth(0, 90, MathF.Abs(p.Y - lamp.Y))), 1f, PRound.Of(lamp - V(0, 74, 0), 62, 162, 50));
        r.Add(Tex.Plain(LampRed), PRound.Of(lamp - V(0, 150, 0), 94, 80, 78));
        for (var i = from; i < r.Shapes.Count; i++) r.Shapes[i].NoShadow = true;
        // (its light from just under it: from inside it, its own foot kept it off the floor)
        r.Lamp(lamp.X, lamp.Y - 210, lamp.Z, LampLight * strength, reach);
        BlockAt(r, x, z);
    }
    private static void BlockAt(BuRoom r, float x, float z)
    {
        int cx = (int)(x / 512), cz = (int)(z / 512);
        r.Block(cx, cx, FloorLayer + 1, TopLayer, cz, cz);
    }
    // a barrel of staves, its hoops
    private static void Keg(BuRoom r, float x, float z, Vector3 wood)
    {
        var y = (float)FloorY;
        Surface staves = (p, n) =>
        {
            if (n.Y > 0.6f) return Boards(p.X, p.Z, false, 90, wood * 0.9f);
            var a = MathF.Atan2(p.Z - z, p.X - x) / MathF.Tau * 14;
            var f = a - MathF.Floor(a);
            return wood * (0.88f + 0.24f * Tex.Rand((int)MathF.Floor(a), 5)) * (0.62f + 0.38f * Smooth(0, 0.09f, MathF.Min(f, 1 - f))) * (0.93f + 0.14f * Grain.At(p.X, p.Y * 0.2f, p.Z, 30));
        };
        r.Add(staves, PRound.Of(V(x, y, z), 176, 300, 220));
        r.Add(staves, PRound.Of(V(x, y + 300, z), 220, 300, 176));
        foreach (var (at, wide) in new[] { (56f, 188f), (190f, 208f), (372f, 208f), (506f, 188f) })
            r.Add(Tex.Plain(IronGrey), PRound.Of(V(x, y + at, z), wide + 4, 38, wide + 4));
        BlockAt(r, x, z);
    }
    // a crate of coffee: planks, battens, a bean stencilled on its south side
    private static void CoffeeCrate(BuRoom r, float x, float y, float z, float w, float h, float d, Vector3 wood)
    {
        Surface planks = (p, n) =>
        {
            var c = n.Y > 0.6f ? Boards(p.X, p.Z, true, 104, wood) : Boards(p.Y, n.Z > 0.5f ? p.X : p.Z, false, 96, wood);
            if (n.Z < 0.5f) return c;
            float u = (p.X - x - w / 2) / 104, v = (p.Y - y - h / 2) / 66, s = u * 0.94f + v * 0.34f, t = v * 0.94f - u * 0.34f;
            return s * s + t * t < 1 && MathF.Abs(t - 0.22f * MathF.Sin(s * 2.6f)) > 0.13f ? c * 0.34f : c;
        };
        r.Add(planks, PBox.Of(x, y, z, x + w, y + h, z + d, 8));
        foreach (var (a, b) in new[] { (0f, 56f), (w - 56, w) })
        {
            r.Add((p, n) => wood * 0.78f * (0.92f + 0.16f * Grain.At(p.X, p.Y, p.Z, 40)), PBox.Of(x + a, y, z + d, x + b, y + h, z + d + 22, 6));
            r.Add((p, n) => wood * 0.78f * (0.92f + 0.16f * Grain.At(p.X, p.Y, p.Z, 40)), PBox.Of(x + w, y, z + d * (a > 0 ? 1 : 0) - (a > 0 ? 56 : 0), x + w + 22, y + h, z + d * (a > 0 ? 1 : 0) + (a > 0 ? 0 : 56), 6));
        }
    }
    // a sack of coffee beans, slumped, its neck tied
    private static void Sack(BuRoom r, float x, float y, float z, float size, float turn)
    {
        Surface cloth = (p, n) => Burlap * (0.90f + 0.10f * MathF.Sin(p.X * 0.16f + p.Z * 0.05f) * MathF.Sin(p.Y * 0.17f)) * (0.84f + 0.32f * Grain.At(p.X, p.Y, p.Z, 130));
        r.Add(cloth, PBall.Of(V(x, y + size * 0.40f, z), V(size * 0.62f, size * 0.52f, size * 0.50f)).Turn(turn));
        r.Add(cloth, PBall.Of(V(x, y + size * 0.72f, z), V(size * 0.42f, size * 0.36f, size * 0.36f)).Turn(turn));
        r.Add(Tex.Plain(V(96, 72, 44)), PRound.Of(V(x, y + size * 1.02f, z), size * 0.15f, size * 0.07f));
        r.Add(cloth, PRound.Of(V(x, y + size * 1.08f, z), size * 0.11f, size * 0.20f, size * 0.22f));
    }
    // small stones fallen about at (x, z): drawn on the floor, nobody stopped by them
    private static void Pebbles(BuRoom r, float x, float z, float about, int count, int seed)
    {
        for (var k = 0; k < count; k++)
        {
            float a = Tex.Rand(k, seed, 1) * MathF.Tau, far = about * MathF.Sqrt(Tex.Rand(k, seed, 2)), size = 20 + 46 * MathF.Pow(Tex.Rand(k, seed, 3), 2);
            var at = V(x + far * MathF.Cos(a), FloorY - size * 0.25f, z + far * MathF.Sin(a));
            var tint = V(150, 118, 90) * (0.8f + 0.4f * Tex.Rand(k, seed, 4));
            var stone = new Shape((p, n) => tint * (0.86f + 0.28f * Grain.At(p.X, p.Y, p.Z, 26)), new Prim[] { PBall.Of(at, V(size * 1.2f, size * 0.7f, size)).Turn(a) }) { Sink = 400 };
            r.Shapes.Add(stone);
        }
    }

    // ---- the rooms
    private static BuRoom GrottoRoom()
    {
        var p = GrottoPlan;
        var r = new BuRoom(Grotto, "valve grotto") { SkyPart = 1.15f, KeyPart = 0, Dark = 34 };
        var rock = new Cavern(p, new[]
        {
            new Lump(LumpKind.Spire, p.WestFace + 330, 14600, 330, 1850), new Lump(LumpKind.Spire, p.WestFace + 860, 14950, 150, 620), new Lump(LumpKind.Spire, p.WestFace + 420, 15300, 200, 980),
            new Lump(LumpKind.Spire, p.WestFace + 380, 16800, 240, 1500), new Lump(LumpKind.Spire, p.WestFace + 780, 16950, 150, 760), new Lump(LumpKind.Spire, p.WestFace + 560, 17420, 130, 430),
            new Lump(LumpKind.Boulder, p.WestFace + 250, 13600, 330, 300, 260, 0.5f), new Lump(LumpKind.Boulder, p.WestFace + 300, 17900, 420, 300, 300, 1.1f),
            new Lump(LumpKind.Spire, 14300, 14500, 200, 700), new Lump(LumpKind.Spire, 14560, 14620, 120, 420), new Lump(LumpKind.Boulder, 14150, 14760, 230, 170, 190, 0.3f),
            new Lump(LumpKind.Boulder, p.EastEdge - 260, 12500, 300, 280, 260, 0.9f), new Lump(LumpKind.Boulder, 16300, p.SouthEdge - 200, 380, 220, 260, 0.2f),
            new Lump(LumpKind.Boulder, 9150, p.SouthEdge - 230, 340, 200, 250, 2.3f), new Lump(LumpKind.Spire, 8800, p.SouthEdge - 300, 130, 420),
            // (out in the water)
            new Lump(LumpKind.Boulder, 15400, p.SouthEdge + 1150, 330, 330, 260, 0.6f), new Lump(LumpKind.Boulder, 9500, p.SouthEdge + 1500, 380, 360, 300, 1.7f), new Lump(LumpKind.Boulder, 14300, 21400, 260, 300, 220, 0.4f),
        }, (7300, 16400), (10900, 12400), GrottoGround);
        r.Shapes.Add(rock);
        r.Shapes.Add(new StillWater(rock, p.WestFace - 1400, p.EastEdge + 2600, p.NorthFace, (p.PassZ1 + 1) * 512 + 5200, FloorY - 330, new(p.PassMidX, (p.PassZ1 + 1) * 512)));
        HungLamp(r, p.WestFace + 500, 11500, 1, 0);
        HungLamp(r, p.EastEdge - 500, 11300, -1, 0);
        HungLamp(r, 10700, p.SouthEdge - 700, 0, -1);
        // (the daylight from the mouth)
        r.Lamp(p.PassMidX, FloorY + 2100, (p.PassZ1 + 1) * 512 + 700, DayLight * 1.5f, 7200);
        // her stores, by the lip on the east side: crates and sacks of coffee, two barrels; a third by the note
        CoffeeCrate(r, p.EastEdge - 1000, FloorY, 13330, 660, 440, 600, WoodBrown);
        CoffeeCrate(r, p.EastEdge - 960, FloorY + 440, 13420, 500, 380, 460, WoodBrown * 1.08f);
        r.Block(32, 33, FloorLayer + 1, TopLayer, 26, 27);
        Sack(r, p.EastEdge - 300, FloorY, 14480, 330, 0.4f); Sack(r, p.EastEdge - 660, FloorY, 14560, 310, 2.0f); Sack(r, p.EastEdge - 480, FloorY + 250, 14500, 290, 1.1f);
        r.Block(32, 33, FloorLayer + 1, TopLayer, 28, 28);
        Keg(r, p.EastEdge - 260, 15100, WoodBrown); Keg(r, p.EastEdge - 260, 15620, WoodBrown * 0.94f);
        Keg(r, p.WestFace + 780, 12800, WoodBrown);
        Pebbles(r, p.WestFace + 900, 14000, 700, 16, 5); Pebbles(r, 14350, 14900, 500, 12, 6); Pebbles(r, 16200, 17300, 600, 12, 7); Pebbles(r, 9400, 17500, 600, 12, 8); Pebbles(r, 16600, 11900, 500, 10, 9);
        Stops(r, p, rock);
        return r;
    }

    private static BuRoom CampRoom()
    {
        var p = CampPlan;
        var r = new BuRoom(Camp, "camp") { SkyPart = 1.1f, KeyPart = 0, Dark = 34 };
        var rock = new Cavern(p, new[]
        {
            new Lump(LumpKind.Spire, p.WestFace + 300, p.NorthFace + 330, 330, 1700), new Lump(LumpKind.Spire, p.WestFace + 800, p.NorthFace + 330, 140, 520),
            new Lump(LumpKind.Boulder, p.WestFace + 230, 12300, 300, 260, 240, 0.7f), new Lump(LumpKind.Spire, p.WestFace + 330, 16100, 170, 700),
            new Lump(LumpKind.Boulder, p.EastEdge - 240, 14700, 290, 230, 240, 0.4f), new Lump(LumpKind.Boulder, 10700, p.SouthEdge - 200, 330, 200, 240, 0.9f),
        }, (10000, 17200), (10300, 11400), CampGround);
        r.Shapes.Add(rock);
        HungLamp(r, ChestAt.X - 1000, p.NorthFace + 250, 0, 1);
        HungLamp(r, p.EastEdge - 450, 13800, -1, 0);
        HungLamp(r, p.WestFace + 400, 13300, 1, 0);
        // (the stove's fire; the grotto's light at the end of the way in)
        r.Lamp(16000, FloorY + 420, p.NorthFace + 850, V(1.0f, 0.68f, 0.40f) * 0.8f, 2300);
        r.Lamp(p.PassMidX, FloorY + 1700, (p.PassZ1 + 1) * 512 + 300, LampLight * 0.8f, 4200);
        CoffeeCrate(r, p.EastEdge - 960, FloorY, 11900, 640, 440, 580, WoodBrown);
        CoffeeCrate(r, p.EastEdge - 900, FloorY + 440, 11960, 480, 360, 440, WoodBrown * 1.08f);
        r.Block(32, 33, FloorLayer + 1, TopLayer, 23, 24);
        Sack(r, p.EastEdge - 260, FloorY, 12750, 320, 0.3f); Sack(r, p.EastEdge - 260, FloorY, 13130, 300, 1.4f);
        r.Block(33, 33, FloorLayer + 1, TopLayer, 24, 25);
        Keg(r, p.EastEdge - 260, 10600, WoodBrown);
        Pebbles(r, p.WestFace + 700, 11900, 500, 10, 15); Pebbles(r, 11000, 15900, 600, 12, 16); Pebbles(r, 16700, 15900, 500, 10, 17);
        Stops(r, p, rock);
        return r;
    }

    // What stops: everywhere but the floor, the way in and the way through; and in those, each cell where the rock (a spire, a boulder, a
    // rounded corner) is over the floor
    private static void Stops(BuRoom r, Plan p, Cavern rock)
    {
        bool Floor(int x, int z) => x >= p.X0 && x <= p.X1 && z >= p.Z0 && z <= p.Z1 || x >= p.PassX0 && x <= p.PassX1 && z > p.Z1 && z <= p.PassZ1 ||
                                    p.GapX0 >= 0 && x >= p.GapX0 && x <= p.GapX1 && z >= p.TunnelZ0 && z < p.Z0;
        for (var z = Math.Max(0, (p.GapX0 >= 0 ? p.TunnelZ0 : p.Z0) - 3); z <= Math.Min(BuRoom.Size - 1, p.PassZ1 + 5); z++)
            for (var x = Math.Max(0, p.X0 - 4); x <= Math.Min(BuRoom.Size - 1, p.X1 + 6); x++)
            {
                r.Block(x, x, 0, FloorLayer, z, z);
                var solid = !Floor(x, z);
                for (var k = 0; k < 8 * 8 * 6 && !solid; k++)
                    solid = rock.Air(V(x * 512 + 32 + 64 * (k & 7), FloorY + 45 + 230 * (k >> 6), z * 512 + 32 + 64 * (k >> 3 & 7))) < 0;
                if (solid) r.Block(x, x, FloorLayer + 1, TopLayer, z, z);
            }
    }
}

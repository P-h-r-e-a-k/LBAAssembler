using System.Numerics;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.FrancoTrail;

// De La Fontaine's office as it is seen (the plan's 5.6 and its floor plan, 2026-12-28: "It reads as the room of a rich, proud racing man who
// runs an oil company"): modelled from plain solids and drawn, lit by its own lamps, into bricks of its own (BuRoom, BrickBake -- as the Temple
// of Bu's rooms are). Eighteen cells by fourteen, its floor's top at 768; walls north and west, the camera's sides cut down to a sill, the
// only door in the south one. Whatever hangs on a wall stays within its last 130 units, in the wall's own cells: any brick in a floor's cell
// would stop a walker there.
internal static partial class FrancoOffice
{
    public const int FloorL = 2, FloorY = (FloorL + 1) * 256, X0 = 23, X1 = 40, Z0 = 25, Z1 = 38, DoorX0 = 31, DoorX1 = 32;
    private const float F = FloorY, WallTop = F + 9 * 256, Dado = F + 600;
    // the walls' faces, the round window's middle and size
    private const float NorthZ = Z0 * 512 - 130, WestX = X0 * 512 - 130, WindowX = 32 * 512, WindowY = F + 1390, WindowR = 780;
    private const float DeskTop = F + 512;

    private static readonly Vector3 Walnut = new(112, 70, 42), WalnutPale = new(146, 96, 58), Brass = new(214, 168, 72), BrassDark = new(150, 108, 40), Cream = new(232, 220, 190),
        Paper = new(222, 208, 170), Bottle = new(34, 92, 62), Racing = new(38, 116, 60), Burgundy = new(122, 30, 38), Ink = new(24, 26, 32), Iron = new(58, 62, 70),
        Silver = new(196, 202, 210), Leather = new(96, 40, 32), Soft = new(1.0f, 0.93f, 0.82f), RugGreen = new(42, 94, 48);

    private static BuRoom Room(byte[]? _ = null)
    {
        var r = new BuRoom(Scene, "De La Fontaine's office") { SkyPart = 0.86f, KeyPart = 0.66f };
        Shell(r);
        Window(r);
        Door(r);
        Desk(r);
        Cabinet(r);
        Dials(r);
        Map(r);
        Stove(r);
        Monster(r);
        Safe(r);
        TankerTable(r);
        VisitorChair(r, 29); VisitorChair(r, 35);
        ArmChair(r, C(34.5f), C(28.5f), 0.5f);
        r.Block(34, 34, FloorL + 1, FloorL + 4, 28, 28);
        Hangings(r);
        return r;
    }

    // ---- wood: a colour with its grain along the face's own upright (`flat`: along it), polished
    private static Surface Wood(Vector3 colour, bool flat = false) => (p, n) =>
    {
        var (u, v) = Tex.OnFace(p, n);
        if (flat) (u, v) = (v, u);
        var g = Tex.Noise(new Vector3(u, v / 7, 0), 22) * 0.6f + Tex.Noise(new Vector3(u, v / 5, 90), 9) * 0.4f;
        return colour * (0.84f + 0.32f * g);
    };
    private static Surface Metal(Vector3 colour) => (p, n) => colour * (0.80f + 0.30f * MathF.Max(0, n.Y) + 0.12f * MathF.Max(0, n.Z));

    // the floor: walnut and oak boards north to south, each its own shade, the pattern the same every two cells; the runner from the door to the
    // desk, burgundy with a gold border and gold drops down it; the round rug where he stands; the mat before the door
    private static Vector3 FloorAt(float x, float z)
    {
        // the runner
        float rx = MathF.Abs(x - WindowX), half = 1.5f * 512;
        if (rx < half && z >= C(31.35f))
        {
            if (z > C(38) + 90 && z < C(39) - 60 && rx < 430)
            {
                // (the mat: his letters on it)
                if (rx > 396 || z < C(38) + 118 || z > C(39) - 88) return new Vector3(70, 58, 44);
                return Ink3("DLF", x - (WindowX - 243), C(39) - 128 - z, 27) ? Brass : new Vector3(44, 38, 34);
            }
            var edge = MathF.Min(half - rx, z - C(31.35f));
            if (edge < 34) return Burgundy * 0.7f;
            if (edge < 80) return Brass * 0.92f;
            if (edge < 110) return Burgundy * 0.62f;
            // (the drops: two rows, one every cell, set off by half a cell)
            float dx = rx - 330, row = z / 512, dz = (row - MathF.Floor(row)) * 512 - 256;
            if (Drop(dx, dz, 84)) return Brass * 0.85f;
            var mid = ((row + 0.5f) - MathF.Floor(row + 0.5f)) * 512 - 256;
            if (Drop(rx, mid, 116)) return Brass * 0.9f;
            return Burgundy * (0.94f + 0.10f * Tex.Rand((int)MathF.Floor(x / 32) & 31, (int)MathF.Floor(z / 32) & 31, 5));
        }
        // the rug behind the desk
        float ax = x - WindowX, az = z - C(28.35f), d = MathF.Sqrt(ax * ax + az * az * 1.15f);
        if (d < 880)
        {
            if (d > 846) return RugGreen * 0.6f;
            if (d > 800) return Brass * 0.9f;
            if (d > 768) return RugGreen * 0.6f;
            var a = MathF.Atan2(az, ax);
            if (d > 560 && d < 690 && MathF.Abs(MathF.Sin(a * 6)) > 0.80f) return Brass * 0.75f;
            if (d > 470 && d < 500) return Brass * 0.75f;
            if (Drop(ax, az + 30, 210)) return Drop(ax, az + 24, 150) ? RugGreen * 1.25f : Brass * 0.85f;
            return RugGreen * (0.94f + 0.10f * Tex.Rand((int)MathF.Floor(x / 32) & 31, (int)MathF.Floor(z / 32) & 31, 6));
        }
        // the boards
        var board = (int)MathF.Floor(x / 128);
        var along = z + (board * 5 & 3) * 256;
        var piece = (int)MathF.Floor(along / 1024);
        float fx = x - board * 128, fz = along - piece * 1024;
        var shade = 0.88f + 0.22f * Tex.Rand(board & 7, piece & 1, 3);
        var wood = (board & 1) == 0 ? new Vector3(134, 92, 66) : new Vector3(120, 81, 55);
        var grain = Tex.Noise(new Vector3(x, z / 6, 7), 16, 64) * 0.16f + 0.92f;
        return fx < 12 || fz < 12 ? wood * 0.55f : wood * shade * grain;
    }
    private static bool Ink3(string words, float u, float v, float dot) => Ink(words, u, v, dot);
    // a drop of gazogem: its round foot at +v, its tip at -v, `size` its half height
    private static bool Drop(float u, float v, float size)
    {
        var r = size * 0.52f;
        float cu = u, cv = v - size * 0.40f;
        if (cu * cu + cv * cv < r * r) return true;
        if (v < -size || cv > 0) return false;
        var t = (v + size) / (size * 1.40f);
        return MathF.Abs(u) < r * t * (0.55f + 0.45f * t);
    }

    private static void Shell(BuRoom r)
    {
        // the floor's slab: boards over riveted steel (the office hangs at the top of the plant), out under the sills
        var girder = Tex.Steel(new Vector3(70, 96, 100), 512, 8);
        Surface top = (p, n) => n.Y > 0.6f ? FloorAt(MathF.Round(p.X), MathF.Round(p.Z)) * (0.97f + 0.05f * Tex.Rand((int)p.X >> 3 & 63, (int)p.Z >> 3 & 63)) : p.Y > F - 34 ? Walnut * 0.8f : p.Y > F - 60 ? Brass * 0.8f : girder(p, n);
        r.Add(top, PBox.Of(WestX - 40, F - 256, NorthZ - 40, C(X1 + 1) + 190, F, C(Z1 + 1) + 190, 8));
        r.Block(X0, X1, FloorL, FloorL, Z0, Z1);
        r.Block(DoorX0, DoorX1, FloorL, FloorL, Z1 + 1, Z1 + 1);
        // what stops all round
        r.Block(X0 - 1, X1 + 1, FloorL + 1, FloorL + 8, Z0 - 1, Z0 - 1);
        r.Block(X0 - 1, X0 - 1, FloorL + 1, FloorL + 8, Z0, Z1);
        r.Block(X1 + 1, X1 + 1, FloorL + 1, FloorL + 6, Z0 - 1, Z1 + 1);
        r.Block(X0 - 1, DoorX0 - 1, FloorL + 1, FloorL + 6, Z1 + 1, Z1 + 1);
        r.Block(DoorX1 + 1, X1 + 1, FloorL + 1, FloorL + 6, Z1 + 1, Z1 + 1);
        r.Block(DoorX0, DoorX1, FloorL + 1, FloorL + 6, Z1 + 2, Z1 + 2);

        // the walls: a green paper with drops over the walnut panelling, the window's hole through the north one
        Surface paper = (p, n) =>
        {
            // (their tops, and their ends where they are cut off)
            if (n.Y > 0.6f || n.X > 0.6f && p.X > C(X1 + 1) - 20 || n.Z > 0.6f && p.Z > C(Z1 + 1) - 20) return Walnut * 0.55f;
            var (u, v) = Tex.OnFace(p, n);
            int row = (int)MathF.Floor(v / 230);
            float cu = u + (row & 1) * 115, du = cu - MathF.Floor(cu / 230) * 230 - 115, dv = v - row * 230 - 115;
            var ground = new Vector3(48, 88, 78);
            if (Drop(du, -dv, 58)) return new Vector3(74, 118, 100);
            return MathF.Abs(MathF.Abs(du) + MathF.Abs(dv) - 112) < 9 ? new Vector3(58, 100, 88) : ground;
        };
        r.Cut(paper, new Prim[] { PBox.Of(WestX - 330, F - 256, NorthZ - 330, C(X1 + 1), WallTop, NorthZ, 6) },
            new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ - ViewDepth), V(WindowX, WindowY, NorthZ + 60), WindowR) });
        r.Add(paper, PBox.Of(WestX - 330, F - 256, NorthZ - 330, WestX, WallTop, C(Z1 + 1), 6));

        var wood = Wood(Walnut); var pale = Wood(WalnutPale); var lying = Wood(Walnut, true);
        // the panelling, along a wall: a plinth, the boards' field, raised panels every 1.25 cells, the rail over them
        void North(float x0, float x1)
        {
            r.Add(lying, PBox.Of(x0, F, NorthZ, x1, F + 110, NorthZ + 62, 16));
            r.Add(wood, PBox.Of(x0, F, NorthZ, x1, Dado, NorthZ + 26, 4));
            var n = Math.Max(1, (int)MathF.Round((x1 - x0) / 620));
            for (var k = 0; k < n; k++)
            {
                float a = x0 + (x1 - x0) * k / n + 60, b = x0 + (x1 - x0) * (k + 1) / n - 60;
                r.Add(pale, PBox.Of(a, F + 165, NorthZ + 20, b, Dado - 60, NorthZ + 56, 26));
            }
            r.Add(lying, PBox.Of(x0, Dado - 20, NorthZ, x1, Dado + 44, NorthZ + 74, 20));
            r.Add(Tex.Plain(Brass), PRound.Along(V(x0, Dado + 50, NorthZ + 34), V(x1, Dado + 50, NorthZ + 34), 13));
        }
        void West(float z0, float z1)
        {
            r.Add(lying, PBox.Of(WestX, F, z0, WestX + 62, F + 110, z1, 16));
            r.Add(wood, PBox.Of(WestX, F, z0, WestX + 26, Dado, z1, 4));
            var n = Math.Max(1, (int)MathF.Round((z1 - z0) / 620));
            for (var k = 0; k < n; k++)
            {
                float a = z0 + (z1 - z0) * k / n + 60, b = z0 + (z1 - z0) * (k + 1) / n - 60;
                r.Add(pale, PBox.Of(WestX + 20, F + 165, a, WestX + 56, Dado - 60, b, 26));
            }
            r.Add(lying, PBox.Of(WestX, Dado - 20, z0, WestX + 74, Dado + 44, z1, 20));
            r.Add(Tex.Plain(Brass), PRound.Along(V(WestX + 34, Dado + 50, z0), V(WestX + 34, Dado + 50, z1), 13));
        }
        North(WestX, C(X1 + 1)); West(NorthZ, C(Z1 + 1));
        // the pilasters: their shafts from the plinth to the cornice, a base and a capital
        void Pilaster(Vector3 at, bool north)
        {
            Vector3 Of(float along, float y, float proud) => north ? V(at.X + along, y, NorthZ + proud) : V(WestX + proud, y, at.Z + along);
            void Piece(float half, float y0, float y1, float proud, Surface s, float round)
            {
                Vector3 a = Of(-half, y0, 0), b = Of(half, y1, proud);
                r.Add(s, PBox.Of(a.X, a.Y, a.Z, b.X, b.Y, b.Z, round));
            }
            Piece(130, F, F + 150, 96, lying, 16); Piece(96, F + 150, WallTop - 300, 70, wood, 14);
            Piece(44, F + 260, WallTop - 420, 84, pale, 12);
            Piece(120, WallTop - 300, WallTop - 250, 92, Tex.Plain(Brass), 14); Piece(140, WallTop - 250, WallTop - 190, 104, lying, 14);
        }
        foreach (var x in new[] { 23.35f, 27.75f, 36.1f, 40.6f }) Pilaster(V(C(x), 0, 0), true);
        foreach (var z in new[] { 25.6f, 31.4f, 35.55f, 38.6f }) Pilaster(V(0, 0, C(z)), false);
        // the cornice: three steps, the middle one gold
        r.Add(lying, PBox.Of(WestX, WallTop - 190, NorthZ, C(X1 + 1), WallTop - 130, NorthZ + 84, 18));
        r.Add(Tex.Plain(Brass), PBox.Of(WestX, WallTop - 130, NorthZ, C(X1 + 1), WallTop - 100, NorthZ + 100, 12));
        r.Add(lying, PBox.Of(WestX, WallTop - 100, NorthZ, C(X1 + 1), WallTop, NorthZ + 122, 24));
        r.Add(lying, PBox.Of(WestX, WallTop - 190, NorthZ, WestX + 84, WallTop - 130, C(Z1 + 1), 18));
        r.Add(Tex.Plain(Brass), PBox.Of(WestX, WallTop - 130, NorthZ, WestX + 100, WallTop - 100, C(Z1 + 1), 12));
        r.Add(lying, PBox.Of(WestX, WallTop - 100, NorthZ, WestX + 122, WallTop, C(Z1 + 1), 24));

        // the near sides cut down to a sill, walnut with a rounded cap
        void Sill(float x0, float x1, float z0, float z1)
        {
            r.Add(wood, PBox.Of(x0, F, z0, x1, F + 190, z1, 10));
            var alongX = x1 - x0 > z1 - z0;
            r.Add(Wood(WalnutPale, true), alongX ? PBox.Of(x0 - 16, F + 176, z0 - 16, x1 + 16, F + 226, z1 + 16, 22) : PBox.Of(x0 - 16, F + 176, z0 - 16, x1 + 16, F + 226, z1 + 16, 22));
        }
        Sill(WestX, C(DoorX0) - 130, C(Z1 + 1) + 20, C(Z1 + 1) + 160);
        Sill(C(DoorX1 + 1) + 130, C(X1 + 1) + 160, C(Z1 + 1) + 20, C(Z1 + 1) + 160);
        Sill(C(X1 + 1) + 20, C(X1 + 1) + 160, NorthZ, C(Z1 + 1) + 30);
    }

    // the only door, in the near wall: its frame cut down as the wall is, a brass sill, the grating of the blending deck's stair beyond
    private static void Door(BuRoom r)
    {
        var wood = Wood(WalnutPale);
        foreach (var x in new[] { C(DoorX0) - 80, C(DoorX1 + 1) + 80 })
        {
            r.Add(Wood(Walnut), PBox.Of(x - 82, F, C(Z1 + 1) + 4, x + 82, F + 90, C(Z1 + 1) + 176, 14));
            r.Add(wood, PBox.Of(x - 62, F + 90, C(Z1 + 1) + 24, x + 62, F + 470, C(Z1 + 1) + 156, 18));
            r.Add(Tex.Plain(Brass), PBox.Of(x - 78, F + 470, C(Z1 + 1) + 8, x + 78, F + 500, C(Z1 + 1) + 172, 12));
            r.Add(Metal(Brass), PBall.Of(V(x, F + 560, C(Z1 + 1) + 90), 66));
        }
        var grid = new Vector3(96, 104, 112);
        r.Add((p, n) => n.Y > 0.6f ? (p.Z < C(Z1 + 1) + 60 ? Brass : Tex.Wrap((int)MathF.Round(p.X), 64) < 20 || Tex.Wrap((int)MathF.Round(p.Z), 64) < 20 ? grid : Ink) : grid * 0.8f,
            PBox.Of(C(DoorX0), F - 60, C(Z1 + 1), C(DoorX1 + 1), F, C(Z1 + 2) - 40, 6));
    }

    // the round window: its brass ring bolted to the wall, a cross of bars, and through it the yard: the tanks, the gate, the road below, the
    // sea, his airship at its mooring
    private static void Window(BuRoom r)
    {
        var ring = Metal(Brass);
        r.Cut(ring, new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ), V(WindowX, WindowY, NorthZ + 70), WindowR + 112) },
            new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ - 30), V(WindowX, WindowY, NorthZ + 100), WindowR) });
        r.Cut(Tex.Plain(BrassDark), new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ), V(WindowX, WindowY, NorthZ + 92), WindowR + 34) },
            new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ - 30), V(WindowX, WindowY, NorthZ + 120), WindowR - 6) });
        r.Cut(Tex.Plain(BrassDark * 0.8f), new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ - ViewDepth), V(WindowX, WindowY, NorthZ + 4), WindowR + 40) },
            new Prim[] { PRound.Along(V(WindowX, WindowY, NorthZ - ViewDepth - 10), V(WindowX, WindowY, NorthZ + 20), WindowR - 6) });
        for (var k = 0; k < 16; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / 16;
            r.Add(ring, PBall.Of(V(WindowX + MathF.Cos(a) * (WindowR + 74), WindowY + MathF.Sin(a) * (WindowR + 74), NorthZ + 72), 25));
        }
        foreach (var turned in new[] { false, true })
        {
            var d = turned ? V(WindowR + 10, 0, 0) : V(0, WindowR + 10, 0);
            r.Add(ring, PRound.Along(V(WindowX, WindowY, NorthZ - 24) - d, V(WindowX, WindowY, NorthZ - 24) + d, 21));
        }
        r.Glow((p, n) => View((p.X - WindowX) / WindowR, (p.Y - WindowY) / WindowR) * 0.74f, 0.70f, PRound.Along(V(WindowX, WindowY, NorthZ - ViewDepth - 30), V(WindowX, WindowY, NorthZ - ViewDepth), WindowR + 20));
        // (the daylight it lets in)
        r.Lamp(WindowX, WindowY + 100, NorthZ + 520, new Vector3(0.90f, 0.96f, 1.0f) * 0.70f, 4600);
    }

    // the view at (u, v), the window's middle 0 and its rim 1 off (seen from the camera's side it is moved: what is behind the glass is seen
    // up and to the left of where the glass is) -- light sky, violet sea, the island's own colours
    private const float ViewDepth = 96;
    private static Vector3 View(float u, float v)
    {
        (u, v) = (u + ViewDepth / WindowR, v + 0.8f * ViewDepth / WindowR);
        bool In(float cx, float cy, float rx, float ry) => (u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry) < 1;
        bool Box(float x0, float y0, float x1, float y1) => u >= x0 && u < x1 && v >= y0 && v < y1;
        float Side(float x0, float x1) { var t = (u - x0) / (x1 - x0); return 0.70f + 0.42f * MathF.Sin(MathF.PI * Math.Clamp(t * 0.8f + 0.02f, 0, 1)); }
        // his airship, at its mast
        if (In(0.30f, 0.50f, 0.44f, 0.185f))
        {
            var band = MathF.Abs(u - 0.30f);
            var c = band < 0.035f || band > 0.225f && band < 0.262f ? Brass : Racing;
            return c * (0.80f + 0.9f * (v - 0.38f));
        }
        if (Box(-0.20f, 0.42f, -0.06f, 0.58f) && MathF.Abs(v - 0.50f) < (-0.04f - u) * 0.62f) return Racing * 0.72f;
        if (Box(0.18f, 0.24f, 0.44f, 0.325f)) return Tex.Wrap((int)(u * 100), 8) < 3 && v > 0.27f ? new Vector3(250, 226, 150) : new Vector3(120, 78, 44);
        if (MathF.Abs(u - 0.74f - (v + 0.4f) * 0.02f) < 0.022f && v > -0.42f && v < 0.50f) return Iron;
        // the lamps of the gate, its posts and its blue leaves
        if (v > -0.62f && v < -0.36f && u > 0.02f && u < 0.64f)
        {
            foreach (var x in new[] { 0.05f, 0.33f, 0.61f }) if (MathF.Abs(u - x) < 0.030f) return Cream;
            if (v < -0.41f) return Tex.Wrap((int)MathF.Floor((u + v) * 60), 4) == 0 || Tex.Wrap((int)MathF.Floor((u - v) * 60), 4) == 0 ? new Vector3(46, 78, 150) : new Vector3(172, 160, 148);
        }
        // the tanks: two silver ones with red collars, their domes
        foreach (var (x0, x1, h) in new[] { (-0.78f, -0.40f, 0.16f), (-0.34f, -0.02f, -0.02f) })
        {
            var m = (x0 + x1) / 2;
            if (u < x0 || u > x1) continue;
            if (v > h ? In(m, h, (x1 - x0) / 2, 0.10f) : v > -0.52f) return (v > h - 0.05f && v <= h ? new Vector3(176, 60, 46) : new Vector3(178, 186, 192)) * Side(x0, x1);
        }
        // the pipe along the yard, the yard, the rocks, the road down
        if (v > -0.34f && v < -0.285f) return new Vector3(30, 110, 98) * (v > -0.31f ? 1.15f : 0.8f);
        if (v < -0.62f) return MathF.Abs(u - 0.33f - (v + 0.62f) * 0.5f) < 0.16f ? new Vector3(170, 150, 146) : new Vector3(116, 104, 98) * (0.84f + 0.3f * Tex.Noise(new Vector3(u * 40, v * 40, 3), 3));
        if (v < -0.34f) return new Vector3(188, 184, 172);
        // the sea and the sky
        if (v < 0.02f) return new Vector3(124, 116, 158) * (0.92f + 0.16f * Tex.Noise(new Vector3(u * 14, v * 90, 1), 3)) + new Vector3(20, 22, 20) * Math.Clamp((v + 0.3f) * 2, 0, 1);
        var cloud = Tex.Smooth(0.52f, 0.72f, Tex.Noise(new Vector3(u * 20, v * 44, 9), 9));
        return Tex.Mix(Tex.Mix(new Vector3(226, 226, 210), new Vector3(142, 186, 208), v * 1.15f), new Vector3(240, 240, 232), cloud * 0.7f);
    }

    // ---- his desk: six cells wide, walnut, brass at its feet and corners, a green leather top; on it a brass lamp, the ledgers, the order book
    // open on its stand, the inkstand and quill, a blotter where the can goes, a bell
    private static void Desk(BuRoom r)
    {
        float x0 = C(29) + 90, x1 = C(35) - 90, z0 = C(30) + 40, z1 = C(31) - 50;
        var wood = Wood(Walnut); var pale = Wood(WalnutPale);
        r.Add(Wood(Walnut * 0.8f, true), PBox.Of(x0 - 10, F, z0, x1 + 10, F + 70, z1 + 10, 14));
        r.Add(wood, PBox.Of(x0, F + 60, z0, x1, DeskTop - 50, z1, 8));
        for (var k = 0; k < 5; k++)
        {
            float a = x0 + 90 + (x1 - x0 - 180) * k / 5 + 24, b = x0 + 90 + (x1 - x0 - 180) * (k + 1) / 5 - 24;
            if (k != 2) r.Add(pale, PBox.Of(a, F + 120, z1 - 10, b, DeskTop - 105, z1 + 26, 26));
            else
            {
                // (the middle panel: his drop in brass on a green shield)
                r.Add(Tex.Plain(Bottle), PBox.Of(a, F + 110, z1 - 10, b, DeskTop - 95, z1 + 22, 20));
                r.Add(Metal(Brass), PBall.Of(V((a + b) / 2, F + 220, z1 + 18), V(78, 78, 24)));
                var tip = PRound.Of(V((a + b) / 2, F + 246, z1 + 18), 66, 146, 6); tip.Deep = 0.36f;
                r.Add(Metal(Brass), tip);   // (nothing of the desk stands out past its cells: it would stop him a cell before it)
            }
        }
        r.Add(pale, PBox.Of(x1 - 10, F + 120, z0 + 60, x1 + 24, DeskTop - 105, z1 - 60, 24));
        foreach (var x in new[] { x0 + 24, x1 - 24 })
        {
            r.Add(wood, PRound.Of(V(x, F + 40, z1 - 14), 52, DeskTop - F - 80));
            r.Add(Metal(Brass), PRound.Of(V(x, F, z1 - 14), 62, 60, 56));
            r.Add(Metal(Brass), PRound.Of(V(x, DeskTop - 86, z1 - 14), 58, 28));
        }
        // the top: a moulded edge, green leather with a gold line, the blotter
        r.Add((p, n) =>
        {
            if (n.Y < 0.6f) return Wood(WalnutPale, true)(p, n);
            float e = MathF.Min(MathF.Min(p.X - x0 + 50, x1 + 50 - p.X), MathF.Min(p.Z - z0 + 30, z1 + 34 - p.Z));
            if (e < 64) return Wood(WalnutPale, true)(p, n);
            if (e < 86) return Brass;
            if (MathF.Abs(p.X - BlotterX) < 230 && MathF.Abs(p.Z - C(30.5f)) < 150) return MathF.Abs(p.X - BlotterX) > 196 ? Leather : Paper;
            return Bottle * (0.95f + 0.1f * Tex.Noise(p, 40));
        }, PBox.Of(x0 - 50, DeskTop - 50, z0 - 30, x1 + 50, DeskTop, z1 + 34, 22));
        r.Block(29, 34, FloorL + 1, FloorL + 4, 30, 30);

        // the lamp: a turned foot, its stem, the green glass over the light
        var lamp = V(C(29.75f), DeskTop, C(30.45f));
        r.Add(Metal(Brass), PRound.Of(lamp, 96, 22, 84)); r.Add(Metal(Brass), PRound.Of(lamp + V(0, 22, 0), 60, 34, 18));
        r.Add(Metal(Brass), PRound.Of(lamp + V(0, 50, 0), 24, 190)); r.Add(Metal(Brass), PBall.Of(lamp + V(0, 120, 0), 40));
        r.Cut((p, n) => Racing * 1.25f, new Prim[] { PRound.Along(lamp + V(-190, 206, 0), lamp + V(190, 206, 0), 96), PHalf.Of(lamp + V(0, 206, 0), -Vector3.UnitY) },
            new Prim[] { PRound.Along(lamp + V(-176, 198, 0), lamp + V(176, 198, 0), 84) }, (_, _) => 0.55f);
        r.Glow(Tex.Plain(new Vector3(255, 236, 170)), 1.5f, PRound.Along(lamp + V(-120, 212, 0), lamp + V(120, 212, 0), 26));
        r.Lamp(lamp.X, lamp.Y + 150, lamp.Z + 60, Soft * 0.8f, 1300);

        // the ledgers: three bound books, one askew on the others, their pages' edges
        float y = DeskTop;
        foreach (var (w, d, h, turn, c) in new[] { (430f, 300f, 74f, 0.05f, Burgundy), (390f, 270f, 62f, -0.10f, new Vector3(44, 64, 116)), (350f, 250f, 54f, 0.22f, Bottle * 1.1f) })
        {
            var at = V(C(34.25f), y + h / 2, C(30.5f));
            r.Add(Tex.Plain(Paper), PBox.At(at, V(w - 16, h - 20, d - 16), 4).Turn(turn));
            foreach (var s in new[] { -1f, 1f }) r.Add(Tex.Plain(c), PBox.At(at + V(0, s * (h / 2 - 6), 0), V(w, 12, d), 5).Turn(turn));
            r.Add(Tex.Plain(c), PBox.At(at + Vector3.Transform(V(-w / 2, 0, 0), Matrix4x4.CreateFromYawPitchRoll(turn, 0, 0)), V(16, h, d), 6).Turn(turn));
            y += h;
        }
        // the order book on its stand, open, a stub where a page was torn out
        var book = V(C(33.0f), DeskTop + 104, C(30.42f));
        const float lean = -0.62f;
        r.Add(pale, PBox.At(book + V(0, -30, 26), V(470, 18, 310), 8).Turn(0, -lean));
        r.Add(pale, PBox.Of(book.X - 60, DeskTop, book.Z - 130, book.X + 60, DeskTop + 120, book.Z - 80, 8));
        foreach (var s in new[] { -1f, 1f })
        {
            var page = book + V(s * 112, 0, 18);
            r.Add((p, n) =>
            {
                float u = p.X - page.X, v = p.Y - page.Y;
                if (s > 0 && u > -112 && u < -70 && Tex.Noise(new Vector3(v, 0, 0), 14) > 0.4f) return new Vector3(250, 244, 226);
                return Tex.Wrap((int)MathF.Round(v), 34) < 10 && MathF.Abs(u) < 78 && v < 66 ? new Vector3(92, 84, 110) : Paper * 1.04f;
            }, PBox.At(page, V(214, 26, 268), 12).Turn(0, -lean, s * -0.06f));
        }
        r.Add(Tex.Plain(Burgundy), PRound.Along(book + V(8, 90, -80), book + V(20, -100, 160), 9));
        // the inkstand: a brass tray, two bottles, the quill; the bell
        var ink = V(C(32.05f) - 60, DeskTop, C(30.3f));
        r.Add(Metal(Brass), PBox.Of(ink.X - 130, ink.Y, ink.Z - 70, ink.X + 130, ink.Y + 26, ink.Z + 70, 14));
        foreach (var s in new[] { -1f, 1f }) { r.Add(Tex.Plain(s < 0 ? new Vector3(40, 48, 110) : new Vector3(130, 36, 36)), PRound.Of(ink + V(s * 70, 26, 0), 40, 52, 30)); r.Add(Metal(Brass), PRound.Of(ink + V(s * 70, 78, 0), 24, 20)); }
        r.Add(Tex.Plain(new Vector3(240, 240, 236)), PRound.Along(ink + V(-70, 90, 0), ink + V(-190, 330, -30), 8, 34));
        var bell = V(C(30.55f), DeskTop, C(30.72f));
        r.Add(Metal(Brass * 1.05f), PBall.Of(bell + V(0, 20, 0), 60), PHalf.Of(bell + V(0, 14, 0), -Vector3.UnitY)); r.Add(Tex.Plain(Ink), PRound.Of(bell, 66, 14)); r.Add(Metal(Brass), PRound.Of(bell + V(0, 74, 0), 13, 24));
    }
    // where the can stands on the desk's top while they talk of it
    public const float BlotterX = 31.15f * 512;
}

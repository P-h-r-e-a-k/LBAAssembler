using System.Numerics;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.FrancoTrail;

// What stands and hangs in De La Fontaine's office round his desk (FrancoOffice.Room.cs): the trophies, the four halls' dials, the map of his
// pipelines, the stove, the stuffed gas monster, the safe, the model of his racing tanker, the chairs, the lamps on the walls.
internal static partial class FrancoOffice
{
    // a cup: its foot, stem and bowl, two handles, `tall` high, standing at `at`
    private static void Cup(BuRoom r, Vector3 at, float tall, Vector3 metal, bool lid = false)
    {
        var s = Metal(metal);
        r.Add(Tex.Plain(Walnut * 0.55f), PRound.Of(at, tall * 0.26f, tall * 0.12f));
        r.Glow(s, 0.82f, PRound.Of(at + V(0, tall * 0.12f, 0), tall * 0.20f, tall * 0.08f, tall * 0.07f));
        r.Glow(s, 0.82f, PRound.Of(at + V(0, tall * 0.18f, 0), tall * 0.055f, tall * 0.24f));
        r.Glow(s, 0.82f, PBall.Of(at + V(0, tall * 0.30f, 0), tall * 0.075f));
        r.Glow(s, 0.82f, PRound.Of(at + V(0, tall * 0.40f, 0), tall * 0.10f, tall * 0.40f, tall * 0.27f));
        r.Glow(s, 0.82f, PRound.Of(at + V(0, tall * 0.80f, 0), tall * 0.29f, tall * 0.04f));
        r.Add(Tex.Plain(metal * 0.45f), PRound.Of(at + V(0, tall * 0.83f, 0), tall * 0.23f, tall * 0.015f));
        if (lid) { r.Glow(s, 0.82f, PRound.Of(at + V(0, tall * 0.84f, 0), tall * 0.27f, tall * 0.10f, tall * 0.06f)); r.Glow(s, 0.82f, PBall.Of(at + V(0, tall * 0.98f, 0), tall * 0.06f)); }
        // (its handles: each a ring cut from a round plate, across the way the cabinet faces)
        foreach (var side in new[] { -1f, 1f })
        {
            var c = at + V(0, tall * 0.62f, side * tall * 0.30f);
            r.Cut(s, new Prim[] { PRound.Along(c - V(tall * 0.03f, 0, 0), c + V(tall * 0.03f, 0, 0), tall * 0.15f) }, new Prim[] { PRound.Along(c - V(tall * 0.2f, 0, 0), c + V(tall * 0.2f, 0, 0), tall * 0.10f) }, (_, _) => 0.82f);
        }
    }

    // ---- the trophies, along the west wall: a cupboard of four doors, over it a lit show case of three bays and two shelves under a gable
    private static void Cabinet(BuRoom r)
    {
        float z0 = C(26) + 40, z1 = C(31) - 40, x1 = C(24) - 54, low = F + 430, top = F + 1500;
        var wood = Wood(Walnut); var pale = Wood(WalnutPale); var lying = Wood(Walnut, true);
        r.Add(lying, PBox.Of(WestX, F, z0 - 20, x1 + 14, F + 80, z1 + 20, 14));
        r.Add(wood, PBox.Of(WestX, F + 70, z0, x1, low, z1, 8));
        for (var k = 0; k < 4; k++)
        {
            float a = z0 + 30 + (z1 - z0 - 60) * k / 4 + 20, b = z0 + 30 + (z1 - z0 - 60) * (k + 1) / 4 - 20;
            r.Add(pale, PBox.Of(x1 - 10, F + 115, a, x1 + 20, low - 45, b, 24));
            r.Add(Metal(Brass), PBall.Of(V(x1 + 34, F + 270, (k & 1) == 0 ? b - 44 : a + 44), 17));
        }
        r.Add(lying, PBox.Of(WestX, low, z0 - 24, x1 + 26, low + 44, z1 + 24, 18));
        // the case on it, not so deep: its back lit, its frame, the shelves
        const float front = WestX + 440;
        var bays = new List<Prim>();
        for (var k = 0; k < 3; k++) bays.Add(PBox.Of(WestX + 70, low + 44, z0 + 60 + (z1 - z0 - 120) * k / 3 + 16, front + 60, top - 80, z0 + 60 + (z1 - z0 - 120) * (k + 1) / 3 - 16, 0));
        bool Inside(Vector3 p, Vector3 n) => p.X < front - 8 && p.X > WestX + 60 && p.Y > low + 30 && p.Y < top - 70 && p.Z > z0 + 50 && p.Z < z1 - 50;
        r.Cut((p, n) => n.X > 0.6f && p.X < WestX + 90 ? new Vector3(150, 46, 46) * (0.92f + 0.12f * Tex.Noise(p, 60)) : wood(p, n), new Prim[] { PBox.Of(WestX, low + 30, z0, front, top, z1, 10) }, bays.ToArray(),
            (p, n) => Inside(p, n) ? 0.70f : 0);
        float s1 = low + 400, s2 = low + 760;
        foreach (var y in new[] { s1, s2 }) r.Cut(lying, new Prim[] { PBox.Of(WestX + 60, y - 22, z0 + 40, front - 14, y, z1 - 40, 6) }, Array.Empty<Prim>(), (p, n) => n.Y > 0.5f ? 0.62f : 0);
        r.Add(lying, PBox.Of(WestX, top - 20, z0 - 30, front + 40, top + 50, z1 + 30, 20));
        r.Add(Tex.Plain(Brass), PRound.Along(V(front + 6, top - 34, z0 + 20), V(front + 6, top - 34, z1 - 20), 15));
        // the gable: a low arch with his drop on it
        var mid = (z0 + z1) / 2;
        r.Add(wood, PRound.Along(V(WestX + 20, top - 260, mid), V(front - 40, top - 260, mid), 560), PHalf.Of(V(0, top + 40, 0), -Vector3.UnitY));
        r.Add(Metal(Brass), PBall.Of(V(front - 40, top + 118, mid), V(30, 58, 58))); r.Add(Metal(Brass), PRound.Along(V(front - 42, top + 140, mid), V(front - 42, top + 236, mid), 47, 5));
        r.Lamp(x1 + 560, top + 200, mid, Soft * 0.62f, 2300);
        float Bay(int k, float t) => z0 + 60 + (z1 - z0 - 120) * (k + t) / 3;
        const float back = 300;
        // the lowest shelf: the great cup between two pairs; the middle one: the photograph, the wreath, two cups; the top one: small cups
        Cup(r, V(WestX + back, low + 44, Bay(1, 0.5f)), 318, Brass, true);
        Cup(r, V(WestX + back, low + 44, Bay(0, 0.29f)), 230, Silver); Cup(r, V(WestX + back + 20, low + 44, Bay(0, 0.73f)), 270, Brass);
        Cup(r, V(WestX + back + 20, low + 44, Bay(2, 0.27f)), 250, new Vector3(188, 122, 70)); Cup(r, V(WestX + back, low + 44, Bay(2, 0.71f)), 290, Silver, true);
        // (the wreath of laurel, its red ribbon)
        var wreath = V(WestX + 330, s1 + 128, Bay(1, 0.5f));
        for (var k = 0; k < 18; k++)
        {
            var a = k * MathF.Tau / 18;
            r.Add(Tex.Plain(new Vector3(62, 126, 52) * (k % 2 == 0 ? 1.2f : 0.85f)), PBall.Of(wreath + V(0, MathF.Sin(a) * 96, MathF.Cos(a) * 96), V(24, 36, 36)));
        }
        foreach (var t in new[] { -0.4f, 0.4f }) r.Add(Tex.Plain(new Vector3(210, 48, 42)), PBox.At(wreath + V(34, -92, -t * 70), V(14, 80, 38), 6).Turn(0, -t));
        // (the photograph: his tanker on the line, the flag beside it)
        var photo = V(WestX + 350, s1 + 118, Bay(0, 0.5f));
        r.Add(Tex.Plain(Brass), PBox.At(photo, V(24, 226, 400), 8));
        r.Glow((p, n) =>
        {
            float u = -(p.Z - photo.Z) / 180, v = (p.Y - photo.Y) / 95;
            if (v < -0.45f) return Tex.Wrap((int)MathF.Floor(u * 6), 2) == 0 && v < -0.72f ? Cream : new Vector3(96, 90, 84);
            if ((u + 0.05f) * (u + 0.05f) / 0.36f + (v + 0.02f) * (v + 0.02f) / 0.13f < 1) return MathF.Abs(u + 0.05f) < 0.07f ? Brass : Racing;
            if (u > 0.5f && u < 0.82f && v > -0.45f && v < 0.22f) return Racing * 0.8f;
            if ((MathF.Abs(u + 0.4f) < 0.11f || MathF.Abs(u - 0.6f) < 0.11f) && v < -0.25f) return Ink;
            return new Vector3(196, 188, 164);
        }, 0.3f, PBox.At(photo + V(14, 0, 0), V(10, 190, 360), 0));
        Cup(r, V(WestX + back + 20, s1, Bay(2, 0.29f)), 210, Brass); Cup(r, V(WestX + back + 20, s1, Bay(2, 0.71f)), 250, Silver);
        for (var k = 0; k < 6; k++) Cup(r, V(WestX + back + (k & 1) * 30, s2, Bay(k / 2, k % 2 == 0 ? 0.28f : 0.72f)), 150 + (k * 37 % 3) * 26, k % 3 == 0 ? Silver : k % 3 == 1 ? Brass : new Vector3(188, 122, 70));
        r.Block(23, 23, FloorL + 1, FloorL + 7, 26, 30);
    }

    // ---- the four halls' dials on their board, a speaking tube under each, over a cabinet of levers: he has watched him come up
    private static void Dials(BuRoom r)
    {
        float x0 = C(24) + 20, x1 = C(27) - 12, y0 = F + 900, y1 = F + 1480;
        var wood = Wood(Walnut); var lying = Wood(Walnut, true);
        r.Add(lying, PBox.Of(x0, y0, NorthZ, x1, y1, NorthZ + 44, 14));
        r.Add(Wood(WalnutPale, true), PBox.Of(x0 + 34, y0 + 34, NorthZ + 30, x1 - 34, y1 - 34, NorthZ + 54, 10));
        r.Add(Tex.Plain(Brass), PRound.Along(V(x0, y1 + 14, NorthZ + 30), V(x1, y1 + 14, NorthZ + 30), 20));
        for (var k = 0; k < 4; k++)
        {
            var c = V(x0 + 34 + (x1 - x0 - 68) * (k + 0.5f) / 4, y1 - 196, NorthZ + 50);
            const float rad = 142;
            r.Add(Metal(Brass), PRound.Along(c, c + V(0, 0, 40), rad + 22, rad + 10));
            var kk = k;
            r.Glow((p, n) =>
            {
                float u = (p.X - c.X) / rad, v = (p.Y - c.Y) / rad, d = MathF.Sqrt(u * u + v * v);
                // (each hall's needle over in the green: the last one hard over in the red -- his blend in the Nose)
                var to = kk switch { 0 => 2.20f, 1 => 1.75f, 2 => 1.40f, _ => 0.42f };
                float nx = MathF.Cos(to), ny = MathF.Sin(to), along = u * nx + v * ny, off = MathF.Abs(u * ny - v * nx);
                if (d < 0.17f) return Ink;
                if (along > -0.2f && along < 0.80f && off < 0.085f) return kk == 3 ? new Vector3(176, 30, 28) : Ink;
                var a = MathF.Atan2(v, u);
                if (v < -0.42f) return Cream * 0.96f;
                if (d > 0.70f) return a > 1.0f ? new Vector3(70, 150, 78) : a > 0.72f ? new Vector3(226, 176, 60) : new Vector3(200, 52, 44);
                return Cream;
            }, 0.35f, PRound.Along(c, c + V(0, 0, 46), rad));
            // (the tube under it: its pipe down the wall, its mouthpiece turned to the room)
            var mouth = V(c.X, y0 - 70, NorthZ + 74);
            r.Add(Metal(BrassDark), PRound.Along(V(c.X, y0 + 60, NorthZ + 62), mouth, 20));
            r.Add(Metal(BrassDark), PRound.Along(mouth, V(c.X, F + 420, NorthZ + 74), 20));
            r.Add(Metal(Brass), PRound.Along(mouth - V(0, 0, 14), mouth + V(0, 0, 54), 26, 62));
            r.Add(Tex.Plain(Ink), PRound.Along(mouth + V(0, 0, 50), mouth + V(0, 0, 56), 46));
            // (its number on a plate)
            r.Add(Words(Tex.Plain(Brass), (k + 1).ToString(), 2, c.X - 30, y0 + 44, 14, Ink), PBox.Of(c.X - 54, y0 + 30, NorthZ + 40, c.X + 54, y0 + 158, NorthZ + 62, 6));
        }
        // the cabinet of levers under them
        float z1 = C(26) - 70, top = F + 470;
        r.Add(lying, PBox.Of(x0, F, NorthZ, x1 + 6, F + 80, z1 + 10, 14));
        r.Add(wood, PBox.Of(x0 + 10, F + 70, NorthZ, x1 - 10, top - 40, z1, 8));
        for (var k = 0; k < 3; k++)
        {
            float a = x0 + 20 + (x1 - x0 - 40) * k / 3 + 26, b = x0 + 20 + (x1 - x0 - 40) * (k + 1) / 3 - 26;
            r.Add(Wood(WalnutPale), PBox.Of(a, F + 115, z1 - 10, b, top - 90, z1 + 22, 24));
            r.Add(Metal(Brass), PRound.Along(V((a + b) / 2 - 70, top - 150, z1 + 36), V((a + b) / 2 + 70, top - 150, z1 + 36), 12));
        }
        r.Add((p, n) => n.Y > 0.6f ? new Vector3(74, 80, 88) : lying(p, n), PBox.Of(x0 - 6, top - 40, NorthZ, x1 + 6, top, z1 + 26, 16));
        for (var k = 0; k < 7; k++)
        {
            var at = V(x0 + 130 + k * (x1 - x0 - 260) / 6, top, NorthZ + 300);
            var lean = (k * 5 % 3 - 1) * 60f;
            r.Add(Tex.Plain(Ink), PBox.At(at + V(0, 6, 0), V(46, 14, 190), 5));
            r.Add(Metal(Silver), PRound.Along(at, at + V(0, 130, lean), 11)); r.Add(Tex.Plain(k % 2 == 0 ? new Vector3(196, 44, 40) : Racing * 1.2f), PBall.Of(at + V(0, 142, lean), 28));
        }
        r.Block(24, 26, FloorL + 1, FloorL + 3, 25, 25);
    }

    // ---- the map: his island and the lands his tankers go to, the pipelines red, the routes dotted blue, brass pins; its frame, its lamp
    private static void Map(BuRoom r)
    {
        float z0 = C(31.95f), z1 = C(35.05f), y0 = F + 860, y1 = F + 1900, midZ = (z0 + z1) / 2, midY = (y0 + y1) / 2;
        r.Add(Wood(Walnut, true), PBox.Of(WestX, y0, z0, WestX + 52, y1, z1, 16));
        r.Add(Tex.Plain(Brass), PBox.Of(WestX + 30, y0 + 40, z0 + 40, WestX + 64, y1 - 40, z1 - 40, 10));
        var lands = new (float U, float V, float R)[] { (-0.42f, -0.30f, 0.34f), (0.52f, 0.34f, 0.24f), (0.62f, -0.52f, 0.17f), (-0.58f, 0.58f, 0.20f), (0.06f, 0.70f, 0.13f) };
        r.Add((p, n) =>
        {
            float u = -(p.Z - midZ) / ((z1 - z0) / 2 - 60), v = (p.Y - midY) / ((y1 - y0) / 2 - 60);
            float Seg(float ax, float ay, float bx, float by, out float t)
            {
                float dx = bx - ax, dy = by - ay; t = Math.Clamp(((u - ax) * dx + (v - ay) * dy) / (dx * dx + dy * dy), 0, 1);
                float qx = u - ax - dx * t, qy = (v - ay - dy * t); return MathF.Sqrt(qx * qx + qy * qy);
            }
            if (MathF.Abs(u) > 0.95f || MathF.Abs(v) > 0.92f) return new Vector3(168, 132, 84);
            foreach (var l in lands) if (MathF.Sqrt((u - l.U) * (u - l.U) + (v - l.V) * (v - l.V)) < 0.045f) return Brass * 1.1f;
            foreach (var (ax, ay, bx, by) in new[] { (-0.62f, -0.36f, -0.20f, -0.16f), (-0.20f, -0.16f, -0.24f, -0.50f), (-0.62f, -0.36f, -0.52f, -0.10f) })
                if (Seg(ax, ay, bx, by, out _) < 0.028f) return new Vector3(190, 44, 38);
            for (var k = 1; k < lands.Length; k++)
                if (Seg(-0.42f, -0.30f, lands[k].U, lands[k].V, out var t) < 0.022f && Tex.Wrap((int)MathF.Floor(t * 26), 2) == 0) return new Vector3(40, 70, 140);
            foreach (var l in lands)
            {
                float du = u - l.U, dv = v - l.V, a = MathF.Atan2(dv, du);
                var rr = l.R * (0.78f + 0.16f * MathF.Sin(a * 3 + l.U * 9) + 0.12f * MathF.Sin(a * 5 + l.V * 7));
                var d = MathF.Sqrt(du * du + dv * dv);
                if (d < rr) return d > rr - 0.03f ? new Vector3(110, 84, 48) : Tex.Mix(new Vector3(150, 152, 86), new Vector3(176, 146, 92), d / rr);
                if (d < rr + 0.045f) return new Vector3(188, 206, 196);
            }
            return MathF.Abs(MathF.IEEERemainder(u, 0.4f)) < 0.007f || MathF.Abs(MathF.IEEERemainder(v, 0.5f)) < 0.008f ? new Vector3(176, 180, 150) : new Vector3(206, 200, 164) * (0.96f + 0.08f * Tex.Noise(p, 70));
        }, PBox.Of(WestX + 40, y0 + 62, z0 + 62, WestX + 70, y1 - 62, z1 - 62, 0));
        // (its picture lamp)
        r.Add(Metal(Brass), PRound.Along(V(WestX + 60, y1 + 60, midZ - 330), V(WestX + 60, y1 + 60, midZ + 330), 34));
        r.Glow(Tex.Plain(new Vector3(255, 232, 170)), 1.3f, PRound.Along(V(WestX + 76, y1 + 38, midZ - 300), V(WestX + 76, y1 + 38, midZ + 300), 20));
        r.Lamp(WestX + 420, y1 - 60, midZ, Soft * 0.45f, 1700);
    }

    // ---- the stove: round, cast iron, its mica windows glowing, a kettle on it, its pipe up and into the west wall; a bucket of coal
    private static void Stove(BuRoom r)
    {
        var at = V(C(25), F, C(37));
        var iron = Metal(new Vector3(66, 68, 76));
        r.Add(Tex.Plain(Brass * 0.8f), PBox.Of(at.X - 470, F, at.Z - 470, at.X + 470, F + 24, at.Z + 470, 12));
        r.Add(Tex.Stone(new Vector3(122, 60, 48), 160, 80, 7), PBox.Of(at.X - 440, F, at.Z - 440, at.X + 440, F + 34, at.Z + 440, 10));
        for (var k = 0; k < 4; k++) { var a = (k + 0.5f) * MathF.PI / 2; r.Add(iron, PRound.Along(at + V(MathF.Cos(a) * 300, 34, MathF.Sin(a) * 300), at + V(MathF.Cos(a) * 200, 160, MathF.Sin(a) * 200), 26, 40)); }
        r.Add(iron, PRound.Of(at + V(0, 130, 0), 290, 70, 330));
        var fire = new Vector3(255, 150, 50);
        r.Lit(iron, (p, n) =>
        {
            float a = MathF.Atan2(p.Z - at.Z, p.X - at.X) * 5, y = p.Y - F;
            return y > 330 && y < 590 && MathF.Abs(MathF.Sin(a)) > 0.52f && MathF.Abs(y - 460) > 10 && MathF.Abs(n.Y) < 0.5f;
        }, fire, 1.35f, new Prim[] { PRound.Of(at + V(0, 200, 0), 310, 500) });
        foreach (var y in new[] { 200f, 300f, 610f, 690f }) r.Add(Metal(y is 300f or 610f ? Brass : new Vector3(66, 68, 76)), PRound.Of(at + V(0, y, 0), 332, 26));
        r.Add(iron, PRound.Of(at + V(0, 710, 0), 340, 34)); r.Add(iron, PRound.Of(at + V(0, 744, 0), 300, 60, 150));
        // the pipe: up, a collar, an elbow, into the wall
        var pipe = V(at.X - 120, F + 760, at.Z - 60);
        r.Add(iron, PRound.Of(pipe, 74, 1050)); foreach (var y in new[] { 120f, 560f, 1000f }) r.Add(iron, PRound.Of(pipe + V(0, y, 0), 88, 30));
        r.Add(iron, PBall.Of(pipe + V(0, 1050, 0), 86)); r.Add(iron, PRound.Along(pipe + V(0, 1050, 0), V(WestX, pipe.Y + 1050, pipe.Z), 74)); r.Add(Metal(Brass), PRound.Along(V(WestX, pipe.Y + 1050, pipe.Z), V(WestX + 40, pipe.Y + 1050, pipe.Z), 120));
        // the kettle on its front
        var kettle = at + V(130, 800, 120);
        r.Add(Metal(new Vector3(190, 104, 64)), PBall.Of(kettle, V(104, 84, 104))); r.Add(Metal(new Vector3(190, 104, 64)), PRound.Along(kettle + V(60, 10, 40), kettle + V(170, 90, 90), 26, 14));
        r.Cut(Tex.Plain(Ink), new Prim[] { PRound.Along(kettle + V(0, 80, -10), kettle + V(0, 80, 10), 78) }, new Prim[] { PRound.Along(kettle + V(0, 80, -40), kettle + V(0, 80, 40), 58) });
        r.Lamp(at.X + 520, F + 440, at.Z + 420, new Vector3(1.0f, 0.68f, 0.42f) * 0.8f, 1800);
        // the coal bucket
        var bucket = V(C(24.35f), F, C(38.4f));
        r.Cut(Metal(BrassDark), new Prim[] { PRound.Of(bucket, 110, 230, 160) }, new Prim[] { PRound.Of(bucket + V(0, 60, 0), 100, 230, 150) });
        for (var k = 0; k < 7; k++) r.Add(Tex.Plain(Ink * 1.3f), PBall.Of(bucket + V(MathF.Cos(k * 2.4f) * 70, 190 + k * 4, MathF.Sin(k * 2.4f) * 70), 52));
        r.Block(24, 25, FloorL + 1, FloorL + 4, 36, 37); r.Block(24, 24, FloorL + 5, FloorL + 8, 36, 37); r.Block(24, 24, FloorL + 1, FloorL + 2, 38, 38);
    }

    // ---- the stuffed monster from the gas, on its plinth: round, green and yellow, all mouth, a seam down its belly where it was sewn up
    private static void Monster(BuRoom r)
    {
        var at = V(C(37.0f), F, C(25.5f));
        r.Add(Wood(Walnut, true), PBox.Of(at.X - 230, F, at.Z - 230, at.X + 230, F + 50, at.Z + 230, 14)); r.Add(Wood(WalnutPale), PBox.Of(at.X - 200, F + 50, at.Z - 200, at.X + 200, F + 200, at.Z + 200, 14));
        r.Add(Wood(Walnut, true), PBox.Of(at.X - 225, F + 200, at.Z - 225, at.X + 225, F + 240, at.Z + 225, 14)); r.Add(Metal(Brass), PBox.Of(at.X - 110, F + 95, at.Z + 196, at.X + 110, F + 165, at.Z + 212, 6));
        var o = at + V(0, 240, 0);
        Surface hide = (p, n) =>
        {
            float belly = Vector3.Dot(n, Vector3.Normalize(V(0.45f, -0.05f, 0.89f)));
            var spots = Tex.Noise(p, 74) > 0.63f;
            var c = belly > 0.62f ? new Vector3(206, 196, 112) : spots ? new Vector3(70, 104, 44) : new Vector3(112, 146, 62);
            // (the seam: a dark line with stitches across it)
            var across = Vector3.Dot(p - o, Vector3.Normalize(V(0.89f, 0, -0.45f)));
            if (belly > 0.62f && p.Y < o.Y + 330 && (MathF.Abs(across) < 9 || MathF.Abs(across) < 40 && Tex.Wrap((int)p.Y, 52) < 13)) return new Vector3(64, 50, 36);
            return c * (0.92f + 0.14f * Tex.Noise(p, 24));
        };
        // (turned a little to the east of south, to the room)
        Vector3 fwd = Vector3.Normalize(V(0.45f, 0, 0.89f)), side = V(fwd.Z, 0, -fwd.X);
        Vector3 At(float a, float y, float f) => o + side * a + fwd * f + V(0, y, 0);
        foreach (var s in new[] { -1f, 1f })
        {
            r.Add(hide, PBall.Of(At(s * 110, 62, 30), V(92, 66, 108))); r.Add(hide, PRound.Along(At(s * 100, 60, 0), At(s * 90, 190, -10), 74, 90));
            for (var k = -1; k <= 1; k++) r.Add(Tex.Plain(Cream), PBall.Of(At(s * 110 + k * 46, 34, 124), 19));
            // its arms up, three claws each
            r.Add(hide, PRound.Along(At(s * 190, 330, 10), At(s * 300, 440, 90), 48, 38)); r.Add(hide, PBall.Of(At(s * 306, 450, 96), 54));
            for (var k = -1; k <= 1; k++) r.Add(Tex.Plain(Cream), PRound.Along(At(s * 306 + k * 34, 480, 118), At(s * 316 + k * 52, 560, 150), 17, 3));
        }
        r.Cut(hide, new Prim[] { PBall.Of(At(0, 340, 0), V(236, 250, 214)) }, new Prim[] { PBall.Of(At(0, 440, 190), V(170, 84, 130)) }, null);
        r.Add(Tex.Plain(new Vector3(120, 32, 40)), PBall.Of(At(0, 420, 118), V(140, 66, 60)));
        for (var k = 0; k < 6; k++)
        {
            var a = (k - 2.5f) * 50;
            r.Add(Tex.Plain(Cream), PRound.Along(At(a, 514 - MathF.Abs(a) * 0.20f, 178 - MathF.Abs(a) * 0.35f), At(a, 452, 196 - MathF.Abs(a) * 0.35f), 21, 3));
            if (k is > 0 and < 5) r.Add(Tex.Plain(Cream), PRound.Along(At(a, 366 + MathF.Abs(a) * 0.15f, 186 - MathF.Abs(a) * 0.35f), At(a, 424, 196 - MathF.Abs(a) * 0.35f), 19, 3));
        }
        // its eyes: glass, on stalks; a crest of spines
        foreach (var s in new[] { -1f, 1f })
        {
            r.Add(hide, PRound.Along(At(s * 80, 540, 40), At(s * 104, 640, 66), 38, 34)); r.Add(Tex.Plain(new Vector3(244, 238, 214)), PBall.Of(At(s * 106, 664, 74), 62));
            r.Glow(Tex.Plain(new Vector3(240, 176, 40)), 0.6f, PBall.Of(At(s * 112, 670, 116), 32)); r.Add(Tex.Plain(Ink), PBall.Of(At(s * 114, 672, 140), 15));
        }
        for (var k = 0; k < 4; k++) r.Add(Tex.Plain(new Vector3(176, 92, 52)), PRound.Along(At(0, 580 - k * 70, -40 - k * 56), At(0, 690 - k * 88, -96 - k * 74), 34, 3));
        r.Block(36, 37, FloorL + 1, FloorL + 5, 25, 26);
    }

    // ---- the safe: green steel with gold lines, its round-cornered door, the dial, the wheel; on it his helmet and goggles, rolled drawings
    private static void Safe(BuRoom r)
    {
        float x0 = C(39) + 20, x1 = C(41) - 40, z0 = NorthZ + 60, z1 = C(27) - 190, top = F + 930;
        var steel = (Surface)((p, n) =>
        {
            var (u, v) = Tex.OnFace(p, n);
            if (n.Y < 0.5f)
            {
                float a = Tex.Side(n) == 2 ? MathF.Min(p.X - x0, x1 - p.X) : MathF.Min(p.Z - z0, z1 - p.Z), e = MathF.Min(a, MathF.Min(p.Y - F - 70, top - p.Y));
                if (e > 44 && e < 60) return Brass;
            }
            return new Vector3(40, 92, 74) * (0.94f + 0.1f * Tex.Noise(p, 50) + 0.10f * MathF.Max(0, n.Y));
        });
        r.Add(Metal(Iron), PBox.Of(x0 - 14, F, z0 - 10, x1 + 14, F + 70, z1 + 14, 16)); r.Add(steel, PBox.Of(x0, F + 60, z0, x1, top, z1, 44));
        float dx0 = x0 + 110, dx1 = x1 - 110, dy0 = F + 170, dy1 = top - 100, mx = (dx0 + dx1) / 2, my = (dy0 + dy1) / 2;
        r.Add(Metal(new Vector3(54, 116, 94)), PBox.Of(dx0, dy0, z1 - 20, dx1, dy1, z1 + 44, 34));
        foreach (var y in new[] { dy0 + 90, dy1 - 90 }) r.Add(Metal(Brass), PRound.Of(V(dx0 - 26, y - 60, z1 + 14), 26, 120));
        // the wheel: a ring, three bars through it, its hub; the dial over it
        var w = V(mx + 60, my - 90, z1 + 100);
        r.Add(Metal(Silver), PRound.Along(V(w.X, w.Y, z1 + 40), w, 30));
        r.Cut(Metal(Silver), new Prim[] { PRound.Along(w - V(0, 0, 14), w + V(0, 0, 14), 156) }, new Prim[] { PRound.Along(w - V(0, 0, 40), w + V(0, 0, 40), 124) });
        for (var k = 0; k < 3; k++) { var a = k * MathF.PI / 3 + 0.25f; var d = V(MathF.Cos(a), MathF.Sin(a), 0) * 190; r.Add(Metal(Silver), PRound.Along(w - d, w + d, 13)); foreach (var s in new[] { -1f, 1f }) r.Add(Metal(Brass), PBall.Of(w + d * s, 24)); }
        r.Add(Metal(Brass), PBall.Of(w, V(44, 44, 30)));
        var dial = V(mx + 60, dy1 - 130, z1 + 44);
        r.Add(Metal(Brass), PRound.Along(dial, dial + V(0, 0, 26), 88)); r.Add((p, n) => Tex.Wrap((int)(MathF.Atan2(p.Y - dial.Y, p.X - dial.X) * 100), 40) < 12 && (p - dial).Length() > 50 ? Ink : Cream, PRound.Along(dial + V(0, 0, 20), dial + V(0, 0, 34), 72)); r.Add(Metal(Silver), PRound.Along(dial + V(0, 0, 30), dial + V(0, 0, 70), 30, 24));
        r.Add(Words(Metal(Brass), "DLF", 2, mx - 150, dy1 - 6, 17, Ink), PBox.Of(mx - 180, dy1 - 24, z1 + 20, mx + 180, dy1 + 118, z1 + 52, 8));
        // the helmet: racing green, a cream stripe, the goggles up on its brow, its strap
        var h = V(x0 + 270, top, z0 + 420);
        r.Cut((p, n) => MathF.Abs(p.X - h.X + (p.Z - h.Z) * 0.4f) < 34 ? Cream : p.Y < h.Y + 44 ? Leather : Racing * 1.1f, new Prim[] { PBall.Of(h + V(0, 100, 0), V(186, 176, 200)), PHalf.Of(h, -Vector3.UnitY) }, new Prim[] { PBox.Of(h.X - 140, h.Y - 10, h.Z + 60, h.X + 140, h.Y + 120, h.Z + 300, 30) });
        r.Add(Tex.Plain(Leather), PRound.Of(h + V(0, 128, 0), 190, 34, 184));
        foreach (var s in new[] { -1f, 1f }) { var g = h + V(s * 74, 158, 172); r.Add(Metal(Brass), PRound.Along(g, g + V(0, 6, 34), 58)); r.Add(Tex.Plain(new Vector3(150, 206, 222)), PRound.Along(g + V(0, 6, 30), g + V(0, 6, 40), 44)); }
        // the rolled drawings, tied
        foreach (var (a, b, y) in new[] { (0f, 0f, 44f), (96f, 20f, 44f), (50f, 8f, 118f) }) { var d0 = V(x0 + 600 + a, top + y, z0 + 90 + b); r.Add((p, n) => Tex.Side(n) == 2 && MathF.Abs(n.Z) > 0.9f ? new Vector3(170, 190, 206) : p.Z > d0.Z + 260 && p.Z < d0.Z + 300 ? new Vector3(186, 40, 38) : Paper, PRound.Along(d0, d0 + V(30, 0, 560), 44)); }
        r.Block(39, 40, FloorL + 1, FloorL + 6, 25, 26);
    }

    // ---- the low table: his racing tanker in little, on a green cloth: the one the yard's is the big brother of, number 1 on its side
    private static void TankerTable(BuRoom r)
    {
        float x0 = C(38) + 60, x1 = C(41) - 90, z0 = C(32) + 70, z1 = C(35) - 70, top = F + 270;
        var wood = Wood(Walnut);
        foreach (var x in new[] { x0 + 60, x1 - 60 }) foreach (var z in new[] { z0 + 60, z1 - 60 }) { r.Add(wood, PRound.Of(V(x, F, z), 34, top - F - 40, 56)); r.Add(Metal(Brass), PRound.Of(V(x, F, z), 42, 34)); }
        r.Add(Wood(Walnut * 0.85f), PBox.Of(x0 + 50, F + 70, z0 + 50, x1 - 50, F + 96, z1 - 50, 8));
        for (var k = 0; k < 3; k++) r.Add(Tex.Plain(new[] { Burgundy, Paper, new Vector3(60, 84, 140) }[k]), PBox.At(V(x0 + 330 + k * 30, F + 110 + k * 24, z1 - 300), V(330, 22, 250), 4).Turn(0.15f * (k - 1)));
        r.Add((p, n) =>
        {
            if (n.Y < 0.6f) return Wood(WalnutPale, true)(p, n);
            var e = MathF.Min(MathF.Min(p.X - x0, x1 - p.X), MathF.Min(p.Z - z0, z1 - p.Z));
            return e < 70 ? Wood(WalnutPale, true)(p, n) : e < 92 ? Brass : new Vector3(52, 112, 74) * (0.95f + 0.1f * Tex.Rand((int)p.X >> 4, (int)p.Z >> 4));
        }, PBox.Of(x0, top - 50, z0, x1, top, z1, 20));
        // the model, along the table (north to south), its nose to the south: the frame, six wheels, the tank with its bands and hatches, the cab
        float mx = (x0 + x1) / 2, y = top, zb = z0 + 150, zf = z1 - 110;
        r.Add(Tex.Plain(Ink), PBox.Of(mx - 74, y + 70, zb, mx + 74, y + 100, zf, 6));
        foreach (var z in new[] { zb + 110, zb + 290, zf - 130 }) foreach (var s in new[] { -1f, 1f })
        {
            var hub = V(mx + s * 150, y + 78, z);
            r.Add(Tex.Plain(new Vector3(36, 36, 40)), PRound.Along(hub - V(s * 30, 0, 0), hub + V(s * 30, 0, 0), 78)); r.Add(Metal(Brass), PRound.Along(hub, hub + V(s * 36, 0, 0), 44, 38)); r.Add(Tex.Plain(Burgundy), PRound.Along(hub, hub + V(s * 42, 0, 0), 18));
        }
        float t0 = zb + 10, t1 = zf - 330, ty = y + 236;
        r.Add((p, n) =>
        {
            if (MathF.Abs(p.Z - t0 - 110) < 24 || MathF.Abs(p.Z - t1 + 110) < 24) return Brass;
            float du = p.Z - (t0 + t1) / 2, dv = p.Y - ty;
            if (n.X > 0.3f && du * du + dv * dv < 92 * 92) return Ink('1' + "", -(du) + 42, dv + 56, 16) ? Ink : du * du + dv * dv > 80 * 80 ? Brass : Cream;
            return Racing * (0.86f + 0.36f * MathF.Max(0, n.Y));
        }, new PRound { C = V(mx, ty, t0), Foot = 140, Head = 140, Tall = t1 - t0, Wide = 1.0f, Deep = 1.0f }.Lie());
        foreach (var z in new[] { t0, t1 }) r.Add(Metal(Racing), PBall.Of(V(mx, ty, z), V(138, 138, 46)));
        foreach (var t in new[] { 0.3f, 0.7f }) { r.Add(Metal(Brass), PRound.Of(V(mx, ty + 130, t0 + (t1 - t0) * t), 44, 40)); r.Add(Metal(Brass), PBall.Of(V(mx, ty + 176, t0 + (t1 - t0) * t), 20)); }
        r.Add(Tex.Plain(Racing * 0.7f), PBox.Of(mx - 126, y + 100, t0 + 20, mx + 126, y + 124, t1, 6));
        // (the cab: its box, the round roof, the windscreen, the bonnet with its grille and lamps, the wings)
        r.Lit(Metal(Racing), (p, n) => (n.Z > 0.5f && MathF.Abs(p.X - mx) > 10 && MathF.Abs(p.X - mx) < 98 || n.X > 0.5f && p.Z > zf - 286 && p.Z < zf - 200) && p.Y > y + 226 && p.Y < y + 316, new Vector3(150, 206, 222), 0.25f, new Prim[] { PBox.Of(mx - 122, y + 96, zf - 318, mx + 122, y + 340, zf - 160, 34) });
        r.Add(Metal(Racing), PBall.Of(V(mx, y + 334, zf - 240), V(118, 34, 80)));
        r.Add(Metal(Racing), PRound.Along(V(mx, y + 168, zf - 180), V(mx, y + 158, zf + 10), 92, 78)); r.Add(Metal(Racing), PBall.Of(V(mx, y + 158, zf + 8), V(78, 78, 30)));
        for (var k = -2; k <= 2; k++) r.Add(Metal(Silver), PRound.Along(V(mx + k * 20, y + 110, zf + 34), V(mx + k * 20, y + 206, zf + 30), 6));
        foreach (var s in new[] { -1f, 1f }) { r.Add(Metal(Racing), PBall.Of(V(mx + s * 128, y + 130, zf - 120), V(54, 58, 116))); r.Glow(Tex.Plain(new Vector3(255, 240, 180)), 0.8f, PBall.Of(V(mx + s * 96, y + 176, zf - 2), 28)); r.Add(Metal(Brass), PRound.Along(V(mx + s * 96, y + 176, zf - 40), V(mx + s * 96, y + 176, zf - 4), 34)); }
        r.Add(Metal(Brass), PBox.Of(mx - 160, y + 84, zf + 34, mx + 160, y + 108, zf + 56, 8));
        r.Block(38, 40, FloorL + 1, FloorL + 3, 32, 34);
    }
    // a round thing whose length runs along the room's z
    private static PRound Lie(this PRound p) { (p.X, p.Y, p.Z) = (Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitY); return p; }

    // ---- a visitor's chair before the desk, in cell (x, 33): it faces the desk; walnut, its seat and back buttoned burgundy
    private static void VisitorChair(BuRoom r, int cell)
    {
        float x = C(cell) + 256, z = C(33) + 256;
        var wood = Wood(Walnut);
        foreach (var sx in new[] { -1f, 1f })
        {
            r.Add(wood, PRound.Along(V(x + sx * 150, F, z - 160), V(x + sx * 140, F + 210, z - 150), 19, 28)); r.Add(wood, PRound.Along(V(x + sx * 156, F, z + 170), V(x + sx * 140, F + 560, z + 150), 20, 24));
            r.Add(Metal(Brass), PBall.Of(V(x + sx * 140, F + 576, z + 150), 24));
            // (its arms)
            r.Add(wood, PRound.Along(V(x + sx * 168, F + 360, z - 150), V(x + sx * 150, F + 372, z + 146), 22)); r.Add(wood, PRound.Along(V(x + sx * 164, F + 210, z - 130), V(x + sx * 168, F + 356, z - 140), 17));
        }
        r.Add(wood, PBox.Of(x - 172, F + 190, z - 176, x + 172, F + 226, z + 168, 12));
        r.Add(Padded(Burgundy, x, z, true), PBox.Of(x - 160, F + 220, z - 164, x + 160, F + 276, z + 130, 34));
        r.Add(Padded(Burgundy, x, F + 420, false), PBox.Of(x - 128, F + 300, z + 118, x + 128, F + 556, z + 172, 30));
        r.Add(wood, PBox.Of(x - 146, F + 546, z + 124, x + 146, F + 590, z + 176, 18));
        r.Block(cell, cell, FloorL + 1, FloorL + 3, 33, 33);
    }
    // leather with buttons: every 80 units, a dark pit; (cu, cv) the middle; `top`: a seat's, else a back's
    private static Surface Padded(Vector3 colour, float cu, float cv, bool top) => (p, n) =>
    {
        float u = p.X - cu, v = (top ? p.Z : p.Y) - cv;
        float a = MathF.IEEERemainder(u + (Tex.Wrap((int)MathF.Round(v / 80), 2) * 48), 96), b = MathF.IEEERemainder(v, 80);
        if (a * a + b * b < 110) return colour * 0.5f;
        return colour * (0.95f + 0.16f * Tex.Smooth(8, 40, MathF.Sqrt(a * a + b * b)) + 0.05f * Tex.Noise(p, 20));
    };

    // ---- his own chair, pushed back from the desk: green leather on a turning foot, its back round, turned `yaw`
    private static void ArmChair(BuRoom r, float x, float z, float yaw)
    {
        var hide = (Surface)((p, n) => Bottle * (1.05f + 0.16f * Tex.Noise(p, 60) + 0.10f * MathF.Max(0, n.Y)));
        Vector3 At(float a, float y, float f) => V(x + a * MathF.Cos(yaw) + f * MathF.Sin(yaw), F + y, z - a * MathF.Sin(yaw) + f * MathF.Cos(yaw));
        for (var k = 0; k < 5; k++) { var a = k * MathF.Tau / 5 + 0.3f; r.Add(Metal(Brass), PRound.Along(At(0, 74, 0), At(MathF.Cos(a) * 200, 36, MathF.Sin(a) * 200), 30, 18)); r.Add(Tex.Plain(Ink), PBall.Of(At(MathF.Cos(a) * 200, 22, MathF.Sin(a) * 200), 24)); }
        r.Add(Metal(Brass), PRound.Of(At(0, 60, 0), 34, 150));
        r.Add(hide, PRound.Of(At(0, 200, 0), 190, 90, 206)); r.Add(hide, PBall.Of(At(0, 292, 10), V(178, 40, 178)));
        // (the back: a half round wall about the seat, open to the desk; its rolled top, brass nails under it)
        r.Cut((p, n) => p.Y > F + 690 && p.Y < F + 706 && Tex.Wrap((int)((p.X + p.Z) / 14), 3) == 0 ? Brass : hide(p, n), new Prim[] { PRound.Of(At(0, 240, 0), 232, 500), PHalf.Of(At(0, 0, -20), At(0, 0, 1) - At(0, 0, 0)) }, new Prim[] { PRound.Of(At(0, 200, 0), 172, 700) });
        r.Cut(hide, new Prim[] { PRound.Of(At(0, 240, 0), 232, 190), PHalf.Of(At(0, 0, 150), At(0, 0, 1) - At(0, 0, 0)) }, new Prim[] { PRound.Of(At(0, 200, 0), 172, 700) });
        for (var k = 0; k <= 10; k++) { var a = MathF.PI + (k / 10f) * MathF.PI; r.Add(hide, PBall.Of(At(MathF.Cos(a) * 202, 744, MathF.Sin(a) * 202), 46)); }
        foreach (var s in new[] { -1f, 1f }) { r.Add(Wood(Walnut), PBall.Of(At(s * 202, 440, 60), V(40, 24, 96)).Turn(yaw)); }
    }

    // ---- on the walls between: glass globes on brass arms, his tanker's portrait, crossed racing flags over the safe
    private static void Hangings(BuRoom r)
    {
        void Globe(Vector3 at, bool north, float strength)
        {
            var d = north ? Vector3.UnitZ : Vector3.UnitX;
            r.Add(Metal(Brass), PRound.Along(at, at + d * 24, 62, 54)); r.Add(Metal(Brass), PRound.Along(at + d * 20, at + d * 62 + V(0, 10, 0), 16)); r.Add(Metal(Brass), PRound.Of(at + d * 62 + V(0, 4, 0), 34, 40, 46));
            r.Glow(Tex.Plain(new Vector3(248, 222, 164)), 0.85f, PBall.Of(at + d * 62 + V(0, 104, 0), V(64, 76, 64)));
            r.Lamp(at.X + d.X * 300, at.Y + 140, at.Z + d.Z * 300, Soft * strength, 2900);
        }
        Globe(V(C(29.35f), F + 1240, NorthZ), true, 0.62f); Globe(V(C(34.75f), F + 1240, NorthZ), true, 0.62f); Globe(V(WestX, F + 1290, C(31.4f)) + V(70, 0, 0), false, 0.50f); Globe(V(WestX, F + 1290, C(38.6f)) + V(70, 0, 0), false, 0.42f);
        // the portrait: the airship over the island, in a gold frame
        float px = C(28.45f), py = F + 1130;
        r.Add(Metal(Brass), PBox.Of(px - 250, py - 190, NorthZ, px + 250, py + 190, NorthZ + 44, 22));
        r.Add((p, n) =>
        {
            float u = (p.X - px) / 210, v = (p.Y - py) / 150;
            if (u * u / 0.42f + (v - 0.28f) * (v - 0.28f) / 0.13f < 1) return MathF.Abs(u) < 0.08f ? Brass : Racing * (0.8f + 0.5f * v);
            if (MathF.Abs(u) < 0.22f && v > -0.32f && v < -0.10f) return new Vector3(130, 84, 48);
            return v < -0.42f ? new Vector3(116, 108, 146) : v < -0.36f + 0.16f * MathF.Sin(u * 5) ? new Vector3(120, 108, 92) : new Vector3(206, 206, 190);
        }, PBox.Of(px - 214, py - 154, NorthZ + 30, px + 214, py + 154, NorthZ + 50, 0));
        // the flags
        var knot = V(C(39.1f), F + 1290, NorthZ + 60);
        foreach (var s in new[] { -1f, 1f })
        {
            var along = Vector3.Normalize(V(s * 0.62f, 1, 0));
            r.Add(Wood(WalnutPale), PRound.Along(knot - along * 260, knot + along * 640, 15)); r.Add(Metal(Brass), PBall.Of(knot + along * 650, 26));
            var c = knot + along * 440 + Vector3.Cross(along, Vector3.UnitZ) * (s * 200) + V(0, 0, s * 10);
            r.Add((p, n) =>
            {
                var q = p - c; float a = Vector3.Dot(q, along), b = Vector3.Dot(q, Vector3.Cross(along, Vector3.UnitZ));
                return Tex.Wrap((int)MathF.Floor(a / 72) + (int)MathF.Floor(b / 72), 2) == 0 ? new Vector3(240, 236, 224) : Ink;
            }, PBox.At(c, V(360, 330, 14), 5).Turn(0, 0, -s * MathF.Atan(0.62f)));
        }
        r.Add(Metal(Brass), PRound.Along(knot - V(0, 0, 40), knot + V(0, 0, 30), 60));
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using LBAAssembler.Terrain.BuTemple;

namespace LBAAssembler.Terrain.DottieCave;

// The rock of Dottie's caves, modelled (the user, 2026-12-28: "We need to remodel the inside of the caves where dottie's coffee pot is hidden,
// the first room especially is horrible to look at, the floor especially hurts the eyes"). It was laid of painted tiles -- a tile of cracked
// flags over and over, saw-toothed beds on every wall brick. It is one piece of sandstone now, drawn once in the cave's own lamps and cut
// into bricks (BrickBake, as the Temple of Bù's rooms and the Francos' refinery are):
//   - a level floor worn smooth, its dips and swells only in how it takes the light, sand blown over it from the mouth;
//   - walls north and west in beds of sandstone, the soft beds worn back under the hard ones, leaning away as they rise, up into the
//     dark; none south or east, where the camera looks in from: a low lip of rock, and what is beyond it going out into the dark;
//   - stalagmites, columns and fallen boulders (Lumps), of the same rock.
// The rock is a field: Air is how far a point is from it (under 0 inside). What walks is stopped cell by cell where the field has rock
// over the floor (DottieCaves.Rooms).
internal static partial class DottieCaves
{
    // Noise 0-1 that is quick: a table of 32 by 32 by 32 grains, repeating
    private static class Grain
    {
        private const int N = 32;
        private static readonly float[] Table = Fill();
        private static float[] Fill()
        {
            var t = new float[N * N * N];
            for (var i = 0; i < t.Length; i++) t[i] = Tex.Rand(i, 5, 11);
            return t;
        }
        public static float At(float x, float y, float z, float size)
        {
            x /= size; y /= size; z /= size;
            float gx = MathF.Floor(x), gy = MathF.Floor(y), gz = MathF.Floor(z);
            float fx = x - gx, fy = y - gy, fz = z - gz;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            int x0 = (int)gx & (N - 1), y0 = (int)gy & (N - 1), z0 = (int)gz & (N - 1), x1 = (x0 + 1) & (N - 1), y1 = (y0 + 1) & (N - 1), z1 = (z0 + 1) & (N - 1);
            float V(int i, int j, int k) => Table[(k * N + j) * N + i];
            float a = V(x0, y0, z0) + (V(x1, y0, z0) - V(x0, y0, z0)) * fx, b = V(x0, y1, z0) + (V(x1, y1, z0) - V(x0, y1, z0)) * fx,
                  c = V(x0, y0, z1) + (V(x1, y0, z1) - V(x0, y0, z1)) * fx, d = V(x0, y1, z1) + (V(x1, y1, z1) - V(x0, y1, z1)) * fx;
            float ab = a + (b - a) * fy, cd = c + (d - c) * fy;
            return ab + (cd - ab) * fz;
        }
        public static float Flat(float x, float z, float size, float salt = 0) => At(x, salt * size, z, size);
    }
    private static float Smooth(float a, float b, float x) => Tex.Smooth(a, b, x);

    // what stands on the floor or in the walls of the same rock: a stalagmite (Tall high, Wide at its foot), a column (floor to roof, narrow
    // in the middle), a boulder (Wide by Tall by Deep, half sunk)
    private enum LumpKind { Spire, Column, Boulder }
    private sealed record Lump(LumpKind Kind, float X, float Z, float Wide, float Tall, float Deep = 0, float Turn = 0);

    private sealed class Cavern : BrickBake.Solid
    {
        private readonly Plan p;
        private readonly Lump[] lumps;
        // (the wall's straight stretches, where things hang on it or stand against it: along x on the north wall, along z on the west one)
        private readonly (float From, float To) northPlain, westPlain;
        // the floor's own colour at a place (x, z), and the parts of it that are planks (null: rock)
        private readonly Func<float, float, float, Vector3> ground;
        public const float HighestTop = 3300, Bottom = -900;
        private readonly Vector3 low, top;
        // (the way in goes on a little past its last cell, and has no lip across it: out to the day, or into the dark)
        private float WayEnd => (p.PassZ1 + 1) * 512 + 700;
        [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
        public Cavern(Plan plan, Lump[] lumps, (float, float) northPlain, (float, float) westPlain, Func<float, float, float, Vector3> ground)
        {
            (p, this.lumps, this.northPlain, this.westPlain, this.ground) = (plan, lumps, northPlain, westPlain, ground);
            low = new(p.WestFace - 1536, FloorY + Bottom, (p.GapX0 >= 0 ? p.TunnelZ0 * 512 : p.NorthFace) - 1024);
            top = new(p.EastEdge + 1536, FloorY + HighestTop, (p.PassZ1 + 1) * 512 + 2048);
            Centre = (low + top) / 2;
            Paint = (at, facing) => Colour(at + Centre, facing);
        }
        protected override float Reach => ((top - low) / 2).Length();
        protected override Vector3? Extent => (top - low) / 2;

        // how far inside a rounded rectangle, over 0 inside
        private static float InBox(float x, float z, float x0, float x1, float z0, float z1, float round)
        {
            float qx = MathF.Abs(x - (x0 + x1) / 2) - (x1 - x0) / 2 + round, qz = MathF.Abs(z - (z0 + z1) / 2) - (z1 - z0) / 2 + round;
            float ox = MathF.Max(qx, 0), oz = MathF.Max(qz, 0);
            return round - MathF.Sqrt(ox * ox + oz * oz) - MathF.Min(MathF.Max(qx, qz), 0);
        }
        // how far (x, z) is inside the floor's outline: its corners round, its sides running in and out -- only outwards, so that no rock is
        // over a cell that is walked
        public float Inside(float x, float z)
        {
            var main = InBox(x, z, p.WestFace, p.EastEdge, p.NorthFace, p.SouthEdge, 760);
            var pass = InBox(x, z, p.PassX0 * 512, (p.PassX1 + 1) * 512, p.SouthEdge - 900, WayEnd, 60);
            var plain = 1f;
            if (z < p.NorthFace + 600) plain = MathF.Min(plain, 0.12f + 0.88f * (1 - Smooth(northPlain.From - 700, northPlain.From, x) * (1 - Smooth(northPlain.To, northPlain.To + 700, x))));
            if (x < p.WestFace + 600) plain = MathF.Min(plain, 0.12f + 0.88f * (1 - Smooth(westPlain.From - 700, westPlain.From, z) * (1 - Smooth(westPlain.To, westPlain.To + 700, z))));
            var open = x > p.EastEdge - 300 || z > p.SouthEdge - 300;
            return MathF.Max(main, pass) + (open ? 110 : 260) * plain * Grain.Flat(x, z, 780, 3);
        }
        // how tall the rock beyond the outline stands at (x, z), over the floor: north and west up into the dark, south and east a low lip, then
        // down into what is beyond
        private float Tops(float x, float z, float inside)
        {
            var wander = 500 * (Grain.Flat(x, z, 900, 7) - 0.5f);
            var tall = (1 - Smooth(p.EastEdge - 700, p.EastEdge + 500, x + wander)) * (1 - Smooth(p.SouthEdge - 1500, p.SouthEdge + 100, z + wander));
            var lip = Grain.Flat(x, z, 460, 9);
            lip = 40 + 200 * lip * lip + 40 * Grain.Flat(x, z, 130, 2);
            if (x > p.PassX0 * 512 - 60 && x < (p.PassX1 + 1) * 512 + 60) lip *= 1 - Smooth(WayEnd - 700, WayEnd - 200, z);
            lip -= MathF.Max(0, -inside - 420 - 420 * Grain.Flat(x, z, 700, 4)) * 1.7f;
            var high = 2750 + 420 * Grain.Flat(x, z, 1100, 6);
            return lip + (high - lip) * tall * tall;
        }
        // how far a point is from the rock (about: never more than twice too far), under 0 inside it
        public float Air(Vector3 at)
        {
            float x = at.X, z = at.Z, h = at.Y - FloorY;
            if (h > HighestTop) return h - HighestTop + 1;
            var inside = Inside(x, z);
            var d = MathF.Max(h, -inside);
            // (well inside: the floor alone)
            if (inside < 420)
            {
                var wall = inside + 0.10f * MathF.Max(0, h);
                if (wall < 160)
                {
                    // the beds: each its own thickness of a hard shelf over a soft part worn back
                    var bed = h + 90 * (Grain.Flat(x, z, 1000, 5) - 0.5f) + 0.05f * (x - z);
                    var k = bed / 235;
                    var n = MathF.Floor(k);
                    var f = k - n;
                    var out1 = 0.35f + 0.65f * Tex.Rand((int)n, 3, 7);
                    // (1 at the seam, 0 on the shelf; some seams deep, some hardly there)
                    var worn = (1 - Smooth(0.02f, 0.38f, f)) * (0.15f + 0.85f * Tex.Rand((int)n, 5, 7)) + Smooth(0.86f, 1.0f, f) * (0.15f + 0.85f * Tex.Rand((int)n + 1, 5, 7));
                    var back = (1 - out1) * 105 + worn * 55;
                    back += 150 * Grain.At(x, at.Y * 0.6f, z, 420) + 34 * Grain.At(x, at.Y, z, 110);
                    wall += back * MathF.Min(1, 0.45f + 0.55f * Smooth(0, 500, h)) * (z > p.SouthEdge - 200 || x > p.EastEdge - 200 ? 0.35f : 1);
                }
                var cap = h - Tops(x, z, inside);
                d = MathF.Min(d, MathF.Max(wall, cap));
            }
            // the way through to the next cave
            if (p.GapX0 >= 0 && z < p.NorthFace + 200)
            {
                float x0 = p.GapX0 * 512, x1 = (p.GapX1 + 1) * 512, room = MathF.Min(MathF.Min(x - x0, x1 - x), MathF.Min(z - p.TunnelZ0 * 512, DoorHigh * 256 - h));
                d = MathF.Max(d, MathF.Min(room + 40 * Grain.At(x, at.Y, z, 260), h));
            }
            foreach (var l in lumps)
            {
                float dx = x - l.X, dz = z - l.Z, away = dx * dx + dz * dz, far = MathF.Max(l.Wide, l.Deep) * 1.6f + 200;
                if (away > far * far) { d = MathF.Min(d, MathF.Max(MathF.Sqrt(away) - far + 200, 0)); continue; }
                float r = MathF.Sqrt(away), s;
                switch (l.Kind)
                {
                    case LumpKind.Spire:
                    {
                        // (rings of the drip's stone up it, its tip blunt)
                        var up = Math.Clamp(h / l.Tall, 0, 1);
                        var wide = l.Wide * (MathF.Pow(1 - up, 0.75f) * 0.94f + 0.06f) * (1 + 0.07f * MathF.Sin(h * 0.052f + l.X)) + 26 * (Grain.At(x, at.Y, z, 120) - 0.5f);
                        s = MathF.Max(r - wide, h - l.Tall) * 0.8f;
                        break;
                    }
                    case LumpKind.Column:
                    {
                        var t = Math.Clamp(h / l.Tall, 0, 1) * 2 - 1;
                        var wide = l.Wide * (0.5f + 0.5f * t * t * MathF.Abs(t)) * (1 + 0.05f * MathF.Sin(h * 0.04f + l.X)) + 50 * (Grain.At(x, at.Y, z, 190) - 0.5f);
                        s = MathF.Max(r - wide, h - l.Tall) * 0.75f;
                        break;
                    }
                    default:
                    {
                        float c = MathF.Cos(l.Turn), e = MathF.Sin(l.Turn), u = (dx * c - dz * e) / l.Wide, v = (dx * e + dz * c) / l.Deep, w = (h - l.Tall * 0.12f) / l.Tall;
                        s = (MathF.Sqrt(u * u + v * v + w * w) - 0.80f - 0.40f * Grain.At(x, at.Y, z, MathF.Max(110, l.Wide * 0.8f))) * MathF.Min(l.Tall, MathF.Min(l.Wide, l.Deep)) * 0.8f;
                        break;
                    }
                }
                d = MathF.Min(d, s);
            }
            return d;
        }

        protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
        {
            n = default;
            // into the box of the rock
            float from = 10, to = t;
            Vector3 half = (top - low) / 2;
            for (var i = 0; i < 3; i++)
            {
                if (MathF.Abs(d[i]) < 1e-7f) { if (MathF.Abs(o[i]) > half[i]) return false; continue; }
                float a = (-half[i] - o[i]) / d[i], b = (half[i] - o[i]) / d[i];
                if (a > b) (a, b) = (b, a);
                from = MathF.Max(from, a); to = MathF.Min(to, b);
            }
            if (from >= to) return false;
            var w = o + Centre;
            var size = d.Length();
            float s = from, last = from;
            for (var k = 0; k < 400 && s < to; k++)
            {
                var air = Air(w + d * s);
                if (air < 0.8f)
                {
                    // (met: between the last point in the air and this one)
                    float a = last, b = s;
                    if (air < 0) for (var q = 0; q < 7; q++) { var m = (a + b) / 2; if (Air(w + d * m) < 0.4f) b = m; else a = m; }
                    t = b;
                    n = Facing(w + d * b);
                    return true;
                }
                last = s;
                s += MathF.Max(air * 0.62f, 3) / size;
            }
            return false;
        }
        private Vector3 Facing(Vector3 at)
        {
            var h = at.Y - FloorY;
            if (h < 6 && Inside(at.X, at.Z) > 3 && Air(at + new Vector3(0, 12, 0)) > 8)
            {
                // the floor: flat to the foot, its dips and swells in the light alone
                float Swell(float x, float z) => 46 * Grain.Flat(x, z, 620, 1) + 13 * Grain.Flat(x, z, 210, 8) + 2.5f * Grain.Flat(x, z, 70, 12);
                const float e = 16;
                return Vector3.Normalize(new Vector3(Swell(at.X - e, at.Z) - Swell(at.X + e, at.Z), 2 * e, Swell(at.X, at.Z - e) - Swell(at.X, at.Z + e)));
            }
            const float q = 9;
            var g = new Vector3(Air(at + new Vector3(q, 0, 0)) - Air(at - new Vector3(q, 0, 0)), Air(at + new Vector3(0, q, 0)) - Air(at - new Vector3(0, q, 0)), Air(at + new Vector3(0, 0, q)) - Air(at - new Vector3(0, 0, q)));
            return g.LengthSquared() < 1e-9f ? Vector3.UnitY : Vector3.Normalize(g);
        }

        // ---- the colours: sandstone in beds of tans and browns, dusted with sand where it lies flat, going out into the dark up and down
        private static readonly Vector3[] Beds = { new(176, 136, 98), new(158, 116, 82), new(188, 150, 110), new(146, 106, 76), new(168, 122, 84), new(138, 108, 84) };
        private Vector3 Colour(Vector3 at, Vector3 n)
        {
            float x = at.X, z = at.Z, h = at.Y - FloorY;
            // (the way through to the camp: darker the further in)
            var way = p.GapX0 >= 0 && z < p.NorthFace - 20 && x > p.GapX0 * 512 - 120 && x < (p.GapX1 + 1) * 512 + 120 && h < DoorHigh * 256 + 120 ? 1 - 0.92f * Smooth(0, 900, p.NorthFace - z) : 1;
            if (h < 6 && h > -40 && n.Y > 0.7f && Inside(x, z) > (z > WayEnd - 900 ? -700 : -200)) return ground(x, z, Inside(x, z)) * way * (p.GapX0 < 0 ? 1 - Smooth(p.PassZ1 * 512, WayEnd, z) : 1);
            var bed = (h + 90 * (Grain.Flat(x, z, 1000, 5) - 0.5f) + 0.05f * (x - z)) / 235;
            var k = (int)MathF.Floor(bed);
            var f = bed - k;
            Vector3 Of(int b) => Beds[(int)(Tex.Hash(b, 41) % (uint)Beds.Length)];
            var c = Tex.Mix(Of(k), Of(k + 1), Smooth(0.72f, 1.0f, f));
            // (thin beds inside each, faint)
            c *= 0.95f + 0.05f * MathF.Sin(bed * 21 + 3 * Grain.At(x, at.Y, z, 400));
            c *= 0.84f + 0.32f * Grain.At(x, at.Y, z, 260);
            c *= 0.95f + 0.10f * Grain.At(x, at.Y, z, 45);
            if (n.Y > 0.5f && h > -60) c = Tex.Mix(c, new(196, 160, 116), 0.45f * (n.Y - 0.5f) * 2);
            c *= 1 - Smooth(1250, 2500, h + 500 * (Grain.Flat(x, z, 800, 14) - 0.5f));
            // (the camp's way in: out of the tunnel's dark)
            if (p.GapX0 < 0) c *= 1 - Smooth(p.PassZ1 * 512, WayEnd, z);
            return c * way * Smooth(-820, -60, h);
        }
    }

    // Still water in the dark under the grotto's lip: a flat face, its ripples only in how it takes the light
    private sealed class StillWater : BrickBake.Solid
    {
        private readonly Cavern rock;
        private readonly Vector3 half;
        private readonly Vector2 mouth;
        [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
        public StillWater(Cavern rock, float x0, float x1, float z0, float z1, float y, Vector2 mouth)
        {
            (this.rock, this.mouth) = (rock, mouth);
            Centre = new((x0 + x1) / 2, y, (z0 + z1) / 2);
            half = new((x1 - x0) / 2, 4, (z1 - z0) / 2);
            Paint = (at, facing) => Colour(at + Centre, facing);
        }
        protected override float Reach => half.Length();
        protected override Vector3? Extent => half;
        private static float Ripple(float x, float z) =>
            10 * Grain.Flat(x + 60 * Grain.Flat(x, z, 300, 3), z * 1.5f, 170, 2) + 26 * Grain.Flat(x, z, 520, 5);
        protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
        {
            n = default;
            if (MathF.Abs(d.Y) < 1e-7f) return false;
            var s = -o.Y / d.Y;
            if (s <= 0.01f || s >= t) return false;
            var p = o + d * s;
            if (MathF.Abs(p.X) > half.X || MathF.Abs(p.Z) > half.Z) return false;
            t = s;
            float x = p.X + Centre.X, z = p.Z + Centre.Z;
            const float e = 14;
            n = Vector3.Normalize(new Vector3(Ripple(x - e, z) - Ripple(x + e, z), 2 * e, Ripple(x, z - e) - Ripple(x, z + e)));
            return true;
        }
        private Vector3 Colour(Vector3 at, Vector3 n)
        {
            // (paler over the rock's foot, deep further off, and gone in the dark well before its edge)
            var off = -rock.Inside(at.X, at.Z);
            var c = Tex.Mix(new(66, 118, 116), new(18, 56, 68), Smooth(500, 1500, off));
            var near = 1 - Smooth(1500, 5200, Vector2.Distance(new(at.X, at.Z), mouth));
            var crest = MathF.Abs(Grain.Flat(at.X + 90 * Grain.Flat(at.X, at.Z, 260, 6), at.Z * 1.4f, 210, 13) - 0.5f);
            c += new Vector3(70, 92, 96) * (0.25f + 0.75f * near) * (1 - Smooth(0.0f, 0.045f, crest)) * 0.55f;
            return c * (1 - Smooth(1500, 2700, off + 260 * (Grain.Flat(at.X, at.Z, 600, 10) - 0.5f)));
        }
    }
}

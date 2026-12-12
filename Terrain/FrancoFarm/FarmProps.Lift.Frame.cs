using System.Numerics;
using LbaBodyStudio;
using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's legs: two trunks of machinery-green steel, each a square of four H-section columns, cross-braced with round bars on
// every face between a collar at the floor and the casing up into the ceiling (the owl floor), the head (the grow floor) or out of the boot
// (the ant floor); the chains either side of the buckets running in their guides; the collars and casings riveted sheet with lit lips, bands
// and doors. The back half of each (the north and west faces, the north chain, the collars' insides) goes in the floor's back body, the
// front half (the south and east faces, the south chain, the collars' and casings' walls) in its front body.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        // the trunks' faces: north and south (z), each leg's west and east (x)
        private const float Zb = P.Zc - P.TrunkZ, Zf = P.Zc + P.TrunkZ;
        private static float Left(int leg) => leg - P.TrunkX;
        private static float Right(int leg) => leg + P.TrunkX;
        private static readonly int[] LegXs = { P.Xw, P.Xe };

        // ---- a column: an H section, its flanges facing south and north (190 across, 170 deep), each part a box of its own faces
        private static void IColumn(CarMesh m, float x, float z, float y0, float y1, Finish f)
        {
            const float w = 95, d = 85, t = 30;
            Box(m, new Vector3(x - w, y0, z + d - t), new Vector3(x + w, y1, z + d), f, lid: false);
            Box(m, new Vector3(x - w, y0, z - d), new Vector3(x + w, y1, z - d + t), f, lid: false);
            Box(m, new Vector3(x - 14, y0, z - d + t), new Vector3(x + 14, y1, z + d - t), GreenDark, lid: false);
        }
        // the corner columns of a leg's trunk from y0 to y1: its south ones (front) or its north ones (back)
        private static void Columns(CarMesh m, int leg, float y0, float y1, bool front)
        {
            var z = front ? Zf - 85 : Zb + 85;
            IColumn(m, Left(leg) + 95, z, y0, y1, Green);
            IColumn(m, Right(leg) - 95, z, y0, y1, Green);
        }

        public enum Face4 { South, East, North, West }
        // Bracing on a face of a leg's trunk between y0 and y1: `panels` panels, each crossed (an X) or with one diagonal, a girt between
        // panels -- round bars between the columns' flanges
        private static void Bracing(CarMesh m, int leg, Face4 face, float y0, float y1, int panels, bool cross)
        {
            // the face's two ends (the columns' inner flange edges) and its plane
            Func<float, Vector3> A, B;
            Vector3 along;
            switch (face)
            {
                case Face4.South: A = y => new(Left(leg) + 150, y, Zf - 70); B = y => new(Right(leg) - 150, y, Zf - 70); along = X; break;
                case Face4.North: A = y => new(Left(leg) + 150, y, Zb + 70); B = y => new(Right(leg) - 150, y, Zb + 70); along = X; break;
                case Face4.East: A = y => new(Right(leg) - 60, y, Zb + 175); B = y => new(Right(leg) - 60, y, Zf - 175); along = Z; break;
                default: A = y => new(Left(leg) + 60, y, Zb + 175); B = y => new(Left(leg) + 60, y, Zf - 175); along = Z; break;
            }
            var h = (y1 - y0) / panels;
            for (var k = 0; k < panels; k++)
            {
                float ya = y0 + k * h + 40, yb = y0 + (k + 1) * h - 40;
                Rod(m, A(ya), B(yb), 24, Green, 4, caps: false);
                if (cross) Rod(m, B(ya), A(yb), 24, Green, 4, caps: false);

            }
        }

        // ---- a chain strand along a path (the plane z): its links end to end, by turns lighter and darker, each its face towards the
        // camera and its edge (no further faces: it runs in its guide); along a straight run the links share their corners
        private static void Chain(CarMesh m, Vector3[] path, float pitch = 250, bool pins = false)
        {
            var total = 0f;
            for (var i = 0; i + 1 < path.Length; i++) total += Vector3.Distance(path[i], path[i + 1]);
            var n = Math.Max(1, (int)MathF.Round(total / pitch));
            var step = total / n;
            var outward = path[0].Z > P.Zc ? Z : -Z;
            const float hw = 38, t = 30;
            var near = outward * (outward.Z > 0 ? t : 0);
            var far = outward * (outward.Z > 0 ? 0 : t);
            for (var k = 0; k < n; k++)
            {
                var a = Along(path, k * step);
                var b = Along(path, (k + 1) * step);
                var d = Vector3.Normalize(b - a);
                var e = Vector3.Normalize(Vector3.Cross(Z, d));
                if (Vector3.Dot(e, X + Y) < 0) e = -e;
                var f = k % 2 == 0 ? Iron : IronDark;
                Face(m, f, Z, a - e * hw + near, b - e * hw + near, b + e * hw + near, a + e * hw + near);
                Face(m, f, e, a + e * hw + far, b + e * hw + far, b + e * hw + near, a + e * hw + near);
                if (pins && k % 2 == 0) Stud(m, a + near, Z, 14, IronBright);
            }
        }
        // a quarter (or any) arc of the chain round a sprocket's middle (x, y) in the plane z, from one angle to another (degrees)
        private static IEnumerable<Vector3> ArcPath(float cx, float cy, float z, float from, float to, float r = P.CornerR)
        {
            for (var k = 0; k <= 6; k++)
            {
                var a = (from + (to - from) * k / 6) * MathF.PI / 180;
                yield return new Vector3(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a), z);
            }
        }
        // the point `s` along a path
        private static Vector3 Along(Vector3[] path, float s)
        {
            for (var i = 0; i + 1 < path.Length; i++)
            {
                var l = Vector3.Distance(path[i], path[i + 1]);
                if (s <= l) return Vector3.Lerp(path[i], path[i + 1], s / l);
                s -= l;
            }
            return path[^1];
        }
        // a leg's chain guide: a rail of angle along the leg behind the chain (south or north)
        private static void Guide(CarMesh m, int leg, float y0, float y1, bool south)
        {
            var z = south ? P.Zc + P.ChainZ + 55 : P.Zc - P.ChainZ - 55;
            Beam(m, new Vector3(leg, y0, z), new Vector3(leg, y1, z), X, 110, 26, 6, GreenDark);
        }

        // ---- a collar round a leg's trunk from y0 to y1, open at the top: (front) its south and east walls -- sheet with a lit rolled lip
        // of angle round the top, a band pressed round its middle, its foot flanged and bolted down, an inspection door on the south;
        // (back) the insides of its north and west walls, seen over the front ones, and its dark floor
        private static void Collar(CarMesh m, int leg, float y0, float y1, bool front, bool door = false, bool plain = false)
        {
            float l = Left(leg), r = Right(leg);
            if (!front)
            {
                // (meeting in the corner, neither through the other)
                Face(m, GreenInside, Z, new Vector3(l + 30, y0, Zb + 30), new Vector3(r, y0, Zb + 30), new Vector3(r, y1, Zb + 30), new Vector3(l + 30, y1, Zb + 30));
                Face(m, GreenInside, X, new Vector3(l + 30, y0, Zb + 30), new Vector3(l + 30, y0, Zf), new Vector3(l + 30, y1, Zf), new Vector3(l + 30, y1, Zb + 30));
                // (the lips of the back walls, seen from in front over the trunk)
                Beam(m, new Vector3(l - 20, y1 + 30, Zb + 10), new Vector3(r + 20, y1 + 30, Zb + 10), Z, 70, 60, 14, Green);
                Beam(m, new Vector3(l + 10, y1 + 30, Zb), new Vector3(l + 10, y1 + 30, Zf), X, 70, 60, 14, Green);
                // (stiffeners up the insides of the back walls: chamfered bars standing off the dark sheet, lit)
                foreach (var t in new[] { 0.36f, 0.7f })
                {
                    var x = l + 30 + (r - l - 30) * t;
                    Beam(m, new Vector3(x, y0, Zb + 50), new Vector3(x, y1, Zb + 50), X, 64, 40, 12, GreenDark, openA: true, openB: true);
                    var z = Zb + 30 + (Zf - Zb - 30) * t;
                    Beam(m, new Vector3(l + 50, y0, z), new Vector3(l + 50, y1, z), Z, 64, 40, 12, GreenDark, openA: true, openB: true);
                }
                return;
            }
            // the walls, their tops' edges
            Face(m, Green, Z, new Vector3(l, y0, Zf), new Vector3(r, y0, Zf), new Vector3(r, y1, Zf), new Vector3(l, y1, Zf));
            Face(m, GreenDark, X, new Vector3(r, y0, Zb), new Vector3(r, y0, Zf), new Vector3(r, y1, Zf), new Vector3(r, y1, Zb));
            // the lip of angle round the top (south and east), a hair proud of the walls
            Beam(m, new Vector3(l - 20, y1 + 30, Zf + 6), new Vector3(r + 26, y1 + 30, Zf + 6), Z, 70, 60, 14, Green);
            Beam(m, new Vector3(r + 6, y1 + 30, Zb - 20), new Vector3(r + 6, y1 + 30, Zf), X, 70, 60, 14, Green);
            // the band round the middle
            var yb = (y0 + y1) / 2 + 60;
            Beam(m, new Vector3(l - 10, yb, Zf + 23), new Vector3(r + 45, yb, Zf + 23), Z, 44, 80, 12, GreenDark);
            Beam(m, new Vector3(r + 23, yb, Zb - 10), new Vector3(r + 23, yb, Zf + 1), X, 44, 80, 12, GreenDark, openB: true);
            // (the sheet's own depth: a chamfered angle up each of its corners, a pressed panel in each field over and under the band --
            // the door takes the south wall's lower field)
            // (each angle's leg lies on its wall, none through it: a polygon through another is drawn wrong one side of it or the other)
            // (and stops at the band, the foot's flange and the lip)
            foreach (var (a0, a1) in new[] { (y0 + 52, yb - 41), (yb + 41, y1 - 2) })
            {
                Beam(m, new Vector3(r - 14.5f, a0, Zf + 15), new Vector3(r - 14.5f, a1, Zf + 15), X, 87, 28, 10, Green, openA: true, openB: true);
                Beam(m, new Vector3(l + 36, a0, Zf + 15), new Vector3(l + 36, a1, Zf + 15), X, 72, 28, 10, Green, openA: true, openB: true);
                Beam(m, new Vector3(r + 15, a0, Zf - 36), new Vector3(r + 15, a1, Zf - 36), Z, 72, 28, 10, GreenDark, openA: true, openB: true);
                Beam(m, new Vector3(r + 15, a0, Zb + 36), new Vector3(r + 15, a1, Zb + 36), Z, 72, 28, 10, GreenDark, openA: true, openB: true);
            }
            foreach (var (f0, f1, lower) in new[] { (yb + 70, y1 - 30, false), (y0 + 90, yb - 70, true) })
            {
                if (!(lower && door))
                    Plate(m, new Vector3((l + r) / 2 + 6, (f0 + f1) / 2, Zf), Z, X, 560, f1 - f0, 26, 34, GreenLit, Green);
                Plate(m, new Vector3(r, (f0 + f1) / 2, P.Zc + 6), X, Z, 600, f1 - f0, 26, 34, Green, GreenDark);
            }
            if (plain) return;
            // the foot: a flange round it on the plinth, bolted down
            Beam(m, new Vector3(l - 40, y0 + 25, Zf + 30), new Vector3(r + 40, y0 + 25, Zf + 30), Z, 60, 50, 0, GreenDark);
            Beam(m, new Vector3(r + 30, y0 + 25, Zb - 40), new Vector3(r + 30, y0 + 25, Zf + 50), X, 60, 50, 0, GreenDark);
            foreach (var x in new[] { l + 220, r - 220 }) Nut(m, new Vector3(x, y0 + 50, Zf + 44), Y, 20, IronBright);
            Nut(m, new Vector3(r + 30, y0 + 50, P.Zc), Y, 20, IronBright);
            if (door)
            {
                // an inspection door: a framed panel, its hinges and a handle
                float d0 = leg - 230, d1 = leg + 230, dy0 = y0 + 140, dy1 = MathF.Min(y1 - 120, dy0 + 600);
                Bevel(m, new Vector3(d0, dy0, Zf), new Vector3(d1, dy1, Zf + 26), 10, Green);
                Face(m, GreenDark, Z, new Vector3(d0 + 50, dy0 + 50, Zf + 27), new Vector3(d1 - 50, dy0 + 50, Zf + 27), new Vector3(d1 - 50, dy1 - 50, Zf + 27), new Vector3(d0 + 50, dy1 - 50, Zf + 27));
                foreach (var y in new[] { dy0 + 90, dy1 - 90 }) Rod(m, new Vector3(d0 - 20, y - 40, Zf + 30), new Vector3(d0 - 20, y + 40, Zf + 30), 16, IronDark, 5);
                Rod(m, new Vector3(d1 - 60, (dy0 + dy1) / 2 - 60, Zf + 46), new Vector3(d1 - 60, (dy0 + dy1) / 2 + 60, Zf + 46), 12, IronBright, 4);
            }
        }

        // ---- the casing up into the ceiling over a leg's trunk from y0 (closed: its top the rock's dark), its lip round the foot
        private static void Casing(CarMesh m, int leg, float y0, float y1)
        {
            float l = Left(leg), r = Right(leg);
            Bevel(m, new Vector3(l, y0, Zb), new Vector3(r, y1, Zf), 26, Green, Rock);
            Beam(m, new Vector3(l - 20, y0 + 20, Zf + 14), new Vector3(r + 34, y0 + 20, Zf + 14), Z, 48, 80, 12, GreenDark);
            Beam(m, new Vector3(r + 14, y0 + 20, Zb - 10), new Vector3(r + 14, y0 + 20, Zf), X, 48, 80, 12, GreenDark);
            var yb = y0 + (y1 - y0) * 0.55f;
            Beam(m, new Vector3(l - 10, yb, Zf + 12), new Vector3(r + 20, yb, Zf + 12), Z, 40, 70, 10, GreenDark);
            Beam(m, new Vector3(r + 12, yb, Zb - 10), new Vector3(r + 12, yb, Zf), X, 40, 70, 10, GreenDark);
            // (a pressed panel in each field over and under the band, south and east)
            foreach (var (f0, f1) in new[] { (y0 + 80, yb - 55), (yb + 55, y1 - 40) })
            {
                Plate(m, new Vector3((l + r) / 2, (f0 + f1) / 2, Zf), Z, X, 580, f1 - f0, 26, 34, GreenLit, Green);
                Plate(m, new Vector3(r, (f0 + f1) / 2, P.Zc), X, Z, 600, f1 - f0, 26, 34, GreenLit, Green);
            }
        }

        // the legs between two heights: the columns, their bracing and the chain's guides, front or back
        private static void Legs(CarMesh m, float y0, float y1, int panels, bool front)
        {
            foreach (var leg in LegXs)
            {
                Columns(m, leg, y0 + 60, y1, front);
                if (front)
                {
                    Bracing(m, leg, Face4.South, y0, y1, panels, true);
                    Bracing(m, leg, Face4.East, y0, y1, panels, false);
                }
                else
                {
                    Bracing(m, leg, Face4.North, y0, y1, panels, false);
                    Bracing(m, leg, Face4.West, y0, y1, panels, leg == P.Xw);
                }
            }
        }
        // a leg's chain strand from y0 to y1 (south or north)
        private static void LegChain(CarMesh m, int leg, float y0, float y1, bool south)
        {
            var z = south ? P.Zc + P.ChainZ : P.Zc - P.ChainZ;
            Chain(m, new[] { new Vector3(leg, y0, z), new Vector3(leg, y1, z) });
        }

        // ---- a floor's lift, behind the buckets and in front of them
        public static Body Back(byte[] header, FarmRoom.Level level)
        {
            var name = $"the manure lift's back ({level})";
            var m = Mesh(name);
            switch (level)
            {
                case FarmRoom.Level.Grow: HeadBack(m); break;
                case FarmRoom.Level.Owls: ShaftBack(m); break;
                default: BootBack(m); break;
            }
            return Done(m, P.BackAt, header, name);
        }
        public static Body Front(byte[] header, FarmRoom.Level level)
        {
            var name = $"the manure lift's front ({level})";
            var m = Mesh(name);
            switch (level)
            {
                case FarmRoom.Level.Grow: HeadFront(m); break;
                case FarmRoom.Level.Owls: ShaftFront(m); break;
                default: BootFront(m); break;
            }
            return Done(m, P.FrontAt, header, name);
        }

        // ---- the owl floor: the legs passing through, between the collars at the floor and the casings into the ceiling
        private static void ShaftBack(CarMesh m)
        {
            foreach (var leg in LegXs)
            {
                Collar(m, leg, P.Base, P.CollarTop, front: false);
                LegChain(m, leg, P.CollarTop + 60, P.UpperCasing + 40, south: false);
                Guide(m, leg, P.CollarTop + 60, P.UpperCasing, south: false);
            }
            Legs(m, P.CollarTop, P.UpperCasing, 2, front: false);
            Rail(m, sign: true);
        }
        private static void ShaftFront(CarMesh m)
        {
            foreach (var leg in LegXs)
            {
                Collar(m, leg, P.Base, P.CollarTop, front: true, door: leg == P.Xw);
                Casing(m, leg, P.UpperCasing, P.Ceiling);
                LegChain(m, leg, P.CollarTop + 60, P.UpperCasing + 40, south: true);
            }
            Legs(m, P.CollarTop, P.UpperCasing, 2, front: true);
            RailReturn(m);
            Lamp(m, new Vector3(P.Xe + P.TrunkX - 55, 2900, P.Zc + P.TrunkZ + 5), Vector3.Normalize(Z + X * 0.3f - Y * 0.25f));
        }
    }
}

using System.Numerics;
using LbaBodyStudio;
using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's boot (the ant floor): a box of green sheet on the plinth, open to the south, its deck carrying the legs up into the
// ceiling's casings; in it the boot's sprockets (the north ones on flange bearings on its back wall, the south ones on take-ups: a slide
// for the bearing, a screw over it to tension the chain) and the bottom run, its floor pan spattered with muck. In front of it (a body of
// its own: generic LiftFeeder) the loading hopper at the lift corner's east edge (FarmRoom.LiftLoading), its lip striped, the muck in it;
// under it the tail of an inclined screw conveyor, a steel tube rising north-west on an A-frame and a post to the boot, its gearmotor at
// its head, its spout down into the boot over the bottom run, where each bucket fills as it passes; the guard rail and its sign, and a lamp
// on a post over the hopper.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        // the boot's walls: west, east (x), back (z); its front is the legs' south face (Zf), its deck at BootTop
        private const float BootW = P.Xw - P.TrunkX - 80, BootE = P.Xe + P.TrunkX + 80, BootN = P.Zc - P.TrunkZ - 180;

        // the chain's path on the ant floor: down the east leg from the casing, under the sprockets, up the west leg
        private static Vector3[] BootChain(float z) =>
            new[] { new Vector3(P.Xw, P.UpperCasing + 60, z), new Vector3(P.Xw, P.BootWheelY, z) }
                .Concat(ArcPath(P.WheelW, P.BootWheelY, z, 180, 270))
                .Concat(ArcPath(P.WheelE, P.BootWheelY, z, 270, 360))
                .Append(new Vector3(P.Xe, P.UpperCasing + 60, z)).ToArray();

        // the legs over the boot, from its deck up into the casings: a row of columns (north or south) and their faces' bracing
        private static void LegsOverBoot(CarMesh m, bool front)
        {
            // (the front ones standing on the lintel over the boot's opening, the back ones in the deck's hole)
            var z = front ? ColS : ColN;
            var foot = front ? P.BootTop + 20 : P.BootTop;
            foreach (var x in new[] { ColWo, ColWi, ColEi, ColEo }) IColumn(m, x, z, foot, P.UpperCasing + 40, Green);
            foreach (var leg in LegXs)
            {
                Bracing(m, leg, front ? Face4.South : Face4.North, P.BootTop, P.UpperCasing, 1, front);
                Bracing(m, leg, front ? Face4.East : Face4.West, P.BootTop, P.UpperCasing, 1, leg == P.Xw && !front);
                Guide(m, leg, foot, P.UpperCasing, south: front);
            }
        }

        // ---- the ant floor's boot, behind the buckets
        private static void BootBack(CarMesh m)
        {
            float y0 = P.Base, y1 = P.BootTop;
            // its back and west walls' insides, its floor pan, the muck spilt on it
            // (meeting in the corner, neither through the other)
            Face(m, GreenInside, Z, new Vector3(BootW + 20, y0, BootN + 20), new Vector3(BootE, y0, BootN + 20), new Vector3(BootE, y1, BootN + 20), new Vector3(BootW + 20, y1, BootN + 20));
            Face(m, GreenInside, X, new Vector3(BootW + 20, y0, BootN + 20), new Vector3(BootW + 20, y0, P.Zc + P.TrunkZ), new Vector3(BootW + 20, y1, P.Zc + P.TrunkZ), new Vector3(BootW + 20, y1, BootN + 20));
            Face(m, new Finish(3 * 16 + 1, 0.5f), Y, new Vector3(BootW + 20, y0 + 16, BootN + 20), new Vector3(BootE, y0 + 16, BootN + 20), new Vector3(BootE, y0 + 16, P.Zc + P.TrunkZ), new Vector3(BootW + 20, y0 + 16, P.Zc + P.TrunkZ));
            Orb(m, new Vector3(P.FeedX - 60, y0 + 16, P.Zc + 60), 150, Muck, 7, 2, 0.35f);
            Orb(m, new Vector3(P.FeedX + 260, y0 + 16, P.Zc - 140), 90, MuckWet, 6, 2, 0.4f);
            Orb(m, new Vector3(P.WheelW + 120, y0 + 16, P.Zc + 200), 80, MuckDry, 5, 2, 0.4f);
            // a stiffener up the back wall at each sprocket, a flange bearing on it, the stub shaft
            var wz = P.Zc - P.ChainZ;
            foreach (var x in new[] { P.WheelW, P.WheelE })
            {
                Beam(m, new Vector3(x, y0, BootN + 50), new Vector3(x, y1, BootN + 50), X, 150, 60, 0, Green);
                Lathe(m, new Vector3(x, P.BootWheelY, BootN + 80), Z, new[] { (0f, 0f), (140f, 0f), (140f, 30f), (80f, 50f), (80f, 110f), (0f, 110f) }, 8, Green);
                foreach (var a in new[] { 0.8f, 2.4f, 3.9f, 5.5f }) Nut(m, new Vector3(x + 110 * MathF.Cos(a), P.BootWheelY + 110 * MathF.Sin(a), BootN + 110), Z, 14, IronBright);
                Rod(m, new Vector3(x, P.BootWheelY, BootN + 190), new Vector3(x, P.BootWheelY, wz - 65), 42, IronBright, 8, caps: false);
                Wheel(m, new Vector3(x, P.BootWheelY, wz), Z, SprocketR, 70, 4, Red, Red, IronDark, 12, x == P.WheelW ? 0 : 0.5f);
            }
            Chain(m, BootChain(wz));
            // the deck (behind the buckets that rise out of it, in front of none) and its back edge
            Face(m, Green, Y, new Vector3(BootW, y1, BootN), new Vector3(BootE, y1, BootN), new Vector3(BootE, y1, P.Zc - P.TrunkZ), new Vector3(BootW, y1, P.Zc - P.TrunkZ));
            Face(m, Green, Y, new Vector3(P.Xw + P.TrunkX, y1, P.Zc - P.TrunkZ), new Vector3(P.Xe - P.TrunkX, y1, P.Zc - P.TrunkZ), new Vector3(P.Xe - P.TrunkX, y1, P.Zc + P.TrunkZ), new Vector3(P.Xw + P.TrunkX, y1, P.Zc + P.TrunkZ));
            Beam(m, new Vector3(BootW - 20, y1 + 30, BootN - 10), new Vector3(BootE + 20, y1 + 30, BootN - 10), Y, 60, 50, 12, GreenDark);
            // (the deck between the legs: a bolted hatch pressed out of it, its lifting handle; a stiffener up the back wall between the
            // sprockets' own)
            Plate(m, new Vector3(P.Xc, y1, P.Zc), Y, X, 860, 560, 26, 36, GreenLit, Green);
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) Nut(m, new Vector3(P.Xc + sx * 330, y1 + 26, P.Zc + sz * 180), Y, 24, IronBright);
            Beam(m, new Vector3(P.Xc - 120, y1 + 40, P.Zc + 60), new Vector3(P.Xc + 120, y1 + 40, P.Zc + 60), Y, 28, 28, 8, IronBright);
            Beam(m, new Vector3(P.Xc, y0 + 16, BootN + 40), new Vector3(P.Xc, y1, BootN + 40), X, 64, 40, 12, GreenDark, openA: true, openB: true);
            LegsOverBoot(m, front: false);
        }

        // ---- the ant floor's boot, in front of the buckets
        private static void BootFront(CarMesh m)
        {
            float y0 = P.Base, y1 = P.BootTop, zf = P.Zc + P.TrunkZ;
            // the east wall, its band, its front corner posts and the lintel over the opening
            Face(m, GreenDark, X, new Vector3(BootE, y0, BootN), new Vector3(BootE, y0, zf), new Vector3(BootE, y1, zf), new Vector3(BootE, y1, BootN));
            Beam(m, new Vector3(BootE + 14, (y0 + y1) / 2, BootN - 10), new Vector3(BootE + 14, (y0 + y1) / 2, zf), X, 44, 80, 12, Green);
            // (a pressed panel in each field of the east wall, over and under its band; a chamfered angle up its north corner)
            foreach (var (f0, f1) in new[] { (y0 + 70, (y0 + y1) / 2 - 70), ((y0 + y1) / 2 + 70, y1 - 150) })
                Plate(m, new Vector3(BootE, (f0 + f1) / 2, (BootN + zf) / 2 - 20), X, Z, 760, f1 - f0, 26, 36, Green, GreenDark);
            Beam(m, new Vector3(BootE + 15, y0, BootN + 36), new Vector3(BootE + 15, y1, BootN + 36), Z, 72, 28, 10, GreenDark, openA: true);
            foreach (var x in new[] { BootW + 30, BootE - 30 })
                Box(m, new Vector3(x - 60, y0, zf - 50), new Vector3(x + 60, y1 - 120, zf + 50), Green);
            Beam(m, new Vector3(BootW - 40, y1 - 50, zf + 20), new Vector3(BootE + 40, y1 - 50, zf + 20), Y, 140, 90, 16, Green);
            Hazard(m, new Vector3(BootW + 100, y1 - 115, zf + 66), X, BootE - BootW - 200, Y, 100, 14, Z);
            // the foot: a flange along the front, bolted down
            Beam(m, new Vector3(BootW - 30, y0 + 20, zf + 40), new Vector3(BootE + 30, y0 + 20, zf + 40), Y, 40, 60, 0, GreenDark);
            // the south sprockets on their take-ups: a slide each side of the bearing, a cross head, the screw down to the bearing
            var wz = P.Zc + P.ChainZ;
            var tz = wz + 150;
            foreach (var x in new[] { P.WheelW, P.WheelE })
            {
                Wheel(m, new Vector3(x, P.BootWheelY, wz), Z, SprocketR, 70, 4, Red, Red, IronDark, 12, x == P.WheelW ? 0.25f : 0.75f);
                foreach (var s in new[] { -1f, 1f })
                    Box(m, new Vector3(x + s * 170 - 30, y0, tz - 40), new Vector3(x + s * 170 + 30, P.BootWheelY + 330, tz + 40), GreenDark);
                Box(m, new Vector3(x - 220, P.BootWheelY + 330, tz - 45), new Vector3(x + 220, P.BootWheelY + 400, tz + 45), Green);
                Box(m, new Vector3(x - 140, P.BootWheelY - 90, tz - 55), new Vector3(x + 140, P.BootWheelY + 90, tz + 55), Green);
                // (the screw from the bearing up to the cross head, and on out of its nut over it; the shaft from the hub to the bearing)
                Rod(m, new Vector3(x, P.BootWheelY + 90, tz), new Vector3(x, P.BootWheelY + 330, tz), 20, IronBright, 5, caps: false);
                Nut(m, new Vector3(x, P.BootWheelY + 400, tz), Y, 34, IronBright);
                Rod(m, new Vector3(x, P.BootWheelY + 424, tz), new Vector3(x, P.BootWheelY + 520, tz), 20, IronBright, 5);
                Rod(m, new Vector3(x, P.BootWheelY, wz + 65), new Vector3(x, P.BootWheelY, tz - 55), 42, IronBright, 6, caps: false);
            }
            Chain(m, BootChain(wz));
            LegsOverBoot(m, front: true);
            foreach (var leg in LegXs) Casing(m, leg, P.UpperCasing, P.Ceiling);
        }

        // ---- the ant floor's feeder: the loading hopper, the screw conveyor up into the boot, the guard rail and its sign, a lamp
        public static Body Feeder(byte[] header)
        {
            const string name = "the manure lift's loading hopper and screw feeder";
            var m = Mesh(name);
            float fy = FarmRoom.FloorY;
            // the hopper: its rim (x 6650 to the lip at LiftLoading, z either side of it), its bottom sitting on the screw's tail (the tube
            // level under it, rising only west of it: nothing through anything, which would be drawn wrong one side or the other); its lip
            // (535 over the floor at its top) under the flared hood of the ant floor's auger (AntMuck.SpoutMouth: its mouth 700 over the
            // floor, the hood's foot 150 under it), its east edge over the reception pit's west edge
            float hx0 = FarmRoom.LiftLoading.X - 550, hx1 = FarmRoom.LiftLoading.X, hz0 = FarmRoom.LiftLoading.Z - 250, hz1 = FarmRoom.LiftLoading.Z + 250, ht = fy + 500;
            float bx0 = hx0 + 150, bx1 = hx1 - 150, bz0 = hz0 + 200, bz1 = hz1 - 200, hb = fy + 260;
            Face(m, Green, Z - Y * 0.4f, new Vector3(hx0, ht, hz1), new Vector3(hx1, ht, hz1), new Vector3(bx1, hb, bz1), new Vector3(bx0, hb, bz1));
            Face(m, GreenDark, X - Y * 0.4f, new Vector3(hx1, ht, hz0), new Vector3(hx1, ht, hz1), new Vector3(bx1, hb, bz1), new Vector3(bx1, hb, bz0));
            Face(m, GreenInside, Z + Y, new Vector3(hx0, ht, hz0), new Vector3(hx1, ht, hz0), new Vector3(bx1, hb, bz0), new Vector3(bx0, hb, bz0));
            Face(m, GreenInside, X + Y, new Vector3(hx0, ht, hz1), new Vector3(hx0, ht, hz0), new Vector3(bx0, hb, bz0), new Vector3(bx0, hb, bz1));
            HotelKit.Lathe(m, new Vector3((hx0 + hx1) / 2 - 20, ht - 108, (hz0 + hz1) / 2), Y, X * 190, Z * 150, new (float, float)[] { (1.0f, 0), (0.75f, 60), (0.35f, 105), (0, 115) }, 8, _ => Muck);
            Orb(m, new Vector3((hx0 + hx1) / 2 + 70, ht - 90, (hz0 + hz1) / 2 - 60), 55, MuckWet, 5, 2);
            Rod(m, new Vector3(hx0 + 160, ht - 110, hz0 + 220), new Vector3(hx0 + 330, ht - 60, hz0 + 300), 9, Straw, 4);
            // its rim, the lip it's tipped over striped, its legs
            Beam(m, new Vector3(hx0 - 30, ht, hz1 + 10), new Vector3(hx1 + 30, ht, hz1 + 10), Y, 50, 40, 0, Green);
            Beam(m, new Vector3(hx0 - 30, ht, hz0 - 10), new Vector3(hx1 + 30, ht, hz0 - 10), Y, 50, 40, 0, Green);
            Beam(m, new Vector3(hx0 - 10, ht, hz0), new Vector3(hx0 - 10, ht, hz1), Y, 50, 40, 0, Green);
            Beam(m, new Vector3(hx1 + 15, ht, hz0 - 30), new Vector3(hx1 + 15, ht, hz1 + 30), Y, 70, 50, 0, RailPaint);
            Hazard(m, new Vector3(hx1 + 40, ht - 30, hz1 + 10), -Z, hz1 - hz0 + 20, Y, 60, 7, X);
            // (the legs: the west ones at the rim's corners, outside the sloping walls, up to the rim's beams; the east ones in from the pit's
            // edge, x 7168, up to the east wall's underside)
            var eastLegTop = hb + (hx1 - 90 - bx1) * (ht - hb) / (hx1 - bx1) - 4;
            foreach (var (x, z, top) in new[] { (hx0 - 20, hz1 + 20, ht - 35), (hx1 - 60, hz1 - 60, eastLegTop), (hx1 - 60, hz0 + 60, eastLegTop), (hx0 - 20, hz0 - 20, ht - 35) })
                Box(m, new Vector3(x - 30, fy, z - 30), new Vector3(x + 30, top, z + 30), GreenDark);
            // the screw conveyor: its tube from under the hopper up to its head over the boot's front, flanged; the head's end plate, the
            // gearmotor beyond it on the tube's line; the spout down into the boot
            // (the tube level under the hopper -- its top just under the hopper's bottom -- bent up west of it; its tail end closed)
            var tail = new Vector3(bx1 + 40, fy + 140, FarmRoom.LiftLoading.Z);
            var bend = new Vector3(hx0 - 90, fy + 140, FarmRoom.LiftLoading.Z);
            var head = new Vector3(P.FeedX, fy + 1400, P.PlinthFront + 60);
            var along = Vector3.Normalize(head - bend);
            Tube(m, new[] { head, Vector3.Lerp(bend, head, 0.5f), bend, tail }, 125, 125, Green, 8);
            foreach (var t in new[] { 0.33f, 0.66f })
                Lathe(m, Vector3.Lerp(bend, head, t) - along * 18, along, new[] { (124f, 0f), (160f, 0f), (160f, 36f), (124f, 36f) }, 8, GreenDark);
            Lathe(m, head, along, new[] { (0f, 0f), (170f, 0f), (170f, 40f), (0f, 40f) }, 8, GreenDark);
            Bevel(m, head + along * 60 - new Vector3(110, 110, 110), head + along * 60 + new Vector3(110, 110, 110), 16, Green);
            Lathe(m, head + along * 170, along, new[] { (0f, 0f), (105f, 0f), (105f, 300f), (88f, 330f), (0f, 330f) }, 8, Iron);
            var spoutTop = head - Y * 120 + along * -10;
            var mouth = new Vector3(P.FeedX, P.BootY + 210, P.Zc + 150);
            Beam(m, spoutTop, mouth, X, 170, 170, 0, Green);
            Beam(m, mouth + Vector3.Normalize(spoutTop - mouth) * 40, mouth - Vector3.Normalize(spoutTop - mouth) * 10, X, 210, 210, 0, GreenDark);
            Orb(m, mouth - Y * 70, 45, MuckWet, 5, 2, 1.4f);
            // its supports: an A-frame under its middle, a post under its head
            // (the A-frame's saddle a block along the tube under it, its top on the tube's bottom; the legs to its foot)
            var mid = Vector3.Lerp(bend, head, 0.45f);
            var under = Vector3.Normalize(Vector3.Cross(along, Vector3.Cross(-Y, along)));
            var saddle = mid + under * 150;
            Beam(m, saddle - along * 90, saddle + along * 90, Vector3.Cross(along, under), 180, 60, 0, Green);
            foreach (var s in new[] { -1f, 1f })
                Beam(m, new Vector3(mid.X + s * 300, fy, mid.Z), saddle + under * 30, Z, 60, 60, 0, GreenDark, openB: true);
            Beam(m, new Vector3(mid.X - 190, fy + 260, mid.Z), new Vector3(mid.X + 190, fy + 260, mid.Z), Y, 40, 40, 0, GreenDark);
            Box(m, new Vector3(head.X - 45, fy, head.Z - 45), new Vector3(head.X + 45, head.Y - 130, head.Z + 45), GreenDark);
            // the guard rail and its sign; a lamp on a post by the hopper, over the floor before the lift
            Rail(m, sign: true);
            var post = new Vector3(hx1 - 80, fy, hz0 - 120);
            Box(m, post - new Vector3(35, 0, 35), post + new Vector3(35, 1700, 35), RailPaint);
            Lamp(m, post + new Vector3(-60, 1600, 40), Vector3.Normalize(Z * 0.6f - Y - X * 0.3f));
            return Done(m, P.FeederAt, header, name);
        }
    }
}

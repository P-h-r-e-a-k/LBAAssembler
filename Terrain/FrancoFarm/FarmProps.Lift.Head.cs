using System.Numerics;
using LbaBodyStudio;
using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's head (the grow floor): the legs rise out of their collars, their outer columns on up to the head's top beams, their
// inner ones stopping under the sprockets (the buckets swing round there); two cross girders across both legs at the inner columns' tops
// carry the sprockets' bearings on short posts, a stub shaft each (nothing crosses the buckets' way); the chains over the sprockets and
// along the top run; a yellow tripper bar each side under the top run's middle, which turns the buckets over as they pass, their muck
// falling into the hopper between the legs; from the hopper's outlet a steep chute south to a covered screw conveyor that carries the muck
// east to its spout over the fertiliser plant (FarmRoom.LiftDischarge); the drive (a motor on a shaft-mounted gearbox) on the east
// sprocket's south stub, its torque arm down to the girder.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        // the columns' places: each leg's outer and inner (x), the north and south rows (z)
        private const float ColWo = P.Xw - P.TrunkX + 95, ColWi = P.Xw + P.TrunkX - 95, ColEi = P.Xe - P.TrunkX + 95, ColEo = P.Xe + P.TrunkX - 95;
        private const float ColN = P.Zc - P.TrunkZ + 85, ColS = P.Zc + P.TrunkZ - 85;
        // the cross girders (y: their middles; z: north and south, outside the trunks), the bearings' posts' line (z) and the top beams
        private const float GirderY = P.HeadFoot, GirderN = P.Zc - P.TrunkZ - 45, GirderS = P.Zc + P.TrunkZ + 45;
        private const float BearN = P.Zc - P.ChainZ - 130, BearS = P.Zc + P.ChainZ + 130, TopBeamY = P.HeadTop - 60;
        private const float SprocketR = 365;
        // the tripper bars' hangers (x: clear of the sprockets' rims)
        private static readonly float[] TripperHangers = { P.TripX0 - 40, P.WheelE - SprocketR - 30 };
        // (the tripper bars' middle's height at x: from 4010 at its west end, TripX0 - 80, to 4110 at its east, TripX1 + 80)
        private static float TripperBarY(float x) => 4010 + (x - (P.TripX0 - 80)) * 100 / (P.TripX1 - P.TripX0 + 160);

        // the chain's path on the grow floor (in the plane z): up the west leg from the collar, over the sprockets, down the east leg
        private static Vector3[] HeadChain(float z) =>
            new[] { new Vector3(P.Xw, P.CollarTop + 60, z), new Vector3(P.Xw, P.HeadWheelY, z) }
                .Concat(ArcPath(P.WheelW, P.HeadWheelY, z, 180, 90))
                .Concat(ArcPath(P.WheelE, P.HeadWheelY, z, 90, 0))
                .Append(new Vector3(P.Xe, P.CollarTop + 60, z)).ToArray();

        // a sprocket's bearing on its post (from the girder's top up to the shaft) and its stub shaft from the wheel's hub
        private static void Bearing(CarMesh m, float x, float y, float z, float wheelZ)
        {
            var top = GirderY + 90;
            Box(m, new Vector3(x - 60, top, z - 40), new Vector3(x + 60, y - 80, z + 40), GreenDark);
            // the pillow block over it, the shaft through it
            Box(m, new Vector3(x - 130, y - 80, z - 60), new Vector3(x + 130, y + 70, z + 60), Green);
            // (from the wheel's hub's face to the pillow block's: nothing through anything, which would be drawn wrong one side or the other)
            var s = z > wheelZ ? 1 : -1;
            Rod(m, new Vector3(x, y, wheelZ + s * 65), new Vector3(x, y, z - s * 60), 42, IronBright, 6, caps: false);
        }

        // the hopper between the legs under the tripper: its top (x HopperX0-X1, z within the buckets' ends) down to its outlet. The back
        // gives the insides of its north and west walls and the muck in it, the front its south and east walls' outsides and its lips
        private static void Hopper(CarMesh m, bool front)
        {
            float x0 = P.HopperX0, x1 = P.HopperX1, z0 = P.Zc - 280, z1 = P.Zc + 280, yt = P.HopperTop;
            var o = P.HopperOutlet;
            float ox0 = o.X - 110, ox1 = o.X + 110, oz0 = o.Z - 110, oz1 = o.Z + 110, yo = o.Y;
            if (!front)
            {
                Face(m, GreenInside, Z + Y, new Vector3(x0, yt, z0), new Vector3(x1, yt, z0), new Vector3(ox1, yo, oz0), new Vector3(ox0, yo, oz0));
                Face(m, GreenInside, X + Y, new Vector3(x0, yt, z1), new Vector3(x0, yt, z0), new Vector3(ox0, yo, oz0), new Vector3(ox0, yo, oz1));
                // the muck in it: a heap slumped to the outlet, a lump on it
                HotelKit.Lathe(m, new Vector3(o.X - 30, yo + 150, o.Z), Y, X * 170, Z * 150, new (float, float)[] { (1.0f, 0), (0.7f, 70), (0.3f, 110), (0, 120) }, 8, _ => Muck);
                Orb(m, new Vector3(o.X + 60, yo + 230, o.Z + 70), 50, MuckWet, 5, 2);
                // the lips of its back walls
                Beam(m, new Vector3(x0 - 30, yt + 20, z0 - 10), new Vector3(x1 + 30, yt + 20, z0 - 10), Y, 56, 46, 12, Green);
                Beam(m, new Vector3(x0 - 10, yt + 20, z0 - 30), new Vector3(x0 - 10, yt + 20, z1 + 30), Y, 56, 46, 12, Green);
                return;
            }
            Face(m, Green, Z - Y * 0.4f, new Vector3(x0, yt, z1), new Vector3(x1, yt, z1), new Vector3(ox1, yo, oz1), new Vector3(ox0, yo, oz1));
            Face(m, GreenDark, X - Y * 0.4f, new Vector3(x1, yt, z0), new Vector3(x1, yt, z1), new Vector3(ox1, yo, oz1), new Vector3(ox1, yo, oz0));
            Beam(m, new Vector3(x0 - 30, yt + 20, z1 + 10), new Vector3(x1 + 30, yt + 20, z1 + 10), Y, 56, 46, 12, Green);
            Beam(m, new Vector3(x1 + 10, yt + 20, z0 - 30), new Vector3(x1 + 10, yt + 20, z1 + 30), Y, 56, 46, 12, Green);
            // (a stiffening rib round the hopper's sloping walls half way down, standing off the sheet)
            {
                Vector3 S0 = Vector3.Lerp(new Vector3(x0, yt, z1), new Vector3(ox0, yo, oz1), 0.5f), S1 = Vector3.Lerp(new Vector3(x1, yt, z1), new Vector3(ox1, yo, oz1), 0.5f);
                Vector3 E0 = Vector3.Lerp(new Vector3(x1, yt, z0), new Vector3(ox1, yo, oz0), 0.5f);
                var ns = Vector3.Normalize(new Vector3(0, -(z1 - oz1), yt - yo));
                var ne = Vector3.Normalize(new Vector3(yt - yo, -(x1 - ox1), 0));
                Beam(m, S0 + ns * 18, S1 + ns * 18 + X * 20, ns, 36, 60, 10, GreenLit);
                Beam(m, E0 + ne * 18, S1 + ne * 18, ne, 36, 60, 10, Green);
            }
            // the outlet's neck and its flange
            Box(m, new Vector3(ox0, yo - 160, oz0), new Vector3(ox1, yo, oz1), GreenDark);

        }

        // the discharge: from the hopper's outlet a steep open chute south, the muck sliding in it, to a covered screw conveyor east to the
        // spout over the fertiliser plant's hopper (FarmRoom.LiftDischarge), its motor at its west end
        private static void Discharge(CarMesh m)
        {
            var o = P.HopperOutlet;
            var mouth = new Vector3(FarmRoom.LiftDischarge.X, FarmRoom.FloorY + FarmRoom.LiftDischarge.Y, FarmRoom.LiftDischarge.Z);
            var inlet = new Vector3(o.X, 2500, 6720);
            var head = new Vector3(mouth.X, 2480, mouth.Z);
            // the chute: a trough (its floor and sides; open on top), the muck in it
            var c0 = new Vector3(o.X, o.Y - 160, o.Z + 60);
            var c1 = inlet + Y * 200;
            var d = Vector3.Normalize(c1 - c0);
            var up = Vector3.Normalize(Vector3.Cross(X, d)); if (up.Y < 0) up = -up;
            const float hw = 110, deep = 120;
            Face(m, GreenDark, X, c0 + X * hw, c1 + X * hw, c1 + X * hw + up * deep, c0 + X * hw + up * deep);
            Face(m, GreenInside, X, c0 - X * hw + up * 20, c1 - X * hw + up * 20, c1 - X * hw + up * deep, c0 - X * hw + up * deep);
            Face(m, Green, -up + Z * 0.3f, c0 - X * hw, c1 - X * hw, c1 + X * hw, c0 + X * hw);
            Face(m, Muck, up, c0 - X * 80 + up * 30, c1 - X * 80 + up * 30, c1 + X * 80 + up * 30, c0 + X * 80 + up * 30);
            Beam(m, c0 + X * (hw + 10) + up * (deep + 10), c1 + X * (hw + 10) + up * (deep + 10), up, 30, 24, 0, Green);
            // the conveyor: a square casing in two lengths flanged together, its inlet box, the spout at its far end (each length against the
            // flange, none through it: a polygon through another is drawn wrong one side of it or the other)
            var along = Vector3.Normalize(head - inlet);
            var joint = Vector3.Lerp(inlet, head, 0.5f);
            // (its long edges chamfered: the slope between its top and its side catches the light)
            Beam(m, inlet - along * 120, joint - along * 25, Y, 230, 230, 40, Green, openB: true);
            Beam(m, joint - along * 25, joint + along * 25, Y, 290, 290, 30, GreenDark);
            Beam(m, joint + along * 25, head + along * 100, Y, 230, 230, 40, Green, openA: true);
            Box(m, new Vector3(inlet.X - 150, inlet.Y + 115, inlet.Z - 150), new Vector3(inlet.X + 150, inlet.Y + 200, inlet.Z + 150), GreenDark);
            Beam(m, head, mouth + Y * 60, Z, 200, 200, 0, Green, openA: true, openB: true);
            Beam(m, mouth + Y * 60, mouth - Y * 30, Z, 250, 250, 0, GreenDark);
            // the muck coming out of the spout
            Orb(m, mouth - Y * 80, 70, MuckWet, 5, 2, 1.3f);
            // the motor (west of the inlet, on its axis) and its gearbox
            var motor = inlet - along * 160;
            Box(m, motor + new Vector3(-150, -130, -140), motor + new Vector3(10, 150, 140), Green);
            Lathe(m, motor + new Vector3(-150, 0, 0), -X, new[] { (0f, 0f), (115f, 0f), (115f, 330f), (95f, 360f), (0f, 360f) }, 6, Iron);
            // its hangers: a strut from the east leg's south-east column out under the conveyor, a tie from higher up to its far end
            Rod(m, new Vector3(ColEo, 2300, ColS + 90), Vector3.Lerp(inlet, head, 0.62f) - Y * 110, 26, GreenDark, 4);
            Rod(m, new Vector3(ColEo, 3250, ColS + 90), head + Y * 110, 16, GreenDark, 4);
        }

        // ---- the grow floor's head, behind the buckets
        private static void HeadBack(CarMesh m)
        {
            foreach (var leg in LegXs) Collar(m, leg, P.Base, P.CollarTop, front: false);
            Mark(m, "collars");
            // the north columns: the outer ones up to the top, the inner ones to the girder
            IColumn(m, ColWo, ColN, P.CollarTop + 60, TopBeamY - 60, Green);
            IColumn(m, ColWi, ColN, P.CollarTop + 60, GirderY - 90, Green);
            IColumn(m, ColEi, ColN, P.CollarTop + 60, GirderY - 90, Green);
            IColumn(m, ColEo, ColN, P.CollarTop + 60, TopBeamY - 60, Green);
            Mark(m, "columns");
            foreach (var leg in LegXs)
            {
                Bracing(m, leg, Face4.North, P.CollarTop, GirderY - 90, 2, false);
                Guide(m, leg, P.CollarTop + 60, GirderY - 90, south: false);
            }
            Bracing(m, P.Xw, Face4.West, P.CollarTop, TopBeamY - 60, 3, true);
            Bracing(m, P.Xe, Face4.West, P.CollarTop, GirderY - 90, 2, false);
            Mark(m, "bracing+guides");
            // the north girder, the top beam, the sprockets and their bearings, the chain
            Beam(m, new Vector3(P.Xw - P.TrunkX - 40, GirderY, GirderN), new Vector3(P.Xe + P.TrunkX + 40, GirderY, GirderN), Y, 180, 90, 0, Green);
            Beam(m, new Vector3(P.Xw - P.TrunkX, TopBeamY, GirderN), new Vector3(P.Xe + P.TrunkX, TopBeamY, GirderN), Y, 120, 80, 0, Green);
            Mark(m, "girders");
            var wz = P.Zc - P.ChainZ;
            foreach (var x in new[] { P.WheelW, P.WheelE })
            {
                Wheel(m, new Vector3(x, P.HeadWheelY, wz), Z, SprocketR, 70, 4, Red, Red, IronDark, 12, x == P.WheelW ? 0 : 0.5f);
                Bearing(m, x, P.HeadWheelY, BearN, wz);
            }
            Mark(m, "wheels+bearings");
            Chain(m, HeadChain(wz));
            Mark(m, "chain");
            // the tripper's north bar on its bracket from the top beam
            Beam(m, new Vector3(P.TripX0 - 80, 4010, wz + 40), new Vector3(P.TripX1 + 80, 4110, wz + 40), Y, 46, 36, 0, RailPaint);
            foreach (var x in TripperHangers)
                Rod(m, new Vector3(x, TripperBarY(x) + 24, wz + 40), new Vector3(x, TopBeamY - 60, GirderN), 18, GreenDark, 4, caps: false);
            Mark(m, "tripper");
            Hopper(m, front: false);
            Mark(m, "hopper");
            Rail(m, sign: false);
            Mark(m, "rail");
        }

        // ---- the grow floor's head, in front of the buckets
        private static void HeadFront(CarMesh m)
        {
            foreach (var leg in LegXs) Collar(m, leg, P.Base, P.CollarTop, front: true, plain: true);
            Mark(m, "collars");
            IColumn(m, ColWo, ColS, P.CollarTop + 60, TopBeamY - 60, Green);
            IColumn(m, ColWi, ColS, P.CollarTop + 60, GirderY - 90, Green);
            IColumn(m, ColEi, ColS, P.CollarTop + 60, GirderY - 90, Green);
            IColumn(m, ColEo, ColS, P.CollarTop + 60, TopBeamY - 60, Green);
            Mark(m, "columns");
            foreach (var leg in LegXs)
            {
                Bracing(m, leg, Face4.South, P.CollarTop, GirderY - 90, 2, true);
                Guide(m, leg, P.CollarTop + 60, GirderY - 90, south: true);
            }
            Bracing(m, P.Xe, Face4.East, P.CollarTop, TopBeamY - 60, 2, false);
            Mark(m, "bracing+guides");
            // the south girder; the top's cross beams over the outer columns
            Beam(m, new Vector3(P.Xw - P.TrunkX - 40, GirderY, GirderS), new Vector3(P.Xe + P.TrunkX + 40, GirderY, GirderS), Y, 180, 90, 0, Green);
            foreach (var x in new[] { ColWo, ColEo })
                Beam(m, new Vector3(x, TopBeamY, GirderN - 40), new Vector3(x, TopBeamY, GirderS + 40), Y, 120, 100, 0, Green);
            Mark(m, "girders");
            var wz = P.Zc + P.ChainZ;
            foreach (var x in new[] { P.WheelW, P.WheelE })
            {
                Wheel(m, new Vector3(x, P.HeadWheelY, wz), Z, SprocketR, 70, 4, Red, Red, IronDark, 12, x == P.WheelW ? 0 : 0.5f);
                Bearing(m, x, P.HeadWheelY, BearS, wz);
            }
            Mark(m, "wheels+bearings");
            Chain(m, HeadChain(wz));
            Mark(m, "chain");
            // the tripper's south bar
            Beam(m, new Vector3(P.TripX0 - 80, 4010, wz - 40), new Vector3(P.TripX1 + 80, 4110, wz - 40), Y, 46, 36, 0, RailPaint);
            foreach (var x in TripperHangers)
                Rod(m, new Vector3(x, TripperBarY(x) - 24, wz - 40), new Vector3(x, GirderY + 90, GirderS), 18, GreenDark, 4, caps: false);
            Mark(m, "tripper");
            Hopper(m, front: true);
            Mark(m, "hopper");
            Discharge(m);
            Mark(m, "discharge");
            // the drive on the east sprocket's south stub: the gearbox hung on it, the motor along it east, the torque arm down
            var g = new Vector3(P.WheelE, P.HeadWheelY, BearS + 170);
            Box(m, g + new Vector3(-150, -170, -80), g + new Vector3(150, 130, 80), Green);
            Lathe(m, g + new Vector3(150, -60, 0), X, new[] { (0f, 0f), (118f, 0f), (118f, 360f), (100f, 390f), (0f, 390f) }, 6, Iron);
            Box(m, g + new Vector3(250, 50, -55), g + new Vector3(370, 120, 55), IronDark);
            Beam(m, g + new Vector3(0, -170, 0), new Vector3(P.WheelE, GirderY + 90, GirderS + 20), Z, 50, 40, 0, GreenDark);
            Mark(m, "drive");
            RailReturn(m);
            Mark(m, "railreturn");
            // the lamp on the east leg's south-east column, facing the floor before the lift
            Lamp(m, new Vector3(ColEo + 40, 2900, ColS + 90), Vector3.Normalize(Z + X * 0.3f - Y * 0.25f));
            Mark(m, "lamp");
        }
    }
}

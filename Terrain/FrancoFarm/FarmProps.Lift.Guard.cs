using System.Numerics;
using LbaBodyStudio;
using P = LBAAssembler.Terrain.FrancoFarm.FarmProps.LiftPlan;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's guard rail, its sign and its lamp. The rail runs along the south of the lift's corner from the west wall (a toe
// board striped yellow and black under it, its posts and rails safety yellow); on the grow and owl floors it turns north at its east end
// to the plinth, on the ant floor the loading hopper stands where it ends. The sign hangs on it: MANURE LIFT, and in red, KEEP CLEAR. A
// caged bulkhead lamp on the lift lights the floor before it.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        private static readonly Finish RailPaint = new(6 * 16 + 5, 1.0f), SignBoard = new(6 * 16 + 8, 0.7f);
        private const float RailTop = FarmRoom.FloorY + 880, RailMid = FarmRoom.FloorY + 470, RailWest = 3110;

        // the rail along the south (the back body's: it is drawn before the buckets and the front, none of which ever covers it on the screen)
        private static void Rail(CarMesh m, bool sign)
        {
            float y0 = FarmRoom.FloorY, z = P.RailZ;
            var bays = 4;
            for (var k = 0; k <= bays; k++)
            {
                var x = RailWest + (P.RailEnd - RailWest) * k / bays;
                Box(m, new Vector3(x - 30, y0, z - 30), new Vector3(x + 30, RailTop + 30, z + 30), RailPaint);
                // a black band at the post's foot
                Lit(m, 3 * 16 + 1, Z, new Vector3(x - 30, y0, z + 32), new Vector3(x + 30, y0, z + 32), new Vector3(x + 30, y0 + 140, z + 32), new Vector3(x - 30, y0 + 140, z + 32));
            }
            Beam(m, new Vector3(RailWest - 40, RailTop, z), new Vector3(P.RailEnd + 40, RailTop, z), Y, 60, 60, 0, RailPaint);
            Beam(m, new Vector3(RailWest, RailMid, z), new Vector3(P.RailEnd, RailMid, z), Y, 50, 40, 0, RailPaint);
            // the toe board, striped
            Box(m, new Vector3(RailWest, y0, z + 10), new Vector3(P.RailEnd, y0 + 130, z + 30), RailPaint);
            Hazard(m, new Vector3(RailWest + 30, y0 + 5, z + 30), X, P.RailEnd - RailWest - 60, Y, 120, 15, Z);
            if (sign) Sign(m, new Vector3(4835 - 470, 0, z + 34));
        }

        // the rail's return north from its east end to the plinth (the grow and owl floors' fronts': it would be covered by the collar's
        // foot on the screen if it were drawn before it)
        private static void RailReturn(CarMesh m)
        {
            float y0 = FarmRoom.FloorY, x = P.RailEnd, z0 = P.PlinthFront + 60, z1 = P.RailZ;
            Box(m, new Vector3(x - 30, y0, z0 - 30), new Vector3(x + 30, RailTop + 30, z0 + 30), RailPaint);
            Box(m, new Vector3(x - 30, y0, z1 - 30), new Vector3(x + 30, RailTop + 30, z1 + 30), RailPaint);
            Beam(m, new Vector3(x, RailTop, z0 - 30), new Vector3(x, RailTop, z1 + 30), Y, 60, 60, 0, RailPaint);
            Beam(m, new Vector3(x, RailMid, z0), new Vector3(x, RailMid, z1), Y, 50, 40, 0, RailPaint);
            Hazard(m, new Vector3(x + 30, y0 + 5, z1 - 30), -Z, z1 - z0 - 60, Y, 120, 5, X);
        }

        // the sign: a board hung on the rail (its west end at `at`'s x, its face at `at`'s z) between the top and the middle rails
        private static void Sign(CarMesh m, Vector3 at)
        {
            float x0 = at.X, x1 = at.X + 940, y0 = RailMid + 30, y1 = RailTop - 40, z = at.Z;
            Box(m, new Vector3(x0, y0, z - 20), new Vector3(x1, y1, z), SignBoard);
            // its edge band, and the two lines
            Hazard(m, new Vector3(x0 + 20, y0 + 14, z), X, x1 - x0 - 40, Y, 36, 12, Z);
            Text(m, "MANURE LIFT", new Vector3((x0 + x1) / 2, y1 - 95, z + 3), X, -Y, 19, Z, Ink);
            Text(m, "KEEP CLEAR", new Vector3((x0 + x1) / 2, y0 + 130, z + 3), X, -Y, 19, Z, InkRed);
            // the clips over the top rail
            foreach (var x in new[] { x0 + 120, x1 - 120 }) Box(m, new Vector3(x - 25, y1, z - 60), new Vector3(x + 25, RailTop + 36, z + 6), IronDark);
        }

        // a caged bulkhead lamp on a face (its back plate on the face at `at`, out along `normal`), glowing
        private static void Lamp(CarMesh m, Vector3 at, Vector3 normal)
        {
            Lathe(m, at, normal, new[] { (0f, 0f), (95f, 0f), (95f, 34f), (0f, 34f) }, 6, Iron);
            Lathe(m, at + normal * 34, normal, new[] { (66f, 0f), (70f, 60f), (50f, 120f), (0f, 140f) }, 6, new Finish(GlowCore, 0));
            var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(normal, u);
            foreach (var a in new[] { 0.6f, 3.7f })
            {
                var o = (u * MathF.Cos(a) + v * MathF.Sin(a)) * 82;
                Rod(m, at + normal * 30 + o, at + normal * 150 + o * 0.45f, 9, IronDark, 4, caps: false);
            }
        }
    }
}

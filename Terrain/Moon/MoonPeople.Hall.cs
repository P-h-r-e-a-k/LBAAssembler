using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// The airlocks' and the hall's: the X door's keeper, the suit fitter, the courier; the cook, the two at cards, the messenger, the suit
// tailor, the laundry hand (MoonPeople).
internal static partial class MoonPeople
{
    // clothes: an apron, tied at the back, from the chest down (a Franco's front: half round, 133 out)
    private static void Apron(MoonRig r, Finish f, float low = 280, float high = 800)
    {
        const int n = 8;
        Vector3[] Ring(float y, float radius, float half) => Enumerable.Range(0, n + 1).Select(k => { var a = (-half + 2 * half * k / n) * MathF.PI / 180; return V(radius * MathF.Sin(a), y, radius * MathF.Cos(a)); }).ToArray();
        // (its bib on the chest, its skirt on the hips: each goes with what it hangs on)
        r.Dress(r.Chest, m =>
        {
            ModelKit.Loft(m, new[] { Ring(high, 140, 34), Ring(high - 90, 146, 40), Ring(600, 148, 62), Ring(505, 150, 84) }, false, (_, _) => f, towards: _ => V(0, 650, 900));
            foreach (var s in new[] { -1f, 1f }) Tube(m, 7, f, 4, Curve(2, V(s * 76, high - 4, 116), V(s * 92, 900, 104), V(s * 96, 950, 20), V(s * 70, 940, -96)));
        });
        r.Dress(r.Hips, m =>
        {
            ModelKit.Loft(m, new[] { Ring(515, 150, 86), Ring(430, 156, 84), Ring((low + 430) / 2, 164, 80), Ring(low, 172, 78) }, false, (i, k) => f, towards: _ => V(0, 400, 900));
            // (a pocket, the tapes and their bow behind)
            var pocket = Ring(420, 160, 30); var foot = Ring(340, 168, 30);
            for (var k = 2; k < 6; k++) HotelKit.Face(m, new Finish(f.Colour - 3, f.Light), V(0, 0, 1), pocket[k], pocket[k + 1], foot[k + 1], foot[k]);
            foreach (var s in new[] { -1f, 1f }) Tube(m, 7, f, 4, V(s * 148, 505, 10), V(s * 118, 505, -96), V(0, 503, -142));
            foreach (var s in new[] { -1f, 1f }) Tube(m, 7, f, 4, Curve(2, V(0, 503, -142), V(s * 46, 528, -150), V(s * 52, 488, -152), V(0, 503, -142), V(s * 26, 420, -150)));
        });
    }

    private static MoonPose Still(MoonRig r, CharacterAnim stand, int[] props) => new MoonPose(r, stand.Keys[0]).Rest(props);

    // ---- 14: the X airlock's keeper, working the door's pressure by hand: a hand pump, its T handle up and down, a dial. Once HAL is
    // mended he leans on it and watches the dial go by itself.
    private static void MakeKeeper(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the airlock's keeper");
        var stand = c.Anim(FrancoStand, r);
        const float at = 400;
        r.Dress(0, m =>
        {
            // the pump: a bolted foot, a barrel with ribs, a gland; a pipe from it down into the floor, the dial on its stalk
            HotelKit.BevelBox(m, V(0, 22, at), V(330, 44, 260), 10, Steel);
            foreach (var x in new[] { -138f, 138f }) foreach (var z in new[] { -102f, 102f }) Round(m, V(x, 50, at + z), Y, 13, 14, Chrome, null, 6);
            HotelKit.Turned(m, V(0, 44, at), new[] { (112f, 0f), (112f, 22f), (92f, 34f), (92f, 96f), (100f, 104f), (100f, 124f), (92f, 132f), (92f, 250f), (100f, 258f), (100f, 278f), (92f, 286f), (92f, 338f), (106f, 346f), (106f, 372f), (46f, 384f), (40f, 412f), (22f, 412f), (0f, 412f) }, 14, Orange);
            Tube(m, 27, Chrome, 8, Curve(3, V(-84, 110, at), V(-170, 112, at), V(-206, 90, at + 10), V(-210, 0, at + 12)));
            Tube(m, 15, Chrome, 6, Curve(2, V(-66, 330, at + 20), V(-150, 350, at + 24), V(-176, 430, at + 24), V(-176, 520, at + 24)));
            Dial(m, V(-176, 590, at + 30), Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)), 74);
        });
        var handle = r.Prop(0, V(0, 640, at), m =>
        {
            Tube(m, 17, Chrome, 8, V(0, 420, at), V(0, 690, at));
            Tube(m, 21, Black, 8, V(-190, 700, at), V(190, 700, at));
            Round(m, V(0, 700, at), Z, 32, 52, Steel, null, 8);
        });
        var needle = r.Prop(0, V(-176, 590, at + 30), m => Needle(m, V(-176, 590, at + 30), Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)), 74));
        var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
        MoonPose Pump(double t)
        {
            // (two strokes, then a look at the dial)
            var down = t < 0.36 ? Bump(t, 0, 0.36) : t < 0.72 ? Bump(t, 0.36, 0.72) : 0;
            var look = Hold(t, 0.72, 0.8, 0.94, 1);
            var y = 850 - 210 * down;
            var p = Still(r, stand, props).Shift(handle, 0, y - 700, 0).Set(needle, 0, 0, 0);
            p.Add(r.Hips, 5 + 17 * down, 0, 0).Lift(-16 * down).Add(r.Head, -6 * down + 9 * look, -26 * look, 0);
            foreach (var side in new[] { 0, 1 }) p.Leg(side, V((side == 0 ? 1 : -1) * 0.18f, -1, 0.1f + 0.25f * down), V(0, -1, -0.1f - 0.25f * down));
            p.BothArms(V(130, y + 8, at - 6), V(0, -0.25f, 1), V(0, -1, -0.25f), V(1, -0.35f, -0.2f));
            // (the needle climbs with each stroke and sinks back)
            p.Upright(needle, Turned(Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)), -58 + 70 * down + 26 * look), Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)));
            return p;
        }
        MoonPose Lean(double t)
        {
            var nod = Bump(t, 0.1, 0.35); var look = Hold(t, 0.45, 0.55, 0.85, 0.97);
            var p = Still(r, stand, props).Shift(handle, 0, 90, 0);
            p.Add(r.Hips, 7, 0, 5).Add(r.Chest, 1.5 * S(t * 2), 0, -3).Add(r.Head, 6 * nod, 32 * look - 10, 4);
            p.Arm(0, V(120, 798, at - 4), V(0, -0.25f, 1), V(0, -1, -0.25f), V(1, -0.35f, -0.2f));
            p.Arm(1, V(-150, 470, 90), V(0.5f, -0.75f, 0.2f), V(0, 0, 1), V(-1, 0.1f, -0.4f));   // (a hand on his hip)
            p.Upright(needle, Turned(Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)), 24 + 5 * S(t * 3)), Vector3.Normalize(V(-0.62f, 0.12f, 0.78f)));
            return p;
        }
        c.Add(Keeper, "the airlock's keeper and his hand pump", r, new short[] { -230, 0, -170, 230, 1300, 560 }, default,
            Cycle(Anim(Keeper, 0), "pumping", 20, 170, Pump), Cycle(Anim(Keeper, 1), "leaning on the pump", 14, 420, Lean));
    }
    // a round dial of radius r at `at`, facing `n`: a rim, a white face, its marks, a red end; the needle apart (it moves)
    private static void Dial(CarMesh m, Vector3 at, Vector3 n, float r)
    {
        var u = Vector3.Normalize(Vector3.Cross(Y, n)); var v = Vector3.Cross(n, u);
        HotelKit.Lathe(m, at, n, u, v, new[] { (0f, -34f), (r * 0.9f, -30f), (r, -14f), (r, 4f), (r * 0.9f, 10f), (r * 0.86f, 2f), (r * 0.86f, 2f), (0f, 2f) }, 14, k => k >= 6 ? new Finish(59, 0.35f) : Steel);
        for (var k = 0; k < 9; k++)
        {
            var a = (-120 + 30 * k) * MathF.PI / 180;
            Vector3 d = u * -MathF.Sin(a) + v * MathF.Cos(a), w = Vector3.Cross(n, d);
            Mark(m, k >= 7 ? InkRed : Ink, n, at + n * 4 + d * r * 0.8f + w * 4, at + n * 4 + d * r * 0.8f - w * 4, at + n * 4 + d * r * 0.62f - w * 4, at + n * 4 + d * r * 0.62f + w * 4);
        }
    }
    private static void Needle(CarMesh m, Vector3 at, Vector3 n, float r)
    {
        // (made pointing up out of the rest pose, facing +z: Upright turns it onto the dial)
        Mark(m, InkRed, Z, at + V(-6, -r * 0.18f, 8), at + V(6, -r * 0.18f, 8), at + V(2.5f, r * 0.76f, 8), at + V(-2.5f, r * 0.76f, 8));
        Round(m, at + V(0, 0, 8), Z, 9, 8, Black, null, 6);
    }
    // up on a dial facing `n`, turned `degrees` clockwise as one reads it
    private static Vector3 Turned(Vector3 n, float degrees)
    {
        var u = Vector3.Normalize(Vector3.Cross(Y, n)); var v = Vector3.Cross(n, u); var a = degrees * MathF.PI / 180;
        return v * MathF.Cos(a) + u * MathF.Sin(a);
    }

    // ---- 15: the suit fitter, by the stand with a suit on it (MoonBaseProps.SuitStand, two steps before him): his ear to its neck ring
    // for hissing, a hand down its sleeve, a nod; later he only stands and wrings his hands over it
    public const float SuitAt = 560;
    private static void MakeFitter(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the suit fitter");
        var stand = c.Anim(FrancoStand, r);
        var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
        // his tape measure round his neck, its ends hanging, and a pin cushion on his arm
        r.Dress(r.Chest, m =>
        {
            foreach (var s in new[] { -1f, 1f })
                ModelKit.Loft(m, new[] { (985f, 40f, 0.05f), (965f, 104f, 0.35f), (900f, 146f, 0.42f), (760f, 152f, 0.44f), (s > 0 ? 610f : 660f, 154f, 0.45f) }.Select(q => new[] { V(s * (q.Item2 * q.Item3 * 1.7f - 14), q.Item1, MathF.Max(8, q.Item2 * 0.94f)), V(s * (q.Item2 * q.Item3 * 1.7f + 14), q.Item1, MathF.Max(8, q.Item2 * 0.94f) - 5) }).ToArray(),
                    false, (_, _) => new Finish(106, 0.35f), towards: _ => V(0, 800, 2000));
        });
        r.Dress(r.Arms[0].Upper, m => HotelKit.Cushion(m, V(268, 846, 0), V(44, 34, 44), 2.2f, Red, 8, 4));
        // (his listening cup: a tin cone he holds to the suit's seals)
        r.Dress(r.Arms[0].Hand, m =>
        {
            var p = r.Middle(r.Arms[0].Hand);
            HotelKit.Lathe(m, p + V(0, -34, 26), -Y, X, Z, new[] { (16f, -30f), (18f, 0f), (44f, 62f), (48f, 66f), (40f, 66f), (12f, 6f) }, 9, _ => Brass);
        });
        MoonPose Check(double t)
        {
            // 0-0.45 the ear to it, the cone at the neck; 0.45-0.8 the hand down the sleeve; then up, a nod
            var ear = Hold(t, 0.02, 0.12, 0.38, 0.48); var sleeve = Hold(t, 0.44, 0.54, 0.76, 0.86); var run = Ramp(t, 0.5, 0.76); var nod = Bump(t, 0.86, 0.94) + Bump(t, 0.92, 1);
            var p = Still(r, stand, props).Add(r.Hips, 4 + 13 * ear + 9 * sleeve, 0, 0).Add(r.Chest, 0, 10 * ear, -9 * ear).Add(r.Head, 2 + 8 * sleeve * run + 9 * nod, -42 * ear, -10 * ear);
            Vector3 idle = V(150, 640, 230), neck = V(70, 985, 415), top = V(150, 880, 400), low = V(190, 560, 380);
            var grip = idle + (neck - idle) * ear + (Mix(top, low, run) - idle) * sleeve;
            p.Arm(0, grip, Vector3.Normalize(V(-0.2f, -0.1f - 0.4f * (1 - ear), 1)), V(0, -1, 0));
            p.Arm(1, Mix(V(-140, 620, 220), V(-90, 760, 390), MathF.Max(ear, sleeve)), Vector3.Normalize(V(0.2f, 0.1f, 1)), V(0, -1, 0));
            return p;
        }
        MoonPose Fret(double t)
        {
            var p = Still(r, stand, props).Add(r.Hips, 3, 5 * S(t), 0).Add(r.Head, 5 + 3 * S(t * 3), 20 * S(t), 5 * S(t * 2));
            // (his hands turning over each other at his chest)
            float a = (float)(t * Math.Tau * 4);
            p.Arm(0, V(34 + 10 * MathF.Cos(a), 640 + 16 * MathF.Sin(a), 235 + 14 * MathF.Cos(a)), Vector3.Normalize(V(-1, -0.1f, 0.4f)), V(0, -1, 0));
            p.Arm(1, V(-34 - 10 * MathF.Cos(a), 640 - 16 * MathF.Sin(a), 235 - 14 * MathF.Cos(a)), Vector3.Normalize(V(1, -0.1f, 0.4f)), V(0, -1, 0));
            return p;
        }
        c.Add(Fitter, "the suit fitter", r, Square(220, 1300), default, Cycle(Anim(Fitter, 0), "listening to a suit's seals", 26, 270, Check), Cycle(Anim(Fitter, 1), "wringing his hands", 32, 150, Fret));
    }

    // ---- 16: the courier (the Esmer in orange, his paper put away), a parcel in his arms: he looks to the door, hitches the parcel up,
    // taps a foot. Later another parcel, one going back.
    private static void MakeCourier(Cast c)
    {
        foreach (var back in new[] { false, true })
        {
            var r = c.Rig(MoonRig.OrangeEsmer, "the courier");
            var stand = c.Anim(EsmerStand, r);
            var props = new[] { 19, 20, 21, 22, 23, 24, 25, 26, 27 };
            // a satchel's strap across him, the satchel on his hip
            r.Dress(r.Chest, m => Satchel(m, 128, 1010, 0.62f));
            var parcel = r.Prop(r.Chest, V(0, 700, 250), m => Put(m, V(0, 640, 265), () =>
            {
                if (back) Parcel(m, 250, 150, 190, new Finish(196, 0.6f), 74, true);
                else Parcel(m, 290, 200, 220, new Finish(35, 0.6f), 23, false);
            }));
            MoonPose Wait(double t)
            {
                var hitch = Bump(t, 0.55, 0.66); var look = Hold(t, 0.1, 0.2, 0.42, 0.52); var tap = t > 0.68 && t < 0.98 ? Math.Abs(S((t - 0.68) / 0.3 * 2)) : 0;
                var p = Still(r, stand, props).Add(r.Hips, 0, 0, 2 * S(t)).Add(r.Chest, -3 + 1.5 * S(t * 2), 0, 0).Add(r.Head, 4 - 6 * look + 6 * hitch, 38 * look - 8, 0).Shift(parcel, 0, 34 * hitch, 0);
                p.Add(r.Legs[0].Foot, -22 * tap, 0, 0);
                var lift = p.Where(r.Chest, V(0, 640, 265)) + V(0, 34 * hitch, 0);
                var half = back ? 118f : 138f;
                foreach (var side in new[] { 0, 1 }) { var s = side == 0 ? 1f : -1f; p.Arm(side, lift + V(s * half, 8, -26), Vector3.Normalize(V(-s * 0.35f, 0.05f, 1)), V(0, 1, 0), V(s, -0.7f, -0.5f)); }
                return p;
            }
            if (back) c.Again(CourierBack, "the courier with the parcel going back", r, Square(220, 1390), default);
            else c.Add(Courier, "the courier with a parcel", r, Square(220, 1390), default, Cycle(Anim(Courier, 0), "waiting with a parcel", 28, 260, Wait));
        }
    }
    // a strap over the +x shoulder down to a satchel on the other hip: the body `r` round, its shoulder `top` high
    private static void Satchel(CarMesh m, float r, float top, float flat = 1)
    {
        var bag = V(-r - 34, top - 560, 10);
        foreach (var front in new[] { 1f, -1f })
        {
            var path = Curve(3, V(r * 0.62f, top - 6, 0), V(r * 0.5f, top - 60, front * r * flat * 0.86f), V(-r * 0.2f, top - 240, front * (r * flat + 10)), V(-r * 0.86f, top - 400, front * r * flat * 0.66f), bag + V(6, 90, 0));
            ModelKit.Tube(m, path, _ => 9, 4, _ => Leather, across: _ => (6f, 20f));
        }
        HotelKit.BevelBox(m, bag, V(70, 190, 230), 14, Leather);
        // (its flap, a brass buckle)
        HotelKit.HardBox(m, bag + V(-38, 36, 0), V(12, 118, 236), new Finish(20, 0.75f), bottom: true);
        HotelKit.HardBox(m, bag + V(-46, -22, 0), V(10, 30, 40), Brass, bottom: true);
    }

    // ---- 17: the cook, in an apron and a tall white hat, behind the mess's field cooker (MoonBaseProps.CookerCold/Hot, before him): a
    // ladle in the pot -- prodding a stew that won't warm, or stirring one that has
    public const float CookerAt = 590, PotRim = 760;
    private static void MakeCook(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the cook");
        var stand = c.Anim(FrancoStand, r);
        var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
        Apron(r, Linen);
        r.Dress(r.Head, m =>
        {
            // the hat: a band, and the pleats puffed over it
            HotelKit.Turned(m, V(0, 1286, 0), new[] { (112f, 0f), (116f, 6f), (116f, 92f), (110f, 98f) }, 14, White);
            var rows = new[] { (108f, 96f, 0f), (150f, 150f, 12f), (164f, 212f, 14f), (140f, 262f, 10f), (74f, 286f, 4f) };
            const int n = 16;
            var rings = rows.Select(q => Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; var w = q.Item1 + ((k & 1) == 0 ? q.Item3 : -q.Item3); return V(w * MathF.Cos(a), 1286 + q.Item2, w * MathF.Sin(a)); }).ToArray()).ToArray();
            ModelKit.Loft(m, rings, true, (_, _) => White);
            ModelKit.Lid(m, rings[^1], Y, White);
        });
        var ladle = r.Prop(r.Arms[0].Hand, r.Middle(r.Arms[0].Hand), m =>
        {
            // (at rest it hangs down from his hand: the shaft, the hook at its top, the bowl)
            var p = r.Middle(r.Arms[0].Hand);
            Tube(m, 10, Chrome, 6, Curve(2, p + V(0, 96, 26), p + V(0, 128, 8), p + V(0, 100, -6), p + V(0, 60, 0), p + V(0, -330, 0)));
            HotelKit.Lathe(m, p + V(0, -386, 0), Y, X, Z, new[] { (0f, 0f), (34f, 8f), (52f, 34f), (54f, 62f), (46f, 60f), (28f, 24f), (0f, 14f) }, 9, _ => Chrome);
        });
        MoonPose At(Vector3 bowl, double t, float nod, float yaw, float lean)
        {
            var p = Still(r, stand, props).Add(r.Hips, lean, 0, 0).Add(r.Chest, 0, 6 * S(t), 0).Add(r.Head, 10 + nod, yaw, 0);
            // the ladle: from the hand to the bowl's place, the hand over the pot
            var grip = V(118, 1000, 400) + V((bowl.X) * 0.3f, (bowl.Y - PotRim) * 0.6f, (bowl.Z - CookerAt) * 0.3f);
            var down = Vector3.Normalize(bowl - grip);
            p.Arm(0, grip, Vector3.Normalize(V(-0.5f, -0.3f, 1)), V(0, -1, 0), V(1, -0.2f, -0.3f));
            p.Upright(ladle, -down, V(0, 0.2f, 1));
            return p;
        }
        MoonPose Cold(double t)
        {
            // (a prod, a prod, the ladle lifted and let drip; his head shaken over it)
            var prod = Bump(t, 0.02, 0.2) + Bump(t, 0.2, 0.38); var lift = Hold(t, 0.4, 0.52, 0.7, 0.8); var shake = t > 0.55 && t < 0.85 ? S((t - 0.55) / 0.3 * 2) : 0;
            var p = At(V(30, PotRim - 60 - 50 * prod + 200 * lift, CookerAt - 20), t, 6 * prod - 4 * lift, 16 * shake, 3 + 4 * prod);
            p.Arm(1, V(-155, 480, 100), V(0.5f, -0.75f, 0.2f), V(0, 0, 1), V(-1, 0.1f, -0.4f));
            return p;
        }
        MoonPose Hot(double t)
        {
            var a = (float)(t * Math.Tau * 3); var sniff = Hold(t, 0.62, 0.7, 0.84, 0.94);
            var p = At(V(70 * MathF.Cos(a), PotRim - 80, CookerAt + 60 * MathF.Sin(a)), t, -10 * sniff, 0, 4 + 7 * sniff);
            // (the other hand on the pot's handle)
            p.Arm(1, V(-215, 700, 440), Vector3.Normalize(V(0.1f, -0.35f, 1)), V(0, -1, 0), V(-1, -0.3f, -0.4f));
            return p;
        }
        c.Add(Cook, "the cook", r, Square(210, 1560), default, Cycle(Anim(Cook, 0), "prodding a cold stew", 24, 200, Cold), Cycle(Anim(Cook, 1), "stirring", 36, 110, Hot));
    }

    // ---- 18, 19: two at cards at the mess's table, on its real chairs: the grey one across the back, the one in the bowler hat at the side.
    // A fan of cards in the -x hand; the other plays one, flat, onto the table. Won: the grey one's arms go up; the other holds out his palm.
    private const float ChairSeat = 440, TableTop = 614;
    private static void Fan(CarMesh m, Vector3 p, int seed)
    {
        // five cards, held at their foot, their faces to him (-z), their backs (dark red, a pale edge) to the room
        for (var k = 0; k < 5; k++)
        {
            var a = (-34 + 17 * k) * MathF.PI / 180;
            Vector3 up = V(MathF.Sin(a), MathF.Cos(a), 0), side = V(MathF.Cos(a), -MathF.Sin(a), 0), o = p + V(0, -10, 40 + 3 * k);
            Vector3 Q(float x, float y, float z) => o + side * x + up * y + V(0, 0, z);
            HotelKit.Unlit(m, 61, Z, Q(-34, 20, 0), Q(34, 20, 0), Q(34, 122, 0), Q(-34, 122, 0));
            HotelKit.Unlit(m, 67, Z, Q(-27, 28, 1.5f), Q(27, 28, 1.5f), Q(27, 114, 1.5f), Q(-27, 114, 1.5f));
            HotelKit.Unlit(m, 62, -Z, Q(-34, 20, -1), Q(34, 20, -1), Q(34, 122, -1), Q(-34, 122, -1));
            HotelKit.Unlit(m, ((k + seed) & 1) == 0 ? InkRed : Ink, -Z, Q(-10, 60, -2), Q(0, 46, -2), Q(10, 60, -2), Q(0, 76, -2));
        }
    }
    private static void MakePlayers(Cast c)
    {
        foreach (var north in new[] { true, false })
        {
            var r = c.Rig(north ? MoonRig.GreyFranco : MoonRig.DissidentFranco, north ? "the card player across the table" : "the card player at its side");
            var stand = c.Anim(FrancoStand, r);
            var props = north ? new[] { 20, 21, 22, 23, 24, 26, 27 } : new[] { 20, 21, 22, 23, 24, 25, 26, 27, 28 };
            var fan = r.Prop(r.Arms[1].Hand, r.Middle(r.Arms[1].Hand), m => Fan(m, r.Middle(r.Arms[1].Hand), north ? 0 : 1));
            var card = r.Prop(r.Arms[0].Hand, r.Middle(r.Arms[0].Hand), m =>
            {
                var p = r.Middle(r.Arms[0].Hand) + V(0, -60, 0);
                m.Light = 0.3f; m.Box(0, p, V(68, 100, 5), 61);
                HotelKit.Unlit(m, 67, Z, p + V(-26, -42, 4), p + V(26, -42, 4), p + V(26, 42, 4), p + V(-26, 42, 4));
            });
            if (north) r.Dress(r.Chest, m => ModelKit.Tube(m, Curve(3, V(-124, 940, 40), V(-60, 902, 122), V(0, 892, 138), V(60, 902, 122), V(124, 940, 40), V(110, 950, -70), V(0, 948, -124), V(-110, 950, -70), V(-124, 940, 40)), 24, 6, Rust));   // (a scarf)
            // `play` 0-1: the free hand from the fan to the table; `down` pressed on it
            MoonPose Hand(double t, float play, float slap, float look)
            {
                var p = Still(r, stand, props);
                SitFranco(p, ChairSeat, 10 * S(t), -10 * S(t));
                p.Add(r.Hips, 4 + 9 * play, 0, 0).Add(r.Chest, 1.5 * S(t * 2), -8 * play, 0).Add(r.Head, 12 - 14 * look, 14 * look, 0);
                var up = ChairSeat - 246;
                p.Arm(1, V(-104, 640 + up, 262), Vector3.Normalize(V(0.35f, 0.25f, 1)), V(0, 1, 0), V(-1, -0.6f, -0.2f));
                // (the fan stands up out of his fist, leaned back to his eyes)
                p.Upright(fan, Vector3.Normalize(V(-0.12f, 1, 0.22f)), Vector3.Normalize(V(-0.1f, -0.22f, 1)));
                Vector3 rest = V(20, 650 + up, 290), table = V(112, TableTop + 26 + 120 * slap, 395);
                p.Arm(0, Mix(rest, table, play), Vector3.Normalize(Mix(V(-0.5f, 0.2f, 1), V(-0.1f, -0.35f + 0.9f * slap, 1), play)), V(0, -1, 0), V(1, -0.5f, -0.3f));
                // (the card he plays: gone from the hand once it lies: turned edge on into his palm)
                p.Set(card, 0, 0, 0);
                return p;
            }
            // the plays: every six seconds or so one of his own, their times apart
            CharacterAnim Play(int which, string name, double off, bool snap) => Cycle(which, name, 36, 180, t0 =>
            {
                var t = t0 + off; t -= Math.Floor(t);
                var play = Hold(t, 0.3, 0.44, 0.56, 0.68);
                var slap = snap ? Hold(t, 0.3, 0.42, 0.44, 0.47) : 0;
                return Hand(t0, play, slap, Hold(t, 0.72, 0.8, 0.92, 0.99));
            });
            MoonPose Cheer(double t)
            {
                var beat = MathF.Abs(S(t * 2));
                var p = Still(r, stand, props);
                SitFranco(p, ChairSeat + 40 * beat, 30 * S(t * 2), -30 * S(t * 2));
                p.Add(r.Hips, -5 + 4 * beat, 0, 4 * S(t)).Add(r.Head, -10, 10 * S(t), 0);
                var up = ChairSeat + 40 * beat - 246;
                p.Arm(0, V(250, 1290 + up + 50 * beat, 90), Vector3.Normalize(V(0.15f, 1, 0.1f)), V(0, 0, 1), V(1, 0, 0));
                p.Arm(1, V(-250, 1270 + up + 60 * (1 - beat), 90), Vector3.Normalize(V(-0.15f, 1, 0.1f)), V(0, 0, 1), V(-1, 0, 0));
                p.Upright(fan, Vector3.Normalize(V(-0.3f * S(t), 1, 0)), Z).Set(card, 0, 0, 0);
                return p;
            }
            MoonPose Palm(double t)
            {
                // (his hand out over the table, the fingers beckoning; a rap on the table now and then)
                var rap = t < 0.4 ? MathF.Abs(S(t / 0.4)) : 0; var curl = t >= 0.4 ? MathF.Abs(S((t - 0.4) / 0.6 * 1.5)) : 0;
                var p = Still(r, stand, props);
                SitFranco(p, ChairSeat, 8 * S(t), -8 * S(t));
                p.Add(r.Hips, 10, 0, 0).Add(r.Head, 2 + 6 * rap, -16 + 10 * S(t), 0);
                var up = ChairSeat - 246;
                p.Arm(1, V(-104, 620 + up, 262), Vector3.Normalize(V(0.35f, 0.25f, 1)), V(0, 1, 0), V(-1, -0.6f, -0.2f));
                p.Upright(fan, Vector3.Normalize(V(-0.12f, 1, 0.22f)), Vector3.Normalize(V(-0.1f, -0.22f, 1)));
                p.Arm(0, V(150, TableTop + 60 + 90 * (1 - rap) * (t < 0.4 ? 1 : 0) + 120 * (t >= 0.4 ? 1 : 0) * 1f, 410), Vector3.Normalize(V(0.1f, -0.1f + 0.7f * curl, 1)), V(0, 1, 0), V(1, -0.6f, -0.3f));
                p.Set(card, 180, 0, 0);
                return p;
            }
            var who = north ? PlayerNorth : PlayerWest;
            var win = north ? Cycle(Anim(who, 1), "cheering", 16, 120, Cheer) : Cycle(Anim(who, 1), "holding out his palm", 26, 130, Palm);
            c.Add(who, north ? "the card player across the table" : "the card player at its side", r, new short[] { -170, 0, -480, 170, 1450, 0 }, V(0, 0, -SeatBehind), Play(Anim(who, 0), "at cards", north ? 0 : 0.5, !north), win);
        }
    }

    // ---- 21: the messenger, a satchel and a rolled message: at a trot with it held up while HAL's tubes are down; strolling, his hands
    // behind him, when they are back
    private static void MakeMessenger(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the messenger");
        CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
        var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
        r.Dress(r.Chest, m => Satchel(m, 136, 965));
        // a messenger's cap: a round crown, a peak, a brass badge
        r.Dress(r.Head, m =>
        {
            HotelKit.Turned(m, V(0, 1262, -12), new[] { (128f, 0f), (134f, 10f), (134f, 42f), (140f, 50f), (138f, 86f), (112f, 104f), (0f, 112f) }, 14, Rust);
            ModelKit.Plate(m, Curve(3, V(-108, 0, 0), V(-84, 78, 0), V(0, 112, 0), V(84, 78, 0), V(108, 0, 0)).Select(p => new Vector2(-p.X, p.Y)).ToArray(), V(0, 1270, 74), -X, V(0, -0.22f, 0.975f), -7, 7, 3, Black, Black);
            Round(m, V(0, 1296, 124), Z, 22, 12, Brass, null, 8);
        });
        var scroll = r.Prop(r.Arms[0].Hand, r.Middle(r.Arms[0].Hand), m =>
        {
            var p = r.Middle(r.Arms[0].Hand);
            Round(m, p, Y, 27, 270, Paper, new Finish(40, 0.35f), 9, 0.2f);
            Round(m, p + V(0, -14, 0), Y, 31, 24, Red, null, 9, 0.1f);
        });
        CharacterAnim Trot = Walk(Anim(Messenger, 1), "trotting with a message", r, walk, 0.72, 0, 120, (p, t, _) =>
        {
            p.Rest(props.Where(b => b != scroll)).Add(r.Hips, 7, 0, 0).Add(r.Head, -8, 0, 0);
            p.Arm(0, V(215, 1080 + 26 * C(t * 2), 250), Vector3.Normalize(V(-0.15f, 0.8f, 0.6f)), V(0, 0, 1), V(1, -0.5f, -0.1f));
            p.Upright(scroll, Vector3.Normalize(V(0.25f, 1, 0.35f)), Z);
        });
        CharacterAnim Stroll = Walk(Anim(Messenger, 2), "strolling, his hands behind him", r, walk, 1.5, 0, 120, (p, t, _) =>
        {
            p.Rest(props.Where(b => b != scroll)).Add(r.Hips, -3, 0, 0).Add(r.Head, 0, 16 * S(t), 0);
            Behind(p); p.Upright(scroll, Vector3.Normalize(V(1, 0.15f, 0)), -Z);
        });
        void Behind(MoonPose p)
        {
            p.Arm(0, V(60, 520, -190), Vector3.Normalize(V(-1, -0.3f, -0.1f)), -Z, V(1, 0, -0.35f));
            p.Arm(1, V(-60, 540, -205), Vector3.Normalize(V(1, -0.3f, -0.1f)), -Z, V(-1, 0, -0.35f));
        }
        // stopped: he looks at the roll, at whoever is in his way, his foot going
        MoonPose Wait(double t)
        {
            var look = Hold(t, 0.1, 0.2, 0.45, 0.55); var tap = Math.Abs(S(t * 4));
            var p = Still(r, stand, props).Add(r.Hips, 2, 0, 0).Add(r.Head, 12 * look - 4, -14 * look, 0).Add(r.Legs[0].Foot, -18 * tap, 0, 0);
            p.Arm(0, V(130, 760 + 60 * look, 300), Vector3.Normalize(V(-0.6f, 0.2f, 1)), V(0, -1, 0), V(1, -0.6f, -0.2f));
            p.Upright(scroll, Vector3.Normalize(V(-0.35f, 1, 0.1f)), Z);
            p.Arm(1, V(-150, 470, 90), V(0.5f, -0.75f, 0.2f), V(0, 0, 1), V(-1, 0.1f, -0.4f));
            return p;
        }
        MoonPose Pause(double t)
        {
            var p = Still(r, stand, props).Add(r.Hips, -3, 0, 0).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 0, 24 * S(t), 0);
            Behind(p); p.Upright(scroll, Vector3.Normalize(V(1, 0.15f, 0)), -Z);
            return p;
        }
        c.Add(Messenger, "the messenger", r, Square(230, 1370), default, Cycle(Anim(Messenger, 0), "in a hurry, held up", 20, 170, Wait), Trot, Stroll, Cycle(Anim(Messenger, 3), "at his ease", 16, 320, Pause));
    }

    // ---- 22: the suit tailor on a stool, a suit over his lap: the needle through its knee's patch and drawn out at arm's length, again and
    // again; after the race a helmet instead, a brush going round its ring
    private const float StoolSeat = 330;
    private static void MakeTailor(Cast c)
    {
        foreach (var helmet in new[] { false, true })
        {
            var r = c.Rig(MoonRig.GreyFranco, "the suit tailor");
            var stand = c.Anim(FrancoStand, r);
            var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
            // spectacles on his nose, pins in a band on his arm
            r.Dress(r.Head, m =>
            {
                foreach (var s in new[] { -1f, 1f }) Tube(m, 5, Brass, 4, Enumerable.Range(0, 9).Select(k => V(s * 46 + 32 * MathF.Cos(k * MathF.Tau / 8), 1118 + 30 * MathF.Sin(k * MathF.Tau / 8), 172)).ToArray());
                Tube(m, 5, Brass, 4, V(-14, 1122, 172), V(14, 1122, 172));
                foreach (var s in new[] { -1f, 1f }) Tube(m, 4, Brass, 4, V(s * 78, 1122, 170), V(s * 132, 1130, 60));
            });
            r.Dress(0, m =>
            {
                // the stool under him: a round top on three legs
                HotelKit.Turned(m, V(0, StoolSeat - 34, -10), new[] { (0f, 0f), (136f, 0f), (148f, 9f), (148f, 24f), (138f, 34f), (0f, 34f) }, 14, Wood);
                for (var k = 0; k < 3; k++) { var a = k * MathF.Tau / 3 + 0.52f; Tube(m, 15, Brown, 6, V(70 * MathF.Cos(a), StoolSeat - 30, 70 * MathF.Sin(a) - 10), V(136 * MathF.Cos(a), 0, 136 * MathF.Sin(a) - 10)); }
                // his box of reels by his foot
                Put(m, V(-330, 0, 120), () =>
                {
                    HotelKit.BevelBox(m, V(0, 55, 0), V(190, 110, 150), 9, Brown);
                    HotelKit.HardBox(m, V(0, 112, 0), V(166, 6, 126), new Finish(17, 0.4f));
                    foreach (var (x, z, f) in new[] { (-54f, -28f, Red), (0f, 26f, White), (52f, -24f, Blue), (40f, 38f, Yellow), (-50f, 38f, Green) }) { Round(m, V(x, 134, z), Y, 22, 40, f, WoodPale, 8, 0.05f); }
                });
            });
            var lap = r.Prop(0, V(0, StoolSeat + 60, 170), m =>
            {
                if (helmet) { Put(m, V(0, StoolSeat + 96, 235), () => Helmet(m, 150), pitch: 24); return; }
                // the suit across his knees: the leg he sews, thick and quilted, lying over them with its knee up; the body of it down to the floor on one side, the boot on the other
                float y = StoolSeat + 118;
                var leg = Curve(3, V(300, 70, 210), V(262, 220, 226), V(190, y - 26, 232), V(60, y + 16, 236), V(-60, y + 14, 236), V(-180, y - 20, 232), V(-250, 250, 222));
                ModelKit.Tube(m, leg, k => 74 + 9 * ((k & 1) == 0 ? 1 : -1), 9, _ => White);
                Put(m, V(300, 0, 214), () => { HotelKit.Cushion(m, V(0, 56, 26), V(66, 56, 112), 3, Grey, 9, 4); });
                HotelKit.Cushion(m, V(-262, 150, 226), V(130, 150, 116), 2.6f, White, 11, 5);
                HotelKit.Lathe(m, V(-262, 250, 226), Y, X * 74, Z * 74, new[] { (1.12f, 0f), (1.16f, 20f), (1f, 40f), (0.86f, 40f), (0.8f, 10f) }, 10, _ => Chrome);
                foreach (var k in new[] { 0, 1, 2 }) HotelKit.HardBox(m, V(-262 - 40 + 40 * k, 190, 340), V(26, 26, 10), k == 1 ? Red : k == 0 ? Green : Yellow, bottom: true);
                // the knee's patch, orange, its stitches
                Vector3 P(float x, float a) => V(x, y + 16 + 86 * MathF.Cos(a), 236 + 86 * MathF.Sin(a));
                for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++)
                    HotelKit.Face(m, Orange, V(0, 1, 0.5f), P(-62 + 41 * i, 0.05f + 0.33f * j), P(-21 + 41 * i, 0.05f + 0.33f * j), P(-21 + 41 * i, 0.38f + 0.33f * j), P(-62 + 41 * i, 0.38f + 0.33f * j));
                foreach (var a in new[] { 0f, 1.09f }) for (var i = 0; i < 6; i++) Mark(m, Ink, V(0, 1, 0.5f), P(-58 + 21 * i, a) + V(0, 4, 3), P(-46 + 21 * i, a) + V(0, 4, 3), P(-46 + 21 * i, a + 0.07f) + V(0, 4, 3), P(-58 + 21 * i, a + 0.07f) + V(0, 4, 3));
            });
            var tool = r.Prop(r.Arms[0].Hand, r.Middle(r.Arms[0].Hand), m =>
            {
                var p = r.Middle(r.Arms[0].Hand);
                if (helmet)
                {
                    HotelKit.BevelBox(m, p + V(0, -66, 0), V(40, 26, 130), 8, Wood, null);
                    HotelKit.HardBox(m, p + V(0, -92, 0), V(32, 30, 118), Black, bottom: true);
                    return;
                }
                Tube(m, 5, Chrome, 4, p + V(0, -40, 0), p + V(0, -160, 0));
            });
            // (the thread, from the knee to the needle: as long as it is drawn out)
            var thread = helmet ? -1 : r.Prop(0, V(40, StoolSeat + 226, 262), m => Tube(m, 3.5f, new Finish(74, 0.3f), 4, V(40, StoolSeat + 226, 262), V(40, StoolSeat + 246, 262)));
            MoonPose Base(double t, float nod)
            {
                var p = Still(r, stand, props.Where(b => b != lap).ToArray()).Set(lap, 0, 0, 0);
                SitFranco(p, StoolSeat, 0, 0, 0.2f);
                foreach (var side in new[] { 0, 1 }) p.Leg(side, V(side == 0 ? 0.3f : -0.3f, -0.28f, 1), V(0, -1, 0.1f));
                return p.Add(r.Hips, 9, 0, 0).Add(r.Chest, 4 + 1.2 * S(t * 2), 0, 0).Add(r.Head, 16 + nod, 0, 0);
            }
            MoonPose Sew(double t)
            {
                // 0-0.18 in through the cloth, 0.18-0.62 drawn out and up, 0.62-0.72 held taut, back
                var pull = Hold(t, 0.16, 0.56, 0.68, 0.96); var dip = Bump(t, 0.96, 1) + Bump(t, 0, 0.16);
                var p = Base(t, -7 * pull);
                Vector3 knee = V(40, StoolSeat + 226, 262), palm = knee + V(26, 120 - 34 * dip, 26) + V(230, 330, 40) * pull;
                p.Add(r.Chest, 0, -8 * pull, 0);
                p.Arm(0, palm, Vector3.Normalize(V(-0.35f, -1 + 0.9f * pull, 0.25f)), Z, V(1, -0.15f, -0.2f));
                p.Arm(1, V(-96, StoolSeat + 216, 250), Vector3.Normalize(V(0.4f, -0.45f, 1)), V(0, -1, 0), V(-1, -0.2f, -0.2f));
                p.Set(tool, 0, 0, 0);
                // the thread runs from the knee's patch to the needle's eye: turned to it (it shows as long as it is, a hand's breadth)
                var way = p.Where(tool, r.Middle(r.Arms[0].Hand) + V(0, -150, 0)) - knee;
                p.Upright(thread, way.LengthSquared() < 100 ? Y : Vector3.Normalize(way), Z);
                return p;
            }
            MoonPose Brush(double t)
            {
                var a = (float)(t * Math.Tau * 3); var blow = Hold(t, 0.7, 0.78, 0.9, 0.98);
                var p = Base(t, 4 * blow);
                p.Set(lap, 0, 0, 0);
                p.Arm(0, V(150 + 10 * MathF.Cos(a), StoolSeat + 190 + 40 * blow, 210 + 60 * MathF.Sin(a)), Vector3.Normalize(V(-0.8f, -0.75f, 0.2f)), Z, V(1, 0, -0.2f));
                p.Arm(1, V(-150, StoolSeat + 170, 250), Vector3.Normalize(V(0.5f, -0.55f, 0.6f)), V(1, 0, 0), V(-1, 0, -0.2f));
                p.Set(tool, 0, 0, 0);
                return p;
            }
            var box = new short[] { -400, 0, -180, 370, 1150, 380 };
            if (helmet) c.Add(TailorHelmet, "the suit tailor with a helmet", r, box, default, Cycle(Anim(TailorHelmet, 0), "brushing out a helmet's ring", 30, 130, Brush));
            else c.Add(Tailor, "the suit tailor", r, box, default, Cycle(Anim(Tailor, 0), "sewing", 20, 170, Sew));
        }
    }

    // ---- 23: the laundry hand, a basket of suit liners in his arms: from the tub to the line and back, putting it down at each end -- a
    // rub at the washboard, a liner pegged out -- and taking it up again. After the race it is full of gloves.
    private static void MakeLaundry(Cast c)
    {
        foreach (var gloves in new[] { false, true })
        {
            var r = c.Rig(MoonRig.GreyFranco, "the laundry hand");
            CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
            var props = new[] { 20, 21, 22, 23, 24, 26, 27 };
            Apron(r, BluePale, 300);
            // a scarf tied round his head
            r.Dress(r.Head, m =>
            {
                HotelKit.Turned(m, V(0, 1212, 0), new[] { (146f, 0f), (150f, 10f), (146f, 46f), (120f, 92f), (70f, 120f), (0f, 130f) }, 14, Red);
                foreach (var s in new[] { -1f, 1f }) ModelKit.Tube(m, new[] { V(s * 10, 1226, -146), V(s * 40, 1216, -186), V(s * 62, 1190, -204) }, k => new[] { 16f, 24, 10 }[k], 6, _ => Red);
                HotelKit.Orb(m, V(0, 1228, -150), 26, Red, 7, 4);
            });
            var basket = r.Prop(0, V(0, 560, 270), m => Put(m, V(0, 560, 270), () => Basket(m, 190, 135, 150, gloves)));
            void Carry(MoonPose p, double t, float sway)
            {
                p.Shift(basket, 0, sway, 0);
                p.Add(r.Hips, -4, 0, 0);
                p.BothArms(V(196, 600 + sway, 262), Vector3.Normalize(V(-0.3f, -0.3f, 1)), V(0, 1, 0), V(1, -0.5f, -0.5f));
            }
            var others = props.Where(b => b != basket).ToArray();
            CharacterAnim Going = Walk(Anim(Laundry, 1), "carrying a basket of washing", r, walk, 1.12, 0, 120, (p, t, _) => { p.Rest(others).Add(r.Head, -2, 0, 0); Carry(p, t, 9 * C(t * 2)); });
            MoonPose Held(double t)
            {
                var p = Still(r, stand, others).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 0, 18 * S(t), 0);
                Carry(p, t, 12 * Bump(t, 0.5, 0.62));
                return p;
            }
            // the basket down to his side and up again: 0-0.16 down, 0.84-1 up; `work` what his hands do between, 0-1
            MoonPose Work(double t, Func<MoonPose, double, (Vector3 A, Vector3 B, Vector3 FA, Vector3 FB)> work)
            {
                var down = Hold(t, 0.03, 0.15, 0.86, 0.97); var busy = Hold(t, 0.14, 0.24, 0.76, 0.86); var s = Math.Clamp((t - 0.2) / 0.6, 0, 1);
                var p = Still(r, stand, others);
                // (set down before him to one side: his body goes down with it)
                var at = V(-330 * down, -552 * down, -40 * down);
                var bend = down * (1 - busy);
                p.Shift(basket, at.X, at.Y, at.Z).Lift(-70 * bend).Add(r.Hips, -4 + 52 * bend, -26 * bend, 0).Add(r.Head, 10 * bend, 0, 0);
                foreach (var side in new[] { 0, 1 }) p.Leg(side, V((side == 0 ? 1 : -1) * 0.1f, -1, 0.1f + 0.5f * bend), V(0, -1, -0.1f - 0.6f * bend));
                var (a, b, fa, fb) = work(p, s);
                Vector3 ha = V(196, 600, 262) + at, hb = V(-196, 600, 262) + at;
                p.Arm(0, Mix(ha, a, busy), Vector3.Normalize(Mix(V(-0.3f, -0.3f, 1), fa, busy)), V(0, 1, 0.2f), V(1, -0.4f, -0.4f));
                p.Arm(1, Mix(hb, b, busy), Vector3.Normalize(Mix(V(0.3f, -0.3f, 1), fb, busy)), V(0, 1, 0.2f), V(-1, -0.4f, -0.4f));
                return p;
            }
            // at the tub (MoonBaseProps.WashTub, before him): six rubs down the board
            CharacterAnim Scrub = Cycle(Anim(Laundry, 2), "washing at the tub", 46, 130, t => Work(t, (p, s) =>
            {
                var rub = 0.5f - 0.5f * C(s * 7); var on = Hold(t, 0.14, 0.24, 0.76, 0.86);
                p.Add(r.Hips, (20 + 10 * rub) * on, 0, 0).Add(r.Head, 6 * on, 0, 0);
                var hand = V(70, 640 - 120 * rub, 390 + 40 * rub);
                return (hand, hand with { X = -70 }, V(-0.2f, -0.5f, 1), V(0.2f, -0.5f, 1));
            }));
            // at the line (MoonBaseProps.WashLine): a liner held up to it, pegged once, twice
            CharacterAnim Hang = Cycle(Anim(Laundry, 3), "pegging out", 46, 130, t => Work(t, (p, s) =>
            {
                var peg = 0.5f - 0.5f * C(s * 4); var on = Hold(t, 0.14, 0.24, 0.76, 0.86);
                p.Add(r.Hips, -5 * on, 10 * S(s) * on, 0).Add(r.Head, -14 * on, 0, 0);
                return (V(110 + 30 * peg, 1130 + 50 * peg, 260), V(-120, 1160 - 20 * peg, 260), V(-0.2f, 1, 0.4f), V(0.2f, 1, 0.4f));
            }));
            var box = new short[] { -240, 0, -240, 240, 1330, 420 };
            if (gloves) c.Again(LaundryGloves, "the laundry hand with the crew's gloves", r, box, default);
            else c.Add(Laundry, "the laundry hand", r, box, default, Cycle(Anim(Laundry, 0), "a basket in his arms", 16, 300, Held), Going, Scrub, Hang);
        }
    }
}

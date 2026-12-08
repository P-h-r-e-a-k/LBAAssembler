using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's raised beds (83-89): timber sleeper beds 860 by 4600, running north-south (each body's origin its bed's middle, on the floor),
// in rows with walkways between (FarmRoom.Crops.cs). The tall crops under sodium lamps on gantries -- tomatoes on strings, runner beans up an
// A-frame of canes, corn -- the strange Zeelich crops and the low beds (salads, roots) under LED bars, the squashes sprawling under sodium lamps
// again. A sodium lamp's light falls in a cone of the engine's see-through polygons (CropLightCone): what is under it takes the golds of
// ramp 6, the crops seen lit by their lamp, as a grow room's are; the Zeelich bed's LEDs wash it in the lavenders of ramp 13 (CropLedFrame).
internal static partial class FarmProps
{
    private const float CropBedHalf = 430, CropBedLong = 2300, CropTallBed = 360, CropLowBed = 260;

    private static short[]? CropBedBox(int generic) => generic switch
    {
        CropTomatoBed or CropBeanBed or CropCornBed or CropSquashBed => new short[] { -(short)CropBedHalf, 0, -(short)CropBedLong, (short)CropBedHalf, 2650, (short)(CropBedLong + 90) },
        CropZeelichBed or CropLettuceBed or CropRootBed => new short[] { -(short)CropBedHalf, 0, -(short)CropBedLong, (short)CropBedHalf, 1700, (short)CropBedLong },
        _ => null,
    };

    // ---- the lights over a bed

    // A sodium lamp gantry over a bed: a steel post at each end, the lamp bar along the top, (if `wire`) the trellis wire under it, the ballast
    // box on the south post with its lamps, the lamps hung from the bar on chains at `lamps` (z), each lamp's light falling to `lightTo`
    private static void CropGantry(CarMesh m, float L, float bar, float wire, float[] lamps, float lightTo, float rx = 430, float rz = 620)
    {
        foreach (var z in new[] { -L + 45, L - 45 })
        {
            CropSlab(m, new Vector3(0, bar / 2, z), new Vector3(70, bar, 70), CropSteel);
            CropFace(m, CropSteelDark, CropZ, new(-6, 60, z + 36), new(6, 60, z + 36), new(6, bar - 60, z + 36), new(-6, bar - 60, z + 36));
        }
        CropSlab(m, new Vector3(0, bar - 40, 0), new Vector3(60, 80, 2 * L - 20), CropSteel, CropSteel, CropSteelDark);
        if (wire > 0) CropTube(m, new Vector3(0, wire, -L + 45), new Vector3(0, wire, L - 45), 8, CropAluDark, 3);
        CropSlab(m, new Vector3(0, 1450, L + 30), new Vector3(200, 280, 110), CropSteelDark, CropSteel, CropSteel);
        CropGlow(m, CropLampGreen, CropZ, new(-60, 1540, L + 86), new(-30, 1540, L + 86), new(-30, 1560, L + 86), new(-60, 1560, L + 86));
        CropGlow(m, CropAmber, CropZ, new(-10, 1540, L + 86), new(20, 1540, L + 86), new(20, 1560, L + 86), new(-10, 1560, L + 86));
        CropTube(m, new[] { new Vector3(0, 1590, L + 30), new Vector3(0, bar - 120, L - 60) }, 10, 10, CropRubber, 3);
        foreach (var z in lamps)
        {
            var bulb = CropSodiumLamp(m, new Vector3(0, bar - 80, z), 200);
            CropLightCone(m, bulb, 70, new Vector3(0, lightTo, z), rx, rz, 6);
        }
    }

    // An LED frame over a low bed: a T-post at each end, the crossbar on each, LED bars along the bed at `xs` hung from the crossbars at
    // height y; if `lightTo` is given, their light a wedge of ramp 13 from under the bars down to it over the bed's width (2 * `spread`):
    // only its faces towards the camera (the east slope, the south end), so what is under the lights is washed lavender once. (Over the
    // Zeelich bed only: over the salads and roots the wash greyed their greens -- their leaves' lit tiles, lavender, show the LEDs' light.)
    private static void CropLedFrame(CarMesh m, float L, float y, float[] xs, float? lightTo = null, float spread = 340, float ends = 110)
    {
        foreach (var z in new[] { -L + 40, L - 40 })
        {
            CropSlab(m, new Vector3(0, (y + 80) / 2, z), new Vector3(50, y + 80, 50), CropAlu);
            CropSlab(m, new Vector3(0, y + 60, z), new Vector3(xs.Max() - xs.Min() + 160, 40, 50), CropAlu, CropAlu, CropAluDark);
        }
        foreach (var x in xs) CropLedBarZ(m, -L + 70, L - 70, y, x, 80, 56);
        if (lightTo is float to)
        {
            float tw = xs.Min() - 30, te = xs.Max() + 30, ty = y - 40, tz0 = -L + 150, tz1 = L - 150, bz0 = -L + ends, bz1 = L - ends;
            int tne = CropPoint(m, new(te, ty, tz0), 0), tse = CropPoint(m, new(te, ty, tz1), 0), tsw = CropPoint(m, new(tw, ty, tz1), 0);
            int bne = CropPoint(m, new(spread, to, bz0), 0), bse = CropPoint(m, new(spread, to, bz1), 0), bsw = CropPoint(m, new(-spread, to, bz1), 0);
            CropPane(m, 13, tne, tse, bse, bne);
            CropPane(m, 13, tsw, tse, bse, bsw);
        }
        // the driver box on the south post, its lamp, its cord up
        CropSlab(m, new Vector3(0, 700, L + 10), new Vector3(140, 200, 60), CropSteelDark, CropSteel, CropSteel);
        CropGlow(m, CropLampGreen, CropZ, new(-40, 760, L + 41), new(-15, 760, L + 41), new(-15, 780, L + 41), new(-40, 780, L + 41));
    }

    // a bed's frame and soil, the bed `high` tall (the soil 40 under its rim)
    private static void CropRaisedBed(CarMesh m, float high, int seed, bool soil = true)
    {
        CropBedFrame(m, -CropBedHalf, CropBedHalf, -CropBedLong, CropBedLong, high, 90, CropTimber);
        if (soil) CropSoilBed(m, -CropBedHalf + 90, CropBedHalf - 90, -CropBedLong + 90, CropBedLong - 90, high - 40, seed);
        CropMark(m, "bed");
    }

    // =====================================================================================================================================
    // 83: tomatoes -- six vines up their strings from the trellis wire, their foliage one lumpy wall along the bed's middle (the tops warm under
    // the lamps), leaves standing out of it, trusses of fruit down its east face ripening red at the bottom, green at the top; the strings
    // over the foliage to the wire; the gantry's two sodium lamps over them.
    private static Body BuildCropTomatoBed(byte[] header)
    {
        const string name = "the tomato bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, soil = CropTallBed - 40, wire = 1900, top = 1780, foot = soil + 260;
        CropRaisedBed(m, CropTallBed, 83);
        CropGantry(m, L, 2550, wire, new[] { -L * 0.5f, L * 0.5f }, soil + 700);
        CropMark(m, "gantry");
        CropDripLine(m, new Vector3(-250, soil + 8, -L + 120), new Vector3(-250, soil + 8, L - 120), Enumerable.Range(0, 6).Select(k => new Vector3(-250, soil, -L + 330 + k * (2 * L - 660) / 5f)));
        // the feet: each vine's stem up from the soil into the foliage, its string over it to the wire
        for (var k = 0; k < 6; k++)
        {
            var z = -L + 330 + k * (2 * L - 660) / 5f;
            CropTube(m, new[] { new Vector3(10, soil, z), new Vector3(50, soil + 140, z + 25), new Vector3(40, foot + 40, z - 10) }, 24, 18, CropStem, 3);
            int s0 = CropPoint(m, new(0, wire, z), 0.5f), s1 = CropPoint(m, new(10, wire, z + 10), 0.5f), s2 = CropPoint(m, new(10, top - 60, z + 10), 0.5f), s3 = CropPoint(m, new(0, top - 60, z), 0.5f);
            CropSheet(m, CropFlowerWhite.Colour, s0, s1, s2, s3);
        }
        CropMark(m, "stems");
        // the foliage: a wall of leaves on the strings, rounded top and bottom, lumpy
        float Bulge(float z, float y)
        {
            var t = Math.Clamp((y - foot) / (top - foot), 0, 1);
            return 30 + MathF.Sqrt(MathF.Sin(MathF.PI * (0.12f + 0.8f * t))) * (110 + 110 * CropRand((int)(z / 40) + 3, (int)(y / 40)));
        }
        // (its tiles all greens of one ramp, a step apart, lighter towards the top: two ramps mixed read as a checkerboard close up)
        CropHedge(m, 0, -L + 170, L - 170, foot, top, 22, 5, Bulge, (i, j) =>
        {
            var r = CropRand(830 + i, j);
            if (j >= 4) return r < 0.6f ? 8 * 16 + 5 : 8 * 16 + 4;
            if (j == 3) return r < 0.5f ? 8 * 16 + 4 : 8 * 16 + 3;
            return r < 0.15f ? 8 * 16 + 2 : r < 0.75f ? 8 * 16 + 3 : 8 * 16 + 4;
        });
        CropMark(m, "foliage");
        // leaves standing out of it, and over its top
        for (var k = 0; k < 16; k++)
        {
            var z = -L + 250 + (2 * L - 500) * (k + CropRand(831, k) * 0.6f) / 16;
            var y = foot + 80 + (top - foot - 160) * CropRand(832, k);
            var at = new Vector3(Bulge(z, y) - 20, y, z);
            var a = (CropRand(833, k) - 0.5f) * 2.2f;
            var f = y > top - 350 ? CropSodiumLit : k % 3 == 0 ? CropOlive : CropGreen;
            CropLeaf(m, at, new Vector3(MathF.Cos(a), 0.25f, MathF.Sin(a)), 270, 150, 25, 90, f);
        }
        for (var k = 0; k < 6; k++)
        {
            var z = -L + 400 + (2 * L - 800) * k / 5f + 120;
            CropLeaf(m, new Vector3(60, top - 30, z), new Vector3(0.4f, 1, (k % 2 == 0 ? 0.4f : -0.4f)), 240, 140, 25, 70, CropSodiumLit);
        }
        CropMark(m, "leaves");
        // the trusses down the east face: ripe at the bottom, turning, green at the top
        for (var k = 0; k < 9; k++)
        {
            var z = -L + 300 + (2 * L - 600) * (k + 0.5f) / 9;
            var y = foot + 150 + (k * 37 % 5) * 150f;
            var at = new Vector3(Bulge(z, y) + 30, y, z);
            CropTube(m, new[] { at + new Vector3(-50, 40, 0), at }, 6, 6, CropStem, 3);
            var colours = y < foot + 450 ? new[] { CropTomato, CropTomato, CropTomatoRipening } : y < foot + 750 ? new[] { CropTomatoRipening, CropTomato, CropTomatoGreen } : new[] { CropTomatoGreen, CropTomatoGreen, CropTomatoRipening };
            var offsets = new[] { new Vector3(10, -50, 0), new Vector3(30, -95, -55), new Vector3(0, -110, 55) };
            for (var i = 0; i < 3; i++) CropOrb(m, at + offsets[i], 56 - i * 5, colours[i], 5, 3, 0.85f);
        }
        CropMark(m, "fruit");
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 84: runner beans -- six pairs of bamboo canes crossed into an A-frame, a ridge cane along their tops, the beans' foliage up its east
    // slope, heart-shaped leaves standing out, pods hanging in bunches, scarlet flowers; the gantry's two sodium lamps over them.
    private static Body BuildCropBeanBed(byte[] header)
    {
        const string name = "the bean bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, W = CropBedHalf, soil = CropTallBed - 40, ridge = 1950;
        CropRaisedBed(m, CropTallBed, 84);
        CropGantry(m, L, 2600, 0, new[] { -L * 0.5f, L * 0.5f }, soil + 800);
        CropMark(m, "gantry");
        // the canes: a pair to each station, crossing over the ridge cane
        for (var k = 0; k < 6; k++)
        {
            var z = -L + 250 + k * (2 * L - 500) / 5f;
            CropTube(m, new Vector3(-W + 130, soil - 10, z), new Vector3(70, ridge + 70, z), 14, CropStraw, 3);
            CropTube(m, new Vector3(W - 130, soil - 10, z), new Vector3(-70, ridge + 70, z), 14, CropStraw, 3);
        }
        CropTube(m, new Vector3(0, ridge, -L + 150), new Vector3(0, ridge, L - 150), 13, CropStraw, 3);
        CropMark(m, "canes");
        // the foliage up the east slope (and a little over the ridge)
        const float x0 = W - 150, y0 = soil + 90, y1 = ridge - 40;
        var lean = (40 - x0) / (y1 - y0);
        float Bulge(float z, float y) => 40 + 100 * CropRand((int)(z / 40) + 11, (int)(y / 40)) * MathF.Sin(MathF.PI * Math.Clamp((y - y0) / (y1 - y0) * 0.85f + 0.1f, 0, 1));
        CropHedge(m, x0, -L + 160, L - 160, y0, y1, 22, 5, Bulge, (i, j) =>
        {
            var r = CropRand(840 + i, j);
            if (j >= 4) return r < 0.6f ? 8 * 16 + 5 : 8 * 16 + 4;
            return r < 0.2f ? 8 * 16 + 3 : r < 0.85f ? 8 * 16 + 4 : 8 * 16 + 5;
        }, 0.9f, lean);
        CropMark(m, "foliage");
        Vector3 Surface(float z, float y) => new(x0 + lean * (y - y0) + Bulge(z, y), y, z);
        // heart-shaped leaves standing out of it
        for (var k = 0; k < 15; k++)
        {
            var z = -L + 250 + (2 * L - 500) * (k + CropRand(841, k) * 0.7f) / 15;
            var y = y0 + 150 + (y1 - y0 - 250) * CropRand(842, k);
            var a = (CropRand(843, k) - 0.5f) * 2;
            CropLeaf(m, Surface(z, y) - CropX * 20, new Vector3(MathF.Cos(a), 0.35f, MathF.Sin(a)), 210, 200, 20, 60, y > y1 - 300 ? CropSodiumLit : k % 2 == 0 ? CropGreen : CropGreenDark, widest: 0.4f);
        }
        CropMark(m, "leaves");
        // pods hanging in twos and threes, scarlet flowers over them
        for (var k = 0; k < 9; k++)
        {
            var z = -L + 300 + (2 * L - 600) * (k + 0.3f) / 9;
            var y = y0 + 400 + (k * 53 % 7) * 140f;
            var at = Surface(z, y) + CropX * 20;
            for (var p = 0; p < (k % 3 == 0 ? 3 : 2); p++)
                CropLeaf(m, at + new Vector3(0, 0, p * 50 - 50), new Vector3(0.2f, -1, 0.1f * (p - 1)), 280 - p * 30, 44, 14, 0, p == 1 ? CropGreenPale : CropGreen);
            var fl = at + new Vector3(20, 130, 40);
            var fh = CropPoint(m, fl, CropValveRed.Light);
            for (var p = 0; p < 3; p++)
            {
                var a = p * 2.1f + k;
                int q = CropPoint(m, fl + new Vector3(30 + 25 * MathF.Cos(a), 35 * MathF.Sin(a) + 20, 40 * MathF.Sin(a + 1)), CropValveRed.Light);
                int r = CropPoint(m, fl + new Vector3(20 + 30 * MathF.Cos(a + 0.8f), 35 * MathF.Sin(a + 0.8f) + 30, 40 * MathF.Sin(a + 1.8f)), CropValveRed.Light);
                CropSheet(m, k % 4 == 0 ? CropFlowerWhite.Colour : CropValveRed.Colour + 2, fh, q, r);
            }
        }
        CropMark(m, "pods");
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 85: corn -- eight stalks in two staggered rows, each jointed, its long blades arching out from its nodes, a cob in its husk with silk at
    // the tip, a tassel at the top; under the gantry's two sodium lamps.
    private static Body BuildCropCornBed(byte[] header)
    {
        const string name = "the corn bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, soil = CropTallBed - 40;
        CropRaisedBed(m, CropTallBed, 85);
        CropGantry(m, L, 2700, 0, new[] { -L * 0.5f, L * 0.5f }, soil + 900, 450, 700);
        CropMark(m, "gantry");
        for (var k = 0; k < 8; k++)
        {
            var z = -L + 330 + k * (2 * L - 660) / 7f;
            var x = k % 2 == 0 ? -170f : 170f;
            var h = 1750 + 250 * CropRand(850, k);
            var b = new Vector3(x, soil, z);
            var lean = new Vector3((CropRand(851, k) - 0.5f) * 120, 0, (CropRand(852, k) - 0.5f) * 120);
            Vector3 At(float t) => b + CropY * h * t + lean * t * t;
            // the stalk: four joints, tapering
            CropTube(m, new[] { At(0), At(0.3f), At(0.6f), At(0.85f), At(1) }, 30, 14, CropStalk, 4);
            // the blades from the nodes, by turns either side, arching over; the top ones warm under the lamps
            for (var n = 0; n < 5; n++)
            {
                var t = 0.18f + n * 0.16f;
                var a = CropRand(853, k * 7 + n) * 0.8f + (n % 2 == 0 ? 0.2f : 3.3f) + k * 0.4f;
                var f = t > 0.65f ? CropSodiumLit : n % 2 == 0 ? CropGreen : CropGreenDark;
                CropBlade(m, At(t), new Vector3(MathF.Cos(a), 0.9f, MathF.Sin(a)), 760 - n * 60, 100, 520, f);
            }
            // the cob in its husk, its silk
            var cobAt = At(0.45f);
            var out1 = Vector3.Normalize(new Vector3(MathF.Cos(k * 1.7f) * 0.5f + 0.3f, 1, MathF.Sin(k * 1.7f) * 0.5f + 0.3f));
            var u = Vector3.Normalize(Vector3.Cross(out1, CropX));
            var v = Vector3.Cross(out1, u);
            CropLathe(m, cobAt, out1, u, v, new[] { (20f, 0f), (46f, 40f), (50f, 150f), (36f, 240f), (0f, 280f) }, 5, i => i < 3 ? CropGreenPale : CropStraw);
            CropLeaf(m, cobAt + out1 * 260, out1 + new Vector3(0.3f, -0.2f, 0.3f), 110, 30, 6, 40, CropStraw);
            // the tassel: three spikes
            for (var s = 0; s < 3; s++)
            {
                var a = s * 2.1f + k;
                CropBlade(m, At(1), new Vector3(MathF.Cos(a) * 0.5f, 1, MathF.Sin(a) * 0.5f), 260, 30, 60, CropStraw, 2, 0);
            }
        }
        CropMark(m, "stalks");
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 86: the Zeelich crops -- the island's own: blue pod plants (a stem curling up and over, broad teal leaves, a bunch of fat blue pods
    // hanging from its arch, their tips glowing cyan) and spiral fruit (a tall stem, strap leaves, violet corkscrew fruit hanging, a glowing
    // bead at each tip), in a carpet of blue-green moss; under two LED bars.
    private static Body BuildCropZeelichBed(byte[] header)
    {
        const string name = "the Zeelich bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, soil = CropTallBed - 40;
        CropRaisedBed(m, CropTallBed, 86, false);
        // the moss: a low lumpy carpet in teals and blues
        CropCanopy(m, -CropBedHalf + 90, CropBedHalf - 90, -L + 90, L - 90, soil, 4, 12, (x, z) => 30 * CropRand((int)(x / 30) + 5, (int)(z / 30)),
            (i, j) => (CropRand(860 + i, j) * 6) switch { < 2 => 10 * 16 + 3, < 3.5f => 9 * 16 + 3, < 4.5f => 12 * 16 + 3, < 5.4f => 10 * 16 + 5, _ => 13 * 16 + 4 }, 0.8f);
        CropLedFrame(m, L, 1650, new[] { -180f, 180f }, soil + 30);
        CropMark(m, "moss+lights");
        for (var k = 0; k < 6; k++)
        {
            var z = -L + 380 + k * (2 * L - 760) / 5f;
            var x = k % 2 == 0 ? -120f : 140f;
            var b = new Vector3(x, soil, z);
            if (k % 2 == 0)
            {
                // a pod plant: its stem curling up and over to the east, broad leaves off it, the pods hanging from its arch
                var stem = new[] { b, b + new Vector3(-20, 300, 20), b + new Vector3(30, 650, -10), b + new Vector3(140, 900, 20), b + new Vector3(260, 950, 0), b + new Vector3(330, 860, -10) };
                CropTube(m, stem, 30, 16, CropBlueGreen, 3);
                foreach (var (t, a) in new[] { (1, 3.4f), (1, 0.6f), (2, 2.2f), (2, 5.0f) })
                    CropBigLeaf(m, stem[t], new Vector3(MathF.Cos(a), 0.4f, MathF.Sin(a)), 380, 260, 40, 120, t == 2 ? CropLedLit : CropBlueGreen, -1, CropPodDeep);
                for (var p = 0; p < 5; p++)
                {
                    var at = Vector3.Lerp(stem[3], stem[5], p / 4f) + new Vector3(0, -20, (p % 2 == 0 ? 30 : -30));
                    CropPod(m, at, new Vector3(0.15f * (p - 2), -1, 0.2f * ((p % 2) * 2 - 1)), 230 + 40 * (p % 2), 48, p == 2 ? CropPodDeep : CropPodBlue, CropLampCyan);
                }
            }
            else
            {
                // a spiral fruit plant: a tall stem, strap leaves, two corkscrews hanging from its crown, glowing beads at their tips
                var crown = b + new Vector3(20, 1150, -10);
                CropTube(m, new[] { b, b + new Vector3(30, 600, 10), crown }, 28, 14, CropOlive, 3);
                foreach (var a in new[] { 0.4f, 2.3f, 4.4f })
                    CropBlade(m, b + new Vector3(0, 250, 0), new Vector3(MathF.Cos(a), 1.2f, MathF.Sin(a)), 600, 90, 300, a > 4 ? CropLedLit : CropOlive);
                foreach (var a in new[] { 0.3f, 2.0f, 3.9f })
                    CropBlade(m, crown, new Vector3(MathF.Cos(a), 0.6f, MathF.Sin(a)), 380, 70, 220, CropOlive, 2);
                for (var s = 0; s < 2; s++)
                {
                    var hang = crown + new Vector3(s == 0 ? 90 : -40, -40, s == 0 ? 50 : 100);
                    CropSpiral(m, hang, new Vector3(0.1f, -1, 0.05f), 520, 70, 2.5f, 28, s == 0 ? CropSpiralFruit : CropSpiralBand, 10, s * 1.5f);
                    CropOrb(m, hang + new Vector3(0.1f, -1, 0.05f) * 540, 24, new Finish(CropMagenta, 0), 4, 2);
                }
            }
        }
        CropMark(m, "plants");
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 87: salads -- a low bed: a row of butterhead and red lettuces down its west side, cabbages down its middle (a round head in its wrapper
    // leaves), loose-leaf lettuces down its east side spilling over the board; plant labels at its south end; under two LED bars.
    private static Body BuildCropLettuceBed(byte[] header)
    {
        const string name = "the salad bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, soil = CropLowBed - 40;
        CropRaisedBed(m, CropLowBed, 87);
        CropLedFrame(m, L, 1350, new[] { -200f, 200f });
        CropMark(m, "lights");
        // the lettuce rows: canopies of heads, the west row red and green by turns, the east row pale loose-leaf
        float Heads(float x, float z, float cx, int seed)
        {
            var best = 0f;
            for (var k = 0; k < 8; k++) best = MathF.Max(best, CropBump(x, z, cx, -L + 300 + k * (2 * L - 600) / 7f, 190, 150 + 40 * CropRand(seed, k)));
            return best;
        }
        CropCanopy(m, -CropBedHalf + 95, -100, -L + 110, L - 110, soil, 2, 15, (x, z) => 10 + Heads(x, z, -250, 870),
            (i, j) => (j * 7 / 15) % 2 == 0 ? CropLeafTiles(870, 4 * 16 + 3, 13 * 16 + 4, 2)(i, j) : CropLeafTiles(871, 8 * 16 + 4, 13 * 16 + 5)(i, j), 0.75f);
        CropCanopy(m, 100, CropBedHalf - 95, -L + 110, L - 110, soil, 2, 15, (x, z) => 10 + Heads(x, z, 250, 872), CropLeafTiles(872, 8 * 16 + 5, 13 * 16 + 5, 2));
        for (var k = 0; k < 8; k++)
        {
            var z = -L + 300 + k * (2 * L - 600) / 7f;
            CropFrill(m, new Vector3(300, soil + 90, z), 210, 3, -0.9f, 1.4f, CropGreenPale, 873 + k, CropLedLit);
            // the west row's heads: their outer leaves frilled out over the canopy, red oak and butterhead by turns
            CropFrill(m, new Vector3(-250, soil + 110, z + 60), 190, 3, -0.9f, 1.4f, k % 2 == 0 ? CropRedLeaf : CropGreen, 883 + k, CropLedLit);
        }
        CropMark(m, "lettuces");
        // the cabbages down the middle
        for (var k = 0; k < 7; k++)
        {
            var z = -L + 330 + k * (2 * L - 660) / 6f;
            var c = new Vector3(0, soil, z);
            var heart = CropPoint(m, c + CropY * 40, CropBlueGreen.Light);
            for (var l = 0; l < 4; l++)
            {
                var a = l * MathF.PI / 2 + CropRand(874, k) + 0.3f;
                CropBigLeaf(m, c + CropY * 40, new Vector3(MathF.Cos(a), 0.55f, MathF.Sin(a)), 260, 220, 50, 80, l == 1 ? CropLedLit : CropBlueGreen, heart, CropGreenPale);
            }
            CropOrb(m, c + CropY * 150, 120, k % 3 == 1 ? new Finish(9 * 16 + 5, 0.8f) : CropGreenPale, 6, 3, 0.85f);
        }
        CropMark(m, "cabbages");
        // the labels at its south end: white tags on sticks
        foreach (var x in new[] { -250f, 0f, 250f })
        {
            CropTube(m, new Vector3(x, soil, L - 140), new Vector3(x, soil + 160, L - 140), 6, CropPlank, 3);
            CropGlow(m, CropWhite, CropZ, new(x - 45, soil + 140, L - 134), new(x + 45, soil + 140, L - 134), new(x + 45, soil + 210, L - 134), new(x - 45, soil + 210, L - 134));
        }
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 88: roots -- a low bed hilled in rows: two rows of carrots (feathery tops, orange shoulders showing), a row of beetroot (red-veined leaves
    // on crimson stems, the roots' shoulders proud of the soil), a row of leeks (blue-green fans on white shafts); under two LED bars.
    private static Body BuildCropRootBed(byte[] header)
    {
        const string name = "the root bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, soil = CropLowBed - 40;
        CropRaisedBed(m, CropLowBed, 88, false);
        float[] rows = { -260, -90, 90, 260 };
        // the soil hilled along the rows
        CropCanopy(m, -CropBedHalf + 90, CropBedHalf - 90, -L + 90, L - 90, soil - 20, 8, 6,
            (x, z) => rows.Max(r => CropBump(x, z, r, z, 120, 70)) + 10 * CropRand((int)(x / 50), (int)(z / 50)),
            (i, j) => (CropRand(880 + i, j) * 4) switch { < 1.5f => 1 * 16 + 2, < 3 => 1 * 16 + 3, _ => 1 * 16 + 4 }, 0.55f);
        CropLedFrame(m, L, 1300, new[] { -175f, 175f });
        CropMark(m, "soil+lights");
        // carrots: feathery fronds from a shared crown, the orange shoulder under them
        foreach (var x in rows[..2])
            for (var k = 0; k < 8; k++)
            {
                var z = -L + 250 + k * (2 * L - 500) / 7f + (x < -100 ? 0 : 140);
                var c = new Vector3(x, soil + 45, z);
                CropTurned(m, c - CropY * 30, new[] { (40f, 0f), (36f, 34f), (0f, 44f) }, 5, CropCarrot);
                var crown = CropPoint(m, c + CropY * 14, CropGreen.Light);
                for (var f = 0; f < 4; f++)
                {
                    var a = f * 1.6f + k;
                    var d = new Vector3(MathF.Cos(a) * 0.6f, 1, MathF.Sin(a) * 0.6f);
                    var side = Vector3.Normalize(new Vector3(-d.Z, 0, d.X)) * 45;
                    m.Light = CropGreen.Light;
                    int p = m.P(0, c + d * 180 + side + CropY * 14), q = m.P(0, c + d * 300 - side * 0.3f + new Vector3(d.X, 0, d.Z) * 80 - CropY * 30);
                    CropSheet(m, f == 2 ? CropLedLit.Colour : CropGreenPale.Colour, crown, p, q);
                }
            }
        CropMark(m, "carrots");
        // beetroot: crimson shoulders, red-ribbed leaves
        for (var k = 0; k < 7; k++)
        {
            var z = -L + 330 + k * (2 * L - 660) / 6f;
            var c = new Vector3(rows[2], soil + 50, z);
            CropOrb(m, c, 60, CropBeet, 5, 2, 0.9f);
            var heart = CropPoint(m, c + CropY * 50, CropGreenDark.Light);
            foreach (var a in new[] { 0.4f, 1.9f, 3.6f, 5.0f })
                CropBigLeaf(m, c + CropY * 50, new Vector3(MathF.Cos(a + k), 1.1f, MathF.Sin(a + k)), 230, 130, 20, 50, a == 1.9f ? CropLedLitDeep : CropGreenDark, heart, CropBeetStem);
        }
        CropMark(m, "beets");
        // leeks: white shafts, fans of blue-green blades
        for (var k = 0; k < 7; k++)
        {
            var z = -L + 330 + k * (2 * L - 660) / 6f + 120;
            var c = new Vector3(rows[3], soil + 40, z);
            CropTube(m, c, c + CropY * 220, 30, CropFlowerWhite, 4);
            foreach (var s in new[] { -1f, 1f, 0.2f })
                CropBlade(m, c + CropY * 200, new Vector3(0.5f * s + 0.2f, 1, 0.5f * s), 380, 70, 200, s > 0.5f ? CropLedLit : CropBlueGreen, 2);
        }
        CropMark(m, "leeks");
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 89: squashes -- three plants sprawling down a low bed, each a crown of big lobed leaves raised on their stalks, vines running out; a
    // ribbed pumpkin, butternuts, striped gourds lying on the soil, yellow trumpet flowers; two vines spilling over the east board onto the
    // floor; under the gantry's two sodium lamps.
    private static Body BuildCropSquashBed(byte[] header)
    {
        const string name = "the squash bed";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float L = CropBedLong, W = CropBedHalf, soil = CropLowBed - 40 - 40;
        CropRaisedBed(m, CropLowBed - 40, 89, false);
        CropGantry(m, L, 2300, 0, new[] { -L * 0.5f, L * 0.5f }, soil + 300, 440, 700);
        CropMark(m, "gantry");
        // the ground under the plants: a low mat of their lesser leaves over the bed, mounded round each crown (the fruit lies on it)
        CropCanopy(m, -W + 95, W - 95, -L + 110, L - 110, soil, 3, 16,
            (x, z) => 15 + Enumerable.Range(0, 3).Max(k => CropBump(x, z, -60, -L + 700 + k * (2 * L - 1400) / 2f, 650, 110)) + 25 * CropRand((int)(x / 40) + 9, (int)(z / 40)),
            CropLeafTiles(891, 8 * 16 + 3, 7 * 16 + 5, 2), 0.8f);
        CropMark(m, "leaf mat");
        for (var k = 0; k < 3; k++)
        {
            var z = -L + 700 + k * (2 * L - 1400) / 2f;
            var crown = new Vector3(-60, soil + 30, z);
            // the vines out along the bed
            CropTube(m, new[] { crown, crown + new Vector3(120, 20, 300), crown + new Vector3(80, 10, 650) }, 16, 12, CropStem, 3);
            CropTube(m, new[] { crown, crown + new Vector3(-60, 15, -320), crown + new Vector3(60, 10, -620) }, 16, 12, CropStem, 3);
            // the leaves on their stalks
            for (var l = 0; l < 6; l++)
            {
                var a = l * MathF.Tau / 6 + k;
                var stalkTop = crown + new Vector3(MathF.Cos(a) * 140, 260 + 80 * CropRand(890, k * 6 + l), MathF.Sin(a) * 140);
                CropTube(m, crown + CropY * 10, stalkTop, 12, CropStem, 3);
                CropBigLeaf(m, stalkTop, new Vector3(MathF.Cos(a), 0.15f, MathF.Sin(a)), 320, 330, 50, 120, l == 2 ? CropSodiumLit : l % 2 == 0 ? CropGreen : CropGreenDark, -1, CropGreenPale);
            }
            // the fruit
            switch (k)
            {
                case 0:
                    // a ribbed pumpkin, its stem
                    CropTurned(m, crown + new Vector3(260, -20, 260), new[] { (60f, 0f), (170f, 40f), (190f, 120f), (150f, 210f), (50f, 240f), (0f, 225f) }, 8, CropPumpkin);
                    CropTube(m, crown + new Vector3(260, 215, 260), crown + new Vector3(270, 290, 250), 18, CropStalk, 4);
                    CropTurned(m, crown + new Vector3(-200, -20, -330), new[] { (40f, 0f), (110f, 30f), (120f, 90f), (90f, 140f), (0f, 150f) }, 7, CropSquash);
                    break;
                case 1:
                    // two butternuts lying along the bed
                    foreach (var (at, dir) in new[] { (crown + new Vector3(230, 60, 200), new Vector3(0.3f, 0, 1)), (crown + new Vector3(-150, 60, -380), new Vector3(-0.2f, 0, -1)) })
                    {
                        var d = Vector3.Normalize(dir);
                        CropLathe(m, at, d, CropY, Vector3.Cross(d, CropY), new[] { (0f, 0f), (55f, 30f), (60f, 160f), (95f, 260f), (100f, 340f), (60f, 400f), (0f, 410f) }, 6, _ => new Finish(6 * 16 + 6, 0.8f));
                    }
                    break;
                default:
                    // striped gourds: bands dark and pale green
                    foreach (var (at, dir) in new[] { (crown + new Vector3(250, 60, 230), new Vector3(0.5f, 0, 1)), (crown + new Vector3(-180, 60, -300), new Vector3(0.6f, 0, -1)) })
                    {
                        var d = Vector3.Normalize(dir);
                        CropLathe(m, at, d, CropY, Vector3.Cross(d, CropY), new[] { (0f, 0f), (55f, 40f), (75f, 120f), (75f, 200f), (55f, 270f), (0f, 300f) }, 6,
                            i => i % 2 == 0 ? CropGreenDark : CropCream);
                    }
                    break;
            }
            // yellow trumpet flowers
            foreach (var at in new[] { crown + new Vector3(170, 60, -120), crown + new Vector3(-20, 80, 420) })
                CropLathe(m, at, Vector3.Normalize(new Vector3(0.4f, 1, 0.4f)), CropX, CropZ, new[] { (0f, 0f), (20f, 40f), (60f, 110f), (75f, 120f) }, 5, _ => CropFlowerYellow);
        }
        CropMark(m, "plants");
        // two vines spilling over the south board onto the floor, a leaf on each
        foreach (var x in new[] { -220f, 160f })
        {
            var vine = new[] { new Vector3(x, soil + 20, L - 300), new Vector3(x + 60, CropLowBed - 30, L + 10), new Vector3(x + 110, 140, L + 120), new Vector3(x + 200, 10, L + 300) };
            CropTube(m, vine, 14, 10, CropStem, 3);
            CropBigLeaf(m, vine[2] + CropY * 40, new Vector3(0.4f, 0.4f, 1), 240, 240, 40, 60, CropGreen, -1, CropGreenPale);
        }
        return CropBody(m, header, name);
    }
}

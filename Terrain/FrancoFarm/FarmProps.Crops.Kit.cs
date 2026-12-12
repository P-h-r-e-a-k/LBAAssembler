using System.Numerics;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's modelling kit (FarmProps.Crops.cs's bodies, 80-119). Plants built of many small faces, each at an angle of its own, so each
// catches its own share of the light (the user, 2026-11-23: "use lots of normals to give the models a 3D look so they don't look flat"): a
// leaf two halves either side of its midrib, cupped, its tip dropping; a blade a twisting strip; a rosette leaves round a shared heart; fruit
// small turned orbs. The frames, tanks and benches bevelled (HotelKit's reasons).
//
// Every grow room body is placed at beta 0 and seen only from the room's camera -- from the south-east, above (CropView): a face turned away
// from it is never drawn (the engine draws a polygon from its front only), so it isn't made, nor the points only it would use -- the 1,100
// points go on what shows. A thin thing (a leaf, a label, a string) is turned to face the camera whichever way it leans: it has two sides.
internal static partial class FarmProps
{
    // the way to the interior camera (a move along it doesn't move a thing on the screen: screen x = x - z, y = (x + z) / 2 - 1.25 y)
    private static readonly Vector3 CropView = Vector3.Normalize(new Vector3(1, 0.8f, 1));
    private static readonly Vector3 CropX = Vector3.UnitX, CropY = Vector3.UnitY, CropZ = Vector3.UnitZ;
    private static bool CropSeen(Vector3 normal) => Vector3.Dot(normal, CropView) > 0.02f;

    // ---- the palette (the interiors', RESS.HQR 42: colour = ramp * 16 + step; a lit face climbs about nine steps times its light share, so
    // each base sits low enough in its ramp to stay in it)
    private static readonly Finish
        // leaves: fresh green, dark green, pale (a butterhead's heart), olive (tomato), blue-green (kale, leeks, cabbage), red oak leaf;
        // under the grow lights' magenta a leaf's top turns lavender (ramp 13); under the sodium lamps' orange a warm yellow-green (ramp 7)
        CropGreen = new(8 * 16 + 4, 0.9f), CropGreenDark = new(8 * 16 + 2, 0.85f), CropGreenPale = new(8 * 16 + 6, 0.85f),
        CropOlive = new(7 * 16 + 3, 0.9f), CropBlueGreen = new(9 * 16 + 3, 0.85f), CropRedLeaf = new(4 * 16 + 3, 0.65f),
        CropLedLit = new(13 * 16 + 4, 0.9f), CropLedLitDeep = new(13 * 16 + 2, 0.8f), CropSodiumLit = new(7 * 16 + 5, 1f),
        CropStem = new(7 * 16 + 4, 0.8f), CropStalk = new(7 * 16 + 5, 0.8f), CropStraw = new(6 * 16 + 5, 0.9f),
        // fruit and roots
        CropTomato = new(4 * 16 + 6, 0.6f), CropTomatoRipening = new(5 * 16 + 6, 0.55f), CropTomatoGreen = new(8 * 16 + 5, 0.7f),
        CropCarrot = new(5 * 16 + 7, 0.6f), CropBeet = new(4 * 16 + 2, 0.6f), CropBeetStem = new(4 * 16 + 6, 0.5f),
        CropSquash = new(6 * 16 + 5, 0.9f), CropPumpkin = new(5 * 16 + 7, 0.65f), CropCream = new(6 * 16 + 8, 0.7f),
        CropPepperRed = new(4 * 16 + 6, 0.65f), CropPepperYellow = new(6 * 16 + 6, 0.85f), CropBerry = new(4 * 16 + 6, 0.6f),
        CropFlowerYellow = new(6 * 16 + 7, 0.8f), CropFlowerWhite = new(3 * 16 + 9, 0.6f), CropFlowerViolet = new(13 * 16 + 6, 0.8f),
        // the Zeelich crops: blue pods, violet spiral fruit
        CropPodBlue = new(12 * 16 + 4, 1f), CropPodDeep = new(12 * 16 + 2, 0.9f), CropSpiralFruit = new(13 * 16 + 3, 1f), CropSpiralBand = new(4 * 16 + 4, 0.8f),
        // the kit: aluminium, slate steel, white PVC, black plastic, dark sleeper timber, cedar, soil, terracotta, the tank's blue, brass,
        // red and blue valve handles, rubber, green hose
        CropAlu = new(3 * 16 + 5, 0.9f), CropAluDark = new(3 * 16 + 3, 0.8f), CropSteel = new(11 * 16 + 4, 0.9f), CropSteelDark = new(11 * 16 + 2, 0.8f),
        CropPvc = new(3 * 16 + 7, 0.8f), CropPvcGrey = new(14 * 16 + 5, 0.8f), CropBlack = new(3 * 16 + 1, 0.5f), CropCharcoal = new(3 * 16 + 2, 0.6f),
        CropTimber = new(1 * 16 + 7, 0.8f), CropTimberDark = new(1 * 16 + 4, 0.8f), CropCedar = new(5 * 16 + 4, 0.65f), CropPlank = new(6 * 16 + 3, 0.75f),
        CropSoil = new(1 * 16 + 2, 0.55f), CropSoilLight = new(1 * 16 + 4, 0.5f), CropCompost = new(1 * 16 + 1, 0.6f),
        CropTerracotta = new(5 * 16 + 5, 0.7f), CropTankBlue = new(12 * 16 + 3, 0.9f), CropBrass = new(6 * 16 + 5, 1f),
        CropValveRed = new(4 * 16 + 6, 0.7f), CropValveBlue = new(12 * 16 + 5, 0.8f), CropRubber = new(3 * 16 + 1, 0.45f), CropHose = new(8 * 16 + 4, 0.8f),
        CropCrateGreen = new(9 * 16 + 4, 0.8f), CropCrateRed = new(4 * 16 + 5, 0.7f), CropCrateBlue = new(12 * 16 + 4, 0.8f), CropSack = new(6 * 16 + 4, 0.8f);
    // the lights, drawn as they are: the grow lights' magenta and the deep violet it washes the racks in, their diodes' blue-violet; the
    // sodium lamps' orange, amber and yellow core; the panels' lamps
    private const int CropMagenta = 15 * 16 + 10, CropViolet = 0 * 16 + 8, CropBlueViolet = 15 * 16 + 6, CropPeriwinkle = 0 * 16 + 2, CropLavender = 0 * 16 + 3,
        CropOrange = 15 * 16 + 1, CropOrange2 = 15 * 16 + 2, CropAmber = 15 * 16 + 3, CropYellow = 15 * 16 + 4, CropLampRed = 15 * 16 + 9,
        CropLampGreen = 15 * 16 + 7, CropLampCyan = 15 * 16 + 8, CropWhite = 15 * 16 + 11, CropScreen = 9 * 16 + 1;

    // a small hash for a plant's variety: 0..1 from a seed and a salt
    private static float CropRand(int seed, int salt)
    {
        unchecked
        {
            var h = (uint)(seed * 374761393 + salt * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    // ---- faces

    // a face of corners of its own (lit as the plane it is), made only if the camera can see it
    private static void CropFace(CarMesh m, Finish f, Vector3 normal, params Vector3[] corners)
    {
        if (CropSeen(normal)) HotelKit.Face(m, f, normal, corners);
    }
    // the same drawn in its colour as it is (a lamp, a glow, a display)
    private static void CropGlow(CarMesh m, int colour, Vector3 normal, params Vector3[] corners)
    {
        if (CropSeen(normal)) HotelKit.Unlit(m, colour, normal, corners);
    }
    // a thin sheet through points already made, turned to the camera (a leaf's part, a label)
    private static void CropSheet(CarMesh m, int colour, params int[] hs)
    {
        var centre = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
        m.In(hs, colour, centre + CropView * 4000);
    }
    private static void CropSheetGlow(CarMesh m, int colour, params int[] hs)
    {
        var centre = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
        m.In(hs, colour, centre + CropView * 4000, unlit: true);
    }
    private static int CropPoint(CarMesh m, Vector3 at, float light) { m.Light = light; return m.P(0, at); }

    // A box with its top edges and its upright south-east edge bevelled `b` (HotelKit.BevelBox's faces the camera sees: the top, its east and
    // south bevels, three corner facets, the east and south sides and the chamfer between them); its top, east and south faces each in a
    // finish of its own if given
    private static void CropBlock(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null, Finish? south = null, Finish? east = null)
    {
        var h = size / 2;
        float x0 = c.X - h.X, x1 = c.X + h.X, y0 = c.Y - h.Y, y1 = c.Y + h.Y, z0 = c.Z - h.Z, z1 = c.Z + h.Z, yb = y1 - b;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        var (ft, fs, fe) = (top ?? f, south ?? f, east ?? f);
        CropFace(m, ft, CropY, V(x0 + b, y1, z0 + b), V(x1 - b, y1, z0 + b), V(x1 - b, y1, z1 - b), V(x0 + b, y1, z1 - b));
        CropFace(m, fe, new(1, 1, 0), V(x1 - b, y1, z0 + b), V(x1 - b, y1, z1 - b), V(x1, yb, z1 - b), V(x1, yb, z0 + b));
        CropFace(m, fs, new(0, 1, 1), V(x0 + b, y1, z1 - b), V(x1 - b, y1, z1 - b), V(x1 - b, yb, z1), V(x0 + b, yb, z1));
        CropFace(m, f, new(1, 1, 1), V(x1 - b, y1, z1 - b), V(x1, yb, z1 - b), V(x1 - b, yb, z1));
        CropFace(m, f, new(1, 1, -1), V(x1 - b, y1, z0 + b), V(x1, yb, z0 + b), V(x1 - b, yb, z0));
        CropFace(m, f, new(-1, 1, 1), V(x0 + b, y1, z1 - b), V(x0, yb, z1 - b), V(x0 + b, yb, z1));
        CropFace(m, fe, CropX, V(x1, y0, z0 + b), V(x1, yb, z0 + b), V(x1, yb, z1 - b), V(x1, y0, z1 - b));
        CropFace(m, fs, CropZ, V(x0 + b, y0, z1), V(x0 + b, yb, z1), V(x1 - b, yb, z1), V(x1 - b, y0, z1));
        CropFace(m, f, new(1, 0, 1), V(x1, y0, z1 - b), V(x1, yb, z1 - b), V(x1 - b, yb, z1), V(x1 - b, y0, z1));
        // (the west and north bevels: seen only when the camera is above them at its slope -- a thin box low down; left off)
    }

    // A plain box's faces the camera sees: its top, east and south (a slat, a shelf's lip, a crate's side)
    // (2026-12-11, the user: "A lot of the farm models look flat and need revisiting": anything stouter than a sheet -- a leg, a post, a
    // rail, a tray -- takes a small bevel along its top and down its south-east edge, CropBlock's, so its edges catch a light of their own)
    private static void CropSlab(CarMesh m, Vector3 c, Vector3 size, Finish f, Finish? top = null, Finish? south = null, Finish? east = null)
    {
        var least = MathF.Min(size.X, MathF.Min(size.Y, size.Z));
        if (least >= 34) { CropBlock(m, c, size, Math.Clamp(least * 0.2f, 7, 16), f, top, south, east); return; }
        var h = size / 2;
        float x0 = c.X - h.X, x1 = c.X + h.X, y0 = c.Y - h.Y, y1 = c.Y + h.Y, z0 = c.Z - h.Z, z1 = c.Z + h.Z;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        CropFace(m, top ?? f, CropY, V(x0, y1, z0), V(x1, y1, z0), V(x1, y1, z1), V(x0, y1, z1));
        CropFace(m, east ?? f, CropX, V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), V(x1, y0, z1));
        CropFace(m, south ?? f, CropZ, V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1));
    }

    // A produce crate (a stacking tray of moulded plastic), its middle at `c`, its half sizes (hx, hy, hz): its east and south walls set in
    // under a proud rim (the rim's faces, its top round all four sides, the far walls' insides seen over it), two ribs up each wall, a
    // hand hole under the rim in each (drawn as it is: a hole); `open`: empty, its floor seen
    private static void CropCrate(CarMesh m, Vector3 c, float hx, float hy, float hz, Finish shell, bool open = false)
    {
        const float lip = 14, rim = 46, wall = 22;
        var dark = new Finish(shell.Colour - 2, shell.Light);
        var lit = new Finish(shell.Colour + 1, shell.Light);
        float x1 = c.X + hx, x0 = c.X - hx, z1 = c.Z + hz, z0 = c.Z - hz, y0 = c.Y - hy, y1 = c.Y + hy, yr = y1 - rim;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        // the walls under the rim
        CropFace(m, shell, CropX, V(x1 - lip, y0, z0 + lip), V(x1 - lip, yr, z0 + lip), V(x1 - lip, yr, z1 - lip), V(x1 - lip, y0, z1 - lip));
        CropFace(m, shell, CropZ, V(x0 + lip, y0, z1 - lip), V(x1 - lip, y0, z1 - lip), V(x1 - lip, yr, z1 - lip), V(x0 + lip, yr, z1 - lip));
        // the rim: its outer faces, a chamfer under its top, its top round the crate
        CropFace(m, shell, CropX, V(x1, yr, z0), V(x1, y1 - 10, z0), V(x1, y1 - 10, z1), V(x1, yr, z1));
        CropFace(m, shell, CropZ, V(x0, yr, z1), V(x1, yr, z1), V(x1, y1 - 10, z1), V(x0, y1 - 10, z1));
        CropFace(m, lit, new(1, 1, 0), V(x1, y1 - 10, z0), V(x1 - 10, y1, z0), V(x1 - 10, y1, z1 - 10), V(x1, y1 - 10, z1));
        CropFace(m, lit, new(0, 1, 1), V(x0, y1 - 10, z1), V(x1, y1 - 10, z1), V(x1 - 10, y1, z1 - 10), V(x0, y1, z1 - 10));
        CropFace(m, lit, CropY, V(x1 - wall, y1, z0), V(x1 - 10, y1, z0), V(x1 - 10, y1, z1 - 10), V(x1 - wall, y1, z1 - wall));
        CropFace(m, lit, CropY, V(x0, y1, z1 - wall), V(x1 - wall, y1, z1 - wall), V(x1 - 10, y1, z1 - 10), V(x0, y1, z1 - 10));
        CropFace(m, lit, CropY, V(x0, y1, z0), V(x1 - wall, y1, z0), V(x1 - wall, y1, z0 + wall), V(x0, y1, z0 + wall));
        CropFace(m, lit, CropY, V(x0, y1, z0 + wall), V(x0 + wall, y1, z0 + wall), V(x0 + wall, y1, z1 - wall), V(x0, y1, z1 - wall));
        // the far walls' insides
        var deep = open ? y0 + 30 : y1 - 70;
        CropFace(m, dark, CropZ, V(x0 + wall, deep, z0 + wall), V(x1 - wall, deep, z0 + wall), V(x1 - wall, y1, z0 + wall), V(x0 + wall, y1, z0 + wall));
        CropFace(m, dark, CropX, V(x0 + wall, deep, z0 + wall), V(x0 + wall, y1, z0 + wall), V(x0 + wall, y1, z1 - wall), V(x0 + wall, deep, z1 - wall));
        if (open) CropFace(m, new Finish(shell.Colour - 3, 0.6f), CropY, V(x0 + wall, deep, z0 + wall), V(x1 - wall, deep, z0 + wall), V(x1 - wall, deep, z1 - wall), V(x0 + wall, deep, z1 - wall));
        // the ribs: two up the east wall, two up the south
        foreach (var t in new[] { 0.3f, 0.7f })
        {
            var z = z0 + 2 * hz * t;
            CropFace(m, lit, CropX, V(x1, y0, z - 16), V(x1, yr, z - 16), V(x1, yr, z + 16), V(x1, y0, z + 16));
            CropFace(m, shell, CropZ, V(x1 - lip, y0, z + 16), V(x1, y0, z + 16), V(x1, yr, z + 16), V(x1 - lip, yr, z + 16));
            var x = x0 + 2 * hx * t;
            CropFace(m, lit, CropZ, V(x - 16, y0, z1), V(x + 16, y0, z1), V(x + 16, yr, z1), V(x - 16, yr, z1));
            CropFace(m, dark, CropX, V(x + 16, y0, z1 - lip), V(x + 16, yr, z1 - lip), V(x + 16, yr, z1), V(x + 16, y0, z1));
        }
        // the hand holes
        float hw = MathF.Min(70, hz * 0.3f), hh = MathF.Min(70, hx * 0.3f);
        CropGlow(m, CropBlack.Colour, CropX, V(x1 - lip + 1, yr - 44, c.Z - hw), V(x1 - lip + 1, yr - 10, c.Z - hw), V(x1 - lip + 1, yr - 10, c.Z + hw), V(x1 - lip + 1, yr - 44, c.Z + hw));
        CropGlow(m, CropBlack.Colour, CropZ, V(c.X - hh, yr - 44, z1 - lip + 1), V(c.X + hh, yr - 44, z1 - lip + 1), V(c.X + hh, yr - 10, z1 - lip + 1), V(c.X - hh, yr - 10, z1 - lip + 1));
    }

    // A turned shape (HotelKit.Lathe), only its panels the camera sees, its points made as they're needed: neighbouring rings share them, so
    // it is lit smoothly round and along
    private static void CropLathe(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, Func<int, Finish> finish, float phase = 0)
    {
        var made = new Dictionary<(int, int), int>();
        int Pt(int k, int j)
        {
            var (r, y) = profile[k];
            j = r == 0 ? 0 : ((j % n) + n) % n;
            if (made.TryGetValue((k, j), out var h)) return h;
            m.Light = finish(Math.Min(k, profile.Length - 2)).Light;
            var a = (j + phase) * MathF.Tau / n;
            return made[(k, j)] = m.P(0, origin + axis * y + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r);
        }
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if ((r0 == r1 && y0 == y1) || (r0 == 0 && r1 == 0)) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            var f = finish(k);
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f + phase) * MathF.Tau / n;
                var radial = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a));
                var outward = radial * nr + axis * ny;
                if (!CropSeen(outward)) continue;
                int[] hs = r0 == 0 ? new[] { Pt(k, 0), Pt(k + 1, j), Pt(k + 1, j + 1) }
                    : r1 == 0 ? new[] { Pt(k, j), Pt(k, j + 1), Pt(k + 1, 0) }
                    : new[] { Pt(k, j), Pt(k, j + 1), Pt(k + 1, j + 1), Pt(k + 1, j) };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                m.In(hs, f.Colour, mid + outward * 1000);
            }
        }
    }
    private static void CropTurned(CarMesh m, Vector3 foot, (float R, float Y)[] profile, int n, Finish f, float phase = 0)
        => CropLathe(m, foot, CropY, CropX, CropZ, profile, n, _ => f, phase);
    private static void CropTurned(CarMesh m, Vector3 foot, (float R, float Y)[] profile, int n, Func<int, Finish> f, float phase = 0)
        => CropLathe(m, foot, CropY, CropX, CropZ, profile, n, f, phase);

    // the same drawn unlit: a lamp's bulb, a glowing pod
    private static void CropLatheGlow(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, Func<int, int> colour)
    {
        var made = new Dictionary<(int, int), int>();
        int Pt(int k, int j)
        {
            var (r, y) = profile[k];
            j = r == 0 ? 0 : ((j % n) + n) % n;
            if (made.TryGetValue((k, j), out var h)) return h;
            var a = j * MathF.Tau / n;
            return made[(k, j)] = m.P(0, origin + axis * y + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r);
        }
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if ((r0 == r1 && y0 == y1) || (r0 == 0 && r1 == 0)) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f) * MathF.Tau / n;
                var outward = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a)) * nr + axis * ny;
                if (!CropSeen(outward)) continue;
                int[] hs = r0 == 0 ? new[] { Pt(k, 0), Pt(k + 1, j), Pt(k + 1, j + 1) }
                    : r1 == 0 ? new[] { Pt(k, j), Pt(k, j + 1), Pt(k + 1, 0) }
                    : new[] { Pt(k, j), Pt(k, j + 1), Pt(k + 1, j + 1), Pt(k + 1, j) };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                m.In(hs, colour(k), mid + outward * 1000, unlit: true);
            }
        }
    }

    // a ball (squashed or stretched upright by `tall`): a fruit, a berry, a pod's end
    private static void CropOrb(CarMesh m, Vector3 c, float r, Finish f, int n = 5, int rings = 3, float tall = 1)
    {
        var p = Enumerable.Range(0, rings + 1).Select(k =>
        {
            var t = MathF.PI * k / rings;
            return (k == 0 || k == rings ? 0f : r * MathF.Sin(t), r * tall * (1 - MathF.Cos(t)));
        }).ToArray();
        CropLathe(m, c - CropY * r * tall, CropY, CropX, CropZ, p, n, _ => f, 0.5f);
    }

    // a tube along a path (a stem, a vine, a pipe, a cane), `sides` round, its rings shared (lit round), each ring square to the path there;
    // `r` its radius at each end (a stem tapering)
    private static void CropTube(CarMesh m, Vector3[] path, float r0, float r1, Finish f, int sides = 4, float phase = 0.5f)
    {
        var made = new Dictionary<(int, int), int>();
        var frames = new (Vector3 U, Vector3 V)[path.Length];
        var prevU = Vector3.Zero;
        for (var i = 0; i < path.Length; i++)
        {
            var d = i == 0 ? path[1] - path[0] : i == path.Length - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
            d = Vector3.Normalize(d);
            var u = i == 0 ? Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY) : prevU - d * Vector3.Dot(prevU, d);
            u = Vector3.Normalize(u);
            frames[i] = (u, Vector3.Cross(d, u));
            prevU = u;
        }
        float R(int i) => r0 + (r1 - r0) * i / (path.Length - 1);
        Vector3 Dir(int i, int j) { var a = (j + phase) * MathF.Tau / sides; return frames[i].U * MathF.Cos(a) + frames[i].V * MathF.Sin(a); }
        int Pt(int i, int j)
        {
            j = ((j % sides) + sides) % sides;
            if (made.TryGetValue((i, j), out var h)) return h;
            m.Light = f.Light;
            return made[(i, j)] = m.P(0, path[i] + Dir(i, j) * R(i));
        }
        for (var i = 0; i + 1 < path.Length; i++)
            for (var j = 0; j < sides; j++)
            {
                var outward = Vector3.Normalize(Dir(i, j) + Dir(i, j + 1) + Dir(i + 1, j) + Dir(i + 1, j + 1));
                if (!CropSeen(outward)) continue;
                var hs = new[] { Pt(i, j), Pt(i, j + 1), Pt(i + 1, j + 1), Pt(i + 1, j) };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, f.Colour, mid + outward * 1000);
            }
    }
    private static void CropTube(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int sides = 4) => CropTube(m, new[] { a, b }, r, r, f, sides);

    // a tube's end closed by a cap of four facets (a pipe's end cap, a post's top)
    private static void CropCap(CarMesh m, Vector3 end, Vector3 outward, float r, Finish f, int sides = 4)
    {
        var d = Vector3.Normalize(outward);
        var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(d, u);
        CropLathe(m, end, d, u, v, new[] { (r, 0f), (r * 0.6f, r * 0.4f), (0f, r * 0.5f) }, sides, _ => f, 0.5f);
    }

    // ---- plants

    // A leaf from `b` along `dir`, `len` long, `w` wide at its widest, its edges raised `cup` over its midrib (a lettuce's; below 0 a leaf
    // folded down), its tip dropping `droop`: five points -- the base, the midrib's middle, the tip, an edge each side -- four facets, each
    // its own angle; `pb` a base point shared (a rosette's heart). `twist` rolls it about its midrib.
    private static void CropLeaf(CarMesh m, Vector3 b, Vector3 dir, float len, float w, float cup, float droop, Finish f, int pb = -1, float twist = 0, float widest = 0.45f)
    {
        var d = Vector3.Normalize(dir);
        var side = Vector3.Cross(CropY, d);
        side = side.LengthSquared() < 1e-4f ? CropX : Vector3.Normalize(side);
        var up = Vector3.Normalize(Vector3.Cross(d, side));
        if (up.Y < 0) up = -up;
        if (twist != 0) { var q = Quaternion.CreateFromAxisAngle(d, twist); side = Vector3.Transform(side, q); up = Vector3.Transform(up, q); }
        var mid = b + d * len * 0.5f + up * (len * 0.06f) - CropY * droop * 0.3f;
        var tip = b + d * len - CropY * droop;
        var at = b + d * len * widest - CropY * droop * widest * widest;
        var l = at + side * w / 2 + up * cup;
        var r = at - side * w / 2 + up * cup;
        m.Light = f.Light;
        if (pb < 0) pb = m.P(0, b);
        int pm = m.P(0, mid), pt = m.P(0, tip), pl = m.P(0, l), pr = m.P(0, r);
        CropSheet(m, f.Colour, pb, pl, pm); CropSheet(m, f.Colour, pb, pm, pr); CropSheet(m, f.Colour, pm, pl, pt); CropSheet(m, f.Colour, pm, pt, pr);
    }

    // A big leaf (a squash's, a cabbage's wrapper, a chard's): lobed -- its midrib three points, two edges each side, a notch between them --
    // eight points, six facets
    private static void CropBigLeaf(CarMesh m, Vector3 b, Vector3 dir, float len, float w, float cup, float droop, Finish f, int pb = -1, Finish? rib = null)
    {
        var d = Vector3.Normalize(dir);
        var side = Vector3.Cross(CropY, d);
        side = side.LengthSquared() < 1e-4f ? CropX : Vector3.Normalize(side);
        var up = Vector3.Normalize(Vector3.Cross(d, side));
        if (up.Y < 0) up = -up;
        Vector3 Along(float t) => b + d * len * t - CropY * droop * t * t + up * (len * 0.1f * MathF.Sin(MathF.PI * t));
        m.Light = f.Light;
        if (pb < 0) pb = m.P(0, b);
        int m1 = m.P(0, Along(0.35f)), m2 = m.P(0, Along(0.7f)), tip = m.P(0, Along(1));
        int l1 = m.P(0, Along(0.25f) + side * w * 0.42f + up * cup), r1 = m.P(0, Along(0.25f) - side * w * 0.42f + up * cup);
        int l2 = m.P(0, Along(0.6f) + side * w * 0.5f + up * cup * 1.2f), r2 = m.P(0, Along(0.6f) - side * w * 0.5f + up * cup * 1.2f);
        var c = f.Colour;
        var cr = (rib ?? f).Colour;
        CropSheet(m, cr, pb, l1, m1); CropSheet(m, c, pb, m1, r1);
        CropSheet(m, c, m1, l1, l2, m2); CropSheet(m, cr, m1, m2, r2, r1);
        CropSheet(m, c, m2, l2, tip); CropSheet(m, c, m2, tip, r2);
    }

    // A blade (a corn leaf, a leek's, an onion's, a grass): a strip from `b` along `dir` arching over, `w` wide tapering to its tip, twisting a
    // little as it goes -- each quad its own angle
    private static void CropBlade(CarMesh m, Vector3 b, Vector3 dir, float len, float w, float droop, Finish f, int segs = 3, float twist = 0.35f)
    {
        var d = Vector3.Normalize(dir);
        var side0 = Vector3.Cross(CropY, d);
        side0 = side0.LengthSquared() < 1e-4f ? CropX : Vector3.Normalize(side0);
        m.Light = f.Light;
        var prev = (L: -1, R: -1);
        for (var i = 0; i <= segs; i++)
        {
            var t = (float)i / segs;
            var c = b + d * len * t - CropY * droop * t * t;
            if (i == segs)
            {
                var tip = m.P(0, c);
                CropSheet(m, f.Colour, prev.L, prev.R, tip);
                break;
            }
            var side = Vector3.Transform(side0, Quaternion.CreateFromAxisAngle(d, twist * t));
            var half = w / 2 * (1 - 0.75f * t);
            var cur = (L: m.P(0, c + side * half), R: m.P(0, c - side * half));
            if (i > 0) CropSheet(m, f.Colour, prev.L, prev.R, cur.R, cur.L);
            prev = cur;
        }
    }

    // A rosette (a lettuce, a chard, a beet's top): `outer` leaves spreading from a shared heart, `inner` more upright ones over them, the
    // outer in `fo`, the inner in `fi`; `lift` how steeply the outer ones rise; `seed` turns and varies it
    private static void CropRosette(CarMesh m, Vector3 c, float r, int outer, int inner, Finish fo, Finish fi, int seed, float lift = 0.45f, float cup = 0.25f, Finish? top = null)
    {
        var heart = CropPoint(m, c + CropY * r * 0.1f, fo.Light);
        var turn = CropRand(seed, 1) * MathF.Tau;
        for (var k = 0; k < outer; k++)
        {
            var a = turn + k * MathF.Tau / outer + (CropRand(seed, k + 10) - 0.5f) * 0.5f;
            var dir = new Vector3(MathF.Cos(a), lift, MathF.Sin(a));
            var len = r * (0.85f + 0.3f * CropRand(seed, k + 20));
            CropLeaf(m, c + CropY * r * 0.1f, dir, len, len * 0.8f, len * cup, len * 0.25f, fo, heart);
        }
        for (var k = 0; k < inner; k++)
        {
            var a = turn + (k + 0.5f) * MathF.Tau / inner;
            var dir = new Vector3(MathF.Cos(a) * 0.6f, 1.1f, MathF.Sin(a) * 0.6f);
            var len = r * 0.62f;
            CropLeaf(m, c + CropY * r * 0.1f, dir, len, len * 0.85f, len * 0.3f, len * 0.05f, k == 0 && top is { } t ? t : fi, heart);
        }
    }

    // A canopy: a crop's leaves seen from above as one lumpy sheet -- a grid of points over (x0..x1, z0..z1) shared by its tiles (lit softly,
    // each point's normal its own), raised by `height(x, z)` over y (the heads, rows or bushes as bumps), each tile a colour of its own
    // (`colour(i, j)`: the leaves' greens, their folds darker, those catching the lamps lighter). Its edges' tiles are left to the plants
    // standing round it (their leaves give the silhouette). The cheap way to a full tray: a whole tier of heads for some eighty points.
    private static void CropCanopy(CarMesh m, float x0, float x1, float z0, float z1, float y, int nx, int nz, Func<float, float, float> height, Func<int, int, int> colour, float light = 0.9f)
    {
        var g = new int[nx + 1, nz + 1];
        m.Light = light;
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= nz; j++)
            {
                float x = x0 + (x1 - x0) * i / nx, z = z0 + (z1 - z0) * j / nz;
                g[i, j] = m.P(0, new Vector3(x, y + height(x, z), z));
            }
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < nz; j++)
            {
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                // (a quad bent along one diagonal or the other, by turns: two triangles, each its own slope)
                if (((i + j) & 1) == 0) { m.In(new[] { hs[0], hs[1], hs[2] }, colour(i, j), mid + CropY * 4000); m.In(new[] { hs[0], hs[2], hs[3] }, colour(i, j), mid + CropY * 4000); }
                else { m.In(new[] { hs[0], hs[1], hs[3] }, colour(i, j), mid + CropY * 4000); m.In(new[] { hs[1], hs[2], hs[3] }, colour(i, j), mid + CropY * 4000); }
            }
    }
    // a bump for a canopy: a head of radius r and height h at (cx, cz), smooth (cosine) to nothing at its edge
    private static float CropBump(float x, float z, float cx, float cz, float r, float h)
    {
        var d = MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / r;
        return d >= 1 ? 0 : h * (0.5f + 0.5f * MathF.Cos(d * MathF.PI));
    }
    // a leaf colour for a canopy's tile: mostly the crop's own `base` (its step varied by the tile), now and then a darker fold, the odd one
    // lit by the lamps (`lit`)
    private static Func<int, int, int> CropLeafTiles(int seed, int @base, int lit, int spread = 3)
        => (i, j) =>
        {
            var r = CropRand(seed + i * 31, j * 17 + 5);
            if (r < 0.12f) return lit;
            if (r < 0.3f) return @base - 2;
            return @base + (int)(CropRand(seed + j * 13, i * 7 + 3) * spread);
        };

    // A hedge of foliage: a grid of points standing along x = `x` from z0 to z1 and y0 to y1 (leaning `lean` east per unit up), pushed east
    // by `bulge(z, y)`: a row of vines on their strings seen from the east as one lumpy wall of leaves, its points shared (lit softly, each its
    // own normal), each tile a colour of its own
    private static void CropHedge(CarMesh m, float x, float z0, float z1, float y0, float y1, int nz, int ny, Func<float, float, float> bulge, Func<int, int, int> colour, float light = 0.9f, float lean = 0)
    {
        var g = new int[nz + 1, ny + 1];
        m.Light = light;
        for (var i = 0; i <= nz; i++)
            for (var j = 0; j <= ny; j++)
            {
                float z = z0 + (z1 - z0) * i / nz, y = y0 + (y1 - y0) * j / ny;
                g[i, j] = m.P(0, new Vector3(x + lean * (y - y0) + bulge(z, y), y, z));
            }
        for (var i = 0; i < nz; i++)
            for (var j = 0; j < ny; j++)
            {
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                var c = colour(i, j);
                if (((i + j) & 1) == 0) { m.In(new[] { hs[0], hs[1], hs[2] }, c, mid + CropView * 4000); m.In(new[] { hs[0], hs[2], hs[3] }, c, mid + CropView * 4000); }
                else { m.In(new[] { hs[0], hs[1], hs[3] }, c, mid + CropView * 4000); m.In(new[] { hs[1], hs[2], hs[3] }, c, mid + CropView * 4000); }
            }
    }

    // A pane of light (the engine's see-through polygon: what is behind it keeps its brightness and takes the pane's ramp -- `ramp`'s): a lamp's
    // light falling on what is under it, through points already made, turned to the camera
    private static void CropPane(CarMesh m, int ramp, params int[] hs)
    {
        var p = hs.Select(m.At).ToArray();
        var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
        if (Vector3.Dot(n, CropView) < 0) hs = hs.Reverse().ToArray();
        m.Raw(hs, ramp * 16, CarMesh.SeeThrough);
    }
    // A cone of a lamp's light: from a ring round `top` (rt) down to an oval round `bottom` (rx across x, rz along z), `n` sides -- only its
    // sides towards the camera, so what is under the lamp is washed in `ramp` once
    private static void CropLightCone(CarMesh m, Vector3 top, float rt, Vector3 bottom, float rx, float rz, int ramp, int n = 6)
    {
        var made = new Dictionary<(int, int), int>();
        int Pt(int ring, int j)
        {
            j = ((j % n) + n) % n;
            if (made.TryGetValue((ring, j), out var h)) return h;
            var a = (j + 0.5f) * MathF.Tau / n;
            var at = ring == 0 ? top + new Vector3(rt * MathF.Cos(a), 0, rt * MathF.Sin(a)) : bottom + new Vector3(rx * MathF.Cos(a), 0, rz * MathF.Sin(a));
            m.Light = 0;
            return made[(ring, j)] = m.P(0, at);
        }
        for (var j = 0; j < n; j++)
        {
            var a = (j + 1) * MathF.Tau / n;
            var outward = new Vector3(MathF.Cos(a), 0.3f, MathF.Sin(a));
            if (!CropSeen(outward)) continue;
            CropPane(m, ramp, Pt(0, j), Pt(0, j + 1), Pt(1, j + 1), Pt(1, j));
        }
    }

    // A pod (a bean's, a Zeelich pod plant's): a slim turned shape from `top` hanging along `dir`, `len` long, `r` at its widest, its tip
    // drawn in `tip` (a glow) if given
    private static void CropPod(CarMesh m, Vector3 top, Vector3 dir, float len, float r, Finish f, int tip = -1, int n = 5)
    {
        var d = Vector3.Normalize(dir);
        var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(d, u);
        var profile = new[] { (0f, 0f), (r * 0.55f, len * 0.12f), (r, len * 0.4f), (r * 0.8f, len * 0.72f), (r * 0.35f, len * 0.92f), (0f, len) };
        if (tip < 0) { CropLathe(m, top, d, u, v, profile, n, _ => f); return; }
        CropLathe(m, top, d, u, v, profile[..5], n, _ => f);
        CropLatheGlow(m, top, d, u, v, new[] { profile[4], profile[5] }, n, _ => tip);
    }

    // A corkscrew (a Zeelich spiral fruit, a bean's tendril): a tube wound `turns` times round `axis` from `b`, `len` long, its coil `R` round
    // tapering to the tip, `r` thick
    private static void CropSpiral(CarMesh m, Vector3 b, Vector3 axis, float len, float R, float turns, float r, Finish f, int steps = 10, float phase = 0)
    {
        var d = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? CropX : CropY));
        var v = Vector3.Cross(d, u);
        var path = Enumerable.Range(0, steps + 1).Select(k =>
        {
            var t = (float)k / steps;
            var a = phase + t * turns * MathF.Tau;
            return b + d * len * t + (u * MathF.Cos(a) + v * MathF.Sin(a)) * R * (1 - 0.6f * t);
        }).ToArray();
        CropTube(m, path, r, r * 0.45f, f, 3);
    }

    // A head's outer leaves spilling over a tray's front (the canopy's silhouette there): `n` leaves of three points from a shared heart at
    // `c`, fanned from `from` to `to` (radians round y: 0 east, pi/2 south), each dropping over the edge
    private static void CropFrill(CarMesh m, Vector3 c, float r, int n, float from, float to, Finish f, int seed, Finish? odd = null)
    {
        var heart = CropPoint(m, c, f.Light);
        for (var k = 0; k < n; k++)
        {
            var a = from + (to - from) * (k + 0.5f) / n + (CropRand(seed, k) - 0.5f) * 0.3f;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var side = new Vector3(-d.Z, 0, d.X);
            var len = r * (0.8f + 0.4f * CropRand(seed, k + 7));
            var ff = k == n / 2 && odd is { } o ? o : f;
            m.Light = ff.Light;
            int pl = m.P(0, c + d * len * 0.5f + side * len * 0.38f + CropY * len * 0.12f), pt = m.P(0, c + d * len - CropY * len * 0.35f), pr = m.P(0, c + d * len * 0.5f - side * len * 0.38f + CropY * len * 0.12f);
            CropSheet(m, ff.Colour, heart, pl, pt); CropSheet(m, ff.Colour, heart, pt, pr);
        }
    }

    // A net pot in a gutter's hole: its black rim ring showing round a plant's foot
    private static void CropNetPot(CarMesh m, Vector3 c, float r)
        => CropTurned(m, c - CropY * 10, new[] { (r, 0f), (r * 1.08f, 14f), (r * 0.8f, 18f) }, 6, CropBlack);

    // ---- lights

    // A grow light bar (an LED bar under a shelf or hung over a bed): a slim aluminium housing along x from x0 to x1, at height y, its middle
    // at z; its diodes' face along its south side and its underside's front edge glowing magenta, a strip of blue-violet diodes along it
    private static void CropLedBarX(CarMesh m, float x0, float x1, float y, float z, float deep = 70, float high = 44)
    {
        CropFace(m, CropAluDark, CropY, new(x0, y + high, z - deep / 2), new(x1, y + high, z - deep / 2), new(x1, y + high, z + deep / 2), new(x0, y + high, z + deep / 2));
        CropFace(m, CropAlu, CropX, new(x1, y + high * 0.3f, z - deep / 2), new(x1, y + high, z - deep / 2), new(x1, y + high, z + deep / 2), new(x1, y + high * 0.3f, z + deep / 2));
        // (its south face: the housing's top third, the lit lens under it sloping in to the underside)
        CropFace(m, CropAlu, CropZ, new(x0, y + high * 0.78f, z + deep / 2), new(x1, y + high * 0.78f, z + deep / 2), new(x1, y + high, z + deep / 2), new(x0, y + high, z + deep / 2));
        CropGlow(m, CropMagenta, new(0, -0.4f, 1), new(x0, y + high * 0.78f, z + deep / 2), new(x1, y + high * 0.78f, z + deep / 2), new(x1, y, z + deep / 2 - 6), new(x0, y, z + deep / 2 - 6));
    }
    // the same along z (a bar over a bed running north-south): its east face the lit one
    private static void CropLedBarZ(CarMesh m, float z0, float z1, float y, float x, float deep = 70, float high = 44)
    {
        CropFace(m, CropAluDark, CropY, new(x - deep / 2, y + high, z0), new(x + deep / 2, y + high, z0), new(x + deep / 2, y + high, z1), new(x - deep / 2, y + high, z1));
        CropFace(m, CropAlu, CropZ, new(x - deep / 2, y + high * 0.3f, z1), new(x - deep / 2, y + high, z1), new(x + deep / 2, y + high, z1), new(x + deep / 2, y + high * 0.3f, z1));
        CropFace(m, CropAlu, CropX, new(x + deep / 2, y + high * 0.78f, z0), new(x + deep / 2, y + high * 0.78f, z1), new(x + deep / 2, y + high, z1), new(x + deep / 2, y + high, z0));
        CropGlow(m, CropMagenta, new(1, -0.4f, 0), new(x + deep / 2, y + high * 0.78f, z0), new(x + deep / 2, y + high * 0.78f, z1), new(x + deep / 2 - 6, y, z1), new(x + deep / 2 - 6, y, z0));
    }

    // A sodium lamp (HPS) hung on its chains from `hook` (a bar's underside): a gull-wing reflector of hammered aluminium, `len` long along z,
    // its ridge and two wings each bent twice, its end plates; under it the long bulb glowing orange to its yellow core; its cord. Returns
    // the bulb's middle.
    private static Vector3 CropSodiumLamp(CarMesh m, Vector3 hook, float drop, float len = 520, float wide = 380)
    {
        var top = hook - CropY * drop;
        // the chains: a link's worth of thin steel each side, from the hook out to the hood's ends
        foreach (var s in new[] { -1f, 1f })
            CropTube(m, new[] { hook, top + CropZ * s * len * 0.35f + CropY * 20 }, 6, 6, CropSteelDark, 3);
        float hl = len / 2, hw = wide / 2;
        // the wing's section: ridge (0, 0), bend (0.45, -0.1), edge (1, -0.45) -- times hw across, the hood's depth down
        const float depth = 170;
        var section = new[] { (X: 0f, Y: 0f), (X: 0.35f, Y: -0.08f), (X: 0.7f, Y: -0.32f), (X: 1f, Y: -0.62f) };
        foreach (var s in new[] { -1f, 1f })
            for (var k = 0; k + 1 < section.Length; k++)
            {
                var (ax, ay) = section[k];
                var (bx, by) = section[k + 1];
                Vector3 A(float z) => top + new Vector3(s * ax * hw, ay * depth, z);
                Vector3 B(float z) => top + new Vector3(s * bx * hw, by * depth, z);
                var normal = Vector3.Normalize(new Vector3(s * (ay - by) * depth, (bx - ax) * hw, 0));
                CropFace(m, k == 1 ? CropAlu : CropAluDark, normal, A(-hl), A(hl), B(hl), B(-hl));
            }
        // the end plate (the south one: the north one faces away)
        foreach (var s in new[] { -1f, 1f })
            CropFace(m, CropAluDark, CropZ, top + new Vector3(0, 0, hl), top + new Vector3(s * 0.7f * hw, -0.32f * depth, hl), top + new Vector3(s * hw, -0.62f * depth, hl), top + new Vector3(0, -0.62f * depth, hl));
        // its glowing inside seen under the edges: the lit underside of the wings (the reflector's mirror) and the bulb
        var under = -depth * 0.62f;
        CropGlow(m, CropAmber, new(0.3f, 0.2f, 1), top + new Vector3(-hw * 0.95f, under + 6, hl - 4), top + new Vector3(hw * 0.95f, under + 6, hl - 4), top + new Vector3(hw * 0.6f, under + 40, hl - 4), top + new Vector3(-hw * 0.6f, under + 40, hl - 4));
        var bulb = top + new Vector3(0, under - 40, 0);
        CropLatheGlow(m, bulb - CropZ * hl * 0.8f, CropZ, CropX, CropY,
            new[] { (0f, 0f), (34f, 40f), (46f, hl * 0.8f), (34f, hl * 1.6f - 40), (0f, hl * 1.6f) }, 6,
            k => k is 0 or 3 ? CropOrange2 : CropYellow);
        // its socket at the north end, the cord up a chain
        CropOrb(m, bulb - CropZ * (hl * 0.75f + 20), 30, CropBlack, 5, 2);
        return bulb;
    }

    // A pool of a lamp's light on the leaves or soil under it: a soft glow of faces round `c`, brightest in the middle (unlit: drawn as
    // they are), laid on whatever is at `c`'s height
    private static void CropLightPool(CarMesh m, Vector3 c, float rx, float rz, int inner, int outer)
    {
        var ring = Enumerable.Range(0, 8).Select(k => { var a = k * MathF.Tau / 8; return c + new Vector3(rx * MathF.Cos(a), 0, rz * MathF.Sin(a)); }).ToArray();
        var core = Enumerable.Range(0, 8).Select(k => { var a = k * MathF.Tau / 8; return c + new Vector3(rx * 0.5f * MathF.Cos(a), 2, rz * 0.5f * MathF.Sin(a)); }).ToArray();
        var hr = ring.Select(p => m.P(0, p)).ToArray();
        var hc = core.Select(p => m.P(0, p)).ToArray();
        for (var k = 0; k < 8; k++)
            m.In(new[] { hr[k], hr[(k + 1) % 8], hc[(k + 1) % 8], hc[k] }, outer, c + CropY * 1000, unlit: true);
        var mid = m.P(0, c + CropY * 3);
        for (var k = 0; k < 8; k++) m.In(new[] { hc[k], hc[(k + 1) % 8], mid }, inner, c + CropY * 1000, unlit: true);
    }

    // ---- beds

    // A raised bed's frame of timber sleepers: its west, north, east and south boards (each its top and the faces the camera sees, a seam
    // along them between two sleepers), from (x0, z0) to (x1, z1), `high` tall, `thick` boards; its corner posts capped. The soil inside its
    // own (CropSoilBed).
    private static void CropBedFrame(CarMesh m, float x0, float x1, float z0, float z1, float high, float thick, Finish wood, Finish? post = null)
    {
        var t = thick;
        const float b = 14;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        // the north and west boards: their tops and their inner (south / east) faces over the soil, seen past the rims
        CropFace(m, wood, CropY, V(x0 + t, high, z0), V(x1 - t, high, z0), V(x1 - t, high, z0 + t), V(x0 + t, high, z0 + t));
        CropFace(m, CropTimberDark, CropZ, V(x0 + t, high * 0.4f, z0 + t), V(x1 - t, high * 0.4f, z0 + t), V(x1 - t, high, z0 + t), V(x0 + t, high, z0 + t));
        CropFace(m, wood, CropY, V(x0, high, z0 + t), V(x0 + t, high, z0 + t), V(x0 + t, high, z1 - t), V(x0, high, z1 - t));
        CropFace(m, CropTimberDark, CropX, V(x0 + t, high * 0.4f, z0 + t), V(x0 + t, high, z0 + t), V(x0 + t, high, z1 - t), V(x0 + t, high * 0.4f, z1 - t));
        // the east and south boards: their tops, a bevel along their outer edges, their outer faces, a dark seam along each between its two
        // sleepers
        CropFace(m, wood, CropY, V(x1 - t, high, z0 + t), V(x1 - b, high, z0 + t), V(x1 - b, high, z1 - t), V(x1 - t, high, z1 - t));
        CropFace(m, wood, new(1, 1, 0), V(x1 - b, high, z0 + t), V(x1, high - b, z0 + t), V(x1, high - b, z1 - t), V(x1 - b, high, z1 - t));
        CropFace(m, wood, CropX, V(x1, 0, z0 + t), V(x1, high - b, z0 + t), V(x1, high - b, z1 - t), V(x1, 0, z1 - t));
        CropFace(m, wood, CropY, V(x0 + t, high, z1 - t), V(x1 - t, high, z1 - t), V(x1 - t, high, z1 - b), V(x0 + t, high, z1 - b));
        CropFace(m, wood, new(0, 1, 1), V(x0 + t, high, z1 - b), V(x1 - t, high, z1 - b), V(x1 - t, high - b, z1), V(x0 + t, high - b, z1));
        CropFace(m, wood, CropZ, V(x0 + t, 0, z1), V(x1 - t, 0, z1), V(x1 - t, high - b, z1), V(x0 + t, high - b, z1));
        CropGlow(m, CropTimberDark.Colour, CropX, V(x1 + 1, high * 0.5f - 6, z0 + t), V(x1 + 1, high * 0.5f + 6, z0 + t), V(x1 + 1, high * 0.5f + 6, z1 - t), V(x1 + 1, high * 0.5f - 6, z1 - t));
        CropGlow(m, CropTimberDark.Colour, CropZ, V(x0 + t, high * 0.5f - 6, z1 + 1), V(x1 - t, high * 0.5f - 6, z1 + 1), V(x1 - t, high * 0.5f + 6, z1 + 1), V(x0 + t, high * 0.5f + 6, z1 + 1));
        // the corner posts, a little taller, the south-east one chamfered
        var p = post ?? CropTimberDark;
        foreach (var (cx, cz) in new[] { (x1 - t / 2, z0 + t / 2), (x0 + t / 2, z1 - t / 2), (x0 + t / 2, z0 + t / 2) })
            CropSlab(m, V(cx, (high + 40) / 2, cz), V(t + 10, high + 40, t + 10), p);
        CropBlock(m, V(x1 - t / 2, (high + 40) / 2, z1 - t / 2), V(t + 16, high + 40, t + 16), 12, p);
    }
    // the soil in a bed: tiles in its browns, mottled, at height y (between the boards)
    private static void CropSoilBed(CarMesh m, float x0, float x1, float z0, float z1, float y, int seed)
    {
        float lx = x1 - x0, lz = z1 - z0;
        int nu = Math.Max(1, (int)MathF.Round(lx / 600)), nv = Math.Max(1, (int)MathF.Round(lz / 700));
        HotelKit.Tiles(m, CropSoil, CropY, new(x0, y, z0), new(x1, y, z0), new(x1, y, z1), new(x0, y, z1), nu, nv,
            (i, j) => (CropRand(seed + i * 7, j) * 4) switch { < 1.2f => 1 * 16 + 1, < 2.6f => 1 * 16 + 2, < 3.5f => 1 * 16 + 3, _ => 1 * 16 + 4 });
    }

    // A drip line along a bed (black tube on the soil, an emitter at each plant): from `a` to `b`
    private static void CropDripLine(CarMesh m, Vector3 a, Vector3 b, IEnumerable<Vector3> emitters)
    {
        CropTube(m, a, b, 9, CropRubber, 3);
        foreach (var e in emitters) CropFace(m, CropValveBlue, CropY, e + new Vector3(-14, 22, -14), e + new Vector3(14, 22, -14), e + new Vector3(14, 22, 14), e + new Vector3(-14, 22, 14));
    }
}

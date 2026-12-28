using System.Numerics;

namespace LBAAssembler.Terrain.Moon;

// The things the moon base's people carry, push and work at, modelled with normals (HotelKit, ModelKit): each at the origin of its own, on
// its foot, its front to +z, put where it goes by `Put`. Their colours are the base's own bricks' -- the teal frames and black decks of its
// trolleys, the brown boards and black coil of its cable drums, the slatted crates -- with the one bright thing each that says whose it is.
internal static class MoonGear
{
    public static readonly Finish White = new(56, 0.6f), Linen = new(58, 0.45f), Cream = new(39, 0.5f), Grey = new(53, 0.7f), Steel = new(212, 0.95f), Chrome = new(186, 0.5f), Teal = new(179, 0.95f),
        Deck = new(48, 0.35f), Black = new(209, 0.45f), Rubber = new(48, 0.45f), Wood = new(19, 0.8f), WoodPale = new(33, 0.7f), Brass = new(100, 0.85f), Gold = new(103, 0.8f),
        Red = new(67, 0.65f), Rust = new(83, 0.7f), Orange = new(86, 0.5f), Blue = new(195, 0.75f), BluePale = new(202, 0.4f), Green = new(147, 0.8f), Sea = new(150, 0.7f), Paper = new(42, 0.4f),
        Card = new(60, 0.3f), Brown = new(22, 0.75f), Sand = new(37, 0.6f), Tea = new(24, 0.4f), Water = new(203, 0.4f), Velvet = new(65, 0.6f), Glass = new(174, 0.1f), Leather = new(18, 0.8f), Yellow = new(105, 0.6f);
    public const int GlowRed = 73, GlowAmber = 243, GlowYellow = 245, Flame = 244, FlameHeart = 246, Ink = 49, InkRed = 70, GlowTeal = 175;

    public static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    public static Vector3 V(float x, float y, float z) => new(x, y, z);

    // what `make` makes, turned `yaw` (degrees, +z towards +x), then leaning `pitch` (its top towards +z) and `roll` (towards +x), then at `at`
    public static void Put(CarMesh m, Vector3 at, Action make, float yaw = 0, float pitch = 0, float roll = 0)
    {
        var from = m.Count;
        make();
        const float d = MathF.PI / 180;
        var q = Quaternion.CreateFromAxisAngle(Y, yaw * d) * Quaternion.CreateFromAxisAngle(X, pitch * d) * Quaternion.CreateFromAxisAngle(Z, -roll * d);
        m.MoveFrom(from, v => Vector3.Transform(v, q) + at);
    }

    // ---- small shapes
    // a drum on its axis: flat ends, its edges rounded off
    public static void Round(CarMesh m, Vector3 c, Vector3 axis, float r, float w, Finish side, Finish? end = null, int n = 10, float edge = 0.16f)
    {
        var u = MathF.Abs(axis.Y) > 0.9f ? X : Y;
        u = Vector3.Normalize(u - axis * Vector3.Dot(u, axis));
        var v = Vector3.Cross(axis, u);
        float h = w / 2, b = MathF.Min(r * edge, h * 0.5f);
        var e = end ?? side;
        if (b < 2) HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r, -h), (r, -h), (r, h), (r, h), (0f, h) }, n, k => k is 0 or 4 ? e : side);
        else HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r - b, -h), (r - b, -h), (r, b - h), (r, h - b), (r - b, h), (r - b, h), (0f, h) }, n, k => k is 0 or 6 ? e : side);
    }
    // a flat patch, in its colour as it is
    public static void Mark(CarMesh m, int colour, Vector3 normal, params Vector3[] at) => HotelKit.Unlit(m, colour, normal, at);
    public static void Tube(CarMesh m, float r, Finish f, int n, params Vector3[] path) => ModelKit.Tube(m, path, r, n, f);
    // a path bent smoothly through its corners (Catmull-Rom), `steps` to a stretch
    public static Vector3[] Curve(int steps, params Vector3[] p)
    {
        var list = new List<Vector3>();
        for (var i = 0; i + 1 < p.Length; i++)
            for (var s = 0; s < steps; s++)
            {
                Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
                var t = (float)s / steps;
                list.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t));
            }
        list.Add(p[^1]);
        return list.ToArray();
    }

    // ---- wheels
    // a rubber tyre on a grey hub, turning about x, its cap and three pale bolts on its outer face (`out`: 1 +x, -1 -x), so it is seen to turn
    public static void Wheel(CarMesh m, Vector3 c, float r, float w, float o, int n = 10)
    {
        float h = w / 2;
        HotelKit.Lathe(m, c, X * o, Y, Z, new[] { (0f, -h * 0.5f), (r * 0.6f, -h), (r * 0.9f, -h), (r, -h * 0.4f), (r, h * 0.4f), (r * 0.9f, h), (r * 0.62f, h), (r * 0.62f, h), (0f, h * 0.7f) }, n, k => k is 0 or 7 ? Grey : Rubber);
        HotelKit.Lathe(m, c + X * o * h, X * o, Y, Z, new[] { (r * 0.24f, -4f), (r * 0.2f, 7f), (0f, 9f) }, 6, _ => Steel);
        for (var k = 0; k < 3; k++)
        {
            float a = k * MathF.Tau / 3, wide = 0.27f;
            Mark(m, 61, X * o, new[] { (-wide, 0.66f), (wide, 0.66f), (wide, 0.86f), (-wide, 0.86f) }.Select(q => c + X * o * (w / 2 + 1) + new Vector3(0, MathF.Cos(a + q.Item1), MathF.Sin(a + q.Item1)) * r * q.Item2).ToArray());
        }
    }

    // ---- crates, boxes
    // the base's slatted crate: four posts, the slats between them standing proud of the dark inside, a lid of three boards
    public static void Slatted(CarMesh m, float w, float h, float d, int slats = 4)
    {
        var dark = new Finish(49, 0.2f);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Face(m, dark, Z * s, V(-w / 2 + 14, 0, s * (d / 2 - 12)), V(w / 2 - 14, 0, s * (d / 2 - 12)), V(w / 2 - 14, h - 10, s * (d / 2 - 12)), V(-w / 2 + 14, h - 10, s * (d / 2 - 12)));
            HotelKit.Face(m, dark, X * s, V(s * (w / 2 - 12), 0, -d / 2 + 14), V(s * (w / 2 - 12), 0, d / 2 - 14), V(s * (w / 2 - 12), h - 10, d / 2 - 14), V(s * (w / 2 - 12), h - 10, -d / 2 + 14));
        }
        for (var k = 0; k < slats; k++)
        {
            float y = h * (k + 0.46f) / slats, t = h / slats * 0.33f, lit = 0.85f - 0.06f * (k & 1);
            foreach (var s in new[] { -1f, 1f })
            {
                HotelKit.Face(m, Pale with { Light = lit }, V(0, 0.15f, s), V(-w / 2 + 24, y - t, s * (d / 2 - 1)), V(w / 2 - 24, y - t, s * (d / 2 - 1)), V(w / 2 - 24, y + t, s * (d / 2 - 3)), V(-w / 2 + 24, y + t, s * (d / 2 - 3)));
                HotelKit.Face(m, Pale with { Light = lit }, V(s, 0.15f, 0), V(s * (w / 2 - 1), y - t, -d / 2 + 24), V(s * (w / 2 - 1), y - t, d / 2 - 24), V(s * (w / 2 - 3), y + t, d / 2 - 24), V(s * (w / 2 - 3), y + t, -d / 2 + 24));
            }
        }
        foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                HotelKit.Face(m, Pale, X * x, V(x * (w / 2 + 3), 0, z * d / 2), V(x * (w / 2 + 3), 0, z * (d / 2 - 28)), V(x * (w / 2 + 3), h, z * (d / 2 - 28)), V(x * (w / 2 + 3), h, z * d / 2));
                HotelKit.Face(m, Pale, Z * z, V(x * w / 2, 0, z * (d / 2 + 3)), V(x * (w / 2 - 28), 0, z * (d / 2 + 3)), V(x * (w / 2 - 28), h, z * (d / 2 + 3)), V(x * w / 2, h, z * (d / 2 + 3)));
            }
        for (var k = -1; k <= 1; k++) HotelKit.HardBox(m, V(0, h - 4, d * 0.33f * k), V(w + 4, 18, d * 0.3f), Pale with { Light = k == 0 ? 0.8f : 0.88f });
    }
    private static readonly Finish Pale = new(229, 0.85f);
    // a parcel in brown paper: string both ways, a bow, a label
    public static void Parcel(CarMesh m, float w, float h, float d, Finish paper, int cord, bool ribbon)
    {
        HotelKit.BevelBox(m, V(0, h / 2, 0), V(w, h, d), 12, paper, null);
        HotelKit.Face(m, paper, -Y, V(-w / 2, 0, -d / 2), V(w / 2, 0, -d / 2), V(w / 2, 0, d / 2), V(-w / 2, 0, d / 2));
        var t = ribbon ? 15f : 5f;
        void Band(bool alongX)
        {
            Vector3 P(float a, float y, float b) => alongX ? V(a, y, b) : V(b, y, a);
            var half = alongX ? w / 2 : d / 2;
            var n = alongX ? X : Z;
            Mark(m, cord, Y, P(-half + 10, h + 2, -t), P(half - 10, h + 2, -t), P(half - 10, h + 2, t), P(-half + 10, h + 2, t));
            foreach (var s in new[] { -1f, 1f }) Mark(m, cord, n * s, P(s * (half + 2), 0, -t), P(s * (half + 2), h - 8, -t), P(s * (half + 2), h - 8, t), P(s * (half + 2), 0, t));
        }
        Band(true); Band(false);
        foreach (var s in new[] { -1f, 1f })
        {
            var loop = Curve(3, V(0, h + 4, 0), V(s * 34, h + 34, 12), V(s * 58, h + 14, 0), V(s * 30, h + 6, -10), V(0, h + 4, 0));
            Tube(m, ribbon ? 9 : 5, new Finish(cord - 3, 0.5f), 4, loop);
        }
        Mark(m, 61, Y, V(w * 0.14f, h + 3, d * 0.12f), V(w * 0.42f, h + 3, d * 0.12f), V(w * 0.42f, h + 3, d * 0.4f), V(w * 0.14f, h + 3, d * 0.4f));
        for (var k = 0; k < 2; k++) Mark(m, Ink, Y, V(w * 0.18f, h + 4, d * (0.2f + 0.09f * k)), V(w * 0.38f, h + 4, d * (0.2f + 0.09f * k)), V(w * 0.38f, h + 4, d * (0.225f + 0.09f * k)), V(w * 0.18f, h + 4, d * (0.225f + 0.09f * k)));
    }

    // ---- trolleys: the base's own (its bricks'): a teal frame, a black deck, tube handles; the wheels apart (they turn)
    public const float TrolleyDeck = 172, TrolleyBar = 640, WheelR = 66, AxleZ = 235;
    public static void Trolley(CarMesh m)
    {
        const float w = 218, d = 340;
        HotelKit.BevelBox(m, V(0, TrolleyDeck - 28, 0), V(2 * w, 40, 2 * d), 10, Teal, Deck);
        HotelKit.HardBox(m, V(0, TrolleyDeck - 5, 0), V(2 * w - 60, 8, 2 * d - 60), Deck);
        foreach (var s in new[] { -1f, 1f })
        {
            // (a fork over each wheel)
            foreach (var z in new[] { -AxleZ, AxleZ })
            {
                HotelKit.HardBox(m, V(s * 160, 98, z), V(14, 80, 46), Steel);
            }
        }
        // the handle: one tube up from the back corners, bent back at the top to the hands; a cross tube
        Tube(m, 17, Sea, 6, Curve(2, V(-186, TrolleyDeck - 10, -d + 22), V(-186, 420, -d + 14), V(-180, 590, -d - 18), V(-130, TrolleyBar, -d - 40), V(0, TrolleyBar, -d - 44), V(130, TrolleyBar, -d - 40), V(180, 590, -d - 18), V(186, 420, -d + 14), V(186, TrolleyDeck - 10, -d + 22)));
        Tube(m, 12, Sea, 5, V(-184, 400, -d + 14), V(184, 400, -d + 14));
    }
    public static void Axle(CarMesh m, float z)
    {
        foreach (var s in new[] { -1f, 1f }) Wheel(m, V(s * 184, WheelR, z), WheelR, 34, s);
    }

    // ---- the mess
    // a pot: a rounded steel belly, a rolled rim, two handles; what is in it at `full` of its height
    public static void Pot(CarMesh m, float r, float h, Finish f, Finish stew, float full = 0.72f, int n = 14)
    {
        HotelKit.Turned(m, default, new[] { (0f, 0f), (r * 0.86f, 0f), (r, h * 0.12f), (r, h * 0.92f), (r * 1.06f, h * 0.96f), (r * 1.06f, h), (r * 0.95f, h), (r * 0.93f, h * 0.94f), (r * 0.93f, h * full) }, n, f);
        HotelKit.Lathe(m, V(0, h * full, 0), Y, X, Z, new[] { (r * 0.93f, 0f), (r * 0.5f, 5f), (0f, 8f) }, n, _ => stew);
        foreach (var s in new[] { -1f, 1f })
            Tube(m, r * 0.07f, Black, 5, Curve(2, V(s * r * 0.98f, h * 0.72f, -r * 0.3f), V(s * r * 1.26f, h * 0.76f, -r * 0.2f), V(s * r * 1.26f, h * 0.76f, r * 0.2f), V(s * r * 0.98f, h * 0.72f, r * 0.3f)));
    }
    // a mug, a tin bowl
    public static void Mug(CarMesh m, float r, float h, Finish f, Finish? drink = null, int n = 8)
    {
        HotelKit.Turned(m, default, new[] { (0f, 0f), (r * 0.8f, 0f), (r * 0.92f, h * 0.12f), (r, h), (r * 0.86f, h), (r * 0.82f, h * 0.75f) }, n, f);
        HotelKit.Lathe(m, V(0, h * 0.75f, 0), Y, X, Z, new[] { (r * 0.82f, 0f), (0f, 2f) }, n, _ => drink ?? Tea);
        Tube(m, r * 0.16f, f, 4, Curve(2, V(r * 0.95f, h * 0.8f, 0), V(r * 1.6f, h * 0.66f, 0), V(r * 1.5f, h * 0.3f, 0), V(r * 0.88f, h * 0.24f, 0)));
    }
    public static void Bowl(CarMesh m, float r, Finish f, int n = 10) =>
        HotelKit.Turned(m, default, new[] { (0f, 0f), (r * 0.5f, 0f), (r * 0.9f, r * 0.28f), (r, r * 0.5f), (r * 0.92f, r * 0.5f), (r * 0.8f, r * 0.3f), (0f, r * 0.14f) }, n, f);

    // the tea trolley, its handle at -z: two shelves on four posts, a rail round the top one; an urn, cups, a tin; its wheels apart
    public const float TeaTop = 540, TeaBar = 660, TeaAxle = 205, TeaWheel = 58;
    public static void TeaTrolley(CarMesh m)
    {
        const float w = 190, d = 285;
        foreach (var (y, f) in new[] { (210f, Wood), (TeaTop, Wood) })
        {
            HotelKit.BevelBox(m, V(0, y - 16, 0), V(2 * w + 20, 32, 2 * d + 20), 9, f, new Finish(21, 0.7f));
        }
        foreach (var x in new[] { -w, w })
            foreach (var z in new[] { -d, d }) HotelKit.Turned(m, V(x, 96, z), new[] { (15f, 0f), (15f, 470f), (21f, 490f), (15f, 512f), (0f, 520f) }, 6, Brass);
        Tube(m, 8, Brass, 4, V(-w, TeaTop + 46, -d), V(-w, TeaTop + 46, d), V(w, TeaTop + 46, d), V(w, TeaTop + 46, -d));
        Tube(m, 15, Brass, 5, Curve(2, V(-w, TeaTop, -d), V(-w + 6, 620, -d - 30), V(-w + 40, TeaBar, -d - 52), V(0, TeaBar, -d - 56), V(w - 40, TeaBar, -d - 52), V(w - 6, 620, -d - 30), V(w, TeaTop, -d)));
        // the urn: a copper belly on three feet, a lid with a knob, a tap with a red handle, a chimney of steam at its top
        Put(m, V(0, TeaTop, 105), () =>
        {
            HotelKit.Turned(m, default, new[] { (78f, 0f), (70f, 14f), (96f, 34f), (118f, 90f), (122f, 180f), (112f, 236f), (84f, 262f), (84f, 270f), (70f, 286f), (30f, 300f), (16f, 304f), (18f, 326f), (0f, 336f) }, 12, new Finish(85, 0.75f));
            foreach (var s in new[] { -1f, 1f }) Tube(m, 9, Black, 4, V(s * 116, 210, 0), V(s * 156, 214, 0), V(s * 156, 150, 0), V(s * 120, 140, 0));
            Tube(m, 11, Brass, 5, V(0, 64, 108), V(0, 62, 156), V(0, 44, 160));
            HotelKit.HardBox(m, V(0, 82, 146), V(34, 12, 12), Red);
        });
        // cups on their saucers in two rows, a plate of biscuits; below, spare cups upside down, the tin of leaves and a teapot
        foreach (var (x, z) in new[] { (-120f, -60f), (120f, -60f), (-120f, -180f), (0f, -180f) }) Put(m, V(x, TeaTop, z), () => Cup(m));
        Put(m, V(118, TeaTop, -186), () =>
        {
            HotelKit.Turned(m, default, new[] { (44f, 0f), (60f, 10f), (0f, 9f) }, 9, BluePale);
            for (var k = 0; k < 4; k++) { var a = k * MathF.Tau / 4; HotelKit.Turned(m, V(26 * MathF.Cos(a), 9, 26 * MathF.Sin(a)), new[] { (18f, 0f), (16f, 10f), (0f, 12f) }, 6, Sand); }
        });
        Put(m, V(-96, 210, 120), () => { HotelKit.Turned(m, default, new[] { (58f, 0f), (58f, 98f) }, 8, Green); HotelKit.Turned(m, default, new[] { (61f, 98f), (61f, 116f), (0f, 124f) }, 8, Brass); });
        Put(m, V(70, 210, 90), () =>
        {
            HotelKit.Orb(m, V(0, 62, 0), 66, White, 8, 4, 0.9f);
            HotelKit.Orb(m, V(0, 126, 0), 13, White, 5, 3);
            Tube(m, 13, White, 5, V(56, 50, 0), V(92, 66, 0), V(112, 104, 0));
            Tube(m, 9, White, 4, V(-58, 92, 0), V(-104, 88, 0), V(-98, 38, 0), V(-58, 34, 0));
        });
        foreach (var (x, z) in new[] { (110f, -90f), (-56f, -190f) })
            HotelKit.Turned(m, V(x, 210, z), new[] { (30f, 0f), (27f, 38f), (0f, 41f) }, 6, White);
    }
    // a cup of tea on its saucer
    public static void Cup(CarMesh m)
    {
        HotelKit.Turned(m, default, new[] { (26f, 0f), (47f, 9f), (0f, 8f) }, 8, White);
        HotelKit.Turned(m, V(0, 8, 0), new[] { (17f, 0f), (27f, 40f), (22f, 38f) }, 7, White);
        HotelKit.Lathe(m, V(0, 40, 0), Y, X, Z, new[] { (24f, 0f), (0f, 1f) }, 7, _ => Tea);
        Tube(m, 5, White, 3, V(25, 40, 0), V(43, 34, 0), V(20, 18, 0));
    }
    public static void TeaWheels(CarMesh m, float z)
    {
        foreach (var s in new[] { -1f, 1f }) Wheel(m, V(s * 172, TeaWheel, z), TeaWheel, 28, s, 8);
    }

    // ---- the cable drum, on its rim: two boards' discs, the black coil between; its axis along x
    public const float DrumR = 300, DrumHalf = 165;
    public static void CableDrum(CarMesh m)
    {
        const int n = 18;
        foreach (var s in new[] { -1f, 1f })
        {
            // (a rim of its own, the boards across it in browns, a bolted steel plate at the middle)
            Round(m, V(s * (DrumHalf - 18), 0, 0), X, DrumR, 36, Wood, Wood, n, 0.05f);
            for (var k = -2; k <= 2; k++)
            {
                float z = k * 104f, half = MathF.Sqrt(MathF.Max(0, 278f * 278 - (MathF.Abs(z) + 46) * (MathF.Abs(z) + 46))), wide = MathF.Sqrt(MathF.Max(0, 278f * 278 - MathF.Max(0, MathF.Abs(z) - 46) * MathF.Max(0, MathF.Abs(z) - 46)));
                float up = k <= 0 ? half : wide, down = k <= 0 ? wide : half;
                if (k == 0) up = down = half;
                HotelKit.Face(m, new Finish(k % 2 == 0 ? 21 : 19, 0.8f), X * s, V(s * (DrumHalf + 3), up, z - 46), V(s * (DrumHalf + 3), down, z + 46), V(s * (DrumHalf + 3), -down, z + 46), V(s * (DrumHalf + 3), -up, z - 46));
            }
            Round(m, V(s * (DrumHalf + 8), 0, 0), X, 70, 14, Steel, null, 10);
            Round(m, V(s * (DrumHalf + 17), 0, 0), X, 30, 8, Black, null, 8);
            for (var k = 0; k < 4; k++) { var a = k * MathF.Tau / 4 + 0.4f; Round(m, V(s * (DrumHalf + 8), 210 * MathF.Cos(a), 210 * MathF.Sin(a)), X, 15, 14, Chrome, null, 6); }
        }
        // the coil: turn on turn of tube
        var profile = new List<(float, float)>();
        for (var k = 0; k < 7; k++) { var x = -DrumHalf + 36 + k * 37f; profile.Add((214, x + 3)); profile.Add((232, x + 18)); }
        profile.Add((214, DrumHalf - 36));
        HotelKit.Lathe(m, default, X, Y, Z, profile.ToArray(), n, _ => Rubber);
    }

    // ---- the laundry
    // a wicker basket, oval, full of white liners (or gloves)
    public static void Basket(CarMesh m, float w, float d, float h, bool gloves)
    {
        HotelKit.Lathe(m, default, Y, X * w, Z * d, new[] { (0f, 0f), (0.78f, 0f), (0.86f, h * 0.18f), (0.95f, h * 0.6f), (1f, h * 0.92f), (1.05f, h * 0.96f), (1.05f, h * 1.04f), (0.94f, h * 1.04f), (0.9f, h * 0.8f) }, 14, k => k is 4 or 5 or 6 ? new Finish(33, 0.7f) : (k & 1) == 0 ? new Finish(36, 0.6f) : new Finish(34, 0.65f));
        foreach (var s in new[] { -1f, 1f }) Tube(m, 11, new Finish(33, 0.7f), 5, Curve(2, V(s * w * 0.99f, h * 0.9f, -d * 0.36f), V(s * w * 1.12f, h * 1.24f, -d * 0.2f), V(s * w * 1.12f, h * 1.24f, d * 0.2f), V(s * w * 0.99f, h * 0.9f, d * 0.36f)));
        if (gloves)
        {
            foreach (var (x, z, yaw, f) in new[] { (-0.45f, -0.2f, 20f, Orange), (0.1f, 0.3f, 130f, Blue), (0.48f, -0.15f, 250f, White), (-0.1f, -0.3f, 300f, Orange), (0.3f, 0.35f, 60f, Blue), (-0.4f, 0.35f, 190f, White) })
                Put(m, V(x * w, h * 0.86f, z * d), () => Glove(m, f), yaw, -20);
            return;
        }
        // (the liners: soft folds heaped over the rim, a sleeve hanging out)
        HotelKit.Cushion(m, V(-w * 0.2f, h * 1.0f, 0), V(w * 0.62f, h * 0.36f, d * 0.72f), 2.4f, Linen, 9, 4);
        HotelKit.Cushion(m, V(w * 0.34f, h * 1.02f, d * 0.12f), V(w * 0.5f, h * 0.3f, d * 0.6f), 2.2f, White, 8, 4);
        HotelKit.Cushion(m, V(w * 0.05f, h * 1.16f, -d * 0.16f), V(w * 0.46f, h * 0.24f, d * 0.5f), 2.2f, Linen, 8, 4);
        Tube(m, 24, Linen, 6, Curve(2, V(w * 0.3f, h * 1.2f, d * 0.5f), V(w * 0.36f, h * 1.12f, d * 1.06f), V(w * 0.38f, h * 0.62f, d * 1.16f)));
    }
    // a glove lying on its back: a palm, four fingers, a thumb, a cuff
    public static void Glove(CarMesh m, Finish f)
    {
        HotelKit.Cushion(m, V(0, 18, 0), V(38, 18, 42), 3, f, 8, 4);
        for (var k = 0; k < 4; k++) ModelKit.Tube(m, new[] { V(-27 + k * 18, 18, 34), V(-31 + k * 21, 22, 62), V(-34 + k * 23, 14, 86 - MathF.Abs(k - 1.5f) * 8) }, 10, 4, f);
        ModelKit.Tube(m, new[] { V(30, 18, -8), V(56, 22, 12), V(66, 14, 30) }, 11, 4, f);
        HotelKit.Lathe(m, V(0, 18, -36), -Z, X * 40, Y * 20, new[] { (0.8f, 0f), (1f, 14f), (1.06f, 34f), (0.8f, 34f), (0f, 24f) }, 8, _ => Grey);
    }

    // ---- suits
    // the base's spacesuit's glass helmet, standing on its ring: a collar, a glass bowl you see through, the light on it
    public static void Helmet(CarMesh m, float r)
    {
        HotelKit.Turned(m, default, new[] { (r * 0.7f, 0f), (r * 0.98f, 0f), (r * 1.04f, r * 0.1f), (r * 1.04f, r * 0.22f), (r * 0.94f, r * 0.3f), (r * 0.7f, r * 0.3f) }, 14, Chrome);
        for (var k = 0; k < 4; k++) { var a = k * MathF.Tau / 4 + 0.78f; HotelKit.HardBox(m, V(r * 1.04f * MathF.Cos(a), r * 0.16f, r * 1.04f * MathF.Sin(a)), V(r * 0.16f, r * 0.2f, r * 0.16f), Orange); }
        // the bowl: panes (see-through), its upper half and its sides
        const int n = 10, rows = 4;
        Vector3 P(int j, int i)
        {
            float a = j * MathF.Tau / n, t = -0.35f + (MathF.PI / 2 + 0.35f) * i / rows;
            return V(r * 0.98f * MathF.Cos(t) * MathF.Cos(a), r * 0.62f + r * 0.98f * MathF.Sin(t), r * 0.98f * MathF.Cos(t) * MathF.Sin(a));
        }
        var ring = Enumerable.Range(0, rows).Select(i => Enumerable.Range(0, n).Select(j => m.P(0, P(j, i))).ToArray()).ToArray();
        var top = m.P(0, P(0, rows));
        for (var i = 0; i + 1 < rows; i++)
            for (var j = 0; j < n; j++) Glassy(m, new[] { ring[i][j], ring[i][(j + 1) % n], ring[i + 1][(j + 1) % n], ring[i + 1][j] }, V(0, r * 0.62f, 0));
        for (var j = 0; j < n; j++) Glassy(m, new[] { ring[^1][j], ring[^1][(j + 1) % n], top }, V(0, r * 0.62f, 0));
        // (a window's light on it)
        Vector3 On(float a, float t) => V(r * MathF.Cos(t) * MathF.Cos(a), r * 0.62f + r * MathF.Sin(t), r * MathF.Cos(t) * MathF.Sin(a));
        foreach (var (a0, a1, t0, t1) in new[] { (0.5f, 0.78f, 0.62f, 0.95f), (0.86f, 0.98f, 0.58f, 0.86f) })
            Mark(m, 191, On((a0 + a1) / 2, (t0 + t1) / 2) - V(0, r * 0.62f, 0), On(a0, t0), On(a1, t0), On(a1, t1), On(a0, t1));
    }
    // a pane: seen through from the side that faces the eye only
    public static void Glassy(CarMesh m, int[] hs, Vector3 inside, int colour = 187)
    {
        Vector3 a = m.At(hs[0]), b = m.At(hs[1]), c = m.At(hs[2]);
        var n = Vector3.Cross(b - a, c - a);
        var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
        // (wound as CarMesh.Out winds a face: its Newell normal out)
        var outward = Vector3.Dot(n, mid - inside) > 0;
        m.Raw(outward ? hs : hs.Reverse().ToArray(), colour, CarMesh.SeeThrough);
    }

    // ---- light
    // a candle in a tin dish
    public static void Candle(CarMesh m, float r, float h)
    {
        HotelKit.Turned(m, default, new[] { (0f, 0f), (r * 2f, 0f), (r * 2.5f, r * 0.7f), (r * 2.3f, r * 0.7f), (r * 1.9f, r * 0.2f), (r, r * 0.2f) }, 10, Brass);
        HotelKit.Turned(m, V(0, r * 0.2f, 0), new[] { (r * 1.15f, 0f), (r, r * 0.6f), (r, h * 0.92f), (r * 0.8f, h), (0f, h * 0.96f) }, 8, Cream);
        Tube(m, r * 0.26f, Cream, 4, V(r, h * 0.94f, 0), V(r * 1.08f, h * 0.6f, r * 0.2f));
        m.Light = 0.2f; m.Box(0, V(0, h + r * 0.35f, 0), V(r * 0.14f, r * 0.7f, r * 0.14f), Ink);
    }
    // its flame: a drop of light, a paler heart (its own bone: it leans)
    public static void FlameDrop(CarMesh m, float r, float h)
    {
        void Drop(float k, int colour)
        {
            const int n = 6;
            var foot = m.P(0, V(0, h * (1 - k) * 0.3f, 0));
            var a = Enumerable.Range(0, n).Select(j => m.P(0, V(r * k * MathF.Cos(j * MathF.Tau / n), h * 0.3f, r * k * MathF.Sin(j * MathF.Tau / n)))).ToArray();
            var tip = m.P(0, V(0, h * (0.35f + 0.65f * k), 0));
            for (var j = 0; j < n; j++)
            {
                m.Out(new[] { a[j], a[(j + 1) % n], tip }, colour, V(0, h * 0.35f, 0), true);
                m.Out(new[] { a[j], a[(j + 1) % n], foot }, colour, V(0, h * 0.35f, 0), true);
            }
        }
        Drop(1, 242); Drop(0.62f, 245);
    }
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.CrystalLift;

// The crystal lift's bodies (CrystalLift): its round plate, and what it rides in and lands among.
// On an entity of the lift's own (CitadelProps.InstallOwn), the scenes' actors:
//   - TemplePlate: the round plate set flush in the floor of the Dark Monk's temple (scene 93) -- the temple's grey-green granite, a
//     bronze ring let into it, eight bronze studs round its rim, the temple's turquoise in its middle; PlateHigh thick, its origin at its
//     underside's middle. Its box is the two cells by two it lies in, so he stands on it wherever he is over the well;
//   - TempleCollar: the floor round it, those four cells' -- the granite cut to a round well, a bronze kerb at its lip, the well's wall
//     going down into the dark -- drawn into the background as the floor's bricks are; its origin the well's middle at the floor's level;
//   - CorePlate: the same plate where it lands in the spiral's core on Volcano Island (scene CrystalLift.Scene), in that island's colours:
//     its warm grey stone, its gold, a boss of red crystal.
// In Volcano Island's own object file, placed as the island's decor (CrystalLift.InstallCore) -- there in the race too:
//   - Floor: the core's floor, a round pavement of red crystal, faceted, a dark socket in its middle where the plate comes to rest;
//   - Wall: the ring of red crystal spires round it, two rows deep, each a six-sided prism leaning a little outward to a point;
//   - Tube: a length of the tube the plate rides in -- twelve slim rods round hoops of grey metal, a cage a body can be seen through --
//     stacked from over the ring up through the spiral's turns; TubeMouth its lowest length, belled out, with a gold lip.
internal static class CrystalLiftProps
{
    public const int TemplePlate = 1, TempleCollar = 2, CorePlate = 3;
    public const int PlateRadius = 430, PlateHigh = 48, WellRadius = 442, WellDeep = 256;
    private const string What = "the crystal lift";

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // ---- the temple's finishes (BallroomProps.Temple's: the granite's greys, the bronze, the plaques' turquoise)
    private static readonly Finish Granite = new(3 * 16 + 2, 0.8f), GraniteLight = new(3 * 16 + 3, 0.8f), GraniteDeep = new(3 * 16 + 1, 0.7f),
        Bronze = new(6 * 16 + 2, 0.8f), BronzeDeep = new(6 * 16 + 1, 0.7f), BronzeLight = new(6 * 16 + 4, 0.8f),
        Turquoise = new(10 * 16 + 7, 0.75f), TurquoiseDeep = new(10 * 16 + 3, 0.8f);
    // ---- Volcano Island's (its palette: ramp 3 a warm grey, 4 the crystals' dark red, 5 their bright red, 6 gold, 10 and 11 slate greys)
    private static readonly Finish Stone = new(3 * 16 + 4, 0.8f), StoneLight = new(3 * 16 + 6, 0.8f), StoneDeep = new(3 * 16 + 2, 0.7f),
        Gold = new(6 * 16 + 4, 0.9f), GoldDeep = new(6 * 16 + 2, 0.8f), GoldLight = new(6 * 16 + 6, 0.9f),
        Red = new(4 * 16 + 4, 1f), RedDeep = new(4 * 16 + 2, 0.9f), RedLight = new(5 * 16 + 3, 1f), RedTip = new(5 * 16 + 5, 1f),
        Steel = new(11 * 16 + 4, 1f), SteelDeep = new(11 * 16 + 2, 0.9f), SteelLight = new(10 * 16 + 7, 0.9f);

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (TemplePlate, "the temple's round lift plate", h => Plate(h, Granite, GraniteLight, GraniteDeep, Bronze, BronzeDeep, BronzeLight, Turquoise, TurquoiseDeep, true),
            new short[] { -512, 0, -512, 512, PlateHigh, 512 }),
        // (the collar: look only, its box out of reach under the floor)
        (TempleCollar, "the round well's collar in the temple's floor", Collar, new short[] { -512, -32000, -512, 512, -31990, 512 }),
        (CorePlate, "the lift's plate in the spiral's core", h => Plate(h, Stone, StoneLight, StoneDeep, Gold, GoldDeep, GoldLight, Red, RedLight, false),
            new short[] { -PlateRadius, 0, -PlateRadius, PlateRadius, PlateHigh, PlateRadius }),
    };
    public static string Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log;
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    // A round plate: from its skirt up over a bevelled rim, a band of stone, a ring of metal let in between two grooves, a second band,
    // a groove, and a low boss in the middle; studs of metal round the rim. All of it at or under PlateHigh: he stands on its box's top.
    private static Body Plate(byte[] header, Finish stone, Finish stoneLight, Finish stoneDeep, Finish metal, Finish metalDeep, Finish metalLight, Finish boss, Finish bossDeep, bool interior)
    {
        var m = Mesh("the lift's plate");
        const float top = PlateHigh, r = PlateRadius;
        var profile = new (float R, float Y)[]
        {
            // (the skirt: in the temple's well only the rim's own edge -- a skirt there would be drawn over the collar's near side)
            (r, interior ? top - 20 : top - 260), (r, top - 14), (r - 12, top),   // the skirt, the rim's bevel
            (r - 80, top), (r - 86, top - 8), (r - 92, top - 8),           // the outer band, a groove
            (r - 100, top - 1), (r - 128, top - 1), (r - 136, top - 8),    // the metal ring, proud of the groove
            (r - 142, top - 8), (r - 148, top), (150, top),                // a groove, the inner band
            (142, top - 9), (128, top - 9), (118, top - 2), (60, top), (0, top),   // a groove, the boss
        };
        Finish Band(int k) => k switch
        {
            0 => stoneDeep, 1 => stoneLight, 2 => stone, 3 or 4 => stoneDeep, 5 => metalDeep, 6 => metal, 7 => metalDeep, 8 or 9 => stoneDeep, 10 => stone,
            11 or 12 => metalDeep, 13 => bossDeep, _ => boss,
        };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, profile, 24, Band, 0.5f);
        // (the stone's bands flecked: a wedge in eight a shade apart, so the flat top isn't one colour)
        for (var k = 0; k < 8; k++)
        {
            float a0 = (k * 45f + 6) * MathF.PI / 180, a1 = (k * 45f + 39) * MathF.PI / 180;
            Vector3 At(float rr, float a) => new(MathF.Cos(a) * rr, top + 0.6f, MathF.Sin(a) * rr);
            HotelKit.Face(m, k % 2 == 0 ? stoneLight : stoneDeep, Y, At(r - 150, a0), At(r - 150, a1), At(152, a1), At(152, a0));
        }
        // the studs round the rim (low domes), and four marks on the metal ring at the quarters
        for (var k = 0; k < 8; k++)
        {
            var a = (k * 45f + 22.5f) * MathF.PI / 180;
            var c = new Vector3(MathF.Cos(a) * (r - 46), top - 9, MathF.Sin(a) * (r - 46));
            HotelKit.Lathe(m, c, Y, X, Z, new[] { (20f, 0f), (20f, 3f), (15f, 7f), (8f, 9f), (0f, 9f) }, 6, j => j < 1 ? metalDeep : j < 3 ? metal : metalLight);
        }
        return interior ? Culled(m, header) : m.ToBody(header);
    }

    // (the interiors' camera never turns: from the south-east, above -- the faces it never sees left out)
    private static Body Culled(CarMesh m, byte[] header)
    {
        var way = Vector3.Normalize(new Vector3(1, 0.8f, 1));
        m.CullUnseen(n => n.LengthSquared() < 1e-9f || Vector3.Dot(Vector3.Normalize(n), way) > -0.04f);
        return m.ToBody(header);
    }

    // The collar: the four cells' floor round the well (granite, flecked in sectors), the bronze kerb at the well's lip, the well's wall
    // down into the dark (its far side is what the camera sees)
    private static Body Collar(byte[] header)
    {
        var m = Mesh("the well's collar");
        const int n = 24;
        const float kerbOut = WellRadius + 34, kerbHigh = 9;
        Vector3 Round(float r, int k, float y) { var a = k * MathF.Tau / n; return new(MathF.Cos(a) * r, y, MathF.Sin(a) * r); }
        // (a point on the cells' square edge along the same ray)
        Vector3 Square(int k) { var a = k * MathF.Tau / n; float c = MathF.Cos(a), s = MathF.Sin(a); var t = 512 / MathF.Max(MathF.Abs(c), MathF.Abs(s)); return new(c * t, 0, s * t); }
        // (the floor's own stone is dark and lit from the side: an upward face in the granite's shades at full light is a pale slab)
        int[] tones = { 3 * 16 + 1, 3 * 16 + 0, 3 * 16 + 1, 3 * 16 + 1, 3 * 16 + 0, 3 * 16 + 1 };
        Vector3 Edge(int k, float half) => Square(k) * (half / 512);
        for (var k = 0; k < n; k++)
        {
            var stone = new Finish(tones[(k * 5 + k / 3) % tones.Length], 0.3f);
            // (to the cells' edge only where the ray's square is outside the kerb: a bronze line let in near the edge, the well in a frame)
            HotelKit.Face(m, stone, Y, Round(kerbOut, k, 0), Round(kerbOut, k + 1, 0), Edge(k + 1, 478), Edge(k, 478));
            HotelKit.Face(m, new Finish(6 * 16 + 1, 0.45f), Y, Edge(k, 478), Edge(k + 1, 478), Edge(k + 1, 492), Edge(k, 492));
            HotelKit.Face(m, stone, Y, Edge(k, 492), Edge(k + 1, 492), Square(k + 1), Square(k));
        }
        // the kerb: up from the floor, over, and down to the well's lip
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (kerbOut, 0f), (kerbOut - 8, kerbHigh), (WellRadius + 8, kerbHigh), (WellRadius, 0f) }, n,
            k => k == 0 ? BronzeDeep : k == 1 ? new Finish(6 * 16 + 2, 0.55f) : BronzeDeep);
        // the well's wall, facing in: lit near its lip, darker down
        var depths = new[] { 0f, -70f, -160f, -WellDeep };
        for (var d = 0; d + 1 < depths.Length; d++)
            for (var k = 0; k < n; k++)
            {
                var f = d == 0 ? new Finish(3 * 16 + 2, 0.5f) : d == 1 ? new Finish(3 * 16 + 1, 0.4f) : new Finish(3 * 16 + 0, 0.3f);
                m.Light = f.Light;
                var hs = new[] { m.P(0, Round(WellRadius, k, depths[d])), m.P(0, Round(WellRadius, k + 1, depths[d])), m.P(0, Round(WellRadius, k + 1, depths[d + 1])), m.P(0, Round(WellRadius, k, depths[d + 1])) };
                m.In(hs, f.Colour, new Vector3(0, (depths[d] + depths[d + 1]) / 2, 0));
            }
        // (no bottom: the plate is always in it, and a bottom a layer down shows past the cells' near edges)
        return Culled(m, header);
    }

    // ================================================================================================================================
    // Volcano Island's decor (bodies for its object file)

    public const float FloorRadius = 1000, WallInner = 1020, WallOuter = 1420, TubeRadius = 540, TubeLength = 4000;

    private static uint Hash(int a, int b) { var h = (uint)(a * 73856093) ^ (uint)(b * 19349663); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }
    private static float Rand(int a, int b) => (Hash(a, b) & 0xFFFF) / 65535f;

    // The floor: its origin its top's middle (the level he walks at: the decor's box's top). Rings of facets a little up and down from
    // that level -- never over it by more than a few units -- each its own shade of the crystal's red; the socket in the middle, a
    // dished ring of dark stone edged in gold; a skirt down into the ground at its edge.
    public static Body Floor(byte[] header)
    {
        var m = Mesh("the core's crystal floor");
        const int n = 20;
        var radii = new[] { 470f, 600f, 760f, 900f, FloorRadius };
        var ring = new int[radii.Length][];
        for (var i = 0; i < radii.Length; i++)
        {
            ring[i] = new int[n];
            for (var k = 0; k < n; k++)
            {
                var a = (k + (i % 2) * 0.5f) * MathF.Tau / n;
                var dip = i == 0 || i == radii.Length - 1 ? 0 : -6 - 16 * Rand(i * 31 + k, 7);
                m.Light = 1;
                ring[i][k] = m.P(0, new Vector3(MathF.Cos(a) * radii[i], dip, MathF.Sin(a) * radii[i]));
            }
        }
        int[] reds = { 4 * 16 + 2, 4 * 16 + 3, 4 * 16 + 4, 4 * 16 + 3, 5 * 16 + 2, 4 * 16 + 5, 4 * 16 + 2, 5 * 16 + 3 };
        for (var i = 0; i + 1 < radii.Length; i++)
            for (var k = 0; k < n; k++)
            {
                // (two triangles a facet: the rings are half a step out of line with each other)
                int a = ring[i][k], b = ring[i][(k + 1) % n];
                int c = i % 2 == 0 ? ring[i + 1][k] : ring[i + 1][(k + 1) % n];
                int d = i % 2 == 0 ? ring[i + 1][(k + n - 1) % n] : ring[i + 1][k];
                var up = new Vector3(0, 5000, 0);
                m.In(new[] { a, b, c }, reds[Hash(i, k) % reds.Length], m.At(a) + up);
                m.In(new[] { a, c, d }, reds[Hash(i + 9, k) % reds.Length], m.At(a) + up);
            }
        // the skirt
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (FloorRadius + 40, -900f), (FloorRadius + 20, -40f), (FloorRadius, 0f) }, n, k => k == 0 ? RedDeep : Red, 0);
        // the socket: gold lip, a dished stone ring, the dark under the plate
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (470f, 0f), (462f, 6f), (448f, 6f), (440f, -4f), (300f, -10f), (0f, -10f) }, n,
            k => k == 0 ? GoldDeep : k == 1 ? GoldLight : k == 2 ? Gold : k == 3 ? StoneDeep : new Finish(3 * 16 + 1, 0.5f), 0);
        return m.ToBody(header);
    }

    // The wall: `count` spires of the ring, from spire `from` (the ring is four bodies of six: a body's points are few), each a six-sided prism from under the
    // ground up to a point, leaning out; an inner row close set and tall, an outer row lower between them, shards at their feet.
    public const int WallSpires = 24;
    public static Body Wall(byte[] header, int from, int count)
    {
        var m = Mesh("the core's crystal wall");
        for (var s = from; s < from + count; s++)
        {
            var a = s * MathF.Tau / WallSpires;
            var outward = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var along = new Vector3(-outward.Z, 0, outward.X);
            // the inner row: its foot's inner side at WallInner
            var r0 = 150 + 50 * Rand(s, 1);
            // (low to the south, where the ring's shot looks in over it -- CrystalLift's camera zone -- rising round to the north)
            var near = MathF.Pow((1 + MathF.Sin(a)) / 2, 1.6f);
            var tall = (2500 + 1500 * Rand(s, 2)) * (1 - near) + (430 + 260 * Rand(s, 2)) * near;
            var lean = 0.10f + 0.16f * Rand(s, 3);
            var side = (Rand(s, 4) - 0.5f) * 0.28f;
            Spire(m, outward * (WallInner + r0) + along * ((Rand(s, 5) - 0.5f) * 60), Vector3.Normalize(Y + outward * lean + along * side), r0, tall, 380 + 240 * Rand(s, 6) - 150 * near, s);
            // the outer row, between this one and the next
            var a2 = (s + 0.5f) * MathF.Tau / WallSpires;
            var out2 = new Vector3(MathF.Cos(a2), 0, MathF.Sin(a2));
            var r2 = 130 + 60 * Rand(s, 11);
            Spire(m, out2 * (WallOuter - r2 - 40 * Rand(s, 12)), Vector3.Normalize(Y + out2 * (0.3f + 0.25f * Rand(s, 13)) + new Vector3(-out2.Z, 0, out2.X) * ((Rand(s, 14) - 0.5f) * 0.4f)),
                r2, (1500 + 1300 * Rand(s, 15)) * (1 - near) + (360 + 240 * Rand(s, 15)) * near, 300 + 200 * Rand(s, 16) - 120 * near, s + 100);
            // a shard at the inner row's foot, every other spire, leaning in over the floor's edge a little
            if (s % 2 == 0 && near < 0.45f)
                Spire(m, outward * (WallInner + 10) + along * 130, Vector3.Normalize(Y * 1.2f - outward * 0.25f + along * 0.5f), 52, 420 + 260 * Rand(s, 21), 150, s + 200, sink: 200);
        }
        return m.ToBody(header);
    }

    // a crystal: six sides round `axis` from `sink` under `foot` to `tall` along it, a point `tip` beyond; its sides' shades by the way each faces
    private static void Spire(CarMesh m, Vector3 foot, Vector3 axis, float r, float tall, float tip, int seed, float sink = 1100)
    {
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.X) < 0.8f ? X : Z));
        var v = Vector3.Cross(axis, u);
        var phase = Rand(seed, 40) * MathF.Tau;
        // (each side its own points: hard edges, a facet a shade)
        var corners0 = new Vector3[6]; var corners1 = new Vector3[6];
        for (var i = 0; i < 6; i++)
        {
            var ang = phase + i * MathF.PI / 3;
            var off = (u * MathF.Cos(ang) + v * MathF.Sin(ang)) * r;
            corners0[i] = foot - axis * sink + off * 1.12f; corners1[i] = foot + axis * tall + off * 0.86f;
        }
        var point = foot + axis * (tall + tip) + u * ((Rand(seed, 41) - 0.5f) * r * 0.6f);
        var centre = foot + axis * (tall / 2);
        for (var i = 0; i < 6; i++)
        {
            var j = (i + 1) % 6;
            var mid = (corners0[i] + corners0[j] + corners1[i] + corners1[j]) / 4;
            var tone = (Hash(seed, i) % 3) switch { 0 => RedDeep, 1 => Red, _ => new Finish(4 * 16 + 3, 1f) };
            HotelKit.Face(m, tone, mid - centre - axis * Vector3.Dot(mid - centre, axis), corners0[i], corners0[j], corners1[j], corners1[i]);
            var tmid = (corners1[i] + corners1[j] + point) / 3;
            HotelKit.Face(m, Hash(seed, i + 6) % 2 == 0 ? RedLight : RedTip, tmid - (foot + axis * tall), corners1[i], corners1[j], point);
        }
    }

    // A length of the tube, TubeLength tall from its origin up: twelve rods round, a hoop every TubeLength / 4 (the first at its foot),
    // a gold collar at the joint. `mouth`: its lowest length -- the rods end in a belled lip of gold.
    public static Body Tube(byte[] header, bool mouth)
    {
        var m = Mesh("the lift's tube");
        const int rods = 12, sides = 12;
        const float rr = TubeRadius;
        for (var k = 0; k < rods; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / rods;
            var c = new Vector3(MathF.Cos(a) * rr, 0, MathF.Sin(a) * rr);
            var radial = Vector3.Normalize(c); var tangent = new Vector3(-radial.Z, 0, radial.X);
            const float w = 20, d = 26;
            Vector3 P(float t, float o, float y) => c + tangent * t + radial * o + Y * y;
            // (three faces a rod: its outside and its two flanks -- its inside is seen through the far side's)
            HotelKit.Face(m, k % 2 == 0 ? Steel : SteelLight, radial, P(-w, d, 0), P(w, d, 0), P(w, d, TubeLength), P(-w, d, TubeLength));
            HotelKit.Face(m, SteelDeep, tangent, P(w, d, 0), P(w, -d, 0), P(w, -d, TubeLength), P(w, d, TubeLength));
            HotelKit.Face(m, SteelDeep, -tangent, P(-w, -d, 0), P(-w, d, 0), P(-w, d, TubeLength), P(-w, -d, TubeLength));
            HotelKit.Face(m, Steel, -radial, P(w, -d, 0), P(-w, -d, 0), P(-w, -d, TubeLength), P(w, -d, TubeLength));
        }
        // the hoops: a band outside the rods, bevelled above and below; inside, a plain band (seen through the cage's far side)
        for (var h = 0; h < 4; h++)
        {
            var y = h * TubeLength / 4;
            var gold = h == 0;
            float o = rr + (gold ? 62 : 44), half = gold ? 70 : 38;
            HotelKit.Lathe(m, new Vector3(0, y, 0), Y, X, Z, new[] { (rr + 20, -half - 16), (o, -half), (o, half), (rr + 20, half + 16) }, sides,
                k => gold ? (k == 0 ? GoldDeep : k == 1 ? Gold : GoldLight) : (k == 0 ? SteelDeep : k == 1 ? Steel : SteelLight));
            for (var k = 0; k < sides; k++)
            {
                float a0 = k * MathF.Tau / sides, a1 = (k + 1) * MathF.Tau / sides;
                Vector3 In(float a, float yy) => new(MathF.Cos(a) * (rr - 30), y + yy, MathF.Sin(a) * (rr - 30));
                m.Light = 0.7f;
                var hs = new[] { m.P(0, In(a0, -half)), m.P(0, In(a1, -half)), m.P(0, In(a1, half)), m.P(0, In(a0, half)) };
                m.In(hs, gold ? GoldDeep.Colour : SteelDeep.Colour, new Vector3(0, y, 0));
            }
        }
        if (mouth)
            // the bell: out and down from the lowest hoop
            HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (rr + 190, -260f), (rr + 200, -236f), (rr + 120, -120f), (rr + 62, -70f) }, sides, k => k == 0 ? GoldLight : k == 1 ? Gold : GoldDeep);
        return m.ToBody(header);
    }
}

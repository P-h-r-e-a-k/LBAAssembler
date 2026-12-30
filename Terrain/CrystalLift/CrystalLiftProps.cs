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
//   - CorePlate: the plate where it lands in the climb's hollow on Volcano Island (scene CrystalLift.Scene), more than twice as wide, a
//     platform for the tube there, in that island's colours: its warm grey stone, its gold, a boss of red crystal.
// In Volcano Island's own object file, placed as the island's decor (CrystalLift.InstallCore) -- there in the race too:
//   - Tube: a length of the tube the plate rides in -- a cage of rods round hoops of grey metal, as wide as the climb's hollow, that a
//     body and the road round it can be seen through -- stacked from over the crystals up past the climb's top turn; the mouth its
//     lowest length, with a lip of gold.
internal static class CrystalLiftProps
{
    public const int TemplePlate = 1, TempleCollar = 2, CorePlate = 3;
    public const int PlateRadius = 430, CorePlateRadius = 1000, PlateHigh = 48, WellRadius = 442, WellDeep = 256;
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
            new short[] { -CorePlateRadius, 0, -CorePlateRadius, CorePlateRadius, PlateHigh, CorePlateRadius }),
    };
    public static string Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log;
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    // A round plate: from its skirt up over a bevelled rim, a band of stone, a ring of metal let in between two grooves, a second band,
    // a groove, and a low boss in the middle; studs of metal round the rim. All of it at or under PlateHigh: he stands on its box's top.
    private static Body Plate(byte[] header, Finish stone, Finish stoneLight, Finish stoneDeep, Finish metal, Finish metalDeep, Finish metalLight, Finish boss, Finish bossDeep, bool interior)
    {
        var m = Mesh("the lift's plate");
        // (the core's: the same rings spread to its size, and past its box a broad bevel down to the sand he steps off over)
        const float top = PlateHigh;
        float r = interior ? PlateRadius : CorePlateRadius, k0 = r / PlateRadius;
        var profile = new (float R, float Y)[]
        {
            // (the skirt: in the temple's well only the rim's own edge -- a skirt there would be drawn over the collar's near side)
            (interior ? r : r + 130, interior ? top - 20 : top - 260), (interior ? r : r + 110, interior ? top - 14 : 4), (r - 12, top),   // the skirt, the rim's bevel
            (r - 80 * k0, top), (r - 86 * k0, top - 8), (r - 92 * k0, top - 8),           // the outer band, a groove
            (r - 100 * k0, top - 1), (r - 128 * k0, top - 1), (r - 136 * k0, top - 8),    // the metal ring, proud of the groove
            (r - 142 * k0, top - 8), (r - 148 * k0, top), (150 * k0, top),                // a groove, the inner band
            (142 * k0, top - 9), (128 * k0, top - 9), (118 * k0, top - 2), (60 * k0, top), (0, top),   // a groove, the boss
        };
        Finish Band(int k) => k switch
        {
            0 => stoneDeep, 1 => stoneLight, 2 => stone, 3 or 4 => stoneDeep, 5 => metalDeep, 6 => metal, 7 => metalDeep, 8 or 9 => stoneDeep, 10 => stone,
            11 or 12 => metalDeep, 13 => bossDeep, _ => boss,
        };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, profile, interior ? 24 : 32, Band, 0.5f);
        // (the stone's bands flecked: a wedge in eight a shade apart, so the flat top isn't one colour)
        for (var k = 0; k < 8; k++)
        {
            float a0 = (k * 45f + 6) * MathF.PI / 180, a1 = (k * 45f + 39) * MathF.PI / 180;
            Vector3 At(float rr, float a) => new(MathF.Cos(a) * rr, top + 0.6f, MathF.Sin(a) * rr);
            HotelKit.Face(m, k % 2 == 0 ? stoneLight : stoneDeep, Y, At(r - 150 * k0, a0), At(r - 150 * k0, a1), At(152 * k0, a1), At(152 * k0, a0));
        }
        // the studs round the rim (low domes), and four marks on the metal ring at the quarters
        for (var k = 0; k < 8; k++)
        {
            var a = (k * 45f + 22.5f) * MathF.PI / 180;
            var c = new Vector3(MathF.Cos(a) * (r - 46 * k0), top - 9, MathF.Sin(a) * (r - 46 * k0));
            HotelKit.Lathe(m, c, Y, X, Z, new[] { (20f * k0, 0f), (20f * k0, 3f), (15f * k0, 7f), (8f * k0, 9f), (0f, 9f) }, 6, j => j < 1 ? metalDeep : j < 3 ? metal : metalLight);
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

    public const float TubeRadius = 4160, TubeLength = 4500;

    // A length of the tube, TubeLength tall from its origin up: 24 rods round, a hoop every TubeLength / 3 (the first at its foot),
    // a gold collar at the joint. `mouth`: its lowest length -- the rods end in a deep lip of gold.
    public static Body Tube(byte[] header, bool mouth)
    {
        var m = Mesh("the lift's tube");
        const int rods = 24, sides = 24, hoops = 3;
        const float rr = TubeRadius;
        for (var k = 0; k < rods; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / rods;
            var c = new Vector3(MathF.Cos(a) * rr, 0, MathF.Sin(a) * rr);
            var radial = Vector3.Normalize(c); var tangent = new Vector3(-radial.Z, 0, radial.X);
            const float w = 46, d = 40;
            Vector3 P(float t, float o, float y) => c + tangent * t + radial * o + Y * y;
            HotelKit.Face(m, k % 2 == 0 ? Steel : SteelLight, radial, P(-w, d, 0), P(w, d, 0), P(w, d, TubeLength), P(-w, d, TubeLength));
            HotelKit.Face(m, SteelDeep, tangent, P(w, d, 0), P(w, -d, 0), P(w, -d, TubeLength), P(w, d, TubeLength));
            HotelKit.Face(m, SteelDeep, -tangent, P(-w, -d, 0), P(-w, d, 0), P(-w, d, TubeLength), P(-w, -d, TubeLength));
            HotelKit.Face(m, Steel, -radial, P(w, -d, 0), P(-w, -d, 0), P(-w, -d, TubeLength), P(w, -d, TubeLength));
        }
        // the hoops: a band outside the rods, bevelled above and below; inside, a plain band (seen through the cage's far side)
        for (var h = 0; h < hoops; h++)
        {
            var y = h * TubeLength / hoops;
            var gold = h == 0;
            var lip = gold && mouth;
            float o = rr + 76, up = lip ? 150 : gold ? 110 : 70, down = lip ? 330 : up;
            HotelKit.Lathe(m, new Vector3(0, y, 0), Y, X, Z, new[] { (rr + 36, -down - 30), (o, -down), (o, up), (rr + 36, up + 30) }, sides,
                k => gold ? (k == 0 ? GoldDeep : k == 1 ? Gold : GoldLight) : (k == 0 ? SteelDeep : k == 1 ? Steel : SteelLight));
            for (var k = 0; k < sides; k++)
            {
                float a0 = k * MathF.Tau / sides, a1 = (k + 1) * MathF.Tau / sides;
                Vector3 In(float a, float yy) => new(MathF.Cos(a) * (rr - 44), y + yy, MathF.Sin(a) * (rr - 44));
                m.Light = 0.7f;
                var hs = new[] { m.P(0, In(a0, -down - 30)), m.P(0, In(a1, -down - 30)), m.P(0, In(a1, up + 30)), m.P(0, In(a0, up + 30)) };
                m.In(hs, gold ? GoldDeep.Colour : SteelDeep.Colour, new Vector3(0, y, 0));
            }
        }
        return m.ToBody(header);
    }
}

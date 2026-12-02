using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The giant taxi (the user, 2026-12-01: Otringal's harbour boat, "a large boat stands there as scenery only" -> "a GIANT TAXI that carries
// both Twinsen AND his car: Otringal -> Celebration Island, and Celebration -> the Island of the Francos ... Like the Citadel car ferry ...
// remodel it to look the part (retail quality, normals)"). Zeelich's taxis are flying boats slung under a balloon (the harbour's own,
// entity 193); this is one big enough for a car: a planked wooden hull with the harbour boat's red band, a flat deck the car drives onto,
// a driver's cabin at the bow, rails along the sides, the car ferry's hinged ramps either side (the same bones -- 1, 2 the +x side's
// halves, 3, 4 the -x side's -- so RACEMOD.CPP's car_ferry= lets them down at a quay and raises them in flight), and over it all a long
// balloon on rigging, fins at its tail and a propeller at the stern. The body's z along the boat (the bow +z), x across it; its origin
// under the keel's middle, the deck GiantTaxiDeck over it.
internal static partial class CitadelProps
{
    public const int GiantTaxi = 240;
    public const int GiantTaxiDeck = 1000, GiantTaxiHalfWide = 1500, GiantTaxiHalfLong = 3000, GiantTaxiRamp = 800, GiantTaxiCabinFrom = 1900;
    private const int GiantTaxiRampLong = 2400, GiantTaxiRampAt = -500, GiantTaxiBalloonY = GiantTaxiDeck + 2900;
    // (its colours: the planks' two browns, the harbour boat's red band, the deck's boards, the cabin, its glass, the balloon's canvas and
    // its stripes, the rigging, brass)
    private static readonly Finish TaxiPlank = new(16 + 4, 0.8f), TaxiPlankDark = new(16 + 6, 0.8f), TaxiBand = new(64 + 4, 0.7f), TaxiBoards = new(16 + 3, 0.7f),
        TaxiCabin = new(16 + 2, 0.75f), TaxiGlass = new(158, 0.4f), TaxiCanvas = new(48 + 11, 0.5f), TaxiStripe = new(64 + 3, 0.6f), TaxiRope = new(16 + 8, 0.5f),
        TaxiBrass = new(96 + 5, 0.8f);

    public static short[]? GiantTaxiBox(int generic) => generic == GiantTaxi ? new short[] { -1, 0, -1, 1, 1, 1 } : null;

    public static Body BuildGiantTaxi(byte[] header)
    {
        var m = new CarMesh("the giant taxi", new[] { -1, 0, 1, 0, 3 }) { Limit = 1100 };
        m.Light = 0.8f;
        // ---- the hull: lofted from sections along z, blunt at bow and stern, planked brown with the red band at its top
        const int Stations = 11;
        const float Top = GiantTaxiDeck - 30, Bottom = -260;
        // (each section's outline from the deck's edge down to the keel, as fractions of the half width and drops from the top)
        (float W, float Drop)[] outline = { (1f, 0), (1f, 170), (0.96f, 560), (0.82f, 900), (0.55f, 1130), (0f, Top - Bottom) };
        Finish BandOf(int k) => k == 0 ? TaxiBand : k % 2 == 1 ? TaxiPlank : TaxiPlankDark;
        float HalfAt(float z) { var t = Math.Clamp(z / GiantTaxiHalfLong, -1f, 1f); return GiantTaxiHalfWide * MathF.Pow(1 - MathF.Pow(MathF.Abs(t), 3.2f), 0.5f); }
        float KeelLift(float z) { var t = MathF.Abs(z / GiantTaxiHalfLong); return t < 0.6f ? 0 : 420 * MathF.Pow((t - 0.6f) / 0.4f, 2); }
        var zs = Enumerable.Range(0, Stations).Select(i => -GiantTaxiHalfLong * 0.985f + 2 * GiantTaxiHalfLong * 0.985f * i / (Stations - 1)).ToArray();
        var rings = new int[Stations][];
        for (var i = 0; i < Stations; i++)
        {
            var w = HalfAt(zs[i]);
            var lift = KeelLift(zs[i]);
            var pts = new List<int>();
            // (right side top to keel, then the left side keel to top: one ring of 2 * outline - 1 points)
            for (var k = 0; k < outline.Length; k++)
            {
                var y = Math.Max(Top - outline[k].Drop, Bottom) + lift * (outline[k].Drop / (Top - Bottom));
                pts.Add(m.P(0, new Vector3(w * outline[k].W, y, zs[i])));
            }
            for (var k = outline.Length - 2; k >= 0; k--)
            {
                var y = Math.Max(Top - outline[k].Drop, Bottom) + lift * (outline[k].Drop / (Top - Bottom));
                pts.Add(m.P(0, new Vector3(-w * outline[k].W, y, zs[i])));
            }
            rings[i] = pts.ToArray();
        }
        var hullMiddle = new Vector3(0, (Top + Bottom) / 2, 0);
        var n = rings[0].Length;
        for (var i = 0; i + 1 < Stations; i++)
            for (var k = 0; k + 1 < n; k++)
            {
                var band = Math.Min(k, n - 2 - k);
                var f = BandOf(band);
                m.Light = f.Light;
                m.Out(new[] { rings[i][k], rings[i + 1][k], rings[i + 1][k + 1], rings[i][k + 1] }, f.Colour, hullMiddle);
            }
        // (the ends closed: the transom at the stern, the stem at the bow)
        foreach (var end in new[] { 0, Stations - 1 })
        {
            var c = m.P(0, new Vector3(0, (Top + Bottom) / 2 + 200, zs[end]));
            for (var k = 0; k + 1 < n; k++) { m.Light = TaxiPlankDark.Light; m.Out(new[] { rings[end][k], rings[end][k + 1], c }, TaxiPlankDark.Colour, new Vector3(0, hullMiddle.Y, 0)); }
        }
        // ---- the deck: boards across the hull's top, a gunwale round it
        for (var i = 0; i + 1 < Stations; i++)
        {
            float w0 = HalfAt(zs[i]) - 30, w1 = HalfAt(zs[i + 1]) - 30;
            var a = m.P(0, new Vector3(-w0, GiantTaxiDeck - 15, zs[i])); var b = m.P(0, new Vector3(w0, GiantTaxiDeck - 15, zs[i]));
            var c = m.P(0, new Vector3(w1, GiantTaxiDeck - 15, zs[i + 1])); var d = m.P(0, new Vector3(-w1, GiantTaxiDeck - 15, zs[i + 1]));
            m.Light = TaxiBoards.Light;
            m.In(new[] { a, b, c, d }, i % 2 == 0 ? TaxiBoards.Colour : TaxiBoards.Colour + 1, new Vector3(0, GiantTaxiDeck + 1000, (zs[i] + zs[i + 1]) / 2));
        }
        // ---- the ramps: a plate out from each long side at the deck's height, in two halves hinged along the side (as the car ferry's)
        foreach (var side in new[] { 1, -1 })
        {
            int inner = side > 0 ? 1 : 3, outer = inner + 1;
            float y = GiantTaxiDeck - 20, half = GiantTaxiRamp / 2f;
            m.Light = 0.7f;
            m.Pivot(inner, m.P(0, new Vector3(side * GiantTaxiHalfWide, y, GiantTaxiRampAt)));
            m.Box(inner, new Vector3(side * (GiantTaxiHalfWide + half / 2f), y, GiantTaxiRampAt), new Vector3(half, 40, GiantTaxiRampLong), TaxiBoards.Colour);
            m.Pivot(outer, m.P(inner, new Vector3(side * (GiantTaxiHalfWide + half), y, GiantTaxiRampAt)));
            m.Box(outer, new Vector3(side * (GiantTaxiHalfWide + half * 1.5f), y, GiantTaxiRampAt), new Vector3(half, 40, GiantTaxiRampLong), TaxiBoards.Colour);
        }
        // ---- rails along the sides fore and aft of the ramps' openings, and across the stern; brass knobs on the posts
        foreach (var side in new[] { 1, -1 })
            foreach (var (z0, z1) in new[] { (-GiantTaxiHalfLong * 0.8f, GiantTaxiRampAt - GiantTaxiRampLong / 2f - 60), (GiantTaxiRampAt + GiantTaxiRampLong / 2f + 60, GiantTaxiCabinFrom - 40f) })
            {
                float x0 = side * (HalfAt(z0) - 70), x1 = side * (HalfAt(z1) - 70);
                HotelKit.Rod(m, new Vector3(x0, GiantTaxiDeck + 260, z0), new Vector3(x1, GiantTaxiDeck + 260, z1), 22, TaxiPlankDark, 4);
                foreach (var (x, z) in new[] { (x0, z0), (x1, z1) })
                    HotelKit.Rod(m, new Vector3(x, GiantTaxiDeck, z), new Vector3(x, GiantTaxiDeck + 300, z), 28, TaxiBrass, 4);
            }
        {
            var zs0 = -GiantTaxiHalfLong * 0.8f;
            HotelKit.Rod(m, new Vector3(-(HalfAt(zs0) - 70), GiantTaxiDeck + 260, zs0), new Vector3(HalfAt(zs0) - 70, GiantTaxiDeck + 260, zs0), 22, TaxiPlankDark, 5);
        }
        // ---- the driver's cabin at the bow: bevelled walls, a band of windows, a roof with an overhang
        {
            float z0 = GiantTaxiCabinFrom, z1 = GiantTaxiHalfLong * 0.86f, zc = (z0 + z1) / 2, hw = HalfAt(z1) - 140;
            HotelKit.BevelBox(m, new Vector3(0, GiantTaxiDeck + 450, zc), new Vector3(2 * hw, 900, z1 - z0), 40, TaxiCabin);
            HotelKit.HardBox(m, new Vector3(0, GiantTaxiDeck + 640, z0 - 4), new Vector3(2 * hw - 260, 260, 8), TaxiGlass);
            foreach (var s in new[] { 1, -1 }) HotelKit.HardBox(m, new Vector3(s * (hw + 4), GiantTaxiDeck + 640, zc), new Vector3(8, 260, z1 - z0 - 240), TaxiGlass);
            HotelKit.BevelBox(m, new Vector3(0, GiantTaxiDeck + 930, zc - 60), new Vector3(2 * hw + 160, 70, z1 - z0 + 260), 25, TaxiBand);
        }
        // ---- the balloon: a long envelope over the boat, its canvas striped red at the middle and the ends, fins at its tail
        {
            var c = new Vector3(0, GiantTaxiBalloonY, 0);
            (float R, float Y)[] env = { (0, -3300), (620, -3050), (1150, -2350), (1400, -1150), (1450, 0), (1400, 1150), (1150, 2350), (620, 3050), (0, 3300) };
            HotelKit.Lathe(m, c, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, env, 12, k => k is 0 or 3 or 4 or 7 ? TaxiStripe : TaxiCanvas);
            foreach (var (ux, uy) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f) })
            {
                var dir = new Vector3(ux, uy, 0);
                HotelKit.HardBox(m, c + dir * 1050 + new Vector3(0, 0, -2650), new Vector3(ux != 0 ? 900 : 60, uy != 0 ? 900 : 60, 700), TaxiStripe);
            }
            // (the rigging: from the rails' corners and the cabin's roof up to the envelope's belly)
            foreach (var (x, z) in new[] { (1f, -2300f), (-1f, -2300f), (1f, 1500f), (-1f, 1500f), (1f, -400f), (-1f, -400f) })
            {
                var foot = new Vector3(x * (HalfAt(z) - 70), GiantTaxiDeck + 290, z);
                var head = new Vector3(x * 700, GiantTaxiBalloonY - 1250, z * 0.8f);
                HotelKit.Rod(m, foot, head, 12, TaxiRope, 4);
            }
        }
        // ---- the propeller at the stern: a hub on a shaft and three blades
        {
            var hub = new Vector3(0, 300, -GiantTaxiHalfLong - 120);
            HotelKit.Rod(m, new Vector3(0, 300, -GiantTaxiHalfLong + 200), hub, 40, TaxiBrass, 6);
            HotelKit.Orb(m, hub, 80, TaxiBrass, 6, 3);
            for (var k = 0; k < 3; k++)
            {
                var a = k * MathF.Tau / 3;
                var tip = hub + new Vector3(MathF.Cos(a) * 520, MathF.Sin(a) * 520, 0);
                HotelKit.Rod(m, hub + (tip - hub) * 0.15f, tip, 55, TaxiPlankDark, 4);
            }
        }
        return m.ToBody(header);
    }
}

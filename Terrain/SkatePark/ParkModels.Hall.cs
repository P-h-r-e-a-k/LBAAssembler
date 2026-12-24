using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The mine's hall round the park (2026-12-24: "a mine hall with a roof you can feel (beams, props, hanging lamps ...), pools of light
// under the floodlights, lit walls"). The engine's outdoor scenes have no roof and its camera lifts itself over any ground in its way,
// so the hall is made of what the camera passes through and sees only from inside:
//   - the walls: rock faces from the ground's low rim (ParkDesign.RimHigh) up into the roof, along the open floor's outline -- bodies
//     whose faces look into the hall (from behind, the engine draws nothing of them), their points pushed in and out in beds and lumps
//     so the lamps' light breaks over them;
//   - the roof: the engine's sky plane at ParkDesign.Roof, dark rock (ParkPalette.Sky), and under it timber beams across the hall
//     (ParkDesign.Beams) on posts at the walls, lamps hanging from them on cables;
//   - pillars of rock left standing (ParkDesign.Pillars), a concrete collar round each foot, floodlights on brackets.
// The light itself is ParkLight's, from the same tables.
internal static partial class ParkModels
{
    private const int HallPage = 1;
    private const float WallPanel = 6 * 512, WallTop = (float)ParkDesign.Roof + 160, WallLump = 300, BeamUnder = (float)ParkDesign.Roof - 760, BeamTall = 340, BeamHalf = 130;
    private const int WallRows = 6;
    private const double BeamIn = 2.5;
    // (the rock's tile drawn twice its size on the walls: 1.8 m a tile, its blocks half a metre and more)
    private const float RockScale = 0.5f;

    private static void Hall(Dictionary<Tex, (int X, int Y)> place, byte[] palette, ParkDesign design, List<Piece> pieces, List<string> log)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        var before = pieces.Count;
        OnPage(HallPage, () =>
        {
            Walls(place, design, pieces);
            var walls = pieces.Count - before;
            Roof(place, C, design, pieces);
            var roof = pieces.Count - before - walls;
            RockPillars(place, C, design, pieces);
            log.Add($"the hall: {walls} pieces of rock wall up to the roof at {ParkDesign.Roof:0}, {roof} of beams and hanging lamps, {ParkDesign.Pillars.Length} pillars with floodlights");
        });
    }

    private static void Put(List<Piece> pieces, string name, Body body, double x, float y, double z, int beta)
    {
        var west = x < 64 * 512;
        pieces.Add(Place(name, body, (float)x - (west ? 0 : 64 * 512), y, (float)z, beta, west));
    }

    // ---- the walls: the outline's edges moved WallOut out, each in panels of WallPanel or so
    private static void Walls(Dictionary<Tex, (int X, int Y)> place, ParkDesign design, List<Piece> pieces)
    {
        var o = ParkDesign.Outline;
        var n = o.Length;
        // (each edge's line moved out; the corners where two of them meet)
        Vector2 Dir(int i) => Vector2.Normalize(new Vector2((float)(o[(i + 1) % n].X - o[i].X), (float)(o[(i + 1) % n].Z - o[i].Z)));
        Vector2 Out(int i) { var d = Dir(i); return new Vector2(d.Y, -d.X); }
        Vector2 On(int i) => new Vector2((float)o[i].X, (float)o[i].Z) + Out(i) * (float)ParkDesign.WallOut;
        var corner = new Vector2[n];
        for (var i = 0; i < n; i++) corner[i] = Intersect(On((i + n - 1) % n), Dir((i + n - 1) % n), On(i), Dir(i));
        float before = 0;
        for (var i = 0; i < n; i++)
        {
            Vector2 a = corner[i] * 512, b = corner[(i + 1) % n] * 512, d = Vector2.Normalize(b - a), inward = -Out(i);
            var len = Vector2.Distance(a, b);
            var panels = Math.Max(1, (int)MathF.Round(len / WallPanel));
            var beta = (int)MathF.Round(MathF.Atan2(inward.X, inward.Y) * 4096 / MathF.Tau) & 4095;
            for (var k = 0; k < panels; k++)
            {
                float s0 = len * k / panels, s1 = len * (k + 1) / panels;
                // (a panel never across the cubes' edge: a piece is its own cube's)
                var mid = a + d * (s0 + s1) / 2;
                var m = new Mesh(place);
                var cols = Math.Max(2, (int)MathF.Ceiling((s1 - s0) / 800));
                var ids = new int[cols + 1, WallRows + 1];
                var foot = new float[cols + 1];
                float originY = float.MaxValue;
                for (var c = 0; c <= cols; c++)
                {
                    var p = a + d * (s0 + (s1 - s0) * c / cols);
                    foot[c] = (float)GroundAt(design, p.X / 512, p.Y / 512) - 260;
                    originY = MathF.Min(originY, foot[c]);
                }
                originY = MathF.Floor(originY);
                for (var c = 0; c <= cols; c++)
                    for (var r = 0; r <= WallRows; r++)
                    {
                        var s = s0 + (s1 - s0) * c / cols;
                        var y = foot[c] + (WallTop - foot[c]) * r / WallRows;
                        // (in and out: broad lumps, a ledge's step every bed, none at the wall's ends -- the next wall's meets it there)
                        var ends = Math.Clamp(Math.Min(s, len - s) / 700, 0, 1);
                        var lump = (float)(Noise.Fbm((before + s) / 1700.0, y / 1300.0, 3, 61) - 0.5) * 2 * WallLump
                                   + ((int)MathF.Floor(y / 1500 + (float)Noise.Fbm((before + s) / 2600.0, 0.5, 2, 62)) % 2 == 0 ? 90 : -60);
                        // (the roof's and the foot's rows on the line itself)
                        if (r == 0) lump = MathF.Max(lump, 0);
                        var z = lump * ends;
                        ids[c, r] = m.P(new Vector3(s - (s0 + s1) / 2, y - originY, z));
                    }
                for (var c = 0; c < cols; c++)
                    for (var r = 0; r < WallRows; r++)
                    {
                        float u0 = before + s0 + (s1 - s0) * c / cols, u1 = before + s0 + (s1 - s0) * (c + 1) / cols;
                        float v00 = m.Points[ids[c, r]].Y + originY, v01 = m.Points[ids[c, r + 1]].Y + originY, v10 = m.Points[ids[c + 1, r]].Y + originY, v11 = m.Points[ids[c + 1, r + 1]].Y + originY;
                        var tex = (Tex)((int)Tex.Rock0 + (int)(Noise.Of(i * 40 + k, r, 63) * 3) % 3);
                        m.Textured(new[] { ids[c, r], ids[c + 1, r], ids[c + 1, r + 1], ids[c, r + 1] }, new[] { (u0 * RockScale, -v00 * RockScale), (u1 * RockScale, -v10 * RockScale), (u1 * RockScale, -v11 * RockScale), (u0 * RockScale, -v01 * RockScale) }, tex, Vector3.UnitZ);
                    }
                Put(pieces, $"the hall's wall, side {i + 1} panel {k + 1}", m.Body(), mid.X, originY, mid.Y, beta);
            }
            before += len;
        }
    }

    // ---- the roof's beams (along z at each of ParkDesign.Beams, wall to wall) and the lamps hanging from them
    private static void Roof(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C, ParkDesign design, List<Piece> pieces)
    {
        int wood = C(88, 62, 40), cable = C(36, 34, 34), shade = C(52, 84, 64), glass = C(252, 244, 200), steel = C(112, 114, 118);
        var profile = new (float A, float B)[] { (-BeamHalf, BeamTall), (BeamHalf, BeamTall), (BeamHalf, 0), (-BeamHalf, 0) };
        foreach (var bx in ParkDesign.Beams)
        {
            // (from where the line comes into the hall to where it leaves: a cell into the rock each end)
            double z0 = 0, z1 = ParkDesign.Depth;
            // (two and a half: the wall's line is 0.9 out and its rock goes in and out of it by half a cell more -- a beam a cell in
            // ended in the air in front of a hollow of the north wall, seen from the lift landing)
            while (z0 < ParkDesign.Depth && ParkDesign.Inside(bx, z0) < -BeamIn) z0 += 0.25;
            while (z1 > 0 && ParkDesign.Inside(bx, z1) < -BeamIn) z1 -= 0.25;
            var chunks = (int)Math.Ceiling((z1 - z0) / 8);
            for (var k = 0; k < chunks; k++)
            {
                float a = (float)((z0 + (z1 - z0) * k / chunks) * 512), b = (float)((z0 + (z1 - z0) * (k + 1) / chunks) * 512), half = (b - a) / 2;
                var m = new Mesh(place);
                Bar(m, Line(new Vector3(0, 0, -half), new Vector3(0, 0, half)), Vector3.UnitX, Vector3.UnitY, profile, Tex.Timber, wood, k == 0, k == chunks - 1);
                // (a hanger up into the roof at its middle, and an iron strap round the beam there)
                var post = new (float A, float B)[] { (-70, -70), (70, -70), (70, 70), (-70, 70) };
                Bar(m, new[] { new Vector3(0, BeamTall, 0), new Vector3(0, (float)ParkDesign.Roof - BeamUnder + 80, 0) }, Vector3.UnitX, Vector3.UnitZ, post, Tex.Timber, wood, false, false);
                var strap = new (float A, float B)[] { (-BeamHalf - 12, BeamTall + 12), (BeamHalf + 12, BeamTall + 12), (BeamHalf + 12, -12), (-BeamHalf - 12, -12) };
                Bar(m, new[] { new Vector3(0, 0, -45), new Vector3(0, 0, 45) }, Vector3.UnitX, Vector3.UnitY, strap, null, steel, true, true);
                Put(pieces, $"a roof beam at cell {bx}, piece {k + 1}", m.Body(), bx * 512, BeamUnder, (a + b) / 2, 0);
            }
            // a prop under each end, at the wall: a timber post on the rim's rock, a knee brace out under the beam
            foreach (var north in new[] { true, false })
            {
                var zp = north ? z0 : z1;
                while (zp > 0 && zp < ParkDesign.Depth && ParkDesign.Inside(bx, zp) < 0.15) zp += north ? 0.1 : -0.1;
                var foot = (float)GroundAt(design, bx, zp) - 120;
                var high = BeamUnder - foot;
                float into = north ? 1 : -1;
                var m = new Mesh(place);
                var square = new (float A, float B)[] { (-105, -105), (105, -105), (105, 105), (-105, 105) };
                Bar(m, new[] { new Vector3(0, 0, 0), new Vector3(0, high, 0) }, Vector3.UnitX, Vector3.UnitZ, square, Tex.Timber, wood, false, false);
                var slim = new (float A, float B)[] { (-70, -70), (70, -70), (70, 70), (-70, 70) };
                Bar(m, new[] { new Vector3(0, high - 1000, into * 60), new Vector3(0, high - 20, into * 1040) }, Vector3.UnitX, Vector3.Normalize(new Vector3(0, 1, -into)), slim, Tex.Timber, wood, false, false);
                Put(pieces, $"the prop under the beam at cell {bx}, {(north ? "north" : "south")}", m.Body(), bx * 512, foot, zp * 512, 0);
            }
        }
        // a lamp: a cable down from the beam, an enamel shade, the bulb's glow under it
        foreach (var (x, z, y) in ParkDesign.HangLamps())
        {
            var m = new Mesh(place);
            var drop = BeamUnder - (float)y;
            Tube(m, Line(new Vector3(0, 150, 0), new Vector3(0, drop, 0)), 9, 4, cable, caps: false);
            Frustum(m, Vector3.Zero, 0, 210, 110, 70, 10, shade, top: false);
            Frustum(m, Vector3.Zero, 110, 70, 170, 44, 8, shade);
            // (the underside: a ring of the shade's white inside and the bulb, glowing)
            var rim = Enumerable.Range(0, 10).Select(k => new Vector3(200 * MathF.Cos(MathF.Tau * k / 10), 4, 200 * MathF.Sin(MathF.Tau * k / 10))).ToArray();
            var mid = m.P(new Vector3(0, -30, 0));
            for (var k = 0; k < 10; k++) m.Glow(new[] { m.P(rim[k]), m.P(rim[(k + 1) % 10]), mid }, glass, -Vector3.UnitY);
            Put(pieces, $"a lamp hanging at ({x}, {z})", m.Body(), x * 512, (float)y, z * 512, 0);
        }
    }

    // ---- the pillars: rock left standing from the floor's block (ParkDesign.PillarHigh) to the roof, eight-sided, lumpy; a concrete collar
    // round the foot; two floodlights on a steel bracket ParkLight.FloodHigh up, tilted down at what they light
    private static void RockPillars(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C, ParkDesign design, List<Piece> pieces)
    {
        int steel = C(112, 114, 118), housing = C(48, 48, 50), glass = C(252, 244, 200);
        for (var i = 0; i < ParkDesign.Pillars.Length; i++)
        {
            var (px, pz, ax, az) = ParkDesign.Pillars[i];
            var floor = (float)ParkDesign.Floor;
            var m = new Mesh(place);
            const int Sides = 8, Rows = 7;
            float y0 = (float)ParkDesign.PillarHigh - 500, y1 = WallTop - floor;
            var ids = new int[Sides + 1, Rows + 1];
            for (var r = 0; r <= Rows; r++)
                for (var s = 0; s <= Sides; s++)
                {
                    var y = y0 + (y1 - y0) * r / Rows;
                    // (wider at the foot and into the roof)
                    var t = (float)r / Rows;
                    var radius = 560 + 260 * MathF.Pow(MathF.Abs(t - 0.45f) * 1.8f, 2) + (float)(Noise.Fbm(s % Sides * 1.7 + i * 9, r * 1.3, 2, 64) - 0.5) * 220;
                    var ang = MathF.Tau * (s % Sides) / Sides + 0.39f;
                    ids[s, r] = s == Sides ? ids[0, r] : m.P(new Vector3(radius * MathF.Sin(ang), y, radius * MathF.Cos(ang)));
                }
            for (var r = 0; r < Rows; r++)
                for (var s = 0; s < Sides; s++)
                {
                    var ang = MathF.Tau * (s + 0.5f) / Sides + 0.39f;
                    float u0 = 430f * s, u1 = 430f * (s + 1), v0 = y0 + (y1 - y0) * r / Rows, v1 = y0 + (y1 - y0) * (r + 1) / Rows;
                    var tex = (Tex)((int)Tex.Rock0 + (r + i) % 3);
                    m.Textured(new[] { ids[s, r], ids[s + 1, r], ids[s + 1, r + 1], ids[s, r + 1] }, new[] { (u0 * RockScale, -v0 * RockScale), (u1 * RockScale, -v0 * RockScale), (u1 * RockScale, -v1 * RockScale), (u0 * RockScale, -v1 * RockScale) }, tex,
                        new Vector3(MathF.Sin(ang), 0, MathF.Cos(ang)));
                }
            // the collar: a low concrete drum on the block's top, its top chamfered
            {
                var top = (float)ParkDesign.PillarHigh;
                var ring = new (float R, float Y)[] { (760, top - 420), (760, top + 60), (700, top + 120) };
                for (var r = 0; r + 1 < ring.Length; r++)
                {
                    var a = Enumerable.Range(0, Sides).Select(s => m.P(new Vector3(ring[r].R * MathF.Sin(MathF.Tau * s / Sides + 0.39f), ring[r].Y, ring[r].R * MathF.Cos(MathF.Tau * s / Sides + 0.39f)))).ToArray();
                    var b = Enumerable.Range(0, Sides).Select(s => m.P(new Vector3(ring[r + 1].R * MathF.Sin(MathF.Tau * s / Sides + 0.39f), ring[r + 1].Y, ring[r + 1].R * MathF.Cos(MathF.Tau * s / Sides + 0.39f)))).ToArray();
                    for (var s = 0; s < Sides; s++)
                    {
                        var ang = MathF.Tau * (s + 0.5f) / Sides + 0.39f;
                        m.Textured(new[] { a[s], a[(s + 1) % Sides], b[(s + 1) % Sides], b[s] }, new[] { (600f * s, ring[r].Y), (600f * (s + 1), ring[r].Y), (600f * (s + 1), ring[r + 1].Y), (600f * s, ring[r + 1].Y) },
                            Tex.Panel, new Vector3(MathF.Sin(ang), r == 1 ? 0.8f : 0, MathF.Cos(ang)));
                    }
                }
            }
            // the floodlights: a bracket out towards what they light, two lamps on a crossbar
            {
                var way = Vector2.Normalize(new Vector2((float)(ax - px), (float)(az - pz)));
                Vector3 outward = new(way.X, 0, way.Y), across = new(way.Y, 0, -way.X);
                var at = new Vector3(0, ParkLight.FloodHigh, 0);
                Tube(m, new[] { at - Vector3.UnitY * 260 + outward * 420, at + outward * 760 }, 30, 6, steel, caps: false);
                Tube(m, new[] { at + outward * 380, at + outward * 760 }, 30, 6, steel, caps: false);
                Tube(m, new[] { at + outward * 760 - across * 420, at + outward * 760 + across * 420 }, 30, 6, steel);
                // (how far down they tilt: at the floor where they point)
                var reach = (float)Math.Sqrt((ax - px) * (ax - px) + (az - pz) * (az - pz)) * 512;
                var tilt = MathF.Atan2(ParkLight.FloodHigh, reach);
                Vector3 front = outward * MathF.Cos(tilt) - Vector3.UnitY * MathF.Sin(tilt), up = outward * MathF.Sin(tilt) + Vector3.UnitY * MathF.Cos(tilt);
                foreach (var side in new[] { -1f, 1f })
                {
                    var c = at + outward * 820 + across * side * 250 - Vector3.UnitY * 40;
                    Vector3 L(float lx, float ly, float lz) => c + across * lx + up * ly + front * lz;
                    float w = 190, h = 140, d = 150;
                    var q = new[] { L(-w, -h, -d), L(w, -h, -d), L(w, h, -d), L(-w, h, -d), L(-w, -h, d), L(w, -h, d), L(w, h, d), L(-w, h, d) };
                    int[] Q(params int[] k) => k.Select(j => m.P(q[j])).ToArray();
                    m.Glow(Q(4, 5, 6, 7), glass, front);
                    m.Plain(Q(0, 1, 2, 3), housing, -front);
                    m.Plain(Q(3, 2, 6, 7), housing, up);
                    m.Plain(Q(0, 1, 5, 4), housing, -up);
                    m.Plain(Q(0, 3, 7, 4), housing, -across);
                    m.Plain(Q(1, 2, 6, 5), housing, across);
                }
            }
            Put(pieces, $"a pillar of rock at ({px}, {pz}), its floodlights", m.Body(), px * 512, floor, pz * 512, 0);
        }
    }
}

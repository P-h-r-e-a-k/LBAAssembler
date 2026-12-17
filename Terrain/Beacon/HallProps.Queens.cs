using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// The queens' heads, each in her case in the Hall of Queens (the user, 2026-12-17: "statues of just the heads in glass cases, similar to the
// talking heads in the film the return to oz" -- the film's an inspiration only: these are Mosquibee queens of our own). A Mosquibee's
// head, as the island's own people have it: wide and round, two great compound eyes on its front, a long proboscis curving down from
// between them to a flared tip, two antennae -- and each a queen's, no two alike: her crown, her veil or ruff, her antennae, her colours,
// her age (the old ones paler, their eyes smaller under heavy lids, their antennae drooping, their proboscises curled). Each stands on her
// cushion at the origin (her neck's foot), looking along +z; her actor turns her to watch Twinsen go by.
//   0 the Dowager of the Lantern (the first from the shrine): old, pale lavender, amber eyes under heavy lids, a tall crown of five spires
//     each tipped with a pearl, a long lace veil down her back, antennae drooping
//   1 the Proud Queen: royal blue as the island's queen is, red eyes, a broad crown of points set with rubies, upright antennae curled at
//     their ends, her brows raised -- haughty
//   2 the Rose Queen: rose pink, green eyes, a fine tiara with a jewel at its front, a gauze veil, feathery antennae -- delicate
//   3 the Iron Queen: olive grey-green, red eyes under a frowning brow, a heavy hexagonal crown of honeycomb, a stiff lace ruff -- stern
//   4 the Sky Queen: apricot, teal eyes, a crown with two fans like wings, long antennae swept back -- the flier
//   5 the Queen Mother (the mother of the island's queen): a paler blue, red eyes, a high crown of fleurons, pearls round her neck
//   6 the Garden Queen: cream, violet eyes, a wreath of wax flowers and leaves, antennae with little knobs -- kind
//   7 the Eldest (at the end by Beacon Head's door): the biggest, ancient, dark taupe, a great crown of spikes like a sunburst, a black
//     veil, antennae long and drooping to her shoulders; asleep her eyes shut under their lids (QueenLast - 1), awake they blaze red,
//     unlit (QueenLast)
internal static partial class HallProps
{
    public const int QueenFirst = 20, Queens = 8;
    // the eldest's two bodies: asleep (QueenFirst + 7), awake (QueenLast)
    public const int EldestAsleep = QueenFirst + Queens - 1, EldestAwake = QueenFirst + Queens, QueenLast = EldestAwake;

    private enum Crown { Spires, Points, Tiara, Honeycomb, Fans, Fleurons, Wreath, Sunburst }
    private enum Neck { None, Veil, Gauze, Ruff, Pearls, Shroud }
    private enum Feelers { Droop, Curl, Feather, Short, Swept, Knob, Long }

    private sealed record Look(string Name, Finish Skin, Finish SkinDark, int Eye, Crown Crown, Neck Neck, Feelers Feelers, float Age, float Size = 1,
        float Brow = 0, Finish? Metal = null, int Gem = 4 * 16 + 6, Finish? Cloth = null);

    private static readonly Look[] Looks =
    {
        new("the Dowager of the Lantern", new(13 * 16 + 6, 0.9f), new(13 * 16 + 4, 0.9f), 6 * 16 + 9, Crown.Spires, Neck.Veil, Feelers.Droop, 0.8f,
            Brow: -0.2f, Gem: 3 * 16 + 13, Cloth: new(3 * 16 + 10, 0.5f)),
        new("the Proud Queen", new(12 * 16 + 5, 1f), new(12 * 16 + 3, 1f), 4 * 16 + 7, Crown.Points, Neck.None, Feelers.Curl, 0.3f, Brow: 0.6f),
        new("the Rose Queen", new(4 * 16 + 9, 0.6f), new(4 * 16 + 7, 0.7f), 9 * 16 + 9, Crown.Tiara, Neck.Gauze, Feelers.Feather, 0.15f, 0.95f,
            Brow: 0.25f, Gem: 9 * 16 + 11, Cloth: new(13 * 16 + 9, 0.6f)),
        new("the Iron Queen", new(7 * 16 + 5, 0.95f), new(7 * 16 + 3, 0.95f), 4 * 16 + 8, Crown.Honeycomb, Neck.Ruff, Feelers.Short, 0.55f, Brow: -0.7f,
            Cloth: new(3 * 16 + 10, 0.5f)),
        new("the Sky Queen", new(5 * 16 + 8, 0.75f), new(5 * 16 + 6, 0.8f), 10 * 16 + 9, Crown.Fans, Neck.None, Feelers.Swept, 0.25f, Brow: 0.3f,
            Gem: 10 * 16 + 11),
        new("the Queen Mother", new(12 * 16 + 7, 0.85f), new(12 * 16 + 5, 0.9f), 4 * 16 + 6, Crown.Fleurons, Neck.Pearls, Feelers.Curl, 0.65f, Brow: 0.1f,
            Gem: 12 * 16 + 11),
        new("the Garden Queen", new(2 * 16 + 8, 0.7f), new(2 * 16 + 6, 0.8f), 13 * 16 + 10, Crown.Wreath, Neck.None, Feelers.Knob, 0.45f, Brow: 0.35f),
        new("the Eldest", new(14 * 16 + 5, 0.95f), new(14 * 16 + 3, 0.95f), 4 * 16 + 10, Crown.Sunburst, Neck.Shroud, Feelers.Long, 1f, 1.3f,
            Brow: -0.5f, Cloth: new(3 * 16 + 1, 0.5f)),
    };
    public static string QueenName(int k) => Looks[k].Name;

    private static IEnumerable<(int, string, Func<byte[], Body>)> QueenBodies =>
        Enumerable.Range(0, Queens).Select(k => (QueenFirst + k, $"{Looks[k].Name}'s head{(k == Queens - 1 ? ", asleep" : "")}", (Func<byte[], Body>)(h => BuildQueen(h, k, false))))
            .Append((EldestAwake, "the Eldest's head, awake", h => BuildQueen(h, Queens - 1, true)));

    // her head's measures at Size 1: the skull's half width, half height and half depth, its middle over the neck's foot
    private const float HeadW = 185, HeadH = 140, HeadD = 160, HeadY = 205;

    private static Body BuildQueen(byte[] header, int k, bool awake)
    {
        var q = Looks[k];
        var m = Mesh(q.Name);
        var gold = q.Metal ?? Gold;
        var c = V(0, HeadY, 0);
        float w = HeadW, h = HeadH, d = HeadD;
        // the neck: a short column from her cushion up into the skull, and her collar
        HotelKit.Turned(m, Vector3.Zero, new (float, float)[] { (0, 0), (100, 0), (92, 30), (82, 70), (90, 110), (0, 110) }, 10, q.SkinDark);
        switch (q.Neck)
        {
            case Neck.Ruff:
            {
                // a stiff lace ruff: a ring of pleats out round her neck, white edged
                var n = 20;
                var inner = m.Loop(0, V(0, 70, 0), X * 95, Z * 95, n);
                var outer = Enumerable.Range(0, n).Select(j => { var a = j * MathF.Tau / n; var r = j % 2 == 0 ? 210f : 175f; return m.P(0, V(MathF.Cos(a) * r, 70 + (j % 2 == 0 ? 26 : -10), MathF.Sin(a) * r)); }).ToArray();
                var lace = q.Cloth ?? Dust;
                m.Light = lace.Light;
                for (var j = 0; j < n; j++) { m.Up(new[] { inner[j], inner[(j + 1) % n], outer[(j + 1) % n], outer[j] }, j % 2 == 0 ? lace.Colour : lace.Colour - 2); }
                for (var j = 0; j < n; j++) m.In(new[] { inner[(j + 1) % n], inner[j], outer[j], outer[(j + 1) % n] }, lace.Colour - 3, V(0, -200, 0));
                break;
            }
            case Neck.Pearls:
                for (var j = 0; j < 14; j++)
                {
                    var a = j * MathF.Tau / 14;
                    HotelKit.Orb(m, V(MathF.Cos(a) * 100, 60 + (MathF.Sin(a) > 0 ? -10 * MathF.Sin(a) : 0), MathF.Sin(a) * 100), 20, new Finish(3 * 16 + 9, 0.6f), 5, 3);
                }
                HotelKit.Orb(m, V(0, 22, 110), 30, new Finish(12 * 16 + 8, 0.7f), 6, 3, 1.3f);
                break;
        }

        // the skull: a wide round block, lit smoothly; a little flatter at its crown, its back fuller
        HotelKit.Cushion(m, c, V(w, h, d), 2.5f, q.Skin, 18, 9);
        // (the cheeks and the jaw: a softer bulge under the eyes, darker, so the face has a front)
        HotelKit.Cushion(m, c + V(0, -h * 0.45f, d * 0.42f), V(w * 0.62f, h * 0.42f, d * 0.55f), 2.2f, q.SkinDark, 12, 6);

        // the eyes: great round compound eyes on the front, set wide; their facets in rings of two shades; a glint each
        var eyeR = 90 * (1 - 0.16f * q.Age);
        foreach (var sx in new[] { -1f, 1f })
        {
            var e = c + V(sx * w * 0.43f, h * 0.2f, d * 0.66f);
            var outward = Vector3.Normalize(V(sx * 0.5f, 0.12f, 1));
            var side = Vector3.Normalize(Vector3.Cross(Y, outward));
            var up = Vector3.Cross(outward, side);
            if (awake)
            {
                // (the eldest awake: her eyes burning red, drawn as they are, a pale heart in each)
                HotelKit.Lathe(m, e - outward * eyeR * 0.5f, outward, side, up, new (float, float)[] { (eyeR * 0.75f, 0), (eyeR, eyeR * 0.5f), (eyeR * 0.85f, eyeR * 1.0f), (eyeR * 0.45f, eyeR * 1.35f), (0, eyeR * 1.45f) }, 8,
                    j => new Finish(j < 2 ? 4 * 16 + 8 : 4 * 16 + 11, 0.4f));
                UnlitOrb(m, e + outward * eyeR * 0.75f, eyeR * 0.45f, 15 * 16 + 4, 6, 3);
                UnlitOrb(m, e + outward * eyeR * 0.92f, eyeR * 0.2f, 15 * 16 + 5, 4, 2);
                continue;
            }
            HotelKit.Lathe(m, e - outward * eyeR * 0.5f, outward, side, up,
                new (float, float)[] { (eyeR * 0.75f, 0), (eyeR, eyeR * 0.45f), (eyeR * 0.95f, eyeR * 0.75f), (eyeR * 0.8f, eyeR * 1.02f), (eyeR * 0.55f, eyeR * 1.25f), (eyeR * 0.25f, eyeR * 1.4f), (0, eyeR * 1.44f) }, 10,
                j => new Finish(q.Eye - (j % 2 == 0 ? 3 : 0) - (j < 2 ? 2 : 0), 0.6f));
            // the glint: a little white diamond high on the eye, towards the light
            var g = e + outward * eyeR * 0.82f + up * eyeR * 0.45f - side * sx * eyeR * 0.2f;
            HotelKit.Unlit(m, 3 * 16 + 15, outward, g - up * 9, g + side * 11, g + up * 11, g - side * 9);
            // the lids: old eyes heavy-lidded -- a lid of her skin over the top of the eye, down as far as her age
            var lid = q.Age > 0.5f && !awake ? MathF.Min(0.55f, q.Age * 0.5f) : 0.18f;
            if (k == Queens - 1) lid = 1.05f;   // (the eldest asleep: shut)
            Lid(m, e, outward, side, up, eyeR * 1.06f, lid, q.Skin);
            // the brow: a ridge of darker skin over the eye, its slant her mood (up at the outer end: haughty; down: stern)
            var browPath = Enumerable.Range(0, 5).Select(i =>
            {
                var t = i / 4f;
                var along = (t - 0.5f) * 2;
                return e + up * (eyeR * (1.08f + 0.12f * (1 - along * along)) + along * sx * q.Brow * 26) + side * (along * eyeR * 0.95f) * sx * -1 + outward * eyeR * 0.25f;
            }).ToList();
            ModelKit.Tube(m, browPath, i => 15 - MathF.Abs(i - 2) * 3, 5, _ => q.SkinDark);
        }

        // the proboscis: from under the eyes, out forward and a little down to a flared tip -- straight and proud when young, bending down
        // at its end when old
        var root = c + V(0, -h * 0.3f, d * 0.8f);
        var path = new List<Vector3> { root };
        var pos = root; var dir = Vector3.Normalize(V(0, -0.3f, 1));
        for (var i = 1; i <= 5; i++)
        {
            dir = Vector3.Normalize(dir + V(0, -(0.04f + q.Age * 0.16f) * i * 0.5f, 0));
            pos += dir * 50;
            if (pos.Y < 40) pos.Y = 40;
            path.Add(pos);
        }
        ModelKit.Tube(m, path, i => 30 - i * 2.6f, 6, _ => q.SkinDark, capA: false, capB: false);
        var tip = path[^1]; var tipDir = Vector3.Normalize(path[^1] - path[^2]);
        var tu = Vector3.Normalize(Vector3.Cross(tipDir, X)); var tv = Vector3.Cross(tipDir, tu);
        HotelKit.Lathe(m, tip, tipDir, tu, tv, new (float, float)[] { (17, 0), (22, 20), (40, 44), (48, 54), (34, 50), (0, 44) }, 8, j => j < 3 ? q.SkinDark : q.Skin);

        // the antennae: from the top of her head, their shape her own
        foreach (var sx in new[] { -1f, 1f })
        {
            var a0 = c + V(sx * w * 0.32f, h * 0.82f, d * 0.25f);
            var pts = new List<Vector3> { a0 };
            Vector3 Step(float x, float y, float z) => pts[^1] + V(sx * x, y, z);
            switch (q.Feelers)
            {
                case Feelers.Droop: pts.Add(Step(30, 90, -10)); pts.Add(Step(50, 60, -20)); pts.Add(Step(60, 0, -20)); pts.Add(Step(40, -70, -10)); pts.Add(Step(15, -80, 0)); break;
                case Feelers.Curl: pts.Add(Step(15, 110, 10)); pts.Add(Step(20, 100, 0)); pts.Add(Step(40, 50, -15)); pts.Add(Step(35, -15, -25)); pts.Add(Step(-10, -35, -20)); pts.Add(Step(-30, 5, -5)); break;
                case Feelers.Feather: pts.Add(Step(25, 100, -10)); pts.Add(Step(30, 90, -20)); pts.Add(Step(30, 70, -25)); pts.Add(Step(25, 40, -20)); break;
                case Feelers.Short: pts.Add(Step(25, 70, 10)); pts.Add(Step(30, 50, 5)); pts.Add(Step(20, 20, 0)); break;
                case Feelers.Swept: pts.Add(Step(20, 90, -40)); pts.Add(Step(25, 70, -70)); pts.Add(Step(25, 40, -90)); pts.Add(Step(15, 10, -80)); break;
                case Feelers.Knob: pts.Add(Step(30, 90, 10)); pts.Add(Step(30, 80, 15)); pts.Add(Step(20, 50, 15)); break;
                default: pts.Add(Step(40, 80, -10)); pts.Add(Step(70, 40, -30)); pts.Add(Step(80, -40, -30)); pts.Add(Step(50, -120, -20)); pts.Add(Step(30, -140, -10)); pts.Add(Step(10, -100, 0)); break;
            }
            var count = pts.Count;
            ModelKit.Tube(m, pts, i => 11 - 6f * i / (count - 1), 5, _ => q.SkinDark, capA: false);
            if (q.Feelers == Feelers.Knob) HotelKit.Orb(m, pts[^1], 24, q.Skin, 6, 3);
            if (q.Feelers == Feelers.Short) HotelKit.Orb(m, pts[^1], 18, q.SkinDark, 5, 3);
            if (q.Feelers == Feelers.Feather)
                for (var i = 1; i < count - 1; i++)
                    foreach (var fs in new[] { -1f, 1f })
                    {
                        var along = Vector3.Normalize(pts[i + 1] - pts[i - 1]);
                        var barb = Vector3.Normalize(Vector3.Cross(along, Z) * fs + V(0, -0.3f, 0));
                        Strand(m, pts[i], pts[i] + barb * (40 - i * 6), 4, q.SkinDark.Colour);
                    }
        }

        // the crown on her head
        var crownY = c.Y + h * 0.78f;
        BuildCrown(m, q, gold, V(0, crownY, -d * 0.1f));

        // her veil: from under the crown's back round behind her head down to her cushion, in soft folds -- lace, gauze (see-through) or
        // the eldest's dark shroud
        if (q.Neck is Neck.Veil or Neck.Gauze or Neck.Shroud)
        {
            var cloth = q.Cloth ?? Dust;
            var bottom = q.Neck == Neck.Gauze ? crownY - 220 : 25f;
            const int Across = 11, Rows = 5, Folds = 5;
            var rows = new int[Rows][];
            for (var r = 0; r < Rows; r++)
            {
                var t = r / (float)(Rows - 1);
                var y = crownY + 10 + (bottom - crownY - 10) * t;
                // (its arc behind the head: from one side round the back to the other -- at the top the crown's, widening and wrapping
                // further round as it falls, out past the skull at its widest)
                var rx = 120 + (w * 1.08f - 120) * MathF.Min(1, t * 2.2f) + t * 30;
                var rz = 100 + (d * 1.12f - 100) * MathF.Min(1, t * 2.2f) + t * 30;
                var reach = 0.62f + 0.18f * t;
                rows[r] = Enumerable.Range(0, Across).Select(j =>
                {
                    var a = MathF.PI * (1.5f - reach + 2 * reach * j / (Across - 1));
                    var fold = 1 + 0.07f * t * MathF.Sin(j * MathF.PI * Folds / (Across - 1) * 2);
                    return m.P(0, V(MathF.Cos(a) * rx * fold, y, -d * 0.1f + MathF.Sin(a) * rz * fold));
                }).ToArray();
            }
            m.Light = cloth.Light;
            for (var r = 0; r + 1 < Rows; r++)
                for (var j = 0; j + 1 < Across; j++)
                {
                    var hs = new[] { rows[r][j], rows[r][j + 1], rows[r + 1][j + 1], rows[r + 1][j] };
                    var colour = cloth.Colour - (j % 2 == 0 ? 0 : 1);
                    if (q.Neck == Neck.Gauze) m.Both(hs, colour, CarMesh.SeeThrough);
                    else { m.Out(hs, colour, V(0, m.At(hs[0]).Y, -d * 0.1f)); m.In(hs, colour - 2, V(0, m.At(hs[0]).Y, -d * 0.1f)); }
                }
        }

        var size = q.Size;
        if (Math.Abs(size - 1) > 0.01f) m.ScaleAll(size);
        return m.ToBody(header);
    }

    // a lid over an eye: the part of a ball (`r`, a little bigger than the eye) from its top down to `down` of the way (0 none, 1 all of it)
    private static void Lid(CarMesh m, Vector3 e, Vector3 outward, Vector3 side, Vector3 up, float r, float down, Finish skin)
    {
        if (down <= 0) return;
        // rings of the ball's front half, from the top; the lid's edge a little thicker (its rim lit)
        const int N = 8;
        var rows = new List<int[]>();
        var stop = MathF.Min(down, 1.05f) * MathF.PI;
        const int Rows = 4;
        for (var i = 0; i <= Rows; i++)
        {
            var t = stop * i / Rows;   // (0 at the top, down from it)
            rows.Add(Enumerable.Range(0, N + 1).Select(j =>
            {
                var a = -MathF.PI / 2 + MathF.PI * j / N;   // (across the front half: from one side round to the other)
                var dir = up * MathF.Cos(t) + (outward * MathF.Cos(a) + side * MathF.Sin(a)) * MathF.Sin(t);
                return m.P(0, e + dir * r);
            }).ToArray());
        }
        m.Light = skin.Light;
        for (var i = 0; i < Rows; i++)
            for (var j = 0; j < N; j++)
            {
                var hs = i == 0 ? new[] { rows[0][j], rows[1][j + 1], rows[1][j] } : new[] { rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j] };
                m.Out(hs, skin.Colour, e);
            }
        // (the lid's edge: a little roll along it, darker -- her lashes' line)
        var edge = rows[^1].Select(h => m.At(h) + outward * 3).ToList();
        ModelKit.Tube(m, edge, 7, 4, skin with { Colour = skin.Colour - 3 }, false, false);
    }

    // her crown, its band's foot at `at`
    private static void BuildCrown(CarMesh m, Look q, Finish gold, Vector3 at)
    {
        var gem = new Finish(q.Gem, 0.5f);
        var dark = gold with { Colour = gold.Colour - 2 };
        switch (q.Crown)
        {
            case Crown.Spires:
            {
                // a band, five tall spires round it, each tipped with a pearl
                HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (118, 0), (124, 10), (124, 50), (112, 60) }, 10, _ => gold);
                for (var j = 0; j < 5; j++)
                {
                    var a = MathF.PI / 2 + (j - 2) * 0.62f;
                    var b = at + V(MathF.Cos(a) * 112, 40, MathF.Sin(a) * 112 * 0.9f);
                    var tall = j == 2 ? 230f : j is 1 or 3 ? 180f : 140f;
                    HotelKit.Lathe(m, b, Y, X, Z, new (float, float)[] { (26, 0), (20, tall * 0.4f), (12, tall * 0.8f), (0, tall) }, 5, _ => gold);
                    HotelKit.Orb(m, b + Y * (tall + 14), 18, gem, 6, 3);
                }
                break;
            }
            case Crown.Points:
            {
                // a broad band and eight points, a ruby on each band segment
                HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (140, 0), (148, 8), (148, 70), (134, 76) }, 16, _ => gold);
                for (var j = 0; j < 8; j++)
                {
                    var a = j * MathF.Tau / 8;
                    var b = at + V(MathF.Cos(a) * 138, 66, MathF.Sin(a) * 138);
                    var outv = V(MathF.Cos(a), 0, MathF.Sin(a));
                    var sidev = V(-MathF.Sin(a), 0, MathF.Cos(a));
                    HotelKit.Face(m, gold, outv, b - sidev * 40, b + sidev * 40, b + Y * 90 + outv * 10);
                    HotelKit.Face(m, dark, -outv, b + sidev * 40, b - sidev * 40, b + Y * 90 + outv * 10);
                    HotelKit.Orb(m, b + Y * 100 + outv * 12, 12, gold, 5, 3);
                    HotelKit.Orb(m, at + V(MathF.Cos(a + MathF.PI / 8) * 150, 38, MathF.Sin(a + MathF.PI / 8) * 150), 17, gem, 5, 3);
                }
                break;
            }
            case Crown.Tiara:
            {
                // a fine arc over her brow, rising to a jewel at its front
                var arc = Enumerable.Range(0, 9).Select(j => { var a = MathF.PI * (0.1f + 0.8f * j / 8f); var rise = MathF.Sin(MathF.PI * j / 8f); return at + V(-MathF.Cos(a) * 130, 10 + rise * 70, MathF.Sin(a) * 120 + 20); }).ToList();
                ModelKit.Tube(m, arc, 12, 5, gold);
                for (var j = 1; j < 8; j += 2) Strand(m, arc[j] - Y * 40, arc[j] + Y * 10, 6, gold.Colour + 2);
                HotelKit.Orb(m, arc[4] + V(0, 38, 8), 30, gem, 6, 3, 1.3f);
                HotelKit.Orb(m, arc[2] + V(0, 18, 6), 14, gem, 5, 3);
                HotelKit.Orb(m, arc[6] + V(0, 18, 6), 14, gem, 5, 3);
                break;
            }
            case Crown.Honeycomb:
            {
                // a heavy crown of six flat sides, each a panel of honeycomb, a rim at its top, a knob on its lid
                var n = 6;
                var lo = m.Loop(0, at, X * 118, Z * 118, n, 0.5f);
                var hi = m.Loop(0, at + Y * 80, X * 132, Z * 132, n, 0.5f);
                for (var j = 0; j < n; j++) HotelKit.Face(m, gold, Vector3.Normalize(V(MathF.Cos((j + 1) * MathF.Tau / n), 0.12f, MathF.Sin((j + 1) * MathF.Tau / n))),
                    m.At(lo[j]), m.At(lo[(j + 1) % n]), m.At(hi[(j + 1) % n]), m.At(hi[j]));
                for (var j = 0; j < n; j++)
                {
                    var a = (j + 1) * MathF.Tau / n;
                    var outv = V(MathF.Cos(a), 0.12f, MathF.Sin(a));
                    var p = at + V(MathF.Cos(a) * 122, 42, MathF.Sin(a) * 122);
                    var sidev = V(-MathF.Sin(a), 0, MathF.Cos(a));
                    foreach (var (du, dv) in new[] { (0f, 12f), (-29f, -12f), (29f, -12f) })
                    {
                        var hc = p + sidev * du + Y * dv + Vector3.Normalize(outv) * 4;
                        var ring = Enumerable.Range(0, 6).Select(i => hc + (sidev * MathF.Cos(i * MathF.Tau / 6) + Y * MathF.Sin(i * MathF.Tau / 6)) * 14).ToArray();
                        HotelKit.Face(m, new Finish(6 * 16 + 9, 0.5f), outv, ring[0], ring[1], ring[2], ring[3]);
                        HotelKit.Face(m, new Finish(6 * 16 + 9, 0.5f), outv, ring[0], ring[3], ring[4], ring[5]);
                    }
                }
                // (a point at each corner of its rim, a gem under each; a low cap of gold inside the rim)
                for (var j = 0; j < n; j++)
                {
                    var a = (j + 0.5f) * MathF.Tau / n;
                    var corner = at + V(MathF.Cos(a) * 132, 80, MathF.Sin(a) * 132);
                    HotelKit.Lathe(m, corner, Y, X, Z, new (float, float)[] { (22, 0), (14, 40), (0, 75) }, 4, _ => gold);
                    HotelKit.Orb(m, corner + Y * 82, 11, gold, 4, 2);
                }
                HotelKit.Lathe(m, at + Y * 70, Y, X, Z, new (float, float)[] { (128, 0), (100, 24), (40, 44), (0, 50) }, 6, _ => dark, 0.5f);
                break;
            }
            case Crown.Fans:
            {
                // a low band, two fans out from its sides like a pair of wings, their ribs gold, the vanes between gemmed blue
                HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (120, 0), (126, 10), (126, 45), (114, 52) }, 12, _ => gold);
                foreach (var sx in new[] { -1f, 1f })
                {
                    var hub = at + V(sx * 120, 40, -10);
                    var ribs = Enumerable.Range(0, 5).Select(j => { var a = 0.15f + j * 0.28f; return hub + V(sx * MathF.Cos(a) * 190, MathF.Sin(a) * 210, -40 - j * 12); }).ToArray();
                    for (var j = 0; j + 1 < ribs.Length; j++)
                    {
                        var hs = new[] { m.P(0, hub), m.P(0, ribs[j]), m.P(0, ribs[j + 1]) };
                        m.Light = 0.5f;
                        m.Both(hs, j % 2 == 0 ? 10 * 16 + 9 : 10 * 16 + 7);
                    }
                    foreach (var r in ribs) Strand(m, hub, r, 6, gold.Colour + 2);
                }
                HotelKit.Orb(m, at + V(0, 40, 128), 22, gem, 6, 3);
                break;
            }
            case Crown.Fleurons:
            {
                // a high crown: a band, five fleurons rising from it, arches over to an orb and a cross of points
                HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (128, 0), (134, 8), (134, 60), (122, 66) }, 12, _ => gold);
                for (var j = 0; j < 5; j++)
                {
                    var a = j * MathF.Tau / 5 + MathF.PI / 2;
                    var b = at + V(MathF.Cos(a) * 128, 60, MathF.Sin(a) * 128);
                    var outv = V(MathF.Cos(a), 0, MathF.Sin(a));
                    var sidev = V(-MathF.Sin(a), 0, MathF.Cos(a));
                    // (a fleuron: three petals of gold)
                    HotelKit.Face(m, gold, outv, b - sidev * 24, b + sidev * 24, b + Y * 80 + outv * 6);
                    HotelKit.Face(m, gold, outv, b - sidev * 30, b - sidev * 6, b + Y * 50 - sidev * 40 + outv * 6);
                    HotelKit.Face(m, gold, outv, b + sidev * 6, b + sidev * 30, b + Y * 50 + sidev * 40 + outv * 6);
                    // (an arch from it up over to the top)
                    ModelKit.Tube(m, new[] { b + Y * 10 - outv * 8, b + Y * 110 - outv * 50, at + V(0, 190, 0) + outv * 30, at + V(0, 205, 0) }, 9, 4, gold, false, false);
                    HotelKit.Orb(m, at + V(MathF.Cos(a + MathF.PI / 5) * 138, 32, MathF.Sin(a + MathF.PI / 5) * 138), 13, gem, 5, 3);
                }
                HotelKit.Orb(m, at + V(0, 225, 0), 30, gold, 6, 4);
                Strand(m, at + V(0, 250, 0), at + V(0, 320, 0), 9, gold.Colour);
                Strand(m, at + V(-32, 290, 0), at + V(32, 290, 0), 9, gold.Colour);
                break;
            }
            case Crown.Wreath:
            {
                // a wreath of wax flowers -- white, pink, yellow, a blue -- and green leaves between them
                var flowers = new[] { 3 * 16 + 11, 4 * 16 + 10, 6 * 16 + 11, 12 * 16 + 10, 3 * 16 + 11, 13 * 16 + 11, 6 * 16 + 11, 4 * 16 + 10, 3 * 16 + 12, 12 * 16 + 10 };
                ModelKit.Tube(m, Enumerable.Range(0, 21).Select(j => { var a = j * MathF.Tau / 20; return at + V(MathF.Cos(a) * 140, 20 + MathF.Sin(j * 1.7f) * 6, MathF.Sin(a) * 135); }).ToList(), 14, 4, new Finish(8 * 16 + 4, 0.8f), false, false);
                for (var j = 0; j < flowers.Length; j++)
                {
                    var a = j * MathF.Tau / flowers.Length + 0.2f;
                    var p = at + V(MathF.Cos(a) * 140, 40, MathF.Sin(a) * 135);
                    HotelKit.Orb(m, p, 28, new Finish(flowers[j], 0.4f), 6, 3, 0.7f);
                    HotelKit.Orb(m, p + V(0, 16, 0), 10, new Finish(6 * 16 + 10, 0.4f), 4, 2);
                    var leaf = at + V(MathF.Cos(a + 0.3f) * 150, 26, MathF.Sin(a + 0.3f) * 145);
                    var outv = Vector3.Normalize(V(MathF.Cos(a + 0.3f), 0, MathF.Sin(a + 0.3f)));
                    HotelKit.Face(m, new Finish(8 * 16 + 5, 0.8f), Y + outv, leaf - V(-MathF.Sin(a), 0, MathF.Cos(a)) * 22, leaf + outv * 50, leaf + V(-MathF.Sin(a), 0, MathF.Cos(a)) * 22);
                }
                break;
            }
            case Crown.Sunburst:
            {
                // the eldest's: a deep band, a little spike over each of its gems, and behind it a great halo of flat rays like the sun's,
                // long and short by turns, the middle ones longest; a big green stone at her brow
                HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (130, 0), (140, 10), (140, 80), (126, 88) }, 14, _ => dark);
                for (var j = 0; j < 7; j++)
                {
                    var a = MathF.PI / 2 + (j - 3) * 0.5f;
                    var b = at + V(MathF.Cos(a) * 134, 78, MathF.Sin(a) * 134);
                    HotelKit.Lathe(m, b, Y, X, Z, new (float, float)[] { (18, 0), (12, 45), (0, 90) }, 4, _ => gold);
                    HotelKit.Orb(m, at + V(MathF.Cos(a + 0.25f) * 144, 40, MathF.Sin(a + 0.25f) * 144), 15, gem, 5, 3);
                }
                var hub = at + V(0, 40, -110);
                for (var j = 0; j < 11; j++)
                {
                    var a = MathF.PI / 2 + (j - 5) * 0.27f;
                    var len = (j % 2 == 0 ? 330f : 230f) * (1 - MathF.Abs(j - 5) * 0.05f);
                    var dirv = V(MathF.Cos(a), MathF.Sin(a), 0);
                    var sidev = V(-MathF.Sin(a), MathF.Cos(a), 0);
                    var foot = hub + dirv * 110;
                    HotelKit.Face(m, gold, Z, foot - sidev * 30, foot + sidev * 30, hub + dirv * len);
                    HotelKit.Face(m, dark, -Z, foot + sidev * 30 - Z * 12, foot - sidev * 30 - Z * 12, hub + dirv * len - Z * 12);
                }
                HotelKit.Orb(m, at + V(0, 44, 150), 30, new Finish(9 * 16 + 9, 0.5f), 6, 3, 1.2f);
                break;
            }
        }
    }
}

using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's duvet on the house's bed (the user, 2026-12-11: "let's do Twinsen in bed under the duvet, and Twinsen getting out of bed, and
// Twinsen getting into bed under the duvet, we'll evaluate how it looks and if the rest of the work makes sense"). A TRIAL, in the home bed
// only: scene 0 (the night and the morning Zoe wakes him) and the night house (CitadelNightHouse, where he goes to bed).
//   - The duvet: a prop on an entity of its own -- a body of two bones, the bed's empty west half (bone 0) and his half over him (bone
//     1), hinged along the bed between them. The engine throws his half back over the other when a game variable is set (RACEMOD.CPP
//     fold=: DuvetVar 1 thrown back, 0 over him) -- aside, to the side he gets out on -- and draws the duvet after Twinsen while he is in
//     bed in one of his bed animations (cover=): under it, not over it, in the software renderer too.
//   - Getting into bed: his getting-up animations played backwards, made here (BedSitDown = ANIM 35 reversed, BedLieDown = ANIM 34's
//     sitting up, keyframes 0-11, reversed), added to entity 0.
// The body (Fable, 2026-12-12, in place of the trial's stand-in slab): a soft tufted quilt, the cream sheet turned down over its head
// edge, his half laid over him as he lies -- its heights fitted to his body by `ScriptRoundTrip duvetpreview <folder> <out> fit` (Over),
// checked by `... check` (how far over him it lies, the polygons' facing through the turn) and `... hangs` (thrown back, nothing of his
// half showing under the bed's foot).
internal static class HouseDuvet
{
    private const string What = "Twinsen's duvet";
    public const int Generic = 1;
    // the game variable: 0 over him, 1 thrown back (set by his scripts as he wakes and gets up; cleared when he has lain down)
    public const int DuvetVar = 353;
    // how long the flap takes to turn over, or back (ms)
    public const int FoldMs = 900;
    // entity 0's new animations: getting into bed -- sitting on its edge from standing beside it, lying down from sitting
    public const int BedSitDown = 675, BedLieDown = 676;
    // entity 0's bed animations: asleep, sitting up, getting up (ANIM.HQR 33-35)
    public const int Asleep = 56, SitUp = 57, GetUp = 58;
    // (ANIM.HQR 34, sitting up, keeps on from its keyframe 11 sitting -- its loop: the lying down is keyframes 0-11 reversed)
    public const int SitUpKept = 12;
    private const int SitUpAnim = 34, GetUpAnim = 35;

    // where he lies (RaceTrackStory.Chapters' BedSpot: the bed's east half, beta 0 -- his head north, on the pillows)
    public static readonly (int X, int Y, int Z) Bed = (5900, 3072, 2000);
    // where getting out of bed leaves him, so where getting in starts: GetUp's steps (ANIM.HQR 35's keyframes 7 and 8, (-610, 155, 216)
    // and (-640, -100, 302)) from there -- standing on the bed's west edge, at its top (his scripts put him on the floor beside it after)
    public static readonly (int X, int Y, int Z) BedEdge = (Bed.X - 1250, Bed.Y + 55, Bed.Z + 518);
    // The bed: cells x 9-11, z 1-4 of scene 0's grid (x 4608-6143, z 512-2559), its mattress's top at y 3072, its head north (-z). He lies
    // in its east half (x 5,690-6,145): the top of his head at z 1,290, his chin 1,550, his hips 2,000, his toes 2,690 -- over the
    // footboard -- and 280 over the mattress at the most (his hands at his hips). The duvet's place: the bed's middle across, at the
    // mattress's top, between his chin and the footboard along it
    private const int BedX0 = 4608, BedX1 = 6143, BedZ0 = 512, BedZ1 = 2559, Chin = 1560, Foot = 2540;
    public static readonly (int X, int Y, int Z) Place = ((BedX0 + BedX1 + 1) / 2, Bed.Y, (Chin + Foot) / 2);
    // its extent from its place: across (the bed's width), along; the sheet's hem turned over its top edge, this far along
    private const float HalfWide = 770, HalfLong = (Foot - Chin) / 2f, Hem = 58;
    private const float HimAcross = 5917 - (BedX0 + BedX1 + 1) / 2, HimHalf = 200, HimFade = 220;
    // how far it hangs down over the mattress's sides: the west side's (its box's: the camera never sees that side, and the body only
    // turns down there), and the west half's foot's -- short; his half's own edges shorter still (Build's RollLow): thrown back, they
    // are the folded pile's top's edge
    private const float Drape = 230, ShortDrape = 70;
    // His half's hinge: along the bed at HingeX, at HingeHigh -- thrown back (half a turn about z), what was at y lies at twice that less
    // y: its underside (UnderDeep under the mattress's top at its seams, its tufts Puff more: looked at from above only thrown back) the
    // folded pile's top, over the west half's (Base at its seams)
    private const float HingeX = HimAcross - HimHalf - HimFade, HingeHigh = 60;
    // The quilt: how thick it lies at its seams, a tuft's middle this much over them; the sheet this much over the quilt
    internal const float Base = 78, Puff = 24, UnderDeep = 30, SheetOver = 9;
    // His half's lines across (five tufts: its seams at the hinge, 261, 401, 541 -- along the middle of him -- 681 and its east edge: a
    // hand and a leg of his under the middle of a tuft each, not under a seam) and every half's lines along (the head edge, then five
    // tufts from the hem's fold to the foot)
    internal static readonly float[] HisX = Lines(HingeX, 261, 401, 541, 681, 793);
    internal static readonly float[] RowZ = Lines(HeadEdge + Hem, HalfLong, 5).Prepend(HeadEdge).ToArray();
    // (its head edge: this far short of his chin -- over his collar, his chin and all of his face clear of the hem from the camera's side)
    private const float HeadEdge = -HalfLong + 32;
    // His half's top over the mattress: a row a RowZ (his chin to the foot), a number a HisX (the hinge to the bed's east edge) -- the
    // tufts' corners' heights where two seams cross, their raised squares' (before Puff) inside; along the head edge, the hem's. Laid
    // over him asleep (and stirring, and as he has lain down), nowhere less than OverMargin over any of him, and smoothed, by
    // duvetpreview's `fit` (the numbers no point stands at -- a seam's line crossing a raised square's -- left at Base)
    internal const float OverMargin = 30;
    internal static readonly float[][] Over =
    {
        new float[] { 78, 118, 124, 148, 168, 178, 197, 212, 219, 233, 218, 194, 171, 156, 156, 115 },
        new float[] { 78, 78, 78, 149, 78, 78, 199, 78, 78, 231, 78, 78, 177, 78, 78, 116 },
        new float[] { 78, 119, 137, 78, 171, 192, 78, 218, 224, 78, 214, 193, 78, 167, 158, 78 },
        new float[] { 78, 134, 144, 78, 193, 211, 78, 248, 251, 78, 219, 202, 78, 179, 174, 78 },
        new float[] { 78, 78, 78, 177, 78, 78, 265, 78, 78, 251, 78, 78, 191, 78, 78, 130 },
        new float[] { 78, 140, 153, 78, 205, 242, 78, 301, 303, 78, 242, 211, 78, 188, 182, 78 },
        new float[] { 78, 143, 156, 78, 211, 246, 78, 326, 328, 78, 254, 224, 78, 198, 193, 78 },
        new float[] { 78, 78, 78, 185, 78, 78, 279, 78, 78, 278, 78, 78, 217, 78, 78, 140 },
        new float[] { 78, 143, 155, 78, 207, 230, 78, 274, 279, 78, 254, 229, 78, 203, 197, 78 },
        new float[] { 78, 140, 152, 78, 197, 220, 78, 257, 269, 78, 250, 232, 78, 203, 198, 78 },
        new float[] { 78, 78, 78, 173, 78, 78, 244, 78, 78, 275, 78, 78, 218, 78, 78, 140 },
        new float[] { 78, 137, 147, 78, 190, 209, 78, 242, 248, 78, 239, 222, 78, 199, 195, 78 },
        new float[] { 78, 133, 144, 78, 183, 202, 78, 234, 242, 78, 229, 211, 78, 191, 186, 78 },
        new float[] { 78, 78, 78, 162, 78, 78, 229, 78, 78, 250, 78, 78, 196, 78, 78, 133 },
        new float[] { 78, 131, 139, 78, 178, 194, 78, 228, 234, 78, 218, 206, 78, 184, 180, 78 },
        new float[] { 78, 128, 139, 78, 169, 190, 78, 210, 215, 78, 207, 193, 78, 177, 172, 78 },
        new float[] { 78, 78, 78, 155, 78, 78, 197, 78, 78, 207, 78, 78, 175, 78, 78, 126 },
    };
    public const int FoldAngle = 2048, FoldAxis = 2;
    // the colours: the bed's dark teal cover, its underside a shade lighter, a cream sheet's turned-down hem along the top edge
    private static readonly Finish Cover = new(10 * 16 + 3, 0.9f), Under = new(10 * 16 + 4, 0.9f), Sheet = new(3 * 16 + 4, 0.9f);

    public static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own =>
        new (int, string, Func<byte[], Body>, short[]?)[] { (Generic, "Twinsen's duvet", Build, Box) };
    // (its box: the west half, where it lies thrown back -- his half turned over onto it -- for the drawing to sort him in front of it as he
    // sits up and gets out (over him, RACEMOD.CPP cover= draws it after him: the box isn't asked); Twinsen walks through it, WalkOverArmour)
    private static readonly short[] Box = { (short)-HalfWide, (short)-Drape, (short)-HalfLong, (short)HingeX, (short)(2 * HingeHigh + ShortDrape), (short)HalfLong };

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string> { CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
        log.Add(InstallAnims(gameDirectory));
        return log;
    }
    public static int Entity(string gameDirectory) => CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The duvet's actor in a scene: walked through, over the bed
    public static SceneActorModel Actor(int entity)
    {
        var a = CitadelProps.Actor(Generic, Place.X, Place.Y, Place.Z);
        a.Entity = entity;
        a.Armor = RaceTrackStory.WalkOverArmour;
        return a;
    }

    // The race file's lines: his half's turn in each scene with the bed, and the duvet drawn after him in bed (RACEMOD.CPP fold=, cover=)
    // -- none for a folder whose build has no duvet (looked for, not made)
    public static string Keys(string gameDirectory)
    {
        var entity = CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly: true).Entity;
        if (entity < 0) return "";
        var text = new System.Text.StringBuilder();
        foreach (var scene in Scenes)
        {
            text.Append($"fold={scene} {entity} {Generic} 1 {FoldAxis} {FoldAngle} {DuvetVar} {FoldMs}\n");
            text.Append($"cover={scene} {entity} {Generic} {BedX0} {BedZ0} {BedX1} {BedZ1} {Asleep} {SitUp} {GetUp} {BedSitDown} {BedLieDown}\n");
        }
        return text.ToString();
    }
    // (the house's bedroom: scene 0, and the night house -- the same house's scene for the evening)
    private static readonly int[] Scenes = { 0, CitadelNightHouse.Scene };

    // The body: the west half (bone 0) and his half (bone 1), hinged along the bed between them. Each is quilted in tufts: a tuft a
    // cushion of points of its own -- its four corners on the seams, a smaller square raised inside them -- so its top is lit round, its
    // four bevels each their own way, and a crease runs along every seam. His half's top follows him (Over); its east side and the foot
    // roll over, round, down to its underside's edge, the foot left open where his shins come out from under it. Its underside is
    // tufted too, and hangs UnderDeep under the mattress's top (never seen from above while it covers him): thrown back it is the
    // folded pile's top, and the roll along the hinge -- on the hinge's west side, turned away from the camera, while the duvet covers
    // him -- the fold's rolled edge, east of the hinge. The cream sheet is turned down over the head end of both halves.
    public static Body Build(byte[] header) => Build(header, Over);
    // (`over`: his half's top's heights, for duvetpreview's `fit` to lay over him)
    internal static Body Build(byte[] header, float[][] over)
    {
        var m = new CarMesh(What, new[] { -1, 0 }) { Limit = 1100 };
        int Pt(int bone, Finish f, float x, float y, float z) { m.Light = f.Light; return m.P(bone, new Vector3(x, y, z)); }
        // (a polygon facing away from `inside`. The engine takes a polygon's facing from its first three points alone (AFF_OBJ.CPP
        // TestVisible), and a square over him is seldom flat: one that isn't is made two triangles, each faced on its own -- cut
        // along the diagonal that stands out, the rounder of the two ways)
        void Away(int[] hs, int colour, Vector3 inside)
        {
            var at = hs.Select(m.At).ToArray();
            if (Vector3.Dot(LBAAssembler.Terrain.Palace.PalaceTorturers.Newell(at), at.Aggregate(Vector3.Zero, (s, v) => s + v) / at.Length - inside) < 0) { hs = hs.Reverse().ToArray(); at = at.Reverse().ToArray(); }
            if (hs.Length == 4)
            {
                var n = Vector3.Cross(at[1] - at[0], at[2] - at[0]);
                if (n.LengthSquared() > 1e-6f && MathF.Abs(Vector3.Dot(Vector3.Normalize(n), at[3] - at[0])) > 2)
                {
                    // (the diagonal 0-2 stands out if the corner 3 lies under the first three's plane -- on the inside's side)
                    var k = Vector3.Dot(n, at[3] - at[0]) < 0 ? 0 : 1;
                    m.Raw(new[] { hs[k], hs[k + 1], hs[k + 2] }, colour, false);
                    m.Raw(new[] { hs[k], hs[k + 2], hs[(k + 3) % 4] }, colour, false);
                    return;
                }
            }
            m.Raw(hs, colour, false);
        }
        // (a polygon facing away from its half's inside: the middle of the half's thickness, under or beside the polygon)
        void Face(int bone, Finish f, params int[] hs)
        {
            var c = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
            Away(hs, f.Colour, new Vector3(bone == 0 ? Math.Clamp(c.X, -HalfWide + 70, HingeX - 60) : Math.Clamp(c.X, HisX[1], HisX[^2]), 20, Math.Clamp(c.Z, -HalfLong + 70, HalfLong - 70)));
        }
        // (a strip between two rows of as many points)
        void Strip(int bone, Finish f, int[] a, int[] b) { for (var k = 0; k + 1 < a.Length; k++) Face(bone, f, a[k], a[k + 1], b[k + 1], b[k]); }
        // (an edge rolled over: from a point of the top's edge at `h`, out and down -- a third of the way, most of the way, then in under
        // it, to the underside's edge: his half's RollLow under the mattress's top -- thrown back, the pile's top's edge -- the west
        // half's foot ShortDrape: what of his half hangs under the hinge's height once thrown back hangs behind it)
        const float RollLow = -45;
        (float Out, float Y)[] Roll(float h, float low = RollLow) => new[] { (22f, h - 0.3f * (h - low)), (30f, h - 0.72f * (h - low)), (11f, low) };
        void RollOver(int bone, Finish f, int[] edge, Vector3 away, float low = RollLow)
        {
            var row = edge;
            for (var r = 0; r < 3; r++)
            {
                var next = edge.Select(h => { var at = m.At(h); var q = Roll(at.Y, low)[r]; return Pt(bone, f, at.X + away.X * q.Out, q.Y, at.Z + away.Z * q.Out); }).ToArray();
                Strip(bone, f, row, next);
                row = next;
            }
        }
        // (a quilted sheet of tufts: its lines across and along -- a seam, a tuft's raised square's two, the next seam... -- `at` a
        // crossing's height, `puff` what the raised square stands out by. Each tuft's corners come back: [tuft across, along, east, south])
        int[,,,] Quilt(int bone, Finish f, float[] xs, float[] zs, Func<int, int, float> at, float puff)
        {
            var corners = new int[xs.Length / 3, zs.Length / 3, 2, 2];
            for (var a = 0; a < xs.Length / 3; a++)
                for (var b = 0; b < zs.Length / 3; b++)
                {
                    var q = new int[2, 2];
                    var p = new int[2, 2];
                    for (var u = 0; u < 2; u++)
                        for (var v = 0; v < 2; v++)
                        {
                            int i = 3 * a + 3 * u, j = 3 * b + 3 * v, ii = 3 * a + 1 + u, jj = 3 * b + 1 + v;
                            corners[a, b, u, v] = q[u, v] = Pt(bone, f, xs[i], at(i, j), zs[j]);
                            p[u, v] = Pt(bone, f, xs[ii], at(ii, jj) + puff, zs[jj]);
                        }
                    Face(bone, f, p[0, 0], p[1, 0], p[1, 1], p[0, 1]);
                    Face(bone, f, q[0, 0], q[1, 0], p[1, 0], p[0, 0]);
                    Face(bone, f, q[1, 0], q[1, 1], p[1, 1], p[1, 0]);
                    Face(bone, f, q[1, 1], q[0, 1], p[0, 1], p[1, 1]);
                    Face(bone, f, q[0, 1], q[0, 0], p[0, 0], p[0, 1]);
                }
            return corners;
        }
        var quiltZ = RowZ[1..];
        int alongTufts = quiltZ.Length / 3;

        // The west half: five tufts by five, the sheet's hem before them; its foot rolled over, its west side's first turn down
        var westX = Lines(-HalfWide, HingeX, 5);
        var west = Quilt(0, Cover, westX, quiltZ, (_, _) => Base, Puff);
        for (var a = 0; a < 5; a++)
        {
            RollOver(0, Cover, new[] { west[a, alongTufts - 1, 0, 1], west[a, alongTufts - 1, 1, 1] }, Vector3.UnitZ, -ShortDrape);
            // (the roll's end at the hinge closed: seen once his half is thrown back)
            if (a == 4) Away(Enumerable.Range(m.Count - 6, 6).Where(k => k % 2 == (m.Count - 1) % 2).Prepend(west[a, alongTufts - 1, 1, 1]).ToArray(), Cover.Colour, new Vector3(0, 20, HalfLong));
        }
        for (var b = 0; b < alongTufts; b++)
            Strip(0, Cover, new[] { west[0, b, 0, 0], west[0, b, 0, 1] }, new[] { Pt(0, Cover, -HalfWide - 22, 30, quiltZ[3 * b]), Pt(0, Cover, -HalfWide - 22, 30, quiltZ[3 * b + 3]) });
        // (the sheet's hem over a half: three rows -- the head edge, the fold's edge and its step down onto the quilt -- over `xs`: `head`
        // the quilt's height at the head edge, `seam` along the first seam; the rows, for his half's east end)
        int[][] HemOver(int bone, float[] xs, Func<int, float> head, Func<int, float> seam)
        {
            var fold = (Hem - 14) / Hem;
            var rows = new[]
            {
                xs.Select((x, i) => Pt(bone, Sheet, x, head(i) + SheetOver, RowZ[0])).ToArray(),
                xs.Select((x, i) => Pt(bone, Sheet, x, head(i) + (seam(i) - head(i)) * fold + SheetOver, RowZ[1] - 14)).ToArray(),
                xs.Select((x, i) => Pt(bone, Sheet, x, seam(i) + 1.5f, RowZ[1])).ToArray(),
            };
            Strip(bone, Sheet, rows[0], rows[1]);
            Strip(bone, Sheet, rows[1], rows[2]);
            return rows;
        }
        HemOver(0, westX.Where((_, i) => i % 3 == 0).ToArray(), _ => Base, _ => Base);

        // His half's hinge: a point of the west half's, along the bed at HingeX, HingeHigh up
        m.Pivot(1, m.P(0, new Vector3(HingeX, HingeHigh, 0)));

        // His half's top: five tufts by five over him, at Over's heights; its east side rolled over
        var his = Quilt(1, Cover, HisX, quiltZ, (i, j) => over[1 + j][i], Puff);
        int acrossTufts = HisX.Length / 3;
        for (var b = 0; b < alongTufts; b++) RollOver(1, Cover, new[] { his[acrossTufts - 1, b, 1, 0], his[acrossTufts - 1, b, 1, 1] }, Vector3.UnitX);
        // (the foot's: rolled over where it lies low. Where he holds it up it is left open over his legs -- his shins and feet come out
        // from under it there -- a lip turned down and no more, shallow enough to be turned away from the camera once thrown back (a tuft's whole edge, if
        // either end of it stands that high), and
        // a skirt from the mattress up: low under his legs and where his feet, past the foot, show before it from the camera's side
        // (the software renderer draws the duvet after him: a wall there would be drawn over his feet), as high as SkirtHigh
        // beside that. Thrown back, what stands over the hinge's height here hangs under it there: a foot's wall as high as he
        // holds it would hang down over the bed's foot)
        for (var a = 0; a < acrossTufts; a++)
        {
            var edge = new[] { his[a, alongTufts - 1, 0, 1], his[a, alongTufts - 1, 1, 1] };
            var open = Enumerable.Repeat(edge.Any(h => m.At(h).Y > OpenOver), 2).ToArray();
            var rows = new int[3][];
            for (var r = 0; r < 3; r++)
                rows[r] = edge.Select((e, k) =>
                {
                    var at = m.At(e);
                    var q = Roll(at.Y)[r];
                    var legs = at.X > LegsFrom && at.X < LegsTo;
                    if (open[k]) q = r == 0 ? (LipOut, at.Y - LipDown) : r == 1 ? (24, legs ? SkirtLow : MathF.Min(SkirtHigh, at.Y - LipDown - 30)) : q;
                    return Pt(1, Cover, at.X, q.Item2, HalfLong + q.Item1);
                }).ToArray();
            Strip(1, Cover, edge, rows[0]);
            if (!open[0] && !open[1]) Strip(1, Cover, rows[0], rows[1]);
            Strip(1, Cover, rows[1], rows[2]);
            // (its end at the hinge closed: turned away from the camera over him, the pile's foot's east end once thrown back)
            if (a == 0) Away(new[] { edge[0], rows[0][0], rows[1][0], rows[2][0] }, Cover.Colour, new Vector3(HisX[2], 20, HalfLong));
        }
        // (the sheet's hem over his half -- along the first seam it lies on the tufts' edges, straight from corner to corner -- rolled
        // over its east end as the quilt is)
        float Seam(int i) { int a = Math.Min(i / 3, acrossTufts - 1), i0 = 3 * a, i1 = i0 + 3; return over[1][i0] + (over[1][i1] - over[1][i0]) * (HisX[i] - HisX[i0]) / (HisX[i1] - HisX[i0]); }
        var hem = HemOver(1, HisX, i => over[0][i], Seam);
        RollOver(1, Sheet, hem.Select(r => r[^1]).ToArray(), Vector3.UnitX);
        // (the foot's east corner: the two rolls joined round it)
        {
            float x = HisX[^1], h = over[^1][^1];
            var top = Pt(1, Cover, x, h, HalfLong);
            int[] east = new int[3], south = new int[3], round = new int[3];
            for (var r = 0; r < 3; r++)
            {
                var q = Roll(h)[r];
                east[r] = Pt(1, Cover, x + q.Out, q.Y, HalfLong);
                south[r] = Pt(1, Cover, x, q.Y, HalfLong + q.Out);
                round[r] = Pt(1, Cover, x + q.Out * 0.72f, q.Y, HalfLong + q.Out * 0.72f);
            }
            Face(1, Cover, top, east[0], round[0]); Face(1, Cover, top, round[0], south[0]);
            for (var r = 0; r < 2; r++)
            {
                Face(1, Cover, east[r], east[r + 1], round[r + 1], round[r]);
                Face(1, Cover, round[r], round[r + 1], south[r + 1], south[r]);
            }
        }

        // His half's underside: the same tufts, hanging, and a plain band under the hem
        Quilt(1, Under, HisX, quiltZ, (_, _) => -UnderDeep, -Puff);
        var seams = HisX.Where((_, i) => i % 3 == 0).ToArray();
        Strip(1, Under, seams.Select(x => Pt(1, Under, x, -UnderDeep, RowZ[0])).ToArray(), seams.Select(x => Pt(1, Under, x, -UnderDeep, RowZ[1])).ToArray());
        // The fold's roll, along the hinge: from the underside's edge round the hinge's west side to the west half's top's height and over
        // it. Thrown back it stands east of the hinge, from the pile's top round and down to the mattress; over him, every polygon of it
        // faces west or down -- away from the camera, never drawn. Its ends closed where they stay inside the quilt.
        {
            (float X, float Y)[] turn = { (0, 2 * HingeHigh + UnderDeep), (28, 143), (50, 119), (58, 84), (54, 40), (44, 0) };
            var zs = new[] { RowZ[0] + 6, quiltZ[3], quiltZ[6], quiltZ[9], quiltZ[12], HalfLong - 6 };
            var rows = zs.Select(z => turn.Select(t => Pt(1, Under, HingeX - t.X, 2 * HingeHigh - t.Y, z)).ToArray()).ToArray();
            for (var k = 0; k + 1 < rows.Length; k++)
                for (var t = 0; t + 1 < turn.Length; t++)
                    Away(new[] { rows[k][t], rows[k][t + 1], rows[k + 1][t + 1], rows[k + 1][t] }, Under.Colour, new Vector3(HingeX, HingeHigh - 15, (zs[k] + zs[k + 1]) / 2));
            foreach (var (z, end) in new[] { (zs[0], rows[0]), (zs[^1], rows[^1]) })
                Away(new[] { end[0], end[1], end[2], end[3] }, Cover.Colour, new Vector3(HingeX - 20, 0, z * 0.9f));
        }
        return m.ToBody(header);
    }
    // (so many tufts' lines from `from` to `to`: each tuft's seam, then its raised square's two, TuftIn of its width in from its seams)
    private const float TuftIn = 0.28f;
    private static float[] Lines(float from, float to, int tufts) => Lines(Enumerable.Range(0, tufts + 1).Select(k => from + k * (to - from) / tufts).ToArray());
    private static float[] Lines(params float[] seams)
        => Enumerable.Range(0, seams.Length - 1).SelectMany(k => new[] { seams[k], seams[k] + TuftIn * (seams[k + 1] - seams[k]), seams[k + 1] - TuftIn * (seams[k + 1] - seams[k]) }).Append(seams[^1]).ToArray();
    // (the foot of his half: open where its top stands higher than OpenOver -- its lip there LipOut out and LipDown down; the skirt
    // under it SkirtLow high between LegsFrom and LegsTo across -- his legs, and his feet as the camera sees them against the foot --
    // up to SkirtHigh beside that)
    private const float OpenOver = 170, LipOut = 30, LipDown = 8, SkirtLow = 45, SkirtHigh = 150, LegsFrom = 250, LegsTo = 690;


    // An animation played backwards: keyframe j the original's n-1-j; the move into it (time, root step, master bits) the original's move
    // into keyframe n-j, the step turned round; the first keyframe no step. `keep`: of the original's first so many keyframes only. It
    // holds its last keyframe (its loop the last). It ends as high as it starts: the original's rise (the get-up's 55 -- its drop off
    // the bed's edge onto the floor) taken off its last move down. Gravity has set him on the bed's top before he sits down; a move
    // that took him under it was half stopped by the bed, and the sitting down got him only 988 of its 1,250 across it -- pos_point()
    // then jumped him the rest (the engine, 2026-12-12)
    public static byte[] Reversed(byte[] anim, int keep = 0)
    {
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(anim), bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
        var n = keep > 0 ? Math.Min(keep, frames) : frames;
        var size = 8 + bones * 8;
        var o = new byte[8 + n * size];
        Array.Copy(anim, o, 8);
        BinaryPrimitives.WriteUInt16LittleEndian(o, (ushort)n);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(4), (ushort)(n - 1));
        for (var j = 0; j < n; j++)
        {
            int to = 8 + j * size, from = 8 + (n - 1 - j) * size;
            Array.Copy(anim, from, o, to, size);
            var move = 8 + (j == 0 ? n - 1 : n - j) * size;
            BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(to), BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(j == 0 ? 8 : move)));
            for (var k = 0; k < 3; k++)
                BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(to + 2 + k * 2), j == 0 ? (short)0 : (short)-BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(move + 2 + k * 2)));
            // (the master record's bits -- rotation, no gravity -- the move's)
            BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(to + 8), BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(move + 8)));
        }
        // (level at the end: the last move down raised by what the moves come down in all)
        var down = -Enumerable.Range(0, n).Sum(j => (int)BinaryPrimitives.ReadInt16LittleEndian(o.AsSpan(8 + j * size + 4)));
        for (var j = n - 1; j > 0 && down > 0; j--)
        {
            var y = BinaryPrimitives.ReadInt16LittleEndian(o.AsSpan(8 + j * size + 4));
            if (y >= 0) continue;
            var up = Math.Min(down, -y);
            BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + j * size + 4), (short)(y + up));
            down -= up;
        }
        return o;
    }

    // Entity 0's getting into bed: BedSitDown and BedLieDown appended to ANIM.HQR (once: a build that has them keeps them)
    private static string InstallAnims(string gameDirectory)
    {
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(animPath) || !File.Exists(ressPath)) return "WARNING: getting into bed: no ANIM.HQR or RESS.HQR -- not made";
        var table = HqrArchive.Open(ressPath).Read(44);
        var hero = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == 0);
        if (hero is null) return "WARNING: getting into bed: no entity 0";
        var made = new List<string>();
        foreach (var (generic, source, keep, name) in new[] { (BedSitDown, GetUpAnim, 0, "sitting down on the bed"), (BedLieDown, SitUpAnim, SitUpKept, "lying down") })
        {
            if (hero.Anims.Any(a => a.Generic == generic)) { made.Add($"{generic} kept"); continue; }
            var at = HqrArchive.CountEntries(animPath);
            File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(Reversed(HqrArchive.Open(animPath).Read(source), keep))));
            table = RaceTrackJumpAnim.WithAnim(table, 0, generic, at);
            made.Add($"{generic} {name} (ANIM.HQR {source} reversed) as ANIM.HQR {at}");
        }
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return $"getting into bed, entity 0: {string.Join(", ", made)}";
    }
}

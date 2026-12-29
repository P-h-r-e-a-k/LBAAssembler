using System.Numerics;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The couple's duvet in one piece (the user, 2026-12-27: "We still need to fix the bed in Twinsen's house, it looks like each half of
// the duvet is unconnected and folds back separately, let's instead of them fold back diagonally as this would look more natural
// anyway. When it's just Twinsen in the bed it looks okay, it's when Zoe is in there that we still have issues"). Until then its two
// halves were two duvets side by side: each rolled down along their seam, each with its own three strips drawn back over its own foot
// end, each as high along the seam as its own sleeper had it -- one of them up, the halves stood apart, the sheet between them.
// Now it is one quilt, and whoever gets up turns back their own upper corner:
//   - One top over the bed (CornerHigh): along the seam both halves are as high as each other in every state of the two -- over her
//     while she is in the bed (whatever her half is doing), as his has it at the stage it is at while she isn't (RACEMOD.CPP pull_in=,
//     pull_made=, pull_rest=: each half's bodies by the other's state). Still two props, for the order they are drawn in: Twinsen, his
//     side, Zoe, hers -- each of the two sits up through their own side, in front of what is behind them. No rolled sides along the
//     seam: two rows of tufts meeting as any two do.
//   - The corner: a triangle of the quilt turned over about a crease that starts where the seam meets the head edge (CornerPivot) and
//     swings out from the head edge to CornerTurn across that side -- his from the seam to the bed's west side by his knee, hers to
//     its east side by her hip -- the corner laid on its back toward the middle and the foot of the bed, its underside up (a
//     shade or two paler than the top, flat, a hem of its own cloth along its edges: Lining, TurnedHem), rolled round along the crease
//     into the part that still lies over the bed. All of it on its own side of the seam.
//   - On the way (a stage a body, as the whole duvet's): each stage is modelled as it lies at its start -- the crease where it is by
//     then, the corner flat on its back on the quilt as far as it has come, following what it lies on -- and within the stage the fold
//     rolls on: the roll and the strip it is about to take up turn about the pivot with the crease (bone 1), the corner laid over
//     twice as far (bone 2), the hanging side by the crease slides down the bed's side with it (bone 3). All three turns are about the
//     pivot's upright: the next stage's body is where this one ends.
internal static partial class HouseDuvet
{
    // how far the crease swings out from the head edge, all the way (degrees: the corner lies turned twice as far, just short of the seam)
    internal const float CornerTurn = 43;
    // the underside where a corner lies turned over: a shade or two paler than the top, as the turned corner is told from the quilt
    // it lies on by its colour alone -- and no more: lit by the day it is teal still (three shades paler it went near white, with
    // a band of specks across it, 2026-12-28). Flat, without the quilt's lines: one even shade. Its hem: a band of this width along
    // the turned corner's edges -- the head edge from the crease to the tip, round it and back along the side -- a shade paler again
    private static readonly Finish Lining = new(10 * 16 + 5, 0.9f), TurnedHem = new(10 * 16 + 6, 0.9f);
    private const float HemBand = 20;
    // the fold's roll: its middle's radius (the corner lies flat on the quilt: twice this its thickness)
    private const float Thick = Base - UnderY, FoldR = Thick / 2;
    // the couple's halves' bodies: a stage each (Generic on), the bed made (Made), left turned back (Rest) -- and, his, those InAdd
    // further on while she lies in the bed; hers while she is out of it by the stage his is at: made from MadeBy, turned back from RestBy
    public const int InAdd = 20, MadeBy = 40, RestBy = 60;
    // the pull='s axis: the pivot's upright
    public const int CornerAxis = 1;
    // (where the crease is as a stage starts: 0 to Stages)
    internal static float CreaseAt(float phase) => CornerTurn * Math.Clamp(phase / Stages, 0, 1);
    // How much of the shape over a sleeper is left at a stage (0 to Stages - 1; -1: none, nobody in it): over their chest (the head
    // end) till they have sat up, over their legs (the foot end) till the corner is nearly down -- flat as the last stage ends, as
    // the bed left turned back is
    private const float ChestFrom = 0.12f, ChestFlat = 0.6f, LegsFrom = 0.55f, LegsFlat = 0.95f;
    internal static (float Head, float Foot) CornerKept(int stage)
    {
        if (stage < 0) return (0, 0);
        if (stage == 0) return (1, 1);
        var um = (stage + 0.5f) / Stages;
        return (Math.Clamp(1 - (um - ChestFrom) / (ChestFlat - ChestFrom), 0, 1), stage >= Stages - 1 ? 0 : Math.Clamp(1 - (um - LegsFrom) / (LegsFlat - LegsFrom), 0, 1));
    }
    // (a row's: 0 the head edge's, 1 + j the quilt's line j)
    private static float[] KeptRows((float Head, float Foot) kept, int rows) => Enumerable.Range(0, rows).Select(r =>
    {
        var t = Math.Clamp((r - 1 - 3 * (HeadTufts - 1)) / 6f, 0, 1);
        return kept.Head + (kept.Foot - kept.Head) * t * t * (3 - 2 * t);
    }).ToArray();

    // A half's body: whose, its stage (0 to Stages - 1; -1 the bed made; Stages left turned back), how much of his shape is left (his
    // stage's: CornerKept -- none: he is out of the bed), whether she lies in the bed
    internal sealed record CornerBody(bool Hers, int Stage, (float Head, float Foot) His, bool HerIn)
    {
        public string What => Hers ? HerWhat : HisWhat;
    }

    // The top's height over the bed's at a line across and a row (0 the head edge's, 1 + j the quilt's line j):
    //   his side, she out of the bed: the whole duvet's over him (Over), as much as his stage keeps;
    //   his side, she in it: the couple's (Couple) as much as his stage keeps -- and no lower than her side of it holds it up: all of it
    //     along the seam, none from his east hand's line (CoupleFrom) on;
    //   her side, she in it: the couple's -- her chest's rows as much as her stage keeps, her legs' always (she is drawn before her side
    //     of it: what of her stood over it flattened was seen past it, 2026-12-21), all of it along the seam;
    //   her side, she out: the whole duvet's as it falls away from him, as much as his stage keeps.
    // And never under the bed made's (Flat) where nobody holds it up.
    private static float[][]? coupleTop;
    private static float[][] CoupleTop => coupleTop ??= Couple;
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    internal static float CornerHigh(CornerBody of, int i, int r)
    {
        var his = KeptRows(of.His, RowZ.Length)[r];
        float crown = Flat[r][i] - Base, alone = Over[r][i] - Base, both = CoupleTop[r][i] - Base;
        if (!of.HerIn) return Base + MathF.Max(his * alone, crown * (1 - his));
        if (!of.Hers)
        {
            var held = Smooth((AcrossX[i] - AcrossX[CoupleFrom]) / (AcrossX[SeamLine] - AcrossX[CoupleFrom]));
            return Base + MathF.Max(MathF.Max(his, held) * both, crown * (1 - his));
        }
        var hers = KeptRows((CornerKept(of.Stage).Head, 1), RowZ.Length)[r];
        var kept = hers + (1 - hers) * (1 - Smooth((AcrossX[i] - AcrossX[SeamLine]) / (AcrossX[SeamLine + 3] - AcrossX[SeamLine])));
        return Base + MathF.Max(kept * both, crown * (1 - kept));
    }

    // Where the seam meets the head edge: what the crease turns about
    internal static Vector2 CornerPivot => new(AcrossX[SeamLine], HeadEdge);

    // The fold at an angle (degrees): a place on the quilt (from the pivot: `u` out across its side, `v` down the bed, `e` over its
    // underside) past the crease, where it lies turned over -- round the roll, then flat on its back on the quilt (`top`: the top's
    // height there, at a place across and along). `own`: the top's height at the place itself, the crease's as it starts
    private static Vector3 CornerFold(bool hers, float degrees, float u, float v, float e, float own, Func<float, float, float> top, out float past)
    {
        float a = degrees * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
        float along = u * c + v * s;
        past = u * s - v * c;
        var pivot = CornerPivot;
        Vector2 At(float t, float d) { float uu = t * c - d * s, vv = t * s + d * c; return new(pivot.X + (hers ? uu : -uu), pivot.Y + vv); }
        var crease = At(along, 0);
        var at = lerp(own, top(crease.X, crease.Y), Smooth(past / 30));
        float mid = at - Thick / 2, round = past / FoldR, radius = MathF.Max(1.5f, FoldR + Thick / 2 - e);
        if (round <= MathF.PI)
        {
            var q = At(along, -radius * MathF.Sin(round));
            return new Vector3(q.X, mid + FoldR - radius * MathF.Cos(round), q.Y);
        }
        var d = past - MathF.PI * FoldR;
        var lies = At(along, d);
        // (lying on the quilt: over its tufts by a little, from the roll on)
        var on = lerp(at, top(lies.X, lies.Y) + Puff * 0.6f, Smooth(d / 40));
        return new Vector3(lies.X, on + 2 * FoldR - e, lies.Y);
        static float lerp(float x, float y, float t) => x + (y - x) * t;
    }

    // A side's body (`trace`: its points as they are placed, for duvetpreview's `corner pops` -- where on the quilt each is (X across,
    // E over the underside, Z along), whether turned over, its bone, where it is; the points the crease's cut makes left out)
    internal static Body BuildCorner(byte[] header, CornerBody of, List<(Vector3 On, bool Over, int Bone, Vector3 At)>? trace = null)
    {
        var hers = of.Hers;
        int from = hers ? SeamLine : 0, to = hers ? AcrossX.Length - 1 : SeamLine, edge = hers ? to : from;
        var bed = Home;
        float[] rowZ = RowZ, quiltZ = RowZ[1..];
        int lines = quiltZ.Length, across = (to - from) / 3, along = (lines - 1) / 3;
        var pivot = CornerPivot;
        float dir = hers ? 1 : -1;
        var moving = of.Stage >= 0 && of.Stage < Stages;
        // (the crease as the body has it, and where the stage takes it)
        float turn0 = of.Stage < 0 ? 0 : CreaseAt(of.Stage), turn1 = moving ? CreaseAt(of.Stage + 1) : turn0;
        var folded = turn0 > 0.5f;
        float drape = hers ? bed.EastDrape : bed.WestDrape;
        string name = of.Stage < 0 ? $"{of.What}, the bed made" : of.Stage >= Stages ? $"{of.What}, left turned back" : of.Stage == 0 ? of.What : $"{of.What}, turned back {of.Stage} of {Stages}";

        float High(int i, int r) => CornerHigh(of, i, r);
        // (the top between its tufts' corners, anywhere on this side: what the corner lies on)
        var cornerX = Enumerable.Range(0, across + 1).Select(a => AcrossX[from + 3 * a]).ToArray();
        var cornerZ = Enumerable.Range(0, along + 1).Select(b => quiltZ[3 * b]).Prepend(rowZ[0]).ToArray();
        var cornerH = Enumerable.Range(0, cornerZ.Length).Select(b => Enumerable.Range(0, across + 1).Select(a => High(from + 3 * a, b == 0 ? 0 : 1 + 3 * (b - 1))).ToArray()).ToArray();
        float Top(float x, float z)
        {
            int a = 0, b = 0;
            while (a + 2 < cornerX.Length && cornerX[a + 1] < x) a++;
            while (b + 2 < cornerZ.Length && cornerZ[b + 1] < z) b++;
            float s = Math.Clamp((x - cornerX[a]) / (cornerX[a + 1] - cornerX[a]), 0, 1), t = Math.Clamp((z - cornerZ[b]) / (cornerZ[b + 1] - cornerZ[b]), 0, 1);
            return (cornerH[b][a] * (1 - s) + cornerH[b][a + 1] * s) * (1 - t) + (cornerH[b + 1][a] * (1 - s) + cornerH[b + 1][a + 1] * s) * t;
        }

        // ---- The quilt as it lies flat, its points: a place on it (X, Z; `E` over its underside), where the point is while its part of
        // the quilt lies over the bed (Lies), the top's height there (Own), and how far out past the mattress's side it is, hanging
        // down beside it (Out; `Edge`: the top's height at the side it hangs from)
        var pts = new List<(float X, float Z, float E, Vector3 Lies, float Own, float Out)>();
        // (the polygons: Top -- seen only while it lies over the bed; Under -- only turned over; Rim -- either way)
        var faces = new List<(int[] P, int Colour, int Kind)>();
        const int TopKind = 0, UnderKind = 1, RimKind = 2;
        int Pt(float x, float z, float e, Vector3 lies, float own, float outBy = 0) { pts.Add((x, z, e, lies, own, outBy)); return pts.Count - 1; }
        int OnTop(float x, float z, float y, float own, float over = 0) => Pt(x, z, Thick + over, new Vector3(x, y, z), own);
        Vector3 Ref(int p) => new(pts[p].X, pts[p].E, pts[p].Z);
        float x0 = MathF.Min(AcrossX[from], AcrossX[to]), x1 = MathF.Max(AcrossX[from], AcrossX[to]);
        // (a polygon, in triangles, facing away from the quilt's inside as it lies flat; a square cut along the diagonal that stands out)
        void Face(int kind, Finish f, params int[] hs)
        {
            var at = hs.Select(Ref).ToArray();
            var c = at.Aggregate(Vector3.Zero, (s, v) => s + v) / at.Length;
            var inside = new Vector3(Math.Clamp(c.X, x0 + 30, x1 - 30), Thick / 2, Math.Clamp(c.Z, HeadEdge + 30, bed.FootEnd - 30));
            if (Vector3.Dot(PalaceTorturers.Newell(at), c - inside) < 0) hs = hs.Reverse().ToArray();
            if (hs.Length == 3) { faces.Add((hs, f.Colour, kind)); return; }
            var lie = hs.Select(h => pts[h].Lies).ToArray();
            var n = Vector3.Cross(lie[1] - lie[0], lie[2] - lie[0]);
            var k = kind == TopKind && n.LengthSquared() > 1e-6f && Vector3.Dot(n, lie[3] - lie[0]) > 0 ? 1 : 0;
            faces.Add((new[] { hs[k], hs[k + 1], hs[k + 2] }, f.Colour, kind));
            faces.Add((new[] { hs[k], hs[k + 2], hs[(k + 3) % 4] }, f.Colour, kind));
        }
        void Strip(int kind, Finish f, int[] a, int[] b) { for (var k = 0; k + 1 < a.Length; k++) Face(kind, f, a[k], a[k + 1], b[k + 1], b[k]); }
        (float Out, float Y)[] Roll(float h, float low, float last = 11) => new[] { (22f, h - 0.3f * (h - low)), (30f, h - 0.72f * (h - low)), (last, low) };

        // The top's tufts (as the whole duvet's: a cushion of points of its own each), and the underside's -- those the corner may take
        var corner = new int[across, along, 2, 2];
        float SideOf(float x, float z, float degrees) { float a = degrees * MathF.PI / 180; return dir * (x - pivot.X) * MathF.Sin(a) - (z - pivot.Y) * MathF.Cos(a); }
        for (var a = 0; a < across; a++)
            for (var b = 0; b < along; b++)
            {
                int[,] q = new int[2, 2], p = new int[2, 2];
                for (var u = 0; u < 2; u++)
                    for (var v = 0; v < 2; v++)
                    {
                        int i = from + 3 * a + 3 * u, j = 3 * b + 3 * v, ri = from + 3 * a + 1 + u, rj = 3 * b + 1 + v;
                        corner[a, b, u, v] = q[u, v] = OnTop(AcrossX[i], quiltZ[j], High(i, 1 + j), High(i, 1 + j));
                        p[u, v] = OnTop(AcrossX[ri], quiltZ[rj], High(ri, 1 + rj) + Puff, High(ri, 1 + rj), Puff);
                    }
                Face(TopKind, bed.Cover, p[0, 0], p[1, 0], p[1, 1], p[0, 1]);
                Face(TopKind, bed.Cover, q[0, 0], q[1, 0], p[1, 0], p[0, 0]);
                Face(TopKind, bed.Cover, q[1, 0], q[1, 1], p[1, 1], p[1, 0]);
                Face(TopKind, bed.Cover, q[1, 1], q[0, 1], p[0, 1], p[1, 1]);
                Face(TopKind, bed.Cover, q[0, 1], q[0, 0], p[0, 0], p[0, 1]);
                if (!folded || !new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Any(w => SideOf(AcrossX[from + 3 * a + 3 * w.Item1], quiltZ[3 * b + 3 * w.Item2], turn0) > 0)) continue;
                // (the underside: flat from tuft corner to tuft corner)
                for (var u = 0; u < 2; u++)
                    for (var v = 0; v < 2; v++)
                    {
                        int i = from + 3 * a + 3 * u, j = 3 * b + 3 * v;
                        q[u, v] = Pt(AcrossX[i], quiltZ[j], 0, default, High(i, 1 + j));
                    }
                Face(UnderKind, Lining, q[0, 0], q[1, 0], q[1, 1], q[0, 1]);
            }

        // The sheet's hem over the head edge, as the whole duvet's: the head edge, the fold's edge, its step down onto the quilt; the
        // head edge rolled under, round to the underside; the underside's own hem along it (TurnedHem), flush with the lining
        int[][] hem;
        {
            float SeamH(int i) { int a = Math.Min((i - from) / 3, across - 1), i0 = from + 3 * a, i1 = i0 + 3; return High(i0, 1) + (High(i1, 1) - High(i0, 1)) * (AcrossX[i] - AcrossX[i0]) / (AcrossX[i1] - AcrossX[i0]); }
            var fold = (Hem - 14) / Hem;
            var all = Enumerable.Range(from, to - from + 1).ToArray();
            hem = new[]
            {
                all.Select(i => OnTop(AcrossX[i], rowZ[0], High(i, 0) + SheetOver, High(i, 0), SheetOver)).ToArray(),
                all.Select(i => OnTop(AcrossX[i], rowZ[1] - 14, High(i, 0) + (SeamH(i) - High(i, 0)) * fold + SheetOver, High(i, 0) + (SeamH(i) - High(i, 0)) * fold, SheetOver)).ToArray(),
                all.Select(i => OnTop(AcrossX[i], rowZ[1], SeamH(i) + 1.5f, SeamH(i), 1.5f)).ToArray(),
            };
            Strip(TopKind, bed.Sheet, hem[0], hem[1]);
            Strip(TopKind, bed.Sheet, hem[1], hem[2]);
            var row = hem[0];
            var head = KeptRows(of.Hers && of.HerIn ? (CornerKept(of.Stage).Head, 1) : of.His, 1)[0];
            foreach (var (o, part) in new[] { (9f, 0.3f), (12f, 0.72f), (2f, 1f) })
            {
                var next = all.Select((i, k) =>
                {
                    var y = High(i, 0) + SheetOver;
                    var under = UnderY - 1 + head * (y - 34 - (UnderY - 1));
                    return Pt(AcrossX[i], rowZ[0] - o, Thick + SheetOver - part * (Thick + SheetOver + 1), new Vector3(AcrossX[i], y - part * (y - under), rowZ[0] - o), High(i, 0));
                }).ToArray();
                Strip(RimKind, bed.Sheet, row, next);
                row = next;
            }
            if (folded)
            {
                var third = Enumerable.Range(0, across + 1).Select(a => from + 3 * a).ToArray();
                var band = third.Select(i => Pt(AcrossX[i], rowZ[0] + HemBand, 0, default, High(i, 0))).ToArray();
                Strip(UnderKind, TurnedHem, third.Select(i => Pt(AcrossX[i], rowZ[0] - 2, -1, default, High(i, 0))).ToArray(), band);
                Strip(UnderKind, Lining, band, third.Select(i => Pt(AcrossX[i], rowZ[1], 0, default, High(i, 1))).ToArray());
            }
        }

        // The side past the mattress's: hanging down beside it from the top's edge, rolled as the whole duvet's sides are -- out flat,
        // it is this much of that way round (the corner turned over takes its part of it along, lying flat)
        const float OutFlat = 0.6f;
        var low = -drape;
        int[][] Hang(int[] top, Finish f, float last = 11)
        {
            var rows = new List<int[]> { top };
            var flat = top.Select(_ => 0f).ToArray();
            var was = top.Select(h => pts[h].Lies).ToArray();
            for (var r = 0; r < 3; r++)
            {
                var next = top.Select((h, k) =>
                {
                    var p = pts[h];
                    var q = Roll(p.Lies.Y, low, last)[r];
                    var lies = new Vector3(p.X + dir * q.Out, q.Y, p.Z);
                    flat[k] += OutFlat * Vector3.Distance(was[k], lies);
                    was[k] = lies;
                    return Pt(p.X + dir * flat[k], p.Z, p.E, lies, p.Own, flat[k]);
                }).ToArray();
                Strip(TopKind, f, rows[^1], next);
                rows.Add(next);
            }
            return rows.ToArray();
        }
        var sideTop = Enumerable.Range(0, along + 1).Select(b => b < along ? corner[hers ? across - 1 : 0, b, hers ? 1 : 0, 0] : corner[hers ? across - 1 : 0, along - 1, hers ? 1 : 0, 1]).ToArray();
        var hung = Hang(sideTop, bed.Cover);
        var hungHem = Hang(hem.Select(r => r[hers ? ^1 : 0]).ToArray(), bed.Sheet);
        if (folded)
        {
            // (its underside, and its end's edge, once it is turned over: the quilt's lines as far as the corner may reach -- the hem
            // a band along its end)
            {
                var rows = hung;
                var take = rows[0].Select((h, k) => k).Where(k => SideOf(pts[rows[3][k]].X, pts[rows[0][Math.Max(0, k - 1)]].Z, turn0) > 0).ToArray();
                if (take.Length >= 2)
                {
                    int[] Under(int[] row, float e, float further = 0) => take.Select(k => { var p = pts[row[k]]; return Pt(p.X + dir * further, p.Z, e, default, p.Own, p.Out + further); }).ToArray();
                    int[] inner = Under(rows[0], 0), mid = Under(rows[3], 0, -HemBand), end = Under(rows[3], 0), round = Under(rows[3], Thick / 2, 9), upper = Under(rows[3], Thick);
                    Strip(UnderKind, Lining, inner, mid);
                    Strip(UnderKind, TurnedHem, mid, end);
                    Strip(UnderKind, Lining, end, round);
                    Strip(UnderKind, Lining, round, upper);
                }
            }
            // (and the corner's tip, past the mattress's side at the head edge: the head edge's hem on across it to the end, round the
            // tip and into the side's; its edges' thickness, the end's and the head edge's)
            {
                var (at, far) = (pts[hungHem[0][0]], new[] { pts[hungHem[3][0]], pts[hungHem[3][0]], pts[hungHem[3][2]] });
                float[] zs = { rowZ[0] - 2, rowZ[0] + HemBand, rowZ[1] }, es = { -1, 0, 0 };
                int[] Row(Func<int, float> x, Func<int, float> outBy, Func<int, float> e) => Enumerable.Range(0, 3).Select(k => Pt(x(k), zs[k], e(k), default, far[k].Own, outBy(k))).ToArray();
                int[] inner = Row(k => at.X, k => 0, k => es[k]), mid = Row(k => far[k].X - dir * HemBand, k => far[k].Out - HemBand, k => es[k]), end = Row(k => far[k].X, k => far[k].Out, k => es[k]);
                int[] round = Row(k => far[k].X + dir * 9, k => far[k].Out + 9, k => Thick / 2), upper = Row(k => far[k].X, k => far[k].Out, k => Thick + (k == 2 ? 1.5f : SheetOver));
                Face(UnderKind, TurnedHem, inner[0], mid[0], mid[1], inner[1]);
                Face(UnderKind, TurnedHem, mid[0], end[0], end[1], mid[1]);
                Face(UnderKind, Lining, inner[1], mid[1], mid[2], inner[2]);
                Face(UnderKind, TurnedHem, mid[1], end[1], end[2], mid[2]);
                Strip(UnderKind, Lining, end, round);
                Strip(UnderKind, Lining, round, upper);
                var over = Pt(at.X, zs[0], Thick + SheetOver, default, at.Own);
                Face(UnderKind, Lining, inner[0], end[0], upper[0], over);
            }
        }

        // The foot: rolled down beside the mattress, round its corner with the side
        for (var a = 0; a < across; a++)
        {
            var rows = new List<int[]> { new[] { corner[a, along - 1, 0, 1], corner[a, along - 1, 1, 1] } };
            for (var r = 0; r < 3; r++)
            {
                var next = rows[0].Select(h => { var p = pts[h]; var q = Roll(p.Lies.Y, -bed.FootDrape)[r]; return Pt(p.X, p.Z + q.Out, Thick - (p.Lies.Y - q.Y), new Vector3(p.X, q.Y, p.Z + q.Out), p.Own); }).ToArray();
                Strip(TopKind, bed.Cover, rows[^1], next);
                rows.Add(next);
            }
        }
        {
            float x = AcrossX[edge], h = High(edge, lines), z = bed.FootEnd;
            var top = OnTop(x, z, h, h);
            int[] alongX = new int[3], alongZ = new int[3], round = new int[3];
            for (var r = 0; r < 3; r++)
            {
                (float Out, float Y) qx = Roll(h, low)[r], qz = Roll(h, -bed.FootDrape)[r];
                alongX[r] = Pt(x + dir * qx.Out, z, Thick - (h - qx.Y), new Vector3(x + dir * qx.Out, qx.Y, z), h);
                alongZ[r] = Pt(x, z + qz.Out, Thick - (h - qz.Y), new Vector3(x, qz.Y, z + qz.Out), h);
                round[r] = Pt(x + dir * qx.Out * 0.72f, z + qz.Out * 0.72f, Thick - (h - (qx.Y + qz.Y) / 2), new Vector3(x + dir * qx.Out * 0.72f, (qx.Y + qz.Y) / 2, z + qz.Out * 0.72f), h);
            }
            Face(TopKind, bed.Cover, top, alongX[0], round[0]); Face(TopKind, bed.Cover, top, round[0], alongZ[0]);
            for (var r = 0; r < 2; r++)
            {
                Face(TopKind, bed.Cover, alongX[r], alongX[r + 1], round[r + 1], round[r]);
                Face(TopKind, bed.Cover, round[r], round[r + 1], alongZ[r + 1], alongZ[r]);
            }
        }
        // (his side's edge along the seam, down to the mattress: behind her side of it from the room's camera wherever the two are as
        // high as each other -- every state the two are ever in -- and a wall, not a gap, should they not be)
        if (!hers)
        {
            var edgeTop = Enumerable.Range(0, along + 1).Select(b => b < along ? corner[across - 1, b, 1, 0] : corner[across - 1, along - 1, 1, 1]).Prepend(hem[0][^1]).ToArray();
            Strip(TopKind, bed.Cover, edgeTop, edgeTop.Select(h => { var p = pts[h]; return Pt(p.X + 4, p.Z, -Thick, new Vector3(p.X, 0, p.Z), p.Own); }).ToArray());
        }

        // ---- Cut along the crease, and across the roll; each part put where it lies
        float Side(int p) => SideOf(pts[p].X, pts[p].Z, turn0);
        var uncut = pts.Count;
        var tris = faces.Select(f => (f.P, f.Colour, f.Kind, Over: false)).ToList();
        if (folded)
        {
            var cuts = new Dictionary<(int, int, int), int>();
            int Cut(int a, int b, float at, int which)
            {
                var key = (Math.Min(a, b), Math.Max(a, b), which);
                if (cuts.TryGetValue(key, out var had)) return had;
                float sa = Side(a) - at, sb = Side(b) - at, t = sa / (sa - sb);
                var (p, q) = (pts[a], pts[b]);
                return cuts[key] = Pt(p.X + (q.X - p.X) * t, p.Z + (q.Z - p.Z) * t, p.E + (q.E - p.E) * t, Vector3.Lerp(p.Lies, q.Lies, t), p.Own + (q.Own - p.Own) * t, p.Out + (q.Out - p.Out) * t);
            }
            List<(int[] P, int Colour, int Kind, bool Over)> Split(List<(int[] P, int Colour, int Kind, bool Over)> list, float at, int which, bool mark)
            {
                var made = new List<(int[] P, int Colour, int Kind, bool Over)>();
                foreach (var f in list)
                {
                    if (!mark && !f.Over) { made.Add(f); continue; }
                    var s = f.P.Select(h => Side(h) - at).Select(v => v > 0.5f ? 1 : v < -0.5f ? -1 : 0).ToArray();
                    void Add(bool over, params int[] tri) => made.Add((tri, f.Colour, f.Kind, mark ? over : f.Over));
                    if (!s.Contains(1) || !s.Contains(-1)) { Add(s.Contains(1), f.P); continue; }
                    if (s.Contains(0))
                    {
                        // (a corner on the line: cut through it and the side across from it)
                        var k = Array.IndexOf(s, 0);
                        int z = f.P[k], n = f.P[(k + 1) % 3], p = f.P[(k + 2) % 3], mid = Cut(n, p, at, which);
                        Add(s[(k + 1) % 3] > 0, z, n, mid);
                        Add(s[(k + 2) % 3] > 0, z, mid, p);
                        continue;
                    }
                    // (one corner on its own side of the line: its triangle, and the other two's square)
                    var lone = Enumerable.Range(0, 3).First(k => s[(k + 1) % 3] != s[k] && s[(k + 2) % 3] != s[k]);
                    int a = f.P[lone], b = f.P[(lone + 1) % 3], c = f.P[(lone + 2) % 3], ab = Cut(a, b, at, which), ca = Cut(c, a, at, which);
                    Add(s[lone] > 0, a, ab, ca);
                    Add(s[lone] < 0, ab, b, c);
                    Add(s[lone] < 0, ab, c, ca);
                }
                return made;
            }
            tris = Split(tris, 0, 0, true);
            tris = Split(tris, MathF.PI * FoldR / 2, 1, false);
            tris = Split(tris, MathF.PI * FoldR, 2, false);
        }
        // (seen only one way up: the top where it lies over the bed, the underside where it is turned over)
        tris = tris.Where(t => t.Kind == RimKind || (t.Kind == UnderKind) == t.Over).ToList();
        tris = tris.Where(t => { var at = t.P.Select(Ref).ToArray(); return Vector3.Cross(at[1] - at[0], at[2] - at[0]).Length() > 1.5f; }).ToList();

        // The points where they lie, and their bones: 0 what lies still; 1 the roll, and what the crease is about to take up; 2 the
        // corner lying turned over; 3 the hanging side by the crease
        const float SlideFar = 1500, Taper = 220, OverTaper = 140;
        float outer = MathF.Abs(AcrossX[edge] - pivot.X);
        var m = new CarMesh(name, new[] { -1, 0, 1, 0 }) { Limit = Body.RacingLimit, Light = bed.Cover.Light };
        var pivot1 = m.P(0, new Vector3(pivot.X, 0, pivot.Y));
        var pivot2 = m.P(1, new Vector3(pivot.X, 0, pivot.Y));
        m.Pivot(1, pivot1);
        m.Pivot(2, pivot2);
        m.P(2, new Vector3(pivot.X, 0, pivot.Y));
        var slide = new Vector3(AcrossX[edge] - dir * SlideFar, 0, pivot.Y + outer * MathF.Tan(turn0 * MathF.PI / 180));
        m.Pivot(3, m.P(0, slide));
        m.P(3, slide);
        var taper = Smooth(turn0 / 8);
        var placed = new Dictionary<(int, bool), int>();
        int Placed(int p, bool over)
        {
            var q = pts[p];
            var side = folded ? Side(p) : -1;
            if (MathF.Abs(side) <= 0.5f) over = true;
            if (placed.TryGetValue((p, over), out var had)) return had;
            Vector3 at;
            int bone;
            if (over)
            {
                // (the side that hung, turned over with the corner: drawn in to the top's edge at the crease as the part lying still is,
                // out to its width from there on)
                var inBy = q.Out > 0 ? q.Out * taper * (1 - Smooth(side / OverTaper)) : 0;
                at = CornerFold(hers, turn0, dir * (q.X - pivot.X) - inBy, q.Z - pivot.Y, q.E, q.Own, Top, out var past);
                // (at the crease itself: where the part lying still has it -- the hanging side drawn in to the top's edge there)
                if (MathF.Abs(side) <= 0.5f && q.Lies != default && q.Out <= 0) at = q.Lies;
                else if (MathF.Abs(side) <= 0.5f && q.Out > 0) at = new Vector3(q.X - dir * q.Out, q.Own + q.E - Thick, q.Z);
                bone = !moving ? 0 : past < MathF.PI * FoldR + 4 ? 1 : 2;
            }
            else
            {
                at = q.Lies;
                bone = !moving ? 0 : SideOf(q.X, q.Z, turn1) > 0 ? 1 : 0;
                if (q.Out > 0 && folded)
                {
                    // (the hanging side comes up to the crease: drawn in to the top's edge there, its lower edge one line up to it;
                    // hanging as it does from Taper down the bed's side on)
                    var hangs = 1 - taper * (1 - Smooth(-side / Taper));
                    at = Vector3.Lerp(new Vector3(q.X - dir * q.Out, q.Own + q.E - Thick, q.Z), q.Lies, hangs);
                    if (moving && -side < Taper + 60) bone = 3;
                }
            }
            if (p < uncut) trace?.Add((Ref(p), over, bone, at));
            return placed[(p, over)] = m.P(bone, at);
        }
        // The polygons in the order they are drawn (Body.NoSort: the room's camera never turns): what lies over the bed, the furthest
        // first; then the corner turned over, on top of it
        var camera = bed.Camera;
        // (the head edge's roll where it is turned over: the lining's, not the sheet's cream -- a bar of it lay on the corner like a rod)
        var drawn = tris.Select(t => (Hs: t.P.Select(p => Placed(p, t.Over)).ToArray(), Colour: t.Over && t.Colour == bed.Sheet.Colour ? Lining.Colour : t.Colour, t.Over)).ToList();
        foreach (var t in drawn.Where(t => t.Hs.Distinct().Count() == 3).OrderBy(t => t.Over).ThenBy(t => t.Hs.Sum(h => Vector3.Dot(m.At(h), camera))))
            m.Raw(t.Hs, t.Colour, false);
        var body = m.ToBody(header);
        body.NoSort = true;
        return body;
    }

    // A stage's turns for the race file (pull_stage=: each bone's from the one it hangs from, 4,096 a turn; all none as it starts):
    // the roll's with the crease, the corner's as much again, the hanging side's slide down the bed's side
    internal static int[] CornerTurns(bool hers, int stage)
    {
        float a0 = CreaseAt(stage) * MathF.PI / 180, a1 = CreaseAt(stage + 1) * MathF.PI / 180;
        var sign = hers ? -1 : 1;
        var outer = MathF.Abs(AcrossX[hers ? AcrossX.Length - 1 : 0] - CornerPivot.X);
        var by = (int)MathF.Round((a1 - a0) * 4096 / MathF.Tau);
        return new[] { sign * by, sign * by, sign * (int)MathF.Round(outer * (MathF.Tan(a1) - MathF.Tan(a0)) / 1500 * 4096 / MathF.Tau) };
    }

    // The head edge at a phase where a hand holds it: `out` from the pivot across that side -- a little past it and over it. (`empty`:
    // nobody under that side)
    internal static Vector3 CornerEdgeAt(bool hers, bool otherIn, float phase, float outBy, bool empty = false)
    {
        var stage = Math.Clamp((int)MathF.Floor(phase), 0, Stages - 1);
        var of = new CornerBody(hers, stage, hers ? (otherIn ? (1f, 1f) : (0f, 0f)) : empty ? (0f, 0f) : CornerKept(stage), hers ? !empty : otherIn);
        int from = hers ? SeamLine : 0, to = hers ? AcrossX.Length - 1 : SeamLine;
        float Top(float x, float z)
        {
            // (the tufts' corners' heights, between them)
            int i = from, b = 0;
            while (i + 6 <= to && AcrossX[i + 3] < x) i += 3;
            var zs = Enumerable.Range(0, (RowZ.Length - 2) / 3 + 1).Select(k => RowZ[1 + 3 * k]).Prepend(RowZ[0]).ToArray();
            while (b + 2 < zs.Length && zs[b + 1] < z) b++;
            float s = Math.Clamp((x - AcrossX[i]) / (AcrossX[i + 3] - AcrossX[i]), 0, 1), t = Math.Clamp((z - zs[b]) / (zs[b + 1] - zs[b]), 0, 1);
            int r0 = b == 0 ? 0 : 1 + 3 * (b - 1), r1 = 1 + 3 * b;
            return (CornerHigh(of, i, r0) * (1 - s) + CornerHigh(of, i + 3, r0) * s) * (1 - t) + (CornerHigh(of, i, r1) * (1 - s) + CornerHigh(of, i + 3, r1) * s) * t;
        }
        var turn = CreaseAt(phase);
        var x = CornerPivot.X + (hers ? outBy : -outBy);
        Vector3 At(float v)
        {
            float a = turn * MathF.PI / 180, past = outBy * MathF.Sin(a) - v * MathF.Cos(a);
            var own = Top(x, HeadEdge + v) ;
            return past > 0 ? CornerFold(hers, turn, outBy, v, Thick + SheetOver, own, Top, out _) : new Vector3(x, own + SheetOver, HeadEdge + v);
        }
        Vector3 at = At(0), inward = At(40);
        return at + Vector3.Normalize(at - inward) * HandPast + new Vector3(0, HandOver, 0);
    }

    // The couple's halves' bodies: his -- a stage each, the bed made, left turned back, and all of them again with her lying beside
    // him; hers -- a stage each with her in it, and made and left turned back by the stage his is at
    internal static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> CornerOwn(bool hers)
    {
        (int, string, Func<byte[], Body>, short[]?) One(int generic, CornerBody of, string what) => (generic, $"{of.What}, {what}", h => BuildCorner(h, of), Home.BoxOf(hers ? SeamLine : 0, hers ? AcrossX.Length - 1 : SeamLine));
        if (!hers)
        {
            foreach (var herIn in new[] { false, true })
            {
                int add = herIn ? InAdd : 0;
                var with = herIn ? "she in the bed" : "she out of it";
                for (var k = 0; k < Stages; k++) yield return One(Generic + k + add, new CornerBody(false, k, CornerKept(k), herIn), $"turned back {k} of {Stages}, {with}");
                yield return One(Made + add, new CornerBody(false, -1, (0, 0), herIn), $"the bed made, {with}");
                yield return One(Rest + add, new CornerBody(false, Stages, (0, 0), herIn), $"left turned back, {with}");
                // (nobody under it, for him turning it back before he gets in: HouseDuvet.GetIn.cs)
                for (var k = 0; k < Stages; k++) yield return One(Generic + k + EmptyAdd + add, new CornerBody(false, k, (0, 0), herIn), $"turned back {k} of {Stages}, nobody under it, {with}");
            }
            yield break;
        }
        for (var k = 0; k < Stages; k++) yield return One(Generic + k, new CornerBody(true, k, (1, 1), true), $"turned back {k} of {Stages}");
        yield return One(Made, new CornerBody(true, -1, (0, 0), false), "the bed made");
        yield return One(Rest, new CornerBody(true, Stages, (0, 0), false), "left turned back");
        // (and for her turning it back, him in the bed: HouseDuvet.GetIn.cs)
        for (var k = 0; k < Stages; k++) yield return One(Generic + k + EmptyAdd, new CornerBody(true, k, (1, 1), false), $"turned back {k} of {Stages}, nobody under it");
        foreach (var k in HisShapes.Distinct().Where(k => k >= 0))
        {
            yield return One(MadeBy + k, new CornerBody(true, -1, CornerKept(k), false), $"the bed made, his at {k} of {Stages}");
            yield return One(RestBy + k, new CornerBody(true, Stages, CornerKept(k), false), $"left turned back, his at {k} of {Stages}");
        }
    }
    // (his stages' shapes over him: each stage's the first stage's that keeps as much -- -1: none of it, the bed flat)
    private static int[] HisShapes => Enumerable.Range(0, Stages).Select(k => CornerKept(k) == (0f, 0f) ? -1 : Enumerable.Range(0, k + 1).First(j => CornerKept(j) == CornerKept(k))).ToArray();
    // (her half's bodies out of the bed by his stage: pull_made=, pull_rest=)
    internal static int[] HerMadeBy => HisShapes.Select(k => k < 0 ? Made : MadeBy + k).ToArray();
    internal static int[] HerRestBy => HisShapes.Select(k => k < 0 ? Rest : RestBy + k).ToArray();
}

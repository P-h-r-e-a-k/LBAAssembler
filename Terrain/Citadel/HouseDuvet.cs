using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's duvet on the house's bed (the user, 2026-12-11: "let's do Twinsen in bed under the duvet, and Twinsen getting out of bed, and
// Twinsen getting into bed under the duvet, we'll evaluate how it looks and if the rest of the work makes sense"). A TRIAL, in the home bed
// only: scene 0 (the night and the morning Zoe wakes him) and the night house (CitadelNightHouse, where he goes to bed).
//   - The duvet: a prop on an entity of its own -- its foot end (bone 0) and its head end, three strips across the bed hinged one
//     to the next (bones 1-3), drawn back over the foot end and up again by Twinsen's hands (below: Stages, HouseDuvet.Hands.cs;
//     RACEMOD.CPP pull=). DuvetVar says where it lies with nobody moving it (1 drawn back, 0 over him). The engine draws the duvet
//     after Twinsen while he is in bed in one of his bed animations (cover=): under it, not over it, in the software renderer too.
//   - Getting into bed: BedSitDown (his getting up, ANIM 35, reversed), then BedLieDown; waking, BedSitUp in sitting up's place --
//     added to entity 0 (HouseDuvet.Hands.cs).
// The body (Fable, 2026-12-12, in place of the trial's stand-in slab): a soft tufted quilt, the cream sheet turned down over its head
// edge, laid over him as he lies -- its heights fitted to his body by `ScriptRoundTrip duvetpreview <folder> <out> fit` (Over),
// checked by `... check` (how far over him it lies, the polygons' facing through the turn).
// Remodelled 2026-12-14 (the user: "We need to relook at the duvet scene for when Twinsen wakes up, it's half hanging off the bed and
// doesn't look natural"). The body of 2026-12-12 was laid out on the bed's cells, as the game's numbers have the bed: Twinsen in its
// east half, the duvet's other half over "its west half", his half thrown aside onto that one. But the bed as the game draws it is
// not where its cells are (see Lift): on the screen he lies in the middle of it, and what was taken for the bed's west half is the
// floor beside it -- half the duvet lay in the air west of the bed, and thrown back all of it did, his half (hollow, shaped over him)
// on its back on top: a thick slab hanging off the bed. Now the duvet covers the mattress as it is drawn, from side to side and down
// to the footboard, hanging down the side toward the camera; and thrown back it is folded down toward the foot of the bed, one
// soft layer on the other, where the mattress is.
internal static partial class HouseDuvet
{
    private const string What = "Twinsen's duvet";
    public const int Generic = 1;
    // the game variable: 0 over him, 1 thrown back (set by his scripts as he wakes and gets up; cleared when he has lain down)
    public const int DuvetVar = 353;
    // how long the head end takes to turn over, or back (ms)
    public const int FoldMs = 900;
    // entity 0's new animations: getting into bed -- sitting on its edge from standing beside it, lying down from sitting
    public const int BedSitDown = 675, BedLieDown = 676;
    // entity 0's bed animations: asleep, sitting up, getting up (ANIM.HQR 33-35)
    public const int Asleep = 56, SitUp = 57, GetUp = 58;

    // where he lies (RaceTrackStory.Chapters' BedSpot: beta 0 -- his head north, on the pillows)
    public static readonly (int X, int Y, int Z) Bed = (5900, 3072, 2000);
    // where getting out of bed leaves him, so where getting in starts: GetUp's steps (ANIM.HQR 35's keyframes 7 and 8, (-610, 155, 216)
    // and (-640, -100, 302)) from there (his scripts put him on the floor beside the bed after)
    public static readonly (int X, int Y, int Z) BedEdge = (Bed.X - 1250, Bed.Y + 55, Bed.Z + 518);
    // The bed's cells: x 9-11, z 1-4 of scene 0's grid (x 4608-6143, z 512-2559), solid up to y 3072 -- where the game lays him (x
    // 5,690-6,145: the top of his head at z 1,290, his chin 1,550, his hips 2,000, his toes 2,690; 280 over y 3,072 at the most, his
    // hands at his hips). The duvet's place: the cells' middle across, at their top, between his chin and z 2,540 along
    private const int BedX0 = 4608, BedX1 = 6143, BedZ0 = 512, BedZ1 = 2559, Chin = 1560, Foot = 2540;
    public static readonly (int X, int Y, int Z) Place = ((BedX0 + BedX1 + 1) / 2, Bed.Y, (Chin + Foot) / 2);
    // The bed as it is drawn. Its cells are solid up to its headboard's height, y 3,072, and that is where the game lays Twinsen; the
    // mattress it draws is lower -- about Lift under that (its footboard's rail three layers over the floor, y 2,816, the mattress a
    // little under it). The camera looks down along (1, 0.8, 1), so what stands Lift over the mattress is seen where a thing lying
    // on it Aside further west and north would be: he is seen lying in the middle of the mattress, his toes well short of the
    // footboard, though his numbers have him at the cells' east side, his toes past their end. The duvet lies with him, at y 3,072,
    // where it is seen on the mattress -- the mattress's sides and foot, as the duvet has them, the drawn ones moved Aside east and
    // south (measured on the screen, 2026-12-14: the drawn mattress from x 4,900 to 6,100 or so, its foot at z 2,455 inside the
    // footboard). Its sides moved east, 5,050 to 6,160 (the user, 2026-12-18, the duvet folded back: "the bottom left corner is
    // obscuring the bed post, and it seems to be too far over to the left, so it's hanging off the left side of the bed and not fully
    // covering the right") -- the wall side's inside the frame's rail, clear of its foot post, the near side over its rail by EastOver.
    // Zoe's half, the seam's east, and where she lies move with it (HouseDuvet.Couple's ZoeBed)
    private const float Lift = 300, Aside = Lift * 1.25f;
    // (its east side, toward the camera, out past the drawn mattress's by EastOver: over the top of the frame's side rail, hanging down
    // outside it -- the user, 2026-12-15: "It also needs to overhang the right side of the bed fractionally")
    private const float EastOver = 90;
    private const float WestEdge = 5050 + Aside - (BedX0 + BedX1 + 1) / 2, EastEdge = 6160 + EastOver + Aside - (BedX0 + BedX1 + 1) / 2, FootEnd = 2455 + Aside - (Chin + Foot) / 2;
    // its head edge: this far short of his chin -- over his collar, his chin and all of his face clear of the hem from the camera's
    // side; the sheet's hem turned over that edge, this far along
    private const float HalfLong = (Foot - Chin) / 2f, HeadEdge = -HalfLong + 32, Hem = 58;
    // how far it hangs down beside the mattress: its west side and its foot, tucked down inside the frame (ShortDrape); its east
    // side, over the mattress's side toward the camera and down over the frame's side rail (EastDrape)
    private const float ShortDrape = 70, EastDrape = 190;
    // The hinge: across the bed at HingeZ -- over the top of his thighs: what is north of it, the head end, is drawn back over
    // what is south of it, the foot end, as far as his hands reach from where he sits -- its edge half-way down his shins
    private const float HingeZ = -50;
    // The quilt: how thick it lies at its seams, a tuft's middle this much over them; the sheet this much over the quilt
    internal const float Base = 44, Puff = 18, SheetOver = 7;
    // The lines across (nine tufts: seams at the mattress's sides, and 140 apart from 121 to 821 -- a hand and a leg of his under the
    // middle of a tuft each, not under a seam) and along (the head edge, then eight tufts from the hem's fold to the foot: three to
    // the hinge, a strip each, five past it)
    internal static readonly float[] AcrossX = Lines(WestEdge, (WestEdge + 121) / 2, 121, 261, 401, 541, 681, 821, (821 + EastEdge) / 2, EastEdge);
    private const int HeadTufts = 3, FootTufts = 5;
    internal static readonly float[] RowZ = RowsTo(FootEnd, FootTufts);
    // (the lines along a bed's duvet: the head edge; the head end's tufts to the hinge, every bed's the same; so many to its foot end)
    private static float[] RowsTo(float footEnd, int footTufts) => Lines(Enumerable.Range(0, HeadTufts).Select(k => HeadEdge + Hem + k * (HingeZ - HeadEdge - Hem) / HeadTufts)
        .Concat(Enumerable.Range(0, footTufts + 1).Select(k => HingeZ + k * (footEnd - HingeZ) / footTufts)).ToArray()).Prepend(HeadEdge).ToArray();
    // The top's heights over y 3,072: a row a RowZ (his chin to the foot), a number an AcrossX (west to east) -- the tufts' corners'
    // heights where two seams cross, their raised squares' (before Puff) inside; along the head edge, the hem's. Laid over him asleep
    // (and stirring, and as he has lain down), nowhere less than OverMargin over any of him, falling away from him to the quilt's
    // own thickness, and smoothed, by duvetpreview's `fit` (the numbers no point stands at -- a seam's line crossing a raised
    // square's -- left at Base)
    internal const float OverMargin = 30;
    internal static readonly float[][] Over =
    {
        new float[] { Base, 57, 59, 63, 70, 74, 82, 99, 120, 141, 164, 185, 208, 229, 255, 279, 250, 208, 184, 159, 140, 120, 104, 91, 79, 70, 65, 53 },
        new float[] { Base, Base, Base, 64, Base, Base, 84, Base, Base, 143, Base, Base, 208, Base, Base, 233, Base, Base, 183, Base, Base, 120, Base, Base, 79, Base, Base, 53 },
        new float[] { Base, 57, 60, Base, 69, 74, Base, 96, 128, Base, 161, 196, Base, 222, 237, Base, 228, 197, Base, 166, 134, Base, 108, 87, Base, 72, 63, Base },
        new float[] { Base, 58, 61, Base, 69, 75, Base, 99, 130, Base, 169, 202, Base, 229, 237, Base, 224, 199, Base, 165, 136, Base, 108, 89, Base, 72, 65, Base },
        new float[] { Base, Base, Base, 65, Base, Base, 85, Base, Base, 152, Base, Base, 224, Base, Base, 239, Base, Base, 184, Base, Base, 122, Base, Base, 80, Base, Base, 53 },
        new float[] { Base, 59, 62, Base, 70, 76, Base, 100, 134, Base, 175, 216, Base, 249, 253, Base, 235, 204, Base, 169, 138, Base, 109, 89, Base, 73, 65, Base },
        new float[] { Base, 59, 62, Base, 71, 77, Base, 102, 138, Base, 186, 230, Base, 270, 274, Base, 247, 214, Base, 173, 142, Base, 111, 91, Base, 74, 66, Base },
        new float[] { Base, Base, Base, 66, Base, Base, 88, Base, Base, 162, Base, Base, 296, Base, Base, 307, Base, Base, 196, Base, Base, 127, Base, Base, 83, Base, Base, 54 },
        new float[] { Base, 60, 63, Base, 72, 78, Base, 104, 141, Base, 191, 242, Base, 347, 329, Base, 258, 221, Base, 179, 145, Base, 114, 93, Base, 75, 67, Base },
        new float[] { Base, 60, 63, Base, 73, 79, Base, 106, 142, Base, 190, 243, Base, 322, 300, Base, 262, 230, Base, 183, 149, Base, 117, 95, Base, 77, 69, Base },
        new float[] { Base, Base, Base, 67, Base, Base, 91, Base, Base, 166, Base, Base, 262, Base, Base, 286, Base, Base, 213, Base, Base, 134, Base, Base, 87, Base, Base, 56 },
        new float[] { Base, 59, 65, Base, 74, 83, Base, 108, 141, Base, 189, 227, Base, 263, 270, Base, 253, 230, Base, 186, 156, Base, 120, 100, Base, 80, 74, Base },
        new float[] { Base, 60, 65, Base, 75, 84, Base, 108, 138, Base, 182, 213, Base, 248, 257, Base, 252, 228, Base, 188, 159, Base, 125, 104, Base, 84, 78, Base },
        new float[] { Base, Base, Base, 69, Base, Base, 93, Base, Base, 158, Base, Base, 242, Base, Base, 274, Base, Base, 213, Base, Base, 142, Base, Base, 96, Base, Base, 62 },
        new float[] { Base, 60, 65, Base, 75, 84, Base, 107, 136, Base, 178, 210, Base, 238, 262, Base, 242, 227, Base, 187, 159, Base, 126, 106, Base, 86, 80, Base },
        new float[] { Base, 60, 66, Base, 75, 85, Base, 107, 135, Base, 175, 204, Base, 234, 243, Base, 239, 218, Base, 185, 159, Base, 128, 108, Base, 88, 82, Base },
        new float[] { Base, Base, Base, 70, Base, Base, 93, Base, Base, 153, Base, Base, 238, Base, Base, 263, Base, Base, 204, Base, Base, 144, Base, Base, 100, Base, Base, 64 },
        new float[] { Base, 61, 66, Base, 76, 86, Base, 107, 135, Base, 174, 201, Base, 247, 237, Base, 233, 215, Base, 185, 161, Base, 130, 110, Base, 89, 83, Base },
        new float[] { Base, 62, 67, Base, 78, 87, Base, 110, 137, Base, 174, 199, Base, 220, 226, Base, 225, 215, Base, 192, 169, Base, 134, 112, Base, 91, 84, Base },
        new float[] { Base, Base, Base, 72, Base, Base, 97, Base, Base, 157, Base, Base, 210, Base, Base, 224, Base, Base, 242, Base, Base, 152, Base, Base, 103, Base, Base, 65 },
        new float[] { Base, 62, 69, Base, 79, 90, Base, 113, 142, Base, 181, 211, Base, 223, 220, Base, 221, 217, Base, 197, 175, Base, 136, 113, Base, 92, 85, Base },
        new float[] { Base, 63, 70, Base, 81, 92, Base, 119, 149, Base, 192, 250, Base, 221, 219, Base, 215, 213, Base, 234, 175, Base, 136, 113, Base, 91, 84, Base },
        new float[] { Base, Base, Base, 74, Base, Base, 102, Base, Base, 203, Base, Base, 253, Base, Base, 212, Base, Base, 241, Base, Base, 155, Base, Base, 103, Base, Base, 65 },
        new float[] { Base, 64, 70, Base, 82, 92, Base, 119, 148, Base, 188, 206, Base, 214, 211, Base, 208, 205, Base, 188, 169, Base, 133, 112, Base, 91, 84, Base },
        new float[] { Base, 63, 70, Base, 81, 91, Base, 113, 139, Base, 170, 185, Base, 196, 197, Base, 194, 187, Base, 171, 154, Base, 128, 110, Base, 89, 83, Base },
        new float[] { Base, Base, Base, 74, Base, Base, 97, Base, Base, 150, Base, Base, 185, Base, Base, 191, Base, Base, 174, Base, Base, 138, Base, Base, 99, Base, Base, 64 },
    };
    // The bed made, nobody in it (the user, 2026-12-15: "it still looks like it has a body under it instead of laying flat"): the top's
    // heights as Over's, the quilt lying flat on the mattress -- a little fuller along the bed's middle than at its sides (MadeCrown at
    // the middle, nothing at the sides), as a quilt lies of itself. Its body is Made, the prop's while it lies all the way over the bed
    // and Twinsen is not lying in it (RACEMOD.CPP pull='s seventh number)
    private const float MadeCrown = 10;
    internal static readonly float[][] Flat = FlatOf(AcrossX, RowZ.Length);
    internal static float[][] FlatOf(float[] acrossX, int rows) => Enumerable.Range(0, rows).Select(_ => acrossX.Select(x =>
    {
        var t = (x - (acrossX[0] + acrossX[^1]) / 2) / ((acrossX[^1] - acrossX[0]) / 2);
        return Base + MadeCrown * MathF.Max(0, 1 - t * t);
    }).ToArray()).ToArray();
    public const int Made = Generic + Stages;
    // (and from this one on, a couple's half thrown back with nobody of its own in the bed: HouseDuvet.Couple.cs RestOf)
    public const int Rest = Made + 1;
    public const int FoldAxis = 0;
    // the colours: the bed's dark teal cover, its underside a shade lighter, a cream sheet's turned-down hem along the top edge
    private static readonly Finish Cover = new(10 * 16 + 3, 0.9f), Under = new(10 * 16 + 4, 0.9f), Sheet = new(3 * 16 + 4, 0.9f);

    // ---- The bed a duvet is made for: the house's (Home), the Imperial Hotel's (HouseDuvet.Hotel.cs). Its lines across (the duvet's
    // own x, from its place: 121 to 821 -- under his hands and legs -- every bed's the same, the sides' its own), its foot end and how
    // many tufts to it from the hinge, how far it hangs down at its west side, its east side and its foot, its colours, the room's
    // camera's way in the duvet's own axes (its polygons are drawn in the order it has them: Body.NoSort), and the beta it lies at in
    // its rooms (its box is in the room's axes: the engine never turns a box). Its head end -- the head edge, the hem, the three strips
    // to the hinge -- and where he lies under it are every bed's the same: his hands' animations are every bed's
    internal sealed record DuvetBed(float[] AcrossX, float FootEnd, int FootTufts, float WestDrape, float EastDrape, float FootDrape, Finish Cover, Finish Under, Finish Sheet,
        Vector3 Camera, int Beta = 0)
    {
        public float[] RowZ => RowsTo(FootEnd, FootTufts);
        public float WestEdge => AcrossX[0];
        public float EastEdge => AcrossX[^1];
        // (its box from its lines `from` to `to`: in the duvet's axes at beta 0; at 1024, its x the room's -z and its z the room's x)
        public short[] BoxOf(int from, int to) => Beta == 1024
            ? new[] { (short)HeadEdge, (short)0, (short)-AcrossX[to], (short)FootEnd, (short)40, (short)-AcrossX[from] }
            : new[] { (short)AcrossX[from], (short)0, (short)HeadEdge, (short)AcrossX[to], (short)40, (short)FootEnd };
    }
    internal static readonly DuvetBed Home = new(AcrossX, FootEnd, FootTufts, ShortDrape, EastDrape, ShortDrape, Cover, Under, Sheet, new Vector3(1, 0.8f, 1));

    // ---- The duvet drawn back and drawn up (2026-12-14, the user: "we also need to make sure that the duvet is visibly pulled into
    // position and doesn't just magically fold and unfold"). The head end is three strips across the bed, a tuft's row each, hinged
    // to one another along their seams and the first to the foot end: bones 1 (by the hinge over his thighs), 2 and 3 (the head
    // edge's, with the sheet's hem), a chain. Drawn back, the edge is lifted first and carried over toward the foot -- the strips
    // turn one after the other, the fold rolling down the bed after the edge, till all three lie on their backs on the foot end;
    // drawn up, the same the other way. Where the edge is on its way is a number, its phase: 0 over him, Stages thrown back. His
    // hands hold the edge all the way (BedSitUp, BedLieDown: SitUpAnim / LieDownAnim) -- the phase is his animation's keyframe's,
    // the engine's part (RACEMOD.CPP pull=): no turn of its own, no clock.
    //   The body changes on the way, a stage at a time (each stage a body: generic 1 to Stages): over him it is shaped over him
    // (Over), thrown back it is flat -- no body of his under the strips, and the foot end pressed flat under them. From stage to
    // stage the shape over him sinks a little (Head, Foot: how much of it is left), the strips' sides -- hanging down beside the
    // mattress, over him -- are taken up, so that no change is more than a pixel or two, and none where the body stands still.
    //   A strip turns on its seam at the quilt's top: the tops stay joined, the seam opens underneath -- there a strip has a heel,
    // a quarter round about the seam, out of sight inside the strip before it while the two lie straight (Heel: only in the
    // stages that turn it into sight). The first strip's heel is the round fold across the bed, thrown back.
    //   The engine draws a body's polygons the furthest first, each by its furthest point: of two layers, one lying on the other,
    // a polygon of the lower was drawn over the upper's often. These bodies are drawn in the order their polygons are stored
    // (Body.NoSort; all triangles) -- the room's camera never turns: the foot end, then the strips from the hinge on, once the
    // edge is over the top (Layered); before it the strips from the head edge on, then the foot end; within each the furthest
    // first as the stage's middle has them.
    internal const int Stages = 14;
    internal sealed record Stage(int Generic, float Head, float Foot, bool[] Underside, bool[] Heel, bool Layered, bool ArmsOver, float[] From, float[] To);
    // (the strips' turns from lying over him -- degrees, each from the bed, not from the strip before it -- along the way, 0 to 1)
    private static readonly float[][] Turns =
    {
        new float[] { 0.00f, 0, 0, 0 },
        new float[] { 0.10f, 2, 10, 28 },
        new float[] { 0.22f, 8, 28, 58 },
        new float[] { 0.34f, 20, 52, 88 },
        new float[] { 0.46f, 38, 80, 118 },
        new float[] { 0.58f, 62, 110, 146 },
        new float[] { 0.70f, 92, 140, 168 },
        new float[] { 0.82f, 128, 165, 178 },
        new float[] { 0.92f, 160, 178, 180 },
        new float[] { 1.00f, 180, 180, 180 },
    };
    internal static float[] TurnAt(float u)
    {
        u = Math.Clamp(u, 0, 1);
        var k = 0;
        while (k + 2 < Turns.Length && u > Turns[k + 1][0]) k++;
        var t = (u - Turns[k][0]) / (Turns[k + 1][0] - Turns[k][0]);
        return Enumerable.Range(1, 3).Select(b => Turns[k][b] + (Turns[k + 1][b] - Turns[k][b]) * t).ToArray();
    }
    // (how much of the shape over him is left, the way along: the head end's gone by HeadFlat, the foot end's from FootFrom to FootFlat)
    private const float HeadFrom = 0.05f, HeadFlat = 0.47f, FootFrom = 0.36f, FootFlat = 0.8f;
    internal static readonly Stage[] StageList = Enumerable.Range(0, Stages).Select(k =>
    {
        float u0 = k / (float)Stages, u1 = (k + 1f) / Stages, um = (u0 + u1) / 2;
        float[] from = TurnAt(u0), to = TurnAt(u1);
        var head = k == 0 ? 1 : Math.Clamp(1 - (um - HeadFrom) / (HeadFlat - HeadFrom), 0, 1);
        var foot = k == 0 ? 1 : k == Stages - 1 ? 0 : Math.Clamp(1 - (um - FootFrom) / (FootFlat - FootFrom), 0, 1);
        var under = Enumerable.Range(0, 3).Select(b => MathF.Max(from[b], to[b]) > 108).ToArray();
        var heel = new[]
        {
            MathF.Min(from[0], to[0]) >= 58,
            MathF.Max(from[1], to[1]) > 130 && MathF.Max(from[1] - from[0], to[1] - to[0]) > 6,
            MathF.Max(from[2], to[2]) > 130 && MathF.Max(from[2] - from[1], to[2] - to[1]) > 6,
        };
        var edge = (from[2] + to[2]) / 2;
        return new Stage(Generic + k, head, foot, under, heel, edge >= 90, edge >= 141, from, to);
    }).ToArray();

    public static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own =>
        StageList.Select(st => (st.Generic, st.Generic == Generic ? What : $"{What}, drawn back {st.Generic - Generic} of {Stages}", (Func<byte[], Body>)(h => Build(h, Over, st)), (short[]?)Box))
            .Append((Made, $"{What}, the bed made", h => Build(h, Flat, StageList[0] with { Generic = Made }), Box));
    // (its box: flat. Twinsen walks through it (WalkOverArmour), and a walked-over prop with a flat box is drawn before every other
    // actor (SORT.CPP SortFloorFirst) -- but for who stands behind the bed, and Twinsen in it: RACEMOD.CPP cover=)
    private static readonly short[] Box = { (short)WestEdge, 0, (short)HeadEdge, (short)EastEdge, 40, (short)FootEnd };

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string> { CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
        log.Add(InstallAnims(gameDirectory));
        // (the couple's duvet, his half and hers, and Zoe's animations in the bed: HouseDuvet.Couple.cs)
        log.Add(CitadelProps.InstallOwn(gameDirectory, HisWhat, CornerOwn(false)).Log);
        log.Add(CitadelProps.InstallOwn(gameDirectory, HerWhat, CornerOwn(true)).Log);
        log.Add(InstallZoeAnims(gameDirectory));
        // (the Imperial Hotel's two duvets: HouseDuvet.Hotel.cs)
        log.AddRange(InstallHotel(gameDirectory));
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

    // The race file's lines (RACEMOD.CPP pull=, pull_stage=, pull_anim=, cover=): the duvet in each scene with the bed -- its
    // variable, how long it takes when no animation of his moves it, the turns' axis, his arms' bones (drawn again over it while
    // he reaches over it), the bed made's body -- its stages (each its body, whether his arms are over it, the three strips' turns from the strip before
    // as it starts and as it ends, 4,096 a turn), his two animations that move it (each keyframe's phase, in hundredths), and the
    // duvet drawn after him in bed. None for a folder whose build has no duvet (looked for, not made)
    public static string Keys(string gameDirectory)
    {
        var entity = CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly: true).Entity;
        if (entity < 0) return "";
        var text = new System.Text.StringBuilder();
        static int Units(float degrees) => (int)MathF.Round(degrees * 4096 / 360);
        static string Rel(float[] a) => $"{Units(a[0])} {Units(a[1] - a[0])} {Units(a[2] - a[1])}";
        foreach (var st in StageList) text.Append($"pull_stage={entity} {st.Generic} {(st.ArmsOver ? 1 : 0)} {Rel(st.From)} {Rel(st.To)}\n");
        text.Append($"pull_anim={entity} {BedSitUp} {string.Join(" ", SitUpPhases.Select(p => (int)MathF.Round(p * 100)))}\n");
        text.Append($"pull_anim={entity} {BedLieDown} {string.Join(" ", LieDownPhases.Select(p => (int)MathF.Round(p * 100)))}\n");
        foreach (var scene in Scenes)
        {
            text.Append($"pull={scene} {entity} {DuvetVar} {FoldMs} {FoldAxis} {ArmBones} {Made}\n");
            text.Append($"cover={scene} {entity} {Generic} {BedX0} {BedZ0} {BedX1} {BedZ1} {HisBedAnims}\n");
        }
        text.Append(CoupleKeys(gameDirectory));
        // (the Imperial Hotel's beds: HouseDuvet.Hotel.cs)
        text.Append(HotelKeys(gameDirectory));
        return text.ToString();
    }
    // (his animations in the bed: lying in it under the duvet, in either one)
    private static string HisBedAnims => $"{Asleep} {SitUp} {GetUp} {BedSitDown} {BedLieDown} {BedSitUp}";
    // (the house's bedroom: scene 0, and the night house -- the same house's scene for the evening)
    private static readonly int[] Scenes = { 0, CitadelNightHouse.Scene };

    // The quilt's underside, the strips': this high over the mattress as they lie over him (a strip's turn is about its seam at the
    // quilt's top, Base: on its back on the foot end its underside is up, 2 Base - UnderY high)
    private const float UnderY = 8, SlabMid = 24;
    // (the strips' seams along the bed: the hinge, the two between the strips; the bones' pivots)
    private static float[] QuiltZ => RowZ[1..];
    private static Vector3 PivotOf(int bone) => new(0, Base, QuiltZ[3 * (HeadTufts - bone + 1)]);
    // a point of a strip (bone 1-3; 0 the foot end's, as it is) where the strips' turns have it (degrees, each from the bed)
    internal static Vector3 Turned(int bone, Vector3 v, float[] turn)
    {
        static Vector3 About(Vector3 p, Vector3 pivot, float degrees)
        {
            float a = degrees * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a), y = p.Y - pivot.Y, z = p.Z - pivot.Z;
            return new Vector3(p.X, pivot.Y + y * c - z * s, pivot.Z + y * s + z * c);
        }
        if (bone == 0) return v;
        var pivots = new Vector3[4];
        pivots[1] = PivotOf(1);
        for (var b = 2; b <= bone; b++) pivots[b] = About(PivotOf(b) - PivotOf(b - 1) + pivots[b - 1], pivots[b - 1], turn[b - 2]);
        return About(v - PivotOf(bone) + pivots[bone], pivots[bone], turn[bone - 1]);
    }

    // A stage's body. The foot end (bone 0) and the three strips (bones 1-3), each quilted in tufts: a tuft a cushion of points of
    // its own -- its four corners on the seams, a smaller square raised inside them -- so its top is lit round, its four bevels
    // each their own way, and a crease runs along every seam. The foot end's west side and its foot are rolled down beside the
    // mattress, its east side hangs down the mattress's side, round; the strips' sides the same over him, rolled round to their
    // undersides once they are drawn back. The cream sheet is turned down over the head edge, and lines the underside along it.
    public static Body Build(byte[] header) => Build(header, Over, StageList[0]);
    // (`over`: the top's heights, for duvetpreview's `fit` to lay over him)
    internal static Body Build(byte[] header, float[][] over, Stage? stage = null) => Build(header, Whole with { Over = over }, stage);
    // (a shape: the whole duvet, or one of the couple's halves -- HouseDuvet.Couple.cs)
    internal static Body Build(byte[] header, Shape shape, Stage? stage = null)
    {
        var st = stage ?? StageList[0];
        var over = shape.Over;
        var m = new CarMesh(st.Generic == Generic ? shape.What : st.Generic == Made ? $"{shape.What}, the bed made" : shape.Laid ? $"{shape.What}, left thrown back" : $"{shape.What}, drawn back {st.Generic - Generic}", new[] { -1, 0, 1, 2 }) { Limit = Body.RacingLimit };
        var faces = new List<(int Bone, int[] Hs, int Colour)>();
        int Pt(int bone, Finish f, float x, float y, float z) { m.Light = f.Light; return m.P(bone, new Vector3(x, y, z)); }
        // (the shape's bed: its lines across and along, its drapes, its colours)
        var bed = shape.Bed;
        var rowZ = bed.RowZ;
        var quiltZ = rowZ[1..];
        float footEnd = bed.FootEnd;
        Finish cover = bed.Cover, under = bed.Under, sheet = bed.Sheet;
        // (the shape's lines across: its bed's from its From to its To; a line's number here is its number from From)
        int last = shape.To - shape.From;
        float X(int i) => bed.AcrossX[shape.From + i];
        float westEdge = X(0), eastEdge = X(last);
        int across = last / 3, footTufts = quiltZ.Length / 3 - HeadTufts, hingeLine = 3 * HeadTufts;
        // (a polygon facing away from `inside`, in triangles. The engine takes a polygon's facing from its first three points
        // alone (AFF_OBJ.CPP TestVisible), and a square over him is seldom flat: cut along the diagonal that stands out, the
        // rounder of the two ways, each triangle faced on its own)
        void Away(int bone, int[] hs, int colour, Vector3 inside)
        {
            var at = hs.Select(m.At).ToArray();
            if (Vector3.Dot(LBAAssembler.Terrain.Palace.PalaceTorturers.Newell(at), at.Aggregate(Vector3.Zero, (s, v) => s + v) / at.Length - inside) < 0) { hs = hs.Reverse().ToArray(); at = at.Reverse().ToArray(); }
            if (hs.Length == 3) { faces.Add((bone, hs, colour)); return; }
            var n = Vector3.Cross(at[1] - at[0], at[2] - at[0]);
            // (the diagonal 0-2 stands out if the corner 3 lies under the first three's plane -- on the inside's side)
            var k = n.LengthSquared() > 1e-6f && Vector3.Dot(n, at[3] - at[0]) > 0 ? 1 : 0;
            faces.Add((bone, new[] { hs[k], hs[k + 1], hs[k + 2] }, colour));
            faces.Add((bone, new[] { hs[k], hs[k + 2], hs[(k + 3) % 4] }, colour));
        }
        // (a polygon facing away from its part's inside: the middle of its thickness, under or beside the polygon)
        (float Z0, float Z1) Along(int bone) => bone == 0 ? (HingeZ, footEnd) : bone == HeadTufts ? (HeadEdge, quiltZ[3]) : (quiltZ[3 * (HeadTufts - bone)], quiltZ[3 * (HeadTufts - bone) + 3]);
        void Face(int bone, Finish f, params int[] hs)
        {
            var c = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
            var (z0, z1) = Along(bone);
            Away(bone, hs, f.Colour, new Vector3(Math.Clamp(c.X, westEdge + 70, eastEdge - 70), bone == 0 ? 20 : SlabMid, Math.Clamp(c.Z, z0 + 45, z1 - 45)));
        }
        // (a strip between two rows of as many points)
        void Strip(int bone, Finish f, int[] a, int[] b) { for (var k = 0; k + 1 < a.Length; k++) Face(bone, f, a[k], a[k + 1], b[k + 1], b[k]); }
        // (an edge rolled over: from a point of the top's edge at `h`, out and down -- a third of the way, most of the way, then in under
        // it, to `low`)
        (float Out, float Y)[] Roll(float h, float low, float last = 11, float scale = 1) => new[] { (22f * scale, h - 0.3f * (h - low)), (30f * scale, h - 0.72f * (h - low)), (last * scale, low) };
        // (its rows come back: the edge, then the roll's three. `deep`: no further down from each point of the edge than this)
        int[][] RollOver(int bone, Finish f, int[] edge, Vector3 away, float low, float last = 11, float scale = 1, float? deep = null)
        {
            var rows = new List<int[]> { edge };
            var row = edge;
            for (var r = 0; r < 3; r++)
            {
                var next = edge.Select(h =>
                {
                    var at = m.At(h);
                    var q = Roll(at.Y, deep is { } d ? MathF.Max(low, at.Y - d) : low, last, scale)[r];
                    return Pt(bone, f, at.X + away.X * q.Out, q.Y, at.Z + away.Z * q.Out);
                }).ToArray();
                Strip(bone, f, row, next);
                row = next;
                rows.Add(next);
            }
            return rows.ToArray();
        }
        // (a side: rolled down beside the mattress to `low` -- or, the shape's seam with the other half: over a sleeper, rolled down
        // onto the mattress as a side is (the other half over the other sleeper hides it: their tops meet over the seam; turned back,
        // this one's side falls round); the bed made, or left thrown back, rolled under to the underside's height a hand's breadth out
        // (SeamOut), the two halves flat and meeting along it as two tufts do)
        bool tight = st.Generic >= Made;
        bool IsSeam(bool east) => east ? shape.SeamEast : shape.SeamWest;
        // (`strip`: a strip's side, or the hem's. At a seam that faces away from the room's camera -- Zoe's half's, the bed's far side
        // of it -- it is rolled under a quilt's thickness and no more: down to the mattress, a strip turned up on its way held that
        // side out flat behind it, and the hem's, the sheet's cream, was a pale flag along the seam over the other half -- loose in
        // the middle of the duvet once the strips before it hid where it joined, 2026-12-21)
        int[][] Side(int bone, Finish f, int[] edge, bool east, float low, float last = 11, bool strip = false) => IsSeam(east) && tight
            ? RollOver(bone, f, edge, east ? Vector3.UnitX : -Vector3.UnitX, UnderY, 11, SeamOut)
            : RollOver(bone, f, edge, east ? Vector3.UnitX : -Vector3.UnitX, low, last, 1,
                strip && IsSeam(east) && Vector3.Dot(east ? Vector3.UnitX : -Vector3.UnitX, bed.Camera) < 0 ? Base - UnderY : null);
        // (the sides' ends where two parts meet -- a strip and the one before it, the first strip and the foot end: each part's side
        // roll's end there, from the top's edge down [part, east side, its south end]. See the webs, below)
        var ends = new Dictionary<(int Bone, bool East, bool South), int[]>();
        void End(int bone, bool east, bool south, int[][] rows) => ends[(bone, east, south)] = rows.Select(r => r[south ? 1 : 0]).ToArray();
        // (a corner where two rolled edges meet, the two rolls joined round it: the top's corner at (x, h, z), the edges' rolls out
        // along x and along z, each to its own `low`)
        void Corner(int bone, Finish f, float x, float h, float z, float outX, float outZ, float lowX, float lowZ)
        {
            var top = Pt(bone, f, x, h, z);
            int[] alongX = new int[3], alongZ = new int[3], round = new int[3];
            for (var r = 0; r < 3; r++)
            {
                (float Out, float Y) qx = Roll(h, lowX)[r], qz = Roll(h, lowZ)[r];
                alongX[r] = Pt(bone, f, x + outX * qx.Out, qx.Y, z);
                alongZ[r] = Pt(bone, f, x, qz.Y, z + outZ * qz.Out);
                round[r] = Pt(bone, f, x + outX * qx.Out * 0.72f, (qx.Y + qz.Y) / 2, z + outZ * qz.Out * 0.72f);
            }
            Face(bone, f, top, alongX[0], round[0]); Face(bone, f, top, round[0], alongZ[0]);
            for (var r = 0; r < 2; r++)
            {
                Face(bone, f, alongX[r], alongX[r + 1], round[r + 1], round[r]);
                Face(bone, f, round[r], round[r + 1], alongZ[r + 1], alongZ[r]);
            }
        }
        // (a quilted sheet of tufts: its lines across and along -- a seam, a tuft's raised square's two, the next seam... -- `at` a
        // crossing's place, `puff` what the raised square stands out by. Each tuft's corners come back: [tuft across, along, east, south])
        int[,,,] Quilt(int bone, Finish f, int along, Func<int, int, Vector3> at, float puff)
        {
            var corners = new int[across, along, 2, 2];
            for (var a = 0; a < across; a++)
                for (var b = 0; b < along; b++)
                {
                    var q = new int[2, 2];
                    var p = new int[2, 2];
                    for (var u = 0; u < 2; u++)
                        for (var v = 0; v < 2; v++)
                        {
                            Vector3 seam = at(3 * a + 3 * u, 3 * b + 3 * v), raised = at(3 * a + 1 + u, 3 * b + 1 + v);
                            corners[a, b, u, v] = q[u, v] = Pt(bone, f, seam.X, seam.Y, seam.Z);
                            p[u, v] = Pt(bone, f, raised.X, raised.Y + puff, raised.Z);
                        }
                    Face(bone, f, p[0, 0], p[1, 0], p[1, 1], p[0, 1]);
                    Face(bone, f, q[0, 0], q[1, 0], p[1, 0], p[0, 0]);
                    Face(bone, f, q[1, 0], q[1, 1], p[1, 1], p[1, 0]);
                    Face(bone, f, q[1, 1], q[0, 1], p[0, 1], p[1, 1]);
                    Face(bone, f, q[0, 1], q[0, 0], p[0, 0], p[0, 1]);
                }
            return corners;
        }
        // (how much of the shape over him a line along the bed keeps: the head end's, the foot end's, from one to the other across
        // the strip by the hinge and the foot end's first tuft)
        // (a shape whose foot end stays over its sleeper's legs, HouseDuvet.Couple.cs LegsUnder: the strips and the hinge's line the
        // head end's -- flat once they are drawn back, the hinge's seam closed as they turn on it -- and the foot end all of its
        // shape from a tuft past the hinge on)
        // (one left thrown back, HouseDuvet.Couple.cs RestOf: its foot end as its heights have it, its strips flat -- and laid over it,
        // below)
        float Kept(int j)
        {
            if (shape.Laid) return 1;
            if (shape.LegsUnder)
            {
                var s = Math.Clamp((j - hingeLine) / 3f, 0, 1);
                return st.Head + (1 - st.Head) * s * s * (3 - 2 * s);
            }
            return KeptAt(st, j);
        }
        float High(int i, int j) => Base + Kept(j) * (over[1 + j][shape.From + i] - Base);
        float HemHigh(int i) => shape.Laid ? shape.Flat[0][shape.From + i] : Base + st.Head * (over[0][shape.From + i] - Base);
        // (a strip's: as High -- left thrown back, flat)
        float StripHigh(int i, int j) => shape.Laid ? shape.Flat[1 + j][shape.From + i] : High(i, j);

        // The foot end: its tufts; its foot and its west side rolled down beside the mattress, its east side hanging down
        var foot = Quilt(0, cover, footTufts, (i, j) => new Vector3(X(i), High(i, hingeLine + j), quiltZ[hingeLine + j]), Puff);
        for (var a = 0; a < across; a++) RollOver(0, cover, new[] { foot[a, footTufts - 1, 0, 1], foot[a, footTufts - 1, 1, 1] }, Vector3.UnitZ, -bed.FootDrape);
        for (var b = 0; b < footTufts; b++)
        {
            var west = Side(0, cover, new[] { foot[0, b, 0, 0], foot[0, b, 0, 1] }, false, IsSeam(false) ? 0 : -bed.WestDrape);
            var east = Side(0, cover, new[] { foot[across - 1, b, 1, 0], foot[across - 1, b, 1, 1] }, true, IsSeam(true) ? 0 : -bed.EastDrape);
            if (b == 0) { End(0, false, false, west); End(0, true, false, east); }
        }
        // (the foot's corners: rolled round where two sides fall; at a seam, the foot's roll closed off along the seam's line, from the
        // top's corner round to the seam's roll's foot)
        foreach (var east in new[] { false, true })
        {
            var edgeX = east ? eastEdge : westEdge;
            var h = High(east ? last : 0, quiltZ.Length - 1);
            if (!(IsSeam(east) && tight)) { Corner(0, cover, edgeX, h, footEnd, east ? 1 : -1, 1, IsSeam(east) ? 0 : east ? -bed.EastDrape : -bed.WestDrape, -bed.FootDrape); continue; }
            var roll = Roll(h, -bed.FootDrape);
            var cap = new List<int> { Pt(0, cover, edgeX, h, footEnd) };
            cap.AddRange(roll.Select(q => Pt(0, cover, edgeX, q.Y, footEnd + q.Out)));
            cap.Add(Pt(0, cover, edgeX, UnderY, footEnd));
            for (var k = 1; k + 1 < cap.Count; k++) Face(0, cover, cap[0], cap[k], cap[k + 1]);
        }

        // The strips: each hinged to the part before it, at the quilt's top on their seam
        m.Pivot(1, m.P(0, PivotOf(1)));
        m.Pivot(2, m.P(1, PivotOf(2)));
        m.Pivot(3, m.P(2, PivotOf(3)));
        var strips = m.Count;
        // (their sides: hanging down beside the mattress over him, as the foot end's; taken up as the shape over him goes, to the
        // underside's height, rolled round to it)
        float lowWest = UnderY + st.Head * ((IsSeam(false) ? 0 : -bed.WestDrape) - UnderY), lowEast = UnderY + st.Head * ((IsSeam(true) ? 0 : -bed.EastDrape) - UnderY), lastOut = 11 * st.Head + 1;
        for (var bone = 1; bone <= HeadTufts; bone++)
        {
            var line = 3 * (HeadTufts - bone);
            var top = Quilt(bone, cover, 1, (i, j) => new Vector3(X(i), StripHigh(i, line + j), quiltZ[line + j]), Puff);
            var west = Side(bone, cover, new[] { top[0, 0, 0, 0], top[0, 0, 0, 1] }, false, lowWest, lastOut, true);
            var east = Side(bone, cover, new[] { top[across - 1, 0, 1, 0], top[across - 1, 0, 1, 1] }, true, lowEast, lastOut, true);
            foreach (var south in new[] { false, true }) { End(bone, false, south, west); End(bone, true, south, east); }
            // (its underside: tufted too, its tufts out downward -- up, once it lies on its back)
            if (st.Underside[bone - 1]) Quilt(bone, under, 1, (i, j) => new Vector3(X(i), UnderY, quiltZ[line + j]), -Puff);
            // (its heel: a quarter round about its seam with the part before it, from straight under the seam to the top's height
            // on that part's side -- inside that part while the two lie straight. Its east end closed)
            if (st.Heel[bone - 1])
            {
                var pivot = PivotOf(bone);
                var radius = Base - UnderY + 7;
                var xs = Enumerable.Range(0, across + 1).Select(a => X(3 * a)).ToArray();
                xs[0] -= IsSeam(false) && tight ? 0 : 18; xs[^1] += IsSeam(true) && tight ? 0 : 18;
                var rows = xs.Select(x => Enumerable.Range(0, 4).Select(t => Pt(bone, under, x, pivot.Y - radius * MathF.Cos(t * MathF.PI / 6), pivot.Z + radius * MathF.Sin(t * MathF.PI / 6))).ToArray()).ToArray();
                for (var k = 0; k + 1 < rows.Length; k++)
                    for (var t = 0; t < 3; t++)
                        Away(bone, new[] { rows[k][t], rows[k][t + 1], rows[k + 1][t + 1], rows[k + 1][t] }, under.Colour, new Vector3((xs[k] + xs[k + 1]) / 2, pivot.Y, pivot.Z));
                var centre = Pt(bone, under, xs[^1], pivot.Y, pivot.Z);
                for (var t = 0; t < 3; t++) Away(bone, new[] { centre, rows[^1][t], rows[^1][t + 1] }, under.Colour, new Vector3(xs[^1] - 60, pivot.Y - radius / 2, pivot.Z + radius / 2));
            }
        }
        // The sheet's hem over the head edge (the last strip's): three rows -- the head edge, the fold's edge and its step down onto
        // the quilt; along the first seam it lies on the tufts' edges, straight from corner to corner -- its ends rolled down as
        // the quilt's sides; the head edge itself rolled under (a lip over him; round to the underside, drawn back), and the
        // underside cream along it, the sheet's turn
        {
            float Seam(int i) { int a = Math.Min(i / 3, across - 1), i0 = 3 * a, i1 = i0 + 3; return StripHigh(i0, 0) + (StripHigh(i1, 0) - StripHigh(i0, 0)) * (X(i) - X(i0)) / (X(i1) - X(i0)); }
            var fold = (Hem - 14) / Hem;
            var rows = new[]
            {
                Enumerable.Range(0, last + 1).Select(i => Pt(HeadTufts, sheet, X(i), HemHigh(i) + SheetOver, rowZ[0])).ToArray(),
                Enumerable.Range(0, last + 1).Select(i => Pt(HeadTufts, sheet, X(i), HemHigh(i) + (Seam(i) - HemHigh(i)) * fold + SheetOver, rowZ[1] - 14)).ToArray(),
                Enumerable.Range(0, last + 1).Select(i => Pt(HeadTufts, sheet, X(i), Seam(i) + 1.5f, rowZ[1])).ToArray(),
            };
            Strip(HeadTufts, sheet, rows[0], rows[1]);
            Strip(HeadTufts, sheet, rows[1], rows[2]);
            Side(HeadTufts, sheet, rows.Select(r => r[0]).ToArray(), false, lowWest, lastOut, true);
            Side(HeadTufts, sheet, rows.Select(r => r[^1]).ToArray(), true, lowEast, lastOut, true);
            var lip = new[] { (Out: 9f, Part: 0.3f), (Out: 12f, Part: 0.72f), (Out: 2f, Part: 1f) };
            var row = rows[0];
            foreach (var (o, part) in lip)
            {
                var next = rows[0].Select((h, i) =>
                {
                    var at = m.At(h);
                    var low = UnderY - 1 + st.Head * (at.Y - 34 - (UnderY - 1));
                    return Pt(HeadTufts, sheet, at.X, at.Y - part * (at.Y - low), at.Z - o);
                }).ToArray();
                Strip(HeadTufts, sheet, row, next);
                row = next;
            }
            if (st.Underside[HeadTufts - 1])
            {
                var lines = Enumerable.Range(0, across + 1).Select(a => 3 * a).ToArray();
                Strip(HeadTufts, sheet, lines.Select(i => Pt(HeadTufts, sheet, X(i), UnderY - 1, rowZ[0] + 2)).ToArray(), lines.Select(i => Pt(HeadTufts, sheet, X(i), UnderY - 1, rowZ[1])).ToArray());
            }
        }

        // (left thrown back: the strips lie on the foot end as cloth does, each point as much higher over the bed as the foot end under it
        // is over flat -- lower, as they are built, before the half turn about the hinge that lays them there)
        if (shape.Laid)
        {
            float Lying(float x, float z)
            {
                int i = 0, j = hingeLine;
                while (i + 2 <= last && X(i + 1) < x) i++;
                while (j + 2 < quiltZ.Length && quiltZ[j + 1] < z) j++;
                float u = Math.Clamp((x - X(i)) / (X(i + 1) - X(i)), 0, 1), v = Math.Clamp((z - quiltZ[j]) / (quiltZ[j + 1] - quiltZ[j]), 0, 1);
                return (High(i, j) * (1 - u) + High(i + 1, j) * u) * (1 - v) + (High(i, j + 1) * (1 - u) + High(i + 1, j + 1) * u) * v - Base;
            }
            m.MoveFrom(strips, v => v with { Y = v.Y - Lying(v.X, 2 * HingeZ - v.Z) });
        }

        // The webs (the user, 2026-12-21, of Zoe getting in beside him: "it looked like different parts of the duvet weren't attached to
        // each other"). A side hangs down beside the mattress from each part, and the parts turn on their seams at the quilt's top: as
        // the head end is drawn back or up, each strip's side swings away from the next one's under their seam -- slits between them
        // all down the side toward the camera, the mattress and the sleeper seen through, and a step at the hinge where the strips'
        // sides are taken up and the foot end's is not. A web joins each pair of sides there, end to end down their rolls: polygons
        // of the two parts' points, nothing where the parts lie straight, the slit's cloth as they turn. Each faces out from the bed
        // as the stage's middle has it (as its end has it, should the middle leave it no size), on the sides the room's camera sees
        var mid = Enumerable.Range(0, 3).Select(b => (st.From[b] + st.To[b]) / 2).ToArray();
        var camera = bed.Camera;
        var webs = new List<(int North, int[] Hs)>();
        if (st.Generic != Made)
            foreach (var east in new[] { false, true })
            {
                var away = east ? Vector3.UnitX : -Vector3.UnitX;
                if (Vector3.Dot(away, camera) <= 0) continue;
                for (var bone = 1; bone <= HeadTufts; bone++)
                {
                    int[] north = ends[(bone, east, true)], south = ends[(bone - 1, east, false)];
                    for (var r = 0; r + 1 < north.Length; r++)
                        foreach (var (hs, of) in new[] { (new[] { north[r], north[r + 1], south[r + 1] }, new[] { bone, bone, bone - 1 }), (new[] { north[r], south[r + 1], south[r] }, new[] { bone, bone - 1, bone - 1 }) })
                            foreach (var turn in new[] { mid, st.To })
                            {
                                var at = hs.Select((h, k) => Turned(of[k], m.At(h), turn)).ToArray();
                                var n = Vector3.Cross(at[1] - at[0], at[2] - at[0]);
                                if (n.Length() < 2) continue;
                                webs.Add((bone, Vector3.Dot(n, away) < 0 ? hs.Reverse().ToArray() : hs));
                                break;
                            }
                }
            }

        // The polygons in the order they are drawn (a web between its two parts)
        foreach (var bone in st.Layered ? new[] { 0, 1, 2, 3 } : new[] { 3, 2, 1, 0 })
        {
            if (st.Layered) foreach (var (_, hs) in webs.Where(w => w.North == bone)) m.Raw(hs, cover.Colour, false);
            foreach (var (_, hs, colour) in faces.Where(f => f.Bone == bone).OrderBy(f => f.Hs.Sum(h => Vector3.Dot(Turned(bone, m.At(h), mid), camera))))
                m.Raw(hs, colour, false);
            if (!st.Layered) foreach (var (_, hs) in webs.Where(w => w.North == bone)) m.Raw(hs, cover.Colour, false);
        }
        var body = m.ToBody(header);
        body.NoSort = true;
        return body;
    }
    // (how much of the shape over him a line along the bed keeps at a stage: the head end's, the foot end's, from one to the other across
    // the strip by the hinge and the foot end's first tuft)
    private static float KeptAt(Stage st, int j)
    {
        var t = Math.Clamp((j - 3 * (HeadTufts - 1)) / 6f, 0, 1);
        return st.Head + (st.Foot - st.Head) * t * t * (3 - 2 * t);
    }
    // (so many tufts' lines from seam to seam: each tuft's seam, then its raised square's two, TuftIn of its width in from its seams)
    private const float TuftIn = 0.28f;
    private static float[] Lines(params float[] seams)
        => Enumerable.Range(0, seams.Length - 1).SelectMany(k => new[] { seams[k], seams[k] + TuftIn * (seams[k + 1] - seams[k]), seams[k + 1] - TuftIn * (seams[k + 1] - seams[k]) }).Append(seams[^1]).ToArray();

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
}

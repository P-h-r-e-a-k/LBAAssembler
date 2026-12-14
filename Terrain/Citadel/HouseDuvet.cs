using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's duvet on the house's bed (the user, 2026-12-11: "let's do Twinsen in bed under the duvet, and Twinsen getting out of bed, and
// Twinsen getting into bed under the duvet, we'll evaluate how it looks and if the rest of the work makes sense"). A TRIAL, in the home bed
// only: scene 0 (the night and the morning Zoe wakes him) and the night house (CitadelNightHouse, where he goes to bed).
//   - The duvet: a prop on an entity of its own -- a body of two bones, its foot end (bone 0) and its head end (bone 1), hinged across
//     the bed between them. The engine folds the head end down over the foot end when a game variable is set (RACEMOD.CPP fold=:
//     DuvetVar 1 thrown back, 0 over him) and draws the duvet after Twinsen while he is in bed in one of his bed animations (cover=):
//     under it, not over it, in the software renderer too. Two bodies of it: the one over him, and one modelled as it lies thrown
//     back, the prop's from half-way through the turn (fold='s ninth number).
//   - Getting into bed: his getting-up animations played backwards, made here (BedSitDown = ANIM 35 reversed, BedLieDown = ANIM 34's
//     sitting up, keyframes 0-11, reversed), added to entity 0.
// The body (Fable, 2026-12-12, in place of the trial's stand-in slab): a soft tufted quilt, the cream sheet turned down over its head
// edge, laid over him as he lies -- its heights fitted to his body by `ScriptRoundTrip duvetpreview <folder> <out> fit` (Over),
// checked by `... check` (how far over him it lies, the polygons' facing through the turn).
// Remodelled 2026-12-14 (the user: "We need to relook at the duvet scene for when Twinsen wakes up, it's half hanging off the bed and
// doesn't look natural"). The body of 2026-12-12 was laid out on the bed's cells, as the game's numbers have the bed: Twinsen in its
// east half, the duvet's other half over "its west half", his half thrown aside onto that one. But the bed as the game draws it is
// not where its cells are (see Lift): on the screen he lies in the middle of it, and what was taken for the bed's west half is the
// floor beside it -- half the duvet lay in the air west of the bed, and thrown back all of it did, his half (hollow, shaped over him)
// on its back on top: a thick slab hanging off the bed. Now the duvet covers the mattress as it is drawn, from side to side and down
// to the footboard, hanging down the side toward the camera; and thrown back it is folded down to the foot of the bed, one soft
// layer on the other, where the mattress is.
internal static class HouseDuvet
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
    // (ANIM.HQR 34, sitting up, keeps on from its keyframe 11 sitting -- its loop: the lying down is keyframes 0-11 reversed)
    public const int SitUpKept = 12;
    private const int SitUpAnim = 34, GetUpAnim = 35;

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
    // footboard)
    private const float Lift = 300, Aside = Lift * 1.25f;
    private const float WestEdge = 4900 + Aside - (BedX0 + BedX1 + 1) / 2, EastEdge = 6100 + Aside - (BedX0 + BedX1 + 1) / 2, FootEnd = 2455 + Aside - (Chin + Foot) / 2;
    // its head edge: this far short of his chin -- over his collar, his chin and all of his face clear of the hem from the camera's
    // side; the sheet's hem turned over that edge, this far along
    private const float HalfLong = (Foot - Chin) / 2f, HeadEdge = -HalfLong + 32, Hem = 58;
    // how far it hangs down beside the mattress: its west side and its foot, tucked down inside the frame (ShortDrape); its east
    // side, over the mattress's side toward the camera (EastDrape)
    private const float ShortDrape = 70, EastDrape = 120;
    // The hinge: across the bed at HingeZ -- over his thighs: what is north of it, the head end, folds down over what is south of
    // it, a little shorter than that -- at HingeHigh
    private const float HingeZ = 140, HingeHigh = Base;
    // The quilt: how thick it lies at its seams, a tuft's middle this much over them; the sheet this much over the quilt
    internal const float Base = 44, Puff = 18, SheetOver = 7;
    // Thrown back (the body Thrown, from half-way through the turn): the head end lies on the foot end -- LaidOn over the mattress,
    // a little into the tufts under it -- ThrownThick thick at its seams by the fold, ThrownShort of its length along (soft, it
    // does not lie stretched), its free edge ThrownSkew further down the bed at its east end than at its west. Its hinge ThrownHinge
    // high: half-way, standing on its edge, it stands where the middle of the first body's, shaped over him, does
    public const int Thrown = 2;
    private const float ThrownHinge = 100, ThrownThick = 36, LaidOn = Base + 6, ThrownShort = 0.9f, ThrownSkew = 18;
    // The lines across (nine tufts: seams at the mattress's sides, and 140 apart from 121 to 821 -- a hand and a leg of his under the
    // middle of a tuft each, not under a seam) and along (the head edge, then seven tufts from the hem's fold to the foot: three to
    // the hinge, four past it)
    internal static readonly float[] AcrossX = Lines(WestEdge, (WestEdge + 121) / 2, 121, 261, 401, 541, 681, 821, (821 + EastEdge) / 2, EastEdge);
    internal static readonly float[] RowZ = Lines(HeadEdge + Hem, HeadEdge + Hem + (HingeZ - HeadEdge - Hem) / 3, HeadEdge + Hem + 2 * (HingeZ - HeadEdge - Hem) / 3, HingeZ,
        HingeZ + (FootEnd - HingeZ) / 4, HingeZ + (FootEnd - HingeZ) / 2, HingeZ + 3 * (FootEnd - HingeZ) / 4, FootEnd).Prepend(HeadEdge).ToArray();
    private const int HeadTufts = 3;
    // The top's heights over y 3,072: a row a RowZ (his chin to the foot), a number an AcrossX (west to east) -- the tufts' corners'
    // heights where two seams cross, their raised squares' (before Puff) inside; along the head edge, the hem's. Laid over him asleep
    // (and stirring, and as he has lain down), nowhere less than OverMargin over any of him, falling away from him to the quilt's
    // own thickness, and smoothed, by duvetpreview's `fit` (the numbers no point stands at -- a seam's line crossing a raised
    // square's -- left at Base)
    internal const float OverMargin = 30;
    internal static readonly float[][] Over =
    {
        new float[] { Base, 56, 59, 62, 69, 71, 81, 98, 111, 133, 158, 169, 191, 209, 218, 235, 220, 200, 177, 152, 141, 119, 102, 94, 80, 69, 66, 53 },
        new float[] { Base, Base, Base, 63, Base, Base, 83, Base, Base, 134, Base, Base, 194, Base, Base, 232, Base, Base, 179, Base, Base, 120, Base, Base, 81, Base, Base, 54 },
        new float[] { Base, 57, 61, Base, 69, 75, Base, 96, 120, Base, 159, 184, Base, 215, 223, Base, 216, 196, Base, 160, 137, Base, 107, 91, Base, 73, 66, Base },
        new float[] { Base, 60, 63, Base, 73, 80, Base, 102, 126, Base, 183, 205, Base, 247, 252, Base, 220, 205, Base, 162, 144, Base, 109, 95, Base, 75, 71, Base },
        new float[] { Base, Base, Base, 68, Base, Base, 92, Base, Base, 160, Base, Base, 262, Base, Base, 252, Base, Base, 188, Base, Base, 128, Base, Base, 87, Base, Base, 58 },
        new float[] { Base, 62, 65, Base, 75, 82, Base, 105, 135, Base, 196, 245, Base, 328, 308, Base, 243, 216, Base, 172, 149, Base, 114, 99, Base, 78, 72, Base },
        new float[] { Base, 63, 66, Base, 76, 84, Base, 108, 138, Base, 201, 246, Base, 336, 313, Base, 258, 233, Base, 180, 158, Base, 118, 103, Base, 80, 75, Base },
        new float[] { Base, Base, Base, 70, Base, Base, 96, Base, Base, 168, Base, Base, 274, Base, Base, 282, Base, Base, 217, Base, Base, 139, Base, Base, 92, Base, Base, 60 },
        new float[] { Base, 63, 66, Base, 77, 85, Base, 109, 136, Base, 197, 221, Base, 269, 276, Base, 252, 233, Base, 184, 162, Base, 121, 105, Base, 82, 76, Base },
        new float[] { Base, 62, 66, Base, 76, 84, Base, 108, 139, Base, 181, 214, Base, 247, 259, Base, 252, 231, Base, 189, 160, Base, 126, 105, Base, 85, 78, Base },
        new float[] { Base, Base, Base, 70, Base, Base, 95, Base, Base, 157, Base, Base, 238, Base, Base, 276, Base, Base, 216, Base, Base, 143, Base, Base, 96, Base, Base, 61 },
        new float[] { Base, 60, 66, Base, 75, 85, Base, 107, 138, Base, 176, 213, Base, 246, 259, Base, 247, 223, Base, 189, 160, Base, 128, 105, Base, 86, 77, Base },
        new float[] { Base, 60, 66, Base, 76, 85, Base, 107, 137, Base, 175, 208, Base, 240, 249, Base, 241, 218, Base, 189, 159, Base, 129, 107, Base, 87, 77, Base },
        new float[] { Base, Base, Base, 70, Base, Base, 96, Base, Base, 155, Base, Base, 233, Base, Base, 254, Base, Base, 203, Base, Base, 146, Base, Base, 97, Base, Base, 61 },
        new float[] { Base, 61, 66, Base, 76, 86, Base, 108, 138, Base, 175, 202, Base, 227, 234, Base, 229, 220, Base, 193, 163, Base, 132, 108, Base, 88, 78, Base },
        new float[] { Base, 61, 67, Base, 78, 88, Base, 110, 141, Base, 176, 204, Base, 222, 229, Base, 230, 219, Base, 198, 171, Base, 135, 110, Base, 89, 78, Base },
        new float[] { Base, Base, Base, 72, Base, Base, 100, Base, Base, 163, Base, Base, 220, Base, Base, 226, Base, Base, 248, Base, Base, 153, Base, Base, 100, Base, Base, 62 },
        new float[] { Base, 62, 68, Base, 79, 90, Base, 113, 149, Base, 186, 215, Base, 226, 224, Base, 225, 225, Base, 219, 176, Base, 137, 111, Base, 89, 79, Base },
        new float[] { Base, 63, 69, Base, 80, 91, Base, 117, 152, Base, 210, 246, Base, 224, 224, Base, 222, 221, Base, 225, 175, Base, 137, 111, Base, 89, 79, Base },
        new float[] { Base, Base, Base, 74, Base, Base, 103, Base, Base, 185, Base, Base, 254, Base, Base, 217, Base, Base, 242, Base, Base, 153, Base, Base, 100, Base, Base, 62 },
        new float[] { Base, 63, 70, Base, 81, 91, Base, 117, 151, Base, 190, 211, Base, 220, 218, Base, 216, 210, Base, 193, 170, Base, 135, 111, Base, 89, 79, Base },
        new float[] { Base, 63, 70, Base, 81, 90, Base, 114, 148, Base, 180, 203, Base, 215, 212, Base, 208, 206, Base, 188, 162, Base, 133, 110, Base, 89, 78, Base },
        new float[] { Base, Base, Base, 73, Base, Base, 100, Base, Base, 163, Base, Base, 205, Base, Base, 210, Base, Base, 192, Base, Base, 147, Base, Base, 99, Base, Base, 62 },
    };
    public const int FoldAngle = 2048, FoldAxis = 0;
    // the colours: the bed's dark teal cover, its underside a shade lighter, a cream sheet's turned-down hem along the top edge
    private static readonly Finish Cover = new(10 * 16 + 3, 0.9f), Under = new(10 * 16 + 4, 0.9f), Sheet = new(3 * 16 + 4, 0.9f);

    public static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own =>
        new (int, string, Func<byte[], Body>, short[]?)[] { (Generic, "Twinsen's duvet", Build, Box), (Thrown, "Twinsen's duvet, thrown back", BuildThrown, Box) };
    // (its box: flat. Twinsen walks through it (WalkOverArmour), and a walked-over prop with a flat box is drawn before every other
    // actor (SORT.CPP SortFloorFirst): Twinsen standing by the bed is never behind it -- its numbers are not where it is seen, Lift --
    // and in bed RACEMOD.CPP cover= draws it after him)
    private static readonly short[] Box = { (short)WestEdge, 0, (short)HeadEdge, (short)EastEdge, 40, (short)FootEnd };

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

    // The race file's lines: the head end's turn in each scene with the bed, and the duvet drawn after him in bed (RACEMOD.CPP fold=,
    // cover=) -- none for a folder whose build has no duvet (looked for, not made)
    public static string Keys(string gameDirectory)
    {
        var entity = CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly: true).Entity;
        if (entity < 0) return "";
        var text = new System.Text.StringBuilder();
        foreach (var scene in Scenes)
        {
            text.Append($"fold={scene} {entity} {Generic} 1 {FoldAxis} {FoldAngle} {DuvetVar} {FoldMs} {Thrown}\n");
            text.Append($"cover={scene} {entity} {Generic} {BedX0} {BedZ0} {BedX1} {BedZ1} {Asleep} {SitUp} {GetUp} {BedSitDown} {BedLieDown}\n");
        }
        return text.ToString();
    }
    // (the house's bedroom: scene 0, and the night house -- the same house's scene for the evening)
    private static readonly int[] Scenes = { 0, CitadelNightHouse.Scene };

    // The bodies: the foot end (bone 0) and the head end (bone 1), hinged across the bed between them. Each is quilted in tufts: a
    // tuft a cushion of points of its own -- its four corners on the seams, a smaller square raised inside them -- so its top is lit
    // round, its four bevels each their own way, and a crease runs along every seam. Its west side and its foot are rolled down beside
    // the mattress, its east side hangs down the mattress's side, round.
    //   Over him (Generic): the top follows him (Over), the cream sheet turned down over the head edge.
    //   Thrown back (Thrown): the foot end flat on the mattress, and the head end as it lies folded down on it -- modelled where it
    // lies, and set down in the body the half turn before it, for the fold to turn it there: its tufted underside up, thinner toward
    // its free edge, that edge askew and rolled down onto the layer under it, the sheet's cream along it, the fold across the bed a
    // round roll down to the mattress, its east side hanging down outside the foot end's. Its other side -- the quilt's top, down as
    // it lies -- is a plain sheet of the tufts' seams: seen only as it comes over, from standing on its edge till it is nearly down.
    public static Body Build(byte[] header) => Build(header, Over, false);
    public static Body BuildThrown(byte[] header) => Build(header, Over, true);
    // (`over`: the top's heights, for duvetpreview's `fit` to lay over him)
    internal static Body Build(byte[] header, float[][] over, bool thrown = false)
    {
        var m = new CarMesh(thrown ? What + ", thrown back" : What, new[] { -1, 0 }) { Limit = 1100 };
        int Pt(int bone, Finish f, float x, float y, float z) { m.Light = f.Light; return m.P(bone, new Vector3(x, y, z)); }
        // (thrown back: a place as the head end lies <-> the same place in the body, the half turn about the hinge before it)
        Vector3 Turned(Vector3 v) => new(v.X, 2 * ThrownHinge - v.Y, 2 * HingeZ - v.Z);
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
        // (a polygon facing away from its end's inside: the middle of the end's thickness, under or beside the polygon -- thrown
        // back, the head end's as it lies: over the foot end, between the hinge and its free edge)
        void Face(int bone, Finish f, params int[] hs)
        {
            var c = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
            if (bone == 1 && thrown)
            {
                var l = Turned(c);
                Away(hs, f.Colour, Turned(new Vector3(Math.Clamp(l.X, WestEdge + 60, EastEdge - 60), LaidOn + ThrownThick / 2, Math.Clamp(l.Z, HingeZ + 40, HingeZ + LaidLong(l.X) - 60))));
            }
            else Away(hs, f.Colour, new Vector3(Math.Clamp(c.X, WestEdge + 70, EastEdge - 70), 20, bone == 0 ? Math.Clamp(c.Z, HingeZ + 50, FootEnd - 70) : Math.Clamp(c.Z, HeadEdge + 50, HingeZ - 50)));
        }
        // (a strip between two rows of as many points)
        void Strip(int bone, Finish f, int[] a, int[] b) { for (var k = 0; k + 1 < a.Length; k++) Face(bone, f, a[k], a[k + 1], b[k + 1], b[k]); }
        // (an edge rolled over: from a point of the top's edge at `h`, out and down -- a third of the way, most of the way, then in under
        // it, to `low`)
        (float Out, float Y)[] Roll(float h, float low) => new[] { (22f, h - 0.3f * (h - low)), (30f, h - 0.72f * (h - low)), (11f, low) };
        // (`laid`: the head end thrown back -- the points' places as it lies)
        void RollOver(int bone, Finish f, int[] edge, Vector3 away, float low, bool laid = false)
        {
            var row = edge;
            for (var r = 0; r < 3; r++)
            {
                var next = edge.Select(h =>
                {
                    var at = laid ? Turned(m.At(h)) : m.At(h);
                    var q = Roll(at.Y, low)[r];
                    var to = new Vector3(at.X + away.X * q.Out, q.Y, at.Z + away.Z * q.Out);
                    if (laid) to = Turned(to);
                    return Pt(bone, f, to.X, to.Y, to.Z);
                }).ToArray();
                Strip(bone, f, row, next);
                row = next;
            }
        }
        // (a corner where two rolled edges meet, the two rolls joined round it: the top's corner at (x, h, z), the edges' rolls out
        // along x and along z, each to its own `low`)
        void Corner(int bone, Finish f, float x, float h, float z, float outX, float outZ, float lowX, float lowZ, bool laid = false)
        {
            int At(float px, float py, float pz) { var v = new Vector3(px, py, pz); if (laid) v = Turned(v); return Pt(bone, f, v.X, v.Y, v.Z); }
            var top = At(x, h, z);
            int[] alongX = new int[3], alongZ = new int[3], round = new int[3];
            for (var r = 0; r < 3; r++)
            {
                (float Out, float Y) qx = Roll(h, lowX)[r], qz = Roll(h, lowZ)[r];
                alongX[r] = At(x + outX * qx.Out, qx.Y, z);
                alongZ[r] = At(x, qz.Y, z + outZ * qz.Out);
                round[r] = At(x + outX * qx.Out * 0.72f, (qx.Y + qz.Y) / 2, z + outZ * qz.Out * 0.72f);
            }
            Face(bone, f, top, alongX[0], round[0]); Face(bone, f, top, round[0], alongZ[0]);
            for (var r = 0; r < 2; r++)
            {
                Face(bone, f, alongX[r], alongX[r + 1], round[r + 1], round[r]);
                Face(bone, f, round[r], round[r + 1], alongZ[r + 1], alongZ[r]);
            }
        }
        // (a quilted sheet of tufts: its lines across and along -- a seam, a tuft's raised square's two, the next seam... -- `at` a
        // crossing's place, `puff` what the raised square stands out by. Each tuft's corners come back: [tuft across, along, east, south].
        // A `bare` tuft is its corners alone, no polygons)
        int[,,,] Quilt(int bone, Finish f, int across, int along, Func<int, int, Vector3> at, float puff, Func<int, int, bool>? bare = null)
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
                            if (bare?.Invoke(a, b) != true) p[u, v] = Pt(bone, f, raised.X, raised.Y + puff, raised.Z);
                        }
                    if (bare?.Invoke(a, b) == true) continue;
                    Face(bone, f, p[0, 0], p[1, 0], p[1, 1], p[0, 1]);
                    Face(bone, f, q[0, 0], q[1, 0], p[1, 0], p[0, 0]);
                    Face(bone, f, q[1, 0], q[1, 1], p[1, 1], p[1, 0]);
                    Face(bone, f, q[1, 1], q[0, 1], p[0, 1], p[1, 1]);
                    Face(bone, f, q[0, 1], q[0, 0], p[0, 0], p[0, 1]);
                }
            return corners;
        }
        var quiltZ = RowZ[1..];
        int across = AcrossX.Length / 3, footTufts = quiltZ.Length / 3 - HeadTufts, hingeLine = 3 * HeadTufts;
        // (the top's height at a crossing of the quilt's lines: over him, Over's; thrown back, the foot end lies flat)
        float High(int i, int j) => thrown ? Base : over[1 + j][i];

        // The foot end: its tufts; its foot and its west side rolled down beside the mattress, its east side hanging down. Thrown
        // back, its tufts are only what shows past the head end's free edge: its last ones, from under that edge's roll to the foot.
        // Under the head end its top is a flat sheet (below, with the head end), its sides kept: the engine draws a body's polygons
        // the furthest first, no more, and a tuft of the layer under was drawn over the sheet's narrow band on the layer over it,
        // the band seen in pieces
        float FootZ(int i, int j)
        {
            var last = 3 * (footTufts - 1);
            if (!thrown || j < last) return quiltZ[hingeLine + j];
            var from = HingeZ + LaidLong(AcrossX[i]) + 16;
            return j == last ? from : j == last + 3 ? FootEnd : j == last + 1 ? from + TuftIn * (FootEnd - from) : FootEnd - TuftIn * (FootEnd - from);
        }
        var foot = Quilt(0, Cover, across, footTufts, (i, j) => new Vector3(AcrossX[i], High(i, hingeLine + j), FootZ(i, j)), Puff, (a, b) => thrown && b < footTufts - 1);
        for (var a = 0; a < across; a++) RollOver(0, Cover, new[] { foot[a, footTufts - 1, 0, 1], foot[a, footTufts - 1, 1, 1] }, Vector3.UnitZ, -ShortDrape);
        for (var b = 0; b < footTufts; b++)
        {
            RollOver(0, Cover, new[] { foot[0, b, 0, 0], foot[0, b, 0, 1] }, -Vector3.UnitX, -ShortDrape);
            RollOver(0, Cover, new[] { foot[across - 1, b, 1, 0], foot[across - 1, b, 1, 1] }, Vector3.UnitX, -EastDrape);
        }
        Corner(0, Cover, WestEdge, High(0, quiltZ.Length - 1), FootEnd, -1, 1, -ShortDrape, -ShortDrape);
        Corner(0, Cover, EastEdge, High(AcrossX.Length - 1, quiltZ.Length - 1), FootEnd, 1, 1, -EastDrape, -ShortDrape);

        if (thrown)
        {
            // The head end thrown back. Its hinge: a point of the foot end's, across the bed at HingeZ, ThrownHinge up
            m.Pivot(1, m.P(0, new Vector3(0, ThrownHinge, HingeZ)));
            int At(Finish f, Vector3 l) { var v = Turned(l); return Pt(1, f, v.X, v.Y, v.Z); }
            // (a crossing as it lies: its line across `i`, `part` of the way from the hinge to its free edge -- as far down the bed
            // from the hinge as it was up it, less ThrownShort and its skew; its height the layer under it and its own thickness,
            // thinner toward the free edge, with a slow swell across; a hair wider than the foot end, to hang outside it)
            float PartOf(int k) => (HingeZ - quiltZ[hingeLine - k]) / (HingeZ - HeadEdge);
            Vector3 Laid(int i, float part)
            {
                var x = WestEdge + (AcrossX[i] - WestEdge) * (1 + 14 / (EastEdge - WestEdge));
                var thick = ThrownThick * (1 - 0.3f * part * part * part) + 5 * MathF.Sin(x / 170 + 1) * MathF.Sin(part * 3);
                return new Vector3(x, LaidOn + thick, HingeZ + part * LaidLong(x));
            }
            // (its tufts: up as it lies -- down, in the body)
            var laid = Quilt(1, Under, across, HeadTufts, (i, k) => Turned(Laid(i, PartOf(k))), -Puff);
            // (the foot end's top under it: flat, a little under the seams' height, cut where the layer over it is cut -- each
            // polygon of it straight under one of that layer's, so drawn before it. Seen while the head end comes down)
            {
                Vector3 Flat(Vector3 l) => new(l.X, Base - 4, l.Z);
                Quilt(0, Cover, across, HeadTufts, (i, k) => Flat(Laid(i, PartOf(k))), 0);
                var lines = Enumerable.Range(0, across + 1).Select(a => 3 * a).ToArray();
                var seam = lines.Select(i => { var l = Flat(Laid(i, PartOf(hingeLine))); return Pt(0, Cover, l.X, l.Y, l.Z); }).ToArray();
                var edge = lines.Select(i => { var l = Flat(Laid(i, 1)); return Pt(0, Cover, l.X, l.Y, l.Z); }).ToArray();
                Strip(0, Cover, seam, edge);
                for (var a = 0; a < across; a++) Face(0, Cover, edge[a], edge[a + 1], foot[a, footTufts - 1, 1, 0], foot[a, footTufts - 1, 0, 0]);
            }
            // (the sheet's band along its free edge, and that edge rolled down onto the foot end -- onto its tufts' tops, no lower:
            // rolled down into the seams between them, the tufts stood through it and the band was seen in pieces)
            float laidLow = Base + Puff - 3, sideLow = -EastDrape + 34;
            var seamLines = Enumerable.Range(0, across + 1).Select(a => 3 * a).ToArray();
            var bandSeam = seamLines.Select(i => At(Sheet, Laid(i, PartOf(hingeLine)) + new Vector3(0, 1.5f, 0))).ToArray();
            var bandEdge = seamLines.Select(i => At(Sheet, Laid(i, 1) - new Vector3(0, 4, 0))).ToArray();
            Strip(1, Sheet, bandSeam, bandEdge);
            RollOver(1, Sheet, bandEdge, Vector3.UnitZ, laidLow, laid: true);
            // (its sides: the west one rolled down onto the foot end, the east one hanging down outside the foot end's; the corners
            // at the free edge round)
            for (var b = 0; b < HeadTufts; b++)
            {
                RollOver(1, Under, new[] { laid[0, b, 0, 0], laid[0, b, 0, 1] }, -Vector3.UnitX, laidLow, laid: true);
                RollOver(1, Under, new[] { laid[across - 1, b, 1, 0], laid[across - 1, b, 1, 1] }, Vector3.UnitX, sideLow, laid: true);
            }
            RollOver(1, Sheet, new[] { bandSeam[0], bandEdge[0] }, -Vector3.UnitX, laidLow, laid: true);
            RollOver(1, Sheet, new[] { bandSeam[^1], bandEdge[^1] }, Vector3.UnitX, sideLow, laid: true);
            { var c = Turned(m.At(bandEdge[0])); Corner(1, Sheet, c.X, c.Y, c.Z, -1, 1, laidLow, laidLow, laid: true); }
            { var c = Turned(m.At(bandEdge[^1])); Corner(1, Sheet, c.X, c.Y, c.Z, 1, 1, sideLow, laidLow, laid: true); }
            // The fold across the bed: a round roll from the layer's top, north of the hinge, down to the mattress -- fuller in the
            // middle of each tuft's width than at the seams. Its ends closed.
            {
                (float Out, float Part)[] turn = { (0, 1), (24, 0.95f), (44, 0.78f), (54, 0.5f), (50, 0.2f), (38, 0) };
                var rows = new List<int[]>();
                var xs = new List<float>();
                void Row(float x, float top, float full) { xs.Add(x); rows.Add(turn.Select((t, k) => At(Under, new Vector3(x, k == 0 ? top : top * t.Part, HingeZ - t.Out * full))).ToArray()); }
                for (var a = 0; a <= across; a++)
                {
                    var here = Laid(3 * a, 0);
                    Row(here.X, here.Y, a == 0 || a == across ? 0.85f : 0.94f);
                    if (a < across) { var next = Laid(3 * a + 3, 0); Row((here.X + next.X) / 2, (here.Y + next.Y) / 2 + 4, 1.08f); }
                }
                for (var k = 0; k + 1 < rows.Count; k++)
                    for (var t = 0; t + 1 < turn.Length; t++)
                        Away(new[] { rows[k][t], rows[k][t + 1], rows[k + 1][t + 1], rows[k + 1][t] }, Under.Colour, Turned(new Vector3((xs[k] + xs[k + 1]) / 2, LaidOn, HingeZ)));
                foreach (var (x, end) in new[] { (xs[0], rows[0]), (xs[^1], rows[^1]) })
                {
                    var inside = Turned(new Vector3((x + (WestEdge + EastEdge) / 2) / 2, LaidOn, HingeZ - 20));
                    Away(new[] { end[0], end[1], end[2], end[3] }, Under.Colour, inside);
                    Away(new[] { end[0], end[3], end[4], end[5] }, Under.Colour, inside);
                }
            }
            // Its other side, the quilt's top: down as it lies. A plain sheet of the seams' crossings, the sheet's hem along the
            // free edge -- seen as it comes over
            {
                var rows = Enumerable.Range(0, HeadTufts + 1).Select(b => seamLines.Select(i => { var l = Laid(i, PartOf(3 * b)); return At(Cover, new Vector3(l.X, LaidOn + 4, l.Z)); }).ToArray()).ToArray();
                for (var b = 0; b < HeadTufts; b++) Strip(1, Cover, rows[b], rows[b + 1]);
                var hemSeam = seamLines.Select(i => { var l = Laid(i, PartOf(hingeLine)); return At(Sheet, new Vector3(l.X, LaidOn + 4 - SheetOver, l.Z)); }).ToArray();
                var hemEdge = seamLines.Select(i => { var l = Laid(i, 1); return At(Sheet, new Vector3(l.X, LaidOn + 4 - SheetOver, l.Z)); }).ToArray();
                Strip(1, Sheet, hemSeam, hemEdge);
            }
            return m.ToBody(header);
        }

        // The head end over him. Its hinge: a point of the foot end's, across the bed at HingeZ, HingeHigh up
        m.Pivot(1, m.P(0, new Vector3(0, HingeHigh, HingeZ)));
        var head = Quilt(1, Cover, across, HeadTufts, (i, j) => new Vector3(AcrossX[i], High(i, j), quiltZ[j]), Puff);
        for (var b = 0; b < HeadTufts; b++)
        {
            RollOver(1, Cover, new[] { head[0, b, 0, 0], head[0, b, 0, 1] }, -Vector3.UnitX, -ShortDrape);
            RollOver(1, Cover, new[] { head[across - 1, b, 1, 0], head[across - 1, b, 1, 1] }, Vector3.UnitX, -EastDrape);
        }
        // (the sheet's hem over the head edge: three rows -- the head edge, the fold's edge and its step down onto the quilt; along
        // the first seam it lies on the tufts' edges, straight from corner to corner -- its ends rolled down and hanging as the
        // quilt's sides)
        {
            float Seam(int i) { int a = Math.Min(i / 3, across - 1), i0 = 3 * a, i1 = i0 + 3; return over[1][i0] + (over[1][i1] - over[1][i0]) * (AcrossX[i] - AcrossX[i0]) / (AcrossX[i1] - AcrossX[i0]); }
            var fold = (Hem - 14) / Hem;
            var rows = new[]
            {
                AcrossX.Select((x, i) => Pt(1, Sheet, x, over[0][i] + SheetOver, RowZ[0])).ToArray(),
                AcrossX.Select((x, i) => Pt(1, Sheet, x, over[0][i] + (Seam(i) - over[0][i]) * fold + SheetOver, RowZ[1] - 14)).ToArray(),
                AcrossX.Select((x, i) => Pt(1, Sheet, x, Seam(i) + 1.5f, RowZ[1])).ToArray(),
            };
            Strip(1, Sheet, rows[0], rows[1]);
            Strip(1, Sheet, rows[1], rows[2]);
            RollOver(1, Sheet, rows.Select(r => r[0]).ToArray(), -Vector3.UnitX, -ShortDrape);
            RollOver(1, Sheet, rows.Select(r => r[^1]).ToArray(), Vector3.UnitX, -EastDrape);
        }
        return m.ToBody(header);
    }
    // (thrown back, how far down the bed from the hinge the head end's free edge lies at `x` across: its own length, short of
    // stretched, askew -- further at its east end -- and its edge not straight)
    private static float LaidLong(float x) => (HingeZ - HeadEdge) * ThrownShort + ThrownSkew * (x - (WestEdge + EastEdge) / 2) / ((EastEdge - WestEdge) / 2) + 8 * MathF.Sin(x / 130);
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

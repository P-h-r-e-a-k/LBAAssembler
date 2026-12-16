using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen and Zoe in the bed together (the user, 2026-12-16: "We previously discussed other duvet variations, now we have the duvet
// looking good for Twinsen we shoudl do the other variants" -- those of 2026-12-11: the night in the night house three ways -- Zoe in
// bed already when he comes home on his own and sober, and he joins her; home together, he goes to bed and she joins him; and so after
// she has spanked him and sent him to bed). The bed is a double one: he lies on its east half, by the bedside table (Bed), the west
// half's pillow free -- hers (ZoeBed).
//   - The duvet over the two of them: one quilt in two halves, his and hers, meeting along one of its seams (SeamLine, the fourth of
//     its ten lines across) -- each turned back and drawn up by its own sleeper, each a prop of its own (HisSide, HerSide). His half is
//     the duvet's east part as it is, shaped over him as before (his hands' animations the same); hers is shaped over her (CoupleOver).
//     Along the seam the two halves roll under a hand's breadth (SeamOut) and are as high as the bed made has them there: lying over
//     the two of them they meet as two tufts do, and with one of them turned back the other's edge is round.
//   - Zoe in the bed: lying asleep (ZoeAsleep) and lying down from sitting, drawing her half up by hand (ZoeLieDown) -- his own (ANIM.HQR
//     33, and sitting up, 34, as his hands' are made: HouseDuvet.Hands.cs) on her bones (ForZoe), her hands folded on her middle as she
//     lies (her half is narrower than the whole: lying with her arms at her sides, as he does, her hands would come out of it).
// The engine draws the bed's sleepers and covers from the far side to the near (RACEMOD.CPP cover_by=): Zoe, her half, Twinsen, his half.
internal static partial class HouseDuvet
{
    private const string HisWhat = "Twinsen's side of the couple's duvet", HerWhat = "Zoe's side of the couple's duvet";
    // the line across the seam is on (AcrossX's: the fourth seam, x 5,637 -- his left arm lies east of it, from x 5,690)
    internal const int SeamLine = 9;
    // how far out a seam side rolls, of a side's roll's
    private const float SeamOut = 0.15f;
    // the game variable of her half: 0 over her (or the bed made), 1 turned back (his is DuvetVar)
    public const int ZoeDuvetVar = 366;
    // her entity, her bed animations (her entity's generic numbers) and where she lies: the middle of her half, his height and his z
    public const int ZoeEntity = CitadelSpanking.ZoeEntity, ZoeAsleep = 102, ZoeLieDown = 103;
    public static (int X, int Y, int Z) ZoeBed => ((int)MathF.Round(Place.X + (AcrossX[0] + AcrossX[SeamLine]) / 2), Bed.Y, Bed.Z);
    // her body's bones drawn again over her half while her hands hold it (RACEMOD.CPP pull='s groups): her arms and her hands
    public const int ZoeArmBones = 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 21 | 1 << 22;

    // A duvet's shape: its lines across from From to To (its bed's), the top's heights over the sleeper (Over) and with the bed made
    // (Flat), which of its sides is a seam with the other half, and its bed (On: none, the house's -- Home)
    internal sealed record Shape(string What, int From, int To, float[][] Over, float[][] Flat, bool SeamWest, bool SeamEast, DuvetBed? On = null)
    {
        public DuvetBed Bed => On ?? Home;
        public short[] Box => Bed.BoxOf(From, To);
    }
    internal static Shape Whole => new(What, 0, AcrossX.Length - 1, Over, Flat, false, false);
    internal static Shape HisSide => new(HisWhat, SeamLine, AcrossX.Length - 1, Couple, Flat, true, false);
    internal static Shape HerSide => new(HerWhat, 0, SeamLine, Couple, Flat, false, true);
    // (the top over the two of them: CoupleOver's lines west of his left hand, Over's from there -- where his hands take the edge)
    private static float[][] Couple => Over.Select((row, j) => row.Select((v, i) => i < CoupleCols ? i <= SeamLine && j < HemCap.Length ? MathF.Min(CoupleOver[j][i], HemCap[j]) : CoupleOver[j][i] : v).ToArray()).ToArray();
    // (over her chest, by its head edge, no higher than this -- the hem, its fold's row, the first tufts' -- her folded hands under it
    // drawn under it as all of her is (RACEMOD.CPP cover_by=): her face over it from the room's camera, not behind it)
    private static readonly float[] HemCap = { 205, 225, 245, 245 };

    // A shape's bodies: its stages, then the bed made
    internal static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> OwnOf(Shape shape) =>
        StageList.Select(st => (st.Generic, st.Generic == Generic ? shape.What : $"{shape.What}, drawn back {st.Generic - Generic} of {Stages}", (Func<byte[], Body>)(h => Build(h, shape, st)), (short[]?)shape.Box))
            .Append((Made, $"{shape.What}, the bed made", h => Build(h, shape with { Over = shape.Flat }, StageList[0] with { Generic = Made }), shape.Box));

    // The top over the two of them, its lines 0 to CoupleCols - 1 (see Over): laid over the two of them asleep, lain down, by
    // duvetpreview's `couple fit` -- the lines from his left hand east kept as Over has them (his hands take the edge there: his
    // animations, made for the whole duvet, take his half's), the west edge free to rise over her side (her dress is as wide as her
    // half, as high at its sides as in its middle). Her half is lines 0 to SeamLine of it, his from SeamLine: where the halves meet,
    // both as high
    internal const int CoupleCols = 12;
    internal static readonly float[][] CoupleOver =
    {
        new float[] { 138, 231, 252, 267, 272, 279, 281, 278, 272, 261, 246, 237 },
        new float[] { 149, Base, Base, 278, Base, Base, 303, Base, Base, 264, Base, Base },
        new float[] { Base, 241, 250, Base, 282, 290, Base, 290, 276, Base, 257, 238 },
        new float[] { Base, 252, 262, Base, 292, 310, Base, 312, 285, Base, 264, 248 },
        new float[] { 146, Base, Base, 313, Base, Base, 333, Base, Base, 278, Base, Base },
        new float[] { Base, 266, 275, Base, 306, 324, Base, 305, 291, Base, 271, 262 },
        new float[] { Base, 270, 288, Base, 335, 324, Base, 310, 292, Base, 281, 277 },
        new float[] { 161, Base, Base, 326, Base, Base, 322, Base, Base, 287, Base, Base },
        new float[] { Base, 276, 285, Base, 316, 317, Base, 305, 294, Base, 285, 288 },
        new float[] { Base, 277, 312, Base, 305, 308, Base, 301, 290, Base, 283, 288 },
        new float[] { 190, Base, Base, 321, Base, Base, 303, Base, Base, 286, Base, Base },
        new float[] { Base, 270, 285, Base, 296, 296, Base, 291, 285, Base, 276, 275 },
        new float[] { Base, 281, 279, Base, 290, 289, Base, 282, 275, Base, 266, 259 },
        new float[] { 191, Base, Base, 304, Base, Base, 284, Base, Base, 267, Base, Base },
        new float[] { Base, 261, 284, Base, 283, 283, Base, 276, 269, Base, 259, 251 },
        new float[] { Base, 278, 271, Base, 281, 277, Base, 270, 263, Base, 253, 247 },
        new float[] { 178, Base, Base, 303, Base, Base, 273, Base, Base, 256, Base, Base },
        new float[] { Base, 251, 282, Base, 272, 269, Base, 263, 257, Base, 247, 241 },
        new float[] { Base, 233, 275, Base, 255, 255, Base, 254, 250, Base, 236, 232 },
        new float[] { 165, Base, Base, 276, Base, Base, 248, Base, Base, 235, Base, Base },
        new float[] { Base, 202, 210, Base, 221, 223, Base, 227, 230, Base, 229, 227 },
        new float[] { Base, 160, 174, Base, 184, 188, Base, 196, 206, Base, 222, 245 },
        new float[] { 98, Base, Base, 156, Base, Base, 174, Base, Base, 226, Base, Base },
        new float[] { Base, 129, 134, Base, 145, 150, Base, 170, 185, Base, 205, 214 },
        new float[] { Base, 107, 118, Base, 123, 130, Base, 136, 150, Base, 175, 184 },
        new float[] { 76, Base, Base, 79, Base, Base, 86, Base, Base, 102, Base, Base },
    };

    // ---- Zoe's bones from his. Her body (BODY.HQR 26) has 23 bones to his 19: her feet and her hands bones of their own (his are his
    // shins' and forearms'), her hair three to his two, and three more with no polygons. Each of hers has the turn of the one of his
    // that stands for it (both stand with their arms down and their legs straight, so his turns put her as he is); the rest keep her
    // standing's. Her hips' move: HerDown further down than his -- her hips are 100 higher over her feet than his, but her back is
    // further behind them (her chest's turn 100 behind her hips', his over his): lying, her back is on the bed as his is -- and
    // HerNorth along the bed toward its head: her body is shorter to her hips and her legs longer, so her head is on the pillow
    private static readonly int[] ZoeFrom = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 12, 14, 15, 16, -1, -1, -1, -1, 10, 13, -1, -1 };
    private const int HerDown = 40, HerNorth = 140;
    // her feet pointed further (her shoes stood straight up, 300 over the bed: the duvet's foot a wall): this much more turn
    private const int HerToes = 700;
    // her head bowed forward on her neck this much (4,096 a turn), as on a pillow: her face up over the duvet's hem and toward the foot
    // of the bed, the room's camera (lying flat it was under the hem's line from there, only her hair seen -- 2026-12-16)
    private const int HerNod = 200;
    // her arms' bones: her upper arms and forearms (each forearm's hand a bone of its own: 21 and 22)
    private static readonly int[][] ZoeArms = { new[] { 4, 5 }, new[] { 6, 7 } };
    private static readonly int[] ZoeHands = { 21, 22 };
    private const int ZoeHead = 12;
    // Her hands folded on her middle, lying on her back (her head north, her face up: her body's +x is the bed's east): each upper arm
    // down along her side, her elbow half-way up her side; each forearm up and in over her middle, the hand on it -- one a little
    // nearer her chest than the other
    private static readonly Vector3[] Folded =
    {
        Vector3.Normalize(new(0.05f, 0.5f, 0.86f)), Vector3.Normalize(new(-0.82f, 0.45f, 0.25f)),
        Vector3.Normalize(new(-0.05f, 0.5f, 0.86f)), Vector3.Normalize(new(0.84f, 0.47f, -0.12f)),
    };

    // An animation of his on her bones: each keyframe's turns hers by ZoeFrom, her standing's (`standing`: her animation 0's first
    // keyframe, her bones' records) for the rest; `fold`: with her hands folded (Folded) in its keyframes `folded`
    internal static byte[] ForZoe(byte[] his, short[] standing, byte[] herBody, Func<int, bool>? folded = null)
    {
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(his), bones = BinaryPrimitives.ReadUInt16LittleEndian(his.AsSpan(2));
        int hers = standing.Length / 4, size = 8 + bones * 8, herSize = 8 + hers * 8;
        var o = new byte[8 + frames * herSize];
        Array.Copy(his, o, 8);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(2), (ushort)hers);
        var body = Body.Read(herBody, 2);
        for (var f = 0; f < frames; f++)
        {
            var r = new short[hers * 4];
            for (var b = 0; b < hers; b++)
            {
                var from = ZoeFrom[Math.Min(b, ZoeFrom.Length - 1)];
                for (var k = 0; k < 4; k++)
                    r[b * 4 + k] = from >= 0 && from < bones && b < ZoeFrom.Length ? BinaryPrimitives.ReadInt16LittleEndian(his.AsSpan(8 + f * size + 8 + from * 8 + k * 2)) : standing[b * 4 + k];
            }
            // (her hips the further down, and up the bed)
            if ((r[4] & 1) == 1) { r[4 + 2] = (short)(r[4 + 2] - HerDown); r[4 + 3] = (short)(r[4 + 3] - HerNorth); }
            foreach (var foot in new[] { 19, 20 }) r[foot * 4 + 1] = (short)((r[foot * 4 + 1] + HerToes) & 0xFFF);
            if ((r[ZoeHead * 4] & 1) == 0) r[ZoeHead * 4 + 1] = (short)((r[ZoeHead * 4 + 1] + HerNod) & 0xFFF);
            if (folded?.Invoke(f) == true) r = Fold(body, r);
            Array.Copy(his, 8 + f * size, o, 8 + f * herSize, 8);
            for (var k = 0; k < r.Length; k++) BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + f * herSize + 8 + k * 2), r[k]);
        }
        return o;
    }

    // Her arms aimed as Folded, from the pose of the rest of her (a keyframe's records)
    private static short[] Fold(Body body, short[] r)
    {
        var v = Enumerable.Range(0, r.Length / 4).Select(b =>
        {
            int type = r[b * 4] & 1;
            double V(int k) { var x = r[b * 4 + k]; return type == 1 ? x : (((x & 0xFFF) ^ 0x800) - 0x800) * Math.PI * 2 / 4096; }
            return (Type: type, A: V(1), B: V(2), C: V(3));
        }).ToArray();
        var rest = body.World();
        Vector3 Pivot(int b) => rest[body.Bones[b].Pivot];
        for (var side = 0; side < 2; side++)
            for (var k = 0; k < 2; k++)
            {
                var bone = ZoeArms[side][k];
                var child = k == 0 ? ZoeArms[side][1] : ZoeHands[side];
                var (_, matrices) = PalaceTorturers.Posed(body, v);
                v[bone] = PalaceTorturers.Turn(matrices[body.Bones[bone].Parent], Vector3.Normalize(Pivot(child) - Pivot(bone)), Folded[side * 2 + k]);
            }
        var o = (short[])r.Clone();
        foreach (var arm in ZoeArms)
            foreach (var b in arm)
            {
                o[b * 4] = (short)(r[b * 4] & ~1);
                o[b * 4 + 1] = (short)((int)Math.Round(v[b].A * 4096 / (2 * Math.PI)) & 0xFFF);
                o[b * 4 + 2] = (short)((int)Math.Round(v[b].B * 4096 / (2 * Math.PI)) & 0xFFF);
                o[b * 4 + 3] = (short)((int)Math.Round(v[b].C * 4096 / (2 * Math.PI)) & 0xFFF);
            }
        return o;
    }

    // Her animations' sources from a game folder: his asleep and sitting up on her bones -- asleep, her hands folded all through; sitting
    // up, lying (its first keyframe) with them folded, the rest his. And her body in bed (ZoeInBed), and her standing's records
    internal static (byte[] Asleep, byte[] SitUp, byte[] Body) ZoeSources(string gameDirectory)
    {
        var table = HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(44);
        var zoe = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == ZoeEntity);
        var anims = HqrArchive.Open(Path.Combine(gameDirectory, "ANIM.HQR"));
        var body = ZoeInBed(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(RaceTrackGuards.BodyOf(table, ZoeEntity, 0) ?? 26));
        var standingAnim = anims.Read(zoe.Anims.First(a => a.Generic == 0).Anim);
        var standing = Record(standingAnim, 0);
        return (ForZoe(anims.Read(AsleepAnimEntry), standing, body, _ => true), ForZoe(anims.Read(SitUpAnimEntry), standing, body, f => f == 0), body);
    }

    // ---- Zoe in bed: her body (her entity's ZoeBedBody) with her dress's skirt drawn in front to back. Her dress stands out from her
    // hips (312 from her back to its front, her chest 212) to its hem at her knees (the thighs' bones, 199) -- lying down, a cone 300
    // over the bed from her hips to her shins, and the duvet over her a mound twice the height of his over him, her head behind it from
    // the room's camera (seen 2026-12-16). In bed the skirt lies as a nightdress does: round her legs' line (SkirtAxis) its hips SkirtHips
    // as deep -- none at her waist, all of it at the skirt's widest -- and its hem SkirtHem as deep. Across, as it is. No pivot moves
    public const int ZoeBedBody = 9;
    private const float SkirtAxis = -17, SkirtHips = 0.6f, SkirtHem = 0.55f, WaistY = 766, HipsWideY = 500;
    private static readonly int[] HipsBones = { 2 }, HemBones = { 8, 10 };
    internal static byte[] ZoeInBed(byte[] herBody)
    {
        var body = Body.Read(herBody, 2);
        body.Lit = true;
        var world = body.World();
        var pivots = body.Bones.Select(b => b.Pivot).ToHashSet();
        for (var b = 0; b < body.Bones.Count; b++)
        {
            var hips = HipsBones.Contains(b);
            if (!hips && !HemBones.Contains(b)) continue;
            var bone = body.Bones[b];
            for (var i = bone.Start; i < bone.Start + bone.Count; i++)
            {
                if (pivots.Contains(i)) continue;
                var k = hips ? 1 + (SkirtHips - 1) * Math.Clamp((WaistY - world[i].Y) / (WaistY - HipsWideY), 0, 1) : SkirtHem;
                world[i].Z = SkirtAxis + (world[i].Z - SkirtAxis) * k;
            }
        }
        body.SetWorld(world);
        // her polygons keep their own types -- flat lit (1) as hers are, lit by their first point's normal (AFF_OBJ.CPP
        // ListLights[poly->Normale]) -- not all made smooth (4) by the body being lit
        body.Faces = body.Faces.Select(f => f with { Lba2Type = f.Material, FaceNormal = f.Material == 1 ? f.Points[0] : f.FaceNormal }).ToList();
        return body.Write();
    }
    internal const int AsleepAnimEntry = 33;

    // Zoe in the bed: her sleeper's rig for her hands' animation (HouseDuvet.Hands.cs SitUpAnim)
    internal static Sleeper Her => new(ZoeArms, ZoeHands, Chest, ZoeHead, new Vector3(ZoeBed.X, ZoeBed.Y, ZoeBed.Z), HerSide);

    // Her two animations appended to ANIM.HQR and her body in bed to BODY.HQR, for her entity (a build that has them: put anew)
    private static string InstallZoeAnims(string gameDirectory)
    {
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        if (!File.Exists(animPath) || !File.Exists(ressPath) || !File.Exists(bodyPath)) return "WARNING: Zoe in bed: no ANIM.HQR, RESS.HQR or BODY.HQR -- not made";
        var table = HqrArchive.Open(ressPath).Read(44);
        var zoe = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == ZoeEntity);
        if (zoe is null || zoe.Anims.All(a => a.Generic != 0)) return $"WARNING: Zoe in bed: no entity {ZoeEntity} with a standing animation -- not made";
        var (asleep, sitUp, body) = ZoeSources(gameDirectory);
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(30), 2, allowStatic: true).Header;
        var made = new List<string>();
        foreach (var (generic, name, build) in new (int, string, Func<byte[]>)[]
                 {
                     (ZoeAsleep, "asleep", () => asleep),
                     (ZoeLieDown, "lying down, her half drawn up by hand", () => LieDownAnim(SitUpAnim(sitUp, body, header, null, false, Her))),
                 })
        {
            // (again on a second pass: made the same way from the game's own)
            if (zoe.Anims.Where(a => a.Generic == generic).Select(a => (int?)a.Anim).FirstOrDefault() is int had) { HqrWriter.ReplaceInFile(animPath, had, build()); made.Add($"{generic} {name} as ANIM.HQR {had} again"); continue; }
            var at = HqrArchive.CountEntries(animPath);
            File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(build())));
            table = RaceTrackJumpAnim.WithAnim(table, ZoeEntity, generic, at);
            made.Add($"{generic} {name} as ANIM.HQR {at}");
        }
        // (her body in bed: again on a second pass, made from her own)
        var bodyBytes = body;
        if (RaceTrackGuards.BodyOf(table, ZoeEntity, ZoeBedBody) is { } hadBody) { HqrWriter.ReplaceInFile(bodyPath, hadBody, bodyBytes); made.Add($"her body in bed {ZoeBedBody} as BODY.HQR {hadBody} again"); }
        else
        {
            var entry = HqrArchive.CountEntries(bodyPath);
            HqrWriter.AppendToFile(bodyPath, bodyBytes);
            table = RaceTrackBaldinoCar.WithBodyLike(table, ZoeEntity, ZoeBedBody, entry, 0);
            made.Add($"her body in bed {ZoeBedBody} as BODY.HQR {entry}");
        }
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return $"Zoe in bed, entity {ZoeEntity} (bodies {string.Join(" ", zoe.Bodies.Select(b => b.Generic))}): {string.Join(", ", made)}";
    }

    // The race file's lines for the couple's duvet (RACEMOD.CPP pull=, pull_stage=, pull_anim=, cover=, cover_by=): each half's stages
    // as the whole duvet's, its own variable and its sleeper's animations -- his hands' two, hers lying down -- and in each scene with
    // the bed Zoe's half first, then his: the bed's far side before its near, as the engine draws them. None for a build without them
    private static string CoupleKeys(string gameDirectory)
    {
        int his = HisEntity(gameDirectory, true), her = HerEntity(gameDirectory, true);
        if (his < 0 || her < 0) return "";
        var text = new System.Text.StringBuilder();
        static int Units(float degrees) => (int)MathF.Round(degrees * 4096 / 360);
        static string Rel(float[] a) => $"{Units(a[0])} {Units(a[1] - a[0])} {Units(a[2] - a[1])}";
        static string Phases(float[] phases) => string.Join(" ", phases.Select(p => (int)MathF.Round(p * 100)));
        foreach (var entity in new[] { her, his })
            foreach (var st in StageList) text.Append($"pull_stage={entity} {st.Generic} {(st.ArmsOver ? 1 : 0)} {Rel(st.From)} {Rel(st.To)}\n");
        text.Append($"pull_anim={his} {BedSitUp} {Phases(SitUpPhases)}\n");
        text.Append($"pull_anim={his} {BedLieDown} {Phases(LieDownPhases)}\n");
        text.Append($"pull_anim={her} {ZoeLieDown} {Phases(LieDownPhases)}\n");
        foreach (var scene in Scenes)
        {
            text.Append($"pull={scene} {her} {ZoeDuvetVar} {FoldMs} {FoldAxis} {ZoeArmBones} {Made}\n");
            text.Append($"pull={scene} {his} {DuvetVar} {FoldMs} {FoldAxis} {ArmBones} {Made}\n");
            text.Append($"cover_by={scene} {her} {Generic} {ZoeEntity} {BedX0} {BedZ0} {BedX1} {BedZ1} {ZoeAsleep} {ZoeLieDown}\n");
            text.Append($"cover={scene} {his} {Generic} {BedX0} {BedZ0} {BedX1} {BedZ1} {HisBedAnims}\n");
        }
        return text.ToString();
    }

    // Whether the build has the couple's duvet: both halves, and Zoe's animations in the bed
    public static bool CoupleReady(string gameDirectory)
    {
        if (HisEntity(gameDirectory, true) < 0 || HerEntity(gameDirectory, true) < 0) return false;
        var ress = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(ress)) return false;
        var zoe = Lba2EntityTable.Parse(HqrArchive.Open(ress).Read(44)).Entities.FirstOrDefault(e => e.Id == ZoeEntity);
        return zoe is not null && zoe.Anims.Any(a => a.Generic == ZoeAsleep) && zoe.Anims.Any(a => a.Generic == ZoeLieDown);
    }

    // The couple's halves: their entities (-1: not in this build -- `lookOnly`, nothing made)
    public static int HisEntity(string gameDirectory, bool lookOnly = false) => CitadelProps.InstallOwn(gameDirectory, HisWhat, OwnOf(HisSide), lookOnly).Entity;
    public static int HerEntity(string gameDirectory, bool lookOnly = false) => CitadelProps.InstallOwn(gameDirectory, HerWhat, OwnOf(HerSide), lookOnly).Entity;
}

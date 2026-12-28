using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;
using PalaceParts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen and Zoe in the bed together (the user, 2026-12-16: "We previously discussed other duvet variations, now we have the duvet
// looking good for Twinsen we shoudl do the other variants" -- those of 2026-12-11: the night in the night house three ways -- Zoe in
// bed already when he comes home on his own and sober, and he joins her; home together, he goes to bed and she joins him; and so after
// she has spanked him and sent him to bed). The bed is a double one: he lies where he always does (Bed), and she on its side by the
// bedside table and its candle, east of him (ZoeBed) -- the user, 2026-12-19: "When Twinsne comes home and Zoe is supposed to be
// already in bed, she's very close to the left side of the bed which is normally where Twinsen sleeps, she also stood up to talk to
// him, let's have Zoe sleep on the side of the bed with the candle and extinguish it herself". (Until then she lay in a strip west of
// him, a third narrower than she is, half off the duvet; east of him the mattress has room for her.)
//   - The duvet over the two of them: one quilt, drawn as two props -- his side of it and hers, meeting along one of its seams
//     (SeamLine, the eighth of its ten lines across), each drawn after its own sleeper -- its top the whole duvet's over him west of
//     his east hand, laid over the two of them from there (CoupleOver). Whoever gets up turns back their own upper corner, and draws
//     it up again lying down: HouseDuvet.Corner.cs.
//   - Zoe in the bed: lying asleep (ZoeAsleep), lying down from sitting, drawing her half up by hand (ZoeLieDown), and sitting up,
//     throwing it back (ZoeSitUp: to put the candle out) -- his own (ANIM.HQR 33, and sitting up, 34, as his hands' are made:
//     HouseDuvet.Hands.cs) on her bones (ForZoe), her hands folded on her middle as she lies (her half is narrower than the whole: lying
//     with her arms at her sides, as he does, her hands would come out of it).
// The engine draws the bed's sleepers and covers from the far side to the near (RACEMOD.CPP cover_by=): Twinsen, his half, Zoe, her half
// -- the camera looks from the east.
internal static partial class HouseDuvet
{
    private const string HisWhat = "Twinsen's side of the couple's duvet", HerWhat = "Zoe's side of the couple's duvet";
    // the line across the seam is on (AcrossX's: the eighth seam, x 6,197 -- his body lies west of it, to x 6,145)
    internal const int SeamLine = 21;
    // how far out a seam side rolls, of a side's roll's
    private const float SeamOut = 0.15f;
    // the game variable of her half: 0 over her (or the bed made), 1 turned back (his is DuvetVar)
    public const int ZoeDuvetVar = 366;
    // her entity, her bed animations (her entity's generic numbers) and where she lies: half-way between his east side (HisEastSide: his
    // arm, lying) and the mattress's (as the duvet has it, under its overhang), his height and his z -- lying, she is 340 across, her
    // place in the middle of it
    public const int ZoeEntity = CitadelSpanking.ZoeEntity, ZoeAsleep = 102, ZoeLieDown = 103, ZoeSitUp = 104;
    private const float HisEastSide = 6145;
    public static (int X, int Y, int Z) ZoeBed => ((int)MathF.Round((HisEastSide + Place.X + EastEdge - EastOver) / 2), Bed.Y, Bed.Z);
    // her body's bones drawn again over her half while her hands hold it (RACEMOD.CPP pull='s groups): her arms and her hands -- and
    // her chest, her head and her hair (bones 13 to 18: her hair's, and those with no polygons): sat up and bowed over her knees to
    // take the edge, they are over her half's foot end, shaped over her legs (HerSide), not behind it
    public const int ZoeArmBones = 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 21 | 1 << 22 | 1 << Chest | 1 << ZoeHead | 0x3F << 13;

    // A duvet's shape: its lines across from From to To (its bed's), the top's heights over the sleeper (Over) and with the bed made
    // (Flat), which of its sides is a seam with the other half, and its bed (On: none, the house's -- Home). LegsUnder: its foot end
    // keeps its shape over its sleeper's legs all the way back (see HerSide). Laid: left thrown back, its sleeper up (RestOf)
    internal sealed record Shape(string What, int From, int To, float[][] Over, float[][] Flat, bool SeamWest, bool SeamEast, DuvetBed? On = null, bool LegsUnder = false, bool Laid = false)
    {
        public DuvetBed Bed => On ?? Home;
        public short[] Box => Bed.BoxOf(From, To);
    }
    internal static Shape Whole => new(What, 0, AcrossX.Length - 1, Over, Flat, false, false);
    internal static Shape HisSide => new(HisWhat, 0, SeamLine, Couple, Flat, false, true);
    internal static Shape HerSide => new(HerWhat, SeamLine, AcrossX.Length - 1, Couple, Flat, true, false, LegsUnder: true);
    // (the top over the two of them: Over's lines to his east hand -- where his hands take the edge -- CoupleOver's from there)
    private static float[][] Couple => Over.Select((row, j) => row.Select((v, i) => i >= CoupleFrom ? Lowered(i, i >= SeamLine && j < HemCap.Length ? MathF.Min(CoupleOver[j][i - CoupleFrom], HemCap[j]) : CoupleOver[j][i - CoupleFrom]) : v).ToArray()).ToArray();
    // (her half lower than laid over her: of each height over the quilt's own thickness, this much kept -- the user, 2026-12-20: "lower
    // her half of the duvet slightly so it falls off her shoulders as she stretches for the candle". Lines SeamLine + 1 on, the seam's
    // own as high as his half has it there and the east edge's as it hangs over the rail; laid over her dress's skirt, her half was a
    // mound that hid her leaning over from the room's camera. What of her is over it now is drawn under it: RACEMOD.CPP cover_by=)
    private static readonly float[] HerKept = { 0.88f, 0.8f, 0.8f, 0.8f, 0.8f };
    private static float Lowered(int i, float v) => i > SeamLine && i - SeamLine - 1 < HerKept.Length ? Base + HerKept[i - SeamLine - 1] * (v - Base) : v;
    // (over her chest, by its head edge, no higher than this -- the hem, its fold's row, the first tufts' -- her folded hands under it
    // drawn under it as all of her is (RACEMOD.CPP cover_by=): her face over it from the room's camera, not behind it)
    private static readonly float[] HemCap = { 205, 225, 245, 245 };

    // A shape's bodies: its stages, then the bed made
    internal static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> OwnOf(Shape shape) =>
        StageList.Select(st => (st.Generic, st.Generic == Generic ? shape.What : $"{shape.What}, drawn back {st.Generic - Generic} of {Stages}", (Func<byte[], Body>)(h => Build(h, shape, st)), (short[]?)shape.Box))
            .Append((Made, $"{shape.What}, the bed made", h => Build(h, shape with { Over = shape.Flat }, StageList[0] with { Generic = Made }), shape.Box));

    // The top over the two of them, its lines CoupleFrom to the east edge (see Over): laid over the two of them asleep, lain down, by
    // duvetpreview's `couple fit` -- the lines to his east hand kept as Over has them (his hands take the edge at x 642 of the duvet's:
    // his animations, made for the whole duvet, take his half's), the east edge free to rise over her side (her dress is as wide as
    // her half, as high at its sides as in its middle). His half is lines 0 to SeamLine of it, hers from SeamLine: where the halves
    // meet, both as high
    internal const int CoupleFrom = 18;
    internal static readonly float[][] CoupleOver =
    {
        new float[] { 229, 237, 248, 261, 268, 285, 284, 257, 151, 90 },
        new float[] { 231, Base, Base, 266, Base, Base, 304, Base, Base, 92 },
        new float[] { Base, 236, 262, Base, 286, 315, Base, 262, 166, Base },
        new float[] { Base, 242, 269, Base, 295, 325, Base, 253, 189, Base },
        new float[] { 234, Base, Base, 301, Base, Base, 331, Base, Base, 100 },
        new float[] { Base, 247, 278, Base, 305, 325, Base, 257, 190, Base },
        new float[] { Base, 253, 284, Base, 319, 332, Base, 258, 193, Base },
        new float[] { 246, Base, Base, 320, Base, Base, 321, Base, Base, 104 },
        new float[] { Base, 258, 286, Base, 327, 310, Base, 253, 194, Base },
        new float[] { Base, 258, 284, Base, 305, 304, Base, 253, 195, Base },
        new float[] { 252, Base, Base, 302, Base, Base, 298, Base, Base, 110 },
        new float[] { Base, 257, 273, Base, 303, 291, Base, 244, 210, Base },
        new float[] { Base, 251, 266, Base, 282, 287, Base, 252, 209, Base },
        new float[] { 247, Base, Base, 277, Base, Base, 285, Base, Base, 132 },
        new float[] { Base, 247, 259, Base, 280, 275, Base, 246, 208, Base },
        new float[] { Base, 240, 253, Base, 268, 283, Base, 249, 206, Base },
        new float[] { 236, Base, Base, 263, Base, Base, 305, Base, Base, 124 },
        new float[] { Base, 237, 248, Base, 265, 279, Base, 246, 203, Base },
        new float[] { Base, 234, 246, Base, 262, 264, Base, 247, 192, Base },
        new float[] { 254, Base, Base, 246, Base, Base, 260, Base, Base, 109 },
        new float[] { Base, 232, 233, Base, 223, 221, Base, 195, 157, Base },
        new float[] { Base, 241, 218, Base, 205, 182, Base, 156, 138, Base },
        new float[] { 238, Base, Base, 203, Base, Base, 151, Base, Base, 83 },
        new float[] { Base, 201, 191, Base, 166, 147, Base, 126, 109, Base },
        new float[] { Base, 163, 153, Base, 146, 127, Base, 106, 101, Base },
        new float[] { 109, Base, Base, 99, Base, Base, 79, Base, Base, 71 },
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
    // (her everyday colours, BODY.HQR 26: her dress, her shoes, her skin -- Citadel/BathroomPeek's)
    private const int DayDress = 64, DayShoes = 128, BareSkin = 32;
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
        // (her dress a plain white nightie, her shoes off -- the user, 2026-12-20: "let's also model a version of Zoe in pyjamas, let's have
        // her in a plain white nightie": the hotel pyjamas' white, the greys' ramp low that the light takes up to white; her feet her skin.
        // Its bits on her head -- her hair's band -- as they are)
        var boneOf = new int[world.Length];
        for (var b = 0; b < body.Bones.Count; b++)
            for (var i = body.Bones[b].Start; i < body.Bones[b].Start + body.Bones[b].Count; i++) boneOf[i] = b;
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            if (f.Colour == DayDress && boneOf[f.Points[0]] != ZoeHead) body.Faces[i] = f with { Colour = CitadelPyjamas.HotelWhite, Texture = null };
            else if (f.Colour == DayShoes) body.Faces[i] = f with { Colour = BareSkin, Texture = null };
        }
        // her polygons keep their own types -- flat lit (1) as hers are, lit by their first point's normal (AFF_OBJ.CPP
        // ListLights[poly->Normale]) -- not all made smooth (4) by the body being lit
        body.Faces = body.Faces.Select(f => f with { Lba2Type = f.Material, FaceNormal = f.Material == 1 ? f.Points[0] : f.FaceNormal }).ToList();
        return body.Write();
    }
    internal const int AsleepAnimEntry = 33;

    // ---- Zoe leaning over to the candle (the user, 2026-12-20: "She also shouldn't lift the duvet back to blow out the candle, instead
    // let's give her an animation where she leans over to blow it out"): from lying, her hands folded, up LeanUp of the way to sitting,
    // and bent over toward the bedside table at her side -- the bed's east, her body's +x: of her chest's two turns that aren't the
    // sitting up's, either way, the one that brings her head furthest that way, LeanBend of it, her head LeanHead more. Her arms folded
    // as they lie. ZoeLeanOver ends leant over and holds it, ZoeLeanBack is the way back down. Her half slips off her shoulders as she
    // comes up (the user, 2026-12-20: "so it falls off her shoulders as she stretches for the candle"): its head edge turned back
    // LeanSlip stages of the way it is thrown back (pull_anim=: a phase a keyframe), and up over them again as she lies back
    public const int ZoeLeanOver = 105, ZoeLeanBack = 106;
    private const float LeanSlip = 2;
    internal static float[] LeanOverPhases => new[] { 0, LeanSlip / 2, LeanSlip, LeanSlip };
    internal static float[] LeanBackPhases => new[] { LeanSlip, LeanSlip / 2, 0, 0 };
    // (0.4 of the way up and 420 over, 2026-12-20's first: her head only dipped toward the candle, under her half's hem from the room's
    // camera; 0.65 and 340, the second: her head 134 up and 173 over, still behind the mound of her half; all the way up, the third:
    // 186 up, 152 over -- sat up, her half's mound before her still hides her from the room's camera. So over to the side: her head out
    // toward the table, 133 up and 247 over)
    private const float LeanUp = 1f;
    private const int LeanBend = 150, LeanHead = 260;
    // (the last lean made: how far her head came up and toward the candle, for the build's log)
    internal static string LeanReport = "";
    private static readonly int[] LeanOverMs = { 300, 450, 450, 900 }, LeanBackMs = { 300, 450, 450, 600 };
    internal static (byte[] Over, byte[] Back) LeanAnims(byte[] asleep, byte[] sitUp, byte[] herBody)
    {
        short[] lying = Record(asleep, 0), sitting = Record(sitUp, Sitting);
        var parts = PalaceParts.Read(herBody);
        var rest = parts.World();
        var starts = new int[parts.Bones.Count];
        for (var k = 1; k < starts.Length; k++) starts[k] = starts[k - 1] + parts.Bones[k - 1].Count;
        float HeadEast(short[] r)
        {
            var posed = CitadelHoverboard.Pose(parts, rest, OneFrame(r), 0);
            return Enumerable.Range(starts[ZoeHead], parts.Bones[ZoeHead].Count).Average(i => posed[i].X);
        }
        short[] Leaning(int turn, int sign)
        {
            var q = Between(lying, sitting, LeanUp);
            foreach (var arm in ZoeArms) foreach (var bone in arm) Array.Copy(lying, bone * 4, q, bone * 4, 4);
            foreach (var bone in ZoeHands) Array.Copy(lying, bone * 4, q, bone * 4, 4);
            q[Chest * 4 + turn] = (short)((q[Chest * 4 + turn] + sign * LeanBend) & 0xFFF);
            q[ZoeHead * 4 + turn] = (short)((q[ZoeHead * 4 + turn] + sign * LeanHead) & 0xFFF);
            return q;
        }
        var lean = new[] { (2, 1), (2, -1), (3, 1), (3, -1) }.Select(t => Leaning(t.Item1, t.Item2)).OrderByDescending(HeadEast).First();
        float HeadUp(short[] r)
        {
            var posed = CitadelHoverboard.Pose(parts, rest, OneFrame(r), 0);
            return Enumerable.Range(starts[ZoeHead], parts.Bones[ZoeHead].Count).Average(i => posed[i].Y);
        }
        LeanReport = $"her head {HeadUp(lean) - HeadUp(lying):0} up and {HeadEast(lean) - HeadEast(lying):0} toward the candle";
        var half = Between(lying, lean, 0.5f);
        return (Keyed(new[] { lying, half, lean, lean }, LeanOverMs), Keyed(new[] { lean, half, lying, lying }, LeanBackMs));
    }
    // keyframes' records into an animation: each its time, held at its last
    private static byte[] Keyed(short[][] records, int[] ms)
    {
        int bones = records[0].Length / 4, size = 8 + bones * 8;
        var o = new byte[8 + records.Length * size];
        BinaryPrimitives.WriteUInt16LittleEndian(o, (ushort)records.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(2), (ushort)bones);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(4), (ushort)(records.Length - 1));
        for (var f = 0; f < records.Length; f++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(8 + f * size), (ushort)ms[f]);
            for (var k = 0; k < records[f].Length; k++) BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + f * size + 8 + k * 2), records[f][k]);
        }
        return o;
    }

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
                     (ZoeLieDown, "lying down, her corner drawn up by hand", () => LieDownAnim(CornerAnim(sitUp, body, header, true, false, true))),
                     (ZoeSitUp, "sitting up, her corner turned back by hand", () => CornerAnim(sitUp, body, header, true, true, true)),
                     (ZoeLeanOver, "leaning over to the candle", () => { var over = LeanAnims(asleep, sitUp, body).Over; made.Add(LeanReport); return over; }),
                     (ZoeLeanBack, "lying back from the candle", () => LeanAnims(asleep, sitUp, body).Back),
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

    // The race file's lines for the couple's duvet (RACEMOD.CPP pull=, pull_stage=, pull_anim=, pull_rest=, pull_made=, pull_in=, cover=,
    // cover_by=): each side's stages -- a body each, its three bones' turns about the pivot's upright (CornerTurns) -- its own variable
    // and its sleeper's animations: his three with the corner (and the whole duvet's two, should a scene play them), hers lying down,
    // sitting up and leaning over to the candle; his side's bodies with her lying beside him (InAdd further on), hers out of the bed
    // by the stage his is at; and in each scene with the bed his side first, then Zoe's: the bed's far side before its near, as the
    // engine draws them. Hers drawn over her while she lies east of the bed's cells too (the mattress is drawn further east than its
    // cells: HouseDuvet's Aside) -- to the duvet's own east edge. None for a build without them
    private static string CoupleKeys(string gameDirectory)
    {
        int his = HisEntity(gameDirectory, true), her = HerEntity(gameDirectory, true);
        if (his < 0 || her < 0) return "";
        var text = new System.Text.StringBuilder();
        static string Phases(float[] phases) => string.Join(" ", phases.Select(p => (int)MathF.Round(p * 100)));
        foreach (var entity in new[] { her, his })
            for (var k = 0; k < Stages; k++)
                text.Append($"pull_stage={entity} {Generic + k} {(CornerOver(k) ? 1 : 0)} 0 0 0 {string.Join(" ", CornerTurns(entity == her, k))}\n");
        text.Append($"pull_anim={his} {CornerSitUp} {Phases(SitUpPhases)}\n");
        text.Append($"pull_anim={his} {CornerLieDown} {Phases(LieDownPhases)}\n");
        text.Append($"pull_anim={his} {CornerLieDownBeside} {Phases(LieDownPhases)}\n");
        text.Append($"pull_anim={his} {BedSitUp} {Phases(SitUpPhases)}\n");
        text.Append($"pull_anim={his} {BedLieDown} {Phases(LieDownPhases)}\n");
        text.Append($"pull_anim={her} {ZoeLieDown} {Phases(LieDownPhases)}\n");
        text.Append($"pull_anim={her} {ZoeSitUp} {Phases(SitUpPhases)}\n");
        text.Append($"pull_anim={her} {ZoeLeanOver} {Phases(LeanOverPhases)}\n");
        text.Append($"pull_anim={her} {ZoeLeanBack} {Phases(LeanBackPhases)}\n");
        text.Append($"pull_rest={his} -1 {Rest}\n");
        text.Append($"pull_rest={her} {his} {string.Join(" ", HerRestBy)}\n");
        text.Append($"pull_made={her} {his} {string.Join(" ", HerMadeBy)}\n");
        text.Append($"pull_in={his} {her} {InAdd}\n");
        var herEast = (int)MathF.Ceiling(Place.X + EastEdge);
        foreach (var scene in Scenes)
        {
            text.Append($"pull={scene} {his} {DuvetVar} {FoldMs} {CornerAxis} {HisOverBones} {Made}\n");
            text.Append($"pull={scene} {her} {ZoeDuvetVar} {FoldMs} {CornerAxis} {ZoeArmBones} {Made}\n");
            text.Append($"cover={scene} {his} {Generic} {BedX0} {BedZ0} {BedX1} {BedZ1} {HisBedAnims} {CornerSitUp} {CornerLieDown} {CornerLieDownBeside}\n");
            text.Append($"cover_by={scene} {her} {Generic} {ZoeEntity} {BedX0} {BedZ0} {herEast} {BedZ1} {ZoeAsleep} {ZoeLieDown} {ZoeSitUp} {ZoeLeanOver} {ZoeLeanBack}\n");
        }
        return text.ToString();
    }
    // (a stage in which its sleeper is over their side of the duvet, not under it -- sat up far enough: their arms, chest and head are
    // drawn again over it. RACEMOD.CPP pull_stage='s <arms over>)
    private static bool CornerOver(int stage) => CornerSat((stage + 0.5f) / Stages) > 0.3f;
    // (his: his arms, his chest and all that hangs from it -- his head, his hair -- BODY.HQR 0's bones 3 to 7 and 14 on)
    public const int HisOverBones = ArmBones | 1 << Chest | 1 << Head | 1 << 15 | 1 << 16 | 1 << 17 | 1 << 18;

    // Whether the build has the couple's duvet: both halves, and Zoe's animations in the bed
    public static bool CoupleReady(string gameDirectory)
    {
        if (HisEntity(gameDirectory, true) < 0 || HerEntity(gameDirectory, true) < 0) return false;
        var ress = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(ress)) return false;
        var zoe = Lba2EntityTable.Parse(HqrArchive.Open(ress).Read(44)).Entities.FirstOrDefault(e => e.Id == ZoeEntity);
        return zoe is not null && zoe.Anims.Any(a => a.Generic == ZoeAsleep) && zoe.Anims.Any(a => a.Generic == ZoeLieDown) && zoe.Anims.Any(a => a.Generic == ZoeSitUp)
            && zoe.Anims.Any(a => a.Generic == ZoeLeanOver) && zoe.Anims.Any(a => a.Generic == ZoeLeanBack);
    }

    // The couple's halves: their entities (-1: not in this build -- `lookOnly`, nothing made)
    public static int HisEntity(string gameDirectory, bool lookOnly = false) => CitadelProps.InstallOwn(gameDirectory, HisWhat, CornerOwn(false), lookOnly).Entity;
    public static int HerEntity(string gameDirectory, bool lookOnly = false) => CitadelProps.InstallOwn(gameDirectory, HerWhat, CornerOwn(true), lookOnly).Entity;
}

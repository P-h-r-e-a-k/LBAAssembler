using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Rick on his day off (the user, 2026-11-30: "Rick in a hawaiian shirt and shorts on the lounger by the pool" -- the Imperial Hotel's, scene 81,
// in chapter 5; RaceTrackStory.Eggs.Otringal: RickPoolScore): the game's Rick -- the Boss of the Lower City's bar, entity 302 (scene 137's
// actor 7, in his office; his white dinner jacket, Casablanca's) -- in a body of his own (Build: his shape kept, point for point):
//   - his jacket a short-sleeved Hawaiian shirt: a turquoise ground, its polygons scattered with the flowers' scarlet, orange and yellow and
//     the leaves' green, his tie gone for an open neck;
//   - his trousers Bermuda shorts: the jacket's skirt below his belt a sand-coloured cloth down to his knees, his shins and forearms bare.
// And his sitting on the lounger, leant back in it, as Lyra sat there before him (Temple.TempleMarshal.Sit): Sit, SitTalk (his head up to
// whoever talks to him), SitScore (a hand up with the score for Twinsen's dive). The entity's body Hawaiian and its animations Sit, SitTalk
// and SitScore (Install, at a story build's end). ScriptRoundTrip rickpreview pictures him (before.png, after.png, each key of the three).
internal static class OtringalRick
{
    public const int Entity = 302, Retail = 425;
    // (the entity's numbers: its own are body 0 and animations 0-28)
    public const int Hawaiian = 1;
    public const int Sit = 665, SitTalk = 666, SitScore = 667;

    // his bones (BODY.HQR 425: 21 bones, 195 points): the hips (the trousers' top, from the belt down to the crotch), the waist and the chest
    // (his jacket), the neck and head; the arms (upper arm, forearm, hand -- the right on +x); the legs (the knee's bone under the hips, the
    // shin's at the ankle, the foot)
    internal const int Hips = 2, Waist = 3, Chest = 4, Neck = 5, Head = 6, RUpper = 7, RFore = 8, RHand = 9, LUpper = 10, LFore = 11, LHand = 12,
        RThigh = 13, RShin = 14, RFoot = 15, LThigh = 16, LShin = 17, LFoot = 18;

    // his standing (the entity's animation 0)
    public const int StandAnim = 1882;

    // his colours as the game has them: the white dinner jacket (the rose greys' 7, lit up to their end), its black lapels, cuffs and his
    // trousers (the rose greys' darkest, drawn flat), his tie's red, his skin
    private const int Jacket = 231, Black = 224, Tie = 66, Skin = 32;
    // The print's colours (the interior palette's ramps -- RESS.HQR 42, the hotel's: a polygon's colour is its ramp's start for the light,
    // which climbs it a step at a time up to 9.4 x the point's light scale; the shirt's points take 0.8 of it, as the jacket's did, so up to
    // seven steps -- each base no higher than the ramp's 8): the ground the sea blues' turquoise (10), the hibiscus the reds' scarlet (4),
    // the orange-reds' orange (5), the golds' yellow (6), the leaves the greens' (8)
    internal const int Ground = 10 * 16 + 7, Scarlet = 4 * 16 + 6, Orange = 5 * 16 + 7, Yellow = 6 * 16 + 8, Leaf = 8 * 16 + 5;
    // the shorts (sand: the golds' low end) and the light the shirt's and the shorts' points take; his bare shins' and forearms' (their
    // points took 3.1 for the black, drawn flat: as skin they'd run past the skin ramp's end -- 1.2, his hands')
    internal const int Shorts = 6 * 16 + 5;
    private const float ClothLight = 0.8f, SkinLight = 1.2f, AnkleLight = 1.6f;
    // (the print's motifs, and how often each is drawn: the ground the most)
    private static readonly (int Colour, int Weight)[] Motifs = { (Ground, 5), (Scarlet, 3), (Yellow, 3), (Orange, 2), (Leaf, 1) };
    // (his gold buttons, his cufflinks and his lapel's carnation -- spheres -- left off; his cigar kept)
    private const int Buttons = 106, Carnation = 71;

    // His body in the Hawaiian shirt and shorts (from the game's, `body`: its shape kept point for point, only colours changed and a few
    // spheres left off):
    //   - the shirt: his jacket above his hips' pivot (the shirt worn loose over the shorts' waist), its lapels the shirt's open collar, its
    //     sleeves down to his elbows; each polygon a patch of the print -- the motifs drawn in turn (the ground the most), a flower never
    //     beside another (a leaf may be), a leaf never beside a leaf, the ground taken no more once three of its own are round it;
    //   - his tie gone: the open neck his skin;
    //   - the shorts: the jacket's skirt below his hips' pivot, down to its hem at his knees;
    //   - bare skin: his forearms below the sleeves and his shins (the trousers below the hem), his shoes kept.
    internal static Body Build(Body body)
    {
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        var hipY = world[body.Bones[Hips].Pivot].Y;
        var elbowY = Math.Max(world[body.Bones[RFore].Pivot].Y, world[body.Bones[LFore].Pivot].Y);
        var skinMaterial = body.Faces.FirstOrDefault(f => f.Colour == Skin && BoneOf(f.Points[0]) == Head)?.Material ?? -1;
        var shirt = new List<int>();
        var scale = body.LightScale ?? Enumerable.Repeat(1f, body.Vertices.Count).ToArray();
        void Light(Face f, float s) { foreach (var p in f.Points) scale[p] = s; }
        for (var i = 0; i < body.Faces.Count; i++)
        {
            var f = body.Faces[i];
            var bone = BoneOf(f.Points[0]);
            var arm = bone is RUpper or RFore or LUpper or LFore;
            var leg = bone is RThigh or RShin or LThigh or LShin;
            if (leg && f.Colour == Black)
            {
                body.Faces[i] = f with { Colour = Skin, Material = skinMaterial };
                Light(f, SkinLight);
            }
            else if (f.Colour == Tie)
                body.Faces[i] = f with { Colour = Skin, Material = skinMaterial };
            else if (arm && f.Colour is Jacket or Black && f.Points.Average(p => world[p].Y) < elbowY)
            {
                body.Faces[i] = f with { Colour = Skin, Material = skinMaterial };
                Light(f, SkinLight);
            }
            else if (f.Colour is Jacket or Black && !leg && f.Points.All(p => world[p].Y <= hipY + 1))
            {
                body.Faces[i] = f with { Colour = Shorts, Material = -1 };
                Light(f, ClothLight);
            }
            else if (f.Colour is Jacket or Black && !leg)
            {
                shirt.Add(i);
                Light(f, ClothLight);
            }
        }
        // (the shoes' ankles: the skin's ramp's end at most)
        foreach (var f in body.Faces.Where(f => f.Colour == Skin && BoneOf(f.Points[0]) is RShin or LShin))
            foreach (var p in f.Points) if (world[p].Y < 100) scale[p] = AnkleLight;
        // the print: each patch its motif, drawn in turn (the same every build), against its neighbours' (polygons with a side in common)
        var motif = new Dictionary<int, int>();
        bool Beside(Face a, Face b) => a.Points.Count(b.Points.Contains) >= 2;
        var draw = new Random(Entity);
        foreach (var i in shirt)
        {
            var round = motif.Where(m => Beside(body.Faces[i], body.Faces[m.Key])).Select(m => m.Value).ToList();
            var order = new List<int>();
            var left = Motifs.ToList();
            while (left.Count > 0)
            {
                var pick = draw.Next(left.Sum(m => m.Weight));
                var k = 0; while (pick >= left[k].Weight) pick -= left[k++].Weight;
                order.Add(left[k].Colour); left.RemoveAt(k);
            }
            motif[i] = order.FirstOrDefault(c => c == Ground ? round.Count(r => r == Ground) < 3
                : c == Leaf ? !round.Contains(Leaf) : !round.Any(r => r is not (Ground or Leaf)), Ground);
            body.Faces[i] = body.Faces[i] with { Colour = motif[i], Material = -1 };
        }
        body.LightScale = scale;
        body.Spheres.RemoveAll(s => s.Colour is Buttons or Carnation);
        return body;
    }

    // Into the game folder (at a story build's end, after every other body and animation: none moves): his Hawaiian body at BODY.HQR's end,
    // the entity's body Hawaiian (with his own body's collision box), and his three animations at ANIM.HQR's end, its animations Sit, SitTalk
    // and SitScore. Lines for the build's log.
    public static List<string> Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entity = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == Entity);
        if (entity is null || RaceTrackGuards.BodyOf(table, Entity, 0) != Retail || !entity.Anims.Any(a => a.Generic == 0 && a.Anim == StandAnim))
            return new() { $"WARNING: Rick by the pool: entity {Entity} isn't the game's Rick (BODY.HQR {Retail}, standing ANIM.HQR {StandAnim}) -- no Hawaiian shirt made" };
        if (entity.Bodies.Any(b => b.Generic == Hawaiian) || entity.Anims.Any(a => a.Generic is Sit or SitTalk or SitScore))
            return new() { $"Rick by the pool: entity {Entity}'s body {Hawaiian} and animations {Sit}-{SitScore} there already" };
        var body = Build(Body.Read(HqrArchive.Open(bodyPath).Read(Retail), 2));
        // (written lit: the points' normals and Gouraud polygons, as the game's own body has them -- read, a body isn't)
        body.Lit = true;
        var bytes = body.Write();
        var bodyIndex = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        table = RaceTrackBaldinoCar.WithBodyLike(table, Entity, Hawaiian, bodyIndex, 0);
        var anims = Anims(Body.Read(bytes, 2), HqrArchive.Open(animPath).Read(StandAnim));
        var animIndex = HqrArchive.CountEntries(animPath);
        var file = File.ReadAllBytes(animPath);
        foreach (var anim in anims) file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(anim.Write()));
        File.WriteAllBytes(animPath, file);
        var generics = new[] { Sit, SitTalk, SitScore };
        for (var k = 0; k < generics.Length; k++) table = RaceTrackJumpAnim.WithAnim(table, Entity, generics[k], animIndex + k);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return new() { $"Rick by the pool: his Hawaiian shirt and shorts BODY.HQR {bodyIndex} (entity {Entity}'s body {Hawaiian}, {body.Faces.Count} polygons); sitting, talking and scoring on the lounger ANIM.HQR {animIndex}-{animIndex + 2} (its animations {Sit}-{SitScore})" };
    }

    // ---- sitting on the lounger --------------------------------------------------------------------------------------------------------

    // (his body drawn this far under his actor's place -- bone 1 moved down, all of him hanging from it -- as Lyra's was, TempleMarshal.SitDrop:
    // his place over the lounger's bricks, not among them, or the game draws the seat's bricks again over his legs: GRILLE.CPP DrawOverBrick)
    public const int SitDrop = 700;
    // (leant back into the lounger's raised back: his hips' bone, all his body above them with it -- the jacket's skirt, his shorts, a
    // barrel from his belt to his knees, sits back in the sling)
    private const float Lean = 38 * MathF.PI / 180;
    private static Vector3 N(float x, float y, float z) => Vector3.Normalize(new Vector3(x, y, z));

    // A pose: where each bone points (the way from its pivot to its child's, in his body's frame: +z ahead, +x his right, +y up) -- the hips
    // leant back, his thighs (inside the barrel) down and ahead to the sling, his shins out of the shorts' hem and along the seat, toes up, his
    // neck brought forward again so he looks ahead, not at the sky, his forearms over his belly. `knee`: his right knee drawn up, the foot back
    // on the sling (0..1); `look`: his head up to whoever stands talking to him (0..1), `turn` round to his left (+) or right (-); `wave`: his
    // left hand up, a score held up (0..1) -- the hand on the lounger's open side, -x: his right, on +x, went up behind the potted plant by
    // the lounger's back, as the hotel's camera sees it
    private static Dictionary<int, Vector3> Pose(float knee = 0, float look = 0, float turn = 0, float wave = 0) => new()
    {
        [Hips] = new(0, MathF.Cos(Lean), -MathF.Sin(Lean)),
        [Neck] = N(turn * 0.35f, 0.92f, 0.32f + 0.28f * look),
        [RThigh] = Vector3.Lerp(N(0.2f, -0.75f, 0.65f), N(0.2f, -0.2f, 0.95f), knee), [RShin] = Vector3.Lerp(N(0.06f, -0.12f, 1), N(0.06f, -0.85f, 0.55f), knee),
        [LThigh] = N(-0.2f, -0.75f, 0.65f), [LShin] = N(-0.06f, -0.12f, 1),
        [RUpper] = N(0.35f, -0.85f, 0.35f), [RFore] = N(-0.65f, 0.15f, 0.75f),
        [LUpper] = Vector3.Lerp(N(-0.35f, -0.85f, 0.35f), N(-0.45f, 0.85f, 0.25f), wave), [LFore] = Vector3.Lerp(N(0.65f, 0.15f, 0.75f), N(-0.05f, 1, 0.15f), wave),
    };

    // His three animations on the lounger, for `body` (his own, as the Hawaiian one is: the same bones) from his standing's first frame (`stand`,
    // ANIM.HQR): Sit (a few seconds still, then his right knee drawn up and his head turned to the pool, a few seconds so, and back); SitTalk
    // (his head up to whoever talks to him, his left hand lifted as he speaks); SitScore (his left hand up with the score, held, and down).
    // The frames' times in milliseconds (the bike's, the poker players' are).
    internal static Anim[] Anims(Body body, byte[] stand)
    {
        var basis = Palace.PalaceTorturers.ReadFrames(stand, body.Bones.Count)[0].Bones;
        AnimFrame F(int ms, Dictionary<int, Vector3> pose) => Citadel.CitadelSpanking.Frame(body, ms, basis, pose, -SitDrop, -1);
        var sit = new Anim { Game = 2, LoopFrame = 0 };
        foreach (var (ms, pose) in new[] { (3600, Pose()), (900, Pose()), (2800, Pose(knee: 1, turn: 0.6f)), (900, Pose(knee: 1, turn: 0.6f)) })
            sit.Frames.Add(F(ms, pose));
        var talk = new Anim { Game = 2, LoopFrame = 0 };
        foreach (var (ms, pose) in new[] { (400, Pose(look: 1)), (1400, Pose(look: 1, wave: 0.35f)), (700, Pose(look: 0.85f)) })
            talk.Frames.Add(F(ms, pose));
        var score = new Anim { Game = 2, LoopFrame = 0 };
        foreach (var (ms, pose) in new[] { (250, Pose(look: 0.4f)), (450, Pose(look: 0.4f, wave: 1)), (2200, Pose(look: 0.4f, wave: 1)), (450, Pose(look: 0.4f)) })
            score.Frames.Add(F(ms, pose));
        return new[] { sit, talk, score };
    }

    // Where he sits from, his own body's as the build makes it (the game folder's BODY.HQR and ANIM.HQR): sitting (Sit's first frame), the
    // lowest of his barrel (his hips' bone and what it carries above them, not his legs) under his actor's place, and his head's middle
    // (x, y, z from the place) -- RaceTrackStory.Eggs.Otringal puts him on the lounger by them, and his speech bubble at his head
    public static (int Bottom, int BackZ, (int X, int Y, int Z) Head) SitGeometry(string gameDirectory)
    {
        var body = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(Retail), 2);
        var sit = Anims(body, HqrArchive.Open(Path.Combine(gameDirectory, "ANIM.HQR")).Read(StandAnim))[0].Frames[0];
        var (points, _) = Palace.PalaceTorturers.Posed(body, Values(sit));
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        var barrel = Enumerable.Range(0, points.Length).Where(p => BoneOf(p) is Hips or Waist or Chest).ToList();
        var head = Enumerable.Range(body.Bones[Head].Start, body.Bones[Head].Count).Select(p => points[p]).ToList();
        var h = head.Aggregate(Vector3.Zero, (s, p) => s + p) / head.Count;
        return ((int)Math.Round(barrel.Min(p => points[p].Y)), (int)Math.Round(barrel.Min(p => points[p].Z)), ((int)Math.Round(h.X), (int)Math.Round(h.Y), (int)Math.Round(h.Z)));
    }
    // Where he sits (his actor's place, facing): the lounger Lyra sat on before him -- the game's second deck chair by the pool's east steps
    // (Citadel.CitadelProps.DeckChairs; its seat's sling DeckChairSeat over the deck, its raised back in the cell at z 10), across its middle,
    // facing +z down its length as she did; the bottom of his barrel (`bottom`, SitGeometry's) SeatSink into the sling, his hips' pivot --
    // over his place -- BackGap ahead of the raised back's front edge
    public const int SeatSink = 30, BackGap = 120;
    public static (int X, int Y, int Z, int Beta) SitAt(int bottom) => (Citadel.CitadelProps.DeckChairs[1].X,
        Citadel.CitadelProps.PoolDeck + Citadel.CitadelProps.DeckChairSeat - bottom - SeatSink, Citadel.CitadelProps.DeckChairBackZ + 512 + BackGap, 0);

    // (a frame's bones as Posed takes them: radians)
    internal static (int Type, double A, double B, double C)[] Values(AnimFrame frame) =>
        frame.Bones.Select(b => b.Type == 1 ? (1, (double)b.X, (double)b.Y, (double)b.Z) : (0, b.X * 2 * Math.PI, b.Y * 2 * Math.PI, b.Z * 2 * Math.PI)).ToArray();
}

using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Loko, Rick's bar's guitarist (the user, 2026-12-06: "we're going to swap out the guitarist in Rick's bar for the person in this video, which
// means we need to model him into LBA2 model format along with his guitar"). The game's guitarist -- entity 289, the heavy metal one all in
// black with his long tongue out (scene 136's actor 24; BODY.HQR 404) -- in a body of his own, made here on the game's guitarist's bones (all
// 27 of them, their pivots where his are, so every one of the entity's animations -- standing, walking, his tune's start, his playing, his
// flourish -- moves him as it moved the other):
//   - a slim young man, tan; a full mop of black curly hair, high on top, falling over his ears and past them to his jaw at his sides
//     and his nape at the back, his fringe across his forehead: the hair is locks, each a ridge that takes the light between two dark
//     hollows, swaying from side to side down its length as a curl does, the locks' ends at different heights and flicked out (the
//     user, 2026-12-10: "improve his hair" -- it was a smooth lumpy cap); thick dark eyebrows, dark eyes, a straight nose, the shadow
//     of a moustache, a dark line of a mouth (the video's headset left off: the user, 2026-12-06);
//   - a black short-sleeved camp shirt, printed all over -- front, back and sleeves -- with pink flamingos, green palm fronds and broad
//     leaves and yellow sprigs and blades, each a shape of its own some 60-110 across, turned and mirrored at its place (the user,
//     2026-12-10: "more detailing of his shirt" -- it had a few small two-faced flecks); its collar open and lying flat, the lapels
//     showing the cloth's blue-grey reverse either side of a V of his chest, a placket with four buttons down the front. The print is
//     not laid on the shirt: the shirt's surface is CUT into the motifs, the collar, the lapels, the placket and the guitar's strap
//     (OtringalLoko.Cloth.cs), so no polygon lies over another for the engine's depth sort to draw in the wrong order; his forearms bare;
//   - dark blue jeans, dark shoes;
//   - his guitar a nylon-string classical's in the game's guitar's place (bone 26, so his left hand frets its neck and his right strums
//     over its body as the animations move them): a warm tan top with, on its upper bout by the neck, a cluster of round soundholes -- one
//     large, two small -- not a single rosette; dark brown sides, back and neck, a dark fretboard, six grey strings from a white saddle on
//     a dark bridge to a white nut, a slotted headstock; a brown leather strap (the user, 2026-12-10: brown, to be seen on the
//     printed shirt) from the front of his waist up over his left shoulder and down his back to the guitar's tail -- a band of the
//     shirt's own surface, raised a little, all but its last length from the shirt's hem to the guitar (all of it on him: the guitar
//     hangs where the animations put it, and a strap to its head stood out from him as a pole -- the coordinator, 2026-12-06).
// Some 1,600 points and 1,750 polygons (1,076 and 1,001 before the shirt and the hair): over the 1,100 the engine drew, so its limit
// is 2,000 now (AFF_OBJ.CPP MAX_NB_POINTS / MAX_NB_POLYS; Body.RacingLimit) -- an engine older than that must not be given him.
// The game's guitarist's long tongue's bones (20-24) and the point under his nose (19) are kept, inside his mouth, with nothing on them.
// His left is the body's +x (the hand on that side, 9, frets the neck in the playing animations), his front +z.
// ScriptRoundTrip lokopreview pictures him (before.png, after.png, his head, and posed in his animations' keys with his hands on the guitar).
internal static partial class OtringalLoko
{
    public const int Entity = 289, Retail = 404, StandAnim = 1795;

    // the game's guitarist's bones (BODY.HQR 404: 27 bones): the hips (bone 1 under them bobs), the waist, the chest, the neck, the head; his
    // left arm (upper arm, forearm, hand: +x -- the fretting hand) and his right (the strumming hand); his left leg (thigh, shin -- its pivot
    // the knee -- foot) and his right; the guitar's mount on his hips and the guitar
    internal const int Hips = 2, Waist = 3, Chest = 4, Neck = 5, Head = 6, FretUpper = 7, FretFore = 8, FretHand = 9, StrumUpper = 10,
        StrumFore = 11, StrumHand = 12, LeftThigh = 13, LeftShin = 14, LeftFoot = 15, RightThigh = 16, RightShin = 17, RightFoot = 18, Guitar = 26;
    // (19: a point under the game's guitarist's nose; 20-24: his tongue's chain -- here inside the mouth, with no polygons)
    private static readonly int[] Unused = { 19, 20, 21, 22, 23, 24 };
    private static readonly Vector3 Mouth = new(0, 1350, 70);

    // ---- his colours: the interior palette's (RESS.HQR 42, every interior's -- AMBIANCE.CPP ChoicePalette). A Gouraud polygon's colour is
    // the start of its run up a ramp: the light adds up to 9.4 x its points' light scale (Light, below) steps to it.
    // skin: the browns' 28 up into the skin tones (the two ramps run on into each other, 16-47): tan, lit to a light brown
    // (his mouth: a darker brown line, no redder than his skin)
    private const int Skin = 29, Stubble = 27, MouthLine = 25, Eye = 17;
    // (his eyebrows: the browns' darkest -- a colour of their own, their points the skin's too)
    private const int Brow = 16;
    // hair and eyebrows: black (the greys' darkest), a sheen where the light catches it
    private const int Hair = 48;
    // the strap and the collar's inside: black
    private const int Black = Hair;
    // the shirt: black, printed -- flamingo pink (the reds' pinks; a wing's end deeper), leaf greens (the greens', three of them), yellow
    // sprigs (the golds'); each motif takes a third of the light, three steps up its ramp. The cloth's reverse, seen on the lapels: a
    // blue grey. Its buttons: a pale grey
    private const int Shirt = Black, Pink = 76, PinkDeep = 74, Leaf = 135, LeafDark = 133, LeafLit = 137, Gold = 105;
    private const int Reverse = 180, ReverseDark = 177, Button = 58;
    // the guitar's strap: brown leather, a mid tan well lighter than the guitar's dark sides (the user, 2026-12-10: brown, to be seen
    // on the printed shirt), its edge darker
    private const int Leather = 24, LeatherDark = 21;
    // jeans (the blues'), shoes (the rose greys' darkest) on dark grey soles
    private const int Jeans = 195, Shoe = 225, Sole = 53;
    // the guitar: its top (the golds' -- a warm tan, lit to orange-gold), its sides, back and neck (the browns'), the fretboard, bridge
    // and headstock face (the browns' darkest), nut and saddle (the greys' whites), the strings a mid grey (white strips merged into a white plank over the neck at the game's scale), the soundholes (black, unlit)
    private const int Top = 103, Wood = 19, NeckWood = 20, Fretboard = 17, Bone = 60, Strings = 56, Hole = 49;

    // how much of the light each colour's points take (a point the polygons of several colours share takes the least of theirs: a dark
    // edge never lit up to grey by the skin beside it). Black has none of its own: what is black -- his hair, his shirt, the collar --
    // is lit by its points' own shares (CarMesh.Light as they are made): a lock's ridge takes the light and shines, the hollow beside it
    // stays dark
    private static readonly Dictionary<int, float> Light = new()
    {
        [Skin] = 0.95f, [Stubble] = 0.95f, [MouthLine] = 0.5f, [Eye] = 0.3f, [Brow] = 0.3f,
        [Pink] = 0.33f, [PinkDeep] = 0.33f, [Leaf] = 0.36f, [LeafDark] = 0.36f, [LeafLit] = 0.36f, [Gold] = 0.36f,
        [Reverse] = 0.55f, [ReverseDark] = 0.4f, [Button] = 0.3f, [Leather] = 0.45f, [LeatherDark] = 0.4f,
        [Jeans] = 0.6f, [Shoe] = 0.4f, [Sole] = 0.3f,
        [Top] = 0.45f, [Wood] = 0.6f, [NeckWood] = 0.6f, [Fretboard] = 0.3f, [Bone] = 0.2f, [Strings] = 0.3f, [Hole] = 0f,
    };

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static float Rad(float deg) => deg * MathF.PI / 180;
    // a superellipse's coordinate: sin or cos raised towards a squarer shape (power 2: a circle)
    private static float Sq(float t, float power) => MathF.Sign(t) * MathF.Pow(MathF.Abs(t), 2 / power);
    // a little noise, the same every build: -1..1 for a whole number
    private static float Noise(int k) { var h = (uint)k * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h % 2001) / 1000f - 1; }

    // (how many points each part of him took, the last build: the preview's)
    internal static readonly List<(string Part, int Points)> Parts = new();

    // Loko, on the game's guitarist's body `retail` (its bones and their pivots kept; nothing else of it)
    internal static Body Build(Body retail)
    {
        var rest = retail.World();
        var parents = retail.Bones.Select(b => b.Parent).ToArray();
        var m = new CarMesh("Loko", parents) { Limit = int.TryParse(Environment.GetEnvironmentVariable("LOKO_LIMIT"), out var limit) ? limit : Body.RacingLimit };
        Vector3 PivotOf(int b) => rest[retail.Bones[b].Pivot];
        // the bones' pivots, each a point of its parent where the game's guitarist's is (the unused ones in his mouth)
        var pivot = new Vector3[parents.Length];
        for (var b = 1; b < parents.Length; b++)
        {
            pivot[b] = Unused.Contains(b) ? Mouth + V(0, 0, 3 * (b - 19)) : PivotOf(b);
            m.Pivot(b, m.P(parents[b], pivot[b]));
        }
        foreach (var b in new[] { 19, 24 }) m.P(b, Mouth + V(0, 0, 20));
        var s = new Sculpt(m, pivot);
        Parts.Clear();
        foreach (var (name, make) in new (string, Action)[] { ("legs", s.Legs), ("shirt", s.Torso), ("arms", s.Arms), ("head", s.HeadAndHair), ("guitar", s.GuitarBody), ("strap", s.Strap) })
        {
            var before = m.Count;
            make();
            Parts.Add((name, m.Count - before));
        }
        var body = m.ToBody(retail.Header);
        // (each point's light: the least its polygons' colours take, and no more than its own share)
        var own = body.LightScale;
        var scale = Enumerable.Repeat(float.MaxValue, body.Vertices.Count).ToArray();
        foreach (var f in body.Faces)
            foreach (var p in f.Points) scale[p] = Math.Min(scale[p], f.Material == 0 ? 0 : Light.GetValueOrDefault(f.Colour, 1f));
        body.LightScale = scale.Select((v, i) => Math.Min(v == float.MaxValue ? 1f : v, own is null ? 1f : own[i])).ToArray();
        return body;
    }

    // Into the game folder (at a story build's end, after every other body: none moves): Loko at BODY.HQR's end and the guitarist's entity's
    // body 0 him -- wherever the game shows the guitarist (Rick's bar, its stage) it's Loko, his collision box the game's guitarist's.
    // Lines for the build's log.
    public static List<string> Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var entity = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == Entity);
        if (entity is null || !entity.Anims.Any(a => a.Generic == 0 && a.Anim == StandAnim))
            return new() { $"WARNING: Loko: entity {Entity} isn't the game's guitarist (standing ANIM.HQR {StandAnim}) -- the guitarist left as he is" };
        var now = RaceTrackGuards.BodyOf(table, Entity, 0);
        if (now != Retail)
            return now is int there && there > Retail && there < HqrArchive.CountEntries(bodyPath) && Body.Read(HqrArchive.Open(bodyPath).Read(there), 2).Bones.Count == 27
                ? new() { $"Loko: entity {Entity}'s body 0 is BODY.HQR {there} already" }
                : new() { $"WARNING: Loko: entity {Entity}'s body 0 isn't the game's guitarist's (BODY.HQR {Retail}) -- the guitarist left as he is" };
        var body = Build(Body.Read(HqrArchive.Open(bodyPath).Read(Retail), 2));
        var bodyIndex = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, body.Write());
        HqrWriter.ReplaceInFile(ressPath, 44, RaceTrackBaldinoCar.WithBody(table, Entity, 0, bodyIndex));
        return new() { $"Loko, Rick's bar's guitarist: BODY.HQR {bodyIndex} (entity {Entity}'s body 0, the game's guitarist's bones; {body.Vertices.Count} points, {body.Faces.Count} polygons)" };
    }

    // ---- the modelling -------------------------------------------------------------------------------------------------------------------

    private sealed class Sculpt(CarMesh m, Vector3[] pivot)
    {
        private Vector3 At(int h) => m.At(h);
        private Vector3 Mid(params int[] hs) => hs.Aggregate(Vector3.Zero, (s, h) => s + At(h)) / hs.Length;
        // a polygon facing away from `inside`, towards `towards`
        private void Out(int[] hs, int colour, Vector3 inside) => m.Out(hs, colour, inside);
        private void Facing(int[] hs, int colour, Vector3 normal, bool unlit = false) => m.In(hs, colour, Mid(hs) + normal * 100, unlit);
        // a ring of points round a line's point `c` across the line's way `d` (u: the ring's first way out from it)
        private int[] Round(int bone, Vector3 c, Vector3 d, float ru, float rv, int n, Vector3 u, float phase = 0.5f)
        {
            d = Vector3.Normalize(d);
            u = Vector3.Normalize(u - d * Vector3.Dot(u, d));
            var v = Vector3.Cross(d, u);
            return m.Loop(bone, c, u * ru, v * rv, n, phase);
        }
        // the skin between two rings, panel k in colour(k)
        private void Band(int[] a, int[] b, Func<int, int> colour, Vector3 inside) => m.Skin(a, b, colour, inside);
        private void Band(int[] a, int[] b, int colour, Vector3 inside) => m.Skin(a, b, _ => colour, inside);
        private static Vector3 Lerp(Vector3 a, Vector3 b, float y) => Vector3.Lerp(a, b, (y - a.Y) / (b.Y - a.Y));

        // ---- legs: jeans down to the shoes; the jeans' seat on the hips -----------------------------------------------------------------
        public void Legs()
        {
            // the seat (the hips' bone): from under the shirt to the crotch, closed between the legs
            const int n = 10;
            int[] Seat(float y, float a, float f, float b) => Enumerable.Range(0, n).Select(k =>
            {
                var t = Rad(k * 360f / n + 18);
                return m.P(Hips, V(a * Sq(MathF.Sin(t), 2.4f), y, (MathF.Cos(t) >= 0 ? f : b) * Sq(MathF.Cos(t), 2.4f) - 4));
            }).ToArray();
            var p0 = Seat(735, 116, 80, 84);
            var p1 = Seat(640, 124, 84, 94);
            var p2 = Seat(562, 116, 72, 86);
            Band(p0, p1, Jeans, V(0, 690, -4));
            Band(p1, p2, Jeans, V(0, 600, -4));
            m.Cap(p2, m.P(Hips, V(0, 536, -6)), Jeans, V(0, 600, -4));
            foreach (var side in new[] { 1, -1 })
            {
                int thigh = side > 0 ? LeftThigh : RightThigh, shin = thigh + 1, foot = thigh + 2;
                Vector3 hip = pivot[thigh], knee = pivot[shin], ankle = pivot[foot];
                var legs = new List<int[]>();
                foreach (var (bone, y, r) in new[] { (thigh, 650f, 64f), (thigh, 412f, 53f), (shin, 372f, 51f), (shin, 245f, 48f), (shin, 122f, 51f) })
                {
                    var c = y > knee.Y ? Lerp(hip, knee, y) : Lerp(knee, ankle, y);
                    // (a little wider across than front to back above the knee)
                    legs.Add(Round(bone, c + V(side * (y > 450 ? 4 : 0), 0, 0), V(0, 1, 0), r * (y > 450 ? 1.06f : 1), r, 8, V(1, 0, 0)));
                }
                for (var k = 0; k + 1 < legs.Count; k++) Band(legs[k], legs[k + 1], Jeans, (Mid(legs[k]) + Mid(legs[k + 1])) / 2);
                // the shoe: its sole's outline, the sole's top, the upper (low at the toe, high at the heel) and over it the instep, sloping
                // up into the jeans' hem to his ankle
                var x0 = ankle.X;
                var outline = new (float Z, float W)[] { (-52, 0), (-36, 34), (20, 40), (100, 44), (170, 34), (192, 0), (170, -34), (100, -44), (20, -40), (-36, -34) };
                int[] Outline(float y, float inset, Func<float, float> lift) => outline.Select(o =>
                    m.P(foot, V(x0 + side * 4 + o.W * (1 - inset), y + lift(o.Z), -14 + o.Z * (1 - inset * 0.6f)))).ToArray();
                var b0 = Outline(2, 0.04f, _ => 0);
                var b1 = Outline(26, 0, _ => 0);
                var b3 = Outline(66, 0.16f, z => z > 60 ? -6 - (z - 60) * 0.12f : z < -20 ? 30 : 10);
                var mid = V(x0, 50, 40);
                Band(b0, b1, Sole, mid);
                Band(b1, b3, Shoe, mid);
                m.Cap(b3, m.P(foot, V(x0 + side * 2, 150, -12)), Shoe, V(x0, 80, 0));
            }
        }

        // ---- the shirt: black, printed all over, open at the neck with a camp collar; the neck ---------------------------------------------
        // Its body's rings from the hem up to the neck's seam: height, half width, front, back, how square. Between them the cloth runs
        // straight; t is how far up it from the hem, u how far round a ring from his front's middle towards his left, by its length.
        private static readonly (float Y, float A, float F, float B, float Power)[] ShirtRings =
        {
            (672, 132, 100, 100, 2.6f), (810, 121, 92, 86, 2.6f), (946, 130, 97, 84, 2.6f), (1040, 142, 100, 84, 2.6f),
            (1122, 150, 96, 84, 2.6f), (1182, 160, 76, 74, 2.6f), (1207, 116, 68, 66, 2.4f), (1222, 64, 60, 56, 2.2f),
        };
        private float[] shirtT = [];
        private (float Y, float A, float F, float B, float Power) RingAt(float t)
        {
            var i = 0;
            while (i + 2 < ShirtRings.Length && t > shirtT[i + 1]) i++;
            var s = Math.Clamp((t - shirtT[i]) / (shirtT[i + 1] - shirtT[i]), 0, 1);
            var (a, b) = (ShirtRings[i], ShirtRings[i + 1]);
            return (a.Y + (b.Y - a.Y) * s, a.A + (b.A - a.A) * s, a.F + (b.F - a.F) * s, a.B + (b.B - a.B) * s, a.Power + (b.Power - a.Power) * s);
        }
        private static Vector3 OnRing((float Y, float A, float F, float B, float Power) r, float angle)
            => V(r.A * Sq(MathF.Sin(angle), r.Power), r.Y, (MathF.Cos(angle) >= 0 ? r.F : r.B) * Sq(MathF.Cos(angle), r.Power));
        // (a ring's length from his front's middle round to each of ArcSteps angles: u is a share of the whole -- a superellipse's own
        // angle runs away from its flat front, and a motif there would be pulled out of shape)
        private const int ArcSteps = 120;
        private readonly Dictionary<int, float[]> arcs = new();
        private float[] Arc(float t)
        {
            var key = (int)MathF.Round(t * 8);
            if (arcs.TryGetValue(key, out var have)) return have;
            var r = RingAt(key / 8f);
            var arc = new float[ArcSteps + 1];
            var last = OnRing(r, 0);
            for (var k = 1; k <= ArcSteps; k++)
            {
                var p = OnRing(r, k * MathF.Tau / ArcSteps);
                arc[k] = arc[k - 1] + Vector3.Distance(p, last);
                last = p;
            }
            return arcs[key] = arc;
        }
        private float AngleAt(float u, float t)
        {
            var arc = Arc(t);
            var target = (u - MathF.Floor(u)) * arc[ArcSteps];
            int lo = 0, hi = ArcSteps;
            while (hi - lo > 1) { var mid = (lo + hi) / 2; if (arc[mid] <= target) lo = mid; else hi = mid; }
            return (lo + (target - arc[lo]) / MathF.Max(1e-4f, arc[hi] - arc[lo])) * MathF.Tau / ArcSteps;
        }
        private float UOf(float angle, float t)
        {
            var arc = Arc(t);
            var k = Math.Clamp(angle / MathF.Tau * ArcSteps, 0, ArcSteps - 0.001f);
            var i = (int)k;
            return (arc[i] + (arc[i + 1] - arc[i]) * (k - i)) / arc[ArcSteps];
        }
        private (Vector3 P, int Bone) ShirtAt(float u, float t)
        {
            var r = RingAt(t);
            return (OnRing(r, AngleAt(u, t)), r.Y < 741 ? Hips : r.Y < 985 ? Waist : Chest);
        }
        private float TOfY(float y)
        {
            for (var i = 0; i + 1 < ShirtRings.Length; i++)
                if (y <= ShirtRings[i + 1].Y) return shirtT[i] + (shirtT[i + 1] - shirtT[i]) * Math.Clamp((y - ShirtRings[i].Y) / (ShirtRings[i + 1].Y - ShirtRings[i].Y), 0, 1);
            return shirtT[^1];
        }
        // where on the shirt a place seen from his front is (x to his left, its height), and one seen from his back
        private (float U, float T) Front(float x, float y)
        {
            var t = TOfY(y);
            var r = RingAt(t);
            var s = MathF.Asin(Math.Clamp(MathF.Pow(MathF.Abs(x) / r.A, r.Power / 2), 0, 1));
            return (UOf(x >= 0 ? s : MathF.Tau - s, t), t);
        }
        private (float U, float T) Back(float x, float y)
        {
            var t = TOfY(y);
            var r = RingAt(t);
            var s = MathF.Asin(Math.Clamp(MathF.Pow(MathF.Abs(x) / r.A, r.Power / 2), 0, 1));
            return (UOf(x >= 0 ? MathF.PI - s : MathF.PI + s, t), t);
        }
        // (the strap's end at the shirt's hem, for its last length to the guitar)
        private int[] strapEnd = [];

        public void Torso()
        {
            shirtT = new float[ShirtRings.Length];
            for (var i = 1; i < ShirtRings.Length; i++)
            {
                var (a, b) = (ShirtRings[i - 1], ShirtRings[i]);
                var across = (2 * MathF.Abs(b.A - a.A) + MathF.Abs(b.F - a.F) + MathF.Abs(b.B - a.B)) / 4;
                shirtT[i] = shirtT[i - 1] + MathF.Sqrt((b.Y - a.Y) * (b.Y - a.Y) + across * across);
            }
            var top = shirtT[^1];
            var cloth = new Cloth(m, ShirtAt, (_, t) => V(0, RingAt(t).Y, 0), top, 800, 0.45f);
            cloth.Add(0, 0); cloth.Add(0, top);
            // how far down the cloth from its top a way along it is, at u
            float Down(float u, float way)
            {
                var t = top; var last = cloth.Pos(u, t); var gone = 0f;
                while (gone < way && t > 0) { t -= 1.5f; var p = cloth.Pos(u, t); gone += Vector3.Distance(p, last); last = p; }
                return t;
            }
            static (float U, float T) Mirror((float U, float T) p) => (1 - p.U, p.T);
            // The open neck: the V of skin from the neck's seam down to A on his breastbone, sunk under the cloth; either side of it a
            // lapel, the cloth's grey reverse turned out, from A up to its tip L and in to the notch M; over the lapel's top the collar,
            // from the neck (C) out to its point K and on round the back of his neck, standing a little at the neck
            var apex = TOfY(1080);
            var c = (U: UOf(MathF.Asin(MathF.Pow(36f / ShirtRings[^1].A, ShirtRings[^1].Power / 2)), top), T: top);
            var (notch, point, tip) = (Front(50, 1185), Front(88, 1168), Front(64, 1142));
            var outer = Enumerable.Range(3, 11).Select(k => (k / 16f, Down(k / 16f, 34))).ToList();
            var collar = cloth.Area(new[] { c, notch, point }.Concat(outer).Concat(new[] { Mirror(point), Mirror(notch), Mirror(c) }), Black);
            collar.Group = "collar"; collar.Light = 0.7f; collar.Lift = (_, _) => 8;
            collar.Shift = (u, t) => V(0, 10 * Math.Clamp((t - (top - 34)) / 34, 0, 1) * (0.3f + 0.7f * Math.Clamp((MathF.Min(u, 1 - u) - 0.08f) / 0.12f, 0, 1)), 0);
            foreach (var right in new[] { false, true })
            {
                (float U, float T) Side((float U, float T) p) => right ? Mirror(p) : p;
                var seam = right ? 1f : 0f;
                var lapel = cloth.Area(new[] { (seam, apex), Side(tip), Side(notch), Side(c) }, Reverse);
                lapel.Group = "lapel"; lapel.Light = 0.55f; lapel.Wall = ReverseDark;
                lapel.Lift = (_, t) => 5 * Math.Clamp((t - apex) / 30, 0, 1);
                var skin = cloth.Area(new[] { (seam, apex), Side(c), (seam, top) }, Skin);
                skin.Group = "neck"; skin.Light = 0.95f;
                skin.Lift = (_, t) => -6 * Math.Clamp((t - apex) / 30, 0, 1);
                // the placket down from A to the hem, a strip standing a little off the cloth, and its buttons on the middle line
                float Half(float t, float way) { var u = way / Arc(t)[ArcSteps]; return right ? 1 - u : u; }
                var edge = new List<(float, float)> { (seam, apex), (Half(apex - 14, 13), apex - 14) };
                edge.AddRange(shirtT.Where(t => t < apex - 30).Reverse().Select(t => (Half(t, 13), t)));
                edge.Add((seam, 0));
                var placket = cloth.Area(edge, Black);
                placket.Group = "placket"; placket.Light = 0.6f;
                placket.Lift = (_, t) => 3 * Math.Clamp((apex - t) / 14, 0, 1);
                foreach (var y in new[] { 1036f, 946, 856, 766 })
                {
                    var t = TOfY(y) + 9;
                    cloth.Area(new[] { (seam, t - 6), (Half(t, 6), t), (seam, t + 6) }, Button);
                }
            }
            // the guitar's strap, brown leather: from the front of his waist up over his left shoulder and down his back to the hem by
            // his right hip -- an area of the shirt's own, standing off it
            var way = new[] { Front(66, 868), Front(72, 905), Front(90, 1010), Front(118, 1150), (0.25f, Down(0.25f, 62)), Back(110, 1110), Back(-40, 900), (0.664f, TOfY(700)) };
            var (lefts, rights) = (new List<(float, float)>(), new List<(float, float)>());
            for (var k = 0; k < way.Length; k++)
            {
                var (before, after) = (way[Math.Max(0, k - 1)], way[Math.Min(way.Length - 1, k + 1)]);
                var along = Vector3.Normalize(cloth.Pos(after.Item1, after.Item2) - cloth.Pos(before.Item1, before.Item2));
                var acrossIt = Vector3.Normalize(Vector3.Cross(cloth.Normal(way[k].Item1, way[k].Item2), along));
                var half = k == 0 ? 7 : 15;
                var (l, r) = (cloth.Along(way[k].Item1, way[k].Item2, acrossIt * half), cloth.Along(way[k].Item1, way[k].Item2, -acrossIt * half));
                lefts.Add((l.U, MathF.Max(l.T, 3))); rights.Add((r.U, MathF.Max(r.T, 3)));
            }
            // (its end on the hem)
            var hemWide = 19 / Arc(0)[ArcSteps];
            var (endA, endB) = ((0.69f - hemWide, 0f), (0.69f + hemWide, 0f));
            var first = lefts[^1].Item1 < rights[^1].Item1;
            lefts.Add(first ? endA : endB); rights.Add(first ? endB : endA);
            var strap = cloth.Area(lefts.Concat(Enumerable.Reverse(rights)), Leather);
            strap.Group = "strap"; strap.Light = 0.45f; strap.Lift = (_, _) => 6; strap.Wall = LeatherDark;

            // the print: flamingos, palm fronds, broad leaves and yellow sprigs in rows round him, each row half a step round from the
            // one under it, every one a little off its place, turned its own way -- none under the sleeves, where nothing shows
            var kinds = new[]
            {
                (Flamingo(true), 0.74f, true), (Frond(Leaf, 4, 52, 74), 1f, false), (Sprig(Gold, 76), 1f, false), (BroadLeaf(LeafDark, LeafLit, 80, 44), 1f, false),
                (Flamingo(false), 0.8f, true), (Frond(LeafLit, 3, 38, 80), 1f, false), (Blade(Gold, 76), 1f, false), (Frond(LeafDark, 5, 64, 70), 1f, false),
            };
            var small = new[] { Blade(Leaf, 52), Sprig(Gold, 46), Blade(Pink, 40), Blade(LeafLit, 44) };
            var row = 0;
            for (var t = 46f; t < top - 16; t += 88, row++)
            {
                var count = Math.Max(3, (int)MathF.Round(Arc(t)[ArcSteps] / 98));
                for (var k = 0; k < count; k++)
                {
                    var seed = row * 131 + k * 17;
                    var u = (k + 0.5f + (row % 2) * 0.5f + 0.16f * Noise(seed + 1)) / count;
                    u -= MathF.Floor(u);
                    var at = Math.Clamp(t + 12 * Noise(seed + 2), 20, top - 12);
                    var p = cloth.Pos(u, at);
                    if (p.Y > 965 && p.Y < 1186 && MathF.Abs(p.X) > 128) continue;
                    var (motif, size, upright) = kinds[(k * 3 + row * 5) % kinds.Length];
                    var turn = (upright ? 26 : 170) * Noise(seed + 3);
                    var mirror = Noise(seed + 4) > 0;
                    size *= 1.1f + 0.08f * Noise(seed + 5);
                    if (Print(cloth, motif, u, at, turn, size, mirror, 5)) continue;
                    if (Print(cloth, motif, u, at, turn + 50, size * 0.84f, mirror)) continue;
                    for (var tries = 0; tries < 6; tries++)
                    {
                        var (du, dt) = (0.02f * Noise(seed + 10 + tries), 22 * Noise(seed + 20 + tries));
                        if (u + du < 0.01f || u + du > 0.99f || at + dt < 16 || at + dt > top - 10) continue;
                        if (Print(cloth, small[(seed + tries) % small.Length], u + du, at + dt, 170 * Noise(seed + 30 + tries), 1, mirror)) break;
                    }
                }
            }
            // (and small ones in the gaps left between them, half a row up)
            var fills = 0;
            for (var t = 90f; t < top - 40 && fills < 16; t += 88)
            {
                var count = Math.Max(3, (int)MathF.Round(Arc(t)[ArcSteps] / 98));
                for (var k = 0; k < count && fills < 16; k++)
                {
                    var seed = (int)t * 7 + k * 29;
                    var u = (k + 0.25f + 0.2f * Noise(seed)) / count;
                    var p = cloth.Pos(u, t);
                    if (p.Y > 965 && p.Y < 1186 && MathF.Abs(p.X) > 128) continue;
                    if (u > 0.02f && u < 0.98f && Print(cloth, small[(seed & 0x7fff) % small.Length], u, t + 10 * Noise(seed + 1), 170 * Noise(seed + 2), 1, false, 9)) fills++;
                }
            }
            cloth.Grid(Enumerable.Range(0, 17).Select(k => k / 16f), shirtT, 17);
            cloth.Build(Shirt);
            Parts.Add(("shirt's cloth", cloth.Points));

            // the neck: from inside the collar up into his head; the shirt's top joined to its foot -- skin in the open V, the collar's
            // dark inside round the rest
            int[] NeckRing(int bone, float y, float z, float r, Func<int, float> lit) => Enumerable.Range(0, 8).Select(k =>
            {
                m.Light = lit(k);
                var a = k * MathF.Tau / 8;
                return m.P(bone, V(r * MathF.Sin(a), y, z + (r - 1) * MathF.Cos(a)));
            }).ToArray();
            var n0 = NeckRing(Chest, 1226, 6, 45, k => k == 0 ? 0.95f : k is 1 or 7 ? 0.6f : 0.35f);
            var n1 = NeckRing(Neck, 1262, 10, 43, _ => 1);
            var n2 = NeckRing(Head, 1318, 12, 42, _ => 1);
            m.Light = 1;
            Band(n0, n1, Skin, V(0, 1244, 8));
            Band(n1, n2, Skin, V(0, 1290, 10));
            int Near(int a, int b) { var mid = (At(a) + At(b)) / 2; return (int)MathF.Round(MathF.Atan2(mid.X, mid.Z - 6) / MathF.Tau * 8 + 8) % 8; }
            var edges = cloth.Top;
            for (var k = 0; k < edges.Count; k++)
            {
                var (e, next) = (edges[k], edges[(k + 1) % edges.Count]);
                var j = Near(e.A, e.B);
                var colour = e.Group == "neck" ? Skin : Black;
                m.Up(new[] { e.A, e.B, n0[j] }, colour);
                var between = e.Group == "neck" && next.Group == "neck" ? Skin : Black;
                var at = e.B;
                if (next.A != e.B && k + 1 < edges.Count) { m.Up(new[] { e.B, next.A, n0[j] }, between); at = next.A; }
                // (the seam: the last edge's end is the first's start, on the other side of the domain)
                if (k + 1 == edges.Count) at = next.A;
                for (var jn = Near(next.A, next.B); j != jn && (jn - j + 8) % 8 <= 3; j = (j + 1) % 8) m.Up(new[] { at, n0[j], n0[(j + 1) % 8] }, between);
            }
            // the hem's inside, dark: nothing seen through the shirt from under it
            var inner = new Dictionary<int, int>();
            int Inner(int h)
            {
                if (inner.TryGetValue(h, out var have)) return have;
                var p = At(h);
                m.Light = 0.12f;
                inner[h] = have = m.P(Hips, V(p.X * 0.86f, p.Y + 24, p.Z * 0.86f));
                m.Light = 1;
                return have;
            }
            foreach (var e in cloth.Hem) Facing(new[] { e.A, e.B, Inner(e.B), Inner(e.A) }, Black, -Vector3.UnitY);
            var ofStrap = cloth.Hem.Where(e => e.Group == "strap").ToList();
            strapEnd = new[] { ofStrap[0].A, ofStrap[^1].B };
        }

        // ---- arms: short sleeves, bare forearms, hands ------------------------------------------------------------------------------------
        public void Arms()
        {
            foreach (var side in new[] { 1, -1 })
            {
                int upper = side > 0 ? FretUpper : StrumUpper, fore = upper + 1, hand = upper + 2;
                Vector3 shoulder = pivot[upper], elbow = pivot[fore], wrist = pivot[hand];
                var down = Vector3.Normalize(elbow - shoulder);
                var foreDown = Vector3.Normalize(wrist - elbow);
                var outward = V(side, 0, 0);
                Vector3 OnUpper(float y) => Lerp(shoulder, elbow, y);
                // the sleeve: a loose tube from over the shoulder down to above the elbow, printed as the shirt is (its seam on its
                // inside, towards his body, where nothing is printed), domed over the shoulder; its hem's inside dark
                Vector3 c0 = OnUpper(950), c1 = OnUpper(1186) + V(-side * 6, 0, 0);
                var length = (c1 - c0).Length();
                var axis = (c1 - c0) / length;
                var su = Vector3.Normalize(outward - axis * Vector3.Dot(outward, axis));
                var sv = Vector3.Cross(axis, su);
                (Vector3, int) SleeveAt(float u, float t)
                {
                    var s = t / length;
                    var (ru, rv) = s < 0.55f ? (59 + 2 * s / 0.55f, 58 + 2 * s / 0.55f) : (61 - 11 * (s - 0.55f) / 0.45f, 60 - 8 * (s - 0.55f) / 0.45f);
                    var a = (u + 0.5f) * MathF.Tau;
                    return (c0 + axis * t + su * (ru * MathF.Cos(a)) + sv * (rv * MathF.Sin(a)), upper);
                }
                var sleeve = new Cloth(m, SleeveAt, (_, t) => c0 + axis * t, length, 370, 0.45f);
                sleeve.Add(0, 0); sleeve.Add(0, length);
                var prints = new[]
                {
                    (Flamingo(false), 0.72f, 20f), (Frond(Leaf, 4, 52, 66), 1f, 150f), (Sprig(Gold, 64), 1f, -30f), (BroadLeaf(LeafDark, LeafLit, 70, 40), 1f, 70f),
                    (Frond(LeafLit, 3, 38, 68), 1f, -120f), (Flamingo(false), 0.66f, -15f), (Blade(Gold, 64), 1f, 40f),
                };
                var places = new[] { (0.2f, 0.3f), (0.4f, 0.26f), (0.6f, 0.32f), (0.8f, 0.28f), (0.3f, 0.72f), (0.5f, 0.68f), (0.7f, 0.73f) };
                for (var k = 0; k < places.Length; k++)
                {
                    var (motif, size, turn) = prints[(k + (side > 0 ? 0 : 3)) % prints.Length];
                    if (!Print(sleeve, motif, places[k].Item1, places[k].Item2 * length, turn, size, side < 0, 6, 8))
                        Print(sleeve, Blade(k % 2 == 0 ? Pink : LeafLit, 44), places[k].Item1, places[k].Item2 * length, turn, 1, false, 6, 8);
                }
                sleeve.Grid(Enumerable.Range(0, 9).Select(k => k / 8f), new[] { 0, length * 0.5f, length }, 15);
                sleeve.Build(Shirt);
                m.Light = 0.45f;
                var dome = m.P(upper, shoulder + V(-side * 14, 34, 0));
                foreach (var e in sleeve.Top) Out(new[] { e.A, e.B, dome }, Shirt, c1 - axis * 30);
                var mouth = new Dictionary<int, int>();
                int Mouth(int h)
                {
                    if (mouth.TryGetValue(h, out var have)) return have;
                    m.Light = 0.12f;
                    return mouth[h] = m.P(upper, c0 + axis * 18 + (At(h) - c0) * 0.68f);
                }
                foreach (var e in sleeve.Hem) Facing(new[] { e.A, e.B, Mouth(e.B), Mouth(e.A) }, Black, -axis);
                m.Light = 1;
                // bare arm: from inside the sleeve to the elbow (the upper arm's), on to the wrist (the forearm's)
                var a0 = Round(upper, OnUpper(985), down, 37, 36, 8, outward);
                var a1 = Round(upper, OnUpper(870), down, 34, 33, 8, outward);
                var a2 = Round(fore, Lerp(elbow, wrist, 822), foreDown, 34, 33, 8, outward);
                var a4 = Round(fore, Lerp(elbow, wrist, 590), foreDown, 25, 28, 8, outward);
                var arm = new[] { a0, a1, a2, a4 };
                for (var k = 0; k + 1 < arm.Length; k++) Band(arm[k], arm[k + 1], Skin, (Mid(arm[k]) + Mid(arm[k + 1])) / 2);
                Hand(hand, wrist, foreDown, side, a4);
            }
        }

        // A hand (on `bone`, from the wrist down `down`): the palm (towards his middle, -side), the fingers together and a little curled,
        // the thumb in front; from the forearm's wrist ring
        private void Hand(int bone, Vector3 wrist, Vector3 down, int side, int[] wristRing)
        {
            // (its rings turned as the wrist's is -- Round's: u out to his side, v round from it -- so they meet it point for point; the
            // palm's side, -u, flatter than the back of the hand)
            var u = Vector3.Normalize(V(side, 0, 0) - down * Vector3.Dot(V(side, 0, 0), down));
            var v = Vector3.Cross(down, u);
            var palm = -u;
            var front = V(0, 0, 1);
            int[] Box(Vector3 c, float thick, float wide, float curl) => Enumerable.Range(0, 8).Select(k =>
            {
                var a = Rad((k + 0.5f) * 45);
                var ca = MathF.Cos(a);
                return m.P(bone, c + u * (thick * ca * (ca < 0 ? 0.8f : 1)) + palm * curl + v * (wide * Sq(MathF.Sin(a), 3f)));
            }).ToArray();
            var r0 = Box(wrist + down * 22, 15, 33, 0);
            var r1 = Box(wrist + down * 80, 14, 36, 2);
            var r2 = Box(wrist + down * 128, 11, 32, 8);
            var tip = m.P(bone, wrist + down * 148 + palm * 12);
            Band(wristRing, r0, Skin, wrist + down * 10);
            Band(r0, r1, Skin, wrist + down * 50);
            Band(r1, r2, Skin, wrist + down * 105);
            m.Cap(r2, tip, Skin, wrist + down * 120);
            // the thumb: from the palm's front edge, down and forward
            var tb = wrist + down * 40 + front * 30 + palm * 6;
            var tt = wrist + down * 92 + front * 46 + palm * 14;
            var t0 = Round(bone, tb, tt - tb, 10, 9, 4, palm, 0.5f);
            m.Cap(t0, m.P(bone, tt), Skin, (tb + tt) / 2);
        }

        // ---- head and hair -------------------------------------------------------------------------------------------------------------
        // the head's columns round it (degrees from his front, towards his left): close together across his face; from his temple round
        // the back to the other, seventeen more for his hair's locks -- an even number in all, so that ridge and hollow take turns all
        // the way round
        private static readonly float[] HeadCols = new float[] { 0, 14, 29, 46, 68 }
            .Concat(Enumerable.Range(1, 17).Select(k => 68 + k * 224f / 18)).Concat(new float[] { -68, -46, -29, -14 }).Select(d => d > 180 ? d - 360 : d).ToArray();
        // its rows, from under his jaw to his crown: height, half width, front, back (from the head's middle, HeadZ)
        private static readonly (float Y, float W, float F, float B)[] HeadRows =
        {
            (1300, 50, 58, 52),    // 0 under the jaw
            (1312, 70, 96, 72),    // 1 chin
            (1329, 84, 110, 88),   // 2 under the lips
            (1345, 90, 116, 96),   // 3 the lips' line
            (1361, 94, 118, 102),  // 4 upper lip
            (1381, 98, 116, 107),  // 5 under the nose
            (1401, 101, 113, 111), // 6 nose tip
            (1423, 103, 110, 114), // 7 cheekbones
            (1441, 104, 108, 115), // 8 under the eyes
            (1457, 104, 108, 115), // 9 over the eyes
            (1469, 104, 111, 115), // 10 under the brows
            (1486, 103, 111, 114), // 11 over the brows
            (1518, 98, 103, 110),  // 12 forehead: the hairline
            (1554, 82, 82, 93),    // 13
            (1583, 52, 50, 58),    // 14 crown
        };
        private const float HeadZ = 4;
        private const int RowEyeLow = 8, RowBrowLow = 10, RowHairline = 12;

        // hair where: his face's skin from the chin to the hairline in front; beside his face down to his mouth; over his ears and behind,
        // all hair
        private static bool IsHair(int row, float deg)
        {
            var a = MathF.Abs(deg);
            if (a <= 46) return row >= (deg >= 14 && deg <= 29 ? RowHairline + 1 : RowHairline);
            if (a <= 68) return row >= 3;
            return true;
        }

        // His hair is one skin with his head's (nothing lies on anything): a mop of black curls in locks. Every other column of it is a
        // lock's ridge, standing out, and the one between the hollow beside it; a ridge's points take the light and a hollow's hardly
        // any, so each lock shines along its back and is dark at its sides, whichever way he's seen. The locks run from his crown: forward
        // as his fringe, down over his ears and down the back of his head, each swaying side to side row by row as a curl does and
        // swelling and narrowing; at the foot each ridge hangs on past the hollows either side as a lock's end and turns out, so the hem
        // is a row of points, not a line.
        // And spiky (2026-12-17, the user: "Loko has requested that his hair be spikier"): a lattice of the locks' ridge points -- every
        // other row from over his nape to his crown, every fourth column, the rows between them staggered by two -- each drawn out to a
        // spike's tip, the four cells round it cut into eight triangles meeting there. Still one skin, nothing lying on anything, and no
        // point more: four polygons a spike. Each points the way the hair grows from there -- up and out from his crown, out over his
        // temples, out and down over his ears and nape, forward over his brow as his fringe -- some longer than others, a little to one
        // side or the other; its tip takes the light and its foot keeps the lock's, so each spike shines along its back to its point.
        public void HeadAndHair()
        {
            int nc = HeadCols.Length, nr = HeadRows.Length;
            var grid = new int[nr, nc];
            var hair = new bool[nr, nc];
            for (var r = 0; r < nr; r++) for (var c = 0; c < nc; c++) hair[r, c] = IsHair(r, HeadCols[c]);
            int Colour(int r, int c)
            {
                var c1 = (c + 1) % nc;
                var count = (hair[r, c] ? 1 : 0) + (hair[r, c1] ? 1 : 0) + (hair[r + 1, c] ? 1 : 0) + (hair[r + 1, c1] ? 1 : 0);
                // (a cell by where it is on his face: from column c to c1, its lower row r)
                float lo = HeadCols[c], hi = HeadCols[c1];
                if (hi < lo && lo > 0) hi = 360 + hi;
                float centre = (lo + hi) / 2 > 180 ? (lo + hi) / 2 - 360 : (lo + hi) / 2;
                var a = MathF.Abs(centre);
                if (count >= 2) return Hair;
                if (r == RowEyeLow && a > 14 && a < 29) return Eye;
                if (r == RowBrowLow && a > 14 && a < 46) return Brow;
                if (r == 2 && a < 14) return MouthLine;
                if ((r == 2 && a < 29) || (r == 3 && a < 29) || (r == 1 && a < 29)) return Stubble;
                return Skin;
            }
            // (the spikes' points: none where a cell round it isn't hair -- his face, his ears' edge)
            bool HairCell(int r, int c) => r >= 0 && r + 1 < nr && Colour(r, (c + nc) % nc) == Hair;
            var spike = new bool[nr, nc];
            for (var r = 3; r <= nr - 2; r += 2)
                for (var c = 0; c < nc; c += 2)
                    spike[r, c] = (r >= 11 || (c / 2 + r / 2) % 2 == 0) && (r < RowHairline || MathF.Abs(HeadCols[c]) > 46)
                        && HairCell(r - 1, c - 1) && HairCell(r - 1, c) && HairCell(r, c - 1) && HairCell(r, c);
            var basePos = new Vector3[nr, nc];
            var pos = new Vector3[nr, nc];
            // (a point of his skin that a cell of hair has a corner on: dark, or the hair's edge would be lit up to grey by it)
            bool EdgeOfHair(int r, int c)
            {
                foreach (var dr in new[] { -1, 0 })
                    foreach (var dc in new[] { -1, 0 })
                    {
                        var (rr, cc) = (r + dr, (c + dc + nc) % nc);
                        if (rr >= 0 && rr + 1 < nr && Colour(rr, cc) == Hair) return true;
                    }
                return false;
            }
            for (var r = 0; r < nr; r++)
                for (var c = 0; c < nc; c++)
                {
                    var (y, w, f, b) = HeadRows[r];
                    var deg = HeadCols[c];
                    var t = Rad(deg);
                    float sn = MathF.Sin(t), cs = MathF.Cos(t);
                    var p = V(w * Sq(sn, 2.4f), y, HeadZ + (cs >= 0 ? f : b) * Sq(cs, 2.4f));
                    var outward = Vector3.Normalize(V(p.X, 0, p.Z - HeadZ));
                    var a = MathF.Abs(deg);
                    // his face: the nose, the eyes' sockets, the brows' ridge, the lips, the chin, the cheekbones
                    float push = 0;
                    if (a == 0) push = r switch { 5 => 26, 6 => 22, 7 => 13, 8 => 7, 9 => 3, 3 => 4, 2 => 1, 1 => 5, _ => 0 };
                    else if (a == 14) push = r switch { 5 => 9, 6 => 7, 7 => 3, 8 or 9 => -5, 10 => 3, 11 => 2, 3 => 2, _ => 0 };
                    else if (a == 29) push = r switch { 8 or 9 => -4, 10 => 3, 11 => 2, _ => 0 };
                    else if (a == 46) push = r switch { 7 => 3, 10 => 2, _ => 0 };
                    if (a == 0 && r == 5) p.Y -= 3;
                    p += outward * push;
                    m.Light = EdgeOfHair(r, c) ? 0.4f : 1;
                    if (hair[r, c])
                    {
                        var ridge = c % 2 == 0;
                        var strand = c / 2 + (c % 2);              // (the lock a column is of: a hollow goes with the ridge after it)
                        var sway = (r + strand) % 2 == 0 ? 1 : -1;
                        var around = V(outward.Z, 0, -outward.X);
                        var off = 21f + (ridge ? 10 : -5) + 3 * Noise(r * 31 + c * 7);
                        // (a curl's swell: every other stretch of a lock fuller)
                        if (ridge && (r + strand) % 2 == 0) off += 9;
                        if (a > 68 && r is >= 4 and <= 10) off += 5;
                        p.Y += 4 * Noise(r * 17 + c * 53 + 5);
                        if (r >= 13) { off += 9; p.Y += 18 + 5 * Noise(c * 11 + r) + (ridge ? 7 * Noise(strand * 5 + 2) : -4); }
                        if (r == RowHairline + 1 && a <= 46) off += 6;
                        // (the fringe: from low over his right brow, sweeping up across his forehead to his left temple)
                        if (r == RowHairline && a <= 46)
                        {
                            // (its locks' ends points over his brow, the hollows between them up: spiky)
                            p.Y += (deg < 0 ? -12 - a * 0.5f : deg == 0 ? -11 : 0) + (ridge ? -22 : 7);
                            off += ridge ? 4 : -1;
                        }
                        if (r == RowHairline + 1 && deg is >= 14 and <= 29) { p.Y -= 16; off -= 4; }
                        // (beside his face close to his cheek, its end turned out at his jaw)
                        if (a == 68 && r <= 9) off = r == 3 ? 15 : 9 + (r % 2) * 3;
                        if (a == 68 && r <= 4) p.Y -= (5 - r) * 5;
                        // (the hem, at his sides past his ears to his jaw and at the back to his nape: each lock's end hangs on past
                        // the hollows beside it and turns out -- some longer than others; under them the hair's underside, in to his neck)
                        if (a > 68 && r <= 3)
                        {
                            var longer = 8 * Noise(strand * 37 + 3);
                            if (r == 0) { off = 3; p.Y += 8; }
                            else if (ridge) { p.Y -= (r == 1 ? 36 : r == 2 ? 22 : 9) + longer * (4 - r) / 3; off += r == 1 ? 15 : r == 2 ? 8 : 3; }
                            else { p.Y -= r == 1 ? 2 : r == 2 ? 9 : 5; off += r == 1 ? -6 : 1; }
                        }
                        p += outward * off + around * (sway * (r >= 13 ? 4 : 11 + 3 * Noise(strand * 3 + r)) * (a > 68 && r <= 1 ? 0.3f : 1));
                        m.Light = a > 68 && r == 0 ? 0.08f : r >= 13 ? (ridge ? 0.6f : 0.26f) : ridge ? ((r + strand) % 2 == 0 ? 0.85f : 0.5f) : 0.26f;
                        basePos[r, c] = p;
                        if (spike[r, c])
                        {
                            // (the way it points: up by so much for every one out, by its row, and swept back a little)
                            var lift = r >= 13 ? 1.4f : r switch { 11 => 0.7f, 9 => 0.05f, 7 => -0.45f, 5 => -0.75f, _ => -1f };
                            var dir = Vector3.Normalize(outward + Vector3.UnitY * lift - Vector3.UnitZ * 0.3f + around * (0.3f * Noise(r * 13 + c * 7)));
                            var length = (r >= 13 ? 52 : r >= 11 ? 46 : r <= 3 ? 30 : 38) + 12 * Noise(r * 19 + c * 3);
                            p += dir * length;
                            m.Light = 0.95f;
                        }
                    }
                    else basePos[r, c] = p;
                    pos[r, c] = p;
                    grid[r, c] = m.P(Head, p);
                }
            m.Light = 0.4f;
            var top = m.P(Head, V(0, 1648, HeadZ - 8));
            m.Light = 0.08f;
            var bottom = m.P(Head, V(0, 1304, HeadZ + 4));
            m.Light = 1;
            var middle = V(0, 1440, HeadZ);
            for (var r = 0; r + 1 < nr; r++)
                for (var c = 0; c < nc; c++)
                {
                    var c1 = (c + 1) % nc;
                    var q = new[] { (r, c), (r, c1), (r + 1, c1), (r + 1, c) };
                    if (!q.Any(x => spike[x.Item1, x.Item2]))
                    {
                        Out(new[] { grid[r, c], grid[r, c1], grid[r + 1, c1], grid[r + 1, c] }, Colour(r, c), middle);
                        continue;
                    }
                    // (a cell with a spike's tip on a corner: two triangles from the tip, turned as the cell was before it was drawn out --
                    // outward from his head's middle)
                    var before = q.Select(x => basePos[x.Item1, x.Item2]).ToArray();
                    if (Vector3.Dot(Palace.PalaceTorturers.Newell(before), before.Aggregate(Vector3.Zero, (s, v) => s + v) / 4 - middle) < 0) q = q.Reverse().ToArray();
                    var k = Array.FindIndex(q, x => spike[x.Item1, x.Item2]);
                    foreach (var tri in new[] { new[] { q[k], q[(k + 1) % 4], q[(k + 2) % 4] }, new[] { q[k], q[(k + 2) % 4], q[(k + 3) % 4] } })
                    {
                        var at = tri.Select(x => pos[x.Item1, x.Item2]).ToArray();
                        var n = Vector3.Cross(at[1] - at[0], at[2] - at[0]);
                        Out(tri.Select(x => grid[x.Item1, x.Item2]).ToArray(), Colour(r, c), (at[0] + at[1] + at[2]) / 3 - n);
                    }
                }
            for (var c = 0; c < nc; c++)
            {
                var c1 = (c + 1) % nc;
                Out(new[] { grid[nr - 1, c], grid[nr - 1, c1], top }, Hair, middle);
                Out(new[] { grid[0, c], grid[0, c1], bottom }, hair[0, c] && hair[0, c1] ? Hair : Skin, V(0, 1380, HeadZ));
            }
        }

        // ---- the guitar -----------------------------------------------------------------------------------------------------------------
        // Its plan (the guitar's bone's own coordinates, as the body stands: the neck along +x to his left, its top facing +z, its bass side
        // +y): the strings' line at y 490 (where the game's guitar's strings and his hands are); the body from its tail at x -300 to the neck
        // at 293, its top at z 215 and back at 140; the saddle at -106, the nut at 690 (where his fretting hand goes, 520-700)
        private const float GY = 490, TopZ = 215, BackZ = 140, Tail = -300, Joint = 293, Nut = 690, Saddle = -106;
        private const float BoardZ = 222, BoardEnd = 228, StringLift = 6;
        // the body's outline, its bass side (y above the strings' line) from the tail to the neck; the treble side the same
        private static readonly (float X, float Y)[] Bass =
        {
            (-288, 82), (-248, 158), (-180, 214), (-100, 228), (-25, 204), (35, 158), (95, 154), (160, 174), (225, 174), (272, 134), (291, 66),
        };
        // the soundholes: one large, two small, on the upper bout's bass side by the neck (x, y from the strings' line, radius, sides)
        private static readonly (float X, float Y, float R, int N)[] Holes = { (205, 86, 25, 10), (160, 56, 13, 8), (248, 58, 13, 8) };
        // the bridge (x from, to; its half width) and where the strings cross the top (the channel under them, to the fretboard's end)
        private const float BridgeFrom = -130, BridgeTo = -92, BridgeHalf = 104, Channel = 40;

        private static List<Vector2> Outline()
        {
            // (anticlockwise: the treble side from the tail to the neck, the bass side back)
            var list = new List<Vector2> { new(Tail, 0) };
            list.AddRange(Bass.Select(p => new Vector2(p.X, -p.Y)));
            list.Add(new(Joint, 0));
            list.AddRange(Bass.Reverse().Select(p => new Vector2(p.X, p.Y)));
            return list;
        }

        public void GuitarBody()
        {
            const int g = Guitar;
            Vector3 P(float x, float y, float z) => V(x, GY + y, z);
            var outline = Outline();
            var centre = P(0, 0, (TopZ + BackZ) / 2);
            // the sides: the top's edge, a little rounded out at the middle, the back's edge (the rims share the top's and back's points)
            var top = outline.Select(o => m.P(g, P(o.X, o.Y, TopZ))).ToArray();
            var bulge = outline.Select((o, k) =>
            {
                var along = outline[(k + 1) % outline.Count] - outline[(k + outline.Count - 1) % outline.Count];
                var outward = Vector2.Normalize(new Vector2(along.Y, -along.X));
                return m.P(g, P(o.X + outward.X * 5, o.Y + outward.Y * 5, (TopZ + BackZ) / 2 + 4));
            }).ToArray();
            var back = outline.Select(o => m.P(g, P(o.X, o.Y, BackZ))).ToArray();
            Vector3 SideInside(int k) => P(outline[k].X * 0.7f, outline[k].Y * 0.2f, (TopZ + BackZ) / 2);
            for (var k = 0; k < outline.Count; k++)
            {
                var k1 = (k + 1) % outline.Count;
                var inside = (SideInside(k) + SideInside(k1)) / 2;
                Out(new[] { top[k], top[k1], bulge[k1], bulge[k] }, Wood, inside);
                Out(new[] { bulge[k], bulge[k1], back[k1], back[k] }, Wood, inside);
            }
            // the back: the outline's polygon cut in triangles
            foreach (var t in Triangulate(outline.Select((o, k) => (o, back[k])).ToList(), new()))
                Facing(t, Wood, -Vector3.UnitZ);
            // the top: its outline less the soundholes and what stands on it (the bridge, the channel under the strings, the fretboard's end)
            // -- so nothing on it is ever drawn under a polygon of the top -- in triangles; then the holes black, the channel the top's wood
            var holes = new List<List<(Vector2, int)>>();
            foreach (var (hx, hy, hr, hn) in Holes)
            {
                // (clockwise: a hole's way round)
                var ring = Enumerable.Range(0, hn).Select(k => { var a = -k * MathF.Tau / hn; return new Vector2(hx + hr * MathF.Cos(a), hy + hr * 1.08f * MathF.Sin(a)); }).ToList();
                holes.Add(ring.Select(v => (v, m.P(g, P(v.X, v.Y, TopZ)))).ToList());
            }
            var stand = new[]
            {
                new Vector2(BridgeFrom, BridgeHalf), new Vector2(BridgeTo, BridgeHalf), new Vector2(BridgeTo, Channel),
                new Vector2(BoardEnd, Channel), new Vector2(Joint - 4, Channel), new Vector2(Joint - 4, -Channel), new Vector2(BoardEnd, -Channel),
                new Vector2(BridgeTo, -Channel), new Vector2(BridgeTo, -BridgeHalf), new Vector2(BridgeFrom, -BridgeHalf),
            };
            var standPoints = stand.Select(v => (v, m.P(g, P(v.X, v.Y, TopZ)))).ToList();
            holes.Add(standPoints);
            foreach (var t in Triangulate(outline.Select((o, k) => (o, top[k])).ToList(), holes))
                Facing(t, Top, Vector3.UnitZ);
            foreach (var hole in holes.Take(Holes.Length))
            {
                // (each hole's dark inside, in its plane: a fan of quads -- every hole has an even number of sides)
                var hs = hole.Select(h => h.Item2).ToArray();
                for (var k = 1; k + 2 < hs.Length; k += 2) Facing(new[] { hs[0], hs[k], hs[k + 1], hs[k + 2] }, Hole, Vector3.UnitZ, unlit: true);
            }
            int SP(float x, float y) => standPoints.First(s => s.v == new Vector2(x, y)).Item2;
            // (the channel: the top's wood under the strings)
            Facing(new[] { SP(BridgeTo, -Channel), SP(BoardEnd, -Channel), SP(BoardEnd, Channel), SP(BridgeTo, Channel) }, Top, Vector3.UnitZ);
            // the bridge: a dark block on the top, the saddle a white strip standing on it
            var bz = TopZ + 11;
            int[] BridgeTop(float x0, float x1, float h, float z) => new[] { m.P(g, P(x0, -h, z)), m.P(g, P(x1, -h, z)), m.P(g, P(x1, h, z)), m.P(g, P(x0, h, z)) };
            var bt = BridgeTop(BridgeFrom + 3, BridgeTo, BridgeHalf - 4, bz);
            var bb = new[] { SP(BridgeFrom, -BridgeHalf), SP(BridgeTo, -BridgeHalf), SP(BridgeTo, BridgeHalf), SP(BridgeFrom, BridgeHalf) };
            var bridgeMid = P((BridgeFrom + BridgeTo) / 2, 0, TopZ);
            for (var k = 0; k < 4; k++) Out(new[] { bb[k], bb[(k + 1) % 4], bt[(k + 1) % 4], bt[k] }, Fretboard, bridgeMid);
            Facing(bt, Fretboard, Vector3.UnitZ);
            var sb = BridgeTop(Saddle - 5, Saddle + 4, 42, bz);
            var st = BridgeTop(Saddle - 4, Saddle + 3, 41, bz + 6);
            var saddleMid = P(Saddle, 0, bz);
            for (var k = 0; k < 4; k++) Out(new[] { sb[k], sb[(k + 1) % 4], st[(k + 1) % 4], st[k] }, Bone, saddleMid);
            Facing(st, Bone, Vector3.UnitZ);
            // the neck: the fretboard (its end over the top, from BoardEnd) on a rounded neck from the body to the nut; a heel at the body
            float Half(float x) => 39 - (x - BoardEnd) / (Nut - BoardEnd) * 7;
            int[] Section(float x, float backZ, bool board)
            {
                var h = Half(x);
                var list = new List<int>();
                if (board) list.AddRange(new[] { m.P(g, P(x, -h, BoardZ)), m.P(g, P(x, h, BoardZ)) });
                list.AddRange(new[] { m.P(g, P(x, h, BoardZ - 6)), m.P(g, P(x, h * 0.82f, backZ + 9)), m.P(g, P(x, 0, backZ)), m.P(g, P(x, -h * 0.82f, backZ + 9)), m.P(g, P(x, -h, BoardZ - 6)) });
                return list.ToArray();
            }
            var boardEnd = new[] { m.P(g, P(BoardEnd, -Half(BoardEnd), BoardZ)), m.P(g, P(BoardEnd, Half(BoardEnd), BoardZ)) };
            var n0 = Section(Joint, 186, true);
            var n1 = Section(490, 188, true);
            var n2 = Section(Nut, 194, true);
            // (the fretboard's top: one piece from its end over the top to the nut -- the strings over it all along; its sides and its end
            // down to the top)
            Facing(new[] { boardEnd[0], n2[0], n2[1], boardEnd[1] }, Fretboard, Vector3.UnitZ);
            Facing(new[] { SP(BoardEnd, Channel), SP(Joint - 4, Channel), n0[1], boardEnd[1] }, Fretboard, Vector3.UnitY);
            Facing(new[] { SP(BoardEnd, -Channel), boardEnd[0], n0[0], SP(Joint - 4, -Channel) }, Fretboard, -Vector3.UnitY);
            Facing(new[] { SP(BoardEnd, -Channel), SP(BoardEnd, Channel), boardEnd[1], boardEnd[0] }, Fretboard, -Vector3.UnitX);
            void NeckPiece(int[] a, int[] b)
            {
                var inside = (Mid(a) + Mid(b)) / 2 + V(0, 0, 0);
                Out(new[] { a[1], b[1], b[2], a[2] }, Fretboard, inside);
                Out(new[] { a[6], b[6], b[0], a[0] }, Fretboard, inside);
                for (var k = 2; k < 6; k++) Out(new[] { a[k], b[k], b[k + 1], a[k + 1] }, NeckWood, inside);
            }
            NeckPiece(n0, n1);
            NeckPiece(n1, n2);
            // (the heel: a wedge under the neck where it meets the body, from the body's back up to the neck's)
            var heelFoot = m.P(g, P(Joint, 0, BackZ + 4));
            var heelEnd = m.P(g, P(Joint + 56, 0, 187));
            var heelMid = P(Joint + 14, 0, 178);
            Out(new[] { heelFoot, n0[3], heelEnd }, NeckWood, heelMid);
            Out(new[] { heelFoot, heelEnd, n0[5] }, NeckWood, heelMid);
            // the nut: a white bar across the fretboard's end
            var nb = new[] { n2[0], m.P(g, P(Nut + 9, -Half(Nut), BoardZ)), m.P(g, P(Nut + 9, Half(Nut), BoardZ)), n2[1] };
            var nt = new[] { m.P(g, P(Nut, -Half(Nut) + 1, BoardZ + 7)), m.P(g, P(Nut + 9, -Half(Nut) + 1, BoardZ + 7)), m.P(g, P(Nut + 9, Half(Nut) - 1, BoardZ + 7)), m.P(g, P(Nut, Half(Nut) - 1, BoardZ + 7)) };
            var nutMid = P(Nut + 4, 0, BoardZ);
            for (var k = 0; k < 4; k++) Out(new[] { nb[k], nb[(k + 1) % 4], nt[(k + 1) % 4], nt[k] }, Bone, nutMid);
            Facing(nt, Bone, Vector3.UnitZ);
            // the headstock: slotted, tilted back from the nut, its face dark with two slots, its back and edges the neck's wood
            var tilt = Rad(13);
            Vector3 H(float along, float y, float up) => P(Nut + 9 + along * MathF.Cos(tilt) + up * MathF.Sin(tilt), y, BoardZ - along * MathF.Sin(tilt) + up * MathF.Cos(tilt) - 4);
            float HalfH(float along) => 37 + along * 0.04f;
            var ys = new[] { -1f, -0.58f, -0.2f, 0.2f, 0.58f, 1f };
            var alongs = new[] { 0f, 34f, 170f, 205f };
            var face = new int[alongs.Length, ys.Length];
            for (var i = 0; i < alongs.Length; i++) for (var j = 0; j < ys.Length; j++) face[i, j] = m.P(g, H(alongs[i], ys[j] * HalfH(alongs[i]), 0));
            var headNormal = Vector3.Normalize(V(MathF.Sin(tilt), 0, MathF.Cos(tilt)));
            for (var i = 0; i + 1 < alongs.Length; i++)
                for (var j = 0; j + 1 < ys.Length; j++)
                {
                    var slot = i == 1 && (j == 1 || j == 3);
                    Facing(new[] { face[i, j], face[i + 1, j], face[i + 1, j + 1], face[i, j + 1] }, slot ? Hole : Fretboard, headNormal, unlit: slot);
                }
            var hb = new[] { m.P(g, H(0, -HalfH(0), -20)), m.P(g, H(205, -HalfH(205), -20)), m.P(g, H(205, HalfH(205), -20)), m.P(g, H(0, HalfH(0), -20)) };
            var hf = new[] { face[0, 0], face[3, 0], face[3, 5], face[0, 5] };
            var headMid = H(100, 0, -10);
            for (var k = 0; k < 4; k++) Out(new[] { hf[k], hf[(k + 1) % 4], hb[(k + 1) % 4], hb[k] }, NeckWood, headMid);
            Facing(hb, NeckWood, -headNormal);
            // (the neck's end under the nut, closed)
            var neckEnd = P(Nut - 30, 0, 208);
            Out(new[] { n2[0], n2[1], n2[2], n2[6] }, Fretboard, neckEnd);
            Out(new[] { n2[6], n2[2], n2[3], n2[5] }, NeckWood, neckEnd);
            Out(new[] { n2[5], n2[3], n2[4] }, NeckWood, neckEnd);
            // the strings: six thin grey strips from the saddle to the nut, a little over the top and the fretboard -- each piece over a single
            // polygon under it (the bridge's top, the channel, the fretboard's top), so it's always drawn after it
            var xs = new[] { Saddle + 3, BridgeTo, BoardEnd, Nut };
            float Z(float x) => x <= BridgeTo ? bz + 5 : x <= BoardEnd ? TopZ + 13 - (x - BridgeTo) / (BoardEnd - BridgeTo) * 2 : BoardZ + StringLift - (x - BoardEnd) / (Nut - BoardEnd) * 2;
            for (var sIndex = 0; sIndex < 6; sIndex++)
            {
                float Y(float x) { var spread = 35 - (x - Saddle) / (Nut - Saddle) * 8; return (sIndex - 2.5f) / 2.5f * spread; }
                var strip = xs.Select(x => (m.P(g, P(x, Y(x) - 1.4f, Z(x))), m.P(g, P(x, Y(x) + 1.4f, Z(x))))).ToArray();
                for (var k = 0; k + 1 < strip.Length; k++)
                    Facing(new[] { strip[k].Item1, strip[k + 1].Item1, strip[k + 1].Item2, strip[k].Item2 }, Strings, Vector3.UnitZ);
            }
            tail = P(Tail - 4, 0, (TopZ + BackZ) / 2);
        }

        private Vector3 tail;

        // ---- the strap's last length: from the shirt's hem by his right hip to the guitar's tail -------------------------------------------
        // (the rest of it is an area of the shirt, Torso's: on his body all the way, so wherever the animations put the guitar it never
        // stands off him)
        public void Strap()
        {
            m.Light = 0.45f;
            var ends = new[] { m.P(Guitar, tail + V(0, 15, 0)), m.P(Guitar, tail - V(0, 15, 0)) };
            m.Light = 1;
            // (the hem's two points to the tail's two, whichever way round keeps the strip flat)
            var straight = Vector3.Distance(At(strapEnd[0]), At(ends[0])) + Vector3.Distance(At(strapEnd[1]), At(ends[1]));
            var crossed = Vector3.Distance(At(strapEnd[0]), At(ends[1])) + Vector3.Distance(At(strapEnd[1]), At(ends[0]));
            m.Both(straight <= crossed ? new[] { strapEnd[0], strapEnd[1], ends[1], ends[0] } : new[] { strapEnd[0], strapEnd[1], ends[0], ends[1] }, Leather);
        }

        // ---- a polygon with holes cut in triangles (ear clipping, each hole joined to the outline by a cut first) --------------------------
        // `outline` anticlockwise (x right, y up), `holes` clockwise; each corner its place and its point. Triangles of points, anticlockwise.
        private static List<int[]> Triangulate(List<(Vector2 V, int H)> outline, List<List<(Vector2 V, int H)>> holes)
        {
            var poly = new List<(Vector2 V, int H)>(outline);
            // (does the way `d` from corner i go into the polygon -- between its two sides there? A corner joined to two holes is in the
            // polygon twice: the cut must go from the copy whose opening faces the hole)
            bool Opens(int i, Vector2 d)
            {
                Vector2 p = poly[(i + poly.Count - 1) % poly.Count].V, v = poly[i].V, n = poly[(i + 1) % poly.Count].V;
                bool left1 = Cross(v - p, d) > 0, left2 = Cross(n - v, d) > 0;
                return Cross(v - p, n - v) > 0 ? left1 && left2 : left1 || left2;
            }
            int Copy(int i, Vector2 from)
            {
                for (var j = 0; j < poly.Count; j++)
                    if (poly[j].V == poly[i].V && Opens(j, from - poly[j].V)) return j;
                return i;
            }
            foreach (var hole in holes.OrderByDescending(h => h.Max(p => p.V.X)))
            {
                // the hole's rightmost corner, joined to the polygon's corner it sees along +x (Eberly's)
                var mi = hole.FindIndex(p => p.V.X == hole.Max(q => q.V.X));
                var mv = hole[mi].V;
                var best = -1; var bestX = float.MaxValue;
                for (var i = 0; i < poly.Count; i++)
                {
                    Vector2 a = poly[i].V, b = poly[(i + 1) % poly.Count].V;
                    if ((a.Y > mv.Y) == (b.Y > mv.Y)) continue;
                    var x = a.X + (mv.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X);
                    if (x < mv.X || x >= bestX) continue;
                    bestX = x; best = a.X > b.X ? i : (i + 1) % poly.Count;
                }
                // (a corner inside the triangle the cut sweeps would block it: the one nearest the ray's way instead)
                var hit = new Vector2(bestX, mv.Y);
                var pv = poly[best].V;
                var minAngle = float.MaxValue; var minDistance = float.MaxValue;
                for (var i = 0; i < poly.Count; i++)
                {
                    var q = poly[i].V;
                    if (q == pv || !Inside(q, mv, hit, pv)) continue;
                    var angle = MathF.Abs(MathF.Atan2(q.Y - mv.Y, q.X - mv.X));
                    var distance = Vector2.Distance(q, mv);
                    if (angle < minAngle - 1e-4f || (angle < minAngle + 1e-4f && distance < minDistance)) { minAngle = angle; minDistance = distance; best = i; }
                }
                best = Copy(best, mv);
                var joined = new List<(Vector2 V, int H)>();
                joined.AddRange(poly.Take(best + 1));
                for (var k = 0; k <= hole.Count; k++) joined.Add(hole[(mi + k) % hole.Count]);
                joined.Add(poly[best]);
                joined.AddRange(poly.Skip(best + 1));
                poly = joined;
            }
            var tris = new List<int[]>();
            while (poly.Count > 3)
            {
                var clipped = false;
                for (var i = 0; i < poly.Count && !clipped; i++)
                {
                    var (a, b, c) = (poly[(i + poly.Count - 1) % poly.Count], poly[i], poly[(i + 1) % poly.Count]);
                    if (Cross(b.V - a.V, c.V - b.V) <= 1e-3f) continue;
                    var blocked = false;
                    for (var j = 0; j < poly.Count && !blocked; j++)
                    {
                        var q = poly[j].V;
                        if (q == a.V || q == b.V || q == c.V) continue;
                        blocked = Inside(q, a.V, b.V, c.V);
                    }
                    if (blocked) continue;
                    tris.Add(new[] { a.H, b.H, c.H });
                    poly.RemoveAt(i);
                    clipped = true;
                }
                if (clipped) continue;
                // (none: a corner on a straight side -- the stand's -- goes without a triangle of its own)
                var straight = Enumerable.Range(0, poly.Count).FirstOrDefault(i =>
                    MathF.Abs(Cross(poly[i].V - poly[(i + poly.Count - 1) % poly.Count].V, poly[(i + 1) % poly.Count].V - poly[i].V)) <= 1e-3f, -1);
                if (straight < 0) throw new InvalidOperationException("Loko: the guitar's top won't cut into triangles: " + string.Join(" ", poly.Select(p => $"({p.V.X:0.#},{p.V.Y:0.#})")));
                poly.RemoveAt(straight);
            }
            if (poly.Count == 3) tris.Add(new[] { poly[0].H, poly[1].H, poly[2].H });
            return tris;
        }
        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
        private static bool Strictly(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => Cross(b - a, p - a) > 1e-3f && Cross(c - b, p - b) > 1e-3f && Cross(a - c, p - c) > 1e-3f;
        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            return (d1 >= 0 && d2 >= 0 && d3 >= 0) || (d1 <= 0 && d2 <= 0 && d3 <= 0);
        }
    }
}

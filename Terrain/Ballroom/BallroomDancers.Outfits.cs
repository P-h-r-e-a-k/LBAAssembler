using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's people dressed: each one of the game's own bodies (its kind's shape and bones), its polygons recoloured by what each bone
// is (its Rig) and things modelled on it:
//   - a tail coat (the men, the musicians, the waiter): coat and trousers black, the hands and head as they were, black shoes; a white
//     shirt front -- the body's own polygons cut to a V from the collar to the waist and lifted off it, so it lies on the chest whatever
//     its shape -- a black bow tie at the collar, two coat-tails hanging from the back of the waist to the back of the knees;
//   - a ball gown (the women): the bodice in the gown's colour to a neckline (bare shoulders above it), the arms bare or in long gloves,
//     and a full skirt modelled on the hips (a bell of many facets, fuller at the sides and back than in front, falling in folds to just
//     off the floor) that sways and turns with them; sitting, the skirt laid over the lap and falling from the knees;
//   - livery (the master of ceremonies): the tail coat in crimson, gold buttons.
// Colours are the interiors' palette's (RESS.HQR 42, every ramp 16 dark to light): a polygon's colour is its shadow, the engine's light
// climbing from it as many steps as its points' share of the light (their normals' length) times nine or so -- past its ramp's end it would
// wrap to the next ramp's darkest (reference_finish_ramp_overflow), so each point's share is cut to what its polygons' colours allow
// (Settled): a gown from its shadow to its ramp's lightest, a black coat only to a dark grey.
internal static partial class BallroomDancers
{
    // ---- the colours (the interiors' palette's ramps; each a shadow, its top the lightest it is lit to)
    public const int Black = 48, ShirtWhite = 59, Ivory = 40, Pearl = 57, Rose = 71, Emerald = 132, Gold = 102, Lilac = 214, SkyBlue = 198,
        Crimson = 67, Teal = 148, Royal = 194, Silver = 54, Plum = 211, Wine = 65, Peach = 86, GoldTrim = 106, Satin = 49, Walnut = 82,
        Brass = 101, Ebony = 225, BrassShade = 98,
        // (the gallery's walnut, as its handrail's -- BallroomProps.Kit's -- for the horn players' risers)
        RiserWood = 1 * 16 + 3;

    private static readonly Dictionary<int, int> Tops = new()
    {
        [Black] = 52, [Satin] = 53, [ShirtWhite] = 63, [Pearl] = 63, [Ivory] = 47, [Rose] = 79, [Emerald] = 141, [Gold] = 109, [Lilac] = 222,
        [SkyBlue] = 207, [Crimson] = 75, [Teal] = 157, [Royal] = 202, [Silver] = 61, [Plum] = 218, [Wine] = 72, [Peach] = 94, [Walnut] = 89,
        [Brass] = 108, [Ebony] = 230, [Silk] = 56, [BrassShade] = 104, [RiserWood] = 26,
    };

    // The body with each point's share of the light no more than its polygons' colours allow (each lit to its top at most: the ramp's
    // end, or lower for the dark ones)
    internal static byte[] Settled(byte[] body)
    {
        var p = PalaceTorturers.Parts.Read(body);
        var cap = Enumerable.Repeat(float.MaxValue, p.Points.Count).ToArray();
        foreach (var q in Polygons(p))
        {
            if ((q.Type & 0xFF) > 7) continue;
            var top = Tops.TryGetValue(q.Colour, out var t) ? t : q.Colour | 15;
            var share = MathF.Max(0, top - q.Colour) / 9.4f;
            foreach (var i in q.Points) if (i < cap.Length) cap[i] = MathF.Min(cap[i], share);
        }
        for (var i = 0; i < cap.Length && i < p.Normals.Count; i++)
        {
            if (cap[i] == float.MaxValue) continue;
            var (x, y, z, bone) = p.Normals[i];
            var length = MathF.Sqrt(x * x + y * y + z * z);
            var most = 10240 * cap[i];
            if (length <= most || length < 1) continue;
            var f = most / length;
            p.Normals[i] = ((short)MathF.Round(x * f), (short)MathF.Round(y * f), (short)MathF.Round(z * f), bone);
        }
        return p.Write();
    }

    public enum Dress { TailCoat, Gown, Livery }

    // How someone is dressed: the dress, its colour (a gown's, a coat's), sleeves to the wrist (a gown's; a concert one's), long gloves (a
    // gown's, or the waiter's and the master of ceremonies' white ones), bare feet (the kinds that go barefoot), no shirt front (a Sphero's
    // face is where it would be), the skin's colour (-1: the face's own, the ramp its hands are in); the waist, collar and neckline's
    // heights and the skirt's fullness (0: from the body); colours swapped where the body keeps its own (a cap made hair: (From, To) pairs);
    // the face on the body (a Franco's: the collar below it, all above kept as it is); what it carried in the game hidden -- its polygons of
    // these colours, or on these bones (a ticket in the hand, a stack of plates)
    public sealed record Look(Dress Dress, int Colour = Black, bool Sleeves = false, int Gloves = -1, bool Barefoot = false, bool NoShirt = false,
        int Skin = -1, float Waist = 0, float Collar = 0, float Neckline = 0, float Hem = 0, float Fullness = 1, bool NoTails = false,
        (int From, int To)[]? Swap = null, bool FaceOnBody = false, int[]? Hide = null, int[]? HideBones = null, int Lean = 0);

    // A bone's part of the body (from its rig)
    private enum Part { Other, Head, Neck, Torso, Hips, Upper, Fore, Hand, Thigh, Shin, Foot }

    private static Part[] PartsOf(PalaceTorturers.Parts p, Rig r)
    {
        var n = p.Bones.Count;
        var part = new Part[n];
        var children = Enumerable.Range(0, n).Select(b => Enumerable.Range(0, n).Where(c => p.Bones[c].Parent == b).ToList()).ToArray();
        void Mark(int b, Part what, bool down = true)
        {
            if (b < 0) return;
            part[b] = what;
            if (down) foreach (var c in children[b]) Mark(c, what);
        }
        // (the spine from the root to the shoulders: torso; the head and all on it; the limbs, top down, each part's bones below it its own)
        for (var b = r.Shoulders; b > 1; b = p.Bones[b].Parent) part[b] = Part.Torso;
        Mark(r.Head, Part.Head);
        if (r.Neck >= 0) part[r.Neck] = Part.Neck;
        foreach (var leg in new[] { r.LegL, r.LegR })
        {
            Mark(leg[0], Part.Thigh); Mark(leg[1], Part.Shin); Mark(leg[2], Part.Foot);
        }
        foreach (var arm in new[] { r.ArmL, r.ArmR }.Where(a => a.Length == 3))
        {
            Mark(arm[0], Part.Upper); Mark(arm[1], Part.Fore); Mark(arm[2], Part.Hand);
            // (a forearm's other children -- a Wannie's fingers -- its hand)
            foreach (var c in children[arm[1]].Where(c => c != arm[2])) Mark(c, Part.Hand);
        }
        part[r.Hips] = Part.Hips;
        if (r.Head == r.Hips) part[r.Hips] = Part.Hips;
        return part;
    }

    // The polygons of a body: their points, colour (low byte), type, block and record
    private sealed record Poly(int[] Points, int Colour, int Type, int Block, int Record);

    private static List<Poly> Polygons(PalaceTorturers.Parts p)
    {
        var list = new List<Poly>();
        for (var b = 0; b < p.Blocks.Count; b++)
        {
            var (type, records) = p.Blocks[b];
            if ((type & 0x4000) != 0) continue;
            var n = (type & 0x8000) != 0 ? 4 : 3;
            for (var k = 0; k < records.Count; k++)
                list.Add(new Poly(Enumerable.Range(0, n).Select(j => (int)BinaryPrimitives.ReadUInt16LittleEndian(records[k].AsSpan(j * 2))).ToArray(),
                    BinaryPrimitives.ReadUInt16LittleEndian(records[k].AsSpan(8)) & 0xFF, type, b, k));
        }
        return list;
    }

    // Each polygon recoloured (its new colour; null drops it), the textured ones made plain Gouraud-lit ones of their colour if recoloured
    private static void Recolour(PalaceTorturers.Parts p, Func<Poly, int?> colour)
    {
        var polys = Polygons(p);
        var plain = new Dictionary<int, List<byte[]>>();
        var drop = new HashSet<(int, int)>();
        foreach (var q in polys)
        {
            var c = colour(q);
            var record = p.Blocks[q.Block].Records[q.Record];
            if (c is null) { drop.Add((q.Block, q.Record)); continue; }
            if (c.Value == q.Colour) continue;
            var old = BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(8));
            if ((q.Type & 0xFF) <= 7) { BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), (ushort)((old & 0xFF00) | c.Value)); continue; }
            var r12 = record[..12];
            BinaryPrimitives.WriteUInt16LittleEndian(r12.AsSpan(8), (ushort)(0x1000 | c.Value));
            var to = (q.Type & 0x8000) | 4;
            if (!plain.TryGetValue(to, out var list)) plain[to] = list = new();
            list.Add(r12);
            drop.Add((q.Block, q.Record));
        }
        for (var b = 0; b < p.Blocks.Count; b++)
        {
            var (type, records) = p.Blocks[b];
            p.Blocks[b] = (type, records.Where((_, k) => !drop.Contains((b, k))).ToList());
        }
        foreach (var (type, list) in plain) p.Blocks.Add((type, list));
    }

    // ---- the body's measures (as it stands) ---------------------------------------------------------------------------------------

    // Heights and depths the clothes go by: the waist (between the hips and the torso), the collar (the shoulders' top), the knees; the
    // body's half width and its front and back at a height (its points within `band` of it, of the bones given)
    private sealed class Measures
    {
        public float Waist, Collar, Knee, Shoulder, Height, Neck;
        public required Vector3[] World;
        public required int[] BoneOf;
        public (float Half, float Front, float Back, float Middle) At(float y, Func<int, bool> bones, float band = 60)
        {
            var near = Enumerable.Range(0, World.Length).Where(i => bones(BoneOf[i]) && MathF.Abs(World[i].Y - y) < band).Select(i => World[i]).ToList();
            if (near.Count == 0) near = Enumerable.Range(0, World.Length).Where(i => bones(BoneOf[i])).Select(i => World[i]).ToList();
            if (near.Count == 0) return (100, 60, -60, 0);
            return (near.Max(v => MathF.Abs(v.X)), near.Max(v => v.Z), near.Min(v => v.Z), (near.Max(v => v.Z) + near.Min(v => v.Z)) / 2);
        }
        // the body's skin round its middle at a height: how far out its points are, angle by angle (0: +z, its front; 90: +x)
        public float Radius(float y, float deg, Func<int, bool> bones, float zMid, float band = 70)
        {
            var best = 0f;
            for (var i = 0; i < World.Length; i++)
            {
                if (!bones(BoneOf[i]) || MathF.Abs(World[i].Y - y) > band) continue;
                var v = World[i];
                var a = MathF.Atan2(v.X, v.Z - zMid) * 180 / MathF.PI;
                var d = MathF.Abs(a - deg); d = MathF.Min(d, 360 - d);
                if (d > 40) continue;
                var r = new Vector2(v.X, v.Z - zMid).Length() * MathF.Cos(d * MathF.PI / 180);
                best = MathF.Max(best, r);
            }
            return best;
        }
    }

    private static Measures Measure(PalaceTorturers.Parts p, Rig r, Look look)
    {
        var w = p.World();
        var boneOf = p.Points.Select(q => q.Bone).ToArray();
        float Pivot(int b) => b <= 0 ? 0 : w[p.Bones[b].Pivot].Y;
        float TopOf(int b) => Enumerable.Range(p.StartOf(b), p.Bones[b].Count).Select(i => w[i].Y).DefaultIfEmpty(Pivot(b)).Max();
        var hipsTop = TopOf(r.Hips);
        var thigh = Pivot(r.LegL[0]);
        var shoulder = r.ArmL.Length == 3 ? Pivot(r.ArmL[0]) : Pivot(r.Head);
        var m = new Measures { World = w, BoneOf = boneOf, Height = w.Max(v => v.Y) };
        // (the waist: the hips' top -- unless the hips are the whole round body, a Sphero's: then a little above the legs' tops)
        m.Waist = look.Waist > 0 ? look.Waist : r.Hips == r.Torso || hipsTop > shoulder - 40 ? thigh + (shoulder - thigh) * 0.25f : MathF.Min(hipsTop, thigh + (shoulder - thigh) * 0.45f);
        m.Shoulder = shoulder;
        m.Collar = look.Collar > 0 ? look.Collar : r.Head == r.Shoulders || r.Head == r.Torso ? shoulder : MathF.Max(shoulder, TopOf(r.Shoulders) - 25);
        m.Neck = r.Head > 0 ? Pivot(r.Head) : m.Collar;
        m.Knee = r.LegL[1] >= 0 ? Pivot(r.LegL[1]) : thigh * 0.45f;
        return m;
    }

    // ---- dressing -------------------------------------------------------------------------------------------------------------------

    // The body dressed (as it stands, for the standing; `seated`: the pose it sits in, the skirt laid over its lap): its bytes
    internal static byte[] Dressed(byte[] source, Rig r, Look look, Func<Skeleton, List<(int Type, Vector3 Value)>>? seated = null, int[]? dropFrom = null,
        Action<PalaceTorturers.Parts, GridGirl.Edit, Skeleton>? extra = null)
    {
        var p = PalaceTorturers.Parts.Read(source);
        if (dropFrom is { Length: > 0 })
        {
            var e0 = new GridGirl.Edit(p);
            e0.DropBonesFrom(dropFrom.Min());
            p = PalaceTorturers.Parts.Read(e0.Finish());
        }
        var part = PartsOf(p, r);
        var w = p.World();
        var m = Measure(p, r, look);
        var polys = Polygons(p);
        Vector3 Middle(Poly q) => q.Points.Select(i => w[i]).Aggregate(Vector3.Zero, (a, b) => a + b) / q.Points.Length;
        int PartOf(Poly q) => (int)part[p.Points[q.Points[0]].Bone];
        // (the skin: the face's colour in the ramp the hands are in; the hands' own if the face has none there)
        int Dominant(IEnumerable<Poly> qs) => qs.GroupBy(q => q.Colour).OrderByDescending(g => g.Count()).Select(g => g.Key).DefaultIfEmpty(-1).First();
        var handPolys = polys.Where(q => PartOf(q) == (int)Part.Hand).ToList();
        var hand = Dominant(handPolys);
        var face = polys.Where(q => PartOf(q) == (int)Part.Head).ToList();
        var skin = look.Skin >= 0 ? look.Skin : hand >= 0 && face.Any(q => q.Colour / 16 == hand / 16) ? Dominant(face.Where(q => q.Colour / 16 == hand / 16)) : hand >= 0 ? hand : Dominant(face);
        // (a forearm with no hand of its own: its far end is the hand -- its polygons there keep their colour, or take the gloves')
        bool HandEnd(Poly q, int[] arm)
        {
            if (arm.Length < 3 || arm[2] >= 0) return false;
            var elbow = w[p.Bones[arm[1]].Pivot];
            var far = Enumerable.Range(p.StartOf(arm[1]), p.Bones[arm[1]].Count).Select(i => Vector3.Distance(w[i], elbow)).DefaultIfEmpty(1).Max();
            return Vector3.Distance(Middle(q), elbow) > far * 0.6f;
        }
        bool AnyHandEnd(Poly q) => HandEnd(q, r.ArmL) || HandEnd(q, r.ArmR);
        var coat = look.Dress == Dress.Livery ? Crimson : look.Dress == Dress.TailCoat ? look.Colour : Black;
        // (a face on the body -- a Franco's, its skin in the hands' ramp on the body's front -- the collar just under it, the face kept)
        var faceLine = float.MaxValue;
        if (look.FaceOnBody && hand >= 0)
        {
            var onFace = polys.Where(q => (Part)PartOf(q) == Part.Torso && q.Colour / 16 == hand / 16 && Middle(q).Z > 0 && Middle(q).Y > m.Waist).ToList();
            // (and its eyes: the small bones on its body's front in its upper half -- the face goes a little below them)
            var torsoTop = Enumerable.Range(p.StartOf(r.Torso), p.Bones[r.Torso].Count).Select(i => w[i].Y).DefaultIfEmpty(m.Collar).Max();
            var eyes = Enumerable.Range(0, p.Bones.Count).Where(b => p.Bones[b].Parent == r.Torso && part[b] == Part.Other && p.Bones[b].Count is > 0 and <= 6)
                .Select(b => Enumerable.Range(p.StartOf(b), p.Bones[b].Count).Select(i => w[i]).ToList())
                .Where(v => v.Average(x => x.Z) > 0 && v.Average(x => x.Y) > (m.Waist + torsoTop) / 2).ToList();
            // (a Franco's face reaches from its eyes a little over half way down to its waist: its mouth under them; with no eyes found, its
            // skin's lowest on its front)
            if (eyes.Count > 0) faceLine = eyes.Min(v => v.Min(x => x.Y)) is var low ? low - 0.55f * (low - m.Waist) : faceLine;
            else if (onFace.Count > 0) faceLine = onFace.Min(q => q.Points.Min(i => w[i].Y));
            if (faceLine < float.MaxValue && look.Collar <= 0) m.Collar = faceLine - 10;
        }
        // (a Franco in a tail coat: the coat cut for its cylinder -- BallroomDancers.FrancoCoat -- its face kept from its mouth up)
        var cut = look.FaceOnBody && look.Dress != Dress.Gown && hand >= 0 ? FrancoCutOf(p, r, m, w, part, seated is not null) : null;
        if (cut is not null) faceLine = cut.Face;
        var neckline = look.Neckline > 0 ? look.Neckline : m.Collar - (m.Collar - m.Waist) * 0.28f;
        int Own(Poly q)
        {
            foreach (var (from, to) in look.Swap ?? Array.Empty<(int, int)>()) if (from == q.Colour) return to;
            return q.Colour;
        }
        Recolour(p, q0 =>
        {
            if (look.Hide?.Contains(q0.Colour) == true || look.HideBones?.Contains(p.Points[q0.Points[0]].Bone) == true) return null;
            var q = q0 with { Colour = Own(q0) };
            var c = Middle(q);
            var what = (Part)PartOf(q);
            if (cut is not null)
            {
                // (a Franco's coat: what it covers goes, and the arms' sticks inside the sleeves; the face kept, the hair above the coat;
                // anything left in the opening behind the shirt white, the rest the coat's -- its trousers' -- colour)
                switch (what)
                {
                    case Part.Torso or Part.Hips:
                    {
                        if (q.Points.All(i => cut.Covers(w[i]))) return null;
                        var deg = MathF.Abs(cut.Angle(c));
                        if (c.Y > cut.Face && deg < cut.Open(c.Y) + 10) return q.Colour;
                        if (c.Y > cut.Top) return q.Colour;
                        return deg < cut.Open(c.Y) && c.Y > cut.Bottom ? ShirtWhite : coat;
                    }
                    case Part.Upper: return null;
                    case Part.Fore: return AnyHandEnd(q) ? (look.Gloves >= 0 ? look.Gloves : q.Colour) : null;
                    // (what hangs from the body below the face and off its front -- a sash's end at the hip -- is under the coat or its tails)
                    case Part.Other when p.Bones[p.Points[q.Points[0]].Bone].Parent is var up && (up == r.Torso || up == r.Hips)
                                         && c.Y < cut.Face && MathF.Abs(cut.Angle(c)) >= cut.Open(c.Y):
                        return null;
                }
            }
            if (look.Dress != Dress.Gown)
            {
                return what switch
                {
                    Part.Torso when c.Y > faceLine => q.Colour,
                    Part.Torso or Part.Hips or Part.Upper or Part.Thigh or Part.Shin => r.Hips == r.Head && c.Y > m.Waist + (m.Shoulder - m.Waist) * 0.6f ? q.Colour : coat,
                    Part.Fore => AnyHandEnd(q) ? (look.Gloves >= 0 ? look.Gloves : q.Colour) : coat,
                    Part.Hand => look.Gloves >= 0 ? look.Gloves : q.Colour,
                    Part.Foot => look.Barefoot ? q.Colour : Black,
                    _ => q.Colour,
                };
            }
            return what switch
            {
                Part.Torso when r.Hips == r.Head || r.Torso == r.Head => c.Y < m.Waist + (m.Shoulder - m.Waist) * 0.55f ? look.Colour : q.Colour,
                Part.Torso when c.Y > faceLine => q.Colour,
                Part.Torso => c.Y > neckline && !look.Sleeves ? skin : look.Colour,
                Part.Hips => r.Hips == r.Head && c.Y > m.Waist + (m.Shoulder - m.Waist) * 0.55f ? q.Colour : look.Colour,
                Part.Thigh or Part.Shin => look.Colour,
                Part.Upper => look.Sleeves ? look.Colour : skin,
                Part.Fore => AnyHandEnd(q) ? (look.Gloves >= 0 ? look.Gloves : q.Colour) : look.Sleeves ? look.Colour : look.Gloves >= 0 ? look.Gloves : skin,
                Part.Hand => look.Gloves >= 0 ? look.Gloves : q.Colour,
                Part.Foot => look.Barefoot ? q.Colour : look.Colour,
                _ => q.Colour,
            };
        });

        // (the clothes plain: the lines drawn on the body's own -- a uniform's lacing, a swimsuit's edges, shoes' laces -- go; the face's
        // stay, and a Franco's, whose face is on its body)
        {
            bool Clothes(int point) => part[p.Points[point].Bone] is not (Part.Head or Part.Neck or Part.Hand) && !(look.FaceOnBody && w[point].Y > faceLine);
            p.Lines = p.Lines.Chunk(8).Where(l => !Clothes(BinaryPrimitives.ReadUInt16LittleEndian(l.AsSpan(4))) &&
                !Clothes(BinaryPrimitives.ReadUInt16LittleEndian(l.AsSpan(6)))).SelectMany(l => l).ToArray();
            p.LineCount = p.Lines.Length / 8;
        }

        // ---- the things made on it, where the body has them as it stands (or sits)
        var k = new Skeleton(p);
        var pose = seated?.Invoke(k);
        var s = k.Pose(pose ?? Enumerable.Range(0, k.Bones).Select(_ => (0, Vector3.Zero)).ToList());
        var e = new GridGirl.Edit(p);
        bool Body(int b) => part[b] is Part.Torso or Part.Hips or Part.Neck;
        // (a Franco's tail coat: cut for its cylinder, all of it made there; a Franco lady's bodice: a wrap round her body from the waist to
        // under her face, its polygons there too tall to cut)
        var wrapped = look.FaceOnBody && faceLine < float.MaxValue;
        // (a head floating over its body -- a Mosquibee's -- joined to it by a neck, the collar and tie on that: BallroomDancers.Necks)
        var neck = FloatingNeck(p, r, w, polys);
        if (cut is not null) FrancoCoat(e, p, r, cut, coat, ShirtWhite, look.Gloves >= 0 ? look.Gloves : hand, pose is not null, look.Lean);
        else
        {
            if (wrapped) Wrap(e, r, m, faceLine - 4, look.Dress == Dress.Gown ? look.Colour : coat, look.Dress != Dress.Gown && !look.NoShirt);
            if (look.Dress != Dress.Gown)
            {
                if (!look.NoShirt && !wrapped) ShirtFront(p, e, w, part, m, look);
                if (neck is null) BowTie(e, r, m, w, part, look);
                if (!look.NoTails) CoatTails(e, r, m, coat, look);
                if (look.Dress == Dress.Livery) Buttons(e, r, m, w, part);
            }
            else if (pose is null) Skirt(e, r, m, look, Body);
            else LapSkirt(e, k, s, r, m, look);
        }
        if (neck is not null) Neck(e, neck, skin, coat, look.Dress == Dress.Gown);
        extra?.Invoke(p, e, k);
        return e.Finish();
    }

    // ---- a wrap: a band round the body from the waist to `top`, sixteen round, a little off it -- a Franco's coat (its front a white
    // shirt in a V, wide at the top, to a point at the waist) or a Franco lady's bodice
    private static void Wrap(GridGirl.Edit e, Rig r, Measures m, float top, int colour, bool shirt)
    {
        const int Round = 16;
        bool Torso(int b) => b == r.Torso || b == r.Hips || b == r.Shoulders;
        var bottom = m.Waist - 10;
        if (top < bottom + 40) return;
        var zMid = m.At((bottom + top) / 2, Torso, 400).Middle;
        var heights = new[] { bottom, bottom + (top - bottom) * 0.5f, top };
        var rings = heights.Select(y => e.Add(r.Torso, Enumerable.Range(0, Round).Select(j =>
        {
            var deg = j * 360f / Round;
            var a = deg * MathF.PI / 180;
            var rad = MathF.Max(m.Radius(y, deg > 180 ? deg - 360 : deg, Torso, zMid, 320), 40) + 10;
            return new Vector3(MathF.Sin(a) * rad, y, zMid + MathF.Cos(a) * rad);
        }).ToArray())).ToList();
        for (var i = 0; i + 1 < rings.Count; i++)
        {
            // (the shirt's V: narrow at the waist, wide under the face)
            var half = i == 0 ? 13f : 36f;
            for (var j = 0; j < Round; j++)
            {
                var j2 = (j + 1) % Round;
                var quad = new[] { rings[i][j], rings[i][j2], rings[i + 1][j2], rings[i + 1][j] };
                var mid = quad.Select(e.World).Aggregate(Vector3.Zero, (acc, v) => acc + v) / 4;
                var deg = MathF.Atan2(mid.X, mid.Z - zMid) * 180 / MathF.PI;
                e.Face(quad, shirt && MathF.Abs(deg) < half ? ShirtWhite : colour, new Vector3(mid.X, 0, mid.Z - zMid));
            }
        }
    }

    // ---- the shirt front: the chest's own polygons that face forward, cut to a V (the collar's width at the top, to a point at the
    // waist) and lifted a little off them -- inside each polygon's outline and nearer, so the engine draws it after the coat under it
    private static void ShirtFront(PalaceTorturers.Parts p, GridGirl.Edit e, Vector3[] w, Part[] part, Measures m, Look look)
    {
        var top = m.Collar - 6;
        var bottom = m.Waist + (m.Collar - m.Waist) * 0.12f;
        var half = MathF.Max(28, m.At(top, b => part[b] is Part.Torso or Part.Neck, 80).Half * 0.42f);
        var slope = half / MathF.Max(1, top - bottom);
        // (the V: under the collar, above the point, inside its two sides -- each a plane n.v <= d)
        var planes = new (Vector3 N, float D)[]
        {
            (Vector3.UnitY, top), (-Vector3.UnitY, -bottom),
            (Vector3.Normalize(new Vector3(1, -slope, 0)), Vector3.Dot(Vector3.Normalize(new Vector3(1, -slope, 0)), new Vector3(0, bottom, 0))),
            (Vector3.Normalize(new Vector3(-1, -slope, 0)), Vector3.Dot(Vector3.Normalize(new Vector3(-1, -slope, 0)), new Vector3(0, bottom, 0))),
        };
        foreach (var q in Polygons(p))
        {
            var bone = p.Points[q.Points[0]].Bone;
            if (part[bone] is not (Part.Torso or Part.Hips or Part.Neck)) continue;
            var at = q.Points.Select(i => w[i]).ToArray();
            var n = PalaceTorturers.Newell(at);
            if (n.LengthSquared() < 1e-6f) continue;
            n = Vector3.Normalize(n);
            if (n.Z < 0.25f) continue;
            var piece = at.ToList();
            foreach (var (pn, d) in planes) { piece = Clip(piece, pn, d); if (piece.Count < 3) break; }
            if (piece.Count < 3 || Area(piece) < 8) continue;
            var ids = piece.Select(v => e.Add(p.Points[q.Points.MinBy(i => Vector3.DistanceSquared(w[i], v))].Bone, new[] { v + n * 3 })[0]).ToList();
            for (var k = 1; k + 1 < ids.Count; k += 2)
                e.Face(k + 2 < ids.Count ? new[] { ids[0], ids[k], ids[k + 1], ids[k + 2] } : new[] { ids[0], ids[k], ids[k + 1] }, ShirtWhite, n);
        }
    }

    // ---- the bow tie at the collar's front: a knot and two wings, each wing a rounded wedge (a ring of six round its middle, closed at
    // its tip by a smaller ring) -- black, white for the livery
    private static void BowTie(GridGirl.Edit e, Rig r, Measures m, Vector3[] w, Part[] part, Look look)
    {
        var bone = r.Neck >= 0 && r.Neck != r.Head ? r.Shoulders : r.Shoulders;
        var y = m.Collar - 14;
        if (look.NoShirt) y = m.Waist + (m.Shoulder - m.Waist) * 0.5f;
        var at = m.At(y, b => part[b] is Part.Torso or Part.Neck or Part.Hips, 50);
        var size = Math.Clamp(at.Half * 0.22f, 16, 34);
        var centre = new Vector3(0, y, at.Front + 6);
        var colour = look.Dress == Dress.Livery ? ShirtWhite : Satin;
        // (a ring of six round an axis along x, of half height h and half depth d)
        Vector3[] Ring(float x, float h, float d) => Enumerable.Range(0, 6).Select(k => centre + new Vector3(x, h * MathF.Cos(k * MathF.PI / 3), d * MathF.Sin(k * MathF.PI / 3))).ToArray();
        var knotL = e.Add(bone, Ring(size * 0.22f, size * 0.32f, size * 0.22f));
        var knotR = e.Add(bone, Ring(-size * 0.22f, size * 0.32f, size * 0.22f));
        foreach (var side in new[] { 1f, -1f })
        {
            var inner = side > 0 ? knotL : knotR;
            var mid = e.Add(bone, Ring(side * size * 0.75f, size * 0.62f, size * 0.24f));
            var tip = e.Add(bone, Ring(side * size * 1.15f, size * 0.5f, size * 0.16f));
            Tube(e, inner, mid, colour, centre, side);
            Tube(e, mid, tip, colour, centre, side);
            Cap(e, tip, colour, new Vector3(side, 0, 0));
        }
        Tube(e, knotR, knotL, colour, centre, 1);
    }

    // The sides between two rings of as many points, each side facing away from the line through `centre` along x (a tube along x)
    private static void Tube(GridGirl.Edit e, int[] a, int[] b, int colour, Vector3 centre, float side)
    {
        for (var k = 0; k < a.Length; k++)
        {
            var quad = new[] { a[k], a[(k + 1) % a.Length], b[(k + 1) % b.Length], b[k] };
            var mid = quad.Select(e.World).Aggregate(Vector3.Zero, (s, v) => s + v) / 4;
            var outward = mid - centre; outward.X = 0;
            e.Face(quad, colour, outward.LengthSquared() > 1e-4f ? outward : Vector3.UnitY);
        }
    }

    private static void Cap(GridGirl.Edit e, int[] ring, int colour, Vector3 facing)
    {
        // (a fan of quads and a last triangle, all facing the same way)
        for (var k = 1; k + 1 < ring.Length; k += 2)
            e.Face(k + 2 < ring.Length ? new[] { ring[0], ring[k], ring[k + 1], ring[k + 2] } : new[] { ring[0], ring[k], ring[k + 1] }, colour, facing);
    }

    // ---- the coat-tails: two from the back of the waist to the back of the knees, each a tapering slab with rounded edges (rings of six
    // across it, four down), a little apart and flaring out, on the hips (they swing with them)
    private static void CoatTails(GridGirl.Edit e, Rig r, Measures m, int colour, Look look)
    {
        bool Lower(int b) => b == r.Hips || r.LegL.Contains(b) || r.LegR.Contains(b) || b == r.Torso;
        var top = m.Waist + 10;
        var bottom = MathF.Max(m.Knee + 10, top - (m.Collar - m.Waist) * 1.3f);
        if (bottom > top - 60) bottom = top - 60;
        var waist = m.At(top, Lower, 60);
        foreach (var side in new[] { 1f, -1f })
        {
            var rings = new List<int[]>();
            for (var k = 0; k <= 3; k++)
            {
                var t = k / 3f;
                var y = top + (bottom - top) * t;
                var at = m.At(y, b => b == r.Hips || r.LegL.Contains(b) || r.LegR.Contains(b), 50);
                var back = MathF.Min(at.Back, waist.Back + 10) - 10 - 14 * t;
                var half = MathF.Max(18, waist.Half * (0.42f - 0.12f * t));
                var x = side * (MathF.Max(half + 6, waist.Half * 0.48f) + 10 * t);
                var thick = 9f;
                rings.Add(e.Add(r.Hips, Enumerable.Range(0, 6).Select(j =>
                {
                    var a = j * MathF.PI / 3;
                    return new Vector3(x + half * MathF.Cos(a), y, back + thick * MathF.Sin(a) * (MathF.Abs(MathF.Cos(a)) > 0.9f ? 0.6f : 1f));
                }).ToArray()));
            }
            for (var k = 0; k + 1 < rings.Count; k++)
                for (var j = 0; j < 6; j++)
                {
                    var quad = new[] { rings[k][j], rings[k][(j + 1) % 6], rings[k + 1][(j + 1) % 6], rings[k + 1][j] };
                    var mid = quad.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / 4;
                    var axis = (rings[k].Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) + rings[k + 1].Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b)) / 12;
                    var outward = mid - axis; outward.Y = 0;
                    e.Face(quad, colour, outward);
                }
            Cap(e, rings[^1], colour, -Vector3.UnitY);
            Cap(e, rings[0], colour, Vector3.UnitY);
        }
    }

    // ---- the livery's gold buttons: two rows down the coat's front
    private static void Buttons(GridGirl.Edit e, Rig r, Measures m, Vector3[] w, Part[] part)
    {
        for (var k = 0; k < 3; k++)
        {
            var y = m.Collar - (m.Collar - m.Waist) * (0.3f + 0.22f * k);
            var at = m.At(y, b => part[b] is Part.Torso or Part.Hips, 40);
            foreach (var side in new[] { 1f, -1f })
                e.AddSphere(r.Shoulders, new Vector3(side * at.Half * 0.45f, y, at.Front + 4), 9, GoldTrim + 2);
        }
    }

    // ---- the skirt: a bell on the hips from the waist to just off the floor -- 20 round, 7 rings down; its hem fuller at the sides and
    // back than in front, folds in it every 60 degrees (lit, they read as folds); each ring as far out as the body is there and more
    public const int SkirtRound = 20, SkirtRings = 7;

    private static void Skirt(GridGirl.Edit e, Rig r, Measures m, Look look, Func<int, bool> body)
    {
        var top = m.Waist;
        var hemY = look.Hem > 0 ? look.Hem : 36;
        bool Under(int b) => b == r.Hips || r.LegL.Contains(b) || r.LegR.Contains(b) || body(b);
        var zMid = m.At(top, b => b == r.Hips || body(b), 60).Middle;
        // (the hem: a third of the body's height out, at least as far as the body is wide at the waist and a little more)
        var waistHalf = m.At(top, b => b == r.Hips || body(b), 60).Half;
        var hem = Math.Clamp(m.Height * 0.25f, 200, 400) * look.Fullness;
        hem = MathF.Max(hem, waistHalf + 120);
        var rings = new List<int[]>();
        for (var k = 0; k < SkirtRings; k++)
        {
            var t = k / (float)(SkirtRings - 1);
            var y = top + (hemY - top) * t;
            // (the bell: out quickly over the hips, then falling)
            var f = 1 - MathF.Pow(1 - t, 2.4f);
            rings.Add(e.Add(r.Hips, Enumerable.Range(0, SkirtRound).Select(j =>
            {
                var deg = j * 360f / SkirtRound;
                var a = deg * MathF.PI / 180;
                var inner = MathF.Max(m.Radius(y, deg > 180 ? deg - 360 : deg, Under, zMid), m.Radius(top, deg > 180 ? deg - 360 : deg, Under, zMid)) + 8;
                if (k == 0) inner = m.Radius(top, deg > 180 ? deg - 360 : deg, b => b == r.Hips || body(b), zMid) + 6;
                // (in front a little less full, at the back a little more)
                var shape = 0.78f + 0.22f * (1 - MathF.Cos(a)) / 2 + 0.12f * MathF.Max(0, -MathF.Cos(a));
                var fold = 1 + 0.045f * MathF.Cos(6 * a) * t;
                var radius = MathF.Max(inner, (waistHalf + 6) + (hem * shape - waistHalf - 6) * f) * fold;
                if (k == 0) radius = MathF.Max(inner, waistHalf * 0.6f);
                return new Vector3(MathF.Sin(a) * radius, y, zMid + MathF.Cos(a) * radius);
            }).ToArray()));
        }
        for (var k = 0; k + 1 < rings.Count; k++)
            for (var j = 0; j < SkirtRound; j++)
            {
                var quad = new[] { rings[k][j], rings[k][(j + 1) % SkirtRound], rings[k + 1][(j + 1) % SkirtRound], rings[k + 1][j] };
                var mid = quad.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / 4;
                var outward = new Vector3(mid.X, 0, mid.Z - zMid);
                // (facing out and, the bell's top, up: its slope)
                var down = (e.World(rings[k + 1][j]) - e.World(rings[k][j]));
                var around = e.World(rings[k][(j + 1) % SkirtRound]) - e.World(rings[k][j]);
                var n = Vector3.Cross(down, around);
                if (Vector3.Dot(n, outward) < 0) n = -n;
                e.Face(quad, look.Colour, n);
            }
    }

    // ---- sitting, the skirt laid over the lap: from the waist out over the hips to the seat, over the thighs to the knees and falling from
    // them to the floor in front; at the sides and back down to the seat's edge -- made where the sitting body has it, on its hips
    private static void LapSkirt(GridGirl.Edit e, Skeleton k, Skeleton.Posed s, Rig r, Measures m, Look look)
    {
        var hips = s.Origin[r.LegL[0]] * 0.5f + s.Origin[r.LegR[0]] * 0.5f;
        var knee = r.LegL[1] >= 0 ? (s.Origin[r.LegL[1]] + s.Origin[r.LegR[1]]) * 0.5f : hips + new Vector3(0, 0, 150);
        var waistY = hips.Y + (m.Waist - k.RestPivot(r.LegL[0]).Y);
        var all = k.All(s);
        var boneOf = k.Parts.Points.Select(q => q.Bone).ToArray();
        bool Lower(int b) => b == r.Hips || r.LegL.Contains(b) || r.LegR.Contains(b) || b == r.Torso;
        float Out(float y, float deg, float zMid)
        {
            var best = 0f;
            for (var i = 0; i < all.Length; i++)
            {
                if (!Lower(boneOf[i]) || MathF.Abs(all[i].Y - y) > 70) continue;
                var a = MathF.Atan2(all[i].X, all[i].Z - zMid) * 180 / MathF.PI;
                var d = MathF.Abs(a - deg); d = MathF.Min(d, 360 - d);
                if (d > 40) continue;
                best = MathF.Max(best, new Vector2(all[i].X, all[i].Z - zMid).Length() * MathF.Cos(d * MathF.PI / 180));
            }
            return best;
        }
        var zMid = hips.Z;
        var half = MathF.Max(Math.Abs(s.Origin[r.LegL[0]].X), 60) + 60;
        var lapFront = knee.Z + 40;
        var rings = new List<Vector3[]>();
        // (four rings, each round its angle: the waist, the hips at the seat, the lap's edge -- at the knees in front -- and the hem: in
        // front on the floor before the feet, at the sides and back a little over the seat's edge)
        for (var k2 = 0; k2 < 4; k2++)
        {
            rings.Add(Enumerable.Range(0, SkirtRound).Select(j =>
            {
                var deg = j * 360f / SkirtRound;
                var a = deg * MathF.PI / 180;
                var dir = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
                var front = MathF.Max(0, MathF.Cos(a));
                var waistR = Out(waistY, deg > 180 ? deg - 360 : deg, zMid) + 8;
                switch (k2)
                {
                    case 0: return new Vector3(0, waistY, zMid) + dir * MathF.Max(waistR, 40);
                    case 1:
                    {
                        var rr = MathF.Max(Out(hips.Y, deg > 180 ? deg - 360 : deg, zMid) + 14, half * (0.9f + 0.1f * front));
                        return new Vector3(0, hips.Y + 10, zMid) + dir * rr;
                    }
                    case 2:
                    {
                        var rr = half * 1.15f + (lapFront - zMid - half * 1.15f) * front * front;
                        var y = BallroomRoom.SeatTop - 10 + (knee.Y - BallroomRoom.SeatTop + 30) * front;
                        return new Vector3(MathF.Sin(a) * MathF.Max(rr * MathF.Abs(MathF.Sin(a)), half * 1.1f * MathF.Abs(MathF.Sin(a))), y, zMid + MathF.Cos(a) * rr);
                    }
                    default:
                    {
                        var rr = half * 1.3f + (lapFront + 60 - zMid - half * 1.3f) * front * front;
                        var y = (BallroomRoom.SeatTop - 70) * (1 - front * front) + 20 * front * front;
                        var fold = 1 + 0.05f * MathF.Cos(6 * a);
                        return new Vector3(MathF.Sin(a) * half * 1.3f * fold, y, zMid + MathF.Cos(a) * rr * (a < MathF.PI / 2 || a > MathF.PI * 1.5f ? fold : 1));
                    }
                }
            }).ToArray());
        }
        var ids = rings.Select(ring => e.Add(r.Hips, ring.Select(v => k.Standing(s, r.Hips, v)).ToArray())).ToList();
        for (var q = 0; q + 1 < ids.Count; q++)
            for (var j = 0; j < SkirtRound; j++)
            {
                var quad = new[] { ids[q][j], ids[q][(j + 1) % SkirtRound], ids[q + 1][(j + 1) % SkirtRound], ids[q + 1][j] };
                var pa = rings[q][j]; var pb = rings[q][(j + 1) % SkirtRound]; var pc = rings[q + 1][j];
                var n = Vector3.Cross(pc - pa, pb - pa);
                var mid = (pa + pb + pc) / 3;
                var outward = new Vector3(mid.X, 0, mid.Z - zMid) + Vector3.UnitY * 40;
                if (Vector3.Dot(n, outward) < 0) n = -n;
                // (made sitting, faced as it is there: Face winds by the standing places, so the facing goes back to standing too)
                e.Face(quad, look.Colour, k.StandingDirection(s, r.Hips, n));
            }
    }

    // The polygon's part on the plane's side n.v <= d (StellaThong's)
    private static List<Vector3> Clip(List<Vector3> poly, Vector3 n, float d)
    {
        var result = new List<Vector3>();
        for (var k = 0; k < poly.Count; k++)
        {
            var a = poly[k]; var b = poly[(k + 1) % poly.Count];
            float da = Vector3.Dot(n, a) - d, db = Vector3.Dot(n, b) - d;
            if (da <= 0) result.Add(a);
            if ((da < 0 && db > 0) || (da > 0 && db < 0)) result.Add(a + (b - a) * (da / (da - db)));
        }
        var clean = new List<Vector3>();
        foreach (var v in result) if (clean.Count == 0 || Vector3.DistanceSquared(clean[^1], v) > 1) clean.Add(v);
        if (clean.Count > 1 && Vector3.DistanceSquared(clean[0], clean[^1]) <= 1) clean.RemoveAt(clean.Count - 1);
        return clean;
    }

    private static float Area(List<Vector3> poly)
    {
        var sum = Vector3.Zero;
        for (var k = 1; k + 1 < poly.Count; k++) sum += Vector3.Cross(poly[k] - poly[0], poly[k + 1] - poly[0]);
        return sum.Length() / 2;
    }
}

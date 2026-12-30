using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen in his racing suit in every body of the game's that has him in his tunic, and Sendell's Medallion on none (the user, 2026-12-30:
// "Twinsen's body with the laser pistol shows him with a badly drawn version of sendells medalion around his neck, can we make sure none
// of his bodies contain the medalion please, can we also check that none of his bodies feature him in his tunic"). Until then the suit was
// his own body's (BODY.HQR 1) and the armed ones', which carried the tunic's medallion over as its fifteen lines; everything else of his
// was the tunic's shape -- the long skirt, the wide sleeves -- with its blue made the suit's colour, and four bodies were never touched.
// Here, in the game's own bodies (RawBody: all that isn't his clothes stays byte for byte -- a weapon, a crate, the scooter, the Dino-Fly):
//   - the tunic's polygons, its belt and shoes, the medallion and its cord out; the suit's points in, each on the bone that carries that
//     part of him there, posed as he is there: standing bodies and the ones made of his standing body's bones (the lift's cab, the rope)
//     by one fit of the whole figure (Standing), the others limb by limb from their joints (CitadelDressPoses);
//   - the bones that carried his tunic turn about the suit's joints from then on (their pivots the suit's: the everyday body's hips and
//     knees are higher than the tunic's);
//   - the wizard's robe stays the robe, only its medallion goes (WithoutMedallion).
// A body that has no medallion on it is left as it is: a second pass changes nothing.
internal static class CitadelDress
{
    // ---- Sendell's Medallion: eight lines end to end (the disc's rim) and, from one of its points, the cord up both sides of his neck

    // the lines of the medallion among a body's (their numbers); none: no medallion
    internal static HashSet<int> MedallionLines(IReadOnlyList<(int A, int B, int Colour)> lines)
    {
        var found = new HashSet<int>();
        foreach (var group in Enumerable.Range(0, lines.Count).GroupBy(i => lines[i].Colour))
        {
            var next = new Dictionary<int, List<int>>();
            void Join(int a, int b) { if (!next.TryGetValue(a, out var l)) next[a] = l = new(); l.Add(b); }
            foreach (var i in group) { Join(lines[i].A, lines[i].B); Join(lines[i].B, lines[i].A); }
            foreach (var start in next.Keys.Where(k => next[k].Count == 4))
            {
                bool Walk(int at, int from, int left) => left == 0 ? at == start : next[at].Any(n => n != from && (n != start || left == 1) && Walk(n, at, left - 1));
                bool Cord(int first) => next[first].Any(n => n != start && next[n].Any(m => m != first));
                if (!Walk(start, -1, 8) || next[start].Count(Cord) != 4) continue;
                // (all of that colour joined to it, and any line of another between two of its points: the cord's join behind his neck)
                var points = new HashSet<int> { start };
                var todo = new Queue<int>(); todo.Enqueue(start);
                while (todo.Count > 0) foreach (var n in next[todo.Dequeue()]) if (points.Add(n)) todo.Enqueue(n);
                for (var i = 0; i < lines.Count; i++) if (points.Contains(lines[i].A) && points.Contains(lines[i].B)) found.Add(i);
            }
        }
        return found;
    }
    internal static bool HasMedallion(Body body) => MedallionLines(body.Lines.Select(l => (l.A, l.B, l.Colour)).ToList()).Count > 0;
    internal static bool HasMedallion(RawBody body) => MedallionLines(body.Lines.Select(l => (l.A, l.B, l.Colour & 255)).ToList()).Count > 0;

    // The medallion taken out of a body and nothing else changed: its lines, and the disc's polygons (all of whose points are the disc's).
    // Null: it has none.
    internal static byte[]? WithoutMedallion(byte[] bytes)
    {
        var body = RawBody.Parse(bytes);
        return TakeMedallion(body) ? body.Write() : null;
    }
    internal static bool TakeMedallion(RawBody body)
    {
        var lines = MedallionLines(body.Lines.Select(l => (l.A, l.B, l.Colour & 255)).ToList());
        if (lines.Count == 0) return false;
        var points = lines.SelectMany(i => new[] { body.Lines[i].A, body.Lines[i].B }).ToHashSet();
        // (the disc's face has points inside the rim too, the Y drawn on it: all that the polygons along the rim -- two of its points
        // or more -- stand on)
        var rim = Rim(lines.Select(i => (body.Lines[i].A, body.Lines[i].B)).ToList());
        foreach (var p in body.Polys.Where(p => p.Points.Count(rim.Contains) >= 2).SelectMany(p => p.Points).ToList()) points.Add(p);
        body.Polys.RemoveAll(p => p.Points.All(points.Contains));
        body.Lines = body.Lines.Where((_, i) => !lines.Contains(i)).ToList();
        return true;
    }
    // the disc's rim among the medallion's lines: the eight points round from the one the cord comes to and back
    private static HashSet<int> Rim(List<(int A, int B)> lines)
    {
        var next = new Dictionary<int, List<int>>();
        void Join(int a, int b) { if (!next.TryGetValue(a, out var l)) next[a] = l = new(); l.Add(b); }
        foreach (var (a, b) in lines) { Join(a, b); Join(b, a); }
        foreach (var start in next.Keys.Where(k => next[k].Count == 4))
        {
            var path = new List<int> { start };
            bool Walk(int at, int from)
            {
                if (path.Count == 8) return next[at].Contains(start) && start != from;
                foreach (var n in next[at])
                {
                    if (n == from || path.Contains(n)) continue;
                    path.Add(n);
                    if (Walk(n, at)) return true;
                    path.RemoveAt(path.Count - 1);
                }
                return false;
            }
            if (Walk(start, -1)) return path.ToHashSet();
        }
        return new();
    }

    // ---- the suit put on

    // The suit's points into a body: `place` says where each of the suit's points goes with no pose and on which of the body's bones (null:
    // it stays out); the suit's polygons all of whose points went in follow (`wanted`: which of them at all, by number), smooth ones with
    // normals worked out from where they are now, the white and the dark flat as on his own body; its spheres (hands, hair) where `sphere`
    // gives them a size. `light`: how much of the light they take beside his own body's. `like`: a polygon of the body's whose kind the new
    // ones are to be (the Dome of the Slate's, environment-mapped). `copyOf`: for the suit's polygon of that number, a triangle or a quad,
    // a polygon of the body's to be the same as in all but its points (the burnt body's, textured). The numbers the suit's points got.
    internal static Dictionary<int, int> PutOn(RawBody body, Body suit, Func<int, (Vector3 At, int Bone)?> place, Func<int, bool>? wanted = null,
        Func<BodySphere, int?>? sphere = null, IEnumerable<int>? alsoPoints = null, float light = 1, RawBody.Poly? like = null, Func<int, bool, RawBody.Poly?>? copyOf = null)
    {
        var placed = new Dictionary<int, (Vector3 At, int Bone)>();
        for (var p = 0; p < suit.Vertices.Count; p++) if (place(p) is { } to) placed[p] = to;
        var faces = Enumerable.Range(0, suit.Faces.Count).Where(i => (wanted?.Invoke(i) ?? true) && suit.Faces[i].Points.All(placed.ContainsKey)).ToList();
        if (faces.Any(i => suit.Faces[i].Texture is not null)) throw new InvalidDataException("the suit has a textured polygon");
        var spheres = suit.Spheres.Where(s => placed.ContainsKey(s.Point)).Select(s => (Sphere: s, Radius: sphere is null ? s.Radius : sphere(s))).Where(s => s.Radius is not null).ToList();
        var used = faces.SelectMany(i => suit.Faces[i].Points).Concat(spheres.Select(s => s.Sphere.Point)).Concat((alsoPoints ?? []).Where(placed.ContainsKey)).Distinct().OrderBy(p => p).ToList();
        // (normals: every polygon's, by its area, shared among its points -- Body.VertexNormals, here where the points are now)
        var sum = new Dictionary<int, Vector3>();
        foreach (var i in faces)
        {
            var n = Palace.PalaceTorturers.Newell(suit.Faces[i].Points.Select(p => placed[p].At).ToArray());
            foreach (var p in suit.Faces[i].Points) sum[p] = sum.GetValueOrDefault(p) + n;
        }
        Vector3 Normal(int p)
        {
            var n = sum.GetValueOrDefault(p);
            if (n.LengthSquared() < 1e-9f) return Vector3.Zero;
            return Vector3.Normalize(n) * 10240 * (suit.LightScale is { } ls && p < ls.Length ? ls[p] : 1f) * light;
        }
        var cloth = faces.Where(i => suit.Faces[i].Material != 0).GroupBy(i => suit.Faces[i].Colour).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        var given = body.AddPoints(used.Select(p => (placed[p].Bone, placed[p].At, Normal(p))).ToList());
        var at = used.Select((p, k) => (p, k)).ToDictionary(x => x.p, x => given[x.k]);
        foreach (var i in faces)
        {
            var f = suit.Faces[i];
            var quad = f.Points.Length == 4;
            if (f.Points.Length is not (3 or 4)) throw new InvalidDataException("the suit has a polygon of more than four points");
            var poly = new RawBody.Poly { Points = f.Points.Select(p => at[p]).ToArray(), Colour = (ushort)f.Colour };
            if (copyOf?.Invoke(i, quad) is { } same)
            {
                if (same.Quad != quad) throw new InvalidDataException("a triangle to be made like a quad");
                poly.TypeWord = same.TypeWord; poly.Fourth = same.Fourth; poly.Colour = same.Colour; poly.Rest = same.Rest;
                poly.Normal = poly.Points[0];
            }
            else if (like is not null)
            {
                // (an environment-mapped polygon's handle is a triangle's fourth word, a quad's last)
                var handle = like.Quad ? BitConverter.ToUInt16(like.Rest, 2) : like.Fourth;
                var scale = BitConverter.ToUInt16(like.Rest, 0);
                // (its colour the light is added to: the stripes' white, near its ramp's end, would run into the next -- the cloth's)
                if (f.Material == 0) poly.Colour = (ushort)cloth;
                poly.TypeWord = like.TypeWord & 0x7FFF | (quad ? 32768 : 0);
                poly.Normal = poly.Points[0];
                poly.Fourth = quad ? (ushort)0 : handle;
                poly.Rest = quad ? BitConverter.GetBytes(scale).Concat(BitConverter.GetBytes(handle)).ToArray() : BitConverter.GetBytes(scale).Concat(new byte[2]).ToArray();
            }
            else poly.TypeWord = (quad ? 32768 : 0) | (f.Material == 0 ? 0 : 4);
            body.Polys.Add(poly);
        }
        foreach (var (s, radius) in spheres) body.Spheres.Add(new RawBody.Sphere { Colour = (ushort)s.Colour, Point = at[s.Point], Radius = radius!.Value });
        return at;
    }

    // ---- standing: a body made of his tunic body's own bones, all of them as they stand in it (or the whole figure moved, turned or
    // made a little bigger as one)

    // the tunic body's bones: the pelvis, the chest, the arms and hands, the legs, the head and hair; 17 and 18 the medallion's
    internal const int OwnBones = 19, LastWorn = 16, HandR = 5, HandL = 7;

    // The suit on a body that has the tunic body's bones as its bones `first` + 1 .. `first` + 18 (0 its bone 0: the lift's cab's, the rope's
    // holder's, or his own): everything on those bones out -- the tunic, his head and hands with it, the medallion -- and the whole of
    // `suit` in, placed as `tunic` (the game's tunic body, BODY.HQR 1 as it was) lies in the body: found from the points the two share.
    // What hangs from a hand (a weapon, a pick-axe, the balloons' strings) goes with the hand: the suit's sleeves are narrower than the
    // tunic's, its hands nearer his sides. Null: no medallion on it (done before).
    internal static byte[]? Standing(byte[] bytes, Body suit, Body tunic, int first = 0) =>
        Standing(bytes, suit, tunic, Enumerable.Range(0, OwnBones).Select(k => k == 0 ? 0 : k + first).ToArray());
    // (`bones`: for each of the tunic body's bones the body's bone that carries that part of him -- one of the body's may carry two: the
    // Mosquibee's guest's legs are two bones, both thighs and both shins)
    internal static byte[]? Standing(byte[] bytes, Body suit, Body tunic, int[] bones)
    {
        var body = RawBody.Parse(bytes);
        if (!HasMedallion(body) || bones.Length != OwnBones || body.Bones.Count <= bones.Max() || suit.Bones.Count != OwnBones || tunic.Bones.Count != OwnBones) return null;
        int Scene(int bone) => bones[bone];
        var his = Enumerable.Range(1, OwnBones - 1).Select(Scene).ToHashSet();
        // (the first of his bones on each of the body's: the one it hangs by)
        bool Leads(int k) => !Enumerable.Range(1, k - 1).Any(j => Scene(j) == Scene(k));
        // (how the tunic body lies in this one: from the bones of as many points)
        var tw = tunic.World();
        // (bone by bone: where the bone hangs and the middle of its points -- the hands apart: a glove's are its own)
        var pairs = new List<(Vector3 From, Vector3 To)>();
        Vector3 Middle(IEnumerable<Vector3> ps) => ps.Aggregate(Vector3.Zero, (sum, p) => sum + p) / ps.Count();
        for (var k = 2; k <= LastWorn; k++)
        {
            if (k is HandR or HandL || !Leads(k)) continue;
            var t = tunic.Bones[k]; var start = body.BoneStart(Scene(k)); var count = body.Bones[Scene(k)].Count;
            pairs.Add((tw[t.Pivot], body.World[body.Bones[Scene(k)].Pivot]));
            if (Math.Abs(count - t.Count) <= 2) pairs.Add((Middle(tw.Skip(t.Start).Take(t.Count)), Middle(body.World.Skip(start).Take(count))));
        }
        if (pairs.Count < 12) throw new InvalidDataException("not his tunic body's bones");
        var lie = pairs.Max(p => Vector3.Distance(p.From, p.To)) <= 6 ? Matrix4x4.Identity : Fit(pairs);
        // (a bone that carries two of his hangs by a joint of its own: the one or two pairs far off left out)
        var near = pairs.Where(p => Vector3.Distance(Vector3.Transform(p.From, lie), p.To) <= 20).ToList();
        if (near.Count < pairs.Count && near.Count >= pairs.Count - 2) { pairs = near; lie = Fit(pairs); }
        var off = pairs.Max(p => Vector3.Distance(Vector3.Transform(p.From, lie), p.To));
        if (off > 20) throw new InvalidDataException($"his tunic body's bones in a pose of their own ({off:0} off: {string.Join(" ", pairs.Select(p => $"{Vector3.Distance(Vector3.Transform(p.From, lie), p.To):0}"))})");
        var size = MathF.Cbrt(MathF.Abs(lie.GetDeterminant()));
        var sw = suit.World();
        int SuitBone(int p) => suit.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);

        // out: all that is on his bones only
        bool His(int p) => his.Contains(body.PointBone[p]);
        var like = body.Polys.FirstOrDefault(p => p.Env && p.Points.All(His));
        var hands = body.Spheres.Where(s => His(s.Point)).ToList();
        var shade = body.Normals.Where((_, p) => His(p)).Select(n => n.Length()).DefaultIfEmpty(1).Average()
                    / Math.Max(1f, RawNormalLength(tunic));
        // (and the tunic's polygons that reach onto a bone of the body's own: the darker tunic's skirt has flaps on four bones more)
        body.Polys.RemoveAll(p => p.Points.All(His) || p.Points.Any(His) && IsTunic(p.Colour));
        LastKept = body.Polys.Where(p => p.Points.Any(His)).GroupBy(p => p.Colour & 255).Select(g => $"{g.Key}x{g.Count()}").ToList();
        body.Lines.RemoveAll(l => His(l.A) && His(l.B));
        body.Spheres.RemoveAll(s => His(s.Point));

        // (what hangs from a hand: moved as far as the hand is)
        var handAt = new Dictionary<int, Vector3>();
        foreach (var hand in new[] { HandR, HandL })
        {
            var was = hands.Where(s => body.PointBone[s.Point] == Scene(hand)).Select(s => (Vector3?)body.World[s.Point]).FirstOrDefault();
            var now = suit.Spheres.Where(s => SuitBone(s.Point) == hand).Select(s => (Vector3?)Vector3.Transform(sw[s.Point], lie)).FirstOrDefault();
            if (was is { } a && now is { } b) handAt[Scene(hand)] = b - a;
        }
        var shifted = new HashSet<int>();
        for (var b = 1; b < body.Bones.Count; b++)
        {
            if (his.Contains(b)) continue;
            var root = b;
            while (root > 0 && !his.Contains(body.Bones[root].Parent)) root = body.Bones[root].Parent;
            if (root <= 0 || !handAt.TryGetValue(body.Bones[root].Parent, out var by)) continue;
            var start = body.BoneStart(b);
            for (var p = start; p < start + body.Bones[b].Count; p++) body.World[p] += by;
            if (b == root && His(body.Bones[b].Pivot) && shifted.Add(body.Bones[b].Pivot)) body.World[body.Bones[b].Pivot] += by;
        }

        // in: the suit, bone for bone; the bones turn about its joints
        var colours = hands.GroupBy(s => body.PointBone[s.Point]).ToDictionary(g => g.Key, g => g.First().Colour);
        var joints = Enumerable.Range(2, LastWorn - 1).Select(k => suit.Bones[k].Pivot).ToList();
        var at = PutOn(body, suit, p => SuitBone(p) is >= 1 and <= LastWorn and var k ? (Vector3.Transform(sw[p], lie), Scene(k)) : null,
            sphere: s => (int)MathF.Round(s.Radius * size), alsoPoints: joints, light: MathF.Abs(shade - 1) > 0.1f ? shade : 1, like: like);
        for (var k = 2; k <= LastWorn; k++)
            if (Leads(k) && at[suit.Bones[k].Pivot] is var joint && body.PointBone[joint] < Scene(k)) body.Bones[Scene(k)].Pivot = joint;
        // (a body whose hands and hair are another colour -- the Dome of the Slate's: the suit's the same)
        foreach (var s in body.Spheres.Where(s => at.ContainsValue(s.Point)))
            if (colours.TryGetValue(body.PointBone[s.Point], out var c)) s.Colour = c;
        return body.Write();
    }
    // the tunic's colours on him: its blue's ramp (192 lit; 162 and its like behind a glass), the belt's and the shoes' 80
    internal static bool IsTunic(int colour) => (colour & 255) is >= 192 and < 208 or 80;
    // (the polygons the last Standing left that still hold on to a point of his bones, by colour: a weapon's grip)
    internal static List<string> LastKept = new();

    // the mean length of a body's points' normals as stored (Body keeps them as shares of 10240)
    private static float RawNormalLength(Body b) => b.LightScale is { } ls ? ls.Average() * 10240 : 10240;

    // The affine map (as a matrix for Vector3.Transform) that takes each From nearest its To, by least squares
    internal static Matrix4x4 Fit(IReadOnlyList<(Vector3 From, Vector3 To)> pairs)
    {
        var a = new double[4, 4]; var rhs = new double[4, 3];
        foreach (var (from, to) in pairs)
        {
            var x = new double[] { from.X, from.Y, from.Z, 1 }; var y = new double[] { to.X, to.Y, to.Z };
            for (var i = 0; i < 4; i++)
            {
                for (var j = 0; j < 4; j++) a[i, j] += x[i] * x[j];
                for (var j = 0; j < 3; j++) rhs[i, j] += x[i] * y[j];
            }
        }
        for (var c = 0; c < 4; c++)
        {
            var best = c;
            for (var r = c + 1; r < 4; r++) if (Math.Abs(a[r, c]) > Math.Abs(a[best, c])) best = r;
            if (Math.Abs(a[best, c]) < 1e-9) throw new InvalidDataException("points too few or too flat to fit");
            for (var j = 0; j < 4; j++) (a[c, j], a[best, j]) = (a[best, j], a[c, j]);
            for (var j = 0; j < 3; j++) (rhs[c, j], rhs[best, j]) = (rhs[best, j], rhs[c, j]);
            for (var r = 0; r < 4; r++)
            {
                if (r == c) continue;
                var k = a[r, c] / a[c, c];
                for (var j = 0; j < 4; j++) a[r, j] -= k * a[c, j];
                for (var j = 0; j < 3; j++) rhs[r, j] -= k * rhs[c, j];
            }
        }
        float M(int i, int j) => (float)(rhs[i, j] / a[i, i]);
        return new Matrix4x4(M(0, 0), M(0, 1), M(0, 2), 0, M(1, 0), M(1, 1), M(1, 2), 0, M(2, 0), M(2, 1), M(2, 2), 0, M(3, 0), M(3, 1), M(3, 2), 1);
    }

    // ---- burnt

    // His burnt body (BODY.HQR 12: the tunic body's bones, every polygon the one burnt texture, his head and hair lumps of it, his hands
    // fists of it): the tunic's polygons out -- all with a point on his pelvis, chest, arms, legs or feet -- and the suit's shape in, each
    // of its polygons textured as one of those was; the head stays, and the fists, moved to the ends of the suit's sleeves. The
    // medallion's lines and its disc go. Null: no medallion on it.
    internal static byte[]? Burnt(byte[] bytes, Body suit, Body tunic)
    {
        var body = RawBody.Parse(bytes);
        if (!HasMedallion(body) || body.Bones.Count != OwnBones || suit.Bones.Count != OwnBones || tunic.Bones.Count != OwnBones) return null;
        var tw = tunic.World(); var sw = suit.World();
        for (var k = 2; k <= LastWorn; k++)
            if (Vector3.Distance(tw[tunic.Bones[k].Pivot], body.World[body.Bones[k].Pivot]) > 6) throw new InvalidDataException("not his tunic body's bones as they stand");
        int SuitBone(int p) => suit.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        bool Cloth(int bone) => bone is >= 1 and <= 13 and not (HandR or HandL) or > LastWorn;
        // (his neck stays with his head: its polygons reach down onto the chest's points, where the suit's collar is too)
        var out_ = body.Polys.Where(p => p.Points.Any(q => Cloth(body.PointBone[q])) && !p.Points.Any(q => body.PointBone[q] is >= 14 and <= LastWorn)).ToList();
        var triangles = out_.Where(p => !p.Quad && p.Type >= 8).ToList(); var quads = out_.Where(p => p.Quad && p.Type >= 8).ToList();
        if (triangles.Count == 0 || quads.Count == 0) throw new InvalidDataException("the burnt body's tunic is not textured");
        TakeMedallion(body);
        body.Polys.RemoveAll(out_.Contains);
        // (and the neck's foot, on the tunic's collar, a little down into the suit's: its collar sits lower at the back)
        foreach (var p in body.Polys.SelectMany(p => p.Points).Where(p => body.PointBone[p] == 3).Distinct().ToList()) body.World[p] -= new Vector3(0, NeckDown, 0);
        // (the fists: as far as the suit's hands are from the tunic's -- the tunic body's hand spheres' middles, the suit's)
        foreach (var hand in new[] { HandR, HandL })
        {
            var was = tunic.Spheres.Where(sp => tunic.Bones.FindIndex(b => sp.Point >= b.Start && sp.Point < b.Start + b.Count) == hand).Select(sp => (Vector3?)tw[sp.Point]).FirstOrDefault();
            var now = suit.Spheres.Where(sp => SuitBone(sp.Point) == hand).Select(sp => (Vector3?)sw[sp.Point]).FirstOrDefault();
            if (was is not { } a || now is not { } b) continue;
            var start = body.BoneStart(hand);
            for (var p = start; p < start + body.Bones[hand].Count; p++) body.World[p] += b - a;
        }
        var joints = Enumerable.Range(2, LastWorn - 1).Select(k => suit.Bones[k].Pivot).ToList();
        var at = PutOn(body, suit, p => SuitBone(p) is var k and >= 1 and <= 13 ? (sw[p], k) : null, alsoPoints: joints, sphere: _ => null,
            copyOf: (i, quad) => quad ? quads[i % quads.Count] : triangles[i % triangles.Count]);
        for (var k = 2; k <= LastWorn; k++) if (at.TryGetValue(suit.Bones[k].Pivot, out var joint)) body.Bones[k].Pivot = joint;
        return body.Write();
    }

    private const float NeckDown = 45;

    // ---- at the wheel

    // Twinsen at the wheel of his buggy (BODY.HQR 14, 22 and the race's copies of them, the half-size ones too) in his racing suit: the
    // tunic's polygons and the medallion out of the game's own body, the overalls in, seated as his everyday clothes are in the body he
    // drives in before he has them (CitadelEverydayDriver.Seat: the same points). `suit`: the overalls with no patch on the back (it is
    // against the seat). The car as the game has it. Null: no medallion on it.
    internal static byte[]? AtTheWheel(byte[] bytes, Body suit)
    {
        var body = RawBody.Parse(bytes);
        if (!HasMedallion(body)) return null;
        var car = Body.Read(bytes, 2);
        const int HeadBone = 15;
        if (car.Bones.Count <= HeadBone || car.Faces.Count != body.Polys.Count) throw new InvalidDataException("not the buggy's driver");
        // (the buggy's head hangs 678 over its middle in the game's own; the race's small copies are half of it)
        var size = car.World()[car.Bones[HeadBone].Pivot].Y / 678f;
        if (size is < 0.3f or > 1.5f) throw new InvalidDataException("not the buggy's driver");
        var tunic = CitadelEverydayDriver.Tunic(car);
        var (place, faces, _, _, _) = CitadelEverydayDriver.Seat(car, suit, size);
        TakeMedallion(body);
        var polys = body.Polys.ToList();
        body.Polys = body.Polys.Where(p => { var i = polys.IndexOf(p); return i < 0 || i >= tunic.Length || !tunic[i]; }).ToList();
        var wanted = faces.Select(f => f.Index).ToHashSet();
        PutOn(body, suit, p => place.TryGetValue(p, out var to) ? to : null, wanted.Contains, sphere: _ => null);
        return body.Write();
    }
}

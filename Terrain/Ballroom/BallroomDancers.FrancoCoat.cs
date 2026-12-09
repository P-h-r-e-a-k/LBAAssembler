using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// A Franco's tail coat (BallroomDancers.Outfits dresses the rest of the cast). A Franco is a cylinder: its face on the cylinder's front
// from its mouth up to its hat or hair, its arms hanging from the cylinder's top at its sides, its short legs from under it. The coat is
// cut for that shape:
//   - the coat's body: a shell round the cylinder from the waist to the hair at the back, fitted close, its shoulders padded out over the
//     arms' roots and rounding in to a rolled collar; open in front -- as wide as the face above the mouth, closing in below it to the
//     waist, where the fronts are cut away square, as a tail coat's are;
//   - the lapels: the fronts' edges turned back and faced in black silk (a lighter black that catches the light), rolled -- a fold, a
//     ridge and an edge standing off the coat -- widest under the collar, narrowing to nothing at the waist;
//   - in the opening, under the mouth: a white bow tie and its wing collar's points, the white shirt front in the waistcoat's low V, two
//     gilt studs; the waistcoat in ivory, its edges rolled, gilt buttons below the V, its two points below the coat's fronts;
//   - two buttons on each front, two at the back of the waist where the tails part;
//   - the tails: the shell's back carried on below the waist, split at the middle of the back, each narrowing from the side seam to a
//     square end with rounded corners by the knee, a little flared; lined (seen from inside, between the legs, they're the coat's black);
//   - the sleeves: round each arm's two bones, the sleeve's head on the body (it stays on the shoulder as the arm moves), a joint at the
//     elbow that bends with it (its polygons across it, on both bones), the white shirt cuff showing below the sleeve, the wrist in it.
// The body's own polygons the coat covers go (the engine draws a body's polygons far to near by their farthest corners: one left under
// the coat could be drawn over it), and so do the arms' sticks inside the sleeves. Every surface is of shared points, lit across its
// curve; the colours are the interiors' palette's.
internal static partial class BallroomDancers
{
    // (the lapels' silk: a black that lights a little further up the greys than the cloth; the waistcoat's ivory)
    public const int Silk = 50, WaistcoatIvory = 43;

    // Where a Franco's coat goes on its cylinder: its middle line (z) and radius; the face's bottom (the mouth's, a moustache's or a
    // goatee's lowest), the bow tie's height, the coat's waist (its fronts' square cut), the shirt's V's bottom, the waistcoat's bottom,
    // the arms' roots, the coat's top at the back (the hair's bottom), the torso's joint (below it the coat is on the hips), the legs' tops,
    // the knees; the opening's half angle under the collar and at the waist, the lapels' widest (degrees)
    internal sealed record FrancoCut(float R, float ZMid, float Face, float Tie, float Waist, float VBottom, float Bottom, float Arm, float Top,
        float Joint, float HipJoint, float Knee, float HipsLow, float OpenTop, float OpenWaist, float LapelMost)
    {
        // the opening's half angle at a height: the face's width from the mouth up, narrowing straight to the waist below it
        public float Open(float y) => OpenWaist + (OpenTop - OpenWaist) * Math.Clamp((y - Waist) / MathF.Max(1, Face - Waist), 0, 1);
        // the lapel's width (degrees) at a height: nothing at the waist, widest from the mouth up
        public float LapelAt(float y) => MathF.Max(2.5f, LapelMost * Math.Clamp((y - Waist - 15) / MathF.Max(1, Face - Waist - 15), 0, 1));
        // a place round the cylinder: its angle (degrees from the front, +x positive), height and distance from the middle line
        public Vector3 At(float deg, float y, float r)
        {
            var a = deg * MathF.PI / 180;
            return new Vector3(MathF.Sin(a) * r, y, ZMid + MathF.Cos(a) * r);
        }
        public float Angle(Vector3 v) => MathF.Atan2(v.X, v.Z - ZMid) * 180 / MathF.PI;
        // whether the coat's shell or its front (the waistcoat and shirt) covers a place on the body
        public bool Covers(Vector3 v) =>
            MathF.Abs(Angle(v)) >= Open(v.Y) + 2 ? v.Y >= Waist - 6 && v.Y <= Top - 4 : v.Y >= Bottom + 14 && v.Y <= Face - 2;
    }

    // A Franco's coat's measures, from its body as it stands (null: not a Franco's shape -- no arms of three bones)
    private static FrancoCut? FrancoCutOf(PalaceTorturers.Parts p, Rig r, Measures m, Vector3[] w, Part[] part, bool seated)
    {
        if (r.ArmL.Length < 3 || r.ArmR.Length < 3 || r.ArmL[1] < 0 || r.ArmR[1] < 0) return null;
        bool Body(int b) => b == r.Torso || b == r.Hips;
        float Pivot(int b) => b <= 0 ? 0 : w[p.Bones[b].Pivot].Y;
        var body = Enumerable.Range(0, w.Length).Where(i => Body(p.Points[i].Bone)).Select(i => w[i]).ToList();
        if (body.Count < 8) return null;
        var zMid = (body.Max(v => v.Z) + body.Min(v => v.Z)) / 2;
        // (the cylinder's radius: its points' middling distance from its line -- a moustache's curled tips on the torso stand further out)
        var radii = body.Where(v => v.Y > m.Waist - 150).Select(v => new Vector2(v.X, v.Z - zMid).Length()).OrderBy(x => x).ToList();
        var radius = radii[(int)(radii.Count * 0.6f)];
        var torsoTop = Enumerable.Range(p.StartOf(r.Torso), p.Bones[r.Torso].Count).Select(i => w[i].Y).DefaultIfEmpty(m.Collar).Max();
        var arm = Pivot(r.ArmL[0]);
        // the face's bottom: the lowest of its features -- the small bones on the torso's front (eyes, a mouth, a moustache, a goatee) --
        // and of the torso's own small polygons on its front (a mouth drawn on it), above the waist
        var features = Enumerable.Range(0, p.Bones.Count).Where(b => p.Bones[b].Parent == r.Torso && part[b] == Part.Other).ToHashSet();
        var lows = new List<float>();
        foreach (var q in Polygons(p))
        {
            var bone = p.Points[q.Points[0]].Bone;
            if (!features.Contains(bone) && bone != r.Torso) continue;
            var at = q.Points.Select(i => w[i]).ToArray();
            var mid = at.Aggregate(Vector3.Zero, (a, b) => a + b) / at.Length;
            if (mid.Y < m.Waist + 20 || MathF.Abs(MathF.Atan2(mid.X, mid.Z - zMid) * 180 / MathF.PI) > 60) continue;
            if (features.Contains(bone) || at.Max(v => v.Y) - at.Min(v => v.Y) < 60) lows.Add(at.Min(v => v.Y));
        }
        var top = MathF.Max(arm + 15, torsoTop) - 4;
        var face = lows.Count > 0 ? lows.Min() : m.Waist + (top - m.Waist) * 0.3f;
        face = Math.Clamp(face, m.Waist + 50, top - 120);
        var hipJoint = Pivot(r.LegL[0]);
        // (the coat's waist far enough under the mouth for a bow tie, the shirt's V and the waistcoat; never down at the legs' tops)
        var waist = MathF.Min(Math.Clamp(face - 150, hipJoint + 100, m.Waist), face - 110);
        var hipsLow = Enumerable.Range(p.StartOf(r.Hips), p.Bones[r.Hips].Count).Select(i => w[i].Y).DefaultIfEmpty(hipJoint).Min();
        var knee = seated ? hipJoint + 10 : MathF.Max(m.Knee + 15, 40);
        return new FrancoCut(radius, zMid, face, face - 19, waist, waist + 26, waist - 36, arm, top, Pivot(r.Torso), hipJoint, knee, hipsLow,
            72, 33, 17);
    }

    // The coat made on the body (as it stands): shell and lapels, tails, waistcoat and shirt, bow tie, buttons, sleeves
    // (`lean`: for a body that would otherwise have more points than the engine's 1,100 -- a seated player with his instrument, the
    // waiter with his tray -- 1 has fewer columns round the back, 2 fewer round each button and no wrist below the cuff)
    private static void FrancoCoat(GridGirl.Edit e, PalaceTorturers.Parts p, Rig r, FrancoCut c, int coat, int cuffs, int wrist, bool seated, int lean = 0)
    {
        int BoneAt(float y) => y < c.Joint ? r.Hips : r.Torso;
        // (a polygon facing out from the cylinder's line, tipped up or down)
        void Out(int[] q, int colour, float up = 0)
        {
            var mid = q.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / q.Length;
            e.Face(q, colour, new Vector3(mid.X, 0, mid.Z - c.ZMid) + Vector3.UnitY * up);
        }

        // ---- the shell: rows from the waist's cut to the collar's top, each a ring open in front: the left lapel (its fold at the
        // opening's edge, its ridge, its edge and the step down onto the coat), the coat round the back, the right lapel
        var Back = lean > 0 ? 6 : 9;
        float Shoulder(float deg) => MathF.Exp(-MathF.Pow((MathF.Abs(deg) - 92) / 30, 2));
        var armUp = MathF.Min(c.Arm + 4, c.Top - 22);
        // (each row: its height, how far off the cylinder the coat is at an angle, whether the lapel stands off it there (the collar's
        // rows: the lapel's top runs into the collar), the row's rise for the collar's roll)
        var rows = new (float Y, Func<float, float> Off, bool Lapel, float Up)[]
        {
            (c.Waist - 12, _ => 15, true, -0.2f),
            ((c.Waist + c.Face) / 2, _ => 12, true, 0),
            (c.Face, _ => 11, true, 0),
            ((c.Face + c.Arm) / 2, _ => 11, true, 0),
            (c.Arm - 55, d => 12 + 9 * Shoulder(d), true, 0),
            (armUp, d => 13 + 20 * Shoulder(d), true, 0.2f),
            (c.Top - 10, d => 8 + 8 * Shoulder(d), true, 0.6f),
            // (the collar: its lower edge standing off the coat, its roll, its top tucked in under the hair)
            (c.Top - 9, _ => 17, false, 0.1f),
            (c.Top + 5, _ => 20, false, 0.8f),
            (c.Top + 17, _ => 4, false, 2.5f),
        };
        const int CollarFrom = 7;
        var ring = new List<int[]>();
        var angles = new List<float[]>();
        foreach (var (y, off, lapel, _) in rows)
        {
            var open = c.Open(y);
            var width = c.LapelAt(y);
            var f = lapel ? width / c.LapelMost : 0;
            // (one side, front edge to the back's middle: fold, ridge, edge, step, then the coat to 180 degrees)
            var side = new List<(float Deg, float Off)>
            {
                (open, off(open) + 3 * f),
                (open + width * 0.4f, off(open) + 9 * f),
                (open + width, off(open) + 6 * f),
                (open + width + 0.5f, off(open + width)),
            };
            for (var k = 1; k <= Back; k++)
            {
                var deg = open + width + 0.5f + (180 - open - width - 0.5f) * k / Back;
                side.Add((deg, off(deg)));
            }
            // (round from the left front edge -- -deg -- by the back to the right's: the back's middle once)
            var all = side.Select(s => (-s.Deg, s.Off)).Concat(side.Take(side.Count - 1).Reverse()).ToList();
            ring.Add(e.Add(BoneAt(y), all.Select(s => c.At(s.Item1, y, c.R + s.Item2)).ToArray()));
            angles.Add(all.Select(s => s.Item1).ToArray());
        }
        var columns = ring[0].Length;
        bool LapelColumn(int j) => j < 3 || j >= columns - 4;
        for (var i = 0; i + 1 < rows.Length; i++)
            for (var j = 0; j + 1 < columns; j++)
            {
                var q = new[] { ring[i][j], ring[i][j + 1], ring[i + 1][j + 1], ring[i + 1][j] };
                // (the lapels' silk on their three faces, up into the collar's ends; the cloth elsewhere -- the collar too)
                Out(q, LapelColumn(j) ? Silk : coat, rows[i].Up + rows[i + 1].Up);
            }

        // ---- the tails: the shell's back carried on below its bottom row -- from the side seam to the back's middle, each side -- split
        // at the middle, narrowing to square ends by the knee, flared a little; an inside a little within (their lining) and their edges
        var bottomRow = ring[0];
        var bottomAngles = angles[0];
        var tailEnd = c.Knee;
        var tailRows = 4;
        foreach (var s in new[] { 1, -1 })
        {
            // (the bottom row's columns in this tail: from the first past the side seam to the back's middle)
            var cols = Enumerable.Range(0, columns).Where(j => s * bottomAngles[j] >= 96 || j == columns / 2).OrderBy(j => MathF.Abs(bottomAngles[j])).ToArray();
            var n = cols.Length;
            var outer = new List<int[]> { cols.Select(j => bottomRow[j]).ToArray() };
            var inner = new List<int[]>();
            var topAt = cols.Select(j => MathF.Abs(bottomAngles[j])).ToArray();
            for (var t = 0; t <= tailRows; t++)
            {
                var u = t / (float)tailRows;
                var y = rows[0].Y + (tailEnd - rows[0].Y) * u;
                var narrow = 1 - MathF.Pow(1 - u, 1.6f);
                var pts = new Vector3[n];
                var ins = new Vector3[n];
                for (var i = 0; i < n; i++)
                {
                    // (at the bottom each tail is a third as wide, its inner edge 3.5 degrees off the middle: the split)
                    var low = 142 + (176.5f - 142) * i / (n - 1);
                    var deg = topAt[i] + (low - topAt[i]) * narrow;
                    if (i == n - 1 && t > 0) deg = MathF.Min(deg, 176.5f);
                    var reach = c.R + 15 + 7 * u + (seated ? 30 * u : 0);
                    // (the ends' corners rounded up)
                    var yy = y + (t == tailRows ? (i == 0 ? 20 : i == n - 1 ? 9 : i == 1 ? 5 : 0) : 0);
                    pts[i] = c.At(s * deg, yy, reach);
                    ins[i] = c.At(s * deg, yy + (t == 0 ? 6 : 0), reach - 5);
                }
                if (t > 0) outer.Add(e.Add(r.Hips, pts));
                inner.Add(e.Add(r.Hips, ins));
            }
            for (var t = 0; t < tailRows; t++)
                for (var i = 0; i + 1 < n; i++)
                {
                    Out(new[] { outer[t][i], outer[t][i + 1], outer[t + 1][i + 1], outer[t + 1][i] }, coat);
                    // (the lining, facing in)
                    var q = new[] { inner[t][i], inner[t][i + 1], inner[t + 1][i + 1], inner[t + 1][i] };
                    var mid = q.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / 4;
                    e.Face(q, coat, -new Vector3(mid.X, 0, mid.Z - c.ZMid));
                }
            // (the edges: the square ends, the split, the side)
            for (var i = 0; i + 1 < n; i++)
                e.Face(new[] { outer[tailRows][i], outer[tailRows][i + 1], inner[tailRows][i + 1], inner[tailRows][i] }, coat, -Vector3.UnitY);
            for (var t = 0; t < tailRows; t++)
                foreach (var (i, sign) in new[] { (n - 1, 1f), (0, -1f) })
                {
                    var q = new[] { outer[t][i], outer[t + 1][i], inner[t + 1][i], inner[t][i] };
                    var mid = q.Select(e.World).Aggregate(Vector3.Zero, (a, b) => a + b) / 4;
                    var radial = new Vector3(mid.X, 0, mid.Z - c.ZMid);
                    // (round the cylinder towards the split, or away from it)
                    var around = Vector3.Cross(Vector3.UnitY, radial) * s * sign;
                    e.Face(q, coat, around);
                }
        }

        // ---- the front, in the opening: the waistcoat in ivory, its low V's edges rolled, the shirt in it -- rows from the waistcoat's
        // points to just under the face, across from one coat front to the other (tucked under their folds)
        var frontRows = new (float Y, float Phi)[]
        {
            (c.Bottom, 0), (c.Waist - 12, 0), (c.VBottom, 0), ((c.VBottom + c.Tie) / 2, 0.55f), (c.Tie - 8, 0.85f), (c.Face + 4, 1f),
        };
        var frontIds = new List<int[]>();
        var frontPhi = new List<float>();
        foreach (var (y, phiShare) in frontRows)
        {
            var edge = y < c.Waist - 6 ? c.OpenWaist + 14 : c.Open(y) + 4;
            var phi = MathF.Max(0.4f, MathF.Min(30 * phiShare, edge - 14));
            frontPhi.Add(phi);
            // (left to right: the waistcoat's side under the coat, its middle, its V's rolled edge, the shirt's edge, its middle, the front's
            // middle -- the starched shirt a little forward -- and so on to the right)
            var half = new (float Deg, float Off)[] { (edge, 6), ((edge + phi + 3) / 2, 7.5f), (phi + 3, 10), (phi, 5), (phi / 2, 5.5f) };
            var across = half.Select(h => (-h.Deg, h.Off)).Append((0f, 6.5f)).Concat(half.Reverse().Select(h => (h.Deg, h.Off))).ToList();
            // (the waistcoat's bottom: each front's point at the middle, the edge rising from it to the side; a notch between the points)
            float Dip(float deg) => y == c.Bottom ? 18 * MathF.Max(0, 1 - MathF.Abs(deg) / 40) - (MathF.Abs(deg) < 2 ? 6 : 0) : 0;
            frontIds.Add(e.Add(BoneAt(y), across.Select(a => c.At(a.Item1, y - Dip(a.Item1), c.R + a.Item2)).ToArray()));
        }
        var across0 = frontIds[0].Length;
        for (var i = 0; i + 1 < frontRows.Length; i++)
            for (var j = 0; j + 1 < across0; j++)
            {
                // (the shirt between the V's edges; nothing where it has no width -- below the V)
                var shirt = j >= 3 && j < across0 - 4;
                if (shirt && frontPhi[i] < 1 && frontPhi[i + 1] < 1) continue;
                Out(new[] { frontIds[i][j], frontIds[i][j + 1], frontIds[i + 1][j + 1], frontIds[i + 1][j] }, shirt ? ShirtWhite : WaistcoatIvory);
            }

        // ---- the bow tie at the shirt's top, under the mouth, and its wing collar's two points behind it
        var tieBone = BoneAt(c.Tie);
        var tieAt = c.At(0, c.Tie, c.R + 11);
        TieBow(e, tieBone, tieAt, 25, cuffs);
        foreach (var s in new[] { 1f, -1f })
        {
            var a = e.Add(tieBone, new[]
            {
                c.At(s * 3, c.Tie + 14, c.R + 8), c.At(s * 13, c.Tie + 13, c.R + 8), c.At(s * 9, c.Tie - 7, c.R + 9), c.At(s * 7, c.Tie + 5, c.R + 12),
            });
            // (each point folded down along its crease: two faces, lit apart)
            Out(new[] { a[0], a[3], a[2] }, cuffs, 0.3f);
            Out(new[] { a[3], a[1], a[2] }, cuffs, -0.1f);
        }

        // ---- the buttons: two on each of the coat's fronts, two at the back of the waist where the tails part, the waistcoat's gilt ones
        // below its V and two gilt studs on the shirt
        foreach (var s in new[] { 1f, -1f })
        {
            foreach (var y in new[] { c.Waist + 18, c.Waist + 58 })
            {
                var deg = c.Open(y) + c.LapelAt(y) + 10;
                Dome(e, BoneAt(y), c.At(s * deg, y, c.R + 12), c.At(s * deg, 0, 1) - c.At(s * deg, 0, 0), 9, 5, Silk, lean > 1 ? 4 : 6);
            }
            Dome(e, BoneAt(c.Waist + 4), c.At(s * 166, c.Waist + 2, c.R + 15), c.At(s * 166, 0, 1) - c.At(s * 166, 0, 0), 9, 5, Silk, lean > 1 ? 4 : 6);
        }
        var buttons = MathF.Max(1, MathF.Min(3, MathF.Floor((c.VBottom - 10 - (c.Bottom + 10)) / 18) + 1));
        for (var k = 0; k < buttons; k++)
        {
            var y = c.VBottom - 10 - k * (c.VBottom - 10 - (c.Bottom + 12)) / MathF.Max(1, buttons - 1);
            Dome(e, BoneAt(y), c.At(0, y, c.R + 7.5f), Vector3.UnitZ, 6, 3, Brass, lean > 1 ? 4 : 6);
        }
        if (c.Tie - 22 - (c.VBottom + 8) > 14)
            foreach (var y in new[] { c.Tie - 24, (c.Tie - 24 + c.VBottom + 8) / 2 })
                Dome(e, BoneAt(y), c.At(0, y, c.R + 7), Vector3.UnitZ, 5, 3, Brass, lean > 1 ? 4 : 6);

        // ---- the sleeves
        foreach (var arm in new[] { r.ArmL, r.ArmR }) Sleeve(e, p, r, arm, coat, cuffs, wrist, lean < 2);
    }

    // A sleeve round an arm's upper arm and forearm (eight round): its head on the body round the shoulder's joint, along the upper arm,
    // round the elbow's joint, along the forearm to its end, where it turns in; the shirt's cuff out of it and the wrist inside the cuff
    private static void Sleeve(GridGirl.Edit e, PalaceTorturers.Parts p, Rig r, int[] arm, int coat, int cuff, int wrist, bool wristDown = true)
    {
        const int Round = 8;
        var w = p.World();
        Vector3 Pivot(int b) => w[p.Bones[b].Pivot];
        var shoulder = Pivot(arm[0]);
        var elbow = Pivot(arm[1]);
        var hand = arm[2] >= 0 ? Pivot(arm[2]) : Enumerable.Range(p.StartOf(arm[1]), p.Bones[arm[1]].Count).Select(i => w[i]).MaxBy(v => Vector3.Distance(v, elbow));
        var upper = elbow - shoulder;
        var fore = hand - elbow;
        // (the arm's thickness: its points' farthest from its line)
        float Thick(int bone, Vector3 from, Vector3 dir)
        {
            var d = Vector3.Normalize(dir);
            return Enumerable.Range(p.StartOf(bone), p.Bones[bone].Count).Select(i => w[i] - from).Select(v => (v - d * Vector3.Dot(v, d)).Length()).DefaultIfEmpty(25).Max();
        }
        var thick = MathF.Max(Thick(arm[0], shoulder, upper), Thick(arm[1], elbow, fore));
        var rs = MathF.Max(thick + 7, 32);
        int[] Ring(int bone, Vector3 centre, Vector3 dir, float radius)
        {
            var d = Vector3.Normalize(dir);
            // (each ring started from the same side -- the body's front, +z, laid into its plane -- so the rings line up)
            var u = Vector3.UnitZ - d * d.Z;
            u = u.LengthSquared() < 1e-4f ? Vector3.UnitX : Vector3.Normalize(u);
            var v = Vector3.Cross(d, u);
            return e.Add(bone, Enumerable.Range(0, Round).Select(k => centre + (u * MathF.Cos(k * MathF.Tau / Round) + v * MathF.Sin(k * MathF.Tau / Round)) * radius).ToArray());
        }
        var rings = new List<(int[] Ids, Vector3 Centre, int Colour)>
        {
            // (the head on the body, a little into it; along the upper arm; at the elbow)
            (Ring(r.Shoulders, shoulder - Vector3.Normalize(upper) * 8, upper, rs * 1.08f), shoulder, coat),
            (Ring(arm[0], shoulder + upper * 0.5f, upper, rs), shoulder + upper * 0.5f, coat),
            (Ring(arm[0], elbow, upper, rs * 0.95f), elbow, coat),
            // (along the forearm to the sleeve's end, and its edge turning in)
            (Ring(arm[1], elbow + fore * 0.15f, fore, rs * 0.93f), elbow + fore * 0.15f, coat),
            (Ring(arm[1], elbow + fore * 0.55f, fore, rs * 0.9f), elbow + fore * 0.55f, coat),
            (Ring(arm[1], elbow + fore * 0.84f, fore, rs * 0.88f), elbow + fore * 0.84f, coat),
            (Ring(arm[1], elbow + fore * 0.85f, fore, rs * 0.7f), elbow + fore * 0.85f, cuff),
            // (the cuff, a little wider at its end; its edge turning in to the wrist)
            (Ring(arm[1], elbow + fore * 0.98f, fore, rs * 0.76f), elbow + fore * 0.98f, cuff),
            (Ring(arm[1], elbow + fore, fore, rs * 0.5f), elbow + fore, cuff),
        };
        for (var i = 0; i + 1 < rings.Count; i++)
        {
            var (a, ca, colour) = rings[i];
            var (b, cb, _) = rings[i + 1];
            var axis = cb - ca;
            if (axis.LengthSquared() < 1e-3f) axis = fore;
            axis = Vector3.Normalize(axis);
            // (the step rings at the sleeve's end and the cuff's: the sleeve's black edge turning in, then the cuff from under it)
            var colourHere = i == 5 ? coat : colour;
            for (var k = 0; k < Round; k++)
            {
                var q = new[] { a[k], a[(k + 1) % Round], b[(k + 1) % Round], b[k] };
                var mid = q.Select(e.World).Aggregate(Vector3.Zero, (s, v) => s + v) / 4;
                var c0 = (ca + cb) / 2;
                var outward = mid - c0 - axis * Vector3.Dot(mid - c0, axis);
                // (a ring stepping in faces along the arm too)
                if (i == 5 || i == 7) outward += axis * outward.Length();
                e.Face(q, colourHere, outward);
            }
        }
        // the wrist: inside the cuff, its end closed in the hand's colour (or the gloves'), and -- a hand of a bone of its own, hanging a
        // little below the forearm's end, as a Franco's does -- down from it to the hand on the hand's bone, so that it bends with the hand
        var last = rings[^1];
        var middle = e.Add(arm[1], new[] { elbow + fore * 1.01f })[0];
        for (var k = 0; k < Round; k++) e.Face(new[] { last.Ids[k], last.Ids[(k + 1) % Round], middle }, wrist, Vector3.Normalize(fore));
        if (!wristDown || arm[2] < 0 || p.Bones[arm[2]].Count == 0) return;
        // (the hand's points as they are now, the sleeve's having moved them on)
        var handPts = Enumerable.Range(p.StartOf(arm[2]), p.Bones[arm[2]].Count).Select(e.World).ToList();
        var top = handPts.OrderBy(v => Vector3.Distance(v, hand)).Take(Math.Max(2, handPts.Count / 3)).ToList();
        var handTop = top.Aggregate(Vector3.Zero, (a, b) => a + b) / top.Count;
        if (Vector3.Distance(handTop, hand) < 12) return;
        var across = MathF.Max(10, top.Max(v => Vector3.Distance(v, handTop)) * 0.7f);
        const int WristRound = 6;
        int[] WristRing(Vector3 centre, float radius)
        {
            var d = Vector3.Normalize(handTop - hand);
            var u = Vector3.UnitZ - d * d.Z;
            u = u.LengthSquared() < 1e-4f ? Vector3.UnitX : Vector3.Normalize(u);
            var v = Vector3.Cross(d, u);
            return e.Add(arm[2], Enumerable.Range(0, WristRound).Select(k => centre + (u * MathF.Cos(k * MathF.Tau / WristRound) + v * MathF.Sin(k * MathF.Tau / WristRound)) * radius).ToArray());
        }
        var a0 = WristRing(hand - Vector3.Normalize(handTop - hand) * 6, across * 0.85f);
        var a1 = WristRing(handTop, across);
        var dir = Vector3.Normalize(handTop - hand);
        for (var k = 0; k < WristRound; k++)
        {
            var q = new[] { a0[k], a0[(k + 1) % WristRound], a1[(k + 1) % WristRound], a1[k] };
            var mid = q.Select(e.World).Aggregate(Vector3.Zero, (s, v) => s + v) / 4;
            var outward = mid - hand - dir * Vector3.Dot(mid - hand, dir);
            e.Face(q, wrist, outward);
        }
    }

    // A white bow tie (or a black one): a knot and two wings, each wing a rounded wedge (a ring of six round its middle, closed at its tip
    // by a smaller ring), across x, at `centre`
    private static void TieBow(GridGirl.Edit e, int bone, Vector3 centre, float size, int colour)
    {
        Vector3[] RingAt(float x, float h, float d) => Enumerable.Range(0, 6).Select(k => centre + new Vector3(x, h * MathF.Cos(k * MathF.PI / 3), d * MathF.Sin(k * MathF.PI / 3))).ToArray();
        var knotL = e.Add(bone, RingAt(size * 0.2f, size * 0.3f, size * 0.24f));
        var knotR = e.Add(bone, RingAt(-size * 0.2f, size * 0.3f, size * 0.24f));
        foreach (var side in new[] { 1f, -1f })
        {
            var inner = side > 0 ? knotL : knotR;
            var mid = e.Add(bone, RingAt(side * size * 0.72f, size * 0.6f, size * 0.22f));
            var tip = e.Add(bone, RingAt(side * size * 1.12f, size * 0.48f, size * 0.15f));
            Tube(e, inner, mid, colour, centre, side);
            Tube(e, mid, tip, colour, centre, side);
            Cap(e, tip, colour, new Vector3(side, 0, 0));
        }
        Tube(e, knotR, knotL, colour, centre, 1);
    }

    // A button: a low dome -- a ring of six and its top -- on a surface facing `facing`, at `at`
    private static void Dome(GridGirl.Edit e, int bone, Vector3 at, Vector3 facing, float radius, float height, int colour, int round = 6)
    {
        var n = Vector3.Normalize(facing);
        var u = Vector3.Cross(n, Vector3.UnitY);
        u = u.LengthSquared() < 1e-4f ? Vector3.UnitX : Vector3.Normalize(u);
        var v = Vector3.Cross(n, u);
        var step = MathF.Tau / round;
        var ids = e.Add(bone, Enumerable.Range(0, round).Select(k => at + n * 1.5f + (u * MathF.Cos(k * step) + v * MathF.Sin(k * step)) * radius)
            .Append(at + n * (1.5f + height)).ToArray());
        for (var k = 0; k < round; k++)
        {
            var side = (u * MathF.Cos((k + 0.5f) * step) + v * MathF.Sin((k + 0.5f) * step)) * 0.8f;
            e.Face(new[] { ids[k], ids[(k + 1) % round], ids[round] }, colour, n + side);
        }
    }

    // ---- the body's points no polygon, line or sphere uses and no bone hangs from, taken away (each bone keeps one at least): a dropped
    // tray of plates, the arms' sticks inside the sleeves -- so that what the clothes add fits in the engine's points
    internal static byte[] Pruned(byte[] body)
    {
        var p = PalaceTorturers.Parts.Read(body);
        var n = p.Points.Count;
        var used = new bool[n];
        foreach (var (type, records) in p.Blocks)
        {
            var corners = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records)
            {
                for (var k = 0; k < corners; k++) used[BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(k * 2))] = true;
                // (its light, a point's normal -- or past the points, a face normal's: that point too)
                if (BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(10)) is var light && light < n) used[light] = true;
            }
        }
        for (var r = 0; r + 8 <= p.Lines.Length; r += 8) { used[BinaryPrimitives.ReadUInt16LittleEndian(p.Lines.AsSpan(r + 4))] = true; used[BinaryPrimitives.ReadUInt16LittleEndian(p.Lines.AsSpan(r + 6))] = true; }
        for (var r = 0; r + 8 <= p.Spheres.Length; r += 8) used[BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 4))] = true;
        foreach (var b in p.Bones) if (b.Pivot < n) used[b.Pivot] = true;
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var start = p.StartOf(b);
            if (p.Bones[b].Count > 0 && !Enumerable.Range(start, p.Bones[b].Count).Any(i => used[i])) used[start] = true;
        }
        if (used.All(u => u)) return body;
        // (a point's new number; the face normals after the points move back as many as went)
        var map = new int[n];
        var next = 0;
        for (var i = 0; i < n; i++) map[i] = used[i] ? next++ : -1;
        var removed = n - next;
        int Map(int i) => i < n ? Math.Max(0, map[i]) : i - removed;
        var counts = new int[p.Bones.Count];
        var at = 0;
        for (var b = 0; b < p.Bones.Count; b++)
        {
            for (var k = 0; k < p.Bones[b].Count; k++, at++) if (used[at]) counts[b]++;
        }
        for (var b = 0; b < p.Bones.Count; b++) p.Bones[b] = p.Bones[b] with { Pivot = Map(p.Bones[b].Pivot), Count = counts[b] };
        p.Points = p.Points.Where((_, i) => used[i]).ToList();
        p.Normals = p.Normals.Where((_, i) => used[i]).ToList();
        foreach (var (type, records) in p.Blocks)
        {
            var corners = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records)
            {
                for (var k = 0; k < corners; k++) BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(k * 2), (ushort)Map(BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(k * 2))));
                BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(10), (ushort)Map(BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(10))));
            }
        }
        for (var r = 0; r + 8 <= p.Lines.Length; r += 8)
            foreach (var o in new[] { 4, 6 }) BinaryPrimitives.WriteUInt16LittleEndian(p.Lines.AsSpan(r + o), (ushort)Map(BinaryPrimitives.ReadUInt16LittleEndian(p.Lines.AsSpan(r + o))));
        for (var r = 0; r + 8 <= p.Spheres.Length; r += 8)
            BinaryPrimitives.WriteUInt16LittleEndian(p.Spheres.AsSpan(r + 4), (ushort)Map(BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 4))));
        // (the body's box as it was: the header's, which Write keeps)
        return p.Write();
    }
}

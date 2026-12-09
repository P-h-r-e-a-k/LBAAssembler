using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities' remodel (the user, 2026-11-30: "a lot of the models are quite flat and not to the quality that we need"; 2026-12-01:
// "Strip club graphics are poor quality, needs a total revisit" -- E:/dump/TEMP/dec03/club/CLUB_REMODEL_SPEC.md): the hall's pieces
// modelled the Imperial Hotel's way (HotelKit: hard faces with corners of their own, bevels, round things lit smoothly), in the retail
// Otringal bar's look -- dark stone, polished wood, brass, globe lamps, pleated velvet. Every piece keeps its footprint, heights and sort
// box: only its looks changed. Here the kit for the round hall.
internal static partial class CitadelProps
{
    // The finishes (HotelKit.Finish: a colour near its ramp's start, the light's share up the ramp)
    private static readonly Finish ClubStoneF = new(49, 0.7f), ClubStoneTopF = new(51, 0.8f), ClubWoodF = new(18, 1f), ClubWoodWarmF = new(20, 1f),
        ClubBrassF = new(99, 1f), ClubVelvetF = new(67, 1f), ClubVelvetDeepF = new(66, 0.95f), ClubGlassF = new(59, 0.45f), ClubGlassBandF = new(139, 0.5f),
        ClubFeltF = new(130, 0.9f), ClubSteelF = new(51, 1f), ClubLeatherF = new(66, 0.85f), ClubTealF = new(162, 0.9f), ClubCreamF = new(35, 0.9f);

    // A profile -- (radius from the hall's middle, height) -- swept round the hall's middle from a0 to a1 degrees in `steps`, as HotelKit.Lathe
    // turns one round its axis: its points shared along the arc and along the profile (lit smoothly both ways; an entry given twice makes a
    // sharp edge). Run upward, a profile faces out from the middle; run downward, in towards it (the wall's inside). Each band in the finish
    // `finish` gives it (by its index in the profile).
    private static void ClubArc(CarMesh m, (float R, float Y)[] profile, float a0, float a1, int steps, Func<int, Finish> finish) =>
        Sweep(m, ClubAt, a => { var r = a * MathF.PI / 180; return new Vector3(MathF.Cos(r), 0, MathF.Sin(r)); }, profile, a0, a1, steps, finish);

    // The same round any middle: `at(angle, radius, height)` a place, `outward(angle)` the way out from the middle there; `bump(k, j)` moves
    // the profile's entry k out (or in, less than 0) at step j along -- a booth's channels, a skirt's pleats
    private static void Sweep(CarMesh m, Func<float, float, float, Vector3> at, Func<float, Vector3> outward, (float R, float Y)[] profile, float a0, float a1, int steps,
                              Func<int, Finish> finish, Func<int, int, float>? bump = null)
    {
        var rings = new int[profile.Length][];
        for (var k = 0; k < profile.Length; k++)
        {
            m.Light = finish(Math.Min(k, profile.Length - 2)).Light;
            var (r, y) = profile[k];
            rings[k] = Enumerable.Range(0, steps + 1).Select(j => m.P(0, at(a0 + (a1 - a0) * j / steps, r + (bump?.Invoke(k, j) ?? 0), y))).ToArray();
        }
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if (r0 == r1 && y0 == y1) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            var f = finish(k);
            for (var j = 0; j < steps; j++)
            {
                var dir = outward(a0 + (a1 - a0) * (j + 0.5f) / steps) * nr + Vector3.UnitY * ny;
                var hs = new[] { rings[k][j], rings[k][j + 1], rings[k + 1][j + 1], rings[k + 1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, f.Colour, mid + dir * 1000);
            }
        }
    }
    private static void ClubArc(CarMesh m, (float R, float Y)[] profile, float a0, float a1, int steps, Finish f) => ClubArc(m, profile, a0, a1, steps, _ => f);

    // The end of a profile swept by Sweep, at angle a (its outline fanned from its middle -- it should be about convex), facing on round
    // the way the angle grows (`towards` +1) or back
    private static void SweepEnd(CarMesh m, Func<float, float, float, Vector3> at, (float R, float Y)[] profile, float a, int towards, Finish f)
    {
        var pts = profile.Distinct().Select(p => at(a, p.R, p.Y)).ToArray();
        var centre = pts.Aggregate(Vector3.Zero, (s, v) => s + v) / pts.Length;
        var (r0, y0) = profile[profile.Length / 2];
        var along = Vector3.Normalize(at(a + 0.05f, r0, y0) - at(a, r0, y0)) * towards;
        m.Light = f.Light;
        var hub = m.P(0, centre);
        var hs = pts.Select(v => m.P(0, v)).ToArray();
        for (var k = 0; k < hs.Length; k++) m.In(new[] { hub, hs[k], hs[(k + 1) % hs.Length] }, f.Colour, centre + along * 1000);
    }

    // A part built square (x across, y up, z towards `inward`) set at `origin`: `build` makes it, then its points are turned into place
    private static void ClubPlace(CarMesh m, Vector3 origin, Vector3 inward, Action build)
    {
        var from = m.Count;
        build();
        inward = Vector3.Normalize(new Vector3(inward.X, 0, inward.Z));
        var across = Vector3.Cross(Vector3.UnitY, inward);
        m.MoveFrom(from, v => origin + across * v.X + Vector3.UnitY * v.Y + inward * v.Z);
    }

    // The end of a swept profile at angle a: its outline closed into a face of its own, facing along the arc (`towards` +1: the way the
    // angle grows), fanned from its middle into triangles (a polygon is three or four corners)
    private static void ClubArcEnd(CarMesh m, (float R, float Y)[] profile, float a, int towards, Finish f)
    {
        var pts = profile.Distinct().Select(p => ClubAt(a, p.R, p.Y)).ToArray();
        var centre = pts.Aggregate(Vector3.Zero, (s, v) => s + v) / pts.Length;
        var r = a * MathF.PI / 180;
        var along = new Vector3(-MathF.Sin(r), 0, MathF.Cos(r)) * towards;
        m.Light = f.Light;
        var hub = m.P(0, centre);
        var hs = pts.Select(v => m.P(0, v)).ToArray();
        for (var k = 0; k < hs.Length; k++) m.In(new[] { hub, hs[k], hs[(k + 1) % hs.Length] }, f.Colour, centre + along * 1000);
    }

    // A part built square -- its x along the wall (the way the angle grows), y up, z out from the wall into the hall -- set into the wall at
    // angle a, its origin `r` from the hall's middle: `build` makes it, then its points are turned into place
    private static void ClubOnWall(CarMesh m, float a, float r, Action build)
    {
        var from = m.Count;
        build();
        var rad = a * MathF.PI / 180;
        var origin = ClubAt(a, r, 0);
        var along = new Vector3(-MathF.Sin(rad), 0, MathF.Cos(rad));
        var inward = new Vector3(-MathF.Cos(rad), 0, -MathF.Sin(rad));
        m.MoveFrom(from, v => origin + along * v.X + Vector3.UnitY * v.Y + inward * v.Z);
    }

    // The angle a length `along` the wall makes at radius r (degrees)
    private static float ClubDegrees(float along, float r) => along * 180 / (MathF.PI * r);

    // A wall lamp in the retail bar's style: a brass back plate and swan-neck arm, a brass cup, a white glass globe with a green band, a
    // finial -- built square (ClubOnWall's frame), its back plate on the wall at z 0, `high` up
    private static void ClubGlobeLamp(CarMesh m, float high)
    {
        // (about 170 points a lamp: six to a body)
        // (its rosette: a round brass plate on the wall, its middle domed)
        HotelKit.Lathe(m, new Vector3(0, high, 0), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (95f, 0f), (95f, 18f), (70f, 34f), (30f, 48f), (0f, 52f) }, 8, _ => ClubBrassF);
        HotelKit.Rod(m, new Vector3(0, high, 40), new Vector3(0, high + 120, 225), 22, ClubBrassF);
        var cup = new Vector3(0, high + 125, 240);
        HotelKit.Turned(m, cup, new[] { (0f, 0f), (30f, 0f), (75f, 35f), (85f, 65f) }, 8, ClubBrassF);
        // the globe: white glass round, its green band at the waist, a brass finial on top
        var glass = new (float R, float Y)[] { (85, 65), (125, 110), (140, 170), (140, 220), (122, 285), (75, 335), (40, 345) };
        HotelKit.Lathe(m, cup, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, glass, 10, k => k == 2 ? ClubGlassBandF : ClubGlassF);
        HotelKit.Turned(m, cup + new Vector3(0, 345, 0), new[] { (0f, 0f), (38f, 0f), (16f, 45f), (0f, 80f) }, 6, ClubBrassF);
    }

    // A doorway's red velvet: two curtains drawn back to the posts in deep pleats, a scalloped pelmet across the top, built square
    // (ClubOnWall's frame: the opening from x -half to half, y y0 to top, its face z `off` out from the wall)
    private static void ClubCurtains(CarMesh m, float half, float y0, float top, float off)
    {
        var front = Vector3.UnitZ;
        var drop = top - y0;
        // (each curtain gathered towards its post: its rows' share of its width, top to the floor -- tied back a third of the way up)
        var gather = new[] { 1f, 0.8f, 0.55f, 0.42f, 0.5f, 0.62f };
        HotelKit.Drape(m, new Vector3(-half - 60, top, off), new Vector3(-half * 0.35f, top, off), drop, 4, 80, front, ClubVelvetF, gather);
        HotelKit.Drape(m, new Vector3(half + 60, top, off), new Vector3(half * 0.35f, top, off), drop, 4, 80, front, ClubVelvetF, gather);
        // (the tie-backs: a brass knob on each side, a third of the way up)
        foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, new Vector3(s * (half + 20), y0 + drop * 0.38f, off + 70), 38, ClubBrassF, 8, 4);
        ClubValance(m, new Vector3(-half - 120, top + 60, off + 60), new Vector3(half + 120, top + 60, off + 60), 320, 3, 90, front);
    }

    // A swagged valance across a doorway's top: `swags` swags of velvet from `from` to `to`, each hanging lowest in its middle (`drop` there,
    // a third less at the joins) and bellied out towards `front` there, a gold fringe along its hem; its points shared, lit as soft cloth
    // (`fringe`: the fringe's gold -- 104 the club's; lower in its ramp where the hem may face the light full on)
    private static void ClubValance(CarMesh m, Vector3 from, Vector3 to, float drop, int swags, float belly, Vector3 front, int fringe = 104)
    {
        const int PerSwag = 4;
        var cols = swags * PerSwag + 1;
        // (rows down: the top, two through the swag, the hem, the fringe's foot)
        float[] down = { 0, 0.45f, 0.8f, 1f };
        int[][] rows = new int[down.Length + 1][];
        float Sag(float t) => MathF.Sin(MathF.PI * (t * swags - MathF.Floor(t * swags)));
        for (var r = 0; r <= down.Length; r++)
        {
            m.Light = r < down.Length ? ClubVelvetDeepF.Light : ClubBrassF.Light;
            rows[r] = Enumerable.Range(0, cols).Select(j =>
            {
                var t = (float)j / (cols - 1);
                var s = Sag(j == cols - 1 ? 0.999f : t);
                var fringe = r == down.Length ? 45f : 0f;
                var d = r == 0 ? 0 : (r < down.Length ? down[r] : 1f) * drop * (0.67f + 0.33f * s) + fringe;
                var out_ = r == 0 ? 0 : belly * s * MathF.Min(1, (r < down.Length ? down[r] : 1f) * 1.4f);
                return m.P(0, from + (to - from) * t - Vector3.UnitY * d + front * out_);
            }).ToArray();
        }
        for (var r = 0; r < down.Length; r++)
            for (var j = 0; j + 1 < cols; j++)
            {
                var hs = new[] { rows[r][j], rows[r][j + 1], rows[r + 1][j + 1], rows[r + 1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, r == down.Length - 1 ? fringe : ClubVelvetDeepF.Colour, mid + front * 1000);
            }
    }

    // A moulding round a rectangle facing +z, its opening `hw` x `hh` either side of `c`: `profile` (out from the opening's edge, out of the
    // face) from the opening outward -- each side its own points (its mitred corners sharp), its bands sharing theirs (lit smoothly across
    // the moulding). A picture's or a mirror's frame; with `fill` the opening closed in that finish at the profile's first entry's height
    // (a raised panel: the fill up front, one band sloping down to the edge -- a drawer front, a locker's door). The engine draws a body's
    // polygons farthest corner first (AFF_OBJ.CPP TestZFar): a part on a bigger face, inside its outline, is drawn after it.
    internal static void ClubFrame(CarMesh m, Vector3 c, float hw, float hh, (float O, float Z)[] profile, Finish f, Finish? fill = null, bool unlit = false)
    {
        var cs = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        Vector3 Corner(int i, float o, float z) => c + new Vector3(cs[i].X * (hw + o), cs[i].Y * (hh + o), z);
        for (var s = 0; s < 4; s++)
        {
            int i = s, j = (s + 1) % 4;
            var mid = (cs[i] + cs[j]) / 2;
            var outward = Vector3.Normalize(new Vector3(mid.X, mid.Y, 0));
            m.Light = f.Light;
            var ri = profile.Select(p => m.P(0, Corner(i, p.O, p.Z))).ToArray();
            var rj = profile.Select(p => m.P(0, Corner(j, p.O, p.Z))).ToArray();
            for (var k = 0; k + 1 < profile.Length; k++)
            {
                float d0 = profile[k + 1].O - profile[k].O, dz = profile[k + 1].Z - profile[k].Z;
                if (d0 == 0 && dz == 0) continue;
                var n = outward * -dz + Vector3.UnitZ * d0;
                var hs = new[] { ri[k], rj[k], rj[k + 1], ri[k + 1] };
                var centre = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
                m.In(hs, f.Colour, centre + n * 1000, unlit);
            }
        }
        if (fill is { } ff)
        {
            var (o, z) = profile[0];
            HotelKit.Face(m, ff, Vector3.UnitZ, Corner(0, o, z), Corner(1, o, z), Corner(2, o, z), Corner(3, o, z));
        }
    }

    // A raised panel facing +z, `hw` x `hh` either side of `c`: its face `t` proud, a band sloping `e` out and down to its edge
    private static void ClubRaised(CarMesh m, Vector3 c, float hw, float hh, float t, float e, Finish f, Finish? face = null) =>
        ClubFrame(m, c, hw - e, hh - e, new[] { (0f, t), (e, 0f) }, f, face ?? f);

    // A crumpled thing: a small ball whose points are pushed in and out a little, each by its own place (a tissue, a paper ball)
    private static void ClubCrumple(CarMesh m, Vector3 c, float r, Finish f, int seed)
    {
        var from = m.Count;
        HotelKit.Orb(m, c, r, f, 5, 3, 0.85f);
        m.MoveFrom(from, v =>
        {
            var h = (uint)((int)MathF.Round(v.X) * 73856093) ^ (uint)((int)MathF.Round(v.Y) * 19349663) ^ (uint)((int)MathF.Round(v.Z) * 83492791) ^ (uint)(seed * 2654435761u);
            h = (h ^ (h >> 13)) * 1274126177u;
            float J(int shift) => (((h >> shift) & 255) / 255f - 0.5f) * r * 0.45f;
            return v + new Vector3(J(0), J(8), J(16));
        });
    }

    // A moulded brass frame round an opening (ClubOnWall's frame): rounded rods up both sides and across the top, a ball at the corners
    private static void ClubDoorFrame(CarMesh m, float half, float y0, float top, float off)
    {
        HotelKit.Rod(m, new Vector3(-half - 40, y0, off), new Vector3(-half - 40, top + 40, off), 40, ClubBrassF, 6);
        HotelKit.Rod(m, new Vector3(half + 40, y0, off), new Vector3(half + 40, top + 40, off), 40, ClubBrassF, 6);
        HotelKit.Rod(m, new Vector3(-half - 40, top + 40, off), new Vector3(half + 40, top + 40, off), 40, ClubBrassF, 6);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, new Vector3(s * (half + 40), top + 40, off + 10), 62, ClubBrassF, 8, 4);
    }
}

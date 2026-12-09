using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The LBA1 rooms' own props, modelled (2026-12-09, the quality sweep: the slab, the signs and the bottle were flat pictures of
// themselves, every polygon unlit): the sewers' loose slab of bricks, each brick standing out of its mortar with its four edges
// chamfered; the three old signs, a moulded frame round each painted board; the cellar's dusty bottle, turned. Lit, each face at its own
// angle (the user's rule: lots of normals), in the interiors' palette's ramps.
internal static partial class CitadelLba1Rooms
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // ---- the finishes (a base low enough on its ramp that the light keeps it there: colour % 16 + Light * 9 <= 15)
    private static readonly Finish Mortar = new(14 * 16 + 2, 0.5f), MortarTop = new(14 * 16 + 3, 0.5f);
    // LBA1's red-brown bricks, no two neighbours alike
    private static readonly Finish[] Bricks = { new(5 * 16 + 2, 0.6f), new(5 * 16 + 3, 0.6f), new(5 * 16 + 1, 0.65f), new(4 * 16 + 3, 0.5f), new(5 * 16 + 2, 0.75f), new(5 * 16 + 3, 0.45f) };
    private static readonly Finish SignWood = new(1 * 16 + 4, 0.7f), SignWoodDark = new(1 * 16 + 2, 0.6f), SignWoodWorn = new(1 * 16 + 6, 0.6f);
    private static readonly Finish Glass = new(8 * 16 + 1, 1f), GlassDark = new(8 * 16 + 0, 0.8f), Dust = new(3 * 16 + 7, 0.6f), Cork = new(6 * 16 + 4, 0.7f), CorkTop = new(1 * 16 + 9, 0.5f),
        Label = new(2 * 16 + 9, 0.5f), LabelInk = new(1 * 16 + 3, 0.4f), Wax = new(4 * 16 + 3, 0.7f);

    // The body as the props' entity has it: the mushroom's header, a fixed object
    private static Body Fixed(CarMesh m, byte[] header)
    {
        if (m.Count > 550) m.Limit = 1100;
        var body = m.ToBody(header);
        body.Static = true;
        return body;
    }

    // The slab: a block of bricks of LBA1's red-brown, 448 square and as tall as the doorway, coursed in bricks staggered -- two to a
    // course, every other course a half brick at each end. On the two sides the camera sees (east and south: +x and +z; the slab is
    // never turned) each brick stands out of the mortar, its face lit as the plane it is and a chamfer round it catching the light from
    // above, lost in shade below; on the other two the bricks are plain faces.
    internal static Body Slab(byte[] header)
    {
        var m = new CarMesh("the sewers' loose slab", new[] { -1 });
        // (the mortar 8 inside the slab's old faces, the bricks standing out to where they were: 230 from the middle)
        const float H = SlabHalf - 8, Tall = SlabHeight, Proud = 14, Gap = 16, Bevel = 13;
        const int Courses = 8;
        var sides = new[]
        {
            (O: new Vector3(H, 0, H), U: -Z, N: X, Seen: true),
            (O: new Vector3(-H, 0, H), U: X, N: Z, Seen: true),
            (O: new Vector3(-H, 0, -H), U: Z, N: -X, Seen: false),
            (O: new Vector3(H, 0, -H), U: -X, N: -Z, Seen: false),
        };
        var k = 0;
        foreach (var (o, u, n, seen) in sides)
        {
            HotelKit.Face(m, Mortar, n, o, o + u * (2 * H), o + u * (2 * H) + Y * Tall, o + Y * Tall);
            for (var course = 0; course < Courses; course++)
            {
                float y0 = course * Tall / Courses + Gap / 2, y1 = (course + 1) * Tall / Courses - Gap / 2;
                var cuts = course % 2 == 0 ? new[] { 0f, 0.5f, 1f } : new[] { 0f, 0.25f, 0.75f, 1f };
                for (var b = 0; b + 1 < cuts.Length; b++)
                {
                    float a0 = cuts[b] * 2 * H + Gap / 2, a1 = cuts[b + 1] * 2 * H - Gap / 2;
                    var f = Bricks[(k * 5 + course * 3 + b) % Bricks.Length];
                    k++;
                    // (a brick now and then a little further back than its neighbours: an old wall's)
                    var proud = Proud - (k % 7 == 3 ? 5 : k % 5 == 1 ? 3 : 0);
                    Vector3 At(float a, float y, float lift) => o + u * a + Y * y + n * lift;
                    if (!seen) { HotelKit.Face(m, f, n, At(a0, y0, proud), At(a1, y0, proud), At(a1, y1, proud), At(a0, y1, proud)); continue; }
                    HotelKit.Face(m, f, n, At(a0 + Bevel, y0 + Bevel, proud), At(a1 - Bevel, y0 + Bevel, proud), At(a1 - Bevel, y1 - Bevel, proud), At(a0 + Bevel, y1 - Bevel, proud));
                    HotelKit.Face(m, f, n * Bevel + Y * proud, At(a0, y1, 0), At(a1, y1, 0), At(a1 - Bevel, y1 - Bevel, proud), At(a0 + Bevel, y1 - Bevel, proud));
                    HotelKit.Face(m, f, n * Bevel - Y * proud, At(a0, y0, 0), At(a1, y0, 0), At(a1 - Bevel, y0 + Bevel, proud), At(a0 + Bevel, y0 + Bevel, proud));
                    HotelKit.Face(m, f, n * Bevel - u * proud, At(a0, y0, 0), At(a0, y1, 0), At(a0 + Bevel, y1 - Bevel, proud), At(a0 + Bevel, y0 + Bevel, proud));
                    HotelKit.Face(m, f, n * Bevel + u * proud, At(a1, y0, 0), At(a1, y1, 0), At(a1 - Bevel, y1 - Bevel, proud), At(a1 - Bevel, y0 + Bevel, proud));
                }
            }
        }
        HotelKit.Face(m, MortarTop, Y, new Vector3(-H, Tall, -H), new Vector3(H, Tall, -H), new Vector3(H, Tall, H), new Vector3(-H, Tall, H));
        return Fixed(m, header);
    }

    // An old sign leaning on a wall behind it (towards -z): a board 600 wide and 520 tall, its foot 150 out from the wall, its top against
    // it -- three planks under the paint, a moulded frame round them (a chamfer up from the board's edge, a flat, a chamfer down to the
    // panel), the paint worn off the wood in places, lines of lettering on it. `which`: 0 the clone checkpoint's (red, white lettering,
    // four squares along its foot), 1 FunFrock's order (dark blue, gold lettering, his emblem's ring), 2 the wanted poster (yellowed paper
    // pinned to the board, a portrait over the small print).
    internal static Body Sign(byte[] header, int which)
    {
        var m = new CarMesh("an old sign", new[] { -1 });
        const float W = 300, Tall = 520, Out = 150, Thick = 34;
        // the board's plane: its foot at z = Out, its top at z = 0; up the board, and out of its face
        var up = Vector3.Normalize(new Vector3(0, Tall, -Out));
        var face = Vector3.Normalize(Vector3.Cross(X, up));
        if (face.Z < 0) face = -face;
        var length = new Vector3(0, Tall, -Out).Length();
        var foot = new Vector3(-W, 0, Out);
        Vector3 At(float x, float t, float lift = 0) => foot + new Vector3(x, 0, 0) + up * t + face * lift;
        void Rect(Finish f, float x0, float t0, float x1, float t1, float lift) =>
            HotelKit.Face(m, f, face, At(x0, t0, lift), At(x1, t0, lift), At(x1, t1, lift), At(x0, t1, lift));
        // the board's back and its edges
        HotelKit.Face(m, SignWoodDark, -face, At(0, 0, -Thick), At(2 * W, 0, -Thick), At(2 * W, length, -Thick), At(0, length, -Thick));
        HotelKit.Face(m, SignWood, up, At(0, length, -Thick), At(2 * W, length, -Thick), At(2 * W, length, 0), At(0, length, 0));
        HotelKit.Face(m, SignWoodDark, -X, At(0, 0, -Thick), At(0, length, -Thick), At(0, length, 0), At(0, 0, 0));
        HotelKit.Face(m, SignWood, X, At(2 * W, 0, -Thick), At(2 * W, length, -Thick), At(2 * W, length, 0), At(2 * W, 0, 0));
        // the frame: four rectangles one inside the other, each stretch between two of them a face of its own on each of the four sides
        (float In, float Lift)[] moulding = { (0, 0), (12, 16), (30, 16), (44, 3) };
        for (var r = 0; r + 1 < moulding.Length; r++)
        {
            var (i0, l0) = moulding[r]; var (i1, l1) = moulding[r + 1];
            var f = r == 1 ? SignWoodWorn : SignWood;
            float slope = l1 - l0, run = i1 - i0;
            // (foot, top, left, right: the stretch's normal leans out of the frame where it climbs towards the panel, into it where it falls)
            HotelKit.Face(m, f, face * run - up * slope, At(i0, i0, l0), At(2 * W - i0, i0, l0), At(2 * W - i1, i1, l1), At(i1, i1, l1));
            HotelKit.Face(m, f, face * run + up * slope, At(i0, length - i0, l0), At(2 * W - i0, length - i0, l0), At(2 * W - i1, length - i1, l1), At(i1, length - i1, l1));
            HotelKit.Face(m, r == 1 ? SignWoodWorn : SignWoodDark, face * run - X * slope, At(i0, i0, l0), At(i0, length - i0, l0), At(i1, length - i1, l1), At(i1, i1, l1));
            HotelKit.Face(m, f, face * run + X * slope, At(2 * W - i0, i0, l0), At(2 * W - i0, length - i0, l0), At(2 * W - i1, length - i1, l1), At(2 * W - i1, i1, l1));
        }
        const float Frame = 44;
        var (panel, ink) = which switch
        {
            0 => (new Finish(4 * 16 + 5, 0.45f), new Finish(3 * 16 + 11, 0.35f)),
            1 => (new Finish(12 * 16 + 2, 0.45f), new Finish(6 * 16 + 9, 0.4f)),
            _ => (new Finish(1 * 16 + 5, 0.5f), new Finish(1 * 16 + 1, 0.3f)),
        };
        // the painted panel: three planks, the joints between them dark lines; the paint worn through to the wood here and there
        Rect(panel, Frame, Frame, 2 * W - Frame, length - Frame, 3);
        if (which == 2)
        {
            // the wanted poster: yellowed paper pinned to the bare board, its corners a little off the wood, a pin at each top corner;
            // "WANTED" across its top, the portrait under it (a face, a ponytail), the lines of small print at its foot
            var paper = new Finish(2 * 16 + 8, 0.4f);
            HotelKit.Face(m, paper, face, At(72, 58, 6), At(2 * W - 70, 62, 6), At(2 * W - 76, length - 60, 6), At(74, length - 56, 6));
            // (a curled corner: the paper's foot corner lifted, its underside darker)
            HotelKit.Face(m, new Finish(2 * 16 + 5, 0.4f), face + X - up, At(2 * W - 70, 62, 6), At(2 * W - 112, 60, 6), At(2 * W - 84, 96, 22));
            foreach (var px in new[] { 86f, 2 * W - 88 })
                HotelKit.Lathe(m, At(px, length - 70, 6), face, X, up, new[] { (7f, 0f), (7f, 5f), (4f, 8f), (0f, 9f) }, 5, _ => new Finish(3 * 16 + 6, 0.9f));
            Rect(ink, 100, length - 122, 2 * W - 100, length - 82, 9);
            Rect(new Finish(1 * 16 + 9, 0.35f), 200, length - 330, 400, length - 145, 9);
            Rect(new Finish(2 * 16 + 4, 0.4f), 250, length - 300, 350, length - 190, 12);
            Rect(new Finish(6 * 16 + 7, 0.4f), 350, length - 262, 388, length - 200, 12);
            Rect(new Finish(6 * 16 + 7, 0.4f), 262, length - 190, 338, length - 174, 12);
            Rect(ink, 272, length - 240, 288, length - 228, 14);
            Rect(ink, 312, length - 240, 328, length - 228, 14);
            for (var line = 0; line < 3; line++) Rect(ink, 104, 76 + line * 38, 2 * W - 104 - line * 60, 92 + line * 38, 9);
        }
        else
        {
            foreach (var joint in new[] { length * 0.36f, length * 0.67f })
                Rect(SignWoodDark, Frame, joint - 3, 2 * W - Frame, joint + 3, 5);
            HotelKit.Face(m, SignWoodWorn, face, At(Frame, Frame, 6), At(Frame + 70, Frame, 6), At(Frame + 22, Frame + 36, 6), At(Frame, Frame + 58, 6));
            HotelKit.Face(m, SignWoodWorn, face, At(2 * W - Frame, length - Frame, 6), At(2 * W - Frame - 54, length - Frame, 6), At(2 * W - Frame - 12, length - Frame - 40, 6), At(2 * W - Frame, length - Frame - 66, 6));
            HotelKit.Face(m, SignWoodWorn, face, At(2 * W - Frame, 150, 6), At(2 * W - Frame - 30, 170, 6), At(2 * W - Frame - 18, 206, 6), At(2 * W - Frame, 214, 6));
            // three lines of lettering, a bolder one on top; FunFrock's order with his emblem's ring under them, the checkpoint's with
            // its four squares
            Rect(ink, 90, length - 140, 2 * W - 90, length - 95, 9);
            for (var line = 0; line < 2; line++) Rect(ink, 110, length - 200 - line * 55, 2 * W - 110 - line * 80, length - 175 - line * 55, 9);
            if (which == 1)
            {
                // (the ring: eight stretches round it)
                var centre = (X: 300f, T: 122f);
                for (var s = 0; s < 8; s++)
                {
                    float a0 = s * MathF.Tau / 8, a1 = (s + 1) * MathF.Tau / 8;
                    Vector3 P(float a, float r) => At(centre.X + r * MathF.Cos(a), centre.T + r * MathF.Sin(a), 9);
                    HotelKit.Face(m, ink, face, P(a0, 34), P(a0, 56), P(a1, 56), P(a1, 34));
                }
            }
            else for (var s = 0; s < 4; s++) Rect(ink, 78 + s * 120, 62, 126 + s * 120, 118, 9);
        }
        return Fixed(m, header);
    }

    // The dusty bottle: dark green glass, turned -- a foot ring, the body, the shoulder, the neck, a lip -- its shoulders grey with dust,
    // a paper label half round it (a darker line of print across it), the cork in its neck under a cap of old red wax run down one side
    internal static Body Bottle(byte[] header)
    {
        var m = new CarMesh("the cellar's dusty bottle", new[] { -1 });
        const int Sides = 10;
        (float R, float Y)[] glass =
        {
            (0, 3), (58, 0), (70, 5), (75, 22), (75, 212), (71, 238), (56, 268), (38, 294), (30, 314), (29, 368), (36, 374), (37, 388), (31, 394),
        };
        // (the shoulder's two bands, where the dust lies)
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, glass, Sides, band => band is 5 or 6 ? Dust : band == 0 ? GlassDark : Glass);
        HotelKit.Lathe(m, new Vector3(0, 394, 0), Y, X, Z, new[] { (27f, 0f), (28f, 26f), (23f, 32f), (0f, 33f) }, 8, band => band >= 1 ? CorkTop : Cork);
        // the wax: a cap over the cork's shoulder and a run of it down the neck on one side
        HotelKit.Lathe(m, new Vector3(0, 386, 0), Y, X, Z, new[] { (39f, 0f), (40f, 8f), (34f, 14f) }, 8, _ => Wax, 0.5f);
        HotelKit.Face(m, Wax, X + Z, new Vector3(31, 388, 22), new Vector3(22, 388, 31), new Vector3(23, 340, 26), new Vector3(27, 346, 20));
        // the label: three of the ten sides, standing a little off the glass, its points shared (round, as the bottle is)
        var rows = new[] { 86f, 104f, 116f, 176f };
        var ring = rows.Select(y => Enumerable.Range(0, 4).Select(j =>
        {
            var a = (j + 1) * MathF.Tau / Sides;
            m.Light = Label.Light;
            return m.P(0, new Vector3(77.5f * MathF.Cos(a), y, 77.5f * MathF.Sin(a)));
        }).ToArray()).ToArray();
        for (var r = 0; r + 1 < rows.Length; r++)
            for (var j = 0; j < 3; j++)
            {
                var hs = new[] { ring[r][j], ring[r][j + 1], ring[r + 1][j + 1], ring[r + 1][j] };
                m.Out(hs, (r == 1 ? LabelInk : Label).Colour, new Vector3(0, (rows[r] + rows[r + 1]) / 2, 0));
            }
        return Fixed(m, header);
    }
}

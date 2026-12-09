using System.IO;
using System.Linq;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The bowling alley's bar and games room, third round (the user, 2026-11-16):
//   - the bar's counter, straight, in three pieces making a U whose gap is against the north wall ("the U shape of the bar in the bowling
//     alley needs turning around so the gap is against the wall" -- Rick's bar's blocks can't be turned): the front run facing the room
//     (+z), the arms facing out west and east. Each piece built in its own direction: an actor's box isn't turned with it;
//   - the bottles' shelf on the wall behind the barman;
//   - a pool table, a cue standing against it, and a player bent over the table with his cue, baked in three poses -- drawn back, at the
//     ball, through -- a track changing them ("perhaps a pool table for a couple of NPCs to be playing on to help fill up the space").
internal static partial class CitadelProps
{
    public const int BarFront = 135, BarWest = 136, BarEast = 137, BarShelf = 138, PoolTable = 139;
    public const int PoolCueLaid = 76, PoolCue = 79;
    // (the two balls in play, actors of their own so they can roll: the white the sailor strikes and the red it sends into a pocket --
    // the user, 2026-11-17, "Our pool players in the bowling alley don't appear to actually be playing". The rest of the balls stay part
    // of the table, racked at its far end)
    // (193 and 194, not 189 and 190: those are the office's beast-hide tiles -- BeastFirst. The props' generic numbers are one space for
    // every family in CitadelProps, and the build log's "(body N)" lines are the list of what is taken)
    public const int PoolWhite = 193, PoolRed = 194;
    public const int PoolBallR = 26;
    public const int BarFrontLength = 4096, BarArmLength = 3164, BarDepth = 420, BarHigh = 600, ShelfLength = 3000;
    public const int PoolLength = 2000, PoolWidth = 1100, PoolTop = 520;
    // (the pool table's box the table alone: its cue reaches out over where the player stands)
    // (the bar's pieces each their own long box, its top over the slab: with none the engine gave each a square of (width + depth) / 4 round
    // its middle -- an arm's reached 896 along it of its 1,582, so Twinsen walked into the arm's front half, and with his box south of the
    // arm's the engine's sort drew him over it: the user, 2026-11-16, "We need to make sure the bar is solid all the way around. Twinsen
    // can't walk any further but has visually walked through the left side of the bar")
    private const int BarHalfDeep = BarDepth / 2 + 50, BarBoxTop = BarHigh + 60;
    public static short[]? BarBox(int generic) => generic switch
    {
        PoolTable => new short[] { -PoolLength / 2, 0, -PoolWidth / 2, PoolLength / 2, PoolTop + 80, PoolWidth / 2 },
        // (a ball's box stands up out of the table's: the table's box top is PoolTop + 80, and a box inside another leaves the sort free to
        // draw the ball behind the table -- see BuildPoolBall)
        PoolWhite or PoolRed => new short[] { -PoolBallR - 10, 0, -PoolBallR - 10, PoolBallR + 10, PoolTop + 200, PoolBallR + 10 },
        BarFront => new short[] { -BarFrontLength / 2, 0, -BarHalfDeep, BarFrontLength / 2, BarBoxTop, BarHalfDeep },
        BarWest or BarEast => new short[] { -BarHalfDeep, 0, -BarArmLength / 2, BarHalfDeep, BarBoxTop, BarArmLength / 2 },
        // (the alley's other props: the boxes they stood in before the 2026-12-09 remodel -- CitadelProps.BowlingKit)
        _ => AlleyBox(generic),
    };
    // A straight piece of counter `length` long, its front to `front` (+z, -x or +x), round its own middle, its measures as they were
    // (BarDepth deep and BarHigh high under a slab 44 thick that overhangs 50 all round, the brass foot rail 70 before the front):
    //   - the front: a toe space under it, and a fielded panel to each bay -- a raised field, its four bevels -- in a darker frame;
    //   - the brass foot rail on brackets;
    //   - the back, the barman's side: open, a shelf in each bay between uprights, its inside dark;
    //   - the slab: red, its edges chamfered over a brass band, mitred at the corners;
    //   - the ends panelled as the front is;
    //   - glasses of beer and bottles on it, and on the front run the beer pumps.
    // In bays, a little over 500 long: the engine draws a body's faces here in the order of their farthest corners, with no depth,
    // and a long face would be drawn before everything that stands behind its near end. The alley's camera sees a piece's +x and +z
    // sides alone (the pieces stand unturned): `shown` says whether that is its front or its back, and the other is a plain board
    private static Body BuildBarCounter(byte[] header, float length, Vector3 front, bool frontShown, bool pumps)
    {
        var m = new CarMesh("the alley's bar", new[] { -1 }) { Limit = 1100 };
        var along = new Vector3(MathF.Abs(front.Z), 0, MathF.Abs(front.X));     // the piece's length across its front
        Vector3 At(float a, float d, float y) => along * a + front * d + AY * y;
        const float Slab = 44, Over = 50, Kick = 80, Toe = 30, Chamfer = 14, Field = 14, Bevel = 26, Stile = 60, Inside = 110, Shelf = 300;
        float h = length / 2, d = BarDepth / 2, top = BarHigh + Slab;
        Finish frame = AlleyOakDarkF, field = AlleyOakWarmF, slab = AlleyRedF, slabEdge = AlleyRedDeepF, dark = new(1 * 16 + 0, 0.5f);
        // (a fielded panel on the board from (a0, y0) to (a1, y1), `out` the board's way, `across` its length's)
        void Panel(Func<float, float, float, Vector3> at, Vector3 @out, Vector3 across, float a0, float a1, float y0, float y1)
        {
            HotelKit.Face(m, field, @out, at(a0 + Bevel, Field, y0 + Bevel), at(a1 - Bevel, Field, y0 + Bevel), at(a1 - Bevel, Field, y1 - Bevel), at(a0 + Bevel, Field, y1 - Bevel));
            HotelKit.Face(m, AlleyOakF, @out * Bevel - across * Field, at(a0, 0, y0), at(a0 + Bevel, Field, y0 + Bevel), at(a0 + Bevel, Field, y1 - Bevel), at(a0, 0, y1));
            HotelKit.Face(m, AlleyOakF, @out * Bevel + across * Field, at(a1, 0, y0), at(a1 - Bevel, Field, y0 + Bevel), at(a1 - Bevel, Field, y1 - Bevel), at(a1, 0, y1));
            HotelKit.Face(m, AlleyOakDarkF, @out * Bevel - AY * Field, at(a0, 0, y0), at(a1, 0, y0), at(a1 - Bevel, Field, y0 + Bevel), at(a0 + Bevel, Field, y0 + Bevel));
            HotelKit.Face(m, AlleyPineDarkF, @out * Bevel + AY * Field, at(a0, 0, y1), at(a1, 0, y1), at(a1 - Bevel, Field, y1 - Bevel), at(a0 + Bevel, Field, y1 - Bevel));
        }
        var bays = (int)MathF.Round(length / 520);
        float Cut(int k) => -h + k * length / bays;
        if (!frontShown) HotelKit.Face(m, frame, front, At(-h, d, 0), At(h, d, 0), At(h, d, BarHigh), At(-h, d, BarHigh));
        else HotelKit.Face(m, frame, -front, At(-h, -d, 0), At(h, -d, 0), At(h, -d, BarHigh), At(-h, -d, BarHigh));
        for (var k = 0; k < bays; k++)
        {
            float a0 = Cut(k), a1 = Cut(k + 1);
            if (frontShown)
            {
                // the front: the toe space, the board, its fielded panel
                HotelKit.Face(m, AlleyBlackF, front, At(a0, d - Toe, 0), At(a1, d - Toe, 0), At(a1, d - Toe, Kick), At(a0, d - Toe, Kick));
                HotelKit.Face(m, frame, front, At(a0, d, Kick), At(a1, d, Kick), At(a1, d, BarHigh), At(a0, d, BarHigh));
                Panel((a, o, y) => At(a, d + o, y), front, along, a0 + 56, a1 - 56, Kick + 64, BarHigh - 64);
            }
            else
            {
                // the back: an upright, the rails over and under the opening, and the opening's inside -- its back, its floor, its
                // side behind the upright, the shelf across it and the shelf's edge
                float o0 = a0 + Stile, o1 = k == bays - 1 ? a1 - Stile : a1, b = -d, inner = -d + Inside;
                HotelKit.Face(m, dark, -front, At(o0, inner, Stile), At(o1, inner, Stile), At(o1, inner, BarHigh - Stile), At(o0, inner, BarHigh - Stile));
                HotelKit.Face(m, dark, AY, At(o0, inner, Stile), At(o1, inner, Stile), At(o1, b, Stile), At(o0, b, Stile));
                HotelKit.Face(m, AlleyOakDarkF, along, At(o0, inner, Stile), At(o0, b, Stile), At(o0, b, BarHigh - Stile), At(o0, inner, BarHigh - Stile));
                HotelKit.Face(m, AlleyOakF, AY, At(o0, inner, Shelf), At(o1, inner, Shelf), At(o1, b, Shelf), At(o0, b, Shelf));
                HotelKit.Face(m, field, -front, At(o0, b, Shelf - 24), At(o1, b, Shelf - 24), At(o1, b, Shelf), At(o0, b, Shelf));
                HotelKit.Face(m, AlleyOakF, -front, At(a0, b, 0), At(o0, b, 0), At(o0, b, BarHigh), At(a0, b, BarHigh));
                HotelKit.Face(m, AlleyOakF, -front, At(o0, b, 0), At(o1, b, 0), At(o1, b, Stile), At(o0, b, Stile));
                HotelKit.Face(m, AlleyOakF, -front, At(o0, b, BarHigh - Stile), At(o1, b, BarHigh - Stile), At(o1, b, BarHigh), At(o0, b, BarHigh));
                if (k == bays - 1) HotelKit.Face(m, AlleyOakF, -front, At(o1, b, 0), At(a1, b, 0), At(a1, b, BarHigh), At(o1, b, BarHigh));
            }
            // the slab's top over the bay, and its two long edges: the chamfer and the brass band under it
            float s0 = k == 0 ? -h - Over : a0, s1 = k == bays - 1 ? h + Over : a1, reach = d + Over;
            float t0 = k == 0 ? s0 + Chamfer : s0, t1 = k == bays - 1 ? s1 - Chamfer : s1;
            HotelKit.Face(m, slab, AY, At(t0, -reach + Chamfer, top), At(t1, -reach + Chamfer, top), At(t1, reach - Chamfer, top), At(t0, reach - Chamfer, top));
            // (the first bay's edges in two, cut at its upright: whole, its far end past the counter's would have them drawn before
            // the rail over the first opening, which they overhang)
            foreach (var (b0, b1) in k == 0 ? new[] { (s0, a0 + Stile), (a0 + Stile, s1) } : new[] { (s0, s1) })
                foreach (var side in new[] { -1f, 1f })
                {
                    float e0 = b0 == s0 ? t0 : b0, e1 = b1 == s1 ? t1 : b1;
                    HotelKit.Face(m, slabEdge, front * side + AY, At(e0, side * (reach - Chamfer), top), At(e1, side * (reach - Chamfer), top), At(b1, side * reach, top - Chamfer), At(b0, side * reach, top - Chamfer));
                    HotelKit.Face(m, AlleyBrassF, front * side, At(b0, side * reach, BarHigh), At(b1, side * reach, BarHigh), At(b1, side * reach, top - Chamfer), At(b0, side * reach, top - Chamfer));
                }
        }
        // the ends: panelled, and the slab's edges over them
        foreach (var e in new[] { -1f, 1f })
        {
            HotelKit.Face(m, frame, along * e, At(e * h, -d, 0), At(e * h, d, 0), At(e * h, d, BarHigh), At(e * h, -d, BarHigh));
            Panel((a, o, y) => At(e * (h + o), a, y), along * e, front, -d + 50, d - 50, Kick + 64, BarHigh - 64);
            float reach = d + Over, far = e * (h + Over);
            HotelKit.Face(m, slabEdge, along * e + AY, At(far - e * Chamfer, -reach + Chamfer, top), At(far - e * Chamfer, reach - Chamfer, top), At(far, reach, top - Chamfer), At(far, -reach, top - Chamfer));
            HotelKit.Face(m, AlleyBrassF, along * e, At(far, -reach, BarHigh), At(far, reach, BarHigh), At(far, reach, top - Chamfer), At(far, -reach, top - Chamfer));
        }
        // the foot rail before the front: a brass tube, a bracket to the board at each bay's end
        const float RailOut = 70, RailHigh = 120;
        AlleyTube(m, Enumerable.Range(0, bays + 1).Select(k => At(Cut(k) + (k == 0 ? 20 : k == bays ? -20 : 0), d + RailOut, RailHigh)).ToArray(), 18, AlleyBrassF, 5, closed: true);
        if (frontShown)
            for (var k = 0; k <= bays; k++)
            {
                var a = Cut(k) + (k == 0 ? 60 : k == bays ? -60 : 0);
                HotelKit.Face(m, AlleyBrassDarkF, AY, At(a - 12, d, RailHigh + 8), At(a + 12, d, RailHigh + 8), At(a + 12, d + RailOut, RailHigh + 8), At(a - 12, d + RailOut, RailHigh + 8));
                HotelKit.Face(m, AlleyBrassDarkF, along, At(a + 12, d, RailHigh - 40), At(a + 12, d + RailOut, RailHigh - 8), At(a + 12, d + RailOut, RailHigh + 8), At(a + 12, d, RailHigh + 8));
            }
        // on the slab: glasses of beer, each with its head, and bottles; the front run's two beer pumps
        var item = 0;
        for (var a = -h + 330; a < h - 250; a += length > 3500 ? 520 : 560, item++)
        {
            var foot = At(a, item % 2 == 0 ? -70 : 60, top);
            if (item % 3 == 1)
                AlleyLathe(m, foot, AY, AX, AZ, new[] { (25f, 0f), (25f, 104f), (11f, 150f), (11f, 196f), (14f, 200f), (0f, 208f) }, 5,
                    (band, _) => band >= 3 ? AlleyGoldF : item % 2 == 0 ? AlleyGlassGreenF : AlleyGlassBrownF, 0.5f);
            else
                AlleyLathe(m, foot, AY, AX, AZ, new[] { (18f, 0f), (23f, 58f), (24f, 78f), (0f, 84f) }, 5, (band, _) => band == 0 ? new Finish(6 * 16 + 5, 1f) : AlleyCreamF, 0.5f);
        }
        if (pumps)
            foreach (var a in new[] { 150f, 250f })
                AlleyLathe(m, At(a, -90, top), AY, AX, AZ, new[] { (30f, 0f), (30f, 16f), (15f, 30f), (15f, 76f), (15f, 76f), (19f, 84f), (22f, 200f), (13f, 214f), (0f, 220f) }, 5,
                    (band, _) => band < 4 ? AlleyBrassF : band < 7 ? AlleyBlackF : AlleyRedBrightF, 0.5f);
        return m.ToBody(header);
    }
    public static Body BuildBarFront(byte[] header) => BuildBarCounter(header, BarFrontLength, Vector3.UnitZ, true, true);
    public static Body BuildBarWest(byte[] header) => BuildBarCounter(header, BarArmLength, -Vector3.UnitX, false, false);
    public static Body BuildBarEast(byte[] header) => BuildBarCounter(header, BarArmLength, Vector3.UnitX, true, false);

    // The bottles' shelves on the wall behind the barman (its back at -z), as long and as high as they were, the shelves at their
    // heights: a back board between two pilasters under a moulded cornice; a cupboard's front under the lowest shelf; three shelves,
    // their front edges lighter; behind the top shelf a mirror in three lights between gilt bars, a streak of shine across each; and
    // bottles of every colour along the shelves, each turned -- its body, its shoulder, its neck and a cap.
    // (The shelves and the cornice in bays and the pilasters in lengths a shelf high, for the engine's order of faces; a bottle no
    // taller than 230, so the shelf over it hides none of it and need not be drawn after it)
    public static Body BuildBarShelf(byte[] header)
    {
        var m = new CarMesh("the alley's bottles", new[] { -1 }) { Limit = 1100 };
        const float H = ShelfLength / 2f, Depth = 240, High = 1700, Post = 60, Board = 8, Thick = 30, Cornice = 1600;
        float[] shelves = { 300f, 650f, 1000f };
        const int Bays = 3;
        float Cut(int k) => -H + Post / 2 + k * (ShelfLength - Post) / Bays;
        HotelKit.Face(m, AlleyOakDarkF, AZ, new(-H, 0, Board), new(H, 0, Board), new(H, High, Board), new(-H, High, Board));
        // the mirror behind the top shelf: three lights, a streak of shine across each, gilt bars between and round them
        const float M0 = 1090, M1 = 1540, Bar = 44, Proud = 24;
        for (var k = 0; k < Bays; k++)
        {
            float x0 = Cut(k) + Bar / 2, x1 = Cut(k + 1) - Bar / 2;
            HotelKit.Face(m, new Finish(11 * 16 + 4, 0.7f), AZ, new(x0, M0, Board + 2), new(x1, M0, Board + 2), new(x1, M1, Board + 2), new(x0, M1, Board + 2));
            foreach (var (at, wide) in new[] { (0.22f, 90f), (0.62f, 40f) })
            {
                var x = x0 + (x1 - x0) * at;
                HotelKit.Unlit(m, 11 * 16 + 9, AZ, new(x, M0, Board + 4), new(x + wide, M0, Board + 4), new(x + wide + 300, M1, Board + 4), new(x + 300, M1, Board + 4));
            }
            // (the bars under and over this light)
            HotelKit.Face(m, AlleyGoldF, AZ, new(x0, M0 - Bar, Proud), new(x1, M0 - Bar, Proud), new(x1, M0, Proud), new(x0, M0, Proud));
            HotelKit.Face(m, AlleyBrassF, AY, new(x0, M0, Board), new(x1, M0, Board), new(x1, M0, Proud), new(x0, M0, Proud));
            HotelKit.Face(m, AlleyGoldF, AZ, new(x0, M1, Proud), new(x1, M1, Proud), new(x1, M1 + Bar, Proud), new(x0, M1 + Bar, Proud));
        }
        for (var k = 0; k <= Bays; k++)
        {
            var x = Cut(k);
            HotelKit.Face(m, AlleyGoldF, AZ, new(x - Bar / 2, M0 - Bar, Proud), new(x + Bar / 2, M0 - Bar, Proud), new(x + Bar / 2, M1 + Bar, Proud), new(x - Bar / 2, M1 + Bar, Proud));
            HotelKit.Face(m, AlleyBrassDarkF, AX, new(x + Bar / 2, M0, Board), new(x + Bar / 2, M0, Proud), new(x + Bar / 2, M1, Proud), new(x + Bar / 2, M1, Board));
        }
        // the cupboard's front under the lowest shelf, and its toe space
        for (var k = 0; k < Bays; k++)
        {
            HotelKit.Face(m, AlleyBlackF, AZ, new(Cut(k), 0, Depth - 30), new(Cut(k + 1), 0, Depth - 30), new(Cut(k + 1), 60, Depth - 30), new(Cut(k), 60, Depth - 30));
            HotelKit.Face(m, AlleyOakF, AZ, new(Cut(k), 60, Depth), new(Cut(k + 1), 60, Depth), new(Cut(k + 1), shelves[0] - Thick, Depth), new(Cut(k), shelves[0] - Thick, Depth));
        }
        // the shelves: each bay's top and its front edge
        foreach (var y in shelves)
            for (var k = 0; k < Bays; k++)
            {
                HotelKit.Face(m, AlleyOakF, AY, new(Cut(k), y, Board), new(Cut(k + 1), y, Board), new(Cut(k + 1), y, Depth), new(Cut(k), y, Depth));
                HotelKit.Face(m, AlleyOakWarmF, AZ, new(Cut(k), y - Thick, Depth), new(Cut(k + 1), y - Thick, Depth), new(Cut(k + 1), y, Depth), new(Cut(k), y, Depth));
            }
        // the bottles
        Finish[] glass = { AlleyGlassGreenF, AlleyRedBrightF, AlleyGoldF, AlleyGlassBlueF, AlleyCreamF, AlleyGlassBrownF, new Finish(7 * 16 + 4, 1f), AlleyGlassClearF };
        var rnd = new Random(16);
        foreach (var y in shelves)
            for (var x = -H + 150f; x < H - 240; x += 170 + rnd.Next(0, 70))
            {
                float tall = 150 + rnd.Next(0, 80), r = 22 + rnd.Next(0, 9);
                var f = glass[rnd.Next(glass.Length)];
                AlleyLathe(m, new Vector3(x, y, 140), AY, AX, AZ, new[] { (r, 0f), (r, tall * 0.56f), (r * 0.4f, tall * 0.74f), (r * 0.36f, tall * 0.95f), (0f, tall) }, 4,
                    (band, _) => band == 3 ? AlleyChromeF : f, 0.5f);
            }
        // the pilasters, in lengths a shelf high, and the cornice over all: its fascia, the cove under its top, its top's edge and its top
        float[] lengths = { 0f, shelves[0], shelves[1], shelves[2], Cornice };
        foreach (var x in new[] { -H, H })
            for (var k = 0; k + 1 < lengths.Length; k++)
            {
                HotelKit.Face(m, AlleyOakWarmF, AZ, new(x - Post / 2, lengths[k], Depth + 10), new(x + Post / 2, lengths[k], Depth + 10), new(x + Post / 2, lengths[k + 1], Depth + 10), new(x - Post / 2, lengths[k + 1], Depth + 10));
                HotelKit.Face(m, AlleyOakF, AX, new(x + Post / 2, lengths[k], 0), new(x + Post / 2, lengths[k], Depth + 10), new(x + Post / 2, lengths[k + 1], Depth + 10), new(x + Post / 2, lengths[k + 1], 0));
            }
        for (var k = 0; k < Bays; k++)
        {
            float x0 = k == 0 ? -H - Post / 2 : Cut(k), x1 = k == Bays - 1 ? H + Post / 2 : Cut(k + 1);
            HotelKit.Face(m, AlleyOakWarmF, AZ, new(x0, Cornice, Depth + 10), new(x1, Cornice, Depth + 10), new(x1, Cornice + 40, Depth + 10), new(x0, Cornice + 40, Depth + 10));
            HotelKit.Face(m, AlleyOakF, AZ - AY, new(x0, Cornice + 40, Depth + 10), new(x1, Cornice + 40, Depth + 10), new(x1, Cornice + 76, Depth + 46), new(x0, Cornice + 76, Depth + 46));
            HotelKit.Face(m, AlleyPineF, AZ, new(x0, Cornice + 76, Depth + 46), new(x1, Cornice + 76, Depth + 46), new(x1, High, Depth + 46), new(x0, High, Depth + 46));
            HotelKit.Face(m, AlleyOakWarmF, AY, new(x0, High, 0), new(x1, High, 0), new(x1, High, Depth + 46), new(x0, High, Depth + 46));
        }
        HotelKit.Face(m, AlleyOakF, AX, new(H + Post / 2, Cornice, 0), new(H + Post / 2, Cornice, Depth + 10), new(H + Post / 2, High, Depth + 46), new(H + Post / 2, High, 0));
        return m.ToBody(header);
    }

    // The pool table: along x, its measures as they were (the cloth PoolTop up, 110 of rail and cushion round it, the rails' tops 60
    // over the cloth, six pockets, the legs 160 in from the corners). The rails are wood with a bevelled outer edge, the cushions cloth
    // sloping down from them to a nose over the cloth; each pocket a hole between the rails' ends -- its leather sides, the dark at
    // its bottom, a brass plate round its outside; the frame under the rails a recessed apron on turned legs; the balls racked at one
    // end, a cube of chalk on the rail.
    // Built for the alley's camera (from +x +z, the tables unturned) and the engine's way with a body there -- no depth, each face
    // drawn in the order of its farthest corner: the long sides and the apron are in bays cut at the same places, a pocket's bottom
    // stops where its near sides hide it, the back corner's leg is not made and the others only as high as they are seen under the
    // apron (whole, a leg's faces sorted over the cloth drew it through the table -- the user, 2026-11-21: "The leg should be entirely
    // hidden by the table and the area isn't 3D so it doesn't even need to be drawn")
    public static Body BuildPoolTable(byte[] header)
    {
        var m = new CarMesh("the alley's pool table", new[] { -1 }) { Limit = 1100 };
        const float L = PoolLength / 2f, W = PoolWidth / 2f, Rail = 110, RailTop = PoolTop + 60, Nose = PoolTop + 36, Hole = PoolTop + 28, Mouth = 60;
        const float Wood = 70, Edge = 14, Plate = 44, Skirt = PoolTop - 60, Under = PoolTop - 180, Recess = 30;
        Finish cloth = new(8 * 16 + 5, 0.7f), cushion = new(8 * 16 + 4, 0.9f), wood = AlleyOakWarmF, frame = AlleyOakF;
        HotelKit.Face(m, cloth, AY, new(-L + Rail, PoolTop, -W + Rail), new(L - Rail, PoolTop, -W + Rail), new(L - Rail, PoolTop, W - Rail), new(-L + Rail, PoolTop, W - Rail));
        // the rails between the pockets, each: the wood's top, the cushion's slope and its nose, and its two ends, a pocket's sides
        foreach (var (n, u, far, pieces) in new[]
                 {
                     (-AZ, AX, W, new[] { (-L + Rail, -Mouth), (Mouth, L - Rail) }), (-AX, AZ, L, new[] { (-W + Rail, W - Rail) }),
                     (AX, AZ, L, new[] { (-W + Rail, W - Rail) }), (AZ, AX, W, new[] { (-L + Rail, -Mouth), (Mouth, L - Rail) }),
                 })
        {
            Vector3 P(float a, float d, float y) => u * a + n * d + AY * y;
            foreach (var (a0, a1) in pieces)
            {
                HotelKit.Face(m, wood, AY, P(a0, far - Wood, RailTop), P(a1, far - Wood, RailTop), P(a1, far - Edge, RailTop), P(a0, far - Edge, RailTop));
                HotelKit.Face(m, cushion, AY * (Rail - Wood) - n * (RailTop - Nose), P(a0, far - Rail, Nose), P(a1, far - Rail, Nose), P(a1, far - Wood, RailTop), P(a0, far - Wood, RailTop));
                HotelKit.Face(m, cushion, -n, P(a0, far - Rail, PoolTop), P(a1, far - Rail, PoolTop), P(a1, far - Rail, Nose), P(a0, far - Rail, Nose));
                foreach (var (a, way) in new[] { (a0, -1f), (a1, 1f) })
                {
                    HotelKit.Face(m, AlleyLeatherF, u * way, P(a, far - Rail, Hole), P(a, far - Rail, Nose), P(a, far - Wood, RailTop), P(a, far - Wood, Hole));
                    HotelKit.Face(m, AlleyLeatherF, u * way, P(a, far - Wood, Hole), P(a, far - Wood, RailTop), P(a, far - Plate, RailTop), P(a, far - Plate, Hole));
                }
            }
        }
        // the pockets: four at the corners, between two rails' ends, and one in the middle of each long rail
        foreach (var (x0, x1, z0, z1) in new[]
                 {
                     (-L + Plate, -L + Rail, -W + Plate, -W + Rail), (-Mouth, Mouth, -W + Plate, -W + Rail), (L - Rail, L - Plate, -W + Plate, -W + Rail),
                     (-L + Plate, -L + Rail, W - Rail, W - Plate), (-Mouth, Mouth, W - Rail, W - Plate), (L - Rail, L - Plate, W - Rail, W - Plate),
                 })
        {
            // (its bottom: as far toward the camera as the brass plate lets it be seen where the plate is on its near side -- 32
            // down, so 40 short of it: the table's long side under the plate is drawn before the pocket; a rail's end on its near
            // side is drawn after it, and hides what it hides)
            float hidden = (RailTop - Hole) / 0.8f, xs = x1 > L - Rail ? x1 - hidden : x1, zs = z0 > 0 ? z1 - hidden : z1;
            HotelKit.Unlit(m, 3 * 16 + 0, AY, new(x0, Hole, z0), new(xs, Hole, z0), new(xs, Hole, zs), new(x0, Hole, zs));
            // (its sides the rails' ends don't make: under the brass plate, and its mouth on the cloth)
            if (x0 < -L + Rail) HotelKit.Face(m, AlleyLeatherF, AX, new(x0, Hole, z0), new(x0, Hole, z1), new(x0, RailTop, z1), new(x0, RailTop, z0));
            if (x1 > L - Rail) HotelKit.Face(m, AlleyLeatherF, -AX, new(x1, Hole, z0), new(x1, Hole, z1), new(x1, RailTop, z1), new(x1, RailTop, z0));
            if (z0 < 0) HotelKit.Face(m, AlleyLeatherF, AZ, new(x0, Hole, z0), new(x1, Hole, z0), new(x1, RailTop, z0), new(x0, RailTop, z0));
            else HotelKit.Face(m, AlleyLeatherF, -AZ, new(x0, Hole, z1), new(x1, Hole, z1), new(x1, RailTop, z1), new(x0, RailTop, z1));
            if (x1 - x0 > Rail) HotelKit.Unlit(m, 3 * 16 + 0, z0 < 0 ? AZ : -AZ, new(x0, PoolTop, z0 < 0 ? z1 : z0), new(x1, PoolTop, z0 < 0 ? z1 : z0), new(x1, Hole, z0 < 0 ? z1 : z0), new(x0, Hole, z0 < 0 ? z1 : z0));
            // (the brass plate round its outside, level with the rails' tops)
            float zp0 = z0 < 0 ? -W + Edge : z1, zp1 = z0 < 0 ? z0 : W - Edge;
            float xa = x0 < -L + Rail ? -L + Edge : x0, xb = x1 > L - Rail ? L - Edge : x1;
            HotelKit.Face(m, AlleyBrassF, AY, new(xa, RailTop, zp0), new(xb, RailTop, zp0), new(xb, RailTop, zp1), new(xa, RailTop, zp1));
            float zq0 = z0 < 0 ? z0 : z0, zq1 = z0 < 0 ? z1 : z1;
            if (x0 < -L + Rail) HotelKit.Face(m, AlleyBrassF, AY, new(-L + Edge, RailTop, zq0), new(x0, RailTop, zq0), new(x0, RailTop, zq1), new(-L + Edge, RailTop, zq1));
            if (x1 > L - Rail) HotelKit.Face(m, AlleyBrassF, AY, new(x1, RailTop, zq0), new(L - Edge, RailTop, zq0), new(L - Edge, RailTop, zq1), new(x1, RailTop, zq1));
        }
        // the rails' bevelled outer edge and their sides, and the apron under them set back, the long sides in five bays and the
        // ends in three, cut at the same places
        foreach (var (n, u, far, half) in new[] { (-AZ, AX, W, L), (-AX, AZ, L, W), (AX, AZ, L, W), (AZ, AX, W, L) })
        {
            Vector3 P(float a, float d, float y) => u * a + n * d + AY * y;
            var bays = half > 800 ? 5 : 3;
            for (var k = 0; k < bays; k++)
            {
                float At(int i, float reach) => i == 0 ? -reach : i == bays ? reach : (half - Recess) * (2f * i / bays - 1);
                HotelKit.Face(m, wood, n + AY, P(At(k, half - Edge), far - Edge, RailTop), P(At(k + 1, half - Edge), far - Edge, RailTop), P(At(k + 1, half), far, RailTop - Edge), P(At(k, half), far, RailTop - Edge));
                HotelKit.Face(m, wood, n, P(At(k, half), far, Skirt), P(At(k + 1, half), far, Skirt), P(At(k + 1, half), far, RailTop - Edge), P(At(k, half), far, RailTop - Edge));
                HotelKit.Face(m, frame, n, P(At(k, half - Recess), far - Recess, Under), P(At(k + 1, half - Recess), far - Recess, Under), P(At(k + 1, half - Recess), far - Recess, Skirt), P(At(k, half - Recess), far - Recess, Skirt));
            }
        }
        // the legs: turned, a bulb over the ankle, a square of neck under the frame (the three the camera sees, up to where the apron
        // hides them)
        foreach (var (x, z) in new[] { (L - 160, -W + 160), (-L + 160, W - 160), (L - 160, W - 160) })
            AlleyLathe(m, new Vector3(x, 0, z), AY, AX, AZ,
                new[] { (50f, 0f), (56f, 16f), (40f, 38f), (44f, 72f), (68f, 122f), (68f, 150f), (46f, 190f), (46f, 204f), (62f, 216f), (62f, 264f) },
                8, (band, _) => band < 2 ? AlleyOakDarkF : frame, 0.5f);
        // the balls: a triangle of reds and golds, the black in it (the white and the red in play are actors of their own -- PoolWhite,
        // PoolRed -- and so is the player's cue, PoolCueLaid, slid back and through with his stroke)
        Finish red = new(4 * 16 + 5, 1f), gold = new(6 * 16 + 8, 0.7f), black = new(3 * 16 + 1, 0.5f);
        var balls = new[] { red, gold, red, gold, black, red, gold, red, gold, red };
        var count = 0;
        for (var row = 0; row < 4; row++)
            for (var k = 0; k <= row; k++)
                HotelKit.Orb(m, new Vector3(L - 420 + row * 52, PoolTop + 26, (k - row / 2f) * 60), 26, balls[count++ % balls.Length], 6, 3);
        // a cube of chalk on the near rail
        HotelKit.HardBox(m, new Vector3(-330, RailTop + 13, W - 42), new Vector3(30, 26, 30), AlleyGlassBlueF, new Finish(12 * 16 + 7, 0.8f));
        return m.ToBody(header);
    }

    // A ball in play on the cloth, an actor of its own so it can roll (PoolWhite, PoolRed): its own box, taller than the table's box top,
    // so the engine's sort has the two apart -- a box wholly inside the table's left the ball drawn behind the table it sits on
    // (reference: the catwalk and the bar's counter, where the same sort put an actor on the wrong side of a prop). A ball of
    // polygons, lit round (`colour`: its brightest; its shades run down from it)
    public static Body BuildPoolBall(byte[] header, int colour)
    {
        var m = new CarMesh("a pool ball", new[] { -1 });
        HotelKit.Orb(m, new Vector3(0, PoolBallR, 0), PoolBallR, new Finish(colour - Math.Min(colour & 15, 8), 0.9f), 8, 5);
        return m.ToBody(header);
    }

    // A cue from its butt's end to its tip's: a rubber bumper, the butt's dark wrap, a brass ring, the ash shaft tapering, an ivory
    // ferrule and the blue-chalked tip -- turned round its own line, six-sided, lit round
    private static void AlleyCue(CarMesh m, Vector3 butt, Vector3 tip)
    {
        var way = Vector3.Normalize(tip - butt);
        var length = (tip - butt).Length();
        var u = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > 0.9f ? AX : AY));
        AlleyLathe(m, butt, way, u, Vector3.Cross(way, u),
            new[] { (0f, 0f), (17f, 4f), (19f, 18f), (19f, 18f), (17f, length * 0.26f), (20f, length * 0.26f), (20f, length * 0.26f + 14), (16f, length * 0.26f + 14),
                    (10f, length - 64), (10f, length - 64), (10f, length - 22), (10f, length - 22), (8f, length - 6), (0f, length) },
            6, (band, _) => band < 2 ? AlleyBlackF : band < 4 ? AlleyLeatherF : band < 7 ? AlleyBrassF : band < 9 ? AlleyAshF : band < 11 ? AlleyIvoryF : AlleyGlassBlueF);
    }

    // A cue leaning against the table's end (its tip up, at -x of its foot)
    public static Body BuildPoolCue(byte[] header)
    {
        var m = new CarMesh("a cue", new[] { -1 });
        AlleyCue(m, new Vector3(0, 0, 0), new Vector3(-268, 1400, 0));
        return m.ToBody(header);
    }

    // The pool player's stance (BowlingAnims.Pool, the sailor -- entity 297 -- bent over the table, facing +z): his bones' ways, the torso 2
    // over the hips, the right arm 7 8 drawing the cue back (`stroke` 0), at the ball (1) or through (2), the left 12 13 the bridge, the legs
    // 17 18 and 21 22 straight; his hips down PoolDrop
    public const int PoolDrop = 120, PoolStand = 330;
    public static Dictionary<int, Vector3> PoolAims(int stroke)
    {
        static Vector3 N(float x, float y, float z) => Vector3.Normalize(new Vector3(x, y, z));
        // (3: at the ball but a touch back -- the sighting waggle of his stance between shots, so he is not frozen over the table)
        var fore = stroke switch { 0 => N(0.05f, -0.75f, -0.66f), 1 => N(0, -1, 0.05f), 3 => N(0.02f, -0.95f, -0.2f), _ => N(0, -0.55f, 0.84f) };
        return new Dictionary<int, Vector3>
        {
            [2] = N(0, 0.5f, 0.87f),
            [17] = N(0.12f, -1, -0.05f), [18] = N(0, -1, 0.05f), [21] = N(-0.12f, -1, 0.1f), [22] = N(0, -1, 0.05f),
            [12] = N(-0.2f, -0.35f, 0.92f), [13] = N(0.12f, -0.55f, 0.83f),
            [7] = N(0.3f, 0.05f, -0.95f), [8] = fore,
        };
    }

    // His cue, laid along his line of play (+z, placed where he stands and turned as he is): its butt back by his right hip, over the cloth
    // past where his left hand bridges it, its tip at the white
    public static Body BuildPoolCueLaid(byte[] header)
    {
        var m = new CarMesh("the pool player's cue", new[] { -1 });
        // (its box only just over the table's -- the table's drawn over a cue whose box runs into it: the tip over the cushion, the white
        // there; the player stands PoolStand back from the table's end)
        Vector3 butt = new(-150, PoolTop + 250, -420), tip = new(-40, PoolTop + 90, PoolStand + 60);   // (on his side toward the camera: -x)
        AlleyCue(m, butt, tip + Vector3.Normalize(tip - butt) * 50);
        return m.ToBody(header);
    }
}

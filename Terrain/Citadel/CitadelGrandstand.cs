using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// The town circuit's grandstand (the user, 2026-12-27: "One of the NPCs on Citadel island mentions a grandstand, but we don't have one, the
// position Twinsen is currently at in my game may be a good candidate for adding one, perhaps along the length of the fence that he's
// facing"): the neighbour's "I went to bed with a puddle outside my door and woke up with a grandstand". Along the trellis fence south of
// the storm car's yard (scene 42, cube (8, 9), the fence's three panels x 9756-20652 at z 26268), on the flat grass between it and the
// paved strip, its back to the fence, looking out over the road. In the fine weather's file only (CITABAU): the storm track's deck is over
// the spot in the other, and it is the town circuit that was built in one night.
//
// Three sections alike, Wide across, each of three seat rows -- a barrier in front, a deck of planks, moulded seats on their brackets, a
// red row, a white one and a blue one going up -- with an aisle at its left end, half steps up it; a back wall of ribbed sheeting; a roof
// over the back rows on posts and struts, red and white stripes, a chequered board along its front edge, a pennant over each post; and
// the stand's two ends closed, a handrail down each. Bodies of the build's own, each section's placed three times.
//
// Its boxes are a row's each (a decor has one box), so Twinsen can jump up it from the aisles: the barrier's is the seats' width only.
internal static class CitadelGrandstand
{
    private const int CubeX = 8, CubeZ = 9;
    // the stand's middle along the fence, its back wall's foot, the ground there (flat but for a bank of 17 at the front, sunk into)
    private const int MiddleX = 15204, BackZ = 26190, Ground = 250;
    private const int Sections = 3;
    // a section: its width, its aisle's (at its left end), a row's depth and its rise, the first deck's height; the first row's deck goes on
    // LegRoom further out to the barrier, for its people's feet (the rows behind it have theirs under the seats in front)
    private const float Wide = 3132, Aisle = 642, Deep = 485, Rise = 360, First = 170;
    private const int Rows = 3, Seats = 5;
    private const float Front = -Rows * Deep, LegRoom = 150, WallTop = 1720, RoofBack = 2420, RoofFront = 2760, RoofOut = -1330;

    // (the island's palette, a ramp's low entries: the light runs them up)
    private static readonly Finish Plank = new(1 * 16 + 7, 0.9f), PlankMid = new(1 * 16 + 6, 0.9f), PlankDark = new(1 * 16 + 3, 0.8f), Steel = new(3 * 16 + 6, 1), SteelDark = new(3 * 16 + 2, 0.8f),
        Sheet = new(3 * 16 + 5, 0.9f), Red = new(4 * 16 + 5, 1), RedUnder = new(4 * 16 + 2, 0.7f), White = new(3 * 16 + 11, 0.5f), WhiteUnder = new(3 * 16 + 7, 0.5f),
        Blue = new(12 * 16 + 5, 1), BlueUnder = new(12 * 16 + 2, 0.7f), Yellow = new(6 * 16 + 10, 0.8f), Ink = new(3 * 16 + 0, 0.2f), Chalk = new(3 * 16 + 12, 0.4f);

    public static readonly (string Name, Func<CarMesh> Make)[] Bodies =
    {
        ("the grandstand's first row", () => Row(0)), ("the grandstand's second row", () => Row(1)), ("the grandstand's third row", () => Row(2)),
        ("the grandstand's back wall", Wall), ("the grandstand's roof", Roof), ("the grandstand's left end", () => End(false)), ("the grandstand's right end", () => End(true)),
        ("the grandstand's barrier", Barrier),
    };

    public static void Place(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (island.CubeAt(CubeX, CubeZ) is not { } cube || o.NewBodyBase < 0) { report.Notes.Add("the town circuit's grandstand left out: no cube or no new bodies' base"); return; }
        var sizes = new List<string>();
        var body = Bodies.Select(b =>
        {
            var made = b.Make().ToBody(new byte[96]);
            made.Static = true;
            report.NewBodies.Add(made.Write());
            sizes.Add($"{made.Vertices.Count}/{made.Faces.Count}");
            return o.NewBodyBase + report.NewBodies.Count - 1;
        }).ToArray();
        void Put(int what, float x, (float X0, float X1, float Y0, float Y1, float Z0, float Z1) box)
        {
            var d = IslandDecors.Blank(body[what], (int)x, Ground, BackZ, 0);
            d.XMin = (int)(x + box.X0); d.XMax = (int)(x + box.X1); d.YMin = (int)(Ground + box.Y0); d.YMax = (int)(Ground + box.Y1);
            d.ZMin = (int)(BackZ + box.Z0); d.ZMax = (int)(BackZ + box.Z1);
            cube.Decors.Add(d);
        }
        const float half = Wide / 2;
        for (var s = 0; s < Sections; s++)
        {
            var x = MiddleX + (s - (Sections - 1) / 2f) * Wide;
            for (var r = 0; r < Rows; r++) Put(r, x, (-half, half, -60, First + r * Rise, Front + r * Deep, 0));
            // (the wall's box on through the fence behind it, z 26268-26468, and up past the roof: a jump from the top row went through a
            // thin one, and over one as high as the sheeting)
            Put(3, x, (-half, half, 0, RoofFront + 200, -60, 278));
            // (the roof on its posts behind the wall, out of everyone's way: a box with its top under its bottom touches nothing, and is drawn
            // with its foot behind the camera -- DECORS.CPP)
            Put(4, x, (-half, half, WallTop, -32000 - Ground, RoofOut, 160));
            Put(7, x, (-half + Aisle, half, 0, First + 470, Front - LegRoom - 60, Front - 10));
        }
        const float all = Sections * Wide / 2;
        Put(5, MiddleX - all, (-40, 0, 0, First + 2 * Rise + 700, -Deep, 40));
        Put(6, MiddleX + all, (0, 40, 0, First + 2 * Rise + 700, -Deep, 40));
        report.Notes.Add($"the town circuit's grandstand along the trellis fence in cube ({CubeX},{CubeZ}), x {MiddleX - all:0}-{MiddleX + all:0}, z {BackZ + Front - LegRoom - 60:0}-{BackZ + 40}: " +
                         $"{Sections} sections of {Rows} rows, bodies (points/polygons) {string.Join(", ", sizes)}");
    }

    // Where someone in a seat has their feet's middle (island units: the seat's foot on its row's deck, CitadelSpectators), and the seats'
    // shape from there (Seat's shell: its pan's top, the back's face, how far a foot can go before it is through the back rest in front)
    public static Vector3 SeatFoot(int section, int row, int seat) => new(
        CubeX * 32768 + MiddleX + (section - (Sections - 1) / 2f) * Wide - Wide / 2 + Aisle + (Wide - Aisle) / Seats * (seat + 0.5f),
        Ground + First + row * Rise, CubeZ * 32768 + BackZ + Front + (row + 1) * Deep - 70);
    public static readonly Crowd.Spectators.Chair Chair = new(Top: 312, Back: 34, Room: 495);

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // a pipe from a to b: one smooth band round it, its ends open (they are in a joint, a wall or the ground; a knob closes the others)
    private static void Pipe(CarMesh m, Vector3 a, Vector3 b, float r, Finish f, int n = 6)
    {
        var len = (b - a).Length();
        var axis = (b - a) / len;
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
        HotelKit.Lathe(m, a, axis, u, Vector3.Cross(axis, u), new[] { (r, 0f), (r, len) }, n, _ => f);
    }

    // A seat row: its deck of three planks on a dark riser, the aisle's half step, its seats
    private static CarMesh Row(int r)
    {
        var m = new CarMesh($"the grandstand's row {r + 1}", new[] { -1 }) { Limit = 1100 };
        float top = First + r * Rise, z0 = Front + r * Deep, z1 = z0 + Deep, below = r == 0 ? -60 : top - Rise;
        const float half = Wide / 2, thick = 46, gap = 10;
        // the riser, set back under the deck's lip, a steel strip along its foot
        HotelKit.Face(m, PlankDark, -Vector3.UnitZ, V(-half, below, z0 + 26), V(half, below, z0 + 26), V(half, top - thick, z0 + 26), V(-half, top - thick, z0 + 26));
        HotelKit.HardBox(m, V(0, below + 30, z0 + 18), V(Wide, 26, 16), SteelDark);
        // the planks, their ends open to the next section's
        for (var k = 0; k < 3; k++)
        {
            var w = Deep / 3;
            HotelKit.HardBox(m, V(0, top - thick / 2, z0 + w * (k + 0.5f)), V(Wide - 4, thick, w - gap), k % 2 == 0 ? Plank : PlankMid);
        }
        // (a yellow edge on the step where the aisle comes up)
        HotelKit.HardBox(m, V(-half + Aisle / 2, top - 8, z0 + 14), V(Aisle - 90, 22, 34), Yellow);
        // the aisle's half step up to this row
        var step = r == 0 ? First : Rise;
        HotelKit.BevelBox(m, V(-half + Aisle / 2, below + step / 4, z0 - 92), V(Aisle - 110, step / 2, 184), 12, Plank);
        // the seats
        var (shell, under) = r switch { 0 => (Red, RedUnder), 1 => (White, WhiteUnder), _ => (Blue, BlueUnder) };
        const float pitch = (Wide - Aisle) / Seats;
        for (var s = 0; s < Seats; s++) Seat(m, V(-half + Aisle + pitch * (s + 0.5f), top, z1 - 70), shell, under);
        return m;
    }

    // The barrier in front of the first row's seats: boards between steel posts, red and white by turns, a round rail over them, and the deck
    // from the row's own out to it, on a dark base
    private static CarMesh Barrier()
    {
        var m = new CarMesh("the grandstand's barrier", new[] { -1 }) { Limit = 1100 };
        const float half = Wide / 2;
        float x0 = -half + Aisle + 20, x1 = half - 20, zb = Front - LegRoom - 35;
        const int bays = 4;
        for (var k = 0; k <= bays; k++)
        {
            var x = x0 + (x1 - x0) * k / bays;
            Pipe(m, V(x, -60, zb), V(x, First + 450, zb), 24, Steel);
            HotelKit.Orb(m, V(x, First + 462, zb), 34, Steel, 6, 3);
        }
        Pipe(m, V(x0, First + 400, zb), V(x1, First + 400, zb), 22, Steel, 8);
        for (var k = 0; k < bays; k++)
        {
            float a = x0 + (x1 - x0) * k / bays + 34, b = x0 + (x1 - x0) * (k + 1) / bays - 34;
            HotelKit.HardBox(m, V((a + b) / 2, First + 150, zb), V(b - a, 330, 34), k % 2 == 0 ? Red : White, bottom: true);
        }
        HotelKit.HardBox(m, V((x0 + half) / 2, First - 23, Front - LegRoom / 2 - 5), V(half - x0, 46, LegRoom - 6), PlankMid);
        HotelKit.HardBox(m, V((x0 + half) / 2, (First - 46 - 60) / 2, Front - LegRoom / 2 + 8), V(half - x0 - 8, First - 46 + 60, LegRoom - 20), PlankDark);
        return m;
    }

    // A moulded seat, its foot's middle at `at` on the deck, facing -z: a shell from its rolled front lip over the pan and round up the back
    // to a rolled top, dished across, its points shared (lit as the smooth thing it is); its underside darker; a steel bracket under it
    private static void Seat(CarMesh m, Vector3 at, Finish shell, Finish under)
    {
        const float half = 205;
        // (along the seat's section: z back from its front lip, y up from the deck)
        var line = new (float Z, float Y)[] { (-345, 268), (-335, 312), (-295, 330), (-165, 306), (-68, 318), (-28, 372), (-8, 480), (14, 640), (34, 662) };
        const int across = 4;
        int[,] Grid(int across, float off, float inset)
        {
            var g = new int[line.Length, across + 1];
            for (var i = 0; i < line.Length; i++)
            {
                // (the section's own normal, for the underside's offset)
                var p = line[Math.Max(0, i - 1)]; var q = line[Math.Min(line.Length - 1, i + 1)];
                var n = Vector2.Normalize(new Vector2(-(q.Y - p.Y), q.Z - p.Z));    // (z, y): up over the pan, forward up the back
                for (var j = 0; j <= across; j++)
                {
                    var u = 2f * j / across - 1;
                    // (its sides raised round the sitter, its lip and top narrower at the corners)
                    var side = u * u * 34;
                    var w = half * (i is 0 or 8 ? 0.86f : i is 1 or 7 ? 0.96f : 1) - inset;
                    g[i, j] = m.P(0, at + V(u * w, line[i].Y + n.Y * (side - off), line[i].Z + n.X * (side - off)));
                }
            }
            return g;
        }
        m.Light = shell.Light;
        var face = Grid(across, 0, 0);
        m.Light = under.Light;
        var back = Grid(1, 0, 6);
        for (var i = 0; i + 1 < line.Length; i++)
        {
            float dz = line[i + 1].Z - line[i].Z, dy = line[i + 1].Y - line[i].Y;
            var n = Vector3.Normalize(V(0, dz, -dy));
            for (var j = 0; j < across; j++)
            {
                var hs = new[] { face[i, j], face[i + 1, j], face[i + 1, j + 1], face[i, j + 1] };
                m.In(hs, shell.Colour, m.At(hs[0]) + n * 1000);
            }
            // (the underside in one strip: seen little)
            var us = new[] { back[i, 0], back[i + 1, 0], back[i + 1, 1], back[i, 1] };
            m.In(us, under.Colour, m.At(us[0]) - n * 1000);
        }
        HotelKit.HardBox(m, at + V(0, 150, -150), V(70, 300, 60), SteelDark);
        HotelKit.HardBox(m, at + V(0, 6, -150), V(150, 12, 130), SteelDark);
    }

    // The back wall: ribbed sheeting from the ground to WallTop, both its sides, a steel cap along it, two rails behind it
    private static CarMesh Wall()
    {
        var m = new CarMesh("the grandstand's back wall", new[] { -1 }) { Limit = 1100 };
        const float half = Wide / 2;
        const int ribs = 12;
        // (each rib three strips: its slope, its crown, its slope -- each its own points, so the ribs show whatever the light)
        foreach (var (z, sign) in new[] { (-14f, -1f), (22f, 1f) })
            for (var k = 0; k < ribs; k++)
            {
                float w = Wide / ribs, a = -half + k * w, foot = sign < 0 ? First + 2 * Rise - 40 : -60;
                var at = new (float X, float Z)[] { (a, z), (a + w * 0.3f, z), (a + w * 0.45f, z + sign * 16), (a + w * 0.85f, z + sign * 16), (a + w, z) };
                for (var i = 0; i + 1 < at.Length; i++)
                {
                    var (p, q) = (at[i], at[i + 1]);
                    var n = Vector3.Normalize(V(-(q.Z - p.Z), 0, q.X - p.X)) * sign;
                    HotelKit.Face(m, Sheet, n, V(p.X, foot, p.Z), V(q.X, foot, q.Z), V(q.X, WallTop, q.Z), V(p.X, WallTop, p.Z));
                }
            }
        HotelKit.BevelBox(m, V(0, WallTop + 18, 4), V(Wide, 46, 76), 12, Red);
        foreach (var y in new[] { 420f, 1120f }) HotelKit.HardBox(m, V(0, y, 48), V(Wide, 54, 22), SteelDark);
        return m;
    }

    // The roof over the back rows: a post at the section's left end and one in its middle, a strut and a rafter to each, the striped sheet,
    // each stripe bowed a little, the chequered board along its front, a pennant on its pole over the end post
    private static CarMesh Roof()
    {
        var m = new CarMesh("the grandstand's roof", new[] { -1 }) { Limit = 1100 };
        const float half = Wide / 2;
        Frame(m, -half);
        Frame(m, 0);
        const int stripes = 8, across = 2, along = 3;
        float Y(float t) => RoofBack + (RoofFront - RoofBack) * t;
        float Z(float t) => 150 + (RoofOut - 150) * t;
        for (var k = 0; k < stripes; k++)
        {
            var red = k % 2 == 0;
            float w = Wide / stripes, a = -half + k * w;
            int[,] Grid(float drop)
            {
                var g = new int[along + 1, across + 1];
                for (var i = 0; i <= along; i++)
                    for (var j = 0; j <= across; j++)
                    {
                        var t = (float)i / along;
                        g[i, j] = m.P(0, V(a + w * j / across, Y(t) + MathF.Sin(MathF.PI * j / across) * 30 + MathF.Sin(MathF.PI * t) * 26 - drop, Z(t)));
                    }
                return g;
            }
            m.Light = (red ? Red : White).Light;
            var over = Grid(0);
            m.Light = (red ? RedUnder : WhiteUnder).Light;
            var under = Grid(20);
            for (var i = 0; i < along; i++)
                for (var j = 0; j < across; j++)
                {
                    var hs = new[] { over[i, j], over[i + 1, j], over[i + 1, j + 1], over[i, j + 1] };
                    m.In(hs, (red ? Red : White).Colour, m.At(hs[0]) + Vector3.UnitY * 5000);
                    var us = new[] { under[i, j], under[i + 1, j], under[i + 1, j + 1], under[i, j + 1] };
                    m.In(us, (red ? RedUnder : WhiteUnder).Colour, m.At(us[0]) - Vector3.UnitY * 5000);
                }
        }
        // the chequered board: two rows of squares on the roof's front edge, a rail over and under
        const int squares = 20;
        float zf = RoofOut - 24, sq = Wide / squares;
        for (var k = 0; k < squares; k++)
            for (var row = 0; row < 2; row++)
            {
                var f = (k + row) % 2 == 0 ? Ink : Chalk;
                float a = -half + k * sq, y = RoofFront - 150 + row * 100;
                HotelKit.Face(m, f, -Vector3.UnitZ, V(a, y, zf), V(a + sq, y, zf), V(a + sq, y + 100, zf), V(a, y + 100, zf));
            }
        HotelKit.Face(m, WhiteUnder, Vector3.UnitZ, V(-half, RoofFront - 150, zf + 4), V(half, RoofFront - 150, zf + 4), V(half, RoofFront + 50, zf + 4), V(-half, RoofFront + 50, zf + 4));
        HotelKit.BevelBox(m, V(0, RoofFront + 66, zf + 6), V(Wide, 36, 50), 10, Red);
        HotelKit.HardBox(m, V(0, RoofFront - 162, zf + 4), V(Wide, 26, 34), Red, bottom: true);
        Pennant(m, -half, Yellow);
        return m;
    }

    // a post against the back wall, its strut out to the roof and the rafter under it
    private static void Frame(CarMesh m, float x)
    {
        Pipe(m, V(x, -60, 84), V(x, RoofBack - 26, 84), 38, Steel, 8);
        HotelKit.BevelBox(m, V(x, 24, 84), V(210, 90, 150), 22, SteelDark);
        Pipe(m, V(x, RoofBack - 46, 150), V(x, RoofFront - 66, RoofOut + 10), 26, Steel);
        Pipe(m, V(x, WallTop + 90, 84), V(x, RoofBack + (RoofFront - RoofBack) * 0.55f - 62, 150 + (RoofOut - 150) * 0.55f), 20, Steel);
    }

    // a pennant on its pole over a post: a long triangle in two waves, both its sides
    private static void Pennant(CarMesh m, float x, Finish f)
    {
        Pipe(m, V(x, RoofBack - 20, 84), V(x, RoofBack + 900, 84), 13, Steel, 6);
        HotelKit.Orb(m, V(x, RoofBack + 915, 84), 28, Yellow, 6, 3);
        const int n = 6;
        foreach (var side in new[] { 1f, -1f })
        {
            m.Light = f.Light;
            var up = new int[n + 1]; var low = new int[n + 1];
            for (var i = 0; i <= n; i++)
            {
                var t = (float)i / n;
                var z = 84 + MathF.Sin(t * MathF.Tau * 1.1f) * 62 * t + side * 3;
                up[i] = m.P(0, V(x + 14 + t * 640, RoofBack + 880 - t * 130, z));
                low[i] = i == n ? up[i] : m.P(0, V(x + 14 + t * 640, RoofBack + 560 + t * 175, z));
            }
            for (var i = 0; i < n; i++)
            {
                var hs = i == n - 1 ? new[] { up[i], up[i + 1], low[i] } : new[] { up[i], up[i + 1], low[i + 1], low[i] };
                m.In(hs, f.Colour, m.At(hs[0]) + V(0, 0, side * 5000));
            }
        }
    }

    // The stand's end: its side boarded up under the rows, step by step, both its faces, a handrail down it -- and at the right end the last
    // post, its strut, its rafter and its pennant (each section brings its own left end's)
    private static CarMesh End(bool right)
    {
        var m = new CarMesh($"the grandstand's {(right ? "right" : "left")} end", new[] { -1 }) { Limit = 1100 };
        var x = right ? 20f : -20f;
        for (var r = 0; r < Rows; r++)
        {
            float top = First + r * Rise, z0 = Front + r * Deep;
            // (boards standing up, each its own box)
            const int boards = 3;
            for (var k = 0; k < boards; k++)
            {
                var w = Deep / boards;
                HotelKit.HardBox(m, V(x, (top + 14 - 60) / 2, z0 + w * (k + 0.5f)), V(36, top + 14 + 60, w - 6), (r * boards + k) % 2 == 0 ? Blue : White);
            }
        }
        // the handrail: up the steps, level along the top row to the wall, on its posts
        float Deck(int r) => First + r * Rise;
        var rail = new[] { V(x, Deck(0) + 640, Front + 60), V(x, Deck(1) + 640, Front + Deep + 60), V(x, Deck(2) + 640, Front + 2 * Deep + 60), V(x, Deck(2) + 640, -30) };
        for (var i = 0; i + 1 < rail.Length; i++) Pipe(m, rail[i], rail[i + 1], 22, Steel, 8);
        foreach (var p in rail[..3]) { Pipe(m, V(p.X, p.Y - 640, p.Z), p, 20, Steel, 8); HotelKit.Orb(m, p, 30, Steel, 6, 3); }
        if (right) { Frame(m, 0); Pennant(m, 0, Yellow); }
        return m;
    }
}

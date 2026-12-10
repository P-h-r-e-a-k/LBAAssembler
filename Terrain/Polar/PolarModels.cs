using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Polar;

// The things LBA1 draws thin, or round, across several bricks -- a post, a boulder in the water -- modelled, where PolarObjects would make a box of each brick. LBA1
// splits such a picture among the bricks of the cells it crosses on the screen, not in the world: a post three layers tall is three bricks in one column, each holding
// the piece of the pole, of its stay and of its foot that falls on that cell's picture, and a box fitted to each piece (PolarTextures.Sprite.Footprint) stands somewhere
// else in the cell -- three small cubes in a zig-zag, the top one, with the post's red end, the biggest (the user, 2026-12-09, at the dream race's start line: "posts
// that read as loose junk"). And the port's ground slopes where LBA1's stands as a wall (PolarTerrain: a height map has no walls, so the dock's rocky rim runs down to
// the sea), while a brick keeps LBA1's height: a post on the rim stood over the slope, in the air.
//
// A kind is told by its bricks, each at its place in the kind's block -- the same bricks in every scene's library -- and made as polygons of the island's palette, lit
// (HotelKit: a shaft's sides sharing their points, lit round; a rock's facets each its own), into the body of the chunk its first cell is in: the chunk, its decor and
// the decor's box (the collision) are what they were, only what is drawn in the body is another thing. Each one is made for the place it stands on: its foot goes down
// to the island's ground under it, and into it -- on a slope, on down the slope; over the sea, into the sea as a pier's pile does.
internal static class PolarModels
{
    // a cell and a layer of the layout, in the island's units
    public const float Cell = 512 * PolarTerrain.Scale, Layer = 256 * PolarTerrain.Scale;
    // how far into the ground (or under the sea's surface) what stands on it goes
    private const float Sink = 180;

    // Where one stands. Ground: the island's ground under a point of it (x, z from its first cell's corner, the island's units) as a height over its foot -- the
    // bottom of its lowest cell, LBA1's ground there: 0 on flat land, less where the port's ground slopes away under it, the sea's surface over the sea (Sea).
    // Seed: a number of its place's own, for what differs from one to the next. Lean: with less to it -- no stones at a post's foot, a boulder of fewer facets
    // with no stones by it -- where its chunk's body would be too big with all of it (PolarObjects).
    public sealed record Site(Func<float, float, float> Ground, Func<float, float, bool> Sea, int Seed, bool Lean = false)
    {
        public static readonly Site Flat = new((_, _) => 0, (_, _) => false, 1);
    }

    // (Heart: a point well inside it, from its first cell's corner at its foot)
    public sealed record Kind(string Name, (int Dx, int Dy, int Dz, int Brick)[] Bricks, Vector3 Heart, Action<CarMesh, Site> Make);

    // One of them, in the layout's cells: its first cell (the kind's first brick)
    public sealed record Placing(Kind Kind, int X, int Y, int Z)
    {
        public IEnumerable<(int X, int Y, int Z)> Cells => Kind.Bricks.Select(b => (X + b.Dx, Y + b.Dy, Z + b.Dz));
    }

    public static readonly Kind[] Kinds =
    {
        // the mooring posts and marker posts all over the island (106 of them): a timber post with a red end, a stay against it -- from the cell's -x side, or its -z
        new("a post with a red end, its stay from -x", new[] { (0, 0, 0, 8232), (0, 1, 0, 8233), (0, 2, 0, 8234) }, new(PoleU * Cell, 1000, PoleV * Cell), (m, s) => Post(m, s, true)),
        new("a post with a red end, its stay from -z", new[] { (0, 0, 0, 8200), (0, 1, 0, 8201), (0, 2, 0, 8202) }, new(PoleV * Cell, 1000, PoleU * Cell), (m, s) => Post(m, s, false)),
        // the boulders in the water: one rock drawn across four bricks, the water round it on them -- four slabs lying on the sea, the rock's picture a quarter on each
        new("a boulder in the water", new[] { (0, 0, 0, 8168), (1, 0, 0, 8169), (0, 0, 1, 8170), (1, 0, 1, 8171) }, new(Cell, 200, Cell), Boulder),
    };

    // The kinds' things among the object cells: each cell of one, to its placing. (A column carried on down to the sea, PolarObjects: the cells under a placing's
    // lowest ones that hold the same bricks are its own too.)
    public static Dictionary<(int X, int Y, int Z), Placing> Find(IReadOnlyDictionary<(int X, int Y, int Z), PolarLayout.Cell> cells)
    {
        var found = new Dictionary<(int X, int Y, int Z), Placing>();
        foreach (var kind in Kinds)
        {
            var first = kind.Bricks[0];
            foreach (var at in cells.Where(c => c.Value.Brick == first.Brick).Select(c => c.Key).OrderBy(k => k.Z).ThenBy(k => k.X).ThenBy(k => k.Y))
            {
                var placing = new Placing(kind, at.X, at.Y, at.Z);
                var own = placing.Cells.ToList();
                if (own.Any(found.ContainsKey) || kind.Bricks.Any(b => !cells.TryGetValue((at.X + b.Dx, at.Y + b.Dy, at.Z + b.Dz), out var c) || c.Brick != b.Brick)) continue;
                foreach (var c in own) found[c] = placing;
                foreach (var b in kind.Bricks.Where(b => b.Dy == 0))
                    for (var y = at.Y - 1; cells.TryGetValue((at.X + b.Dx, y, at.Z + b.Dz), out var under) && under.Brick == b.Brick && found.TryAdd((at.X + b.Dx, y, at.Z + b.Dz), placing); y--) { }
            }
        }
        return found;
    }

    // One made alone: its body's points from its first cell's corner at its foot
    public static CarMesh Make(Kind kind, Site site)
    {
        var m = new CarMesh(kind.Name, new[] { -1 });
        kind.Make(m, site);
        return m;
    }

    // A speck inside one: what a chunk's body is when all it holds is cells of a thing made in another chunk's body (a decor needs a body with something in it)
    public static CarMesh Speck(Kind kind)
    {
        var m = new CarMesh(kind.Name, new[] { -1 });
        HotelKit.Face(m, WoodDark, Vector3.UnitY, kind.Heart + new Vector3(-20, 0, -12), kind.Heart + new Vector3(0, 0, 22), kind.Heart + new Vector3(20, 0, -12));
        return m;
    }

    // ---- the post -------------------------------------------------------------------------------------------------------------------------------------------
    // (the island's palette, the fine-weather Citadel's: its browns run on from ramp 1 into ramp 2, so a wood from high in ramp 1 lights up into ramp 2's tans)
    private static readonly Finish Wood = new(16 + 12, 1), WoodDark = new(16 + 9, 0.9f), Tar = new(16 + 4, 0.7f), Red = new(64 + 7, 0.5f), RedUnder = new(64 + 5, 0.4f);
    private static readonly Finish Stone = new(224 + 6, 0.8f);
    // LBA1's picture of it (the block's three bricks drawn together, ScriptRoundTrip polarrows): the pole 7 pixels across and 56 tall -- 3.73 layers -- its top 10 red;
    // it stands at (0.79, 0.54) of its cell; the stay leaves it 2.1 layers up and comes down 0.48 of a cell away
    private const float PoleU = 0.79f, PoleV = 0.54f, StayU = -0.48f, StayV = 0.06f;
    private const float PoleHeight = 3.73f * Layer, CapHeight = 330, PoleFoot = 96, PoleTop = 88, CapRadius = 106, CapBevel = 30, StayJoin = 2.1f * Layer, StayHalf = 34;

    private static void Post(CarMesh m, Site s, bool stayFromX)
    {
        var (pu, pv) = stayFromX ? (PoleU, PoleV) : (PoleV, PoleU);
        var (du, dv) = stayFromX ? (StayU, StayV) : (StayV, StayU);
        float px = pu * Cell, pz = pv * Cell, fx = px + du * Cell, fz = pz + dv * Cell;
        // (never higher than LBA1 has it: where the ground is higher, the foot is in it)
        float ground = Math.Min(0, s.Ground(px, pz)), stayGround = Math.Min(0, s.Ground(fx, fz));
        float capFoot = PoleHeight - CapHeight;
        // the pole: eight sides, a little thinner upward; its foot darker to a hand over the ground -- damp; in the sea, wet and near black -- and on down into it;
        // the red end a cap of its own, wider than the pole, its top edge bevelled
        var footFinish = s.Sea(px, pz) ? Tar : WoodDark;
        var profile = new[]
        {
            (PoleFoot, ground - Sink), (PoleFoot, ground + 140), (PoleTop, capFoot),
            (PoleTop, capFoot), (CapRadius, capFoot),
            (CapRadius, capFoot), (CapRadius, PoleHeight - CapBevel),
            (CapRadius, PoleHeight - CapBevel), (CapRadius - CapBevel, PoleHeight),
            (CapRadius - CapBevel, PoleHeight), (0f, PoleHeight),
        };
        HotelKit.Lathe(m, new Vector3(px, 0, pz), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, profile, 8, k => k == 0 ? footFinish : k == 1 ? Wood : k is 3 ? RedUnder : Red, 0.5f);
        // the stay: a square timber from the ground up to the pole's middle, its foot on down into the ground the way it leans
        var join = new Vector3(px, StayJoin, pz);
        var foot = new Vector3(fx, stayGround, fz);
        var lean = Vector3.Normalize(join - foot);
        Beam(m, foot - lean * (Sink / Math.Max(0.3f, lean.Y)), join, StayHalf, WoodDark);
        // the stones wedged at their feet (LBA1's few dark pixels there): on land only
        if (s.Lean) return;
        var rnd = new Random(s.Seed);
        var side = Vector3.Normalize(Vector3.Cross(lean, Vector3.UnitY));
        if (!s.Sea(fx, fz))
            foreach (var k in new[] { -1f, 1f })
            {
                var at = foot + side * k * (58 + rnd.Next(20)) - new Vector3(lean.X, 0, lean.Z) * rnd.Next(30);
                HotelKit.Orb(m, new Vector3(at.X, Math.Min(0, s.Ground(at.X, at.Z)) + 14, at.Z), 44 + rnd.Next(18), Stone, 5, 3, 0.7f);
            }
        if (!s.Sea(px, pz))
        {
            var a = rnd.NextSingle() * MathF.Tau;
            var at = new Vector3(px + MathF.Cos(a) * 120, 0, pz + MathF.Sin(a) * 120);
            HotelKit.Orb(m, new Vector3(at.X, Math.Min(0, s.Ground(at.X, at.Z)) + 16, at.Z), 52, Stone, 5, 3, 0.7f);
        }
    }

    // a square timber from a to b, each of its four sides lit as the plane it is (its ends are in what it joins)
    private static void Beam(CarMesh m, Vector3 a, Vector3 b, float half, Finish f)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.95f ? Vector3.UnitX : Vector3.UnitY)) * half;
        var v = Vector3.Normalize(Vector3.Cross(u, d)) * half;
        foreach (var (p, q) in new[] { (u, v), (v, -u), (-u, -v), (-v, u) })
            HotelKit.Face(m, f, p, a + p + q, a + p - q, b + p - q, b + p + q);
    }

    // ---- the boulder ----------------------------------------------------------------------------------------------------------------------------------------
    // LBA1's picture: one rock in the middle of its four cells, 30 pixels across -- 0.9 of a cell -- and 1.7 layers out of the water, lighter on its left, cracked
    // and dark on its right. Its foot is LBA1's water bricks' foot, the engine's sea: it stands in the sea and on down under it. Each a little different (Seed):
    // how it leans, its lumps, and a smaller stone or two beside it.
    private static readonly Finish Rock = new(16 + 12, 1), RockDark = new(16 + 10, 1), RockWet = new(16 + 5, 0.8f);

    private static void Boulder(CarMesh m, Site s)
    {
        var rnd = new Random(s.Seed);
        var centre = new Vector3(Cell + rnd.Next(-60, 61), 0, Cell + rnd.Next(-60, 61));
        float sea = Math.Min(0, s.Ground(centre.X, centre.Z));
        Lump(m, rnd, centre + Vector3.UnitY * sea, 455, 900, s.Lean ? 7 : 9, s.Lean ? 3 : 4);
        var stones = s.Lean ? 0 : 1 + rnd.Next(2);
        var turn = rnd.NextSingle() * MathF.Tau;
        for (var k = 0; k < stones; k++)
        {
            var a = turn + k * (2.2f + rnd.NextSingle());
            float r = 150 + rnd.Next(70), away = 455 + r * 0.55f + rnd.Next(60);
            Lump(m, rnd, centre + new Vector3(MathF.Cos(a) * away, sea, MathF.Sin(a) * away), r, r * (1.1f + rnd.NextSingle() * 0.5f), 6, 2);
        }
    }

    // A rock standing in the water at `foot` (the water's surface there): `radius` at its widest, `height` out of the water, `sides` round and `bands` up it over
    // the water, one more under it; every corner moved a little its own way, and every facet a polygon of its own points, lit as the plane it is; the facets by
    // the water darker, wet.
    private static void Lump(CarMesh m, Random rnd, Vector3 foot, float radius, float height, int sides, int bands)
    {
        // rings from under the water up: how wide (of the radius) and how high (of the height)
        // (a block of a rock, as LBA1's: nearly as wide most of the way up, its top a low cap)
        var shape = new List<(float R, float Y)> { (0.86f, -Sink / height), (1f, 0.06f) };
        for (var k = 1; k < bands; k++) { var t = (float)k / bands; shape.Add((MathF.Pow(1 - t * t * t * 0.8f, 0.5f), 0.06f + 0.86f * t)); }
        var lean = new Vector3(rnd.Next(-100, 101), 0, rnd.Next(-100, 101)) * (radius / 1000f);
        var spin = rnd.NextSingle() * MathF.Tau;
        var rings = shape.Select((ring, k) => Enumerable.Range(0, sides).Select(j =>
        {
            var a = spin + (j + (k % 2) * 0.5f) * MathF.Tau / sides;
            var r = radius * ring.R * (0.86f + rnd.NextSingle() * 0.28f);
            var y = height * ring.Y + (k == 0 ? 0 : (rnd.NextSingle() - 0.5f) * height * 0.09f);
            return foot + lean * (k * 1.2f) + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
        }).ToArray()).ToList();
        var top = foot + lean * (shape.Count * 1.2f) + new Vector3((rnd.NextSingle() - 0.5f) * radius * 0.3f, height, (rnd.NextSingle() - 0.5f) * radius * 0.3f);
        var middle = foot + Vector3.UnitY * height * 0.4f;
        for (var k = 0; k + 1 < rings.Count; k++)
            for (var j = 0; j < sides; j++)
            {
                // (two triangles a facet, cut the other way on every other one: a rock's planes, not a barrel's staves)
                Vector3 a = rings[k][j], b = rings[k][(j + 1) % sides], c = rings[k + 1][(j + 1) % sides], d = rings[k + 1][j];
                var f = k == 0 ? RockWet : (j + k) % 3 == 0 ? RockDark : Rock;
                if ((j + k) % 2 == 0) { Facet(m, f, middle, a, b, c); Facet(m, f, middle, a, c, d); }
                else { Facet(m, f, middle, a, b, d); Facet(m, f, middle, b, c, d); }
            }
        for (var j = 0; j < sides; j++) Facet(m, j % 3 == 0 ? RockDark : Rock, middle, rings[^1][j], rings[^1][(j + 1) % sides], top);
    }

    private static void Facet(CarMesh m, Finish f, Vector3 inside, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = Vector3.Cross(b - a, c - a);
        if (Vector3.Dot(n, (a + b + c) / 3 - inside) < 0) n = -n;
        HotelKit.Face(m, f, Vector3.Normalize(n), a, b, c);
    }
}

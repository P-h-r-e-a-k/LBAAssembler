using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's big pieces as island objects (milestone 4.2 -- E:/dump/TEMP/nov30/skate/M4_park_spec.md), each with the skate engine's shape
// built from the same numbers (RACESKATE.CPP: the models collide with nothing, the physics reads only the shapes). Retail-quality scenery
// (the user, 2026-11-30: "make sure ... it's all modelled to a high degree of quality, the same as the retail game, using lots of normals"):
// Gouraud-lit textured polygons (type 10) in the park's own textures on the island's object atlas, smooth shared normals round the curves,
// own corners on the edges; a round steel coping.
//   - The vert ramp (ParkDesign.VertRamp, the Pit's east side, its axis east-west): two quarter-pipes facing each other across its flat,
//     each a circle of VertRadius up from the floor to vertical, VertStraight upright to its coping (ParkDesign.Vert over the floor in all),
//     a deck DeckDepth deep behind each; four segments of a wall along its length, the ends closed by side panels.
internal static class ParkModels
{
    // the walls' circle and their upright part over it (together ParkDesign.Vert), the decks behind them, a segment's length (4 make
    // the ramp's 28 cells), the facets round the circle (one every 0.1 m), the coping's radius and sides
    public const float VertRadius = 2048, VertStraight = (float)ParkDesign.Vert - VertRadius, DeckDepth = 1024, Segment = 3584;
    // the Big Wall: down from the Deck's edge (the upper tier, 5.4 m over the pit) to the pit's floor, 6 cells out -- a circle of 6 cells
    // and the rest upright; its deck the Deck's own boards (the ground), a strip of the model's over the ground's last cell
    public const float BigRadius = 3072, BigStraight = (float)(ParkDesign.Upper - ParkDesign.Floor) - BigRadius, BigDeck = 600;
    private const int CopingSides = 10;
    // (a wall's faces at most this long along it)
    private const float WallPiece = 700;
    // (the vert ramp's floor box a cell past its ends: the ground under the ramp is sunk a little -- ParkDesign.UnderFlat -- and riding in
    // off the pit's floor across its end, the dip and the step back up to the box launched the board like a lip, 2026-12-02)
    private const float FloorPast = 600;
    // a wall: its circle, upright part, deck, segment length, whether its deck has a back panel down to the floor, facets round the circle
    private sealed record WallSpec(float Radius, float Straight, float Deck, float Length, bool Back, int Facets);
    private static readonly WallSpec VertSpec = new(VertRadius, VertStraight, DeckDepth, Segment, true, 30);
    private const float CopingRadius = 46;
    // world units a texel (a 32-texel tile = 640 units, nearly a metre of concrete or boards)
    private const float TexelUnits = 20;
    // the deck's planks, the ramp's smooth concrete, the side panels' (the concrete slabs')
    private enum Tex { Smooth, Planks, Panel }
    private const int NoBoxTop = -32000;

    // (West: in the west cube, the street side -- scene 403; else the east, the Pit -- 404)
    public sealed record Piece(string Name, Body Body, int X, int Y, int Z, int Beta, int XMin, int XMax, int ZMin, int ZMax, int YMin, bool West = false);
    public sealed record Built(List<Piece> Pieces, List<string> SkateLines, List<string> Log);

    // The object atlas's tiles (page 0 of the island's object textures: `objectTexture`, cleared) and the pieces of the park's east cube
    public static Built Build(byte[] objectTexture, byte[] palette)
    {
        var log = new List<string>();
        var pages = new PolarTextures.Pages(objectTexture, PolarTextures.Colours.AsTheyAre(palette), 1);
        var place = new Dictionary<Tex, (int X, int Y)>();
        foreach (var (tex, kind) in new[] { (Tex.Smooth, ParkDesign.Kind.Smooth), (Tex.Planks, ParkDesign.Kind.Deck), (Tex.Panel, ParkDesign.Kind.Concrete) })
        {
            if (!pages.Add(tex, ParkTiles.Tile(kind, 1, palette), PolarTextures.TileSize, PolarTextures.TileSize)) throw new InvalidOperationException("the park's object atlas is full");
            var p = pages.Place[tex];
            place[tex] = (p.X, p.Y);
        }
        var steel = SnowColour.Nearest(palette, 128, 130, 134);
        var pieces = new List<Piece>();
        var lines = new List<string>();

        // ---- the vert ramp: the east cube's own coordinates (its cells from x 64)
        var r = ParkDesign.VertRamp;
        float x0 = (float)((r.X0 - 64) * 512), x1 = (float)((r.X1 - 64) * 512), north = (float)(r.Z0 * 512), south = (float)(r.Z1 * 512);
        var floor = (float)ParkDesign.Floor;
        var segments = (int)Math.Round((x1 - x0) / Segment);
        var bodies = new Dictionary<int, Body>();
        Body Wall(int caps) => bodies.TryGetValue(caps, out var b) ? b : bodies[caps] = VertWall(place, steel, caps, VertSpec);
        for (var i = 0; i < segments; i++)
        {
            var cx = x0 + Segment * (i + 0.5f);
            // (caps: 1 a side panel at the segment's -x end, 2 at its +x; the south wall turned round, its -x the world's +x)
            int westEnd = i == 0 ? 1 : 0, eastEnd = i == segments - 1 ? 2 : 0;
            pieces.Add(Place($"the vert ramp's north wall, segment {i + 1}", Wall(westEnd | eastEnd), cx, floor, north, 0));
            pieces.Add(Place($"the vert ramp's south wall, segment {i + 1}", Wall((i == 0 ? 2 : 0) | (i == segments - 1 ? 1 : 0)), cx, floor, south, 2048));
        }
        // (its flat: slabs of the model's own, the ground sunk under them -- ParkDesign.UnderFlat; two a segment across the flat)
        float flat0 = north + VertRadius, flat1 = south - VertRadius, slabDepth = (flat1 - flat0) / 2;
        var slab = Slab(place, Segment, slabDepth);
        for (var i = 0; i < segments; i++)
            for (var j = 0; j < 2; j++)
                pieces.Add(Place($"the vert ramp's flat, slab {i * 2 + j + 1}", slab, x0 + Segment * (i + 0.5f), floor, flat0 + slabDepth * (j + 0.5f), 0));
        var top = floor + (float)ParkDesign.Vert;
        lines.Add($"skate_scene={ParkIsland.East}");
        lines.Add($"skate_quarter={(x0 + x1) / 2:0} {north:0} {top:0} {x1 - x0:0} 0 {VertRadius:0} {VertStraight:0} {DeckDepth:0}");
        lines.Add($"skate_quarter={(x0 + x1) / 2:0} {south:0} {top:0} {x1 - x0:0} 2048 {VertRadius:0} {VertStraight:0} {DeckDepth:0}");
        lines.Add($"skate_floor={x0 - FloorPast:0} {north + VertRadius:0} {x1 + FloorPast:0} {south - VertRadius:0} {floor:0}");
        lines.Add($"skate_rail={x0:0} {top:0} {north:0} {x1:0} {top:0} {north:0} 2");
        lines.Add($"skate_rail={x0:0} {top:0} {south:0} {x1:0} {top:0} {south:0} 2");
        log.Add($"the vert ramp: {segments} segments a wall ({bodies.Count} bodies: {string.Join(", ", bodies.Values.Select(b => $"{b.Vertices.Count} points, {b.Faces.Count} faces"))}), " +
                $"coping {top:0} high (the floor {floor:0}: a circle of {VertRadius:0} and {VertStraight:0} upright), decks {DeckDepth:0} deep");

        // ---- the Big Wall: facing east into the pit (beta 1024: its +z the world's +x, its +x the world's -z -- so its -x end the south)
        {
            var w = ParkDesign.BigWall;
            float wx = (float)((w.X0 - 64) * 512), z0 = (float)(w.Z0 * 512), z1 = (float)(w.Z1 * 512), upper = (float)ParkDesign.Upper;
            var length = z1 - z0;
            const int Parts = 4;
            var spec = new WallSpec(BigRadius, BigStraight, BigDeck, length / Parts, false, 45);
            var big = new Dictionary<int, Body>();
            Body BigWall(int caps) => big.TryGetValue(caps, out var b) ? b : big[caps] = VertWall(place, steel, caps, spec);
            for (var i = 0; i < Parts; i++)
                pieces.Add(Place($"the Big Wall, segment {i + 1}", BigWall((i == Parts - 1 ? 1 : 0) | (i == 0 ? 2 : 0)), wx, floor, z0 + spec.Length * (i + 0.5f), 1024));
            lines.Add($"skate_quarter={wx:0} {(z0 + z1) / 2:0} {upper:0} {length:0} 1024 {BigRadius:0} {BigStraight:0} 4000");
            lines.Add($"skate_rail={wx:0} {upper:0} {z0:0} {wx:0} {upper:0} {z1:0} 2");
            log.Add($"the Big Wall: {Parts} segments ({string.Join(", ", big.Values.Select(b => $"{b.Vertices.Count} points, {b.Faces.Count} faces"))}), its coping {upper:0} high at x {wx:0}, " +
                    $"a circle of {BigRadius:0} and {BigStraight:0} upright down to the pit's floor");
        }
        TempleSteps(place, steel, pieces, lines, log);
        LongBankWall(place, steel, pieces, lines, log);
        return new Built(pieces, lines, log);
    }

    // ---- the long bank's east side (ParkDesign.LongBank, the street side): the bank's own ground runs to its edge cell, then a cell's
    // slope down to the floor -- 5.4 m of stretched ground at its north end. Over that cell a retaining wall: its top the bank's surface
    // carried a cell further (eased as the bank is), its east face upright down to the floor, a steel angle along its top edge; the top
    // a run of skate banks (the ground under it slopes away) and the edge a ledge's grind line.
    private const int BankRows = 40, BankPhysics = 10;
    private static void LongBankWall(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var lb = ParkDesign.LongBank;
        float x0 = (float)(lb.X1 * 512), x1 = x0 + 512, floor = (float)ParkDesign.Floor;
        double zTop = lb.Z0, zFoot = lb.Z1;
        float H(double zc) => (float)(ParkDesign.LongBankAt(zc) - ParkDesign.Floor);
        var m = new Mesh(place);
        var zs = Enumerable.Range(0, BankRows + 1).Select(i => zTop + (zFoot - zTop) * i / BankRows).ToArray();
        // (the top: smooth along the bank, one row of quads; the face: upright, its rows sharing points)
        var topW = zs.Select(z => m.P(new Vector3(0, H(z), (float)(z * 512)))).ToArray();
        var topE = zs.Select(z => m.P(new Vector3(512, H(z), (float)(z * 512)))).ToArray();
        var faceTop = zs.Select(z => m.P(new Vector3(512, H(z), (float)(z * 512)))).ToArray();
        var faceFoot = zs.Select(z => m.P(new Vector3(512, -60, (float)(z * 512)))).ToArray();
        for (var i = 0; i < BankRows; i++)
        {
            float za = (float)(zs[i] * 512), zb = (float)(zs[i + 1] * 512), ha = H(zs[i]), hb = H(zs[i + 1]);
            var along = Vector3.Normalize(new Vector3(0, hb - ha, zb - za));
            var up = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX) * -1);
            if (up.Y < 0) up = -up;
            m.Textured(new[] { topW[i], topE[i], topE[i + 1], topW[i + 1] }, new[] { (0f, za), (512f, za), (512f, zb), (0f, zb) }, Tex.Smooth, up);
            if (ha > 1 || hb > 1)
                m.Textured(new[] { faceFoot[i], faceFoot[i + 1], faceTop[i + 1], faceTop[i] }, new[] { (za, 0f), (zb, 0f), (zb, hb + 60), (za, ha + 60) }, Tex.Panel, Vector3.UnitX);
        }
        Tube(m, zs.Select(z => new Vector3(512 - 8, H(z) + 6, (float)(z * 512))).ToList(), 22, 6, steel);
        var wall = m.Body();
        pieces.Add(Place("the long bank's retaining wall", wall, x0, floor, 0, 0, west: true));
        // (the skate engine: the top a run of plane banks over the wall's cell, the edge a ledge)
        for (var k = 0; k < BankPhysics; k++)
        {
            double za = zTop + (zFoot - zTop) * k / BankPhysics, zb = zTop + (zFoot - zTop) * (k + 1) / BankPhysics;
            lines.Add($"skate_bank={x0:0} {za * 512:0} {x1:0} {zb * 512:0} {floor + H(za):0} {floor + H(zb):0} 1");
            lines.Add($"skate_rail={x1 - 8:0} {floor + H(za):0} {za * 512:0} {x1 - 8:0} {floor + H(zb):0} {zb * 512:0} 1");
        }
        log.Add($"the long bank's retaining wall: {wall.Vertices.Count} points, {wall.Faces.Count} faces, from cell {zTop} ({H(zTop):0} over the floor) to {zFoot}; " +
                $"{BankPhysics} skate banks over it and its edge a ledge");
    }

    // ---- the Temple Steps (ParkDesign.TempleSteps, the street side): down from the temple landing to the plaza, a handrail down each
    // side -- kinked flat over the landing and past the foot, on posts with base plates -- and a hubba ledge down the middle, its two
    // top edges steel; the rails and the hubba's edges the skate engine's grind lines. (The steps themselves are the ground: a straight
    // slope the board rides.)
    // (the rails and the hubba low enough to ollie onto: the engine's ollie tops out about 0.6 m, 430 units (0.44 m from a roll at walking pace) -- a real handrail's 0.85 m is out of
    // reach)
    private const float RailHigh = 280, RailRadius = 30, RailRun = 420, HubbaHigh = 260, HubbaHalf = 260;
    private static void TempleSteps(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var st = ParkDesign.TempleSteps;
        float z0 = (float)(ParkDesign.TempleLanding.Z1 * 512), z1 = (float)(st.Z1 * 512), floor = (float)ParkDesign.Floor, drop = (float)(ParkDesign.Upper - ParkDesign.Floor);
        float run = z1 - z0;
        lines.Add($"skate_scene={ParkIsland.West}");
        var rail = Handrail(place, steel, run, drop);
        foreach (var cells in new[] { st.X0 + 0.6, st.X1 - 0.6 })
        {
            var x = (float)(cells * 512);
            pieces.Add(Place($"the Temple Steps' handrail at cell {cells}", rail, x, floor, z0, 0, west: true));
            float top = floor + drop + RailHigh, foot = floor + RailHigh;
            lines.Add($"skate_rail={x:0} {top:0} {z0 - RailRun:0} {x:0} {top:0} {z0:0} 0");
            lines.Add($"skate_rail={x:0} {top:0} {z0:0} {x:0} {foot:0} {z1:0} 0");
            lines.Add($"skate_rail={x:0} {foot:0} {z1:0} {x:0} {foot:0} {z1 + RailRun:0} 0");
        }
        var hx = (float)((st.X0 + st.X1) / 2 * 512);
        var hubba = Hubba(place, steel, run, drop);
        pieces.Add(Place("the Temple Steps' hubba", hubba, hx, floor, z0, 0, west: true));
        foreach (var side in new[] { -1f, 1f })
            lines.Add($"skate_rail={hx + side * HubbaHalf:0} {floor + drop + HubbaHigh:0} {z0:0} {hx + side * HubbaHalf:0} {floor + HubbaHigh:0} {z1:0} 1");
        log.Add($"the Temple Steps: two handrails ({rail.Vertices.Count} points, {rail.Faces.Count} faces) {RailHigh:0} over the steps, kinked flat {RailRun:0} " +
                $"past each end, and a hubba ({hubba.Vertices.Count} points) {HubbaHigh:0} high down the middle -- their grind lines in scene {ParkIsland.West}");
    }

    // A tube along a path (a ring of `sides` points at each of its points, shared by the faces either side: smooth), plain `colour`
    private static void Tube(Mesh m, IReadOnlyList<Vector3> path, float r, int sides, int colour, bool caps = true)
    {
        var rings = new List<int[]>();
        for (var i = 0; i < path.Count; i++)
        {
            var d = Vector3.Normalize((i + 1 < path.Count ? path[i + 1] - path[i] : Vector3.Zero) + (i > 0 ? path[i] - path[i - 1] : Vector3.Zero));
            var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            var w = Vector3.Cross(d, u);
            rings.Add(Enumerable.Range(0, sides).Select(k => m.P(path[i] + (u * MathF.Cos(MathF.Tau * k / sides) + w * MathF.Sin(MathF.Tau * k / sides)) * r)).ToArray());
        }
        for (var i = 0; i + 1 < rings.Count; i++)
            for (var k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                var mid = (m.Points[rings[i][k]] + m.Points[rings[i][k1]] + m.Points[rings[i + 1][k]] + m.Points[rings[i + 1][k1]]) / 4;
                var axisMid = (path[i] + path[i + 1]) / 2;
                m.Plain(new[] { rings[i][k], rings[i + 1][k], rings[i + 1][k1], rings[i][k1] }, colour, mid - axisMid);
            }
        if (!caps) return;
        foreach (var (ring, at, out_) in new[] { (rings[0], path[0], path[0] - path[1]), (rings[^1], path[^1], path[^1] - path[^2]) })
        {
            var tip = m.P(at + Vector3.Normalize(out_) * r * 0.6f);
            for (var k = 0; k < sides; k++) m.Plain(new[] { ring[k], ring[(k + 1) % sides], tip }, colour, out_);
        }
    }

    // A handrail down a flight of steps, its own frame: z along the flight from its top (0) to its foot (`run`), y over the floor
    // (the steps' surface `drop` at the top, 0 at the foot): the rail RailHigh over them, flat RailRun past each end; posts with base
    // plates every third of the flight and on each flat
    private static Body Handrail(Dictionary<Tex, (int X, int Y)> place, int steel, float run, float drop)
    {
        var m = new Mesh(place);
        float Surface(float z) => drop * (1 - Math.Clamp(z / run, 0, 1));
        var path = new[] { new Vector3(0, drop + RailHigh, -RailRun), new Vector3(0, drop + RailHigh, 0), new Vector3(0, RailHigh, run), new Vector3(0, RailHigh, run + RailRun) };
        Tube(m, path, RailRadius, 8, steel);
        foreach (var z in new[] { -RailRun + 90, run * 0.18f, run * 0.5f, run * 0.82f, run + RailRun - 90 })
        {
            var foot = Surface(z);
            var top = (z <= 0 ? drop : z >= run ? 0 : Surface(z)) + RailHigh - RailRadius;
            Tube(m, new[] { new Vector3(0, foot - 40, z), new Vector3(0, top, z) }, 24, 6, steel, caps: false);
            // (its base plate: a flat hexagon on the step)
            Tube(m, new[] { new Vector3(0, foot - 6, z), new Vector3(0, foot + 14, z) }, 80, 6, steel);
        }
        return m.Body();
    }

    // A hubba ledge down a flight of steps, its own frame as the handrail's: a concrete block HubbaHigh over the steps, HubbaHalf each
    // side of its middle, sunk a little into them, its two top edges steel angle
    private static Body Hubba(Dictionary<Tex, (int X, int Y)> place, int steel, float run, float drop)
    {
        var m = new Mesh(place);
        const float Sunk = 160;
        float h = HubbaHalf, slope = MathF.Sqrt(run * run + drop * drop);
        Vector3 At(float x, float z, bool top) => new(x, (z <= 0 ? drop : drop * (1 - z / run)) + (top ? HubbaHigh : -Sunk), z);
        // (each face its own corners: crisp edges)
        int[] Q(params Vector3[] c) => c.Select(m.P).ToArray();
        m.Textured(Q(At(-h, 0, true), At(h, 0, true), At(h, run, true), At(-h, run, true)), new[] { (0f, 0f), (2 * h, 0f), (2 * h, slope), (0f, slope) },
            Tex.Smooth, Vector3.Normalize(new Vector3(0, run, drop)));
        foreach (var side in new[] { -1f, 1f })
        {
            var x = side * h;
            m.Textured(Q(At(x, 0, false), At(x, 0, true), At(x, run, true), At(x, run, false)),
                new[] { (0f, 0f), (0f, HubbaHigh + Sunk), (slope, HubbaHigh + Sunk), (slope, 0f) }, Tex.Panel, new Vector3(side, 0, 0));
        }
        foreach (var (z, n) in new[] { (0f, -Vector3.UnitZ), (run, Vector3.UnitZ) })
            m.Textured(Q(At(-h, z, false), At(h, z, false), At(h, z, true), At(-h, z, true)),
                new[] { (0f, 0f), (2 * h, 0f), (2 * h, HubbaHigh + Sunk), (0f, HubbaHigh + Sunk) }, Tex.Panel, n);
        // (the steel angle along the top's edges)
        foreach (var side in new[] { -1f, 1f })
            Tube(m, new[] { At(side * (h - 6), 0, true) + new Vector3(0, 4, 0), At(side * (h - 6), run, true) + new Vector3(0, 4, 0) }, 22, 6, steel);
        return m.Body();
    }

    private static Piece Place(string name, Body body, float x, float y, float z, int beta, bool west = false)
    {
        // (its box from its points turned as the decor turns it: x across, z along the facing -- (sin, cos) of beta is its +z)
        var a = beta * MathF.PI * 2 / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        var world = body.Vertices.Select(v => new Vector2(x + v.X * c + v.Z * s, z - v.X * s + v.Z * c)).ToList();
        return new Piece(name, body, (int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(z), beta,
            (int)MathF.Floor(world.Min(p => p.X)), (int)MathF.Ceiling(world.Max(p => p.X)), (int)MathF.Floor(world.Min(p => p.Y)), (int)MathF.Ceiling(world.Max(p => p.Y)),
            (int)MathF.Floor(y), west);
    }

    // A mesh of textured and plain faces, each wound to face the way it's meant to (the engine: (p1 - p0) x (p2 - p0) out)
    private sealed class Mesh
    {
        public readonly List<Vector3> Points = new();
        public readonly List<Face> Faces = new();
        public readonly List<uint> Textures = new();
        private readonly Dictionary<Tex, int> handles = new();
        private readonly Dictionary<Tex, (int X, int Y)> place;
        public Mesh(Dictionary<Tex, (int X, int Y)> place) { this.place = place; }

        public int P(Vector3 v) { Points.Add(v); return Points.Count - 1; }

        // a face over points (ids) with each corner's texture coordinates in world units (u, v), facing `normal`
        public void Textured(int[] ids, (float U, float V)[] uv, Tex tex, Vector3 normal)
        {
            if (!handles.TryGetValue(tex, out var handle))
            {
                var (tx, ty) = place[tex];
                handle = handles[tex] = Textures.Count;
                Textures.Add(0x1F1F0000u | (uint)(ty * 256 + tx));
            }
            // (each corner's texel, 8.8 fixed: kept within the page's 256 by the smallest of each axis made the first tile's)
            float u0 = uv.Min(t => t.U), v0 = uv.Min(t => t.V);
            float ou = MathF.Floor(u0 / TexelUnits / 32) * 32, ov = MathF.Floor(v0 / TexelUnits / 32) * 32;
            var coords = uv.SelectMany(t => new[] { (int)MathF.Round((t.U / TexelUnits - ou) * 256), (int)MathF.Round((t.V / TexelUnits - ov) * 256) }).ToArray();
            Add(new Face(ids, 0, Texture: new FaceTexture(handle, coords)), normal);
        }

        public void Plain(int[] ids, int colour, Vector3 normal) => Add(new Face(ids, colour), normal);

        private void Add(Face f, Vector3 normal)
        {
            var p = f.Points.Select(i => Points[i]).ToArray();
            var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
            if (Vector3.Dot(n, normal) < 0)
            {
                var uv = f.Texture?.UV;
                f = f with
                {
                    Points = f.Points.Reverse().ToArray(),
                    Texture = uv is null ? null : f.Texture! with { UV = Enumerable.Range(0, f.Points.Length).Reverse().SelectMany(i => new[] { uv[i * 2], uv[i * 2 + 1] }).ToArray() },
                };
            }
            Faces.Add(f);
        }

        public Body Body()
        {
            var header = new byte[96];
            header[0] = 0x10;
            return new Body
            {
                Game = 2, Static = true, Lit = true, Header = header, Vertices = Points,
                Bones = new List<Bone> { new(0, Points.Count, 0, -1, new byte[8]) },
                Faces = Faces, Textures = Textures.ToArray(),
            };
        }
    }

    // A flat slab of smooth concrete, `w` across (x) and `d` deep (z) round its middle, its top at y 0: quads of a cell or so each
    private static Body Slab(Dictionary<Tex, (int X, int Y)> place, float w, float d)
    {
        var m = new Mesh(place);
        // (a quad a ground cell, on the cells' own lines: the ground just under it was drawn through it in steps where the two were cut
        // differently)
        int nx = (int)MathF.Ceiling(w / 512), nz = (int)MathF.Ceiling(d / 512);
        var ids = new int[nx + 1, nz + 1];
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= nz; j++)
                ids[i, j] = m.P(new(-w / 2 + w * i / nx, 0, -d / 2 + d * j / nz));
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < nz; j++)
            {
                float u0 = w * i / nx, u1 = w * (i + 1) / nx, v0 = d * j / nz, v1 = d * (j + 1) / nz;
                m.Textured(new[] { ids[i, j], ids[i + 1, j], ids[i + 1, j + 1], ids[i, j + 1] }, new[] { (u0, v0), (u1, v0), (u1, v1), (u0, v1) }, Tex.Smooth, Vector3.UnitY);
            }
        return m.Body();
    }

    // One segment of a vert wall, its own frame: x across (-Segment/2 .. +Segment/2), y up from the floor, z out from the wall's line
    // (z 0: the upright part and the coping) towards the flat it faces (+z); the deck behind it to z -DeckDepth. `caps`: side panels at
    // its -x end (1), its +x end (2).
    private static Body VertWall(Dictionary<Tex, (int X, int Y)> place, int steel, int caps, WallSpec spec)
    {
        var m = new Mesh(place);
        float Segment = spec.Length, DeckDepth = spec.Deck, VertStraight = spec.Straight;
        int Facets = spec.Facets;
        float h = Segment / 2, R = spec.Radius, top = R + VertStraight;
        // the riding surface: round the circle from the floor (z R) up to vertical (z 0, y R), then straight up to the coping -- one row
        // of points at each end of the segment, shared by the facets either side of it (smooth); u along the wall, v up its face
        var profile = new List<(float Z, float Y, Vector3 N, float S)>();
        for (var k = 0; k <= Facets; k++)
        {
            var t = MathF.PI / 2 * k / Facets;
            profile.Add((R - R * MathF.Sin(t), R - R * MathF.Cos(t), new Vector3(0, MathF.Cos(t), MathF.Sin(t)), R * t));
        }
        profile.Add((0, top, Vector3.UnitZ, R * MathF.PI / 2 + VertStraight));
        // (and across its length every WallPiece or so: a face as long as the segment had its depth drawn straight across the screen, and
        // the ground under the wall showed through the middle of each in blobs -- the Big Wall, 2026-12-02)
        var pieces = (int)MathF.Ceiling(Segment / WallPiece);
        var rows = Enumerable.Range(0, pieces + 1).Select(i => profile.Select(p => m.P(new Vector3(-h + Segment * i / pieces, p.Y, p.Z))).ToArray()).ToArray();
        for (var i = 0; i < pieces; i++)
        {
            float u0 = Segment * i / pieces, u1 = Segment * (i + 1) / pieces;
            for (var k = 0; k + 1 < profile.Count; k++)
            {
                var n = Vector3.Normalize(profile[k].N + profile[k + 1].N);
                m.Textured(new[] { rows[i][k], rows[i + 1][k], rows[i + 1][k + 1], rows[i][k + 1] },
                    new[] { (u0, profile[k].S), (u1, profile[k].S), (u1, profile[k + 1].S), (u0, profile[k + 1].S) }, Tex.Smooth, n);
            }
        }
        // the deck: its boards from the coping back, its own corners (a crisp edge at the back)
        {
            float z0 = -DeckDepth, z1 = -CopingRadius * 0.6f;
            var ids = new[] { m.P(new(-h, top, z0)), m.P(new(h, top, z0)), m.P(new(h, top, z1)), m.P(new(-h, top, z1)) };
            m.Textured(ids, new[] { (0f, 0f), (Segment, 0f), (Segment, z1 - z0), (0f, z1 - z0) }, Tex.Planks, Vector3.UnitY);
            // (its back, down to the floor: the panel the pit's far side sees -- none where the deck is the ground's, behind the Big Wall)
            if (spec.Back)
            {
                var back = new[] { m.P(new(-h, 0, z0)), m.P(new(h, 0, z0)), m.P(new(h, top, z0)), m.P(new(-h, top, z0)) };
                m.Textured(back, new[] { (0f, 0f), (Segment, 0f), (Segment, top), (0f, top) }, Tex.Panel, -Vector3.UnitZ);
            }
        }
        // the coping: a steel pipe along the top edge, a third of it proud of the face, a little over the deck
        {
            float cz = -CopingRadius * 0.35f, cy = top + CopingRadius * 0.25f;
            var a = new int[CopingSides]; var b = new int[CopingSides];
            for (var k = 0; k < CopingSides; k++)
            {
                var t = MathF.PI * 2 * k / CopingSides;
                a[k] = m.P(new(-h, cy + CopingRadius * MathF.Sin(t), cz + CopingRadius * MathF.Cos(t)));
                b[k] = m.P(new(h, cy + CopingRadius * MathF.Sin(t), cz + CopingRadius * MathF.Cos(t)));
            }
            for (var k = 0; k < CopingSides; k++)
            {
                int k1 = (k + 1) % CopingSides;
                var t = MathF.PI * 2 * (k + 0.5f) / CopingSides;
                m.Plain(new[] { a[k], b[k], b[k1], a[k1] }, steel, new Vector3(0, MathF.Sin(t), MathF.Cos(t)));
            }
        }
        // the side panels: the wall's profile filled, from the floor under the deck's back
        foreach (var (bit, x, n) in new[] { (1, -h, -Vector3.UnitX), (2, h, Vector3.UnitX) })
        {
            if ((caps & bit) == 0) continue;
            var chain = profile.Select(p => (Z: p.Z, Y: p.Y)).Append((Z: -DeckDepth, Y: top)).ToList();
            var corner = m.P(new(x, 0, -DeckDepth));
            var ids = chain.Select(p => m.P(new(x, p.Y, p.Z))).ToArray();
            for (var k = 0; k + 1 < ids.Length; k++)
                m.Textured(new[] { corner, ids[k], ids[k + 1] }, new[] { (DeckDepth, 0f), (chain[k].Z + DeckDepth, chain[k].Y), (chain[k + 1].Z + DeckDepth, chain[k + 1].Y) }, Tex.Panel, n);
        }
        return m.Body();
    }
}

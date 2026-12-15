namespace LBAAssembler.Terrain;

// Twinsen's footsteps on an island's ground. A ground triangle's SampleStep (T_HALF_POLY bits 8-11) is the step sound played as he
// walks on it outdoors: 3DEXT/MAPTOOLS.CPP GiveTerrainCodeJeu returns (CodeJeu << 4) | SampleStep for the triangle under him,
// OBJECT.CPP GereCodesJeu keeps it in the actor's CodeJeu, and the walk's F_LEFT_STEP / F_RIGHT_STEP frames (FICHE.CPP) play sample
// 30 + step for the left foot, 45 + step for the right; step 0 is silent. Nothing draws with it: a flat triangle's colour is its
// Bank * 16 + 11 (TERRAIN.CPP), whatever its step. The retail islands' steps follow the ground drawn -- Citadel Island's grass 2, its
// light earth 4, its stone 5, its flowers 9 (on Citadel Island only, both its files), the shallow water's splash 11, the beach's sand 12.
//
// What a build paints over an island's ground (a race track's road, its kerbs and verges, the land copied onto its banks, the cliffs it
// closes) could keep a step that isn't the new ground's: the smooth kerbs took the step of their verge colour's place in the palette -- a
// number the palette gave, not a sound -- and on Citadel Island 434 kerb triangles of the storm file and 3,820 of the fine-weather one
// rustled like its flowers (step 9), splashed like shallow water (11) or played steps no retail ground has (8, 10, 14) (the user,
// 2026-12-15: "where flowers were previously they had a sound effect when walked on, where we've removed flowers we also need to make
// sure the flowers sound effect is cleaned up also"). Learn takes the island before the build; Retune, after it, gives every ground
// textured triangle drawn otherwise than before the step the island itself gives what it now shows -- its texture's pixels of the ground
// atlas, by the votes of the island's own triangles: a flower tile's step where flowers are drawn, and nowhere else -- and the road's
// painter gives its own tiles and flat colours the road's steps and the land's (RaceTrackBuilder.Painter).
internal sealed class GroundStepSounds
{
    public const int Flowers = 9, Silent = 0;
    private const int Steps = 16;
    // (a step the island gives a look on at least this share of its triangles is that look's: Citadel's rock is stone (5) on two triangles
    // in three, and 1 on the others -- the designers' own variety, kept)
    private const double OwnShare = 0.1;

    // the island as it was: each cube's triangles and texture definitions
    private readonly Dictionary<int, (uint[] Polygons, ushort[] Defs)> before = new();
    private readonly bool pagedBefore;
    // its land triangles' steps, voted onto the atlas pixels their texture covers (page -> pixel * 16 + step), and by flat colour
    private readonly Dictionary<int, int[]> pixelVotes = new();
    private readonly Dictionary<(int Bank, int Poly), int[]> flatVotes = new();

    private GroundStepSounds(bool paged) => pagedBefore = paged;

    // Land: a triangle drawn -- a texture or a flat colour -- with no game code, or walled for the cars only (Twinsen walks it:
    // RaceTrackBuilder.CarWall). One with another code (water, lava, gas ...) has the code's own sound (the shallow water's splash) and
    // is left as it is.
    public static bool IsLand(IslandPolygon p) => (p.TexFlag != 0 || p.PolyFlag != 0) && (p.CodeJeu is 0 or RaceTrackBuilder.CarWall);

    public static GroundStepSounds Learn(IslandFile island)
    {
        var s = new GroundStepSounds(island.GroundPages.Count > 0);
        foreach (var (id, cube) in island.Cubes)
        {
            if (!cube.HasPolygons) continue;
            s.before[id] = ((uint[])cube.Polygons.Clone(), (ushort[])cube.TextureDefs.Clone());
            // (a cube the map doesn't show is no ground anyone walks)
            if (island.CellsOf(id).Count == 0) continue;
            foreach (var raw in cube.Polygons)
            {
                var p = new IslandPolygon(raw);
                if (!IsLand(p)) continue;
                if (p.TexFlag == 0)
                {
                    if (!s.flatVotes.TryGetValue((p.Bank, p.PolyFlag), out var v)) s.flatVotes[(p.Bank, p.PolyFlag)] = v = new int[Steps];
                    v[p.SampleStep]++;
                    continue;
                }
                if (TileOf(cube.TextureDefs, TextureOf(p, s.pagedBefore)) is not { } t) continue;
                if (!s.pixelVotes.TryGetValue(t.Page, out var votes)) s.pixelVotes[t.Page] = votes = new int[256 * 256 * Steps];
                for (var y = t.Y0; y <= t.Y1; y++)
                    for (var x = t.X0; x <= t.X1; x++)
                        votes[(y * 256 + x) * Steps + p.SampleStep]++;
            }
        }
        return s;
    }

    // A triangle's texture as its page and its definition in the cube's list (IslandFile.GroundTextureOf, for an island with or without pages).
    private static (int Page, int Definition) TextureOf(IslandPolygon p, bool paged) =>
        paged ? (p.TextureIndex >> IslandFile.GroundPageShift, (p.TextureIndex & ((1 << IslandFile.GroundPageShift) - 1)) | (p.Wide ? 1 << IslandFile.GroundPageShift : 0))
              : (0, p.TextureIndex);

    // The atlas rectangle a textured triangle's corners span (pixels), or null when its definition is missing.
    private static (int Page, int X0, int Y0, int X1, int Y1)? TileOf(ushort[] defs, (int Page, int Definition) texture)
    {
        var def = texture.Definition;
        if (def * 6 + 6 > defs.Length) return null;
        var d = defs.AsSpan(def * 6, 6);
        int x0 = Math.Min(d[0], Math.Min(d[2], d[4])) >> 8, x1 = Math.Max(d[0], Math.Max(d[2], d[4])) >> 8;
        int y0 = Math.Min(d[1], Math.Min(d[3], d[5])) >> 8, y1 = Math.Max(d[1], Math.Max(d[3], d[5])) >> 8;
        return (texture.Page, x0, y0, x1, y1);
    }

    public static (int Page, int X0, int Y0, int X1, int Y1)? TileOf(IslandFile island, IslandCube cube, IslandPolygon p) =>
        p.TexFlag == 0 ? null : TileOf(cube.TextureDefs, island.GroundTextureOf(p));

    // How the island's own triangles that look like this one sound: their votes by step (null: none looks like it -- a tile the build
    // added to the atlas, a flat colour the island hasn't).
    public int[]? VotesFor(IslandFile island, IslandCube cube, IslandPolygon p)
    {
        if (!IsLand(p)) return null;
        if (p.TexFlag == 0) return flatVotes.TryGetValue((p.Bank, p.PolyFlag), out var v) ? v : null;
        if (TileOf(island, cube, p) is not { } t || !pixelVotes.TryGetValue(t.Page, out var votes)) return null;
        var counts = new int[Steps];
        for (var y = t.Y0; y <= t.Y1; y++)
            for (var x = t.X0; x <= t.X1; x++)
                for (var k = 0; k < Steps; k++) counts[k] += votes[(y * 256 + x) * Steps + k];
        return counts.Sum() == 0 ? null : counts;
    }

    // The step the island gives what this triangle shows: the commonest, or null for a look it hasn't.
    public int? StepOf(IslandFile island, IslandCube cube, IslandPolygon p) => VotesFor(island, cube, p) is { } v ? Commonest(v) : null;

    public static int Commonest(int[] votes)
    {
        var best = 0;
        for (var k = 1; k < Steps; k++) if (votes[k] > votes[best]) best = k;
        return best;
    }

    public static bool Owns(int[] votes, int step) => votes[step] > 0 && votes[step] >= OwnShare * votes.Sum();

    // Whether a triangle shows what the island's triangle at its place showed before: the same flags and colour, the same texture corners
    // on the same page.
    private bool SameLook(IslandFile island, IslandCube cube, IslandPolygon p, ushort[] defsBefore, IslandPolygon was)
    {
        if (p.TexFlag != was.TexFlag || p.PolyFlag != was.PolyFlag) return false;
        if (p.TexFlag == 0) return p.PolyFlag == 0 || p.Bank == was.Bank;
        var (pageA, defA) = island.GroundTextureOf(p); var (pageB, defB) = TextureOf(was, pagedBefore);
        if (pageA != pageB || defA * 6 + 6 > cube.TextureDefs.Length || defB * 6 + 6 > defsBefore.Length) return false;
        return cube.TextureDefs.AsSpan(defA * 6, 6).SequenceEqual(defsBefore.AsSpan(defB * 6, 6));
    }

    // ... the same for two islands' triangles (a build's and the retail file's: the groundsounds probe)
    public static bool SameLook(IslandFile a, IslandCube ca, IslandPolygon pa, IslandFile b, IslandCube cb, IslandPolygon pb)
    {
        if (pa.TexFlag != pb.TexFlag || pa.PolyFlag != pb.PolyFlag) return false;
        if (pa.TexFlag == 0) return pa.PolyFlag == 0 || pa.Bank == pb.Bank;
        var (pageA, defA) = a.GroundTextureOf(pa); var (pageB, defB) = b.GroundTextureOf(pb);
        if (pageA != pageB || defA * 6 + 6 > ca.TextureDefs.Length || defB * 6 + 6 > cb.TextureDefs.Length) return false;
        return ca.TextureDefs.AsSpan(defA * 6, 6).SequenceEqual(cb.TextureDefs.AsSpan(defB * 6, 6));
    }

    public sealed record Result(int Retuned, int FlowersCleared, int FlowersGiven, int Restored, int Unknown, Dictionary<(int From, int To), int> Changes)
    {
        public string Log(string file) => Retuned + Restored == 0 ? "" :
            $"{file}: the footsteps of the ground the build drew over: {Retuned} triangles given the step the island gives what they show"
            + (FlowersCleared > 0 ? $" ({FlowersCleared} of them the flowers' rustle where no flowers are drawn)" : "")
            + (FlowersGiven > 0 ? $", {FlowersGiven} flowers given their rustle" : "")
            + (Restored > 0 ? $", {Restored} drawn as before given their step back" : "")
            + $"; steps {string.Join(" ", Changes.OrderByDescending(c => c.Value).Select(c => $"{c.Key.From}->{c.Key.To}:{c.Value}"))}"
            + (Unknown > 0 ? $"; {Unknown} of the build's own looks left with the painter's step" : "");
    }

    // Each textured land triangle of `island` drawn otherwise than before Learn given the step the island gives what it shows now, where
    // its step isn't one of that look's: the commonest of them. One drawn as before has the step it had (the build painted nothing over it).
    // A texture the island hasn't -- the road's own tiles, its kerbs -- keeps the step its painter gave it (RaceTrackBuilder.Painter), and so
    // does a flat colour: a colour is no ground -- Citadel Island's beach sand and the road's arrows are both its bank 6 -- and the
    // painter's flat colours are the road's markings and its verges, given the road's step and the land's.
    public Result Retune(IslandFile island)
    {
        int retuned = 0, cleared = 0, given = 0, restored = 0, unknown = 0;
        var changes = new Dictionary<(int, int), int>();
        foreach (var (id, cube) in island.Cubes)
        {
            if (!cube.HasPolygons) continue;
            before.TryGetValue(id, out var was);
            for (var i = 0; i < cube.Polygons.Length; i++)
            {
                var p = new IslandPolygon(cube.Polygons[i]);
                if (!IsLand(p) || p.TexFlag == 0) continue;
                int step;
                if (was.Polygons is not null && SameLook(island, cube, p, was.Defs, new IslandPolygon(was.Polygons[i])))
                {
                    var old = new IslandPolygon(was.Polygons[i]);
                    if (old.SampleStep == p.SampleStep || !IsLand(old)) continue;
                    step = old.SampleStep;
                    restored++;
                }
                else
                {
                    if (VotesFor(island, cube, p) is not { } votes) { unknown++; continue; }
                    if (Owns(votes, p.SampleStep)) continue;
                    step = Commonest(votes);
                    retuned++;
                }
                if (p.SampleStep == Flowers) cleared++;
                if (step == Flowers) given++;
                changes[(p.SampleStep, step)] = changes.GetValueOrDefault((p.SampleStep, step)) + 1;
                cube.Polygons[i] = p.With(sampleStep: step).Raw;
            }
        }
        return new Result(retuned, cleared, given, restored, unknown, changes);
    }
}

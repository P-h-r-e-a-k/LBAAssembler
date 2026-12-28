using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using LBAAssembler;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// zvcheck <game folder> <scene> [scene...] [--out <folder>] [--src <source folder>] [--all]: where a scene's props show past what stops
// Twinsen -- read only. For each actor: its entity, body, place, beta, armour and flags; the box the engine gives it (the entity's body
// record's own, F_ZV, else FICHE.CPP InitBodyZV's square from the body's header bounds: half = ((x1 - x0) + (z1 - z0)) / 4 about the origin,
// MINI_ZV the smaller half); and the body as the game draws it standing still -- its bones posed by its animation's first frame, turned by
// its beta (InitMatrixStd's M(Beta): x' = cos b x + sin b z, z' = -sin b x + cos b z) -- its polygons' edges cut to the height Twinsen
// stands in (Twinsen sporty's box: from the floor + 48, the ankle, to its top), the floor the interior grid's under the actor. What of that
// lies past the box (the box never turns with the actor: OBJECT.CPP CheckObjCol tests boxes in the room's axes), side by side; and of
// that, how deep he can walk into it -- its distance from the nearest thing that stops him: its box, another solid actor's, a brick at his
// height about it. Not counted: what is in or on the bricks (a wall, the stairs he climbs), over his head from the floor under it, in a
// zone that takes him to another scene, or where he can't get (the grid's floors he can walk to from the scene's start, a brick up at a
// time or any way down, not through a door zone).
//   OK            the body inside its box at his height, or what is past it no deeper than 100 where he can get
//   WALK-INTO     some of it more than 100 deep where he walks (or its box off his height, the body not); WALK-INTO-LOW: only a base
//                 under 200 high
//   NO-COLLISION  a prop (or a still body on a character's entity) with armour 118 (RACE_WALK_OVER: RaceMod_NoCollide), where he walks
//   HIDDEN-SOLID  INVISIBLE but still a box (CheckObjCol does not skip the invisible)
//   STOP          the same made so: a box with nothing drawn (its body named "a stop ..."), where a drawn body's own box can't stop him
//   EMPTY-BOX     (a note) the box more than 200 past the body at his height: he stops at nothing
//   PERSON/ANIMAL armour 118 on a character's entity, walked through by design
//   CHARACTER     a solid character whose arms, tail and the like go past its box (as the game's own do)
// Not seen from the files: what scripts do later (BODY, INVISIBLE, SET_ARMURE -- noted when a script has them), the race mod's own
// walk-throughs (its mushrooms, penguins, oil), an exterior's ground (the actor's own y is the floor there, and nothing is out of reach).
// Seen against the engine (2026-12-11, lba2cc --headless, scene 388): Twinsen walked north into the parts cabinet stopped at z 5930, its
// box's 5680 + his 250, as given here; into the brooder (NO-COLLISION here) he walked on through it.
internal static partial class ZvCheckCommand
{
    private const int WalkOver = 118, PropEntity = 17;
    private const uint Invisible = 1 << 9, Sprite3D = 1 << 10, Carrier = 1 << 14, MiniZv = 1 << 15;
    private const int Overhang = 100, EmptyBox = 200, Ankle = 48, LowPart = 200;
    private const int HeroEntity = 1, HeroGeneric = 1;   // Twinsen sporty (C_SPORTIF: entity 1), in his tunic (GEN_BODY_TUNIQUE)

    private sealed record BodyRecord(int Generic, int Hqr, short[]? Zv);

    // A family of the builders' props: its bodies' names and boxes, and the files they are written in.
    // (Rows: a family read from the source -- each generic's row, "(OwlBrood, "the brooder...", ..., BroodBox)", file:line; Tier: 0 the
    // builders' own lists, 1 one source file's rows, 2 a class's rows across its files)
    private sealed record Family(string Name, string Folder, string ClassPrefix, Dictionary<int, string> Names, Func<int, short[]?> Box,
                                 Dictionary<int, (string At, string Ident)>? Rows = null, int Tier = 0);

    private sealed class Context
    {
        public required string Game;
        public required byte[] Table;
        public required Lba2EntityTable Entities;
        public required HqrArchive Bodies;
        public required HqrArchive Anims;
        public readonly Dictionary<int, (Body Body, int[] Header)> BodyCache = new();
        public readonly Dictionary<int, byte[]> AnimCache = new();
        public List<Family> Families = new();
        public string? Source;
        public string[] Hqd = Array.Empty<string>();   // BODY.HQD: line N + 1 (0-based) describes BODY.HQR entry N
        public string[] SourceFiles = Array.Empty<string>();
        public readonly Dictionary<string, string[]> Lines = new();
        public readonly Dictionary<int, Family?> FamilyOfEntity = new();
        // (--try: an actor's box put in place of its own, from its origin -- to try a box before building it)
        public readonly Dictionary<int, (int X0, int Y0, int Z0, int X1, int Y1, int Z1)> Try = new();
        public required (int X0, int Y0, int Z0, int X1, int Y1, int Z1) Hero;
    }

    public static int Run(string[] args)
    {
        var rest = new List<string>();
        string? outDir = null, src = null;
        bool all = false, routes = false;
        var tries = new Dictionary<int, (int, int, int, int, int, int)>();
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "--try" && i + 1 < args.Length)
            {
                var (who, box) = (args[++i].Split('=')[0], args[i].Split('=')[1].Split(',').Select(int.Parse).ToArray());
                tries[int.Parse(who)] = (box[0], box[1], box[2], box[3], box[4], box[5]);
                continue;
            }
            if (args[i] == "--out" && i + 1 < args.Length) outDir = args[++i];
            else if (args[i] == "--src" && i + 1 < args.Length) src = args[++i];
            else if (args[i] == "--all") all = true;
            else if (args[i] == "--routes") routes = true;
            else rest.Add(args[i]);
        }
        if (rest.Count < 2)
        {
            Console.WriteLine("zvcheck <game folder> <scene> [scene...] [--out <folder>] [--src <source folder>] [--all: every actor's lines, not only the findings'] [--routes: where he can walk among the boxes, what he gets to, and the order the boxes draw in, to <scene>.routes.txt] [--try <actor>=x0,y0,z0,x1,y1,z1: that actor's box, from its origin, in place of its own -- one scene]");
            return 1;
        }
        var game = rest[0];
        var table = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(44);
        var ctx = new Context
        {
            Game = game, Table = table, Entities = Lba2EntityTable.Parse(table),
            Bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR")), Anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR")),
            Hero = (0, 0, 0, 0, 0, 0),
        };
        var heroRecord = SearchBody(table, HeroEntity, HeroGeneric) ?? throw new InvalidDataException("no Twinsen body");
        ctx.Hero = BoxOf(ctx, heroRecord, 0);
        foreach (var (who, box) in tries) ctx.Try[who] = box;
        ctx.Source = src ?? FindSource();
        if (ctx.Source is not null)
            ctx.SourceFiles = Directory.GetFiles(Path.Combine(ctx.Source, "Terrain"), "*.cs", SearchOption.AllDirectories);
        var hqd = Path.Combine(game, "BODY.HQD");
        if (File.Exists(hqd)) ctx.Hqd = File.ReadAllLines(hqd);
        ctx.Families = LoadFamilies(game);
        if (ctx.Source is not null) ctx.Families.AddRange(SourceFamilies(ctx));
        if (outDir is not null) Directory.CreateDirectory(outDir);
        var findings = 0;
        foreach (var arg in rest.Skip(1))
        {
            var scene = int.Parse(arg);
            var text = new StringBuilder();
            var walks = routes ? new StringBuilder() : null;
            findings += Scene(ctx, scene, all, text, walks);
            Console.Write(text.ToString());
            if (outDir is not null) File.WriteAllText(Path.Combine(outDir, $"{scene}.txt"), text.ToString());
            if (walks is not null && outDir is not null) File.WriteAllText(Path.Combine(outDir, $"{scene}.routes.txt"), walks.ToString());
        }
        return 0;
    }

    // ---- one scene -------------------------------------------------------------------------------------------------------------------------
    private sealed class Row
    {
        public int Index;
        public SceneActorModel Actor = null!;
        public BodyRecord? Record;
        public Body? Body;
        public (int X0, int Y0, int Z0, int X1, int Y1, int Z1) Box;   // in the room
        public bool HasBox;           // a body: CheckObjCol tests it (Obj.Body.Num != -1)
        public bool WalkThrough;      // armour 118
        public bool BoxStops = true;  // its box at his height on its floor (CheckObjCol's y test)
        public readonly List<(Vector3 P, float Depth)> Open = new();   // the points of it he walks into, and how deep each
        public bool Prop;             // a prop's entity (17's, or one made like it), not a character's -- or a still body on a character's
        public bool Still;            // ... that one
        public int Floor;
        public string Verdict = "OK";
        public List<string> Notes = new();
        public List<string> Sides = new();
        public string Name = "";
        public string? BoxAt;
        public int Worst;
    }

    private static int Scene(Context ctx, int scene, bool all, StringBuilder o, StringBuilder? walks = null)
    {
        var store = new SceneStore(SceneGame.Lba2, ctx.Game);
        var model = store.Load(scene);
        var interior = model.CubeMode == 0;
        var (hx0, hy0, hz0, hx1, hy1, hz1) = ctx.Hero;
        o.AppendLine($"== scene {scene}: island {model.Island}, {(interior ? "interior" : "exterior")}, {model.Actors.Count} actors");
        o.AppendLine($"   Twinsen (entity {HeroEntity}, body generic {HeroGeneric}): box x {hx0}..{hx1} y {hy0}..{hy1} z {hz0}..{hz1}; his height band: floor+{Ankle}..floor+{hy1}" +
                     (interior ? "; the floor: the grid's under each actor, and under each point past a box" : "; the floor: each actor's own y (an exterior's ground isn't read)"));
        Func<int, int, int, bool>? solid = interior ? GridSolid(ctx.Game, scene, o) : null;
        var scriptNotes = ScriptNotes(model);
        var rows = new List<Row>();
        for (var i = 1; i < model.Actors.Count; i++)
        {
            var a = model.Actors[i];
            var r = new Row { Index = i, Actor = a, WalkThrough = a.Armor == WalkOver };
            r.Prop = IsPropEntity(ctx, a.Entity);
            rows.Add(r);
            if ((a.Flags & Sprite3D) != 0) { r.Verdict = "SPRITE"; r.Notes.Add($"sprite {a.Sprite}: its box from the sprite table, not checked"); continue; }
            var generic = a.Body & 0xFF;
            r.Record = generic == 255 ? null : SearchBody(ctx.Table, a.Entity, generic) ?? SearchBody(ctx.Table, a.Entity, 0);
            if (r.Record is null) { r.Verdict = "NO-BODY"; r.Notes.Add("no body: not drawn, no box"); continue; }
            r.HasBox = true;
            var b = ctx.Try.TryGetValue(i, out var tried) ? tried : BoxOf(ctx, r.Record, a.Flags);
            r.Box = (a.X + b.X0, a.Y + b.Y0, a.Z + b.Z0, a.X + b.X1, a.Y + b.Y1, a.Z + b.Z1);
            r.Body = LoadBody(ctx, r.Record.Hqr).Body;
            // (a character's entity can carry a still thing too -- the farm's brooder on the owls': its points nearly all on the first bone)
            var onFirst = r.Body.Bones[0].Count / (double)Math.Max(1, r.Body.Vertices.Count);
            if (!r.Prop && (r.Body.Bones.Count == 1 || onFirst >= 0.95)) { r.Prop = true; r.Still = true; }
            else if (!r.Prop && onFirst >= 0.6) r.Notes.Add($"{onFirst:P0} of its points on its first bone: partly a thing (a nest, a stand)?");
            r.Floor = (solid is null ? null : FloorUnder(solid, a.X, a.Y, a.Z)) ?? a.Y;
            r.Name = NameOf(ctx, a.Entity, r.Record.Generic, out r.BoxAt);
            if (r.Name.Length == 0 && r.Record.Hqr + 1 < ctx.Hqd.Length && ctx.Hqd[r.Record.Hqr + 1].Trim() is { Length: > 0 } described) r.Name = $"BODY.HQD: \"{described}\"";
        }
        var solidRows = rows.Where(r => r.HasBox && !r.WalkThrough).ToList();
        // (the zones that take him to another scene: what is in one he never stands by -- the doorways' passages)
        var room = new Room { Solid = solid, Doors = model.Zones.Where(z => z.Type == 0).ToList() };
        if (solid is not null) room.Reach = Reach(solid, model, room.Doors, ctx.Hero.Y1, o);
        foreach (var r in rows.Where(r => r.Body is not null)) Check(ctx, r, solidRows, room);
        foreach (var r in rows)
        {
            if (scriptNotes.TryGetValue(r.Index, out var sn)) r.Notes.Add("scripts: " + string.Join(", ", sn));
            var a = r.Actor;
            var finding = r.Verdict is not ("OK" or "SPRITE" or "NO-BODY" or "STOP") || r.Notes.Any(n => n.StartsWith("EMPTY-BOX"));
            if (!all && !finding) continue;
            o.AppendLine(Line(ctx, r));
        }
        // the summary: by verdict
        o.AppendLine($"-- scene {scene} summary");
        foreach (var verdict in new[] { "WALK-INTO", "WALK-INTO-LOW", "NO-COLLISION", "HIDDEN-SOLID", "PERSON/ANIMAL", "CHARACTER", "STOP" })
        {
            var list = rows.Where(r => r.Verdict == verdict).ToList();
            o.AppendLine($"   {verdict}: {list.Count}" + (list.Count > 0 ? " -- actors " + string.Join(" ", list.Select(r => r.Index)) : ""));
        }
        var empty = rows.Where(r => r.Notes.Any(n => n.StartsWith("EMPTY-BOX"))).ToList();
        o.AppendLine($"   EMPTY-BOX (note): {empty.Count}" + (empty.Count > 0 ? " -- actors " + string.Join(" ", empty.Select(r => r.Index)) : ""));
        o.AppendLine($"   OK: {rows.Count(r => r.Verdict == "OK")}, sprites {rows.Count(r => r.Verdict == "SPRITE")}, no body {rows.Count(r => r.Verdict == "NO-BODY")}");
        o.AppendLine();
        if (walks is not null) Routes(ctx, model, rows, room, walks);
        return rows.Count(r => r.Verdict is "WALK-INTO" or "WALK-INTO-LOW" or "NO-COLLISION" or "HIDDEN-SOLID");
    }

    private static string Line(Context ctx, Row r)
    {
        var a = r.Actor;
        var s = new StringBuilder();
        s.Append($"actor {r.Index}: {r.Verdict}");
        if (r.Name.Length > 0) s.Append($" -- {r.Name}");
        s.AppendLine();
        s.Append($"    entity {a.Entity}{(r.Still ? " (a character's, but a still body: a thing)" : r.Prop ? " (prop)" : " (character)")} body generic {a.Body & 0xFF}");
        if (r.Record is not null) s.Append($" = BODY.HQR {r.Record.Hqr}");
        s.Append($" anim {a.Anim} at ({a.X},{a.Y},{a.Z}) beta {a.Beta} armour {a.Armor} flags 0x{a.Flags:x}");
        if (r.Body is not null) s.Append($" floor {r.Floor}");
        s.AppendLine();
        if (r.HasBox)
        {
            var b = r.Box;
            s.AppendLine($"    box ({(r.Record!.Zv is null ? ((a.Flags & MiniZv) != 0 ? "the body's, MINI_ZV square" : "the body's, square") : "its own, F_ZV")}): " +
                         $"x {b.X0}..{b.X1} y {b.Y0}..{b.Y1} z {b.Z0}..{b.Z1}" + (r.BoxAt is not null ? $"  [{r.BoxAt}]" : ""));
        }
        foreach (var n in r.Notes) s.AppendLine("    " + n);
        foreach (var side in r.Sides) s.AppendLine("    " + side);
        return s.ToString().TrimEnd('\r', '\n');
    }

    // ---- the check: the body at his height against its box ---------------------------------------------------------------------------------
    private static void Check(Context ctx, Row r, List<Row> solidRows, Room room)
    {
        CheckBody(ctx, r, solidRows, room);
        // (what of it he walks into, in pieces: the points within 120 of each other together -- a leg, a drape, a lamp's flex)
        if (r.Open.Count == 0 || r.Verdict is "OK") return;
        foreach (var part in Pieces(r.Open, 120).OrderByDescending(c => c.Max(q => q.Depth)).Take(10))
        {
            var a = r.Actor;
            r.Sides.Add(FormattableString.Invariant(
                $"  piece from its origin x {part.Min(q => q.P.X) - a.X:0}..{part.Max(q => q.P.X) - a.X:0} z {part.Min(q => q.P.Z) - a.Z:0}..{part.Max(q => q.P.Z) - a.Z:0}, y {part.Min(q => q.P.Y) - r.Floor:0}..{part.Max(q => q.P.Y) - r.Floor:0} over the floor: {part.Max(q => q.Depth):0} deep"));
        }
    }

    private static List<List<(Vector3 P, float Depth)>> Pieces(List<(Vector3 P, float Depth)> points, float near)
    {
        var parent = Enumerable.Range(0, points.Count).ToArray();
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        var cells = new Dictionary<(int, int), List<int>>();
        for (var i = 0; i < points.Count; i++)
        {
            var key = ((int)Math.Floor(points[i].P.X / near), (int)Math.Floor(points[i].P.Z / near));
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<int>();
            list.Add(i);
        }
        foreach (var ((cx, cz), list) in cells)
            for (var dx = -1; dx <= 1; dx++)
                for (var dz = -1; dz <= 1; dz++)
                    if (cells.TryGetValue((cx + dx, cz + dz), out var other))
                        parent[Find(other[0])] = Find(list[0]);
        foreach (var list in cells.Values) foreach (var i in list) parent[Find(i)] = Find(list[0]);
        return Enumerable.Range(0, points.Count).GroupBy(Find).Select(g => g.Select(i => points[i]).ToList()).ToList();
    }

    private static void CheckBody(Context ctx, Row r, List<Row> solidRows, Room room)
    {
        var a = r.Actor;
        var (hx0, hy0, hz0, hx1, hy1, hz1) = ctx.Hero;
        int lo = r.Floor + Ankle, hi = r.Floor + hy1 - 1;   // (a part at his box's very top does not touch: CheckObjCol's tests are strict)
        var local = Posed(ctx, r, out var poseNote);
        if (poseNote is not null) r.Notes.Add(poseNote);
        var world = Turned(local, a.X, a.Y, a.Z, a.Beta);
        var foot = Footprint(r.Body!, world, lo, hi);
        var whole = (X0: world.Min(p => p.X), X1: world.Max(p => p.X), Y0: world.Min(p => p.Y), Y1: world.Max(p => p.Y), Z0: world.Min(p => p.Z), Z1: world.Max(p => p.Z));
        r.Notes.Add(FormattableString.Invariant($"body: x {whole.X0:0}..{whole.X1:0} y {whole.Y0:0}..{whole.Y1:0} z {whole.Z0:0}..{whole.Z1:0}") +
                    (foot.Count == 0 ? $"; nothing at his height ({lo}..{hi})" :
                        FormattableString.Invariant($"; at his height ({lo}..{hi}): x {foot.Min(p => p.X):0}..{foot.Max(p => p.X):0} z {foot.Min(p => p.Z):0}..{foot.Max(p => p.Z):0} (from its origin: x {foot.Min(p => p.X) - a.X:0}..{foot.Max(p => p.X) - a.X:0} z {foot.Min(p => p.Z) - a.Z:0}..{foot.Max(p => p.Z) - a.Z:0}, y {whole.Y0 - a.Y:0}..{whole.Y1 - a.Y:0})")));
        var b = r.Box;
        // (does the box stop him at all, standing on this floor: CheckObjCol's y0 < yt1 AND y1 > yt0)
        var stops = r.BoxStops = b.Y0 < r.Floor + hy1 && b.Y1 > r.Floor + hy0;
        bool invisible = (a.Flags & Invisible) != 0;
        if (r.WalkThrough)
        {
            if (!r.Prop) { r.Verdict = "PERSON/ANIMAL"; return; }
            if (foot.Count == 0) { r.Notes.Add("armour 118 (walked through), but nothing of it at his height"); return; }
            // (no box of its own: what of it no wall, other box or the room's shape keeps him from)
            var openAll = new List<Vector3>();
            var deep = 0f;
            var by118 = new HashSet<string>();
            foreach (var p in foot)
            {
                var by = Covered(p, r, solidRows, room, ctx.Hero, out var depth);
                if (by is not null) { by118.Add(by.StartsWith("within") ? "shallow (within 100 of a wall or box)" : by); continue; }
                openAll.Add(p); deep = Math.Max(deep, depth); r.Open.Add((p, depth));
            }
            if (by118.Count > 0) r.Notes.Add("armour 118; kept from him by: " + string.Join(", ", by118.OrderBy(c => c)));
            if (openAll.Count == 0) { r.Notes.Add("armour 118 (walked through), but none of it where he can walk into it"); return; }
            r.Verdict = "NO-COLLISION";
            r.Worst = (int)deep;
            r.Sides.Add(FormattableString.Invariant($"armour 118: he walks through it -- the part open to him x {openAll.Min(p => p.X):0}..{openAll.Max(p => p.X):0} z {openAll.Min(p => p.Z):0}..{openAll.Max(p => p.Z):0} y {openAll.Min(p => p.Y):0}..{openAll.Max(p => p.Y):0}, up to {deep:0} from anything that stops him"));
            return;
        }
        if (invisible)
        {
            // (a stop: a box with nothing drawn, made to stop him where a drawn body's own box can't -- its body named "a stop ...")
            var stop = r.Name.Contains("\"a stop", StringComparison.Ordinal);
            r.Verdict = stops ? (stop ? "STOP" : "HIDDEN-SOLID") : "OK";
            r.Notes.Add(stops ? (stop ? "a stop: INVISIBLE, its box stops him" : "INVISIBLE (not drawn) but its box stops him") : "INVISIBLE, its box off his height");
            return;
        }
        if (foot.Count == 0)
        {
            if (stops && whole.Y0 > hi) r.Notes.Add($"EMPTY-BOX: nothing drawn at his height, the box stops him (y {b.Y0}..{b.Y1})");
            else if (stops) r.Notes.Add($"(nothing of it between {lo} and {hi}: flat on the floor or overhead)");
            return;
        }
        if (!stops)
        {
            // (what of it no wall, other box or the room's shape keeps him from: as a walk-through's)
            var openOff = new List<Vector3>();
            var deepOff = 0f;
            var byOff = new HashSet<string>();
            foreach (var p in foot)
            {
                var by = Covered(p, r, solidRows, room, ctx.Hero, out var depth);
                if (by is not null) { byOff.Add(by.StartsWith("within") ? "shallow (within 100 of a wall or box)" : by); continue; }
                openOff.Add(p); deepOff = Math.Max(deepOff, depth); r.Open.Add((p, depth));
            }
            var offNote = $"its box (y {b.Y0}..{b.Y1}) is off his height on this floor (him: {r.Floor + hy0}..{r.Floor + hy1})";
            if (byOff.Count > 0) r.Notes.Add("box off his height; kept from him by: " + string.Join(", ", byOff.OrderBy(c => c)));
            if (openOff.Count == 0) { r.Notes.Add(offNote + ", but none of it where he can walk into it"); return; }
            r.Verdict = r.Prop ? "WALK-INTO" : "CHARACTER";
            r.Worst = (int)deepOff;
            r.Sides.Add(FormattableString.Invariant($"{offNote}: he walks through it -- the part open to him x {openOff.Min(p => p.X):0}..{openOff.Max(p => p.X):0} z {openOff.Min(p => p.Z):0}..{openOff.Max(p => p.Z):0} y {openOff.Min(p => p.Y):0}..{openOff.Max(p => p.Y):0}, up to {deepOff:0} from anything that stops him"));
            return;
        }
        // (per side: how far the body goes past the box -- all of it at his height, and what no wall or other box covers)
        var sides = new[] { "west (-x)", "east (+x)", "north (-z)", "south (+z)" };
        var past = new float[4];
        var open = new float[4];
        var openPts = new List<Vector3>[] { new(), new(), new(), new() };
        var high = false;
        var coveredBy = new HashSet<string>();
        foreach (var p in foot)
        {
            var d = new[] { b.X0 - p.X, p.X - b.X1, b.Z0 - p.Z, p.Z - b.Z1 };
            for (var k = 0; k < 4; k++) past[k] = Math.Max(past[k], d[k]);
            var k0 = Array.IndexOf(d, d.Max());
            if (d[k0] <= Overhang) continue;
            var by = Covered(p, r, solidRows, room, ctx.Hero, out var depth);
            if (by is not null) { coveredBy.Add(by); continue; }
            open[k0] = Math.Max(open[k0], depth);
            openPts[k0].Add(p);
            r.Open.Add((p, depth));
        }
        for (var k = 0; k < 4; k++)
        {
            if (past[k] <= Overhang) continue;
            var pts = openPts[k];
            if (pts.Count == 0) { r.Sides.Add(FormattableString.Invariant($"{sides[k]}: {past[k]:0} past the box, covered")); continue; }
            var along = k < 2 ? FormattableString.Invariant($"z {pts.Min(p => p.Z):0}..{pts.Max(p => p.Z):0}") : FormattableString.Invariant($"x {pts.Min(p => p.X):0}..{pts.Max(p => p.X):0}");
            var across = k < 2 ? FormattableString.Invariant($"x {pts.Min(p => p.X):0}..{pts.Max(p => p.X):0}") : FormattableString.Invariant($"z {pts.Min(p => p.Z):0}..{pts.Max(p => p.Z):0}");
            var top = pts.Max(p => p.Y) - r.Floor;
            if (top > LowPart) high = true;
            r.Sides.Add(FormattableString.Invariant($"{sides[k]}: {past[k]:0} past the box; open to him {open[k]:0} deep -- the part at {across}, {along}, y {pts.Min(p => p.Y):0}..{pts.Max(p => p.Y):0}") +
                        (top <= LowPart ? FormattableString.Invariant($" (low: {top:0} over the floor at the most)") : ""));
        }
        if (coveredBy.Count > 0) r.Notes.Add("past its box but covered by: " + string.Join(", ", coveredBy.OrderBy(c => c)));
        r.Worst = (int)open.Max();
        if (r.Worst > Overhang) r.Verdict = !r.Prop ? "CHARACTER" : high ? "WALK-INTO" : "WALK-INTO-LOW";
        // (the box past the body: an invisible wall)
        var gap = new[] { foot.Min(p => p.X) - b.X0, b.X1 - foot.Max(p => p.X), foot.Min(p => p.Z) - b.Z0, b.Z1 - foot.Max(p => p.Z) };
        var wide = Enumerable.Range(0, 4).Where(k => gap[k] > EmptyBox).Select(k => FormattableString.Invariant($"{sides[k]} {gap[k]:0}")).ToList();
        if (wide.Count > 0) r.Notes.Add("EMPTY-BOX: the box past the body at his height -- " + string.Join(", ", wide));
    }

    // What stops Twinsen at this point anyway -- another solid actor's box (one at his height on this floor), the bricks under it (the
    // point in them or on them: a wall, a step, the stairs he climbs; or over his head standing on them), a zone that takes him to another
    // scene, the room's edge -- or null, and then how deep he can walk into it: how far it is from the nearest thing that stops him (its own
    // box, another's, a brick at his height in the cells about it) -- shallower than Overhang is no matter.
    private static string? Covered(Vector3 p, Row self, List<Row> solidRows, Room room, (int X0, int Y0, int Z0, int X1, int Y1, int Z1) hero, out float depth)
    {
        var (solid, doors) = (room.Solid, room.Doors);
        static float Out(Vector3 p, float x0, float z0, float x1, float z1) => Math.Max(Math.Max(x0 - p.X, p.X - x1), Math.Max(Math.Max(z0 - p.Z, p.Z - z1), 0));
        depth = self.WalkThrough || !self.BoxStops ? float.MaxValue : Out(p, self.Box.X0, self.Box.Z0, self.Box.X1, self.Box.Z1);
        if (p.X < 0 || p.Z < 0 || p.X >= 32768 || p.Z >= 32768) return "the room's edge";
        foreach (var z in doors)
            if (p.X >= z.X0 && p.X <= z.X1 && p.Z >= z.Z0 && p.Z <= z.Z1 && p.Y >= z.Y0 && p.Y <= z.Y1 + hero.Y1) return $"a door zone (to scene {z.Num})";
        string? near = null;
        var nearDepth = depth;
        foreach (var o in solidRows)
        {
            if (o == self) continue;
            var b = o.Box;
            if (!(b.Y0 < self.Floor + hero.Y1 && b.Y1 > self.Floor + hero.Y0)) continue;
            var d = Out(p, b.X0, b.Z0, b.X1, b.Z1);
            if (d <= 0) return $"actor {o.Index}";
            if (d < nearDepth) { nearDepth = d; near = $"actor {o.Index}"; }
        }
        var floor = self.Floor;
        if (solid is not null)
        {
            if (FloorUnder(solid, (int)p.X, (int)p.Y, (int)p.Z) is { } under)
            {
                if (p.Y < under + Ankle) return "bricks (in or on them)";
                if (p.Y >= under + hero.Y1) return "overhead (over a lower floor)";
                floor = under;
            }
            if (room.Reach is { } reach && !Reachable(reach, p, hero)) return "out of his reach (no floor he gets to by it)";
            // (a brick at his height in the cells about the point: a wall he stops at)
            int cx = (int)p.X >> 9, cz = (int)p.Z >> 9;
            for (var dx = -1; dx <= 1; dx++)
                for (var dz = -1; dz <= 1; dz++)
                    for (var level = floor / 256; level < (floor + hero.Y1 + 255) / 256 && level < 25; level++)
                        if (solid(cx + dx, level, cz + dz))
                        {
                            var d = Out(p, (cx + dx) * 512, (cz + dz) * 512, (cx + dx) * 512 + 511, (cz + dz) * 512 + 511);
                            if (d < nearDepth) { nearDepth = d; near = "a wall's bricks"; }
                            break;
                        }
        }
        depth = Math.Min(nearDepth, 9999);
        return depth <= Overhang ? $"within {Overhang} of {near ?? "its own box"}" : null;
        // (a walk-through prop's depth: float.MaxValue left when nothing is near -- open)
    }

    // The body's points cut to the band lo..hi: each edge of its polygons and lines clipped to it, its spheres' rims.
    private static List<Vector3> Footprint(Body body, Vector3[] w, float lo, float hi)
    {
        var result = new List<Vector3>();
        void Edge(Vector3 p, Vector3 q)
        {
            if ((p.Y < lo && q.Y < lo) || (p.Y > hi && q.Y > hi)) return;
            float t0 = 0, t1 = 1;
            var dy = q.Y - p.Y;
            if (Math.Abs(dy) > 1e-4f)
            {
                float ta = (lo - p.Y) / dy, tb = (hi - p.Y) / dy;
                t0 = Math.Max(0, Math.Min(ta, tb)); t1 = Math.Min(1, Math.Max(ta, tb));
                if (t0 > t1) return;
            }
            result.Add(Vector3.Lerp(p, q, t0));
            result.Add(Vector3.Lerp(p, q, t1));
        }
        foreach (var f in body.Faces)
            for (var k = 0; k < f.Points.Length; k++) Edge(w[f.Points[k]], w[f.Points[(k + 1) % f.Points.Length]]);
        foreach (var l in body.Lines) Edge(w[l.A], w[l.B]);
        foreach (var s in body.Spheres)
        {
            var c = w[s.Point];
            if (c.Y + s.Radius < lo || c.Y - s.Radius > hi) continue;
            result.Add(c + new Vector3(s.Radius, 0, 0)); result.Add(c - new Vector3(s.Radius, 0, 0));
            result.Add(c + new Vector3(0, 0, s.Radius)); result.Add(c - new Vector3(0, 0, s.Radius));
        }
        return result;
    }

    // The body's points in the room: turned by beta (M(Beta) of InitMatrixStd: 0 looks along +z, 1024 along +x), at the actor's place.
    private static Vector3[] Turned(Vector3[] local, int x, int y, int z, int beta)
    {
        var angle = (beta & 4095) * Math.Tau / 4096;
        float sb = (float)Math.Sin(angle), cb = (float)Math.Cos(angle);
        return local.Select(p => new Vector3(x + cb * p.X + sb * p.Z, y + p.Y, z - sb * p.X + cb * p.Z)).ToArray();
    }

    // The body as the game draws it standing still: at rest, or -- several bones and an animation of its entity's -- posed by that
    // animation's first frame (AFF_OBJ.CPP: a bone's turn its parent's matrix times InitMatrixStd's; a lift its parent's matrix on the offset).
    private static Vector3[] Posed(Context ctx, Row r, out string? note)
    {
        note = null;
        var body = r.Body!;
        var rest = body.World();
        if (body.Bones.Count < 2) return rest;
        var anim = ctx.Entities.Entities.ElementAtOrDefault(r.Actor.Entity)?.Anims.Where(x => x.Generic == r.Actor.Anim).Select(x => (int?)x.Anim).FirstOrDefault();
        if (anim is null) { note = $"{body.Bones.Count} bones, no animation {r.Actor.Anim} in its entity: at rest"; return rest; }
        if (!ctx.AnimCache.TryGetValue(anim.Value, out var bytes)) ctx.AnimCache[anim.Value] = bytes = ctx.Anims.Read(anim.Value);
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2));
        static Matrix4x4 Std(int a, int b, int g)
        {
            float A = a * MathF.Tau / 4096, B = b * MathF.Tau / 4096, G = g * MathF.Tau / 4096;
            float sa = MathF.Sin(A), ca = MathF.Cos(A), sb = MathF.Sin(B), cb = MathF.Cos(B), sg = MathF.Sin(G), cg = MathF.Cos(G);
            return new Matrix4x4(cg * cb, -sg, cg * sb, 0, sg * ca * cb + sb * sa, ca * cg, sb * sg * ca - cb * sa, 0,
                                 sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb, 0, 0, 0, 0, 1);
        }
        static Vector3 Apply(Matrix4x4 m, Vector3 v) =>
            new(m.M11 * v.X + m.M12 * v.Y + m.M13 * v.Z, m.M21 * v.X + m.M22 * v.Y + m.M23 * v.Z, m.M31 * v.X + m.M32 * v.Y + m.M33 * v.Z);
        var posed = new Vector3[rest.Length];
        var mats = new Matrix4x4[body.Bones.Count];
        var moved = false;
        for (var b = 0; b < body.Bones.Count; b++)
        {
            var bone = body.Bones[b];
            var mat = Matrix4x4.Identity;
            var origin = Vector3.Zero;
            if (b > 0)
            {
                var at = 8 + 8 + b * 8;
                var has = b < bones && at + 8 <= bytes.Length;
                int type = has ? BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(at)) : 0;
                int x = has ? BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(at + 2)) : 0, y = has ? BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(at + 4)) : 0,
                    z = has ? BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(at + 6)) : 0;
                if (x != 0 || y != 0 || z != 0) moved = true;
                if ((type & 1) == 1) { mat = mats[bone.Parent]; origin = posed[bone.Pivot] + Apply(mats[bone.Parent], new Vector3(x, y, z)); }
                else { mat = mats[bone.Parent] * Std(x, y, z); origin = posed[bone.Pivot]; }
            }
            mats[b] = mat;
            var pivot = b == 0 ? Vector3.Zero : rest[bone.Pivot];
            for (var i = bone.Start; i < bone.Start + bone.Count; i++) posed[i] = origin + Apply(mat, rest[i] - pivot);
        }
        note = $"{body.Bones.Count} bones, posed by ANIM.HQR {anim} (its anim {r.Actor.Anim}) frame 0" + (moved ? "" : " (no bone moved)");
        return posed;
    }

    // ---- the engine's boxes --------------------------------------------------------------------------------------------------------------
    // FICHE.CPP SearchBody: an entity's first body record of that generic -- its BODY.HQR entry, and its own box when the record says it has
    // actions (the byte after the entry) and the first is F_ZV (14): XMin, YMin, ZMin, XMax, YMax, ZMax. Null: none (InitBody then tries
    // GEN_BODY_NORMAL).
    private static BodyRecord? SearchBody(byte[] table, int entity, int generic)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        if (entity < 0 || entity >= count) entity = 0;
        foreach (var r in Lba2EntityTable.Records(table, entity))
        {
            if (r.Command != 1 || r.Generic != generic) continue;
            var hqr = BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(r.At + 3));
            short[]? zv = null;
            if (table[r.At + 5] != 0 && table[r.At + 6] == 14)
                zv = Enumerable.Range(0, 6).Select(k => BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(r.At + 7 + k * 2))).ToArray();
            return new BodyRecord(generic, hqr, zv);
        }
        return null;
    }

    // The box InitBody gives: the record's own, else InitBodyZV's from the body's header bounds (XMin, XMax, YMin, YMax, ZMin, ZMax, S32 at 8).
    private static (int X0, int Y0, int Z0, int X1, int Y1, int Z1) BoxOf(Context ctx, BodyRecord record, uint flags)
    {
        if (record.Zv is { } z) return (z[0], z[1], z[2], z[3], z[4], z[5]);
        var h = LoadBody(ctx, record.Hqr).Header;
        int x0 = h[0], x1 = h[1], y0 = h[2], y1 = h[3], z0 = h[4], z1 = h[5];
        int size = (flags & MiniZv) != 0 ? (x1 - x0 < z1 - z0 ? (x1 - x0) / 2 : (z1 - z0) / 2) : ((x1 - x0) + (z1 - z0)) / 4;
        return (-size, y0, -size, size, y1, size);
    }

    private static (Body Body, int[] Header) LoadBody(Context ctx, int hqr)
    {
        if (ctx.BodyCache.TryGetValue(hqr, out var have)) return have;
        var bytes = ctx.Bodies.Read(hqr);
        var header = Enumerable.Range(0, 6).Select(k => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8 + k * 4))).ToArray();
        var body = Body.Read(bytes, 2, allowStatic: true);
        return ctx.BodyCache[hqr] = (body, header);
    }

    // A prop's entity: 17, or one made like it (RaceTrackCharacterCars.WithEntityLike: 17's records but its bodies -- the same animations).
    private static bool IsPropEntity(Context ctx, int entity)
    {
        if (entity == PropEntity) return true;
        var list = ctx.Entities.Entities;
        if (entity < 0 || entity >= list.Count || PropEntity >= list.Count) return false;
        return list[entity].Anims.SequenceEqual(list[PropEntity].Anims);
    }

    private sealed class Room
    {
        public Func<int, int, int, bool>? Solid;
        public List<SceneZoneModel> Doors = new();
        public Dictionary<(int X, int Z), HashSet<int>>? Reach;   // the brick tops he can get to: per column, the levels of the cells he stands on
    }

    // Where he can walk from the scene's start (the hero's place in the scene file): over the grid's columns, a cell's top with his height
    // clear over it, to a side neighbour's no more than a brick up (stairs, a step) or any way down; a zone that takes him to another scene
    // reached but not crossed. Lenient (a brick up may need a jump; the actors' boxes are not in the way): what it leaves out he can't get to.
    private static Dictionary<(int X, int Z), HashSet<int>>? Reach(Func<int, int, int, bool> solid, SceneModel model, List<SceneZoneModel> doors, int height, StringBuilder o)
    {
        var clear = (height + 255) / 256;
        bool Stand(int x, int l, int z)
        {
            if (x < 0 || z < 0 || x >= 64 || z >= 64 || l < 0 || l >= 25 || !solid(x, l, z)) return false;
            for (var k = 1; k <= clear; k++) if (l + k < 25 && solid(x, l + k, z)) return false;
            return true;
        }
        bool InDoor(int x, int l, int z)
        {
            int cx = x * 512 + 256, cz = z * 512 + 256, y = (l + 1) * 256;
            return doors.Any(d => cx >= d.X0 && cx <= d.X1 && cz >= d.Z0 && cz <= d.Z1 && y + 128 >= d.Y0 && y <= d.Y1);
        }
        var h = model.Hero;
        int sx = h.X >> 9, sz = h.Z >> 9;
        var start = Enumerable.Range(0, 25).Where(l => Stand(sx, l, sz) && (l + 1) * 256 <= h.Y + 128).Select(l => (int?)l).LastOrDefault();
        if (start is null) { o.AppendLine($"   (no floor under the scene's start ({h.X},{h.Y},{h.Z}): where he can walk not worked out)"); return null; }
        var reach = new Dictionary<(int X, int Z), HashSet<int>>();
        var seen = new HashSet<(int, int, int)>();
        var queue = new Queue<(int X, int L, int Z)>();
        void Add(int x, int l, int z, bool start = false)
        {
            if (!seen.Add((x, l, z))) return;
            // (a zone's cells: he leaves the scene as he steps in, so he never stands there -- nor goes on past; but for where he starts)
            if (!start && InDoor(x, l, z)) return;
            if (!reach.TryGetValue((x, z), out var set)) reach[(x, z)] = set = new HashSet<int>();
            set.Add(l);
            queue.Enqueue((x, l, z));
        }
        Add(sx, start.Value, sz, start: true);
        while (queue.Count > 0)
        {
            var (x, l, z) = queue.Dequeue();
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx, nz = z + dz;
                // (a brick up, level, or the first top under him going down)
                if (Stand(nx, l + 1, nz) && !solid(x, l + 1 + clear, z)) Add(nx, l + 1, nz);
                if (Stand(nx, l, nz)) Add(nx, l, nz);
                else if (!(nx < 0 || nz < 0 || nx >= 64 || nz >= 64) && !Enumerable.Range(l + 1, clear).Any(k => k < 25 && solid(nx, k, nz)))
                    for (var down = l - 1; down >= 0; down--)
                        if (solid(nx, down, nz)) { if (Stand(nx, down, nz)) Add(nx, down, nz); break; }
            }
        }
        o.AppendLine($"   he can walk on {reach.Count} of the grid's columns (from the scene's start at ({h.X},{h.Y},{h.Z}))");
        if (reach.Count < 16) { o.AppendLine("   (too few: where he can walk not used)"); return null; }
        return reach;
    }

    // A point he can touch: in his height over a top he gets to, in its column or one beside it within his half-width.
    private static bool Reachable(Dictionary<(int X, int Z), HashSet<int>> reach, Vector3 p, (int X0, int Y0, int Z0, int X1, int Y1, int Z1) hero)
    {
        int cx = (int)p.X >> 9, cz = (int)p.Z >> 9;
        for (var dx = -1; dx <= 1; dx++)
            for (var dz = -1; dz <= 1; dz++)
            {
                if (!reach.TryGetValue((cx + dx, cz + dz), out var levels)) continue;
                float x0 = (cx + dx) * 512, z0 = (cz + dz) * 512;
                var off = Math.Max(Math.Max(x0 - p.X, p.X - (x0 + 511)), Math.Max(Math.Max(z0 - p.Z, p.Z - (z0 + 511)), 0));
                if (off > hero.X1) continue;
                foreach (var l in levels)
                {
                    var top = (l + 1) * 256;
                    if (p.Y >= top + Ankle && p.Y <= top + hero.Y1) return true;
                }
            }
        return false;
    }

    // ---- the room's bricks ---------------------------------------------------------------------------------------------------------------
    // A cell of the scene's grid with a brick that has a shape (the library's entry: shape, sound, brick); null when the scene has no grid.
    private static Func<int, int, int, bool>? GridSolid(string game, int scene, StringBuilder o)
    {
        try
        {
            var backend = new Lba2GridBackend(game);
            if (backend.GridOfScene(scene) is not { } grid) { o.AppendLine("   (no grid for this scene: no bricks taken into account; the floor is each actor's y)"); return null; }
            var cells = Lba1GridCodec.Decode(backend.LoadGrid(grid));
            var library = backend.LoadLibrary(grid);
            var shapes = new Dictionary<int, int[]>();
            int[] Shapes(int block)
            {
                if (shapes.TryGetValue(block, out var s)) return s;
                return shapes[block] = GridPaint.Entries(library, block).OrderBy(e => e.Pos).Select(e => e.Shape).ToArray();
            }
            o.AppendLine($"   grid {grid}");
            return (x, y, z) =>
            {
                if (x < 0 || z < 0 || x >= 64 || z >= 64 || y < 0 || y >= 25) return false;
                var at = ((z * 64 + x) * 25 + y) * 2;
                int block = cells[at], pos = cells[at + 1];
                if (block == 0) return false;
                var s = Shapes(block);
                return pos < s.Length ? s[pos] != 0 : true;
            };
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or IndexOutOfRangeException)
        {
            o.AppendLine($"   (the grid not read: {e.Message})");
            return null;
        }
    }

    // The floor under (x, y, z): the top of the highest solid cell whose top is at most a little over y; null when there is none.
    private static int? FloorUnder(Func<int, int, int, bool> solid, int x, int y, int z)
    {
        int cx = x >> 9, cz = z >> 9;
        for (var level = Math.Min(24, (y + 64) / 256 - 1); level >= 0; level--)
            if (solid(cx, level, cz)) return (level + 1) * 256;
        return null;
    }

    // ---- what scripts do to an actor's collision later -----------------------------------------------------------------------------------
    private static Dictionary<int, SortedSet<string>> ScriptNotes(SceneModel model)
    {
        var notes = new Dictionary<int, SortedSet<string>>();
        void Add(int actor, string what) { if (!notes.TryGetValue(actor, out var s)) notes[actor] = s = new SortedSet<string>(); s.Add(what); }
        string[] own = { "BODY", "INVISIBLE", "SET_ARMURE", "OBJ_COL", "KILL_OBJ", "SUICIDE" };
        for (var n = 0; n < model.Actors.Count; n++)
        {
            var a = model.Actors[n];
            if (a.Life.Length > 0)
            {
                var code = Bytecode.DecodeLife(a.Life, out var failure);
                if (failure is null)
                    foreach (var ins in code)
                    {
                        var name = Opcodes.Life(ins.Op)?.Name;
                        if (name is null) continue;
                        if (own.Contains(name) && name != "KILL_OBJ") Add(n, name);
                        if (name is "BODY_OBJ" or "SET_ARMURE_OBJ" or "KILL_OBJ" && ins.A.Length > 0) Add((int)ins.A[0], $"{name} from actor {n}");
                    }
            }
            if (a.Track.Length > 0)
            {
                var code = Bytecode.DecodeTrack(a.Track, out var failure);
                if (failure is null)
                    foreach (var ins in code)
                        if (Opcodes.Track(ins.Op)?.Name is "BODY" or "ANIM" && ins.A.Length > 0) Add(n, $"track {Opcodes.Track(ins.Op)!.Name}");
            }
        }
        return notes;
    }

    // ---- names: the builders' families -----------------------------------------------------------------------------------------------------
    private static List<Family> LoadFamilies(string game)
    {
        var families = new List<Family>();
        void Add(string name, string folder, string prefix, Func<IEnumerable<(int Generic, string Name)>> names, Func<int, short[]?> box)
        {
            try
            {
                var map = new Dictionary<int, string>();
                foreach (var (g, n) in names()) map.TryAdd(g, n);
                families.Add(new Family(name, folder, prefix, map, box));
            }
            catch (Exception e) { Console.Error.WriteLine($"(zvcheck: the {name} family's names not read: {e.Message})"); }
        }
        Add("FarmProps", "Terrain/FrancoFarm", "FarmProps", () => LBAAssembler.Terrain.FrancoFarm.FarmProps.AllBodies.Select(b => (b.Generic, b.Name)), LBAAssembler.Terrain.FrancoFarm.FarmProps.Box);
        Add("BallroomProps", "Terrain/Ballroom", "BallroomProps", () => LBAAssembler.Terrain.Ballroom.BallroomProps.AllBodies.Select(b => (b.Generic, b.Name)), LBAAssembler.Terrain.Ballroom.BallroomProps.Box);
        Add("TunnelProps", "Terrain/Tunnels", "TunnelProps", () => LBAAssembler.Terrain.TunnelProps.AllBodies.Select(b => (b.Generic, b.Name)), LBAAssembler.Terrain.TunnelProps.Box);
        Add("YardProps", "Terrain/FrancoTrail", "YardProps", () => LBAAssembler.Terrain.FrancoTrail.YardProps.AllBodies.Select(b => (b.Generic, b.Name)), LBAAssembler.Terrain.FrancoTrail.YardProps.Box);
        Add("ArcadeProps", "Terrain", "ArcadeProps", () => LBAAssembler.Terrain.ArcadeProps.AllBodies.Select(b => (b.Generic, b.Name)), LBAAssembler.Terrain.ArcadeProps.Box);
        Add("CitadelProps.Velodrome", "Terrain/Citadel", "CitadelProps.Velodrome", () => LBAAssembler.Terrain.Citadel.CitadelProps.VelodromeBodies(game).Select(b => (b.Item1, b.Item2)), _ => null);
        return families;
    }

    // The prop's name from its family (the entity matched to the family whose bodies' generics and boxes it has), and where its box is written.
    private static string NameOf(Context ctx, int entity, int generic, out string? boxAt)
    {
        boxAt = null;
        if (!ctx.FamilyOfEntity.TryGetValue(entity, out var family)) ctx.FamilyOfEntity[entity] = family = MatchFamily(ctx, entity);
        if (family is null || !family.Names.TryGetValue(generic, out var name)) return "";
        if (family.Rows is { } rows)
        {
            var (at, id) = rows[generic];
            boxAt = $"its row: {at}";
            return $"{family.Name}.{id} ({generic}) \"{name}\"";
        }
        var ident = Identifier(ctx, family, name);
        boxAt = BoxLine(ctx, family, ident, generic);
        return $"{family.Name}.{ident ?? "?"} ({generic}) \"{name}\"";
    }

    private static Family? MatchFamily(Context ctx, int entity)
    {
        if (entity < 0 || entity >= ctx.Entities.Entities.Count) return null;
        var generics = ctx.Entities.Entities[entity].Bodies.Select(b => b.Generic).Distinct().ToList();
        if (generics.Count == 0) return null;
        foreach (var tier in new[] { 0, 1, 2 })
            if (MatchFamily(ctx, entity, generics, tier) is { } found) return found;
        // (entity 17, the props' own: CitadelProps's constants, whichever of its files names them)
        return entity == PropEntity ? ctx.Families.FirstOrDefault(f => f.Tier == 2 && f.Name == "CitadelProps") : null;
    }

    private static Family? MatchFamily(Context ctx, int entity, List<int> generics, int tier)
    {
        Family? best = null;
        (int, int, int) bestScore = (0, 0, 0);
        foreach (var f in ctx.Families.Where(f => f.Tier == tier))
        {
            // (an entity made for a family has all its bodies and few else -- InstallOwn adds every one of the family's to an entity made
            // like 17's, which has none of its own; a family read from the source may miss a body or two made in a loop)
            var have = generics.Count(g => f.Names.ContainsKey(g));
            var missing = f.Names.Keys.Count(g => !generics.Contains(g));
            var extra = generics.Count - have;
            if (have < 2) continue;
            if (tier == 0 ? (missing > 0 || extra > 1) : (missing > Math.Max(1, f.Names.Count / 10) || extra > Math.Max(1, generics.Count / 10))) continue;
            var boxes = generics.Count(g =>
            {
                var rec = SearchBody(ctx.Table, entity, g);
                short[]? want = null;
                try { want = f.Box(g); } catch (Exception) { }
                return (rec?.Zv is null && want is null) || (rec?.Zv is { } zv && want is not null && zv.SequenceEqual(want));
            });
            if (tier == 0 && boxes * 2 < generics.Count) continue;   // (the builders' lists give every box: most must agree)
            if (tier > 0)
            {
                // (a family read from the source: no box of its that the entity contradicts, and some proof -- a box that agrees, or rows enough)
                int agree = 0, against = 0;
                foreach (var g in generics)
                {
                    if (f.Box(g) is not { } want) continue;
                    if (SearchBody(ctx.Table, entity, g)?.Zv is { } zv && zv.SequenceEqual(want)) agree++; else against++;
                }
                if (against > 0 || (agree == 0 && f.Names.Count < 3)) continue;
            }
            var score = (boxes, have, -f.Names.Count);
            if (best is null || score.CompareTo(bestScore) > 0) { best = f; bestScore = score; }
        }
        return best;
    }

    // Families read from the source, for the entities the builders' lists don't name (the characters' entities' bodies, the ballroom's
    // people, entity 17's props): each file's rows "(Ident, "name", ...)" with Ident a constant of its class ("Ident = 4" anywhere in the
    // class's files), and the row's box when it names an array of six ("BroodBox = { -820, 0, -820, 820, 600, 820 }").
    private static IEnumerable<Family> SourceFamilies(Context ctx)
    {
        var classOf = new Dictionary<string, string>();
        var consts = new Dictionary<string, Dictionary<string, int>>();
        var arrays = new Dictionary<string, Dictionary<string, short[]>>();
        var classRe = new Regex(@"\bclass\s+(\w+)");
        var constRe = new Regex(@"\b([A-Z]\w*)\s*=\s*(\d+)\s*(?=[,;)])");
        var arrayRe = new Regex(@"\b(\w+)\s*=\s*(?:new\s*short\[\]\s*)?\{\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*\}");
        var rowRe = new Regex(@"\(\s*(?:\w+\.)*([A-Z]\w*)\s*,\s*\$?""([^""]+)""\s*,([^()]*(?:\([^()]*\)[^()]*)*)\)");
        foreach (var file in ctx.SourceFiles)
        {
            if (!ctx.Lines.TryGetValue(file, out var lines)) ctx.Lines[file] = lines = File.ReadAllLines(file);
            var cls = lines.Select(l => classRe.Match(l)).FirstOrDefault(m => m.Success)?.Groups[1].Value;
            if (cls is null) continue;
            classOf[file] = cls;
            if (!consts.TryGetValue(cls, out var c)) consts[cls] = c = new();
            if (!arrays.TryGetValue(cls, out var a)) arrays[cls] = a = new();
            foreach (var line in lines)
            {
                if (line.Contains("=>")) continue;
                foreach (Match m in constRe.Matches(line)) c.TryAdd(m.Groups[1].Value, int.Parse(m.Groups[2].Value));
                foreach (Match m in arrayRe.Matches(line)) a.TryAdd(m.Groups[1].Value, Enumerable.Range(2, 6).Select(k => short.Parse(m.Groups[k].Value)).ToArray());
            }
        }
        var byClass = new Dictionary<string, (Dictionary<int, string> Names, Dictionary<int, (string, string)> Rows, Dictionary<int, short[]> Boxes, string Folder)>();
        foreach (var file in ctx.SourceFiles.Where(classOf.ContainsKey))
        {
            var cls = classOf[file];
            var lines = ctx.Lines[file];
            var rel = Path.GetRelativePath(ctx.Source!, file).Replace('\\', '/');
            var names = new Dictionary<int, string>();
            var rows = new Dictionary<int, (string, string)>();
            var boxes = new Dictionary<int, short[]>();
            for (var i = 0; i < lines.Length; i++)
                foreach (Match m in rowRe.Matches(lines[i]))
                {
                    if (!consts[cls].TryGetValue(m.Groups[1].Value, out var generic) || generic > 255) continue;
                    if (!names.TryAdd(generic, m.Groups[2].Value)) continue;
                    rows[generic] = ($"{rel}:{i + 1}", m.Groups[1].Value);
                    var tail = Regex.Matches(m.Groups[3].Value, @"\b(\w+)\b").Select(x => x.Groups[1].Value).LastOrDefault(w => arrays[cls].ContainsKey(w));
                    if (tail is not null) boxes[generic] = arrays[cls][tail];
                }
            if (names.Count == 0) continue;
            var folder = Path.GetDirectoryName(rel)!.Replace('\\', '/');
            yield return new Family(Path.GetFileNameWithoutExtension(file), folder, cls, names, g => boxes.GetValueOrDefault(g), rows, 1);
            if (!byClass.TryGetValue(cls, out var all)) byClass[cls] = all = (new(), new(), new(), folder);
            foreach (var (g, n) in names) if (all.Names.TryAdd(g, n)) { all.Rows[g] = rows[g]; if (boxes.TryGetValue(g, out var b)) all.Boxes[g] = b; }
        }
        foreach (var (cls, all) in byClass)
            yield return new Family(cls, all.Folder, cls, all.Names, g => all.Boxes.GetValueOrDefault(g), all.Rows, 2);
    }

    private static string? FindSource()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "Terrain")) && File.Exists(Path.Combine(d.FullName, "Lba2EntityTable.cs"))) return d.FullName;
        return null;
    }

    private static IEnumerable<(string File, string[] Lines)> FamilyFiles(Context ctx, Family f)
    {
        if (ctx.Source is null) yield break;
        var folder = Path.GetFullPath(Path.Combine(ctx.Source, f.Folder));
        var prefix = f.ClassPrefix.Split('.')[0];
        foreach (var file in ctx.SourceFiles)
        {
            var name = Path.GetFileName(file);
            if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(file)), folder, StringComparison.OrdinalIgnoreCase)) continue;
            if (!(name == prefix + ".cs" || name.StartsWith(prefix + ".", StringComparison.Ordinal))) continue;
            if (!ctx.Lines.TryGetValue(file, out var lines)) ctx.Lines[file] = lines = File.ReadAllLines(file);
            yield return (Path.GetRelativePath(ctx.Source, file).Replace('\\', '/'), lines);
        }
    }

    // The constant a family's table names a body by: "(FeedLine, "the pan feeder line", BuildFeedLine)".
    private static string? Identifier(Context ctx, Family f, string name)
    {
        var re = new Regex(@"\(\s*([A-Za-z_][\w.]*)\s*,\s*\$?""" + Regex.Escape(name) + "\"");
        foreach (var (_, lines) in FamilyFiles(ctx, f))
            foreach (var line in lines)
                if (re.Match(line) is { Success: true } m) return m.Groups[1].Value;
        return null;
    }

    // Where the family's box for it is written: a switch arm of one of its box functions (a "short[]?" one) naming it before its "=>"
    // ("FeedLine => Bx(...)", "A or FeedLine => LiftRel(...)"), or a test of it ("generic == FeedLine ? ..."); else its Box function.
    private static string BoxLine(Context ctx, Family f, string? ident, int generic)
    {
        short[]? box = null;
        try { box = f.Box(generic); } catch (Exception) { }
        var given = box is null ? " (gives null: the body's square)" : "";
        if (ident is not null)
        {
            var name = new Regex(@"(^|[^\w.])" + Regex.Escape(ident) + @"\b");
            // (a test of it: "== X", "case X", or a range's end: "generic < X || generic > Y", ">= X and <= Y")
            var test = new Regex(@"(==\s*" + Regex.Escape(ident) + @"\b|case\s+" + Regex.Escape(ident) + @"\b|[<>]=?\s*" + Regex.Escape(ident) + @"\b)");
            var header = new Regex(@"static\s+short\[\]\?\s+\w+\(");
            var other = new Regex(@"^\s*(internal|private|public|protected)?\s*static\s");
            foreach (var (file, lines) in FamilyFiles(ctx, f))
            {
                var inBox = false;
                for (var i = 0; i < lines.Length; i++)
                {
                    if (header.IsMatch(lines[i])) inBox = true;
                    else if (other.IsMatch(lines[i])) inBox = false;
                    if (!inBox) continue;
                    var arrow = lines[i].IndexOf("=>", StringComparison.Ordinal);
                    if ((arrow > 0 && name.IsMatch(lines[i][..arrow])) || test.IsMatch(lines[i])) return $"{file}:{i + 1}{given}";
                    // (an arm's names over more than a line: "A or B or C" with its "=>" a line or two on)
                    if (arrow < 0 && name.IsMatch(lines[i]) && Regex.IsMatch(lines[i], @"^\s*\w+(\s+or\s+\w+)*\s*(or)?\s*$"))
                        for (var k = i + 1; k < Math.Min(lines.Length, i + 4); k++)
                        {
                            if (lines[k].Contains("=>", StringComparison.Ordinal)) return $"{file}:{i + 1}{given}";
                            if (!Regex.IsMatch(lines[k], @"^\s*(or\s+)?\w+(\s+or\s+\w+)*\s*(or)?\s*$")) break;
                        }
                }
            }
        }
        // (the six numbers written out: "new short[] { -700, 0, -700, -600, 40, -600 }" for every one of a list's)
        if (box is not null)
        {
            var literal = new Regex(string.Join(@"\s*,\s*", box.Select(v => Regex.Escape(v.ToString()))));
            // (not an arm for other names: "GalleryFloor => new short[] { ... }" is the gallery floor's, though the walls' have its numbers)
            var arm = new Regex(@"^\s*(\w+(\s+or\s+\w+)*)\s*=>");
            foreach (var (file, lines) in FamilyFiles(ctx, f))
                for (var i = 0; i < lines.Length; i++)
                    if (literal.IsMatch(lines[i]) &&
                        !(arm.Match(lines[i]) is { Success: true } m && m.Groups[1].Value != "_" && !(ident is not null && Regex.IsMatch(m.Groups[1].Value, @"\b" + Regex.Escape(ident) + @"\b"))))
                        return $"{file}:{i + 1} (its numbers)";
        }
        // (the family's own box functions asked, the dispatcher Box left out: the one that gives this box and calls none of the others that do
        // -- "TimberBox", "WallBox" -- and where it is written)
        if (box is not null && f.Box.Method is { Name: "Box", DeclaringType: { } type })
        {
            var givers = new List<string>();
            foreach (var m in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (m.Name == "Box" || m.ReturnType != typeof(short[]) || m.GetParameters() is not [var only] || only.ParameterType != typeof(int)) continue;
                short[]? got = null;
                try { got = (short[]?)m.Invoke(null, new object[] { generic }); } catch (Exception) { }
                if (got is not null && got.SequenceEqual(box)) givers.Add(m.Name);
            }
            foreach (var (file, lines) in FamilyFiles(ctx, f))
                for (var i = 0; i < lines.Length; i++)
                {
                    var decl = Regex.Match(lines[i], @"static\s+short\[\]\?\s+(\w+)\(int");
                    if (!decl.Success || !givers.Contains(decl.Groups[1].Value)) continue;
                    // (its text to the next declaration: does it hand the box on to another giver?)
                    var end = i + 1;
                    while (end < lines.Length && !Regex.IsMatch(lines[end], @"^\s*(internal|private|public|protected)?\s*static\s")) end++;
                    var text = string.Join("\n", lines[i..end]);
                    if (givers.Any(g => g != decl.Groups[1].Value && Regex.IsMatch(text, @"\b" + g + @"\("))) continue;
                    return $"{f.Name}.{decl.Groups[1].Value} gives it ({file}:{i + 1})";
                }
        }
        foreach (var (file, lines) in FamilyFiles(ctx, f))
            for (var i = 0; i < lines.Length; i++)
                if (Regex.IsMatch(lines[i], @"static\s+short\[\]\?\s+Box\(int"))
                    return box is null ? $"no box of its own: the body's square ({f.Name}.Box, {file}:{i + 1})" : $"{f.Name}.Box gives it ({file}:{i + 1}); its line not found";
        return box is null ? "no box of its own: the body's square" : "its box: not found in the source";
    }
}

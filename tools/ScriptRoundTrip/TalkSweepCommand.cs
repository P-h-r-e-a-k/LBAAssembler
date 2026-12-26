using System.Globalization;
using System.Text;
using System.Text.Json;
using LBAAssembler;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace ScriptRoundTrip;

// talksweep <game folder> <race file> [--people file] [--retail folder] [--states folder] [--csv out] [--scene n[,n...]] [--all]: every character
// of the story game who gives no line when Twinsen presses Action beside him (the user, 2026-12-26: "Do a full game sweep for any NPCs that
// don't have dialogue"), from the scripts alone -- the console's `talktest` (TALKTEST.CPP) is the same question asked of the running game.
//
// For each actor of the people's kinds (--people: entity numbers, or entity:body; without it every kind that has a walking animation) each
// behaviour (comportement) its script can come to is walked through with Twinsen 600 from it, in front of it, Action pressed: every way
// through its tests is followed, a way that says a line (message, a question, a line given to another) answers, and what is left over -- the
// values of the game's and the scene's variables for which no way does -- is where it is silent. Where he stands (zones, angles), the
// moment (its animation, its track) and chance are taken the best way for a line. A behaviour a way goes on to is walked through too.
// Reasons:
//   no-line     neither its script nor another's ever says a line as it, and no unseen actor by it speaks
//   branch      it has lines, but not in this behaviour with these variables
//   helper      as branch or no-line, but another actor's script speaks for it, or an unseen one stands by it: look at that one's
// --states: a folder of <step>/end.json state dumps (the scripted playthrough's): of each silence, how many of the story's steps it holds in
// and the first (a silence that holds in none is left out, unless --all). --retail: the original game, to say who is silent there as well.
// --entities (with the game folder alone): every kind of actor in the scenes and the bodies it wears there, to write the people's file from.
internal static class TalkSweepCommand
{
    // ---- a set of whole numbers, as ranges
    readonly struct Range(int lo, int hi) { public readonly int Lo = lo, Hi = hi; }
    sealed class IntSet
    {
        const int Min = -32768, Max = 32767;
        public readonly List<Range> R;
        IntSet(List<Range> r) => R = r;
        public static readonly IntSet All = new([new(Min, Max)]);
        public static IntSet One(int v) => new([new(v, v)]);
        public bool Empty => R.Count == 0;
        public bool Has(int v) => R.Any(r => v >= r.Lo && v <= r.Hi);
        // the values for which "x <test> v" holds (Lba2Tables.TestSymbols: ==, >, <, >=, <=, !=)
        public static IntSet Test(int test, int v) => new(test switch
        {
            0 => Cut(v, v), 1 => Cut(v + 1, Max), 2 => Cut(Min, v - 1), 3 => Cut(v, Max), 4 => Cut(Min, v),
            _ => Cut(Min, v - 1).Concat(Cut(v + 1, Max)).ToList(),
        });
        static List<Range> Cut(int lo, int hi) => lo <= hi ? [new(Math.Max(lo, Min), Math.Min(hi, Max))] : [];
        public IntSet And(IntSet o)
        {
            var l = new List<Range>();
            foreach (var a in R) foreach (var b in o.R) { int lo = Math.Max(a.Lo, b.Lo), hi = Math.Min(a.Hi, b.Hi); if (lo <= hi) l.Add(new(lo, hi)); }
            return new(l);
        }
        public IntSet Not()
        {
            var l = new List<Range>(); var at = Min;
            foreach (var r in R.OrderBy(r => r.Lo)) { if (r.Lo > at) l.Add(new(at, r.Lo - 1)); at = Math.Max(at, r.Hi + 1); }
            if (at <= Max) l.Add(new(at, Max));
            return new(l);
        }
        public bool Within(IntSet o) => And(o.Not()).Empty;
        public override string ToString() => string.Join("|", R.OrderBy(r => r.Lo).Select(r => r.Lo == r.Hi ? $"{r.Lo}" : r.Lo <= 0 && r.Hi == Max && r.Lo > Min ? $"{r.Lo}+" : r.Lo == Min ? $"..{r.Hi}" : r.Hi == Max ? $"{r.Lo}+" : $"{r.Lo}-{r.Hi}"));
    }

    // ---- one way through a script: what it asked of the variables as they were (Asked), what they are since (Now)
    sealed class Way
    {
        public Dictionary<string, IntSet> Asked = new(), Now = new();
        public bool Said, Moved, Left;
        public Way Clone() => new() { Asked = new(Asked), Now = new(Now), Said = Said, Moved = Moved, Left = Left };
    }

    static bool Story(string key) => key.StartsWith("var_") || key.StartsWith("first");

    sealed class Script
    {
        public required List<Instr> Code;
        public required Dictionary<int, int> At;       // byte offset -> index
        public required List<int> Behaviours;          // offsets
        public static Script? Of(byte[] life)
        {
            if (life.Length == 0) return null;
            var code = Bytecode.DecodeLife(life, out _);
            var at = new Dictionary<int, int>();
            for (var i = 0; i < code.Count; i++) at[code[i].Offset] = i;
            var starts = new List<int> { 0 };   // (a behaviour starts where the one before it ends)
            for (var i = 0; i + 1 < code.Count; i++) if (Name(code[i]) == "END_COMPORTEMENT" && Name(code[i + 1]) != "END") starts.Add(code[i + 1].Offset);
            return new() { Code = code, At = at, Behaviours = starts };
        }
        public int Number(int offset) => Behaviours.FindLastIndex(b => b <= offset);
    }
    static string Name(Instr i) => Opcodes.Life(i.Op)?.Name ?? "";

    const int WayLimit = 40000;

    // Every way through the behaviour at `offset` with Action pressed (or not) beside the actor
    static (List<Way> Said, List<Way> Quiet, bool Cut) Walk(Script s, int offset, bool action, int near)
    {
        var said = new List<Way>(); var quiet = new List<Way>(); var ways = 0; var cut = false;
        var work = new Stack<(int Pc, Way W, string? SwitchKey, int Depth, int Next)>();
        work.Push((s.At[offset], new Way(), null, 0, -1));
        while (work.Count > 0)
        {
            if (++ways > WayLimit) { cut = true; break; }
            var (pc, w, key, depth, next) = work.Pop();
            for (var steps = 0; ; steps++)
            {
                void End()
                {
                    if (next >= 0 && depth < 4 && s.At.TryGetValue(next, out var to)) work.Push((to, w, null, depth + 1, -1));
                    else quiet.Add(w);
                }
                if (pc >= s.Code.Count || steps > 6000) { End(); break; }
                var ins = s.Code[pc];
                var name = Name(ins);
                if (name is "MESSAGE" or "MESSAGE_OBJ" or "ADD_MESSAGE" or "ADD_MESSAGE_OBJ" or "MESSAGE_ZOE" or "ASK_CHOICE" or "ASK_CHOICE_OBJ" or "PCX_MESS_OBJ")
                { w.Said = true; said.Add(w); break; }
                if (name is "END" or "END_LIFE" or "END_COMPORTEMENT" or "RETURN") { End(); break; }
                if (name is "SUICIDE") { w.Left = true; quiet.Add(w); break; }
                if (name is "ELSE" or "BREAK" or "OFFSET") { if (!s.At.TryGetValue((int)ins.A[0], out pc)) { End(); break; } continue; }
                if (name is "NEVERIF") { if (!s.At.TryGetValue(ins.Target, out pc)) { End(); break; } continue; }
                if (name is "IF" or "AND_IF" or "OR_IF" or "SWIF" or "SNIF" or "ONEIF" or "CASE" or "OR_CASE" or "SWITCH")
                {
                    if (name == "SWITCH") { key = Key(ins); Fix(w, key, action, near); pc++; continue; }
                    var k = name is "CASE" or "OR_CASE" ? key ?? "?" : Key(ins);
                    var onTrue = name is "OR_IF" or "OR_CASE";   // (these jump when it holds)
                    Fix(w, k, action, near);
                    var set = IntSet.Test(ins.Test, ins.Value);
                    var now = w.Now.TryGetValue(k, out var n) ? n : w.Asked.TryGetValue(k, out var a) ? a : IntSet.All;
                    IntSet yes = now.And(set), no = now.And(set.Not());
                    var jump = s.At.TryGetValue(ins.Target, out var t) ? t : s.Code.Count;
                    int yesPc = onTrue ? jump : pc + 1, noPc = onTrue ? pc + 1 : jump;
                    if (name == "ONEIF" && !yes.Empty)
                    {
                        // (once: afterwards it is passed by)
                        var after = w.Clone(); after.Asked[$"first@{ins.Offset}"] = IntSet.One(0);
                        work.Push((noPc, after, key, depth, next));
                        w.Asked[$"first@{ins.Offset}"] = IntSet.One(1);
                    }
                    if (yes.Empty) { pc = noPc; continue; }
                    if (no.Empty) { pc = yesPc; continue; }
                    var other = w.Clone();
                    Set(w, k, yes); Set(other, k, no);
                    work.Push((noPc, other, key, depth, next));
                    pc = yesPc;
                    continue;
                }
                switch (name)
                {
                    case "SET_COMPORTEMENT": next = (int)ins.A[0]; w.Moved = true; break;
                    case "SET_VAR_GAME" or "SET_VAR_GAME_W": w.Now[$"var_game({ins.A[0]})"] = IntSet.One((int)ins.A[1]); w.Moved = true; break;
                    case "ADD_VAR_GAME" or "ADD_VAR_GAME_W" or "SUB_VAR_GAME" or "SUB_VAR_GAME_W": w.Now[$"var_game({ins.A[0]})"] = IntSet.All; w.Moved = true; break;
                    case "SET_VAR_CUBE": w.Now[$"var_cube({ins.A[0]})"] = IntSet.One((int)ins.A[1]); w.Moved = true; break;
                    case "ADD_VAR_CUBE" or "SUB_VAR_CUBE": w.Now[$"var_cube({ins.A[0]})"] = IntSet.All; w.Moved = true; break;
                    case "INC_CHAPTER": w.Now["var_game(253)"] = IntSet.All; w.Moved = true; break;
                    case "SET_COMPORTEMENT_OBJ" or "CHANGE_CUBE" or "FOUND_OBJECT" or "SET_TRACK" or "SET_TRACK_OBJ" or "RESTORE_COMPORTEMENT": w.Moved = true; break;
                }
                pc++;
            }
        }
        return (said, quiet, cut);
    }
    static void Set(Way w, string k, IntSet v) { if (w.Now.ContainsKey(k)) w.Now[k] = v; else w.Asked[k] = v; }
    // what is known of a condition with Twinsen beside the actor, Action pressed
    static void Fix(Way w, string k, bool action, int near)
    {
        if (w.Now.ContainsKey(k)) return;
        IntSet? v = k switch
        {
            "distance(0)" or "distance_3d(0)" or "cone_view(0)" => IntSet.One(near),
            "action" => IntSet.One(action ? 1 : 0),
            "comportement_hero" => IntSet.One(1),
            "demo" => IntSet.One(0), "cdrom" => IntSet.One(1),
            "life_point" or "life_point_obj(0)" => IntSet.Test(1, 0),
            "hit_by" => IntSet.One(-1),
            _ => k.StartsWith("use_inventory(") ? IntSet.One(0) : null,
        };
        if (v is not null) w.Now[k] = v;
    }
    static string Key(Instr i)
    {
        var def = Lba2Tables.CondDefs.FirstOrDefault(c => c.Id == i.Func);
        var name = Lba2Tables.Written(def?.Name ?? $"F{i.Func}").ToLowerInvariant();
        if (name == "chapter") return "var_game(253)";
        if (name is "choice" or "rnd") return $"{name}@{i.Offset}";   // (each time anew)
        return def?.OperandName is null ? name : $"{name}({i.FuncArg})";
    }

    // the part of `s` (of the story's variables) no way of `said` is open in
    static void Left(Dictionary<string, IntSet> s, List<Dictionary<string, IntSet>> said, int from, List<Dictionary<string, IntSet>> into)
    {
        if (into.Count > 60) return;
        for (var i = from; i < said.Count; i++)
        {
            var t = said[i];
            if (t.Any(kv => s.TryGetValue(kv.Key, out var v) && v.And(kv.Value).Empty)) continue;
            foreach (var (k, v) in t)
            {
                var mine = s.TryGetValue(k, out var m) ? m : IntSet.All;
                if (mine.Within(v)) continue;
                var outside = new Dictionary<string, IntSet>(s) { [k] = mine.And(v.Not()) };
                Left(outside, said, i + 1, into);
                s = new Dictionary<string, IntSet>(s) { [k] = mine.And(v) };
            }
            return;   // (what is left of s is within t: he speaks there)
        }
        into.Add(s);
    }
    static Dictionary<string, IntSet> StoryOnly(Way w) => w.Asked.Where(kv => Story(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);

    static bool Speaks(string n) => n is "MESSAGE" or "MESSAGE_OBJ" or "ADD_MESSAGE" or "ADD_MESSAGE_OBJ" or "ASK_CHOICE" or "ASK_CHOICE_OBJ" or "PCX_MESS_OBJ";
    static int SpeaksFor(Instr i) => Name(i) switch
    {
        "MESSAGE_OBJ" or "ADD_MESSAGE_OBJ" or "ASK_CHOICE_OBJ" => (int)i.A[0],
        "PCX_MESS_OBJ" => (int)i.A[2],
        _ => -1,
    };

    sealed record Finding(int Scene, int Actor, SceneActorModel A, string Who, string Why, int Behaviour, string When, int Steps, string FirstStep, string Helpers, string Retail);

    public static int Run(string[] args)
    {
        if (args.Contains("--entities")) return Census(args[1]);
        if (args.Length < 3) { Console.WriteLine("talksweep <game folder> <race file> [--people file] [--retail folder] [--states folder] [--csv out] [--scene n[,n...]] [--all]"); return 1; }
        string? Option(string n) { var i = Array.IndexOf(args, n); return i > 0 && i + 1 < args.Length ? args[i + 1] : null; }
        string game = args[1], race = args[2];
        var table = Lba2EntityTable.Load(game)!;
        var names = Lba2BodyNames.For(game).Names;
        string Who(int entity, int body)
        {
            var b = table.Entities.FirstOrDefault(e => e.Id == entity)?.Bodies.Where(x => x.Generic == (body & 0xFF)).Select(x => (int?)x.Body).FirstOrDefault();
            return b is { } n ? $"{n} {names.ElementAtOrDefault(n)}" : "-";
        }
        var people = new HashSet<string>((Option("--people") is { } pf ? File.ReadAllText(pf).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            : table.Entities.Where(e => e.Anims.Any(a => a.Generic == 1)).Select(e => $"{e.Id}")));
        bool Person(SceneActorModel a) => !a.IsSprite && a.Entity >= 0 && (people.Contains($"{a.Entity}") || people.Contains($"{a.Entity}:{a.Body & 0xFF}"));
        // (the copies of the next cubes' people, and the people the race file says are elsewhere)
        var copies = new HashSet<(int, int)>();
        var neighbours = Path.Combine(game, "NEIGHBOURS.TXT");
        if (File.Exists(neighbours))
            foreach (var l in File.ReadLines(neighbours))
                if (l.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: >= 2 } p && int.TryParse(p[0], out var ns) && int.TryParse(p[1], out var na)) copies.Add((ns, na));
        var only = Option("--scene")?.Split(',').Select(int.Parse).ToHashSet();
        var store = new SceneStore(SceneGame.Lba2, game);
        var retail = Option("--retail") is { } rf ? new SceneStore(SceneGame.Lba2, rf) : null;
        var states = new List<(string Name, int Island, Dictionary<int, int> Vars)>();
        if (Option("--states") is { } sf)
            foreach (var d in Directory.GetDirectories(sf).OrderBy(d => d))
                if (Path.Combine(d, "end.json") is var j && File.Exists(j))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(j));
                    states.Add((Path.GetFileName(d), doc.RootElement.GetProperty("scene").GetProperty("island").GetInt32(),
                        doc.RootElement.GetProperty("vars").GetProperty("nonzero").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.GetInt32())));
                }
        // (an island's scenes are played from the first step that is on it)
        int FirstOn(int island) => states.FindIndex(s => s.Island == island) is >= 0 and var i ? i : 0;

        var found = new List<Finding>();
        int scenes = 0, actors = 0, answering = 0, cutShort = 0;
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene) || only is not null && !only.Contains(scene)) continue;
            if (scene is >= 194 and <= 221 && only is null) continue;   // (the original's demonstration scenes: no way into them in play)
            var m = store.Load(scene);
            var scripts = m.Actors.Select(a => Script.Of(a.Life)).ToArray();
            var any = false;
            for (var i = 1; i < m.Actors.Count; i++)
            {
                var a = m.Actors[i];
                if (!Person(a) || copies.Contains((scene, i))) continue;
                any = true; actors++;
                // who else speaks for him: a script that gives him a line, or an unseen actor by him with lines of its own
                var helpers = new List<string>();
                for (var h = 0; h < m.Actors.Count; h++)
                {
                    if (h == i || scripts[h] is not { } hs) continue;
                    if (hs.Code.Any(c => SpeaksFor(c) == i)) helpers.Add($"{h}");
                    else if (h > 0 && ((m.Actors[h].Flags & 0x200) != 0 || m.Actors[h].Entity < 0 || m.Actors[h].Body < 0) && !m.Actors[h].IsSprite && hs.Code.Any(c => Speaks(Name(c)))
                        && Math.Abs(m.Actors[h].X - a.X) < 1300 && Math.Abs(m.Actors[h].Z - a.Z) < 1300) helpers.Add($"{h}*");
                }
                var own = scripts[i] is { } mine && mine.Code.Any(c => Speaks(Name(c)));
                var retailToo = "";
                if (retail is not null)
                {
                    retailToo = "added";
                    if (retail.SceneExists(scene))
                    {
                        var r = retail.Load(scene);
                        var j = i < r.Actors.Count && r.Actors[i].Entity == a.Entity ? i : r.Actors.FindIndex(1, x => x.Entity == a.Entity && Math.Abs(x.X - a.X) < 3000 && Math.Abs(x.Z - a.Z) < 3000);
                        if (j < 0) j = r.Actors.FindIndex(1, x => x.Entity == a.Entity);
                        if (j > 0)
                        {
                            var speaks = Script.Of(r.Actors[j].Life)?.Code.Any(c => Speaks(Name(c))) == true;
                            for (var h = 0; h < r.Actors.Count && !speaks; h++) speaks = Script.Of(r.Actors[h].Life)?.Code.Any(c => SpeaksFor(c) == j) == true;
                            retailToo = speaks ? "speaks" : "silent";
                        }
                    }
                }
                void Add(string why, int behaviour, string when, int n, string first) => found.Add(new(scene, i, a, Who(a.Entity, a.Body), why, behaviour, when, n, first, string.Join(" ", helpers), retailToo));
                if (!own) { Add(helpers.Count > 0 ? "helper" : "no-line", -1, "", states.Count, ""); continue; }
                // the behaviours his script can come to
                var s = scripts[i]!;
                var reach = new SortedSet<int> { 0 }; var work = new Stack<int>(); work.Push(0);
                foreach (var hs in scripts)
                    if (hs is not null)
                        foreach (var c in hs.Code.Where(c => Name(c) == "SET_COMPORTEMENT_OBJ" && c.A[0] == i)) if (reach.Add((int)c.A[1])) work.Push((int)c.A[1]);
                while (work.Count > 0)
                {
                    var at = work.Pop();
                    if (!s.At.TryGetValue(at, out var pc)) continue;
                    for (; pc < s.Code.Count && Name(s.Code[pc]) is not ("END" or "END_COMPORTEMENT"); pc++)
                        if (Name(s.Code[pc]) == "SET_COMPORTEMENT" && reach.Add((int)s.Code[pc].A[0])) work.Push((int)s.Code[pc].A[0]);
                }
                var silent = 0;
                foreach (var b in reach.Where(s.At.ContainsKey))
                {
                    var (said, quiet, cut) = Walk(s, b, true, 600);
                    if (cut) cutShort++;
                    var saidSets = said.Select(StoryOnly).ToList();
                    if (saidSets.Any(d => d.Count == 0)) continue;   // (always)
                    // (a behaviour he does not stay in -- every way through it goes on to another -- is no place to press)
                    var (_, idle, _) = Walk(s, b, false, 600);
                    if (b != 0 && said.Count == 0 && idle.Count > 0 && idle.All(w => w.Moved || w.Left)) continue;
                    var left = new List<Dictionary<string, IntSet>>();
                    foreach (var q in quiet.Where(q => !q.Left).Select(StoryOnly).DistinctBy(Text)) Left(q, saidSets, 0, left);
                    foreach (var region in left.DistinctBy(Text).Take(40))
                    {
                        int n = 0; var first = "";
                        for (var k = states.Count > 0 ? FirstOn(m.Island) : 0; k < states.Count; k++)
                        {
                            if (!region.All(kv => !kv.Key.StartsWith("var_game(") || kv.Value.Has(states[k].Vars.GetValueOrDefault(int.Parse(kv.Key[9..^1]))))) continue;
                            if (n++ == 0) first = states[k].Name;
                        }
                        if (states.Count > 0 && n == 0 && !args.Contains("--all")) continue;
                        silent++;
                        Add(helpers.Count > 0 ? "helper" : "branch", s.Number(b), Text(region), n, first);
                    }
                }
                if (silent == 0) answering++;
            }
            if (any) scenes++;
        }
        var rows = new List<string> { "scene,actor,entity,body,who,x,y,z,armour,why,behaviour,when,steps,first_step,helpers,retail" };
        string Q(string t) => t.Contains(',') || t.Contains('"') ? $"\"{t.Replace("\"", "'")}\"" : t;
        foreach (var f in found)
            rows.Add(string.Join(",", f.Scene, f.Actor, f.A.Entity, f.A.Body, Q(f.Who), f.A.X, f.A.Y, f.A.Z, f.A.Armor, f.Why, f.Behaviour, Q(f.When), f.Steps, f.FirstStep, Q(f.Helpers), f.Retail));
        if (Option("--csv") is { } csv) { File.WriteAllLines(csv, rows, new UTF8Encoding(false)); Console.WriteLine($"-> {csv}"); }
        else foreach (var r in rows) Console.WriteLine(r);
        // the lines the engine gives of its own (the race file and the files beside it), for whoever reads the list
        if (File.Exists(race))
        {
            var keys = File.ReadLines(race).Select(l => l.Split('=')[0].Trim()).Where(k => k is "far_actor" or "pit_crew" or "pit_line" or "parade_stop" or "walker" or "opener_hello" or "opener_quiet" or "tired" or "dart_foe" or "led_walk" or "plaque" or "guard" or "rerun" or "win_pull")
                .GroupBy(k => k).Select(g => $"{g.Key} x{g.Count()}");
            Console.WriteLine($"the race file's own speakers and figures: {string.Join(", ", keys)}");
        }
        foreach (var g in found.GroupBy(f => f.Why)) Console.WriteLine($"{g.Key}: {g.Select(f => (f.Scene, f.Actor)).Distinct().Count()} actors ({g.Count()} rows)");
        Console.WriteLine($"{scenes} scenes, {actors} people, {answering} answer in every behaviour; {cutShort} behaviours with too many ways to follow them all");
        return 0;
    }
    static string Text(Dictionary<string, IntSet> r) => string.Join(" & ", r.Where(kv => !kv.Value.Within(IntSet.All) || !IntSet.All.Within(kv.Value)).OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Key.Replace("var_game", "game").Replace("var_cube", "scene")}={kv.Value}"));

    static int Census(string game)
    {
        var table = Lba2EntityTable.Load(game)!;
        var names = Lba2BodyNames.For(game).Names;
        var store = new SceneStore(SceneGame.Lba2, game);
        var by = new SortedDictionary<int, List<(int Scene, int Actor, SceneActorModel A)>>();
        for (var s = 0; s < store.SceneCount; s++)
        {
            if (!store.SceneExists(s)) continue;
            var m = store.Load(s);
            for (var i = 1; i < m.Actors.Count; i++)
            {
                var a = m.Actors[i];
                if (a.IsSprite || a.Entity < 0) continue;
                if (!by.TryGetValue(a.Entity, out var l)) by[a.Entity] = l = new();
                l.Add((s, i, a));
            }
        }
        // worn <entity> <its body> <BODY.HQR> <name> <actors> <scene/actor>...
        foreach (var (e, l) in by)
            foreach (var g in l.GroupBy(x => x.A.Body))
            {
                var ent = table.Entities.FirstOrDefault(x => x.Id == e);
                var body = ent?.Bodies.Where(b => b.Generic == (g.Key & 0xFF)).Select(b => (int?)b.Body).FirstOrDefault() ?? -1;
                Console.WriteLine($"worn\t{e}\t{g.Key}\t{body}\t{names.ElementAtOrDefault(body)}\t{g.Count()}\t{string.Join(" ", g.Select(x => $"{x.Scene}/{x.Actor}"))}");
            }
        foreach (var (e, l) in by)
        {
            var ent = table.Entities.FirstOrDefault(x => x.Id == e);
            var walk = ent?.Anims.Any(x => x.Generic == 1) == true;
            var bodies = ent?.Bodies.Take(4).Select(b => $"{b.Generic}={b.Body}:{names.ElementAtOrDefault(b.Body)}") ?? [];
            Console.WriteLine($"entity {e} {(walk ? "WALKS" : "-")} anims {ent?.Anims.Count} actors {l.Count} scenes {l.Select(x => x.Scene).Distinct().Count()} armour {string.Join("/", l.Select(x => x.A.Armor).Distinct().OrderBy(x => x).Take(6))} bodies {ent?.Bodies.Count}: {string.Join("; ", bodies)}");
        }
        return 0;
    }
}

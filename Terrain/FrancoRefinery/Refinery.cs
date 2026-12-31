using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.LbaScript;
using LBAAssembler.Lba1;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.FrancoRefinery;

// The Francos' refinery laid anew inside (the user, 2026-12-27: "We could then re-design the inside of the gazogem refinery, keeping the same
// original ideas and principles but giving it a refresh. Still with switches and steam that Twinsen has to manipulate, but maybe with some
// fresh ideas as well"; the plan of 2026-12-28, approved the same day). Four halls and two small rooms, each on a grid and a block library
// of its own, laid from the refinery's 1997 blocks and what is modelled between them (RefineryRoom):
//   - scene 140, the Pump Hall: three joints blow across the way, three wheels that each turn two of them, or one (Refinery.Pump.cs);
//   - scene 141, the Boiler House: the steam is in one place at a time -- across the door, or in the lift (Refinery.Boiler.cs);
//   - scene 142, the Cracking Hall: the organ's wave to walk behind, the curtain to shut from upstream (Refinery.Cracking.cs);
//   - scene 143, the Blending and Filling Hall: the belt, its safety jet, the Nose at De La Fontaine's door (Refinery.Blending.cs);
//   - scenes 145 and 146, the mess room and the sample store (Refinery.Rooms.cs).
// The scenes keep their numbers, their doors' places and their floors' heights at the doors, their music and their hum; nothing else of the
// game's: no actor, zone, point or brick of the old rooms but the doors' leaves. The game's own grids stay in LBA_BKG.HQR, unused.
//   - Steam pushes back and takes a point of life now and then, never one of the last (the engine's RACESTEAM.CPP: the race file's
//     steam_zone lines, SteamLines); a jet's zone is on or off (set_hit_zone), and what is seen and what pushes come from the zone alike.
//   - How far he has got is game variable 401 (Plant): 1 to 4 a hall passed, 5 the Nose has rung, 6 De La Fontaine met (his office's). It
//     only goes up. A hall once passed is found solved; within a visit its wheels work and come back as they were on the next.
internal static partial class Refinery
{
    public const int PumpHall = 140, BoilerHouse = 141, CrackingHall = 142, BlendingHall = 143, MessRoom = 145, SampleStore = 146, Office = 386, Outside = 108;
    public static readonly int[] Scenes = { PumpHall, BoilerHouse, CrackingHall, BlendingHall, MessRoom, SampleStore };
    public const int Plant = 401, NoseRang = 5;
    // the island's text file; its interiors' palette (RESS.HQR)
    private const int TextFile = 3 + 8, InteriorPalette = 42;
    // where he turns a wheel from, and talks
    private const int WheelReach = 1000, TalkReach = 1300;

    // the halls' jets, a list to a hall; the race file's lines for them (RaceCarEngineFile)
    private static readonly (int Scene, Func<IEnumerable<SteamJet>> Jets)[] JetsOf = { (PumpHall, PumpJets), (BoilerHouse, BoilerJets), (CrackingHall, CrackingJets), (BlendingHall, BlendingJets) };
    public static string SteamLines => string.Concat(JetsOf.SelectMany(h => h.Jets().SelectMany(j => j.Lines(h.Scene))).Select(l => l + "\n"));

    // what every hall is put together with (Old: a scene's own 1997 cells, for the door frames)
    internal sealed record Works(string Game, SceneStore Store, byte[] Library, Func<RefineryLine, int> Say, Func<int, byte[]> Old, List<string> Log);

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"WARNING: the Francos' refinery's halls left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (Scenes.Any(s => !store.SceneExists(s))) { log.Add("WARNING: the Francos' refinery's halls left out: a scene of 140 to 146 is missing"); return log; }

        // ---- what moves, and who works there; the lines
        var entity = RefineryProps.Entity(gameDirectory);
        log.AddRange(RefineryProps.Log);
        if (entity < 0) { log.Add("WARNING: the Francos' refinery's halls left out: their bodies could not be made"); return log; }
        log.AddRange(RefineryPeople.Install(gameDirectory));
        var first = RaceTrackStory.GroupB.AddLines(gameDirectory, TextFile, RaceTrackStory.RefineryLines, log, "The refinery's halls'");

        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        var raws = Scenes.ToDictionary(s => s, s => bkg.Read(header.Gri + table[s * 2 + 1]));
        var types = Scenes.ToDictionary(s => s, s => table[s * 2]);
        // (the refinery's library: the Pump Hall's own; every room is laid from it)
        var library = bkg.Read(header.Bll + raws[PumpHall][0]);
        // the colours: the library's bricks', and the rest of the interiors' palette's ramps, for brass and copper and glass
        var own = new List<GphImage>();
        for (var b = 1; b <= GridPaint.BlockCount(library); b++)
            foreach (var e in GridPaint.Entries(library, b)) if (e.Brick >= 0 && Brick(e.Brick) is { Length: >= 4 } bytes) own.Add(GphImage.Decode(bytes));
        var ramps = new GphImage(224, 40);
        for (var y = 0; y < 40; y++) for (var x = 0; x < 224; x++) ramps.Set(x, y, (byte)(16 + x));
        own.Add(ramps);
        var colours = new BrickBake.Colours(IslandMapRenderer.LoadPaletteEntry(gameDirectory, InteriorPalette), own);

        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + Scenes.Length > 256) { log.Add("WARNING: the Francos' refinery's halls left out: LBA_BKG.HQR has no room for six more block libraries"); return log; }
        foreach (var _ in Scenes) { bkg.InsertAt(header.Brk, new byte[4]); header.Brk += 1; }
        var before = header.MaxBrk;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }

        // ---- the rooms laid
        var works = new Works(gameDirectory, store, library, l => first + (int)l, s => Lba1GridCodec.Decode(Lba2GridBackend.ToLba1Shape(raws[s])), log);
        var rooms = new[] { Pumps(works), Boilers(works), Cracking(works), Blending(works), Mess(works), Samples(works) };
        var grids = new Dictionary<int, byte[]>();
        var libraries = new Dictionary<int, byte[]>();
        var records = new Dictionary<int, byte[]>();
        foreach (var room in rooms)
        {
            var laid = room.Lay(colours, Brick, AddBrick);
            grids[room.Scene] = Lba2GridBackend.FromLba1Shape(raws[room.Scene], laid.GridShape);
            libraries[room.Scene] = laid.Library;
            if (BuildScene(room, store, log) is not { } record) return log;
            records[room.Scene] = record;
            log.Add($"the refinery's {room.Name} (scene {room.Scene}): {room.Shapes.Count} shapes drawn in {laid.Seconds:0.0} s, {laid.Bricks} bricks of its own, {laid.Shaded} of the library's in shadow, " +
                    $"{laid.Cells} cells of {laid.Kinds} kinds, its grid {laid.GridShape.Length} bytes; {room.Actors.Count + 2} actors, {room.Zones.Count} zones");
        }

        // ---- saved: the grids after the others, the scenes in their slots
        var gridNumbers = new Dictionary<int, int>();
        for (var k = 0; k < Scenes.Length; k++)
        {
            var s = Scenes[k];
            var made = libraries[s];
            bkg.SetStored(header.Bll + firstLibrary + k, made);
            if (header.MaxBll < (uint)made.Length) header.MaxBll = (uint)made.Length;
        }
        for (var k = 0; k < Scenes.Length; k++)
        {
            var s = Scenes[k];
            var gridNumber = header.Grm - header.Gri;
            if (gridNumber > 255) { log.Add("WARNING: the Francos' refinery's halls left out: LBA_BKG.HQR has 256 grids already"); return log; }
            var grid = grids[s];
            grid[0] = (byte)(firstLibrary + k);
            bkg.InsertAt(header.Grm, grid);
            header.Grm += 1; header.Bll += 1; header.Brk += 1;
            if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
            var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, libraries[s], b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
            if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
            if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
            gridNumbers[s] = gridNumber;
        }
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        foreach (var s in Scenes) { table[s * 2] = types[s]; table[s * 2 + 1] = (byte)gridNumbers[s]; }
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        foreach (var s in Scenes)
        {
            scenes.SetStored(s + 1, records[s]);
            if (records[s].Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, records[s].Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"the Francos' refinery: scenes {string.Join(", ", Scenes.Select(s => $"{s} (grid {gridNumbers[s]})"))}, libraries {firstLibrary}-{firstLibrary + Scenes.Length - 1}, " +
                $"{header.MaxBrk - before} bricks drawn ({header.MaxBrk} of {MapBricks.RaceEngineMaxBricks} in the file now)");
        return log;
    }

    // ---- a room's scene: the game's own header (its island, its light, its music and hum), Twinsen and the engine's penguin's slot,
    // everything else new
    private static byte[]? BuildScene(RefineryRoom room, SceneStore store, List<string> log)
    {
        var model = store.Load(room.Scene).Clone();
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = room.Start;
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(room.Start.X, room.Start.Y, room.Start.Z));
        foreach (var p in room.Points) SceneOps.AddTrackPoint(model, p);
        foreach (var z in room.Zones) model.Zones.Add(z);
        var tags = new Dictionary<string, int>();
        foreach (var c in room.Actors)
        {
            c.Actor.Life = new byte[] { 0 }; c.Actor.Track = new byte[] { 0 };
            var index = SceneOps.AddActor(model, c.Actor);
            if (c.Tag is not null) tags[c.Tag] = index;
        }
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"WARNING: the refinery's {room.Name} left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{a:([^}]+)\}", m =>
            tags.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new InvalidDataException($"the refinery's {room.Name}: no actor tagged {m.Groups[1].Value}"));
        var scripts = SceneScripts.Load(SceneSerializer.Write(model), room.Scene);
        scripts.SetText(0, ScriptKind.Life, Fill(room.HeroLife)); scripts.SetText(0, ScriptKind.Track, Fill(room.HeroTrack));
        scripts.SetText(1, ScriptKind.Life, RefineryRoom.Still); scripts.SetText(1, ScriptKind.Track, RefineryRoom.Halt);
        for (var i = 0; i < room.Actors.Count; i++)
        {
            scripts.SetText(i + 2, ScriptKind.Life, Fill(room.Actors[i].Life));
            scripts.SetText(i + 2, ScriptKind.Track, Fill(room.Actors[i].Track));
        }
        var result = scripts.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"WARNING: the refinery's {room.Name} left out: {e}")); return null; }
        return result.Record!;
    }

    // ---- what the halls' scripts have in common
    // (Twinsen's variables of a scene: which wheel he is at)
    private const int AtWheel = 0;
    // Twinsen's script: Action at a wheel or a lever -- he turns to it, turns it, and `Done` happens; `also`: what else he does with Action
    // (after the wheels, none of them near). `Open`: whether it can be turned now
    private static (string Life, string Track) Hands((string Tag, int Reach, string? Open, string Done)[] at, string also = "")
    {
        var pick = new System.Text.StringBuilder();
        for (var k = 0; k < at.Length; k++)
            pick.Append($@"        {(k == 0 ? "" : "else ")}if ({(at[k].Open is { } open ? open + " && " : "")}{at[k].Reach} > distance_message({{a:{at[k].Tag}}}))
        {{
            set_dir(MOVE_FOLLOW, {{a:{at[k].Tag}}});
            set_track_obj({{a:{at[k].Tag}}}, label_10);
            set_track(label_20);
            set_var_cube({AtWheel}, {k + 1});
            set_comportement(comportement_2);
        }}
");
        var done = string.Concat(at.Select((w, k) => $@"            case {k + 1}:
{w.Done}                break;
"));
        return ($@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
{pick}{(also == "" ? "" : "        else\n        {\n" + also + "        }\n")}    }}
}}

void comportement_2()
{{
    if (21 == l_track())
    {{
        switch (var_cube({AtWheel}))
        {{
{done}        }}
        set_var_cube({AtWheel}, 0);
        set_dir(MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
", @"label(20);
anim(0);
wait_nb_dizieme(5);
anim(48);
wait_anim();
anim(0);

label(21);
stop();
");
    }
    // a scene's variable the other way: 1 to 0, 0 to 1
    private static string Flip(params int[] vars) => string.Concat(vars.Select(v => $@"                if (1 == var_cube({v}))
                {{
                    set_var_cube({v}, 0);
                }}
                else
                {{
                    set_var_cube({v}, 1);
                }}
"));
    // a jet's zone after a scene's variable, every time round: a save loaded in the hall, or a hall come back to, is right by itself
    private static string JetFollows(int zone, string on) => $@"    if ({on})
    {{
        set_hit_zone({zone}, 1);
    }}
    else
    {{
        set_hit_zone({zone}, 0);
    }}
";
    // the plant's progress, forward only
    private static string Passed(int hall) => $"if ({hall} > var_game({Plant}))\n        {{\n            set_var_game({Plant}, {hall});\n        }}";

    // a valve wheel (its stand is the room's own): where its middle stands on a floor at height y; it spins on its track's label 10
    private static void WheelAt(RefineryRoom r, Works w, string tag, double x, double y, double z) =>
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Wheel, x, y, z), RefineryRoom.Still, Spin(RefineryProps.Wheel, 781), tag);
    private static string Spin(int body, int sound)
    {
        var turns = string.Concat(Enumerable.Range(1, 20).Select(k => $"body({body + k % RefineryProps.WheelTurns});\nwait_nb_dizieme(1);\n"));
        return $"label(0);\nstop();\n\nlabel(10);\nwait_nb_dizieme(6);\nsample_always({sound});\n{turns}sample_stop({sound});\n\nlabel(11);\nstop();\n";
    }
    // ... its stand: a riser out of the floor (or a rim), a bonnet with its bolts, the yoke under the wheel
    private static void Stand(RefineryRoom r, float x, float y, float z, System.Numerics.Vector3 colour)
    {
        var v = RefineryKit.V(x, y, z);
        r.Add(BuTemple.Tex.Plain(RefineryKit.Iron), BuTemple.PRound.Of(v, 150, 40, 140));
        for (var k = 0; k < 6; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 6 + 0.3f); r.Add(BuTemple.Tex.Plain(RefineryKit.Iron * 1.5f), BuTemple.PBall.Of(v + RefineryKit.V(c * 116, 44, s * 116), 18)); }
        r.Add(RefineryKit.Brushed(colour), BuTemple.PRound.Of(v, 84, 420));
        r.Add(BuTemple.Tex.Plain(RefineryKit.Iron), BuTemple.PRound.Of(v + RefineryKit.V(0, 300, 0), 112, 50));
        r.Add(RefineryKit.Brushed(RefineryKit.Brass), BuTemple.PBall.Of(v + RefineryKit.V(0, 470, -10), RefineryKit.V(110, 96, 110)));
        var up = System.Numerics.Vector3.Normalize(new(0, 0.45f, 0.9f));
        r.Add(BuTemple.Tex.Plain(RefineryKit.Iron), BuTemple.PRound.Along(v + RefineryKit.V(0, 500, -20), v + RefineryKit.V(0, RefineryProps.WheelHigh, 0) - up * 70, 56, 40));
    }

    // the two leaves of a door of the game's (its actors `a` and `b` in the scene as it was), opening for Twinsen as he comes and shutting
    // behind him; found open where he comes in by it. `alongX`: they slide west and east, not south and north
    private static void Leaves(RefineryRoom r, Works w, int a, int b, bool alongX)
    {
        var was = w.Store.Load(r.Scene);
        string one = $"door{a}", two = $"door{b}", up = alongX ? "left" : "down", down = alongX ? "right" : "up";
        string Life(string way) => $@"void comportement_0()
{{
    if (1100 > distance(0))
    {{
        set_door_{way}(768);
        set_track(label_11);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1500 > distance(0))
    {{
        if (10 != l_track() && 11 != l_track())
        {{
            set_track(label_10);
        }}
    }}
    if (2100 < distance(0) && 11 == l_track())
    {{
        set_track(label_20);
    }}
}}
";
        string Track(string way, bool sound) => $"label(0);\nstop();\n\nlabel(10);\n{(sound ? "sample(770);\n" : "")}open_{way}(768);\nwait_door();\n\nlabel(11);\nstop();\n\nlabel(20);\n{(sound ? "sample(770);\n" : "")}close();\nwait_door();\n\nlabel(21);\nstop();\n";
        r.Put(was.Actors[a].Clone(), Life(up), Track(up, true), one);
        r.Put(was.Actors[b].Clone(), Life(down), Track(down, false), two);
    }
    // a way out: the game's own zone's box and landing
    private static void WayOut(RefineryRoom r, int to, int x0, int x1, int y0, int y1, int z0, int z1, params int[] info) => r.Zone(0, to, x0, x1, y0, y1, z0, z1, info);

    // ---- the crawl-holes (the user, 2026-12-31: "there's two small entrances that Twinsen looks like he'd need to crawl to get through and he
    // already has a retail crawl animation, we should use this at these points"). As the game does it in the Citadel's cellars (scenes 17 and
    // 21): a zone at the mouth takes him, he lines up, goes down and crawls in; and he comes in at the other end crawling, till he is clear of
    // it and stands up. (He may be that low only once he is down: lining up he'd walk into the hole with his head in the wall.) The two holes are alike: in a hall its mouth looks south (`m` the row before it, the hole the row north of that), in the
    // small room the way out lies south (the mouth the strip's first row, the way out its third).
    private const int AtHole = 30, CrawlAnim = 51, North = 2048, South = 0, HoleNear = 90, LineUpNear = 160;
    private static readonly (int Scene, int Cell, int Mouth, bool Hall)[] Holes =
        { (BoilerHouse, 34, 48, true), (MessRoom, MessHatch, MessOut - 2, false), (BlendingHall, 33, 50, true), (SampleStore, SampleHatch, SampleOut - 2, false) };

    // (the places at a hole's end: where he lines up, what he crawls in towards -- past the way out, which takes him before he is there --
    // where he is put as he comes in, and where he stands up)
    private static (int X, int LineUp, int Aim, int From, int Clear) HoleSpots((int Scene, int Cell, int Mouth, bool Hall) h) => h.Hall
        ? (h.Cell * 512 + 768, h.Mouth * 512 + 330, (h.Mouth - 3) * 512, (h.Mouth - 1) * 512 + 370, (h.Mouth + 1) * 512 + 230)
        : (h.Cell * 512 + 768, h.Mouth * 512 + 90, (h.Mouth + 5) * 512, (h.Mouth + 2) * 512 - 130, (h.Mouth - 1) * 512 + 100);

    // The race file's lines: the lining up and the standing up walked right up to (RACEMOD.CPP exact_point=)
    public static string HoleLines => string.Concat(Holes.Select(h => HoleSpots(h) is var s ? $"exact_point={h.Scene} {LineUpNear} {s.X} {s.LineUp}\nexact_point={h.Scene} {HoleNear} {s.X} {s.Clear}\n" : ""));

    // A hole's end in the scene of `r`, on the floor of layer `floor`: its way out to `to`, its mouth's zone, and his script's part --
    // `r`'s own HeroLife and HeroTrack, which it goes round: called once they are written, after the scene's other zones (the last one he is
    // in is his)
    private static void CrawlHole(RefineryRoom r, int floor, int to)
    {
        var here = Holes.First(h => h.Scene == r.Scene);
        var there = Holes.First(h => h.Scene == to);
        var s = HoleSpots(here);
        int x = here.Cell * 512, y = floor * 256, wide = 3 * 512;
        // (the way out: in a hall the back half of the hole, in a room the strip's last row; it puts him down in the other end's mouth)
        var out0 = here.Hall ? (here.Mouth - 1) * 512 : (here.Mouth + 2) * 512;
        WayOut(r, to, x, x + wide, y, y + 1024, out0, out0 + (here.Hall ? 256 : 512), there.Cell * 512, (there.Hall ? there.Scene == BoilerHouse ? BoilerFloor : FillGallery : RoomFloor) * 256, there.Mouth * 512 + 110, 0, 0, 0, 0, 1);
        r.Sense(AtHole, x, x + wide, y, y + 1500, here.Mouth * 512, (here.Mouth + 1) * 512 - 1);
        int lineUp = r.Point(s.X, y, s.LineUp), aim = r.Point(s.X, y, s.Aim), from = r.Point(s.X, y, s.From), clear = r.Point(s.X, y, s.Clear);
        int into = here.Hall ? North : South, outOf = here.Hall ? South : North;

        // (his script as it was: from its second part on when its first only leads there, else all of it, as the second)
        var life = r.HeroLife.Replace("\r\n", "\n");
        const string first = "void comportement_0()\n{\n", lead = first + "    set_comportement(comportement_1);\n}\n\n";
        var own = life.StartsWith(lead, StringComparison.Ordinal) ? life[lead.Length..]
            : life.StartsWith(first, StringComparison.Ordinal) && !life.Contains("comportement_1") ? "void comportement_1()\n{\n" + life[first.Length..]
            : throw new InvalidDataException($"the refinery's {r.Name}: his script isn't one the crawl-hole goes with");
        const string second = "void comportement_1()\n{\n";
        if (!own.StartsWith(second, StringComparison.Ordinal)) throw new InvalidDataException($"the refinery's {r.Name}: his script's second part isn't first");
        var crawls = Enumerable.Range(2, 20).First(k => !own.Contains($"void comportement_{k}()"));
        r.HeroLife = $@"void comportement_0()
{{
    if ({AtHole} == zone_obj(0))
    {{
        set_dir(NO_MOVE);
        anim_set({CrawlAnim});
        set_frame(1);
        beta({outOf});
        brick_col(2);
        pos_point({from});
        set_track(label_45);
        set_comportement(comportement_{crawls});
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({AtHole} == zone_obj(0))
    {{
        set_dir(NO_MOVE);
        set_track(label_40);
        set_comportement(comportement_{crawls});
    }}
".Replace("\r\n", "\n") + own[second.Length..].TrimEnd('\n') + $@"

void comportement_{crawls}()
{{
    if (41 == l_track())
    {{
        brick_col(2);
    }}
    if (47 == l_track())
    {{
        brick_col(1);
        set_dir(MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
".Replace("\r\n", "\n");
        // (lining up he turns some eight times as sharply as he does by himself: his own turning circle is wider than the mouth, and coming at it
        // from the side he walked round and round the point for good)
        // (in: up to the hole, down, and on till the way out takes him -- out again should it not; in from the other end: out, and up)
        r.HeroTrack = r.HeroTrack.Replace("\r\n", "\n").TrimEnd('\n') + $@"

label(40);
speed(320);
anim(1);
goto_point({lineUp});
anim(0);
speed(40);
angle({into});

label(41);
anim({CrawlAnim});
goto_point({aim});

label(45);
anim({CrawlAnim});
goto_point({clear});

label(46);
anim(0);
wait_nb_dizieme(3);

label(47);
stop();
".Replace("\r\n", "\n");
    }

    // somebody who works there: a word on Action, whatever the plant's state
    private static void Somebody(RefineryRoom r, string tag, (int Entity, int Body) who, double x, double y, double z, int beta, string words, int anim = 0, string? track = null, string around = "")
    {
        var a = SceneOps.BlankActor(SceneGame.Lba2, (int)x, (int)y, (int)z, who.Entity);
        // (solid, with a shadow, on the ground: the farm's people's flags, 2026-12-12)
        a.Body = who.Body > 127 ? (sbyte)who.Body : who.Body; a.Anim = anim; a.Beta = beta; a.Flags = 0x0803;
        a.Armor = 51; a.LifePoints = -1; a.Move = 0; a.SRot = 40; a.CoulObj = RaceTrackStory.DefaultVoice;
        r.Put(a, $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
{words}        }}
    }}
{around}}}
", track, tag);
    }
    private static string Say(Works w, RefineryLine l, int deep = 3) => $"{new string(' ', deep * 4)}message({w.Say(l)});\n";
    // one after another each time he is asked, the last again and again: `heard` the scene's variable that counts
    private static string InTurn(Works w, int heard, int deep, params RefineryLine[] lines)
    {
        var pad = new string(' ', deep * 4);
        if (lines.Length == 1) return Say(w, lines[0], deep);
        return $"{pad}if (0 == var_cube({heard}))\n{pad}{{\n{Say(w, lines[0], deep + 1)}{pad}    set_var_cube({heard}, 1);\n{pad}}}\n{pad}else\n{pad}{{\n{Say(w, lines[1], deep + 1)}{(lines.Length > 2 ? $"{pad}    set_var_cube({heard}, 0);\n" : "")}{pad}}}\n";
    }
    private static string Either(string when, string then, string otherwise, int deep = 3)
    {
        var pad = new string(' ', deep * 4);
        return $"{pad}if ({when})\n{pad}{{\n{then}{pad}}}\n{pad}else\n{pad}{{\n{otherwise}{pad}}}\n";
    }
    // a camera's zone: while he is in it the view stands on cell (cx, cy, cz)
    private static void View(RefineryRoom r, int number, double x0, double x1, double y0, double y1, double z0, double z1, int cx, int cy, int cz) =>
        r.Zone(1, number, x0 * 512, x1 * 512 - 1, y0 * 256, y1 * 256 - 1, z0 * 512, z1 * 512 - 1, cx, cy, cz, 0, 0, 0, 0, 1);
}

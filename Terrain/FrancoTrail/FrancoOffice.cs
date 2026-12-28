using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.BuTemple;
using LBAAssembler.Terrain.Citadel;
using static LBAAssembler.Terrain.BuTemple.Kit;

namespace LBAAssembler.Terrain.FrancoTrail;

// De La Fontaine's office at the top of the refinery (the user, 2026-12-27: "Perhaps we relocate De La Fontaine into an office in the gazogem
// refinery, this will be a new room we'll have to model"; the plan of 2026-12-28, approved the same day): scene 386, a room of its own on a
// grid and a block library of its own, every brick of it modelled and drawn (FrancoOffice.Room.cs, FrancoOffice.Things.cs). Its one door leads
// back to the blending deck of the hall under it (scene 143), whose door here opens once the Nose there has rung (game variable 401 at 5).
//   - The first time: he stands at the round window with his back to the room. Twinsen comes in, the bars come down, Twinsen walks up the
//     carpet to the desk as he turns round and comes to stand behind it; the can on the desk between them, what each says, and the race is open
//     (Q_FUEL 6, 401 at 6: the staff door opens from outside from then on).
//   - Later he stands behind his desk and answers Action: the flag is down; the race won and told of, where the tanker's tail lights went.
internal static partial class FrancoOffice
{
    public const int Scene = 386, Hall = 143;
    // the scene its header (its light, its music: the village's houses') is copied from, and him with it: his brother's room, his body
    private const int HouseScene = 175, BossActor = 2, InteriorPalette = 42;
    // where he comes in (the hall's door's Info: AGREED.md), and where he comes out on the blending deck
    public const int ArriveX = 16384, ArriveZ = 19200;
    private static readonly (int X, int Y, int Z) Deck = (28160, 3328, 18400);
    // the way to the desk the first time; how far off he answers (the desk is between them); his place at the window, and at the desk
    private const int CarpetZone = 1, Reach = 1700, WindowZ = 13420, DeskZ = 14980, BeforeDesk = 16420;
    // (a goto ends 500 short of its point)
    private const int Short = 500;
    private const int CanOut = 1, Waited = 2, WaitedTens = 3;   // (the scene's own variables)

    // what is said, by its text's number: the can on the desk and whose blend it is, Twinsen's question, the race for the answer, why he has
    // not left the room, the flag; after the race
    public sealed record Lines(int Can, int Asks, int Race, int Room, int Flag, int After);
    // the story's game variables: how far through the plant (and what it is once he is met), the race's (open, told)
    public sealed record Marks(int Plant, int PlantMet, int Fuel, int FuelOpen, int FuelTold);

    public static List<string> Install(string gameDirectory, Lines say, Marks marks)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, say, marks, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"WARNING: De La Fontaine's office left out: {e.Message}");
            return log;
        }
    }

    // The room's colours: every ramp of the interiors' palette
    private static BrickBake.Colours Palette(string gameDirectory)
    {
        var ramps = new GphImage(224, 40);
        for (var y = 0; y < 40; y++) for (var x = 0; x < 224; x++) ramps.Set(x, y, (byte)(16 + x));
        return new BrickBake.Colours(IslandMapRenderer.LoadPaletteEntry(gameDirectory, InteriorPalette), new List<GphImage> { ramps });
    }

    // The room's bricks as they are drawn, by cell (ScriptRoundTrip officepreview)
    internal static Dictionary<(int X, int Y, int Z), GphImage> Drawn(string gameDirectory, out BuRoom room)
    {
        room = Room();
        var bake = new BrickBake(Palette(gameDirectory), new System.Numerics.Vector3(-1e6f)) { SkyPart = room.SkyPart, KeyPart = room.KeyPart };
        bake.Lamps.AddRange(room.Lamps);
        foreach (var s in room.Shapes) bake.Add(s);
        bake.Ready();
        return bake.Bricks(0, 0, 0, BuRoom.Size - 1, BuRoom.Height - 1, BuRoom.Size - 1);
    }

    private static List<string> Build(string gameDirectory, Lines say, Marks marks, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(HouseScene)) { log.Add($"WARNING: De La Fontaine's office left out: no scene {HouseScene}"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"WARNING: De La Fontaine's office left out: scene {Scene} is already another part of the build's"); return log; }
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var gridNumber = header.Grm - header.Gri;
        var libraryNumber = header.Brk - header.Bll;
        if (gridNumber > 255 || libraryNumber > 255) { log.Add("WARNING: De La Fontaine's office left out: LBA_BKG.HQR has 256 grids or block libraries already"); return log; }
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var like = bkg.Read(header.Gri + table[HouseScene * 2 + 1]);
        var type = table[HouseScene * 2];

        // ---- the room laid: its bricks after the others, its library, its grid
        bkg.InsertAt(header.Brk, new byte[4]); header.Brk += 1;
        var before = header.MaxBrk;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        var room = Room();
        var laid = room.Lay(Palette(gameDirectory), FloorSound, AddBrick);
        bkg.SetStored(header.Bll + libraryNumber, laid.Library);
        if (header.MaxBll < (uint)laid.Library.Length) header.MaxBll = (uint)laid.Library.Length;
        var grid = Lba2GridBackend.FromLba1Shape(like, laid.GridShape);
        grid[0] = (byte)libraryNumber;
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, laid.Library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);

        // ---- the scene
        var props = YardProps.Install(gameDirectory);
        log.Add(props.Log);
        if (BuildScene(store, props.Entity, say, marks, log) is not { } record) return log;
        while (scenes.Count <= Scene + 1) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(Scene + 1, record);
        if (record.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"De La Fontaine's office: scene {Scene} (grid {gridNumber}, library {libraryNumber}), {room.Shapes.Count} shapes and {room.Lamps.Count} lamps drawn into {laid.Cells} cells in {laid.Seconds:0.0} s, " +
                $"{header.MaxBrk - before} bricks of its own ({header.MaxBrk} of {MapBricks.RaceEngineMaxBricks} in the file now), {laid.Kinds} kinds of cell, its grid {grid.Length} bytes");
        return log;
    }
    // (wood under a foot)
    private const int FloorSound = 1;

    private static byte[]? BuildScene(SceneStore store, int props, Lines say, Marks marks, List<string> log)
    {
        var house = store.Load(HouseScene);
        var model = house.Clone();
        var boss = house.Actors.Count > BossActor ? house.Actors[BossActor].Clone() : throw new InvalidDataException($"scene {HouseScene} has no actor {BossActor}");
        model.Island = RaceTrackIsland.Knartas.IslandByte;
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (ArriveX, FloorY, ArriveZ, 2048);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(0, FloorY, 0));   // (point 0 unused: a goto to it never arrives)
        SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(ArriveX, FloorY, ArriveZ));   // (actor 1 is the engine's penguin's)

        // ---- the door out, onto the blending deck
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Hall, X0 = DoorX0 * 512, X1 = (DoorX1 + 1) * 512 - 1, Z0 = 19712, Z1 = 19967, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { Deck.X, Deck.Y - 100, Deck.Z, 0, 0, 0, 0, 1 },
        });
        // (a few steps in from it, on the carpet: he has been noticed)
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = CarpetZone, X0 = X0 * 512, X1 = (X1 + 1) * 512 - 1, Z0 = Z0 * 512, Z1 = (int)C(36.9f), Y0 = FloorY - 100, Y1 = FloorY + 1500, Info = new int[8] });

        int Point(int x, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, FloorY, z));
        const int middle = (int)WindowX;
        // (Twinsen: onto the carpet's middle first, clear of the chairs, then up it to the desk)
        int onCarpet = Point(middle, (int)C(34.9f) - Short), toDesk = Point(middle, BeforeDesk - Short), before = Point(middle, BeforeDesk);
        int toHisDesk = Point(middle, DeskZ + Short), atDesk = Point(middle, DeskZ);

        // ---- the can, on the blotter while they talk of it
        var can = -1;
        if (props >= 0)
        {
            var c = CitadelProps.Actor(YardProps.Can, (int)BlotterX, (int)DeskTop, (int)C(30.5f), 400);
            c.Entity = props; c.Flags |= RaceTrackScenes.InvisibleFlag;
            c.Life = new byte[] { 0 }; c.Track = new byte[] { 0 };
            can = SceneOps.AddActor(model, c);
        }

        // ---- him
        (boss.X, boss.Y, boss.Z, boss.Beta) = (middle, FloorY, WindowZ, 2048);
        boss.Life = new byte[] { 0 }; boss.Track = new byte[] { 0 };
        var he = SceneOps.AddActor(model, boss);

        var scripts = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        scripts.SetText(0, ScriptKind.Life, BuRoom.Still);
        scripts.SetText(0, ScriptKind.Track, $@"label(0);
stop();

label(10);
anim(1);
goto_point({onCarpet});
goto_point({toDesk});
anim(0);
angle(2048);

label(11);
stop();

label(12);
pos_point({before});
beta(2048);
anim(0);

label(13);
stop();
");
        scripts.SetText(1, ScriptKind.Life, BuRoom.Still); scripts.SetText(1, ScriptKind.Track, BuRoom.Stop);
        if (can >= 0)
        {
            scripts.SetText(can, ScriptKind.Life, $@"void comportement_0()
{{
    if (1 == var_cube({CanOut}))
    {{
        invisible(0);
    }}
    else
    {{
        invisible(1);
    }}
}}
");
            scripts.SetText(can, ScriptKind.Track, BuRoom.Stop);
        }
        // (the can stands there before he speaks: while somebody speaks no other script runs)
        // (a walk that has not got there in some seconds -- something in his way -- is put there)
        scripts.SetText(he, ScriptKind.Life, $@"void comportement_0()
{{
    if ({marks.PlantMet} > var_game({marks.Plant}))
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_track(label_20);
        set_comportement(comportement_4);
    }}
}}

void comportement_1()
{{
    if ({CarpetZone} == zone_obj(0))
    {{
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        set_track_obj(0, label_10);
        set_track(label_10);
        set_var_cube({Waited}, 0);
        set_var_cube({WaitedTens}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (11 == l_track_obj(0) || 13 == l_track_obj(0))
    {{
        if (11 == l_track())
        {{
            set_var_cube({CanOut}, 1);
            set_track(label_12);
            set_comportement(comportement_3);
        }}
    }}
    else
    {{
        add_var_cube({Waited}, 1);
        if (10 < var_cube({Waited}))
        {{
            set_var_cube({Waited}, 0);
            add_var_cube({WaitedTens}, 1);
        }}
        if (45 == var_cube({WaitedTens}))
        {{
            set_track_obj(0, label_12);
        }}
    }}
}}

void comportement_3()
{{
    if (13 == l_track())
    {{
        message({say.Can});
        message_obj(0, {say.Asks});
        message({say.Race});
        message({say.Room});
        message({say.Flag});
        set_var_cube({CanOut}, 0);
        set_var_game({marks.Plant}, {marks.PlantMet});
        if ({marks.FuelOpen} > var_game({marks.Fuel}))
        {{
            set_var_game({marks.Fuel}, {marks.FuelOpen});
        }}
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    swif (1 == action())
    {{
        if ({Reach} > distance(0))
        {{
            if ({marks.FuelTold} <= var_game({marks.Fuel}))
            {{
                message({say.After});
            }}
            else
            {{
                message({say.Flag});
            }}
        }}
    }}
}}
");
        scripts.SetText(he, ScriptKind.Track, $@"label(0);
stop();

label(1);
anim(0);
beta(2048);
stop();

label(10);
wait_nb_dizieme(6);
angle(0);
wait_nb_dizieme(5);
anim(1);
goto_point({toHisDesk});
anim(0);
angle(0);

label(11);
stop();

label(12);
wait_nb_dizieme(8);

label(13);
stop();

label(20);
pos_point({atDesk});
beta(0);
anim(0);

label(21);
stop();
");
        var result = scripts.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"WARNING: De La Fontaine's office left out: {e}")); return null; }
        log.Add($"De La Fontaine's office: {model.Actors.Count} actors, {model.Zones.Count} zones, its door out to scene {Hall}");
        return result.Record!;
    }
}

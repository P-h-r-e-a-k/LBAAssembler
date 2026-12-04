using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Island CX's secret arcade (the user, 2026-12-03: "a secret area in Island CX, probably underground with elevator access", its games
// LBA-inspired and Dbug's Encounter HD; 12-03 23:18, "Build the room, we'll worry about the exact spot later, as it'll be via an elevator
// it doesn't matter unlike with an entry door"). Scene Scene, a copy of one of CX's own underground halls (scene 179: its main hall a
// floor of 10 by 16 cells and an arm of 8 by 8, a raised platform with stairs and rails, two side chambers) on a grid of its own:
//   - the lift: in the hall's back wall, the doorway into the north chamber (cells x 40-41, z 22-23) is the lift's car -- its doors on
//     the hall's side (ArcadeProps.LiftShut / LiftOpen), its back wall at the doorway's far end (CarBack), the wall's cap laid over the
//     doorway for its lintel (the game left it open to the ceiling); Twinsen comes in standing in the car: the doors open, he walks out
//     into the hall, they shut (the lift's life: Arrival). Action before them: they open, he walks in and turns, they shut, and up
//     (the zone in the car switched on: for now to Island CX's outside, scene 110, where the hall's own way out led -- the CX end of the
//     lift is the user's to place: LiftTo);
//   - the hall's own ways out shut: its east doorway to the outside (cells x 44, z 35-36) the invisible wall the game puts over a wall's
//     top, its two doors west (to scene 178) the game's own door sprites, left shut (their scripts gone);
//   - its people, the scene's story, gone: Twinsen alone with the cabinets;
//   - the cabinets: for now Encounter HD's (ArcadeProps.EncounterCabinet, its marquee's lettering stacked on it), by the lift, facing the
//     hall -- Action before it plays the game full screen (game variable 344, ArcadeGame: ARCADE.CPP Arcade_Frame).
// The redress (A2): the hall's clutter gone (CX's cable reels and the crate by the back wall), its floor carpeted (ArcadeCarpet: bricks of
// the room's own, in a copy of CX's library); the hint trail (A3) comes after.
internal static class ArcadeRoom
{
    public const int Scene = 401, Source = 179, CxIsland = 9;
    private const int Size = 64, Height = 25;
    // the hall's floor (layer 4: its top 1280)
    public const int FloorY = 1280;
    // the lift: the doorway's middle along the wall, the wall's face on the hall's side, the car's far end
    public const int LiftX = 41 * 512, LiftFace = 24 * 512, CarEnd = 22 * 512;
    // (where Twinsen stands in the car, facing the doors; where he walks to out of it; the point he walks into the car towards -- a
    // track's goto_point is done 500 short of its point (GERETRAK.CPP), so the car's far end: he stops in the car's middle)
    public const int CarStandZ = LiftFace - 420, OutZ = LiftFace + 1100, CarWalkZ = CarEnd + 250;
    // the lift's other end: Island CX's outside (scene 110), before the hall's own door there (its zone into scene 179: x 15872-16896,
    // z 14336-14848, its outside north of it), facing away from it -- a stand-in until the user places the lift's top
    public static readonly (int Scene, int X, int Y, int Z) LiftTo = (110, 16384, 2880, 14035);
    // (the zone puts him at its info's point plus where he stands in it from its corner, turned with him: two quarter turns, so he
    // faces north as he came out of the car facing south -- the info's point is the place plus his place in the car, which turned
    // half round comes off it. He stops in the car 500 short of CarWalkZ: GERETRAK.CPP goto_point.)
    private const int LiftTurns = 2;
    // Encounter's cabinet: left of the lift (west: on the right of it the cabinet stood between the camera and the doors), its back to the
    // wall, clear of the cable reel by the wall (cells x 36-37)
    public const int CabinetX = 39 * 512, CabinetZ = LiftFace - (int)ArcadeProps.CabBack;
    // the neon sign: high on the back wall left of the cabinet, over the wall's stretch the arcade's own games' cabinets will stand along
    // (x 34-38); the change machine: right of the lift, past its call button, its side to the east wall
    public const int SignX = 18500, ChangeX = 22210;
    // (the cabinet's Action: how near Twinsen stands)
    private const int CabinetReach = 1000, LiftReach = 1300;
    // the game variable a cabinet sets to its game (ARCADE.H ARCADE_VAR; 1 Encounter)
    public const int ArcadeGame = 344, Encounter = 1;
    // (the lift's zones: the car, scenario zone ArrivalZone; the way up, its switch)
    private const int ArrivalZone = 1, LiftSwitch = 1;
    // (the hero's track labels: into the car, in it, out of it, out)
    private const int ToCar = 60, InCar = 61, FromCar = 62, OutOfCar = 63;
    // (the game's: the doors' sprites kept shut -- scene 179's actors 8 and 15, the doors west; the cap over the walls (block 69,
    // 2 by 2) and the invisible column above the east wall (block 177))
    private static readonly int[] KeptDoors = { 8, 15 };
    private const int CapBlock = 69, CapLayer = 13, EastWallTop = 177;
    // (the hall's clutter, gone: CX's cable reels (block 137, at cells x 36-37 z 24-25 and x 34-35 z 27-28) and the crate (156, x 34-35
    // z 25-26), standing on the floor by the back wall; the floor's layer)
    private static readonly int[] Clutter = { 137, 156 };
    private const int FloorLayer = 4;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Source)) { log.Add($"The arcade left out: no Island CX hall (scene {Source})"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The arcade left out: scene {Scene} is already another part of the build's"); return log; }
        var entity = ArcadeProps.Entity(gameDirectory);
        if (entity < 0) { log.Add("The arcade left out: no props' entity for its lift and cabinets"); return log; }

        // ---- the grid: the hall's, the lift's lintel laid over its doorway, the east way out walled
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var cells = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        if (cells[At(39, CapLayer, 22)] != CapBlock || cells[At(42, CapLayer, 22)] != CapBlock || cells[At(40, CapLayer, 22)] != 0 || cells[At(44, 17, 35)] != EastWallTop)
        { log.Add("The arcade left out: Island CX's hall's grid isn't the game's (its back wall's cap or its east wall moved)"); return log; }
        var room = (byte[])cells.Clone();
        // the lintel: the cap's four cells (its positions 0-3, x then z) over the doorway
        for (var dz = 0; dz < 2; dz++)
            for (var dx = 0; dx < 2; dx++) { room[At(40 + dx, CapLayer, 22 + dz)] = CapBlock; room[At(40 + dx, CapLayer, 22 + dz) + 1] = (byte)(dx + 2 * dz); }
        // the east way out bricked up: the wall's own columns beside it (x 44-45, z 32-33: the same pattern, two cells on) laid in the
        // doorway between its pillars -- it looked out on nothing; then the invisible wall in what's left of it, up to the column over it
        foreach (var (to, from) in new[] { (35, 33), (36, 32) })
            for (var x = 44; x <= 45; x++)
                for (var y = FloorLayer + 1; y < Height; y++)
                {
                    room[At(x, y, to)] = cells[At(x, y, from)];
                    room[At(x, y, to) + 1] = cells[At(x, y, from) + 1];
                }
        for (var z = 35; z <= 36; z++)
            for (var y = 5; y < 17; y++)
                if (room[At(44, y, z)] == 0) { room[At(44, y, z)] = 0; room[At(44, y, z) + 1] = 1; }
        // the clutter by the back wall gone, the floor under it bare
        var cleared = 0;
        for (var z = 23; z <= 29; z++)
            for (var x = 33; x <= 38; x++)
                for (var y = FloorLayer + 1; y < Height; y++)
                    if (Clutter.Contains(room[At(x, y, z)])) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 0; cleared++; }
        // the carpet: a library of the room's own (CX's, the carpet's blocks after its own), its bricks after the game's
        var libraryNumber = header.Brk - header.Bll;
        if (libraryNumber > 255) { log.Add("The arcade left out: LBA_BKG.HQR has 256 block libraries already"); return log; }
        var library = bkg.Read(header.Bll + raw[0]);
        bkg.InsertAt(header.Brk, library);
        header.Brk += 1;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        library = ArcadeCarpet.Lay(library, Brick, AddBrick, room, At, FloorLayer, out var carpeted);
        bkg.SetStored(header.Bll + libraryNumber, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != cells[At(x, y, z)] || room[At(x, y, z) + 1] != cells[At(x, y, z) + 1])
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = (byte)libraryNumber;
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The arcade left out: LBA_BKG.HQR has 256 grids already"); return log; }

        // ---- the scene: the hall's header (its light, its music), Twinsen alone in it but for the shut doors west
        var model = store.Load(Source).Clone();
        model.Island = CxIsland;
        var doors = KeptDoors.Select(i => model.Actors[i].Clone()).ToList();
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop -- reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(LiftX, FloorY, OutZ))] = (Still, Stop);
        foreach (var d in doors) { d.Life = new byte[] { 0 }; d.Track = new byte[] { 0 }; texts[SceneOps.AddActor(model, d)] = (Still, Stop); }
        // Twinsen: in the lift's car, facing its doors
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (LiftX, FloorY, CarStandZ, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, OutZ));   // (point 0 unused: a goto to it never arrives)
        var outPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, OutZ));
        var carPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, CarWalkZ));
        // the car: Twinsen in it as the scene starts is arriving (ArrivalZone); the way up, off till the doors have shut on him
        int carX0 = LiftX - 500, carX1 = LiftX + 499, carZ0 = CarEnd + 100, carZ1 = LiftFace - 1;
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = ArrivalZone, X0 = carX0, X1 = carX1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = carZ0, Z1 = carZ1, Info = new int[8] });
        model.Zones.Add(new SceneZoneModel
        {
            // (to past the doors' line: wherever in the car he stopped, with the doors shut on him)
            Type = 0, Num = LiftTo.Scene, X0 = carX0, X1 = carX1, Y0 = FloorY, Y1 = FloorY + 1800, Z0 = carZ0, Z1 = LiftFace + 100,
            Info = new[] { LiftTo.X + (LiftX - carX0), LiftTo.Y, LiftTo.Z + (CarWalkZ + 500 - carZ0), LiftTurns, LiftSwitch, 0, 0, 0 },
        });
        // the props: the lift's doors, the car's back wall, Encounter's cabinet and its marquee's letters
        int Prop(int generic, int x, int z, int move = 0)
        {
            var a = Citadel.CitadelProps.Actor(generic, x, FloorY, z);
            a.Entity = entity; a.Move = move; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            return SceneOps.AddActor(model, a);
        }
        var lift = Prop(ArcadeProps.LiftShut, LiftX, LiftFace, move: 3);
        texts[Prop(ArcadeProps.CarBack, LiftX, CarEnd)] = (Still, Stop);
        var cabinet = Prop(ArcadeProps.EncounterCabinet, CabinetX, CabinetZ);
        texts[Prop(ArcadeProps.EncounterMarquee, CabinetX, CabinetZ)] = (Still, Stop);
        texts[Prop(ArcadeProps.NeonSign, SignX, LiftFace)] = (Still, Stop);
        texts[Prop(ArcadeProps.ChangeMachine, ChangeX, LiftFace)] = (Still, Stop);

        // ---- the scripts
        var heroTrack = $"label(0);\nstop();\n\n" +
                        $"label({ToCar});\nanim(1);\ngoto_point({outPoint});\ngoto_point({carPoint});\nanim(0);\nbeta(0);\n\nlabel({InCar});\nstop();\n\n" +
                        $"label({FromCar});\nanim(1);\ngoto_point({outPoint});\nanim(0);\n\nlabel({OutOfCar});\nstop();\n";
        texts[0] = (Still, heroTrack);
        texts[lift] = ($@"void comportement_0()
{{
    if ({ArrivalZone} == zone_obj(0))
    {{
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        body({ArcadeProps.LiftOpen});
        set_track_obj(0, label_{FromCar});
        set_track(label_20);
        set_comportement(comportement_4);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({LiftReach} > distance(0))
        {{
            cinema_mode(1);
            set_dir_obj(0, NO_MOVE);
            body({ArcadeProps.LiftOpen});
            set_track_obj(0, label_{ToCar});
            set_comportement(comportement_2);
        }}
    }}
}}

void comportement_2()
{{
    if ({InCar} == l_track_obj(0))
    {{
        body({ArcadeProps.LiftShut});
        set_track(label_30);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if (31 == l_track())
    {{
        set_change_cube({LiftSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_4()
{{
    if (21 == l_track() && {OutOfCar} == l_track_obj(0))
    {{
        body({ArcadeProps.LiftShut});
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}

void comportement_5()
{{
}}
", "label(0);\nstop();\n\nlabel(20);\nwait_nb_dizieme(20);\n\nlabel(21);\nstop();\n\nlabel(30);\nwait_nb_dizieme(15);\n\nlabel(31);\nstop();\n");
        texts[cabinet] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({CabinetReach} > distance(0))
        {{
            set_var_game({ArcadeGame}, {Encounter});
        }}
    }}
}}
", Stop);
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The arcade left out: {e}")); return log; }

        // ---- saved: the grid after the others, the scene in its slot
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        // (the engine's buffers for one scene's bricks: the carpet's own bricks more than the hall had)
        var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        var entry = Scene + 1;
        while (scenes.Count <= entry) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(entry, result.Record!);
        if (result.Record!.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, result.Record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Island CX's arcade: scene {Scene} (grid {gridNumber}, Island CX's hall {Source}'s with the lift's lintel and its east way out walled, " +
                $"{cleared} cells of clutter gone, {carpeted} cells carpeted in library {libraryNumber}: {edits.Count} cells), " +
                $"the lift in the back wall's doorway (x {LiftX}, its car to z {CarEnd}; up to scene {LiftTo.Scene} for now), Encounter HD's cabinet (entity {entity}), {model.Actors.Count} actors");
        return log;
    }
}

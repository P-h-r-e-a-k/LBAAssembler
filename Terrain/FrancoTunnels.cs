using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Citadel;

namespace LBAAssembler.Terrain;

// The Francos' tunnels (the user, 2026-11-12: "Our race track on Franco's island cuts through some buildings so they're not accessible, let's
// build some underground tunnels that join them up so their new entrance will either be tunnel entrance or elevators into and out of the
// tunnels with a couple of elevators in the connecting tunnels to reach the surface again"). The road runs over (and through) four of the
// island's doors -- the refinery's two (scenes 140 and 143) and two village huts (171 and 172) -- so each of those doors is now at the end of
// a tunnel, in one scene (394) of the prison's dark stonework: a long tunnel along its middle, a door at each end (the refinery's two) and at
// the north end of two branches (the huts), and four branches south each ending in an elevator up to a hatch on the island's ground,
// clear of the road (RaceTrackStory.FrancoTunnels.cs picks the spots, and moves the buildings' own way out to come out here).
//   - an elevator: a plate in the floor near the end of a branch; Action on it takes it up, and into the scene of its lift on the ground,
//     onto that lift's plate; that one is on a shaft the build cut in the island's ground (RaceTrackIsland.Knartas' LiftShafts): Action
//     on it takes it down the shaft, and into the tunnels, onto this plate. (Since 2026-12-14 both the harbour quay's lift's way -- the
//     user: "I've noticed a few elevator platforms that are like the wrong ones we originally had modelled on Citadel Island by the
//     quay, they need replacing with proper elevators built in the same way": till then four steel plates two by two on the tunnels'
//     floor, gliding down from over it as Twinsen came, and on the ground a hatch's sprite with a door at its feet.)
// (2026-11-16, redone -- the user: "We also need to do a total redesign of the tunnels on the island of the francos. The tunnels should match
// the building locations for the franco village", and 'Let's use "118: Wannies Island, the city (room #69)" as our inspiration': the mine
// under the Wannies' city, its rock arches, dirt floor, cliffs and fences.) The tunnels laid out as the village lies over them -- the built
// island is the game's twice over (its cubes and places doubled: x' = 2x - 229,376 both ways), and the tunnels' cells are its places at
// a fifth of a cell each, give or take a few cells -- in scene 118's own stonework (its block library), copied stretch by stretch:
//   - north-south tunnels: its north arm's cross-section (x 21-27: the rock wall west, a ledge, four cells of floor, the cliff and its fence
//     east), its rows five at a time; east-west tunnels: its east arm's (z 25-29: the rock wall north, three cells of floor, the cliff and
//     its fence south), its columns three at a time; a tunnel's dead end the other way's wall or edge; where two meet, floor;
//   - the refinery's tunnel north-south, its lower door (140) at its north end and a stub east to its upper door (143); a long tunnel west
//     from its foot to the huts' tunnel, south, a stub west to the west hut (171) and one east to the north hut (172);
//   - the four elevators, on the tunnels' floor near the building whose hatch they go up to: the west hut's at the huts' tunnel's south
//     end, the north hut's halfway up it, the refinery's two up and down its tunnel.
internal static partial class FrancoTunnels
{
    public const int Scene = 394, Prison = 84, Mine = 118;
    private const int FloorLayer = 6, Size = 64, Height = 25;
    public const int FloorY = (FloorLayer + 1) * 256;
    // the lifts: in the tunnels a plate each, the quay's sewer lift's grating (CitadelProps.QuayLift, a cell's width each way), flush with
    // the floor -- the floor under it the grid's invisible solid cells (FrancoTunnels.Grid: nothing drawn, nothing to fall through), its
    // top Proud over the floor's so that it, not the floor, is what Twinsen stands on and it carries him up; on the ground the game's own
    // shaft and grate (SurfaceLift). Both go LiftDip, the quay's, at the game's lifts' speed (every lift track in the game goes at
    // speed(900): the user, 2026-11-16, "Can we make it the same speed as the retail elevators"), with the game's lift's sounds.
    private const int LiftHalf = 512, LiftSpeed = 900, LiftDip = 1400, Proud = 4;
    internal const int LiftStart = 506, LiftStop = 510;
    public const int PlateTop = FloorY + Proud;
    private const int PlateY = PlateTop - CitadelProps.LiftTop;
    // (the hero's track's labels putting him on a plate's middle as it starts, two to a lift -- in the tunnels and in the scenes of the
    // lifts on the ground, whose own are under 10 -- and the switches of the doors at the plates' far ends, on as each gets there)
    private const int LiftMiddle = 60, UpSwitch = 30, DownSwitch = 20;
    private const int DontReadjust = 1;

    // the tunnels: along z (north-south) or x, the first cross cell (the wall's), the first and last cells along, a dead end's wall at either
    // end (the door there); NS seven cells across (floor the third to the sixth), EW five (floor the second to the fourth)
    private record Tunnel(bool AlongZ, int Cross, int From, int To, bool CapFrom, bool CapTo);
    // the farm's branch (the farm, FrancoFarm.FarmRoom, scene 399, 2026-12-08): east from the refinery tunnel's foot, then south, the farm's
    // gate in its west wall near its end, facing the camera (a gate across the branch's south end hid Twinsen walking up to it) -- he walks
    // west through it and comes into the farm through its north wall walking south, the zone turning him a quarter
    public const int FarmCross = 38, FarmFrom = 28, FarmTo = 48;
    public const int FarmGateRow = 44, FarmGateFace = (FarmCross + 1) * 512 + 256;   // (its two rows, 44 and 45; the frame's line, in the ledge)
    private static readonly Tunnel[] Tunnels =
    {
        new(true, 25, 4, 31, true, false),      // the refinery's, its lower door (140) at its north end
        new(false, 15, 31, 37, false, true),    // east from it to the refinery's upper door (143)
        new(false, 28, 14, FarmCross + 5, false, false),   // west from its foot to the huts' tunnel, and east to the farm's
        new(true, 12, 29, 60, false, true),     // the huts', south
        new(false, 50, 5, 13, true, false),     // west from it to the west hut (171)
        new(false, 40, 18, 24, false, true),    // east from it to the north hut (172)
        new(true, FarmCross, FarmFrom, FarmTo, true, true),   // the farm's, south, its gate in its west wall
    };
    // (the corners the tunnels' meeting leaves open: the far wall's)
    private static readonly (int X, int Z)[] WallCorners = { (12, 28), (13, 28) };
    // the farm's gate: its opening (two cells along z) in the ledge, its door zone from the wall's face to the gate's line (256 deep, 1,024
    // along) -- turned a quarter into the farm's (FarmRoom.DoorZone: 1,024 across x): the offset (dx, dz) comes out (dz, -dx) (the engine's
    // LongRotate by 1,024), so the corner in the farm is FarmRoom.DoorArrival 255 further south, and he arrives where he would through a
    // door in line; and where he comes back out of the farm (its door zone's offset (dx, dz) turned three quarters: (-dz, dx)): along the
    // gate (dx), and a step or two east of it (FarmLinks.TunnelSide, walked in at dz 511), facing east
    public static readonly (int X0, int X1, int Z0, int Z1) FarmDoor = ((FarmCross + 1) * 512, FarmGateFace - 1, FarmGateRow * 512, (FarmGateRow + 2) * 512 - 1);
    public const int FarmDoorTurns = 3;
    public static readonly (int X, int Y, int Z) FarmSide = ((FarmCross + 2) * 512 + 300 + 511, FloorY + 20, FarmGateRow * 512);
    // the lifts' middles (the corner between four cells): the west hut's, the north hut's, the refinery's upper door's, its lower door's --
    // in the order of the hatches (RaceTrackStory.FrancoTunnels TunnelHatches)
    public static readonly (int X, int Z)[] Lifts = { (16, 58), (16, 47), (29, 22), (29, 10) };
    public const int LiftCount = 4;

    // where the doors of each interior come out in the tunnels (T_ZONE Info: the corner of where a walker's offset in the zone is added to,
    // and the quarter turns from one scene's ground to the other's -- Info3: the offset turned by -Info3 quarters (1: (dx, dz) comes out
    // (-dz, dx); 2: (-dx, -dz); 3: (dz, -dx)), Twinsen's heading with it): Tunnel (cells) -> interior arrival; the interiors' own exits to the
    // tunnels. Each arrives a few steps in from the door he came through, facing away from it (the huts' doorways are in their south walls:
    // walked west or east into them from the tunnels, he comes in turned to walk north; the refinery's upper door is its hall's east wall's,
    // walked east into it, he comes in turned round). Unturned, the west hut put him in its doorway's west post (and up on the counter by it),
    // the north hut a step from its doorway's side, facing along it, the upper hall a step from its door, facing it.
    public record Door(int Interior, int X0, int X1, int Z0, int Z1, int InX, int InY, int InZ, int Turns);
    public static readonly Door[] Doors =
    {
        // the refinery's lower door (scene 140): the refinery tunnel's north end, walked north into it (into its hall, east of its west doors)
        new(140, 27 * 512, 31 * 512 - 1, 5 * 512, 5 * 512 + 255, 12800, 3584, 25088, 0),
        // the refinery's upper door (scene 143): the east stub's end, walked east (its door zone x 32,256-32,768, z 24,576-26,112: 700 in
        // front of it, the stub's 1,536 across along the door)
        new(143, 36 * 512 + 256, 37 * 512 - 1, 16 * 512, 19 * 512 - 1, 31744 - 200, 1536, 26112, 2),
        // the huts' doors: the west hut (171) at the west stub's end, walked west; the north hut (172) at the east stub's end, walked east --
        // across their doorways (171's x 18,944-19,968, its zone from z 19,968; 172's x 17,920-18,944, from z 18,432), 350 in from them
        new(171, 6 * 512, 6 * 512 + 255, 51 * 512, 54 * 512 - 1, 19456 + 768, 768, 19968 - 350 - 255, 1),
        new(172, 23 * 512 + 256, 24 * 512 - 1, 41 * 512, 44 * 512 - 1, 18432 - 768, 256, 18432 - 350, 3),
    };
    // each interior's way out into the tunnels, as the zone's info (x, y, z of the corner a walker's offset is added to, the quarter turns):
    // 450 out from the tunnels' door, across the tunnel, facing away from the door (the refinery's lower hall's west doors (512 deep, 1,536
    // along) turned to walk south down the refinery's tunnel; the upper hall's east door turned round, west along its stub; the huts'
    // south doorways (1,024 along, walked out at their zones' north edges) turned east along the west hut's stub, west along the north hut's)
    // -- 1,300 out from the two east ends' doors: their end sets stand east of him, between him and the camera (450 out they hid him, 900 out
    // still when he came out at a doorway's side)
    // (a game variable: 1 when Twinsen last came through the tunnels, set as their scene starts -- the refinery's buildings go out the way he
    // came in, the tunnels' door or their own on the ground: RaceTrackStory.FrancoTunnels.cs, the user, 2026-11-30)
    public const int CameUnder = 333;
    public static (int X, int Y, int Z, int Turns) Exit(int interior) => interior switch
    {
        140 => (29 * 512 - 768, FloorY + 20, 5 * 512 + 255 + 450 + 511, 3),
        143 => (36 * 512 + 256 - 1300, FloorY + 20, 17 * 512 + 256 + 768, 2),
        171 => (6 * 512 + 255 + 450, FloorY + 20, 52 * 512 + 256 + 512, 3),
        172 => (23 * 512 + 256 - 1300, FloorY + 20, 42 * 512 + 256 - 512, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(interior)),
    };

    // The buildings' ways out into the tunnels in a built game folder (the story's build made them, RaceTrackStory.FrancoTunnelEdits) set to
    // Exit's places again -- for the tunnels rebuilt on their own (ScriptRoundTrip tunnelsinstall)
    public static List<string> SetExits(string gameDirectory)
    {
        var log = new List<string>();
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        foreach (var interior in Doors.Select(d => d.Interior))
        {
            if (!store.SceneExists(interior)) continue;
            var model = store.Load(interior);
            var ways = model.Zones.Where(zn => zn.Type == 0 && zn.Num == Scene).ToList();
            if (ways.Count == 0) { log.Add($"scene {interior}: no way out into the tunnels to set"); continue; }
            var exit = Exit(interior);
            foreach (var zn in ways) { zn.Info[0] = exit.X; zn.Info[1] = exit.Y; zn.Info[2] = exit.Z; zn.Info[3] = exit.Turns; }
            store.Save(interior, model, allowErrors: true);
            log.Add($"scene {interior}: {ways.Count} way(s) out into the tunnels at ({exit.X}, {exit.Y}, {exit.Z}), {exit.Turns} quarter turn(s)");
        }
        return log;
    }

    // scene 118's stretches: the north arm's cross-section (its columns, its rows' repeat and floor layer) and the east arm's
    private const int NsX = 21, NsZ = 15, NsRepeat = 5, NsFloor = 14, EwX = 39, EwZ = 25, EwRepeat = 3, EwFloor = 6;

    private const string Idle = "label(0);\nstop();\n";
    private static string Still() => "void comportement_0()\n{\n}\n";

    // The surface pads' places (scene, local x, ground y, local z), one for each lift
    public record Pad(int Scene, int X, int Y, int Z);

    public static List<string> Install(string gameDirectory, IReadOnlyList<Pad> pads, Notices? notices = null)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Mine)) { log.Add("The Francos' tunnels left out: no Wannies' mine (scene 118)"); return log; }
        if (pads.Count != LiftCount) { log.Add("The Francos' tunnels left out: no room for the elevators' hatches"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The Francos' tunnels left out: scene {Scene} is already another part of the build's"); return log; }
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        if (header.Grm - header.Gri > 255) { log.Add("The Francos' tunnels left out: LBA_BKG.HQR has 256 grids already"); return log; }
        if (BuildGrid(bkg, header, log) is not { } made) return log;
        var (grid, libraryNumber, type, gridLog) = made;
        var gridNumber = header.Grm - header.Gri;
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var library = bkg.Read(header.Bll + libraryNumber);
        var (bytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + bytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + bytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        var table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);

        // ---- the scene: the prison's header (its dim light, its music), Twinsen standing on the first lift
        var model = store.Load(Mine).Clone();
        model.Island = RaceTrackIsland.Knartas.IslandByte;
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        void Text(int actor, string life, string track) => texts[actor] = (life, track);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z) = (Lifts[0].X * 512, PlateTop, Lifts[0].Z * 512);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        // (track point 0 goes unused: a goto to point 0 never arrived, the first plate stuck up where it started)
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(0, FloorY, 0));
        // (actor 1 is the game's buggy's: the first plate there was treated as the buggy, and never came down -- an unused helper takes the place)
        Text(SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(0, FloorY, 0)), Still(), Idle);
        var rides = new List<string>();
        var tops = new List<string>();
        var middles = new List<string>();
        for (var k = 0; k < LiftCount; k++)
        {
            var (cx, cz) = (Lifts[k].X * 512, Lifts[k].Z * 512);
            var liftZone = 70 + 2 * k;
            var pad = pads[k];
            // the elevator's way up: a door over its plate risen, on once it is there, out on the lift on the ground -- on its plate's top,
            // where he stood on this one
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = pad.Scene, X0 = cx - LiftHalf, X1 = cx + LiftHalf - 1, Z0 = cz - LiftHalf, Z1 = cz + LiftHalf - 1, Y0 = PlateTop + LiftDip - 300, Y1 = PlateTop + LiftDip + 1500,
                Info = new[] { pad.X - LiftHalf, pad.Y - 300, pad.Z - LiftHalf, 0, UpSwitch + k, 0, DontReadjust, 0 },
            });
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = liftZone, X0 = cx - LiftHalf + 64, X1 = cx + LiftHalf - 65, Z0 = cz - LiftHalf + 64, Z1 = cz + LiftHalf - 65, Y0 = FloorY - 100, Y1 = FloorY + 800, Info = new int[8] });
            var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(cx, PlateY + LiftDip, cz));
            var low = SceneOps.AddTrackPoint(model, new SceneTrackPoint(cx, PlateY, cz));
            var middle = SceneOps.AddTrackPoint(model, new SceneTrackPoint(cx, PlateTop, cz));
            var a = CitadelProps.Actor(CitadelProps.QuayLift, cx, PlateY, cz);
            a.Flags |= RaceTrackScenes.CarrierFlag; a.Move = 3; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            var plate = SceneOps.AddActor(model, a);
            // (up, a second and a half at the top for the door to take him, then -- still here, he wasn't on it -- back down)
            Text(plate, Still(), $"label(0);\nstop();\n\nlabel(1);\nsample({LiftStart});\nspeed({LiftSpeed});\ngoto_point_3d({high});\nsample({LiftStop});\n\n" +
                                 $"label(2);\nwait_nb_dizieme(15);\n\nlabel(3);\nsample({LiftStart});\nspeed({LiftSpeed});\ngoto_point_3d({low});\nsample({LiftStop});\n\nlabel(4);\nstop();\n");
            middles.Add($"label({LiftMiddle + 2 * k});\npos_point({middle});\n\nlabel({LiftMiddle + 2 * k + 1});\nstop();\n\n");
            rides.Add($"        if ({liftZone} == zone())\n        {{\n            set_dir_obj(0, NO_MOVE);\n            anim_obj(0, 0);\n            set_track_obj(0, label_{LiftMiddle + 2 * k});\n" +
                      $"            set_track_obj({plate}, label_1);\n            set_comportement(comportement_{4 + k});\n        }}\n");
            tops.Add($"void comportement_{4 + k}()\n{{\n    if (2 == l_track_obj({plate}))\n    {{\n        set_change_cube({UpSwitch + k}, 1);\n    }}\n" +
                     $"    else if (3 == l_track_obj({plate}))\n    {{\n        set_change_cube({UpSwitch + k}, 0);\n        set_dir_obj(0, MOVE_MANUAL);\n        set_comportement(comportement_1);\n    }}\n}}\n\n");
        }
        // the doors into the buildings
        foreach (var d in Doors)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = d.Interior, X0 = d.X0, X1 = d.X1, Z0 = d.Z0, Z1 = d.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
                // (the refinery's staff door on its own switch: FrancoTunnels.Grille)
                Info = new[] { d.InX, d.InY - 70, d.InZ, d.Turns, d.Interior == 143 && notices is not null ? StaffSwitch : 0, 0, 0, 1 },
            });
        // the farm's gate: through it west into the farm, at its door in its north wall, turned to walk south
        var farmIn = FrancoFarm.FarmRoom.DoorArrival;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = FrancoFarm.FarmRoom.Scene, X0 = FarmDoor.X0, X1 = FarmDoor.X1, Z0 = FarmDoor.Z0, Z1 = FarmDoor.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { farmIn.X, farmIn.Y - 70, farmIn.Z + (FarmDoor.X1 - FarmDoor.X0), FarmDoorTurns, 0, 0, 0, 1 },
        });

        // ---- the tunnels' timber, rails, lamps and dressing (FrancoTunnels.Props)
        var propsLog = PlaceProps(gameDirectory, model, texts, notices);
        log.AddRange(propsLog);
        // (Twinsen's: Action on a plate -- held, on its middle, it takes him up; at the top the door there switched on takes him out. A ride
        // that left him behind -- the plate at its top and back down, with him still here -- gives him his controls back)
        var heroLife = $@"void comportement_0()
{{
    set_var_game({CameUnder}, 1);
{RaceTrackStory.TrailCaughtUp}    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
{string.Concat(rides)}    }}
}}

{string.Concat(tops)}";
        var heroTrack = "label(0);\nstop();\n\n" + string.Concat(middles);

        // ---- the scripts
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The Francos' tunnels left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return log; }
        {
            var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
            built.SetText(0, ScriptKind.Life, heroLife);
            built.SetText(0, ScriptKind.Track, heroTrack);
            foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
            var result = built.Build();
            if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The Francos' tunnels left out: {e}")); return log; }
            var entry = Scene + 1;
            while (scenes.Count <= entry) scenes.Slots.Add(new HqrFile.Slot());
            scenes.SetStored(entry, result.Record!);
            if (result.Record!.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, result.Record.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"The Francos' tunnels: scene {Scene} (grid {gridNumber}, {gridLog}), {Doors.Length} doors into the refinery and the huts and the farm's gate, {LiftCount} elevators to the surface, {model.Actors.Count} actors");
        return log;
    }

    // The lift on the ground (a scene edit of the island's: RaceTrackStory.FrancoTunnelEdits) -- the harbour quay's lift's way
    // (RaceTrackStory.Chapters' Thief): on the shaft the build cut there (RaceTrackIsland.Knartas' LiftShafts, the game's own shaft and
    // grate copied: RaceTrackBuilder.LiftShafts), an invisible carrier the size of the grate's opening (CitadelProps.QuayLift) at the grate's
    // height, the grate going down and up with it (RACEMOD.CPP follow_decor=, RaceTrackStory.TunnelGrateKeys). Action on it, on foot:
    // Twinsen held and put on its middle (his own track: on its edge his box reached over the shaft's walls, which held him up as the
    // plate went down -- the quay's, 2026-11-16), and it goes down the shaft; at its foot the door under it (switched on then) takes him to
    // the tunnels, onto lift `k`'s plate where he stood on this one. A ride without him -- still here once the plate has waited at the foot:
    // he wasn't on it -- brings it back up and gives him his controls back.
    public static Action<SceneScripts> SurfaceLift(SceneModel model, int k, Pad pad, int driving)
    {
        int liftZone = 80 + k, doorSwitch = DownSwitch + k, label = LiftMiddle + 2 * k;
        var (hx, hy, hz) = (pad.X, pad.Y, pad.Z);
        var (tx, tz) = (Lifts[k].X * 512, Lifts[k].Z * 512);
        // (the door: from 300 under the plate's top at the shaft's foot -- his feet there 300 over the zone's foot, he comes out 300 over
        // its corner's height: on the tunnels' plate's top)
        var foot = hy - LiftDip;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Scene, X0 = hx - LiftHalf, X1 = hx + LiftHalf - 1, Z0 = hz - LiftHalf, Z1 = hz + LiftHalf - 1, Y0 = foot - 300, Y1 = hy + 1500,
            Info = new[] { tx - LiftHalf, PlateTop - 300, tz - LiftHalf, 0, doorSwitch, 0, DontReadjust, 0 },
        });
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = liftZone, X0 = hx - LiftHalf + 64, X1 = hx + LiftHalf - 65, Z0 = hz - LiftHalf + 64, Z1 = hz + LiftHalf - 65, Y0 = hy - 300, Y1 = hy + 900, Info = new int[8] });
        var low = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, foot - CitadelProps.LiftTop, hz));
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, hy - CitadelProps.LiftTop, hz));
        var middle = SceneOps.AddTrackPoint(model, new SceneTrackPoint(hx, hy, hz));
        var a = CitadelProps.Actor(CitadelProps.QuayLift, hx, hy - CitadelProps.LiftTop, hz);
        a.Flags |= RaceTrackScenes.CarrierFlag | RaceTrackScenes.InvisibleFlag;
        a.Move = 3; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        var plate = SceneOps.AddActor(model, a);
        var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(hx, hy, hz));
        var life = $@"void comportement_0()
{{
    set_change_cube({doorSwitch}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({liftZone} == zone_obj(0) && {driving} != comportement_hero())
        {{
            set_dir_obj(0, NO_MOVE);
            anim_obj(0, 0);
            set_track_obj(0, label_{label});
            set_track_obj({plate}, label_1);
            set_comportement(comportement_3);
        }}
    }}
}}

void comportement_3()
{{
    if (2 == l_track_obj({plate}))
    {{
        set_change_cube({doorSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
    if (3 == l_track_obj({plate}))
    {{
        set_change_cube({doorSwitch}, 0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_7);
    }}
}}

void comportement_7()
{{
    if (4 == l_track_obj({plate}))
    {{
        set_comportement(comportement_1);
    }}
}}
";
        var track = $"label(0);\nstop();\n\nlabel(1);\nsample({LiftStart});\nspeed({LiftSpeed});\ngoto_point_3d({low});\nsample({LiftStop});\n\n" +
                    $"label(2);\nwait_nb_dizieme(15);\n\nlabel(3);\nsample({LiftStart});\nspeed({LiftSpeed});\ngoto_point_3d({high});\nsample({LiftStop});\n\nlabel(4);\nstop();\n";
        return scripts =>
        {
            scripts.SetText(helper, ScriptKind.Life, life);
            scripts.SetText(helper, ScriptKind.Track, Idle);
            scripts.SetText(plate, ScriptKind.Life, Still());
            scripts.SetText(plate, ScriptKind.Track, track);
            // (his own track's end: its last label's run stopped, then ours)
            var hero = scripts.GetText(0, ScriptKind.Track).TrimEnd();
            scripts.SetText(0, ScriptKind.Track, (hero.Length == 0 ? "label(0);\nstop();" : hero + "\n\nstop();") + $"\n\nlabel({label});\npos_point({middle});\n\nlabel({label + 1});\nstop();\n");
        };
    }
}

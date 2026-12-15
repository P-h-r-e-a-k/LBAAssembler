using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's way in: the Dark Monk's temple at the statue's foot (scene 93, BallroomRoom.Source). Its north wall has two plaques -- the
// second (its text zone x 9,216-11,264) tells how the Monk bade the races of Zeelich fraternize -- and between the middle pilaster (cells x
// 13-14) and that plaque a stone bench before the wall (x 15-17, z 4-5). Two cells of it (x StoneCellX and the next) are cut away, the bench and
// the wall behind it up to a lintel: a passage. In it stands a stone (BallroomProps' TempleStone, carved with two dancers, one of each world)
// filling the opening as the wall did; Action at it and Twinsen sees the carving, the stone sinks into the floor with a grinding rumble, and
// stays down (OpenVar). Behind it the passage's first steps down (TemplePassage, lamp-lit); walking into it (its zone, the wall's cell z 3)
// takes Twinsen down to the ballroom's doors (BallroomRoom.DoorArrival). Coming back up he stands before the open stone, facing south.
internal static class BallroomDoor
{
    public const int Temple = BallroomRoom.Source;
    // (the game variable: 1 once the stone has sunk -- reference_game_variables_wide: 343 SkateGoal, 344 ArcadeGame, 345 this)
    public const int OpenVar = 345;
    // The way down is Celebration Island's with the statue (the user, 2026-12-14: "The dance area we currently have for Celebration 1,
    // let's move that to Celebration 2" and "The inside scene for celebration island is the same for celebrat and celebra2 - when entering
    // from celebrat let's not have the door active"): the temple's inside is one scene for both islands, and which is outside is the
    // game's variable 79 -- 0 the lava lake's island (CELEBRAT), set once the statue has risen (CELEBRA2). While it is 0 the stone is
    // a wall's stone: Action does nothing at it, and it stands shut whatever OpenVar says (a game saved with it sunk before this). The
    // lava lake's island's temple has the lift down to the volcano's red crystal instead (CrystalLift), which lies still once 79 is set.
    public const int StatueVar = 79;
    // the passage's cells: x StoneCellX and the next, the wall's row z WallCellZ, the bench's rows before it (z WallCellZ + 1, + 2)
    public const int StoneCellX = 15, WallCellZ = 3;
    public const int MidX = (StoneCellX + 1) * 512;
    // the temple's floor (its cells' layer 0: the top 256), the wall's face (the bench's back), the bench's front (the room's side)
    public const int TempleFloor = 256, WallFace = (WallCellZ + 1) * 512, BenchFront = (WallCellZ + 3) * 512;
    // the opening's height in layers (the lintel's foot), the stone's travel down when it sinks
    public const int OpeningLayers = 8, SinkDepth = OpeningLayers * 256 + 64;
    // where Twinsen comes back up into the temple: before the open stone, facing south (the ballroom's doors' zone's Info: he walks north
    // into that zone at its south edge, his offset (dx, 100, ~511) -- turned half round he comes out at Info - (dx, -100, 511))
    public static readonly (int X, int Y, int Z) Arrival = (MidX + 511, TempleFloor - 100, BenchFront + 500 + 511);
    public const int ArrivalTurns = 2;
    // the passage's zone down to the ballroom (the wall's cell, from a little under the floor)
    private static readonly (int X0, int X1, int Z0, int Z1) PassageZone = (MidX - 512, MidX + 511, WallCellZ * 512, WallFace - 1);
    // (how near Twinsen stands for Action at the stone to find it)
    private const int Reach = 1400;
    // the temple's floor block (13) and its two cells' bricks in the floor's tiling at the passage's x (the row before the bench: z 6)
    private const int FloorBlock = 13;
    // the temple's wall masonry (its north wall's bricks)
    private const int WallBlock = 9;
    private static readonly int[] FloorPos = { 5, 4 };

    public static List<string> Install(string gameDirectory, int firstLine)
    {
        var log = new List<string>();
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var propEntity = BallroomProps.Entity(gameDirectory);
        if (propEntity < 0) { log.Add("The ballroom's way in left out: no props entity"); return log; }

        // ---- the temple's grid: the bench and the wall cut away over the passage's two cells, the floor laid under them
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        if (Temple * 2 + 1 >= table.Length) { log.Add($"The ballroom's way in left out: no temple (scene {Temple}) in LBA_BKG.HQR"); return log; }
        var gridNumber = table[Temple * 2 + 1];
        var gridEntry = header.Gri + gridNumber;
        var raw = bkg.Read(gridEntry);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var edits = new List<Lba1GridCell>();
        for (var k = 0; k < 2; k++)
        {
            var x = StoneCellX + k;
            for (var z = WallCellZ; z <= WallCellZ + 2; z++)
            {
                edits.Add(new Lba1GridCell(x, 0, z, FloorBlock, FloorPos[k]));
                for (var y = 1; y <= OpeningLayers; y++) edits.Add(new Lba1GridCell(x, y, z, 0, 0));
            }
        }
        // the opening's west side: the cells west of it (x StoneCellX - 1, under the middle pilaster) were never seen in the game -- the
        // bench ran on under the pilaster, the wall's foot behind it -- and have no bricks low down (the wall's from layer 5, the bench's top
        // at 3, its front from 1): seen now through the cut from the east, they drew black. Filled with the wall's own masonry (block 9, its
        // bricks two wide and three high: pos 6 + the column's parity + 2 x the layer's place in the three, as the wall above lays them)
        foreach (var (z, top) in new[] { (WallCellZ, 4), (WallCellZ + 1, 2), (WallCellZ + 2, 0) })
            for (var y = 0; y <= top; y++)
                edits.Add(new Lba1GridCell(StoneCellX - 1, y, z, WallBlock, 6 + ((StoneCellX - 1) & 1) + 2 * (((y - 7) % 3 + 3) % 3)));
        shape = Lba1GridEdit.SetCells(shape, edits);
        raw = Lba2GridBackend.FromLba1Shape(raw, shape);
        bkg.SetStored(gridEntry, raw);
        if (header.MaxGri < (uint)raw.Length) header.MaxGri = (uint)raw.Length;
        bkg.SetStored(0, header.Bytes);
        File.WriteAllBytes(bkgPath, bkg.ToBytes());
        log.Add($"The temple (scene {Temple}, grid {gridNumber}): the bench and wall cut away at cells x {StoneCellX}-{StoneCellX + 1}, z {WallCellZ}-{WallCellZ + 2}, {OpeningLayers} layers up");

        // ---- the temple's scene: the stone, the passage, the zone down
        RaceTrackStory.GroupB.EditScene(store, Temple, log, "the ballroom's sinking stone and its passage down", model =>
        {
            var up = SceneOps.AddTrackPoint(model, new SceneTrackPoint(MidX, TempleFloor, WallFace - BallroomProps.TempleStoneDepth / 2));
            var down = SceneOps.AddTrackPoint(model, new SceneTrackPoint(MidX, TempleFloor - SinkDepth, WallFace - BallroomProps.TempleStoneDepth / 2));
            // (half way down: the grinding played again there, as long as the sinking)
            var half = SceneOps.AddTrackPoint(model, new SceneTrackPoint(MidX, TempleFloor - SinkDepth / 2, WallFace - BallroomProps.TempleStoneDepth / 2));
            var passage = Citadel.CitadelProps.Actor(BallroomProps.TemplePassage, MidX, TempleFloor, WallCellZ * 512, 0);
            passage.Entity = propEntity; passage.Flags |= (1u << 13) | (1u << 19);
            passage.Life = new byte[] { 0 }; passage.Track = new byte[] { 0 };
            var passageIndex = SceneOps.AddActor(model, passage);
            var stone = Citadel.CitadelProps.Actor(BallroomProps.TempleStone, MidX, TempleFloor, WallFace - BallroomProps.TempleStoneDepth / 2, 0);
            // (a carrier: goto_point_3d moves a body only so -- GERETRAK.CPP: the retail command moved sprites alone -- and Twinsen standing
            // on its top as it goes down goes with it)
            stone.Entity = propEntity; stone.Move = 3; stone.Flags |= (1u << 14) | (1u << 19);
            stone.Life = new byte[] { 0 }; stone.Track = new byte[] { 0 };
            var stoneIndex = SceneOps.AddActor(model, stone);
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = BallroomRoom.Scene, X0 = PassageZone.X0, X1 = PassageZone.X1, Z0 = PassageZone.Z0, Z1 = PassageZone.Z1,
                Y0 = TempleFloor - 100, Y1 = TempleFloor + 1500,
                // (he walks north into it at its south edge, his offset (dx, 100, ~511): turned half round, he comes out at the ballroom's doors
                // facing south, (Info - dx, Info + 100, Info - 511))
                Info = new[] { BallroomRoom.DoorX + 511, BallroomRoom.FloorY - 100, BallroomRoom.DoorArrival.Z + 511, 2, 0, 0, 0, 1 },
            });
            return scripts =>
            {
                scripts.SetText(passageIndex, ScriptKind.Life, BallroomRoom.Still);
                scripts.SetText(passageIndex, ScriptKind.Track, BallroomRoom.Stop);
                scripts.SetText(stoneIndex, ScriptKind.Life, $@"void comportement_0()
{{
    if (1 == var_game({OpenVar}) && 0 != var_game({StatueVar}))
    {{
        pos_point({down});
        set_comportement(comportement_2);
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
        if ({Reach} > distance(0) && 0 != var_game({StatueVar}))
        {{
            message_obj(0, {firstLine + (int)BallroomRoom.BallLine.Carving});
            set_var_game({OpenVar}, 1);
            sample({StoneSample});
            set_track(label_1);
            set_comportement(comportement_2);
        }}
    }}
}}

void comportement_2()
{{
}}
");
                scripts.SetText(stoneIndex, ScriptKind.Track, $"label(0);\nstop();\nlabel(1);\nspeed({SinkSpeed});\ngoto_point_3d({half});\nsample({StoneSample});\ngoto_point_3d({down});\nstop();\n");
            };
        });
        return log;
    }
    // (the stone's grinding as it sinks: SAMPLES.HQR's heavy slab sliding, 1.2 seconds, low -- the game's own for its sliding stone doors at
    // that pace, scene 134's at speed 250 (the same sound as 349, Citadel's); 144, guessed at first, is a 0.3-second click)
    public const int StoneSample = 552;
    // (its pace down, units a second for a body -- GERETRAK.CPP TM_SPEED: SinkDepth in three seconds)
    private const int SinkSpeed = 700;
}

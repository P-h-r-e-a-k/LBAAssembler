using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.CrystalLift;

// The lift from the Dark Monk's temple down to the red crystal under Celebration Island (the user, 2026-12-14: "add in an elevator down
// from Celebration 1 to Volcano island to allow Twinsen to visit there to mine some red crystal"; "Let's add in a small elevator platform
// inside this room that takes Twinsen down through a long cylindrical tube, all the way down to Volcano island through the track spiral
// with the red crystal at the bottom, to deposit Twinsen in the middle of a red crystal ring that he can mine for a crystal fragment,
// however he should be surrounded by crystal and be forced to take the elevator back up without accessing the rest of volcano island";
// "Let's have the lift be a circular lift in the ground that Twinsen has to activate with space, but for now let's only have it respond if
// he's entered from celebrat"). The story's farm manager gives him the laser pistol dead, for the clockwork hens, and sends him here for
// its crystal (FrancoFarm/FarmRoom.Pistol.cs).
//
// The temple (scene 93, InstallTemple): the temple's inside is one scene for Celebration Island with its lava lake (CELEBRAT) and with
// its statue (CELEBRA2); which is outside is the game's variable 79 (0 the lava lake's). Four cells of its floor east of the east statue
// are cut to a round well (CrystalLiftProps.TempleCollar, drawn as the floor is) and a round plate lies in it flush with the floor
// (TemplePlate, a carrier: he stands on it). Action on it while 79 is 0: he is held, the plate sinks with him into the well, and in the
// well a door zone -- switched on by the plate as it starts -- takes him to the core (RideVar 1). With 79 set the plate lies still.
// (The ballroom's stone in the north wall is the other way round: BallroomDoor.StatueVar.)
//
// The core (scene Scene, a scene of its own on Volcano Island's ground -- SOUSCELB.ILE, the cube the race's double spiral stands in --
// so nothing of the race's scenes, their people or their story is in it; InstallCore): in the spiral's open middle, north of the lava and
// of the hot spring's bridge, the island's own decor -- there in the race's scenes too, inside the road's coil and clear of it:
//   - a round floor of red crystal (CrystalLiftProps.Floor: its box's top is what he walks on, level over the rock);
//   - a ring of red crystal spires round it (Wall, four bodies), and inside them sixteen boxes of nothing (an empty body) shoulder to
//     shoulder, from under the ground to far over his head: no way out on foot, by jumping, or by the hoverboard;
//   - the tube (Tube, TubeMouth): a cage of rods and hoops from over the ring straight up through the spiral's turns, out of sight.
// The ring is 2,736 from the spiral's axis, not on it: the hot spring's bridge lands on the axis's rock from the south, and the way from
// it to the spring's door passes there. The road's turns are 5,887 from the axis and 1,690 to either side of their middle: the tube is
// some 860 inside their inner edge all the way up, and the spires' tips are under the lowest turn.
// He comes into the scene on the plate (CorePlate, the scene's actor) high in the tube and rides it down to the floor -- a long shot of
// the tube going down through the spiral's turns (a camera zone), then the ring's own shot as the plate comes out of its mouth; on the floor,
// the pick-axe (item 36) used from the inventory breaks a splinter off the wall -- the game's own mining, Celebration scene 95's: his
// body 14 and animation 64, then the game's variable 130 from 0 to 1 (a crystal alone) or from 2 to 3 (the pistol whole,
// state_inventory(9, 2)) -- once; again, he has enough. Action on the plate: back up the tube, and a door zone in it (switched on as the
// plate starts) takes him into the temple's well, where the plate lifts him to the floor (RideVar 2).
// The game's own crystal on Celebration Island (scene 95's zone 3) is retired in the story: RaceTrackStory.Retired.
internal static class CrystalLift
{
    public const int Temple = 93, Scene = 407, Outside = 131, IslandByte = 11, CubeX = 8, CubeZ = 7;
    // The ride: 1 down from the temple (the core's scene starts with him on the plate, high in the tube), 2 back up (the temple's plate
    // starts down its well and lifts him); 0 after. And the core seen once (its first words said).
    public const int RideVar = 364, SeenVar = 365;
    // (the game's: the statue risen; the pistol and its crystal -- FarmRoom.PistolVar; the pick-axe)
    private const int StatueVar = 79, PistolVar = 130, PistolItem = 9, PickAxe = 36;

    // ---- the temple: the well's four cells (x WellCellX and the next, z WellCellZ and the next), its middle, the floor. The cells are
    // the middle of one of the floor's carved rounds (four cells by four, x 19-22, z 17-20: south-east of the altar, between the east
    // and south statues): the well is the round's own middle. (Not further east: the room's near parapet -- bricks at x 24, three
    // layers up -- is drawn over the floor's cells from x 22, and over half of a well there, as it was first cut at x 21-22.)
    public const int WellCellX = 20, WellCellZ = 18;
    public const int WellX = (WellCellX + 1) * 512, WellZ = (WellCellZ + 1) * 512, TempleFloor = 256, FloorBlock = 13;
    // how far the plate sinks before the scene is the tube's, its pace, how near its middle he stands for Action (on the round plate:
    // its box is the four cells' square). No deeper: the plate is an actor, drawn after the collar in the background, so its near edge
    // comes over the well's near lip as it goes down -- under a quarter of a cell that is a few pixels, and the eye takes it for sinking
    private const int Sink = 70, SinkSpeed = 50, PlateReach = 400;
    // the well's door zone's switch (Info4: set_change_cube), the core's zone's
    private const int WellSwitch = 217, TubeSwitch = 218;
    // (SAMPLES.HQR: the heavy slab sliding -- BallroomDoor's stone's -- as it starts; the game's lift's stop as it lands)
    private const int StartSample = 552, StopSample = 510;

    // ---- the core: the ring's middle in the cube (units), the spiral's middle (RaceTrackPlan/volcano_design.py: SPIRAL_X, SPIRAL_Z)
    public const int CoreX = 26 * 512, CoreZ = 22 * 512;
    private const int SpiralX = 12800, SpiralZ = 13952;
    // the tube's mouth over the floor, how many lengths of it, where the plate starts down from, its pace, the zone back up
    private const int MouthUp = 2700, TubeLengths = 5, RideHigh = 13000, RideSpeed = 2800, ExitUp = 8000, ExitDeep = 2500;
    // the ring's own shot (a camera zone, the game's kind: the island's camera stands high over him, and over the ring that is over
    // the spiral's turns -- the road was all the picture): from the south -- the spiral's hollow, no road between -- steeply down
    // into the ring, whose spires are low on that side (CrystalLiftProps.Wall); on from ShotHigh over the floor down, so the plate
    // comes down out of the tube's mouth into the picture
    private const int ShotAlpha = 740, ShotBeta = 0, ShotDistance = 5200, ShotHigh = 4200, ShotOnAlways = 1 | 8;
    // the tube's own shot, over it from ShotHigh up: the island's camera, which follows him there, stands over the spiral's turns and
    // has the road's deck between it and him -- most of the picture a brown deck, the tube a cage in its hole. Instead a long shot from
    // the side, low, on the tube's middle: the tube going down through the spiral's turns and him on the plate in it, from the top of
    // the ride to the ring at its foot (isoview's look of it, 2026-12-15)
    private const int TubeShotAlpha = 300, TubeShotBeta = 600, TubeShotDistance = 17000, TubeShotAt = 7000;
    // the boxes that wall him in: how many, their middles' radius, their half size, from under the floor to over it
    private const int Stops = 16, StopRadius = 1400, StopHalf = 300, StopDown = 1200, StopUp = 5000;
    private const int MineZone = 1, GoUpCube = 1, DontReadjust = 1;
    // (the volcano's text file: the core's lines with the island's)
    private const int Texts = 3 + IslandByte;

    internal enum Line { Arrive, NoPick, MinedPistol, MinedOnly, Enough }
    internal static readonly string[][] Lines =
    {
        new[]
        {
            "Red crystal on every side, taller than a house, and not a gap in it. The lift is the only way out. Now for the pick-axe: one good splinter is all I need.",
            "Du cristal rouge de tous les côtés, plus haut qu'une maison, et pas une brèche. L'ascenseur est la seule sortie. À la pioche, maintenant : un bon éclat, c'est tout ce qu'il me faut.",
            "Roter Kristall auf allen Seiten, höher als ein Haus, und nirgends eine Lücke. Der Aufzug ist der einzige Weg hinaus. Jetzt die Spitzhacke: Ein guter Splitter ist alles, was ich brauche.",
            "Cristal rojo por todas partes, más alto que una casa, y ni un hueco. El ascensor es la única salida. Ahora, el pico: una buena esquirla es todo lo que necesito.",
            "Cristallo rosso da ogni lato, più alto di una casa, e nemmeno un varco. L'ascensore è l'unica via d'uscita. E adesso il piccone: una bella scheggia è tutto ciò che mi serve.",
            "Cristal vermelho por todos os lados, mais alto do que uma casa, e nem uma brecha. O elevador é a única saída. Agora, a picareta: uma boa lasca é tudo o que preciso.",
        },
        new[]
        {
            "Red crystal on every side... and nothing to break a piece off with. I need a pick-axe: the bazaar on the Island of the Francos sells them. Back up in the lift, then.",
            "Du cristal rouge de tous les côtés... et rien pour en détacher un morceau. Il me faut une pioche : le bazar de l'île des Francos en vend. Je n'ai plus qu'à remonter par l'ascenseur.",
            "Roter Kristall auf allen Seiten... und nichts, um ein Stück abzuschlagen. Ich brauche eine Spitzhacke: Der Basar auf der Insel der Francos verkauft sie. Also wieder hinauf mit dem Aufzug.",
            "Cristal rojo por todas partes... y nada con que arrancar un trozo. Necesito un pico: el bazar de la Isla de los Francos los vende. Pues arriba otra vez en el ascensor.",
            "Cristallo rosso da ogni lato... e niente per staccarne un pezzo. Mi serve un piccone: il bazar dell'Isola dei Franco li vende. Non resta che risalire con l'ascensore.",
            "Cristal vermelho por todos os lados... e nada com que arrancar um pedaço. Preciso de uma picareta: o bazar da Ilha dos Francos vende-as. Toca a subir outra vez no elevador.",
        },
        new[]
        {
            "A splinter of red crystal! It slots straight into the pistol... and listen to it hum. The laser pistol works!",
            "Un éclat de cristal rouge ! Il s'emboîte tout droit dans le pistolet... et écoute-le bourdonner. Le pistolet laser fonctionne !",
            "Ein Splitter roter Kristall! Er passt genau in die Pistole... und hör nur, wie sie summt. Die Laserpistole funktioniert!",
            "¡Una esquirla de cristal rojo! Encaja justo en la pistola... y escucha cómo zumba. ¡La pistola láser funciona!",
            "Una scheggia di cristallo rosso! Si incastra dritta nella pistola... e senti come ronza. La pistola laser funziona!",
            "Uma lasca de cristal vermelho! Encaixa direitinha na pistola... e ouve só como zumbe. A pistola laser funciona!",
        },
        new[]
        {
            "A splinter of red crystal. Somebody is sure to have a use for this.",
            "Un éclat de cristal rouge. Quelqu'un en aura sûrement l'usage.",
            "Ein Splitter roter Kristall. Irgendwer kann den bestimmt gebrauchen.",
            "Una esquirla de cristal rojo. Seguro que a alguien le sirve.",
            "Una scheggia di cristallo rosso. A qualcuno servirà di sicuro.",
            "Uma lasca de cristal vermelho. Há de servir a alguém, com certeza.",
        },
        new[]
        {
            "One splinter is enough. I'll leave the rest to grow.",
            "Un éclat suffit. Je laisse le reste pousser.",
            "Ein Splitter genügt. Den Rest lasse ich wachsen.",
            "Con una esquirla basta. Dejaré que el resto siga creciendo.",
            "Una scheggia basta. Il resto lo lascio crescere.",
            "Uma lasca chega. Deixo o resto crescer.",
        },
    };

    private const string Still = "void comportement_0()\n{\n}\n", StopTrack = "label(0);\nstop();\n";

    // ================================================================================================================================
    // The temple's part: before the islands' tracks are built (with the ballroom's way in, which cuts the same grid)
    public static List<string> InstallTemple(string gameDirectory)
    {
        var log = new List<string>();
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Temple) || !store.SceneExists(Outside)) { log.Add($"The crystal lift left out: no temple (scene {Temple}) or no Volcano Island (scene {Outside})"); return log; }
        log.Add(CrystalLiftProps.Install(gameDirectory));
        var entity = CrystalLiftProps.Entity(gameDirectory);
        if (entity < 0) { log.Add("The crystal lift left out: no entity for its bodies"); return log; }

        // ---- the grid: the well's four cells' floor taken out
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        if (Temple * 2 + 1 >= table.Length) { log.Add($"The crystal lift left out: no temple (scene {Temple}) in LBA_BKG.HQR"); return log; }
        var gridNumber = table[Temple * 2 + 1];
        var gridEntry = header.Gri + gridNumber;
        var raw = bkg.Read(gridEntry);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var edits = new List<Lba1GridCell>();
        for (var x = WellCellX; x <= WellCellX + 1; x++)
            for (var z = WellCellZ; z <= WellCellZ + 1; z++)
                edits.Add(new Lba1GridCell(x, 0, z, 0, 0));
        shape = Lba1GridEdit.SetCells(shape, edits);
        raw = Lba2GridBackend.FromLba1Shape(raw, shape);
        bkg.SetStored(gridEntry, raw);
        if (header.MaxGri < (uint)raw.Length) header.MaxGri = (uint)raw.Length;
        bkg.SetStored(0, header.Bytes);
        File.WriteAllBytes(bkgPath, bkg.ToBytes());
        log.Add($"The temple (scene {Temple}, grid {gridNumber}): the floor cut to a well at cells x {WellCellX}-{WellCellX + 1}, z {WellCellZ}-{WellCellZ + 1}");

        // ---- the scene: the collar, the plate, the well's zone down to the core
        RaceTrackStory.GroupB.EditScene(store, Temple, log, $"the round lift plate in the floor, down to Volcano Island's red crystal (scene {Scene}) while game variable {StatueVar} is 0", model =>
        {
            var plateY = TempleFloor - CrystalLiftProps.PlateHigh;
            var up = SceneOps.AddTrackPoint(model, new SceneTrackPoint(WellX, plateY, WellZ));
            var down = SceneOps.AddTrackPoint(model, new SceneTrackPoint(WellX, plateY - Sink, WellZ));
            var collar = Citadel.CitadelProps.Actor(CrystalLiftProps.TempleCollar, WellX, TempleFloor, WellZ, 0);
            // (drawn into the background as the floor's bricks are, never clipped away by its middle)
            collar.Entity = entity; collar.Flags |= (1u << 13) | (1u << 19);
            collar.Life = new byte[] { 0 }; collar.Track = new byte[] { 0 };
            var collarIndex = SceneOps.AddActor(model, collar);
            var plate = Citadel.CitadelProps.Actor(CrystalLiftProps.TemplePlate, WellX, plateY, WellZ, 0);
            // (a carrier: he stands on its box's top, and goes down and up with it -- as the ballroom's stone, BallroomDoor)
            plate.Entity = entity; plate.Move = 3; plate.Flags |= RaceTrackScenes.CarrierFlag | (1u << 19);
            plate.Life = new byte[] { 0 }; plate.Track = new byte[] { 0 };
            var plateIndex = SceneOps.AddActor(model, plate);
            // the well's zone: off till the plate starts down; he comes into the core as far from the plate's middle as he stood here
            // (his offset in the zone added to its Info), kept at that height (Info6: not set down on the island's ground)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Scene, X0 = WellX - 512, X1 = WellX + 511, Z0 = WellZ - 512, Z1 = WellZ + 511, Y0 = -400, Y1 = TempleFloor - Sink + 6,
                Info = new[] { CoreX - 512, 20000, CoreZ - 512, 0, WellSwitch, 0, DontReadjust, 0 },
            });
            return scripts =>
            {
                scripts.SetText(collarIndex, ScriptKind.Life, Still);
                scripts.SetText(collarIndex, ScriptKind.Track, StopTrack);
                scripts.SetText(plateIndex, ScriptKind.Life, $@"void comportement_0()
{{
    if (2 == var_game({RideVar}))
    {{
        pos_point({down});
        set_dir_obj(0, NO_MOVE);
        cinema_mode(1);
        set_track(label_2);
        set_comportement(comportement_3);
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
        if ({PlateReach} > distance(0) && 0 == var_game({StatueVar}))
        {{
            set_var_game({RideVar}, 1);
            set_dir_obj(0, NO_MOVE);
            cinema_mode(1);
            set_change_cube({WellSwitch}, 1);
            set_track(label_1);
            set_comportement(comportement_2);
        }}
    }}
}}

void comportement_2()
{{
}}

void comportement_3()
{{
    if (3 == l_track())
    {{
        set_var_game({RideVar}, 0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
");
                scripts.SetText(plateIndex, ScriptKind.Track, $"label(0);\nstop();\nlabel(1);\nsample({StartSample});\nspeed({SinkSpeed});\ngoto_point_3d({down});\nstop();\n" +
                                                               $"label(2);\nsample({StartSample});\nspeed({SinkSpeed});\ngoto_point_3d({up});\nlabel(3);\nsample({StopSample});\nwait_nb_second(2);\nstop();\n");
            };
        });
        return log;
    }

    // ================================================================================================================================
    // The core's part: after the islands' tracks are built (Volcano Island's file is made by its track's build)
    public static List<string> InstallCore(string gameDirectory)
    {
        var log = new List<string>();
        var ilePath = Path.Combine(gameDirectory, RaceTrackIsland.Volcano.IleFile);
        var oblPath = Path.Combine(gameDirectory, RaceTrackIsland.Volcano.OblFile);
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        if (!File.Exists(ilePath) || !File.Exists(oblPath)) { log.Add("The crystal lift's core left out: no Volcano Island"); return log; }
        var entity = CrystalLiftProps.Entity(gameDirectory);
        if (entity < 0) { log.Add("The crystal lift's core left out: no entity for its bodies"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The crystal lift's core left out: scene {Scene} is already another part of the build's"); return log; }
        if (Outside + 1 >= scenes.Count || scenes.IsEmpty(Outside + 1)) { log.Add($"The crystal lift's core left out: no scene {Outside}"); return log; }

        // ---- the island: the floor's level over the rock, the decor
        var island = IslandFile.Load(ilePath);
        if (island.CubeAt(CubeX, CubeZ) is not { } cube) { log.Add($"The crystal lift's core left out: Volcano Island has no cube ({CubeX}, {CubeZ})"); return log; }
        double wx = CubeX * (double)IslandFile.CubeSize + CoreX, wz = CubeZ * (double)IslandFile.CubeSize + CoreZ;
        double high = double.MinValue, low = double.MaxValue;
        for (var dx = -1000; dx <= 1000; dx += 125)
            for (var dz = -1000; dz <= 1000; dz += 125)
            {
                if (dx * dx + dz * dz > 1000 * 1000) continue;
                var h = IslandOps.Altitude(island, wx + dx, wz + dz) ?? 0;
                high = Math.Max(high, h); low = Math.Min(low, h);
            }
        var floorY = (int)Math.Ceiling(high) + 24;
        // (what else stands near: the decor whose boxes come within the ring's reach, told in the log)
        var near = cube.Decors.Where(d => d.YMax > d.YMin && d.XMax > CoreX - 1700 && d.XMin < CoreX + 1700 && d.ZMax > CoreZ - 1700 && d.ZMin < CoreZ + 1700 && d.YMax > floorY - 600).ToList();
        if (cube.Decors.Count + 1 + 4 + Stops + TubeLengths > IslandDecors.MaxPerCubeRaceTrack) { log.Add($"The crystal lift's core left out: cube ({CubeX}, {CubeZ}) has {cube.Decors.Count} decor objects already"); return log; }

        var bodyHeader = Body.Read(HqrArchive.Open(bodyPath).Read(HeaderBody), 2, allowStatic: true).Header;
        var first = HqrArchive.CountEntries(oblPath);
        var bodies = new List<byte[]>
        {
            CrystalLiftProps.Floor(bodyHeader).Write(),
            CrystalLiftProps.Wall(bodyHeader, 0, 6).Write(), CrystalLiftProps.Wall(bodyHeader, 6, 6).Write(), CrystalLiftProps.Wall(bodyHeader, 12, 6).Write(), CrystalLiftProps.Wall(bodyHeader, 18, 6).Write(),
            CrystalLiftProps.Tube(bodyHeader, true).Write(), CrystalLiftProps.Tube(bodyHeader, false).Write(),
            // (an empty body: the boxes that wall him in draw nothing)
            RaceTrackPipes.Write(new List<System.Numerics.Vector3> { System.Numerics.Vector3.Zero }, new List<Face>(), lit: false),
        };
        int floorBody = first, wallBody = first + 1, mouthBody = first + 5, tubeBody = first + 6, emptyBody = first + 7;
        var hqr = File.ReadAllBytes(oblPath);
        foreach (var b in bodies) hqr = HqrWriter.AppendEntry(hqr, HqrWriter.StoredEntry(b));
        File.WriteAllBytes(oblPath, hqr);

        const int NoBoxTop = -32000;
        // the floor: its box's top the level he walks at
        var floor = IslandDecors.Blank(floorBody, CoreX, floorY, CoreZ);
        floor.XMin = CoreX - (int)CrystalLiftProps.FloorRadius; floor.XMax = CoreX + (int)CrystalLiftProps.FloorRadius;
        floor.ZMin = CoreZ - (int)CrystalLiftProps.FloorRadius; floor.ZMax = CoreZ + (int)CrystalLiftProps.FloorRadius;
        floor.YMin = floorY - 900; floor.YMax = floorY;
        cube.Decors.Add(floor);
        // the wall's four bodies: drawn, no boxes of their own
        for (var k = 0; k < 4; k++)
        {
            var wall = IslandDecors.Blank(wallBody + k, CoreX, floorY, CoreZ);
            var reach = (int)CrystalLiftProps.WallOuter + 900;
            wall.XMin = CoreX - reach; wall.XMax = CoreX + reach; wall.ZMin = CoreZ - reach; wall.ZMax = CoreZ + reach; wall.YMin = floorY; wall.YMax = NoBoxTop;
            cube.Decors.Add(wall);
        }
        // the boxes: shoulder to shoulder round the floor
        for (var k = 0; k < Stops; k++)
        {
            var a = (k + 0.5) * Math.Tau / Stops;
            int sx = CoreX + (int)Math.Round(Math.Cos(a) * StopRadius), sz = CoreZ + (int)Math.Round(Math.Sin(a) * StopRadius);
            var stop = IslandDecors.Blank(emptyBody, sx, floorY, sz);
            stop.XMin = sx - StopHalf; stop.XMax = sx + StopHalf; stop.ZMin = sz - StopHalf; stop.ZMax = sz + StopHalf; stop.YMin = floorY - StopDown; stop.YMax = floorY + StopUp;
            cube.Decors.Add(stop);
        }
        // the tube: its mouth over the ring, then length on length
        for (var k = 0; k < TubeLengths; k++)
        {
            var y = floorY + MouthUp + k * (int)CrystalLiftProps.TubeLength;
            var tube = IslandDecors.Blank(k == 0 ? mouthBody : tubeBody, CoreX, y, CoreZ);
            var reach = (int)CrystalLiftProps.TubeRadius + 220;
            tube.XMin = CoreX - reach; tube.XMax = CoreX + reach; tube.ZMin = CoreZ - reach; tube.ZMax = CoreZ + reach; tube.YMin = y; tube.YMax = NoBoxTop;
            cube.Decors.Add(tube);
        }
        island.Save(ilePath);
        if (File.Exists(ilePath + ".bak")) File.Delete(ilePath + ".bak");
        var off = Math.Sqrt((CoreX - SpiralX) * (double)(CoreX - SpiralX) + (CoreZ - SpiralZ) * (double)(CoreZ - SpiralZ));
        log.Add($"The crystal lift's core: Volcano Island's cube ({CubeX}, {CubeZ}) at ({CoreX}, {CoreZ}), {off:0} from the double spiral's middle; the rock there {low:0}-{high:0}, " +
                $"the crystal floor at {floorY}; {RaceTrackIsland.Volcano.OblFile} bodies {first}-{first + bodies.Count - 1} (the floor, the wall's four, the tube's mouth and length, an empty one), " +
                $"{1 + 4 + Stops + TubeLengths} decor objects ({Stops} boxes walling him in, {floorY - StopDown} to {floorY + StopUp}; the tube from {floorY + MouthUp} to {floorY + MouthUp + TubeLengths * (int)CrystalLiftProps.TubeLength})" +
                (near.Count > 0 ? $"; WARNING: {near.Count} of the island's own decor boxes within the ring's reach: {string.Join(", ", near.Take(6).Select(d => $"body {d.Body & 0xFFFF} at ({d.X}, {d.Y}, {d.Z})"))}" : ""));

        // ---- the lines, into the island's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, Texts, Lines, log, "the crystal lift's core's (Twinsen's)");
        int Say(Line l) => firstLine + (int)l;

        // ---- the scene: the outside scene's header (its music, its ambience), nobody but Twinsen and the plate
        var model = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(Outside + 1));
        model.Island = IslandByte; model.CubeX = CubeX; model.CubeY = CubeZ;
        var keepZoe = model.Actors.Count > 1 && model.Actors[1].Entity == 14 && model.Actors[1].X == 0 && model.Actors[1].Z == 0;
        model.Actors.RemoveRange(keepZoe ? 2 : 1, model.Actors.Count - (keepZoe ? 2 : 1));
        model.Zones.Clear(); model.TrackPoints.Clear();
        foreach (var a in model.Actors) { a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 }; }
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: never a prop -- reference_actor1_penguin_slot)
        if (!keepZoe) texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(CoreX, floorY - 3000, CoreZ))] = (Still, StopTrack);
        else texts[1] = (Still, StopTrack);
        int topY = floorY + RideHigh, plateTop = CrystalLiftProps.PlateHigh;
        var hero = model.Hero;
        hero.X = CoreX; hero.Y = topY + plateTop; hero.Z = CoreZ; hero.Beta = 0;
        var plateTopPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(CoreX, topY, CoreZ));
        var plateFloorPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(CoreX, floorY, CoreZ));
        var heroTopPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(CoreX, topY + plateTop, CoreZ));
        var heroFloorPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(CoreX, floorY + plateTop, CoreZ));
        var plate = Citadel.CitadelProps.Actor(CrystalLiftProps.CorePlate, CoreX, topY, CoreZ, 0);
        plate.Entity = entity; plate.Move = 3; plate.Flags |= RaceTrackScenes.CarrierFlag | (1u << 19);
        plate.Life = new byte[] { 0 }; plate.Track = new byte[] { 0 };
        var plateIndex = SceneOps.AddActor(model, plate);
        // the floor inside the ring: where the pick-axe breaks a splinter off
        model.Zones.Add(new SceneZoneModel
        {
            Type = 2, Num = MineZone, X0 = CoreX - 1100, X1 = CoreX + 1100, Z0 = CoreZ - 1100, Z1 = CoreZ + 1100, Y0 = floorY - 300, Y1 = floorY + 1500,
            Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 },
        });
        // the ring's shot: its target the ring's middle at his chest (in cells: x, the layer, z), the angles, how far back
        model.Zones.Add(new SceneZoneModel
        {
            Type = 1, Num = 0, X0 = CoreX - 1500, X1 = CoreX + 1500, Z0 = CoreZ - 1500, Z1 = CoreZ + 1500, Y0 = floorY - 600, Y1 = floorY + ShotHigh,
            Info = new[] { CoreX / 512, floorY / 256 + 3, CoreZ / 512, ShotAlpha, ShotBeta, 0, ShotDistance, ShotOnAlways },
        });
        // the tube's shot: its target the tube's middle, from the ring's shot up past where the ride starts
        model.Zones.Add(new SceneZoneModel
        {
            Type = 1, Num = 1, X0 = CoreX - 900, X1 = CoreX + 900, Z0 = CoreZ - 900, Z1 = CoreZ + 900, Y0 = floorY + ShotHigh + 1, Y1 = floorY + RideHigh + 3000,
            Info = new[] { CoreX / 512, (floorY + TubeShotAt) / 256, CoreZ / 512, TubeShotAlpha, TubeShotBeta, 0, TubeShotDistance, ShotOnAlways },
        });
        // the tube's zone, up it: off till the plate starts up; into the temple's well, just over the plate waiting down it
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Temple, X0 = CoreX - 300, X1 = CoreX + 300, Z0 = CoreZ - 300, Z1 = CoreZ + 300, Y0 = floorY + ExitUp, Y1 = floorY + ExitUp + ExitDeep,
            Info = new[] { WellX - 300, TempleFloor - Sink + 24, WellZ - 300, 0, TubeSwitch, 0, DontReadjust, 0 },
        });

        // the plate: down as the scene starts; Action on it once it has landed (the ride's variable 0 again) asks for the way up, which
        // Twinsen's own life starts. (Its track's labels are no sign of where it is for long: a stopped track of an actor that moves
        // by its track -- a carrier must -- starts again from its top on the next frame, at label 0. Label 2 is held two seconds for
        // Twinsen's life to see the landing by.)
        texts[plateIndex] = ($@"void comportement_0()
{{
    set_track(label_1);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if (0 == var_game({RideVar}) && {CrystalLiftProps.PlateRadius + 60} > distance(0))
        {{
            set_var_cube({GoUpCube}, 1);
        }}
    }}
}}
", $"label(0);\nstop();\nlabel(1);\nsample({StartSample});\nspeed({RideSpeed});\ngoto_point_3d({plateFloorPoint});\nlabel(2);\nsample({StopSample});\nwait_nb_second(2);\nstop();\n" +
   $"label(3);\nsample({StartSample});\nspeed({RideSpeed});\ngoto_point_3d({plateTopPoint});\nlabel(4);\nstop();\n");

        // Twinsen: held on the plate down the tube; free on the floor -- the pick-axe, the way up
        texts[0] = ($@"void comportement_0()
{{
    cinema_mode(1);
    set_dir(NO_MOVE);
    pos_point({heroTopPoint});
    set_var_game({RideVar}, 1);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (2 == l_track_obj({plateIndex}))
    {{
        set_var_game({RideVar}, 0);
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
        if (0 == var_game({PistolVar}) || 2 == var_game({PistolVar}))
        {{
            if (0 == var_game({PickAxe}))
            {{
                message({Say(Line.NoPick)});
            }}
            else
            {{
                if (0 == var_game({SeenVar}))
                {{
                    message({Say(Line.Arrive)});
                }}
            }}
        }}
        set_var_game({SeenVar}, 1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({MineZone} == zone() && 1 == use_inventory({PickAxe}))
    {{
        if (1 == var_game({PistolVar}) || 3 == var_game({PistolVar}))
        {{
            message({Say(Line.Enough)});
        }}
        else
        {{
            save_hero();
            comportement_hero(0);
            set_dir(NO_MOVE);
            set_track(label_0);
            set_comportement(comportement_3);
        }}
    }}
    if (1 == var_cube({GoUpCube}))
    {{
        set_var_cube({GoUpCube}, 0);
        set_var_game({RideVar}, 2);
        cinema_mode(1);
        set_dir(NO_MOVE);
        pos_point({heroFloorPoint});
        set_change_cube({TubeSwitch}, 1);
        set_track_obj({plateIndex}, label_3);
        set_comportement(comportement_4);
    }}
}}

void comportement_3()
{{
    if (1 == l_track())
    {{
        if (2 == var_game({PistolVar}))
        {{
            set_var_game({PistolVar}, 3);
            state_inventory({PistolItem}, 2);
            found_object({PistolItem});
            set_var_game({PistolItem}, 1);
            restore_hero();
            message({Say(Line.MinedPistol)});
        }}
        else
        {{
            set_var_game({PistolVar}, 1);
            state_inventory({PistolItem}, 0);
            found_object({PistolItem});
            set_var_game({PistolItem}, 1);
            restore_hero();
            message({Say(Line.MinedOnly)});
        }}
        set_dir(MOVE_MANUAL);
        set_var_cube({GoUpCube}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_4()
{{
}}
", "label(0);\nbody(14);\nanim(64);\nwait_anim();\nbody(1);\nlabel(1);\nanim(0);\nstop();\n");

        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The crystal lift's core left out: its scripts would not compile: {e}")); return log; }
        var record = result.Record!;
        while (scenes.Count <= Scene + 1) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(Scene + 1, record);
        var largest = BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0));
        if (record.Length > largest) { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        File.WriteAllBytes(scenePath, scenes.ToBytes());
        log.Add($"The crystal lift's core: scene {Scene}, island {IslandByte} cube ({CubeX}, {CubeZ}); Twinsen comes in on the plate (actor {plateIndex}) at {topY + plateTop} and rides down to {floorY + plateTop}; " +
                $"the pick-axe in zone {MineZone}; the tube's zone back up to scene {Temple} from {floorY + ExitUp}; game variables {RideVar} (the ride) and {SeenVar} (the core seen)");
        return log;
    }
    // (BODY.HQR's body whose header the props' bodies are given: CitadelProps')
    private const int HeaderBody = 30;
}

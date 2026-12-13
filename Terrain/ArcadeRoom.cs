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
// LBA-inspired and Dbug's Encounter HD; "Build the room, we'll worry about the exact spot later, as it'll be via an elevator it doesn't
// matter unlike with an entry door").
// Rebuilt 2026-12-04 as a room of its own (the user on the first one, a copy of one of CX's halls with a carpet and a cabinet: "it's
// unacceptably bad"). Scene Scene: CX's hall 179 is only its container (its header's light and music, its grid's format); the grid is
// emptied and laid anew:
//   - the floor (layer 4, its top FloorY): cells x 16-39, z 16-35, the arcade's carpet (ArcadeCarpet: bricks of the room's own, in its
//     own copy of CX's library);
//   - the back walls, north (z 8,192) and west (x 8,192): props drawn into the background (ArcadeProps.WallSegments: panelled, neon,
//     posters), stood against a row of invisible solid cells up to the walls' top;
//   - the open sides, south and east (towards the camera): a low rim of painted bricks (ArcadeCarpet.Rim), solid above to the walls' top;
//   - the lift: in the north wall (its doorway cells x 32-33), its car the cell row behind (z 15: shallow, as Twinsen in it is drawn over
//     the background walls), its floor tread plate. Twinsen comes in standing in the car: the doors open, he walks out, they shut (the
//     lift's life: Arrival). Action before them: they open, he walks in and turns, they shut, and up (the zone in the car switched on: for
//     now to Island CX's outside, scene 110 -- the CX end of the lift is the user's to place: LiftTo);
//   - the machines: every one a body of the arcade's own (ArcadeProps' families), a normal actor sorted among the people, its box its
//     footprint; Encounter HD's cabinet: Action before it plays the game full screen (game variable 344, ArcadeGame: ARCADE.CPP).
internal static partial class ArcadeRoom
{
    public const int Scene = 401, Source = 179, CxIsland = 9;
    private const int Size = 64, Height = 25;
    // the floor: its layer, its top
    private const int FloorLayer = 4;
    public const int FloorY = (FloorLayer + 1) * 256;
    // the floor's cells; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 16, RoomX1 = 39, RoomZ0 = 16, RoomZ1 = 35;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // (the walls' top: the solid cells up to it; the rim's bricks, from under the floor to a layer over it)
    private const int TopLayer = FloorLayer + 12, RimFoot = FloorLayer - 1, RimTop = FloorLayer + 1;
    // the lift: its doorway's cells (x LiftCellX and the next) in the north wall, its car the row of cells behind it (z CarCellZ)
    private const int LiftCellX = 32, CarCellZ = RoomZ0 - 1;
    public const int LiftX = (LiftCellX + 1) * 512, LiftFace = NorthFace, CarEnd = CarCellZ * 512;
    // (where Twinsen stands in the car, facing the doors; where he walks to out of it; the point he walks into the car towards -- a
    // track's goto_point is done within 500 of its point (GERETRAK.CPP): he stops in the car's middle)
    public const int CarStandZ = (CarEnd + LiftFace) / 2, OutZ = LiftFace + 1100, CarWalkZ = CarStandZ - 500;
    // the lift's other end: Island CX's outside (scene 110), before the hall's own door there (its zone into scene 179: x 15872-16896,
    // z 14336-14848, its outside north of it), facing away from it -- a stand-in until the user places the lift's top
    public static readonly (int Scene, int X, int Y, int Z) LiftTo = (110, 16384, 2880, 14035);
    // (the zone puts him at its info's point plus where he stands in it from its corner, turned with him: two quarter turns, so he
    // faces north as he came out of the car facing south)
    private const int LiftTurns = 2;
    // (an Action's reach: a cabinet's, the lift's)
    private const int CabinetReach = 1000, LiftReach = 1300;
    // the game variable a cabinet sets to its game (ARCADE.H ARCADE_VAR; 1 Encounter)
    // (game variable 344's values: ARCADE.CPP, ARCGAMES/ARCGAME.H)
    public const int ArcadeGame = 344, Encounter = 1, MazeGame = 2, ShooterGame = 3, MineGame = 4, WackGame = 5;
    // (the lift's zones: the car, scenario zone ArrivalZone; the way up, its switch)
    private const int ArrivalZone = 1, LiftSwitch = 1;
    // (the hero's track labels: into the car, in it, out of it, out)
    private const int ToCar = 60, InCar = 61, FromCar = 62, OutOfCar = 63;
    // (CX's floor tile: block 7 of its library, a 2 by 2 tile -- the carpet's bricks' shape)
    private const int Tile = 7;
    // (actor flags: drawn into the background as bricks are, and never pre-clipped as a big body may be off the screen by its middle)
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    // A machine on the floor: its body, where its origin stands, and whether Action before it plays a game (its game's number)
    public sealed record Machine(int Generic, int X, int Z, int Game = 0, int Beta = 0);

    // The room's machines and furniture (ArcadeProps' families), each a normal actor sorted among the people
    public static readonly Machine[] Machines =
    {
        // the north wall's uprights, west to east, their backs to the wall -- Encounter HD's by the cranes, where the island doesn't hide
        // the player
        new(ArcadeProps.CabZeelich, 10500, Against(ArcadeProps.CabZeelich)),
        new(ArcadeProps.CabRabbibunny, 11340, Against(ArcadeProps.CabRabbibunny)),
        new(ArcadeProps.CabDinofly, 12180, Against(ArcadeProps.CabDinofly)),
        new(ArcadeProps.CabClover, 13020, Against(ArcadeProps.CabClover)),
        new(ArcadeProps.CabEncounter, 13860, Against(ArcadeProps.CabEncounter), Encounter),
        new(ArcadeProps.CabStoolRed, 11340, 9350),
        // the island in the floor's middle: two rows back to back along IslandSpine, the north row facing north (its boxes centred, the
        // same turned), the south row facing the camera -- the arcade's own three games there, their players in sight: the mine game,
        // the saucer game, the maze game, and Magic Ball Mania's for the watcher
        new(ArcadeProps.CabGrobo, IslandX, IslandSpine - Half(ArcadeProps.CabGrobo), Beta: 2048),
        new(ArcadeProps.CabMosquibee, IslandX + IslandStep, IslandSpine - Half(ArcadeProps.CabMosquibee), Beta: 2048),
        new(ArcadeProps.CabEsmer, IslandX + 2 * IslandStep, IslandSpine - Half(ArcadeProps.CabEsmer), Beta: 2048),
        new(ArcadeProps.CabFunfrock, IslandX + 3 * IslandStep, IslandSpine - Half(ArcadeProps.CabFunfrock), Beta: 2048),
        new(ArcadeProps.CabWannie, IslandX, IslandSpine + Half(ArcadeProps.CabWannie), MineGame),
        new(ArcadeProps.CabSaucer, IslandX + IslandStep, IslandSpine + Half(ArcadeProps.CabSaucer), ShooterGame),
        new(ArcadeProps.CabGobbler, IslandX + 2 * IslandStep, IslandSpine + Half(ArcadeProps.CabGobbler), MazeGame),
        new(ArcadeProps.CabMagicBall, IslandX + 3 * IslandStep, IslandSpine + Half(ArcadeProps.CabMagicBall)),
        new(ArcadeProps.CabStoolBlue, 14650, 13050),
        // the twin racer in the floor's middle east
        new(ArcadeProps.CabRacer, 15600, 14400),
        // the north wall, east of the uprights: the two cranes; past the lift, the three ball lanes, their targets against the wall
        new(ArcadeProps.CraneGrobo, 14800, NorthFace + 450),
        new(ArcadeProps.CraneBunny, 15750, NorthFace + 450),
        new(ArcadeProps.LaneSun, 17900, NorthFace),
        new(ArcadeProps.LaneSea, 18700, NorthFace),
        new(ArcadeProps.LaneJungle, 19500, NorthFace),
        // the west wall's north half: the four pinballs, their backboxes at the wall, played from the east
        new(ArcadeProps.PinTwinsun, WestFace, 9100),
        new(ArcadeProps.PinCasino, WestFace, 10150),
        new(ArcadeProps.PinHolomap, WestFace, 11200),
        new(ArcadeProps.PinDarkMonk, WestFace, 12250),
        // the floor: air hockey in the west, the dance machine under the lanes, the swat game in the south-east and the arcade's own
        // WACK-A-WANNIE beside it to the west, between it and the bistro tables
        new(ArcadeProps.AirHockey, 12050, 15450),
        new(ArcadeProps.DanceBuBeat, 18600, 14600),
        new(ArcadeProps.SwatMosquibee, 19100, 17100),
        new(ArcadeProps.WackWannie, 17700, 17150, WackGame),
        // the west wall, north to south: the drinks machine and the token changer, the prize wall's two halves (their seam at PrizeSeam), the
        // glass counter in front of them (the attendant between), the ticket muncher at its south end
        new(ArcadeProps.PrizeVending, WestFace, 13250),
        new(ArcadeProps.PrizeTokens, WestFace, 14000),
        new(ArcadeProps.PrizeWallNorth, WestFace, PrizeSeam),
        new(ArcadeProps.PrizeWallSouth, WestFace, PrizeSeam),
        new(ArcadeProps.PrizeCounterBody, 9650, 15950),
        new(ArcadeProps.PrizeMuncher, 9700, 17900),
        // the floor's south-west: the popcorn cart, two bistro tables, each with a chair at its north (facing it, south) and its west (east)
        new(ArcadeProps.PrizePopcorn, 14100, 17600),
        new(ArcadeProps.PrizeTable, 15250, 17250),
        new(ArcadeProps.PrizeStool, 15250, 16750),
        new(ArcadeProps.PrizeStool, 14750, 17250, Beta: 1024),
        new(ArcadeProps.PrizeTable, 16550, 17550),
        new(ArcadeProps.PrizeStool, 16550, 17050),
        new(ArcadeProps.PrizeStool, 16050, 17550, Beta: 1024),
    };
    // (the prize wall's two halves meet here, along the west wall)
    private const int PrizeSeam = 16300;
    // (the island: its first cabinets' x, the step between them, the line its two rows' backs meet on)
    private const int IslandX = 11200, IslandStep = 960, IslandSpine = 11800;
    // (where a body stands with its back to the north wall: its box's back on the wall's face; half a body's depth)
    private static int Against(int generic) => NorthFace - ArcadeProps.Box(generic)![2];
    private static int Half(int generic) => ArcadeProps.Box(generic)![5];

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
        if (entity < 0) { log.Add("The arcade left out: no props' entity for its walls and machines"); return log; }

        // ---- the grid: the hall's emptied, the room laid in it
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var cells = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[cells.Length];
        void Put(int x, int y, int z, int block, int pos) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = (byte)pos; }
        // (an invisible solid cell: block 0, collision 1)
        void Solid(int x, int y, int z) => Put(x, y, z, 0, 1);

        // a library of the room's own: CX's, the room's blocks after its own; its bricks after the game's
        var libraryNumber = header.Brk - header.Bll;
        if (libraryNumber > 255) { log.Add("The arcade left out: LBA_BKG.HQR has 256 block libraries already"); return log; }
        var library = bkg.Read(header.Bll + raw[0]);
        var tile = GridPaint.Entries(library, Tile).ToList();
        if (tile.Count < 4) { log.Add("The arcade left out: Island CX's library has no floor tile (block 7)"); return log; }
        var template = tile.Take(4).Select(e => e.Brick).ToArray();
        var sound = tile[0].Sound;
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
        // (the painted bricks' shape: a whole cube, its top and both sides -- the floor's tile is a top alone, and rims of it were three
        // diamonds stacked. The library's brick with the most pixels a cube's width across)
        GphImage? shapeImage = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(library); b++)
            foreach (var e in GridPaint.Entries(library, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (shapeImage is null || image.Opaque.Count(o => o) > shapeImage.Opaque.Count(o => o)))
                    shapeImage = image;
        if (shapeImage is null) { log.Add("The arcade left out: Island CX's library has no brick a cube's shape"); return log; }
        log.Add($"The arcade's painted bricks: a cube's shape {shapeImage.Width} by {shapeImage.Height}, {shapeImage.Opaque.Count(o => o)} pixels");
        // (a block of one cell, its brick painted whole from the tile's shape)
        int Painted(Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
        {
            var number = GridPaint.BlockCount(library) + 1;
            library = GridPaint.AppendBlock(library, 1, 1, 1, AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(shapeImage, colour))), 1, sound);
            return number;
        }

        // the floor: the carpet, in blocks of 24 by 10 cells (a block's cells numbered by a byte)
        bool Carpeted(int x, int z) => x >= RoomX0 && x <= RoomX1 && z >= RoomZ0 && z <= RoomZ1;
        var halfDeep = (RoomZ1 - RoomZ0 + 1) / 2;
        library = ArcadeCarpet.Lay(library, Brick, AddBrick, room, At, FloorLayer, (RoomX0, RoomZ0, RoomX1 - RoomX0 + 1, RoomZ1 - RoomZ0 + 1),
            new[] { (RoomX0, RoomZ0, RoomX1 - RoomX0 + 1, halfDeep), (RoomX0, RoomZ0 + halfDeep, RoomX1 - RoomX0 + 1, RoomZ1 - RoomZ0 + 1 - halfDeep) },
            Carpeted, template, sound, out var carpeted);
        // the car's floor: tread plate
        var plate = Painted(ArcadeCarpet.CarFloor);
        for (var x = LiftCellX; x <= LiftCellX + 1; x++) Put(x, FloorLayer, CarCellZ, plate, 0);
        // the back walls: a row of solid cells behind each face, up to the walls' top (the car's cells left open, its back and sides shut)
        var walls = 0;
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
            for (var y = FloorLayer; y <= TopLayer; y++)
            {
                var car = x >= LiftCellX && x <= LiftCellX + 1;
                Solid(x, y, car ? CarCellZ - 1 : CarCellZ);
                walls++;
            }
        for (var z = RoomZ0 - 2; z <= RoomZ1 + 1; z++)
            for (var y = FloorLayer; y <= TopLayer; y++) { Solid(RoomX0 - 1, y, z); walls++; }
        // the rims: the south one (z RoomZ1 + 1) from the west wall's line to the east rim, the east one (x RoomX1 + 1) from the north wall's
        // line to the south rim -- painted bricks from under the floor to a layer over it, solid above them to the walls' top
        var rimBlocks = new Dictionary<(int Level, bool South, bool East), int>();
        int RimBlock(int level, bool south, bool east)
        {
            if (!rimBlocks.TryGetValue((level, south, east), out var b)) rimBlocks[(level, south, east)] = b = Painted(ArcadeCarpet.Rim(level, south, east));
            return b;
        }
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, RimBlock(RimTop - y, south, east), 0);
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = CarCellZ; z <= RoomZ1; z++) RimColumn(RoomX1 + 1, z, false, true);
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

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

        // ---- the scene: the hall's header (its light, its music), Twinsen alone in it with the machines
        var model = store.Load(Source).Clone();
        model.Island = CxIsland;
        // (its ambience -- the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add": the
        // hall's hum stays, as quiet as it was, and the machines' attract sounds -- PlaceSounds: blips, zaps, a fanfare -- go into the
        // slots it left empty, one played every 2 to 7 seconds, each time from another side and up to a semitone off its pitch)
        var attract = PlaceSounds.InstallArcade(gameDirectory);
        var attractSlots = 0;
        foreach (var sample in new[] { attract.Blips, attract.Zaps, attract.Fanfare })
            if (sample >= 0 && model.Ambient.FirstOrDefault(a => a.Sample < 0) is { } slot)
            { slot.Sample = sample; slot.Repeat = 1; slot.Round = 480; slot.Frequency = 4096; slot.Volume = 40; attractSlots++; }
        if (attractSlots > 0) { model.SecondMin = 2; model.SecondEcart = 5; }
        log.Add(attractSlots > 0 ? $"The arcade's ambience: its machines' attract sounds, samples {attract.Blips}, {attract.Zaps} and {attract.Fanfare}, in {attractSlots} of the scene's ambient slots (one every {model.SecondMin} to {model.SecondMin + model.SecondEcart} s)"
                                 : "The arcade's ambience left as the hall's: no SAMPLES.HQR, or no ambient slot free");
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop -- reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(LiftX, FloorY, OutZ))] = (Still, Stop);
        // Twinsen: in the lift's car, facing its doors
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (LiftX, FloorY, CarStandZ, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, OutZ));   // (point 0 unused: a goto to it never arrives)
        var outPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, OutZ));
        var carPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(LiftX, FloorY, CarWalkZ));
        // the car: Twinsen in it as the scene starts is arriving (ArrivalZone); the way up, off till the doors have shut on him
        int carX0 = LiftX - 500, carX1 = LiftX + 499, carZ0 = CarEnd + 40, carZ1 = LiftFace - 1;
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = ArrivalZone, X0 = carX0, X1 = carX1, Y0 = FloorY - 100, Y1 = FloorY + 1500, Z0 = carZ0, Z1 = carZ1, Info = new int[8] });
        model.Zones.Add(new SceneZoneModel
        {
            // (to past the doors' line: wherever in the car he stopped, with the doors shut on him)
            Type = 0, Num = LiftTo.Scene, X0 = carX0, X1 = carX1, Y0 = FloorY, Y1 = FloorY + 1800, Z0 = carZ0, Z1 = LiftFace + 100,
            Info = new[] { LiftTo.X + (LiftX - carX0), LiftTo.Y, LiftTo.Z + (CarStandZ - carZ0), LiftTurns, LiftSwitch, 0, 0, 0 },
        });
        int Add(SceneActorModel a, (string, string)? script = null)
        {
            a.Entity = entity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            var n = SceneOps.AddActor(model, a);
            texts[n] = script ?? (Still, Stop);
            return n;
        }
        SceneActorModel Backdrop(int generic, int x, int y, int z)
        {
            var a = Citadel.CitadelProps.Actor(generic, x, y, z);
            a.Flags |= ObjBackground | NoPreClip;
            return a;
        }
        // the walls: the north wall west to east, the lift's doorway after its 4th stretch; the west wall north to south
        float along = WestFace;
        var backdrops = 0;
        foreach (var s in ArcadeProps.WallSegments.Where(s => !s.West))
        {
            var mid = along + s.Length / 2;
            Add(Backdrop(s.Generic, (int)mid, FloorY, NorthFace)); backdrops++;
            foreach (var (at, art) in s.Posters) { Add(Backdrop(ArcadeProps.PosterGeneric(art, false), (int)(mid + at), FloorY, NorthFace)); backdrops++; }
            along += s.Length;
            if (along >= LiftX - ArcadeProps.LintelWide / 2 - 1 && along < LiftX) along += ArcadeProps.LintelWide;
        }
        along = NorthFace;
        foreach (var s in ArcadeProps.WallSegments.Where(s => s.West))
        {
            var mid = along + s.Length / 2;
            Add(Backdrop(s.Generic, WestFace, FloorY, (int)mid)); backdrops++;
            foreach (var (at, art) in s.Posters) { Add(Backdrop(ArcadeProps.PosterGeneric(art, true), WestFace, FloorY, (int)(mid + at))); backdrops++; }
            along += s.Length;
        }
        // the lift: its lintel, its car, the sign over it; its doors (a normal actor: shut, they stand in front of Twinsen in the car)
        Add(Backdrop(ArcadeProps.WallLintel, LiftX, FloorY, NorthFace));
        Add(Backdrop(ArcadeProps.LiftCar, LiftX, FloorY, CarEnd));
        Add(Backdrop(ArcadeProps.PrizeNeon, LiftX, FloorY, NorthFace));
        backdrops += 3;
        var liftDoors = Citadel.CitadelProps.Actor(ArcadeProps.LiftShut, LiftX, FloorY, LiftFace);
        liftDoors.Move = 3;
        var lift = Add(liftDoors);
        // the machines
        foreach (var machine in Machines)
        {
            var a = Citadel.CitadelProps.Actor(machine.Generic, machine.X, FloorY, machine.Z, machine.Beta);
            Add(a, machine.Game == 0 ? null : ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({CabinetReach} > distance(0))
        {{
            set_var_game({ArcadeGame}, {machine.Game});
        }}
    }}
}}
", Stop));
        }

        // the people: their lines into Island CX's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, CxTexts, Lines, log, "The arcade's people's (the attendant, the players)");
        AddPeople(model, texts, l => firstLine + (int)l);

        // ---- the scripts
        // (out of the car: turned to the doors first -- the scene can start him facing however he last faced (the harness's `cube`, a
        // replay), and turning as he ran he struck the car's back, swung wide past his point and circled it, the arrival never done)
        var heroTrack = $"label(0);\nstop();\n\n" +
                        $"label({ToCar});\nanim(1);\ngoto_point({outPoint});\ngoto_point({carPoint});\nanim(0);\nbeta(0);\n\nlabel({InCar});\nstop();\n\n" +
                        $"label({FromCar});\nbeta(0);\nanim(1);\ngoto_point({outPoint});\nanim(0);\n\nlabel({OutOfCar});\nstop();\n";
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
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The arcade left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return log; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The arcade left out: {e}")); return log; }

        // ---- saved: the grid after the others, the scene in its slot
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        // (the engine's buffers for one scene's bricks: the room's own bricks, every carpet cell its own)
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
        log.Add($"Island CX's arcade: scene {Scene} (grid {gridNumber}, a room of its own in Island CX's hall {Source}'s container: {carpeted} cells of carpet, " +
                $"{walls} of wall, {rims} rim columns, library {libraryNumber}; {edits.Count} cells), the lift in the north wall (x {LiftX}, its car to z {CarEnd}; " +
                $"up to scene {LiftTo.Scene} for now), {backdrops} pieces of wall, {Machines.Length} machines (entity {entity}), {Cast.Length} people, {model.Actors.Count} actors");
        // (the cabinets' own games' sprites, drawn from the player's own game: ArcadeSprites)
        log.AddRange(ArcadeSprites.Install(gameDirectory));
        return log;
    }
}

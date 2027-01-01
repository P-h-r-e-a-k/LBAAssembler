using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;
using LBAAssembler.Terrain.Temple;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Dome of the Slate made a velodrome (the user, 2026-11-24: "See if you can model a velodrome for the inside of the dome of the slate.
// The dome of the slate on the outside is round, so this would fit a velodrome ... Let's make sure all new 3D assets are rendered to a high
// quality, lots of normals so they are up to the quality of the retail game assets instead of being flat"). The game's room inside the Dome
// (scene 26: a starry void crossed on invisible paths) becomes a round hall with a banked wooden track sunk into its floor.
//
// First a room as the game's own are, a picture cut into bricks with cells under it; now an outside scene, real models all round (the user,
// 2027-01-01: "Let's remodel the velodrome as an outside scene so it's fully 3D, as there's still invisible blocks that stop Twinsen walking
// straight such as past the edge of the seating area, this may help make the cycling better too. We should keep the same basic look of the
// track, as the track already looks really good"). Its oval is the same to a unit -- the laps, the riders' lanes and the race with it -- and
// its colours the room's palette; but it lies along the grid now, not across its diagonal, and the hall is closed all round: the wall, its
// columns and its starry sky, and the dome over them, where the room's picture had cut the near side away.
//
//   - VELO.ILE: one cube's ground, flat, black and low, under everything -- what he walks and rides on is the hall's own shape, worked out by
//     the engine (RACEMOD.CPP VeloDeck, from VELOMAP.TXT: the bowl, the floor, the stands' steps), to the unit as the models have it, and so
//     are its walls (the fence, the stands, the dome's wall): straight and smooth, at any angle. VELO.OBL: the models (DomeVelodrome.Models).
//   - RESS.HQR: its palette -- the rooms' own (entry 42), dark where theirs is hazy -- and its sky (black).
//   - ISLANDS.TXT: scene 26 drawn on VELO. The scene is Citadel Island's as it was, and has the Dome's own place on its holomap (scene 44's).
//
// The hall, round the oval's spine: the infield, low, with a winners' podium and the Dome's name painted on it; a safety band, the blue cote
// d'azur, the boards with their black, red and blue lines, the finish line; the fence on the top edge with a gate in the middle of each
// straight; the floor round it at the straights' top edges, slate tiles; stands behind both straights, SLATE in yellow seats across the far
// ones, the way in through the middle of the near ones; the dome's two doors (the way in from outside, and the game's back door to the
// slate's garden).
internal static partial class DomeVelodrome
{
    public const int Scene = 26, Outside = 44;
    public const string FileStem = "VELO", IleFile = FileStem + ".ILE", OblFile = FileStem + ".OBL";
    private const int Size = 64;
    private const double Cell = 512, IRt2 = 0.70710678118654752, HalfPi = Math.PI / 2;
    private const double Xc = 32 * Cell, Zc = 32 * Cell;
    // The oval's own frame, in which everything here is given: `a` along its straights, `b` across them to the near side (where the way in is).
    // (Ax, Az) is a's way in the scene, (-Az, Ax) b's
    private const double Ax = -1, Az = 0;
    private static (double X, double Z) World(double a, double b) => (Xc + a * Ax - b * Az, Zc + a * Az + b * Ax);
    private static (double A, double B) Local(double x, double z) => ((x - Xc) * Ax + (z - Zc) * Az, (z - Zc) * Ax - (x - Xc) * Az);
    // the floors: the infield's and the hall's round the bowl (at the straights' top edges)
    private const double FIn = 256, FOut = 1536;
    // the oval: its straights' half length; from its spine the infield, the safety band, the cote d'azur, the boards
    private const double Lu = 14.5 * Cell;
    private const double R0 = 4.0 * Cell, R1 = 5.4 * Cell, R2 = 9 * Cell * IRt2, Wd = 10 * Cell * IRt2, R3 = R2 + Wd, Ft = 128;
    // the banking: the straights' 19.5 degrees, the turns' 42 at their apex, the turns' boards curving up a little
    private const double TanS = 0.35355339059327373, TanT = 0.9004040442978399, Kc = 0.15, Fillet = 110;
    // the fence on the top edge: a kickboard, posts, two rails; a gate in the middle of each straight
    private const double KickH = 260, Rail1 = 560, Rail2 = 960, RailR = 28, PostH = 1000, PostHalf = 30, PostGap = 880, GateHalf = 1.4 * Cell;
    // the stands behind the straights: a walkway, then the rows (each `Side` the sign of its b, from A0 to A1 along)
    private const double Walkway = 5 * Cell * IRt2 - Ft + 8, StandFront = R3 + Ft + Walkway, RowD = 640, RowR = 320, StandHalf = 19 * Cell * IRt2 - 8, SeatPitch = 460, SeatHalf = 180;
    private const int Rows = 8;
    private const double Aisle = 2200;
    private sealed record StandAt(string Name, int Side, double A0, double A1, string Word);
    private static readonly StandAt[] Stands =
    {
        new("the far stands", -1, -StandHalf, StandHalf, "SLATE"), new("the near stands, left", 1, -StandHalf, -Aisle, ""), new("the near stands, right", 1, Aisle, StandHalf, ""),
    };
    // the dome's wall round the hall, its columns
    private const double Rw = 30.5 * Cell, Hw = 6300, ColR = 175, ColAt = Rw - 70;
    private const double Ycap = FOut + 3900, BaseTop = FOut + 640;
    // the doors: the way in from outside (the scene's -z end, in the middle of the near side) and the game's back door to the slate's garden
    // (its -x end) -- shut, a pair of wooden doors in its arch (the user, 2026-11-24: "The slate is already given at the start of the citadel 2
    // race"; the garden is the slate keeper's, its only way out his reward's, scene 44's actor 3)
    private static readonly double[] DoorAngles = { -HalfPi, Math.PI };
    private const int Shut = 1;
    private const double DoorHalf = 512, DoorRise = 1700, Recess = Cell - 120, ShutDepth = 90;
    // the podium across the infield's middle, its steps two cells square: the winner's in the middle, the second's to its left, the third's
    private static readonly (double A, double High)[] Podium = { (0, 512), (-1024, 256), (1024, 256) };
    private const double PodiumHalf = Cell;
    // the finish line across the far straight, the 200 m line across the near
    private const double FinishA = 3.5 * Cell, LineA200 = -3.5 * Cell;

    // where Twinsen comes in (from outside: inside the main door) and the actors' places
    public static readonly (int X, int Y, int Z) Arrival = ((int)Xc, (int)FOut, (int)(Zc - Rw + 1100));
    // (the outside door's own: the engine takes off where in its zone he stepped, up to a cell each way -- GereZoneChangeCube --
    // so half a cell across and a cell back, never in the way out's zone, 700 deep)
    private static readonly (int X, int Y, int Z) ArrivalInfo = (Arrival.X + 256, Arrival.Y, Arrival.Z + 512);
    private static (int X, int Y, int Z) AtOval(double a, double b, double y) { var (x, z) = World(a, b); return ((int)Math.Round(x), (int)y, (int)Math.Round(z)); }

    // ================================================================================================= the bowl
    private static double Bank(double psi) { var c = Math.Cos(psi); return c <= 0 ? 0 : c * Math.Sqrt(c); }

    // the boards' height at a distance from the spine (and its slope across), where the banking is `w` of the way to the turns' apex
    private static double Deck(double d, double w, out double slope)
    {
        double tan = TanS + (TanT - TanS) * w, k = Kc * w;
        double s = Math.Min(d - R2, Wd), f, fp;
        if (s <= -Fillet) { f = 0; fp = 0; }
        else if (s < Fillet) { f = (s + Fillet) * (s + Fillet) / (4 * Fillet); fp = (s + Fillet) / (2 * Fillet); }
        else { f = s; fp = 1; }
        if (d - R2 > Wd) fp = 0;
        slope = tan * fp * (1 + 2 * k * f / Wd);
        return FIn + tan * (f + k * f * f / Wd);
    }
    private static double TopEdge(double w) => Deck(R3, w, out _);

    // a place's distance from the oval's spine, the way it is out from the end of it (0 the turn's apex, a quarter turn the straights), and how
    // far it is past the straights' end (negative: along them)
    private static void Oval(double a, double b, out double d, out double psi, out double ea)
    {
        ea = Math.Abs(a) - Lu;
        if (ea <= 0) { d = Math.Abs(b); psi = b >= 0 ? HalfPi : -HalfPi; }
        else { d = Math.Sqrt(ea * ea + b * b); psi = Math.Atan2(b, ea); }
    }

    // ================================================================================================= into the game
    // the cube the Dome itself stands in on Citadel Island (scene 44's: the holomap's place), the hall's light and its far plane
    private const int CubeX = 6, CubeZ = 8, NormalLight = 12, StartZFog = 36000, ClipZFar = 48000, NoBoxTop = -32000, SkyHigh = 30000, DontReadjust = 1;
    private const string LookIsland = "CITADEL.ILE";
    // the game's rooms' palette (RESS.HQR, the engine's RESS_XPL00: AMBIANCE.CPP ChoicePalette)
    private const int RoomsPalette = 42;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var lookPath = Path.Combine(gameDirectory, LookIsland);
        if (!File.Exists(scenePath) || !File.Exists(ressPath) || !File.Exists(lookPath)) return log;
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Scene) || !store.SceneExists(Outside)) { log.Add($"The Dome's velodrome left out: no scene {Scene} or {Outside}"); return log; }
        var room = store.Load(Scene);
        if (room.Hero.X == Arrival.X && room.Hero.Y == Arrival.Y && room.Hero.Z == Arrival.Z) { log.Add("The Dome's velodrome: in already"); return log; }
        if (room.Actors.Count != 6 || room.Zones.Count(z => z.Type == 0 && z.Num == Outside) != 2) { log.Add($"The Dome's velodrome left out: scene {Scene} isn't the game's Dome of the Slate"); return log; }
        var outside = store.Load(Outside);

        // ---- the scenes: an outside one in the Dome's own cube, its door in its wall, its actors on its floor; outside, the way in arriving
        // inside the door
        var errors = new List<string>();
        byte[]? Rebuilt(int scene, SceneModel model)
        {
            var built = SceneScripts.Load(SceneSerializer.Write(model), scene).Build();
            if (!built.Ok) { errors.AddRange(built.Errors.Select(e => $"scene {scene}: {e}")); return null; }
            return built.Record;
        }
        room.CubeMode = 1; room.LabyrinthMode = 0; room.CubeX = CubeX; room.CubeY = CubeZ;
        var exits = room.Zones.Where(z => z.Type == 0 && z.Num == Outside).ToList();
        // (the game's: the first its back door, to the slate's garden -- shut now, no way through; the second the way out by the way in)
        var mainInfo = exits[1].Info;
        room.Zones.RemoveAll(z => z.Type == 0 && z.Num == Outside);
        for (var i = 0; i < DoorAngles.Length; i++)
        {
            if (i == Shut) continue;
            double cx = Math.Cos(DoorAngles[i]), cz = Math.Sin(DoorAngles[i]);
            // (the doorway: from in front of the wall to its back, across the door less a little)
            var corners = new List<(double X, double Z)>();
            foreach (var o in new[] { Rw - 400, Rw + Recess - 10 })
                foreach (var t in new[] { -(DoorHalf - 80), DoorHalf - 80 })
                    corners.Add((Xc + cx * o - cz * t, Zc + cz * o + cx * t));
            room.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Outside,
                X0 = (int)corners.Min(c => c.X), X1 = (int)corners.Max(c => c.X), Z0 = (int)corners.Min(c => c.Z), Z1 = (int)corners.Max(c => c.Z),
                Y0 = (int)FOut - 100, Y1 = (int)FOut + 2000,
                Info = (int[])mainInfo.Clone(),
            });
        }
        (room.Hero.X, room.Hero.Y, room.Hero.Z) = Arrival;
        // (the clover box on the winners' step; the three pots: either end of the infield and by the way in)
        void Place(int actor, (int X, int Y, int Z) at) { var a = room.Actors[actor]; (a.X, a.Y, a.Z) = at; }
        Place(2, AtOval(Podium[0].A, 0, FIn + Podium[0].High));
        Place(3, AtOval(-Lu - 1000, 0, FIn));
        Place(4, AtOval(Lu + 1000, 0, FIn));
        Place(5, AtOval(1500, R3 + Ft + 2600, FOut));
        // (the riders' and the tents' bodies first: an entity of their own, CitadelProps.InstallVelodrome)
        var (veloEntity, veloLog) = Citadel.CitadelProps.InstallVelodrome(gameDirectory);
        log.Add(veloLog);
        var veloMap = People(room, veloEntity);
        var roomRecord = Rebuilt(Scene, room);
        var door = outside.Zones.Where(z => z.Type == 0 && z.Num == Scene).ToList();
        if (door.Count == 1)
        {
            // (kept at the floor's height: the ground the game would set him on is the black one under it)
            var info = door[0].Info.ToArray();
            if (info.Length < 8) Array.Resize(ref info, 8);
            (info[0], info[1], info[2], info[6]) = (ArrivalInfo.X, ArrivalInfo.Y, ArrivalInfo.Z, DontReadjust);
            door[0].Info = info;
        }
        else errors.Add($"scene {Outside}: {door.Count} doors into the Dome, not one");
        var outsideRecord = Rebuilt(Outside, outside);
        if (roomRecord is null || outsideRecord is null || errors.Count > 0) { log.Add($"The Dome's velodrome left out: {string.Join("; ", errors)}"); return log; }

        // ---- its look: the rooms' palette with an island's tables, a black sky (read here: the riders' entity above is in RESS.HQR too)
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var ress = HqrFile.Parse(File.ReadAllBytes(ressPath));
        var rooms = ress.Read(RoomsPalette);
        var palette = rooms.AsSpan(TemplePalette.PaletteAt, 768).ToArray();
        var paletteEntry = ress.Count;
        ress.Add(Dark(rooms));
        var skyEntry = ress.Count;
        ress.Add(new byte[256 * 256]);

        // ---- the models on their black ground
        var parts = Model(palette);
        var island = Ground(lookPath);
        var cube = island.CubeAt(CubeX, CubeZ)!;
        var bodies = new List<byte[]> { RaceTrackPipes.Write(new List<Vector3> { Vector3.Zero }, new List<Face>(), lit: false) };
        var sun = SkatePark.ParkLight.Sun(cube.AlphaLight, cube.BetaLight);
        int faces = 0, points = 0;
        foreach (var part in parts)
            foreach (var (corners, polygons, textures, hides) in part.Bodies)
            {
                if (hides is { } way) veloMap.Add(FormattableString.Invariant($"hide {cube.Decors.Count} {way.A:0.#####} {way.B:0.#####} {way.R:0}"));
                var body = ToBody(corners, polygons, textures, sun, out var at, out var low, out var high);
                var decor = IslandDecors.Blank(bodies.Count | part.Page.Number << IslandFile.DecorPageShift, (int)at.X, (int)at.Y, (int)at.Z);
                // (drawn only: what stops him is the engine's own -- VELOMAP.TXT's hall)
                (decor.XMin, decor.XMax, decor.ZMin, decor.ZMax, decor.YMin, decor.YMax) = ((int)low.X, (int)high.X, (int)low.Z, (int)high.Z, (int)low.Y, NoBoxTop);
                cube.Decors.Add(decor);
                bodies.Add(body.Write());
                faces += polygons.Count; points += corners.Count;
            }
        if (cube.Decors.Count > IslandDecors.MaxPerCubeOwnEngine) { log.Add($"The Dome's velodrome left out: {cube.Decors.Count} models, the engine's cube holds {IslandDecors.MaxPerCubeOwnEngine}"); return log; }
        island.ObjectPages.Clear();
        island.ObjectPages.AddRange(new[] { boards, marks, slate, stars, vault, things }.OrderBy(p => p.Number).Select(p => p.Texels));

        // ---- the files
        var ilePath = Path.Combine(gameDirectory, IleFile);
        island.Save(ilePath);
        if (File.Exists(ilePath + ".bak")) File.Delete(ilePath + ".bak");
        File.WriteAllBytes(Path.Combine(gameDirectory, OblFile), PolarIsland.Hqr(bodies));
        File.WriteAllBytes(ressPath, ress.ToBytes());
        var islandsPath = Path.Combine(gameDirectory, "ISLANDS.TXT");
        var lines = File.Exists(islandsPath) ? File.ReadAllLines(islandsPath).Where(l => !l.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(FileStem)).ToList() : new List<string>();
        lines.Add("# the Dome of the Slate's velodrome (LBA Assembler, Terrain/DomeVelodrome)");
        lines.Add($"scene {Scene} {FileStem}");
        lines.Add($"palette {FileStem} {paletteEntry}");
        lines.Add($"sky {FileStem} {skyEntry}");
        File.WriteAllLines(islandsPath, lines);
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        scenes.SetStored(Scene + 1, roomRecord);
        scenes.SetStored(Outside + 1, outsideRecord);
        var largest = BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0));
        if (Math.Max(roomRecord.Length, outsideRecord.Length) > largest)
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, Math.Max(roomRecord.Length, outsideRecord.Length)); scenes.SetStored(0, size); }
        File.WriteAllBytes(scenePath, scenes.ToBytes());
        File.WriteAllLines(Path.Combine(gameDirectory, "VELOMAP.TXT"), veloMap);
        log.Add($"The Dome of the Slate's velodrome (scene {Scene}): {IleFile} and {OblFile}, cube ({CubeX}, {CubeZ}), {bodies.Count - 1} models ({points} points, {faces} faces) in {clock.Elapsed.TotalSeconds:0.0} s: " +
                $"{string.Join(", ", parts.Select(p => $"{p.Name} {p.Bodies.Sum(b => b.Faces.Count)}"))}; RESS.HQR {paletteEntry} its palette, {skyEntry} its sky; the way in from scene {Outside} " +
                $"arrives at ({ArrivalInfo.X}, {ArrivalInfo.Y}, {ArrivalInfo.Z}) less where in its door he was");
        log.Add($"the velodrome's people: {Citadel.CitadelProps.RiderCount} riders round two lanes (VELOMAP.TXT, RACEMOD.CPP VeloFrame), " +
                $"{Talkers.Count - Citadel.CitadelProps.RiderCount} more -- the teams in the infield, people round the hall");
        return log;
    }

    // The rooms' palette as it is, its shades too, with the dark in place of its haze: black where nothing is drawn, and under the sky's (an
    // island's palette entry, as TemplePalette has it)
    private static byte[] Dark(byte[] rooms)
    {
        var pal = new int[256, 3];
        for (var i = 0; i < 256; i++) for (var k = 0; k < 3; k++) pal[i, k] = rooms[TemplePalette.PaletteAt + i * 3 + k];
        var dark = TemplePalette.Tables(rooms, pal, TemplePalette.FogColour, ramps: true);
        // (the near light's sixteen rows and the see-through table the rooms' own)
        rooms.AsSpan(TemplePalette.FogAt, 16 * 256).CopyTo(dark.AsSpan(TemplePalette.FogAt));
        for (var row = 0; row < 256; row++) dark[TemplePalette.FogAt + row * 256] = 0;
        rooms.AsSpan(TemplePalette.TranspAt, 65536).CopyTo(dark.AsSpan(TemplePalette.TranspAt));
        return dark;
    }

    // A part's corners and faces as a body of the island's, about its own middle (`at`): each corner's light baked into its normal (as the
    // skate park's: SkatePark.ParkLight.Normals -- the engine's level is the sun's way times the normal, whatever way the face looks)
    private static Body ToBody(List<Corner> corners, List<Face> faces, List<uint> textures, Vector3 sun, out Vector3 at, out Vector3 low, out Vector3 high)
    {
        var places = corners.Select(c => { var (x, z) = World(c.A, c.B); return new Vector3((float)Math.Round(x), (float)Math.Round(c.Y), (float)Math.Round(z)); }).ToList();
        low = places.Aggregate(Vector3.Min); high = places.Aggregate(Vector3.Max);
        var middle = new Vector3(MathF.Round((low.X + high.X) / 2), MathF.Round((low.Y + high.Y) / 2), MathF.Round((low.Z + high.Z) / 2));
        at = middle;
        var header = new byte[96];
        header[0] = 0x10;
        // (drawn close to the camera -- Palace.BrickBuilding.CloseFlag -- not cut at the near plane, 3,000 off)
        header[1] = (byte)(Palace.BrickBuilding.CloseFlag >> 8);
        var raw = new Vector3[corners.Count];
        System.Threading.Tasks.Parallel.For(0, raw.Length, i =>
        {
            var c = corners[i];
            var level = c.Level >= 0 ? c.Level : LevelOf(LightAt(c.A, c.Y, c.B, c.Na, c.Ny, c.Nb));
            // (kept off the edge between two of the engine's shades -- a whole number here -- where a flat floor's light, the same all over,
            // came out as one shade or the other in triangles)
            var shade = Math.Floor(level + 0.5);
            level = shade + 0.15 + 0.7 * (level + 0.5 - shade) - 0.5;
            raw[i] = sun * (float)((level * 256 + 128) * 65536 / 15360);
        });
        return new Body
        {
            Game = 2, Static = true, Lit = true, Header = header, Vertices = places.Select(p => p - middle).ToList(), LimitOverride = Body.RacingLimit,
            Bones = new List<Bone> { new(0, places.Count, 0, -1, new byte[8]) }, Faces = faces, Textures = textures.ToArray(), RawNormals = raw,
        };
    }

    // The ground under it all: one cube, flat at the bottom; each square of it in the colour of what stands over it -- where two models meet the
    // engine leaves a dot open here and there, and black ones showed on the boards -- and black
    // toward the wall and outside it, where a view from behind the wall sees the ground past the floor's edge
    private static readonly (double To, Paint Paint)[] Under = { (R0, new(8, 5)), (R1, new(3, 9)), (R2, new(12, 12)), (R3 - 1500, new(6, 11)) };
    private const double UnderTo = 12000;
    private static readonly Paint UnderFloor = new(11, 9);
    private static IslandFile Ground(string lookPath)
    {
        var source = IslandFile.Load(lookPath);
        var island = IslandFile.Parse(IslandScaler.NewFile(source, new List<(int X, int Z)> { (CubeX, CubeZ) }), IleFile);
        var settings = source.Cubes.Values.Where(c => c.HasPolygons).OrderByDescending(c => c.Heights.Count(h => h > 0)).First();
        var cube = island.CubeAt(CubeX, CubeZ)!;
        cube.Info = (int[])settings.Info.Clone();
        // (the lamps' way: the people's light)
        var (x, z) = World(Lamps.A, Lamps.B);
        cube.AlphaLight = (int)Math.Round(Math.Asin(Lamps.Y) * 2048 / Math.PI);
        cube.BetaLight = (int)Math.Round(Math.Atan2(-(x - Xc), z - Zc) * 2048 / Math.PI) & 4095;
        cube.Info[IslandCube.InfoNbDecors] = 0; cube.Info[IslandCube.InfoSkyY] = SkyHigh;
        cube.Info[IslandCube.InfoStartZFog] = StartZFog; cube.Info[IslandCube.InfoClipZFar] = ClipZFar;
        cube.BitField = 0xFFFF;
        for (var i = 6; i < IslandCube.InfoSize; i++) cube.Info[i] = -1;
        Array.Clear(cube.Heights);
        island.GroundPages.Clear();
        var page = new byte[256 * 256];
        // (a square of 32 a colour: black, the oval's from the infield out, the floor's)
        void Square(int n, Paint paint) { for (var v = 0; v < 32; v++) page.AsSpan(v * 256 + n * 32, 32).Fill(Index(paint)); }
        for (var n = 0; n < Under.Length; n++) Square(n + 1, Under[n].Paint);
        Square(Under.Length + 1, UnderFloor);
        page.CopyTo(island.GroundTexture, 0);
        var land = new IslandPolygon(0).With(bank: 1, texFlag: 3, polyFlag: 0, sampleStep: 2);
        for (var v = 0; v < IslandCube.Cells; v++)
            for (var u = 0; u < IslandCube.Cells; u++)
                for (var half = 0; half < 2; half++)
                {
                    var (a, b) = Local((u + 0.5) * Cell, (v + 0.5) * Cell);
                    Oval(a, b, out var d, out _, out _);
                    var square = Array.FindIndex(Under, q => d < q.To) + 1;
                    if (square == 0) square = Under.Length + 1;
                    if (Math.Sqrt(a * a + b * b) > UnderTo) square = 0;
                    var index = IslandGround.TextureIndexFor(cube, IslandGround.TileDefinition(square * 32, 0, 32, 32, false, half));
                    cube.SetPolygon(u, v, half, island.WithGroundTexture(land, 0, index).Raw);
                }
        for (var i = 0; i < cube.Intensity.Length; i++) cube.Intensity[i] = NormalLight;
        return island;
    }

    // ================================================================================================= the people
    // The user, 2026-11-24: "We need to add some NPCs to the velodrome to bring it to life, perhaps some people riding laps, and their
    // support team, and generally just people around". Riders round the boards (two teams' pairs, each pair in its lane, the outer one
    // a little faster: the engine carries them, VELOMAP.TXT); each team's tent in the infield's far half with its kit, a coach by the
    // finish line, a mechanic at the repair stand, a soigneur with the bag; people along the walkway behind the fence and on the near
    // floor. Who each one is goes to the story (Talkers: RaceTrackStory.VelodromeTalk gives each a line).
    public static readonly List<(int Actor, string Who)> Talkers = new();
    // the lanes: how far out from the oval's spine, on the boards (the lower the slower)
    private static readonly double[] Lanes = { R2 + 0.22 * Wd, R2 + 0.5 * Wd };
    // each rider: its lane, its pace (units a second), how far along the lane it starts, its team's speech colour
    private static readonly (int Lane, int Speed, double Start, string Who)[] Riders =
    {
        (0, 5600, 0.10, "RiderComets"), (0, 5600, 0.08, "RiderComets2"), (1, 6300, 0.60, "RiderExpress"), (1, 6300, 0.58, "RiderExpress2"),
    };
    // a pedal turn's part a body each this far ridden (a turn of the cranks about 3,600 along)
    private const int Cadence = 600;
    // the race's laps, and its racers' paces (units a second): a lap of lane 0 about 55,200, of lane 1 about 61,500 -- the racers' about
    // 10.7 and 11.0 seconds, their three laps from the line 33.3. Twinsen's bike (RACEMOD.CPP's RACEBIKE.INC) pedalled all the way, low on
    // the boards where the race puts him, tops out near 5,300 and takes 31.3: first by two seconds; a line higher up the banking is longer
    // (a second for every 280 further out, over the three laps), and a stop or a touch of the fence costs the race
    private const int RaceLaps = 3;
    private static readonly (string Who, int Pace)[] RacePaces = { ("RiderComets2", 5175), ("RiderExpress", 5780), ("RiderExpress2", 5600) };
    private static int BetaTo(double dx, double dz) => (int)Math.Round(Math.Atan2(dx, dz) * 2048 / Math.PI) & 4095;
    // facing across the oval: towards the spine from the far side (+b), from the near side (-b); along it (+a, -a)
    private static readonly int FacingDown = BetaTo(-Az, Ax), FacingUp = BetaTo(Az, -Ax), FacingRight = BetaTo(Ax, Az), FacingLeft = BetaTo(-Ax, -Az);

    // a lane round the oval, anticlockwise as velodromes are ridden: the far straight right to left, round the left turn, the near
    // straight left to right, round the right turn; a point every LaneStep, each with the boards' height and the rider's lean into the
    // turn (the banking's share of the apex's, as the game's angle)
    private const double LaneStep = 300;
    private static List<(int X, int Y, int Z, int Lean)> LanePoints(double d)
    {
        var points = new List<(int, int, int, int)>();
        void Add(double a, double b)
        {
            var (x, z) = World(a, b);
            Oval(a, b, out var dd, out var psi, out _);
            var w = Bank(psi);
            var y = Deck(dd, w, out _);
            points.Add(((int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(z), (int)Math.Round(w * Math.Atan(TanT) * 2048 / Math.PI)));
        }
        var straight = (int)Math.Ceiling(2 * Lu / LaneStep);
        var turn = (int)Math.Ceiling(Math.PI * d / LaneStep);
        for (var i = 0; i < straight; i++) Add(Lu - 2 * Lu * i / straight, -d);
        for (var i = 0; i < turn; i++) { var phi = -Math.PI / 2 - Math.PI * i / turn; Add(-Lu + d * Math.Cos(phi), d * Math.Sin(phi)); }
        for (var i = 0; i < straight; i++) Add(-Lu + 2 * Lu * i / straight, d);
        for (var i = 0; i < turn; i++) { var phi = Math.PI / 2 - Math.PI * i / turn; Add(Lu + d * Math.Cos(phi), d * Math.Sin(phi)); }
        return points;
    }

    private static List<string> People(SceneModel room, int entity)
    {
        Talkers.Clear();
        var map = new List<string> { $"scene {Scene}" };
        // (the bowl's shape, for Twinsen on the bike: the engine carries him on the boards' own height -- the cells' collision, steps of whole
        // layers on the turns, bounced him up and down and stopped him at the bends, the user, 2026-11-25; RACEMOD.CPP VeloBike, Deck here)
        map.Add(FormattableString.Invariant($"bowl {Xc} {Zc} {Lu} {R0} {R2} {Wd} {R3} {Ft} {Fillet} {TanS} {TanT} {Kc} {FIn} {FOut} {GateHalf}"));
        // (its straights' way; the hall round it: the dome's wall, in front of its columns, the doorway's half width and how far back it goes; the
        // stands, each its side, its ends, its front, its rows' depth, rise and number: what he walks on and into, RACEMOD.CPP)
        map.Add(FormattableString.Invariant($"axis {Ax} {Az}"));
        map.Add(FormattableString.Invariant($"hall {Rw - 300} {DoorHalf} {Rw + Recess}"));
        map.AddRange(Podium.Select(s => FormattableString.Invariant($"step {s.A - PodiumHalf} {s.A + PodiumHalf} {-PodiumHalf} {PodiumHalf} {FIn + s.High}")));
        map.AddRange(Stands.Select(s => FormattableString.Invariant($"stand {s.Side} {s.A0} {s.A1} {StandFront} {RowD} {RowR} {Rows}")));
        var lanes = Lanes.Select(LanePoints).ToList();
        for (var k = 0; k < lanes.Count; k++)
        {
            map.Add($"lane {k}");
            map.AddRange(lanes[k].Select(p => $"p {p.X} {p.Y} {p.Z} {p.Lean}"));
        }
        int Add(SceneActorModel a, string who)
        {
            a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            var index = SceneOps.AddActor(room, a);
            if (who.Length > 0) Talkers.Add((index, who));
            return index;
        }
        int Prop(int generic, (int X, int Y, int Z) at, int beta, string who = "")
        {
            var a = Citadel.CitadelProps.Actor(generic, at.X, at.Y, at.Z, beta);
            a.Move = 0;
            return Add(a, who);
        }
        // (the velodrome's own bodies' entity's: the riders, the tents)
        int Own(int generic, (int X, int Y, int Z) at, int beta, string who = "")
        {
            var a = Citadel.CitadelProps.Actor(generic, at.X, at.Y, at.Z, beta);
            a.Entity = entity; a.Move = 0;
            return Add(a, who);
        }
        // the riders: the engine moves them (no move of their own), each body its first pedalling one
        var riderActors = new Dictionary<string, int>();
        for (var r = 0; r < Riders.Length && entity >= 0; r++)
        {
            var lane = lanes[Riders[r].Lane];
            var length = 0.0;
            for (var i = 0; i < lane.Count; i++) { var (p, q) = (lane[i], lane[(i + 1) % lane.Count]); length += Math.Sqrt(Sq(q.X - p.X) + Sq(q.Y - p.Y) + Sq(q.Z - p.Z)); }
            var start = lane[(int)(Riders[r].Start * lane.Count) % lane.Count];
            var actor = Own(Citadel.CitadelProps.RiderBody(r, 0), (start.X, start.Y, start.Z), 0, Riders[r].Who);
            riderActors[Riders[r].Who] = actor;
            map.Add($"rider {actor} {Riders[r].Lane} {Riders[r].Speed} {(int)(Riders[r].Start * length)} {Citadel.CitadelProps.RiderBody(r, 0)} {Citadel.CitadelProps.RiderPhases} {Cadence}");
        }
        // the race the Comets' owner asks Twinsen to ride in his injured rider's place (RaceTrackStory.SpannerChain; RACEMOD.CPP VeloRaceFrame):
        // on Q_SPANNER's RaceOn, three laps from the finish line, the Comets' other rider and the Express's two at their race paces -- about
        // Twinsen's own on the bike flat out (some 5,200 a second; the outer lane some 6,400 longer a lap), the injured rider sitting it out
        if (riderActors.Count == Riders.Length)
        {
            map.Add($"race {RaceTrackStory.QSpanner} {RaceTrackStory.SpannerRaceOn} {RaceTrackStory.SpannerRaceWon} {RaceTrackStory.SpannerRaceLost} {RaceLaps} {(int)(Lu - FinishA)}");
            foreach (var (who, pace) in RacePaces) map.Add($"racer {riderActors[who]} {pace}");
            map.Add($"sitout {riderActors["RiderComets"]}");
        }
        // the teams' tents in the infield's far half, their kit: the Comets' bike up on the repair stand, crates and a keg of water
        const double TentA = 4400, TentB = -950, KitB = 250;
        if (entity >= 0)
        {
            Own(Citadel.CitadelProps.TeamTentRed, AtOval(-TentA, TentB, FIn), 0);
            Own(Citadel.CitadelProps.TeamTentBlue, AtOval(TentA, TentB, FIn), 0);
        }
        var stand = AtOval(-TentA, KitB, FIn);
        Prop(Citadel.CitadelProps.RepairStand, stand, FacingRight);
        Prop(Citadel.CitadelProps.RepairBike, (stand.X, stand.Y + Citadel.CitadelProps.StandHigh - 520, stand.Z), FacingDown);
        Prop(Citadel.CitadelProps.Crate, AtOval(-TentA - 700, TentB + 200, FIn), FacingDown);
        Prop(Citadel.CitadelProps.Crate, AtOval(TentA + 650, TentB + 250, FIn), FacingDown);
        Prop(Citadel.CitadelProps.Keg, AtOval(TentA - 600, TentB + 300, FIn), FacingDown);
        // the people: (who, entity, its body, its animation -- the game's own: the ferry quetch's look at his watch for the coach's stopwatch,
        // the neighbour's hand shading his eyes and his crouch at the stand, the grobo's trumpeting, the teacher's clapping; none that walks
        // them off, as the neighbour's flag-waving and the child's skipping did -- where, facing)
        // (the far walkway's fans at the rails, leaning on them: the lane behind them clear)
        const double FanOut = 330;
        var people = new (string Who, int Entity, int Body, int Anim, (int X, int Y, int Z) At, int Beta)[]
        {
            ("CometsCoach", 39, 0, 0, AtOval(FinishA, -(R0 - 350), FIn), FacingUp),
            ("ExpressCoach", 111, 0, 0, AtOval(-FinishA, -(R0 - 350), FIn), FacingUp),
            ("Mechanic", 41, 0, 205, AtOval(-TentA + 520, KitB + 120, FIn), FacingLeft),
            ("Soigneur", 35, 0, 0, AtOval(TentA - 500, KitB, FIn), FacingDown),
            ("FanFlag", 41, 55, 204, AtOval(-2600, -(R3 + Ft + FanOut), FOut), FacingDown),
            ("FanGrobo", 33, 0, 189, AtOval(3300, -(R3 + Ft + FanOut + 40), FOut), FacingDown),
            ("FanGirl", 29, 45, 0, AtOval(-5400, -(R3 + Ft + FanOut), FOut), FacingDown),
            ("FanChild", 88, 0, 0, AtOval(5500, -(R3 + Ft + FanOut), FOut), FacingDown),
            ("FanTeacher", 89, 0, 295, AtOval(-2000, R3 + Ft + 900, FOut), FacingUp),
            ("FanSphero", 28, 43, 0, AtOval(2600, R3 + Ft + 900, FOut), FacingUp),
            // (the Comets' owner, the Desert's spanner's -- RaceTrackStory.SpannerChain: in front of the podium, 3,600 from each coach and
            // further from the rest, so that no Action has two answers)
            ("CometsOwner", 101, 0, 0, AtOval(0, PodiumHalf + 940, FIn), FacingDown),
        };
        foreach (var p in people)
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, p.At.X, p.At.Y, p.At.Z, p.Entity);
            // (the record's body a signed byte, as the game's own scenes have it)
            a.Body = (sbyte)p.Body; a.Anim = p.Anim; a.Beta = p.Beta; a.Flags = 0x1000; a.CoulObj = RaceTrackStory.DefaultVoice; a.Armor = 51; a.LifePoints = -1; a.Move = 0;
            Add(a, p.Who);
        }
        return map;
    }
    private static double Sq(double v) => v * v;
}

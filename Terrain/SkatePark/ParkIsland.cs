using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Polar;

namespace LBAAssembler.Terrain.SkatePark;

// The Wannies' mine skate park as an island of its own (ParkDesign; milestone 4 of the park -- E:/dump/TEMP/nov30/skate/M4_park_spec.md):
//   - PARK.ILE: its two cubes' ground (ParkTerrain); PARK.OBL its bodies (none yet but the empty one).
//   - RESS.HQR: its palette (ParkPalette: the Wannies' with the park's colours and a black fog) and its sky (black), two entries added at
//     the file's end.
//   - ISLANDS.TXT: its two scenes drawn on PARK (the engine's SceneIslandFile), in that palette under that sky (its palette and sky lines,
//     EXTFUNC.CPP SceneIslandLook) -- island 6's otherwise: the Wannies' holomap and people.
//   - SCENE.HQR: the scenes, West and East (the street side, the Pit): the header of the Wannies' outside scene (99) with the mine's own
//     music and sounds (its second room's, 100), nobody but Twinsen and the engine's Zoe placeholder; a cube-change zone along the edge
//     they share. The mine's entrance (122) leads into the park at the lift landing in place of the second room, the temple (117) back to
//     the park's temple landing in place of the room before it (112), and the park's lift and the temple's door lead back to them.
//   - SKATEPARK.TXT: the park's scenes for the skate engine (RACESKATE.CPP, its shapes to come with the park's ramps).
internal static class ParkIsland
{
    public const string FileStem = "PARK", IleFile = FileStem + ".ILE", OblFile = FileStem + ".OBL";
    public const int IslandByte = 6, West = 403, East = 404;
    private const int OutsideScene = 99, MineMusicScene = 100, MineEntrance = 122, Temple = 117, SecondRoom = 100, TempleWay = 112;
    // where the second room's door left Twinsen in the entrance, and the room before the temple's left him in the temple
    private static readonly int[] EntranceArrival = { 14848, 2048, 9216 }, TempleArrival = { 6144, 768, 11776 };
    private const int Side = 32768, Edge = 512, Near = 512, Far = Side - 1024, ZoneTop = 32000, NoBoxTop = -32000;

    public static int SceneOf(double x) => x < 64 ? West : East;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        foreach (var s in new[] { West, East })
            if (s + 1 < scenes.Count && !scenes.IsEmpty(s + 1)) { log.Add($"The skate park left out: scene {s} is already another part of the build's"); return log; }
        if (MineEntrance + 1 >= scenes.Count || scenes.IsEmpty(MineEntrance + 1) || !File.Exists(Path.Combine(gameDirectory, ParkTerrain.LookIsland + ".ILE")))
        { log.Add("The skate park left out: no mine entrance (scene 122) or no Wannies island"); return log; }

        // ---- the look and the ground
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var palette = ParkPalette.Build(HqrArchive.Open(ressPath).Read(ParkPalette.Source));
        var design = ParkDesign.Build();
        var terrain = ParkTerrain.Build(gameDirectory, design, palette.Palette, IleFile);
        log.AddRange(terrain.Log);
        // (the big pieces -- milestone 4.2: ParkModels -- island objects in the east cube, their textures on the object atlas)
        var models = ParkModels.Build(terrain.Island.ObjectTexture, palette.Palette);
        log.AddRange(models.Log);
        var bodies = new List<byte[]> { RaceTrackPipes.Write(new List<Vector3> { Vector3.Zero }, new List<LbaBodyStudio.Face>(), lit: false) };
        var entryOf = new Dictionary<LbaBodyStudio.Body, int>(ReferenceEqualityComparer.Instance);
        var eastCube = terrain.Island.CubeAt(ParkDesign.CubeX0 + 1, ParkDesign.CubeZ0)!;
        var westCube = terrain.Island.CubeAt(ParkDesign.CubeX0, ParkDesign.CubeZ0)!;
        // (each piece a body of its own: the park's light at its own place baked into its points -- ParkLight)
        var sun = ParkLight.Sun(westCube.AlphaLight, westCube.BetaLight);
        foreach (var piece in models.Pieces)
        {
            piece.Body.RawNormals = ParkLight.Normals(piece.Body, piece.X + (piece.West ? 0 : 64 * 512), piece.Y, piece.Z, piece.Beta, sun);
            var entry = bodies.Count;
            bodies.Add(piece.Body.Write());
            piece.Body.RawNormals = null;
            var decor = IslandDecors.Blank(entry | ParkModels.PageOf(piece.Body) << IslandFile.DecorPageShift, piece.X, piece.Y, piece.Z, piece.Beta);
            (decor.XMin, decor.XMax, decor.ZMin, decor.ZMax, decor.YMin, decor.YMax) = (piece.XMin, piece.XMax, piece.ZMin, piece.ZMax, piece.YMin, NoBoxTop);
            (piece.West ? westCube : eastCube).Decors.Add(decor);
        }
        terrain.Island.ObjectPages.Clear();
        terrain.Island.ObjectPages.AddRange(models.Pages);
        var ilePath = Path.Combine(gameDirectory, IleFile);
        terrain.Island.Save(ilePath);
        if (File.Exists(ilePath + ".bak")) File.Delete(ilePath + ".bak");
        File.WriteAllBytes(Path.Combine(gameDirectory, OblFile), PolarIsland.Hqr(bodies));
        var ress = HqrFile.Parse(File.ReadAllBytes(ressPath));
        var paletteEntry = ress.Count;
        ress.Add(palette.Xpl);
        var skyEntry = ress.Count;
        ress.Add(ParkPalette.Sky(palette.Palette));
        File.WriteAllBytes(ressPath, ress.ToBytes());
        log.Add($"the skate park: {IleFile} and {OblFile}; RESS.HQR {paletteEntry} its palette (the Wannies' with its colours, black fog), {skyEntry} its sky (black)");

        // ---- ISLANDS.TXT: the scenes on the park's file, its palette and sky
        var islandsPath = Path.Combine(gameDirectory, "ISLANDS.TXT");
        var lines = File.Exists(islandsPath) ? File.ReadAllLines(islandsPath).Where(l => !l.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(FileStem)).ToList() : new List<string>();
        lines.Add($"# the Wannies' mine skate park (LBA Assembler, Terrain/SkatePark)");
        lines.Add($"scene {West} {FileStem}");
        lines.Add($"scene {East} {FileStem}");
        lines.Add($"palette {FileStem} {paletteEntry}");
        lines.Add($"sky {FileStem} {skyEntry}");
        File.WriteAllLines(islandsPath, lines);

        // ---- the scenes
        var island = terrain.Island;
        var source = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(OutsideScene + 1));
        var sound = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(MineMusicScene + 1));
        source.Music = sound.Music;
        // (the park's own music -- ParkSounds: a file of the game folder's, RACEMOD.CPP scene_music=, the race file's -- in place of the mine's)
        if (ParkSounds.InstallMusic(gameDirectory)) source.Music = -1;
        var cheer = ParkSounds.InstallCheer(gameDirectory);
        var board = ParkSounds.InstallBoard(gameDirectory);
        source.Ambient = sound.Ambient.Select(a => a.Clone()).ToArray();
        source.SecondMin = sound.SecondMin; source.SecondEcart = sound.SecondEcart;
        var largest = BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0));
        void Store(int scene, SceneModel model)
        {
            var record = SceneSerializer.Write(model);
            while (scenes.Count <= scene + 1) scenes.Slots.Add(new HqrFile.Slot());
            scenes.SetStored(scene + 1, record);
            largest = Math.Max(largest, record.Length);
        }
        static int U(double cells, int scene) => (int)Math.Round((cells - (scene == East ? 64 : 0)) * 512);
        SceneZoneModel Door(int to, (double X0, double Z0, double X1, double Z1) cells, int scene, int[] arrival) => new()
        {
            Type = 0, Num = to, X0 = U(cells.X0, scene), X1 = U(cells.X1, scene) - 1, Z0 = (int)(cells.Z0 * 512), Z1 = (int)(cells.Z1 * 512) - 1,
            Y0 = (int)ParkDesign.Upper - 300, Y1 = (int)ParkDesign.Upper + 2500, Info = new[] { arrival[0], arrival[1], arrival[2], 0, 0, 0, 0, 1 },
        };
        var parkScenes = new Dictionary<int, SceneModel>();
        foreach (var scene in new[] { West, East })
        {
            var model = source.Clone();
            model.Island = IslandByte; model.CubeX = ParkDesign.CubeX0 + (scene == East ? 1 : 0); model.CubeY = ParkDesign.CubeZ0;
            var keepZoe = model.Actors.Count > 1 && model.Actors[1].Entity == 14 && model.Actors[1].X == 0 && model.Actors[1].Z == 0;
            model.Actors.RemoveRange(keepZoe ? 2 : 1, model.Actors.Count - (keepZoe ? 2 : 1));
            model.Zones.Clear(); model.TrackPoints.Clear();
            foreach (var a in model.Actors) { a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 }; }
            var hero = model.Hero;
            var (hx, hz, hb) = scene == West ? ParkDesign.FromMine : (72.0, 30.0, 1024);
            hero.X = U(hx, scene); hero.Z = (int)(hz * 512); hero.Y = (int)(IslandOps.Altitude(island, (model.CubeX * 64 + hx % 64) * 512.0, (model.CubeY * 64 + hz) * 512.0) ?? ParkDesign.Floor);
            hero.Beta = hb;
            // the edge they share: east out of the west, west out of the east
            var zone = new SceneZoneModel { Type = 0, Num = scene == West ? East : West, Y0 = 0, Y1 = ZoneTop, Z0 = 0, Z1 = Side, Info = new int[8] };
            if (scene == West) { zone.X0 = Side - Edge; zone.X1 = Side; zone.Info[0] = Near; }
            else { zone.X0 = 0; zone.X1 = Edge; zone.Info[0] = Far; }
            zone.Info[7] = 1;
            model.Zones.Add(zone);
            if (scene == West)
            {
                model.Zones.Add(Door(MineEntrance, ParkDesign.LiftDoor, West, EntranceArrival));
                model.Zones.Add(Door(Temple, ParkDesign.TempleDoor, West, TempleArrival));
            }
            parkScenes[scene] = model;
        }
        // (its people -- the coach, the skaters, the people watching -- and the skate engine's lines for them: ParkPeople)
        var people = ParkPeople.Install(gameDirectory, palette.Palette, parkScenes, design.HeightAt, log);
        if (cheer >= 0) people.Add($"skate_cheer={cheer}");
        if (board.Land >= 0) people.Add($"skate_sounds={board.Land} {board.Grind}");
        log.Add($"the skate park's sounds: its music {(source.Music == -1 ? ParkSounds.MusicFile : "the mine's (no file written)")}, the crowd's cheer {(cheer >= 0 ? $"SAMPLES.HQR {cheer}" : "left out (no SAMPLES.HQR)")}, the board's landing and grind {board.Land} and {board.Grind}");
        foreach (var (scene, model) in parkScenes) Store(scene, model);

        // ---- the mine's entrance and the temple lead into the park
        int[] At((double X, double Z, int Beta) cells) => new[] { U(cells.X, West), (int)ParkDesign.Upper, (int)(cells.Z * 512) };
        // (a door keeps the way he walked into it, turned by its Info3 quarter turns (OBJECT.CPP: -Info3 * 1024; 0 south, 1024 east): the
        // mine's entrance's he walks into heading east -- a quarter turn on to the south, into the park; the temple's heading south already.
        // His place in the door's zone turns with it: `south` cells more to its point)
        foreach (var (scene, from, to, turn, south) in new[] { (MineEntrance, SecondRoom, ParkDesign.FromMine, 1, 0.0), (Temple, TempleWay, ParkDesign.FromTemple, 0, 0.0) })
        {
            var model = SceneSerializer.Parse(SceneGame.Lba2, scenes.Read(scene + 1));
            var doors = model.Zones.Where(z => z.Type == 0 && z.Num == from).ToList();
            if (doors.Count == 0) { log.Add($"the skate park: scene {scene} has no door to {from} -- not led into the park"); continue; }
            var arrival = At((to.X, to.Z + south, to.Beta));
            foreach (var door in doors)
            {
                door.Num = West;
                var info = door.Info.ToArray();
                if (info.Length < 8) Array.Resize(ref info, 8);
                (info[0], info[1], info[2], info[3]) = (arrival[0], arrival[1], arrival[2], turn);
                door.Info = info;
            }
            Store(scene, model);
        }
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, largest); scenes.SetStored(0, size); }
        File.WriteAllBytes(scenePath, scenes.ToBytes());

        // ---- the skate engine's park
        File.WriteAllText(Path.Combine(gameDirectory, "SKATEPARK.TXT"), $"# the Wannies' mine skate park (LBA Assembler, Terrain/SkatePark)\nskate_park={West} {East}\n" +
            // (the hall's walls, each scene's own units: the board's rider kept in by them -- they are models, which collide with nothing)
            string.Concat(new[] { (Scene: West, X: 0), (Scene: East, X: 64) }.SelectMany(s => new[] { $"skate_scene={s.Scene}\n" }.Concat(ParkDesign.Outline.Select(c =>
                FormattableString.Invariant($"skate_wall={(c.X - s.X) * 512:0} {c.Z * 512:0}\n"))))) +
            string.Concat(models.SkateLines.Concat(people).Select(l => l + "\n")));
        log.Add($"the skate park: scenes {West} (the street side) and {East} (the Pit), island {IslandByte} on {IleFile}; the mine's entrance ({MineEntrance}) " +
                $"leads in at the lift landing, the temple ({Temple}) at the temple landing; SKATEPARK.TXT");
        return log;
    }
}

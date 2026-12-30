using LBAAssembler;
using LBAAssembler.LbaScript;

namespace ScriptRoundTrip;

internal static class Program
{
    // houserooms <scratch game folder>: Twinsen's house's bathroom and kitchen made there alone (Citadel/CitadelHouseRooms), to look at
    // propsinstall <scratch game folder>: the build's props (Citadel/CitadelProps.Install) into it alone, their BODY.HQR numbers printed
    static int PropsInstallTry(string[] args) { foreach (var l in LBAAssembler.Terrain.Citadel.CitadelProps.Install(args[1])) Console.WriteLine(l); return 0; }
    static int PlaceSoundsTry(string[] args)
    {
        Directory.CreateDirectory(args[1]);
        foreach (var (name, wav) in LBAAssembler.Terrain.PlaceSounds.All().Concat(LBAAssembler.Terrain.SkatePark.ParkSounds.Samples()).Concat(LBAAssembler.Terrain.Beacon.BeaconSounds.Samples()))
        { File.WriteAllBytes(Path.Combine(args[1], name + ".wav"), wav); Console.WriteLine($"{name}.wav: {(wav.Length - 44) / 22050.0:0.00} s"); }
        // (the clockwork hen's: not installed -- FarmAnimals.Hen.cs -- kept ready)
        File.WriteAllBytes(Path.Combine(args[1], "farm_clockwork_hen_not_installed.wav"), LBAAssembler.Terrain.FrancoFarm.FarmAnimals.HenSound.Make());
        Console.WriteLine("farm_clockwork_hen_not_installed.wav");
        // (the bathroom's flush, the user's recording as the build levels it)
        if (LBAAssembler.Terrain.RaceSounds.HouseSound(LBAAssembler.Terrain.Citadel.CitadelBathSounds.FlushRecording) is { } flush)
        { File.WriteAllBytes(Path.Combine(args[1], "house_toilet_flush.wav"), flush); Console.WriteLine("house_toilet_flush.wav"); }
        // (and the music the build makes: the skate park's, the cloud's)
        Console.WriteLine($"{LBAAssembler.Terrain.SkatePark.ParkSounds.MusicFile}: {LBAAssembler.Terrain.SkatePark.ParkSounds.InstallMusic(args[1])}");
        Console.WriteLine($"{LBAAssembler.Terrain.Heaven.HeavenMusic.MusicFile}: {LBAAssembler.Terrain.Heaven.HeavenMusic.Install(args[1])}");
        // (the ballroom's waltz with its room -- the crowd's murmur, the applause at its end -- and the room alone, as loud as it is under the waltz)
        Console.WriteLine($"{LBAAssembler.Terrain.Ballroom.BallroomMusic.MusicFile}: {LBAAssembler.Terrain.Ballroom.BallroomMusic.Install(args[1])}");
        Console.WriteLine($"ballroom_room_alone.wav: {LBAAssembler.Terrain.Ballroom.BallroomMusic.Write(Path.Combine(args[1], "ballroom_room_alone.wav"), LBAAssembler.Terrain.Ballroom.BallroomMusic.WithRoom(roomAlone: true))}");
        // (and Stella Entities' lounge music)
        Console.WriteLine($"{LBAAssembler.Terrain.StellaMusic.MusicFile}: {LBAAssembler.Terrain.StellaMusic.Install(args[1])}");
        return 0;
    }
    // ballroomwaltz <recording.mp3> <folder> [ffmpeg.exe]: the ballroom's music made from the recording (BallroomMusic.RecordingWav: the
    // room's murmur under it) as BALLROOM_MADE.WAV in the folder, then Ogg Vorbis by ffmpeg (LBA2_FFMPEG, or the one given) as BALLROOM.OGG
    // -- copy that into music\ for the program to carry
    static int BallroomWaltz(string[] args)
    {
        Directory.CreateDirectory(args[2]);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var wav = LBAAssembler.Terrain.Ballroom.BallroomMusic.RecordingWav(args[1], out var note);
        Console.WriteLine(note);
        if (wav is null) return 1;
        var made = Path.Combine(args[2], "BALLROOM_MADE.WAV");
        File.WriteAllBytes(made, wav);
        Console.WriteLine($"{made}: {wav.Length:N0} bytes in {clock.Elapsed.TotalSeconds:0.0} s");
        var ffmpeg = args.Length > 3 ? args[3] : Environment.GetEnvironmentVariable("LBA2_FFMPEG");
        if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg)) { Console.WriteLine("no ffmpeg (LBA2_FFMPEG): the OGG not made"); return 1; }
        var ogg = Path.Combine(args[2], LBAAssembler.Terrain.Ballroom.BallroomMusic.RecordingFile);
        var run = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ffmpeg)
        {
            ArgumentList = { "-y", "-hide_banner", "-loglevel", "error", "-i", made, "-c:a", "libvorbis", "-q:a", "6", "-map_metadata", "-1", ogg },
            UseShellExecute = false,
        })!;
        run.WaitForExit();
        if (run.ExitCode != 0 || !File.Exists(ogg)) { Console.WriteLine($"ffmpeg failed ({run.ExitCode})"); return 1; }
        Console.WriteLine($"{ogg}: {new FileInfo(ogg).Length:N0} bytes, {clock.Elapsed.TotalSeconds:0.0} s in all");
        return 0;
    }

    // stellamusic <folder> [stems]: Stella Entities' music (Terrain/StellaMusic) written there as STELLA.WAV, to listen to and to measure --
    // with "stems", each part alone beside it as well (stella_sax.wav ...: dry, as loud as it is in the mix)
    static int StellaMusicTry(string[] args)
    {
        Directory.CreateDirectory(args[1]);
        var stems = args.Length > 2 && args[2] == "stems" ? new List<(string Name, double[] Part)>() : null;
        var music = LBAAssembler.Terrain.StellaMusic.Render(stems);
        var path = Path.Combine(args[1], LBAAssembler.Terrain.StellaMusic.MusicFile);
        if (!LBAAssembler.Terrain.Ballroom.BallroomMusic.Write(path, music)) return 1;
        Console.WriteLine(path);
        foreach (var (name, part) in stems ?? new())
        {
            var stem = Path.Combine(args[1], $"stella_{name}.wav");
            if (!LBAAssembler.Terrain.Ballroom.BallroomMusic.Write(stem, part)) return 1;
            Console.WriteLine(stem);
        }
        return 0;
    }
    static int HouseRoomsTry(string[] args) { foreach (var l in LBAAssembler.Terrain.Citadel.CitadelHouseRooms.Install(args[1])) Console.WriteLine(l); return 0; }
    static int Lba1Bodies(string[] args)
    {
        var hqr = LBAAssembler.HqrArchive.Open(System.IO.Path.Combine(args[1], "BODY.HQR"));
        for (var i = int.Parse(args[2]); i <= int.Parse(args[3]); i++)
        {
            try
            {
                var b = LbaBodyStudio.Body.Read(hqr.Read(i), 1);
                var w = b.World();
                if (w.Length == 0) { Console.WriteLine($"{i}: empty"); continue; }
                Console.WriteLine($"{i}: x {w.Min(v => v.X):0}..{w.Max(v => v.X):0} y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0} z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0}, {b.Faces.Count} polygons, {b.Lines.Count} lines, {b.Spheres.Count} spheres, {b.Bones.Count} bones");
            }
            catch (Exception e) { Console.WriteLine($"{i}: {e.Message}"); }
        }
        return 0;
    }
    // arcadepreview <game folder> <palette.bin> <out folder> [first-last]: Island CX's arcade's bodies (ArcadeProps.AllBodies, or those numbered first-last) drawn as the hotel's are
    private static int ArcadePreview(string[] args)
    {
        var header = LbaBodyStudio.Body.Read(LBAAssembler.HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        // (a 4th argument "first-last": only those bodies)
        int first = 0, last = 255;
        if (args.Length > 4 && args[4].Split('-') is [var a, var b]) { first = int.Parse(a); last = int.Parse(b); }
        foreach (var (generic, name, build) in LBAAssembler.Terrain.ArcadeProps.AllBodies)
        {
            if (generic < first || generic > last) continue;
            var body = build(header);
            var path = Path.Combine(args[3], $"{generic}.png");
            HotelPreview.Draw(body, palette, path);
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
        }
        return 0;
    }

    // arcadeinstall <game folder>: Island CX's arcade (scene 401, its props) installed into a game folder on its own -- for testing it
    // without a whole story build (the build does the same: RaceTrackService)
    // (--replace: the scene's slot emptied first, for a game folder a build gave the arcade already)
    private static int ArcadeInstall(string[] args)
    {
        if (args.Contains("--replace"))
        {
            var path = Path.Combine(args[1], "SCENE.HQR");
            var scenes = LBAAssembler.HqrFile.Parse(File.ReadAllBytes(path));
            if (LBAAssembler.Terrain.ArcadeRoom.Scene + 1 < scenes.Count) { scenes.Clear(LBAAssembler.Terrain.ArcadeRoom.Scene + 1); File.WriteAllBytes(path, scenes.ToBytes()); }
        }
        foreach (var line in LBAAssembler.Terrain.ArcadeRoom.Install(args[1])) Console.WriteLine(line);
        return 0;
    }

    static int HoverStance(string[] args)
    {
        static int A(string v) => (int)Math.Round(double.Parse(v, System.Globalization.CultureInfo.InvariantCulture) * 4096 / 360);
        if (args.Length > 6) { LBAAssembler.Terrain.Citadel.CitadelHoverboard.Spread = A(args[3]); LBAAssembler.Terrain.Citadel.CitadelHoverboard.StanceThigh = A(args[4]); LBAAssembler.Terrain.Citadel.CitadelHoverboard.StanceKnee = A(args[5]); LBAAssembler.Terrain.Citadel.CitadelHoverboard.StanceFoot = A(args[6]); }
        var path = System.IO.Path.Combine(args[1], "ANIM.HQR");
        var retail = LBAAssembler.HqrArchive.Open(System.IO.Path.Combine(args[2], "ANIM.HQR"));
        foreach (var a in LBAAssembler.Terrain.Citadel.CitadelHoverboard.RiderAnims)
            if (LBAAssembler.Terrain.Citadel.CitadelHoverboard.Riding(retail.Read(a)) is { } bytes) LBAAssembler.HqrWriter.ReplaceInFile(path, a, bytes);
        Console.WriteLine($"hoverstance: {LBAAssembler.Terrain.Citadel.CitadelHoverboard.RiderAnims.Length} animations");
        return 0;
    }
    static int HoverboardRun(string[] args) { foreach (var l in LBAAssembler.Terrain.Citadel.CitadelHoverboard.Install(args[1])) Console.WriteLine(l); return 0; }

    private const string DefaultSceneHqr = @"E:\GOG Games\Little Big Adventure 2 - Level viewer\SCENE.HQR";

    private static int Main(string[] args)
    {
        // (temporary files on E:, not the system drive's %TEMP% -- the user, 2026-10-22)
        if (Directory.Exists(@"E:\dump\TEMP")) { Environment.SetEnvironmentVariable("TMP", @"E:\dump\TEMP"); Environment.SetEnvironmentVariable("TEMP", @"E:\dump\TEMP"); }
        var command = args.Length > 0 ? args[0] : "stats";
        // (LBA_BUILD_CACHE=<folder>: the race track build keeps its long sums there -- BuildMemo -- and what it kept and made is said at the end)
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { foreach (var line in LBAAssembler.Terrain.BuildMemo.Report()) Console.Error.WriteLine(line); };
        // (RT_CULTURE=ru-RU: run as a machine with that language set does -- its decimal comma -- to test what the editor writes there)
        if (Environment.GetEnvironmentVariable("RT_CULTURE") is { Length: > 0 } culture)
        {
            var c = System.Globalization.CultureInfo.GetCultureInfo(culture);
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = c;
            System.Globalization.CultureInfo.CurrentCulture = c;
        }
        HqrPath = Environment.GetEnvironmentVariable("LBA2_SCENE_HQR") ?? DefaultSceneHqr;
        var archive = HqrArchive.Open(HqrPath);

        return command switch
        {
            "stats" => Stats(archive),
            "dump" => Dump(archive, args),
            "facts" => Facts.Run(archive),
            "odd" => Odd.Run(archive),
            "show" => Show.Run(archive, args),
            "selftest" => SelfTest.Run(),
            "nativemap" => NativeMap.Run(),
            "nativeislandload" => NativeIslandLoad.Run(args),
            "houserooms" => HouseRoomsTry(args),
            "propsinstall" => PropsInstallTry(args),
            "scenetests" => SceneTests.Run(archive),
            "commenttests" => CommentTests.Run(archive),
            "commentdemo" => CommentTests.Demo(archive),
            "roundtrip" => RoundTrip.Run(archive, args.Length > 1 ? args[1] : "all"),
            "widevars" => WideVarsCommand.Run(args),
            "lba1" => Lba1Tests.Run(args),
            "foundation" => FoundationTests.Run(args),
            "store" => StoreTests.Run(args),
            "scenesync" => SceneSyncTests.Run(args),
            "scenesyncnative" => SceneSyncNativeTest.Run(args),
            "runtime" => RuntimeTests.Run(args),
            "iso" => IsoProbe.Run(args),
            "lba2play" => Lba2PlayTests.Run(args),
            "lba2playall" => Lba2PlayAllTest.Run(args),
            "island" => IslandTests.Run(args),
            "heightmap" => HeightmapCommand.Run(args),
            "assets" => AssetTests.Run(args),
            "gridlayout" => GridLayoutStudy.Run(),
            "grids" => GridTests.Run(args),
            "gridengine" => GridEngineTest.Run(args),
            "blankengine" => GridEngineTest.Blank(),
            "newbrick" => NewBrickTest.Run(),
            "rebuild" => RebuildTests.Run(args),
            "lightfit" => IslandLightFit.Run(args),
            "islandengine" => IslandEngineTest.Run(args),
            "liveisland" => LiveIslandTest.Run(args),
            "interiorstress" => InteriorStressTest.Run(args),
            "interiorall" => InteriorAllTest.Run(args),
            "audio" => AudioTests.Run(args),
            "decorprobe" => DecorProbe.Run(args),
            "decornear" => DecorProbe.Near(args),
            "tavgrid" => TavernGridProbe.Run(args),
            "objfixcolours" => ObjFixColours.Run(args),
            "findactor" => FindActor.Run(args),
            "racetrack" => RaceTrackProbe.Run(args),
            "buildtrack" => RaceTrackCommand.Run(args),
            "herostart" => RaceTrackCommand.HeroStart(args),
            "racecarfile" => RaceTrackCommand.RaceCarFile(args),
            "scaleisland" => RaceTrackCommand.ScaleIsland(args),
            "palettechart" => RaceTrackCommand.PaletteChart(args),
            // parkgraffiti <palette: 768 bytes> <folder> [zoom]: the skate park's graffiti as PPM pictures
            "parkgraffiti" => Echo(string.Join("\n", LBAAssembler.Terrain.SkatePark.ParkModels.GraffitiPreview(args[2], File.ReadAllBytes(args[1]), args.Length > 3 ? int.Parse(args[3]) : 4))),
            "hqrentry" => RaceTrackCommand.HqrEntry(args),
            "gridmap" => GridMapCommand.Run(args),
            "frogbody" => RaceTrackCommand.FrogBody(args),
            "buildtwice" => RaceTrackCommand.BuildTwice(args),
            "buildtogether" => RaceTrackCommand.BuildTogether(args),
            "buildhere" => RaceTrackCommand.BuildHere(args),
            "sharetrack" => RaceTrackCommand.ShareTrack(args),
            "trackpieces" => TrackPiecesCommand.Run(args),
            // trackrestore <game folder>: the race track window's "Put the original files back"
            "trackrestore" => Echo(LBAAssembler.Terrain.RaceTrackService.Restore(args[1])),
            "sendell" => SendellIsland.Run(args),
            "loopanim" => LoopAnimCommand.Run(args),
            "sceneinfo" => SceneInfoCommand.Run(args),
            "soundsurvey" => SoundSurvey.Run(args),
            // placesounds <folder>: the new places' own sounds (Terrain/PlaceSounds), the skate park's samples and the music the build
            // makes, written there as WAVs, to listen to and to measure
            "placesounds" => PlaceSoundsTry(args),
            "actors" => ActorsCommand.Run(args),
            // talksweep <game folder> <race file> [--people file] [--retail folder] [--states folder] [--csv out]: the characters who give no line to an Action beside them (TalkSweepCommand)
            "talksweep" => TalkSweepCommand.Run(args),
            // zvcheck <game folder> <scene>... [--out <folder>] [--all]: where props show past what stops Twinsen (ZvCheckCommand)
            "zvcheck" => ZvCheckCommand.Run(args),
            "racecheck" => SceneInfoCommand.Check(args),
            "islandview" => SceneInfoCommand.IslandView(args),
            "entityrecords" => SceneInfoCommand.EntityAnims(args),
            "nuke" => NukeCommand.Run(args),
            "baldinocar" => RaceTrackCommand.BaldinoCar(args),
            "charactercars" => RaceTrackCommand.CharacterCars(args),
            "carshow" => RaceTrackCommand.CarShow(args),
            "islandcast" => IslandCast.Run(args),
            "driverinfo" => RaceTrackCommand.DriverInfo(args),
            "actorbeta" => RaceTrackCommand.ActorBeta(args),
            "scripts" => RaceTrackCommand.Scripts(args),
            "initbuggy" => RaceTrackCommand.InitBuggy(args),
            "scripttext" => RaceTrackCommand.ScriptText(args),
            "scriptpatch" => RaceTrackCommand.ScriptPatch(args),
            "tunnelgrates" => RaceTrackCommand.TunnelGrates(args),
            "sewerlift" => RaceTrackCommand.SewerLift(args),
            "speakercolours" => RaceTrackCommand.SpeakerColours(args),
            "colscan" => ColScanCommand.Run(args),
            "storytexts" => StoryTextsCommand.Run(args),
            // escchoices <game folder>: every question in its scenes and the answer Esc takes (RaceTrackStory.EscChoices)
            "escchoices" => EscChoicesList(args[1]),
            // storyobjects <game folder> [full]: every actor whose script gives an object (RaceTrackStory.StoryGivers)
            "storyobjects" => StoryObjectsList(args[1], args.Length > 2),
            // storyonly <game folder>: its STORYONLY.TXT written, as a story build does last (RaceTrackStory.StoryOnlyObjects)
            "storyonly" => StoryOnlyWrite(args[1]),
            "newlines" => NewLinesCommand.Run(args),
            // voices --game <built game> --zip <voices.zip> [--retail <TEXT.HQR as the CD has it>]: the new lines' voices into the game's
            // VOICES\ (LBRA's setup does it for an install: VoiceClips), for a test build or the editor's story folder
            "voices" => VoicesCommand(args),
            "driveprep" => RaceTrackCommand.DrivePrep(args),
            "bodyname" => RaceTrackCommand.BodyName(args),
            "bodyparts" => BodyPartsCommand.Run(args),
            // lba1bodies <LBA1 folder> <first> <last>: each LBA1 body's size and polygon count (finding one by its shape)
            "lba1bodies" => Lba1Bodies(args),
            // hoverboard <game folder>: the story's hoverboard into a folder (Citadel/CitadelHoverboard) -- its bodies, animations, models, texts
            "hoverboard" => HoverboardRun(args),
            // hoverstance <game folder> <retail folder> [spread thigh knee foot]: the rider's animations made again from the retail ones (degrees)
            "hoverstance" => HoverStance(args),
            "objfixsize" => RaceTrackCommand.ObjFixSize(args),
            "gridtop" => RaceTrackCommand.GridTop(args),
            "gridblocks" => RaceTrackCommand.GridBlocks(args),
            "gridfloor" => RaceTrackCommand.GridFloor(args),
            "arcadeinstall" => ArcadeInstall(args),
            "arcadesprites" => ArcadeSpritesCommand.Run(args),
            "spankposes" => RaceTrackCommand.SpankPoses(args),
            "trackgrep" => RaceTrackCommand.TrackGrep(args),
            "griddump" => RaceTrackCommand.GridDump(args),
            "invobj" => RaceTrackCommand.InvObj(args),
            "restfaces" => RaceTrackCommand.BodyFaces(args),
            "animbasis" => RaceTrackCommand.AnimBasis(args),
            "bodybones" => RaceTrackCommand.BodyBones(args),
            "lba1scene" => RaceTrackCommand.Lba1SceneInfo(args),
            "scenenames" => RaceTrackCommand.SceneNames(args),
            "footprints" => IslandFootprintStudy.Run(args),
            "islandrender" => IslandRenderCommand.Run(args),
            "trackmaps" => TrackMapsCommand.Run(args),
            "castcars" => RaceTrackCommand.CastCars(args),
            "digger" => DiggerCommand.Run(args),
            "lba1find" => Lba1FindText.Run(args),
            "lba1says" => Lba1Says.Run(args),
            "entityof" => EntityOfCommand.Run(args),
            "entity" => EntityOfCommand.Show(args),
            "floaters" => FloatersCommand.Run(args),
            "trackmap" => TrackSketchCommand.MapCommand(args),
            "sketchtest" => TrackSketchCommand.Test(args),
            "sketchimage" => TrackSketchCommand.Image(args),
            "pumpkinf1" => RaceTrackCommand.PumpkinF1(args),
            "templemarshal" => TempleMarshalCommand.Run(args),
            "toytruck" => RaceTrackCommand.ToyTruck(args),
            "monstercars" => RaceTrackCommand.MonsterCars(args),
            "polarthin" => PolarThinStudy.Run(args),
            "polarroute" => PolarThinStudy.Route(args),
            "polarrocks" => PolarThinStudy.Rocks(args),
            "polarmodels" => PolarThinStudy.Models(args),
            "polarstats" => PolarStudy.Stats(args),
            "polarzones" => PolarStudy.Zones(args),
            "polarlayout" => PolarStudy.Layout(args),
            "polarmountain" => PolarStudy.Mountain(args),
            "polarblocks" => PolarStudy.Blocks(args),
            "polarcodes" => PolarStudy.Codes(args),
            "polarshow" => PolarStudy.Show(args),
            "polarbrick" => PolarStudy.Brick(args),
            "polarterrain" => PolarStudy.Terrain(args),
            "polarinstall" => PolarStudy.Install(args),
            "polarsea" => PolarStudy.Sea(args),
            "polarobl" => PolarStudy.Obl(args),
            "polarobjects" => PolarStudy.Objects(args),
            "polaratlas" => PolarStudy.AtlasPicture(args),
            "polarfoot" => PolarStudy.Foot(args),
            "polarsheet" => PolarStudy.Sheet(args),
            "polartall" => PolarStudy.Tall(args),
            "decordiff" => PolarStudy.DecorDiff(args),
            "defsuse" => PolarStudy.DefsUse(args),
            "entityanims" => PolarStudy.EntityAnims(args),
            "gametext" => PolarStudy.Lba2Text(args),
            "polaradd" => PolarStudy.Add(args),
            "polarremove" => PolarStudy.Remove(args),
            "polarsame" => PolarStudy.Same(args),
            "polarcubes" => PolarStudy.Cubes(args),
            "polartiles" => PolarStudy.Tiles(args),
            "polarpalette" => PolarStudy.Palette(args),
            "polarwater" => PolarStudy.Water(args),
            "polarview" => PolarStudy.View(args),
            "templecolours" => TempleStudy.Colours(args),
            "templeregion" => TempleStudy.Region(args),
            "templemap" => TempleStudy.Map(args),
            "templebuild" => TempleStudy.BuildInto(args),
            "templebricks" => TempleStudy.Bricks(args),
            "templeblocks" => TempleStudy.Blocks(args),
            "templeshapes" => TempleStudy.Shapes(args),
            "templecells" => TempleStudy.Cells(args),
            "templemodels" => TempleStudy.Models(args),
            "templeactors" => TempleActorsProbe.Run(args),
            "templeaudit" => TempleAudit.Run(args),
            "templeclip" => TempleClipProbe.Run(args),
            "templemusic" => TempleMusicProbe.Run(args),
            "racesounds" => RaceSoundsProbe.Run(args),
            "templecreatures" => TempleCreaturesProbe.Run(args),
            "fixbricks" => TempleFixProbe.Bricks(args),
            "fixplace" => TempleFixProbe.Place(args),
            "fixfit" => TempleFixProbe.Fit(args),
            "fixpalette" => TempleFixProbe.Palette(args),
            "polarprobe" => PolarStudy.Probe(args),
            "polarregion" => PolarStudy.Region(args),
            "polarcols" => PolarStudy.Cols(args),
            "polartiledump" => PolarStudy.TileDump(args),
            "altgrid" => PolarStudy.AltGrid(args),
            "flatcells" => PolarStudy.FlatCells(args),
            "polarprops" => PolarStudy.Props(args),
            "polarblockorder" => PolarStudy.BlockOrder(args),
            "polarplaced" => PolarStudy.Placed(args),
            "polarcells" => PolarStudy.GroundCells(args),
            "texmap" => PolarStudy.TexMap(args),
            "issuetest" => PolarStudy.IssueTest(args),
            "boxesat" => PolarStudy.BoxesAt(args),
            "groundpeaks" => PolarStudy.GroundPeaks(args),
            "polarpreview" => PolarStudy.Preview(args),
            "harvestclear" => HarvestStudy.Clear(args),
            "polarrows" => PolarStudy.Rows(args),
            "polarscenecells" => PolarStudy.SceneCells(args),
            "polarblocktiles" => PolarStudy.BlockTiles(args),
            "polartopdown" => PolarStudy.TopDown(args),
            "polargroundpage" => PolarStudy.GroundPage(args),
            "polarlog" => PolarStudy.BuildLog(args),
            "colourbodies" => PolarStudy.ColourBodies(args),
            "groundbanks" => PolarStudy.GroundBanks(args),
            "decorsnear" => PolarStudy.DecorsNear(args),
            "lavamap" => LavaMap.Run(args),
            "holes" => IslandHoles.Run(args),
            "groundsounds" => GroundSounds.Run(args),
            "groundaudit" => GroundAudit.Run(args),
            "steeplooks" => SteepLooks.Run(args),
            "heights" => HeightGrid.Run(args),
            "ilecells" => CellInfo.Run(args),
            "herocells" => HeroCells.Run(args),
            "animframes" => AnimFrames.Run(args),
            "waterpatches" => PolarStudy.WaterPatches(args),
            "hamalayi" => HamalayiStudy.Run(args),
            "hamalayiregion" => HamalayiStudy.Region(args),
            "hamalayiscripts" => HamalayiScripts.Run(args),
            "lba1sceneactors" => Lba1SceneActors.Run(args),
            "lba1ground" => Lba1Ground.Run(args),
            "polardark" => PolarStudy.Dark(args),
            "polarseams" => PolarStudy.Seams(args),
            "polarseams2" => PolarStudy.Seams2(args),
            "polaredges" => PolarStudy.Edges(args),
            "polarexits" => PolarStudy.Exits(args),
            "polarfit" => PolarStudy.Fit(args),
            "polarmap" => PolarStudy.Map(args),
            "polarjoined" => PolarStudy.Joined(args),
            "polarcolumns" => PolarStudy.ColumnsCsv(args),
            // bodynames <game folder> [first] [count]: every BODY.HQR entry's name as the actor attributes window shows it (Lba2BodyNames)
            "bodynames" => BodyNamesCommand.Run(args),
            "islandtexture" => IslandTextureCommand.Run(args),
            "groundcells" => GroundCellsCommand.Run(args),
            "animsheet" => AnimSheetCommand.Run(args),
            "moonmarshal" => AnimSheetCommand.MoonMarshal(args),
            "posesweep" => PoseSweepCommand.Run(args),
            "cavepicture" => CavePictureCommand.Run(args),
    "salesmansheet" => SalesmanSheet.Run(args),
            "bowlanims" => AnimSheetCommand.Bowlers(args),
            "boxanims" => AnimSheetCommand.Boxers(args),
            "cowtail" => AnimSheetCommand.CowTail(args),
            "gianttaxi" => AnimSheetCommand.GiantTaxi(args),
            "gasship" => AnimSheetCommand.GasShip(args),
            "nursepram" => AnimSheetCommand.NursePram(args),
            "moonpeople" => MoonPreview.People(args),
            "moonprops" => MoonPreview.Props(args),
            "islandfreetex" => IslandFreeTextureCommand.Run(args),
            "islandheights" => IslandHeightsCommand.Run(args),
            "decorpoints" => DecorPointsCommand.Run(args),
            "sceneactors" => SceneActorsCommand.Run(args),
            // lba2scene <game folder> <scene> <out.png> [crop=x,y,w,h] [mark=x,y,z]...: an interior scene's grid, its actors and zones marked (CitadelRoomsCommand)
            "lba2scene" => CitadelRoomsCommand.Scene(args),
            "museumblock" => MuseumStudy.Block(args),
            "hotelpreview" => HotelPreview.Run(args),
            "kitchenpreview" => HotelPreview.RunKitchen(args),
            "showerpreview" => HotelPreview.RunShower(args),
            "arcadepreview" => ArcadePreview(args),
            "clubpreview" => ClubPreview.Run(args),
            "housepreview" => HousePreview.Run(args),
            "stellapreview" => StellaPreview.Run(args),
            "wingpreview" => WingPreview.Run(args),
            "bodytex" => BodyTexStudy.Run(args),
            "cyclepreview" => CyclePreview.Run(args),
            "buprops" => CyclePreview.Temple(args),
            "grandstand" => CyclePreview.Grandstand(args),
            "spectators" => CyclePreview.Spectators(args),
            "golumpreview" => GolumPreview.Run(args),
            "oblpreview" => CyclePreview.Obl(args),
            "oblshow" => OblShowCommand.Run(args),
            "texfree" => OblShowCommand.TexFree(args),
            "doorways" => Doorways.Run(args),
            "riderpose" => RiderPose.Run(args),
            "rickpreview" => RickPreview.Run(args),
            "lokopreview" => LokoPreview.Run(args),
            // towerpreview <game folder> <out folder> <scale> [name[:betas]]...: Old Tock's clock tower's bodies (TowerPreview)
            "towerpreview" => TowerPreview.Run(args),
            // librarypreview <game folder> <out folder> <scale> [generic[:betas]]...: Dottie's Reading Room's bodies (LibraryPreview)
            "librarypreview" => LibraryPreview.Run(args),
            // libraryroom <game folder>: Dottie's Reading Room alone laid into a scratch copy of the game (a look at it without a build)
            "libraryroom" => LibraryPreview.Room(args),
            // butemple <built game folder>: the Temple of Bù's three rooms laid into it (BuTemple.BuTemple), its log on the console
            "butemple" => Echo(string.Join("\n", LBAAssembler.Terrain.BuTemple.BuTemple.Install(args[1]))),
            // refinery <built game folder>: the Francos' refinery's halls laid into it (FrancoRefinery.Refinery), its log on the console;
            // refinerybodies <game folder> <out folder> [scale=<s>]: its bodies, each from four sides
            "refinery" => Echo(string.Join("\n", LBAAssembler.Terrain.FrancoRefinery.Refinery.Install(args[1]))),
            "refinerybodies" => RefineryPreview.Run(args),
            // refinerysteam: the race file's lines for its jets
            "refinerysteam" => Echo(LBAAssembler.Terrain.FrancoRefinery.Refinery.SteamLines),
            "bodyshot" => BodyShot.Run(args),
            "hallpreview" => HallPreview.Run(args),
            "dottiepreview" => DottiePreview.Run(args),
            "casualdriver" => CasualDriverCommand.Run(args),
            "twinbody" => TwinBodyCommand.Run(args),
            "herobodies" => HeroBodiesCommand.Run(args),
            "herobones" => HeroBodiesCommand.Bones(args),
            "herodress" => HeroBodiesCommand.Dress(args),
            "herocopy" => HeroBodiesCommand.Copy(args),
            "heroraw" => HeroBodiesCommand.Raw(args),
            "herotypes" => HeroBodiesCommand.Types(args),
            "miscpreview" => MiscPreview.Run(args),
            "yardpreview" => YardPreview.Run(args),
            // officepreview <game folder> <out.png>: De La Fontaine's office drawn straight from the code (OfficePreview)
            "officepreview" => OfficePreview.Run(args),
            // moonapron: the Emerald Moon's crew outside and its things, drawn from the code (MoonApronPreview)
            "moonapron" => MoonApronPreview.Run(args),
            "spurgatepreview" => MiscPreview.SpurGate(args),
            // heavenmusic <folder>: the cloud's music (Terrain/Heaven/HeavenMusic) written there as HEAVEN.WAV, to listen to
            "heavenmusic" => LBAAssembler.Terrain.Heaven.HeavenMusic.Install(args[1]) ? 0 : 1,
            "stellamusic" => StellaMusicTry(args),
            // ballroomwaltz <recording.mp3> <folder> [ffmpeg.exe]: the ballroom's music made from the recording, WAV and OGG (BallroomWaltz)
            "ballroomwaltz" => BallroomWaltz(args),
            "palswatch" => MiscPreview.Swatch(args),
            "bodyprims" => MiscPreview.Prims(args),
            "farmpreview" => FarmCommand.Preview(args),
            "duvetpreview" => DuvetPreview.Run(args),
            "getin" => GetInPreview.Run(args),
            "bikepreview" => BikePreview.Run(args),
            "farminstall" => FarmCommand.Install(args),
            // (hotspringinstall <built game folder>: Volcano Island's hot spring into it, HotSpring.HotSpringRoom -- its log on the console)
            "hotspringinstall" => Echo(string.Join("\n", LBAAssembler.Terrain.HotSpring.HotSpringRoom.Install(args[1]))),
            "ballroominstall" => BallroomCommand.Install(args),
            "templecoin" => TempleCoinCommand.Install(args),
            "heaveninstall" => HeavenCommand.Install(args),
            "heavenpreview" => HeavenCommand.Preview(args),
            "heavenpalette" => HeavenCommand.Palette(args),
            "ballroompreview" => BallroomCommand.Preview(args),
            // ballpeople dump|raw ...: the ballroom's people (BallroomPeoplePreview)
            "ballpeople" => BallroomPeoplePreview.Run(args),
            // ballwaltz frames|slide ...: the ballroom's waltz against the engine's carrying of the couples (BallroomWaltzCheck)
            "ballwaltz" => BallroomWaltzCheck.Run(args),
            "qualitysweep" => QualitySweep.Run(args),
            "tunnelsinstall" => TunnelsCommand.Install(args),
            "tunnelspreview" => TunnelsCommand.Preview(args),
            "libstats" => CitadelRoomsCommand.LibStats(args),
            "lba1port" => CitadelRoomsCommand.Port(args),
            "cellinfo" => CitadelRoomsCommand.CellInfo(args),
            "gridtops" => TraluBarCommand.Tops(args),
            "gridcells" => TraluBarCommand.Cells(args),
            "houseshade" => HouseShade(args),
            "blocksheet2" => TraluBarCommand.Sheet(args),
            "actorfields" => TraluBarCommand.Actors(args),
            "blockcodes" => TraluBarCommand.Codes(args),
            "barinstall" => TraluBarCommand.Install(args),
            "itemdiff" => ItemDiffCommand.Run(args),
            "cellprobe" => CellProbeCommand.Run(args),
            "holopic" => HoloPicCommand.Run(args),
            "planprobe" => PlanProbeCommand.Run(args),
            "trackzones" => TrackZoneProbe.Run(args),
            "islandtwin" => IslandTwinCommand.Run(args),
            "leftovers" => LeftoverProbe.Run(args),
            "trackleftovers" => TrackLeftoverProbe.Run(args),
            "zonedump" => ZoneDumpCommand.Run(args),
            "scenechecksum" => SceneChecksumCommand.Run(args),
            "scenepoints" => SceneChecksumCommand.Points(args),
            "zoneon" => ZoneDumpCommand.On(args),
            "zoneinfo" => ZoneDumpCommand.Info(args),
            "lba2text" => Lba2TextCommand.Run(args),
            "discretail" => DiscRetailCommand.Run(args),
            "lba2sprite" => Lba2SpriteCommand.Run(args),
            "bodypolys" => BodyPolysCommand.Run(args),
            "roomcells" => RoomCellsCommand.Run(args),
            "facetally" => FaceTallyCommand.Run(args),
            "buildcheck" => BuildCheckCommand.Run(args),
            "bodynormals" => BodyNormalsCommand.Run(args),
            "stella" => StellaCommand.Run(args),
            "gridgirl" => GridGirlCommand.Run(args),
            "maptrack" => MapTrackCommand.Run(args),
            "demo96" => Demo96Command.Run(args),
            "demo96rooms" => Demo96RoomsCommand.Run(args),
            "demo96pack" => Demo96PackCommand.Run(args),
            "palaceactors" => PalaceStudy.Actors(args),
            "islandmesh" => PalaceStudy.Mesh(args),
            "palacezones" => PalaceStudy.Zones(args),
            "palacecells" => PalaceStudy.Cells(args),
            "palacefloor" => PalaceStudy.Floor(args),
            "palaceportraits" => PalaceStudy.Portraits(args),
            "palacepictures" => PalaceStudy.Pictures(args),
            "palaceblocks" => PalaceStudy.Blocks(args),
            "decorcount" => PalaceStudy.DecorCount(args),
            "meshshot" => PalaceStudy.Shot(args),
            "gridcolumn" => PalaceStudy.GridColumn(args),
            "blockface" => PalaceStudy.BlockFace(args),
            "oblcheck" => PalaceStudy.OblCheck(args),
            "palacefurniture" => PalaceStudy.Furniture(args),
            "holopos" => HoloPosCommand.Run(args),
            "lba2scriptgrep" => ScriptGrepCommand.Run(args),
            "gloves" => GlovesCommand.Run(args),
            "patches" => PatchStudy.Run(),
            "validate" => ValidatorStudy.Run(),
            "emptypos" => EmptyPosStudy.Run(),
            "griddiff" => GridDiffStudy.Run(args),
            "hqrcmp" => HqrCompare.Run(args),
            "gridvalidate" => GridValidatorStudy.Run(),
            "doorstudy" => DoorStudy.Run(args),
            "doorrender" => DoorRender.Run(args),
            "blocksheet" => BlockSheet.Run(args),
            "blockinfo" => BlockInfo.Run(args),
            "doorvariant" => DoorVariant.Run(args),
            "surpriseapply" => SurpriseCommands.Apply(args),
            "scenetext" => SurpriseCommands.Text(args),
            "scenerewrite" => SurpriseCommands.Rewrite(args),
            "scenelanding" => SurpriseCommands.Landing(args),
            "doorfloor" => DoorFloor.Run(args),
            "stacks" => StackDump.Run(args),
            "fishtrace" => FishTrace.Run(args),
            "animsteps" => AnimSteps.Run(args),
            "scenemap" => SceneMap.Run(args),
            "areas" => AreaStudy.Run(args),
            "lampdebug" => LampDebug.Run(args),
            "blockdump" => BlockDump.Run(args),
            "toprare" => TopRare.Run(args),
            "blockcells" => BlockCells.Run(args),
            "blockuse" => BlockUse.Run(args),
            "areatests" => AreaTests.Run(args),
            "overlaps" => OverlapStudy.Run(args),
            "tippetfit" => TippetFit.Run(args),
            "separate" => SeparateStudy.Run(args),
            "lba2links" => Lba2LinkStudy.Run(args),
            "lba2areas" => Lba2AreaStudy.Areas(args),
            "lba2overlaps" => Lba2AreaStudy.OverlapsCommand(args),
            "lba2separate" => Lba2AreaStudy.Separate(args),
            "lba2render" => Lba2AreaStudy.Render(args),
            "lba2scenerender" => Lba2AreaStudy.RenderScene(args),
            "velodromepicture" => VelodromeCommand.Picture(args),
            "velodrome" => VelodromeCommand.Install(args),
            "velodromepixel" => VelodromeCommand.Pixel(args),
            "lba2pitch" => Lba2PitchStudy.Run(args),
            "lba2bodies" => Lba2BodyStudy.Run(args),
            "lba2actors" => Lba2ActorStudy.Run(args),
            "lba2footprint" => Lba2FootprintStudy.Run(args),
            "lba2plan" => Lba2PlanStudy.Run(args),
            "lba1plan" => Lba1PlanStudy.Run(args),
            "lba1onebone" => Lba1OneBone.Run(args),
            "lba1entities" => Lba1EntityScan.Run(args),
            "lba1entity" => Lba1EntityDump.Run(args),
            "lba1textchars" => Lba1TextChars.Run(args),
            "doorlanes" => DoorLanes.Run(args),
            "lba2actorlocate" => Lba2ActorLocateStudy.Run(args),
            "lba2entity2" => Lba2EntityDump2.Run(args),
            "lba2actordump" => Lba2ActorDump.Run(args),
            "lba2bodyanim" => Lba2BodyAnimStudy.Run(args),
            "lba1bodyanim" => Lba1BodyAnimStudy.Run(args),
            "jumpheight" => JumpHeight.Run(args),
            "buttonjump2" => ButtonJump2.Run(args),
            "floorat" => FloorAt.Run(args),
            "buttonjump" => ButtonJump.Run(args),
            "lba2screenlift" => Lba2ScreenLiftStudy.Run(args),
            "lba2lift" => Lba2LiftStudy.Run(args),
            "lba2stack" => Lba2StackStudy.Run(args),
            "dummybody" => DummyBodyStudy.Run(args),
            "actordump" => ActorDump.Run(args),
            "spritesurvey" => SpriteSurvey.Run(args),
            "animstudy" => AnimStudy.Run(args),
            "scriptgrep" => ScriptGrep.Run(args),
            "scriptgrep2" => ScriptGrep2.Run(args),
            "scriptdump" => ScriptDump.Run(args),
            "scriptbytes" => ScriptBytes.Run(args),
            "texts" => Texts.Run(args),
            "bkgcompare" => BkgCompare.Run(args),
            "hqrmatch" => HqrMatch.Run(args),
            "npctexts" => NpcTexts.Run(args),
            "buildingprobe" => BuildingProbe.Run(args),
            "heroarmor" => HeroArmor.Run(args),
            "bodyfaces" => BodyFaces.Run(args),
            "bowlpreview" => BowlPreview.Run(args),
            "bowlboxes" => BowlPreview.Boxes(args),
            "palace" => PalaceCommand.Run(args),
            "snowdesign" => SnowCommand.Design(args),
            "snowisland" => SnowCommand.Island(args),
            "snowwalk" => SnowCommand.Walk(args),
            "cxtower" => ControlTowerCommand.Run(args),
            "mapnew" => MapCommand.New(args),
            "mapexport" => MapCommand.Export(args),
            "mapinstall" => MapCommand.Install(args),
            "mapinfo" => MapCommand.Info(args),
            "mapmaps" => MapCommand.MapsFolder(args),
            "mapactors" => MapActorsTest.Run(args),
            "mapscripts" => MapScriptsTest.Run(args),
            "decorlist" => DecorList.Run(args),
            "altitude" => DecorList.Altitude(args),
            "bodybox" => BodyBox.Run(args),
            "bodyroundtrip" => BodyRoundTrip.Run(args),
            "doortrace" => DoorTrace.Run(args),
            "scenezones" => SceneZoneDump.Run(args),
            "edgezones" => EdgeZones.Run(args),
            "doorwalk" => DoorWalk.Run(args),
            "elfxliff" => ElfXliff.Run(args),
            "mushroom" => MushroomStudy.Run(args),
            "lba1bodywinding" => Lba1BodyWinding.Run(args),
            "lba1sprites" => Lba1SpriteSheet.Run(args),
            "lba2cubes" => Lba2CubeStudy.Run(args),
            "lba2groups" => Lba2GroupStudy.Run(args),
            "lba2names" => Lba2NameStudy.Run(args),
            "links" => LinkStudy.Run(args),
            "edges" => EdgeStudy.Run(args),
            "arearender" => AreaRender.Run(args),
            "islandarea" => IslandAreaCommand.Run(args),
            // beacon tiles|... : Beacon Head on the island of the Mosquibees (BeaconCommand)
            "beacon" => BeaconCommand.Run(args),
            "doorapron" => DoorApron.Run(args),
            "gameflags" => GameFlagMining.Run(args),
            "pickupflags" => PickupFlagScan.Run(args),
            "fixscripts" => FixScriptsTest.Run(args),
            "horn" => GameFlagMining.RunHorn(args),
            "horndump" => GameFlagMining.RunHornDump(args),
            "horntext" => GameFlagMining.RunHornText(args),
            "testedits" => TestEditsSessionTest.Run(args),
            _ => Usage(),
        };
    }

    private static int Echo(string line)
    {
        Console.WriteLine(line);
        return 0;
    }

    private static int StoryObjectsList(string game, bool full)
    {
        foreach (var o in LBAAssembler.Terrain.RaceTrackStory.StoryGivers(game))
        {
            Console.WriteLine($"sc {o.Scene} isl {o.Island} a {o.Actor} ent {o.Entity} body {o.Body} spr {o.Sprite} talks {(o.Talks ? 1 : 0)} near {(o.Near ? 1 : 0)} items {string.Join(",", o.Items)}{(o.StoryOnly ? $" STORY ONLY: {o.What}" : "")}");
            if (full) Console.WriteLine(o.Life);
        }
        return 0;
    }

    private static int StoryOnlyWrite(string game)
    {
        foreach (var line in LBAAssembler.Terrain.RaceTrackStory.StoryOnlyObjects(game)) Console.WriteLine(line);
        return 0;
    }

    private static int EscChoicesList(string game)
    {
        foreach (var q in LBAAssembler.Terrain.RaceTrackStory.EscQuestions(game))
        {
            var answers = string.Join(" | ", q.AnswerWords.Select((w, i) => $"{(i == q.Pick ? "[ESC] " : "")}{q.Answers[i]} {w}"));
            Console.WriteLine($"isl {q.Island} sc {q.Scene} a {q.Actor} q {q.Question} \"{q.QuestionWords}\" :: {answers}{(q.Pick < 0 ? "  (NONE)" : "")}");
        }
        return 0;
    }

    // voices --game <built game> [--zip <pack.zip>]... [--retail <TEXT.HQR as the CD has it>]: LBRA's packed voice clips into the game's
    // VOICES\, each under its text's id in that game (LBAAssembler.Terrain.VoiceClips). --zip, once or more: by default every language's
    // pack LBRA's tools\pack_voices.py made (out\voices\voices-*.zip). --retail: by default the copy newlines took from the disc
    // (E:\dump\TEMP\nov18\newlines_work\retail\TEXT.HQR).
    private static int VoicesCommand(string[] args)
    {
        string Arg(string name, string fallback) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback; }
        var game = Arg("--game", "");
        var zips = args.Select((a, i) => (a, i)).Where(x => x.a == "--zip" && x.i + 1 < args.Length).Select(x => args[x.i + 1]).ToList();
        if (zips.Count == 0)
        {
            var packs = @"E:\dump\LittleBigRacingAdventure\out\voices";
            zips = Directory.Exists(packs) ? Directory.GetFiles(packs, "voices-*.zip").OrderBy(f => f).ToList() : new List<string>();
        }
        var retail = Arg("--retail", @"E:\dump\TEMP\nov18\newlines_work\retail\TEXT.HQR");
        if (game.Length == 0 || !File.Exists(Path.Combine(game, "TEXT.HQR")) || zips.Count == 0)
        {
            Console.WriteLine("voices --game <built game folder> [--zip <pack.zip>]... [--retail <TEXT.HQR>]  (no --zip: LBRA's out\\voices\\voices-*.zip)");
            return 2;
        }
        var streams = zips.Select(z => (Stream)File.OpenRead(z)).ToList();
        try
        {
            Console.WriteLine($"voices: {string.Join(", ", zips.Select(Path.GetFileName))}");
            var written = LBAAssembler.Terrain.VoiceClips.Install(game, File.ReadAllBytes(retail), streams, Console.WriteLine);
            return written > 0 ? 0 : 1;
        }
        finally { foreach (var s in streams) s.Dispose(); }
    }

    // houseshade <game folder>: the house's west-wall colours as its north wall's (CitadelHouseRooms.WestToNorth), the map and how well it fits
    private static int HouseShade(string[] args)
    {
        foreach (var line in LBAAssembler.Terrain.Citadel.CitadelHouseRooms.ShadeReport(args[1])) Console.WriteLine(line);
        return 0;
    }

    private static int Usage()
    {
        Console.WriteLine("usage: ScriptRoundTrip stats | dump <scene> <actor> [life|track]");
        return 2;
    }

    // dump <scene> <actor> [life|track]: raw hex, then the linear decode with
    // byte offsets (stopping, and saying so, at the first decode error).
    private static int Dump(HqrArchive archive, string[] args)
    {
        var scene = int.Parse(args[1]);
        var actor = int.Parse(args[2]);
        var kind = args.Length > 3 && args[3] == "track" ? ScriptKind.Track : ScriptKind.Life;
        var rec = SceneRecord.Parse(archive.Read(scene + 1));
        var a = rec.Actors[actor];
        var code = (kind == ScriptKind.Life ? rec.Life(a) : rec.Track(a)).ToArray();
        Console.WriteLine($"scene {scene} actor {actor} {kind}: {code.Length} bytes");
        for (var i = 0; i < code.Length; i += 16)
            Console.WriteLine($"{i,5}: " + string.Join(" ", code.Skip(i).Take(16).Select(b => b.ToString("X2"))));
        Console.WriteLine();

        ScriptFormatException? error;
        var list = kind == ScriptKind.Life ? Bytecode.DecodeLife(code, out error) : Bytecode.DecodeTrack(code, out error);
        foreach (var ins in list) Console.WriteLine($"{ins.Offset,5}: {Format(ins, kind)}");
        if (error is not null) Console.WriteLine($"  !! {error.Message}");
        return 0;
    }

    private static string Format(Instr i, ScriptKind kind)
    {
        string Args(ArgDef[] defs) => string.Join(", ", defs.Select((d, k) => d.Type == ArgType.CStr ? $"\"{i.Str}\"" : $"{d.Name}={i.A[k]}"));
        string Fn(CondDef cd) => cd.OperandName is null ? cd.Name : $"{cd.Name}({i.FuncArg})";

        if (kind == ScriptKind.Track)
        {
            var d = Opcodes.Track(i.Op)!;
            return d.Args.Length == 0 ? d.Name : $"{d.Name}({Args(d.Args)})";
        }
        var def = Opcodes.Life(i.Op)!;
        return def.Form switch
        {
            LifeForm.Cond => $"{def.Name} {Fn(Opcodes.Cond(i.Func)!)} {Opcodes.TestSymbols[i.Test]} {i.Value} -> {i.Target}",
            LifeForm.Switch => $"SWITCH {Fn(Opcodes.Cond(i.Func)!)}",
            LifeForm.Case => $"{def.Name} {Opcodes.TestSymbols[i.Test]} {i.Value} -> {i.Target}",
            _ => def.Args.Length == 0 ? def.Name : $"{def.Name}({Args(def.Args)})",
        };
    }

    // Every real scene as (numscene, record). HQR entry 0 is not a scene (see
    // MainWindow.BuildSceneEntries), so numscene = entry - 1. The archive's
    // own Count property runs ~4x too high (documented in HqrArchive), so the
    // real entry count comes from the header via HqrArchive.CountEntries.
    internal static IEnumerable<(int Scene, SceneRecord Record)> Scenes(HqrArchive archive)
    {
        var entries = HqrArchive.CountEntries(HqrPath);
        for (var i = 1; i < entries; i++)
        {
            if (!archive.IsValid(i)) continue;
            SceneRecord rec;
            try { rec = SceneRecord.Parse(archive.Read(i)); }
            catch (Exception e) { Console.WriteLine($"scene {i - 1}: PARSE FAILED: {e.Message}"); continue; }
            yield return (i - 1, rec);
        }
    }

    internal static string HqrPath = DefaultSceneHqr;

    private static int Stats(HqrArchive archive)
    {
        int scenes = 0, actors = 0, lifeScripts = 0, trackScripts = 0;
        int lifeFail = 0, trackFail = 0, badJump = 0, mismatch = 0;
        long lifeBytes = 0, trackBytes = 0;
        var lifeOps = new SortedDictionary<int, int>();
        var trackOps = new SortedDictionary<int, int>();
        var failures = new List<string>();

        foreach (var (scene, rec) in Scenes(archive))
        {
            scenes++;
            foreach (var a in rec.Actors)
            {
                actors++;
                Check(ScriptKind.Life, rec.Life(a).ToArray(), $"scene {scene} actor {a.Index} life", lifeOps, ref lifeScripts, ref lifeFail, ref lifeBytes);
                Check(ScriptKind.Track, rec.Track(a).ToArray(), $"scene {scene} actor {a.Index} track", trackOps, ref trackScripts, ref trackFail, ref trackBytes);
            }
        }

        void Check(ScriptKind kind, byte[] code, string who, SortedDictionary<int, int> ops, ref int count, ref int fail, ref long bytes)
        {
            if (code.Length == 0) return;
            count++;
            bytes += code.Length;
            List<Instr> ins;
            try { ins = kind == ScriptKind.Life ? Bytecode.DecodeLife(code) : Bytecode.DecodeTrack(code); }
            catch (ScriptFormatException e) { fail++; failures.Add($"{who}: {e.Message}"); return; }

            var starts = new HashSet<int>(ins.Select(i => i.Offset)) { code.Length };
            foreach (var i in ins)
            {
                ops[i.Op] = ops.GetValueOrDefault(i.Op) + 1;
                if (Bytecode.TryGetTarget(kind, i, out var t) && !starts.Contains(t))
                {
                    badJump++;
                    if (failures.Count < 40) failures.Add($"{who}: jump at {i.Offset} (op {i.Op}) targets {t}, not an instruction boundary");
                }
            }

            var re = kind == ScriptKind.Life ? Bytecode.EncodeLife(ins) : Bytecode.EncodeTrack(ins);
            if (!re.AsSpan().SequenceEqual(code))
            {
                mismatch++;
                if (failures.Count < 40) failures.Add($"{who}: re-encode differs from original");
            }
        }

        Console.WriteLine($"scenes={scenes} actors={actors}");
        Console.WriteLine($"life:  scripts={lifeScripts} bytes={lifeBytes} decodeFailures={lifeFail}");
        Console.WriteLine($"track: scripts={trackScripts} bytes={trackBytes} decodeFailures={trackFail}");
        Console.WriteLine($"jumps to non-boundary={badJump}  re-encode mismatches={mismatch}");
        foreach (var f in failures.Take(40)) Console.WriteLine("  " + f);

        Console.WriteLine("life opcode histogram:");
        foreach (var (op, n) in lifeOps) Console.WriteLine($"  {op,3} {Opcodes.Life((byte)op)?.Name,-26} {n}");
        Console.WriteLine("track opcode histogram:");
        foreach (var (op, n) in trackOps) Console.WriteLine($"  {op,3} {Opcodes.Track((byte)op)?.Name,-26} {n}");
        return lifeFail + trackFail + badJump + mismatch == 0 ? 0 : 1;
    }
}

// Track / life round-trip: decompile every script to C text, recompile the
// text, and require the exact original bytes.
internal static class RoundTrip
{
    public static int Run(HqrArchive archive, string mode)
    {
        int total = 0, ok = 0, flatScripts = 0;
        var reasons = new SortedDictionary<string, int>();
        var fails = new List<string>();
        foreach (var (scene, rec) in Program.Scenes(archive))
        {
            var syms = new SceneSymbols(rec);
            foreach (var a in rec.Actors)
            {
                if (mode is "life" or "all")
                {
                    total++;
                    var bytes = rec.Life(a).ToArray();
                    try
                    {
                        var text = LifeText.Decompile(bytes, a.Index, syms, null, m => { if (Environment.GetEnvironmentVariable("RT_VERBOSE") == "1") Console.WriteLine($"  scene {scene} actor {a.Index}: {m}"); reasons[m.Split(":").Last().Trim().Split(" at ")[0]] = reasons.GetValueOrDefault(m.Split(":").Last().Trim().Split(" at ")[0]) + 1; });
                        var compiled = LifeText.Compile(text, a.Index, syms);
                        compiled.ResolveExternals(r => LifeText.ResolveExternal(r, a.Index, syms, compiled));
                        if (compiled.Bytes.AsSpan().SequenceEqual(bytes)) ok++;
                        else fails.Add($"life scene {scene} actor {a.Index}: bytes differ");
                        if (text.Contains("goto ") || text.Contains("IF(") || text.Contains("ELSE(")) flatScripts++;
                    }
                    catch (Exception e) { fails.Add($"life scene {scene} actor {a.Index}: {e.GetType().Name}: {e.Message}"); }
                }
                if (mode is "track" or "all")
                {
                    total++;
                    var bytes = rec.Track(a).ToArray();
                    try
                    {
                        var text = TrackText.Decompile(bytes);
                        var back = TrackText.Compile(text).Bytes;
                        if (back.AsSpan().SequenceEqual(bytes)) ok++;
                        else fails.Add($"track scene {scene} actor {a.Index}: bytes differ ({bytes.Length} vs {back.Length})");
                    }
                    catch (Exception e) { fails.Add($"track scene {scene} actor {a.Index}: {e.Message}"); }
                }
            }
        }
        Console.WriteLine($"{mode}: {ok}/{total} scripts round-trip byte-exact; {flatScripts} life scripts needed some flat (goto/label) output");
        foreach (var f in fails.Take(25)) Console.WriteLine("  " + f);
        foreach (var (why, n) in reasons.OrderByDescending(p => p.Value)) Console.WriteLine($"  {n,5}  flat because: {why}");
        return ok == total ? 0 : 1;
    }
}

internal static class Show
{
    public static int Run(HqrArchive archive, string[] args)
    {
        var scene = int.Parse(args[1]);
        var actor = int.Parse(args[2]);
        var kind = args.Length > 3 ? args[3] : "track";
        var rec = SceneRecord.Parse(archive.Read(scene + 1));
        var a = rec.Actors[actor];
        var syms = new SceneSymbols(rec);
        if (kind == "track") Console.Write(TrackText.Decompile(rec.Track(a).ToArray(), $"scene {scene}, actor {actor} - track script"));
        else Console.Write(LifeText.Decompile(rec.Life(a).ToArray(), actor, syms, $"scene {scene}, actor {actor} - life script"));
        return 0;
    }
}

internal static class BodyNamesCommand
{
    public static int Run(string[] args)
    {
        var result = LBAAssembler.Lba2BodyNames.For(args[1]);
        int first = args.Length > 2 ? int.Parse(args[2]) : 0, count = args.Length > 3 ? int.Parse(args[3]) : result.Names.Count;
        for (var i = first; i < Math.Min(result.Names.Count, first + count); i++) Console.WriteLine($"{i}: {result.Names[i] ?? "(no name)"}");
        Console.WriteLine($"{result.Names.Count} bodies, {result.Names.Count(n => n is null)} without a name; warning: {result.Warning ?? "none"}");
        return 0;
    }
}

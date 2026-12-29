using System.Globalization;
using System.IO;
using System.Text;

namespace LBAAssembler.Terrain;

// The race car's setup (RaceCarSetup, kept in the settings) written as the engine's car file for its race-track mode (native RACEMOD.CPP), with
// what the game folder's RACETRACK.JSON says about the track: the start line, the checkpoints and the opponents' lines.
internal static class RaceCarEngineFile
{
    // An opponent as the engine is told of it: its name, its line, how many points before the start line it starts without a grid, its
    // skill (the engine's pace: the one to beat's the setup's, Pace; the others' drawn between Pace and PaceHi each race), its character
    // (Top, Grip: shares of the car's top speed and cornering, as its line was planned with: RaceTrackBuilder), the scenes' copies of its
    // car, whether it is the motorbike, only a time to beat (no car) or the one to beat, and its car's body (-1: not one of the racer's).
    internal sealed record Racing(string Name, List<int[]> Path, int Grid, int Pace, double Top, double Grip, Dictionary<int, int> Actors, bool Bike, bool Ghost,
        bool Main = false, int PaceHi = 0, int Body = -1)
    {
        // (a car that flies, bobbing over its line this far: RaceDriver.Hover; 0 none)
        public int Hover { get; init; }
    }

    // The others' skills, against the car setup's (the one to beat's): drawn at random between these, each race.
    public const int RandomBelow = 14, RandomAbove = 12;
    // (the game's inventory slots: the Burgomaster's key, and two items the story never gives whose boxes are taken for its own -- inv_box=)
    private const int BurgomasterKeySlot = 37, SendellBallSlot = 3, GardenBalsamSlot = 27;

    // The engine's car setup file (RACEMOD.CPP's format), with the start line, the checkpoints and the opponents from the game folder's
    // RACETRACK.JSON when it has one (each opponent's line in the file named in `pathFiles`, in the order of Opponents). Of an island with
    // a track in each weather file, the one the folder was built to race (RaceTrackService.Raced), in its weather; the other's cars are
    // kept out of sight. `story`: the game played as a game, not a race started on its line -- the story's gates and results (Citadel
    // Island's, RaceTrackStory) are written too.
    internal static string EngineFile(this RaceCarSetup car, RaceTrackService.TrackInfo? info, IReadOnlyList<string>? pathFiles = null, string? raisedFile = null, bool story = false,
        string? guideFile = null, string? lanesFile = null)
    {
        var track = info is null ? null : RaceTrackService.Raced(info);
        string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        var text = new StringBuilder("# LBA Assembler race car setup (read by the engine's race-track mode, RACEMOD.CPP)\n");
        // (the story: Twinsen at the wheel in his helmet on every island but Citadel's -- Citadel/CitadelOveralls.InstallHelmetBuggy; first,
        // so that a track's own car for him, drive_as= after it, still takes his car's place)
        var helmet = story && info is not null && RaceTrackIsland.ByName(info.Island) is var helmetIsland && helmetIsland != RaceTrackIsland.Citadel && helmetIsland != RaceTrackIsland.CitadelStorm;
        // (only once he has the helmet -- the gear slot at both, gloves and helmet, the clam's cave's: the user, 2026-11-18, "Getting into the
        // car on Desert Island shows Twinsen wearing the helmet even before he's found it")
        if (helmet) text.Append($"twinsen_body={Citadel.CitadelOveralls.HelmetBuggy} {Citadel.CitadelOveralls.HelmetBuggyFiring} {Citadel.CitadelOveralls.HelmetBuggySmall} {Citadel.CitadelOveralls.GlovesSlot} {Citadel.CitadelOveralls.GearBoth}\n");
        // (the track's best setup, when the setup says so: its top speed, acceleration and steering in place of the sliders' -- a dreamt
        // sprint's in place of the dream's own top speed too)
        var best = car.UseTrackSetups ? BestSetup(info) : null;
        if (best is not null) text.Append($"# the track's best setup (docs/LBA2_RACE_TRACK_STRESS_TEST.md): {best}\n");
        // (a dreamt sprint: the car's gears scaled to its own top speed -- Twinsen's car is a lot faster in his dream)
        text.Append((best is null ? car : car.With(best)).CarKeys(best is null && track?.Dream is { TopKmh: > 0 } scaled ? scaled.TopKmh : null,
            info is null ? null : RaceTrackIsland.ByName(info.Island).Name));
        // (his own car on a track that has one for him, when the setup leaves him his own: the Temple of Bú's pumpkin F1)
        if ((car.DriveAsKey is null || car.DriveAs is RaceCarSetup.LaserGreen or RaceCarSetup.LaserRed) && info is not null &&
            car.TrackCarKeys?.GetValueOrDefault(RaceTrackIsland.ByName(info.Island).Name) is { } own) text.Append(own);
        // (a line's height, when it has one: a lap that passes over itself crosses the line's place at other heights too)
        static string Height(RaceTrackService.StartLineInfo line) => line.Y is { } y ? $" {y}" : "";
        if (track?.StartLine is { } l) text.Append($"startline={l.CubeX} {l.CubeZ} {l.X0} {l.Z0} {l.X1} {l.Z1} {l.DirX} {l.DirZ}{Height(l)}\n");
        foreach (var c in track?.Checkpoints ?? new()) text.Append($"checkpoint={c.CubeX} {c.CubeZ} {c.X0} {c.Z0} {c.X1} {c.Z1} {c.DirX} {c.DirZ}{Height(c)}\n");
        // (the checkpoints seen: red lines across the road, for testing)
        if (track?.Checkpoints is { Count: > 0 }) text.Append($"checkpoint_lines={(car.ShowCheckpoints ? 1 : 0)}\n");
        // a raised road: the file with its middle, point by point (the engine's floor there)
        if (raisedFile is not null) text.Append($"raised={raisedFile}\n");
        // the road's room for the opponents to pass in (RACEMOD.CPP lanes=)
        if (lanesFile is not null) text.Append($"lanes={lanesFile}\n");
        // ... the lap's own points in it, and its branches after them (a shortcut off the lap and back onto it)
        if (raisedFile is not null && track?.RaisedLap is { } lapPoints && track.RaisedBranches is { Count: > 0 } branches)
        {
            text.Append($"raised_lap={lapPoints}\n");
            foreach (var b in branches) text.Append($"raised_branch={string.Join(' ', b)}\n");
        }
        // ... and how much its grade changes a car's speed (a rollercoaster of a lap)
        if (raisedFile is not null && track?.Gravity is { } gravity and > 0) text.Append($"gravity={N(gravity)}\n");
        // ... and the camera that rides the road behind the car: how far behind (units), how high, how far ahead it looks (and whether it goes
        // across with the car off the road onto a floor beside it: the Temple of Bú's)
        if (raisedFile is not null && track?.RailCamera is { Length: >= 3 and <= 6 } cam)
            text.Append($"railcam={N(cam[0] * 512)} {N(cam[1])} {N(cam[2] * 512)}{string.Concat(cam.Skip(3).Select(v => " " + N(v)))}\n");
        // Celebration Island's file with the statue, or (the lava lake's track) the one before it rises, whatever the game's own variable says
        if (info is not null && RaceTrackIsland.ByName(info.Island) is { } raced && (raced.Statue || raced.OtherFile)) text.Append($"statue={(raced.Statue ? 1 : 0)}\n");
        // an island drawn from a file the game never loads (the old moon's MOON.ILE, as island 3), and the lap's vertical loops
        if (info is not null && RaceTrackIsland.ByName(info.Island) is { RaceFile: { } raceFile } fileIsland)
        {
            text.Append($"island_file={fileIsland.IslandByte} {raceFile}\n");
            // (and its own palette and sky: the Temple of Bú's)
            if (fileIsland.Look is { } look) text.Append($"island_palette={look.Palette}\nisland_sky={look.Sky}\n");
            // (October's falling leaves north of the border, November's snow south of it: the Long Table's)
            if (fileIsland == RaceTrackIsland.Harvest)
            {
                text.Append(LBAAssembler.Terrain.Harvest.HarvestTrack.LeavesLine);
                var plan = RaceTrackPlan.Built(fileIsland);
                foreach (var s in plan.Spills ?? Array.Empty<double[]>())
                    text.Append($"spill={N((s[0] + plan.OriginCellX) * 512)} {N(s[2])} {N((s[1] + plan.OriginCellZ) * 512)}\n");
            }
        }
        // the race's own music in place of its scenes' (the Temple of Bú's: LBA1's temple music), a file in the game folder
        if (track?.Music is { } music) text.Append($"music={music}\n");
        foreach (var loop in track?.Loops ?? new()) text.Append($"loop={string.Join(' ', loop)}\n");
        // (the rail holding the car on the road even where it lies on the ground: the Emperor's palace's)
        if (raisedFile is not null && info is not null && RaceTrackIsland.ByName(info.Island) is { RailHeld: true }) text.Append("rail_held=1\n");
        // (the Island of the Francos: every car on Gazogem fuel all race, none from a mushroom)
        if (info is not null && RaceTrackIsland.ByName(info.Island) is { FuelAlways: true }) text.Append("fuel_always=1\n");
        // (the car driven freely off the race: no rescue back onto the road -- Citadel Island's; and every island's in the story, the user,
        // 2026-11-17: "We need to stop our back on the road script kicking in until the race has started" -- it moved the car in the Temple
        // of Bú's scripted drive and about the Emerald Moon's pit lane)
        if (info is not null && (story || RaceTrackIsland.ByName(info.Island) is { RoamFree: true })) text.Append("roam_free=1\n");
        // (game variables held while it races: travel cutscenes kept from playing -- Otringal's Dino-Fly landing)
        // (the story's file: not those the story leaves to the game's own scripts -- Wannies Island's elevator ride, StoryUnheldVars)
        if (info is not null && RaceTrackIsland.ByName(info.Island) is { } heldOn)
            foreach (var (n, value) in heldOn.HeldVars)
                if (!(story && heldOn.StoryUnheldVars.Contains(n))) text.Append($"vargame={n} {value}\n");
        // the pipes over the road: their steam and the oil they drip onto it
        foreach (var steam in track?.Steam ?? new()) text.Append($"steam={string.Join(' ', steam)}\n");
        foreach (var drip in track?.Drips ?? new()) text.Append($"drip={string.Join(' ', drip)}\n");
        foreach (var jet in track?.Jets ?? new()) text.Append($"jet={string.Join(' ', jet)}\n");
        foreach (var wall in track?.RoadWalls ?? new()) text.Append($"road_wall={string.Join(' ', wall)}\n");
        if (track?.JetSignals is { } signals) text.Append($"jet_signals={string.Join(' ', signals)}\n");
        foreach (var place in track?.JetSignalPlaces ?? new()) text.Append($"jet_signal={string.Join(' ', place)}\n");
        // the barriers across the mouths of spurs shut while racing (raised_branch='s fifth number): boom down then, up otherwise
        foreach (var gate in track?.SpurGates ?? new()) text.Append($"spur_gate={string.Join(' ', gate)}\n");
        foreach (var tunnel in track?.Tunnels ?? new()) text.Append($"tunnel={string.Join(' ', tunnel)}\n");
        // the spaceships it flies over their pads on the road (Otringal's square island)
        foreach (var shuttle in track?.Shuttles ?? new()) text.Append($"shuttle={string.Join(' ', shuttle)}\n");
        // the lava's balls of fire (Volcano Island)
        foreach (var ball in track?.LavaBalls ?? new()) text.Append($"lavaball={string.Join(' ', ball)}\n");
        // (the game's lava ball, bigger, that they and the lava fall throw: RaceTrackOil.InstallLavaBall)
        if (track?.LavaBallModel is { } lavaBall && (track.LavaBalls is { Count: > 0 } || track.LavaFalls is { Count: > 0 } || track.LavaGeysers is { Count: > 0 }))
            text.Append($"lava_ball_model={lavaBall}\n");
        // ... its lava fall, across its face, and its boost panels (Volcano Island's, 2026-10-10)
        foreach (var fall in track?.LavaFalls ?? new()) text.Append($"lavafall={string.Join(' ', fall)}\n");
        foreach (var geyser in track?.LavaGeysers ?? new()) text.Append($"lavageyser={string.Join(' ', geyser)}\n");
        foreach (var shard in track?.CrystalShards ?? new()) text.Append($"crystalshards={string.Join(' ', shard)}\n");
        if (track?.CrystalShardModels is { Length: 2 } shardModels && track.CrystalShards is { Count: > 0 }) text.Append($"crystal_shard_model={shardModels[0]} {shardModels[1]}\n");
        if (track?.WindowSmash is { Length: 12 } windowSmash) text.Append($"smash_window={string.Join(' ', windowSmash)}\n");
        foreach (var panel in track?.BoostPanels ?? new()) text.Append($"boostpanel={string.Join(' ', panel)}\n");
        // the machine guns on their knolls, each followed by where its bullets land (Otringal's)
        foreach (var g in track?.Gunners ?? new())
        {
            if (g.Length < 6) continue;
            text.Append($"gunner={string.Join(' ', g.Take(6))}\n");
            for (var k = 6; k + 3 < g.Length; k += 4) text.Append($"gunner_target={g[k]} {g[k + 1]} {g[k + 2]} {g[k + 3]}\n");
        }
        // the island's own guns, each burst at a car outside that it picks (Island CX's cannons)
        foreach (var h in track?.Hunters ?? new())
        {
            if (h.Length < 6) continue;
            text.Append($"gunner={h[0]} {h[1]} 0 {h[2]} {h[3]} {h[4]}\n");
            text.Append($"gunner_hunt={h[5]}\n");
        }
        // the roulette wheel the lap runs through, its head turning and its ball rolling (Otringal's)
        if (raisedFile is not null && track?.Roulette is { Length: >= 15 } wheel)
        {
            text.Append($"roulette={string.Join(' ', wheel)}\n");
            if (track.RouletteBalls is > 1 and var balls) text.Append($"roulette_balls={balls}\n");
            if (track.RoulettePockets is { } pockets) text.Append($"roulette_pockets={pockets}\n");
        }
        // the gas monsters that rise out of the gas beside the road to bite cars (Otringal's)
        foreach (var monster in track?.GasMonsters ?? new()) text.Append($"gasmonster={string.Join(' ', monster)}\n");
        // the flying gas monsters, to and fro beside the road, spitting fire balls (Island CX's hall)
        foreach (var flyer in track?.Flyers ?? new()) text.Append($"flyer={string.Join(' ', flyer)}\n");
        foreach (var spook in track?.Spooks ?? new()) text.Append($"spook={string.Join(' ', spook)}\n");
        // the witches diving at Twinsen's car, and what jumps up beside the road (the Temple of Bú's)
        foreach (var dive in track?.Dives ?? new()) text.Append($"dive={string.Join(' ', dive)}\n");
        foreach (var scare in track?.Scares ?? new()) text.Append($"scare={string.Join(' ', scare)}\n");
        // the giant web the lap drives through, each followed by its parts (the Temple of Bú's)
        for (var i = 0; i < (track?.GiantWebs?.Count ?? 0); i++)
        {
            text.Append($"web={string.Join(' ', track!.GiantWebs![i])}\n");
            foreach (var part in (track.WebParts ?? new()).Where(p => p.Length >= 6 && p[0] == i)) text.Append($"web_part={string.Join(' ', part.Skip(1))}\n");
        }
        // the flag marshal by the start line: the start flag dropped at GO, the chequered flag waved at the finish -- on her plinth beside the
        // road, and for the start on the road between the grid's columns (the Temple of Bú's)
        // (not on Polar Island: the user, 2026-12-29, "Can we Remove the race marshal from Polar island, if they have any important lines give
        // them to the grobo" -- her only words were the count-down, his now, CountVoice; and in the race game he stands in her place, below)
        if (track?.Marshal is { Length: >= 10 } marshal && !(info is not null && RaceTrackIsland.ByName(info.Island) == RaceTrackIsland.Polar))
        {
            text.Append($"marshal={string.Join(' ', marshal.Take(10))}\n");
            if (marshal.Length >= 11 && marshal[10] >= 0) text.Append($"marshal_plinth={marshal[10]}\n");
            // (one flag in hand at a time: the green till the finish, then the chequered -- Temple.TempleMarshal.GreenOnly, CheckOnly)
            text.Append($"marshal_flags={marshal[1] + Temple.TempleMarshal.GreenOnly} {marshal[1] + Temple.TempleMarshal.CheckOnly}\n");
            // (not on the Emerald Moon: there she stays off the road for the whole race, the user, 2026-11-17: "we also need the race marshall
            // totally off the track for the duration of the race")
            var offRoad = info is not null && RaceTrackIsland.ByName(info.Island) == RaceTrackIsland.Emerald;
            if (marshal.Length >= 15 && !offRoad) text.Append($"marshal_start={string.Join(' ', marshal.Skip(11).Take(4))}\n");
        }
        // the people watching the race (the town circuit's grandstand's)
        if (info is not null && RaceTrackIsland.ByName(info.Island).Crowd is { } crowd) text.Append($"crowd={crowd.File}\n");
        // Zoe in the pit box by the start line, in the story's races from chapter 2 (RaceTrackPitCrew): a pit stop under 20 km/h beside her
        if (story && track?.PitCrew is { Length: >= 8 } pit && RaceTrackPitCrew.InStory(info?.Island, track.Dream is not null))
        {
            text.Append($"pit_crew={string.Join(' ', pit.Take(8))}\n");
            text.Append($"pit_line={RaceTrackPitCrew.Line}\n");
        }
        // Twinsen may get out of his car (Space, stopped) and explore while the race goes on (the Temple of Bú's secret party)
        if (track?.OnFoot == true) text.Append("on_foot=1\n");
        if (car.HideRaceSky) text.Append("race_sky=0\n");
        // how far the race sees, over the island's own
        if (info is not null && RaceTrackIsland.All.FirstOrDefault(i => string.Equals(i.Name, info.Island, StringComparison.OrdinalIgnoreCase))?.View is { } view) text.Append($"view={view.Far} {view.Fog}\n");
        // the people in the cars' way, stepping out at them, striking and throwing (the Emperor's palace's)
        // (Felix fishing crabs up at the cars, in races and trials; in the story he is at his own place: scene 43's actor 2)
        foreach (var guard in (track?.Guards ?? new()).Where(g => !story || g[0] != RaceTrackGuards.Felix)) text.Append($"guard={string.Join(' ', guard)}\n");
        if (!story && track?.Guards?.Any(g => g[0] == RaceTrackGuards.Felix) == true) text.Append("hide_actor=43 2\n");
        if (track?.CrabModel is { } crab) text.Append($"guard_crab={crab}\n");
        if (track?.BarrelModel is { } barrel) text.Append($"guard_barrel={barrel}\n");
        foreach (var room in track?.FootRooms ?? new()) text.Append($"foot_room={string.Join(' ', room)}\n");
        // (the small monkey monsters only throw: their reach and pace are no one's)
        if (track?.Guards is { Count: > 0 } people && people.Any(g => g[0] < RaceTrackGuards.Monkey)) text.Append($"guard_size={(int)Math.Round(RaceTrackGuards.Size * 100)}\n");
        foreach (var teleport in track?.Teleports ?? new()) text.Append($"teleport={string.Join(' ', teleport)}\n");
        // where the raised road's rail lets a car go off its edge, down to the road under it (the Temple of Bú's spiral drop)
        foreach (var open in track?.RailOpens ?? new()) text.Append($"rail_open={string.Join(' ', open)}\n");
        if (info is not null && RaceTrackIsland.ByName(info.Island).Scale > 1) text.Append($"tunnel_scale={RaceTrackIsland.ByName(info.Island).Scale}\n");
        // the pit lanes on the ground, for the mini-map: 20 points a line (the engine reads lines of up to 512 characters)
        for (var r = 0; r < (track?.MapRoads?.Count ?? 0); r++)
            foreach (var chunk in track!.MapRoads![r].Chunk(40)) text.Append($"map_road={r} {string.Join(' ', chunk)}\n");
        // the giant frog the lap drives through, its mouth opening and shutting (Wannies Island's)
        foreach (var frog in track?.Frogs ?? new()) text.Append($"frog={string.Join(' ', frog)}\n");
        // where the camera stands while the car flies a drop
        foreach (var dropCam in track?.JumpCameras ?? new()) text.Append($"jumpcam={string.Join(' ', dropCam)}\n");
        // the jumps the engine carries the car over (places in the raised road's file), and the island's scenes by cube for the cube
        // changes their flights make
        if (raisedFile is not null) foreach (var arc in track?.ArcJumps ?? new()) text.Append($"arcjump={string.Join(' ', arc)}\n");
        // (and the teleporters' into another cube: the Temple of Bú's hidden passage)
        if (raisedFile is not null && (track?.ArcJumps is { Count: > 0 } || track?.Teleports is { Count: > 0 })) foreach (var c in track!.CubeScenes ?? new()) text.Append($"cube_scene={string.Join(' ', c)}\n");
        // where the cars drive where they like: its floor, the camera on the car's trail (the Emperor's palace's rooms)
        foreach (var area in track?.OpenAreas ?? new()) text.Append($"open_area={string.Join(' ', area)}\n");
        // the grid spots, and whether a qualifying lap sets the order the cars line up in (RACEMOD.CPP)
        foreach (var g in track?.Grid ?? new()) text.Append($"grid={string.Join(' ', g)}\n");
        foreach (var g in track?.Pits ?? new()) text.Append($"pit={string.Join(' ', g)}\n");
        if (track?.Grid is { Count: > 0 }) text.Append($"qualifying={(car.Qualifying && track.Dream is null ? 1 : 0)}\n");
        // (Citadel 2 -- the town circuit -- and the Desert: a qualifying lap before every race, the race game's "skip qualifying" or not --
        // the user, 2026-11-06; RACEMOD.CPP qualifying_always=. And the Emerald Moon and Otringal, the user, 2026-11-17: "We need to force a
        // qualifying lap on Emerald moon", "We need to force a qualifying lap on Otringal also")
        if (track?.Grid is { Count: > 0 } && track.Dream is null && info is not null && RaceTrackIsland.ByName(info.Island) is var qualIsland
            && (qualIsland == RaceTrackIsland.Desert || qualIsland == RaceTrackIsland.Emerald || qualIsland == RaceTrackIsland.Otringal
                || (qualIsland == RaceTrackIsland.Citadel && ReferenceEquals(track, info.Twin))))
            text.Append("qualifying_always=1\n");
        // a dreamt sprint (Polar Island's): start line to finish line once, its intro, and a win's waking up (a loss runs it again)
        if (track?.Dream is { } dream)
        {
            var f = dream.Finish;
            text.Append($"sprint=1\nrace_laps=1\nfinishline={f.CubeX} {f.CubeZ} {f.X0} {f.Z0} {f.X1} {f.Z1} {f.DirX} {f.DirZ}{Height(f)}\n");
            // (Polar Island's, in the story: the story's start in place of the intro -- FunFrock drives off, the grobo gives Twinsen the key --
            // and the end of the race the end of the dream whoever gets there first: PolarDream's chase. Anywhere else -- a time trial, Track
            // select's race -- no chase, FunFrock in his car on the grid: the dream's end alone, wake=, which its finish's flight wakes him
            // from -- wake_flight=, below -- and the people of the story's start out of sight, hide_actor= (FunFrock's words waited for a key
            // at a trial's start, and he stood on the road, 2026-10-28; and out of his car in race mode, "should only be in story mode", 2026-10-31))
            if (info is not null && RaceTrackIsland.ByName(info.Island) == RaceTrackIsland.Polar)
            {
                if (story && car.Opponents(track).Any(o => o.Main))
                    // (Twinsen says nothing -- -1: a line stopped his car where it was, 2026-12-11 -- and the grobo speaks only to him on foot)
                    text.Append($"chase={LBAAssembler.Terrain.Polar.PolarDream.ChaseFunFrockText} -1 " +
                                $"{LBAAssembler.Terrain.Polar.PolarGrobo.Entity} {LBAAssembler.Terrain.Polar.PolarDream.ChaseGroboText} {LBAAssembler.Terrain.Polar.PolarGrobo.KeyVar}\n" +
                                $"chase_lead={LBAAssembler.Terrain.Polar.PolarDream.ChaseLeadCells}\nchase_head={LBAAssembler.Terrain.Polar.PolarDream.ChaseHeadCells}\ndream_any_end=1\nwake={dream.WakeScene} {dream.WakeText} {dream.WakeActor}\n" +
                                // (Twinsen caught FunFrock: Zoe's waking line and FunFrock's at the final say so -- RaceTrackStory.DreamCaught)
                                $"won_set={RaceTrackStory.DreamCaught} 1\n" +
                                (info.ChaseCar is [var cb, var ca, var ce] ? $"chase_car={cb} {ca} {ce}\n" : ""));
                else
                {
                    text.Append($"wake={dream.WakeScene} {dream.WakeText} {dream.WakeActor}\n");
                    // (the first of them the grobo with the digger, who says the race game's count-down: there beside the line, where the marshal
                    // stood, not between the cars on the grid -- the island's cell of her place its scene's)
                    var atStart = info.StoryPeople ?? new();
                    const int CubeUnits = 32768;
                    var grobo = !story && atStart.Count > 0 && track?.Marshal is { Length: >= 10 } hers ? hers : null;
                    if (grobo is not null)
                        text.Append($"actor_at={Path.GetFileNameWithoutExtension(RaceTrackIsland.Polar.IleFile)} {atStart[0][0]} {atStart[0][1]} {grobo[6] % CubeUnits} {grobo[8]} {grobo[7] % CubeUnits} {grobo[9]}\n");
                    foreach (var p in atStart.Skip(grobo is null ? 0 : 1)) text.Append($"hide_actor={p[0]} {p[1]}\n");
                    // (key_var= until 2026-12-11, for LBRA issue 22: the digger needs no key now -- PolarGrobo)
                }
            }
            else text.Append($"intro={dream.IntroText}\nlose={dream.LoseText}\nwake={dream.WakeScene} {dream.WakeText} {dream.WakeActor}\n");
            // (won: scene 0's opening wakes Twinsen up in his bed)
            if (dream.WinVar >= 0) text.Append($"win={dream.WinVar} 1\n");
            // (and the finish line a jump's lip: he wakes up in mid-flight)
            if (dream.WakeFlight > 0) text.Append($"wake_flight={dream.WakeFlight}\n");
            // (and awake, the car's own gears again: the dream's are scaled to its top speed)
            var gears = Math.Clamp(car.Gears, 1, RaceCarSetup.MaxGears);
            text.Append($"after_gears={string.Join(' ', Enumerable.Range(0, gears).Select(g => RaceCarSetup.KmhToUnits(Math.Clamp(car.TopKmh(g), 3, 150))))}\n");
        }
        // (in the story the weather is the game's own: the set picks the track that goes with it)
        // (and not for a dreamt race, which picks up the story: Twinsen wakes up in the game's own weather)
        if (!story && track?.Dream is null && RaceTrackService.FineWeather(info, car.FineWeather)) text.Append("weather=fine\n");
        if (track?.StoryArrow is >= 0 and var arrow) text.Append($"holo_arrow={arrow}\n");
        var opponents = car.Opponents(track);
        // (who races isn't also standing about the island, in a race: the user, 2026-10-31, of Citadel 2's thief, "he's fine there for time trials,
        // but I think he's one of the race participants so we don't want him in two places at the same time". The story keeps its people)
        if (!story)
            foreach (var body in opponents.SelectMany(o => RaceTrackCharacterCars.All.Where(c => c.Generic == o.Body)).Select(c => c.Character).Distinct())
                text.Append($"race_driver_body={body}\n");
        for (var i = 0; i < opponents.Count && pathFiles is not null && i < pathFiles.Count; i++)
        {
            // (the engine's first opponent is "opponent_", the next "opponent2_" and so on)
            var key = i == 0 ? "opponent" : $"opponent{i + 1}";
            var o = opponents[i];
            // (in the story, the island's own easing: RaceTrackIsland.StorySkill -- not on a time to beat)
            var easing = story && !o.Ghost && info is not null ? RaceTrackIsland.ByName(info.Island).StorySkill : 0;
            var pace = o.PaceHi > 0 ? $"{Math.Clamp(o.Pace + easing, 10, 300)} {Math.Clamp(o.PaceHi + easing, 10, 300)}" : $"{Math.Clamp(o.Pace + easing, 10, 300)}";
            if (easing != 0) text.Append($"# (the story's race on {info!.Island}: every skill {easing:+0;-0} -- RaceTrackIsland.StorySkill)\n");
            text.Append($"# {o.Name}{(o.Main ? " (the one to beat)" : "")}\n{key}_path={pathFiles[i]}\n{key}_grid={o.Grid}\n{key}_pace={pace}\n");
            // (its car at half its size, for the lightning spell: RaceTrackSmallCars)
            if (!o.Bike && o.Body >= 0 && !o.Ghost) text.Append($"{key}_small={RaceTrackSmallCars.SmallOf(o.Body)}\n");
            // (a car that flies -- the Temple of Bú's witch on her broomstick, no wheels --: bobbing gently over its line as it goes, drawn
            // only: its place along the line and what meets it are any car's)
            if (o.Hover > 0 && !o.Ghost) text.Append($"{key}_hover={o.Hover} {RaceDriver.HoverMs}\n");
            text.Append($"{key}_top={(int)Math.Round(o.Top * 100)}\n{key}_grip={(int)Math.Round(o.Grip * 100)}\n{key}_catchup={(car.OpponentsFightBack ? RaceCarSetup.CatchUpPercent : 0)}\n");
            text.Append($"{key}_name={o.Name}\n");
            // (in the story, a driver who is somewhere else until the story lets him race: HAL in the moon base -- RaceTrackStory.OpponentWhen)
            if (story && info is not null && RaceTrackStory.OpponentWhen(RaceTrackIsland.ByName(info.Island), o.Name) is { } when) text.Append($"{key}_when={when}\n");
            // (the animations it stands and drives with: the cars' are the racer entity's 0 and 1, the bike's his own)
            if (o.Bike) text.Append($"{key}_anim={RaceTrackScenes.BikerIdleAnim} {RaceTrackScenes.BikerRideAnim}\n");
            foreach (var (scene, actor) in o.Actors) text.Append($"{key}_actor={scene} {actor}\n");
        }
        // a time to beat (a driver with no car: Raph's on Citadel Island's storm track), and in the story what beating it does
        var ghost = opponents.FindIndex(o => o.Ghost);
        var storm = story && info?.Story is not null && track is not null && ReferenceEquals(track, info) && info.Twin is not null;
        var town = story && info?.Story is not null && track is not null && ReferenceEquals(track, info.Twin);
        var lava = story && info?.Story is { Seller: true };
        // no opponent raced: the one to beat's line all the same, for what follows a line (the jet-pack, the penguins, the laps, the rescue)
        if (opponents.Count == 0 && guideFile is not null && Guide(track) is { } guide)
            text.Append($"# no opponent raced: {guide.Name}'s line, to drive by\nguide_path={guideFile}\nguide_top={(int)Math.Round(guide.Top * 100)}\nguide_grip={(int)Math.Round(guide.Grip * 100)}\n");
        // the one to beat, with a car (a race's win is finishing ahead of him)
        var main = opponents.FindIndex(o => o.Main && !o.Ghost);
        if (main >= 0) text.Append($"main={main + 1}\n");
        // the race's level, on every track raced against opponents (the Temple of Bú's own, the others' RaceDifficulty.Standard since
        // 2026-11-06): the one the setup races and every level's numbers -- the race game's Difficulty page, or Story Mode's, adds its own
        // pick after them (RACEMOD.CPP difficulty=, RaceDifficulty)
        if (opponents.Any(o => !o.Ghost) && info is not null && RaceTrackIsland.ByName(info.Island).RaceLevels is { Length: 3 } levels)
        {
            var level = Math.Clamp(car.Difficulty, RaceDifficulty.Easy, RaceDifficulty.Hard);
            text.Append($"# the race's level: {RaceDifficulty.Name(level)} (0 easy, 1 medium, 2 hard)\ndifficulty={level}\n");
            for (var n = 0; n < levels.Length; n++) text.Append(levels[n].Line(n, car.OpponentsFightBack)).Append('\n');
        }
        // the power-ups: the mushrooms along the lap and the penguin of each scene
        if (car.PowerUps && track?.Mushrooms is { Count: > 0 } mushrooms)
        {
            text.Append("powerups=1\n");
            text.Append($"penguin_mode={(car.PenguinsWalk ? "walk" : "fuse")}\n");
            // (and the height each stands at on the road: built out of sight since 2026-10-05, older builds stand them there)
            foreach (var m in mushrooms) text.Append($"mushroom={string.Join(' ', m)}\n");
            foreach (var pg in track.Penguins ?? new()) text.Append($"penguin={pg[0]} {pg[1]}\n");
            foreach (var oil in track.Oil ?? new()) text.Append($"oil={oil[0]} {oil[1]}\n");
            foreach (var fake in track.Fakes ?? new()) text.Append($"fake={fake[0]} {fake[1]}\n");
            // (the laser cars' bolts: the game's own, whatever a track built before them noted -- RaceTrackLasers)
            text.Append($"laser_models={RaceTrackLasers.Green} {RaceTrackLasers.Red}\n");
            // (the oil's drum, which the item box shows)
            if (track.OilIcon is { } icon) text.Append($"oil_icon={icon}\n");
            // (the golden Gazogem, the roulette wheel's super jackpot)
            if (track.GoldIcon is { } gold) text.Append($"gold_icon={gold}\n");
            // (the super jet-pack the car turns into while it drives it)
            if (track.SuperJetModel is { } jetModel) text.Append($"superjet_model={jetModel}\n");
            // (Twinsen's buggy at half its size, for an opponent's lightning)
            if (track.TwinsenSmall is { } small) text.Append($"twinsen_small={(helmet ? Citadel.CitadelOveralls.HelmetBuggySmall : small)}\n");
            // (the ghost power-up, the Temple of Bú's: its ghost and its icon)
            if (track.Haunt is [var hauntGhost, var hauntIcon]) text.Append($"haunt={hauntGhost} {hauntIcon}\n");
            if (track.Balloons is { Length: > 0 } balloons) text.Append($"haunt_balloons={string.Join(' ', balloons)}\n");
        }
        if (ghost >= 0) text.Append($"beat={ghost + 1}{(storm ? $" {RaceTrackStory.BeatVar} 1" : "")}\n");
        // (the count-down said aloud by the flag marshal: Flick on Citadel Island and the Desert, the race marshal's voice elsewhere --
        // RACEMOD.CPP count_voice=, the clips RaceSounds' sounds\countdown; the user, 2026-12-01)
        if (info is not null) text.Append($"count_voice={CountVoice(RaceTrackIsland.ByName(info.Island))}\n");
        // the story's gates and the town circuit's race: Mr. Paul lets no one race without racing gloves; the aliens' track is ready the day
        // after the storm, once Twinsen has slept; three laps, and a win is Mr. Paul's ferry ticket
        if (storm) text.Append($"gate={RaceTrackStory.GlovesSlot} 1 Mr. Paul: driving gloves first!\n");
        // (Mr. Paul's lesson the first time Twinsen drives up to him: the car stopped for it, then the handbrake's tips on the screen --
        // RACEMOD.CPP drive_tips=, RaceTrackStory.DriveTipsVar; the user, 2026-12-14)
        if (storm) text.Append($"drive_tips={RaceTrackStory.DriveTipsVar} {RaceTrackStory.DriveTipsAsked}\n");
        // (no second gate for having told Mr. Paul or Raph he's ready, RaceTrackStory.TrialReady, since 2026-12-07 -- the user: "we also have
        // to speak to Raph on the start line to trigger the lap timer, this is counter intuitive", Flick at her plinth saying "Drive up to
        // the line whenever you're ready, and I'll drop the flag for you": the gloves on, the next crossing of the line times the lap)
        // (no gate for the racing overalls since 2026-11-14: its line ran off the screen, and the user: "I'm not sure why we've added it,
        // let's remove it")
        // the storm track's story: Raph laps it in his car -- the town circuit's copies of it, out of sight in the storm -- until Twinsen comes
        // to talk to him, then it stands parked by the start line; and his line that tells the time to beat has it in
        if (storm && ghost >= 0 && info!.Story is { } st)
        {
            if (st.RaphTime >= 0) text.Append($"beat_text={st.RaphTime}\n");
            var laps = info.Twin?.Drivers?.FirstOrDefault(d => d.Name == opponents[ghost].Name && !d.Ghost && d.Actors.Count > 0);
            if (laps is not null)
            {
                text.Append($"parade={ghost + 1} {RaceTrackStory.RaphHere} 1\n");
                // (after the lighthouse: Raph back at the track lapping, and its laps timed only in Flick's lap session)
                text.Append(RaceTrackStory.StormAfterSpell);
                // (on a break, his car parked by the start line and he beside it, from the Weather Wizard's word till he is off to the
                // lighthouse -- the user, 2026-12-19: "After Twinsen has spoken to the weather wizard let's have Raph taking a break from
                // driving at the side of the track to make it easier for Twinsen to talk to him")
                text.Append($"parade_rest={RaceTrackStory.StormStep} {RaceTrackStory.StepRaph} {RaceTrackStory.StepLighthouse}\n");
                foreach (var (scene, actor) in laps.Actors) text.Append($"parade_actor={scene} {actor}\n");
                if (st.RaphPark is [var ps, var px, var py, var pz, var pb]) text.Append($"parade_park={ps} {px} {py} {pz} {pb}\n");
                // (his time beaten: a lap of honour, the pilot at the wheel, and up by him and Zoe -- the user, 2026-11-10)
                if (st.VictoryStop is [var vx, var vz]) text.Append($"victory_lap={vx} {vz}\n");
                // (he pulls up beside Twinsen on the start line, tyres screeching, and yells at him to get off the track)
                // (and stays there, beside him on the road, Raph to be talked to at his car, until Twinsen drives with his gloves on: then to
                // his park)
                if (st.RaphYell >= 0) text.Append($"parade_stop={st.RaphYell} {st.RaphEntity} {RaceTrackStory.GlovesSlot}\n");
                // (stopped, he always answers, from the car's own copies wherever he himself isn't there to -- RaceTrackStory.LateLines)
                if (st.RaphTalks) text.Append("parade_talk=1\n");
                // (his car empty while he stands out of it beside it: the user, 2026-11-12, "We also have Raph both in his car and standing up")
                if (st.RaphYell >= 0 && RaceTrackCharacterCars.EmptyGeneric(RaceTrackCharacterCars.Raph.Generic) is { } raphEmpty) text.Append($"parade_empty={raphEmpty}\n");
                // (and lapping, he pulls up for the townsman who walks across the track ahead of him, yells at him, and drives on)
                if (st.WalkerYell >= 0 && st.Walkers is { Length: > 0 } walkers) text.Append($"parade_walker={st.WalkerYell} {string.Join(' ', walkers)}\n");
            }
        }
        if (town)
        {
            text.Append($"gate={RaceTrackStory.DayVar} {RaceTrackStory.Rested} The new track opens tomorrow\n");
            // (and Twinsen in his racing outfit: the Cup's rules, Flick's and the herald's word -- the user, 2026-12-14, "Twinsen was supposed
            // to require his racing outfit to take part in the Citadel 2 race, but this nolonger seems to be a requriement". The storm track's
            // gate for it stays gone: its line ran off the screen there, and the user, 2026-11-14, "I'm not sure why we've added it")
            text.Append($"gate={Citadel.CitadelOveralls.OverallsSlot} 1 The herald: your racing outfit first!\n");
            // (and the entry paid to Mr. Paul at the start line -- the user, 2026-11-16: "Let's force Twinsen to have to have paid Mr. Paul the
            // entry fee before he may enter the race")
            text.Append($"gate={RaceTrackStory.EntryPaid} 1 The herald: {RaceTrackStory.EntryFee} kashes entry fee first!\n");
            // (and six cars on the grid: Luc's barrel back on four wheels -- RaceTrackStory.Chapters.cs, Yard)
            text.Append($"gate={RaceTrackStory.QLucCar} {RaceTrackStory.WheelFitted} The herald: six cars! Luc's a wheel short.\n");
            text.Append($"race_laps={RaceTrackStory.RaceLaps}\nwin={RaceTrackStory.WonVar} 1\n");
        }
        // Celebration Island's lava lake: three laps against the souvenir seller; ahead of him he tells what he knows (RaceTrackStory)
        if (lava) text.Append($"race_laps={RaceTrackStory.RaceLaps}\nwin={RaceTrackStory.SellerBeaten} 1\nfinish={RaceTrackStory.SellerRaced} 1\n");
        // (the Dark Monk statuettes in the exam pages' slot, counted -- RaceTrackStory.Errands StatuetteModel -- in both of Celebration Island's
        // files: on the island with the statue, the slot held its own thing, the Dean's exam pages, and a statuette found said so -- the user,
        // 2026-12-01: "Twinsen got told he'd found a dean exam paper on celebration island")
        if (story && info is not null && RaceTrackIsland.ByName(info.Island) is { } celebration && celebration.IslandByte == RaceTrackIsland.Celebration.IslandByte) text.Append($"inv_count={RaceTrackStory.PagesSlot}\ninv_kinds={RaceTrackStory.PagesSlot} {string.Join(' ', Enumerable.Repeat(RaceTrackStory.StatuetteModel, 4))}\n");
        // (... and that slot's own thing, the pages, said again where they are carried, the Desert and Citadel: the engine keeps what a file read
        // before it gave the slot -- the statuettes, the Moon post -- and in an older game loaded after one there the pages were those, 2026-12-28)
        if (story && info is not null && RaceTrackIsland.ByName(info.Island) is { } twinsun && (twinsun.IslandByte == RaceTrackIsland.Desert.IslandByte || twinsun.IslandByte == RaceTrackIsland.Citadel.IslandByte)) text.Append($"inv_kinds={RaceTrackStory.PagesSlot} {string.Join(' ', Enumerable.Repeat(RaceTrackStory.PagesSlot, 4))}\n");
        // chapters 11-14's gates and what their wins set (the volcano's slabs, Island CX's key, the palace's Emperor, the final: RaceTrackStory.LateRaceKeys)
        if (story && info is not null) foreach (var key in RaceTrackStory.LateRaceKeys(RaceTrackIsland.ByName(info.Island))) text.Append(key).Append('\n');
        // chapters 3-5 and 7's (the Desert's pages, HAL: RaceTrackStory.RaceKeysA)
        if (story && info is not null && RaceTrackStory.RaceKeysA(RaceTrackIsland.ByName(info.Island)) is { } keysA) text.Append(keysA);
        // (the Dean's oil over the Desert's road by the School while his pages are lost: RaceTrackStory.DeanOil)
        if (story && info is not null && RaceTrackStory.DeanOilLine(info) is { } deanOil) text.Append(deanOil);
        // chapters 8-10's (the Elevator Platform, Wannies Island's glove, Mosquibees Island's ring: RaceTrackStory.StoryRaceKeysB)
        if (story && info is not null) text.Append(RaceTrackStory.StoryRaceKeysB(RaceTrackIsland.ByName(info.Island)));
        // Twinsen's opening line to whoever he talks to: his goal on the island in the story, else a hello (RaceTrackStory.Openers.cs)
        if (info is not null) text.Append(RaceTrackStory.OpenerKeys(RaceTrackIsland.ByName(info.Island), story, car.PlainGreetingKeys, car.QuietKeys));
        // a won story race's end, a cut-scene: the car braked to a stop past the line, Twinsen out of it, the controls his again once the
        // story's congratulations have played -- RACEMOD.CPP win_stop= (WinStopVar)
        if (story && info is not null && WinStopVar(RaceTrackIsland.ByName(info.Island), town) is int winStop) text.Append($"win_stop={winStop}\n");
        // (the Desert's racers wait in their garage, not in the pit lane: out of sight till the grid forms -- the user, 2026-11-13, "We never need
        // the racers in the pit lane, they have a garage to wait in")
        if (story && info is not null && RaceTrackIsland.ByName(info.Island) == RaceTrackIsland.Desert) text.Append("pit_hidden=1\n");
        // and a story race won stays won: driving back to its start line starts no qualifying lap and no grid (a lost one runs again) --
        // RACEMOD.CPP once_won= (the user, 2026-11-07); Track select's races as they were
        if (story) text.Append("once_won=1\n");
        // ... and a story race lost isn't run again at once: the winner disqualified, the official's word, the race again once Twinsen has been
        // somewhere else; every car disqualified, won by default -- RACEMOD.CPP rerun= (RaceTrackStory.Rerun). Not Raph's time to beat, nor a dream
        if (story && info is not null && !storm && track?.Dream is null && opponents.Any(o => !o.Ghost))
            text.Append(RaceTrackStory.RerunKeys(RaceTrackIsland.ByName(info.Island), town, lava));
        // the easter eggs' (Bù's lap record, the monster's margin, the grey paint, the Wizard's weather, the tortoise: RaceTrackStory.EggRaceKeys)
        if (story && info is not null)
            foreach (var key in RaceTrackStory.EggRaceKeys(RaceTrackIsland.ByName(info.Island), town, info.Story, opponents.Select(o => o.Name).ToList())) text.Append(key).Append('\n');
        // a race over laps of its own, when no story or dream has set them: the Temple of Bú's five
        if (track?.Dream is null && !town && !lava && info is not null && RaceTrackIsland.ByName(info.Island).RaceLaps is int ownLaps and > 0) text.Append($"race_laps={ownLaps}\n");
        // and every other story race the story's three laps: without race_laps= the race-track mode counts laps for ever and its win=
        // never comes (the scripted playthrough of 2026-11-05: the Desert, the Moon, Otringal, the Francos, the Elevator, Wannies and
        // the Mosquibees raced on and on, and their chapters could not end) -- a sprint (race_laps=1), the dream, the town circuit and
        // the lava lake have theirs already; the storm track is Raph's time to beat, lapped till it's beaten (beat=)
        else if (story && !storm && track?.Dream is null && !text.ToString().Contains("\nrace_laps=")) text.Append($"race_laps={RaceTrackStory.RaceLaps}\n");
        // the cars of the opponents the setup doesn't race: hidden, so they don't stand where a racing car lines up
        // (and all of the other weather's track's: that isn't the island the game draws)
        var parked = car.Parked(track);
        if (info?.Twin is { } fine) parked.AddRange(AllCars(ReferenceEquals(track, fine) ? info : fine));
        // (and what the twin's track left in the air, on that track)
        if (info?.Twin is { } twinTrack && ReferenceEquals(track, twinTrack)) parked.AddRange(RaceTrackIsland.ByName(info.Island).TwinStranded ?? Array.Empty<(int, int)>());
        // (and what has no place on a track: from the moment its scene is up, not the frame after the race watch sees it)
        if (!story && info is not null) parked.AddRange(RaceTrackIsland.ByName(info.Island).HiddenFromRaces ?? Array.Empty<(int, int)>());
        foreach (var (scene, actor) in parked) text.Append($"hide_actor={scene} {actor}\n");
        // the doors one of the island's files has lost, shut while it is shown (RaceTrackScenes Result.DoorsOff)
        // (and the ones that bring Twinsen out elsewhere in one file: nine numbers -- RACEMOD.CPP door_to=)
        foreach (var d in info?.DoorsOff ?? new()) text.Append(d.Split(' ').Length == 9 ? $"door_to={d}\n" : $"door_off={d}\n");
        // ... and the actors put aside while it is shown (Result.ActorsAt)
        // (a place chosen by hand over the one the build found: the same actor put in two places took the last)
        var chosen = info is null ? Array.Empty<string>() : RaceTrackIsland.ByName(info.Island).MovedActors ?? Array.Empty<string>();
        string Who(string line) => string.Join(' ', line.Split(' ').Take(3));
        foreach (var a in (info?.ActorsAt ?? new()).Where(a => chosen.All(c => Who(c) != Who(a)))) text.Append($"actor_at={a}\n");
        foreach (var a in chosen) text.Append($"actor_at={a}\n");
        // ... and the sewer lift by the storm track's start line, raised in the town circuit's file: its plate, its point and its zones as far
        // up while that file is shown (RaceTrackSewerLift.Keys, RACEMOD.CPP actor_at=, zone_dy=) -- in the town circuit's own file, the story's
        // too: the lines a story's file has for all its tracks are read once, and actor_at= and the like are cleared as a track's file is read
        if (info is not null && RaceTrackIsland.ByName(info.Island).TwinShaftRaised && car.SewerLiftKeys is { Length: > 0 } sewerLift) text.Append(sewerLift);
        // ... and the ones whose doors the game needs, who walk on the road: not there while a car races (Result.ActorsInWay)
        foreach (var a in info?.ActorsInWay ?? new()) text.Append($"race_hide={a[0]} {a[1]}\n");
        if (info is not null) foreach (var (n, reach) in RaceTrackIsland.ByName(info.Island).CheckpointReach ?? Array.Empty<(int, int)>()) text.Append($"checkpoint_reach={n} {reach}\n");
        // ... and the lifts on the raised road (Result.DeckLifts)
        foreach (var lift in info?.DeckLifts ?? new()) text.Append($"deck_lift={lift}\n");
        // ... and where on foot he may leave the road's edge, the Emerald Moon's ladders (TrackInfo.FootGaps)
        if (info?.FootGaps is { } gaps) { text.Append("foot_edge=1\n"); foreach (var g in gaps) text.Append($"foot_gap={g[0]} {g[1]} {g[2]} {g[3]}\n"); }
        return text.ToString();
    }

    // win_stop=<var> (the user, 2026-11-07: the town race won, Twinsen's car stopped past the line, his controls taken while he's congratulated
    // and given the ferry ticket, then handed back): the story's races whose congratulations play by themselves once Twinsen is out of his
    // car, and the variable their scene moves on as it plays -- the controls back then. The town circuit (Mr. Paul's prize: 201 1 -> 2), the
    // Desert, the Emerald Moon, Otringal and the Francos (their quest's "won" -> "done"), the Elevator Platform, Wannies and the Mosquibees
    // (the after-race lines' 246 1 -> 0) and the final (239 2 -> the wish granted, or another race). Not the volcano (Lyra's word is talked
    // for) nor Island CX (its scene's own flag), nor the lava lake (the seller is talked to): they keep the car to the player.
    internal static int? WinStopVar(RaceTrackIsland island, bool town) =>
        town ? RaceTrackStory.WonVar
        : island == RaceTrackIsland.Desert ? RaceTrackStory.QPages
        : island == RaceTrackIsland.Emerald ? RaceTrackStory.QHal
        : island == RaceTrackIsland.Otringal ? RaceTrackStory.QFee
        : island == RaceTrackIsland.Knartas ? RaceTrackStory.QFuel
        : island == RaceTrackIsland.Elevator || island == RaceTrackIsland.Wannies || island == RaceTrackIsland.Mosquibe ? RaceTrackStory.RaceDoneB
        : island == RaceTrackIsland.Celebration ? RaceTrackStory.FinalStep
        : null;

    // The best setup (RaceCarSetup.TrackSetups) of the track a record races: its island's entry's -- of an island with a track in each
    // file, the entry of the one raced (Citadel Island's town circuit or its storm track, as Raced picks) -- null for a track with none.
    internal static RaceCarSetup.TrackSetup? BestSetup(RaceTrackService.TrackInfo? info)
    {
        // (not ByName: that takes a name it doesn't know for the Desert island's)
        if (info is null || RaceTrackIsland.All.FirstOrDefault(i => string.Equals(i.Name, info.Island, StringComparison.OrdinalIgnoreCase)) is not { } island) return null;
        if (island.TwinIleFile is not null)
        {
            var twin = info.Twin is not null && ReferenceEquals(RaceTrackService.Raced(info), info.Twin);
            island = RaceTrackIsland.All.FirstOrDefault(i => i.IleFile == island.IleFile && i.RacesTwin == twin) ?? island;
        }
        return RaceCarSetup.TrackSetups.GetValueOrDefault(island.Name);
    }

    // The car's handling, as the setup makes it -- with `topKmh`, every gear's top speed scaled so the top gear's is that (Polar Island's
    // dream race: 120 km/h); `island`: the island raced, for a car drawn as another copy there (DriveAsIslandKeys).
    private static string CarKeys(this RaceCarSetup car, int? topKmh = null, string? island = null)
    {
        string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        var gears = Math.Clamp(car.Gears, 1, RaceCarSetup.MaxGears);
        var text = new StringBuilder($"gears={gears}\n");
        var scale = topKmh is { } top && car.TopKmh(gears - 1) > 0 ? (double)top / car.TopKmh(gears - 1) : 1;
        for (var g = 0; g < gears; g++) text.Append($"gear{g + 1}={RaceCarSetup.KmhToUnits(Math.Clamp(car.TopKmh(g) * scale, 3, RaceCarSetup.MaxKmh))}\n");
        text.Append($"accel={N(RaceCarSetup.OriginalAccel * Math.Clamp(car.AccelerationPercent, 10, 1000) / 100.0)}\n");
        text.Append($"brake={N(RaceCarSetup.OriginalBrake * Math.Clamp(car.BrakingPercent, 10, 1000) / 100.0)}\n");
        text.Append($"coast={N(RaceCarSetup.OriginalCoast * Math.Clamp(car.CoastingPercent, 0, 1000) / 100.0)}\n");
        text.Append($"reverse={RaceCarSetup.KmhToUnits(Math.Clamp(car.ReverseKmh, 1, RaceCarSetup.MaxKmh))}\n");
        text.Append($"steer={(int)Math.Round(RaceCarSetup.OriginalSteer * Math.Clamp(car.SteeringPercent, 10, 1000) / 100.0)}\n");
        text.Append($"automatic={(car.Automatic ? 1 : 0)}\n");
        text.Append($"hud={(car.ShowDisplay ? 1 : 0)}\n");
        // (driving as another car -- on the island raced, its copy for there when it has one)
        if (((island is null ? null : car.DriveAsIslandKeys?.GetValueOrDefault(island)) ?? car.DriveAsKey) is { } drive) text.Append(drive);
        return text.ToString();
    }

    // The engine's drive_as= line for driving as race car `number` (RaceCarSetup.DriveAs) in a game folder: its BODY.HQR body, the racer
    // entity's driving animation (generic 1, as the opponents drive: RaceTrackScenes) and its shrunk body for an opponent's lightning
    // (RaceTrackSmallCars) where the folder has one. The number is the racer entity's body for the cars made by hand, on from
    // RaceTrackCharacterCars.CastFirst the cast's, as the folder's RACECARS.JSON lists them (a folder built before it: the entity table).
    // Null when the folder hasn't that car (built before it was made).
    // `violet`: the car's copy for the islands whose palette draws the violet, when it has one (DriveAsIslandLines).
    internal static string? DriveAsLine(string gameDirectory, int number, bool violet = false)
    {
        // (Twinsen's laser cars: his own buggy, its gun firing laser bolts instead of magic balls -- RACEMOD.CPP drive_laser=)
        if (number == RaceCarSetup.LaserGreen) return "# Twinsen's buggy firing green lasers\ndrive_laser=1\n";
        if (number == RaceCarSetup.LaserRed) return "# Twinsen's buggy firing red lasers\ndrive_laser=2\n";
        if (number < 0) return null;
        var racer = Lba2EntityTable.Load(gameDirectory)?.Entities.FirstOrDefault(e => e.Id == RaceTrackScenes.RacerEntity);
        if (racer is null) return null;
        var anim = racer.Anims.Where(a => a.Generic == 1).Select(a => (int?)a.Anim).FirstOrDefault();
        if (anim is null) return null;
        if (RaceTrackCharacterCars.Catalogue(gameDirectory).FirstOrDefault(e => e.Number == number) is { } listed)
        {
            // (the laser cars as a folder built on 2026-10-08 lists them: his buggy firing lasers now)
            if (listed.Name == RaceTrackCharacterCars.LaserGreenName) return DriveAsLine(gameDirectory, RaceCarSetup.LaserGreen);
            if (listed.Name == RaceTrackCharacterCars.LaserRedName) return DriveAsLine(gameDirectory, RaceCarSetup.LaserRed);
            if (violet && listed.Violet is [var body1, var small1])
                return $"# driving as car {number}, {listed.Name}: its violet-wheeled copy (the island's palette draws the violet)\ndrive_as={body1} {anim} {small1}\n";
            return $"# driving as car {number}, {listed.Name}\ndrive_as={listed.Body} {anim} {listed.Small}\n";
        }
        var body = racer.Bodies.Where(b => b.Generic == number).Select(b => (int?)b.Body).FirstOrDefault();
        if (body is null) return null;
        var small = racer.Bodies.Where(b => b.Generic == RaceTrackSmallCars.SmallOf(number)).Select(b => b.Body).DefaultIfEmpty(-1).First();
        return $"# driving as the racer's car body {number}\ndrive_as={body} {anim} {small}\n";
    }

    // The drive_as= lines for race car `number` that are not DriveAsLine's on some islands, by the island's name: a car with a copy for the
    // islands whose palette draws the violet (RACECARS.JSON's Violet: the toy truck's violet-wheeled copy) has that copy's on those islands
    // (RaceTrackCharacterCars.VioletIslands, from the folder's palettes: the Temple of Bú's). Null for any other car, or where none does.
    internal static Dictionary<string, string>? DriveAsIslandLines(string gameDirectory, int number)
    {
        if (number < 0 || RaceTrackCharacterCars.Catalogue(gameDirectory).FirstOrDefault(e => e.Number == number) is not { Violet: [_, _] }) return null;
        if (DriveAsLine(gameDirectory, number, violet: true) is not { } line) return null;
        var islands = RaceTrackCharacterCars.VioletIslands(gameDirectory);
        return islands.Count == 0 ? null : islands.ToDictionary(n => n, _ => line, StringComparer.OrdinalIgnoreCase);
    }

    // The cars the folder's tracks have for Twinsen of their own (RaceTrackCharacterCars.TrackCar: the Temple of Bú's pumpkin F1), each as
    // its drive_as= line (DriveAsLine) by its track's name, for a setup that leaves him his own car (RaceCarSetup.OwnBuggy); null for any
    // other car, or a folder with none (built before them).
    internal static Dictionary<string, string>? TrackCarLines(string gameDirectory, int driveAs)
    {
        var lines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var island in RaceTrackIsland.All)
            if (RaceTrackCharacterCars.TrackCarFor(island.Name, driveAs) && RaceTrackCharacterCars.TrackCar(island.Name) is { } number && DriveAsLine(gameDirectory, number) is { } line)
                lines[island.Name] = $"# {island.Name}'s own car for Twinsen\n" + line;
        return lines.Count > 0 ? lines : null;
    }

    // The scenes' copies of every opponent's car a track has.
    private static IEnumerable<(int Scene, int Actor)> AllCars(RaceTrackService.TrackInfo track) =>
        (track.Drivers ?? new()).SelectMany(d => d.Actors.Select(a => (a.Key, a.Value)))
            .Concat((track.Mushrooms ?? new()).Concat(track.Penguins ?? new()).Concat(track.Oil ?? new()).Select(m => (m[0], m[1])))
            .Concat((track.Opponent ?? new()).Select(a => (a.Key, a.Value)))
            .Concat((track.Rivals ?? new()).SelectMany(r => r.Actors.Select(a => (a.Key, a.Value))));

    // The scenes' copies of the cars of the opponents the track has and the setup doesn't race.
    internal static List<(int Scene, int Actor)> Parked(this RaceCarSetup car, RaceTrackService.TrackInfo? track)
    {
        if (track is null) return new();
        var raced = car.Opponents(track).SelectMany(o => o.Actors.Select(a => (a.Key, a.Value))).ToHashSet();
        // (the power-ups' mushrooms and penguins: the race-track mode's when they are on, out of sight when they are off)
        if (car.PowerUps) foreach (var m in (track.Mushrooms ?? new()).Concat(track.Penguins ?? new()).Concat(track.Oil ?? new())) raced.Add((m[0], m[1]));
        return AllCars(track).Where(a => !raced.Contains(a)).ToList();
    }

    // The opponents the car setup races, in the engine's order: the track's line-up (RaceDriver: each when the setup races opponents and
    // doesn't leave that one out; a time to beat always), each with its line, how many points before the start line it starts, its skill
    // (the setup's, a few points either way for its driver), its character and the scenes' copies of its car. A track built before the
    // line-ups: the retail track's racer, Baldino and the biker.
    internal static List<Racing> Opponents(this RaceCarSetup car, RaceTrackService.TrackInfo? track)
    {
        var list = new List<Racing>();
        // (the one to beat at the setup's skill; the others at random, RandomBelow under it to RandomAbove over)
        Racing Of(string name, List<int[]> path, int grid, double top, double grip, Dictionary<int, int> actors, bool bike, bool ghost, bool main, int body) =>
            main || ghost
                ? new(name, path, grid, Math.Clamp(car.MainSkill, 10, 300), top, grip, actors, bike, ghost, main, 0, body)
                : new(name, path, grid, Math.Clamp(car.MainSkill - RandomBelow, 10, 300), top, grip, actors, bike, ghost, main, Math.Clamp(car.MainSkill + RandomAbove, 10, 300), body);
        if (track?.Drivers is { Count: > 0 } drivers)
        {
            foreach (var d in drivers)
                if (d.Ghost || car.Opponent && !car.LeftOut.Contains(d.Name))
                    list.Add(Of(d.Name, d.Path, d.Grid, d.Top, d.Grip, d.Actors, d.Bike, d.Ghost, d.Main, d.Body) with { Hover = d.Hover });
            return list;
        }
        if (car.Opponent && track?.Path is { Count: > 0 } path && track.Opponent is { Count: > 0 } actors && !car.LeftOut.Contains(RaceDriver.Racer.Name))
            list.Add(Of(RaceDriver.Racer.Name, path, track.PathGrid, RaceTrackBuilder.RacerLine.Top, RaceTrackBuilder.RacerLine.Grip, actors, false, false, true, -1));
        foreach (var r in track?.Rivals ?? new())
        {
            if (!car.Opponent || r.Path.Count == 0 || r.Actors.Count == 0 || car.LeftOut.Contains(r.Name)) continue;
            var d = r.Name == BikerName ? RaceDriver.Biker : RaceDriver.Baldino;
            list.Add(Of(r.Name, r.Path, r.Grid, d.Line.Top, d.Line.Grip, r.Actors, d.Bike, false, false, -1));
        }
        return list;
    }

    public const string BikerName = "The biker";

    // The line to drive by when no opponent is raced: the one to beat's (a car's before a time to beat's), or the racer's of a track built
    // before the line-ups.
    internal static (string Name, List<int[]> Path, double Top, double Grip)? Guide(RaceTrackService.TrackInfo? track)
    {
        if (track?.Drivers?.Where(d => d.Path.Count > 2).OrderByDescending(d => d.Main && !d.Ghost).ThenBy(d => d.Ghost).FirstOrDefault() is { } d) return (d.Name, d.Path, d.Top, d.Grip);
        if (track?.Path is { Count: > 2 } path) return (RaceDriver.Racer.Name, path, RaceTrackBuilder.RacerLine.Top, RaceTrackBuilder.RacerLine.Grip);
        return null;
    }

    // The engine's car setup file, and beside it each opponent's line (racepath.txt, racepath2.txt ...; `prefix` before each name: a set's
    // tracks each have their own).
    // (whose voice says a track's count-down: Flick, the marshal at Citadel Island's and the Desert's lines; the grobo with the digger on
    // Polar Island, which has no marshal; the race marshal elsewhere)
    private static string CountVoice(RaceTrackIsland island) =>
        island.IleFile == RaceTrackIsland.Citadel.IleFile || island.IleFile == RaceTrackIsland.CitadelStorm.IleFile || island.IleFile == RaceTrackIsland.Desert.IleFile ? "FLICK"
        : island == RaceTrackIsland.Polar ? "GROBO" : "MARSHAL";

    internal static void WriteEngineFile(this RaceCarSetup car, string path, RaceTrackService.TrackInfo? info, bool story = false, string prefix = "")
    {
        var files = new List<string>();
        var track = info is null ? null : RaceTrackService.Raced(info);
        var folder = Path.GetDirectoryName(path) ?? ".";
        foreach (var (o, i) in car.Opponents(track).Select((o, i) => (o, i)))
        {
            var file = Path.Combine(folder, prefix + (i == 0 ? "racepath.txt" : $"racepath{i + 1}.txt"));
            File.WriteAllLines(file, o.Path.Select(p => string.Join(' ', p)));
            files.Add(file);
        }
        // (no opponent raced: the line to drive by)
        string? guide = null;
        if (files.Count == 0 && Guide(track) is { } g)
        {
            guide = Path.Combine(folder, prefix + "raceguide.txt");
            File.WriteAllLines(guide, g.Path.Select(p => string.Join(' ', p)));
        }
        string? raised = null;
        if (track?.Raised is { Count: > 1 } road)
        {
            raised = Path.Combine(folder, prefix + "raceraised.txt");
            File.WriteAllLines(raised, road.Select(p => string.Join(' ', p)));
        }
        string? lanes = null;
        if (files.Count > 0 && track?.Lanes is { Count: > 2 } room)
        {
            lanes = Path.Combine(folder, prefix + "racelanes.txt");
            File.WriteAllLines(lanes, room.Select(p => string.Join(' ', p)));
        }
        File.WriteAllText(path, car.EngineFile(info, files, raised, story, guide, lanes));
    }

    // The setup with only the one to beat raced (their cars out of sight: Parked)
    // The car setup with drivers of the island's left out of the race, by name (RaceTrackIsland.StoryLeftOut).
    private static RaceCarSetup Without(this RaceCarSetup car, IEnumerable<string> names)
    {
        var fewer = car.Clone();
        fewer.LeftOut.AddRange(names.Where(n => !fewer.LeftOut.Contains(n)));
        return fewer;
    }

    private static RaceCarSetup HeadToHead(this RaceCarSetup car, RaceTrackService.TrackInfo info)
    {
        var alone = car.Clone();
        alone.LeftOut.AddRange((RaceTrackService.Raced(info).Drivers ?? new()).Where(d => !d.Main).Select(d => d.Name));
        return alone;
    }

    // A track file's keys for driving its road outside the race: the car's handling, the raised road and its lanes, the island's file
    // (and Twinsen's first lines there, RaceTrackStory.OpenerKeys: the island's goals, the hellos, Zoe never greeted -- the lava lake's
    // file is raced in its copy, 223, alone, and Celebration Island's own scene, 95, and the places inside it, the ballroom with them, read
    // this file: without them the souvenir seller in 95 never heard chapter 6's "picture" goal and nobody there a hello, 2026-12-11)
    private static readonly HashSet<string> DriveOnlyKeys = new()
    {
        "twinsen_body", "gears", "gear1", "gear2", "gear3", "gear4", "gear5", "gear6", "accel", "brake", "coast", "reverse", "steer", "automatic",
        "hud", "raised", "lanes", "gravity", "statue", "roam_free", "opener", "opener_hello", "opener_quiet",
        // (and the island's own things in a shared slot: Celebration Island's Dark Monk statuettes in the exam pages' slot -- the island's
        // own scene, 95, loads this file, not the lava lake's, and a game loaded there had no inv_kinds= for slot 6: a statuette found
        // said the Dean's pages' message again -- the user, 2026-12-11: "I just had "one of the deans pages" show when picking up a
        // statuette on Celebration island, this was supposed to be fixed already")
        "inv_count", "inv_kinds",
    };

    // What the race file has from the game as the folder's build made it -- the entities and texts it numbered there: Twinsen's plain greetings
    // and whom he never opens to, the home bed's duvet, the Francos' lifts' grates and their refinery's gate, the sewer lift by the storm
    // track's start line, and the Emerald Moon's things and people seen from round their own scene.
    internal static void BuiltKeys(this RaceCarSetup car, string gameDirectory)
    {
        car.PlainGreetingKeys = RaceTrackStory.OpenerPlainKeys(gameDirectory);
        car.QuietKeys = RaceTrackStory.OpenerQuietKeys(gameDirectory);
        car.DuvetKeys = Citadel.HouseDuvet.Keys(gameDirectory);
        car.TunnelGrateKeys = RaceTrackStory.TunnelGrateKeys(gameDirectory);
        car.SouthGateKeys = RaceTrackStory.SouthGateKeys(gameDirectory);
        car.SewerLiftKeys = RaceTrackSewerLift.Keys(gameDirectory);
        car.FarActorKeys = RaceTrackStory.MoonFarKeys(gameDirectory);
    }

    // The game played as a game (RaceTrackService.CarFileWriter's story): every track of the folder in a car file of its own beside `path`,
    // and `path` the set (RACEMOD.CPP track=) -- the car's handling, which of them is raced where and when (the engine loads the one of the
    // island it enters: Citadel Island's storm track in the storm, its town circuit once the storm is over), and the story's tired line.
    // (each track's file with its best setup, when the setup says so; the set's own handling, for an island with no track, the sliders')
    // (`fine`: the story in the weather once the storm is over, whatever the game's chapter -- Play from Citadel Island's town circuit file)
    // (`extra`: lines of its own for a track's file, by the island it is raced as -- the race game's car unlocks, unlock_win=)
    // (`gameDirectory`: the folder the story is built in, for what the build numbered there -- De La Fontaine's airship's entity, and all that
    // BuiltKeys reads. Never left out: LBRA's setup called this with a list of its own of the parts below, and each new one had to be thought
    // of there too -- the release of 2026-12-28 had no airship to carry the car, no leaves on the refinery's gate and nothing of the Moon's
    // apron seen from the next scene, its Gallery nowhere at all: its six people sat in the open in mid-air, the user: "These guys appear to
    // be floating by the side of the track on Emerald moon")
    internal static void WriteStorySet(this RaceCarSetup car, string path, RaceTrackService.TrackInfo info, string gameDirectory, bool fine = false,
        Func<string, IEnumerable<string>>? extra = null)
    {
        car.BuiltKeys(gameDirectory);
        var folder = Path.GetDirectoryName(path) ?? ".";
        var text = new StringBuilder("# LBA Assembler race car setup: the folder's tracks, each raced where and when the game is (RACEMOD.CPP track=)\n");
        text.Append(car.CarKeys());
        if (fine) text.Append("set_weather=fine\n");
        // (Story Mode's Play Demo: the game variable it marks the game with -- RACEMOD.CPP demo_var=, RaceTrackStory.Rerun DemoVar)
        text.Append($"demo_var={RaceTrackStory.DemoVar}\n");
        var n = 0;
        var onceWritten = false; // (the file's lines for every track -- seat_cube=, follow_decor= -- written once, not once per track)
        var trackFiles = new List<string>();
        var drives = new List<(string Path, int Scene)>();
        foreach (var t in RaceTrackService.Tracks(info))
        {
            var island = RaceTrackIsland.ByName(t.Island);
            // (a shared track isn't in the story: its scenes are copies the story never goes to)
            if (island.SharedFrom is not null) continue;
            // (an island with a track in each file: each its own, the storm's while it rains, the other's once the storm is over)
            var members = t.Twin is not null
                ? new[] { (Info: t with { Island = RaceTrackIsland.CitadelStorm.Name }, When: 1), (Info: t with { Island = RaceTrackIsland.Citadel.Name }, When: 2) }
                : new[] { (Info: t, When: island.Statue ? 3 : island.OtherFile ? 4 : 0) };
            foreach (var (member, when) in members)
            {
                var file = Path.Combine(folder, $"racecar_track{++n}.txt");
                (island.StoryHeadToHead ? car.HeadToHead(member) : island.StoryLeftOut is { } outs ? car.Without(outs) : car)
                    .WriteEngineFile(file, member, story: true, prefix: $"track{n}_");
                if (extra?.Invoke(member.Island) is { } lines) File.AppendAllLines(file, lines);
                trackFiles.Add(file);
                // (the Francos' loop at the giant taxi's mooring: its rail opened onto the taxi's deck -- RaceTrackStory.GiantTaxi)
                if (island == RaceTrackIsland.Knartas) File.AppendAllLines(file, RaceTrackStory.FrancosTaxiDriveLines());
                // (and both roads' at De La Fontaine's airship's berths: RaceTrackStory.GasShip)
                if (island == RaceTrackIsland.Knartas) File.AppendAllLines(file, RaceTrackStory.FrancosShipDriveLines());
                if (island == RaceTrackIsland.Elevator) File.AppendAllLines(file, RaceTrackStory.PlatformShipDriveLines());
                // (the scenes it is raced in: an island's own outside scenes, or the copies a track of its own races in -- with the scenes
                // made bigger adds, when they follow on: Island CX Mk2's copy, 340, and its other cubes', 341-343, where the set had 340 alone
                // and the race, starting in 343, found no track there, 2026-10-29)
                var own = island.CopiesScene is not null || island.CopiesScenes is not null || island.OwnScenes;
                var scenes = island.Scenes.ToList();
                var (first, last) = !own ? (-1, -1)
                    : scenes.Max() - scenes.Min() + 1 == scenes.Distinct().Count() ? (scenes.Min(), scenes.Max()) : (island.FirstScene, island.LastScene);
                text.Append($"track={island.IslandByte} {when} {first} {last} {file}\n");
                // (the Emerald Moon's own scenes are the four outside: its base's file as well, for a game loaded in there -- walked into
                // from outside it had the moon's file already, loaded it had none till Twinsen went out: the Moon post in his inventory was
                // the thing the game keeps in that slot, and nobody was asked Twinsen's first question; the post's test, 2026-12-28)
                if (island == RaceTrackIsland.Emerald) text.Append($"track={island.IslandByte} {when} -1 -1 {file}\n");
                // (a track raced in a copy of the island's scene -- the lava lake's 223, of Celebration Island's 95 before the statue rises: the
                // island's own scene draws the same file, its raised road with it, and with no track loaded there the road was no floor -- the
                // car under it, the user, 2026-11-17: "on celebrat.ile in story mode, Twinsen attempting to drive the wrong way on the track
                // outside of a race is causing him to be under the track instead". The scene the copy is of gets the road alone: the car's
                // handling and the raised road, no start line, so no race there)
                if (island.OtherFile && island.CopiesScene is int copied)
                {
                    var drive = Path.Combine(folder, $"racecar_track{n}_drive.txt");
                    File.WriteAllLines(drive, File.ReadAllLines(file).Where(line => DriveOnlyKeys.Contains(line.Split('=')[0])));
                    // (the lava lake's road at Celebration Island's north shore: its rail opened onto the giant taxi's deck -- RaceTrackStory.GiantTaxi)
                    if (island == RaceTrackIsland.CelebrationLava) File.AppendAllLines(drive, RaceTrackStory.GiantTaxiDriveLines());
                    text.Append($"track={island.IslandByte} {when} {copied} {copied} {drive}\n");
                    drives.Add((drive, copied));
                }
            }
            if (t.Story is { TiredText: >= 0 } s) text.Append($"tired={RaceTrackStory.DayVar} {RaceTrackStory.Tired} {s.TiredText}{string.Concat((s.TiredKeep ?? Array.Empty<int>()).Select(k => $" {k}"))}\n");
            // (... but not in the Tralu's secret bar: its regulars say their own lines at the evening's celebration)
            if (t.Story is { TiredText: >= 0 }) text.Append($"tired_skip={Citadel.TraluBarRoom.Scene}\n");
            // (Stella Entities' money is zlitos, the hall's and the private room's, and its change machine -- RaceTrackStory.StellaLounge.cs)
            if (t.Story is { TiredText: >= 0 }) text.Append($"zlitos_scene={StellaEntities.Scene} {StellaRooms.Private}\nexchange={RaceTrackStory.ExchangeVar}\n");
            // (the Dino-Fly's "Where do you want to go?" on Polar Island: Esc is "I'm staying here.", its last answer -- Polar/PolarDinofly.cs)
            if (t.Story is { TiredText: >= 0 }) text.Append($"{Polar.PolarDinofly.EscLastLine(RaceTrackIsland.Polar.IslandByte)}\n");
            // (the lighthouse's telescope seen through its lens: the Wizard and the cow, the storm night's ship -- RACEMOD.CPP LensDraw)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.LensLines);
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.StellaPovLine);
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.LateFadeLines);
            // (arm in arm with Zoe to the lighthouse: only the way there -- RaceTrackStory.LateLines, RACEMOD.CPP arm_walk=)
            if (t.Story is { TiredText: >= 0, ZoeReminds: >= 0 and var reminds }) text.Append(RaceTrackStory.ArmWalkLine(reminds));
            // (Twinsen's duvet on his bed: thrown back, pulled up over him, drawn over him in bed -- Citadel/HouseDuvet, RACEMOD.CPP fold=, cover=)
            if (t.Story is { TiredText: >= 0 } && car.DuvetKeys is { Length: > 0 } duvet) text.Append(duvet).Append(RaceTrackStory.BedWalkLines).Append(RaceTrackStory.HotelWalkLines);
            // (Twinsen's hello where no island's file is raced: RaceTrackStory.OpenerSetKeys, kept by an island with no track -- RACEMOD.CPP CarKey)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.OpenerSetKeys());
            // (the giant frog's mouth, open or shut, for the Wannies' glove: RACEMOD.CPP frog_var=)
            if (t.Story is { TiredText: >= 0 }) text.Append($"frog_var={RaceTrackStory.FrogOpenVar}\n");
            // (a seat -- Stella Entities' booths, the house's kitchen chairs: Twinsen got up by Action -- RACEMOD.CPP seat_cube=, a scene
            // variable, in every file: the kitchen is in every Citadel build. No longer seat_var= 247: that is the Polar dream's EggSendell too)
            // (the harbour quay's lift: the game's grate, copied over its shaft, going down and up with its plate -- RaceTrackBuilder.LiftShafts,
            // RACEMOD.CPP follow_decor=: the plate's generic body, the grate's decor body in each weather's file, its height over the plate's)
            // (once in the file: in the loop over the tracks they came 14 times, and the engine keeps 4 follow_decor= -- RACE_MAX_FOLLOW)
            if (!onceWritten)
            {
                text.Append($"seat_cube={RaceTrackStory.SeatCube}\n");
                // (a coffee at Citadel Cycles: quicker on foot for a while, never in the car -- RACEMOD.CPP coffee=, RaceTrackStory.CycleShop)
                text.Append($"coffee={RaceTrackStory.CoffeeVar} {RaceTrackStory.CoffeeSeconds} {RaceTrackStory.CoffeePercent}\n");
                // (Dottie's coffee flask hunt: her pace-note book, the flask, the cups that stack -- RACEMOD.CPP pace_notes=, flask=,
                // coffee_levels=; RaceTrackStory.CoffeeHunt)
                text.Append(RaceTrackStory.CoffeeHuntLines());
                // (the hoverboard's rider in his racing helmet once he has it -- the helmet's slot, the helmeted rider's body: RACEMOD.CPP
                // hover_helmet=, Citadel/CitadelHoverboard)
                text.Append($"hover_helmet={Citadel.CitadelOveralls.HelmetSlot} {Citadel.CitadelOveralls.HelmetBody}\n");
                // (the Desert beach's hovercraft for hire: RACEMOD.CPP hovercraft=, RaceTrackStory.Hovercraft)
                text.Append(RaceTrackStory.HovercraftLine);
                // (Dottie's note and wedge at the islet's cave mouth, from it: hover_talk=, car_still=, RaceTrackStory.DottieIslet)
                text.Append(RaceTrackStory.IsletAfloatLines);
                // (the Imperial Hotel's lift car: the floor's music stopped as it loads, its own tune played in it -- RACEMOD.CPP quiet_scene=)
                text.Append($"quiet_scene={OtringalHotel.LiftCar}\n");
                // (the Dean's exam pages, driven over on the Desert: an icon in the screen's corner, not the box that stops Twinsen --
                // RACEMOD.CPP found_corner=, RaceTrackStory.Desert)
                text.Append($"found_corner={RaceTrackStory.PagesSlot} {RaceTrackIsland.Desert.IslandByte}\n");
                // (and the Wannies' mine skate park: its own music in both its scenes, kept going from one to the other -- SkatePark.ParkSounds)
                text.Append($"scene_music={SkatePark.ParkIsland.West} {SkatePark.ParkSounds.MusicFile}\n");
                text.Append($"scene_music={SkatePark.ParkIsland.East} {SkatePark.ParkSounds.MusicFile}\n");
                // (and Celebration Island's secret ballroom: the orchestra's waltz -- Ballroom.BallroomMusic)
                text.Append($"scene_music={Ballroom.BallroomRoom.Scene} {Ballroom.BallroomMusic.MusicFile}\n");
                // (and the cloud over the Elevator Platform where God sits: its own music -- Heaven.HeavenMusic)
                text.Append($"scene_music={Heaven.HeavenIsland.Scene} {Heaven.HeavenMusic.MusicFile}\n");
                // (and Stella Entities, the club under the Emerald Moon's reactor: its lounge groove -- StellaMusic; the sixth of the engine's 8)
                text.Append($"scene_music={StellaEntities.Scene} {StellaMusic.MusicFile}\n");
                // (and its two rooms whose beds are the game's own bricks, solid to the canopy: Twinsen lying in one has no brick drawn over
                // him -- RACEMOD.CPP bed_scene=, RaceTrackStory.OtringalNight's rooms)
                text.Append($"bed_scene={OtringalHotel.Classic} {OtringalHotel.Junior}\n");
                // (at the wheel in his everyday clothes until the racing suit is his: RACEMOD.CPP twinsen_casual=, Citadel/CitadelOveralls)
                text.Append($"twinsen_casual={Citadel.CitadelOveralls.CasualBuggy} {Citadel.CitadelOveralls.CasualBuggyFiring} {Citadel.CitadelOveralls.CasualBuggySmall}\n");
                foreach (var (file, grate) in RaceTrackBuilder.GameShaftGrates)
                    text.Append($"follow_decor={RaceTrackStory.QuayLiftScene} {Citadel.CitadelProps.QuayLift} {grate} {Citadel.CitadelProps.LiftTop} {file}\n");
                // (and the Island of the Francos' lifts down to their tunnels: the game's grate copied over each of their shafts too, its
                // body the folder's build's -- RaceTrackStory.TunnelGrateKeys)
                if (car.TunnelGrateKeys is { Length: > 0 } tunnelGrates) text.Append(tunnelGrates);
                // (and that island's refinery's south gate: RACEMOD.CPP swing_gate=, RaceTrackStory.SouthGateKeys)
                if (car.SouthGateKeys is { Length: > 0 } southGate) text.Append(southGate);
                // (and the Emerald Moon's petanque player, seen from the cubes round his own: RaceTrackStory.MoonBowlerKeys)
                if (car.FarActorKeys is { Length: > 0 } farActors) text.Append(farActors);
                onceWritten = true;
            }
            // (the player 18 or more: Stella Entities' lift down open -- RACEMOD.CPP adult_var=)
            if (t.Story is { TiredText: >= 0 }) text.Append($"adult_var={StellaEntities.AdultVar}\n");
            // (Twinsen in his pyjamas from the bathroom after the spanking till he dresses from the chair by his bed -- RACEMOD.CPP pyjamas=,
            // RaceTrackStory.Pyjamas)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.PyjamaLine);
            // (Stella Entities' stage and catwalk drawn whole into the background, no brick over them: its catwalk's cells real bricks that
            // hide Twinsen behind it -- RACEMOD.CPP no_recover=, StellaEntities' catwalk cells)
            // (and the props drawn after the stage -- the rail, the steps, the shelf: the catwalk's bricks' shapes copied the background, the
            // catwalk by then, over their parts in front of it -- the steps' top step cut off, the user, 2026-11-16: "We also need to change
            // the stairs onto the catwalk, they now appear too low")
            if (t.Story is { TiredText: >= 0 }) text.Append($"no_recover={StellaEntities.Scene} {Citadel.CitadelProps.ClubStage} {Citadel.CitadelProps.ClubRail} {Citadel.CitadelProps.ClubSteps} {Citadel.CitadelProps.ClubShelf}\n");
            // (and the clothes folded on the chair by Twinsen's bed, in the chair's own cell: Twinsen in front of the chair drawn over them, the
            // chair's bricks not over them -- the user, 2026-11-19, "We need to have Twinsen drawing over the clothes that are on the chair not
            // the other way around"; RaceTrackStory.Pyjamas)
            if (t.Story is { TiredText: >= 0 }) text.Append($"no_recover={RaceTrackStory.HouseScene} {Citadel.CitadelProps.FoldedSuit} {Citadel.CitadelProps.FoldedPyjamas} {Citadel.CitadelProps.FoldedCasual}\n");
            // (and the ones folded on the Classic Room's seat at the Imperial Hotel)
            if (t.Story is { TiredText: >= 0 }) text.Append($"no_recover={OtringalHotel.Classic} {HotelProps.FoldedNight} {HotelProps.FoldedDay}\n");
            // (and the round stage hiding whoever stands on the floor behind it: RACEMOD.CPP occluder= -- its cells are invisible ones)
            if (t.Story is { TiredText: >= 0 })
            {
                var (sx, sz) = StellaEntities.At(0, 0);
                // (the stage itself solid, to its own edge and top; its brass rail -- see-through between its bar and posts -- drawn back over
                // an actor beyond it only: one between the stage and the rail has it behind him. To the rail's top as solid, 2026-11-17 --
                // "the rail was drawn behind Twinsen at the stage's back" -- hid his chest between the stage's top and the bar, and one
                // closer than the rail was let off altogether, his legs over the stage: the user, 2026-11-18)
                const int RailFrom = 270 + (int)Citadel.CitadelProps.RailGap, RailTo = 270 + 360 - (int)Citadel.CitadelProps.RailGap;
                text.Append($"occluder={StellaEntities.Scene} {sx} {sz} {(int)Citadel.CitadelProps.StageRadius + 20} {StellaEntities.FloorY} {StellaEntities.FloorY + (int)Citadel.CitadelProps.StageHigh + 8} " +
                            $"{(int)Citadel.CitadelProps.RailRadius} {StellaEntities.FloorY + (int)Citadel.CitadelProps.StageRailHigh} {Citadel.CitadelProps.RailTube} {RailFrom} {RailTo} {Citadel.CitadelProps.RailPosts}\n");
            }
            // (and Twinsen carried off the stage by the catwalk's bouncer: RaceTrackStory.StellaEntities, CatwalkBouncer)
            if (t.Story is { TiredText: >= 0 }) text.Append($"carry_hero={StellaEntities.Scene} {RaceTrackStory.CarryCube} {RaceTrackStory.CarryUp} {RaceTrackStory.CarryAhead}\n");
            // (the Emerald Moon's arrival: Twinsen in his car outside the saucer he came in, on the landing pad -- RaceTrackStory.Emerald,
            // MoonArrival; RACEMOD.CPP in_car=, read from the story's file as the keys round it are)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.MoonInCarLine());
            // (the museum security room's door with panes of its glass out: Twinsen's magic ball through it, at the mop and bucket -- Citadel/
            // CitadelMuseumDoor, RaceTrackStory.Chapters' the security room's mop; RACEMOD.CPP ball_through=)
            if (t.Story is { TiredText: >= 0 }) text.Append($"ball_through={Citadel.CitadelMuseumDoor.Scene} {Citadel.CitadelMuseumDoor.DoorActor}\n");
            // (Twinsen on a bike: the Citadel Comets' spare, lent in the velodrome -- Citadel/TwinsenBike, its entity the game folder's
            // TWINBIKE.TXT's; RACEMOD.CPP bike=)
            if (t.Story is { TiredText: >= 0 }) text.Append($"bike=-1 {Citadel.TwinsenBike.BikeVar} {DomeVelodrome.Scene}\n");
            // (the house at night: everyone in it lit as dimly as its bricks -- Citadel/CitadelNightHouse.ActorLight)
            if (t.Story is { TiredText: >= 0 }) text.Append($"dark_scene={Citadel.CitadelNightHouse.Scene} {Citadel.CitadelNightHouse.ActorLight}\n");
            // (the story car left abandoned in another scene: Zoe has it brought home -- RaceTrackStory.CarAwayVar)
            if (t.Story is { TiredText: >= 0 }) text.Append($"car_home={RaceTrackStory.CarScene} {RaceTrackStory.CarAwayVar} {RaceTrackStory.CarFetchVar}\n");
            // (Zoe as companion, from chapter 2: RaceTrackStory.Companion.cs)
            if (t.Story is { TiredText: >= 0 } && RaceTrackStory.CompanionOn) text.Append($"companion={RaceTrackStory.CompanionEntityId} {RaceTrackStory.CompanionArmour}\n");
            // (Story Mode with two players, player 2 Zoe: the variable the scripts see, the Twinsen double, Zoe's indoor mark -- RACEMOD.CPP StoryTwo)
            if (t.Story is { TiredText: >= 0 } && RaceTrackStory.CompanionOn) text.Append($"two_players={RaceTrackStory.TwoPlayersVar} {RaceTrackStory.DoubleEntityId} {RaceTrackStory.DoubleArmour} {RaceTrackStory.CompanionIndoorArmour}\n");
            // (Twinsen swims in the Imperial Hotel's pool, and dives from its board: Citadel/CitadelProps.Pool, PoolSwim -- RACEMOD.CPP pool=)
            if (t.Story is { TiredText: >= 0 })
            {
                foreach (var (x0, z0, x1, z1) in Citadel.CitadelProps.PoolBasin) text.Append($"pool={RaceTrackStory.HotelSceneNumber} {x0} {z0} {x1} {z1} {Citadel.CitadelProps.PoolFloor} {Citadel.CitadelProps.PoolSurface}\n");
                text.Append($"pool_board={RaceTrackStory.HotelSceneNumber} {Citadel.CitadelProps.BoardX} {Citadel.CitadelProps.BoardZ} {Citadel.CitadelProps.BoardTipX} {Citadel.CitadelProps.BoardZ} {Citadel.CitadelProps.PoolDeck + Citadel.CitadelProps.BoardHigh + 60} {Citadel.CitadelProps.BoardLandX} {Citadel.CitadelProps.BoardZ}\n");
                text.Append($"pool_ladder={RaceTrackStory.HotelSceneNumber} {Citadel.CitadelProps.LadderFootX} {Citadel.CitadelProps.LadderZ} {Citadel.CitadelProps.LadderFace}\n");
                text.Append($"pool_anims={PoolSwim.Swim} {PoolSwim.Tread} {PoolSwim.Dive} {PoolSwim.Flip}\n");
                // (the water for guests and day-pass holders: RaceTrackStory.OtringalNight's pass, the reception's)
                var (ox, oy, oz, ob) = RaceTrackStory.PoolOutAt;
                text.Append($"pool_pass={RaceTrackStory.PoolPass} 1 {ox} {oy} {oz} {ob} {RaceTrackStory.PoolPassText}\npool_refused={RaceTrackStory.PoolRefused}\n");
                // (the pass the hotel's water's only: Volcano Island's hot spring has water of its own -- its three pools, their water
                // bricks he goes through, each line's last two numbers the floor round the basin and how deep he treads: HotSpring/
                // HotSpringRoom.PoolLines. The story's file is read once, at the game's start, and its pools kept on every island)
                text.Append($"pool_pass_scene={RaceTrackStory.HotelSceneNumber}\n");
                foreach (var line in HotSpring.HotSpringRoom.PoolLines()) text.Append(line + "\n");
                // (the achievements: RaceTrackStory.Achievements -- a game variable at a value, or a scene entered)
                // (the Tavern's darts: RaceTrackStory.Darts)
                foreach (var line in RaceTrackStory.DartsLines()) text.Append(line + "\n");
                // (the car ferry: RaceTrackStory.Ferry)
                foreach (var line in RaceTrackStory.FerryLines(gameDirectory)) text.Append(line + "\n");
                // (the Temple of Bù's yard's cut scenes: RaceTrackStory.BuTemple)
                text.Append(RaceTrackStory.YardCarLine() + "\n");
                // (the Francos' refinery's jets of steam: FrancoRefinery.Refinery, the engine's RACESTEAM.CPP)
                text.Append(FrancoRefinery.Refinery.SteamLines);
                // (the speedrun records' slates by Kash's tomb: their plaques -- RaceTrackStory.Desert, KashSlates)
                foreach (var line in RaceTrackStory.SlatePlaqueLines()) text.Append(line + "\n");
                // (the Francos' refinery's gate opening: RaceTrackStory.FrancoTrail)
                text.Append(RaceTrackStory.GateCarLine() + "\n");
                foreach (var line in RaceTrackStory.Achievements) text.Append(line + "\n");
                // (the magic slate's track pages: RaceTrackStory.Slate)
                foreach (var line in RaceTrackStory.SlateLines()) text.Append(line + "\n");
                // (HAL on the radio: his number Twinsen's once he has beaten him on the Emerald Moon -- Q_HAL at HalWon -- and before then no
                // one to call: HalHints)
                text.Append($"hal_mended={RaceTrackStory.QHal} {RaceTrackStory.HalWon}\n");
            }
            // (the errands' slot: the tin of bait, the old tyre, the trophy, the Dissidents' Ring or the refinery's yard key by its variable -- RaceTrackStory.Errands.cs)
            if (t.Story is { TiredText: >= 0 }) text.Append($"inv_kinds={RaceTrackStory.ErrandSlot} {RaceTrackStory.BaitModel} {RaceTrackStory.TyreModel} {RaceTrackStory.TrophyModel} {RaceTrackStory.RingModel} {RaceTrackStory.YardKeyModel}\n");
            // (the racing gear's one slot: the gloves, then the gloves and the helmet -- Citadel/CitadelOveralls.GearModel)
            if (t.Story is { TiredText: >= 0 }) text.Append($"inv_kinds={Citadel.CitadelOveralls.GlovesSlot} {Citadel.CitadelOveralls.GlovesSlot} {Citadel.CitadelOveralls.HelmetSlot}\n");
            // (the Hoverboard's slot: the board, or the hair dryer Baldino wants the rheostat of -- RaceTrackStory.HairDryer)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.DryerSlotLine()).Append(RaceTrackStory.CaseFileLine());
            // (the racing licence in the Burgomaster's notes' slot, whose box the Burgomaster's key shares: the key shown in a free box while
            // both are held -- RACEMOD.CPP inv_own=; the user, 2026-12-19, "The burgermasters key ... doesn't make it into Twinsen's inventory")
            if (t.Story is { TiredText: >= 0 }) text.Append($"inv_own={RaceTrackStory.LicenceSlot}\n");
            // (and each in a box of its own, a game item's the story never gives -- RACEMOD.CPP inv_box=; the user, 2026-12-19: "Free inventory
            // squares ... sendell's ball", "We also don't use the Garden Balsam": the Burgomaster's key in Sendell's ball's box, the licence in
            // the Garden Balsam's -- box 29 the exam pages' and the statuettes' alone)
            if (t.Story is { TiredText: >= 0 }) text.Append($"inv_box={BurgomasterKeySlot} {SendellBallSlot}\ninv_box={RaceTrackStory.LicenceSlot} {GardenBalsamSlot}\n");
            // (the sand filters' slot, carried back to Citadel in chapter 3: the bike parts' box, the special spanner -- RaceTrackStory.SpannerChain)
            if (t.Story is { TiredText: >= 0 }) text.Append(RaceTrackStory.FiltersKindsLine());
            // (a dreamt sprint: a new game starts in it, where its race starts -- Polar Island's dock -- and wakes up at home once it is won)
            if (t.Dream is not null && island.Dream && t.StartScene >= 0) text.Append($"dream={t.StartScene}\n");
        }
        // (another track's cars in a drive file's scene: out of sight there, RACEMOD.CPP hide_actor= -- the final's three on Celebration
        // Island's grid in 95, its own scene, which reads the lava lake's drive file till the statue rises: parked there in plain sight from
        // chapter 6 on, the lava lake's race raced in 223 by others. The user, 2026-12-19: "We seem to have updated the racers for the
        // celebration island race, but still have the original ones sat by the start line, we should fix this")
        foreach (var (drive, scene) in drives)
        {
            var hide = trackFiles.SelectMany(File.ReadLines)
                .Select(l => System.Text.RegularExpressions.Regex.Match(l, @"^opponent\d*_actor=(\d+) (\d+)\s*$"))
                .Where(m => m.Success && int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) == scene)
                .Select(m => $"hide_actor={scene} {m.Groups[2].Value}").Distinct().ToList();
            if (hide.Count > 0) File.AppendAllLines(drive, hide);
        }
        File.WriteAllText(path, text.ToString());
    }
}

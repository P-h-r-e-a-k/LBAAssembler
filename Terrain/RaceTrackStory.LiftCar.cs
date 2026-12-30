using System.IO;
using LBAAssembler.Grids;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Elevator Platform's lift taken at the wheel (the user, 2026-12-30, of the lift's two new films: "Twinsen's car is noticeably absent from
// the lift videos, we should also make the entrance to the elevator accessibly by Twinsen in his car and allow him to drive out at the bottom
// too"): off the platform's start straight up to the lift's front doors, down with the car to the hall at its foot, out through the hall's
// doors onto the quay and up onto the Wannies' start straight -- and the same way back.
//
// The roads there are spurs of the two tracks (docs/racetrack/elevator_track_plan.json, wannies_track_plan.json, made by
// tools/RaceTrackPlan/lift_spurs.py), shut by their barriers while a race is on; the rooms the car may go into are the two tracks' drive_in=
// (StoryRaceKeysB); the films with the car in the cab the engine's choice (RACEMOD.CPP RaceMod_StoryFilm). Here the scripts: the doors on the
// platform (scene 120), the hall (scene 123) -- and its two cabs cleared of their crates and barrels, which left the car no room.
//
// On foot all of it is as it was: the game's ride through scene 98 and the hall's buttons (RaceTrackStory.Heaven.cs), "super up" among them.
internal static partial class RaceTrackStory
{
    // Where the car comes to on the platform, up from the Wannies: on the spur before the doors, its nose to the road
    private static readonly (int X, int Y, int Z, int Beta) LiftTopCar = (14490, 4028, 20910, 0);
    // How near the doors' middle it is driven to be taken down, and how far off it has to have been first: just come up it isn't
    private const int LiftTopNear = 1150, LiftTopFar = 2000;
    // The hall's two cabs: the middles of their ramps (the back one's, the front one's); where the car comes to in the front one, facing
    // out; the depth of a cab the rides up are measured from, how near and how far
    private static readonly int[] LiftCabs = { 6144, 10752 };
    private static readonly (int X, int Y, int Z, int Beta) LiftFootCar = (5888, 2048, 10752, 1024);
    private const int LiftCabDepth = 2800, LiftCabNear = 2600, LiftCabFar = 4200;
    // The hall's own car's place till he parks one there (hidden: InitBuggy)
    private static readonly (int X, int Y, int Z, int Beta) LiftHallCar = (14592, 1536, 13056, 1024);

    // At a door or in a cab at the wheel: `ride` once within `near` of the helper, having been `far` off it first
    private static string LiftCarLife(int near, int far, string ride) => $@"void comportement_0()
{{
    if ({Driving} == comportement_hero() && {far} < distance(0))
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({Driving} != comportement_hero())
    {{
        set_comportement(comportement_0);
    }}
    else if ({near} > distance(0))
    {{
{ride}
        set_comportement(comportement_0);
    }}
}}
";

    // The ride down in the car, from a script: the film, then the hall (its Twinsen's script puts the car in the front cab)
    private static readonly string LiftDownInCar = $@"set_var_game(107, 0);
            play_acf(""ASCENSEU"");
            change_cube({ElevatorFoot});";

    // The platform's doors (scene 120): down at the wheel once the race is won -- before it the note over the DOWN button (`taped`) -- and up
    // out of them (Twinsen's own script, the game's: its place on foot, and what he was before the ride kept for the walk)
    private static Action<SceneScripts> LiftCarPlatform(SceneModel model, SceneTrackPoint landing, int taped)
    {
        var top = model.TrackPoints.Count;
        model.TrackPoints.Add(new SceneTrackPoint(LiftTopCar.X, LiftTopCar.Y, LiftTopCar.Z));
        var doors = GroupB.Add(model, RaceTrackScenes.InvisibleHelper(LiftTopCar.X, LiftTopCar.Y, 19900), LiftCarLife(LiftTopNear, LiftTopFar, $@"        if ({ElevatorChapter} < chapter())
        {{
            {LiftDownInCar}
        }}
        else
        {{
            bulle(0);
            message({taped});
            bulle(1);
        }}"));
        return scripts =>
        {
            doors(scripts);
            scripts.SetText(0, ScriptKind.Life, Loose(Loose(scripts.GetText(0, ScriptKind.Life), "pos_point(2);", $@"if ({Driving} == comportement_hero())
        {{
            pos_point({top});
        }}
        else
        {{
            pos_point(2);
        }}"), "restore_hero();", $@"if ({Driving} != comportement_hero())
        {{
            restore_hero();
        }}"));
        };
    }

    // The hall at the lift's foot (scene 123)
    private static void LiftCarHall(string gameDirectory, SceneStore store, List<string> log)
    {
        var car = store.SceneExists(PlatformScene) ? store.Load(PlatformScene).Actors.FirstOrDefault(a => a.Entity == CarEntity)?.Clone() : null;
        GroupB.EditScene(store, ElevatorFoot, log, "the lift at the wheel: down into the front cab, up from either, and the hall's own car", model =>
        {
            // (the room's shot over the cabs is for him on foot, by their buttons: at the wheel in the front one he was off its left edge -- shut
            // while he is, the room's own following him: RACEMOD.CPP drive_in=)
            var shot = model.Zones.Where(z => z.Type == 1).Select(z => z.Num).DefaultIfEmpty(-1).First();
            var foot = model.TrackPoints.Count;
            model.TrackPoints.Add(new SceneTrackPoint(LiftFootCar.X, LiftFootCar.Y, LiftFootCar.Z));
            var edits = LiftCabs.Select(z => GroupB.Add(model, RaceTrackScenes.InvisibleHelper(LiftCabDepth, LiftFootCar.Y, z), LiftCarLife(LiftCabNear, LiftCabFar, @"        set_var_game(107, 2);
        play_acf(""ASRETOUR"");
        change_cube(" + PlatformScene + ");"))).ToList();
            // (a car of the room's own, as the sea cave has: out of it in there it stays, and in again by it)
            if (car is null) log.Add($"the hall's own car left out: no car (entity {CarEntity}) in scene {PlatformScene}");
            else
            {
                (car.X, car.Y, car.Z, car.Beta) = LiftHallCar;
                edits.Add(GroupB.Add(model, car, CaveCarLife));
            }
            if (shot >= 0)
                edits.Add(GroupB.Add(model, RaceTrackScenes.InvisibleHelper(LiftHallCar.X, LiftHallCar.Y, LiftHallCar.Z), $@"void comportement_0()
{{
    swif ({Driving} == comportement_hero())
    {{
        set_camera({shot}, 0);
    }}
    swif ({Driving} != comportement_hero())
    {{
        set_camera({shot}, 1);
    }}
}}
"));
            return scripts =>
            {
                foreach (var e in edits) e(scripts);
                scripts.SetText(0, ScriptKind.Life, Loose(scripts.GetText(0, ScriptKind.Life), "pos_point(22);\n beta(1024);\n restore_hero();", $@"if ({Driving} == comportement_hero())
        {{
            {(shot >= 0 ? $"set_camera({shot}, 0);" : "")}
            pos_point({foot});
            beta({LiftFootCar.Beta});
        }}
        else
        {{
            pos_point(22);
            beta(1024);
            restore_hero();
        }}"));
            };
        });
        log.AddRange(LiftCabsCleared(gameDirectory));
    }

    // The two cabs (the hall's grid's first fragment, which its script lays: set_grm(0, 1)) without the crates and barrels piled in them, floor
    // to roof but for the way to the buttons: room for the car. Their floors, posts and walls stay.
    private static readonly byte[] CabCrates = { 227, 164, 165 };
    private const int CabFragmentY = 5, CabFloorLayer = 7;
    internal static List<string> LiftCabsCleared(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        if (!File.Exists(path)) return new List<string>();
        var bkg = HqrFile.Parse(File.ReadAllBytes(path));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var entry = header.Grm + bkg.Read(header.Gri + table[ElevatorFoot * 2 + 1])[1];
        var fragment = bkg.Read(entry).ToArray();
        // (its size, then a column of cells after another, x before z: each a block of the library's and a piece of it)
        int high = fragment[1], gone = 0;
        if (fragment[0] != 11 || high != 14 || fragment[2] != 15) return new List<string> { $"the hall's cabs left as they are: its first fragment is {fragment[0]} x {high} x {fragment[2]}, not the game's 11 x 14 x 15" };
        for (var at = 3; at + 1 < fragment.Length; at += 2)
            if (CabFragmentY + (at - 3) / 2 % high > CabFloorLayer && Array.IndexOf(CabCrates, fragment[at]) >= 0) { fragment[at] = fragment[at + 1] = 0; gone++; }
        if (gone == 0) return new List<string> { "the hall's cabs: cleared already" };
        bkg.SetStored(entry, fragment);
        File.WriteAllBytes(path, bkg.ToBytes());
        return new List<string> { $"the hall's two cabs cleared of their crates and barrels ({gone} cells of the grid's fragment)" };
    }
}

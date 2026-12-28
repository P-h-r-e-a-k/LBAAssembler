using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Francos' tunnels' edits of the island's scenes (the user, 2026-11-12: "Our race track on Franco's island cuts through some buildings so
// they're not accessible, let's build some underground tunnels that join them up"; the scene itself, 394: FrancoTunnels): the road runs over
// the refinery's two doors (scenes 140 and 143) and two village huts' (171 and 172), so their doors on the ground are taken out, each
// building's way out is the tunnels' door at its end instead, and four lifts on the ground clear of the road (Action there: down) take
// Twinsen to the tunnels' four elevators -- each on a shaft the build cut in the ground the game's own way, as the harbour quay's lift on
// Citadel Island (since 2026-12-14; before, a hatch's sprite on the ground and a door under it).
internal static partial class RaceTrackStory
{
    // the doors on the ground the road covers: the buildings' scenes, and the outside scenes' zones to them (the way out of each is a zone
    // into the island's scene of its door)
    private static readonly int[] TunnelBuildings = { 140, 143, 171, 172 };
    // each lift on the ground, by the building it is the way to: the island's scene it is in -- its place the island's shaft's
    // (RaceTrackIsland.Knartas' LiftShafts, in this order: the hatches' places as they were, tried with Twinsen dropped there -- open ground
    // at least five cells from the road, no rock or pipe or hut over it -- each moved to a cell's middle) -- the first two the huts', the
    // last two the refinery's
    internal static readonly (int Scene, string Near)[] TunnelLifts =
    {
        (109, "the west hut (171)"), (261, "the north hut (172)"), (108, "the refinery's upper door (143)"), (108, "the refinery's lower door (140)"),
    };

    // ... the refinery's doors on the ground back (the user, 2026-11-30: "Island of the franco's. Accessible door openings that Twinsen can
    // walk into should all work. any entrances to destroyed buildings are okay to not work"): its two lower doors (140) and its upper one
    // (143) stand clear, walked up to on foot -- the road only runs by them -- so their zones are put back (the game's own in scene 108, the
    // island's places doubled: x' = 2x - 229,376 both ways, heights twice -- each a little lower, Twinsen walked in at the floor's own height), on while Twinsen is on foot (off in the car: the road runs past
    // the upper door's steps); and each of the two buildings goes out the way he came in -- the tunnels' door when he came through them, its
    // own door when he came from the ground (FrancoTunnels.CameUnder: 1 as the tunnels' scene starts, 0 as the refinery's outside one does).
    // (The huts' doors stay the tunnels' only: the road runs through the west hut's doorway and over the north hut.)
    // (the north hut's doorway, scene 109: Twinsen walks up against its door at x 30,342; the opening runs z 1,088-3,520)
    private static readonly (int X0, int X1, int Z1) HutDoorway = (29900, 30720, 3456);
    private const int RefineryOutside = 108, GroundDoorSwitch = 30, GroundWayOut = 31, TunnelWayOut = 32;
    private static readonly (int Interior, int X0, int X1, int Y0, int Y1, int Z0, int Z1, int[] Info)[] RefineryGroundDoors =
    {
        (140, 9216, 11263, 2944, 6464, 4352, 5375, new[] { 12800, 3584, 25088, 3, GroundDoorSwitch, 1, 0, 1 }),
        (140, 6144, 8191, 2944, 6464, 4352, 5375, new[] { 12800, 3584, 27648, 3, GroundDoorSwitch, 1, 0, 1 }),
        // (the upper door: its porch's top in front of it, where Twinsen comes up against the door (z 21,331) -- no wait for the wall. The
        // staff's: shut from outside until De La Fontaine has been met, RaceTrackStory.FrancoTrail -- its own switch)
        (143, 7680, 9727, 6474, 9546, 21100, 21600, new[] { 31744, 1536, 25600, 3, StaffDoorSwitch, 0, 0, 1 }),
    };
    // a building's own way out onto the ground (the game's, its place doubled), by where its exit zone is in the building: the lower hall's
    // west door (its exit at the hall's south) and east door, the upper door
    private static (int X, int Y, int Z, int Info3, int Info6)? GroundExit(int interior, SceneZoneModel zn) => interior switch
    {
        140 when zn.Z0 >= 26000 => (8192, 3200, 3072, 1, 0),
        140 => (11264, 3200, 3072, 1, 0),
        // (the upper door's: on its porch, in front of the door -- the game's place doubled was just past the porch's east edge, a fall)
        143 => (9600, 6740, 21900, 1, 1),
        _ => null,
    };

    // The lifts' places on the ground (FrancoTunnels.Pad: the scene, its shaft's middle in it, its plate's top -- the grate's, the rim's
    // RaceTrackBuilder.GrateTop over the shaft's rim), from the island's shafts and the scenes' cubes in `store`; null, said in `log`,
    // when a scene or a shaft is missing. As the story's build gives them to FrancoTunnels.Install, and ScriptRoundTrip tunnelsinstall
    // (the tunnels rebuilt alone into a built game folder, its island's scenes as they are)
    internal static List<FrancoTunnels.Pad>? FrancoTunnelPads(SceneStore store, List<string> log)
    {
        if (RaceTrackIsland.Knartas.LiftShafts is not { } shafts || shafts.Length != TunnelLifts.Length) { log.Add("the Francos' tunnels left out: the island has no shafts for their lifts"); return null; }
        var pads = new List<FrancoTunnels.Pad>();
        for (var k = 0; k < TunnelLifts.Length; k++)
        {
            var (scene, near) = TunnelLifts[k];
            var (sx, sz, rim) = shafts[k];
            if (!store.SceneExists(scene)) { log.Add($"the Francos' tunnels left out: no scene {scene} for the lift by {near}"); return null; }
            var model = store.Load(scene);
            int x = RaceTrackScenes.CubeLocal(sx, model.CubeX), z = RaceTrackScenes.CubeLocal(sz, model.CubeY);
            if (x < 1024 || x > 31744 || z < 1024 || z > 31744) { log.Add($"the Francos' tunnels left out: the lift by {near}'s shaft at cell ({sx}, {sz}) isn't in scene {scene}'s cube"); return null; }
            pads.Add(new FrancoTunnels.Pad(scene, x, rim + RaceTrackBuilder.GrateTop, z));
        }
        return pads;
    }

    // The race file's lines for the lifts' grates (RACEMOD.CPP follow_decor=, as the harbour quay's: the game's grate over each shaft
    // going down and up with the scene's invisible plate under it): the grate's body in the built island's object file -- the copy of the
    // fine-weather Citadel's the build put on its end (RaceTrackBuilder.LiftShafts), found by its bytes -- in each of the lifts' scenes.
    // Null when the island isn't built with them.
    internal static string? TunnelGrateKeys(string gameDirectory)
    {
        var island = RaceTrackIsland.Knartas;
        if (island.LiftShaftFrom is not { } from) return null;
        var stem = Path.GetFileNameWithoutExtension(from.Obl);
        var grates = RaceTrackBuilder.GameShaftGrates.Where(g => string.Equals(g.File, stem, StringComparison.OrdinalIgnoreCase)).ToList();
        if (grates.Count == 0) return null;
        var grate = grates[0];
        // (no backup asked for: an installed game keeps none -- LBRA's installer builds the island and leaves no .before-racetrack, so
        // the lifts' grates stayed up there while their plates went down, 2026-12-14; an island built without the shafts has no copy
        // of the game's grate past its own bodies, and that is null below)
        var oblPath = Path.Combine(gameDirectory, island.OblFile);
        if (!File.Exists(oblPath)) return null;
        try
        {
            var game = HqrArchive.Open(RaceTrackService.OriginalPath(gameDirectory, from.Obl)).Read(grate.Grate);
            var obl = HqrArchive.Open(oblPath);
            for (var body = HqrArchive.CountEntries(oblPath) - 1; body > grate.Grate; body--)
                if (obl.Read(body).AsSpan().SequenceEqual(game))
                    return string.Concat(TunnelLifts.Select(l => l.Scene).Distinct().Select(scene =>
                        $"follow_decor={scene} {Citadel.CitadelProps.QuayLift} {body} {Citadel.CitadelProps.LiftTop} {Path.GetFileNameWithoutExtension(island.IleFile).ToLowerInvariant()}\n"));
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { }
        return null;
    }

    // Returns the lifts' places (for FrancoTunnels.Install, once the scenes are saved), or null when there's no room for them
    private static List<FrancoTunnels.Pad>? FrancoTunnelEdits(IslandBeatsA b, RaceTrackReport report, int staffDoorNotice)
    {
        if (FrancoTunnelPads(b.Store, b.Log) is not { } pads) return null;
        for (var k = 0; k < pads.Count; k++)
        {
            var (pad, kk) = (pads[k], k);
            b.Edit(pad.Scene, $"the lift down to the tunnels' elevator {k + 1}, by {TunnelLifts[k].Near}: its plate on the island's shaft at ({pad.X}, {pad.Z}), its top {pad.Y}",
                model => FrancoTunnels.SurfaceLift(model, kk, pad, Driving));
        }
        // the doors on the ground the road covers are taken out
        foreach (var scene in b.OutsideScenes.ToList())
            b.Edit(scene, "the buildings' doors the road covers taken out (the tunnels are the way in now)", model =>
            {
                model.Zones.RemoveAll(zn => zn.Type == 0 && TunnelBuildings.Contains(zn.Num));
                // (the north hut's door (174) in its doorway: the game's door zone waits for Twinsen to walk into the door itself
                // (Info5's ZONE_TEST_BRICK), and with the island doubled this one came out 725 in front of the doorway -- he walked through
                // it into the doorway, up against the door, with nothing happening (the hut no wall the test finds, either); the other
                // huts' are within 210 of theirs. Now the doorway itself, entered as he walks into it. The user, 2026-11-30: "Accessible
                // door openings that Twinsen can walk into should all work")
                foreach (var zn in model.Zones.Where(zn => zn.Type == 0 && zn.Num == 174 && zn.X1 >= HutDoorway.X0 - 1100 && zn.X1 <= HutDoorway.X0))
                {
                    (zn.X0, zn.X1, zn.Z1) = (HutDoorway.X0, HutDoorway.X1, Math.Max(zn.Z1, HutDoorway.Z1));
                    zn.Info[5] = 0;
                }
                return _ => { };
            });
        // ... but for the refinery's, put back, on while Twinsen is on foot
        if (b.Store.SceneExists(RefineryOutside))
            b.Edit(RefineryOutside, "the refinery's doors on the ground (two into its lower hall, 140; one up its steps, 143), on while Twinsen is on foot, the staff door up its steps once De La Fontaine has been met", model =>
            {
                foreach (var d in RefineryGroundDoors)
                    model.Zones.Add(new SceneZoneModel { Type = 0, Num = d.Interior, X0 = d.X0, X1 = d.X1, Y0 = d.Y0, Y1 = d.Y1, Z0 = d.Z0, Z1 = d.Z1, Info = (int[])d.Info.Clone() });
                // (the staff door's porch, where its notice is read while it is shut, and who says it: the door)
                var staff = RefineryGroundDoors[^1];
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = StaffDoorZone, X0 = staff.X0, X1 = staff.X1, Y0 = staff.Y0 - 300, Y1 = staff.Y1, Z0 = staff.Z0, Z1 = 22300, Info = new int[8] });
                var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper((staff.X0 + staff.X1) / 2, staff.Y0 + 900, staff.Z0));
                var life = $@"void comportement_0()
{{
    set_var_game({FrancoTunnels.CameUnder}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({Driving} == comportement_hero())
    {{
        set_change_cube({GroundDoorSwitch}, 0);
        set_change_cube({StaffDoorSwitch}, 0);
    }}
    else
    {{
        set_change_cube({GroundDoorSwitch}, 1);
        if ({PlantBossMet} <= var_game({PlantVar}))
        {{
            set_change_cube({StaffDoorSwitch}, 1);
        }}
        else
        {{
            set_change_cube({StaffDoorSwitch}, 0);
            swif (1 == action())
            {{
                if ({StaffDoorZone} == zone_obj(0))
                {{
                    message({staffDoorNotice});
                }}
            }}
        }}
    }}
}}
";
                return scripts => { scripts.SetText(helper, ScriptKind.Life, life); scripts.SetText(helper, ScriptKind.Track, "label(0);\nstop();\n"); };
            });
        // the buildings' own ways out are the tunnels' doors -- the refinery's, the tunnels' or their own, the way Twinsen came in
        foreach (var interior in TunnelBuildings)
        {
            var exit = FrancoTunnels.Exit(interior);
            var both = RefineryGroundDoors.Any(d => d.Interior == interior);
            b.Edit(interior, both ? $"the way out of the building: the tunnels' door (scene {FrancoTunnels.Scene}) or its own on the ground, the way Twinsen came in"
                                  : $"the way out of the building is the tunnels' door (scene {FrancoTunnels.Scene})", model =>
            {
                foreach (var zn in model.Zones.Where(zn => zn.Type == 0 && zn.Num is 108 or 109 or 261).ToList())
                {
                    if (both && GroundExit(interior, zn) is { } g)
                    {
                        model.Zones.Add(new SceneZoneModel { Type = 0, Num = RefineryOutside, X0 = zn.X0, X1 = zn.X1, Y0 = zn.Y0, Y1 = zn.Y1, Z0 = zn.Z0, Z1 = zn.Z1, Info = new[] { g.X, g.Y, g.Z, g.Info3, GroundWayOut, 0, g.Info6, 1 } });
                        zn.Info[4] = TunnelWayOut;
                    }
                    zn.Num = FrancoTunnels.Scene;
                    zn.Info[0] = exit.X; zn.Info[1] = exit.Y; zn.Info[2] = exit.Z; zn.Info[3] = exit.Turns;
                }
                if (!both) return _ => { };
                var door = model.Zones.First(zn => zn.Type == 0 && zn.Num == FrancoTunnels.Scene);
                var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper((door.X0 + door.X1) / 2, door.Y0, (door.Z0 + door.Z1) / 2));
                var life = $@"void comportement_0()
{{
    if (1 == var_game({FrancoTunnels.CameUnder}))
    {{
        set_change_cube({GroundWayOut}, 0);
        set_change_cube({TunnelWayOut}, 1);
    }}
    else
    {{
        set_change_cube({GroundWayOut}, 1);
        set_change_cube({TunnelWayOut}, 0);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
}}
";
                return scripts => { scripts.SetText(helper, ScriptKind.Life, life); scripts.SetText(helper, ScriptKind.Track, "label(0);\nstop();\n"); };
            });
        }
        return pads;
    }
}

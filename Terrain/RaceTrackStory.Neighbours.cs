using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// What stands in the next cube, seen from this one (the user, 2026-12-21, from a friend's play: "Items not visible from neighbouring
// cubes, this is relevant to postcards, as well as Zoe and Luc when they're outside the house"). A scene's actors are its own: one by its
// cube's edge is not drawn from the cube beside it -- a postcard on its stake, Zoe and Luc at the barrel car in the yard -- and pops up as
// Twinsen crosses. Where one is placed it is asked for (WantStandIn: its scene, its entity and its place, by which it is found again, and
// when it shows); once every scene of a story build is made, each is copied into every outside scene of its island whose cube is beside
// its own, the diagonals too, as a stand-in: its body, its turn, its first animation, nothing to bump into, no script but whether it
// shows (suicide() as the scene starts unless `shown` holds). Its place in that scene's file is the one it copies; the game folder's
// NEIGHBOURS.TXT says how many cubes over it stands -- "<scene> <actor> <cubes x> <cubes z>" a line -- and the engine puts it there as the
// scene starts (RACEMOD.CPP Neighbours). Each build starts the list afresh (ClearStandIns): its scenes start from the originals.
internal static partial class RaceTrackStory
{
    public const string NeighboursFile = "NEIGHBOURS.TXT";
    // (a scene's actors at most: the engine's)
    private const int MostActors = 200;
    // (what a stand-in doesn't do: bump into anything, fall, look for bricks, set off zones -- the engine's CHECK_OBJ_COL, CHECK_BRICK_COL,
    // CHECK_ZONE)
    private const uint StandInNot = 0x1 | 0x2 | 0x4;

    internal sealed record StandIn(int Scene, int Entity, int X, int Z, string Shown, string Who, SceneTrackPoint? At = null, int Beta = 0);
    private static readonly List<StandIn> standIns = new();

    // a build starts: none asked for yet, and no list from a build before (its actors' numbers are no longer this build's)
    internal static void ClearStandIns(string gameDirectory)
    {
        standIns.Clear();
        var file = Path.Combine(gameDirectory, NeighboursFile);
        if (File.Exists(file)) File.Delete(file);
    }

    // (at: where its scene's start puts it, for one whose script moves it from its place in the file, and the way it faces there)
    internal static void WantStandIn(int scene, SceneActorModel actor, string shown, string who, SceneTrackPoint? at = null, int beta = 0) =>
        standIns.Add(new(scene, actor.Entity, actor.X, actor.Z, shown, who, at, beta));

    // Everyone who stands outside on the Island of the Francos (the user, 2026-12-26: "Can we make sure that all NPCs on the island of the
    // franco's are visible from their neighbouring cube"): the refinery's watchman and Mr. Kurtz's nurse, chapter 7's, and the villagers, there
    // from the game's start (the refinery's porter, the yard's loader and what they stand by are asked for where they are placed:
    // RaceTrackStory.FrancoTrail). One on a round is shown standing at its start, where its scene has it as Twinsen comes over
    // (the watering man of 261 at his track's point 23: his script puts him there). Left out: the soldiers, who are gone till chapter 127,
    // the game's own, and what comes for a scene of its own (the ferry, 109; the capsule, 107).
    private static void FrancosSeenFromBeside(string gameDirectory, int nurseScene, List<string> log)
    {
        const string always = "0 <= chapter()", chapter7 = "7 == chapter()";
        const int WatchmanEntity = 57, WateringEntity = 262, wateringPoint = 23;
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        foreach (var (scene, entity, shown, who) in new[]
                 {
                     (FrancosStart, WatchmanEntity, chapter7, "the refinery's watchman"),
                     (nurseScene, NurseEntity, chapter7, "Mr. Kurtz's nurse"), (261, 258, always, "the villager by the pond"),
                     (261, 259, always, "the villager at work"), (261, WateringEntity, always, "the watering man"),
                     (262, 261, always, "the villager above the shore"), (262, 263, always, "the shore's Franco"), (109, 260, always, "the village's walker"),
                 })
        {
            var model = store.Load(scene);
            var there = model.Actors.Skip(1).Where(a => a.Entity == entity && a.Y > -10000).ToList();
            if (there.Count != 1) { log.Add($"WARNING: {who}: {there.Count} of entity {entity} in scene {scene}, one expected -- not seen from beside"); continue; }
            WantStandIn(scene, there[0], shown, who, entity == WateringEntity && model.TrackPoints.Count > wateringPoint ? model.TrackPoints[wateringPoint] : null);
        }
    }

    // the stand-ins into the scenes beside each one asked for, and NEIGHBOURS.TXT; the log's lines say where
    internal static List<string> NeighbourStandIns(string gameDirectory)
    {
        var log = new List<string>();
        var lines = new List<string> { "# What stands in the next cube, seen from this one (LBA Assembler, RaceTrackStory.Neighbours.cs): <scene> <actor> <cubes x> <cubes z>" };
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var outside = new List<(int Scene, int Island, int X, int Z)>();
        for (var s = 0; s < store.SceneCount; s++)
        {
            if (!store.SceneExists(s)) continue;
            try { var m = store.Load(s); if (m.CubeMode == 1) outside.Add((s, m.Island, m.CubeX, m.CubeY)); }
            catch (Exception e) when (e is InvalidDataException or SceneEditException or ArgumentException or IndexOutOfRangeException) { }
        }
        foreach (var want in standIns.DistinctBy(w => (w.Scene, w.Entity, w.X, w.Z)))
        {
            if (!outside.Any(o => o.Scene == want.Scene)) { log.Add($"WARNING: {want.Who}: scene {want.Scene} isn't an outside scene -- no stand-ins"); continue; }
            var home = outside.First(o => o.Scene == want.Scene);
            var model = store.Load(want.Scene);
            var index = model.Actors.FindIndex(a => a.Entity == want.Entity && a.X == want.X && a.Z == want.Z);
            if (index < 1) { log.Add($"WARNING: {want.Who}: not in scene {want.Scene} any more (entity {want.Entity} at {want.X}, {want.Z}) -- no stand-ins"); continue; }
            var from = model.Actors[index];
            var put = new List<string>();
            foreach (var beside in outside.Where(o => o.Island == home.Island && o.Scene != home.Scene && Math.Max(Math.Abs(o.X - home.X), Math.Abs(o.Z - home.Z)) == 1))
            {
                var at = -1;
                var full = false;
                var what = $"{want.Who}: a stand-in, seen from beside scene {want.Scene}";
                var said = new List<string>();
                GroupB.EditScene(store, beside.Scene, said, what, m =>
                {
                    if (m.Actors.Count >= MostActors) { full = true; return _ => { }; }
                    var copy = from.Clone();
                    copy.Flags &= ~StandInNot;
                    copy.Move = 0;
                    copy.NbBonus = 0;
                    copy.Life = new byte[] { 0 }; copy.Track = new byte[] { 0 };
                    // (it stands: one the file has walking would walk on the spot)
                    if (copy.Anim == 1) copy.Anim = 0;
                    if (want.At is { } at0) (copy.X, copy.Y, copy.Z, copy.Beta) = (at0.X, at0.Y, at0.Z, want.Beta);
                    at = SceneOps.AddActor(m, copy);
                    return scripts =>
                    {
                        scripts.SetText(at, ScriptKind.Life, $@"void comportement_0()
{{
    if ({want.Shown})
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
}}
");
                        scripts.SetText(at, ScriptKind.Track, "label(0);\nstop();\n");
                    };
                });
                if (full) { log.Add($"WARNING: {want.Who}: scene {beside.Scene} has {MostActors} actors -- no stand-in there"); continue; }
                // (saved only if its scripts compiled: EditScene's word for it)
                if (at < 1 || said.Count != 1 || said[0] != $"scene {beside.Scene}: {what}") { log.AddRange(said.Select(l => "WARNING: " + l)); continue; }
                lines.Add($"{beside.Scene} {at} {home.X - beside.X} {home.Z - beside.Z}");
                put.Add($"{beside.Scene} (actor {at})");
            }
            log.Add($"{want.Who} (scene {want.Scene}, actor {index}): seen from beside -- stand-ins in scene{(put.Count == 1 ? "" : "s")} {(put.Count == 0 ? "none" : string.Join(", ", put))}");
        }
        if (lines.Count > 1) File.WriteAllLines(Path.Combine(gameDirectory, NeighboursFile), lines);
        return log;
    }
}

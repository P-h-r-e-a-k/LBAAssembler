using System.IO;
using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Island under Celebration's easter eggs (RaceTrackStory.Eggs.cs; the user, 2026-11-04: "Let's make all those changes", of the
// proposal's picks), with chapter 11's story (RaceTrackStory.Volcano.cs):
//   - Not that ring. The proposal: "stand at the lava's edge with the Dissidents' Ring (item 16) and use it: Twinsen holds it over the
//     lava. Zoe: 'Twinsen. We still need that.' Twinsen: '...Right. Sorry. It felt like the thing to do.'" (The Lord of the Rings: the
//     ring into the volcano.) Helpers on the plateau's rim where it drops to the lava, the nearest to the start line first: the ring used
//     from the inventory (the errands' slot's, RaceTrackStory.Errands ErrandRing) within reach of one, on foot: his line (the two in one, his own, since
//     2026-12-24: Zoe stays on Twinsun).
//   (The statue's feet -- a piece of cave roof with a crack, hung 4,500 over the road -- taken out 2026-12-12: with no cave round it,
//   it hung in the open air as a stray rock; the user: "Remove it please".)
internal static partial class RaceTrackStory
{
    // how near the rim's helper Twinsen uses it, how many places along the rim, how far apart (cells)
    private const int RingReach = 1800, RimSpots = 5;
    private const double RimApart = 10;
    // the lava: the island's ground at its height or under it (SOUSCELB's lava is its "sea", at 0); the plateau's rim: ground within
    // RimDrop of the start line's, with lava within RimLava cells
    private const double LavaTop = 400, RimDrop = 1500, RimLava = 4;

    // Not that ring: helpers along the plateau's rim in the start scene (its model). Lines for the log go to the story's.
    private static Action<SceneScripts> NotThatRing(LateStory s, SceneModel model, int twinsen)
    {
        var edits = new List<Action<SceneScripts>>();
        var spots = Rim(s.Report, model, RimSpots);
        if (spots.Count == 0) { s.Log.Add("not that ring: no rim over the lava in the start scene -- left out"); return _ => { }; }
        foreach (var (x, z, y, lava) in spots)
        {
            var at = RaceTrackScenes.InvisibleHelper(RaceTrackScenes.CubeLocal(x, model.CubeX), (int)Math.Round(y), RaceTrackScenes.CubeLocal(z, model.CubeY), 4);
            edits.Add(s.Add(model, at, $@"void comportement_0()
{{
    if ({VolcanoChapter} <= chapter())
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
    if ({ErrandRing} == var_game({ErrandSlot}) && 1 == use_inventory({ErrandSlot}) && {RingReach} > distance(0) && {Driving} != comportement_hero())
    {{
        message_obj(0, {twinsen});
    }}
}}
"));
            s.Log.Add($"not that ring: the plateau's rim at cell ({x:0.#}, {z:0.#}), {y:0} high, the lava towards ({lava.X:0.#}, {lava.Z:0.#})");
        }
        return scripts => { foreach (var e in edits) e(scripts); };
    }

    // Up to `count` places on the plateau's rim in the scene's cube (island cells, the ground's height), each with the nearest lava below
    // it: the ground within RimDrop of the start line's, off the roads, and lava within RimLava cells -- the nearest to the start line
    // first, RimApart apart.
    private static List<(double X, double Z, double Y, (double X, double Z) Lava)> Rim(RaceTrackReport report, SceneModel model, int count)
    {
        var found = new List<(double X, double Z, double Y, (double X, double Z) Lava)>();
        if (report.GroundAfter is not { } ground || report.StartLine.Count == 0) return found;
        var s = report.StartLine[0];
        for (var r = 0.0; r <= 60 && found.Count < count; r += 0.5)
        {
            var steps = r == 0 ? 1 : (int)Math.Ceiling(2 * Math.PI * r / 0.5);
            for (var k = 0; k < steps && found.Count < count; k++)
            {
                double a = 2 * Math.PI * k / steps, px = s.X + r * Math.Sin(a), pz = s.Z + r * Math.Cos(a);
                double cx = px - model.CubeX * 64, cz = pz - model.CubeY * 64;
                if (cx < 3 || cx > 61 || cz < 3 || cz > 61) continue;
                if (found.Any(f => Math.Abs(f.X - px) + Math.Abs(f.Z - pz) < RimApart)) continue;
                var g = ground(px, pz);
                if (Math.Abs(g - s.Y) > RimDrop || OffRoads(report, px, pz) < 1.5) continue;
                (double X, double Z)? lava = null;
                for (var d = 1.0; d <= RimLava && lava is null; d += 0.5)
                    for (var j = 0; j < 16 && lava is null; j++)
                    {
                        double lx = px + d * Math.Sin(Math.PI * j / 8), lz = pz + d * Math.Cos(Math.PI * j / 8);
                        if (ground(lx, lz) <= LavaTop) lava = (lx, lz);
                    }
                if (lava is { } l) found.Add((px, pz, g, l));
            }
        }
        return found;
    }
}

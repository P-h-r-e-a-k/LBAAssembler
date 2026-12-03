using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain;

// Stella Entities' dancers' figures (the user, 2026-12-03: "make the strippers sexier"): each is one of the game's own bodies, and the
// game made most of them straight up and down -- a bather, a shopper, a shop lady. Her torso and hips reshaped: her waist drawn in, her
// hips and seat rounded out, her bust lifted forward -- each a smooth swell over a band of heights (none at its edges), on the points of
// her hips', torso's and chest's bones only, and not a point a bone hangs from (her shoulders, her hips' joints): her arms and legs where
// they were, the polygons between them and her body stretched with her.
internal static class StellaFigure
{
    // The heights and how much: her waist (in, a share of her width -- and half as much front to back), her hips (out: a share, and her
    // seat back as much), her bust (forward, units at her front, nothing at her back); each over its Reach above and below
    public sealed record Shape(float WaistY, float WaistIn, float HipY, float HipOut, float BustY = 0, float BustOut = 0,
                               float WaistReach = 120, float HipReach = 110, float BustReach = 110);

    public static void Apply(PalaceTorturers.Parts p, StellaPerformers.Rig rig, Shape s)
    {
        var bones = new HashSet<int> { rig.Hips, rig.Torso };
        if (rig.Chest >= 0) bones.Add(rig.Chest);
        var pivots = p.Bones.Select(b => b.Pivot).ToHashSet();
        var world = p.World();
        var mine = Enumerable.Range(0, p.Points.Count).Where(i => bones.Contains(p.Points[i].Bone)).ToList();
        if (mine.Count == 0) return;
        // (her middle line front to back, and her front, at each height: the points of her within 60 of it)
        float Middle(float y, out float front)
        {
            var near = mine.Select(i => world[i]).Where(v => MathF.Abs(v.Y - y) < 60).ToList();
            if (near.Count == 0) near = mine.Select(i => world[i]).ToList();
            front = near.Max(v => v.Z);
            return (near.Min(v => v.Z) + near.Max(v => v.Z)) / 2;
        }
        static float Bell(float d, float reach) => MathF.Abs(d) >= reach ? 0 : 0.5f + 0.5f * MathF.Cos(MathF.PI * d / reach);
        var waistMid = Middle(s.WaistY, out _);
        var hipMid = Middle(s.HipY, out _);
        var bustMid = Middle(s.BustY, out var bustFront);
        foreach (var i in mine.Where(i => !pivots.Contains(i)))
        {
            var v = world[i];
            var to = v;
            var w = Bell(v.Y - s.WaistY, s.WaistReach);
            if (w > 0) { to.X *= 1 - s.WaistIn * w; to.Z = waistMid + (to.Z - waistMid) * (1 - s.WaistIn * 0.5f * w); }
            var h = Bell(v.Y - s.HipY, s.HipReach);
            if (h > 0)
            {
                to.X *= 1 + s.HipOut * h;
                if (to.Z < hipMid) to.Z = hipMid + (to.Z - hipMid) * (1 + s.HipOut * h);
            }
            var b = s.BustOut != 0 ? Bell(v.Y - s.BustY, s.BustReach) : 0;
            if (b > 0 && to.Z > bustMid)
            {
                // (most at her front's middle, less to her sides)
                var forward = Math.Clamp((to.Z - bustMid) / Math.Max(1, bustFront - bustMid), 0, 1);
                to.Z += s.BustOut * b * forward;
            }
            var d = to - v;
            var q = p.Points[i];
            p.Points[i] = q with { X = (short)Math.Round(q.X + d.X), Y = (short)Math.Round(q.Y + d.Y), Z = (short)Math.Round(q.Z + d.Z) };
        }
    }
}

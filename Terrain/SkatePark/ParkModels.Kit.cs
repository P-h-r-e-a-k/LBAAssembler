using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.SkatePark;

// The park's quarter-pipes and its mini ramp (ParkDesign.Quarters, 2026-12-24): a wall each of the vert ramp's kind (VertWall) in
// segments along its coping, the ends closed by side panels, the skate engine's skate_quarter and its coping's grind line from the same
// numbers. Concrete ones in the transitions' darker concrete, their decks trowelled; the mini ramp skinned in plywood sheets, its sides
// plywood, its flat sheets of the same on the ground between its walls' feet.
internal static partial class ParkModels
{
    private const float QuarterSegment = 3600;

    private static void Quarters(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var floor = (float)ParkDesign.Floor;
        foreach (var west in new[] { true, false })
        {
            lines.Add($"skate_scene={(west ? ParkIsland.West : ParkIsland.East)}");
            foreach (var q in ParkDesign.Quarters.Where(q => q.X < 64 == west))
            {
                float length = (float)(q.Length * 512), radius = (float)q.Radius, high = (float)q.High, deck = (float)q.Deck;
                var parts = (int)MathF.Ceiling(length / QuarterSegment);
                var spec = new WallSpec(radius, high - radius, deck, length / parts, q.Back, Math.Clamp((int)(high / 90), 10, 26),
                    q.Wood ? Tex.Sheet : Tex.Trans, q.Wood ? Tex.Ply : Tex.Panel, q.Wood ? Tex.Sheet : Tex.Smooth);
                var bodies = new Dictionary<int, Body>();
                // (its own x along the coping: the world's (cos, -sin) of its beta)
                var a = q.Beta * MathF.Tau / 4096;
                float ax = MathF.Cos(a), az = -MathF.Sin(a), cx = (float)(q.X * 512) - (west ? 0 : 64 * 512), cz = (float)(q.Z * 512);
                for (var i = 0; i < parts; i++)
                {
                    var caps = (i == 0 ? 1 : 0) | (i == parts - 1 ? 2 : 0);
                    if (!bodies.TryGetValue(caps, out var body)) body = bodies[caps] = VertWall(place, steel, caps, spec);
                    var off = spec.Length * (i + 0.5f) - length / 2;
                    pieces.Add(Place(parts == 1 ? q.Name : $"{q.Name}, segment {i + 1}", body, cx + ax * off, floor, cz + az * off, q.Beta, west));
                }
                lines.Add(FormattableString.Invariant($"skate_quarter={cx:0} {cz:0} {floor + high:0} {length:0} {q.Beta} {radius:0} {high - radius:0} {deck:0}"));
                lines.Add(FormattableString.Invariant($"skate_rail={cx - ax * length / 2:0} {floor + high:0} {cz - az * length / 2:0} {cx + ax * length / 2:0} {floor + high:0} {cz + az * length / 2:0} 2"));
                log.Add($"{q.Name}: {q.Length:0.#} cells long, its coping {high:0} over the floor (a circle of {radius:0}), {parts} segment(s) of {string.Join(", ", bodies.Values.Select(b => b.Vertices.Count))} points");
            }
        }
        // the mini ramp's flat: sheets on the ground between its walls' feet
        {
            float x0 = (float)(ParkDesign.MiniX0 * 512), x1 = (float)(ParkDesign.MiniX1 * 512);
            float z0 = (float)((ParkDesign.MiniNorth + ParkDesign.MiniFoot) * 512), z1 = (float)((ParkDesign.MiniSouth - ParkDesign.MiniFoot) * 512);
            pieces.Add(Place("the mini ramp's flat", Slab(place, x1 - x0, z1 - z0, Tex.Sheet), (x0 + x1) / 2, floor, (z0 + z1) / 2, 0, west: true));
            lines.Add($"skate_scene={ParkIsland.West}");
            lines.Add(FormattableString.Invariant($"skate_floor={x0:0} {z0:0} {x1:0} {z1:0} {floor:0}"));
        }
    }
}

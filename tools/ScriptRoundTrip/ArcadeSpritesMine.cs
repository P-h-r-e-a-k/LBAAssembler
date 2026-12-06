using static ScriptRoundTrip.ArcadeSprites;

namespace ScriptRoundTrip;

// The mine game's sprites (MINE.SPR): a wannie (Wannie guy #1: BODY.HQR 323, entity 223, walking with ANIM.HQR 1491) crossing the Wannies'
// mine -- its train's wagons (BODY.HQR 347 the main wagon with a wannie in it, 348 a wagon, 349 a wagon with stones) on the rails, then
// the lava river and the standing stones in it (BODY.HQR 316, 317).
internal static class ArcadeSpritesMine
{
    private const int Wannie = 323, WannieWalk = 1491;

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("MINE.SPR", "MINE", new[]
        {
            new Group("wannie", 16, 16, new[] { ("up", 180f), ("down", 0f), ("left", -90f), ("right", 90f) }
                .SelectMany(d => new[] { 0, 1, 2, 3 }.Select(k => new Frame($"{d.Item1}{k}", Body(Wannie), Yaw: d.Item2, Pitch: 55, Anim: WannieWalk, Key: k))).ToArray()),
            new Group("wagon", 32, 16, new[] { 347, 348, 349 }.Select(b => new Frame($"b{b}", Body(b), Yaw: 90, Pitch: 45)).ToArray()),
            new Group("stone", 20, 16, new[] { 316, 317 }.Select(b => new Frame($"b{b}", Body(b), Pitch: 60)).ToArray()),
        }),
    };
}

using static LBAAssembler.Terrain.ArcadeSprites;

namespace LBAAssembler.Terrain;

// The maze game's sprites (MAZE.SPR): the sphero who eats kashes (a sphero, Raph's friend: BODY.HQR 41, entity 28), the School of Magic's
// ghost (BODY.HQR 125, entity 78) recoloured once for each ghost, and the game's own kash (SPRIRAW.HQR 18).
internal static class ArcadeSpritesMaze
{
    private const int Sphero = 41, SpheroWalk = 299, Ghost = 125, GhostFloat = 659, Kash = 18;

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("MAZE.SPR", "MAZE", new[]
        {
            new Group("sphero", 16, 16, Walk("right", 90).Concat(Walk("left", -90)).Concat(Walk("up", 180)).Concat(Walk("down", 0)).ToArray()),
            new Group("ghost", 16, 16, new[] { 0, 1, 2, 3 }.Select(k => new Frame($"f{k}", Body(Ghost), Yaw: 20, Pitch: 25, Anim: GhostFloat, Key: k)).ToArray()),
            new Group("kash", 6, 6, new[] { new Frame("dot", RawPicture(Kash)) }, Outline: false),
            new Group("kashbig", 12, 12, new[] { new Frame("big", RawPicture(Kash)) }, Outline: false),
        }),
    };

    private static IEnumerable<Frame> Walk(string dir, float yaw) =>
        new[] { 0, 1, 2, 3 }.Select(k => new Frame($"{dir}{k}", Body(Sphero), Yaw: yaw, Pitch: 30, Anim: SpheroWalk, Key: k));
}

using static ScriptRoundTrip.ArcadeSprites;

namespace ScriptRoundTrip;

// The shooter's sprites (SHOOTER.SPR): the Esmers' saucers (BODY.HQR 70-78: the flying saucer, the royal saucer, the small saucer) as the
// invaders, and Baldino's ship (the one he and Twinsen crash on Otringal: OTRINGAL.OBL 105, its nose straightened) as the player's.
internal static class ArcadeSpritesShooter
{
    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("SHOOTER.SPR", "SHOOT", new[]
        {
            new Group("saucer", 20, 12, new[] { 70, 71, 72, 73 }.Select(b => new Frame($"b{b}", Body(b), Pitch: 15)).ToArray()),
            new Group("royal", 28, 14, new[] { 74, 75, 76, 77 }.Select(b => new Frame($"b{b}", Body(b), Pitch: 15)).ToArray()),
            new Group("small", 16, 10, new[] { new Frame("b78", Body(78), Pitch: 15) }),
            new Group("ship", 24, 24, new[] { 0, 90, 180, 270 }.Select(y => new Frame($"y{y}", Obl("OTRINGAL.OBL", 105), Yaw: y, Pitch: 90)).ToArray()),
        }),
    };
}

using System.Numerics;
using static LBAAssembler.Terrain.ArcadeSprites;

namespace LBAAssembler.Terrain;

// The shooter's sprites (SHOOTER.SPR, the game SAUCER SIEGE): the Esmers' saucers as the fleet, Baldino's ship as the player's, LBA2's own
// pickups as the prizes, and Baldino in his space suit for the title.
//
// - The fleet: the flying saucer (BODY.HQR 70-73) in three liveries, each in its four states -- lights off (70) and on (72) for the
//   formation's blinking, the door a quarter open (71: the saucer is about to drop something), feet out (73: diving to land); the drone is
//   the saucer's own gold, the raider and the scout recoloured. The royal saucer (74-77) in the same four states, and the small saucer (78)
//   in silver as the collector (the bonus ship), its dome in two colours to blink.
// - Baldino's ship: the only one in the game is the wreck at the Otringal crash site (OTRINGAL.OBL 105), lying tilted as it fell. Its
//   toolbox (points 334-369) is left out; the rest is the whole ship, symmetric about its own middle, only turned: the frames below look at
//   it along its own axes (ShipView), not the island's. Seen from straight above it reads best at the size of a player's ship -- the grey
//   nose up, the blue hull, the swept wings with their tip lights, the twin tail fins across its back -- and banked a little for the frames
//   of turning; seen from above and behind (its three nozzles towards the viewer) for the title.
// - The prizes: the kash (SPRIRAW 18), the heart (4), the magic flask (5) and the clover leaf (7); the sparkle (21) for the stars.
internal static class ArcadeSpritesShooter
{
    // ---- Baldino's ship, OTRINGAL.OBL 105 ----
    private static readonly int[] Toolbox = Enumerable.Range(334, 36).ToArray();
    // The ship's own axes in the island's coordinates. Right: across the wing tips (the red light at one, the green at the other) -- the
    // model is mirror-symmetric about the plane this is the normal of. Front: the line its three rocket nozzles fire along, reversed (the
    // grey nose cone is that way). Up: square to both, out of the canopy's side. (Measured from the model's points: the second axis of
    // their spread, the nozzle rings' axes.)
    private static readonly Vector3 ShipRight = new(-0.8532f, 0.264f, -0.4499f), ShipUp = new(0.3717f, 0.9128f, -0.1692f), ShipFront = new(0.366f, -0.3116f, -0.8769f);

    // The frame's turn, pitch and roll (ArcadeSprites' order: about the up axis, then towards the viewer, then on the screen) that show the
    // ship with its nose up the screen: from straight above at tilt 0, from further behind as tilt grows, and banked (its right wing coming
    // towards the viewer) by bank degrees.
    private static (float Yaw, float Pitch, float Roll) ShipView(float tilt, float bank)
    {
        float a = tilt * MathF.PI / 180, b = bank * MathF.PI / 180;
        // where its right, up and front go on the screen (x right, y up, z towards the viewer)
        Vector3[] to =
        {
            new(-MathF.Cos(b), MathF.Sin(a) * MathF.Sin(b), MathF.Cos(a) * MathF.Sin(b)),
            new(MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a) * MathF.Cos(b)),
            new(0, MathF.Cos(a), -MathF.Sin(a)),
        };
        Vector3[] from = { ShipRight, ShipUp, ShipFront };
        static float At(Vector3 v, int i) => i == 0 ? v.X : i == 1 ? v.Y : v.Z;
        float M(int i, int j) => Enumerable.Range(0, 3).Sum(k => At(to[k], i) * At(from[k], j));
        // (M = roll * pitch * yaw; its bottom row and middle column give the three back)
        var pitch = MathF.Asin(Math.Clamp(M(2, 1), -1, 1)); var yaw = MathF.Atan2(-M(2, 0), M(2, 2)); var roll = MathF.Atan2(-M(0, 1), M(1, 1));
        return (yaw * 180 / MathF.PI, pitch * 180 / MathF.PI, roll * 180 / MathF.PI);
    }

    // (the wings' and fins' white is the grey ramp's 55, and the light climbing nine steps from it runs into the red ramp; the nozzles'
    // rings, 183, into the blue: both kept at their own ramp's top)
    private static int ShipColours(int i) => i == 64 ? 63 : i is >= 192 and <= 194 ? 191 : i;

    private static Frame Ship(string name, float tilt, float bank)
    {
        var (y, p, r) = ShipView(tilt, bank);
        return new Frame(name, Obl("OTRINGAL.OBL", 105), Yaw: y, Pitch: p, Roll: r, Recolour: ShipColours, Hide: Toolbox);
    }

    // ---- the saucers: a livery's four states ----
    private static Frame[] Saucer(int off, int door, int lit, int feet, Func<int, int>? livery = null) => new[]
    {
        new Frame("off", Body(off), Pitch: 25, Recolour: livery), new Frame("lit", Body(lit), Pitch: 25, Recolour: livery),
        new Frame("door", Body(door), Pitch: 25, Recolour: livery), new Frame("feet", Body(feet), Pitch: 25, Recolour: livery),
    };

    public static IEnumerable<Sheet> Sheets => new[]
    {
        new Sheet("SHOOTER.SPR", "SHOOT", new[]
        {
            new Group("ship", 24, 26, new[] { Ship("c", 0, 0), Ship("l", 0, -25), Ship("r", 0, 25) }),
            new Group("icon", 12, 13, new[] { Ship("c", 0, 0) }),
            new Group("hero", 56, 56, new[] { Ship("a", 50, 0) }),
            // (the palette's ramps: 3 grey, 4 red, 5 salmon, 6 gold, 8 green, 10 cyan, 12 blue)
            new Group("drone", 22, 14, Saucer(70, 71, 72, 73)),
            new Group("raider", 22, 14, Saucer(70, 71, 72, 73, Ramp((6, 8), (12, 6)))),
            new Group("scout", 22, 14, Saucer(70, 71, 72, 73, Ramp((6, 10), (12, 5), (4, 3)))),
            new Group("royal", 30, 17, Saucer(75, 74, 76, 77)),
            new Group("collector", 18, 11, new[] { new Frame("a", Body(78), Pitch: 25, Recolour: Ramp((6, 3), (12, 4))), new Frame("b", Body(78), Pitch: 25, Recolour: Ramp((6, 3), (12, 6))) }),
            new Group("item", 11, 11, new[] { new Frame("kash", RawPicture(18)), new Frame("heart", RawPicture(4)), new Frame("flask", RawPicture(5)), new Frame("clover", RawPicture(7)) }),
            new Group("spark", 9, 9, new[] { new Frame("a", RawPicture(21)) }, Outline: false),
            new Group("baldino", 32, 40, new[] { new Frame("a", Body(92), Yaw: 20) }),
        }),
    };
}

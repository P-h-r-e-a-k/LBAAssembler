using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The museum security room's mop and bucket (the user, 2026-11-17: "Let's take out some panes of glass in the door in the museum, let's add a
// broom ... The user needs to throw their magic ball through the missing glass in the door, to hit the broom, the broom then falls in a short
// cut scene and activates the red button which causes the door to open"; 2026-11-19: "Let's replace the broom with a mop and bucket, and
// position the mop and bucket in the middle of the room between the door and the button to make it more obvious. Where it currently is the ball
// doesn't actually reach it unless Twinsen has the suit"): a mop standing in a bucket out on the floor, on the line from the room's door to the
// desk's red button. Hit, the two tip over together about the bucket's foot on the button's side until the handle's end lies on the button.
// An actor turns only about the upright, so the fall is five bodies, the pair at each tilt, swapped one after another (RaceTrackStory.Chapters,
// MuseumMop): each with its origin at the bucket's foot (its middle, on the floor). MopButton is the button's place less that foot's (scene 15):
// as far from the button as a mop's length lets the handle still reach it.
internal static partial class CitadelProps
{
    public const int MopUp = 166;
    public static readonly int[] MopFrames = { 166, 167, 168, 169, 170 };
    // (how far through its fall each body is: slow off the upright, quick at the end)
    private static readonly float[] MopTilt = { 0f, 0.25f, 0.5f, 0.78f, 1f };
    public static readonly Vector3 MopButton = new(-1460, 784, -523);
    private const float BucketLow = 190, BucketTop = 235, BucketHigh = 330, WaterAt = 230, MopFoot = 60, MopLean = 8;
    // (greys in the middle of their ramp, lit only a little: the light runs a colour up and down its ramp, and past either end into the
    // reds either side)
    private const int BucketSide = 3 * 16 + 7, BucketInside = 3 * 16 + 5, BucketRim = 3 * 16 + 10, Water = 3 * 16 + 4, MopStrand = 3 * 16 + 11, MopHandle = 1 * 16 + 7;
    private const float BucketLight = 0.45f, StrandLight = 0.3f, HandleLight = 0.8f;

    // the standing pair's box (x, y, z min, then max): round it and the floor before it, towards the room's door -- the side away from the
    // button (see BuildMop)
    private static short[]? MopBox(int generic) => generic == MopUp ? new short[] { -450, 0, -450, 1300, 1600, 750 } : null;

    // The fall's frames on an entity of their own (the props' generics are all but used up): MopFallFrames bodies, standing to on the
    // button, a tenth of a second each, tipping as a stick falls -- slow off the upright, quicker and quicker onto the button (the user,
    // 2026-12-21, from a friend's play: "The small cut scene of the mop falling to activate the button in the museum isn't very smooth, we
    // should add in more frames to improve this"; it was MopFrames, five). The standing one's box MopUp's.
    public const int MopFallFrames = 10;
    private const string MopWhat = "the museum's mop falling";
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> MopOwn => Enumerable.Range(0, MopFallFrames).Select(k =>
        (k + 1, $"the museum's mop and bucket, its fall {k} of {MopFallFrames - 1}", (Func<byte[], Body>)(h => BuildMopAt(h, MopFallTilt(k), k == 0 ? 0 : -1)), k == 0 ? MopBox(MopUp) : null));
    public static int MopEntity(string gameDirectory) => InstallOwn(gameDirectory, MopWhat, MopOwn).Entity;
    private static float MopFallTilt(int k) => (float)(k * k) / ((MopFallFrames - 1) * (MopFallFrames - 1));

    public static Body BuildMop(byte[] header, int frame) => BuildMopAt(header, MopTilt[frame], frame);
    // (`frame`: the props' five's, kept in their old extents; -1 the fall's own entity's, in their own)
    private static Body BuildMopAt(byte[] header, float tilt, int frame)
    {
        var m = new CarMesh("a mop in a bucket", new[] { -1 });
        // the plane of the fall: `u` along the floor towards the button, the tip about the bucket's foot on that side (`edge`)
        var u = Vector3.Normalize(new Vector3(MopButton.X, 0, MopButton.Z));
        var edge = u * BucketLow;
        var axis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, u));
        // the handle: from the mop's head on the bucket's floor, leaning a little towards the button, as long as takes its end -- turned
        // about the edge -- onto the button
        var lean = MopLean * MathF.PI / 180;
        var d0 = Vector3.Normalize(u * MathF.Sin(lean) + Vector3.UnitY * MathF.Cos(lean));
        var foot0 = new Vector3(0, MopFoot, 0);
        float b = Vector3.Dot(d0, foot0 - edge), c = (foot0 - edge).LengthSquared() - (MopButton - edge).LengthSquared();
        var length = -b + MathF.Sqrt(b * b - c);
        var top0 = foot0 + d0 * length;
        float Angle(Vector3 v) => MathF.Atan2(v.Y, Vector3.Dot(v, u));
        var fall = Angle(top0 - edge) - Angle(MopButton - edge);
        var turn = Quaternion.CreateFromAxisAngle(axis, fall * tilt);
        Vector3 At(Vector3 v) => edge + Vector3.Transform(v - edge, turn);
        // (the pair is built standing -- the quality sweep, 2026-12-09: turned and lit round, where it was two rings of ten and a cone --
        // and then tipped as far as this body's part of the fall, all of it at once)
        Finish side = new(BucketSide, BucketLight), inside = new(BucketInside, BucketLight), rim = new(BucketRim, BucketLight), water = new(Water, BucketLight),
            wire = new(BucketInside - 2, 0.6f), wood = new(MopHandle, HandleLight);
        // the bucket: a galvanised pail turned in one -- its floor, its tapered side with a hoop pressed round it, the rolled rim, down
        // inside it to the water and across the water
        float R(float y) => BucketLow + (BucketTop - BucketLow) * y / BucketHigh;
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[]
        {
            (0f, 0f), (BucketLow, 0f), (BucketLow, 0f), (R(190), 190f), (R(198) + 7, 198f), (R(206), 206f), (BucketTop, BucketHigh),
            (BucketTop + 12, BucketHigh + 8), (BucketTop + 12, BucketHigh + 20), (BucketTop - 2, BucketHigh + 24), (BucketTop - 6, BucketHigh),
            (R(WaterAt) - 6, WaterAt), (R(WaterAt) - 6, WaterAt), (0f, WaterAt),
        }, 10, k => k < 6 ? side : k < 9 ? rim : k < 12 ? inside : water);
        // (its bail: a wire from ear to ear lying down outside it, on the side away from the button, a wooden grip at its middle)
        {
            var away = Vector3.Normalize(-u * MathF.Cos(0.35f) - Vector3.UnitY * MathF.Sin(0.35f));
            var ear = Vector3.Normalize(Vector3.Cross(u, Vector3.UnitY));
            var hub = new Vector3(0, BucketHigh + 12, 0);
            float reach = BucketTop + 16;
            var arc = Enumerable.Range(0, 9).Select(k => { var t = MathF.PI * k / 8; return hub + ear * (reach * MathF.Cos(t)) + away * (reach * MathF.Sin(t)); }).ToArray();
            Tube(m, arc, 7, wire, 4);
            Tube(m, new[] { arc[4] - ear * 62, arc[4] + ear * 62 }, 17, wood, 5);
            foreach (var s in new[] { 1, -1 }) HotelKit.Orb(m, hub + ear * (s * (BucketTop + 12)), 17, rim, 5, 3);
        }
        // the mop: its strands a skirt from the head out to the water -- twelve round it, every other one drawn in and darker: strands,
        // not a cone --, the head's clamp over them, the handle with its rounded end
        {
            var a1 = Vector3.Normalize(Vector3.Cross(d0, Vector3.UnitZ));
            var a2 = Vector3.Cross(d0, a1);
            var strandsTop = foot0 + d0 * (BucketHigh + 90);
            var strandsLow = foot0 + d0 * (WaterAt - MopFoot);
            const int Strands = 12;
            (float T, float R)[] down = { (0f, 40f), (0.3f, 92f), (0.68f, 150f), (1f, 172f) };
            m.Light = StrandLight;
            var rings = down.Select(p => Enumerable.Range(0, Strands).Select(j =>
            {
                var a = j * MathF.Tau / Strands;
                var r = p.R * (j % 2 == 0 || p.T == 0 ? 1f : 0.8f);
                return m.P(0, Vector3.Lerp(strandsTop, strandsLow, p.T) + (a1 * MathF.Cos(a) + a2 * MathF.Sin(a)) * r);
            }).ToArray()).ToArray();
            for (var k = 0; k + 1 < rings.Length; k++)
                for (var j = 0; j < Strands; j++)
                    m.Out(new[] { rings[k][j], rings[k][(j + 1) % Strands], rings[k + 1][(j + 1) % Strands], rings[k + 1][j] }, j % 2 == 0 ? MopStrand : MopStrand - 2, (strandsTop + strandsLow) / 2);
            TurnedAlong(m, strandsTop - d0 * 34, d0, new[] { (46f, 0f), (50f, 22f), (40f, 52f), (22f, 70f) }, 8, _ => new Finish(BucketSide, 0.6f));
            Tube(m, new[] { strandsTop + d0 * 30, top0 }, 18, wood, 6);
        }
        m.MoveFrom(0, At);
        // (each tipping body in its old extent: the engine makes its box from it)
        if (frame > 0)
        {
            var (x0, x1, y0, y1, z0, z1) = new[] { (-594, 172, -1, 1522, -277, 212), (-948, 141, 0, 1366, -355, 179), (-1277, 83, 0, 1086, -473, 165), (-1473, 25, 0, 801, -543, 149) }[frame - 1];
            FitInto(m, x: (x0, x1), y: (y0, y1), z: (z0, z1));
        }
        // (standing: two points no face uses, at the corners of a box round it and the floor before it, towards the room's door -- its box,
        // what a magic ball hits. Down, its own box)
        if (frame == 0)
        {
            m.P(0, new Vector3(-450, 0, -450));
            m.P(0, new Vector3(1300, 1600, 750));
        }
        return m.ToBody(header);
    }
}

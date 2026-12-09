using System.Buffers.Binary;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Temple;

// The Desert's balloons (TempleHalloween: the ghost power-up's own there -- the user, 2026-10-31: "coloured balloons like the ones from
// in the game that then fly off and distract other cars"; 2026-11-01: "release a separate balloon for each car and randomise the
// colour"), modelled (2026-12-09, the quality sweep: eight-sided lanterns of six bands, every polygon unlit and painted by the way it
// faced, a bar for a string). A balloon is round: a teardrop turned in nine or twelve sides and eight bands whose points are shared, so
// it is lit smoothly round and up as rubber is; a glint high on its side; its neck drawn in to a knot with a little skirt under it; its
// string a thin strand hanging in a slight curve to the hand. The bunch's five and the single ones are where and as big as they were.
internal static class TempleBalloons
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // the rubbers (each a ramp of the palettes: its shade in the dark, how much of the light it takes), the string
    public static readonly int[] Rubbers = { 4 * 16, 8 * 16, 6 * 16, 5 * 16, 12 * 16 };   // red, green, yellow, orange, blue
    private static Finish Rubber(int ramp) => new(ramp + 5, 0.9f);
    private static Finish RubberLow(int ramp) => new(ramp + 4, 0.8f);
    private static Finish Glint(int ramp) => new(ramp + 12, 0.3f);
    private static Finish Knot(int ramp) => new(ramp + 3, 0.7f);
    private static readonly Finish String = new(3 * 16 + 9, 0.5f);

    // a balloon's outline from its neck up: (radius, height) for one of radius 1 at its widest and height 1 from neck to crown
    private static readonly (float R, float Y)[] Outline =
    {
        (0.045f, 0), (0.25f, 0.045f), (0.58f, 0.16f), (0.86f, 0.33f), (1f, 0.52f), (0.95f, 0.7f), (0.76f, 0.85f), (0.45f, 0.95f), (0, 1),
    };

    // One balloon: its neck at `neck`, `tall` from neck to crown, `wide` its radius at its widest, `sides` round; its string to `hand`,
    // hanging a little towards `sag`
    private static void Balloon(CarMesh m, Vector3 neck, float tall, float wide, int sides, int ramp, Vector3 hand, float phase)
    {
        var profile = Outline.Select(o => (o.R * wide, o.Y * tall)).ToArray();
        HotelKit.Lathe(m, neck, Y, X, Z, profile, sides, k => k < 2 ? RubberLow(ramp) : Rubber(ramp), phase);
        // the glint: a patch of the rubber's light just off its skin, over the middle of one of its facets high on the side the light is
        const int Band = 5;
        var side = (int)MathF.Round(0.7f * sides / MathF.Tau - 0.5f - phase);
        Vector3 Skin(int band, int j) { var a = (j + phase) * MathF.Tau / sides; return neck + new Vector3(MathF.Cos(a) * profile[band].Item1, profile[band].Item2, MathF.Sin(a) * profile[band].Item1); }
        Vector3[] facet = { Skin(Band, side), Skin(Band, side + 1), Skin(Band + 1, side + 1), Skin(Band + 1, side) };
        var middle = (facet[0] + facet[1] + facet[2] + facet[3]) / 4;
        var outward = Vector3.Normalize(Vector3.Cross(facet[1] - facet[0], facet[3] - facet[0]));
        if (Vector3.Dot(outward, middle - (neck + Y * tall * 0.55f)) < 0) outward = -outward;
        HotelKit.Face(m, Glint(ramp), outward, facet.Select(c => middle + (c - middle) * 0.55f + outward * wide * 0.02f).ToArray());
        // the knot under the neck: the rubber's rolled lip, a little skirt
        HotelKit.Lathe(m, neck - Y * tall * 0.055f, Y, X, Z, new[] { (wide * 0.1f, 0f), (wide * 0.035f, tall * 0.03f), (wide * 0.075f, tall * 0.045f), (wide * 0.04f, tall * 0.06f) }, 5, _ => Knot(ramp));
        // the string
        var top = neck - Y * tall * 0.04f;
        var mid = (top + hand) / 2 + new Vector3((top.Z - hand.Z) * 0.06f, 0, (hand.X - top.X) * 0.06f) - Y * 20;
        ModelKit.Tube(m, new[] { hand, mid, top }, MathF.Max(5, wide * 0.022f), 3, String, false, false);
    }

    // The bunch: five on strings, tied where the ghost's foot is, as tall as the ghost
    public static CarMesh Bunch()
    {
        var m = new CarMesh("the Desert's balloons", new[] { -1 });
        var bunch = new (Vector3 At, int Rubber)[]
        {
            (new Vector3(-300, 1000, 110), 0), (new Vector3(290, 1080, -130), 1), (new Vector3(10, 1420, 20), 2), (new Vector3(-50, 880, -300), 3), (new Vector3(150, 860, 310), 4),
        };
        var k = 0;
        foreach (var (at, rubber) in bunch)
            Balloon(m, at - Y * 260, 540, 210, 9, Rubbers[rubber], Vector3.Zero, 0.2f * k++);
        return m;
    }

    // One balloon on its string, for the car it flies to: as tall as the bunch, its string's end where the ghost's foot is
    public static CarMesh One(int rubber)
    {
        var m = new CarMesh("a balloon of the Desert's", new[] { -1 });
        Balloon(m, new Vector3(0, 1150 - 480, 0), 1000, 390, 12, Rubbers[rubber], Vector3.Zero, 0);
        return m;
    }

    // a body that moves (the racers' header), and one that stands (an item box's icon); both drawn close to the camera, as the Halloween
    // models are (TempleHalloween.Model)
    public static byte[] Moving(CarMesh m, byte[] header) => Close(m.ToBody(header).Write());
    public static byte[] Fixed(CarMesh m)
    {
        // (the header's first byte: the body format's version, 0x10 as every retail body has it)
        var header = new byte[96];
        header[0] = 0x10;
        var body = m.ToBody(header);
        body.Static = true;
        return Close(body.Write());
    }
    private static byte[] Close(byte[] bytes)
    {
        BinaryPrimitives.WriteInt32LittleEndian(bytes, BinaryPrimitives.ReadInt32LittleEndian(bytes) | Palace.BrickBuilding.CloseFlag);
        return bytes;
    }
}

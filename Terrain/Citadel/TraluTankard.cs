using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The Tralu's big tankard, modelled (2026-12-09, the quality sweep: it was 114 unlit polygons, a drum with a bent bar on its side): a
// cooper's tankard as big as it was (360 across its staves, 380 over its hoops, 558 to the top of its foam, its handle out to 310 on +x).
// Twelve staves, each a flat board with corners of its own so each catches its own shade round the tankard, bellied a little at a third
// of its height and drawn in to the brim, one a lighter wood than the next; two iron hoops, rounded, with their rivets' lap; the staves'
// ends at the brim; the beer's head heaped over the brim -- a dome with three lumps on it -- and run down the side the camera sees; a
// handle bent of a round branch, its two ends let into the staves on iron bands' height.
internal static class TraluTankard
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    private static readonly Finish StaveA = new(1 * 16 + 4, 0.9f), StaveB = new(1 * 16 + 5, 0.75f), StaveEnd = new(1 * 16 + 7, 0.6f), Foot = new(1 * 16 + 2, 0.6f),
        Iron = new(3 * 16 + 3, 0.9f), IronLap = new(3 * 16 + 6, 0.7f), Foam = new(2 * 16 + 9, 0.65f), FoamShade = new(2 * 16 + 7, 0.7f), Handle = new(1 * 16 + 3, 0.9f);

    public static Body Build(byte[] header)
    {
        var m = new CarMesh("the Tralu's tankard", new[] { -1 });
        const int Sides = 12;
        // the staves: radius at each height (to the staves' corners)
        (float R, float Y)[] staves = { (174, 0), (184, 150), (180, 300), (164, 450) };
        Vector3 At(int j, float r, float y) { var a = j * MathF.Tau / Sides; return new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); }
        for (var j = 0; j < Sides; j++)
        {
            var f = j % 2 == 0 ? StaveA : StaveB;
            var mid = (j + 0.5f) * MathF.Tau / Sides;
            var radial = new Vector3(MathF.Cos(mid), 0, MathF.Sin(mid));
            for (var k = 0; k + 1 < staves.Length; k++)
            {
                var (r0, y0) = staves[k];
                var (r1, y1) = staves[k + 1];
                HotelKit.Face(m, f, radial * (y1 - y0) - Y * (r1 - r0), At(j, r0, y0), At(j + 1, r0, y0), At(j + 1, r1, y1), At(j, r1, y1));
            }
            // the stave's end at the brim, the wood's end grain; its thickness in to the beer
            HotelKit.Face(m, StaveEnd, Y, At(j, 164, 450), At(j + 1, 164, 450), At(j + 1, 146, 450), At(j, 146, 450));
        }
        // the foot under them
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (0f, 0f), (174f, 0f) }, Sides, _ => Foot);
        // the hoops: iron bands, their edges rounded over, standing off the staves; each one's lap, riveted, on the camera's side
        foreach (var (y, r) in new[] { (52f, 178f), (340f, 176f) })
        {
            HotelKit.Lathe(m, new Vector3(0, y, 0), Y, X, Z, new[] { (r - 2, 0f), (r + 10, 5f), (r + 12, 27f), (r + 10 - 2, 49f), (r - 6, 54f) }, Sides, _ => Iron);
            var a = MathF.Tau * 0.1f;
            var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var t = new Vector3(-o.Z, 0, o.X);
            HotelKit.Orb(m, new Vector3(0, y + 27, 0) + o * (r + 12) + t * 16, 7, IronLap, 5, 3);
            HotelKit.Orb(m, new Vector3(0, y + 27, 0) + o * (r + 12) - t * 16, 7, IronLap, 5, 3);
        }
        // the head of foam: out over the brim, heaped up, lumps on it
        HotelKit.Lathe(m, new Vector3(0, 440, 0), Y, X, Z, new[] { (146f, 0f), (170f, 14f), (178f, 34f), (168f, 58f), (136f, 82f), (86f, 100f), (0f, 108f) }, Sides,
            k => k < 2 ? FoamShade : Foam, 0.5f);
        HotelKit.Orb(m, new Vector3(64, 520, 40), 52, Foam, 7, 4, 0.7f);
        HotelKit.Orb(m, new Vector3(-58, 512, -30), 46, Foam, 7, 4, 0.7f);
        HotelKit.Orb(m, new Vector3(-10, 506, 84), 40, Foam, 7, 4, 0.7f);
        // (and a run of it down the side, over the top hoop)
        ModelKit.Tube(m, new[] { new Vector3(96, 462, 146), new Vector3(100, 420, 152), new Vector3(101, 372, 154), new Vector3(100, 326, 158), new Vector3(96, 300, 152) },
            i => i switch { 0 => 26, 1 => 20, 2 => 16, 3 => 21, _ => 9 }, 6, _ => Foam, false, true);
        // the handle: a bent branch, thicker at the hand
        ModelKit.Tube(m, new[] { new Vector3(150, 392, 0), new Vector3(222, 404, 0), new Vector3(272, 372, 0), new Vector3(286, 300, 0), new Vector3(284, 214, 0),
                new Vector3(262, 140, 0), new Vector3(214, 104, 0), new Vector3(156, 96, 0) },
            i => i is 0 or 7 ? 22 : i is 3 or 4 ? 24 : 23, 7, _ => Handle, false, false);
        if (m.Count > 550) m.Limit = 1100;
        var body = m.ToBody(header);
        body.Static = true;
        return body;
    }
}

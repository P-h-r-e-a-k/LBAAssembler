using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The boom barrier across the mouth of a spur shut while racing (the Francos' island's side road off the track's U-bend, down to the island's
// ground; the ways to the Elevator Platform's lift, up on the platform and at the Wannies' -- each as wide as its own road): shut
// across the road while a race is on, open -- its boom straight up -- otherwise. The race engine draws it as a plain body where the spur
// leaves the track, turned to the spur's heading, so there are two bodies: Build(true) and Build(false).
//
// Its frame: the origin the middle of the spur's road on its deck (y 0 the deck's top), x across the road (the Francos' deck 7 cells between
// its rails: -1792..1792), z along it; the same seen from either way along the road. A post on a plinth just inside the road's edge (x -1650),
// a housing on its top with the boom's axle through it (its caps on both faces), the boom pivoting there, 950 up: an eight-sided tube in
// red and white bands, each band its own rings (the bands' edges sharp, each with its own share of the light). On the far side a rest post
// with a fork for the boom's tip. Shut, a no-entry disc (red, a white bar) hangs from the boom's middle on two straps; open it is left off.
//
// Colours: the island's palette (RESS 35). Red 70 at half the light stays in the reds' bright end (to 74); white 59 at 0.4 ends at 62; the
// greys and the housing's gold end under their ramps' tops too (colour % 16 + light * 9.4 <= 15).
internal static class RaceTrackSpurGate
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // how far inside the deck's edge the posts stand (their middles), how high the boom turns and its radius, a band's length
    private const float Inset = 142, PivotY = 950, BoomR = 55, Band = 300;
    // the widest deck there is, 7 cells between its rails
    public const int FullHalf = 1792;
    private static readonly Finish Red = new(4 * 16 + 6, 0.5f), White = new(3 * 16 + 11, 0.4f), RedRim = new(4 * 16 + 4, 0.5f);
    private static readonly Finish Steel = new(3 * 16 + 3, 0.8f), SteelDark = new(3 * 16 + 2, 0.7f), Axle = new(3 * 16 + 5, 0.8f), Housing = new(6 * 16 + 4, 0.6f), HousingTop = new(6 * 16 + 5, 0.6f);

    public static Body Build(bool shut, int half = FullHalf)
    {
        // where the post stands, where the rest post stands, the boom's tip (shut); its bands, an odd number: red first and last
        float PostX = Inset - half, RestX = half - Inset, TipX = RestX + 50;
        var Bands = (int)MathF.Round((TipX - PostX) / Band / 2 - 0.5f) * 2 + 1;
        var m = new CarMesh(shut ? "the spur's barrier, shut" : "the spur's barrier, open", new[] { -1 }) { Limit = 1100 };   // (over the classic 550 points: the racing engine's own limit)
        var pivot = new Vector3(PostX, PivotY, 0);

        // the post: a plinth, a chamfered column, the housing on its top
        HotelKit.BevelBox(m, new Vector3(PostX, 35, 0), new Vector3(300, 70, 300), 22, SteelDark, Steel);
        ModelKit.Beam(m, new Vector3(PostX, 70, 0), new Vector3(PostX, 770, 0), X, 140, 140, 32, Steel);
        HotelKit.BevelBox(m, new Vector3(PostX, 925, 0), new Vector3(300, 350, 250), 34, Housing, HousingTop);
        HotelKit.Face(m, Housing, -Y, new Vector3(PostX - 150, 750, -125), new Vector3(PostX + 150, 750, -125), new Vector3(PostX + 150, 750, 125), new Vector3(PostX - 150, 750, 125));
        // (the axle's caps, one on each face)
        foreach (var side in new[] { 1f, -1f })
            HotelKit.Lathe(m, pivot + Z * (side * 125), Z * side, X * side, Y, new[] { (100f, 0f), (100f, 22f), (72f, 40f), (0f, 48f) }, 8, _ => Axle);

        // the rest post: a turned foot, a slimmer column, a fork -- a bar across and two round prongs the boom's tip lies between
        HotelKit.Turned(m, new Vector3(RestX, 0, 0), new[] { (95f, 0f), (95f, 30f), (60f, 56f) }, 8, SteelDark);
        var forkY = PivotY - BoomR - 30;
        ModelKit.Beam(m, new Vector3(RestX, 50, 0), new Vector3(RestX, forkY - 20, 0), X, 90, 90, 22, Steel);
        ModelKit.Beam(m, new Vector3(RestX, forkY, -135), new Vector3(RestX, forkY, 135), Y, 44, 100, 12, SteelDark);
        foreach (var side in new[] { 1f, -1f })
            HotelKit.Rod(m, new Vector3(RestX, forkY, side * 105), new Vector3(RestX, PivotY + BoomR + 40, side * 105), 26, Steel);

        // the boom, built shut: its bands from the axle to the tip, red first and last, tapering a little; a domed end
        var boomFrom = m.Count;
        var length = TipX - PostX;
        float R(float t) => BoomR - 10 * t;
        for (var k = 0; k < Bands; k++)
        {
            float t0 = (float)k / Bands, t1 = (float)(k + 1) / Bands;
            var f = k % 2 == 0 ? Red : White;
            ModelKit.Tube(m, new[] { pivot + X * (length * t0), pivot + X * (length * t1) }, i => R(i == 0 ? t0 : t1), 8, _ => f, capA: false, capB: k == Bands - 1, first: Y,
                across: i => { var r = R(i == 0 ? t0 : t1); return (r, r); });
        }
        if (shut)
        {
            // the no-entry disc under the boom's middle: a sixteen-sided plate bevelled on both faces, its white bar through it, two straps
            const float DiscR = 230, DiscHalf = 20;
            var discAt = new Vector3((PostX + 150 + TipX) / 2, PivotY - BoomR - 36 - DiscR, 0);
            var outline = Enumerable.Range(0, 16).Select(k => { var a = (k + 0.5f) * MathF.Tau / 16; return new Vector2(MathF.Cos(a), MathF.Sin(a)) * DiscR; }).ToArray();
            ModelKit.Plate(m, outline, discAt, X, Y, -DiscHalf, DiscHalf, 12, Red, RedRim, smooth: true, back: true, backBevel: true, backFace: Red);
            HotelKit.HardBox(m, discAt, new Vector3(310, 84, 2 * DiscHalf + 16), White, White, bottom: true);
            foreach (var side in new[] { 1f, -1f })
                HotelKit.Rod(m, discAt + new Vector3(side * 95, DiscR - 30, 0), discAt + new Vector3(side * 95, DiscR + 44, 0), 15, SteelDark, 5);
        }
        else
            // open: the boom turned a quarter about its axle, its tip straight up (a turn: every face faces as it was made)
            m.MoveFrom(boomFrom, p => new Vector3(pivot.X - (p.Y - pivot.Y), pivot.Y + (p.X - pivot.X), p.Z));

        var body = m.ToBody(new byte[96]);
        body.Static = true;
        return body;
    }

    // The two bodies appended to BODY.HQR for a deck this wide (half of it), the boom down (shut) first: their entries (RACEMOD.CPP spur_gate='s
    // last two numbers)
    public static int[] Install(string gameDirectory, int half)
    {
        var path = System.IO.Path.Combine(gameDirectory, "BODY.HQR");
        var index = HqrArchive.CountEntries(path);
        var hqr = System.IO.File.ReadAllBytes(path);
        foreach (var shut in new[] { true, false }) hqr = HqrWriter.AppendEntry(hqr, HqrWriter.StoredEntry(Build(shut, half).Write()));
        System.IO.File.WriteAllBytes(path, hqr);
        return new[] { index, index + 1 };
    }
}

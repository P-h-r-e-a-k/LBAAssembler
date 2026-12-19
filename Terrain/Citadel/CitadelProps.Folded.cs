using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Clothes folded on the chair by Twinsen's bed (the user, 2026-11-17: "Let's have his racing suit folded neatly on the chair to the left of the
// bed. Using action on the racing suit swaps Twinsen back into it and his pyjamas take their place on the chair"): a neat stack lying on the
// seat, its foot at 0 --
//   - FoldedSuit: the racing suit in the suit's colour (CitadelOveralls.SuitLit), its white stripes and belt showing along the folds;
//   - FoldedPyjamas: the striped light-blue nightgown, the nightcap folded on top with its white pompom.
internal static partial class CitadelProps
{
    public const int FoldedSuit = 187, FoldedPyjamas = 188;
    // (each body drawn this far back from its actor's place, -x and -z: none -- the actor on the seat, in the chair's own cell, so that
    // Twinsen standing in front of the chair is drawn over the clothes (the user, 2026-11-19); the chair's bricks are kept from being
    // redrawn over them by the race file's no_recover=, RaceCarEngineFile. It stood a cell out, 280 and 300, before: drawn over him)
    public const int FoldedShiftX = 0, FoldedShiftZ = 0;
    private static readonly Vector3 Shift = new(-FoldedShiftX, 0, -FoldedShiftZ);

    // Three folds lying one on another, each a little smaller than the one under it and soft-edged (a rounded slab, lit smoothly: cloth,
    // not planks), the edge's colour in a band along each fold's front. `cloth(k)` and `edge(k)` each fold's, from the bottom
    private const float FoldW = 190, FoldD = 150, FoldH = 34;
    private static void FoldedStack(CarMesh m, Func<int, Finish> cloth, Func<int, Finish> edge)
    {
        for (var k = 0; k < 3; k++)
        {
            float w = FoldW - k * 14, d = FoldD - k * 10, y = FoldH / 2 + k * FoldH;
            HotelKit.Cushion(m, Shift + new Vector3(0, y, 0), new Vector3(w, FoldH / 2, d), 6f, cloth(k), 12, 4);
            HotelKit.HardBox(m, Shift + new Vector3(0, y, d - 1), new Vector3(2 * w - 60, FoldH - 16, 8), edge(k));
        }
    }
    // (a white with room in the greys' row for the light: CitadelPyjamas.White, 63, lit at 0.85 ran into the next row's reds -- the suit's
    // white stripes and belt, and the nightcap's pompom's band, were red)
    private static readonly Finish FoldWhite = new(55, 0.85f);

    public static Body BuildFoldedSuit(byte[] header)
    {
        var m = new CarMesh("the racing suit, folded", new[] { -1 });
        Finish suit = new(CitadelOveralls.SuitLit, 0.85f);
        FoldedStack(m, _ => suit, _ => FoldWhite);
        // (its belt laid across the top fold, the buckle at its middle; the collar's two points turned back at the front)
        float top = 3 * FoldH, w = FoldW - 28;
        HotelKit.HardBox(m, Shift + new Vector3(0, top + 3, -20), new Vector3(2 * w - 30, 8, 40), FoldWhite);
        HotelKit.BevelBox(m, Shift + new Vector3(0, top + 7, -20), new Vector3(62, 14, 54), 5, BrassF);
        foreach (var s in new[] { 1, -1 })
            HotelKit.Face(m, FoldWhite, Vector3.UnitY, Shift + new Vector3(s * 8, top + 2, 118), Shift + new Vector3(s * 96, top + 2, 118), Shift + new Vector3(s * 30, top + 6, 52));
        FitInto(m, x: (-190, 190), z: (-150, 155));
        return m.ToBody(header);
    }

    public static Body BuildFoldedPyjamas(byte[] header)
    {
        var m = new CarMesh("the pyjamas, folded", new[] { -1 });
        Finish gown = new(CitadelPyjamas.Gown, 0.85f), stripe = new(CitadelPyjamas.Stripe, 0.85f);
        FoldedStack(m, _ => gown, _ => stripe);
        // (the gown's stripes across the top fold)
        float top = 3 * FoldH, w = FoldW - 28, d = FoldD - 20;
        for (var k = 0; k < 5; k++)
        {
            var x = -w * 0.78f + k * w * 0.39f;
            HotelKit.Face(m, stripe, Vector3.UnitY, Shift + new Vector3(x - 9, top + 1, -d * 0.8f), Shift + new Vector3(x + 9, top + 1, -d * 0.8f),
                Shift + new Vector3(x + 9, top + 1, d * 0.8f), Shift + new Vector3(x - 9, top + 1, d * 0.8f));
        }
        // (the nightcap on top: a long soft cone lying along the stack, drooping to its tip, a band round its brim, its pompom off the end)
        var cap = new[] { new Vector3(-118, top + 44, -8), new Vector3(-40, top + 37, 0), new Vector3(58, top + 25, 14), new Vector3(140, top + 13, 30) };
        Tube(m, cap.Select(v => Shift + v).ToArray(), 44, gown, 7, radius: i => new[] { 44f, 36f, 22f, 9f }[i]);
        Tube(m, new[] { Shift + new Vector3(-134, top + 46, -10), Shift + new Vector3(-108, top + 44, -7) }, 49, stripe, 7);
        HotelKit.Orb(m, Shift + new Vector3(170, top + 26, 35), 28, FoldWhite, 6, 4);
        FitInto(m, x: (-190, 190), z: (-150, 155));
        return m.ToBody(header);
    }

    // FoldedHotelPyjamas: the Imperial Hotel's complimentary pair (CitadelPyjamas.Hotel -- the user, 2026-12-19, "complimentary pyjamas ...
    // similar to Twinsen's blue ones, but perhaps in white and more traditional"), laid out on a chair in each room: the white nightgown
    // folded, the navy band along each fold's front, the white nightcap on top with its navy brim and a gilt tassel. On the hotel's own
    // entity (HotelProps), as the folded racing suit that takes its place while he wears it
    public static Body BuildFoldedHotelPyjamas(byte[] header)
    {
        var m = new CarMesh("the hotel's pyjamas, folded", new[] { -1 });
        // (the gilt low in the golds' ramp, for the light: HotelProps' brass)
        Finish gown = new(CitadelPyjamas.HotelWhite, 0.85f), band = new(CitadelPyjamas.HotelNavy, 0.85f), gilt = new(6 * 16 + 4, 0.85f);
        FoldedStack(m, _ => gown, _ => band);
        float top = 3 * FoldH;
        var cap = new[] { new Vector3(-118, top + 44, -8), new Vector3(-40, top + 37, 0), new Vector3(58, top + 25, 14), new Vector3(140, top + 13, 30) };
        Tube(m, cap.Select(v => Shift + v).ToArray(), 44, gown, 7, radius: i => new[] { 44f, 36f, 22f, 9f }[i]);
        Tube(m, new[] { Shift + new Vector3(-134, top + 46, -10), Shift + new Vector3(-108, top + 44, -7) }, 49, band, 7);
        HotelKit.Orb(m, Shift + new Vector3(170, top + 26, 35), 26, gilt, 6, 4);
        // (three gilt buttons down the top fold's front)
        foreach (var x in new[] { -60f, 0f, 60f }) HotelKit.Orb(m, Shift + new Vector3(x, top + 2, FoldD - 40), 9, gilt, 5, 2, 0.6f);
        FitInto(m, x: (-190, 190), z: (-150, 155));
        return m.ToBody(header);
    }

    // FoldedCasual: his everyday clothes for the game's first morning (the user, 2026-11-18, "his casual clothes on the chair for him to
    // change into"): the jeans folded twice, the shirt over them, the belt rolled on top -- the everyday body's own colours (BODY.HQR 0:
    // CitadelPyjamas' Shirt 224, Jeans 194, Belt 97)
    public const int FoldedCasual = 200;
    private const int CasualShirt = 224 + 2, CasualJeans = 194, CasualJeansSeam = 176, CasualBelt = 97;
    public static Body BuildFoldedCasual(byte[] header)
    {
        var m = new CarMesh("his everyday clothes, folded", new[] { -1 });
        Finish jeans = new(CasualJeans, 0.85f), seam = new(CasualJeansSeam, 0.85f), shirt = new(CasualShirt, 0.85f), collar = new(CasualShirt + 3, 0.85f), belt = new(CasualBelt, 0.85f);
        FoldedStack(m, k => k < 2 ? jeans : shirt, k => k < 2 ? seam : FoldWhite);
        float top = 3 * FoldH;
        // (the shirt's collar, its two points turned back at the front, a button under them; the belt rolled on top, its buckle outside
        // the roll)
        foreach (var s in new[] { 1, -1 })
            HotelKit.Face(m, collar, Vector3.UnitY, Shift + new Vector3(s * 8, top + 2, 118), Shift + new Vector3(s * 96, top + 2, 118), Shift + new Vector3(s * 30, top + 6, 52));
        HotelKit.Orb(m, Shift + new Vector3(0, top + 3, 96), 7, FoldWhite, 5, 2, 0.6f);
        var roll = Shift + new Vector3(60, top, 0);
        HotelKit.Turned(m, roll, new[] { (48f, 0f), (50f, 13f), (48f, 26f), (48f, 26f), (22f, 26f), (22f, 26f), (22f, 6f) }, 9, belt);
        HotelKit.BevelBox(m, roll + new Vector3(57, 13, 0), new Vector3(16, 26, 34), 4, BrassF);
        FitInto(m, x: (-190, 190), z: (-150, 155));
        return m.ToBody(header);
    }

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> FoldedBodies() =>
        new (int, string, Func<byte[], Body>)[] { (FoldedSuit, "the racing suit, folded", BuildFoldedSuit), (FoldedPyjamas, "the pyjamas, folded", BuildFoldedPyjamas),
            (FoldedCasual, "his everyday clothes, folded", BuildFoldedCasual) };
}

using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain;

// The ninth portrait's cover (RaceTrackStory.Eggs.Palace), modelled (2026-12-09, the quality sweep: seven unlit boxes): the back of a
// framed canvas as it hangs face to the wall -- as thick, as high and as wide as it was. Its frame four bars of old wood, their long
// edges chamfered; the linen sunk in it; the stretcher's cross standing out of the linen, a plate where its bars meet; a wedge in each
// of the stretcher's corners; a wire hung slack between two eyes on the frame's sides; a paper label stuck low on the linen, two lines
// of ink on it. Lit, each face at its own angle, in the browns and creams of the palace's palette (Otringal's), their shades in the dark
// high enough that the side the room sees is seen whichever way the dungeon's light falls.
internal static partial class RaceTrackStory
{
    private static readonly Finish CoverWood = new(1 * 16 + 5, 0.7f), CoverWoodEnd = new(1 * 16 + 3, 0.6f), CoverBar = new(1 * 16 + 3, 0.7f), CoverLinen = new(2 * 16 + 1, 0.5f),
        CoverKey = new(1 * 16 + 7, 0.6f), CoverWire = new(3 * 16 + 5, 0.6f), CoverEye = new(6 * 16 + 5, 0.7f), CoverLabel = new(2 * 16 + 9, 0.5f), CoverInk = new(1 * 16 + 1, 0.3f);

    // (its own frame: x across its thickness -- the room on its -x side -- y up from the floor, z along the wall)
    internal static Body CoverBody()
    {
        var m = new CarMesh("the ninth portrait's cover", new[] { -1 });
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        float t = (float)(CoverThick / 2), w = (float)(PalaceWanted.PictureWide / 2 + CoverOver);
        float y0 = (float)(PalaceWanted.FootOver - CoverOver), y1 = (float)(PalaceWanted.FootOver + PalaceWanted.PictureHigh + CoverOver);
        const float Rim = 90, Bar = 60, Sunk = 14;
        float my = (y0 + y1) / 2, back = -t + Sunk;
        // the frame: foot and head across, the sides between them
        ModelKit.Beam(m, new Vector3(0, y0 + Rim / 2, -w), new Vector3(0, y0 + Rim / 2, w), Y, Rim, 2 * t, 12, CoverWood, CoverWoodEnd);
        ModelKit.Beam(m, new Vector3(0, y1 - Rim / 2, -w), new Vector3(0, y1 - Rim / 2, w), Y, Rim, 2 * t, 12, CoverWood, CoverWoodEnd);
        ModelKit.Beam(m, new Vector3(0, y0 + Rim, -w + Rim / 2), new Vector3(0, y1 - Rim, -w + Rim / 2), Z, Rim, 2 * t, 12, CoverWood, CoverWoodEnd);
        ModelKit.Beam(m, new Vector3(0, y0 + Rim, w - Rim / 2), new Vector3(0, y1 - Rim, w - Rim / 2), Z, Rim, 2 * t, 12, CoverWood, CoverWoodEnd);
        // the linen, sunk in it (and its other side, to the wall)
        HotelKit.Face(m, CoverLinen, -X, new Vector3(back, y0 + Rim, -w + Rim), new Vector3(back, y0 + Rim, w - Rim), new Vector3(back, y1 - Rim, w - Rim), new Vector3(back, y1 - Rim, -w + Rim));
        HotelKit.Face(m, CoverLinen, X, new Vector3(t - 10, y0 + Rim, -w + Rim), new Vector3(t - 10, y0 + Rim, w - Rim), new Vector3(t - 10, y1 - Rim, w - Rim), new Vector3(t - 10, y1 - Rim, -w + Rim));
        // the stretcher's cross, standing out of the linen; a plate where the bars meet
        var barX = back - 9;
        ModelKit.Beam(m, new Vector3(barX, my, -w + Rim), new Vector3(barX, my, w - Rim), Y, Bar, 18, 6, CoverBar);
        ModelKit.Beam(m, new Vector3(barX, y0 + Rim, 0), new Vector3(barX, y1 - Rim, 0), Z, Bar, 18, 6, CoverBar);
        HotelKit.Face(m, CoverKey, -X, new Vector3(barX - 12, my - 48, -48), new Vector3(barX - 12, my - 48, 48), new Vector3(barX - 12, my + 48, 48), new Vector3(barX - 12, my + 48, -48));
        foreach (var (a, b) in new[] { (new Vector3(0, -48, -48), new Vector3(0, -48, 48)), (new Vector3(0, -48, 48), new Vector3(0, 48, 48)), (new Vector3(0, 48, 48), new Vector3(0, 48, -48)), (new Vector3(0, 48, -48), new Vector3(0, -48, -48)) })
        {
            var o = new Vector3(barX - 12, my, 0);
            HotelKit.Face(m, CoverKey, (a + b) / 2 - X * 30, o + a, o + b, o + b * 1.12f + X * 4, o + a * 1.12f + X * 4);
        }
        // a wedge in each corner of the stretcher: a flat triangle of lighter wood on the linen
        foreach (var sy in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                var corner = new Vector3(back - 8, sy < 0 ? y0 + Rim : y1 - Rim, sz * (w - Rim));
                Vector3 p0 = corner, p1 = corner - Y * sy * 130, p2 = corner - Z * sz * 130;
                HotelKit.Face(m, CoverKey, -X, p0, p1, p2);
                HotelKit.Face(m, CoverWoodEnd, -Y * sy - Z * sz - X * 0.3f, p1, p2, p2 + X * 8, p1 + X * 8);
            }
        // the wire: an eye on each side of the frame a quarter of the way down, the wire slack between them
        var wireY = y1 - (y1 - y0) * 0.24f;
        var path = Enumerable.Range(0, 7).Select(k => { var s = k / 6f; return new Vector3(-t - 5, wireY - 110 * MathF.Sin(MathF.PI * s), (-w + Rim / 2) + (2 * w - Rim) * s); }).ToArray();
        ModelKit.Tube(m, path, 5, 3, CoverWire, false, false);
        foreach (var z in new[] { -w + Rim / 2, w - Rim / 2 })
            HotelKit.Lathe(m, new Vector3(-t, wireY, z), -X, Y, Z, new[] { (16f, 0f), (16f, 4f), (9f, 8f), (0f, 10f) }, 6, _ => CoverEye);
        // the label: paper stuck low on the linen, a corner lifting, two lines of ink
        float lz0 = -w + Rim + 110, lz1 = lz0 + 330, ly0 = y0 + Rim + 150, ly1 = ly0 + 210, lx = back - 3;
        HotelKit.Face(m, CoverLabel, -X, new Vector3(lx, ly0, lz0), new Vector3(lx, ly0, lz1), new Vector3(lx, ly1, lz1 - 40), new Vector3(lx, ly1, lz0));
        HotelKit.Face(m, CoverLabel, -X - Y * 0.5f + Z * 0.5f, new Vector3(lx, ly1, lz1 - 40), new Vector3(lx, ly1 - 46, lz1), new Vector3(lx - 16, ly1 - 6, lz1 - 6));
        foreach (var (a, b, len) in new[] { (ly1 - 70, ly1 - 52, 230f), (ly1 - 120, ly1 - 104, 170f) })
            HotelKit.Face(m, CoverInk, -X, new Vector3(lx - 2, a, lz0 + 30), new Vector3(lx - 2, a, lz0 + 30 + len), new Vector3(lx - 2, b, lz0 + 30 + len), new Vector3(lx - 2, b, lz0 + 30));
        var body = m.ToBody(new byte[96]);
        body.Static = true;
        return body;
    }
}

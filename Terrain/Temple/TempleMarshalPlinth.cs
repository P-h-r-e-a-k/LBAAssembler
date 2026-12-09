using System.Buffers.Binary;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Temple;

// The flag marshal's plinth, modelled (2026-12-09, the quality sweep: it was a box with a board on it, ten polygons). A stone pedestal
// as wide and as high as it was (540 across its slab, 220 high, its top at its origin, before the marshal's scale): a foot course with
// a chamfer, a slope in to the die, the die's four faces each a frame round a sunk panel with a brass stud in its middle, a cornice
// sloping out under the slab, the slab's top edge bevelled. Every face has corners of its own, so each catches its own shade. The
// marshal's own code gives it its box and its scale (TempleMarshal.MakePlinth).
internal static class TempleMarshalPlinth
{
    // TempleMarshal's own sizes: the slab half across, the block's bottom
    private const float SlabHalf = 270, Bottom = -220;
    // the colours TempleMarshal gave it (ramps 14 and 3 of the island's palette: brown-grey stone, grey slab), and the flags' tips' brass
    private static readonly Finish Die = new(224 + 3, 0.8f), DieDark = new(224 + 2, 0.7f), Sunk = new(224 + 1, 0.7f), Foot = new(224 + 2, 0.8f),
        Slab = new(48 + 3, 0.8f), SlabTop = new(48 + 4, 0.7f), Cornice = new(48 + 2, 0.8f), Brass = new(96 + 5, 0.9f);

    // The plinth's body as the marshal's code wants it: the game's body's (`retail`) header, one bone, not yet scaled, its box not yet
    // written
    public static byte[] Build(byte[] retail)
    {
        var m = new CarMesh("the flag marshal's plinth", new[] { -1 });
        Vector3 Y = Vector3.UnitY;
        // the four sides: `o` the side's way out, `u` along it
        var sides = new[] { (O: Vector3.UnitX, U: -Vector3.UnitZ), (O: Vector3.UnitZ, U: Vector3.UnitX), (O: -Vector3.UnitX, U: Vector3.UnitZ), (O: -Vector3.UnitZ, U: -Vector3.UnitX) };
        // the mouldings from the ground up: how far out, how high, and the finish of the band over each
        (float Half, float Y, Finish F)[] profile =
        {
            (SlabHalf - 2, Bottom, Foot), (SlabHalf - 2, Bottom + 34, Foot), (SlabHalf - 14, Bottom + 46, DieDark), (232, Bottom + 54, Die),
            // (the die: its faces are made below, framed)
            (225, Bottom + 60, Die), (225, -78, Cornice), (232, -72, Cornice), (254, -56, Slab), (262, -50, Slab), (SlabHalf, -45, Slab), (SlabHalf, -11, SlabTop),
            (SlabHalf - 11, 0, SlabTop),
        };
        const int DieBand = 4;
        foreach (var (o, u) in sides)
        {
            Vector3 At(float half, float y, float along) => o * half + u * along + Y * y;
            for (var k = 0; k + 1 < profile.Length; k++)
            {
                if (k == DieBand) continue;
                var (h0, y0, f) = profile[k];
                var (h1, y1, _) = profile[k + 1];
                HotelKit.Face(m, f, o * (y1 - y0) - Y * (h1 - h0) + o * 0.001f, At(h0, y0, -h0), At(h0, y0, h0), At(h1, y1, h1), At(h1, y1, -h1));
            }
            // the die's face: a frame round a panel sunk into it, the panel's four reveals sloping in, a brass stud in its middle
            float half = profile[DieBand].Half, low = profile[DieBand].Y, high = profile[DieBand + 1].Y;
            const float Frame = 38, Deep = 12, Slope = 10, Stud = 15, Proud = 14;
            float a0 = -half + Frame, a1 = half - Frame, b0 = low + 15, b1 = high - 15;
            HotelKit.Face(m, Die, o, At(half, low, -half), At(half, low, half), At(half, b0, half), At(half, b0, -half));
            HotelKit.Face(m, Die, o, At(half, b1, -half), At(half, b1, half), At(half, high, half), At(half, high, -half));
            HotelKit.Face(m, Die, o, At(half, b0, -half), At(half, b0, a0), At(half, b1, a0), At(half, b1, -half));
            HotelKit.Face(m, Die, o, At(half, b0, a1), At(half, b0, half), At(half, b1, half), At(half, b1, a1));
            float c0 = a0 + Slope, c1 = a1 - Slope, d0 = b0 + Slope, d1 = b1 - Slope, back = half - Deep;
            HotelKit.Face(m, DieDark, o * Slope + Y * Deep, At(half, b0, a0), At(half, b0, a1), At(back, d0, c1), At(back, d0, c0));
            HotelKit.Face(m, Sunk, o * Slope - Y * Deep, At(half, b1, a0), At(half, b1, a1), At(back, d1, c1), At(back, d1, c0));
            HotelKit.Face(m, DieDark, o * Slope + u * Deep, At(half, b0, a0), At(half, b1, a0), At(back, d1, c0), At(back, d0, c0));
            HotelKit.Face(m, Sunk, o * Slope - u * Deep, At(half, b0, a1), At(half, b1, a1), At(back, d1, c1), At(back, d0, c1));
            HotelKit.Face(m, Sunk, o, At(back, d0, c0), At(back, d0, c1), At(back, d1, c1), At(back, d1, c0));
            // (the stud: a low four-sided point, a lozenge)
            var mid = (b0 + b1) / 2;
            var tip = At(back + Proud, mid, 0);
            Vector3[] foot = { At(back, mid - Stud, 0), At(back, mid, Stud * 2), At(back, mid + Stud, 0), At(back, mid, -Stud * 2) };
            for (var k = 0; k < 4; k++)
            {
                var edge = (foot[k] + foot[(k + 1) % 4]) / 2;
                HotelKit.Face(m, Brass, o * Stud + Vector3.Normalize(edge - At(back, mid, 0)) * Proud, foot[k], foot[(k + 1) % 4], tip);
            }
        }
        // the slab's top, where she stands
        var top = profile[^1].Half;
        HotelKit.Face(m, SlabTop, Y, new Vector3(-top, 0, -top), new Vector3(top, 0, -top), new Vector3(top, 0, top), new Vector3(-top, 0, top));
        return m.ToBody(Body.Read(retail, 2).Header).Write();
    }

    // the plinth as TempleMarshal.MakePlinth returns it: its box written (the slab's reach, the block's depth, as it always was), scaled
    public static byte[] Make(byte[] retail, double scale)
    {
        var bytes = Build(retail);
        var box = new[] { -SlabHalf, SlabHalf, Bottom, 0, -SlabHalf, SlabHalf };
        for (var k = 0; k < 6; k++) BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8 + k * 4), (int)Math.Round(box[k]));
        return RaceTrackSmallCars.Scaled(bytes, scale);
    }
}

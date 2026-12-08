namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's floor and rims, painted brick by brick (ArcadeCarpet.PaintBrick: the top by (u, v) 0-48 from its back corner, a side by (along,
// down)). Each floor a 2 by 2 tile of four bricks (the cell's place in it, x & 1 and z & 1), so its pattern doesn't repeat cell by cell. In
// the interiors' palette (RESS.HQR 42): ramp 1 the earth browns, 3 the greys, 6 the straw golds, 14 the warm greys.
internal static partial class FarmRoom
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top;

    // The floor of a cell: the egg-laying house's straw, the grow room's soil, washed concrete elsewhere (the parlour, the aisle, the yard)
    private static (string Kind, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) FloorOf(int x, int z)
    {
        if (HenHouse.Has(x, z)) return ("straw", Straw(x & 1, z & 1));
        if (GrowRoom.Has(x, z)) return ("soil", Soil(x & 1, z & 1));
        return ("concrete", Concrete(x & 1, z & 1));
    }

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // Straw strewn on packed earth: short stalks (cells 2 by 7 pixels, lying one way on half the tile's cells, the other way on the rest)
    // in four golds, the odd gap down to the earth
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Straw(int px, int pz) => (face, u, v) =>
    {
        if (face != Top) return 1 * 16 + 3;
        var across = (px ^ pz) == 0;
        var (a, b) = across ? (u, v) : (v, u);
        var h = Hash((int)(a / 2) + px * 24 + pz * 97, (int)((b + (int)(a / 2) * 3) / 7) + pz * 7);
        return (h % 16) switch
        {
            0 => 1 * 16 + 4,
            1 or 2 => 6 * 16 + 7,
            3 or 4 or 5 => 6 * 16 + 9,
            6 or 7 or 8 or 9 => 6 * 16 + 10,
            10 or 11 or 12 => 6 * 16 + 11,
            _ => 6 * 16 + 12,
        };
    };

    // Washed concrete: grey with a fine speckle, a joint along the slabs' edges (a slab two cells square), a drain's grating along the
    // parlour's pit is the parlour's own
    private static byte ConcreteAt(float u, float v, int px, int pz)
    {
        if ((px == 0 && u < 1.2f) || (pz == 0 && v < 1.2f)) return 3 * 16 + 4;
        if ((px == 0 && u < 2.2f) || (pz == 0 && v < 2.2f)) return 3 * 16 + 6;
        var h = Hash((int)u + px * 48, (int)v + pz * 48);
        return (h % 23) switch { 0 => 3 * 16 + 5, 1 => 3 * 16 + 9, 2 => 14 * 16 + 7, _ => 3 * 16 + 7 };
    }
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Concrete(int px, int pz) => (face, u, v) =>
        face == Top ? ConcreteAt(u, v, px, pz) : (byte)(3 * 16 + 4);
    // (the door's floor: the aisle's)
    private static byte Concrete(ArcadeCarpet.BrickFace face, float u, float v) => face == Top ? ConcreteAt(u, v, 1, 1) : (byte)(3 * 16 + 4);

    // Dark tilled soil: clods in three browns, a pale stone here and there
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Soil(int px, int pz) => (face, u, v) =>
    {
        if (face != Top) return 1 * 16 + 2;
        var h = Hash((int)(u / 3) + px * 16, (int)(v / 3) + pz * 16);
        var fine = Hash((int)u + px * 48, (int)v + pz * 48);
        if (fine % 61 == 0) return 14 * 16 + 7;
        return (h % 5) switch { 0 => 1 * 16 + 2, 1 or 2 => 1 * 16 + 3, 3 => 1 * 16 + 4, _ => 1 * 16 + 5 };
    };

    // The rim along the open sides: the cavern's rock, a low ridge a layer over the floor. `level` 0 its top layer (its top rock lit, its
    // face craggy), 1 and 2 under it (the rock's face darker, the foot near black)
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int level, bool south, bool east) => (face, a, b) =>
    {
        var h = Hash((int)(a / 4) + level * 13 + (south ? 7 : 0), (int)(b / 3) + (east ? 5 : 0));
        if (face == Top) return (h % 4) switch { 0 => 1 * 16 + 6, 1 => 1 * 16 + 7, 2 => 14 * 16 + 5, _ => 1 * 16 + 5 };
        var shade = level == 0 ? 4 : level == 1 ? 3 : 2;
        if (level == 0 && b < 2) return (byte)(1 * 16 + 7);
        return (byte)(1 * 16 + shade - (int)(h % 2));
    };
}

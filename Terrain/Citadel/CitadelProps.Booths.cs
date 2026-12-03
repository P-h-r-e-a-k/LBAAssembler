using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities' private booths (the user, 2026-11-17: "Some smaller booths, perhaps just one side, with curtains drawn that we can't see
// into" + "we should add a small waste paper bin that's overflowing with tissue to each booth"):
//   - BoothDrape: a curtain drawn right across a booth's way in -- deep red velvet in pleats from a brass rail to the floor, 1,536 across
//     (the three cells of a booth's opening); its own +z out of the booth, its width along x (the actor turned to face the corridor)
//   - TissueBin: a small round bin, crumpled tissues heaped over its rim and a couple dropped by it
internal static partial class CitadelProps
{
    public const int TissueBin = 183, BoothDrape = 184;
    public const float DrapeHalf = 768, DrapeHigh = 1900;

    public static Body BuildBoothDrape(byte[] header)
    {
        // (remodelled 2026-12-03, the club's total revisit: the velvet hung in soft pleats -- HotelKit.Drape, its points shared so the folds
        // are lit as cloth -- from a brass pole with ball ends and rings, a swagged valance with a gold fringe over it as the hall's
        // doorways have)
        var m = new CarMesh("a booth's drawn curtain", new[] { -1 });
        HotelKit.Drape(m, new Vector3(-DrapeHalf, DrapeHigh, 0), new Vector3(DrapeHalf, DrapeHigh, 0), DrapeHigh - 6, 12, 90, Vector3.UnitZ, new Finish(65, 0.95f), new[] { 1f, 1f, 1f }, 0, 4);
        HotelKit.Rod(m, new Vector3(-DrapeHalf - 40, DrapeHigh + 30, 32), new Vector3(DrapeHalf + 40, DrapeHigh + 30, 32), 20, ClubBrassF);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, new Vector3(s * (DrapeHalf + 70), DrapeHigh + 30, 32), 36, ClubBrassF, 6, 3);
        for (var k = 0; k <= 12; k += 2) m.Sphere(m.P(0, new Vector3(-DrapeHalf + k * 2 * DrapeHalf / 12, DrapeHigh + 8, 40)), 22, 104);
        ClubValance(m, new Vector3(-DrapeHalf - 40, DrapeHigh + 70, 80), new Vector3(DrapeHalf + 40, DrapeHigh + 70, 80), 240, 3, 60, Vector3.UnitZ);
        return m.ToBody(header);
    }

    public static Body BuildTissueBin(byte[] header)
    {
        // (remodelled 2026-12-03: a turned bin in black lacquer, a brass band and a rolled brass rim, crumpled tissues heaped over it and two
        // dropped beside it -- each tissue a ball pushed in and out, ClubCrumple)
        var m = new CarMesh("a waste paper bin, overflowing", new[] { -1 });
        var lacquer = new Finish(49, 0.8f);
        (float, float)[] bin = { (0, 0), (112, 0), (120, 10), (132, 120), (138, 150), (146, 262), (158, 274), (160, 292), (150, 302), (0, 302) };
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, bin, 10, k => k is 3 or 5 or 6 or 7 ? ClubBrassF : k == 8 ? new Finish(48, 0.3f) : lacquer);
        var tissue = new Finish(42, 0.5f);
        (float X, float Y, float Z, float R)[] heap =
        {
            (0, 330, 0, 78), (-72, 318, 44, 64), (66, 320, -52, 66), (44, 372, 52, 58), (-54, 376, -42, 56),
            (6, 412, 8, 52), (96, 306, 58, 54), (-98, 300, -30, 56), (240, 40, 90, 48), (-180, 36, 210, 46),
        };
        for (var k = 0; k < heap.Length; k++) ClubCrumple(m, new Vector3(heap[k].X, heap[k].Y, heap[k].Z), heap[k].R, tissue, k);
        return m.ToBody(header);
    }
}

using System.Numerics;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 11, the Undercroft: the Esmers' cargo road under the temple. In from the Lower Gate by the west portal, through the sand blower,
// over the weighbridge at customs, south down two flights with the cargo lift and the conveyor working beside the road, past the stores
// in the Old Crypt, and out by the Blast Door.
internal static partial class BuTemple
{
    public const int UndercroftUpperL = 13, LandingL = 7, UndercroftLowerL = 1;
    // the west portal: cells z 7-11 of the west edge; where he comes in from the Temple Road (a little past the portal's own zone)
    public const int UndercroftDoorZ0 = 7, UndercroftDoorZ1 = 11, UndercroftArrivalX = 1150;
    // the Blast Door: cells x 50-54 of the south edge
    public const int BlastX0 = 50, BlastX1 = 54;

    private static BuRoom Undercroft(Cast cast)
    {
        var r = new BuRoom(UndercroftScene, "Undercroft") { SkyPart = 0.55f, KeyPart = 0.45f };
        var stone = Tex.Rgb(150, 140, 122);
        var pave = Tex.TopSide(Tex.Stone(stone, 1024, 256, 10, 0.06f, 2, 0.06f), Tex.Stone(stone * 0.85f, 768, 256, 9, 0.10f, 4));
        r.Floor(1, 60, 3, 16, UndercroftUpperL, pave);       // the Customs Shed
        r.Floor(44, 60, 17, 33, LandingL, pave);             // the Landing
        r.Floor(22, 43, 23, 33, LandingL, pave);             // the Old Crypt
        r.Floor(44, 60, 34, 62, UndercroftLowerL, pave);     // the Lower Hall
        r.Floor(0, 0, UndercroftDoorZ0, UndercroftDoorZ1, UndercroftUpperL, pave);
        r.Floor(BlastX0, BlastX1, 63, 63, UndercroftLowerL, pave);
        r.RampSouth(50, 54, 17, 22, UndercroftUpperL, pave);
        r.RampSouth(50, 54, 34, 39, LandingL, pave);
        Cheeks(r, 50, 54, 17, 22, UndercroftUpperL, pave);
        Cheeks(r, 50, 54, 34, 39, LandingL, pave);
        Parapet(r, 1, 48, 16, UndercroftUpperL, pave); Parapet(r, 56, 60, 16, UndercroftUpperL, pave);
        Parapet(r, 22, 48, 33, LandingL, pave); Parapet(r, 56, 60, 33, LandingL, pave);
        var wall = Tex.Stone(stone * 0.9f, 768, 256, 9, 0.10f, 4);
        r.Add(wall, PBox.Of(0, 0, 2 * 512, 61 * 512, 25 * 256, 3 * 512));
        r.Add(wall, PBox.Of(0, 0, 3 * 512, 512, 25 * 256, UndercroftDoorZ0 * 512));
        r.Add(wall, PBox.Of(0, 0, (UndercroftDoorZ1 + 1) * 512, 512, 25 * 256, 17 * 512));
        r.Add(wall, PBox.Of(0, BuRoom.TopOf(UndercroftUpperL) + 8 * 256, UndercroftDoorZ0 * 512, 512, 25 * 256, (UndercroftDoorZ1 + 1) * 512));
        Seal(r);

        r.Start = (UndercroftArrivalX + 300, BuRoom.TopOf(UndercroftUpperL), BuRoom.Mid(9), 1024);
        // back to the Temple Road: he comes out west of its Lower Gate's zone, as far along the gate as he was along the portal
        r.Door(RoadScene, 0, 2 * 512 - 1, UndercroftDoorZ0 * 512, (UndercroftDoorZ1 + 1) * 512 - 1, BuRoom.TopOf(UndercroftUpperL), (62 * 512 - 150 - 1023, BuRoom.TopOf(LowerL), LowerGateZ0 * 512));
        // on to the yard
        r.Door(YardScene, BlastX0 * 512, (BlastX1 + 1) * 512 - 1, 62 * 512, 64 * 512 - 1, BuRoom.TopOf(UndercroftLowerL), (YardPortalX0 * 512, BuRoom.TopOf(GalleryL), YardArrivalZ));
        return r;
    }
}

using System.Numerics;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 12, Bù Yard and the Launch Bay: the Esmers' repair yard in a cavern, built round the freighter Moonhauler. In on a gallery over
// the yard, down past the repair bays, west along the Yard Road, north across the Launch Bay, past the loadmaster's barrier, up the cargo
// ramp and into the hold.
internal static partial class BuTemple
{
    public const int YardL = 1, GalleryL = 5, HoldL = 5;
    // the north portal: cells x 52-56 of the north edge; where he comes in from the Undercroft
    public const int YardPortalX0 = 52, YardPortalX1 = 56, YardArrivalZ = 1150;
    // the staff door to the baths' passage: cells x 16-18 of the south edge; where he comes in from the passage (its zone four cells
    // wide and one deep) and from the game's spaceship's inside
    public const int StaffX0 = 16, StaffX1 = 18;
    public static readonly (int X, int Y, int Z) PassageArrival = (7936, BuRoom.TopOf(YardL), 31089), SpaceshipArrival = (9984, BuRoom.TopOf(YardL), 17408);
    // the freighter: its hull's cells, its hold's (a recess in its south side), the cargo ramp's
    public const int HullX0 = 2, HullX1 = 33, HullZ0 = 4, HullZ1 = 18, HullTop = 23, BellyL = 4;
    public const int HoldX0 = 16, HoldX1 = 22, HoldZ0 = 14, HoldZ1 = 18, HoldClear = 7;
    public const int CargoX0 = 17, CargoX1 = 21, CargoZ0 = 19, CargoZ1 = 22;

    private static BuRoom Yard(Cast cast)
    {
        var r = new BuRoom(YardScene, "Yard") { SkyPart = 0.6f, KeyPart = 0.5f };
        var steel = Tex.Rgb(128, 134, 142);
        var deck = Tex.TopSide(Tex.Steel(steel, 512, 6, 2), Tex.Steel(steel * 0.8f, 512, 6, 2));
        r.Floor(2, 61, 1, 61, YardL, deck);
        r.Floor(49, 60, 1, 5, GalleryL, deck);
        r.Floor(YardPortalX0, YardPortalX1, 0, 0, GalleryL, deck);
        r.Floor(StaffX0, StaffX1, 62, 63, YardL, deck);
        r.RampSouth(52, 56, 6, 9, GalleryL, deck);
        Cheeks(r, 52, 56, 6, 9, GalleryL, deck);
        Parapet(r, 49, 50, 5, GalleryL, deck); Parapet(r, 58, 60, 5, GalleryL, deck);

        // the freighter (a plain hull for now), its hold a recess in its south side, the cargo ramp up to it
        float x0 = HullX0 * 512, x1 = (HullX1 + 1) * 512, z0 = HullZ0 * 512, z1 = (HullZ1 + 1) * 512, belly = BuRoom.TopOf(BellyL), top = BuRoom.TopOf(HullTop);
        float holdFloor = BuRoom.TopOf(HoldL), holdTop = holdFloor + HoldClear * 256;
        var hull = Tex.Steel(Tex.Rgb(96, 118, 150), 1024, 8, 1);
        r.Cut(hull, new Prim[] { PBox.Of(x0, belly, z0, x1, top, z1, 60) },
            new Prim[] { PBox.Of(HoldX0 * 512, holdFloor, HoldZ0 * 512, (HoldX1 + 1) * 512, holdTop, z1 + 200, 0) });
        r.Block(HullX0, HullX1, YardL + 1, HullTop, HullZ0, HullZ1);
        r.Floor(HoldX0, HoldX1, HoldZ0, HoldZ1, HoldL, deck, YardL + 1);
        r.Open(HoldX0, HoldX1, HoldL + 1, HoldL + HoldClear, HoldZ0, HoldZ1);
        r.RampSouth(CargoX0, CargoX1, CargoZ0, CargoZ1, HoldL, deck);
        Cheeks(r, CargoX0, CargoX1, CargoZ0, CargoZ1, HoldL, deck);

        var wall = Tex.Stone(Tex.Rgb(120, 112, 104), 1024, 512, 10, 0.14f, 4);
        r.Add(wall, PBox.Of(512, 0, 0, YardPortalX0 * 512, 25 * 256, 512));
        r.Add(wall, PBox.Of((YardPortalX1 + 1) * 512, 0, 0, 62 * 512, 25 * 256, 512));
        r.Add(wall, PBox.Of(512, 0, 512, 1024, 25 * 256, 62 * 512));
        Seal(r);

        r.Start = (BuRoom.Mid(54), BuRoom.TopOf(GalleryL), YardArrivalZ + 300, 0);
        // back to the Undercroft: he comes out north of its Blast Door's zone
        r.Door(UndercroftScene, YardPortalX0 * 512, (YardPortalX1 + 1) * 512 - 1, 0, 2 * 512 - 1, BuRoom.TopOf(GalleryL), (BlastX0 * 512, BuRoom.TopOf(UndercroftLowerL), 62 * 512 - 150 - 1023));
        // the staff door, on foot: the passage to the baths, at its own north end
        r.Door(PassageScene, StaffX0 * 512, (StaffX1 + 1) * 512 - 1, 63 * 512, 64 * 512 - 1, BuRoom.TopOf(YardL), (8704, 256, 512));
        return r;
    }

    // What the rooms' people and things are made with: the game folder, its scenes, the build's log
    internal sealed class Cast(string gameDirectory, Scenes.SceneStore store, List<string> log)
    {
        public readonly string GameDirectory = gameDirectory;
        public readonly Scenes.SceneStore Store = store;
        public readonly List<string> Log = log;
    }
}

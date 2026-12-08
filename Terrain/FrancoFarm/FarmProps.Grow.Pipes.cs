using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.FarmRoom;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor's pipe rack (114-117): the main from the supply pumps' riser east along the south side of the main aisle over the whole
// room, four lengths of it. Steel posts at the aisle's south edge (in front of the beds, never in a walk), each a cantilevered crosshead at
// the top carrying the blue supply and the grey return side by side, and the cable tray riding over them; at each tall bed a drop down
// to its north end (an elbow, a ball valve, a gauge, the drip header into the soil); in the second length the branch north over the
// aisle to the raft tank (its drop is the rafts' own: FarmProps.Grow.Water.cs). Flow arrows painted on the supply. Each length's origin
// its west end on the floor at the main's line (FarmRoom.GrowMainZ), placed at beta 0; its box overhead only (people walk under).
internal static partial class FarmProps
{
    public const int GrowMainWest = 114, GrowMainBeds = 115, GrowMainMiddle = 116, GrowMainEast = 117;

    // the lengths: their west and east ends (x, units), the posts' x, the drops' x (to the tall beds), a branch north to the rafts (x, or 0)
    public static readonly (float X0, float X1, float[] Posts, float[] Drops, float Branch)[] GrowMainRuns =
    {
        (GrowRiserX, 14336, new[] { 7700f, 10900f, 14600f }, Array.Empty<float>(), 0),
        (14336, 19456, new[] { 15110f, 17158f }, new[] { 15360f + 350, 17408f + 350 }, 15400),
        (19456, 24064, new[] { 19206f, 21254f }, new[] { 19456f + 350, 21504f + 350 }, 0),
        (24064, 27500, new[] { 24326f, 26374f }, new[] { 24576f + 350, 26624f + 350 }, 0),
    };

    // the rack's lines (over the floor; z from the main's line): the supply, the return, the tray; the posts' line south of them
    private const float GrowSupplyY = 2280, GrowReturnY = 2280, GrowTrayY = 2520, GrowSupplyDz = -110, GrowReturnDz = 110, GrowPostDz = 300;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrowPipeBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GrowMainWest, "the grow floor's main, its west length: from the riser over the plant's aisle and the door's aisle", h => BuildGrowMain(h, 0)),
        (GrowMainBeds, "the grow floor's main, its second length: drops to two tall beds, the branch to the raft tank", h => BuildGrowMain(h, 1)),
        (GrowMainMiddle, "the grow floor's main, its third length: drops to two tall beds, over the stairs' aisle", h => BuildGrowMain(h, 2)),
        (GrowMainEast, "the grow floor's main, its east length: drops to the last two tall beds, its end cap and air valve", h => BuildGrowMain(h, 3)),
    };

    private static short[]? GrowPipeBox(int generic)
    {
        if (generic < GrowMainWest || generic > GrowMainEast) return null;
        var r = GrowMainRuns[generic - GrowMainWest];
        var north = r.Branch > 0 ? GrowMainZ - (RaftTankSouth - 60) : 250;
        return new short[] { 0, 2100, (short)-north, (short)(r.X1 - r.X0), 2650, (short)(GrowPostDz + 60) };
    }
    // (the raft tank's south rim, where the branch drops)
    private const int RaftTankSouth = 8704;

    private static Body BuildGrowMain(byte[] header, int run)
    {
        var (X0, X1, posts, drops, branch) = GrowMainRuns[run];
        var name = $"the main, length {run + 1}";
        var m = GrowMesh(name);
        float L = X1 - X0;
        float X(float x) => x - X0;
        // the posts: a square post at the aisle's edge, a base plate, the crosshead cantilevered north under the lines, a knee brace
        foreach (var px in posts)
        {
            var x = X(px);
            GrowBoxOn(m, new Vector3(x, 0, GrowPostDz), new Vector3(220, 24, 220), 0, GrowSteelDark);
            GrowPost(m, new Vector3(x, 0, GrowPostDz), GrowTrayY + 40, 100, GrowYellow);
            GrowAlongZ(m, GrowSupplyDz - 160, GrowPostDz + 60, GrowSupplyY - 100, x, 80, 90, GrowYellow);
            GrowBeam(m, new Vector3(x, GrowSupplyY - 600, GrowPostDz - 40), new Vector3(x, GrowSupplyY - 140, GrowSupplyDz - 60), CropX, 50, 50, 0, GrowYellow);
            GrowAlongZ(m, GrowSupplyDz - 160, GrowPostDz + 60, GrowTrayY - 60, x, 60, 60, GrowYellow);
        }
        CropMark(m, "posts");
        // the lines: the supply (blue, its flanges at the length's ends, arrows east), the return (grey); the cable tray and its cables
        GrowPipe(m, new Vector3(0, GrowSupplyY, GrowSupplyDz), new Vector3(L, GrowSupplyY, GrowSupplyDz), 55, GrowBlue, 6, true);
        GrowPipe(m, new Vector3(0, GrowReturnY, GrowReturnDz), new Vector3(L, GrowReturnY, GrowReturnDz), 62, GrowGrey, 6, run > 0);
        for (var x = 700f; x < L - 400; x += 1800)
        {
            var c = new Vector3(x, GrowSupplyY + 30, GrowSupplyDz + 52);
            CropGlow(m, GrowGlowWhite - 1, Vector3.Normalize(new Vector3(0, 0.5f, 1)), c + new Vector3(-90, -14, 0), c + new Vector3(60, -14, 0), c + new Vector3(60, 14, 0), c + new Vector3(-90, 14, 0));
            CropGlow(m, GrowGlowWhite - 1, Vector3.Normalize(new Vector3(0, 0.5f, 1)), c + new Vector3(60, -30, 0), c + new Vector3(130, 0, 0), c + new Vector3(60, 30, 0));
        }
        {
            const float tw = 300, th = 70;
            var z0 = (GrowSupplyDz + GrowReturnDz) / 2;
            HotelKit.Face(m, GrowGalv, CropZ, new Vector3(0, GrowTrayY, z0 + tw / 2), new Vector3(L, GrowTrayY, z0 + tw / 2), new Vector3(L, GrowTrayY + th, z0 + tw / 2), new Vector3(0, GrowTrayY + th, z0 + tw / 2));
            HotelKit.Face(m, GrowSteelDark, CropY, new Vector3(0, GrowTrayY + th, z0 + tw / 2 - 12), new Vector3(L, GrowTrayY + th, z0 + tw / 2 - 12), new Vector3(L, GrowTrayY + th, z0 + tw / 2), new Vector3(0, GrowTrayY + th, z0 + tw / 2));
            foreach (var (dz, f) in new[] { (-60f, new Finish(3 * 16 + 1, 0.8f)), (20f, GrowRed), (90f, new Finish(6 * 16 + 3, 1f)) })
                CropTube(m, new Vector3(0, GrowTrayY + 30, z0 + dz), new Vector3(L, GrowTrayY + 30, z0 + dz), 22, 22, f, 4);
        }
        CropMark(m, "lines");
        // the drops to the tall beds: off the supply's south side, an elbow down, a valve, a gauge, the header into the bed's north end
        foreach (var dx in drops)
        {
            var x = X(dx);
            var bedNorth = 12288 - GrowMainZ + 90;
            var path = new[] { new Vector3(x, GrowSupplyY, GrowSupplyDz), new Vector3(x, GrowSupplyY - 160, GrowSupplyDz + 40), new Vector3(x, GrowSupplyY - 260, GrowPostDz - 120),
                new Vector3(x, 700, GrowPostDz - 120), new Vector3(x, 450, bedNorth), new Vector3(x, 290, bedNorth) };
            GrowPipe(m, path, 30, GrowBlue, 6);
            GrowValve(m, new Vector3(x, 1350, GrowPostDz - 120), CropY, CropZ, 26, GrowRed);
            GrowGauge(m, new Vector3(x + 40, 1050, GrowPostDz - 90), Vector3.Normalize(new Vector3(0.6f, 0.2f, 1)), 42);
            GrowLit(m, 3 * 16 + 12, new Vector3(x + 33, 1700, GrowPostDz - 120), CropX, CropZ, 90, 120);
        }
        CropMark(m, "drops");
        // the branch north to the raft tank: up off the supply's top, north over the aisle, its drop (the rafts' own pipe takes it on)
        if (branch > 0)
        {
            var x = X(branch);
            var north = RaftTankSouth + 60 - GrowMainZ;
            GrowPipe(m, new[] { new Vector3(x, GrowSupplyY, GrowSupplyDz), new Vector3(x, GrowSupplyY + 160, GrowSupplyDz - 60), new Vector3(x, GrowSupplyY + 160, north + 120),
                new Vector3(x, GrowSupplyY - 40, north), new Vector3(x, 1500, north) }, 40, GrowBlue, 6);
            GrowValve(m, new Vector3(x, GrowSupplyY + 160, GrowSupplyDz - 500), CropZ, CropY, 26, GrowRed);
            // its hangers up into the dark from the rock above
            foreach (var z in new[] { GrowSupplyDz - 900, north + 400 })
                CropTube(m, new Vector3(x, GrowSupplyY + 200, z), new Vector3(x, 3300, z), 9, 9, GrowSteelDark, 3);
        }
        // the first length's elbow off the riser; the last's end cap and air release valve
        if (run == 0)
            GrowPipe(m, new[] { new Vector3(0, GrowSupplyY - 180, 0), new Vector3(0, GrowSupplyY - 60, 0), new Vector3(60, GrowSupplyY, GrowSupplyDz) }, 55, GrowBlue, 6);
        if (run == 3)
        {
            GrowLathe(m, new Vector3(L, GrowSupplyY, GrowSupplyDz), CropX, new[] { (58f, 0f), (58f, 40f), (40f, 70f), (0f, 80f) }, 6, GrowBlueDeep);
            GrowLathe(m, new Vector3(L - 100, GrowSupplyY + 55, GrowSupplyDz), CropY, new[] { (20f, 0f), (20f, 60f), (40f, 70f), (40f, 150f), (0f, 160f) }, 6, GrowBrass);
            GrowLathe(m, new Vector3(L, GrowReturnY, GrowReturnDz), CropX, new[] { (65f, 0f), (65f, 40f), (45f, 70f), (0f, 80f) }, 6, GrowGrey);
        }
        CropMark(m, "ends");
        return GrowDone(m, header, name);
    }
}

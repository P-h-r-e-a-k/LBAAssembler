using System.Numerics;

namespace LBAAssembler.Terrain.BuTemple;

// Scene 10, the Temple Road: the old temple itself, three terraces stepping down towards the camera. In by the Desert's door in the west
// wall of the Upper Terrace, east along the Painted Colonnade to the seated Bù, down the first ramp, back west through the Sand Court and
// the Great Doors, down the second ramp, east past the cistern and out by the Lower Gate.
internal static partial class BuTemple
{
    // the terraces' floor layers; the road's rows on each
    public const int UpperL = 13, MiddleL = 7, LowerL = 1;
    // the Desert's door: cells z 8-10 of the west wall; where he comes in from the Desert (scene 67's door's Info: its zone is one cell
    // deep and two wide, so he lands within a cell east and two south of this), and from the well in the roof (its zone four cells square)
    public const int DesertDoorZ0 = 8, DesertDoorZ1 = 10;
    public static readonly (int X, int Y, int Z) DesertArrival = (1700, BuRoom.TopOf(UpperL) + 256, 4352), WellArrival = (1100, 5632, 6400);
    // the Lower Gate: cells z 50-54 of the east edge
    public const int LowerGateZ0 = 50, LowerGateZ1 = 54;

    private static BuRoom Road(Cast cast)
    {
        var r = new BuRoom(RoadScene, "Temple Road") { SkyPart = 0.9f, KeyPart = 0.85f };
        var stone = Tex.Rgb(196, 172, 128);
        var pave = Tex.TopSide(Tex.Stone(stone, 1024, 256, 10, 0.06f, 2, 0.06f), Tex.Stone(stone * 0.86f, 768, 256, 9, 0.10f, 4));
        // the three terraces, the door cells in the grid's edges
        r.Floor(1, 62, 2, 17, UpperL, pave);
        r.Floor(1, 62, 18, 39, MiddleL, pave);
        r.Floor(1, 62, 40, 62, LowerL, pave);
        r.Floor(0, 0, DesertDoorZ0, DesertDoorZ1, UpperL, pave);
        r.Floor(63, 63, LowerGateZ0, LowerGateZ1, LowerL, pave);
        // the two ramps, each between cheek walls
        r.RampSouth(53, 57, 18, 23, UpperL, pave);
        r.RampSouth(3, 7, 40, 45, MiddleL, pave);
        Cheeks(r, 53, 57, 18, 23, UpperL, pave);
        Cheeks(r, 3, 7, 40, 45, MiddleL, pave);
        Walls(r, pave);

        r.Start = (2000, BuRoom.TopOf(UpperL), BuRoom.Mid(9), 1024);
        // out to the Desert: before the door, three cells deep (the car's middle never comes nearer the wall than its nose is long)
        r.Door(DesertScene, 0, 3 * 512 - 1, (DesertDoorZ0 - 1) * 512, (DesertDoorZ1 + 2) * 512 - 1, BuRoom.TopOf(UpperL), (25345, 256, 12032));
        // on to the Undercroft: the last two cells before the east edge
        r.Door(UndercroftScene, 62 * 512, 64 * 512 - 1, LowerGateZ0 * 512, (LowerGateZ1 + 1) * 512 - 1, BuRoom.TopOf(LowerL), (UndercroftArrivalX, BuRoom.TopOf(UndercroftUpperL), UndercroftDoorZ0 * 512));
        return r;
    }

    // a ramp's cheek walls: a wall either side of it, a layer higher than its slope all the way down
    private static void Cheeks(BuRoom r, int x0, int x1, int z0, int z1, int high, Surface skin)
    {
        var cells = z1 - z0 + 1;
        float top = BuRoom.TopOf(high) + 256, low = top - cells * 256, north = z0 * 512, south = (z1 + 1) * 512;
        var slant = Vector3.Normalize(new Vector3(0, south - north, top - low));
        foreach (var x in new[] { x0 - 1, x1 + 1 })
        {
            r.Add(skin, PBox.Of(x * 512 + 60, 0, north, (x + 1) * 512 - 60, top, south + 200, 14), PHalf.Of(new Vector3(0, top, north), slant));
            for (var i = 0; i < cells; i++) r.Block(x, x, 0, high - i + 1, z0 + i, z0 + i);
        }
    }

    // the room's edges: nobody out of it but by its doors
    private static void Walls(BuRoom r, Surface skin)
    {
        var wall = Tex.Stone(Tex.Rgb(186, 160, 116), 768, 256, 9, 0.10f, 4);
        // the back walls, north and west, to the grid's top
        r.Add(wall, PBox.Of(0, 0, 512, 64 * 512, 25 * 256, 2 * 512));
        r.Add(wall, PBox.Of(0, 0, 2 * 512, 512, 25 * 256, DesertDoorZ0 * 512));
        r.Add(wall, PBox.Of(0, 0, (DesertDoorZ1 + 1) * 512, 512, 25 * 256, 63 * 512));
        // (over the Desert's doorway: its lintel eight layers up)
        r.Add(wall, PBox.Of(0, BuRoom.TopOf(UpperL) + 8 * 256, DesertDoorZ0 * 512, 512, 25 * 256, (DesertDoorZ1 + 1) * 512));
        // the terraces' edges: a parapet a layer high, open at each ramp's head
        Parapet(r, 1, 52, 17, UpperL, skin); Parapet(r, 58, 62, 17, UpperL, skin);
        Parapet(r, 1, 2, 39, MiddleL, skin); Parapet(r, 8, 62, 39, MiddleL, skin);
        Seal(r);
    }

    // a parapet along a terrace's south edge: cells x0-x1 of row z, a layer high on the floor at `layer`
    private static void Parapet(BuRoom r, int x0, int x1, int z, int layer, Surface skin)
    {
        float y = BuRoom.TopOf(layer);
        r.Add(skin, PBox.Of(x0 * 512, y, z * 512 + 200, (x1 + 1) * 512, y + 200, (z + 1) * 512 - 40, 14));
        r.Add(skin, PBox.Of(x0 * 512, y + 200, z * 512 + 170, (x1 + 1) * 512, y + 256, (z + 1) * 512 - 10, 20));
        r.Block(x0, x1, layer + 1, layer + 1, z, z);
    }

    // every column with nothing in it stops whoever would step into it, to the grid's top (the open sides, the edges)
    private static void Seal(BuRoom r)
    {
        for (var z = 0; z < BuRoom.Size; z++)
            for (var x = 0; x < BuRoom.Size; x++)
            {
                var empty = true;
                for (var y = 0; y < BuRoom.Height && empty; y++) empty = r.Col[BuRoom.At(x, y, z)] == 0;
                if (empty) r.Block(x, x, 0, BuRoom.Height - 1, z, z);
            }
    }
}

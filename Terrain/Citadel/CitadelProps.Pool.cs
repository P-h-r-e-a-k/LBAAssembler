using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The Imperial Hotel's swimming pool (scene 81; the user, 2026-11-11: "let's also do the Easter egg of Twinsen being able to swim in the
// imperial hotel's pool, let's also give it a diving board too"). In the game the pool is a dry tiled basin with a swimmer actor over its
// floor (entity 103's animation 146): the floor 1,536 up, the deck round it 2,048, the hall's floor 3,072. The build gives it
//   - the water (PoolWater): a see-through blue sheet over the basin at PoolSurface, drawn into the backdrop (OBJ_BACKGROUND, as the club's
//     wall is): its two rectangles' corners in the scene's own units, the body's actor far in the room's NW corner with a speck box;
//   - the diving board (DivingBoard): a stand on the deck's north side and a plank out over the water;
// and the engine does the swimming (RACEMOD.CPP pool=, pool_board=).
internal static partial class CitadelProps
{
    public const int PoolWater = 120, DivingBoard = 121;
    // (and a ladder at the basin's edge -- the user, 2026-11-14: "Let's also make sure there's a ladder in the pool": steel rails up out of the
    // water and over the edge onto the deck, three steps under the surface; swimming to any edge takes Twinsen out, the ladder's included)
    // (its rails in the water by the basin's west wall -- x 31 cells, 15,872 -- and the game's ladder zone there: swum up to it Twinsen climbs
    // out as up any ladder, and backs down it from the deck; the user, 2026-11-17, "let's extend the ladder further down into the water and
    // script it as a ladder, so Twinsen uses it like a normal ladder" -- at x 15,500 its rails stood in the deck's bricks, cut off at the
    // water. LadderFootX: where he holds it in the water, facing the wall, LadderFace)
    public const int PoolLadder = 19, PoolWall = 31 * 512, LadderX = PoolWall - 40, LadderZ = 16600, LadderBeta = 1024, LadderFootX = PoolWall + 220, LadderFace = 3072;
    private const int LadderSteel = 56, LadderStep = 52;
    // the basin (scene units): two rectangles -- x0 z0 x1 z1 -- its floor, the water's surface. Exactly the basin's cells (the floor at
    // 1,536: x 37-45 z 15-38, and the west arm x 31-36 z 27-38) -- the user, 2026-11-16, "Twinsen drowned in the pool in the imperial
    // hotel, can we make sure that all of it is swimmable please": the rectangles stopped short at z 19,500 and x 23,500, half a cell inside
    // its south and east edges; there he was in the game's water but not the pool's, and drowned -- and swimming out over the south edge
    // put him down 350 past the rectangle, still over the basin, and he fell back in there
    public static readonly (int X0, int Z0, int X1, int Z1)[] PoolBasin = { (37 * 512, 15 * 512, 46 * 512, 39 * 512), (31 * 512, 27 * 512, 37 * 512, 39 * 512) };
    public const int PoolFloor = 1536, PoolSurface = 1990, PoolDeck = 2048;
    // the board: its stand's middle on the deck by the basin's north edge, the plank's tip over the water, where a dive comes down
    // (the user, 2026-11-12, on a picture: the green by the wide arm's west edge -- the stand on the deck at BoardX, the plank pointing
    // east, +x, over the water: the actor turned 1024, the body's own +z along it)
    public const int BoardX = 15000, BoardZ = 14600, BoardHigh = 330, BoardTipX = 16800, BoardLandX = 17900, BoardBeta = 1024;
    // (walked on: the board and a step behind its stand carry Twinsen -- OBJ_CARRIER -- each top within a step of the one before; their boxes
    // the scene's own way round, the actors turned 1024: the plank along +x. Sporty's jump on the plank dives -- RACEMOD.CPP PoolBoardDive.
    // The user, 2026-11-17: "The diving board in the Imperial hotel, we should allow Twinsen to walk on it, Twinsen should only dive if he's
    // in Sporty mode and presses jump")
    public const int BoardStep = 171, BoardStepHigh = 195, BoardStepDeep = 360, BoardStepX = BoardX - 320 - BoardStepDeep / 2;
    private const int PoolWaterColour = 192, BoardStand = 50, BoardPlank = 63, BoardGrip = 196;

    public const int PoolMiddleX = 21000, PoolMiddleZ = 13500;
    // The game's own deck chairs (the room's bricks, not actors -- the user, 2026-11-19: "by the pool in the imperial hotel there is [loungers].
    // They're used by Johnny rocket in the retail game"): two striped deck chairs on the deck's east side by the steps, cells x 38-39 and
    // 42-43, z 10-12 (bricks 64 and 65 on layers 8-9, 64 the backrest at z 10 up to layer 11), each two cells across and three long along z,
    // the backrest at the low-z end. Johnny Rocket lies on the first in the game (scene 81's actor 3, entity 103, its track point 12, while
    // the game's variable 124 is 3); Rick sits on the second since 2026-12-01, Lyra before him (RaceTrackStory.Eggs.Otringal: RickPoolScore). (2026-11-18/19 three loungers
    // of the build's own, body 202, stood on the south deck: "the hotel had none" was a guess, and wrong.)
    public static readonly (int X, int Z)[] DeckChairs = { (39 * 512, 5888), (43 * 512, 5888) };
    // (the seat's sling over the deck, under someone lying on it, and the backrest's end of the chair: z 10's cell)
    public const int DeckChairSeat = 330, DeckChairBackZ = 10 * 512;
    public static short[]? PoolBox(int generic) => generic switch
    {
        BowlingLanes => new short[] { -1, 0, -1, 1, 1, 1 },   // (the bowling lanes' boards: no box to be walked round)
        DivingBoard => new short[] { -320, 0, -300, (short)(BoardTipX - BoardX + 100), BoardHigh + 60, 300 },
        BoardStep => new short[] { -BoardStepDeep / 2, 0, -300, BoardStepDeep / 2, BoardStepHigh, 300 },
        _ => null,
    };

    public static Body BuildPoolWater(byte[] header)
    {
        var m = new CarMesh("the hotel pool's water", new[] { -1 });
        m.Light = 1.0f;
        foreach (var (x0, z0, x1, z1) in PoolBasin)
            m.Pane(0, PoolWaterColour, new Vector3(x0 - PoolMiddleX, 0, z0 - PoolMiddleZ), new Vector3(x1 - PoolMiddleX, 0, z0 - PoolMiddleZ),
                new Vector3(x1 - PoolMiddleX, 0, z1 - PoolMiddleZ), new Vector3(x0 - PoolMiddleX, 0, z1 - PoolMiddleZ));
        return m.ToBody(header);
    }

    // The ladder, its foot the deck's edge: its own +z over the water (the actor turned to face the basin), rails a step apart along the
    // edge, up out of the water and over onto the deck, steps between them under the surface
    public static Body BuildPoolLadder(byte[] header)
    {
        var m = new CarMesh("the hotel pool's ladder", new[] { -1 });
        m.Light = 1.0f;
        const float Rail = 34, Half = 230, Out = 150, Back = 160, Top = 640, Low = -500;
        foreach (var x in new[] { -Half, Half })
        {
            m.Box(0, new Vector3(x, (Top + Low) / 2, Out), new Vector3(Rail, Top - Low, Rail), LadderSteel);
            m.Box(0, new Vector3(x, Top, (Out - Back) / 2), new Vector3(Rail, Rail, Out + Back + Rail), LadderSteel);
            m.Box(0, new Vector3(x, Top / 2, -Back), new Vector3(Rail, Top, Rail), LadderSteel);
        }
        foreach (var y in new[] { -120f, -260f, -400f })
            m.Box(0, new Vector3(0, y, Out), new Vector3(2 * Half, 22, 110), LadderStep);
        return m.ToBody(header);
    }

    // The step behind the board's stand, round its foot: its own +z along the plank
    public static Body BuildBoardStep(byte[] header)
    {
        var m = new CarMesh("the diving board's step", new[] { -1 });
        m.Light = 0.9f;
        m.Box(0, new Vector3(0, BoardStepHigh / 2f, 0), new Vector3(600, BoardStepHigh, BoardStepDeep), BoardStand, top: BoardStand + 3);
        return m.ToBody(header);
    }

    // The board, round its stand's foot (the deck's floor): the stand a block, the plank from over it out along +z, a grip's stripe on it
    public static Body BuildDivingBoard(byte[] header)
    {
        var m = new CarMesh("the diving board", new[] { -1 });
        m.Light = 0.9f;
        m.Box(0, new Vector3(0, BoardHigh / 2, 0), new Vector3(760, BoardHigh, 640), BoardStand, top: BoardStand + 3);
        var length = BoardTipX - BoardX + 300;
        m.Box(0, new Vector3(0, BoardHigh + 30, length / 2 - 200), new Vector3(560, 60, length), BoardPlank, top: BoardGrip);
        return m.ToBody(header);
    }
}

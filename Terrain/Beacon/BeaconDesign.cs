using System.Numerics;

namespace LBAAssembler.Terrain.Beacon;

// Beacon Head's ground (the user, 2026-12-17: "Let's implement number 8" -- the new area of the Mosquibees' island: "Lighthouse headland: a
// new piece of land in the island's empty north-west cube, with a beacon lit by glow-worms" -- with numbers 5 and 16, "we could have
// Twinsen have to get clockwork wings to take part in the flight-school"). A new cube of MOSQUIBE.ILE at (7, 7), the island's empty corner:
// the plateau (scene 102, cube (8, 7)) is east of it across a strait, the mountain (scene 103, cube (7, 8)) south.
//
// A crescent round a cove open to the north:
//   - the west arm, its ridge rising north to the point where the Glow-worm Light stands, sheer to the sea on its outer side;
//   - the east arm, a long ridge rising gently north from the knoll in the south-east to the crag at its tip where the flight school's
//     launch stands, high over the sea; the Hall of Queens comes out at the foot of its inner cliff, onto the cove's beach;
//   - between them, the cove, its beach along its south side, a ramp up from it to the meadow (the flight school's field, the landing
//     deck), and the hill south-west of that where the clock tower stands.
// The plan is drawn two cells a character (Plan): its heights are the characters' (Level), eased between the characters' middles, the sea
// 0. Cells: x east, z south, 512 units a cell; the cube's own (0..64).
internal static class BeaconDesign
{
    public const int CubeX = 7, CubeZ = 7;
    // its scene: past the crystal lift's (407)
    public const int Scene = 408;
    // the cube whose settings (light, fog) and cells the new one starts from: the mountain's, south of it (MOSQUIBE.ILE's cube 2)
    public const int LikeCube = 2;
    private const int Cell = 512;

    // North at the top; each character two cells across.
    //   '.' sea; 'b' beach; '1'..'9' land, each 500 higher.
    private static readonly string[] Plan =
    {
        "................................",
        "................................",
        "......77....................8...",
        ".....7777................b8888..",
        ".....77777b............bb88888..",
        "....6677766b..........b7788887..",
        "....666666bb.........b77788877..",
        "...56666655b.........b6777777...",
        "...5566655bb........bb6677776...",
        "...555555bb.........b666677766..",
        "..55555544b.........b56666666...",
        "..5555444bb........bb5556665....",
        "..55544443b........b55555555....",
        "..554444433b......bb4455555.....",
        "..5444443333bb...bb444445554....",
        "..54444333333bbbbb344444455.....",
        "..55444333321111123344444544....",
        "..555443332222222333344444444...",
        "...5554433322222223334444444....",
        "...6655443332222233333444444....",
        "...66665443333333333344444......",
        "....6665544433333344444444......",
        ".....65554444444444444..........",
        "......5555544444444.............",
        "........55555...................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
    };

    private static int Level(char c) => c switch { '.' => 0, 'b' => 260, >= '1' and <= '9' => 250 + (c - '0') * 500, _ => 0 };

    private static double PlanAt(int i, int j) => i < 0 || j < 0 || j >= Plan.Length || i >= Plan[j].Length ? 0 : Level(Plan[j][i]);

    // A little roughness on the land (none on the beach or at the sea's edge), the same every build.
    private static double Rough(int x, int z)
    {
        var h = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ 0x9E3779B9u;
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return (h & 1023) / 1023.0 - 0.5;
    }

    // The plan's level at vertex (x, z) of the cube (0..64), drawn straight between its characters' middles (cells 2i + 1, 2j + 1).
    private static double PlanLevel(int x, int z)
    {
        var u = (x - 1) / 2.0; var v = (z - 1) / 2.0;
        int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
        double fu = u - i, fv = v - j;
        return PlanAt(i, j) * (1 - fu) * (1 - fv) + PlanAt(i + 1, j) * fu * (1 - fv) + PlanAt(i, j + 1) * (1 - fu) * fv + PlanAt(i + 1, j + 1) * fu * fv;
    }

    // The land's heights over the land, rounded off (from 700 up: a blur of the land round each vertex, so its levels run into one another
    // as slopes, not terraces), the beach and the sea's edge as drawn, and a little roughness on the land. [x, z], 0..64.
    public static int[,] Heights()
    {
        const int V = 65, R = 2;
        var level = new double[V, V];
        for (var z = 0; z < V; z++) for (var x = 0; x < V; x++) level[x, z] = PlanLevel(x, z);
        var h = new int[V, V];
        for (var z = 0; z < V; z++)
            for (var x = 0; x < V; x++)
            {
                var y = level[x, z];
                if (y < 90) { h[x, z] = 0; continue; }
                if (y > 700)
                {
                    double sum = 0, weight = 0;
                    for (var dz = -R; dz <= R; dz++)
                        for (var dx = -R; dx <= R; dx++)
                        {
                            int nx = x + dx, nz = z + dz;
                            if (nx < 0 || nz < 0 || nx >= V || nz >= V || level[nx, nz] <= 700) continue;
                            var w = 1.0 / (1 + dx * dx + dz * dz);
                            sum += level[nx, nz] * w; weight += w;
                        }
                    y = sum / weight + 110 * Rough(x, z);
                }
                h[x, z] = (int)Math.Round(y);
            }
        return h;
    }

    // The ground at vertex (x, z) of the cube (0..64) as built; and at any point of it (cube-local units), between its cell's corners
    private static readonly Lazy<int[,]> Built = new(Heights);
    public static int HeightAt(int x, int z) => Built.Value[x, z];
    public static double GroundAt(double x, double z)
    {
        double u = Math.Clamp(x / Cell, 0, 63.999), v = Math.Clamp(z / Cell, 0, 63.999);
        int i = (int)u, j = (int)v;
        double fu = u - i, fv = v - j;
        var h = Built.Value;
        return h[i, j] * (1 - fu) * (1 - fv) + h[i + 1, j] * fu * (1 - fv) + h[i, j + 1] * (1 - fu) * fv + h[i + 1, j + 1] * fu * fv;
    }
    // the highest ground in a rectangle (cube-local units), sampled every quarter cell
    public static double HighestIn(double x0, double z0, double x1, double z1)
    {
        var most = double.MinValue;
        for (var z = z0; z <= z1 + 1; z += Cell / 4.0)
            for (var x = x0; x <= x1 + 1; x += Cell / 4.0)
                most = Math.Max(most, GroundAt(Math.Min(x, x1), Math.Min(z, z1)));
        return most;
    }

    // ---- the flight school's course (RACEGLIDE.CPP glide_*: the engine flies it, BeaconProps builds it)
    // The launch: a deck off the east crag's top, out over its inner slope towards the cove -- its root on the crag (cells LaunchRootX..),
    // its tip (LaunchTipX) where he runs off; LaunchHalf across. Its top just over the crag's highest ground under its root.
    public const float LaunchRootX = 53.5f, LaunchTipX = 50f, LaunchZ = 11f;
    public const int LaunchHalf = 500;
    public static int LaunchTop => (int)Math.Round(HighestIn(LaunchRootX * Cell - 256, LaunchZ * Cell - LaunchHalf, LaunchRootX * Cell + 256, LaunchZ * Cell + LaunchHalf)) + 40;
    // The hoops over the cove, flown in order (cells, and the hoop's middle's height): out west from the crag, round the cove's north to
    // the west shore, back south-east and over the beach -- each where a glide from the launch comes by, give or take a flap or two (at about
    // seven along for one down: the launch 4,300, the deck 1,500, 28,000 of course).
    public static readonly (float X, float Z, int Y)[] Hoops = { (43f, 10f, 3700), (33f, 6f, 3000), (27f, 14f, 2500), (34f, 21f, 2100), (30f, 29f, 1900) };
    public const int HoopRadius = 750;
    // The landing deck on the meadow: a hexagon DeckRadius to its corners, its top just over the highest ground under it.
    public const int DeckRadius = 1300;
    public static int DeckTop => (int)Math.Round(HighestIn(Deck.X - DeckRadius, Deck.Y - DeckRadius, Deck.X + DeckRadius, Deck.Y + DeckRadius)) + 40;
    // Each hoop's way through: the way from the hoop before it (the launch's tip for the first) to the one after (the deck for the last),
    // as a beta (0 +z, 1024 +x, 2048 -z, 3072 -x)
    public static Vector2 HoopAt(int k) => new(Hoops[k].X * Cell, Hoops[k].Z * Cell);
    public static Vector2 HoopWay(int k)
    {
        var before = k == 0 ? new Vector2(LaunchTipX * Cell, LaunchZ * Cell) : HoopAt(k - 1);
        var after = k == Hoops.Length - 1 ? Deck : HoopAt(k + 1);
        return Vector2.Normalize(Vector2.Normalize(HoopAt(k) - before) + Vector2.Normalize(after - HoopAt(k)));
    }
    public static int BetaOf(Vector2 way) => ((int)Math.Round(Math.Atan2(way.X, way.Y) * 2048 / Math.PI) % 4096 + 4096) % 4096;

    // Where things stand (cube-local units; their ground found from HeightAt when built):
    //   the Glow-worm Light on the west arm's point; the clock tower on the hill south-west of the cove; the launch tower at the east arm's
    //   tip; the landing deck on the cove's beach; the Hall of Queens' door in the corner of the east arm's cliff and the slope at the
    //   beach's east end, looking south-west (HallDoorWay).
    public static readonly Vector2 Lighthouse = new(14f * Cell, 8.5f * Cell);
    public static readonly Vector2 ClockTower = new(11.5f * Cell, 41.5f * Cell);
    public static readonly Vector2 LaunchTower = new(54.5f * Cell, 11f * Cell);
    public static readonly Vector2 Deck = new(27f * Cell, 37f * Cell);
    public static readonly Vector2 HallDoor = new(37.6f * Cell, 28.5f * Cell);
    // The doorway's way out, south-west: out of the cliff over the beach, and turned half towards the camera, which looks north -- looking
    // west, the camera saw only its side, a dark slab (the user, 2026-12-18: "Fix the rough edges"). A point `outward` before its
    // threshold's middle along it:
    public static readonly Vector2 HallDoorWay = new(-0.70710678f, 0.70710678f);
    public static Vector2 HallDoorAt(float outward) => HallDoor + outward * HallDoorWay;
    public const int HallDoorBeta = 3584;

    // The ways in and out (scene, cube-local x, y, z, the way he faces -- beta 0 +z, 1024 +x, 2048 -z, 3072 -x):
    //   - out of the Hall of Queens onto Beacon Head: before its door on the beach, walking out of it and west along the sand. Not straight
    //     out of it: 640 that way is a square of the slope's foot that blocks, and set down on it he couldn't take a step (only a jump
    //     freed him -- the full playthrough, 2026-12-24); the sand a square west is free, clear of the north-west pillar's stop;
    //   - out of the clock tower: before its door, walking north, down towards the cove;
    //   - out of the Hall of Queens onto the plateau: before the shrine on the sand between the roads (scene 102), walking east -- the
    //     shrine at the sand's north end, its door facing south-east (HallOfQueens: the exterior's camera looks north, and the sand south
    //     of z 31.7 is the track's minefield, its six land mines going off within 900 of him: walking east he keeps clear of them).
    // Each interior's door zone sends him to these, and the outside's door zones to the interiors' own arrival points: exactly, facing
    // so, by BEACON.TXT's glide_door lines (HallOfQueens.DoorLines -- a zone's own turn is a quarter turn, and these doors look half way).
    public const int ShrineScene = 102;
    public static (int X, int Y, int Z, int Beta) HallDoorFront
    {
        get { const float x = 18300, z = 14700; return ((int)x, (int)Math.Round(GroundAt(x, z)) + 20, (int)z, (3072 + HallDoorBeta) / 2); }
    }
    public static readonly (int X, int Y, int Z, int Beta) ClockTowerFront = (11 * Cell + 256, 3100, 38 * Cell + 256, 2048);
    // (1,750 out of the shrine's middle, along its way out: HallOfQueens.ShrineAt(0, 1750) -- beyond the shrine's door zone)
    public static readonly (int X, int Y, int Z, int Beta) ShrineFront = (14549, 12750, 15829, 1024);
    // the interiors' scenes
    public const int HallScene = 409, TowerScene = 410;
    // the island's text bank (3 + its island byte, 7: the Mosquibees' lines, RaceTrackStory.Mosquibees)
    public const int Texts = 3 + 7;
    // The quest's game variables (docs/LBRA_STORY_SCRIPT.md, chapter 10): BeaconQuest 0 nothing yet, 1 the instructor sent him to Tock,
    // 2 Tock wants his spring, 3 the keeper gave it, 4 the wings are his, 5 graduated; GlideBest the best time (hundredths of a second);
    // GlideResult the last flight (the engine's: 0 none, 1 flying, 2 passed, 3 a hoop missed, 4 into the sea, 5 landed off the deck --
    // the instructor's script puts it back to 0); GlideGold 1 once under GoldTime.
    public const int QuestVar = 368, BestVar = 369, ResultVar = 372, GoldVar = 373;
    public const int AskedTock = 1, SpringWanted = 2, SpringGot = 3, WingsMade = 4, Graduated = 5;
}

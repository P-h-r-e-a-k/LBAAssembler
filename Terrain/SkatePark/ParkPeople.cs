using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's people and its coach's goals (milestone 5; E:/dump/TEMP/nov30/skate/M4_park_spec.md: "Wannie skaters riding loops (no
// collisions), spectators sitting on the decks and benches; nobody hostile. They talk (every character answers Action) and hint at
// tricks/goals"):
//   - the coach, an old miner in his lamp helmet, on the lift landing where Twinsen comes in: his list of goals, one after another (the
//     skate engine's, RACESKATE.CPP skate_goals=/skate_goal=: GoalVar the one going -- 0 none given yet, past the last all done); he
//     gives the first and has a word on each (RaceTrackStory.SkatePark);
//   - Wannie skaters, each round a loop of its own on the park's ground, carried by the engine (skate_path=, skate_rider=), its board an
//     actor of its own under its feet (Boards: bodies of the park's own entity);
//   - people watching from the decks, the landings and by the benches.
// Who each one is goes to the story (Talkers: RaceTrackStory.SkatePark gives each a line). Places in the park's cells (ParkDesign).
internal static class ParkPeople
{
    // the coach's goals' game variable (reference_game_variables_wide: 343, after the giant taxi's 340-342)
    public const int GoalVar = 343;
    // the Wannie: the game's (entity 223, the miners'), its bodies (0, 121, 160-165: helmets, jackets) and the animations used -- standing,
    // and arms up cheering
    private const int Wannie = 223, Stand = 0, Cheer = 512, CoachLook = 164;
    private const int NearRider = 1200, NearPerson = 1500;

    // ---- the coach's goals, easy to hard (kind and numbers as RACESKATE.CPP's skate_goal=; the title on the screen)
    public sealed record Goal(string Kind, double A, double B, string Trick, string Title);
    public static readonly Goal[] Goals =
    {
        new("combo", 500, 0, "", "Land a 500-point combo"),
        new("grind", 0, 1.5, "", "Grind a rail for 1.5 seconds"),
        new("trick", 0, 0, "Lava Gap", "Jump the lava: a Lava Gap"),
        new("manual", 3, 0, "", "Hold a manual for 3 seconds"),
        new("air", 1.5, 0, "", "Get 1.5 m of air off the vert"),
        new("grind", 3, 4, "", "Grind the cart track for 4 seconds"),
        new("trick", 0, 0, "Invert", "Land an Invert on the vert"),
        new("tricks", 6, 0, "", "Land a combo of 6 tricks"),
        new("combo", 10000, 0, "", "Land a 10,000-point combo"),
        new("trick", 0, 0, "McTwist", "Land a McTwist"),
    };

    // ---- the cast: who (the story's key), the body, its animation, where (cells; the ground's height there, or `Y`), facing (cells it
    // looks at), and for a skater its loop and pace
    private sealed record Person(string Who, int Body, int Anim, double X, double Z, double Y, double LookX, double LookZ, int Loop = -1, int Speed = 0, int Start = 0, int Board = 0);
    private static readonly Person[] Cast =
    {
        // the coach on the lift landing, beside where Twinsen comes in, facing him
        new("Coach", CoachLook, Stand, 14.6, 12.2, ParkDesign.Upper, 12, 10),
        // the skaters: round the plaza (an ollie on its long side), down the rail garden's lanes, round the ledges; carving between the Big
        // Wall and the quarter-pipe facing it, round the pool, carving the vert ramp's flat up its walls
        new("PlazaSkater", 160, Stand, 0, 0, 0, 0, 0, Loop: 0, Speed: 1700, Start: 0, Board: 0),
        new("RailSkater", 162, Stand, 0, 0, 0, 0, 0, Loop: 1, Speed: 1500, Start: 300, Board: 1),
        new("LedgeSkater", 121, Stand, 0, 0, 0, 0, 0, Loop: 2, Speed: 1600, Start: 600, Board: 2),
        new("PitSkater", 161, Stand, 0, 0, 0, 0, 0, Loop: 3, Speed: 1900, Start: 0, Board: 2),
        new("BowlSkater", 163, Stand, 0, 0, 0, 0, 0, Loop: 4, Speed: 1400, Start: 0, Board: 0),
        new("VertSkater", 0, Stand, 0, 0, 0, 0, 0, Loop: 5, Speed: 1900, Start: 500, Board: 1),
        // the people watching: at the temple landing's edge over the steps, on the lift landing's edge, by the moat's bench, by the soda
        // machine; on the Deck over the Big Wall, on the vert ramp's deck (one cheering), by the bowl's bench
        new("TempleWatcher", 161, Stand, 31.0, 8.6, ParkDesign.Upper, 36, 20),
        new("LandingWatcher", 0, Stand, 22.6, 13.4, ParkDesign.Upper, 34, 26),
        new("MoatWatcher", 162, Stand, 31.7, 34.9, ParkDesign.Floor, 37, 28),
        new("SodaWatcher", 121, Stand, 24.4, 43.4, ParkDesign.Floor, 19, 47),
        new("DeckWatcher", 163, Stand, 82.6, 11.0, ParkDesign.Upper, 92, 11),
        new("VertWatcher", 160, Stand, 100.0, 6.55, ParkDesign.Floor + ParkDesign.Vert, 100, 16),
        new("VertCheer", 0, Cheer, 111.5, 6.55, ParkDesign.Floor + ParkDesign.Vert, 109, 16),
        new("BowlWatcher", 161, Stand, 120.9, 47.6, ParkDesign.Floor, 110, 50),
    };

    // ---- the skaters' loops (cells): each in one scene (a loop in the west's x under 64), points along it, an ollie's height at a point
    private sealed record Loop(int Id, List<(double X, double Z, double Hop)> Points);
    private static List<(double, double, double)> Rounded(double x0, double z0, double x1, double z1, double r, int hopSide = -1, double hop = 0)
    {
        // a rectangle with its corners rounded, clockwise seen from above (x east, z south): along its north side east, down its east side,
        // back along its south, up its west; an ollie half way along side hopSide (0 north, 1 east, 2 south, 3 west)
        var pts = new List<(double, double, double)>();
        void Corner(double cx, double cz, double a0)
        {
            for (var k = 0; k <= 2; k++) { var a = a0 + k * Math.PI / 4; pts.Add((cx + r * Math.Cos(a), cz + r * Math.Sin(a), 0)); }
        }
        void Mid(double x, double z, int side) { if (side == hopSide) pts.Add((x, z, hop)); }
        Mid((x0 + x1) / 2, z0, 0);
        Corner(x1 - r, z0 + r, -Math.PI / 2);
        Mid(x1, (z0 + z1) / 2, 1);
        Corner(x1 - r, z1 - r, 0);
        Mid((x0 + x1) / 2, z1, 2);
        Corner(x0 + r, z1 - r, Math.PI / 2);
        Mid(x0, (z0 + z1) / 2, 3);
        Corner(x0 + r, z0 + r, Math.PI);
        return pts;
    }
    private static List<(double, double, double)> Oval(double cx, double cz, double rx, double rz, int n) =>
        Enumerable.Range(0, n).Select(k => { var a = k * 2 * Math.PI / n; return (cx + rx * Math.Cos(a), cz + rz * Math.Sin(a), 0.0); }).ToList();
    private static List<(double, double, double)> PoolLine(double inside, int n)
    {
        // (on rays from the waist's middle, as the pool's model finds its rim)
        var (cx, cz, _) = ParkDesign.Pool[1];
        return Enumerable.Range(0, n).Select(k =>
        {
            double a = k * 2 * Math.PI / n, r0 = 0, r1 = 0;
            for (var r = 0.0; r < 40; r += 0.1) { if (ParkDesign.PoolField((cx + r * Math.Cos(a)) * 512, (cz + r * Math.Sin(a)) * 512) <= inside) { r1 = r; break; } r0 = r; }
            return (cx + (r0 + r1) / 2 * Math.Cos(a), cz + (r0 + r1) / 2 * Math.Sin(a), 0.0);
        }).ToList();
    }
    private static readonly Loop[] Loops =
    {
        // the plaza: between its two flat rails, short of the kicker, an ollie down its east side
        new(0, Rounded(33, 22.5, 41.8, 31.6, 1.5, hopSide: 1, hop: 260)),
        // the rail garden: down the lane between the low rails, a carve up the long quarter-pipe on the south wall, back up the lane
        // between the ledge and the high rail
        new(1, Rounded(35.9, 41, 40.6, 57.0, 1.2, hopSide: 3, hop: 220)),
        // round the ledges: west of the first, east of the high one, past their ends, a carve up the quarter-pipe under the lift landing
        new(2, Rounded(13.8, 16.6, 23.2, 34.6, 1.6, hopSide: 2, hop: 240)),
        // between the Big Wall and the quarter-pipe facing it: carving from one a way up the other
        new(3, Oval(91.5, 16, 4.6, 7, 28)),
        // the pool: round all three lobes a little up its wall (the line 900 in from its rim)
        new(4, PoolLine(900, 36)),
        // the vert ramp: an oval on its flat, up each wall a way at its ends
        new(5, Oval(109, 16, 8.5, 7.6, 28)),
    };

    // ---- the boards: a skateboard's deck (its tails kicked up), trucks and wheels; three decks' colours (an entity of the park's own)
    private const string What = "the skate park's boards";
    private static readonly (int Generic, string Name, (int R, int G, int B) Under)[] BoardLooks =
    {
        (200, "a skateboard with a red deck", (190, 40, 30)), (201, "a skateboard with a blue deck", (40, 80, 180)),
        (202, "a skateboard with a yellow deck", (210, 170, 30)),
    };
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own(byte[] palette) =>
        BoardLooks.Select(b => (b.Generic, b.Name, (Func<byte[], Body>)(h => BuildBoard(h, palette, b.Under)), (short[]?)null));

    // A skateboard along z (its nose at +z), its wheels' foot at y 0: the deck 600 long and 160 wide, its top at 72 (RACESKATE.CPP
    // RACESKATE_RIDER_DECK); the tails kicked up 40 over their last 95; two trucks, four wheels
    private static Body BuildBoard(byte[] header, byte[] palette, (int R, int G, int B) under)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        var m = new CarMesh("a skateboard", new[] { -1 }) { Limit = 1100 };
        Finish grip = new(C(40, 40, 44), 0.8f), deck = new(C(under.R, under.G, under.B), 1), edge = new(C(150, 110, 60), 1),
            steel = new(C(150, 150, 156), 1), wheel = new(C(235, 225, 190), 1);
        const float Half = 300, Kink = 205, W = 80, Top = 72, Thick = 12, Kick = 40;
        // the deck's profile along z: (z, height of its top) -- tail tip, tail kink, nose kink, nose tip
        var along = new (float Z, float Y)[] { (-Half, Top + Kick), (-Kink, Top), (Kink, Top), (Half, Top + Kick) };
        for (var i = 0; i + 1 < along.Length; i++)
        {
            var (za, ya) = along[i];
            var (zb, yb) = along[i + 1];
            // (each piece's width a little less at the tips: rounded ends)
            float wa = i == 0 ? W * 0.8f : W, wb = i == along.Length - 2 ? W * 0.8f : W;
            var up = Vector3.Normalize(new Vector3(0, zb - za, -(yb - ya)));
            Vector3 Ta(float x) => new(x, ya, za);
            Vector3 Tb(float x) => new(x, yb, zb);
            HotelKit.Face(m, grip, up, Ta(-wa), Ta(wa), Tb(wb), Tb(-wb));
            HotelKit.Face(m, deck, -up, Ta(-wa) - up * Thick, Ta(wa) - up * Thick, Tb(wb) - up * Thick, Tb(-wb) - up * Thick);
            HotelKit.Face(m, edge, Vector3.UnitX, Ta(wa), Tb(wb), Tb(wb) - up * Thick, Ta(wa) - up * Thick);
            HotelKit.Face(m, edge, -Vector3.UnitX, Ta(-wa), Tb(-wb), Tb(-wb) - up * Thick, Ta(-wa) - up * Thick);
        }
        // the tips' ends
        foreach (var s in new[] { -1, 1 })
        {
            var (z, y) = (s * Half, Top + Kick);
            var w = W * 0.8f;
            HotelKit.Face(m, edge, new Vector3(0, 0.3f, s), new(-w, y, z), new(w, y, z), new(w, y - Thick, z), new(-w, y - Thick, z));
        }
        // the trucks: a baseplate under the deck, the hanger across, an axle; a wheel each end of it
        foreach (var s in new[] { -1, 1 })
        {
            var z = s * 150f;
            HotelKit.HardBox(m, new(0, Top - Thick - 6, z), new(56, 12, 70), steel);
            HotelKit.HardBox(m, new(0, 34, z), new(120, 16, 26), steel);
            HotelKit.Rod(m, new(-W - 4, 24, z), new(W + 4, 24, z), 5, steel, 4);
            foreach (var x in new[] { -1, 1 })
                HotelKit.Lathe(m, new(x * (W - 14), 24, z), Vector3.UnitX * x, Vector3.UnitY, Vector3.UnitZ,
                    new[] { (0f, 0f), (18f, 0f), (24f, 6f), (24f, 22f), (18f, 28f), (0f, 28f) }, 8, _ => wheel);
        }
        return m.ToBody(header);
    }

    // who says what (the story's: RaceTrackStory.SkatePark) -- scene, actor, who, how near Twinsen is for Action to have a word from them
    public static readonly List<(int Scene, int Actor, string Who, int Reach)> Talkers = new();

    // The people into the park's two scenes (their actors past the hero and the engine's Zoe), and the skate engine's lines for the goals and
    // the skaters; `height` the ground's height at a place (cells)
    public static List<string> Install(string gameDirectory, byte[] palette, Dictionary<int, SceneModel> scenes, Func<double, double, double> height, List<string> log)
    {
        Talkers.Clear();
        var lines = new List<string> { $"skate_goals={GoalVar}" };
        lines.AddRange(Goals.Select(g => FormattableString.Invariant($"skate_goal={g.Kind} {g.A} {g.B}|{g.Trick}|{g.Title}")));
        var (boardEntity, made) = Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own(palette));
        log.Add(made);
        static int Turn(double dx, double dz) => (int)Math.Round(Math.Atan2(dx, dz) * 2048 / Math.PI) & 4095;
        static int U(double cells, int scene) => (int)Math.Round((cells - (scene == ParkIsland.East ? 64 : 0)) * 512);
        int skaters = 0, watchers = 0;
        var riders = new List<string>();
        foreach (var p in Cast)
        {
            var loop = p.Loop >= 0 ? Loops.First(l => l.Id == p.Loop) : null;
            var (x, z) = loop is null ? (p.X, p.Z) : (loop.Points[0].X, loop.Points[0].Z);
            var scene = ParkIsland.SceneOf(x);
            var model = scenes[scene];
            var y = loop is null ? p.Y : height(x, z);
            var a = SceneOps.BlankActor(SceneGame.Lba2, U(x, scene), (int)Math.Round(y), (int)Math.Round(z * 512), Wannie);
            // (the record's body a signed byte, as the game's own scenes have it; nobody in anyone's way -- RACEMOD.CPP RaceMod_NoCollide)
            a.Body = (sbyte)p.Body; a.Anim = p.Anim; a.Flags = 0x1000; a.Armor = RaceTrackStory.WalkOverArmour; a.LifePoints = -1; a.Move = 0;
            a.Beta = loop is null ? Turn(p.LookX - p.X, p.LookZ - p.Z) : 0;
            a.CoulObj = RaceTrackStory.DefaultVoice;
            var actor = SceneOps.AddActor(model, a);
            Talkers.Add((scene, actor, p.Who, loop is null ? NearPerson : NearRider));
            if (loop is null) { watchers++; continue; }
            skaters++;
            var board = -1;
            if (boardEntity >= 0)
            {
                var b = Citadel.CitadelProps.Actor(BoardLooks[p.Board % BoardLooks.Length].Generic, a.X, a.Y, a.Z);
                b.Entity = boardEntity; b.Move = 0; b.Armor = RaceTrackStory.WalkOverArmour;
                board = SceneOps.AddActor(model, b);
            }
            riders.Add(FormattableString.Invariant($"skate_rider={loop.Id} {actor} {board} {p.Speed} {p.Start}"));
        }
        foreach (var group in Loops.GroupBy(l => ParkIsland.SceneOf(l.Points[0].X)))
        {
            lines.Add($"skate_scene={group.Key}");
            foreach (var l in group)
                foreach (var (x, z, hop) in l.Points)
                    lines.Add(FormattableString.Invariant($"skate_path={l.Id} {U(x, group.Key)} {(int)Math.Round(z * 512)}{(hop > 0 ? $" {hop:0}" : "")}"));
        }
        lines.AddRange(riders);
        log.Add($"the skate park's people: the coach and his {Goals.Length} goals (game variable {GoalVar}), {skaters} skaters round {Loops.Length} loops, {watchers - 1} people watching");
        return lines;
    }
}

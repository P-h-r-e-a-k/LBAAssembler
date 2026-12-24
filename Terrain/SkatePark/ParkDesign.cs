using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The Wannies' mine made one skate park (the user, 2026-11-30: "Can you start a full redesign of the Wannie's mines please. We want to turn
// this into a skatepark for Twinsen to use the hoverboard in"; "if we're making one scene 3D let's do that with all scenes and join them
// together into one large open space"): one underground island of two cubes, 128 x 64 cells -- about 92 x 46 m, a cell 0.72 m -- its
// ground the park's floors, tiers, ramps and trenches as the joined plan lays them out (E:/dump/TEMP/nov30/skate/plan_joined.png,
// M4_park_spec.md). x east, z south, in the park's cells from its north-west corner; heights in the game's units.
//   West cube, the street side: 1 the lift landing (upper tier), 2 the temple landing and its door, 3 the Temple Steps (real steps: a
//   model on a bank) down to 4 the plaza,
//   5 the lava moat, 6 the rail garden, 7 the long bank up the west side to the upper tier, 8 the ledges, 9 the mini ramp and its stand
//   (where the park office's gravel was); quarter-pipes at the lanes' ends (Quarters), the snack hatch on the north wall.
//   The join: 10 the junction plaza on the cube edge.
//   East cube, the Pit: 11 the Deck (upper tier), 12 the Big Wall down from it, 13 the vert ramp, 14 the spine, 15 the lava channel,
//   16 the pool, 17 the pit plaza, 18 the Timber Line; a quarter-pipe facing the Big Wall, one at each line's end.
// Rock round the open floor: a low rim all round, the hall's walls and roof over it (ParkModels.Hall), lit by its lamps (ParkLight).
internal sealed class ParkDesign
{
    public const int Width = 128, Depth = 64;
    // the island's cubes: the park's west half and its east, at the Wannies' outside cube's place on the map (scene 99's (8, 8))
    public const int CubeX0 = 8, CubeZ0 = 8;
    // the floor, the trenches' lava under it, the upper tier (5.4 m up: the mine's second room's plateaus over its pit), the vert ramp's
    // coping (4 m), the spine's crest, the bowl's depth
    public const double Floor = 2048, LavaDrop = 512, Upper = Floor + 3840, Vert = 2840, BowlDepth = 1800;
    // the rock: the north and west cliffs' top, the south and east rim's
    // (2026-12-24: the hall's roof, 11.5 m over the floor -- the engine's sky plane, the mine's rock: the north and west walls go up into it)
    public const double Roof = Floor + 8200, CliffTop = Roof + 300, RimTop = Floor + 1400;

    public const int StepCount = 32;
    public const double StepsUnder = 180;
    public enum Kind { Rock, Concrete, Smooth, Deck, Lava, Gravel, Steps, Face }
    // the ground under a vert wall, a cell at a time out from its line: under the model's circle (2,048 round, its foot 4 cells out)
    private static readonly double[] UnderVert = { 1000, 420, 100, -150, -UnderFlat };
    // (and under its flat: the model's own floor slab on it, the ground kept a little below -- level with it, the two flickered in turn)
    public const double UnderFlat = 60;
    // the ground under a quarter-pipe's circle `d` cells out from its wall's line (its circle `radius` round, from the floor): four fifths of
    // the model's height and 100 down -- a straight line between two grid points stays under the circle's bulge -- and the floor past its foot
    private static double UnderQuarter(double d, double radius)
    {
        var u = d * 512;
        if (u >= radius) return 0;
        var h = radius - Math.Sqrt(radius * radius - (radius - u) * (radius - u));
        return Math.Max(-150, 0.8 * h - 100);
    }

    // heights at each vertex (Width + 1 by Depth + 1), each cell's kind
    public readonly double[,] Heights = new double[Width + 1, Depth + 1];
    public readonly Kind[,] Kinds = new Kind[Width, Depth];

    public IEnumerable<(int X, int Z)> Cubes() { yield return (CubeX0, CubeZ0); yield return (CubeX0 + 1, CubeZ0); }

    // ---- the plan's areas (cells: x0, z0, x1, z1) -------------------------------------------------------------------------------
    public static readonly (double X0, double Z0, double X1, double Z1) LiftLanding = (6, 6, 24, 14), TempleLanding = (30, 5, 44, 9),
        TempleSteps = (32, 9, 42, 20), Plaza = (28, 21, 54, 34), LavaMoat = (26, 36, 56, 39), RailGarden = (28, 41, 56, 55),
        LongBank = (8, 14, 12, 54), Ledges = (13, 18, 24, 34), Office = (13, 40, 25, 55), Junction = (56, 22, 72, 40),
        Deck = (66, 5, 84, 20), DeckSouth = (74, 20, 84, 33), BigWall = (84, 6, 90, 33), VertRamp = (98, 7, 120, 25),
        SpineArea = (104, 28, 108, 39), LavaChannel = (74, 41, 122, 44), PitPlaza = (74, 33, 90, 40), TimberLine = (74, 46, 92, 57),
        NorthLedge = (6, 3, 84, 6);
    // the Deck's roll-in (11, 2026-12-03): off the Deck's south edge at its west end, south down into the junction plaza (both in the east
    // cube: a model is drawn in its own cube's scene only) -- a rounded lip RollInLip round, a straight slope at RollInAngle, a curved foot
    // RollInFoot round onto the floor; 6 cells (4.3 m) wide, its sides upright (ParkModels.RollIn). RollInHeight: its surface over the floor
    // `u` units south of the Deck's edge; the ground kept UnderFlat under it.
    public const double RollInAngle = 38, RollInLip = 1536, RollInFoot = 3072;
    private static readonly double RollInTan = Math.Tan(RollInAngle * Math.PI / 180), RollInSin = Math.Sin(RollInAngle * Math.PI / 180),
        RollInCos = Math.Cos(RollInAngle * Math.PI / 180);
    // (the lip's run and drop, the foot's, the straight slope's between them; in all, the roll-in's length)
    private static readonly double RollInLipRun = RollInLip * RollInSin, RollInLipDrop = RollInLip * (1 - RollInCos),
        RollInFootRun = RollInFoot * RollInSin, RollInFootDrop = RollInFoot * (1 - RollInCos),
        RollInSlopeRun = (Upper - Floor - RollInLipDrop - RollInFootDrop) / RollInTan;
    public static readonly double RollInLength = RollInLipRun + RollInSlopeRun + RollInFootRun;
    public static readonly (double X0, double Z0, double X1, double Z1) RollIn = (66, Deck.Z1, 72, Deck.Z1 + RollInLength / 512);
    public static double RollInHeight(double u)
    {
        var h = Upper - Floor;
        if (u <= 0) return h;
        if (u >= RollInLength) return 0;
        if (u <= RollInLipRun) return h - RollInLip + Math.Sqrt(RollInLip * RollInLip - u * u);
        if (u <= RollInLipRun + RollInSlopeRun) return h - RollInLipDrop - (u - RollInLipRun) * RollInTan;
        var back = RollInLength - u;
        return RollInFoot - Math.Sqrt(RollInFoot * RollInFoot - back * back);
    }
    // (the places along it where the lip ends and the foot begins: the model's rows and the engine's banks keep to them)
    public static double RollInSlopeFrom => RollInLipRun;
    public static double RollInSlopeTo => RollInLipRun + RollInSlopeRun;

    // the spine (14, 2026-12-03): two mini quarter-pipes back to back along SpineArea's middle (north-south, across the Pit's way from
    // the pit plaza: a run-up of 30 cells to it -- along the vert ramp it had 5, between the ramp's deck and the lava channel), each a
    // circle of SpineRadius (its 2 cells) stopped short of upright at SpineLip degrees so their copings meet at the crest -- Spine over the
    // floor (1.24 m), Dc apart; a board up one side at speed flies over the crest onto the other (ParkModels.Spine). (It was the ground's
    // own hump, 2 m: too steep to ride)
    public const double SpineRadius = 1024, SpineLip = 82;
    public static readonly double Spine = SpineRadius * (1 - Math.Cos(SpineLip * Math.PI / 180)), SpineDc = SpineRadius * (1 - Math.Sin(SpineLip * Math.PI / 180));
    public static double SpineCrest => (SpineArea.X0 + SpineArea.X1) / 2;

    // the pool is BowlDepth deep, its wall a circle of BowlWall from the flat bottom up to upright and the rest upright to the coping
    public const double BowlWall = 1536;
    // the pool (2026-12-24, in the kidney bowl's place -- ParkModels.Pool): three lobes on a bent line, the deep end's, the waist's and the
    // shallow end's (cells: centre, radius), run into one another over PoolBlend units -- the skate engine's skate_pool, whose sums these
    // are (RACESKATE.CPP PoolField, PoolFrame): the field at a place (the park's units) is how far in from the rim, more or less; the
    // frame its distance in from the rim and the way in.
    public static readonly (double Cx, double Cz, double R)[] Pool = { (101.7, 51.6, 5.1), (107.7, 49.9, 3.8), (113.3, 51.9, 4.2) };
    public const double PoolBlend = 1000, PoolDeck = 2;
    public static double PoolField(double x, double z)
    {
        var best = -1e9;
        for (var i = 0; i < Pool.Length; i++)
        {
            double ox = x - Pool[i].Cx * 512, oz = z - Pool[i].Cz * 512, a = Pool[i].R * 512 - Math.Sqrt(ox * ox + oz * oz);
            if (i == 0) { best = a; continue; }
            var h = Math.Max(PoolBlend - Math.Abs(a - best), 0.0) / PoolBlend;
            best = Math.Max(a, best) + h * h * PoolBlend * 0.25;
        }
        return best;
    }
    public static (double D, double Fx, double Fz) PoolFrame(double x, double z)
    {
        const double e = 4.0;
        double here = PoolField(x, z), gx = (PoolField(x + e, z) - PoolField(x - e, z)) / (2 * e), gz = (PoolField(x, z + e) - PoolField(x, z - e)) / (2 * e);
        var g = Math.Sqrt(gx * gx + gz * gz);
        return g < 0.05 ? (1e6, 1, 0) : (here / g, gx / g, gz / g);
    }
    // where Twinsen comes in from the mine's entrance (its lift), and from the temple's door: cells, and the way he faces (0 south, 1024
    // east, 2048 north): into the park, south. (A scene's start has no heading of its own -- the "skatepark" replay gives its own,
    // RACEGAME.CPP: at the scene's he faced the rock two metres off and rode into it, 2026-12-03)
    public static readonly (double X, double Z, int Beta) FromMine = (12, 10, 0), FromTemple = (37, 7, 0);
    // the doors' cells: the lift back up to the mine's entrance, the temple's
    public static readonly (double X0, double Z0, double X1, double Z1) LiftDoor = (8, 6, 10, 7), TempleDoor = (36, 5, 38, 6);

    // the open floor's outline (cells), the cave's rock outside it
    public static readonly (double X, double Z)[] Outline = { (4, 6), (40, 3), (70, 4), (122, 5), (124, 58), (90, 61), (50, 60), (6, 58) };

    // the quarter-pipes at the lines' ends (2026-12-24: "quarter-pipes and corners at the ends, so a ride never dies against rock") and
    // the mini ramp -- ParkModels.Quarters: the coping's middle and its length (cells), the way its face looks (0 south, 1024 east, 2048
    // north, 3072 west), its circle and its coping's height over the floor (less than the circle: stopped short of upright), its deck.
    // The ones at a line's end go up to upright (as high as their circle, 1.5 to 1.8 m): a board up one comes back down it -- off a lower
    // wall's lip it flew on over the deck and down behind it. Each
    // of concrete, or of plywood on a frame.
    //   The Pit: one facing the Big Wall across four cells of flat, as high as the vert ramp whose west end it closes (a drop down the
    //   Big Wall goes up it into a vert air); one at the east end of the spine's line; one on the south wall where the Deck's roll-in runs out.
    //   The street side: one under the lift landing at the head of the ledges' lane, one under the north ledge east of the Temple Steps,
    //   a long one on the south wall where the rail garden's lines end, one at the long bank's foot; and the mini ramp, of wood, in the south-west corner (0.9 m high,
    //   a circle of 2.2 m, 2.2 m of flat between its walls, 6.5 m wide).
    public sealed record Quarter(string Name, double X, double Z, double Length, int Beta, double Radius, double High, double Deck, bool Wood = false, bool Back = true);
    public const double MiniX0 = 14.5, MiniX1 = 23.5, MiniNorth = 43.0, MiniSouth = 51.5, MiniRadius = 1536, MiniHigh = 880;
    public static readonly double MiniFoot = Math.Sqrt(MiniRadius * MiniRadius - (MiniRadius - MiniHigh) * (MiniRadius - MiniHigh)) / 512;
    public static readonly Quarter[] Quarters =
    {
        new("the quarter-pipe facing the Big Wall", 97.5, 16, 18, 3072, 2414, Vert, 256),
        new("the quarter-pipe at the Pit's east end", 120.6, 33.5, 10, 3072, 1280, 1280, 500),
        // (all of it in the east cube: a shape and its model are one scene's)
        new("the quarter-pipe at the junction's south end", 69, 58.2, 9, 2048, 1280, 1280, 600),
        new("the quarter-pipe under the lift landing", 18.5, 15.6, 10, 0, 1100, 1100, 300),
        new("the quarter-pipe under the north ledge", 50.5, 7.7, 10, 0, 1100, 1100, 300),
        new("the long quarter-pipe on the south wall", 42, 57.7, 27, 2048, 1100, 1100, 600),
        // (where the long bank runs out: the way in from the lift goes down it, and died against the south rock)
        new("the quarter-pipe at the long bank's foot", 10, 57.2, 5, 2048, 1100, 1100, 300),
        new("the mini ramp's north wall", (MiniX0 + MiniX1) / 2, MiniNorth, MiniX1 - MiniX0, 0, MiniRadius, MiniHigh, 700, Wood: true),
        new("the mini ramp's south wall", (MiniX0 + MiniX1) / 2, MiniSouth, MiniX1 - MiniX0, 2048, MiniRadius, MiniHigh, 700, Wood: true),
    };

    public static ParkDesign Build()
    {
        var d = new ParkDesign();
        for (var z = 0; z <= Depth; z++)
            for (var x = 0; x <= Width; x++)
                d.Heights[x, z] = d.HeightAt(x, z);
        for (var z = 0; z < Depth; z++)
            for (var x = 0; x < Width; x++)
                d.Kinds[x, z] = d.KindAt(x + 0.5, z + 0.5);
        return d;
    }

    private static bool In((double X0, double Z0, double X1, double Z1) r, double x, double z) => x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1;
    // (a lava trench's bottom: inside its edges, which stay at the floor)
    private static bool InTrench((double X0, double Z0, double X1, double Z1) r, double x, double z) => x > r.X0 && x < r.X1 && z > r.Z0 && z < r.Z1;
    private static double Smooth(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    // the long bank's height `z` cells down: the upper tier at its north, eased down to the floor at its south (ParkModels' wall follows it)
    public static double LongBankAt(double z) => Lerp(Upper, Floor, Smooth((z - 18) / (LongBank.Z1 - 18)));

    // ---- the hall (2026-12-24): the rock's walls are models, from a low rim of rock round the floor up to the roof -- the ground itself
    // stays low all round, so the game's camera (it lifts itself over ground in its way) looks in from any side through a wall's back.
    // The roof's timbers: beams across the hall along these x, lamps hanging from them; and pillars of rock left standing, floodlights
    // on them (where they look: cells) -- the ground under each a block the board can't climb.
    public const double RimHigh = 1400, WallOut = 0.9, PillarHigh = 1400;
    public static readonly double[] Beams = { 16, 32, 48, 80, 96, 112 };
    public static readonly (double X, double Z, double AimX, double AimZ)[] Pillars =
    {
        (26.5, 20.5, 41, 28), (55.5, 20.5, 45, 30), (26.5, 56.5, 42, 47), (57.5, 56.5, 45, 47), (91.5, 39.5, 100, 31), (121.5, 39.5, 106, 33), (93.5, 58.5, 104, 51),
    };
    // (a lamp hanging from a beam: where, and its height -- 5.3 m over the floor it lights, higher over the vert ramp's airs)
    public static IEnumerable<(double X, double Z, double Y)> HangLamps()
    {
        foreach (var x in Beams)
            foreach (var z in new[] { 11.0, 21, 31, 42.5, 53 })
            {
                if (Inside(x, z) < 2) continue;
                var over = x >= BigWall.X0 && z >= VertRamp.Z0 - 2 && z <= VertRamp.Z1 + 2 ? Floor + 6000 : (OnUpper(x, z) ? Upper : Floor) + 3800;
                yield return (x, z, Math.Min(over, Roof - 1500));
            }
    }
    private static int PillarAt(double x, double z)
    {
        for (var i = 0; i < Pillars.Length; i++)
            if (Math.Abs(x - Pillars[i].X) <= 0.5 && Math.Abs(z - Pillars[i].Z) <= 0.5) return i;
        return -1;
    }

    // how far inside the open floor (cells; negative outside), from the outline's edges
    public static double Inside(double x, double z) => Inside(x, z, out _, out _);
    public static double Inside(double x, double z, out double nearX, out double nearZ)
    {
        var inside = false;
        var best = double.MaxValue;
        nearX = x; nearZ = z;
        for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
        {
            var (xi, zi) = Outline[i]; var (xj, zj) = Outline[j];
            if ((zi > z) != (zj > z) && x < (xj - xi) * (z - zi) / (zj - zi) + xi) inside = !inside;
            double ex = xj - xi, ez = zj - zi, t = Math.Clamp(((x - xi) * ex + (z - zi) * ez) / (ex * ex + ez * ez), 0, 1);
            double dx = x - (xi + t * ex), dz = z - (zi + t * ez);
            var d = Math.Sqrt(dx * dx + dz * dz);
            if (d < best) { best = d; nearX = xi + t * ex; nearZ = zi + t * ez; }
        }
        return inside ? best : -best;
    }

    public double HeightAt(double x, double z)
    {
        var inside = Inside(x, z, out var nx, out var nz);
        // the rock: the cliffs to the north and west, the rim to the south and east (high where the upper tier is near), rising over a
        // cell and a half from the floor's edge
        // (2026-12-24: a rim RimHigh over the floor beside it, all round -- the walls above it are models)
        if (inside < 0.5)
        {
            // (the floor beside it: a cell and two cells in from the outline's nearest point)
            double dx = nx - x, dz = nz - z, d = Math.Sqrt(dx * dx + dz * dz);
            if (inside >= 0 || d < 1e-6) { dx = 0; dz = 0; d = 1; }
            var beside = FloorAt(x, z);
            foreach (var step in new[] { 1.0, 2.0 })
                beside = Math.Max(beside, FloorAt(nx + dx / d * step, nz + dz / d * step));
            return Lerp(FloorAt(x, z), beside + RimHigh, Smooth((0.5 - inside) / 1.5));
        }
        return FloorAt(x, z);
    }
    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    // on the upper tier (the lift landing, the temple landing, the north ledge between them, the Deck)
    public static bool OnUpperTier(double x, double z) => OnUpper(x, z);
    private static bool OnUpper(double x, double z) => In(LiftLanding, x, z) || In(TempleLanding, x, z) || In(NorthLedge, x, z) || In(Deck, x, z) || In(DeckSouth, x, z);

    // the floor's height inside the cave: the tiers, the ramps between them, the trenches, the vert ramp, the spine and the bowl
    public double FloorAt(double x, double z)
    {
        if (PillarAt(x, z) >= 0) return (OnUpper(x, z) ? Upper : Floor) + PillarHigh;
        // the long bank up the west side: the floor at its south end, the upper tier at its north (then the landing)
        if (In(LongBank, x, z)) return LongBankAt(z);
        // the Temple Steps: down from the temple landing to the plaza
        // (2026-12-24: real steps -- ParkModels.TempleSteps, StepCount treads of concrete with their nosings on that line, which is the
        // skate engine's bank; the ground StepsUnder below it, under the treads, from the landing's edge down, and the floor's own under
        // the flight's two side walls)
        if (In(TempleSteps, x, z) && z >= TempleLanding.Z1)
        {
            if (x <= TempleSteps.X0 || x >= TempleSteps.X1) return z > TempleLanding.Z1 ? Floor : Upper;
            return Math.Max(Floor, Lerp(Upper, Floor, (z - TempleSteps.Z0) / (TempleSteps.Z1 - TempleSteps.Z0)) - StepsUnder);
        }
        // the Big Wall: down from the Deck's edge to the pit -- its model (ParkModels: a circle of 6 cells and an upright part) and its
        // skate line the real one; the ground kept under its curve, and the Deck's last cell behind its coping a little down (the model's
        // strip of boards over it, level with the Deck: the two flickered in turn)
        if (x >= BigWall.X0 - 1 && x < BigWall.X0 && z >= BigWall.Z0 && z <= BigWall.Z1) return Upper - UnderFlat;
        if (In(BigWall, x, z)) return Floor + UnderQuarter(x - BigWall.X0, 3072);
        // the roll-in: the ground under its surface between its sides (its upright sides stand on the floor at its edge lines), and under
        // the apron past its foot to the next cell line
        if (x > RollIn.X0 && x < RollIn.X1 && z > RollIn.Z0 && z < RollIn.Z1 + 1) return Floor + RollInHeight((z - RollIn.Z0) * 512) - UnderFlat;
        if (OnUpper(x, z))
        {
            // (the Deck's south arm, down to the junction plaza at its west edge over a cell)
            if (In(DeckSouth, x, z) && !In(Deck, x, z) && x < DeckSouth.X0 + 1) return Lerp(Floor, Upper, x - DeckSouth.X0);
            return Upper;
        }
        // the vert ramp: a quarter-pipe each side of its flat, 4 m to its coping, a deck behind each -- its walls the models'
        // (ParkModels: a circle of 4 cells and an upright part); the ground under them kept under the curve all the way, the straight
        // line between two of its points short of the curve's bulge (else it shows through the model), the wall's line itself well
        // down: the upright part and the deck over it hide the steep step up to the deck behind
        if (In(VertRamp, x, z))
        {
            var d = Math.Min(z - VertRamp.Z0, VertRamp.Z1 - z);
            if (d < UnderVert.Length - 1)
            {
                var i = (int)Math.Floor(d);
                return Floor + Lerp(UnderVert[i], UnderVert[i + 1], d - i);
            }
            return Floor - UnderFlat;
        }
        // (its north deck the ground's too, against the north ledge; under its south deck the floor -- the ground's slope from a raised
        // deck down to the floor lay behind the deck's back panel, but the renderer orders the wall by its origin and drew that slope over
        // the panel in lilac points, seen across the Pit, 2026-12-03; a board on that deck rides the skate engine's own)
        if (In((VertRamp.X0, VertRamp.Z0 - 2, VertRamp.X1, VertRamp.Z0), x, z))
            return Floor + Vert;
        // the spine: the ground under its model -- a straight line from the crest down to a cell out stays under the curves (a chord of
        // the convex circle lies over it: the crest's point only 600 up, the next a little under the floor), none past its ends
        if (x > SpineArea.X0 && x < SpineArea.X1 && z > SpineArea.Z0 && z < SpineArea.Z1)
            return Floor + (Math.Abs(x - SpineCrest) < 0.5 ? 600 : -UnderFlat);
        // the mini ramp's flat: the model's own sheets on it, the ground a little below
        if (x > MiniX0 && x < MiniX1 && z > MiniNorth + MiniFoot && z < MiniSouth - MiniFoot) return Floor - UnderFlat;
        // the trenches of lava: their sides 45 degrees over a cell (a board rides out, with the heat it took: ParkModels.LavaGaps -- a step
        // up out of them threw it off at speed, and steeper they are a wall it can't climb out of), their bottom flat
        if (InTrench(LavaMoat, x, z) || InTrench(LavaChannel, x, z)) return Floor - LavaDrop;
        // the kidney bowl: the ground under its model all down at its bottom, and a quarter cell out past the rim (a straight line from the
        // floor just outside the rim to a point inside stood out through the wall's upright top); under the deck round it UnderFlat down
        // (at the floor, the deck and the ground flickered in turn in teeth). The deck hides the dip; the skate engine's own disc is the
        // floor there. It was upside down: deepest at the rim, a mound in the middle.
        // (2026-12-24: the pool's -- its bottom the ground itself, at its depth; under its deck UnderFlat down)
        var b = PoolField(x * 512, z * 512) / 512;
        if (b > -0.25) return Floor - BowlDepth;
        if (b > -PoolDeck) return Floor - UnderFlat;
        return Floor;
    }

    // The floor's wear at a cell (ParkTiles.Worn: 1 wheel marks along z, 2 along x, 5 both, 3 a stain, 4 a patch): wheel marks where the
    // park's lines run -- into each quarter-pipe and out of it, the run down from the Temple Steps to the kicker, the lanes between the
    // ledges and the rails, the Pit's run from the Big Wall and along the spine's line, round the pool; stains where people stand and
    // things are mended, and one here and there; a patch here and there.
    private static readonly (double X0, double Z0, double X1, double Z1, int Way)[] Lines =
    {
        (33, 20, 41, 33, 1), (35, 39, 39, 44, 1), (28, 52, 56, 56, 1), (13, 16, 24, 24, 1), (45, 8.5, 56, 13, 1), (64, 52, 74, 57, 1), (8, 54, 12, 56, 1),
        (14, 24, 23, 38, 1), (29, 41, 55, 52, 1), (14, 38, 24, 42, 1),
        (90, 7, 93, 25, 2), (92, 29, 104, 39, 2), (108, 29, 119, 38, 2), (74, 34, 90, 39, 2), (56, 24, 74, 38, 2), (44, 22, 54, 33, 2),
        (95, 45, 120, 58, 5), (66, 40, 73, 52, 1),
    };
    public static int WearAt(int x, int z)
    {
        var chance = Noise.Of(x, z, 87);
        foreach (var l in Lines)
            if (x >= l.X0 && x < l.X1 && z >= l.Z0 && z < l.Z1 && chance < (l.Way == 5 ? 0.45 : 0.7))
                return l.Way == 5 ? ((int)(Noise.Of(x, z, 88) * 3) switch { 0 => 1, 1 => 2, _ => 5 }) : l.Way;
        // (by the snack hatch, the repair bench, the stand)
        foreach (var (sx, sz) in new[] { (61.0, 9.0), (57.0, 9.0), (25.0, 47.0), (80.0, 38.0) })
            if (Math.Abs(x + 0.5 - sx) < 2 && Math.Abs(z + 0.5 - sz) < 1.5 && chance < 0.5) return 3;
        var odd = Noise.Of(x, z, 89);
        return odd > 0.975 ? 3 : odd < 0.02 ? 4 : 0;
    }

    public Kind KindAt(double x, double z)
    {
        if (Inside(x, z) < 0.5) return Kind.Rock;
        if (In(LavaMoat, x, z) || In(LavaChannel, x, z)) return Kind.Lava;
        if (In(TempleSteps, x, z) && z > TempleLanding.Z1) return Kind.Steps;
        if (In(LiftLanding, x, z) || In(TempleLanding, x, z) || In(Deck, x, z) || In(DeckSouth, x, z) || In(NorthLedge, x, z)) return Kind.Deck;
        if (In(RollIn, x, z)) return Kind.Smooth;
        if (In(BigWall, x, z) || In(VertRamp, x, z) || In(SpineArea, x, z) || In(LongBank, x, z) || PoolField(x * 512, z * 512) > -256) return Kind.Smooth;
        return Kind.Concrete;
    }
}

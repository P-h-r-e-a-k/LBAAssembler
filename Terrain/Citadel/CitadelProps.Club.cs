using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities, the club under the Emerald Moon's reactor (StellaEntities; the user, 2026-11-11: "Can we make the room actually round
// instead of with a jagged edge"). A scene's bricks are whole cells, so the round room's edge is made of props over Rick's floor tiles,
// each body round the room's middle (its actor stands there), drawn into the backdrop (OBJ_BACKGROUND: everyone is drawn over it, as
// over bricks) and colliding with nothing (ClubBox: its box far over the room) -- the invisible cells of the scene's grid hold Twinsen in:
//   - the wall: Rick's bar's look -- dark stone to ClubStoneTop, a band of white cloud, sky over it to ClubWallTop -- its inside only, round
//     the half of the room the camera looks at (the other half's inside faces away from it, so it isn't drawn: the room open to the
//     camera, as Rick's own); brass lamps along it;
//   - the curb: a low stone step all round the room's edge, over the floor tiles' stepped edge (the floor's cells reach ClubFloorRadius,
//     each a whole cell, so their edge zigzags inside the step's width), its way into the corridor left open.
internal static partial class CitadelProps
{
    public const int ClubWall = 107, ClubCurb = 108;
    // (cells of 512: the wall's inside, the curb's inside and outside, the floor's cells' middles within; the corridor's way in, degrees)
    public const float ClubWallRadius = 19.5f * 512, ClubCurbIn = 18.2f * 512, ClubCurbOut = 19.8f * 512, ClubFloorRadius = 19.0f * 512;
    public const float ClubDoorFrom = -8, ClubDoorTo = 11;
    public const int ClubStoneTop = 1100, ClubWallTop = 3800, ClubCurbHigh = 200;
    // (the night's colours: the sky's darkest blue, the stars white and pale yellow)
    private const int ClubNight = 192, ClubStarWhite = 15, ClubStarYellow = 111;
    // the twinkling stars' yellows (the user, 2026-11-14: "let's turn the stars yellow"): the palette's own yellow and gold, and its golds
    // a step and two down for the glow round them (111 is a pale cream)
    private const int TwinkleYellow = 245, TwinkleGold = 244, TwinkleGlow = 106, TwinkleGlowFar = 104;
    // (the palette: Rick's sky, his clouds' white, the stone's greys, brass and a lamp's glow)
    private const int ClubStone = 50, ClubCurbStone = 52, ClubBrass = 106, ClubGlow = 245;
    // the arc the camera sees the wall's inside along (the room's middle to the wall: x = cos, z = sin of the angle)
    internal const float ClubWallFrom = 128, ClubWallTo = 322;

    // (the actor stands far back in the room's north-west corner, ClubShift from its middle: the engine draws the scene's objects back
    // to front, each piece for the backdrop copied into it as it is drawn -- one drawn after Twinsen took him into the backdrop with it,
    // a second Twinsen left standing where he was as the scene began)
    public const int ClubShiftX = 11264, ClubShiftZ = 15360;
    private static Vector3 ClubAt(float degrees, float radius, float y) =>
        new(ClubShiftX + radius * MathF.Cos(degrees * MathF.PI / 180), y, ClubShiftZ + radius * MathF.Sin(degrees * MathF.PI / 180));
    private static readonly Vector3 ClubMiddle = new(ClubShiftX, 0, ClubShiftZ);

    // The wall, remodelled (2026-12-03, CitadelProps.ClubKit): from the curb up, a dark wood skirting with a rounded top, the stone wainscot
    // in courses of ashlar (each block its own tone of the dark stone, the courses' joints staggered), a wood chair rail with a rounded
    // nose and a brass bead under it, and over it the night (the user, 2026-11-13: "like a night sky, black with stars"). The lamps are a
    // body of their own (ClubLamps), so is the doorways' velvet (ClubDoors): a body has at most 1,100 points.
    public const int ClubRailTop = 1230;
    public static Body BuildClubWall(byte[] header)
    {
        var m = new CarMesh("Stella Entities' wall", new[] { -1 }) { Limit = 1100 };
        const float R = ClubWallRadius;
        const int Steps = 36, StoneSteps = 72;
        // the chair rail and the skirting: profiles down the wall's inside (facing into the hall)
        (float, float)[] rail = { (R, ClubRailTop), (R - 45, 1215), (R - 68, 1175), (R - 60, 1135), (R - 40, 1120), (R - 52, 1098), (R, 1075) };
        ClubArc(m, rail, ClubWallFrom, ClubWallTo, Steps, k => k >= 4 ? ClubBrassF : ClubWoodF);
        (float, float)[] skirting = { (R, 380), (R - 28, 372), (R - 42, 350), (R - 42, ClubCurbHigh - 10) };
        ClubArc(m, skirting, ClubWallFrom, ClubWallTo, Steps, ClubWoodF);
        // the ashlar: three courses between them, the blocks two steps long, each course's joints a step along from the one under it --
        // their points shared (one curved face, lit smoothly round), each block in its own tone of the stone
        var courses = new[] { 1075f, 843f, 612f, 380f };
        var grid = courses.Select(y => Enumerable.Range(0, StoneSteps + 1).Select(j => { m.Light = 0.8f; return m.P(0, ClubAt(ClubWallFrom + (ClubWallTo - ClubWallFrom) * j / StoneSteps, R, y)); }).ToArray()).ToArray();
        int[] tones = { 48, 50, 49, 52, 48, 51, 49, 53 };
        for (var c = 0; c + 1 < courses.Length; c++)
            for (var j = 0; j < StoneSteps; j++)
            {
                var block = (j + c) / 2;
                var h = (uint)(block * 73856093) ^ (uint)(c * 19349663);
                h = (h ^ (h >> 13)) * 1274126177u;
                var hs = new[] { grid[c][j], grid[c][j + 1], grid[c + 1][j + 1], grid[c + 1][j] };
                m.In(hs, tones[(h >> 9) & 7], ClubMiddle + new Vector3(0, (courses[c] + courses[c + 1]) / 2, 0));
            }
        // over the rail, the night: dark sky to the wall's top, unlit, stars scattered over it (the twinkling ones: ClubStar)
        const int NightSteps = 32;
        var step = (ClubWallTo - ClubWallFrom) / NightSteps;
        var low = new int[NightSteps + 1]; var top = new int[NightSteps + 1];
        for (var k = 0; k <= NightSteps; k++)
        {
            low[k] = m.P(0, ClubAt(ClubWallFrom + k * step, R, ClubRailTop));
            top[k] = m.P(0, ClubAt(ClubWallFrom + k * step, R, ClubWallTop));
        }
        var rand = new Random(1996);
        for (var k = 0; k < NightSteps; k++)
        {
            m.In(new[] { low[k], low[k + 1], top[k + 1], top[k] }, ClubNight, ClubMiddle + new Vector3(0, (ClubRailTop + ClubWallTop) / 2f, 0), unlit: true);
            for (var s = 0; s < 1; s++)
            {
                var a = ClubWallFrom + k * step + step * (float)rand.NextDouble();
                var y = ClubRailTop + 250 + (ClubWallTop - ClubRailTop - 400) * (float)rand.NextDouble();
                var size = 14 + 22 * (float)rand.NextDouble();
                var da = ClubDegrees(size, R);
                var colour = rand.Next(3) == 0 ? ClubStarYellow : ClubStarWhite;
                m.In(new[] { m.P(0, ClubAt(a - da, R - 12, y)), m.P(0, ClubAt(a, R - 12, y - size)), m.P(0, ClubAt(a + da, R - 12, y)), m.P(0, ClubAt(a, R - 12, y + size)) },
                     colour, ClubMiddle + new Vector3(0, y, 0), unlit: true);
            }
        }
        return m.ToBody(header);
    }

    // The wall's lamps (ClubLamps, the remodel's own entity -- StellaEntities): the retail bar's globe lamps on brass swan necks, every 30
    // degrees round the wall, over the chair rail -- higher over the bar's back shelves
    public const int ClubLamps = 0;
    public static Body BuildClubLamps(byte[] header)
    {
        var m = new CarMesh("Stella Entities' wall lamps", new[] { -1 }) { Limit = 1100 };
        for (var a = ClubWallFrom + 14; a < ClubWallTo - 8; a += 30)
        {
            var high = a > BarFrom - 3 && a < BarTo + 3 ? 1850f : 1420f;
            ClubOnWall(m, a, ClubWallRadius, () => ClubGlobeLamp(m, high));
        }
        return m.ToBody(header);
    }

    // The curb, remodelled: a step of the dark stone all round the hall's edge, its top polished, its inside edge a rounded brass nosing,
    // open to the corridor; its ends closed
    public static Body BuildClubCurb(byte[] header)
    {
        var m = new CarMesh("Stella Entities' curb", new[] { -1 }) { Limit = 1100 };
        const float I = ClubCurbIn, O = ClubCurbOut, H = ClubCurbHigh;
        // (from the outside's foot up, over the top, down the inside: the solid on the far side of the way it runs)
        (float, float)[] step = { (O, 0), (O, H - 50), (O - 20, H - 12), (O - 60, H), (I + 70, H), (I + 28, H - 6), (I + 4, H - 38), (I, H - 80), (I, 0) };
        Finish F(int k) => k switch { 3 => ClubStoneTopF, 4 or 5 or 6 => ClubBrassF, _ => ClubStoneF };
        float from = ClubDoorTo, to = 360 + ClubDoorFrom;
        ClubArc(m, step, from, to, 60, F);
        ClubArcEnd(m, step, from, -1, ClubStoneF);
        ClubArcEnd(m, step, to, 1, ClubStoneF);
        return m.ToBody(header);
    }

    // The middle of the room (the design: "a raised round wooden stage with three brass poles round the column; a catwalk from backstage to
    // it", "an arc along the south-west wall: a curved counter with stools, a barman, a shelf of bottles behind", "Rick's round green tables"):
    //   - the stage (body 109, into the backdrop as the wall): a wooden round StageRadius across round the reactor's column, StageHigh up on
    //     a red velvet skirt, footlights round its edge; the catwalk north from it to the curb (the backstage door), CatwalkHalf each side
    //     of the room's middle line -- its cells (and the stage's) the grid's invisible solid cells, one layer;
    //   - the reactor's column (110): the moon's reactor coming down through the room onto the stage, glowing green bands between steel
    //     rings, up out of sight -- drawn in its place among the people (they go round it on the stage);
    //   - a brass pole (111), stage to ceiling;
    //   - the bar: its counter in three pieces (112, 116, 117: CounterArc degrees of the curve each, at CounterAt's angles, each body round
    //     its own middle on the curve at CounterMiddle -- turned there already, its actor at beta 0), the shelf of bottles against the
    //     wall behind it (113, into the backdrop), bar stools (115);
    //   - a table (114): Rick's round green card table on its brass foot, three chairs round it.
    public const int ClubStage = 109, ClubColumn = 110, ClubPole = 111, ClubCounter = 112, ClubShelf = 113, ClubTable = 114, ClubBarStool = 115, ClubCounter2 = 116, ClubCounter3 = 117;
    // (the bar round the hall's north-west, its far end just short of the catwalk -- the user, 2026-11-16, "Let's reposition the bar area by
    // sliding it around the room to the left of the catwalk, as a consequence we'll slide the chairs around"; it was 105-165, the south-west)
    public static readonly (int Generic, float Angle)[] CounterAt = { (ClubCounter, 205), (ClubCounter2, 225), (ClubCounter3, 245) };
    // (where the barman stands behind the counter, its last third -- clear of the reactor's column from the camera: RaceTrackStory
    // .StellaEntities; his piece's sort speck is in front of him, CounterBox)
    public const float BarmanAngle = 237, BarmanCells = 16.6f;
    // (StageHigh: about Twinsen's chest -- three layers, 768; it was one, 256: the user, 2026-11-13, "The stage area needs raising to about
    // the height of Twinsen's chest")
    // (the catwalk right up to the wall, under the backstage door: the user, 2026-11-13, "This stage should also go right to the edge of the room")
    public const float StageRadius = 7.5f * 512, StageHigh = 768, CatwalkHalf = 512, CatwalkTo = ClubWallRadius - 40;
    public const float CounterIn = 15.0f * 512, CounterOut = 16.0f * 512, CounterArc = 20, CounterMiddle = 15.5f * 512, ShelfIn = 17.3f * 512, ShelfOut = 17.9f * 512;
    // (195-255, five degrees round from 200-260: its far end's wall, behind the counter, stood a cell from the catwalk, and that cell was
    // filled as a slot -- an invisible wall all along the catwalk's west side north of the bouncer; the user, 2026-11-17, "Twinsen can walk
    // off the catwalk on the side where the stairs are, but is being prevented from dropping off the other side". Two cells of floor now)
    public const float BarFrom = 195, BarTo = 255;
    public const int PoleHigh = 3900, ColumnHigh = 5200;
    private const int ClubWood = 22, ClubWoodLight = 25, ClubVelvet = 68, ClubReactor = 158, ClubSteel = 56, ClubFelt = 133, ClubLeather = 69;

    // The back rooms' doorway (body 201, scene 395 -- the user, 2026-11-18: "Tomorrow we need to update scene 395 where Twinsen gets the
    // private dance on Emerald moon, there's currently no doorway into the scene"): the hall's private doorway again (BuildClubFront's: a
    // dark way in, red curtains drawn back either side, a brass frame), flat on the corridor's west wall at its south end -- the near walls,
    // south and east, are low for the camera, and a door in them would be seen from behind. Faces +x (into the corridor) from x 0, the
    // wall's face; its middle at z 0.
    public const int WingDoorway = 201;
    public static Body BuildWingDoorway(byte[] header)
    {
        var m = new CarMesh("the back rooms' doorway", new[] { -1 }) { Limit = 1100 };
        const float Half = 420, Top = 1900;
        // (remodelled 2026-12-03 as the hall's doorways: built as they are -- x along the wall, z out of it -- then turned to face +x)
        var from = m.Count;
        HotelKit.Unlit(m, ClubDoorway, Vector3.UnitZ, new Vector3(-Half, 0, 20), new Vector3(Half, 0, 20), new Vector3(Half, Top, 20), new Vector3(-Half, Top, 20));
        ClubCurtains(m, Half, 0, Top, 40);
        ClubDoorFrame(m, Half, 0, Top, 30);
        m.MoveFrom(from, v => new Vector3(v.Z, v.Y, -v.X));
        return m.ToBody(header);
    }

    // The stage's brass rail (body 89, into the backdrop with it): round the stage's edge just outside its skirt, StageRailHigh up, on posts --
    // open where the catwalk leaves it (north, 270) -- for the patrons to lean on (the user, 2026-11-13: "perhaps a gold pole running around
    // the edge of the stage for people to lean against")
    public const int ClubRail = 89;
    public const float RailRadius = StageRadius + 90, StageRailHigh = 900, RailGap = 11;
    // (its tube, its steps round, a post every RailPostEvery steps: RACEMOD.CPP occluder= draws them back over an actor beyond it)
    public const int RailTube = 32, RailSteps = 44, RailPostEvery = 4, RailPosts = RailSteps / RailPostEvery + 1;
    public static Body BuildClubRail(byte[] header)
    {
        // (remodelled 2026-12-03: a round tube, lit smoothly round and along, on turned posts, a ball at either end)
        var m = new CarMesh("Stella Entities' stage rail", new[] { -1 }) { Limit = 1100 };
        float from = 270 + RailGap, to = 270 + 360 - RailGap;
        var tube = Enumerable.Range(0, 9).Select(k => { var th = k * MathF.Tau / 8; return (RailRadius + RailTube * MathF.Cos(th), StageRailHigh + RailTube * MathF.Sin(th)); }).ToArray();
        ClubArc(m, tube, from, to, RailSteps, ClubBrassF);
        for (var k = 0; k <= RailSteps; k += RailPostEvery)
            HotelKit.Turned(m, ClubAt(from + (to - from) * k / RailSteps, RailRadius, 0), new[] { (0f, 0f), (75f, 0f), (62f, 35f), (30f, 70f), (22f, 120f), (22f, StageRailHigh - 90), (34f, StageRailHigh - 50), (0f, StageRailHigh) }, 6, ClubBrassF);
        foreach (var a in new[] { from, to }) HotelKit.Orb(m, ClubAt(a, RailRadius, StageRailHigh), 52, ClubBrassF, 8, 4);
        return m.ToBody(header);
    }

    // (remodelled 2026-12-03: the top in planks of two polished woods laid round from the middle, a rounded bullnose edge over a brass band,
    // a skirt of red velvet in soft pleats down to the floor, brass footlights with glowing lenses round the edge; the catwalk decked in
    // planks along it, brass along its edges, the same velvet down its sides)
    public static Body BuildClubStage(byte[] header)
    {
        var m = new CarMesh("Stella Entities' stage", new[] { -1 }) { Limit = 1100 };
        const float R = StageRadius, H = StageHigh, Rim = R - 70;
        // (the catwalk's way off the stage, north: its width of the edge left to it)
        var gap = MathF.Asin((CatwalkHalf + 10) / R) * 180 / MathF.PI;
        float e0 = 270 + gap, e1 = 270 + 360 - gap;
        // the top: planks round from the middle, three rings of them, their ends staggered ring to ring
        const int Sectors = 32;
        float[] radii = { 0, 1250, 2450, Rim };
        m.Light = 1;
        var hub = m.P(0, ClubAt(0, 0, H));
        var rings = radii.Skip(1).Select(r => Enumerable.Range(0, Sectors).Select(k => m.P(0, ClubAt(k * 360f / Sectors, r, H))).ToArray()).ToArray();
        for (var k = 0; k < Sectors; k++)
        {
            var j = (k + 1) % Sectors;
            m.Up(new[] { hub, rings[0][k], rings[0][j] }, k % 2 == 0 ? 20 : 21);
            for (var r = 0; r + 1 < rings.Length; r++)
                m.Up(new[] { rings[r][k], rings[r][j], rings[r + 1][j], rings[r + 1][k] }, (k + r) % 2 == 0 ? 21 : 20);
        }
        // the edge: from the skirt's top up the brass band, over the bullnose, in to the planks
        (float, float)[] edge = { (R - 30, H - 120), (R, H - 110), (R, H - 70), (R + 10, H - 45), (R - 5, H - 8), (R - 35, H), (Rim, H) };
        ClubArc(m, edge, e0, e1, 48, k => k < 2 ? ClubBrassF : ClubWoodF);
        ClubArcEnd(m, edge, e0, -1, ClubWoodF);
        ClubArcEnd(m, edge, e1, 1, ClubWoodF);
        // the skirt: velvet from under the band to the floor in pleats -- every other column further out -- all round but the catwalk's foot
        const int Pleats = 30;
        var cols = 2 * Pleats + 1;
        m.Light = ClubVelvetF.Light;
        var skirtTop = Enumerable.Range(0, cols).Select(j => m.P(0, ClubAt(e0 + (e1 - e0) * j / (cols - 1), R - 30 + (j % 2) * 45, H - 120))).ToArray();
        var skirtFoot = Enumerable.Range(0, cols).Select(j => m.P(0, ClubAt(e0 + (e1 - e0) * j / (cols - 1), R - 30 + (j % 2) * 55, 0))).ToArray();
        for (var j = 0; j + 1 < cols; j++)
            m.Out(new[] { skirtTop[j], skirtTop[j + 1], skirtFoot[j + 1], skirtFoot[j] }, ClubVelvetF.Colour, ClubMiddle + new Vector3(0, H / 2, 0));
        // footlights: a brass cup on the edge, its lens glowing
        for (var k = 0; k < 12; k++)
        {
            var a = 270 + 15 + k * (360 - 30) / 11f;
            var at = ClubAt(a, R - 160, H);
            HotelKit.Turned(m, at, new[] { (0f, 0f), (70f, 0f), (85f, 40f), (75f, 75f) }, 6, ClubBrassF);
            var lens = Enumerable.Range(0, 6).Select(i => m.P(0, at + new Vector3(62 * MathF.Cos(i * MathF.Tau / 6), 70, 62 * MathF.Sin(i * MathF.Tau / 6)))).ToArray();
            var mid = m.P(0, at + new Vector3(0, 80, 0));
            for (var i = 0; i < 6; i++) m.In(new[] { mid, lens[i], lens[(i + 1) % 6] }, ClubGlow, at + new Vector3(0, 2000, 0), unlit: true);
        }
        // the catwalk: north (-z) from inside the stage to the wall -- its deck in planks along it, brass along its edges, velvet down its sides
        float z0 = ClubShiftZ - CatwalkTo, z1 = ClubShiftZ - R + 200, x0 = ClubShiftX - CatwalkHalf, x1 = ClubShiftX + CatwalkHalf;
        HotelKit.Tiles(m, ClubWoodWarmF, Vector3.UnitY, new Vector3(x0, H + 6, z0), new Vector3(x1, H + 6, z0), new Vector3(x1, H + 6, z1), new Vector3(x0, H + 6, z1), 4, 6, (i, j) => (i + j) % 2 == 0 ? 20 : 21);
        foreach (var (x, s) in new[] { (x0, -1f), (x1, 1f) })
        {
            HotelKit.HardBox(m, new Vector3(x + s * 15, H - 50, (z0 + z1) / 2), new Vector3(36, 110, z1 - z0), ClubBrassF);
            HotelKit.Drape(m, new Vector3(x + s * 10, H - 105, z0), new Vector3(x + s * 10, H - 105, z1 - 150), H - 105, 9, 40, new Vector3(s, 0, 0), ClubVelvetF);
        }
        return m.ToBody(header);
    }

    // The steps up onto the catwalk by the backstage door (body 97, into the backdrop as the stage; the user, 2026-11-13: "Let's add a few steps
    // right by the door"): on the catwalk's east side (+x) from its edge out StepsCells cells, between StepsZ0 and StepsZ1 (world cells, the
    // hall's grid) -- six treads down from the catwalk's top to the floor over the grid's slope cells (StellaEntities: a ramp each cell a
    // layer), each tread at the ramp's height in its middle
    public const int ClubSteps = 97, StepsCellX = 25, StepsCells = 3, StepsZ0 = 14, StepsZ1 = 15;
    public static Body BuildClubSteps(byte[] header)
    {
        // (remodelled 2026-12-03: each tread a wooden board with rounded edges over a velvet riser, a brass nosing along its front)
        var m = new CarMesh("Stella Entities' steps", new[] { -1 }) { Limit = 1100 };
        // (the body's frame: the hall's middle at ClubMiddle, as the stage's -- a world place less the actor's, which stands at the hall's
        // middle less ClubShift)
        float worldToBodyX = ClubShiftX - 24 * 512, worldToBodyZ = ClubShiftZ - 32 * 512;
        float x0 = StepsCellX * 512 + worldToBodyX, z0 = StepsZ0 * 512 + worldToBodyZ, z1 = (StepsZ1 + 1) * 512 + worldToBodyZ;
        const int Treads = 6;
        var depth = StepsCells * 512f / Treads;
        for (var j = 0; j < Treads; j++)
        {
            float a = x0 + j * depth, top = StageHigh - StageHigh * (j + 0.5f) / Treads;
            // the tread, the riser under its front down to the next (or the floor), a brass nosing on its front edge
            HotelKit.BevelBox(m, new Vector3(a + depth / 2 + 10, top - 22, (z0 + z1) / 2), new Vector3(depth + 20, 44, z1 - z0), 14, ClubWoodF, ClubWoodWarmF);
            HotelKit.HardBox(m, new Vector3(a + depth / 2, (top - 44) / 2, (z0 + z1) / 2), new Vector3(depth - 10, top - 44, z1 - z0 - 20), ClubVelvetF);
            HotelKit.Rod(m, new Vector3(a + depth + 18, top - 10, z0 + 20), new Vector3(a + depth + 18, top - 10, z1 - 20), 14, ClubBrassF, 4);
        }
        return m.ToBody(header);
    }

    // The lounge round the hall's wall (the user, 2026-11-13: "Let's add some booths around the edge of the room", "chairs that Twinsen can
    // actually sit on perhaps the booths we're adding"): a booth's bench (body 98) -- a leather seat BoothSeat over the floor, its back
    // behind it -- at BoothAngles, BoothCells out, turned to face the hall's middle (its front +z, as an actor's beta 0 looks); the grid's
    // invisible cells under it hold Twinsen on its seat (StellaEntities). The change machine (body 95), against the wall by the bar's end:
    // kashes in, zlitos out, two for one (the user: "a currency change machine ... 2 kashes into 1 zilito").
    public const int ClubBooth = 98, ChangeMachine = 95;
    // The Wannie miner's work glove (body 99), lost in the giant frog's mouth on Wannies Island (RaceTrackStory.Wannies): it was an
    // invisible helper there -- the user, 2026-11-13, "The glove stays invisible in the frog's mouth" -- a big leather glove now, seen
    public const int WannieGloveProp = 99;
    // A two-post car lift (body 94) for the Desert's garage (the user, 2026-11-13: "some of the cars are raised up on car lifts being worked
    // on"): its posts either side of the car (local x), its arms under the car at CarLiftHigh, turned with the car (its front local +z)
    public const int CarLift = 94, CarLiftHigh = 760;
    // (and lowered: its arms on the floor, a car parked over them -- a lift in every racer's bay, the user, 2026-11-16: "Let's add in a car
    // lift for every racer, even if the car isn't on it, they should have one")
    public const int CarLiftDown = 159, CarLiftLow = 90;
    // A twinkling star on Stella Entities' night sky (bodies 93 and 92: bright -- a four-pointed star in a pale halo -- and dim), the two swapped
    // by its track as the candle's flame is: its front +z, towards the hall's middle (RaceTrackStory.StellaLounge)
    public const int ClubStar = 93, ClubStarDim = 92;
    public static Body BuildClubStar(byte[] header) => BuildStar(header, true);
    public static Body BuildClubStarDim(byte[] header) => BuildStar(header, false);
    // (2026-12-09: the star a faceted thing, not a flat cut-out -- eight rays, long and short by turns, each a ridge from the star's
    // raised middle down to its tip with a facet either side, the one a tone lighter than the other, as a cut gem's are; a white-hot
    // bulb domed in its middle; bright, its glow behind it in three rings paling to the star. Unlit: a light is its own colours)
    private static Body BuildStar(byte[] header, bool bright)
    {
        var m = new CarMesh(bright ? "a twinkling star" : "a twinkling star, dim", new[] { -1 });
        float size = bright ? 1f : 45f / 190, proud = bright ? 44 : 12;
        var front = new Vector3(0, 0, 1000);
        if (bright)
        {
            // (its glow: halos round it, a little behind -- the wider the darker)
            const int Sides = 16;
            foreach (var (radius, depth, colour) in new[] { (300f, -12f, TwinkleGlowFar), (236f, -9f, TwinkleGlowFar + 1), (170f, -6f, TwinkleGlow) })
            {
                var halo = Enumerable.Range(0, Sides).Select(k => m.P(0, new Vector3(radius * MathF.Cos(k * 2 * MathF.PI / Sides), radius * MathF.Sin(k * 2 * MathF.PI / Sides), depth))).ToArray();
                var hc = m.P(0, new Vector3(0, 0, depth));
                for (var k = 0; k < Sides; k++) m.In(new[] { hc, halo[k], halo[(k + 1) % Sides] }, colour, front, unlit: true);
            }
        }
        // the rays: tips at 190 (up, down and either side) and 106 (between), the valleys between them at 46
        var apex = m.P(0, new Vector3(0, 0, proud));
        var tips = Enumerable.Range(0, 8).Select(k => { var a = k * MathF.Tau / 8; var r = (k % 2 == 0 ? 190f : 106f) * size; return m.P(0, new Vector3(r * MathF.Sin(a), r * MathF.Cos(a), 0)); }).ToArray();
        var valleys = Enumerable.Range(0, 8).Select(k => { var a = (k + 0.5f) * MathF.Tau / 8; var r = 46f * size; return m.P(0, new Vector3(r * MathF.Sin(a), r * MathF.Cos(a), proud * 0.25f)); }).ToArray();
        for (var k = 0; k < 8; k++)
        {
            var (light, dark) = bright ? (k % 2 == 0 ? (TwinkleYellow, TwinkleGold) : (TwinkleGold, 243)) : (TwinkleGold, 243);
            m.In(new[] { apex, valleys[(k + 7) % 8], tips[k] }, light, front, unlit: true);
            m.In(new[] { apex, tips[k], valleys[k] }, dark, front, unlit: true);
        }
        if (bright)
        {
            // (the bulb: a low dome, white at its crown)
            var ring = m.Loop(0, new Vector3(0, 0, proud * 0.8f), new Vector3(30, 0, 0), new Vector3(0, 30, 0), 8);
            var crown = m.Loop(0, new Vector3(0, 0, proud + 14), new Vector3(17, 0, 0), new Vector3(0, 17, 0), 8);
            for (var k = 0; k < 8; k++) m.In(new[] { ring[k], ring[(k + 1) % 8], crown[(k + 1) % 8], crown[k] }, TwinkleYellow, front, unlit: true);
            m.Cap(crown, m.P(0, new Vector3(0, 0, proud + 20)), 251, Vector3.Zero, unlit: true);
        }
        return m.ToBody(header);
    }
    public static Body BuildCarLift(byte[] header) => CarLiftBody(header, CarLiftHigh);
    public static Body BuildCarLiftDown(byte[] header) => CarLiftBody(header, CarLiftLow);
    // (2026-12-09: a garage's two-post lift -- each post a bevelled yellow column on a bolted base plate, the dark slot its carriage
    // runs in down its inner face, a chrome hydraulic ram up its back; the carriage round the post at the arms' height, two swing arms
    // from it in under the car, a round rubber pad on each arm's end; the beam across the posts' heads with its hazard stripes, the hoses
    // along it; the power unit on the right post, its lever and its button. Its posts, its arms' height and its width as before)
    private static Body CarLiftBody(byte[] header, int CarLiftHigh)
    {
        var m = new CarMesh("a car lift", new[] { -1 }) { Limit = 1100 };
        Finish yellow = new(100, 0.9f), yellowTop = new(102, 0.9f), steel = new(51, 1f), dark = new(49, 0.7f), rubber = new(48, 0.5f), red = new(68, 0.7f);
        float arm = CarLiftHigh - 30;
        foreach (var s in new[] { -1, 1 })
        {
            // the base plate and its bolts, the post
            HotelKit.BevelBox(m, new Vector3(s * 820, 20, 0), new Vector3(340, 40, 400), 10, dark, new Finish(50, 0.8f));
            foreach (var (bx, bz) in new[] { (-130f, -160f), (130f, -160f), (-130f, 160f), (130f, 160f) })
                HotelKit.Orb(m, new Vector3(s * 820 + bx, 40, bz), 16, steel, 5, 2, 0.6f);
            HotelKit.BevelBox(m, new Vector3(s * 820, 40 + 870, 0), new Vector3(150, 1740, 180), 16, yellow, yellowTop);
            // (the slot down its inner face: the carriage's track)
            HotelKit.Face(m, rubber, new Vector3(-s, 0, 0), new Vector3(s * 744, 120, -34), new Vector3(s * 744, 1700, -34), new Vector3(s * 744, 1700, 34), new Vector3(s * 744, 120, 34));
            // the ram up its back: a cylinder, its bright rod out of it up to the head
            HotelKit.Turned(m, new Vector3(s * 820, 40, -122), new[] { (0f, 0f), (34f, 0f), (34f, 20f), (26f, 30f), (26f, 980f), (32f, 990f), (32f, 1030f), (15f, 1040f), (15f, 1690f), (0f, 1690f) }, 5,
                steel);
            // the carriage round the post, the swing arms and their pads
            HotelKit.HardBox(m, new Vector3(s * 800, arm, 0), new Vector3(230, 90, 260), steel, new Finish(53, 0.9f));
            foreach (var f in new[] { -1, 1 })
            {
                Vector3 pivot = new(s * 716, arm, f * 96), pad = new(s * 330, arm, f * 384);
                var along = Vector3.Normalize(pad - pivot);
                var length = (pad - pivot).Length();
                // (a bar built along z, turned to run from the pivot to the pad)
                Placed(m, pivot, Vector3.Cross(Vector3.UnitY, along), Vector3.UnitY, along, () =>
                    HotelKit.BevelBox(m, new Vector3(0, 0, length / 2), new Vector3(84, 50, length), 12, steel, new Finish(53, 0.9f)));
                HotelKit.Turned(m, pad + Vector3.UnitY * 5, new[] { (44f, 0f), (44f, 8f), (62f, 10f), (62f, 20f), (0f, 20f) }, 6, rubber);
            }
        }
        // the beam across the heads: yellow, black stripes down its front, the hose along its back (under the old body's height)
        HotelKit.BevelBox(m, new Vector3(0, 1790, 0), new Vector3(1800, 80, 120), 12, yellow, yellowTop);
        for (var k = -3; k <= 3; k++)
        {
            var x = k * 230f;
            HotelKit.Face(m, rubber, Vector3.UnitZ, new Vector3(x - 70, 1754, 61), new Vector3(x - 10, 1754, 61), new Vector3(x + 70, 1818, 61), new Vector3(x + 10, 1818, 61));
        }
        Tube(m, new[] { new Vector3(-820, 1700, -122), new Vector3(-820, 1790, -100), new Vector3(-700, 1802, -74), new Vector3(700, 1802, -74), new Vector3(820, 1790, -100), new Vector3(820, 1700, -122) }, 10, rubber, 5);
        // the power unit on the right post's outer side: its tank, its motor on top, the lever and the button
        HotelKit.BevelBox(m, new Vector3(930, 1010, 0), new Vector3(110, 300, 150), 14, steel, new Finish(53, 0.9f));
        HotelKit.Turned(m, new Vector3(930, 1160, 0), new[] { (0f, 0f), (46f, 0f), (46f, 110f), (34f, 124f), (0f, 128f) }, 8, dark);
        Tube(m, new[] { new Vector3(950, 960, 76), new Vector3(950, 990, 110), new Vector3(950, 1060, 132) }, 9, steel, 5);
        HotelKit.Orb(m, new Vector3(950, 1072, 136), 20, red, 6, 4);
        HotelKit.Orb(m, new Vector3(930, 1090, 76), 18, red, 6, 3, 0.6f);
        FitInto(m, z: (-430, 430));
        return m.ToBody(header);
    }
    // (2026-12-09: a glove, not a row of blocks -- the hand a rounded pad, four fingers bent a little down to the floor at their tips
    // and the thumb out to the side, each a tube lit smoothly round; padded knuckles across its back; a broad gauntlet cuff, oval,
    // flaring to a rolled hem, a strap round its wrist with a brass buckle. Lying palm down, its fingers to +z, as it lay)
    public static Body BuildWannieGlove(byte[] header)
    {
        var m = new CarMesh("the Wannie's glove", new[] { -1 });
        Finish leather = new(96, 1f), pad = new(98, 0.9f), cuff = new(21, 1f), strap = new(96, 0.6f);
        HotelKit.Cushion(m, new Vector3(0, 58, 10), new Vector3(152, 56, 165), 3f, leather, 12, 6);
        for (var k = 0; k < 4; k++)
        {
            var x = -110 + k * 73f;
            float reach = k is 1 or 2 ? 360 : 338;
            Tube(m, new[] { new Vector3(x, 62, 120), new Vector3(x, 60, 210), new Vector3(x * 1.02f, 50, 290), new Vector3(x * 1.04f, 34, reach - 12) }, 30, leather, 6,
                radius: i => new[] { 31f, 32f, 29f, 24f }[i]);
            // (a knuckle's pad on the hand's back)
            HotelKit.Cushion(m, new Vector3(x, 108, 118), new Vector3(30, 12, 36), 2.5f, pad, 8, 4);
        }
        Tube(m, new[] { new Vector3(118, 52, 0), new Vector3(176, 46, 40), new Vector3(222, 40, 78), new Vector3(246, 34, 112) }, 34, leather, 6, radius: i => new[] { 36f, 36f, 32f, 26f }[i]);
        // the cuff: from the wrist back to its hem, an oval -- wider than it is high
        HotelKit.Lathe(m, new Vector3(0, 70, -120), -Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY * 0.42f, new[]
        {
            (128f, -10f), (140f, 30f), (152f, 90f), (164f, 140f), (166f, 158f), (158f, 170f), (140f, 170f), (140f, 170f), (128f, 130f), (0f, 120f),
        }, 12, k => k >= 7 ? strap : cuff);
        // the strap round the wrist and its buckle on top
        HotelKit.Lathe(m, new Vector3(0, 70, -112), -Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY * 0.42f, new[] { (140f, 0f), (150f, 4f), (152f, 34f), (144f, 40f) }, 12, _ => strap);
        HotelKit.BevelBox(m, new Vector3(40, 134, -130), new Vector3(60, 10, 50), 4, BrassF);
        return m.ToBody(header);
    }
    // (two of them where the bar was, south-west: 185 and 220 were in its way round the north-west)
    public static readonly float[] BoothAngles = { 35, 70, 120, 155, 325 };
    public const float BoothCells = 17.4f, SeatCells = 17.2f, MachineAngle = 94, MachineCells = 17.6f;
    public const int BoothSeat = 512;
    // (a booth, not a bench -- the user, 2026-11-13, "change these chairs for more of a booth ... shaped to allow for the curved room": its seat an
    // arc along the hall's wall BoothArc degrees either side, a high padded back curving with it, high wooden ends; its frame: the actor at
    // the arc's middle, turned to the hall's middle -- +z towards it, the hall's middle BoothCells ahead)
    public const float BoothArc = 6f;
    // (each booth of the hall a body of its own, the same booth -- BoothBody(k), generics BoothBody0 on -- for a box of its own: a speck at its
    // back's outer face, BoothBackOut out from its middle, the way the hall's middle isn't. The engine sorts by the boxes: a booth whose
    // back faces the camera is drawn over Twinsen sat in it, one facing away under him -- the user, 2026-11-17, "Sitting Twinsen should not be
    // visible thorugh the seat". The private room's sofa keeps ClubBooth)
    public const int BoothBody0 = 178;
    private const float BoothBackOut = 420;
    private const short BoothBackHigh = 1350;
    public static int BoothBody(int k) => BoothBody0 + k;
    private static short[]? BoothBox(int generic)
    {
        var k = generic - BoothBody0;
        if (k < 0 || k >= BoothAngles.Length) return null;
        var a = BoothAngles[k] * MathF.PI / 180;
        short x = (short)Math.Round(BoothBackOut * MathF.Cos(a)), z = (short)Math.Round(BoothBackOut * MathF.Sin(a));
        return new short[] { (short)(x - 1), 0, (short)(z - 1), (short)(x + 1), BoothBackHigh, (short)(z + 1) };   // (the back's height: Twinsen sat 512 up was "over" a speck on the floor, the sort's gap in y his)
    }
    public static Body BuildClubBooth(byte[] header)
    {
        // (remodelled 2026-12-03: one profile along the arc -- the back's wooden outside and rounded top, its padded front in vertical
        // channels, the seat cushion with a rolled front, a recessed wooden toe -- and at each end a wooden end panel, high behind and rolled
        // into an arm over the seat)
        var m = new CarMesh("a booth", new[] { -1 }) { Limit = 1100 };
        const float Depth = 560, Back = 140, BackHigh = 1350;
        float r = BoothCells * 512;
        Vector3 At(float th, float rr, float y) { var a = th * MathF.PI / 180; return new Vector3(rr * MathF.Sin(a), y, r - rr * MathF.Cos(a)); }
        Vector3 Out(float th) { var a = th * MathF.PI / 180; return new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)); }
        float inner = r - Depth / 2, outer = r + Depth / 2, backOut = outer + Back;
        const float S = BoothSeat;
        (float, float)[] p =
        {
            (backOut + 12, 0), (backOut + 12, 96), (backOut, 112), (backOut, 800), (backOut + 16, 816), (backOut + 16, 850), (backOut, 866),
            (backOut, BackHigh - 90), (backOut - 22, BackHigh - 15), (backOut - 75, BackHigh + 5), (outer - 5, BackHigh - 25),
            (outer - 32, BackHigh - 130), (outer - 42, 920), (outer - 34, S + 160), (outer - 62, S + 92), (inner + 80, S + 96),
            (inner + 22, S + 72), (inner, S + 22), (inner + 14, S - 40), (inner + 40, 92), (inner + 62, 82), (inner + 62, 0),
        };
        // (the back's outside: a plinth, a dado rail, raised panels under and over it -- seen from the hall's open side)
        const int Plinth = 6;
        Finish F(int k) => k <= 3 + Plinth ? ClubWoodF : k >= 13 + Plinth ? ClubWoodF : ClubLeatherF;
        // (the channels: the back's padded front, every other step pressed in)
        Sweep(m, At, Out, p, -BoothArc, BoothArc, 14, F, (k, j) => k is 5 + Plinth or 6 + Plinth or 7 + Plinth && j % 2 == 1 ? 22 : 0);
        foreach (var th in new[] { -BoothArc * 2 / 3, 0, BoothArc * 2 / 3 })
        {
            var hw = BoothArc * 2 / 3 * MathF.PI / 180 * backOut / 2 - 26;   // (half the arc between panels' middles, less a margin)
            ClubPlace(m, At(th, backOut, 0), Out(th), () =>
            {
                ClubRaised(m, new Vector3(0, 460, 0), hw, 320, 14, 24, ClubWoodF, ClubWoodWarmF);
                ClubRaised(m, new Vector3(0, 1045, 0), hw, 160, 14, 24, ClubWoodF, ClubWoodWarmF);
            });
        }
        foreach (var (th, s) in new[] { (-BoothArc, -1f), (BoothArc, 1f) })
        {
            var a = th * MathF.PI / 180;
            ClubPlace(m, At(th, r, 0), new Vector3(-MathF.Sin(a), 0, MathF.Cos(a)), () =>
            {
                // (z: in from the booth's middle line towards the hall; x: along the arc, the panel standing just past the seat's end)
                HotelKit.BevelBox(m, new Vector3(s * 36, 700, r - (outer + backOut) / 2 + 10), new Vector3(72, 1400, backOut - outer + 60), 22, ClubWoodF);
                HotelKit.BevelBox(m, new Vector3(s * 36, 390, r - (inner + outer) / 2 + 20), new Vector3(72, 780, outer - inner + 40), 28, ClubWoodF, ClubWoodWarmF);
            });
        }
        return m.ToBody(header);
    }
    public static Body BuildChangeMachine(byte[] header)
    {
        // (remodelled 2026-12-03: the casino's machines' look -- a rounded dark-green cabinet on a plinth, brass at its edges, a lit sign over
        // a coin slot and the tray)
        var m = new CarMesh("the change machine", new[] { -1 });
        var green = new Finish(146, 0.9f);
        HotelKit.HardBox(m, new Vector3(0, 40, 0), new Vector3(600, 80, 460), ClubWoodF);
        HotelKit.BevelBox(m, new Vector3(0, 700, 0), new Vector3(560, 1240, 420), 45, green);
        HotelKit.Cushion(m, new Vector3(0, 1320, 0), new Vector3(280, 110, 210), 2.4f, green, 12, 5);
        HotelKit.Unlit(m, ClubNeon, Vector3.UnitZ, new Vector3(-200, 1000, 212), new Vector3(200, 1000, 212), new Vector3(200, 1200, 212), new Vector3(-200, 1200, 212));
        HotelKit.Unlit(m, 47, Vector3.UnitZ, new Vector3(-170, 620, 212), new Vector3(170, 620, 212), new Vector3(170, 880, 212), new Vector3(-170, 880, 212));
        HotelKit.HardBox(m, new Vector3(0, 560, 222), new Vector3(140, 40, 20), ClubBrassF);
        HotelKit.BevelBox(m, new Vector3(0, 330, 250), new Vector3(320, 120, 90), 18, ClubBrassF);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, new Vector3(s * 268, 90, 198), new Vector3(s * 268, 1300, 198), 18, ClubBrassF, 6);
        return m.ToBody(header);
    }

    // a ring of n points round the body's own foot, radius r at height y
    private static int[] ClubRing(CarMesh m, float r, float y, int n) =>
        Enumerable.Range(0, n).Select(k => m.P(0, new Vector3(r * MathF.Cos(k * 2 * MathF.PI / n), y, r * MathF.Sin(k * 2 * MathF.PI / n)))).ToArray();
    private static void ClubSides(CarMesh m, int[] low, int[] high, int colour, bool unlit = false)
    {
        for (var k = 0; k < low.Length; k++)
        {
            var j = (k + 1) % low.Length;
            var c = (m.At(low[k]) + m.At(high[j])) / 2;
            m.Out(new[] { low[k], low[j], high[j], high[k] }, colour, new Vector3(0, c.Y, 0), unlit);
        }
    }

    public static Body BuildClubColumn(byte[] header)
    {
        // (remodelled 2026-12-03: one turned shape, smooth round: a flared steel collar on the stage, then glowing bands -- brighter at their
        // middles -- between rounded steel rings, up out of sight)
        var m = new CarMesh("the moon's reactor column", new[] { -1 }) { Limit = 1100 };
        var profile = new List<(float R, float Y)> { (0, 0), (1060, 0), (1060, 50), (1010, 110), (900, 170), (820, 240), (790, 300) };
        var finishes = new List<Finish> { ClubSteelF, ClubSteelF, ClubSteelF, ClubSteelF, ClubSteelF, ClubSteelF };
        Finish GlowLow = new(156, 0.2f), GlowMid = new(158, 0.15f);
        var y = 300f;
        while (y < ColumnHigh)
        {
            // a glowing band: in from the ring, its middle brightest, out to the next ring
            profile.AddRange(new[] { (700f, y + 20), (690f, y + 160), (690f, y + 400), (700f, y + 540) }); finishes.AddRange(new[] { ClubSteelF, GlowLow, GlowMid, GlowLow });
            y += 540;
            // a steel ring, rounded
            profile.AddRange(new[] { (790f, y + 20), (815f, y + 60), (790f, y + 100) }); finishes.AddRange(new[] { ClubSteelF, ClubSteelF, ClubSteelF });
            y += 100;
        }
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, profile.ToArray(), 16, k => finishes[Math.Min(k, finishes.Count - 1)]);
        return m.ToBody(header);
    }

    public static Body BuildClubPole(byte[] header)
    {
        // (remodelled 2026-12-03: turned brass, smooth: a flanged foot, a collar, the shaft, a capped top)
        var m = new CarMesh("a dancer's pole", new[] { -1 });
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (150f, 0f), (150f, 18f), (120f, 40f), (70f, 55f), (60f, 80f), (45f, 110f), (45f, PoleHigh - 90), (62f, PoleHigh - 60), (62f, PoleHigh - 20), (0f, PoleHigh) }, 10, ClubBrassF);
        return m.ToBody(header);
    }

    // a piece of the bar's counter: CounterArc degrees of the curve round the room's middle at `middle` degrees, round its own middle on
    // the curve at CounterMiddle
    private static float CounterMiddleAngle;
    private static Vector3 Piece(float a, float r, float y)
    {
        float am = CounterMiddleAngle * MathF.PI / 180, ar = (CounterMiddleAngle + a) * MathF.PI / 180;
        return new(r * MathF.Cos(ar) - CounterMiddle * MathF.Cos(am), y, r * MathF.Sin(ar) - CounterMiddle * MathF.Sin(am));
    }
    public static Body BuildClubCounter(byte[] header, float middle)
    {
        // (remodelled 2026-12-03: one profile along the curve -- the barman's side, the polished top with a lip at its back, a padded
        // leather arm rest rolled over the room side, the front, a brass kick plate on a recessed toe -- raised panels along the front, a brass
        // foot rail on brackets)
        CounterMiddleAngle = middle;
        var m = new CarMesh("Stella Entities' bar", new[] { -1 }) { Limit = 1100 };
        const float High = 560, I = CounterIn, O = CounterOut;
        // (the bar's own two ends closed; where it meets the next piece open, each piece reaching JoinOverlap degrees into the next: an end
        // at a join, drawn by whichever piece is drawn later, cut a dark seam down the other's front -- the user, 2026-11-18, "We need to fix
        // the visible cuts in the bar")
        const float JoinOverlap = 0.3f;
        bool first = middle <= CounterAt.Min(c => c.Angle), last = middle >= CounterAt.Max(c => c.Angle);
        float from = -CounterArc / 2 - (first ? 0 : JoinOverlap), to = CounterArc / 2 + (last ? 0 : JoinOverlap);
        Vector3 Out(float a) { var r = (middle + a) * MathF.PI / 180; return new Vector3(MathF.Cos(r), 0, MathF.Sin(r)); }
        (float, float)[] p =
        {
            (O, 0), (O, High - 20), (O + 50, High - 20), (O + 50, High + 22), (O + 35, High + 40), (I - 20, High + 40),
            (I - 45, High + 62), (I - 85, High + 68), (I - 112, High + 48), (I - 120, High + 12), (I - 102, High - 20), (I - 65, High - 32),
            (I - 20, High - 36), (I, High - 52), (I, 125), (I - 28, 110), (I - 28, 72), (I + 22, 62), (I + 22, 0),
        };
        Finish F(int k) => k switch { 4 => ClubWoodWarmF, >= 5 and <= 10 => ClubLeatherF, 14 or 15 or 16 => ClubBrassF, _ => ClubWoodF };
        Sweep(m, Piece, Out, p, from, to, 10, F);
        if (first) SweepEnd(m, Piece, p, from, -1, ClubWoodF);
        if (last) SweepEnd(m, Piece, p, to, 1, ClubWoodF);
        // the raised panels, four along each piece, and the foot rail's brackets between them
        foreach (var a in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
            ClubPlace(m, Piece(a, I, 0), -Out(a), () => HotelKit.BevelBox(m, new Vector3(0, 300, 8), new Vector3(520, 300, 28), 11, new Finish(20, 1f)));
        var tube = Enumerable.Range(0, 7).Select(k => { var th = k * MathF.Tau / 6; return (I - 115 + 26 * MathF.Cos(th), 150 + 26 * MathF.Sin(th)); }).ToArray();
        Sweep(m, Piece, Out, tube, from, to, 10, _ => ClubBrassF);
        foreach (var a in new[] { -5f, 5f }) HotelKit.Rod(m, Piece(a, I - 30, 210), Piece(a, I - 110, 160), 16, ClubBrassF, 4);
        return m.ToBody(header);
    }

    // The back bar (remodelled 2026-12-03): a cabinet against the wall's curve -- a cupboard to counter height, its top a shelf, a mirror over it
    // to a crown moulding, two glass shelves across the mirror, wooden pilasters between its panes. Its bottles are a body of their own
    // (ClubBottles): a body has at most 1,100 points
    public static Body BuildClubShelf(byte[] header)
    {
        var m = new CarMesh("Stella Entities' back bar", new[] { -1 }) { Limit = 1100 };
        const float I = ShelfIn, O = ShelfOut;
        (float, float)[] p =
        {
            (O, 0), (O, 1750), (O - 20, 1800), (I - 60, 1800), (I - 82, 1772), (I - 72, 1735), (I - 30, 1718), (O - 60, 1700),
            (O - 60, 620), (I - 40, 600), (I - 52, 585), (I - 52, 85), (I - 30, 72), (I - 30, 0),
        };
        Finish F(int k) => k switch { 7 => new Finish(185, 0.7f), 8 => new Finish(19, 1f), _ => ClubWoodF };
        ClubArc(m, p, BarFrom, BarTo, 24, F);
        ClubArcEnd(m, p, BarFrom, -1, ClubWoodF);
        ClubArcEnd(m, p, BarTo, 1, ClubWoodF);
        // the glass shelves: thin, their edges catching the light
        foreach (var y in new[] { 980f, 1340f })
            ClubArc(m, new[] { (O - 60, y - 18), (I - 10, y - 18), (I - 18, y + 2), (O - 60, y + 2) }, BarFrom, BarTo, 24, _ => new Finish(183, 0.55f));
        // the pilasters between the mirror's panes
        for (var a = BarFrom + 7.5f; a < BarTo - 3; a += 7.5f)
            ClubPlace(m, ClubAt(a, O - 60, 0), -ClubAt(a, 1, 0) + ClubMiddle, () => HotelKit.HardBox(m, new Vector3(0, 1160, 22), new Vector3(90, 1080, 44), ClubWoodF));
        return m.ToBody(header);
    }

    // The back bar's bottles (ClubBottles, the remodel's own entity -- StellaEntities): three shapes turned smooth, in the glass colours, along
    // the cupboard's top and the two glass shelves
    public const int ClubBottles = 2;
    public static Body BuildClubBottles(byte[] header)
    {
        var m = new CarMesh("Stella Entities' bottles", new[] { -1 }) { Limit = 1100 };
        (float R, float Y)[][] shapes =
        {
            new[] { (40f, 0f), (42f, 150f), (18f, 195f), (14f, 245f), (0f, 250f) },
            new[] { (52f, 0f), (54f, 165f), (22f, 192f), (16f, 228f), (0f, 232f) },
            new[] { (56f, 0f), (60f, 88f), (30f, 120f), (18f, 160f), (0f, 165f) },
        };
        Finish[] glass = { new(132, 0.8f), new(100, 0.9f), new(68, 0.9f), new(185, 0.7f), new(196, 0.8f), new(133, 0.8f), new(101, 0.9f) };
        var k = 0;
        foreach (var y in new[] { 600f, 982f, 1342f })
            for (var a = BarFrom + 2.2f; a < BarTo - 1.5f; a += 3.6f, k++)
            {
                var at = ClubAt(a + (k % 3) * 0.6f, (ShelfIn + ShelfOut) / 2 - 40, y);
                HotelKit.Turned(m, at, shapes[(k * 7 + (int)(y / 300)) % 3], (k % 3) == 1 ? 4 : 6, glass[(k * 5 + 3) % glass.Length], k * 0.37f);
            }
        return m.ToBody(header);
    }

    // (remodelled 2026-12-03: a round table on a turned brass pedestal, its green felt in a rolled wooden rim; three cream leather club
    // armchairs round it -- the retail office's: a deep base, a seat cushion, a padded back and rolled arms -- facing it)
    public static Body BuildClubTable(byte[] header)
    {
        var m = new CarMesh("Rick's card table", new[] { -1 }) { Limit = 1100 };
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (240f, 0f), (235f, 18f), (160f, 40f), (70f, 70f), (50f, 110f), (46f, 400f), (70f, 425f), (110f, 435f) }, 8, ClubBrassF);
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (110f, 435f), (440f, 442f), (463f, 460f), (458f, 480f), (432f, 492f), (408f, 485f), (0f, 483f) }, 16,
            k => k == 5 ? ClubFeltF : ClubWoodWarmF);
        var cream = new Finish(41, 0.55f);
        for (var c = 0; c < 3; c++)
        {
            var a = (c * 120f + 28.6f) * MathF.PI / 180;
            var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            // (built facing +z, then turned to face the table)
            ClubPlace(m, dir * 680, -dir, () =>
            {
                HotelKit.Cushion(m, new Vector3(0, 140, -10), new Vector3(205, 140, 195), 5, cream, 12, 5);
                HotelKit.Cushion(m, new Vector3(0, 318, 25), new Vector3(160, 42, 160), 3, cream, 12, 5);
                HotelKit.Cushion(m, new Vector3(0, 470, -160), new Vector3(205, 210, 58), 3, cream, 12, 5);
                foreach (var s in new[] { -1f, 1f }) HotelKit.Cushion(m, new Vector3(s * 180, 380, 0), new Vector3(48, 100, 195), 3, cream, 10, 5);
            });
        }
        return m.ToBody(header);
    }

    // (remodelled 2026-12-03: a turned brass pedestal on a domed foot, a foot ring, a round leather seat)
    public static Body BuildClubBarStool(byte[] header)
    {
        var m = new CarMesh("a bar stool", new[] { -1 });
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (175f, 0f), (175f, 14f), (150f, 28f), (70f, 48f), (42f, 80f), (38f, 480f), (55f, 520f), (120f, 545f), (130f, 556f) }, 10, ClubBrassF);
        var ring = Enumerable.Range(0, 7).Select(k => { var th = k * MathF.Tau / 6; return (130 + 18 * MathF.Cos(th), 200 + 18 * MathF.Sin(th)); }).ToArray();
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, ring, 10, _ => ClubBrassF);
        foreach (var k in new[] { 0, 1, 2 }) HotelKit.Rod(m, new Vector3(0, 200, 0), new Vector3(130 * MathF.Cos(k * MathF.Tau / 3), 200, 130 * MathF.Sin(k * MathF.Tau / 3)), 10, ClubBrassF, 4);
        HotelKit.Cushion(m, new Vector3(0, 602, 0), new Vector3(178, 48, 178), 2.6f, ClubLeatherF, 12, 5);
        return m.ToBody(header);
    }

    // The back wall's front (body 118, into the backdrop with the wall): the club's name over the catwalk -- "Stella Entities" (the user,
    // 2026-11-11), pink neon letters on a dark board along the wall -- the backstage door at the catwalk's end (a dark doorway between red
    // velvet curtains, a brass frame) and the office's door further round (Rick's office's teal, a brass handle).
    // (the name's board a body of its own, 119, drawn before it: in one body the renderer's polygon sort put pieces of the board over
    // letters -- STELLA's E lost its bars)
    public const int ClubFront = 118, ClubBoard = 119;
    // (the private rooms' doorway left of the bar, as the camera sees it, and the office's door right beside it, between it and the bar --
    // the user, 2026-11-17: "Let's have the entrance to the private show area to the left of the bar here guarded by a bouncer" + "Let's have
    // the bosses office door immediately to the right of the private show area"; the office's was at 304, across the hall)
    public const float BackstageAt = 270, OfficeAt = 187, PrivateAt = 177;
    private const int ClubNeon = 79, ClubBoardColour = 49, ClubDoorway = 49, ClubTeal = 150;
    private const string ClubName = "STELLA ENTITIES";
    // a 5 x 7 letter's rows, top first ('#' lit)
    private static readonly Dictionary<char, string[]> ClubFont = new()
    {
        ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
        ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
        ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
        ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
        ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
        ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
    };

    public static Body BuildClubFront(byte[] header) => BuildClubFront(header, false);
    public static Body BuildClubBoard(byte[] header) => BuildClubFront(header, true);
    // the name: Pixel units a dot of the 5 x 7 letters, along the wall from its middle at BackstageAt, Line high
    private const float NamePixel = 66, NameLine = 2250;
    private static float NameWidth => ClubName.Length * 6 * NamePixel - NamePixel;
    private static float NameAngle(float along) => BackstageAt + ClubDegrees(along - NameWidth / 2, ClubWallRadius - 40);
    // (remodelled 2026-12-03: the board a dark panel in a rounded brass frame; the name in glowing pink neon tubes along the letters'
    // strokes; the doorways' openings dark in the wall -- their velvet, frames and the office's door are ClubDoors, drawn after this)
    private static Body BuildClubFront(byte[] header, bool board)
    {
        var m = new CarMesh(board ? "Stella Entities' name's board" : "Stella Entities' name and doorways", new[] { -1 }) { Limit = 1100 };
        const float R = ClubWallRadius;
        if (board)
        {
            float a0 = NameAngle(-2.5f * NamePixel), a1 = NameAngle(NameWidth + 2.5f * NamePixel);
            float bot = NameLine - 2 * NamePixel, top = NameLine + 9 * NamePixel;
            (float, float)[] profile = { (R - 10, top + 50), (R - 40, top + 42), (R - 62, top + 15), (R - 58, top - 20), (R - 38, top - 30), (R - 38, bot + 30), (R - 58, bot + 20), (R - 62, bot - 15), (R - 40, bot - 42), (R - 10, bot - 50) };
            ClubArc(m, profile, a0, a1, 16, k => k is 4 ? new Finish(48, 0.5f) : ClubBrassF);
            ClubArcEnd(m, profile, a0, -1, ClubBrassF);
            ClubArcEnd(m, profile, a1, 1, ClubBrassF);
            return m.ToBody(header);
        }
        // the name's strokes: each letter's runs of lit dots across, down and on the slant (a slant only where neither the dot beside nor
        // the dot below carries the stroke on), each a neon tube from dot to dot
        foreach (var (c, (x0, y0), (x1, y1)) in NameStrokes())
        {
            float u0 = c * 6 * NamePixel + (x0 + 0.5f) * NamePixel, u1 = c * 6 * NamePixel + (x1 + 0.5f) * NamePixel;
            float h0 = NameLine + (6.5f - y0) * NamePixel, h1 = NameLine + (6.5f - y1) * NamePixel;
            NeonTube(m, ClubAt(NameAngle(u0), R - 80, h0), ClubAt(NameAngle(u1), R - 80, h1));
        }
        // the doorways: dark openings in the wall, the backstage one from the catwalk's top, the private rooms' from the floor
        const float DoorTop = 1900;
        void Opening(float at, float half, float y0) =>
            m.In(new[] { m.P(0, ClubAt(at - ClubDegrees(half, R), R - 15, y0)), m.P(0, ClubAt(at + ClubDegrees(half, R), R - 15, y0)), m.P(0, ClubAt(at + ClubDegrees(half, R), R - 15, DoorTop)), m.P(0, ClubAt(at - ClubDegrees(half, R), R - 15, DoorTop)) },
                 ClubDoorway, ClubMiddle + new Vector3(0, DoorTop / 2, 0), unlit: true);
        Opening(BackstageAt, CatwalkHalf + 60, StageHigh);
        Opening(PrivateAt, 420, 0);
        return m.ToBody(header);
    }
    // (the letter, its stroke's first dot and last: column, row from the top)
    private static IEnumerable<(int Letter, (int X, int Y) A, (int X, int Y) B)> NameStrokes()
    {
        for (var c = 0; c < ClubName.Length; c++)
        {
            if (!ClubFont.TryGetValue(ClubName[c], out var rows)) continue;
            // (the N's two uprights and one long slant, not the dots' steps)
            if (ClubName[c] == 'N')
            {
                yield return (c, (0, 0), (0, 6)); yield return (c, (4, 0), (4, 6)); yield return (c, (0, 0), (4, 6));
                continue;
            }
            bool Lit(int x, int y) => x >= 0 && x < 5 && y >= 0 && y < 7 && rows[y][x] == '#';
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (1, 1), (-1, 1) })
                for (var y = 0; y < 7; y++)
                    for (var x = 0; x < 5; x++)
                    {
                        // (a run starts at a lit dot whose dot before it along this way isn't part of the same run)
                        bool Step(int px, int py) => Lit(px, py) && Lit(px + dx, py + dy) && (dx == 0 || dy == 0 || (!Lit(px + dx, py) && !Lit(px, py + dy)));
                        if (!Step(x, y) || Step(x - dx, y - dy)) continue;
                        int ex = x, ey = y;
                        while (Step(ex, ey)) { ex += dx; ey += dy; }
                        yield return (c, (x, y), (ex, ey));
                    }
            // (a dot on its own: a short tube across it)
            for (var y = 0; y < 7; y++)
                for (var x = 0; x < 5; x++)
                    if (Lit(x, y) && !new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) }.Any(d => Lit(x + d.Item1, y + d.Item2)))
                        yield return (c, (x, y), (x, y));
        }
    }
    // A neon tube from a to b (in front of the wall): four long faces round it, the two towards the hall glowing -- the upper the brighter --
    // its ends carried a tube's width on so the strokes meet
    private static void NeonTube(CarMesh m, Vector3 a, Vector3 b)
    {
        const float Rr = 24;
        var mid = (a + b) / 2;
        var toward = Vector3.Normalize(new Vector3(ClubShiftX - mid.X, 0, ClubShiftZ - mid.Z));
        var d = b - a;
        var along = d.Length() < 1 ? Vector3.Normalize(Vector3.Cross(Vector3.UnitY, toward)) : Vector3.Normalize(d);
        a -= along * Rr; b += along * Rr;
        var up = Vector3.Normalize(Vector3.Cross(toward, along));
        if (up.Y < 0 || (MathF.Abs(up.Y) < 0.01f && Vector3.Dot(up, Vector3.UnitY) < 0)) up = -up;
        Vector3[] ring = { toward * Rr, up * Rr, -toward * Rr, -up * Rr };
        var ha = ring.Select(o => m.P(0, a + o)).ToArray();
        var hb = ring.Select(o => m.P(0, b + o)).ToArray();
        int[] colour = { ClubNeon, ClubNeon - 4, ClubNeon - 6, ClubNeon - 2 };
        for (var k = 0; k < 4; k++)
        {
            var j = (k + 1) % 4;
            var facing = (ring[k] + ring[j]) / 2;
            m.In(new[] { ha[k], ha[j], hb[j], hb[k] }, colour[k], mid + facing * 40, unlit: true);
        }
    }

    // The doorways' velvet and frames and the office's door (ClubDoors, the remodel's own entity -- StellaEntities), over the front's dark
    // openings: the backstage doorway at the catwalk's end and the private rooms' doorway each between red velvet curtains tied back to
    // their posts under a scalloped pelmet, in a moulded brass frame; the office's door a panelled wooden door (the retail office's), its
    // brass knob and plate, in the same brass frame
    public const int ClubDoors = 1;
    public static Body BuildClubDoors(byte[] header)
    {
        var m = new CarMesh("Stella Entities' doorways", new[] { -1 }) { Limit = 1100 };
        const float R = ClubWallRadius, DoorTop = 1900, OfficeTop = 1700, OfficeHalf = 420;
        ClubOnWall(m, BackstageAt, R, () => { ClubCurtains(m, CatwalkHalf + 60, StageHigh, DoorTop, 40); ClubDoorFrame(m, CatwalkHalf + 60, StageHigh, DoorTop, 30); });
        ClubOnWall(m, PrivateAt, R, () => { ClubCurtains(m, 420, 0, DoorTop, 40); ClubDoorFrame(m, 420, 0, DoorTop, 30); });
        ClubOnWall(m, OfficeAt, R, () =>
        {
            HotelKit.BevelBox(m, new Vector3(0, OfficeTop / 2, 30), new Vector3(2 * OfficeHalf, OfficeTop, 50), 22, ClubWoodWarmF);
            HotelKit.BevelBox(m, new Vector3(0, 1110, 66), new Vector3(560, 720, 24), 14, new Finish(22, 1f));
            HotelKit.BevelBox(m, new Vector3(0, 400, 66), new Vector3(560, 430, 24), 14, new Finish(22, 1f));
            HotelKit.HardBox(m, new Vector3(310, 820, 60), new Vector3(70, 200, 12), ClubBrassF);
            HotelKit.Orb(m, new Vector3(310, 820, 100), 38, ClubBrassF, 8, 4);
            ClubDoorFrame(m, OfficeHalf, 0, OfficeTop, 30);
        });
        return m.ToBody(header);
    }

    // The club's round pieces: no box Twinsen meets (the room's invisible cells hold him in) -- a speck on the floor at the actor, far back
    // in the room's corner outside it: the engine sorts what it draws by the boxes, back to front, so they are drawn first (a box high
    // over the room was "in front" of Twinsen, and he went into the backdrop with them)
    // (and the bar's counter pieces, a speck at their middles: a curved piece's own box was a square round it, the stools and the floor
    // in front of the bar inside it -- Twinsen pushed away from the bar; the grid's invisible cells along the curve are the counter's)
    public static short[]? ClubBox(int generic) => generic switch
    {
        ClubCounter or ClubCounter3 => CounterBox(CounterAt.First(c => c.Generic == generic).Angle),
        ClubCounter2 => new short[] { -1, 0, -1, 1, 1, 1 },   // (the middle piece's at its middle, as it was: the barman behind it, kept behind it)
        >= BoothBody0 and < BoothBody0 + 5 => BoothBox(generic),
        ClubWall or ClubCurb or ClubStage or ClubRail or ClubShelf or ClubFront or ClubBoard or ClubSteps => new short[] { -1, 0, -1, 1, 1, 1 },
        _ => null,
    };
    // A counter piece's speck: not at its middle -- the engine sorts by the boxes' gaps on each axis, and Twinsen at the bar's end in front of
    // the piece was far enough along it from its middle to be "behind" it, the bar drawn over him and his feet showing under it (the user,
    // 2026-11-14: "Twinsen still gets hidden by the end of the bar, which appears to be floating in the air"). At a corner of the piece's
    // footprint instead: the far one (-x -z, away from the camera) for a piece whose room side faces the camera -- Twinsen, always on the
    // room side (the barman's side shut), in front of it wherever he stands by it -- and the near one (+x +z) for a piece whose room side
    // faces away, in front of him when he is at its room side, yet behind him past its end. On the barman's side either way: nothing meets it.
    // (the two end pieces only: the bar's ends are where he stands beside a piece far from its middle)
    private static short[] CounterBox(float middle)
    {
        float mx = CounterMiddle * MathF.Cos(middle * MathF.PI / 180), mz = CounterMiddle * MathF.Sin(middle * MathF.PI / 180);
        var xs = new List<float>(); var zs = new List<float>();
        for (var a = middle - CounterArc / 2; a <= middle + CounterArc / 2 + 0.01f; a += CounterArc / 8)
            foreach (var r in new[] { CounterIn, CounterOut })
            {
                xs.Add(r * MathF.Cos(a * MathF.PI / 180) - mx);
                zs.Add(r * MathF.Sin(a * MathF.PI / 180) - mz);
            }
        // (the piece the barman stands behind: its speck in the counter right in front of him -- at the far corner he was on the camera's
        // side of it and drawn over the bar, the user, 2026-11-17: "he should be behind the bar". The room side, anywhere along the piece
        // and past its end, is still well on the camera's side of that point)
        if (MathF.Abs(BarmanAngle - middle) <= CounterArc / 2)
        {
            var bx = (short)Math.Round(CounterMiddle * MathF.Cos(BarmanAngle * MathF.PI / 180) - mx);
            var bz = (short)Math.Round(CounterMiddle * MathF.Sin(BarmanAngle * MathF.PI / 180) - mz);
            return new short[] { (short)(bx - 1), 0, (short)(bz - 1), (short)(bx + 1), 1, (short)(bz + 1) };
        }
        // (the room side, towards the room's middle, -(cos, sin): facing the camera (+x +z) when cos + sin is under 0)
        var roomAway = MathF.Cos(middle * MathF.PI / 180) + MathF.Sin(middle * MathF.PI / 180) > 0.1f;
        var x = (short)Math.Round(roomAway ? xs.Max() : xs.Min());
        var z = (short)Math.Round(roomAway ? zs.Max() : zs.Min());
        return new short[] { (short)(x - 1), 0, (short)(z - 1), (short)(x + 1), 1, (short)(z + 1) };
    }
}

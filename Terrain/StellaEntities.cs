using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Stella Entities, the club under the Emerald Moon's reactor (docs/LBRA_STRIP_JOINT_DESIGN.md; the user, 2026-11-11: "a hidden elevator
// inside Baldino's cell in the corner immediately to the left of the door, that takes us down to a corridor that then takes us left into
// the area under the giant reactor that's on the moon, as a result the strip joint should be roughly circular"; "Twinsen can access this
// area at any time whilst on Emerald moon"). The build's side, first part: the room itself and the way down.
//   - a new interior scene (Scene: a slot past 255 -- every one under it is the game's or another part of the build's; door zones name
//     it, which the engine takes whole, and saves keep the scene as a long), of Rick's bar's own block library (scene 136, Otringal):
//     the round hall (Radius cells round Centre), the corridor east of it, the lift's foot at its end; Rick's octagon floor tiles (block
//     67) over all of it; walls where the camera looks at them -- the north and west sides -- as Rick's own walls are, column for column
//     (a north wall's cells copied from his north wall, x 38-40 at z 12, a west wall's from his west wall, x 17 at z 36-47 -- each layer
//     at its own repeat: his walls' blocks repeat every 3 or 4 cells); the south and east rims a low stone wall (his walls' foot, block
//     19), which the camera sees over;
//   - Baldino's old cell (scene 54): a door zone in its corner just left of its door, hidden from the camera behind the pillar beside it
//     (cells x 32-33, z 31-32: the corner the user confirmed) -- the hidden lift, down into the new scene's lift foot; and from there a
//     door zone back up, beside where he arrives.
// Still to come (the design's next parts): the stage round the reactor's column, its poles, the catwalk, the bar, the office, backstage,
// the sign; the bouncers and the performers.
internal static class StellaEntities
{
    public const int Scene = 390, Cell = 54, RickBar = 136, MoonIsland = 3;
    // (1 while the player playing is 18 or more -- RACEMOD.CPP adult_var=, the race game's player's date of birth: the lift down from the
    // cell stays shut to a younger one, nothing else changes; the user, 2026-11-13)
    public const int AdultVar = 128;
    // the hall: round, its middle and radius (cells); the corridor (x, z); the lift's foot
    // (the hall's floor: the cells whose middles are within the props' floor radius -- CitadelProps.Club: the round wall and the curb
    // over the floor's stepped edge; inside the curb a ring of invisible solid cells, RingFrom out, ring layers high, holds Twinsen
    // off the curb, open where the corridor comes in)
    private const double CentreX = 24, CentreZ = 32, Radius = Citadel.CitadelProps.ClubFloorRadius / 512.0, RingFrom = 18.6;
    // (the ring of invisible cells inside the curb up to the wall's top, 3,800 -- at 5 (1,536) a jump at the wall landed Twinsen on top of them,
    // hanging in front of the wall in his fall: the user, 2026-11-13, "Jumping towards the edge of the wall leaves twinsen stuck in a falling animation")
    private const int RingTop = Citadel.CitadelProps.ClubWallTop / 256;
    // (the stage's cells: any part within StageCells of the hall's middle -- Twinsen, stopped about half a cell off the cells, then stays just off the round's edge (7.5) all round, never in its skirt; the catwalk's, x
    // CatwalkX0-X1 north of the middle)
    private const double StageCells = 7.0;
    private const int CatwalkX0 = 23, CatwalkX1 = 24;
    // (the catwalk's first x, and where its cells end by the backstage door -- the ring of invisible cells from RingFrom: the backstage
    // door's zone, RaceTrackStory.StellaEntities)
    public const int CatwalkX0World = CatwalkX0 * 512;
    public static readonly int CatwalkEndZ = (int)Math.Round(CentreZ * 512 - RingFrom * 512);
    // (how far back along the catwalk from its end the backstage door's zone reaches: RaceTrackStory.StellaEntities; the way back out of
    // backstage puts Twinsen past it, StellaRooms)
    public const int BackstageZoneDeep = 860;
    // the poles round the column (degrees, the room's middle to them: x = cos, z = sin -- all on the audience's side of it, the camera's:
    // one behind it was drawn over it), the tables', the stools'
    private static readonly float[] PoleAngles = { 10, 60, 110 }, TableAngles = { 20, 60, 125, 170, 305, 335 };
    internal const float PoleCells = 5; private const float TableCells = 11.5f, StoolCells = 14.2f;
    private const int CorridorX0 = 43, CorridorX1 = 56, CorridorZ0 = 30, CorridorZ1 = 34;
    private const int FootX0 = 55, FootX1 = 60, FootZ0 = 26, FootZ1 = 34;
    // the floor's layer (Rick's), its tile (3 x 1 x 3) and where its 3 x 3 repeats from
    private const int FloorLayer = 0, Tile = 67;
    // Rick's walls: his north wall's columns (x 38-40, z 12) and his west wall's (x 17, z 36-47), each layer's repeat; the low wall's block
    private static readonly (int X, int Z) North = (38, 12), West = (17, 36);
    private const int WestUpper = 18, LowWall = 19;
    // The lift (the user, 2026-11-11: "is Twinsen teleporting? I'd like him on an elevator that only activates when he uses action") -- as
    // the house's down to the secret chamber (RaceTrackStory.SecretChamber), a carrier gliding on its track with him on it:
    //   - in the cell, a steel plate (CitadelProps.MoonLiftPlatform) over a shaft cut in its floor (the floor's one layer of bricks, layer
    //     7, taken out under the plate: nothing is under it), flush with the floor. Action on it (a scenario zone, LiftZone, watched by
    //     an invisible helper -- the cell's own scripts left as they are) switches on the door under the floor (off till then: LiftSwitch)
    //     and takes the plate down CellDown with him on it, into the door;
    //   - at the shaft's foot in the club's scene, the same plate on rails (CitadelProps' lift rails), ClubDown over the floor as he comes
    //     out on it, gliding down to the floor; Action on it takes it up ClubUp, into the door up over it, which brings him out on the
    //     cell's plate under the floor (CellUp down the shaft, in ShaftZone), and the plate glides up to the floor with him.
    private const int LiftZone = 70, ShaftZone = 77, ArrivalZone = 76, LiftSwitch = 7;
    private const int LiftRide = 1, LiftDown = 2, LiftRise = 3, LiftRisen = 4, LiftSpeed = 600, LiftStart = 506, LiftStop = 510;
    private const int CellDown = 1600, CellUp = 1200, ClubDown = 1200, ClubUp = 1800;
    // the cell's floor (the top of its layer 7) and the plate's cells: x 32-33, z 31-32, the corner the user confirmed as far into it as
    // Twinsen can go -- the cell's own invisible walls (its grid's block 0 with a collision, behind the pillar) fill x 31 and z 33-34
    // there, which held him at the first try's edge (x 31-32, z 32-33); the plate's middle
    private const int CellFloor = 2048, CellFloorLayer = 7, LiftCellX = 32, LiftCellZ = 31;
    // (the corner inside the cell behind the door's left pillar, where a walk in from the cell's middle stops: cell (35.5, 30.2))
    private const int InsideX = 18176, InsideZ = 15460;
    // (scene 54's fire extinguisher, on the wall by the cells: where the game has it -- a sprite)
    private static readonly (int X, int Z) ExtinguisherAt = (22527, 25599);
    // (scene 54's cell variable counting the lift helper's first frames -- the hero's script uses 0, the cell door's opening 9)
    private const int SettleVar = 8;
    // (come up from the club, the cell's door opened for him -- its actor 4, its track's label 0, the hero's script's CellOpening variable
    // 9 set as when a key opens it: the user, 2026-11-16, "We need to make sure that when Twinsen enters the cell from the strip club that
    // the door isn't locked so he doesn't get stuck in the cell")
    private const int CellDoor = 4, CellOpeningVar = 9;
    // (how near the club lift's first plate Twinsen comes into the club when he comes down by it: on its 2 x 2 cells)
    private const int ClubLiftReach = 1500;
    // the fires about the cell's floor (world units, its floor CellFloor), each turned its own way
    private static readonly (int X, int Z, int Beta)[] CellFires = { (16300, 11000, 0), (17800, 12100, 900), (15700, 12900, 2300), (17200, 10200, 3300) };
    // (and two big ones just inside the door -- its sprite at x 18,448 in the cell's south wall, z 18,144 -- either side of the way in, seen
    // through it from the corridor; walked through, harmless: no fire zone, the armour walked over)
    // (five since 2026-11-18, bigger, and flickering -- the user, "Are we able to add more and bigger flames by Baldino's cell door ... having
    // the flames flicker like a normal flame would do": spread over the doorway's width as the corridor sees it, between the pillars --
    // x - z 1000 to 1800, at four depths, the further back the higher they show over the wall -- and the way in from the door to the lift's
    // corner, south-west, left clear; one more inside the west pillar, seen once in)
    private static readonly (int X, int Z, int Beta)[] DoorFires = { (18450, 17150, 400), (18950, 17250, 3600), (18600, 16750, 1700), (18150, 16900, 2600), (18250, 16450, 1000) };
    // (the spot reaching a cell further east, towards the door: walked into the corner from the doorway he comes to rest against the
    // pillar about 250 short of its edge, hidden behind it -- the user, 2026-11-14, "still having trouble walking into the corner")
    private const int SpotEast = 1023;
    private static readonly (int X, int Y, int Z) CellFoot = ((LiftCellX + 1) * 512, CellFloor - Citadel.CitadelProps.LiftTop, (LiftCellZ + 1) * 512);
    // the club's lift: on the lift's foot's floor, cells x 57-58, z 27-28 (its middle), its open side south, the way into the corridor
    private const int ClubLiftCellX = 57, ClubLiftCellZ = 27;

    private const int Size = 64, Height = 25;
    // the hall's floor (the top of its floor layer); a place round the hall's middle (degrees: x = cos, z = sin; cells out); the beta that
    // faces the middle from a place (an actor's beta 0 looks along +z, 1024 along +x)
    public const int FloorY = (FloorLayer + 1) * 256;
    public static (int X, int Z) At(float degrees, float cells) =>
        ((int)Math.Round(CentreX * 512 + cells * 512 * Math.Cos(degrees * Math.PI / 180)), (int)Math.Round(CentreZ * 512 + cells * 512 * Math.Sin(degrees * Math.PI / 180)));
    public static int FacingMiddle(int x, int z) =>
        ((int)Math.Round(Math.Atan2(CentreX * 512 - x, CentreZ * 512 - z) * 2048 / Math.PI) + 4096) & 4095;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(RickBar) || !store.SceneExists(Cell)) { log.Add("Stella Entities left out: no Rick's bar (scene 136) or Baldino's cell (scene 54)"); return log; }
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"Stella Entities left out: scene {Scene} is already another part of the build's"); return log; }
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[RickBar * 2];
        var raw = bkg.Read(header.Gri + table[RickBar * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var cells = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;

        // where the floor is: the hall, the corridor, the lift's foot
        bool Hall(int x, int z) => (x + 0.5 - CentreX) * (x + 0.5 - CentreX) + (z + 0.5 - CentreZ) * (z + 0.5 - CentreZ) < Radius * Radius;
        // (the corridor's and the lift foot's floor: their walls are Rick's bricks; the hall's are the props)
        bool Passage(int x, int z) => x is >= 0 and < Size && z is >= 0 and < Size && !Hall(x, z) &&
            ((x >= CorridorX0 && x <= CorridorX1 && z >= CorridorZ0 && z <= CorridorZ1) || (x >= FootX0 && x <= FootX1 && z >= FootZ0 && z <= FootZ1));
        bool Floor(int x, int z) => x is >= 0 and < Size && z is >= 0 and < Size &&
            (Hall(x, z) || (x >= CorridorX0 && x <= CorridorX1 && z >= CorridorZ0 && z <= CorridorZ1) || (x >= FootX0 && x <= FootX1 && z >= FootZ0 && z <= FootZ1));
        var edits = new List<Lba1GridCell>();
        var set = new Dictionary<(int, int, int), (int Block, int Pos)>();
        void Put(int x, int y, int z, int block, int pos) => set[(x, y, z)] = (block, pos);
        // (the blocks of Rick's walls copied: painted the night below)
        var walls = new HashSet<int>();
        // (a column of Rick's, copied whole into (x, z))
        void Column(int x, int z, Func<int, (int X, int Z)> from)
        {
            for (var y = FloorLayer + 1; y < Height; y++)
            {
                var (sx, sz) = from(y);
                var at = At(sx, y, sz);
                if (cells[at] != 0) { Put(x, y, z, cells[at], cells[at + 1]); walls.Add(cells[at]); }
            }
        }
        int Mod(int a, int m) => ((a % m) + m) % m;
        int floors = 0, northWalls = 0, westWalls = 0, rims = 0, rings = 0, stageCells = 0, counterCells = 0, barEnds = 0, benchCells = 0;
        for (var z = 0; z < Size; z++)
        for (var x = 0; x < Size; x++)
        {
            if (Floor(x, z))
            {
                Put(x, FloorLayer, z, Tile, Mod(x - 1, 3) + 3 * Mod(z - 1, 3));
                floors++;
                // (the hall's ring of invisible solid cells inside the curb: block 0, collision 1 -- not where the corridor comes in)
                double dx = x + 0.5 - CentreX, dz = z + 0.5 - CentreZ;
                var angle = Math.Atan2(dz, dx) * 180 / Math.PI;
                // (and round from 0 to 360, for the bar's arc -- BarFrom-BarTo past 180 since it moved round to the north-west)
                var around = angle < 0 ? angle + 360 : angle;
                // (the stage and its catwalk: invisible solid cells under the props, up to its top -- the dancers stand on it. Every cell the
                // stage's round covers, not only those whose middles it does: with those, Twinsen walked into its skirt where the round reached
                // past a cell -- the user, 2026-11-13, "it should be solid and high all the way around")
                var nearX = Math.Clamp(CentreX, x, x + 1.0) - CentreX; var nearZ = Math.Clamp(CentreZ, z, z + 1.0) - CentreZ;
                var onStage = Math.Sqrt(nearX * nearX + nearZ * nearZ) < StageCells;
                if (Hall(x, z) && (onStage || (x >= CatwalkX0 && x <= CatwalkX1 && dz < 0 && Math.Sqrt(dx * dx + dz * dz) < RingFrom)))
                {
                    // (the catwalk's cells real bricks, the floor's tile, not invisible ones: the props are drawn into the background, and the
                    // engine hides what stands behind a brick by copying the background back over it through the brick's shape (GRILLE.CPP
                    // DrawOverBrick, CopyMask from Screen) -- an invisible cell has no shape, so Twinsen on the floor behind the catwalk was
                    // drawn over it and looked to stand on it, and walking "off" its front edge walked him into its back -- the user,
                    // 2026-11-16, "able to walk on from the side he has his back to, but not walk off the side he's facing" (he was at
                    // (22.5, 14.5) on the floor, read from the running game). The catwalk's box is the cells' exactly (x 23-25, up to the
                    // stage's top), so the bricks under the prop never show; the round stage's cells reach past its edge, so they stay
                    // invisible)
                    for (var y = FloorLayer + 1; y <= FloorLayer + (int)(Citadel.CitadelProps.StageHigh / 256); y++)
                        if (onStage) Put(x, y, z, 0, 1); else Put(x, y, z, Tile, Mod(x - 1, 3) + 3 * Mod(z - 1, 3));
                    stageCells++;
                }
                // (the bar's counter: invisible solid cells along its curve, two layers)
                var r = Math.Sqrt(dx * dx + dz * dz);
                if (Hall(x, z) && r >= Citadel.CitadelProps.CounterIn / 512 - 0.15 && r <= Citadel.CitadelProps.CounterOut / 512 + 0.1 &&
                    around >= Citadel.CitadelProps.BarFrom - 3 && around <= Citadel.CitadelProps.BarTo + 3)
                {
                    // (up to the wall's top, not only the counter's own two layers: a jump onto it (it's 768 up, a jump nearly 1000) and a
                    // step off its far side put Twinsen on the barman's side, under the bar's pieces -- the user, 2026-11-15, "jump all
                    // around the edge and make sure Twinsen doesn't get stuck anywhere")
                    for (var y = FloorLayer + 1; y <= RingTop; y++) Put(x, y, z, 0, 1);
                    counterCells++;
                }
                // (the lounge's benches: solid under their seats, up to them -- Twinsen sits on one: CitadelProps.ClubBooth)
                // (from 0.6 in from the seat's line: at 0.3 the cell under the booth at 120 degrees -- its middle 16.8 out -- was left floor, and
                // Twinsen sat there fell through the seat; not 0.8, which took in the cell where he stands up before the booth at 325, 16.5 out)
                if (Hall(x, z) && r >= Citadel.CitadelProps.SeatCells - 0.6 && r < RingFrom &&
                    Citadel.CitadelProps.BoothAngles.Any(a => Math.Abs(((angle - a) % 360 + 540) % 360 - 180) <= Citadel.CitadelProps.BoothArc))
                {
                    for (var y = FloorLayer + 1; y <= FloorLayer + Citadel.CitadelProps.BoothSeat / 256; y++) Put(x, y, z, 0, 1);
                    benchCells++;
                }
                // (behind the bar, the barman's side: shut at both ends of the counter, up to the wall's top as the ring -- Twinsen walked in
                // between the counter and the bottles, and the pieces drawn by their boxes put him under them: the user, 2026-11-13, "Twinsen
                // disappears under the bar")
                var behind = r > Citadel.CitadelProps.CounterOut / 512 - 0.2 && r < RingFrom + 0.5;
                if (Hall(x, z) && behind && ((around >= Citadel.CitadelProps.BarFrom - 4 && around <= Citadel.CitadelProps.BarFrom + 1) ||
                                             (around >= Citadel.CitadelProps.BarTo - 1 && around <= Citadel.CitadelProps.BarTo + 4)))
                {
                    for (var y = FloorLayer + 1; y <= RingTop; y++) Put(x, y, z, 0, 1);
                    barEnds++;
                }
                if (Hall(x, z) && Math.Sqrt(dx * dx + dz * dz) >= RingFrom && !(angle > Citadel.CitadelProps.ClubDoorFrom && angle < Citadel.CitadelProps.ClubDoorTo))
                {
                    for (var y = FloorLayer + 1; y <= RingTop; y++) Put(x, y, z, 0, 1);
                    rings++;
                }
                continue;
            }
            // a wall where the floor's beside it: the north and west sides Rick's walls, the south and east a low wall
            // (the corridor's walls low -- Rick's stone foot, as round the hall's open side: tall, they stood in front of the hall's
            // north-east from the camera; the lift's foot keeps his tall walls)
            if (x < FootX0 - 1 && (Passage(x, z + 1) || Passage(x + 1, z) || Passage(x + 1, z + 1)))
            {
                Put(x, FloorLayer + 1, z, LowWall, Mod(x + z, 2));
                rims++;
            }
            else if (Passage(x, z + 1) || (Passage(x + 1, z + 1) && !Floor(x + 1, z)))
            {
                Column(x, z, y => (North.X + Mod(x - North.X, 3), North.Z));
                northWalls++;
            }
            else if (Passage(x + 1, z))
            {
                Column(x, z, y => (West.X, West.Z + Mod(z - West.Z, y >= WestUpper ? 3 : 4)));
                westWalls++;
            }
            else if (Passage(x, z - 1) || Passage(x - 1, z) || Passage(x - 1, z - 1) || Passage(x + 1, z - 1) || Passage(x - 1, z + 1))
            {
                Put(x, FloorLayer + 1, z, LowWall, Mod(x + z, 2));
                rims++;
            }
        }
        // (outside the hall's floor, every cell beside it solid to the wall's top: no floor there at all, and the ring inside the curb, a band
        // of cells whose middles are 18.6-19 cells out, has gaps where the round edge crosses the cells aslant -- Twinsen walked through one off
        // the floor's edge and fell for ever: the user, 2026-11-14, "Twinsen still gets stuck in a falling animation if he goes to the edge of
        // the strip joint". Not where something stands already: the corridor's walls)
        var outerCells = 0;
        for (var z = 0; z < Size; z++)
        for (var x = 0; x < Size; x++)
        {
            if (Floor(x, z) || set.ContainsKey((x, FloorLayer + 1, z))) continue;
            var besideHall = false;
            for (var ddz = -1; ddz <= 1 && !besideHall; ddz++)
                for (var ddx = -1; ddx <= 1 && !besideHall; ddx++)
                    besideHall = Hall(x + ddx, z + ddz);
            if (!besideHall) continue;
            for (var y = FloorLayer; y <= RingTop; y++) if (!set.ContainsKey((x, y, z))) Put(x, y, z, 0, 1);
            outerCells++;
        }
        log.Add($"Stella Entities: {outerCells} cells round the hall's floor made solid (nothing to walk off)");
        // (the corridor's and the lift foot's low walls -- Rick's stone foot, a layer high -- solid above them to the wall's top too: a
        // standing jump cleared them and Twinsen fell for ever past the grid's edge, nothing under him -- the user, 2026-11-15, "jump all
        // around the edge and make sure Twinsen doesn't get stuck anywhere")
        var rimTops = 0;
        foreach (var ((x, y, z), (block, _)) in set.ToList())
        {
            if (y != FloorLayer + 1 || block != LowWall) continue;
            for (var yy = FloorLayer + 2; yy <= RingTop; yy++) if (!set.ContainsKey((x, yy, z))) Put(x, yy, z, 0, 1);
            rimTops++;
        }
        log.Add($"Stella Entities: {rimTops} low wall cells solid above them to the wall's top (nothing to jump over)");
        // the steps up onto the catwalk by the backstage door (CitadelProps.ClubSteps): a ramp down east from the catwalk's edge, a layer a
        // cell -- each column solid up to its slope (collision 5: full height at its west side, nothing at its east: OBJECT.CPP ReajustPos)
        const int SlopeDownEast = 5;
        var stageLayers = (int)(Citadel.CitadelProps.StageHigh / 256);
        for (var k = 0; k < Citadel.CitadelProps.StepsCells; k++)
            for (var z = Citadel.CitadelProps.StepsZ0; z <= Citadel.CitadelProps.StepsZ1; z++)
            {
                var x = Citadel.CitadelProps.StepsCellX + k;
                var top = FloorLayer + stageLayers - k;
                for (var y = FloorLayer + 1; y < top; y++) Put(x, y, z, 0, 1);
                Put(x, top, z, 0, SlopeDownEast);
            }
        // (no slot one cell wide between solid cells -- the catwalk, the steps, the stage, the benches, the ring along the wall, the hall's
        // edge: Twinsen, wider than a cell, fell into one and never reached its floor, held in his fall -- the user, 2026-11-13, by the
        // backstage door: "Trying to walk off the stage traps Twinsen in a falling animation here"; such a cell is made solid to the wall's top)
        bool SolidAt(int x, int z) => !Floor(x, z) || (set.TryGetValue((x, FloorLayer + 1, z), out var c) && (c.Block != 0 || c.Pos != 0));
        var slots = 0;
        for (var pass = 0; pass < 3; pass++)
            for (var z = 1; z < Size - 1; z++)
            for (var x = 1; x < Size - 1; x++)
            {
                if (!Hall(x, z) || SolidAt(x, z)) continue;
                if (!((SolidAt(x - 1, z) && SolidAt(x + 1, z)) || (SolidAt(x, z - 1) && SolidAt(x, z + 1)))) continue;
                for (var y = FloorLayer + 1; y <= RingTop; y++) Put(x, y, z, 0, 1);
                slots++;
            }
        log.Add($"Stella Entities: {slots} one-cell slots filled (none to fall into)");
        // Rick's walls round the lift's foot and the corridor: his blue sky and white clouds the night, as the hall's (the user, 2026-11-13:
        // "redo the walls from the blue and white clouds, let's make it like a night sky")
        var libraryAt = header.Bll + raw[0];
        var wallLibrary = bkg.Read(libraryAt);
        var night = StellaRooms.NightBlocks(gameDirectory, bkg, header, ref wallLibrary, walls);
        bkg.SetStored(libraryAt, wallLibrary);
        if (header.MaxBll < (uint)wallLibrary.Length) header.MaxBll = (uint)wallLibrary.Length;
        foreach (var key in set.Keys.ToList()) if (night.TryGetValue(set[key].Block, out var nightBlock)) set[key] = (nightBlock, set[key].Pos);
        log.Add($"Stella Entities: Rick's sky-and-cloud walls the night in {night.Count} blocks ({string.Join(", ", night.Select(kv => $"{kv.Key} as {kv.Value}"))})");
        for (var z = 0; z < Size; z++)
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Size; x++)
        {
            var (block, pos) = set.TryGetValue((x, y, z), out var c) ? c : (0, 0);
            edits.Add(new Lba1GridCell(x, y, z, block, pos));
        }
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = raw[0];
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("Stella Entities left out: LBA_BKG.HQR has 256 grids already"); return log; }
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var library = bkg.Read(header.Bll + raw[0]);
        var (bytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + bytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + bytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        // (the cell keeps its floor whole: no shaft, nothing in it to show -- the lift is hidden, the user, 2026-11-13: "the elevator down can be
        // seen inside Baldino's cell, it shouldn't be visible at all")
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        // the back rooms (the private show's: StellaRooms.Private), a grid of their own from Rick's bricks, the walls the night
        WingGrid = BuildWing(cells, raw, night, bkg, ref header, log);

        // the scene: Rick's bar's header (its light, its music), the Moon's, Twinsen arriving on the lift
        var cell = store.Load(Cell);
        // (the fire extinguisher on the way to the cells: hit, it gives the little key that opens Baldino's cell (RaceTrackStory.Retired's
        // scene 54 swap), not its ten hearts -- the user, 2026-11-14, "let's change the bonus so it gives Twinsen the key he needs")
        // (its bonus is the giver zone at its foot -- Action there, once a visit: EXTRA.CPP ZoneGiveExtraBonus, Info0 the kinds, Info1 how
        // many -- the game's nine hearts and magic)
        const int GiverZone = 4, GiveKey = 128;
        var extinguisher = cell.Zones.Where(zn => zn.Type == GiverZone)
            .OrderBy(zn => Math.Abs((zn.X0 + zn.X1) / 2 - ExtinguisherAt.X) + Math.Abs((zn.Z0 + zn.Z1) / 2 - ExtinguisherAt.Z)).FirstOrDefault();
        if (extinguisher is null || Math.Abs((extinguisher.X0 + extinguisher.X1) / 2 - ExtinguisherAt.X) > 2048)
            log.Add("Stella Entities: the fire extinguisher's bonus by the cells (scene 54) not found -- left as the game's");
        else { extinguisher.Info[0] = GiveKey; extinguisher.Info[1] = 1; }
        var model = store.Load(RickBar).Clone();
        model.Island = MoonIsland;
        model.Actors.RemoveRange(2, model.Actors.Count - 2);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var floorY = (FloorLayer + 1) * 256;
        var clubLift = ((ClubLiftCellX + 1) * 512, floorY, (ClubLiftCellZ + 1) * 512);
        var clubArrival = (X: clubLift.Item1, Y: floorY + Citadel.CitadelProps.LiftTop + ClubDown, Z: clubLift.Item3);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z) = clubArrival;
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        // (the cell's way down: a door over the spot at Twinsen's feet, off till Action there (LiftSwitch), which takes him onto the club's
        // lift high in its shaft -- where on the club's platform is where he stood on the spot; tall, as the floor's a step lower at its edge)
        // (he comes out standing on the plate's top, ArriveOver above it: dropped from 100 over it, as the plates set off down at the seam
        // of the four of them, he was pushed off them sideways and fell to the floor beside the lift -- the user, 2026-11-16, "he needs to
        // be set to NoMove until the elevator is all the way down")
        const int Tall = 700, Big = 1024, DontReadjust = 1, ArriveOver = 1;
        cell.Zones.RemoveAll(zn => zn.Type == 0 && zn.Num == Scene);
        cell.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Scene, X0 = CellFoot.X - 512, X1 = CellFoot.X + SpotEast, Z0 = CellFoot.Z - 512, Z1 = CellFoot.Z + 511, Y0 = CellFloor - Tall, Y1 = CellFloor + Tall,
            Info = new[] { clubArrival.X - 512, clubArrival.Y + ArriveOver - Tall, clubArrival.Z - 512, 0, LiftSwitch, 0, DontReadjust, 0 },
        });
        cell.Zones.Add(new SceneZoneModel { Type = 2, Num = LiftZone, X0 = CellFoot.X - 512, X1 = CellFoot.X + SpotEast, Z0 = CellFoot.Z - 512, Z1 = CellFoot.Z + 511, Y0 = CellFloor - Tall, Y1 = CellFloor + Tall, Info = new int[8] });
        // (and the same way down from inside the cell: the corner just behind the door's left pillar -- the lift's own corner is the alcove
        // outside the bars, only reached by turning left at the door; the user, 2026-11-13, "Twinsen was blocked from getting into the
        // corner from inside the cell ... we should make it easier to walk onto the elevator in the corner". Action there takes him down
        // onto the club's lift as on the spot: its door zone's corner set so where he stands in it is where the spot puts him)
        const int InsideHalf = 384;
        cell.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Scene, X0 = InsideX - InsideHalf, X1 = InsideX + InsideHalf - 1, Z0 = InsideZ - InsideHalf, Z1 = InsideZ + InsideHalf - 1, Y0 = CellFloor - Tall, Y1 = CellFloor + Tall,
            Info = new[] { clubArrival.X - InsideHalf, clubArrival.Y + ArriveOver - Tall, clubArrival.Z - InsideHalf, 0, LiftSwitch, 0, DontReadjust, 0 },
        });
        cell.Zones.Add(new SceneZoneModel { Type = 2, Num = LiftZone, X0 = InsideX - InsideHalf, X1 = InsideX + InsideHalf - 1, Z0 = InsideZ - InsideHalf, Z1 = InsideZ + InsideHalf - 1, Y0 = CellFloor - Tall, Y1 = CellFloor + Tall, Info = new int[8] });
        // (the club's way up: over its lift, higher than he comes in on it, on from the start; out on the cell's plate down its shaft)
        var clubTop = floorY + ClubUp - 100;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Cell, X0 = clubLift.Item1 - Big, X1 = clubLift.Item1 + Big - 1, Z0 = clubLift.Item3 - Big, Z1 = clubLift.Item3 + Big - 1, Y0 = clubTop, Y1 = clubTop + 3000,
            Info = new[] { CellFoot.X - Big, CellFloor + 30, CellFoot.Z - Big, 0, 0, 0, 0, 1 },
        });
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = LiftZone, X0 = clubLift.Item1 - Big, X1 = clubLift.Item1 + Big - 1, Z0 = clubLift.Item3 - Big, Z1 = clubLift.Item3 + Big - 1, Y0 = floorY - 100, Y1 = floorY + 800, Info = new int[8] });
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = ArrivalZone, X0 = clubLift.Item1 - Big, X1 = clubLift.Item1 + Big - 1, Z0 = clubLift.Item3 - Big, Z1 = clubLift.Item3 + Big - 1, Y0 = floorY + ClubDown - 300, Y1 = floorY + ClubDown + 900, Info = new int[8] });

        // the lifts' actors: the cell's helper (Action on the spot); the club's platform, four plates two by two
        var cellHelper = SceneOps.AddActor(cell, RaceTrackScenes.InvisibleHelper(CellFoot.X, CellFloor, CellFoot.Z));
        // (the cell alight: a few fires about its floor, each flickering at its own pace -- CellFires)
        // (each on its track, Move 3, which swaps its two flames: a prop actor stands still, and a track not followed never ran -- the fires
        // showed one flame, still, the user, 2026-11-18)
        var fires = CellFires.Select(f =>
        {
            var a = Citadel.CitadelProps.Actor(Citadel.CitadelProps.Fire, f.X, CellFloor, f.Z, f.Beta);
            a.Move = 3;
            return SceneOps.AddActor(cell, a);
        }).ToList();
        var bigFires = DoorFires.Select(f =>
        {
            var a = Citadel.CitadelProps.Actor(Citadel.CitadelProps.FireBig, f.X, CellFloor, f.Z, f.Beta);
            a.Armor = RaceTrackStory.WalkOverArmour;
            a.Move = 3;
            return SceneOps.AddActor(cell, a);
        }).ToList();
        // (walked onto, as well as Action on it: the user, 2026-11-14, "I'm also still having trouble walking into the corner to the left of
        // the door to trigger the elevator" -- armed once he has been off it since the scene started, as he comes back up onto the spot)
        // (a few frames first: where he stands is only known once the zones have been looked at for him, after the scene's first life pass)
        var cellLife = $@"void comportement_0()
{{
    set_change_cube({LiftSwitch}, 0);
    set_var_cube({SettleVar}, 0);
    set_comportement(comportement_4);
}}

void comportement_4()
{{
    add_var_cube({SettleVar}, 1);
    if (5 < var_cube({SettleVar}))
    {{
        if ({LiftZone} == zone_obj(0))
        {{
            set_comportement(comportement_2);
        }}
        else
        {{
            set_comportement(comportement_1);
        }}
    }}
}}

void comportement_2()
{{
    if (0 == var_cube({CellOpeningVar}))
    {{
        set_var_cube({CellOpeningVar}, 1);
        set_track_obj({CellDoor}, label_0);
    }}
    if ({LiftZone} != zone_obj(0))
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({LiftZone} == zone_obj(0) && 1 == var_game({AdultVar}))
    {{
        set_change_cube({LiftSwitch}, 1);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
}}
";
        var clubParts = new List<int>();
        var clubTracks = new List<(int Low, int High)>();
        foreach (var (dx, dz) in new[] { (-512, -512), (512, -512), (-512, 512), (512, 512) })
        {
            var low = SceneOps.AddTrackPoint(model, new SceneTrackPoint(clubLift.Item1 + dx, floorY, clubLift.Item3 + dz));
            var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(clubLift.Item1 + dx, floorY + ClubUp, clubLift.Item3 + dz));
            clubParts.Add(SceneOps.AddActor(model, LiftActor(Citadel.CitadelProps.MoonLiftPlatform, clubLift.Item1 + dx, floorY + ClubDown, clubLift.Item3 + dz)));
            clubTracks.Add((low, high));
        }
        var clubPlate = clubParts[0];
        // the hall's round wall and curb (CitadelProps.Club), round its middle, drawn into the backdrop
        var round = new[] { Citadel.CitadelProps.ClubWall, Citadel.CitadelProps.ClubBoard, Citadel.CitadelProps.ClubFront, Citadel.CitadelProps.ClubCurb, Citadel.CitadelProps.ClubStage, Citadel.CitadelProps.ClubRail, Citadel.CitadelProps.ClubSteps, Citadel.CitadelProps.ClubShelf }
            .Select(g => SceneOps.AddActor(model, Backdrop(g, (int)(CentreX * 512) - Citadel.CitadelProps.ClubShiftX, floorY, (int)(CentreZ * 512) - Citadel.CitadelProps.ClubShiftZ))).ToList();
        // (the remodel's pieces on an entity of their own -- the props' entity has no body numbers to spare: the wall's lamps, the
        // doorways' velvet and frames, the back bar's bottles, drawn into the backdrop after the wall and the front's dark openings -- CitadelProps.ClubKit)
        var backdropBox = new short[] { -1, 0, -1, 1, 1, 1 };
        var (remodel, remodelLog) = Citadel.CitadelProps.InstallOwn(gameDirectory, "Stella Entities' remodel", new (int, string, Func<byte[], LbaBodyStudio.Body>, short[]?)[]
        {
            (Citadel.CitadelProps.ClubLamps, "the wall lamps", Citadel.CitadelProps.BuildClubLamps, backdropBox),
            (Citadel.CitadelProps.ClubDoors, "the doorways and the office's door", Citadel.CitadelProps.BuildClubDoors, backdropBox),
            (Citadel.CitadelProps.ClubBottles, "the back bar's bottles", Citadel.CitadelProps.BuildClubBottles, backdropBox),
        });
        log.Add(remodelLog);
        if (remodel >= 0)
            foreach (var g in new[] { Citadel.CitadelProps.ClubLamps, Citadel.CitadelProps.ClubDoors, Citadel.CitadelProps.ClubBottles })
            {
                var a = Backdrop(g, (int)(CentreX * 512) - Citadel.CitadelProps.ClubShiftX, floorY, (int)(CentreZ * 512) - Citadel.CitadelProps.ClubShiftZ);
                a.Entity = remodel;
                round.Add(SceneOps.AddActor(model, a));
            }
        // ... and the room's furniture in its place among the people: the reactor's column on the stage, the poles round it, the bar's
        // counter, its stools, the tables
        (int X, int Z) Round(float degrees, float cells) => ((int)Math.Round(CentreX * 512 + cells * 512 * Math.Cos(degrees * Math.PI / 180)), (int)Math.Round(CentreZ * 512 + cells * 512 * Math.Sin(degrees * Math.PI / 180)));
        var stageTop = floorY + (int)Citadel.CitadelProps.StageHigh;
        void Furnish(int generic, int x, int y, int z) => round.Add(SceneOps.AddActor(model, Furniture(generic, x, y, z)));
        Furnish(Citadel.CitadelProps.ClubColumn, (int)(CentreX * 512), stageTop, (int)(CentreZ * 512));
        foreach (var a in PoleAngles) { var (x, z) = Round(a, PoleCells); Furnish(Citadel.CitadelProps.ClubPole, x, stageTop, z); }
        foreach (var (generic, a) in Citadel.CitadelProps.CounterAt) { var (x, z) = Round(a, Citadel.CitadelProps.CounterMiddle / 512); Furnish(generic, x, floorY, z); }
        for (var a = Citadel.CitadelProps.BarFrom + 7; a < Citadel.CitadelProps.BarTo - 3; a += 10) { var (x, z) = Round(a, StoolCells); Furnish(Citadel.CitadelProps.ClubBarStool, x, floorY, z); }
        foreach (var a in TableAngles) { var (x, z) = Round(a, TableCells); Furnish(Citadel.CitadelProps.ClubTable, x, floorY, z); }
        // (down, it waits at LiftDown in a loop, not stop(): a plate moves by its track (MOVE_TRACK), whose stop() the engine starts again
        // from label 0 the next frame -- its glide down done at once and its stop's clunk played again, every frame, four plates: the user,
        // 2026-11-24, "The elevator area in the strip club seems to be emitting a constant high pitched sound". The bowling alley's and
        // the Francos' tunnels' lifts the same)
        string ClubTrack((int Low, int High) t) =>$"label(0);\nspeed({LiftSpeed});\ngoto_point_3d({t.Low});\nsample({LiftStop});\n\nlabel({LiftDown});\nwait_nb_dizieme(50);\ngoto(label_{LiftDown});\n\n" +
                        $"label({LiftRide});\nsample({LiftStart});\nspeed({LiftSpeed});\ngoto_point_3d({t.High});\nstop();\n";
        var ride = string.Concat(clubParts.Select(i => $"        set_track_obj({i}, label_{LiftRide});\n"));
        // (come down by the lift -- beside its plate as the scene opens, the plates high in the shaft: they glide down whenever the scene
        // starts -- held still till it's down. Not by his scenario zone: he arrives falling onto the plate, and the engine looks at no
        // scenario zone of his while he falls -- zone() stayed -1 and he walked off it in mid-air; and standing still, not in the walk he came
        // in with: a walk's own step carried him off the plate's edge though he was held; the user, 2026-11-16, "When Twinsen
        // enters the transition zone in Baldino's cell he needs to be set to NoMove until the elevator is all the way down")
        var heroLife = $@"void comportement_0()
{{
    if ({ClubLiftReach} > distance({clubPlate}))
    {{
        set_dir(NO_MOVE);
        anim(0);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_2()
{{
    if ({LiftDown} == l_track_obj({clubPlate}))
    {{
        set_dir(MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({LiftZone} == zone())
        {{
            set_dir(NO_MOVE);
{ride}            set_comportement(comportement_3);
        }}
    }}
}}

void comportement_3()
{{
}}
";
        static string Still() => "void comportement_0()\n{\n}\n";
        var cellScripts = LbaScript.SceneScripts.Load(SceneSerializer.Write(cell), Cell);
        cellScripts.SetText(cellHelper, LbaScript.ScriptKind.Life, cellLife);
        cellScripts.SetText(cellHelper, LbaScript.ScriptKind.Track, "label(0);\nstop();\n");
        for (var f = 0; f < fires.Count; f++)
        {
            cellScripts.SetText(fires[f], LbaScript.ScriptKind.Life, Still());
            cellScripts.SetText(fires[f], LbaScript.ScriptKind.Track, $"label(0);\nbody({Citadel.CitadelProps.Fire});\nwait_nb_dizieme_rnd({2 + f % 2});\nbody({Citadel.CitadelProps.Fire2});\nwait_nb_dizieme_rnd({2 + (f + 1) % 2});\ngoto(label_0);\n");
        }
        for (var f = 0; f < bigFires.Count; f++)
        {
            cellScripts.SetText(bigFires[f], LbaScript.ScriptKind.Life, Still());
            cellScripts.SetText(bigFires[f], LbaScript.ScriptKind.Track, $"label(0);\nbody({Citadel.CitadelProps.FireBig});\nwait_nb_dizieme_rnd({2 + f % 2});\nbody({Citadel.CitadelProps.FireBig2});\nwait_nb_dizieme_rnd({2 + (f + 1) % 2});\ngoto(label_0);\n");
        }
        var cellBuilt = cellScripts.Build();
        if (!cellBuilt.Ok) { log.AddRange(cellBuilt.Errors.Select(e => $"Stella Entities left out: the cell's lift script: {e}")); return log; }
        var clubScripts = LbaScript.SceneScripts.Load(SceneSerializer.Write(model), Scene);
        clubScripts.SetText(0, LbaScript.ScriptKind.Life, heroLife);
        for (var q = 0; q < clubParts.Count; q++) { clubScripts.SetText(clubParts[q], LbaScript.ScriptKind.Life, Still()); clubScripts.SetText(clubParts[q], LbaScript.ScriptKind.Track, ClubTrack(clubTracks[q])); }
        foreach (var i in round) { clubScripts.SetText(i, LbaScript.ScriptKind.Life, Still()); clubScripts.SetText(i, LbaScript.ScriptKind.Track, "label(0);\nstop();\n"); }
        var clubBuilt = clubScripts.Build();
        if (!clubBuilt.Ok) { log.AddRange(clubBuilt.Errors.Select(e => $"Stella Entities left out: the club's lift script: {e}")); return log; }

        var entry = Scene + 1;
        while (scenes.Count <= entry) scenes.Slots.Add(new HqrFile.Slot());
        foreach (var (slot, record) in new[] { (entry, clubBuilt.Record!), (Cell + 1, cellBuilt.Record!) })
        {
            scenes.SetStored(slot, record);
            if (record.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Stella Entities: scene {Scene} (grid {gridNumber}, Rick's bar's block library {raw[0]}): a round hall {Radius * 2:0} cells across, the corridor and the " +
                $"lift's foot -- {floors} floor cells, {northWalls} of north wall, {westWalls} of west wall, {rims} of low wall, {rings} invisible cells round the hall's edge, {stageCells} under the stage and catwalk, {counterCells} along the bar, {barEnds} shutting its ends, {benchCells} under the booths' benches; Baldino's cell (scene {Cell}, its floor whole): " +
                $"the hidden lift in its corner by the door (cells x 32-33, z 31-32): Action on the spot and down onto the club's platform, and back up onto the spot");
        return log;
    }

    // A piece of the room drawn into the backdrop as bricks are (OBJ_BACKGROUND, and NO_PRE_CLIP: a big body whose middle may be off the
    // screen while it is on it), no shadow
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;
    private static SceneActorModel Backdrop(int generic, int x, int y, int z)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z);
        a.Flags |= ObjBackground | NoPreClip;
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        return a;
    }

    // A piece of furniture, drawn among the people
    private static SceneActorModel Furniture(int generic, int x, int y, int z)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z);
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        return a;
    }

    // ---- the back rooms (the user, 2026-11-14: "For the private show in the strip club we need to redesign the private rooms, they're just
    // based on the office, let's add a back area we follow the woman into, past some curtains into other rooms, into our own room, which is
    // just a chair"): a corridor north from the hall's door, three rooms either side behind low walls, curtains at their openings, and at
    // its far end, past curtains, the room with the chair. Rick's floor and his walls painted the night; the walls the game's camera looks
    // past -- every one between two of the rooms, and the outer south and east sides -- low.
    public static int WingGrid = -1;
    // (cells) the corridor; the side rooms' columns and their rows (each room's z from, to); the room at the end
    // (since 2026-11-17 smaller: the corridor no further than its last booth, the booths along its west side only, four cells deep -- the
    // user, "It doesn't need to be as big as it is currently. Some smaller booths, perhaps just one side, with curtains drawn that we can't
    // see into. On testing it, the walk all the way to the end room takes far too long". The east rooms and the room at the end gone)
    public const int WingCorrX0 = 30, WingCorrX1 = 33, WingCorrZ0 = 28, WingCorrZ1 = 46;
    public const int WingWestX0 = 25, WingWestX1 = 28, WingEastX0 = 35, WingEastX1 = 39;
    public static readonly (int Z0, int Z1)[] WingRooms = { (40, 44), (34, 38), (28, 32) };
    public const int WingEndX0 = 28, WingEndX1 = 35, WingEndZ0 = 14, WingEndZ1 = 20;
    private static bool WingFloor(int x, int z) =>
        (x >= WingCorrX0 && x <= WingCorrX1 && z >= WingCorrZ0 && z <= WingCorrZ1) ||
        WingRooms.Any(r => z >= r.Z0 && z <= r.Z1 && x >= WingWestX0 && x <= WingWestX1) ||
        // (each booth's way in from the corridor: the wall's cell between, its middle three rows open)
        WingRooms.Any(r => z >= r.Z0 + 1 && z <= r.Z1 - 1 && x == WingWestX1 + 1);
    // (the booths' block, walls and all: from the wall west of them to the corridor's west wall, the wall north of the last to the one south
    // of the first)
    private static bool BoothBlock(int x, int z) =>
        x >= WingWestX0 - 1 && x <= WingWestX1 + 1 && z >= WingRooms.Min(r => r.Z0) - 1 && z <= WingRooms.Max(r => r.Z1) + 1;

    private static int BuildWing(byte[] cells, byte[] raw, Dictionary<int, int> night, HqrFile bkg, ref MapBricks.BkgHeader header, List<string> log)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var set = new Dictionary<(int, int, int), (int Block, int Pos)>();
        void Put(int x, int y, int z, int block, int pos) => set[(x, y, z)] = (night.TryGetValue(block, out var n) ? n : block, pos);
        void Column(int x, int z, Func<int, (int X, int Z)> from)
        {
            for (var y = FloorLayer + 1; y < Height; y++)
            {
                var (sx, sz) = from(y);
                var at = At(sx, y, sz);
                if (cells[at] != 0) Put(x, y, z, cells[at], cells[at + 1]);
            }
        }
        int Mod(int a, int m) => ((a % m) + m) % m;
        bool F(int x, int z) => x is >= 0 and < Size && z is >= 0 and < Size && WingFloor(x, z);
        int floors = 0, tall = 0, low = 0;
        for (var z = 0; z < Size; z++)
        for (var x = 0; x < Size; x++)
        {
            if (F(x, z)) { Put(x, FloorLayer, z, Tile, Mod(x - 1, 3) + 3 * Mod(z - 1, 3)); floors++; continue; }
            // (the booths' walls all full height -- between them, along the corridor either side of each one's curtain, round their backs:
            // the camera, looking in from the south-east, sees the curtains and nothing behind them -- the user, 2026-11-17, "with curtains
            // drawn that we can't see into". Facing the corridor, the west wall's blocks; facing a booth to the south, the north wall's)
            if (BoothBlock(x, z) && (F(x + 1, z) || F(x, z + 1) || F(x - 1, z) || F(x, z - 1) || F(x + 1, z + 1) || F(x - 1, z - 1) || F(x + 1, z - 1) || F(x - 1, z + 1)))
            {
                // (every one of them Rick's west wall's, the walls running east-west too: his north wall's columns are half as high -- seven
                // layers to thirteen -- and over the one south of the first booth the camera saw its chair and its dancer. Only that wall's
                // first and third columns of four, z 36 and 38 of his bar: the second carries his ladder, a teal block on its top)
                var lower = Mod(x + z, 2) == 0 ? 0 : 2;
                Column(x, z, y => (West.X, West.Z + (y >= WestUpper ? Mod(x + z, 3) : lower)));
                tall++;
                continue;
            }
            bool south = F(x, z + 1), east = F(x + 1, z), north = F(x, z - 1), west = F(x - 1, z);
            bool diagBack = F(x + 1, z + 1), diagOther = F(x - 1, z - 1) || F(x + 1, z - 1) || F(x - 1, z + 1);
            // (tall only with nothing to walk on north or west of it, nor on those diagonals: a wall the camera looks past to a floor behind it
            // is low -- one by a side room's corner stood tall in the corridor's middle)
            if ((south || east || diagBack) && (north || west || diagOther))
            {
                // (between two of the rooms: low, two layers -- a tall one stood between the camera and the room behind it)
                Put(x, FloorLayer + 1, z, LowWall, Mod(x + z, 2)); Put(x, FloorLayer + 2, z, LowWall, Mod(x + z + 1, 2));
                low++;
            }
            else if (south || (diagBack && !east)) { Column(x, z, y => (North.X + Mod(x - North.X, 3), North.Z)); tall++; }
            else if (east) { Column(x, z, y => (West.X, West.Z + Mod(z - West.Z, y >= WestUpper ? 3 : 4))); tall++; }
            else if (north || west || diagOther || diagBack) { Put(x, FloorLayer + 1, z, LowWall, Mod(x + z, 2)); low++; }
        }
        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Size; x++)
        {
            var (block, pos) = set.TryGetValue((x, y, z), out var c) ? c : (0, 0);
            edits.Add(new Lba1GridCell(x, y, z, block, pos));
        }
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = raw[0];
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("Stella Entities' back rooms left out: LBA_BKG.HQR has 256 grids already"); return -1; }
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var library = bkg.Read(header.Bll + raw[0]);
        var hdr = header;
        var (bytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < hdr.MaxBrk && !bkg.IsEmpty(hdr.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(hdr.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + bytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + bytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + bytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        log.Add($"Stella Entities' back rooms: grid {gridNumber} -- a corridor (cells x {WingCorrX0}-{WingCorrX1}, z {WingCorrZ0}-{WingCorrZ1}), {WingRooms.Length} booths along its west side; {floors} floor cells, {tall} of tall wall, {low} of low");
        return gridNumber;
    }

    // A lift's part: a carrier on its own track, run from the scene's start (an actor's track starts by itself only when it moves by it)
    private static SceneActorModel LiftActor(int generic, int x, int y, int z)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z);
        a.Flags |= RaceTrackScenes.CarrierFlag;
        a.Move = 3;
        a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        return a;
    }
}

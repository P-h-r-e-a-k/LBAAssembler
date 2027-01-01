using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Celebration Island's four Dark Monk statuettes, the souvenir seller's (scene 95, the lava lake's chapter -- RaceTrackStory.LavaLake): all
// four there at once, found in any order (the user, 2026-11-27: "make sure today that the 4 statues on celebration island are obtainable
// ... The two we discussed, the one on the top of the building on the book, where we'll need to add a ladder up to. The one in the middle of
// the lava with a timing puzzle for the user to jump between the ... floating blocks ... Let's add the other two in above the jumps on the
// track, so Twinsen can just drive around to collect them"; "All statues should be visible at the same time and the user should be able to
// collect them in any order"). Till then they were four on the ground by the lap, each seen only once the one before was found -- the user
// found none (2026-11-26: "I can't see them anywhere").
//   - on the temple's book (the roof: decors 2-3 of the cube, the book's south half's top 10,660): a ladder up the temple's back -- its east
//     wall, the door being on its west -- from the ground beside it (CelebrationProps.Ladder, the game's ladder zone, type 6);
//   - on a column in the lava, west of the causeway (CelebrationProps.Pillar), high out of everyone's reach but the lift's: from the north
//     beach a slab sinking under the lava and coming up again, one sliding back and forth, and the lift in the lava's middle -- surfacing,
//     rising to the column's height, sinking back under (carriers on their tracks). Spaced for Twinsen's standing Sporty jump (the user,
//     2026-11-27: "measure Twinsen's static jump distance ... then just design our lava timing puzzle around this distance");
//   - over the lap's second and third jumps (the raised road's gaps: the lava causeway's, and the one behind the temple), in the air where
//     the car flies -- taken driving (scene 95's road is driven outside a race: RaceCarEngineFile's _drive file).
// Each its own game variable (StatuetteVars + k: 1 found); the seller's count (Q_STALL 2-6) goes up by one each time, once he has told of
// them -- and when he tells, it starts from those found already.
internal static partial class RaceTrackStory
{
    public const int StatuetteVars = 296;
    // (the lava lake's island shown: the game's variable 79 -- the statue risen -- still 0)
    private const int StatueRisenVar = 79;
    // the temple (cube-local units): its back wall, the book's south half's top and middle; the ladder's place along the wall, over the strip
    // of ground east of it (cells z 39-41)
    // (moved a cell back from the road with the temple, RaceTrackIsland.TempleBack; the ladder over the strip's ground, z 40-41)
    private const int TempleBackX = 13088 + RaceTrackIsland.TempleBack, BookTop = 10660, LadderAtZ = 20600, BookStatuetteX = 11288 + RaceTrackIsland.TempleBack, BookStatuetteZ = 19700;
    // the temple's door into its inside (scene 93) and the way out of it, moved with it
    private const int TempleInside = 93;
    // The lava's way, spaced for Twinsen's standing Sporty jump, measured on flat ground 2026-11-27 (E:/dump/TEMP/nov27/jump): 0.53 s
    // crouched, then 1.04 s in the air, landing 1,919 ahead (1,826 where the last drop starts), at most 714 up (1,343 out) -- so a slab's
    // middle 1,924 from the next's (StepHalf 512, 900 of lava between): jumped from about its middle, Twinsen lands in the next one's.
    // The lake west of the causeway is small for that -- ten cells across, a road deck on two sides (up to 7,100 at the lap's jump lips) and
    // the beaches on the others -- and everywhere in it is a jump from somewhere but its middle: so the lift there, out of a standing
    // jump's reach from every shore while it is down (102 to spare), and the column for the statuette at 7,900, out of reach of every shore,
    // deck and slab (+714 at the most) but the lift at its top, 7,500 (cube-local cells; heights):
    //   - the first slab off the west shore -- open ground to the lava's edge -- sinking under the lava and coming up; a jump from the lift
    //     and from the second (the north beach's edge and the lava river's banks are rock Twinsen can't cross, on foot or on the hoverboard);
    //   - the second sliding between its home -- a jump from the lift, and from the north-west corner's ground -- and 1.5 cells east;
    //   - the lift in the lake's middle: surfacing to 6,000, rising to 7,500, waiting, back down and under the lava;
    //   - the column a jump east of the lift at its top.
    // On the hoverboard (the user, 2026-11-27: "The hoverboard should also work for Twinsen to navigate between the floating stones") the way
    // is flown: off Twinsun it flies 543 over the lava, and over a stone near and under it (RACEMOD.CPP RaceMod_JetFloor) -- out over the
    // lava, onto a stone or the lift by letting go, up with the lift, and from its top across to the column; from down at the lava it
    // rises onto nothing higher.
    private const double StoneX = 26.75, StoneZ = 29.5, SlideHomeX = 30.35, SlideEastX = 31.85, SlideZ = 26.5, LiftX = 29.9, LiftZ = 29.7, BlockX = 33.4, BlockZ = 30.0;
    private const int SlabUp = 6000, SlabSunk = 5380, LavaLiftTop = 7500, BlockTop = 7900;
    // (an eruption of the lake's within this of the way moved off it -- an eruption hurts within 1,000)
    private const int EruptionClear = 1500;
    // (taken within this of Twinsen: on foot, a statuette on a top he stands on; the car's, in the air -- distance_3d)
    private const int FootTake = 900, FlightTake = 1300, FlightOver = 450;
    // (the ladder's zone this far out from the temple's back wall)
    private const int LadderZoneOut = 650;
    // (the ladder's zone number in scene 95 -- switched: echelle)
    private const int TempleLadderZone = 6;
    // (taken on foot only once he's on his feet: not in a jump nor falling -- the engine's HeroAirVar. Taken as he jumped up onto the
    // lava's block, the found object held him in the air, and he dropped short of the block into the lava -- the user, 2026-12-01:
    // "collecting a statue ... triggers text which stops Twinsen mid-air and is dropping him into the lava")
    private static readonly string OnHisFeet = $"0 == var_game({HeroAirVar})";
    // a statuette turning where it stands (its track: TurningStatuette's)
    private static SceneActorModel Turning(SceneActorModel a) { a.Move = 3; return a; }

    // the seller's count when he tells of them: from those found already (LavaSeller)
    internal static string StatuettesCounted() => string.Concat(Enumerable.Range(0, 4).Select(k => $@"
                        if (1 == var_game({StatuetteVars + k}))
                        {{
                            add_var_game({QStall}, 1);
                        }}"));

    // ... and the inventory's count of them (the exam pages' slot, PagesSlot) set to how many are found, not one added: a count the slot
    // still held -- an exam page the Dean never took back -- was counted with them (the user's game, 2026-12-14: two found, the slot at 3)
    internal static string StatuettesInSlot() => $@"
        set_var_game({PagesSlot}, 0);" + string.Concat(Enumerable.Range(0, 4).Select(k => $@"
        if (1 == var_game({StatuetteVars + k}))
        {{
            add_var_game({PagesSlot}, 1);
        }}"));

    internal static void CelebrationStatuettes(string gameDirectory, SceneStore store, RaceTrackReport? report, int lava, string before, List<string> log)
    {
        int Say(LavaLine l) => lava + (int)l;
        IslandFile ile;
        try { ile = IslandFile.Load(Path.Combine(gameDirectory, RaceTrackIsland.CelebrationLava.IleFile)); }
        catch (Exception e) when (e is IOException or InvalidDataException) { log.Add($"the statuettes left out: {e.Message}"); return; }
        // a statuette's script: there while the seller isn't beaten and it isn't found; taken within `take` (driving only, for the jumps'),
        // its sound; the first's line once Twinsen is out of the car -- once, whichever is the first: the user, 2027-01-01, "whenever Twinsen
        // picks up a statue he says the same line ... We only need to hear the line once at most" -- and his word at the fourth (Zoe's till
        // 2026-12-19: she isn't on the island)
        string Life(int k, string near, bool driving) => $@"void comportement_0()
{{
    if ({before} && 0 == var_game({StatuetteVars + k}))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({near}{(driving ? $" && {Driving} == comportement_hero()" : $" && {OnHisFeet}")})
    {{
        set_var_game({StatuetteVars + k}, 1);
        clr_holo_pos({StatuetteArrows[k]});
        // (into his inventory: the exam pages' slot, its count one more -- the found object shown on foot; in the car, taken as he
        // drives or flies by, nothing that would hold the game)
{StatuettesInSlot()}{(driving ? "" : $@"
        found_object({PagesSlot});")}
        if ({StallTold} <= var_game({QStall}) && {AllFound} > var_game({QStall}))
        {{
            add_var_game({QStall}, 1);
        }}
        sample({BonusSample});
        invisible(1);
        if ({string.Join(" && ", Enumerable.Range(0, 4).Where(o => o != k).Select(o => $"0 == var_game({StatuetteVars + o})"))})
        {{
            set_comportement(comportement_2);
        }}
        else
        {{
            set_comportement(comportement_3);
        }}
    }}
}}

// (the first of them found)
void comportement_2()
{{
    if ({Driving} != comportement_hero())
    {{
        message({Say(LavaLine.Statuette)});
        suicide();
    }}
}}

// (the others)
void comportement_3()
{{
    if ({Driving} != comportement_hero())
    {{
        if ({AllFound} == var_game({QStall}))
        {{
            message_obj(0, {Say(LavaLine.FourAlike)});
        }}
        suicide();
    }}
}}
";
        // (and their arrows on the holomap: where each is put, in the island's units -- RaceTrackStory.Hints)
        var arrows = new List<(int Position, int X, int Y, int Z)>();
        void Arrow(int k, int x, int y, int z) => arrows.Add((StatuetteArrows[k], 7 * IslandFile.CubeSize + x, y, 7 * IslandFile.CubeSize + z));
        // (a statuette turning slowly where it is: its track)
        const string TurningTrack = "label(0);\nangle(1024);\nangle(2048);\nangle(3072);\nangle(0);\ngoto(label_0);\n";
        int Ground(int x, int z) => (int)Math.Round(IslandOps.Altitude(ile, 7 * IslandFile.CubeSize + x, 7 * IslandFile.CubeSize + z) ?? 0);
        // (and the door in the lava lake's raced copy of the scene, 223)
        var raced = RaceTrackIsland.CelebrationLava.FirstScene;
        if (store.SceneExists(raced))
            GroupB.EditScene(store, raced, log, $"the temple's door into scene {TempleInside} in the raced copy, a cell back with it", model =>
            {
                foreach (var door in model.Zones.Where(z => z.Type == 0 && z.Num == TempleInside && z.X0 < 9500)) { door.X0 += RaceTrackIsland.TempleBack; door.X1 += RaceTrackIsland.TempleBack; }
                return _ => { };
            });
        // (the way out of the temple's inside to its door, a cell back with it)
        GroupB.EditScene(store, TempleInside, log, $"the way out of the temple to its door in scene {CelebrationScene}, a cell back with it", model =>
        {
            var moved = 0;
            foreach (var exit in model.Zones.Where(z => z.Type == 0 && z.Num == CelebrationScene && z.Info[0] < 9000)) { exit.Info[0] += RaceTrackIsland.TempleBack; moved++; }
            if (moved == 0) throw new NotTheGames($"no way out to scene {CelebrationScene}");
            return _ => { };
        });
        // (the island's cube for scene 95: (7,7) -- checked against the scene's own as it's edited)
        GroupB.EditScene(store, CelebrationScene, log, "the four Dark Monk statuettes, all there at once, found in any order (variables 296-299): on the temple's book (a ladder up its back), on a block in the lava (stepping slabs, sinking and sliding), over the lap's second and third jumps", model =>
        {
            if (model.CubeX != 7 || model.CubeY != 7) throw new NotTheGames($"scene {CelebrationScene} isn't cube (7,7)");
            var edits = new List<Action<SceneScripts>>();
            // (the temple's door, a cell back with it)
            foreach (var door in model.Zones.Where(z => z.Type == 0 && z.Num == TempleInside && z.X0 < 9500))
            {
                door.X0 += RaceTrackIsland.TempleBack; door.X1 += RaceTrackIsland.TempleBack;
                log.Add($"the temple's door into scene {TempleInside}: a cell back with it, x {door.X0}..{door.X1}");
            }
            var lakeShown = $"0 == var_game({StatueRisenVar})";
            void Put(SceneActorModel actor, string life, string? track = null)
            {
                var index = model.Actors.Count;
                var add = GroupB.Add(model, actor, life);
                edits.Add(scripts => { add(scripts); if (track is not null) scripts.SetText(index, ScriptKind.Track, track); });
            }
            string While(string what) => $"void comportement_0()\n{{\n    if ({what})\n    {{\n    }}\n    else\n    {{\n        suicide();\n    }}\n}}\n";

            // ---- 1: the book, and the ladder up the temple's back
            var foot = Ground(TempleBackX + 300, LadderAtZ);
            var ladder = CelebrationProps.Actor(gameDirectory, CelebrationProps.Ladder, TempleBackX + 20, foot, LadderAtZ, 1024);
            ladder.Flags |= 1u << 12;   // (no shadow)
            // (drawn by each pixel's depth, OBJ_ZBUFFER: its grab rails reach back over the book's edge, and in the software's way -- the
            // ground pasted back over an actor by the actor's one depth -- the book would cover them)
            ladder.Flags |= 1u << 20;
            // (drawn wherever its place is, NO_PRE_CLIP, the game's own flag for big objects: the engine leaves out an actor whose box is
            // off the screen (SORT.CPP), and the ladder's box is the small one at its foot -- from the book, its foot far down off the
            // screen, only its top's own prop was seen: the user, 2026-12-18, "On Celebration island when Twinsen is standing on the book
            // he can't see the full ladder, only the top is shown")
            ladder.Flags |= 1u << 19;
            // (walked past, not into: its box at its foot by the wall turned Twinsen aside along it as he walked up to climb, out of the zone)
            ladder.Armor = WalkOverArmour;
            // (its zone switched off with it once the statue has risen -- the lava lake's island gone: echelle)
            Put(ladder, $@"void comportement_0()
{{
    if ({lakeShown})
    {{
    }}
    else
    {{
        echelle({TempleLadderZone}, 0);
        suicide();
    }}
}}
");
            // (its top at the book's edge, a prop of its own: seen from the book -- CelebrationProps.BuildLadderTop)
            var ladderTop = CelebrationProps.Actor(gameDirectory, CelebrationProps.LadderTop, TempleBackX + 20, foot + CelebrationProps.LadderHigh, LadderAtZ, 1024);
            ladderTop.Flags |= (1u << 12) | (1u << 20);
            ladderTop.Armor = WalkOverArmour;
            Put(ladderTop, While(lakeShown));
            // (650 out from the wall: the game's step down onto a ladder from its top -- backing off the edge -- carries him 360 out from
            // it, and at 300 he left the zone a few rungs down and fell the rest: the user, 2026-11-30, "he's starting to climb down by
            // getting onto the ladder then dropping to the floor")
            model.Zones.Add(new SceneZoneModel
            {
                Type = 6, Num = TempleLadderZone, X0 = TempleBackX, X1 = TempleBackX + LadderZoneOut, Y0 = foot - 100, Y1 = BookTop + 300,
                Z0 = LadderAtZ - CelebrationProps.LadderHalf, Z1 = LadderAtZ + CelebrationProps.LadderHalf, Info = new[] { 1, 1, 1, 0, 0, 0, 0, 1 },
            });
            log.Add($"the temple's ladder: up its back wall (x {TempleBackX}) at z {LadderAtZ}, from the ground at {foot} to the book's top, {BookTop}");
            Put(Turning(MonkStatuette.Actor(gameDirectory, BookStatuetteX, BookTop, BookStatuetteZ, 1024)), Life(0, $"{FootTake} > distance_3d(0)", false), TurningTrack);
            Arrow(0, BookStatuetteX, BookTop, BookStatuetteZ);

            // ---- 2: the lava's block, and the slabs to it
            int Cell(double c) => (int)Math.Round(c * 512);
            // (the lake's eruptions -- the game's, one burst after another at its points 34-44, hurting whoever is within 1,000: one between
            // the old slabs threw Twinsen off into the lava -- any near the way moved to the lake's open lava away from it)
            var way = new[] { (StoneX, StoneZ), (SlideHomeX, SlideZ), (SlideEastX, SlideZ), (LiftX, LiftZ), (BlockX, BlockZ) }.Select(c => (X: Cell(c.Item1), Z: Cell(c.Item2))).ToArray();
            bool NearWay(int x, int z) => way.Any(w => Math.Sqrt((double)(w.X - x) * (w.X - x) + (double)(w.Z - z) * (w.Z - z)) < EruptionClear);
            var open = new Queue<(int X, int Z)>(new[] { (13600, 18200), (14336, 18688), (13312, 15300), (20700, 17400), (21000, 15600), (14600, 12500), (21500, 18000), (20000, 19500) }.Where(o => !NearWay(o.Item1, o.Item2)));
            var taken = new HashSet<(int, int)>();
            for (var point = 34; point <= 44 && point < model.TrackPoints.Count; point++)
                if (model.TrackPoints[point] is var tp && Math.Abs(tp.Y - 5700) < 200 && (NearWay(tp.X, tp.Z) || point is 36 or 37) && open.Count > 0)
                {
                    var to = open.Dequeue();
                    model.TrackPoints[point] = tp with { X = to.X, Z = to.Z };
                    log.Add($"the lake's eruption at point {point}: from ({tp.X}, {tp.Z}) to ({to.X}, {to.Z}), off the way to the statuette");
                }
            int Point(int x, int y, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
            SceneActorModel Carrier(int generic, int x, int y, int z)
            {
                var a = CelebrationProps.Actor(gameDirectory, generic, x, y, z);
                a.Flags |= RaceTrackScenes.CarrierFlag | 1u << 12; a.Move = 3;
                return a;
            }
            var block = Carrier(CelebrationProps.Pillar, Cell(BlockX), BlockTop, Cell(BlockZ));
            Put(block, While(lakeShown));
            // (the first slab: up four seconds, then under the lava two)
            {
                int up = Point(Cell(StoneX), SlabUp, Cell(StoneZ)), sunk = Point(Cell(StoneX), SlabSunk, Cell(StoneZ));
                Put(Carrier(CelebrationProps.Step, Cell(StoneX), SlabUp, Cell(StoneZ)), While(lakeShown),
                    $"label(0);\nspeed(420);\ngoto_point_3d({up});\nwait_nb_dizieme(40);\nspeed(520);\ngoto_point_3d({sunk});\nwait_nb_dizieme(20);\ngoto(label_0);\n");
            }
            // (the second: two and a half seconds at home -- a jump from the lift -- then out east and back)
            {
                int home = Point(Cell(SlideHomeX), SlabUp, Cell(SlideZ)), east = Point(Cell(SlideEastX), SlabUp, Cell(SlideZ));
                Put(Carrier(CelebrationProps.Step, Cell(SlideHomeX), SlabUp, Cell(SlideZ)), While(lakeShown),
                    $"label(0);\nspeed(650);\ngoto_point_3d({home});\nwait_nb_dizieme(25);\ngoto_point_3d({east});\nwait_nb_dizieme(10);\ngoto(label_0);\n");
            }
            // (the lift: surfaced three seconds -- jumped onto from the second slab at home -- up to the column's height, three seconds there,
            // down, under the lava a second and a half: who is still on it then goes into the lava)
            {
                int low = Point(Cell(LiftX), SlabUp, Cell(LiftZ)), top = Point(Cell(LiftX), LavaLiftTop, Cell(LiftZ)), sunk = Point(Cell(LiftX), SlabSunk, Cell(LiftZ));
                Put(Carrier(CelebrationProps.Lift, Cell(LiftX), SlabSunk, Cell(LiftZ)), While(lakeShown),
                    $"label(0);\nspeed(420);\ngoto_point_3d({low});\nwait_nb_dizieme(30);\nspeed(520);\ngoto_point_3d({top});\nwait_nb_dizieme(30);\n" +
                    $"goto_point_3d({low});\nspeed(420);\ngoto_point_3d({sunk});\nwait_nb_dizieme(15);\ngoto(label_0);\n");
            }
            Put(Turning(MonkStatuette.Actor(gameDirectory, Cell(BlockX), BlockTop, Cell(BlockZ), 3072)), Life(1, $"{FootTake} > distance_3d(0)", false), TurningTrack);
            Arrow(1, Cell(BlockX), BlockTop, Cell(BlockZ));
            log.Add($"the lava's column at cell ({BlockX}, {BlockZ}), its top {BlockTop}; the lift at ({LiftX}, {LiftZ}), {SlabSunk} to {SlabUp} to {LavaLiftTop}; the sliding slab ({SlideHomeX}-{SlideEastX}, {SlideZ}), the sinking slab ({StoneX}, {StoneZ}), from the west shore");

            // ---- 3, 4: over the second and third jumps -- the raised road's gaps, in the air over their middles
            var gaps = new List<(int[] Lip, int[] Land)>();
            if (report is not null)
                for (var i = 1; i < report.Raised.Count; i++)
                    if (report.Raised[i][3] == 0 && report.Raised[i - 1][3] > 0)
                    {
                        var end = i;
                        while (end < report.Raised.Count && report.Raised[end][3] == 0) end++;
                        if (end < report.Raised.Count) gaps.Add((report.Raised[i - 1], report.Raised[end]));
                        i = end;
                    }
            for (var j = 1; j <= 2; j++)
            {
                if (j >= gaps.Count) { log.Add($"WARNING: the statuette over the lap's jump {j + 1} left out: the lap has {gaps.Count} jumps"); continue; }
                var (lip, land) = gaps[j];
                int x = (lip[0] + land[0]) / 2 - 7 * IslandFile.CubeSize, z = (lip[1] + land[1]) / 2 - 7 * IslandFile.CubeSize, y = Math.Max(lip[2], land[2]) + FlightOver;
                if (x < 0 || z < 0 || x >= IslandFile.CubeSize || z >= IslandFile.CubeSize) { log.Add($"WARNING: the statuette over the lap's jump {j + 1} left out: not in scene {CelebrationScene}'s cube"); continue; }
                var s = Turning(MonkStatuette.Actor(gameDirectory, x, y, z, 0));
                s.Flags |= 1u << 12;
                // (flown through, not into: its box in the car's flight stopped the car dead in the air as it was taken, the jump's flight
                // over there -- left hanging over the lava behind the temple -- the user, 2026-11-30, "the second jump Twinsen seems to stop
                // mid jump to collect the missing statue")
                s.Armor = WalkOverArmour;
                Put(s, Life(1 + j, $"{FlightTake} > distance_3d(0)", true), TurningTrack);
                Arrow(1 + j, x, y, z);
                log.Add($"the statuette over the lap's jump {j + 1}: cell ({x / 512.0:0.#}, {z / 512.0:0.#}), {y} -- the gap from ({lip[0] / 512.0 - 448:0.#}, {lip[1] / 512.0 - 448:0.#}) to ({land[0] / 512.0 - 448:0.#}, {land[1] / 512.0 - 448:0.#})");
            }
            return scripts => { foreach (var e in edits) e(scripts); };
        });
        log.AddRange(NewArrows(gameDirectory, arrows, CelebrationScene, StatuetteArrowLabel, "the statuettes' arrows"));
    }
}

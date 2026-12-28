using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The White Leaf Desert's easter eggs (the user, 2026-11-04, of the proposal's picks: "Let's make all those changes"; the variables:
// RaceTrackStory.Eggs.cs; the lines at the end of DesertLines, from PageEgg on).
//   - The fourth exam page (the proposal: "three pages blew off the road, but a fourth landed somewhere only a jump reaches ... 'A page: How
//     to Pass Your Exams Without Studying. Step 1: let racing cars blow everyone else's papers away.' Given to the Dean: 'That's not one of
//     mine. ...Whose is it? Flick!' Flick, at her plinth: 'I have no idea what you mean.' A clover box."): a sheet of paper (sprite 238) in
//     the air over the jump at the crossing, beside the flight's line on the other side from the racing line's -- a car taking off from
//     that side of the ramp flies through it (EggPage 1, chapter 3; the page in the screen's top corner, as the other three's, and no line);
//     the Dean, talked to with it, reads it out himself and says it isn't his (2); Flick, then (3), and her clover box (inc_clover_box).
//     (The user, 2026-12-28: "the text displays on screen but nobody reads it, before the Dean says it isn't one of his. Let's voice this
//     line please, perhaps voiced by the dean" -- a line's voice goes by its number, so the page has no words any more as it's picked up.)
//   - Bù's lap record (the proposal: "a rune tablet by the Temple bend. Before the race: 'Twinsen can't read the runes. If only he still had
//     the Book of Bù.' After winning: the runes are clear to him: 'Here raced the chariot of Bù. Lap record: 1 minute 2 seconds. Nobody will
//     ever beat it.' Beat that time in a Desert race and the tablet gains a line: '...except Twinsen.' 50 kashes from the Dean."): a rune
//     tablet of its own (BuRuneTablet -- till 2026-12-19 the lava's floating block, entity 218's BODY 316, by the Temple of Bù's door: a
//     dark box the user took for an old marshal's plinth) beside Flick's plinth by the start line, read with Action; the lap
//     beaten is EggBu 1 (the race-track mode's lap_record=, set by the engine), and the Dean pays once (EggBu 2): after the race won, among
//     the lines out of the car, or in the School if the race was lost. The runes are clear to him from the Wizard's Diploma on (Q_PAGES 6),
//     not from the win: the win takes him off to the moon there and then, so they were never read (the sweep of 2026-11-05). And the
//     fourth page is the Dean's only once he has asked for his three (Q_PAGES 2): met first with it, his first words were the egg's.
internal static partial class RaceTrackStory
{
    // the Temple of Bù's first scene (its door is a cube-change zone of the Desert's outside scene there, 67), the Dean's reward, and the
    // clover box's sounds (the game's own clover box, scene 100's)
    private const int TempleOfBu = 10, BuReward = 50, CloverBoxSample1 = 662, CloverBoxSample2 = 663;
    // Bù's tablet beside the flag marshal: how far along the road from her place (cells, either way, the nearer first), how far its middle
    // keeps from her place and from the way between it and her place on the road at the start (her plinth, and her walk -- and Twinsen's to
    // her -- clear), how far off the road's verge, and how high it stands (BuRuneTablet's box: nothing built may stand in that); and the
    // reach to read it, from its ends too. As big as LBA1's Fortress Island stone since 2026-12-20, about five cells along the road and
    // two and a half deep: it stands further along from her plinth and further off the road than the small one did, and its ends and
    // sides need clear, level ground as its middle does (how far the ground may be under its foot's bottom, or over it: the foot course
    // is 265 high).
    private static readonly double[] TabletAlong = { 4.5, 5.5, 6.5 };
    private const double TabletFromHer = 3.6, TabletFromWalk = 3.0, TabletClear = 1.6;
    private const int TabletTall = (int)BuRuneTablet.High, TabletReach = 2000, TabletSag = 200, TabletSunk = 500;
    // (how far round each place along the road a spot is looked for, cells: off the road by its clearance, which her plinth's line isn't
    // -- the start line's roads all round her: within 2.5 cells every spot was too near one, or by the cube's edge she stands near)
    private const double TabletSearch = 5.0;
    // The fourth page over the jump: how far along the flight (its start to its landing), how far to the side of its line (cells), how high
    // over the take-off (units: a car flies 2,400 high at the flight's middle, the take-off 830, the crossing road under it 300 --
    // distance() counts only within 1,500 up or down, so the cars on that road never come near it), and how near the car flies to take it
    private const double PageAlong = 0.5, PageSide = 2.0;
    private const int PageOver = 1300, PageReach = 700;

    // The Dean's talk, before his own: Bù's record beaten (the race lost: won, it's paid out of the car), and the fourth page
    private static string DeanEggs(Func<DesertLine, int> say) => $@"            if ({BuBeaten} == var_game({EggBu}))
            {{
                message({say(DesertLine.DeanBu)});
                add_gold_pieces({BuReward});
                set_var_game({EggBu}, {BuPaid});
            }}
            else if ({PageFound} == var_game({EggPage}) && 2 <= var_game({QPages}))
            {{
                message({say(DesertLine.PageEgg)});
                message({say(DesertLine.DeanNotMine)});
                set_var_game({EggPage}, {PageGiven});
            }}
            else
";

    // ... Flick's, before hers: the page, and the clover box
    private static string FlickEggs(Func<DesertLine, int> say) => $@"            if ({PageGiven} == var_game({EggPage}))
            {{
                message({say(DesertLine.FlickNoIdea)});
                message({say(DesertLine.FlickBox)});
                inc_clover_box();
                sample({CloverBoxSample1});
                sample({CloverBoxSample2});
                set_var_game({EggPage}, {PageDenied});
            }}
            else
";

    // ... and after the race won, out of the car: the Dean pays for Bù's record
    private static string BuAfterRace(Func<DesertLine, int> say) => $@"        if ({BuBeaten} == var_game({EggBu}))
        {{
            message({say(DesertLine.DeanBu)});
            add_gold_pieces({BuReward});
            set_var_game({EggBu}, {BuPaid});
        }}
";

    // The page and the stone, into the Desert's scenes (`b`, saved with the rest of the chapter). `desert`: chapter 3's condition.
    private static void DesertEggs(IslandBeatsA b, RaceTrackReport report, Func<DesertLine, int> say, string desert)
    {
        // the fourth page, over the jump at the crossing, to the side of the flight's line
        if (report.Jumps.Count == 0) b.Log.Add("the fourth exam page left out: no jump");
        else
        {
            var j = report.Jumps[0];
            double mx = j.StartX + (j.LandX - j.StartX) * PageAlong, mz = j.StartZ + (j.LandZ - j.StartZ) * PageAlong;
            // (on the other side of the flight's line from the racing line's -- the opponents' line, PlanRacePath's, where it leaves the ramp:
            // a car flies on as far to the side as it took off, so off that line it has to take the ramp along its other edge to fly through
            // the page; not the line's nearest point to the flight's middle, which is on the road under it)
            var side = PageSide;
            var lineSide = report.RacePath.Count == 0 ? 0 : report.RacePath.MinBy(p => Math.Pow(p.X - j.StartX, 2) + Math.Pow(p.Z - j.StartZ, 2)) is var line ? (line.X - j.StartX) * -j.DirZ + (line.Z - j.StartZ) * j.DirX : 0;
            if (lineSide > 0) side = -PageSide;
            double x = mx - j.DirZ * side, z = mz + j.DirX * side;
            var y = (int)Math.Round(j.Height) + PageOver;
            var scene = b.SceneAt(x, z);
            if (scene < 0) b.Log.Add($"the fourth exam page left out: no scene at cell ({x:0.#}, {z:0.#})");
            else b.Edit(scene, $"the fourth exam page in the air over the jump, {Math.Abs(side):0.#} cells to the side of the flight's line at cell ({x:0.#}, {z:0.#}), {y} -- the racing line takes off {lineSide:0.#} cells to the other side (variable {EggPage} 0 -> {PageFound})", model =>
                IslandBeatsA.Add(model, RoadSprite(RaceTrackScenes.CubeLocal(x, model.CubeX), y, RaceTrackScenes.CubeLocal(z, model.CubeY), RaceTrackScenes.PaperSprite),
                    Pickup($"{desert} && 0 == var_game({EggPage})", PageReach, true, $"        set_var_game({EggPage}, {PageFound});\n        found_object({PagesSlot});\n", -1, -1)));
        }

        // Bù's tablet: beside the flag marshal's plinth by the start line, along the road from her, facing it (the user, 2026-12-19, the
        // tablet modelled: "let's reposition it next to the race marshall by the start line")
        if (GroupB.MarshalAt(report) is not { } her) { b.Log.Add("Bù's tablet left out: no flag marshal by the start line"); return; }
        if (report.LapX.Length < 3) { b.Log.Add("Bù's tablet left out: no lap"); return; }
        var entity = BuRuneTablet.Install(b.GameDirectory);
        if (entity.Entity < 0) { b.Log.Add($"Bù's tablet left out: {entity.Log}"); return; }
        b.Log.Add(entity.Log);
        int n = report.LapX.Length, near = Enumerable.Range(0, n).MinBy(i => Math.Pow(report.LapX[i] - her.X, 2) + Math.Pow(report.LapZ[i] - her.Z, 2));
        double lx = report.LapX[near], lz = report.LapZ[near];
        double ux = report.LapX[(near + 1) % n] - report.LapX[(near + n - 1) % n], uz = report.LapZ[(near + 1) % n] - report.LapZ[(near + n - 1) % n], ul = Math.Sqrt(ux * ux + uz * uz);
        if (ul < 1e-6) { b.Log.Add("Bù's tablet left out: the lap has no way at the marshal"); return; }
        ux /= ul; uz /= ul;
        // (her place on the road at the start: marshal_start=, the race file's numbers 11 and 12)
        var (wx, wz) = report.Marshal is { Length: >= 15 } mm ? (mm[11] / 512.0, mm[12] / 512.0) : (her.X, her.Z);
        // (why spots were turned down, for the log if none is found)
        var refused = new Dictionary<string, int>();
        bool No(string why) { refused[why] = refused.GetValueOrDefault(why) + 1; return false; }
        bool Clear(double px, double pz)
        {
            if (Math.Sqrt((px - her.X) * (px - her.X) + (pz - her.Z) * (pz - her.Z)) < TabletFromHer) return No("too near her plinth");
            double sx = wx - her.X, sz = wz - her.Z, sl = sx * sx + sz * sz;
            var t = sl < 1e-9 ? 0 : Math.Clamp(((px - her.X) * sx + (pz - her.Z) * sz) / sl, 0, 1);
            if (Math.Sqrt(Math.Pow(px - her.X - t * sx, 2) + Math.Pow(pz - her.Z - t * sz, 2)) < TabletFromWalk) return No("on her walk");
            var g = report.GroundAfter?.Invoke(px, pz) ?? her.Y;
            if (report.InTheWay(px, pz, g, g + TabletTall)) return No("a road over it");
            // (its ends along the road and its sides: nothing overhead there, and the ground about as high as under its middle)
            double across = BuRuneTablet.HalfAcross / 512.0, deep = BuRuneTablet.HalfDeep / 512.0;
            foreach (var (ex, ez) in new[] { (ux * across, uz * across), (-ux * across, -uz * across), (-uz * deep, ux * deep), (uz * deep, -ux * deep) })
            {
                var ge = report.GroundAfter?.Invoke(px + ex, pz + ez) ?? g;
                if (ge < g - TabletSag) return No("the ground falls away under an end or side");
                if (ge > g + TabletSunk) return No("the ground rises over an end or side");
                if (report.InTheWay(px + ex, pz + ez, ge, ge + TabletTall)) return No("a road over an end or side");
            }
            return true;
        }
        // (round a place along the road, the nearest first: off the road by TabletClear, the whole tablet inside its cube -- its half
        // breadth and depth along the cube's axes, and half a cell more: GroupB.SpotAt's 5 cells left none by her, 5.4 from her cube's
        // edge and the lap 6.4 the other way -- on ground about her height, and Clear; GroupB.SpotAt's way, each refusal counted)
        double edgeX = Math.Abs(ux) * BuRuneTablet.HalfAcross / 512.0 + Math.Abs(uz) * BuRuneTablet.HalfDeep / 512.0 + 0.5,
               edgeZ = Math.Abs(uz) * BuRuneTablet.HalfAcross / 512.0 + Math.Abs(ux) * BuRuneTablet.HalfDeep / 512.0 + 0.5;
        (int Scene, (double X, double Z, double Y, int Beta) At)? TabletSpot(double x, double z, double faceX, double faceZ)
        {
            if (report.GroundAfter is not { } ground) { No("no ground to stand on"); return null; }
            for (var r = 0.0; r <= TabletSearch; r += 0.5)
            {
                var steps = r == 0 ? 1 : (int)Math.Ceiling(2 * Math.PI * r / 0.5);
                for (var k = 0; k < steps; k++)
                {
                    double a = 2 * Math.PI * k / steps, px = x + r * Math.Sin(a), pz = z + r * Math.Cos(a);
                    if (OffRoads(report, px, pz) < TabletClear) { No("too near the road"); continue; }
                    double cx = px - Math.Floor(px / 64) * 64, cz = pz - Math.Floor(pz / 64) * 64;
                    if (cx < edgeX || cx > 64 - edgeX || cz < edgeZ || cz > 64 - edgeZ) { No("by a cube's edge"); continue; }
                    var g = ground(px, pz);
                    if (g < 200 || Math.Abs(g - her.Y) > 700) { No("not on ground at her height"); continue; }
                    if (!Clear(px, pz)) continue;
                    var scene = GroupB.OutsideScene(b.Store, b.Island, px, pz);
                    if (scene >= 0) return (scene, Facing((px, pz, g), faceX, faceZ));
                    No("in no outside scene");
                }
            }
            return null;
        }
        (int Scene, (double X, double Z, double Y, int Beta) At)? spot = null;
        foreach (var along in TabletAlong)
        {
            foreach (var side in new[] { 1.0, -1.0 })
            {
                // (facing the road across from it, square: its breadth along the road)
                spot = TabletSpot(her.X + ux * along * side, her.Z + uz * along * side, lx + ux * along * side, lz + uz * along * side);
                if (spot is not null) break;
            }
            if (spot is not null) break;
        }
        if (spot is not { } found)
        {
            b.Log.Add($"Bù's tablet left out: no ground clear beside the flag marshal at cell ({her.X:0.#}, {her.Z:0.#}) -- " +
                      (refused.Count == 0 ? "no spot off the road and on level ground to try" : string.Join(", ", refused.Select(r => $"{r.Value} {r.Key}"))));
            return;
        }
        var (stoneScene, at) = found;
        b.Edit(stoneScene, $"Bù's lap record: a rune tablet beside the flag marshal at cell ({at.X:0.#}, {at.Z:0.#}), {Math.Sqrt((at.X - her.X) * (at.X - her.X) + (at.Z - her.Z) * (at.Z - her.Z)):0.#} cells from her place (the race won: Q_PAGES {PagesWon}; beaten: variable {EggBu} {BuBeaten})", model =>
        {
            var stone = SceneOps.BlankActor(SceneGame.Lba2, RaceTrackScenes.CubeLocal(at.X, model.CubeX), (int)Math.Round(at.Y), RaceTrackScenes.CubeLocal(at.Z, model.CubeY), entity.Entity);
            stone.Body = BuRuneTablet.Generic; stone.Beta = at.Beta; stone.CoulObj = 9;
            return IslandBeatsA.Add(model, stone, Talker("0 <= chapter()", $@"            if ({PagesDiploma} > var_game({QPages}))
            {{
                message({say(DesertLine.RunesUnread)});
            }}
            else
            {{
                message({say(DesertLine.RunesRecord)});
                if (0 < var_game({EggBu}))
                {{
                    message({say(DesertLine.RunesExcept)});
                }}
            }}", TabletReach));
        });
    }
}

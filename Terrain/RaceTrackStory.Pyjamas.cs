using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Twinsen's pyjamas, the night of the spanking (the user, 2026-11-17, item 35 of the day's list: "When they get back up to the house let's
// have Zoe tell Twinsen to brush his teeth then go straight to bed. At this point we script Twinsen walking into the bathroom, and a few
// seconds later Twinsen comes back out again this time changed into traditional pyjamas complete with a long hat ... The following morning
// Twinsen should wake up in his pyjamas, and not be allowed to leave the house until he gets dressed again. Let's have his racing suit
// folded neatly on the chair to the left of the bed. Using action on the racing suit swaps Twinsen back into it and his pyjamas take their
// place on the chair"):
//   - PyjamaVar: 1 sent to wash (Zoe's word up from the chamber, RaceTrackStory.Evening's night house), 2 in his pyjamas (out of the bathroom
//     into the night's house), 3 dressed again (the chair, the morning after) -- the engine keeps his body the pyjamas' while it is 2
//     (RACEMOD.CPP pyjamas=, PyjamaLine; the body Citadel/CitadelPyjamas);
//   - sent to wash: to the bathroom's doorway, gone in it a few seconds and back in it in his pyjamas -- the bathroom itself never loaded
//     (the user, 2026-11-18: "instead of watching him going in there, let's have him turn invisible at the door way, then a few seconds
//     later reappear in the doorway facing the other way now dressed in his pyjamas. Let's never actually load the bathroom";
//     RaceTrackStory.Evening's night house);
//   - the house by day while he is in them: the front door shut (Twinsen's word there), his racing suit folded on the chair left of the bed
//     (block 48, cell 5,3 of the house's grid) -- Action by it and he is dressed, his pyjamas folded there instead from then on;
//   - whatever is on the chair, he can change into it with Action there, any time -- the user, 2026-11-24: "any clothes Twinsen has on the
//     chair by his bed he should be able to switch to at any time by using action": dressed, his pyjamas are on it, and Action has him in
//     them again (his clothes folded there instead, the front door shut till he dresses, as in the mornings);
//   - and the game's first morning too, after the dream (the user, 2026-11-18: "When Twinsen wakes up initially let's have him wake up in
//     his pyjamas, with his casual clothes on the chair for him to change into"): PolarDream's wake sets PyjamaVar to PyjamasOn, and in
//     the chair holds his everyday clothes (FoldedCasual) till he owns the racing suit (item 4, 2026-12-20) -- dressed, he is in them (the engine's GEN_BODY_TUNIQUE: his everyday
//     body till he has his tunic, ChoiceHeroBody).
internal static partial class RaceTrackStory
{
    public const int PyjamaVar = 265, PyjamasWash = 1, PyjamasOn = 2, PyjamasOff = 3;
    // (and the Imperial Hotel's white pair while HotelPyjamaVar is 1: RaceTrackStory.OtringalNight, 2026-12-19)
    internal static string PyjamaLine => $"pyjamas={PyjamaVar} {PyjamasOn} {Citadel.CitadelPyjamas.PyjamaBody}\n" +
                                         $"pyjamas={HotelPyjamaVar} 1 {Citadel.CitadelPyjamas.HotelPyjamaBody}\n" +
                                         // (the first game's nurse's uniform behind the bar's dressing screen: kept to the bar's scenes)
                                         $"pyjamas={NurseVar} 1 {Citadel.CitadelPyjamas.NurseBody} {string.Join(" ", NurseCubes)}\n";
    // the night house: a cell variable counting the moment after the lift is up; the hero's track's way to the bathroom (label ToBath, then
    // ToBath + 1 in its doorway, ToBath + 2 back out of it in his pyjamas); its points, from the lift in the storeroom (raised two layers)
    // down its two steps (x 10-11, z 12-13), across the bedroom to the bathroom's doorway (its opening x 6-7 in the north wall) -- found
    // walking it, 2026-11-17 -- and stopping in it short of its zone into the bathroom (x 3072-4095, z 0-560): the bathroom isn't loaded,
    // he is gone in the doorway BathDoorSeconds and back in it in his pyjamas (the user, 2026-11-18)
    private const int PyjamaWait = 46, ToBath = 160, BathDoorSeconds = 3;
    // (the night house's timekeeper, for a walk that never gets there: its track's labels -- his walk's seconds, over; Zoe's way to bed with
    // him in it already, over)
    private const int WatchHisWalk = 1, HisWalkOver = 2, WatchHerWay = 3, HerWayOver = 4, HisWalkSeconds = 30, HerWaySeconds = 50;
    // (its first point on the storeroom's raised floor before its steps, and he faces it before his first step, BathStartBeta: he walks
    // along goto_point's heading as he turns to it, and he comes up the lift facing however he walked onto it down in the chamber --
    // facing south-west he swung west and north round the lift, into the storeroom's corner west of the steps, and walked on the spot
    // there till the walk's half minute was up -- the user, 2026-12-18: "Twinsen's scripting just got stuck in-game after the spanking
    // scene and coming back up the elevator")
    private static readonly (int X, int Z)[] BathWay = { (5500, 8200), (5632, 7400), (5632, 6000), (5632, 4500), (3584, 1800), (3584, 700) };
    private static int BathStartBeta
    {
        get
        {
            var from = Citadel.CitadelHouseLift.Middle;
            var a = Math.Atan2(BathWay[0].X - from.X, BathWay[0].Z - from.Z) * 4096 / (2 * Math.PI);
            return ((int)Math.Round(a) % 4096 + 4096) % 4096;
        }
    }
    // the house by day: the chair's seat, the zones round the chair and before the front door, the front door's switch, a cell variable (his
    // word at the door said once a visit)
    private const int ChairSeatX = 5 * 512 + 290, ChairSeatY = 2048 + 450, ChairSeatZ = 3 * 512 + 256;
    private const int DressZone = 94, PyjamaDoorTry = 95, PyjamaDoorSwitch = 14, PyjamaSaid = 47;
    // (the chair's change made with Action: the key let go before the next -- the other change's own Action straight after it, the same
    // press, put him back as he was. A cell variable of the day house's, free: 48)
    private const int ChairHeld = 48;

    private static void Pyjamas(StoryParts p)
    {
        if (!p.Store.SceneExists(Citadel.CitadelHouseRooms.Bathroom)) { p.Log.Add("Twinsen's pyjamas left out: no bathroom"); return; }
        p.Edit(OpeningScene, "the mornings he wakes in his pyjamas (the game's first, after the dream; the one after the spanking): the front door shut till he dresses from the chair by his bed", model =>
        {
            var front = model.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == Citadel.CitadelNightHouse.Yard) ?? throw new NotTheGames("the house's front door");
            front.Info[4] = PyjamaDoorSwitch;
            // (each clear of every scenario zone the house has: an actor in two of them is in the later one only -- the dressing zone over the
            // bathroom door's kept its door shut, the user, 2026-11-17: "Twinsen's bathroom door is refusing to open"; and the door's word over
            // the game's own zone 3 at the front door, where Zoe's script lets her out. The word's zone just inside the front door's; the
            // dressing zone east of the chair, short of the bed's zone and south of the bathroom door's)
            var word = new SceneZoneModel { Type = 2, Num = PyjamaDoorTry, X0 = front.X0 - 256, X1 = front.X1 + 256, Y0 = front.Y0, Y1 = front.Y1, Z0 = front.Z0 - 450, Z1 = front.Z0 - 10, Info = new int[8] };
            var dress = new SceneZoneModel { Type = 2, Num = DressZone, X0 = ChairSeatX - 550, X1 = 7 * 512 + 254, Y0 = 2048 - 100, Y1 = 2048 + 1500, Z0 = 1720, Z1 = ChairSeatZ + 900, Info = new int[8] };
            foreach (var mine in new[] { word, dress })
            {
                var under = model.Zones.FirstOrDefault(z => z.Type == 2 && z.X0 <= mine.X1 && mine.X0 <= z.X1 && z.Z0 <= mine.Z1 && mine.Z0 <= z.Z1 && z.Y0 <= mine.Y1 && mine.Y0 <= z.Y1);
                if (under is not null) throw new NotTheGames($"the pyjamas' zone {mine.Num} would lie over the house's zone {under.Num}");
                model.Zones.Add(mine);
            }
            var clothes = Citadel.CitadelProps.Actor(Citadel.CitadelProps.FoldedSuit, ChairSeatX + Citadel.CitadelProps.FoldedShiftX, ChairSeatY, ChairSeatZ + Citadel.CitadelProps.FoldedShiftZ, 0);
            clothes.Armor = WalkOverArmour;
            return p.Add(model, clothes, $@"void comportement_0()
{{
    if ({PyjamasOn} == var_game({PyjamaVar}))
    {{
        // (his everyday clothes on the chair till he owns his racing suit, the suit after -- item 4, the overalls in the tunic's place: the
        // user, 2026-12-20: ""We need to make sure that Twinsen's correct clothes display on the chair when he's wearing his pyjamas, i.e. if
        // he already owns the racing outfit then that, else his casual clothes"")
        if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
        {{
            body({Citadel.CitadelProps.FoldedCasual});
        }}
        set_change_cube({PyjamaDoorSwitch}, 0);
        set_comportement(comportement_1);
    }}
    else if ({PyjamasOff} == var_game({PyjamaVar}))
    {{
        body({Citadel.CitadelProps.FoldedPyjamas});
        set_comportement(comportement_2);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeld}, 0);
    }}
    if ({PyjamaDoorTry} == zone_obj(0))
    {{
        if (0 == var_cube({PyjamaSaid}))
        {{
            set_var_cube({PyjamaSaid}, 1);
            message_obj(0, {EveningId(p.Say, EveningLine.TwinsenDressFirst)});
        }}
    }}
    else
    {{
        set_var_cube({PyjamaSaid}, 0);
    }}
    swif (1 == action())
    {{
        if ({DressZone} == zone_obj(0) && {Driving} != comportement_hero() && 0 == var_cube({ChairHeld}))
        {{
            set_var_game({PyjamaVar}, {PyjamasOff});
            body({Citadel.CitadelProps.FoldedPyjamas});
            set_change_cube({PyjamaDoorSwitch}, 1);
            set_var_cube({ChairHeld}, 1);
            set_comportement(comportement_2);
        }}
    }}
}}

// (dressed, his pyjamas on the chair: Action there and he is in them again, his clothes on the chair -- his everyday ones till he owns
// his racing suit, the suit after -- and the front door shut till he dresses)
void comportement_2()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeld}, 0);
    }}
    swif (1 == action())
    {{
        if ({DressZone} == zone_obj(0) && {Driving} != comportement_hero() && 0 == var_cube({ChairHeld}))
        {{
            set_var_game({PyjamaVar}, {PyjamasOn});
            if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
            {{
                body({Citadel.CitadelProps.FoldedCasual});
            }}
            else
            {{
                body({Citadel.CitadelProps.FoldedSuit});
            }}
            set_change_cube({PyjamaDoorSwitch}, 0);
            set_var_cube({PyjamaSaid}, 0);
            set_var_cube({ChairHeld}, 1);
            set_comportement(comportement_1);
        }}
    }}
}}
");
        });

        // the night's house (chapter 1's evening, home from the lighthouse): the same chair, the same change -- his pyjamas on it while he is
        // dressed, Action by it and he is in them with his clothes there instead; his clothes while he is in them, and Action dresses him
        // again. Sent to wash by Zoe (the Tralu bar's egg) he comes out of the bathroom in them as before, and the chair follows it (the user,
        // 2026-11-26: "When Twinsen comes home after the lighthouse scene there's no pyjamas on the chair for him to change into ... he should
        // be able to change into them if this easter egg hasn't been triggered"). No front door rule at night: Zoe's own word keeps it.
        if (!p.Store.SceneExists(NightHouse)) return;
        p.Edit(NightHouse, "the night's house: his pyjamas on the chair by the bed to change into, his clothes there while he is in them", model =>
        {
            var dress = new SceneZoneModel { Type = 2, Num = DressZone, X0 = ChairSeatX - 550, X1 = 7 * 512 + 254, Y0 = 2048 - 100, Y1 = 2048 + 1500, Z0 = 1720, Z1 = ChairSeatZ + 900, Info = new int[8] };
            var under = model.Zones.FirstOrDefault(z => z.Type == 2 && z.X0 <= dress.X1 && dress.X0 <= z.X1 && z.Z0 <= dress.Z1 && dress.Z0 <= z.Z1 && z.Y0 <= dress.Y1 && dress.Y0 <= z.Y1);
            if (under is not null) throw new NotTheGames($"the night chair's zone {dress.Num} would lie over the night house's zone {under.Num}");
            if (model.Zones.Any(z => z.Type == 2 && z.Num == DressZone)) throw new NotTheGames($"the night house has a zone {DressZone} already");
            model.Zones.Add(dress);
            var clothes = Citadel.CitadelProps.Actor(Citadel.CitadelProps.FoldedPyjamas, ChairSeatX + Citadel.CitadelProps.FoldedShiftX, ChairSeatY, ChairSeatZ + Citadel.CitadelProps.FoldedShiftZ, 0);
            clothes.Armor = WalkOverArmour;
            var hisClothes = $@"if (0 == var_game({Citadel.CitadelOveralls.OverallsSlot}))
        {{
            body({Citadel.CitadelProps.FoldedCasual});
        }}
        else
        {{
            body({Citadel.CitadelProps.FoldedSuit});
        }}";
            return p.Add(model, clothes, $@"void comportement_0()
{{
    if ({PyjamasOn} == var_game({PyjamaVar}))
    {{
        {hisClothes}
        set_comportement(comportement_2);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

// (his pyjamas on the chair: Action there and he is in them, his clothes there instead -- or in them by Zoe's washing, the chair after it)
void comportement_1()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeld}, 0);
    }}
    if ({PyjamasOn} == var_game({PyjamaVar}))
    {{
        {hisClothes}
        set_comportement(comportement_2);
    }}
    swif (1 == action())
    {{
        if ({DressZone} == zone_obj(0) && {Driving} != comportement_hero() && 0 == var_cube({ChairHeld}) && {PyjamasWash} != var_game({PyjamaVar}))
        {{
            set_var_game({PyjamaVar}, {PyjamasOn});
            {hisClothes}
            set_var_cube({ChairHeld}, 1);
            set_comportement(comportement_2);
        }}
    }}
}}

// (his clothes on the chair, he in his pyjamas: Action there and he is dressed again, his pyjamas on the chair)
void comportement_2()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeld}, 0);
    }}
    swif (1 == action())
    {{
        if ({DressZone} == zone_obj(0) && {Driving} != comportement_hero() && 0 == var_cube({ChairHeld}))
        {{
            set_var_game({PyjamaVar}, {PyjamasOff});
            body({Citadel.CitadelProps.FoldedPyjamas});
            set_var_cube({ChairHeld}, 1);
            set_comportement(comportement_1);
        }}
    }}
}}
");
        });
    }
}

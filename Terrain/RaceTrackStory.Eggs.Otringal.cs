using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Otringal's easter eggs (chapter 5; RaceTrackStory.Eggs.cs says what the eggs are; their lines are the last of Otringal's,
// RaceTrackStory.Otringal.cs OtringalLines). The user, 2026-11-04, of the proposal's picks: "Let's make all those changes".
internal static partial class RaceTrackStory
{
    // ---- Of all the race tracks (the proposal: "ask Rick a second time after he's played the race music: "Of all the race tracks in
    // all the towns in all the worlds, you drive into mine." Third time: "Here's looking at you, kid. Now go and win."" -- LBA2's Rick is
    // Casablanca's already): Rick, a copy of the game's (scene 137's actor RickActor, in his office in the Lower City, where the story
    // doesn't go), in the Casino the story sends Twinsen to (scene 135: Rick's Café had its tables too), by its bar -- his first line
    // the walkthrough's ("The Cup? I'll play you something fast for it.", docs/LBRA_STORY_SCRIPT.md), the second and the third and after
    // Casablanca's: what was said to him in a visit counted (var_cube RickTalks). (Not built: the race music he plays -- the line alone.)
    // (Since 2026-12-01 not placed: Rick is on his day off on the lounger by the Imperial Hotel's pool -- the user, 2026-11-30, "Rick in a
    // hawaiian shirt and shorts on the lounger by the pool": RickPoolScore. Kept for the lines it says and for putting him back.)
    private const int RickScene = 137, RickActor = 7, RickTalks = 71;
    // (where he stands: at the Casino's bar, between two of its stools, facing the room)
    private static readonly (int X, int Y, int Z, int Beta) RickAt = (22600, 512, 12100, 3072);

    // (lyra, black: while the race is full -- Q_FEE 1, RaceTrackStory.OtringalDays -- where to find Lyra, and what he saw of the black
    // car's driver, 2026-11-19, the user: "somebody who knows somebody")
    private static void RickAtTheCasino(IslandBeatsA b, string when, int cup, int joint, int kid, int lyra = -1, int black = -1, string first = "")
    {
        if (Copy(b.Originals, RickScene, RickActor) is not { Entity: >= 0 } rick || !b.Store.SceneExists(CasinoScene))
        {
            b.Log.Add($"Rick left out: no Rick in his office (scene {RickScene}'s actor {RickActor}), or no Casino");
            return;
        }
        b.Edit(CasinoScene, "Rick by the Casino's bar: the Cup, then Casablanca (var_cube " + RickTalks + ")", model =>
        {
            rick.X = RickAt.X; rick.Y = RickAt.Y; rick.Z = RickAt.Z; rick.Beta = RickAt.Beta; rick.Move = 0;
            var full = lyra < 0 ? "" : $@"            if ({FeeFull} == var_game({QFee}))
            {{
                message({lyra});
                message({black});
                {Clue(ClueCasino)}
            }}
            else
            {{
";
            return IslandBeatsA.Add(model, rick, Talker(when, first + full + $@"            add_var_cube({RickTalks}, 1);
            if (1 == var_cube({RickTalks}))
            {{
                message({cup});
            }}
            else if (2 == var_cube({RickTalks}))
            {{
                message({joint});
            }}
            else
            {{
                message({kid});
            }}" + (lyra < 0 ? "" : $@"
            }}")));
        });
    }

    // ---- Rick's pool, Rick's score (since 2026-12-01 -- the user, 2026-11-30: "Rick in a hawaiian shirt and shorts on the lounger by the
    // pool"): Rick on his day off on the lounger Lyra sat on, scoring the dive as she did, the same lines (RickPoolScore, below). What follows
    // is how she came to be there and what was found placing her, all of it his now.
    // ---- Lyra's pool, Lyra's score (the proposal: "in the Imperial Hotel (scene 81), the running jump on the stairs that dives Twinsen
    // into the pool. During the Cup, Lyra is on a sun lounger by the pool on her day off: "Nine point five. You lose half a point for the
    // splash." Do it again: "Eight. You're showing off."" -- the dive the lava lake's (LavaDive) is made from): Lyra, the Cup's marshal --
    // the race-track mode's (TempleMarshal.GridGirlRig: the Imperial Hotel's own Sup, entity 317, in her bikini, the entity's body 40 and
    // her animations, her flags held like a judge's scorecards) -- standing on the pool's deck in chapter 5, beside where the dive comes
    // down. (The hotel has no sun lounger: she stands.)
    // The dive (the hero's life there: his track to label 10 in the stairs' zone 10, anim(76)) ends in the water, and Twinsen can't swim:
    // the pool has him, a clover is used and the game takes him back to where he last stood (OBJECT.CPP UseOneClover: RestartValidePos,
    // the scene as it was then -- every actor's state and var_cube with it -- but for the clovers, one fewer). So she can't watch the
    // dive itself (what she'd see is undone); she keeps the clovers Twinsen has (var_cube PoolClovers) and, when he has one fewer, he has
    // been in the pool: her score, raising her flags -- the first dive of a visit's, then the other's (var_cube PoolDives, kept: the scene
    // is saved again when Twinsen next leaves the ground). (A clover lost to anything else in the hotel would be a dive to her: nothing
    // else there takes one in chapter 5. With no clover left the game is over, and nobody scores.)
    // (var_cube 74: Twinsen has gone into the pool's water -- the engine's pool_splash=)
    internal const int PoolSplash = 74;
    // The achievements (RACEGAME.CPP's list; the race file's achieve= lines): Zoe's spanking is the chamber's var 96 at Scolded, the postcards the last card
    // variable at its reward, the Dinofly's talk var 194 (PolarDinofly), Stella Entities and the telescope's field the scenes. Not yet: the palace dungeon
    // and the bowling alley (the achievements' ids are in the engine's list already).
    internal static readonly string[] Achievements =
    {
        $"achieve=spanked var {Drunk} {Scolded}",
        $"achieve=postcards var {EggLastCard} {PostcardsRewarded}",
        // (and each card found into the player's scrapbook as it is found -- RACEMOD.CPP postcards=, RACEGAME.CPP's Scrapbook page)
        $"postcards={EggLastCard} {EggCards} {PostcardCount}",
        $"achieve=dinofly var {Terrain.Polar.PolarDinofly.TalkedVar} 1",
        $"achieve=stella scene {StellaEntities.Scene}",
        // (the Wizard and the cow as the telescope shows them -- its view on, ScopeVar -- not the cow's field walked into: the user, 2026-11-12,
        // "should fire when we watch the wizard with the cow through the telescope, not when we're close to the cow")
        $"achieve=telescope var {ScopeVar} 1",
        $"achieve=bowling scene {BowlingAlley.Scene}",
        // (the palace's dungeon, five layers under its rooms 159 and 163, its floor at 6,800: Twinsen in either, under 7,400)
        "achieve=dungeon below 159 7400",
        "achieve=dungeon below 163 7400",
        // (the Temple of Bú's ten skeleton skittles down at once, a strike -- RaceTrackStory.TempleRemodel; shown once the engine's own list,
        // RACEGAME.CPP s_ach, has "strike" in it)
        $"achieve=strike var {StrikeVar} 1",
        // (the Wannies' mine skate park, opened from the Achievements page once Twinsen owns the Hoverboard -- its slot, FLAG_PROTOPACK, 12: 1 the
        // board, 2 the hair dryer; the user, 2026-11-30, "Add it to the achievements menu")
        $"achieve=skatepark var {SkateParkBoardVar} 1",
        // (Island CX's secret arcade, its hall entered -- replayed from the Achievements page into the lift's car as it arrives; the user,
        // 2026-12-04)
        $"achieve=arcade scene {ArcadeRoom.Scene}",
        // (Celebration Island's secret ballroom, its hall entered -- replayed from the Achievements page at its doors: Ballroom.BallroomRoom)
        $"achieve=ballroom scene {Ballroom.BallroomRoom.Scene}",
        // (the cloud over the Elevator Platform where God sits, up its lift -- replayed from the Achievements page at the lift: Heaven.HeavenIsland)
        $"achieve=heaven scene {Heaven.HeavenIsland.Scene}",
    };
    // (the Hoverboard's slot: RaceTrackStory.CycleShop's HoverboardItem)
    private const int SkateParkBoardVar = 12;
    // (the dives' var_cubes: the clovers kept, the dives scored -- Lyra's, his now)
    private const int PoolClovers = 72, PoolDives = 73;
    // (the clovers: the game variable FLAG_CLOVER (COMMON.H), at most MAX_CLOVER_BOX)
    private const int Clovers = 251, MostClovers = 10;
    // Lyra's places, his now: (on the deck at the pool's south side, a few cells from where the dive lands -- (18278, 1536, 18432) -- facing
    // the water)
    // (since 2026-11-19 lying on one of the loungers by the pool, on her back -- the user, "Lyra by the pool in the Imperial hotel seems to
    // have a massive shadow and this is the closest Twinsen can get to her. Let's reposition her to one of the loungers by the pool
    // instead": the game's own second deck chair (Citadel/CitadelProps.Pool: DeckChairs -- the first is Johnny Rocket's), her head to its
    // backrest, -z, her feet to +z, facing +z (TempleMarshal.Lie); no shadow -- hers was the massive one)
    // (since 2026-11-27 sitting up on it -- the user, 2026-11-26: "Lyra currently just lays on the sunbed and only moves her head, also her
    // legs look weird, let's have her sat up, and to lift her head fully up when she talks to Twinsen" -- TempleMarshal.Sit: her hips'
    // pivot over the seat's sling, ahead of the chair's raised back -- the back's cell, z 10, its front edge -- her legs along the seat to
    // +z, facing +z)
    // (since 2026-12-01 Rick sitting there the same way -- OtringalRick.SitAt: his hips' pivot over his place, his barrel's bottom in the
    // sling, leant back into the raised back; these numbers if his body can't be read)
    private const int RickSitBottom = -462;
    private static readonly (int X, int Y, int Z) RickSitHead = (0, 333, -281);
    private const uint PoolNoShadow = 1u << 12;

    // (`talk`: what the one on the lounger says to Action. Lyra's at the start line was the same by the pool: Twinsen who met her there first
    // couldn't reach her to talk -- the user, 2026-11-09/11: "the only thing to work on for Otringal is being able to talk to Lyra so we don't
    // have a softlock". From the pool's edge: PoolReach)
    // (since 2026-12-11 from beside the lounger, facing him: 3,200 all round reached the hotel's other people by the pool -- 1,328 and 1,881
    // from him -- and he answered Action said to them; the user, 2026-12-11: "Inside the Imperial hotel, this NPCs trigger zone is too big
    // causing them to respond when Twisnen talks to one of the other NPCs nearby". Twinsen turned to him within PoolFacing, 45 degrees --
    // angle_obj(0), GERELIFE.CPP LF_ANGLE_OBJ: Twinsen's heading against the way to Rick -- and within PoolReach of his hips: by the lounger's
    // sides or its foot; talking to the others from their far side is past it, and from their near side faces away from him)
    private const int PoolReach = 1500, PoolFacing = 512;
    // A speaker's bubble put at a place of its own, from the actor's (BUBBLES.TXT in the game folder, a line a speaker: scene, actor, the
    // place's x, y and z from the actor's -- RACEMOD.CPP RaceMod_BulleAt): the line for that scene's actor written again, the others kept
    internal static void SpeechBubbleAt(string gameDirectory, int scene, int actor, (int X, int Y, int Z) at)
    {
        var path = Path.Combine(gameDirectory, "BUBBLES.TXT");
        var lines = File.Exists(path) ? File.ReadAllLines(path).Where(l => !l.StartsWith($"{scene} {actor} ", StringComparison.Ordinal)).ToList() : new List<string>();
        lines.Add($"{scene} {actor} {at.X} {at.Y} {at.Z}");
        File.WriteAllLines(path, lines);
    }

    // Rick on the lounger (OtringalRick: the game's Rick, entity 302, in his body Hawaiian -- the Hawaiian shirt and shorts -- sitting,
    // OtringalRick.Sit), chapter 5 (`when`): to Action from the pool's edge `talk` (the caller's lines: a script's statements, indented as
    // an if's body is); the dive into the pool scored, the first of a visit `nine`, the others `eight` (var_cube PoolDives), his hand up with
    // the score (OtringalRick.SitScore). His speech bubble at his head as he sits.
    private static void RickPoolScore(IslandBeatsA b, string when, int nine, int eight, string talk)
    {
        if (!b.Store.SceneExists(HotelScene)) { b.Log.Add($"Rick by the pool left out: no Imperial Hotel (scene {HotelScene})"); return; }
        if (Copy(b.Originals, RickScene, RickActor) is not { Entity: OtringalRick.Entity } original)
        {
            b.Log.Add($"Rick by the pool left out: scene {RickScene}'s actor {RickActor} isn't the game's Rick (entity {OtringalRick.Entity})");
            return;
        }
        // (a script compares a value with a number: the clovers kept, and compared, one number at a time)
        var keep = string.Concat(Enumerable.Range(0, MostClovers + 1).Select(k => $@"    if ({k} == var_game({Clovers}))
    {{
        set_var_cube({PoolClovers}, {k});
    }}
"));
        // (Twinsen swims in the pool now -- PoolSwim, RACEMOD.CPP pool_splash= -- and the dive no longer costs a clover: the engine sets var_cube
        // PoolSplash as he goes into the water, and the one on the lounger scores it)
        var fewer = $@"    if (1 == var_cube({PoolSplash}))
    {{
        set_var_cube({PoolSplash}, 0);
        set_comportement(comportement_3);
    }}
";
        var (bottom, head) = (RickSitBottom, RickSitHead);
        try { (bottom, _, head) = OtringalRick.SitGeometry(b.GameDirectory); }
        catch (Exception e) when (e is InvalidDataException or IOException or IndexOutOfRangeException) { b.Log.Add($"Rick sitting: his body not read ({e.Message}) -- placed by the usual numbers"); }
        var rickAt = OtringalRick.SitAt(bottom);
        // (his head as he sits, leant back: for his speech bubble, a little over it)
        var headAt = (head.X, head.Y + 230, head.Z);
        b.Edit(HotelScene, $"Rick on his day off by the hotel's pool, in his Hawaiian shirt and shorts on the lounger: his score for the dive (var_cube {PoolClovers}, {PoolDives})", model =>
        {
            var rick = SceneOps.BlankActor(SceneGame.Lba2, rickAt.X, rickAt.Y, rickAt.Z, OtringalRick.Entity);
            // (not shoved by what he sits on: CHECK_OBJ_COL off -- with it the engine pushed Lyra out of the lounger's box and along the deck to
            // the ladder; and no brick collision nor falling -- on the game's deck chair, its bricks, the engine lifted her onto their top and
            // stood her up)
            rick.Body = OtringalRick.Hawaiian; rick.Anim = OtringalRick.Sit; rick.Beta = rickAt.Beta; rick.Flags = PoolNoShadow;
            // (walked past, not into: Lyra's box was the flag marshal's rig's, standing, its flags out -- about 3,400 round her -- and on the
            // lounger it walled off the deck all about the pool and the stairs up, invisible: the user, 2026-11-21, "There seems to be an
            // invisible wall here in the imperial hotel blocking Twinsen right in front of him" (three places; Twinsen's obj_col her). His is
            // his standing body's, within the lounger; walked over all the same. The lounger's own bricks stop Twinsen at it. His text's
            // colour the game's Rick's)
            rick.CoulObj = original.CoulObj; rick.Armor = RaceTrackStory.WalkOverArmour;
            var index = model.Actors.Count;
            // (his speech bubble at his head as he sits -- the game puts it at his box's top, standing: well above and beside him -- Lyra's,
            // the user, 2026-11-24: "Lyra's speech bubble is a little far from her head")
            SpeechBubbleAt(b.GameDirectory, HotelScene, index, headAt);
            // (his talking animation his sitting one: the engine plays a speaker's set_anim_dial animation while he speaks -- by default the
            // talking one, standing, and with none of his own there the standing one -- then puts him back: talked to, Lyra stood up through
            // the lounger and slid back, the user, 2026-11-21: "causes her to move and rubber band back ... causing her to stand through the
            // chair", MESSAGE.CPP InitWhoSpeak)
            var add = IslandBeatsA.Add(model, rick, $@"void comportement_0()
{{
    set_anim_dial({OtringalRick.SitTalk});
    if ({when})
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
{keep}    set_comportement(comportement_2);
}}

void comportement_2()
{{
    swif (1 == action())
    {{
        if ({PoolReach} > distance(0) && {PoolFacing} > angle_obj(0))
        {{
{talk}
        }}
    }}
{fewer}}}

void comportement_3()
{{
    add_var_cube({PoolDives}, 1);
    set_track(label_1);
    if (1 == var_cube({PoolDives}))
    {{
        message({nine});
    }}
    else
    {{
        message({eight});
    }}
    set_comportement(comportement_1);
}}
");
            return scripts =>
            {
                add(scripts);
                scripts.SetText(index, ScriptKind.Track, $@"label(0);
anim({OtringalRick.Sit});
stop();

label(1);
anim({OtringalRick.SitScore});
wait_anim();
anim({OtringalRick.Sit});

label(2);
stop();
");
            };
        });
    }
}

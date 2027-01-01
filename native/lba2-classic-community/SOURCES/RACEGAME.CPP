/* RACEGAME: the race game -- LBA Assembler's race tracks played as a game of their own, the standalone Little Big Halloween Racing
 * Adventure (2026-10-16), on when RACEGAME.TXT is beside the game's data (its installer writes it). The game's main menu is then the race
 * game's (GAMEMENU.CPP MainGameMenu asks RaceGame_Menu), in the retail game's look:
 *     Resume (online and in the story)   Story Mode   Racing   Options   Feedback   Quit
 * Racing: Track select, Specials, Multiplayer, Best laps and Shared tracks (RacingPage).
 * Esc in a race or time trial of one player's: the pause menu, PausePage.
 * Story Mode and Track select are greyed and passed over until the file opens them. Track select (2026-10-22): the code RACEGAME.TXT
 * asks for first (tracks_code=; once a run, CodePage), then its tracks in the file's order (TracksPage), each a race or a time trial as a
 * special is -- but its car from the car grid (GridPage: every gridcar= of the file, 7 by 7 a page, each drawn small once as its page
 * opens), not the specials' car page. Specials: the special tracks, then a race (the line-up,
 * the power-ups) or a time trial (Twinsen alone, no power-ups); a race on a track with levels (its race file has
 * difficulty_level= lines: the Temple of Bú's, 2026-10-17) then its difficulty, easy, medium or hard (the last one chosen first);
 * then the car, its body turning on the page; then the race -- the special's race file with the car's and the race game's keys
 * (RACEMOD.CPP drive_as=, start_scene=, start_in_car=, race_laps=, end_to_menu=, trial=, difficulty=) written to RACE_NOW.TXT in
 * the user's folder and loaded (RaceMod_LoadFile), and a new game at the start line, no introduction. A time trial's fastest single lap
 * (2026-10-18; before, its whole time) goes to the track's best laps, its ten fastest, kept in BESTTIMES.TXT in the user's folder; Best
 * laps shows them (a time trial is the same at every level: Twinsen alone, no opponents' levels to it). A race's laps, and a qualifying
 * lap's, never go there.
 * The first run (2026-10-17): the player's first race or time trial is preceded by the controls page, and the first race with power-ups
 * by the power-up page (the track's own power-ups, each in its item box with what it does) -- right after the car page, as the race is
 * loaded, before its scene: Enter turns the pages, Esc skips them. Options shows them again (its row "Race controls, power-ups"
 * -- two rows, Power-ups and Race controls, until 2026-10-19, when Updates took the menu's last place: GAMEMENU.CPP OptionsMenu asks
 * RaceGame_OptionsMenu). The first race always starts with a qualifying lap; once one has been driven, a race asks after
 * the car page -- a qualifying lap, or none and Twinsen at the back of the grid (RACEMOD.CPP grid_back=) -- the last answer chosen first.
 * The player's settings, RACEGAME_SETTINGS.TXT in the user's folder ("key=value" lines; other keys are kept as they are):
 *     controls_seen=1  powerups_seen=1     the first run's pages shown
 *     qualified=1                         a qualifying lap driven (RaceGame_Qualified): it may be skipped from then on
 *     skip_qualifying=0|1                 the last answer
 *     difficulty=0|1|2                    the difficulty chosen last (LevelPage)
 *     story_difficulty=0|1|2              Story Mode's: every race of the story (2026-11-06; LevelPage(1), StoryResolved)
 *     updates=auto|ask|off                new versions installed when the game is closed, asked first, or not looked for (auto)
 *     update_check=launch|weekly|manual   when the game checks for a new version (none: launch; updates=off, from before there was a
 *                                         choice: manual)
 *     update_checked=<unix time>          when the game last started the updater (0: never)
 *     reports=ask|auto|off                bug reports (the installer's BugReport.cs): asked once, then sent or not; Options' Bug reports page
 *     minimap=1|0                         the race's mini-map, bottom right, on (the first time) or off (Options, "Window and
 *                                         updates"; RACEMOD.CPP DrawMinimap asks RaceGame_Minimap)
 *     camera=0|1|2                        the race camera's view: inside the car, just behind it, further back (the first
 *                                         time: Further back, 2026-10-21) -- Options, Camera ("Race view"), or V (a pad's
 *                                         Back button) during a race (RACEMOD.CPP camera=; RaceGame_CameraChosen)
 *     ghost=0|1|3|4|5|7                   the ghost chosen last on a time trial's ghost page: none, the player's own best lap, the
 *                                         game's Easy, Medium, Hard or Extreme ghost (RACEMOD.CPP ghost=)
 *     ghost_beaten=<1|2|3|4>|<track>      the game's ghosts beaten on a track: Easy, Medium, Hard, Extreme -- each beaten opens the next
 *                                         (a harder one's time beaten racing an easier one counts too)
 *     trial_laps=1|3|5|10|0               a time trial's laps, chosen last on its laps page (0: endless, until the player stops)
 *     <id>_unlocked=1                     a car won (its car= line's unlock=<id>: pumpkin_unlocked=1, the pumpkin F1)
 * Unlocking a car (2026-10-20 -- the user: a congratulations "featuring the F1 Pumpkin car, with a message saying they've unlocked the
 * pumpkin for use in time trials. Let's hold this car back until it's unlocked"): a car whose car= line says unlock=<id> is shown on the
 * car page dark, a padlock over it and how it is won (hint=), and can't be taken until the player wins a race -- first over the line, at
 * any difficulty (RaceGame_Finished: a race, not a time trial). That win unlocks it for good (<id>_unlocked=1) and, once, the
 * congratulations follow the race (RaceGame_Celebrate: RACEMOD.CPP goes to the menu a moment after the line, without its "You beat ...!"):
 * the car turning, fireworks over the page and RACESOUNDS/FIREWORK.WAV (CelebratePage). A car unlocked "for trial" is taken for time trials
 * only: on the page for a race it is shown, "For time trials", and not taken.
 * Updates (2026-10-19): the installer leaves a copy of itself in the game's folder, Update\LBRA-Setup.exe. At the start (the race game
 * as a player runs it: none of the command harness's flags, so never an editor's Play or a scripted test -- those skip the menu), when
 * the check is due -- every launch by default, once a week, or never, the player's choice (2026-10-31, the user: "change the update check
 * to run in the background on game launch ... users can still opt for either weekly or manually") -- the game starts it hidden --
 * `--check-update "<install dir>" --wait-pid <its pid>` (RACEUPDATE.CPP) -- and goes on: the updater looks for a new version (the newest
 * GitHub release), downloads it, and installs it once the game is closed (or asks first), keeping the player's User\ folder. Options,
 * Updates: when it checks, what comes of a new version (Automatic, Ask first) and "Check for updates now" (`--manual`); the updater's last
 * word (Update\status.txt, "<unix time>|<text>") under them.
 *
 * RACEGAME.TXT, "key=value" lines ('#' starts a comment), UTF-8:
 *     title=<the game's name>
 *     story=0|1  tracks=0|1        Story Mode, Track select open (0: greyed)
 *     special_lock=<code>|<id>|<banner>   after a special= line: its row greyed until <code> is typed on the Specials page (<id>_unlocked=1 and <id>cars_unlocked=1),
 *                                  a strip saying <banner> over its row, locked or not
 *     laps=<n>                     a race's laps (3), unless its race file has its own (race_laps=: the Temple of Bú's five)
 *     end_to_menu=<ms>             a finished race back to the menu this long after its end (8000)
 *     special=<name>|<race file>|<time trial file>|<start scene>     files beside the game's data (and so are those they name)
 *     track=<name>|<race file>|<time trial file>|<start scene>       one of Track select's, the same (a race file with sprint=1: no
 *                                  qualifying lap asked; a race won on a track unlocks no car -- the hints name the special's race)
 *     tracks_code=<digits>         Track select asks for them first (none: it doesn't); given right, open for the rest of the run
 *     story_file=<set file>        Story Mode's: LBA2 played as a game, its islands' tracks raced where the story has them (RACEMOD.CPP
 *                                  track=; the installer's LBA Assembler WriteStorySet) -- New story (LBA2's new game, its introduction
 *                                  first) or Continue (the story's own save, story.lba in the saves' folder: current.lba as it was each
 *                                  time the menu opened in the story -- the race game's races have current.lba too)
 *     story_code=<digits>          Story Mode asks for them first, as Track select does (2026-10-29, the user: "Let's temporarily
 *                                  passcode gate story mode with the code 4 3 2 1")
 * The story unlocks cars (2026-10-29, the user: "Let's gate different cars to be unlocked by completing different island tracks in story
 * mode"): a car whose unlock=<id> a story track's file names (RACEMOD.CPP unlock_win=, unlock_beat=) is won there -- Raph's time beaten,
 * a race won -- for good (RaceGame_StoryUnlock). And 7777 typed on a car page (the specials' or the car grid), no prompt, unlocks every car
 * (the user: "gate the cars without a prompt have then all unlocked if a user types in 7777 on the car select screen").
 *     gridcar=<as car=>            a car of Track select's car grid (the specials keep car='s); grid_car=<its name> in the player's
 *                                  settings the one taken last
 *     car=<name>|<drive_as value: BODY.HQR body, animation, shrunk body>[|<acceleration> <top speed> <handling>][|<option>...]
 *                                  the car's stats (2026-10-20), stars from 0 to 5 in half stars: shown on the car page, and the race
 *                                  drives the car by them (RACEMOD.CPP car_accel=, car_top=, car_handling=: 2.5 the track's own
 *                                  setup). A line without them: a car with no stars shown, driven as the track sets it.
 *                                  In place of the drive_as value, a line of the race file's own (it has a '='): written to the race as
 *                                  it is -- twinsen_body=<generics>, Twinsen's own buggy painted (the Halloween buggy, 2026-10-20).
 *                                  Options after the stats, each "key=value":
 *                                    page=<BODY.HQR body> <animation>   the body the car page shows (a car with a race file's line)
 *                                    unlock=<id>[ trial]                won by winning a race (<id>_unlocked=1); "trial": then for
 *                                                                       time trials only
 *                                    hint=<text>                        how it is won, under the padlock ("Win a race to unlock")
 * BESTTIMES.TXT: "<track>|<trial's time ms>|<best lap ms>|<car>|<date>|<laps>|lap" lines, a time trial's fastest single lap (and its
 * whole time, GO to the last lap's line, over <laps> laps), the fastest lap first. A line without "lap" at its end -- the whole trials'
 * times kept before 2026-10-18, "<track>|<time ms>|<best lap ms>|<car>|<date>[|<laps>]" -- is kept as it is but not shown, as are other
 * tracks' lines and lines that can't be read: a whole trial's time is never taken for a lap's.
 */
#include <ctype.h>
#include "C_EXTERN.H"
#include "AMBIANCE.H" // ReverseStereo
#include "CONFIG_FILE.H"
#include "CONFIG.H"
#include "MENU_INPUT.H"
#include "CONSOLE/CONSOLE.H"
#include "CONTROL.H"
#include "DIRECTORIES.H"
#include "FOCUS_PAUSE.H"
#include "IMAGE_LOAD.H"
#include "INPUT.H"
#include "JOYSTICK.H"
#include "RACEGAME.H"
#include "SAVEGAME.H"
#include "SAVEWRITER.H"
#include "SCENEKEEP.H" // SceneKeep
#include "BOOT_EXIT.H"
#include "RACEMOD.H"
#include "RACETX.H"
#include "RACEUPDATE.H"
#include "NETRACE.H"
#include "RES_CATALOG.H"
#include "RES_SWITCH.H"
#include "UI_LAYOUT.H"

#include <FILEIO/SAVEPNG.H>
#include <POLYGON/POLYFILT.H> // PolyTexFilter
#include <SVGA/SCREEN.H>
#include <SYSTEM/KEYBOARD.H>
#include <SYSTEM/KEYBOARD_KEYS.H>
#include <SYSTEM/WINDOW.H>
#include <SYSTEM/LOG.H>
#include <SYSTEM/MOUSE.H>
#include <SYSTEM/STRING.H>

#include <SDL3/SDL.h>
#include <GPU/GPURENDERER.H> // GpuRenderer_ActiveBackend: Options > Graphics, its renderer's row
#include "RENDER_SWITCH.H"   // Renderer_ApplyChoice
#include <cctype>
#include <cmath>
#include <cstdio>
#include <ctime>
#include <cstring>
#include <ctime>

extern void RaceMod_DrawBody(S32 x0, S32 y0, S32 x1, S32 y1, S32 body, S32 beta, S32 measure, S32 anim);   // RACEMOD.CPP
extern U32 RaceMod_PlaySound(const char *name, S32 *ms);                                                   // ...
extern void RaceMod_StopSound(U32 handle);
extern S32 FollowCamera;                                                                                    // FOLLOWCAM.CPP

#define RG_MAX_SPECIALS 8
#define RG_MAX_ENTRIES 1024                 // the specials, Track select's tracks and the shared tracks together (s_sp) -- as many shared tracks as
                                            // anyone keeps (the user, 2026-11-03: "an unlimited amount of shared tracks")
#define RG_MAX_CARS 16
#define RG_MAX_GRID 320                     // Track select's cars (gridcar=)
#define RG_MAX_TIMES 10
#define RG_OTHER_SIZE 16384

// the menu's rows (BuildCustomMenuText labels them: RaceGame_MenuText)
#define RG_ID_STORY 2300
#define RG_ID_TRACKS 2301
#define RG_ID_SPECIALS 2302
#define RG_ID_TIMES 2303
#define RG_ID_RACE 2310
#define RG_ID_TRIAL 2311
#define RG_ID_EASY 2312                     // the difficulty's rows: easy, medium, hard
#define RG_ID_MEDIUM 2313
#define RG_ID_HARD 2314
#define RG_ID_SPECIAL 2320                  // + the special's index
#define RG_ID_QUALIFY 2350                  // the qualifying page's rows (QualifyingPage)
#define RG_ID_SKIP 2351
#define RG_ID_UPDATES_PAGE 2352             // Options > Updates and feedback: the updates' own page (UpdatesPage)
#define RG_ID_CONTROLS 2353                 // the Options menu's rows of the race game's (RaceGame_OptionsMenu)
#define RG_ID_UPDATE_MODE 2355              // the Updates page's rows (UpdatesPage)
#define RG_ID_UPDATE_NOW 2356
#define RG_ID_UPDATE_CHECK 2379             // ... when it checks: on launch, weekly, manually
#define RG_ID_WINDOW 2357                   // the Updates page's full screen <-> a window row (CONFIG_FILE.CPP ToggleDisplayFullscreen; F11 / Alt+Enter too)
#define RG_ID_MINIMAP 2358                  // ... and its mini-map on <-> off row (RaceGame_Minimap)
#define RG_ID_CAMERA 2359                   // ... and its camera's view row: inside the car, just behind, further back (camera=)
#define RG_ID_GHOST_NONE 2360               // the ghost page's rows (GhostPage): no ghost, the player's best lap, the game's Easy, Medium, Hard
#define RG_ID_GHOST_OWN 2361
#define RG_ID_GHOST_EASY 2362
#define RG_ID_GHOST_MEDIUM 2363
#define RG_ID_GHOST_HARD 2364
#define RG_ID_LAPS_1 2365                   // a time trial's laps (LapsPage): 1, 3, 5, 10, endless -- 2365 .. 2369
#define RG_ID_LAPS_ENDLESS 2369
#define RG_ID_GHOST_EXTREME 2370            // the game's Extreme ghost (2026-10-25): after Hard, opened by beating it
#define RG_ID_RESTART 2371                  // the main menu in a race: the race (or time trial) again from its start, as it was set up
#define RG_ID_GHOST_OTHER 2372            // the ghost page's "Other": another player's ghost of the track (OthersPage, 2026-10-26)
#define RG_ID_STORY_LEVEL 2373              // Story Mode's Difficulty row (StoryMode, 2026-11-06)
#define RG_ID_OTHER_FIRST 2380            // ... its rows: the ghosts, 2380 .. 2384 (RG_OTHERS_SHOWN) ...
#define RG_ID_GHOST_IMPORT 2385           // ... "Import ghosts..." (the setup's --import-ghosts) ...
#define RG_ID_GHOST_SHARE 2386            // ... "Share my ghosts..." (the setup's --export-ghosts)
#define RG_ID_STORY_NEW 2387              // Story Mode's rows (StoryMode): a new story, the story kept continued
#define RG_ID_STORY_CONTINUE 2388
#define RG_ID_STORY_DEMO 2495               // ... and Play Demo: Citadel Island alone, no code (StoryMode, 2026-11-24)
#define RG_ID_QUIT_NO 2389                  // the Quit page's rows (QuitPage)
#define RG_ID_QUIT_YES 2390
#define RG_ID_ONLINE 2391                   // the main menu: Online race (OnlinePage)
#define RG_ID_ONLINE_HOST 2392
#define RG_ID_ONLINE_JOIN 2393
#define RG_ID_ONLINE_BACK 2394
#define RG_ID_LOCAL 2395                    // ... two players at one PC (LocalPage)
#define RG_ID_LOCAL_SIDE 2396
#define RG_ID_LOCAL_STACK 2397
#define RG_ID_LOCAL_SCREENS 2398
#define RG_ID_RACE_SKY 2399                 // the Display page's sky in races row
#define RG_ID_FOCUS_PAUSE 2450              // ... and its row for the game in the background: paused or kept playing (FOCUS_PAUSE.CPP)
#define RG_ID_REPORTS 2460                  // ... and its row to the bug reports' page (ReportsPage)
#define RG_ID_REPORT_MODE 2461
#define RG_ID_REPORT_NOW 2462
#define RG_ID_REPORT_BUG 2463               // the Feedback page's Report bug (ReportBugPage)
#define RG_ID_PAUSE_CAR 2464                // the pause menu's rows (PausePage)
#define RG_ID_PAUSE_TRACK 2465
#define RG_ID_PAUSE_MAIN 2466
#define RG_ID_REQUEST_FEATURE 2467          // ... and its Request feature (ReportBugPage)
#define RG_ID_GAME_CAMERA 2120              // GAMEMENU.CPP's MENU_ID_CAMERA: the Camera page (GereCameraMenu)
#define RG_ID_CAMERA_MORE 2129              // GAMEMENU.CPP's MENU_ID_CAMERA_MORE: the Camera page's further options (GereCameraMoreMenu)
#define RG_ID_GAME_MOVIE_CAMERA 2106        // ... and its MENU_ID_MOVIE_CAMERA: the cut scenes' own camera angles (AllCameras)
#define RG_ID_RACING 2469                   // the main menu's Racing (RacingPage)
#define RG_ID_SHARED 2470                   // ... its Shared tracks (TracksPage(1))
#define RG_ID_STORY_TWO 2471                // Story Mode's Two players row: player 2 is Zoe (StoryMode, 2026-11-11)
// (companion Zoe and player 2 as Zoe OFF since 2026-11-13, the user: "Let's scrap companion Zoe for now, we may bring it back later" --
// the row hidden; 1 here and RaceTrackStory.CompanionOn bring it back)
#define RG_STORY_TWO_ON 0
#define RG_ID_RENDERER 2494                 // Options > Graphics: the renderer, software, OpenGL or SDL3's GPU (RENDER_SWITCH.CPP)
#define RG_ID_REPLAY_END 2493               // the in-game menu's row in a replay: back to the Achievements page
#define RG_ID_PLAYER 2472                   // the main menu's Player: <name> (PlayersPage), Achievements (AchievementsPage)
#define RG_ID_ACHIEVEMENTS 2473
#define RG_ID_PLAYER_NEW 2474               // PlayersPage's New player; its players 2475 .. 2480
#define RG_ID_PLAYER_FIRST 2475
#define RG_ID_ACH_FIRST 2481                // the achievements' rows (AchievementsPage): seven; the bowling page's rows: its four bowlers, and a walk round
#define RG_ID_BOWL_FIRST 2488
#define RG_ID_BOWL_WALK 2492
#define RG_ID_PLAYER_LAST 2492
#define RG_ID_SCRAPBOOK 2496
#define RG_ID_KEYS_FOOT 2497                // Options > Controls: the keyboard's page on foot (RaceGame_ControllerMenu)
#define RG_ID_KEYS_CAR 2498                 // ... in the car
#define RG_ID_PAD_FOOT 2499                 // ... the controller's on foot
#define RG_ID_PAD_CAR 2500                  // ... in the car
#define RG_ID_OPT_DISPLAY 2503              // Options' pages (OptionPage): Display ...
#define RG_ID_OPT_GRAPHICS 2504
#define RG_ID_OPT_SOUND 2505
#define RG_ID_OPT_LANGUAGE 2506
#define RG_ID_OPT_GAMEPLAY 2507
#define RG_ID_OPT_UPDATES 2508              // ... to Updates and feedback
#define RG_ID_STORY_LOAD 2502               // Story Mode's Load Save: the game's own list of saves, the autosave among them (StoryMode, 2026-11-29)
#define RG_ID_KEYS_TWO 2501                 // ... two players at one keyboard (MenuConfigTwo)                // the main menu's Scrapbook: the postcards this player has found (ScrapbookPage, 2026-11-24)
#define RG_ID_SAVE 73                       // the game's own Save game (GAMEMENU.CPP's case 73): in the story's menu too (the user, 2026-11-24)
static int StoryResolved(char *out);
static int AchRowDisabled(int k);
static void AchRowLabel(int k, char *out, size_t size);
static const char *BowlerName(int k);
static const char *PlayerNow(void);
static const char *PlayerNameAt(int k);
static int PlayerIndexNow(void);
static int AchievementsEarned(void);
static int AchievementsAll(void);
static int CardsGot(void);
static int CardsAll(void);
static void ScrapbookPage(void);
static S32 AchievementsPage(void);
static S32 s_replayCode = 0;
#define RG_ID_SCREEN 2400                   // ... a screen, by its place in the list (ScreenPage)
#define RG_SCREENS 6
#define RG_OTHERS_SHOWN 5
#define RG_ID_BACK 26                       // the game's own "Back"
#define RG_ID_RESUME 70
#define RG_ID_OPTIONS 74
#define RG_ID_QUIT 75

typedef struct {
    char Name[96], Race[160], Trial[160];
    char Was[96];                           // the name it had before (was=, its track= line's fifth field: a track renamed -- RenamedTracks)
    int Retire;                             // retire=1 after it: its new name was another track's, whose times are set aside (RetiredTracks)
    S32 Scene;
    int Levels;                             // its race has levels, easy to hard (difficulty_level= in its race file)
    int Laps;                               // its race's laps (race_laps= in its race file; 0: the game's, laps=)
    int Track;                              // one of Track select's (track=), not a special
    int Shared;                             // ... a shared track's (shared=): the Shared tracks page's, not Track select's (SharedPage)
    int Sprint;                           // a sprint, start line to finish line once (sprint=1 in its race file): no qualifying lap
    char Code[8], Id[24], Banner[40];       // special_lock=
} T_RG_SPECIAL;

typedef struct {
    char Name[96], Drive[64];
    S32 Body, Anim;                         // drive_as='s body and driving animation (the car page poses the car by it)
    int Rated;                              // its stats given (the car= line's third field)
    float Stars[3];                         // ... acceleration, top speed, handling: 0 to 5 stars, in halves
    int Line;                               // Drive is a line of the race file's own (twinsen_body=...), not a drive_as value
    char Unlock[24];                        // won by winning a race (unlock=<id>; empty: always there) ...
    int TrialOnly;                          // ... and then for time trials only
    int Story;                              // ... won in the story (unlock=<id> story: RaceGame_StoryUnlock), not by a special's race
    char Hint[96];                          // ... how (hint=)
} T_RG_CAR;

typedef struct {
    S32 Time, Lap, Laps;                    // the trial's whole time, its fastest lap (what ranks it), its laps
    char Car[96], Date[16];
    int Missed;                             // missed=: its lap missed the track's checkpoint (its ghost's: CheckGhosts) -- shown, not counted
} T_RG_TIME;

static int s_read = 0, s_on = 0;
static char s_title[96] = "";
static char s_windowTitle[96] = "";        // window_title=: the window's title bar ("Little Big Racing Adventure"; the engine's own otherwise)
static int s_story = 0, s_tracks = 0, s_laps = 3;
static S32 s_endMs = 8000;
static T_RG_SPECIAL s_sp[RG_MAX_ENTRIES];   // the specials and the tracks, as RACEGAME.TXT lists them
static int s_nbSp = 0;
static int s_spIndex[RG_MAX_SPECIALS];      // the specials (Specials' rows): their places in s_sp
static int s_nbSpecials = 0, s_nbTracks = 0;
// Shared tracks (the user, 2026-10-31: "LBAAssembler allows a user to create custom tracks. Let's support them exporting a track, sharing
// it, then loading a track into LBRA possibly for them to race a friend"): tracks drawn in LBA Assembler and shared as .lbrtrack files,
// which the setup builds into the game from the player's User\LBA2\Tracks folder (its SharedTracks.cs: shared= lines, raced as Track
// select's are) -- how many, and what the setup said of them (shared_status=)
static int s_nbShared = 0;
static char s_sharedStatus[256] = "";
static char s_sharedFolder[16] = "";        // shared_folder=: the folder as the setup built it (SharedFolderKey)
static T_RG_CAR s_cars[RG_MAX_CARS];        // the specials' cars (car=: the car page)
static int s_nbCars = 0;
static int s_car = 0;                       // the car chosen last
static T_RG_CAR s_grid[RG_MAX_GRID];        // Track select's cars (gridcar=: the car grid)
static int s_nbGrid = 0;
static int s_gridCar = 0;                   // the one chosen last (RACEGAME_SETTINGS.TXT grid_car=, by its name)
static char s_tracksCode[24] = "";          // tracks_code=: Track select asks for it (none: open)
static int s_tracksOpen = 0;                // ... given right this run
static char s_storyFile[ADELINE_MAX_PATH] = "";   // story_file=: Story Mode's set (none: Story Mode has nothing to play)
static char s_storyCode[24] = "";           // story_code=: Story Mode asks for it (none: open)
static int s_storyOpen = 0;                 // ... given right this run
// Story Mode's Play Demo (the user, 2026-11-24: "Let's push a demo build, that is only Citadel Island, we can gate this by preventing
// people being able to buy a ferry ticket. Let's keep the one install, but add a 'Play Demo' to the 'Story Mode' menu - as such we'll need
// to move the code check to be triggered if a user selects 'New story'"): a new story without the code, marked a demo -- the story's
// demo_var= set to 1 as the game starts (RACEMOD.CPP RaceMod_NewGameScene, RaceGame_TakeStoryDemo); the story's own scripts keep it
// on Citadel Island (no ferry ticket sold, no Dino-Fly flights). The mark is a game variable: Continue goes on with a demo as a demo.
static int s_storyDemo = 0;
static int s_localGuest = -1;               // this game is the second player's at one PC (-1: not looked yet)
// Story Mode with two players (2026-11-11, docs/LBRA_STORY_SCRIPT.md "Two players": player 2 *is* Zoe): this game, player 1's, has started
// player 2's for the story; or this game is player 2's, Zoe, following player 1's story (LBA2_STORY_ZOE) -- it loads what player 1's sends
// (RaceNet_TakeStoryLoad), saves nothing, and changes no scene by itself (RACEMOD.CPP StoryTwo)
static int s_storyTwo = 0, s_storyZoe = 0;
static int s_gameMenus = 0;                 // in the race game's menus (RaceGame_Menu)
static int s_storyLoadable = 0;             // Story Mode's Load Save open: the player has a save to load (read as its page opens)
static int s_storyOn = 0;                   // the story is what is being played (Story Mode's New story or Continue, not a race since)
// (an achievement's replay is being played: the story's scenes, but none of it kept -- the player's own story save is left alone)
static int s_replaying = 0, s_backToAch = 0;
extern S32 RaceMod_ReplayOver(void);
#define RG_STORY_SAVE "story.lba"           // the story's own save, in the saves' folder
#define RG_ZOE_SAVE "zoe.lba"               // ... and with two players, the story as player 2's game is told to load it (RaceGame_StoryShare)
static int s_lastSp = 0, s_lastTrial = 0;
static int s_lastTrack = -1;                // the track chosen last (its place in s_sp)
static int s_level = 1;                     // the difficulty chosen last: 0 easy, 1 medium, 2 hard (RACEGAME_SETTINGS.TXT)
static const char *const s_levelName[3] = {"Easy", "Medium", "Hard"};
// The story's difficulty (2026-11-06, the user: "Let's have the game have a difficulty setting that sets how hard each race is to
// compete"): every race of the story at this level -- written after each story track's own (StoryResolved), the last difficulty= counts
// (RACEMOD.CPP ApplyDifficulty). Chosen as a new story starts, changed on Story Mode's page (RACEGAME_SETTINGS.TXT story_difficulty=).
static int s_storyLevel = 1;

static T_RG_TIME s_times[RG_MAX_ENTRIES][RG_MAX_TIMES];    // each special's and track's best laps, the fastest first
static int s_nbTimes[RG_MAX_ENTRIES];
static char s_other[RG_OTHER_SIZE];         // BESTTIMES.TXT's other lines: other tracks', the whole trials' times of before 2026-10-18
static int s_timesRead = 0;

// the race on
static int s_raceSp = -1, s_raceTrial = 0, s_raceOver = 0;
static int s_raceLapCount = 0;              // the race's laps as written to it (race_laps=; 0 an endless time trial)
static S32 s_trialKept = 0;                 // the lap an endless time trial has put in Best laps so far (RaceGame_TrialBest; 0 none)
static int s_raceOnline = 0;                // the race on is an online one: its times are no time trial's
static const T_RG_CAR *s_raceCar = NULL;    // its car (s_cars' or s_grid's)
static char s_raceWatch[ADELINE_MAX_PATH];  // the ghost it plays back (Best laps' watch; "" a race or a time trial)
// the race to start: a qualifying lap first (1), none and Twinsen at the back of the grid (0), or as its file says (-1) -- QualifyingPage
static int s_qualifyNow = -1;
// ... and the race's own, kept for Restart (2026-10-27, the user: "when we select to "Restart the race" during a qualifying lap, it starts
// the race with Twinsen first on the grid even though we haven't completed a qualifying lap": the restart wrote no qualifying= line and the
// race file's own, none, put him on pole)
static int s_raceQualify = -1;
static void Introduction(int sp, int trial);
static int s_raceLevel = -1;                // its difficulty (-1: none, a time trial or a track without levels)

static U16 s_mainMenu[4 + 2 * 9];
static U16 s_spMenu[4 + 2 * (1 + RG_MAX_SPECIALS)];
static U16 s_modeMenu[4 + 2 * 3];
static U16 s_levelMenu[4 + 2 * 4];

// ---- RACEGAME.TXT ------------------------------------------------------------------------------------------------------------------

static void Trim(char *s) {
    char *end = s + strlen(s);
    while (end > s && (end[-1] == '\n' || end[-1] == '\r' || end[-1] == ' ' || end[-1] == '\t')) *--end = 0;
}

// The next "|" field of `p` into `out` (the rest of the line for the last).
static const char *Field(const char *p, char *out, size_t size) {
    size_t n = 0;
    while (*p && *p != '|') {
        if (n + 1 < size) out[n++] = *p;
        p++;
    }
    out[n] = 0;
    while (n > 0 && out[n - 1] == ' ') out[--n] = 0;
    return *p == '|' ? p + 1 : p;
}

// What the race game needs of a special's or a track's race file (beside the game's data), read once: whether it has levels
// (difficulty_level=), whether it is a sprint (sprint=1), and its laps (race_laps=).
static void ReadRaceFile(T_RG_SPECIAL *sp) {
    sp->Levels = sp->Sprint = sp->Laps = 0;
    if (!sp->Race[0]) return;
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, sp->Race);
    FILE *f = fopen(path, "r");
    if (!f) return;
    char line[1024];
    while (fgets(line, sizeof(line), f)) {
        if (!strncmp(line, "difficulty_level=", 17)) sp->Levels = 1;
        else if (!strncmp(line, "sprint=1", 8)) sp->Sprint = 1;
        else if (!strncmp(line, "race_laps=", 10) && atoi(line + 10) > 0) sp->Laps = atoi(line + 10);
    }
    fclose(f);
}

// A car of the file by its name: its body in this build and its driving animation (-1 for a car raced by a line of the race file's, as
// Twinsen's own buggy painted: its animation stays as it was). 0: no such car, or no race game.
int RaceGame_CarLook(const char *name, S32 *body, S32 *anim) {
    for (int pass = 0; pass < 2; pass++)
        for (int i = 0, count = pass ? s_nbCars : s_nbGrid; i < count; i++) {
            const T_RG_CAR *c = pass ? &s_cars[i] : &s_grid[i];
            if (strcmp(c->Name, name) || c->Body < 0) continue;
            *body = c->Body;
            *anim = c->Line ? -1 : c->Anim;
            return 1;
        }
    return 0;
}

// A car= (or gridcar=) line's value into `c`; non-zero: a car (its name and its drive_as value or race file's line given).
static int ParseCar(T_RG_CAR *c, const char *v) {
    char stars[64];
    v = Field(v, c->Name, sizeof(c->Name));
    v = Field(v, c->Drive, sizeof(c->Drive));
    Field(v, stars, sizeof(stars));
    c->Body = c->Drive[0] ? atoi(c->Drive) : -1;
    if (!c->Drive[0] || sscanf(c->Drive, "%*d %d", &c->Anim) != 1) c->Anim = -1;
    // (its stats: three numbers, each kept to 0..5 in half stars; none, or not three, and the car has none)
    c->Rated = sscanf(stars, "%f %f %f", &c->Stars[0], &c->Stars[1], &c->Stars[2]) == 3;
    for (int k = 0; k < 3; k++) {
        const float st = c->Rated ? c->Stars[k] : 2.5f;
        c->Stars[k] = (float)(floor((st < 0 ? 0 : st > 5 ? 5 : st) * 2 + 0.5) / 2);
    }
    // (a line of the race file's own in place of a drive_as value: no body to pose, but page= gives one)
    c->Line = strchr(c->Drive, '=') != NULL;
    if (c->Line) c->Body = c->Anim = -1;
    c->Unlock[0] = 0; c->TrialOnly = 0; c->Story = 0; c->Hint[0] = 0;
    // (its options: page=, unlock=, hint=)
    v = Field(v, stars, sizeof(stars));
    while (*v) {
        char option[128];
        v = Field(v, option, sizeof(option));
        if (!strncmp(option, "page=", 5) && sscanf(option + 5, "%d %d", &c->Body, &c->Anim) < 2) c->Anim = -1;
        else if (!strncmp(option, "unlock=", 7)) {
            // (its id, then "trial", "story" or both)
            char what[2][16] = {"", ""};
            sscanf(option + 7, "%23s %15s %15s", c->Unlock, what[0], what[1]);
            for (int k = 0; k < 2; k++) {
                if (!strcmp(what[k], "trial")) c->TrialOnly = 1;
                else if (!strcmp(what[k], "story")) c->Story = 1;
            }
        } else if (!strncmp(option, "hint=", 5)) snprintf(c->Hint, sizeof(c->Hint), "%s", option + 5);
    }
    return c->Name[0] && c->Drive[0];
}

static void ReadSettings(void);
static void ReportMark(void);
static int HasStorySave(void);
static void RenamedTracks(void);
static void UpdateAtStart(void);

// The window's title for INITADEL.C, before the window is made (RACEGAME.TXT's window_title= alone, read on its own: the race game's
// Read waits for the game's paths and settings); NULL without the file or the key -- the engine's own title then.
extern "C" const char *RaceGame_WindowTitle(void) {
    static char title[96];
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, "RACEGAME.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return NULL;
    char line[512];
    title[0] = 0;
    while (fgets(line, sizeof(line), f))
        if (!strncmp(line, "window_title=", 13)) {
            snprintf(title, sizeof(title), "%s", line + 13);
            Trim(title);
            break;
        }
    fclose(f);
    return title[0] ? title : NULL;
}

static void CheckGhosts(void);
static void Read(void) {
    if (s_read) return;
    s_read = 1;
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, "RACEGAME.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    char line[512];
    while (fgets(line, sizeof(line), f)) {
        char *hash = strchr(line, '#');
        if (hash) *hash = 0;
        Trim(line);
        char *eq = strchr(line, '=');
        if (!eq) continue;
        *eq = 0;
        const char *key = line, *v = eq + 1;
        while (*v == ' ') v++;
        if (!strcmp(key, "title")) snprintf(s_title, sizeof(s_title), "%s", v);
        else if (!strcmp(key, "window_title")) snprintf(s_windowTitle, sizeof(s_windowTitle), "%s", v);
        else if (!strcmp(key, "story")) s_story = atoi(v);
        else if (!strcmp(key, "tracks")) s_tracks = atoi(v);
        else if (!strcmp(key, "laps")) s_laps = atoi(v) > 0 ? atoi(v) : 3;
        else if (!strcmp(key, "end_to_menu")) s_endMs = atoi(v);
        else if (!strcmp(key, "tracks_code")) snprintf(s_tracksCode, sizeof(s_tracksCode), "%s", v);
        else if (!strcmp(key, "story_file")) snprintf(s_storyFile, sizeof(s_storyFile), "%s", v);
        else if (!strcmp(key, "story_code")) snprintf(s_storyCode, sizeof(s_storyCode), "%s", v);
        else if (!strcmp(key, "shared_status")) snprintf(s_sharedStatus, sizeof(s_sharedStatus), "%s", v);
        else if (!strcmp(key, "shared_folder")) snprintf(s_sharedFolder, sizeof(s_sharedFolder), "%s", v);
        else if (((!strcmp(key, "special") && s_nbSpecials < RG_MAX_SPECIALS) || !strcmp(key, "track") || !strcmp(key, "shared")) && s_nbSp < RG_MAX_ENTRIES) {
            // (a special, or one of Track select's tracks, or a shared track: the same fields)
            T_RG_SPECIAL *sp = &s_sp[s_nbSp];
            char scene[16];
            v = Field(v, sp->Name, sizeof(sp->Name));
            v = Field(v, sp->Race, sizeof(sp->Race));
            v = Field(v, sp->Trial, sizeof(sp->Trial));
            v = Field(v, scene, sizeof(scene));
            // (was=<its old name>: a track renamed -- its best laps, unlocks and ghosts moved over, RenamedTracks)
            char was[112], retire[16];
            v = Field(v, was, sizeof(was));
            Field(v, retire, sizeof(retire));
            snprintf(sp->Was, sizeof(sp->Was), "%s", !strncmp(was, "was=", 4) ? was + 4 : "");
            sp->Retire = !strcmp(retire, "retire=1");
            sp->Scene = scene[0] ? atoi(scene) : -1;
            ReadRaceFile(sp);
            sp->Shared = !strcmp(key, "shared");
            sp->Track = !strcmp(key, "track") || sp->Shared;
            if (sp->Name[0] && sp->Race[0]) {
                if (sp->Shared) s_nbShared++;
                else if (sp->Track) s_nbTracks++;
                else s_spIndex[s_nbSpecials++] = s_nbSp;
                s_nbSp++;
            }
        } else if (!strcmp(key, "special_lock") && s_nbSp > 0) {
            T_RG_SPECIAL *sp = &s_sp[s_nbSp - 1];
            v = Field(v, sp->Code, sizeof(sp->Code));
            v = Field(v, sp->Id, sizeof(sp->Id));
            Field(v, sp->Banner, sizeof(sp->Banner));
        } else if (!strcmp(key, "car") && s_nbCars < RG_MAX_CARS) {
            if (ParseCar(&s_cars[s_nbCars], v)) s_nbCars++;
        } else if (!strcmp(key, "gridcar") && s_nbGrid < RG_MAX_GRID) {
            if (ParseCar(&s_grid[s_nbGrid], v)) s_nbGrid++;
        }
    }
    fclose(f);
    s_on = 1;
    if (s_windowTitle[0]) SetWindowTitle(s_windowTitle);
    ReadSettings();
    RaceUpdate_PlaceConsole();
    RenamedTracks();
    CheckGhosts();
    ReportMark();
    UpdateAtStart();
    // (the Auto camera is the default through lba2.cfg -- Auto in a car, CONFIG_FILE.CPP ReadConfigFile's CameraDefaults -- and not
    // turned on here: a camera chosen in the Options is the player's from one start to the next)
    if (s_nbSpecials > 0) s_lastSp = s_spIndex[0];
    int levelled = 0;
    for (int i = 0; i < s_nbSp; i++) levelled += s_sp[i].Levels;
    Log_Info("[racegame] %s: %d special track(s), %d track(s) (%d with levels: the last difficulty %s), %d cars, %d in the car grid%s%s%s",
             s_title[0] ? s_title : "the race game", s_nbSpecials, s_nbTracks, levelled, s_levelName[s_level], s_nbCars, s_nbGrid,
             s_story ? "" : ", Story Mode greyed", s_tracks && s_nbTracks ? "" : ", Track select greyed",
             s_tracks && s_nbTracks && s_tracksCode[0] ? ", Track select behind a code" : "");
    if (s_story) Log_Info("[racegame] Story Mode: %s%s", s_storyFile[0] ? s_storyFile : "no story_file= -- nothing to play", s_storyCode[0] ? ", behind a code" : "");
}

S32 RaceGame_On(void) {
    Read();
    return s_on;
}

// ---- the player's settings ---------------------------------------------------------------------------------------------------------

static int s_setRead = 0;
static int s_controlsSeen = 0, s_powerupsSeen = 0;  // the first run's pages shown
static int s_qualified = 0;                 // a qualifying lap driven: the next races may skip it
static int s_skipQualifying = 0;            // the last answer to "a qualifying lap?"
static void ReportMark(void);
static int s_reports = 0;                   // bug reports: 0 asked first, 1 sent, 2 none
static const char *const s_reportKey[3] = {"ask", "auto", "off"};
static const char *const s_reportLabel[3] = {"Bug reports: Ask first", "Bug reports: Automatic", "Bug reports: Off"};
static int s_updates = 0;                   // new versions: 0 installed when the game is closed, 1 asked first (2 read from an older file: not looked for)
static int s_updateCheck = 0;               // when the game looks for them: 0 each launch, 1 once a week, 2 only when asked
static int s_minimap = 1;                   // the race's mini-map, bottom right (RACEMOD.CPP DrawMinimap)
// the race camera's view (RACEMOD.CPP camera=): 0 inside the car, 1 just behind it -- the camera as it always was -- or 2 further back,
// the first time (2026-10-21: the user found the car too close, the road ahead hard to see past Twinsen's Halloween buggy)
static int s_camera = 2;
static int s_raceSky = 0;                   // the sky in races: 1 shown, 0 hidden (it comes back as the race ends)
// a time trial's ghost car (RACEMOD.CPP ghost=, 2026-10-24), the one chosen last on the ghost page (GhostPage): 0 none, 1 the player's own
// best lap, 3, 4, 5 the game's Easy, Medium, Hard ghost to beat, 7 its Extreme one (2 the fastest of all: no longer offered, the ghost page's first choice
// instead)
static int s_ghost = 0;
// ... 8: another player's ghost, this file (the "Other" page, OthersPage; ghost_other= -- RACEMOD.CPP ghost_file=)
static char s_ghostOther[ADELINE_MAX_PATH] = "";
// the game's ghosts beaten, each track's: 0 none, 1 Easy, 2 Medium, 3 Hard -- beating one opens the next (2026-10-25, the user: "force them to
// beat easy to unlock medium, and to beat medium to unlock hard"); ghost_beaten=<level>|<track> lines (RaceGame_GhostBeaten)
static int s_beaten[RG_MAX_ENTRIES];
// a time trial's laps (2026-10-25, the user: "allow them to select how many laps they wish to drive, let's also allow them to drive laps
// until they quit, maybe we should have "1, 3, 5, 10, infinite""): the laps page's last choice, 0 endless (RACEMOD.CPP race_laps=0)
static int s_trialLaps = 3;
static const int s_trialLapsChoice[5] = {1, 3, 5, 10, 0};
static int s_lapsRuns = 0;                  // (the laps page's rows say runs, not laps: a sprint's -- LapsPage)
static const char *const s_cameraLabel[3] = {"Race view: inside the car", "Race view: just behind", "Race view: further back"};
static long long s_updateChecked = 0;       // when the updater was last started (unix time; 0 never)
static const char *const s_updateKey[3] = {"auto", "ask", "off"};
static const char *const s_updateLabel[2] = {"New versions: Automatic", "New versions: Ask first"};
static const char *const s_checkKey[3] = {"launch", "weekly", "manual"};
static const char *const s_checkLabel[3] = {"Check for updates: On launch", "Check for updates: Weekly", "Check for updates: Manually"};
static char s_setOther[RG_OTHER_SIZE];      // RACEGAME_SETTINGS.TXT's lines of other keys, kept as they are
static char s_gridCarName[96] = "";         // the car grid's car chosen last (grid_car=), by its name
#define RG_MAX_UNLOCKED 32                  // (every island the story races has its own: 15 in use, 2026-10-29)
static char s_unlocked[RG_MAX_UNLOCKED][24]; // the cars won: their unlock=<id>s (<id>_unlocked=1)
static int s_nbUnlocked = 0;

static void SettingsPath(char *path) { GetCfgPath(path, ADELINE_MAX_PATH, "RACEGAME_SETTINGS.TXT"); }

static void ReadSharedSettings(void);
static void WriteSharedSettings(void);
static void ReadSettings(void) {
    if (s_setRead) return;
    Read();   // (the tracks first: the ghosts beaten are kept by their names)
    s_setRead = 1;
    s_setOther[0] = 0;
    char path[ADELINE_MAX_PATH];
    SettingsPath(path);
    FILE *f = fopen(path, "r");
    if (!f) { Log_Info("[racegame] no settings yet (%s): the first run's pages, and a qualifying lap first", path); return; }
    int checkGiven = 0;
    char line[512];
    while (fgets(line, sizeof(line), f)) {
        Trim(line);
        if (!line[0] || line[0] == '#') continue;
        char *eq = strchr(line, '=');
        int *value = NULL;
        if (eq) {
            *eq = 0;
            if (!strcmp(line, "controls_seen")) value = &s_controlsSeen;
            else if (!strcmp(line, "powerups_seen")) value = &s_powerupsSeen;
            else if (!strcmp(line, "qualified")) value = &s_qualified;
            else if (!strcmp(line, "skip_qualifying")) value = &s_skipQualifying;
            else if (!strcmp(line, "difficulty")) value = &s_level;
            else if (!strcmp(line, "story_difficulty")) value = &s_storyLevel;
            else if (!strcmp(line, "minimap")) value = &s_minimap;
            else if (!strcmp(line, "camera")) value = &s_camera;
            else if (!strcmp(line, "race_sky")) value = &s_raceSky;
            else if (!strcmp(line, "ghost")) value = &s_ghost;
            else if (!strcmp(line, "trial_laps")) value = &s_trialLaps;
            else if (!strcmp(line, "updates")) {
                value = &s_updates;
                *value = 0;
                for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_updateKey[k])) *value = k;
                continue;
            } else if (!strcmp(line, "update_check")) {
                checkGiven = 1;
                for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_checkKey[k])) s_updateCheck = k;
                continue;
            } else if (!strcmp(line, "reports")) {
                for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_reportKey[k])) s_reports = k;
                continue;
            } else if (!strcmp(line, "update_checked")) {
                s_updateChecked = strtoll(eq + 1, NULL, 10);
                continue;
            } else if (!strcmp(line, "grid_car")) {
                snprintf(s_gridCarName, sizeof(s_gridCarName), "%s", eq + 1);
                continue;
            } else if (!strcmp(line, "ghost_other")) {
                snprintf(s_ghostOther, sizeof(s_ghostOther), "%s", eq + 1);
                continue;
            } else if (!strcmp(line, "ghost_beaten")) {
                // (<level>|<track>; a track no longer in the game kept as it is)
                const char *bar = strchr(eq + 1, '|');
                int sp = -1;
                for (int i = 0; bar && i < s_nbSp && sp < 0; i++) if (!strcmp(s_sp[i].Name, bar + 1) || (s_sp[i].Was[0] && !strcmp(s_sp[i].Was, bar + 1))) sp = i;
                if (sp >= 0) { const int n = atoi(eq + 1); if (n > s_beaten[sp]) s_beaten[sp] = n > 4 ? 4 : n; continue; }
                *eq = '=';
                value = NULL;
                if (strlen(s_setOther) + strlen(line) + 2 < sizeof(s_setOther)) { strcat(s_setOther, line); strcat(s_setOther, "\n"); }
                continue;
            } else if (strlen(line) > 9 && !strcmp(line + strlen(line) - 9, "_unlocked")) {
                // (a car won: <id>_unlocked=1)
                line[strlen(line) - 9] = 0;
                if (atoi(eq + 1) && s_nbUnlocked < RG_MAX_UNLOCKED && line[0]) snprintf(s_unlocked[s_nbUnlocked++], sizeof(s_unlocked[0]), "%s", line);
                continue;
            }
            if (value) *value = atoi(eq + 1);
            else *eq = '=';
        }
        if (!value && strlen(s_setOther) + strlen(line) + 2 < sizeof(s_setOther)) { strcat(s_setOther, line); strcat(s_setOther, "\n"); }
    }
    fclose(f);
    // (updates=off, before there was a choice of when: the player's no is kept, as Manually, and a check they ask for asks them first, as it did)
    if (s_updates == 2) { s_updates = 1; if (!checkGiven) s_updateCheck = 2; }
    // (the install's own settings, kept in its folder for every player: updates, bug reports)
    ReadSharedSettings();
    if (s_level < 0 || s_level > 2) s_level = 1;
    if (s_storyLevel < 0 || s_storyLevel > 2) s_storyLevel = 1;
    s_minimap = s_minimap != 0;
    if (s_camera < 0 || s_camera > 2) s_camera = 2;
    if (s_ghost < 0 || s_ghost > 8 || s_ghost == 2 || s_ghost == 6) s_ghost = 0;
    Log_Info("[racegame] settings: controls seen %d, power-ups seen %d, qualified %d, skip qualifying %d, updates %s, checked %s (last %lld), mini-map %s, camera %d",
             s_controlsSeen, s_powerupsSeen, s_qualified, s_skipQualifying, s_updateKey[s_updates], s_checkKey[s_updateCheck], s_updateChecked, s_minimap ? "on" : "off", s_camera);
}

// ---- updates -----------------------------------------------------------------------------------------------------------------------

#define RG_UPDATE_EVERY (7 * 24 * 3600)     // Weekly: a check a week
#define RG_UPDATER "Update\\LBRA-Setup.exe"  // the installer's copy of itself (the installer's Updater.cs)
static long long s_updateStarted = 0;       // the updater started this run (by the page's "Check for updates now": the page says so)
static void WriteSettings(void);

// The updater started: `manual` from the Updates page (a check even with updates off). Non-zero: started.
static int UpdateSpawn(int manual) {
    char exe[ADELINE_MAX_PATH], dir[ADELINE_MAX_PATH];
    GetResPath(exe, ADELINE_MAX_PATH, RG_UPDATER);
    if (!RaceUpdate_Exists(exe)) {
        Log_Info("[racegame] no updater (%s): no update check", exe);
        return 0;
    }
    // (the game's folder: RACEGAME.TXT's)
    GetResPath(dir, ADELINE_MAX_PATH, "RACEGAME.TXT");
    char *cut = dir + strlen(dir);
    while (cut > dir && cut[-1] != '\\' && cut[-1] != '/') cut--;
    *cut = 0;
    if (!dir[0]) snprintf(dir, sizeof(dir), ".");
    if (!RaceUpdate_Spawn(exe, dir, manual)) return 0;
    ReadSettings();
    s_updateChecked = (long long)time(NULL);
    WriteSettings();
    return 1;
}

// At the start: the updater, as the player chose: every launch, or once the last check is a week old (or there was none, or it is in the future: a
// clock put back), or not at all. It is a process of its own, hidden: the game doesn't wait for it. Only as a player runs the game: an editor's Play and the
// tests run with the command harness. And once for a PC: the second player's game is started by the first's.
static void UpdateAtStart(void) {
    if (Control_IsActive() || RaceUpdate_Tested() || getenv("LBA2_PLAYER2")) return;
    if (s_updateCheck == 2) { Log_Info("[racegame] updates: checked when asked, none now"); return; }
    const long long now = (long long)time(NULL);
    if (s_updateCheck == 1 && s_updateChecked > 0 && now >= s_updateChecked && now - s_updateChecked < RG_UPDATE_EVERY) {
        Log_Info("[racegame] updates %s: checked %lld h ago, the next check in %lld h", s_updateKey[s_updates], (now - s_updateChecked) / 3600,
                 (s_updateChecked + RG_UPDATE_EVERY - now + 3599) / 3600);
        return;
    }
    if (UpdateSpawn(0)) Log_Info("[racegame] updates %s: checking in the background (%s)", s_updateKey[s_updates], s_checkKey[s_updateCheck]);
}

// The updater's last word (Update\status.txt: "<unix time>|<text>"), its text into `out` and its time; 0: none.
static long long UpdateStatus(char *out, size_t size) {
    out[0] = 0;
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, "Update\\status.txt");
    FILE *f = fopen(path, "r");
    if (!f) return 0;
    char line[512];
    long long at = 0;
    if (fgets(line, sizeof(line), f)) {
        Trim(line);
        const char *bar = strchr(line, '|');
        if (bar) {
            at = strtoll(line, NULL, 10);
            snprintf(out, size, "%s", bar + 1);
        }
    }
    fclose(f);
    return at;
}

static void WriteSettings(void) {
    char path[ADELINE_MAX_PATH];
    SettingsPath(path);
    FILE *f = fopen(path, "w");
    if (!f) { Log_Warn("[racegame] the settings could not be written to %s", path); return; }
    fprintf(f, "# %s: the player's settings (RACEGAME.CPP)\n", s_title[0] ? s_title : "The race game");
    fprintf(f, "controls_seen=%d\npowerups_seen=%d\nqualified=%d\nskip_qualifying=%d\ndifficulty=%d\n", s_controlsSeen, s_powerupsSeen, s_qualified,
            s_skipQualifying, s_level);
    fprintf(f, "updates=%s\nupdate_check=%s\nupdate_checked=%lld\n", s_updateKey[s_updates >= 0 && s_updates <= 2 ? s_updates : 0], s_checkKey[s_updateCheck], s_updateChecked);
    fprintf(f, "reports=%s\n", s_reportKey[s_reports]);
    fprintf(f, "story_difficulty=%d\n", s_storyLevel);
    fprintf(f, "minimap=%d\ncamera=%d\nrace_sky=%d\nghost=%d\ntrial_laps=%d\n", s_minimap, s_camera, s_raceSky, s_ghost, s_trialLaps);
    if (s_ghostOther[0]) fprintf(f, "ghost_other=%s\n", s_ghostOther);
    if (s_gridCarName[0]) fprintf(f, "grid_car=%s\n", s_gridCarName);
    for (int sp = 0; sp < s_nbSp; sp++) if (s_beaten[sp] > 0) fprintf(f, "ghost_beaten=%d|%s\n", s_beaten[sp], s_sp[sp].Name);
    for (int i = 0; i < s_nbUnlocked; i++) fprintf(f, "%s_unlocked=1\n", s_unlocked[i]);
    fputs(s_setOther, f);
    fclose(f);
    WriteSharedSettings();
}

// Whether a car is there to take: one with unlock= only once it is won; one unlocked "for trial" only for a time trial.
static int Unlocked(const char *id) {
    for (int i = 0; i < s_nbUnlocked; i++) if (!strcmp(s_unlocked[i], id)) return 1;
    return 0;
}
static int Locked(const T_RG_CAR *c) { return c && c->Unlock[0] && (ReadSettings(), !Unlocked(c->Unlock)); }
static int TakenFor(const T_RG_CAR *c, int trial) { return c && !Locked(c) && (trial || !(c->Unlock[0] && c->TrialOnly)); }
static int CarLocked(int car) { return car >= 0 && car < s_nbCars && Locked(&s_cars[car]); }
static int CarFor(int car, int trial) { return car >= 0 && car < s_nbCars && TakenFor(&s_cars[car], trial); }

// `id` won, kept for good (the settings written by the caller): non-zero when it wasn't already
static int AddUnlocked(const char *id) {
    ReadSettings();
    if (!id[0] || Unlocked(id) || s_nbUnlocked >= RG_MAX_UNLOCKED) return 0;
    snprintf(s_unlocked[s_nbUnlocked++], sizeof(s_unlocked[0]), "%s", id);
    return 1;
}
// The cars, the specials' and the car grid's, that `id` unlocks: how many (a car on both counted once), the first one's name
static int CarsOf(const char *id, char *first, size_t size) {
    int n = 0;
    if (first && size) first[0] = 0;
    for (int pass = 0; pass < 2; pass++) {
        const T_RG_CAR *list = pass ? s_grid : s_cars;
        for (int i = 0, count = pass ? s_nbGrid : s_nbCars; i < count; i++) {
            if (strcmp(list[i].Unlock, id)) continue;
            int seen = 0;
            for (int j = 0; pass && j < s_nbCars && !seen; j++) seen = !strcmp(s_cars[j].Name, list[i].Name) && !strcmp(s_cars[j].Unlock, id);
            if (seen) continue;
            if (!n && first && size) snprintf(first, size, "%s", list[i].Name);
            n++;
        }
    }
    return n;
}

S32 RaceGame_StoryUnlock(const char *id, char *first, S32 size) {
    if (!RaceGame_On() || !id || !AddUnlocked(id)) return 0;
    WriteSettings();
    const int n = CarsOf(id, first, (size_t)(size > 0 ? size : 0));
    Log_Info("[racegame] the story: %s unlocked (%d car%s%s%s)", id, n, n == 1 ? "" : "s", n && first ? ": " : "", n && first ? first : "");
    return n;
}

// 7777 typed on a car page (the user, 2026-10-29: "gate the cars without a prompt have then all unlocked if a user types in 7777 on the
// car select screen"): the digits the page has been given, the last four kept (`typed`, `lastKey` the key down last pass); non-zero once
// the four are 7777 -- every car's unlock= kept for good, the story's and the specials' alike.
#define RG_ALL_CARS_CODE "7777"
#define RG_ALL_CARS_MS 3000                 // (said on the page this long)
static S32 s_allCarsAt = 0;                 // when they were (the page says so a moment)
static int CodeTyped(S32 *lastKey, char *typed, const char *code) {
    const S32 key = MyKey;
    if (key == *lastKey) return 0;
    *lastKey = key;
    int digit = -1;
    if (key >= K_1 && key <= K_9) digit = 1 + (int)(key - K_1);
    else if (key == K_0) digit = 0;
    else if (key >= K_NUMPAD_1 && key <= K_NUMPAD_9) digit = 1 + (int)(key - K_NUMPAD_1);
    else if (key == K_NUMPAD_0) digit = 0;
    if (digit < 0) return 0;
    const size_t n = strlen(typed);
    if (n >= 4) memmove(typed, typed + 1, 4);
    typed[n >= 4 ? 3 : n] = (char)('0' + digit);
    typed[n >= 4 ? 4 : n + 1] = 0;
    if (strcmp(typed, code)) return 0;
    typed[0] = 0;
    return 1;
}
static int AllCarsCode(S32 *lastKey, char *typed) {
    if (!CodeTyped(lastKey, typed, RG_ALL_CARS_CODE)) return 0;
    int won = 0;
    for (int pass = 0; pass < 2; pass++)
        for (int i = 0, count = pass ? s_nbGrid : s_nbCars; i < count; i++) won += AddUnlocked((pass ? s_grid : s_cars)[i].Unlock);
    if (won) WriteSettings();
    s_allCarsAt = TimerRefHR;
    Log_Info("[racegame] %s typed on the car page: every car unlocked (%d unlock%s new)", RG_ALL_CARS_CODE, won, won == 1 ? "" : "s");
    return 1;
}

// ---- the best times ----------------------------------------------------------------------------------------------------------------

static void TimesPath(char *path) { GetCfgPath(path, ADELINE_MAX_PATH, "BESTTIMES.TXT"); }

// A track's best lap: the fastest that counts (NULL: none yet)
static const T_RG_TIME *BestOf(int sp) { return sp >= 0 && sp < s_nbSp && s_nbTimes[sp] > 0 && !s_times[sp][0].Missed ? &s_times[sp][0] : NULL; }

// A special's race's laps: its race file's own (race_laps=: the Temple of Bú's five), else the menu's laps=. Its time trial is as long.
static int SpecialLaps(int sp) { return s_sp[sp].Laps > 0 ? s_sp[sp].Laps : s_laps; }

// A best lap into its track's ten fastest, in its place (a lap as fast as one already there after it; one that missed a checkpoint after
// all those that count): its rank (1-10), 0 for none.
static int AddLap(int sp, const T_RG_TIME *t) {
    int k = 0;
    while (k < s_nbTimes[sp] && (!s_times[sp][k].Missed && t->Missed || (!s_times[sp][k].Missed == !t->Missed && s_times[sp][k].Lap <= t->Lap))) k++;
    if (k >= RG_MAX_TIMES) return 0;
    if (s_nbTimes[sp] < RG_MAX_TIMES) s_nbTimes[sp]++;
    for (int j = s_nbTimes[sp] - 1; j > k; j--) s_times[sp][j] = s_times[sp][j - 1];
    s_times[sp][k] = *t;
    return k + 1;
}

static void ReadTimes(void) {
    if (s_timesRead) return;
    s_timesRead = 1;
    memset(s_nbTimes, 0, sizeof(s_nbTimes));
    s_other[0] = 0;
    char path[ADELINE_MAX_PATH];
    TimesPath(path);
    FILE *f = fopen(path, "r");
    if (!f) return;
    char line[512];
    int laps = 0, kept = 0;
    while (fgets(line, sizeof(line), f)) {
        Trim(line);
        if (!line[0]) continue;
        char track[96], ms[16], lap[16], nb[16], kind[16], missed[24];
        T_RG_TIME t;
        const char *p = Field(line, track, sizeof(track));
        p = Field(p, ms, sizeof(ms));
        p = Field(p, lap, sizeof(lap));
        p = Field(p, t.Car, sizeof(t.Car));
        p = Field(p, t.Date, sizeof(t.Date));
        p = Field(p, nb, sizeof(nb));
        p = Field(p, kind, sizeof(kind));
        Field(p, missed, sizeof(missed));
        t.Missed = !strncmp(missed, "missed=", 7) ? atoi(missed + 7) : 0;
        t.Time = atoi(ms);
        t.Lap = atoi(lap);
        t.Laps = nb[0] ? atoi(nb) : s_laps;
        // (a best lap's line ends in "lap"; one without it -- a whole trial's time, as they were kept before 2026-10-18 -- is kept, never
        // shown as a lap. A lap is a lap however long its trial was: the Temple of Bú's three-lap trials' too.)
        int sp = -1;
        if (!strcmp(kind, "lap") && t.Lap > 0)
            for (int i = 0; i < s_nbSp && sp < 0; i++) if (!strcmp(s_sp[i].Name, track) || (s_sp[i].Was[0] && !strcmp(s_sp[i].Was, track))) sp = i;
        if (sp < 0) {
            if (strlen(s_other) + strlen(line) + 2 < sizeof(s_other)) { strcat(s_other, line); strcat(s_other, "\n"); kept++; }
            continue;
        }
        AddLap(sp, &t);
        laps++;
    }
    fclose(f);
    Log_Info("[racegame] best laps read: %d lap line(s), %d other line(s) kept as they are (other tracks', whole trials' times)", laps, kept);
}

static void WriteTimes(void) {
    char path[ADELINE_MAX_PATH];
    TimesPath(path);
    FILE *f = fopen(path, "w");
    if (!f) { Log_Warn("[racegame] the best laps could not be written to %s", path); return; }
    for (int sp = 0; sp < s_nbSp; sp++)
        for (int k = 0; k < s_nbTimes[sp]; k++) {
            const T_RG_TIME *t = &s_times[sp][k];
            fprintf(f, "%s|%d|%d|%s|%s|%d|lap", s_sp[sp].Name, (int)t->Time, (int)t->Lap, t->Car, t->Date, (int)t->Laps);
            if (t->Missed) fprintf(f, "|missed=%d", t->Missed);
            fputc('\n', f);
        }
    fputs(s_other, f);
    fclose(f);
}

// A track's name as a ghost file's (RACEMOD.CPP GhostOwnPath: letters, digits, spaces and - _ kept, the rest '_')
static void GhostFileName(const char *track, char *out, size_t size) {
    size_t n = 0;
    for (const char *p = track; *p && n + 1 < size; p++) {
        const unsigned char c = (unsigned char)*p;
        out[n++] = (isalnum(c) && c < 128) || c == ' ' || c == '-' || c == '_' ? (char)c : '_';
    }
    out[n] = 0;
}

// Tracks renamed (2026-10-26 -- the user: "Citadel Island: the storm" to "Citadel 1", and five more): a track= line with was=<the old
// name> -- the player's best laps and ghosts beaten under the old name read as the new one and written again under it, and the ghosts in
// the user's GHOSTS of the old name (the player's own, "<old>.ghost", and the ones shared with them, "<old> - <whose>.ghost") moved to
// the new one, their track= line with it. Once a run, at the start; nothing to do once moved.
// A line of `path` starting "<name>|" or ending "|<name>" given `name` + " (old track)" in its place.
static void RetireLines(const char *path, const char *name) {
    FILE *in = fopen(path, "r");
    if (!in) return;
    char temp[ADELINE_MAX_PATH], line[1024];
    snprintf(temp, sizeof(temp), "%s.new", path);
    FILE *out = fopen(temp, "w");
    if (!out) { fclose(in); return; }
    const size_t n = strlen(name);
    while (fgets(line, sizeof(line), in)) {
        size_t len = strcspn(line, "\r\n");
        line[len] = 0;
        if (!strncmp(line, name, n) && line[n] == '|') fprintf(out, "%s (old track)%s\n", name, line + n);
        else if (len > n && line[len - n - 1] == '|' && !strcmp(line + len - n, name)) fprintf(out, "%s (old track)\n", line);
        else fprintf(out, "%s\n", line);
    }
    fclose(in);
    fclose(out);
    remove(path);
    rename(temp, path);
}

// A track gone whose name a renamed one has taken (Island CX, its bigger island's name since 2026-11-01): that name's best laps, ghosts
// beaten and ghosts are the old track's. Set aside as "<name> (old track)", kept but no track's, once: RETIRED.TXT says it's done.
static void RetiredTracks(void) {
    char marker[ADELINE_MAX_PATH];
    GetCfgPath(marker, ADELINE_MAX_PATH, "RETIRED.TXT");
    for (int sp = 0; sp < s_nbSp; sp++) {
        if (!s_sp[sp].Retire) continue;
        char line[128];
        int done = 0;
        FILE *f = fopen(marker, "r");
        while (f && fgets(line, sizeof(line), f)) {
            line[strcspn(line, "\r\n")] = 0;
            if (!strcmp(line, s_sp[sp].Name)) done = 1;
        }
        if (f) fclose(f);
        if (done) continue;
        char path[ADELINE_MAX_PATH];
        GetCfgPath(path, ADELINE_MAX_PATH, "BESTTIMES.TXT");
        RetireLines(path, s_sp[sp].Name);
        GetCfgPath(path, ADELINE_MAX_PATH, "RACEGAME_SETTINGS.TXT");
        RetireLines(path, s_sp[sp].Name);
        char folder[ADELINE_MAX_PATH], own[112];
        RaceMod_GhostFolder(folder, sizeof(folder));
        GhostFileName(s_sp[sp].Name, own, sizeof(own));
        const size_t on = strlen(own);
        int count = 0, moved = 0;
        char **files = SDL_GlobDirectory(folder, "*.ghost", SDL_GLOB_CASEINSENSITIVE, &count);
        for (int i = 0; files && i < count; i++) {
            if (SDL_strncasecmp(files[i], own, on) || (SDL_strcasecmp(files[i] + on, ".ghost") && strncmp(files[i] + on, " - ", 3))) continue;
            char from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
            snprintf(from, sizeof(from), "%s/%s", folder, files[i]);
            snprintf(to, sizeof(to), "%s/%s (old track)%s", folder, own, files[i] + on);
            if (!rename(from, to)) moved++;
        }
        SDL_free(files);
        f = fopen(marker, "a");
        if (f) { fprintf(f, "%s\n", s_sp[sp].Name); fclose(f); }
        Log_Info("[racegame] \"%s\": the old track's times and %d ghost file(s) set aside", s_sp[sp].Name, moved);
    }
}

static void RenamedTracks(void) {
    int any = 0;
    for (int sp = 0; sp < s_nbSp; sp++) if (s_sp[sp].Was[0]) any = 1;
    if (!any) return;
    RetiredTracks();
    // (best laps and ghosts beaten: the old names taken as the new as they are read -- ReadTimes, ReadSettings -- and written new)
    ReadSettings();
    ReadTimes();
    WriteTimes();
    WriteSettings();
    char folder[ADELINE_MAX_PATH];
    RaceMod_GhostFolder(folder, sizeof(folder));
    int count = 0, moved = 0;
    char **files = SDL_GlobDirectory(folder, "*.ghost", SDL_GLOB_CASEINSENSITIVE, &count);
    for (int i = 0; files && i < count; i++)
        for (int sp = 0; sp < s_nbSp; sp++) {
            if (!s_sp[sp].Was[0]) continue;
            char oldName[112], newName[112];
            GhostFileName(s_sp[sp].Was, oldName, sizeof(oldName));
            GhostFileName(s_sp[sp].Name, newName, sizeof(newName));
            const size_t on = strlen(oldName);
            // ("<old>.ghost" or "<old> - <whose>.ghost")
            if (SDL_strncasecmp(files[i], oldName, on) || (SDL_strcasecmp(files[i] + on, ".ghost") && strncmp(files[i] + on, " - ", 3))) continue;
            char from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
            snprintf(from, sizeof(from), "%s/%s", folder, files[i]);
            snprintf(to, sizeof(to), "%s/%s%s", folder, newName, files[i] + on);
            FILE *in = fopen(from, "r");
            if (!in) continue;
            FILE *out = fopen(to, "wx");
            if (!out) { fclose(in); Log_Info("[racegame] renamed track: %s left as it is (%s is there already)", files[i], to); break; }
            char line[1024];
            int head = 1;
            while (fgets(line, sizeof(line), in)) {
                if (head && !strncmp(line, "track=", 6)) { fprintf(out, "track=%s\n", s_sp[sp].Name); continue; }
                if (head && !strncmp(line, "points=", 7)) head = 0;
                fputs(line, out);
            }
            fclose(in);
            const int good = !ferror(out);
            fclose(out);
            if (good) { remove(from); moved++; }
            else remove(to);
            break;
        }
    SDL_free(files);
    for (int sp = 0; sp < s_nbSp; sp++)
        if (s_sp[sp].Was[0]) Log_Info("[racegame] renamed track: \"%s\" was \"%s\"", s_sp[sp].Name, s_sp[sp].Was);
    if (moved) Log_Info("[racegame] renamed tracks: %d ghost file(s) moved to the new names", moved);
}

static void TimeText(char *out, size_t size, S32 ms) {
    if (ms < 0) ms = 0;
    snprintf(out, size, "%d:%02d.%02d", (int)(ms / 60000), (int)(ms / 1000 % 60), (int)(ms / 10 % 100));
}

static int RecordLap(S32 total, S32 lap, int laps);
static void TrialKeptOut(void);

// RACEMOD.CPP: a race is over -- `total` its time from GO to the last lap's line, `bestLap` its fastest lap (the lap clock's: line to
// line, a qualifying lap's never). A time trial's fastest lap into its track's best laps: the rank it took (1-10), 0 for none.
static int s_celebrate = -1;                // the car a race has just unlocked: the congratulations to show (CelebratePage), -1 none

S32 RaceGame_Finished(S32 trial, S32 total, S32 bestLap, S32 place, S32 racers) {
    if (!RaceGame_On()) return 0;
    // (a race of the story's: the story goes on -- its wins unlock cars by its track's unlock_win=, RaceGame_StoryUnlock)
    if (s_storyOn) { Log_Info("[racegame] the story: a race over, %d of %d", (int)place, (int)racers); return 0; }
    s_raceOver = 1;
    // (a race won -- first over the line, at any difficulty: the cars still locked are unlocked, for good; the first of them is the
    // congratulations' -- RaceGame_Celebrate)
    s_celebrate = -1;
    // (a special's race: the cars' hints say "Win the Halloween race" -- Track select's races don't unlock them, 2026-10-22)
    if (!trial && place == 1 && s_raceSp >= 0 && s_raceSp < s_nbSp && !s_sp[s_raceSp].Track) {
        ReadSettings();
        for (int i = 0; i < s_nbCars; i++) {
            // (not the cars the story wins)
            if (!CarLocked(i) || s_cars[i].Story || s_nbUnlocked >= RG_MAX_UNLOCKED) continue;
            snprintf(s_unlocked[s_nbUnlocked++], sizeof(s_unlocked[0]), "%s", s_cars[i].Unlock);
            if (s_celebrate < 0) s_celebrate = i;
            Log_Info("[racegame] the race won: %s unlocked%s", s_cars[i].Name, s_cars[i].TrialOnly ? " for time trials" : "");
        }
        if (s_celebrate >= 0) WriteSettings();
    }
    char t[24], l[24];
    TimeText(t, sizeof(t), total);
    TimeText(l, sizeof(l), bestLap);
    Log_Info("[racegame] %s over: %s, best lap %s, %d of %d%s%s", trial ? "the time trial" : "the race", t, bestLap > 0 ? l : "none", (int)place,
             (int)racers, !trial && s_raceLevel >= 0 && s_raceLevel <= 2 ? ", difficulty " : "",
             !trial && s_raceLevel >= 0 && s_raceLevel <= 2 ? s_levelName[s_raceLevel] : "");
    if (!trial || s_raceOnline) return 0;
    // (a sprint's runs put the best so far in as they went -- RaceGame_TrialBest: taken out, the trial's own goes in)
    TrialKeptOut();
    return RecordLap(total, bestLap, s_raceLapCount);
}

// The lap this trial has put in Best laps as it was driven (RaceGame_TrialBest) taken out again
static void TrialKeptOut(void) {
    if (s_trialKept) {
        ReadTimes();
        const int sp = s_raceSp;
        for (int k = 0; k < s_nbTimes[sp]; k++) {
            const T_RG_TIME *t = &s_times[sp][k];
            if (t->Lap != s_trialKept || t->Laps != 0 || strcmp(t->Car, s_raceCar ? s_raceCar->Name : "")) continue;
            for (int j = k; j + 1 < s_nbTimes[sp]; j++) s_times[sp][j] = s_times[sp][j + 1];
            s_nbTimes[sp]--;
            WriteTimes();
            Log_Info("[racegame] best laps of %s: this trial's %.2f s so far taken out", s_sp[sp].Name, s_trialKept / 1000.0);
            break;
        }
        s_trialKept = 0;
    }
}

// RACEMOD.CPP: a time trial's new fastest lap while it goes on -- any trial's, kept for good the moment it is over the line (a trial left
// before its end lost it, 2026-10-26; an endless one has no end), a sprint's run with more to come -- into Best laps as it is driven,
// in place of the one this trial put there before. The trial's end (RaceGame_Finished) puts its own entry in that one's place.
void RaceGame_TrialBest(S32 lap) {
    if (!RaceGame_On() || !s_raceTrial || s_raceSp < 0 || s_raceSp >= s_nbSp || lap <= 0) return;
    TrialKeptOut();
    if (RecordLap(0, lap, 0)) s_trialKept = lap;
}

// RACEMOD.CPP: whether the race just over unlocked a car -- the congratulations follow it (RaceGame_Menu: CelebratePage), so the race
// goes back to the menu a moment after the line
S32 RaceGame_Celebrate(void) { return RaceGame_On() && s_celebrate >= 0; }

// RACEMOD.CPP: the race's track's best lap, Best laps' first (ms; 0 for none or no race of the race game's) -- a time trial's display
// shows it over the lap, or the trial's own fastest lap when that is quicker.
S32 RaceGame_BestLap(void) {
    if (!RaceGame_On() || s_raceSp < 0 || s_raceSp >= s_nbSp) return 0;
    ReadTimes();
    const T_RG_TIME *best = BestOf(s_raceSp);
    return best ? best->Lap : 0;
}

// RACEMOD.CPP: the player changed the race camera's view during a race (V, a pad's Back button): the next race starts with it.
void RaceGame_CameraChosen(S32 view) {
    if (!RaceGame_On() || view < 0 || view > 2) return;
    ReadSettings();
    if (s_camera == view) return;
    s_camera = (int)view;
    WriteSettings();
}

S32 RaceGame_RaceSkyOff(void) {
    if (!RaceGame_On()) return 0;
    ReadSettings();
    return !s_raceSky;
}

// RACEMOD.CPP DrawMinimap: the race's mini-map on (1) or off (0) as the player set it (Options); -1 when this isn't the race game.
S32 RaceGame_Minimap(void) {
    if (!RaceGame_On()) return -1;
    ReadSettings();
    return s_minimap;
}

// A lap into the race's track's best laps (a time trial's fastest; a qualifying lap: RaceGame_Qualified -- no power-ups on either): the
// rank it took (1-10), 0 for none. `total` the whole run's time (a qualifying lap's own), `laps` how many laps that was.
static int RecordLap(S32 total, S32 lap, int laps) {
    if (s_raceSp < 0 || s_raceSp >= s_nbSp || lap <= 0) return 0;
    char l[24];
    TimeText(l, sizeof(l), lap);
    ReadTimes();
    const int sp = s_raceSp;
    T_RG_TIME e;
    e.Time = total;
    e.Lap = lap;
    e.Laps = laps;
    e.Missed = 0;
    snprintf(e.Car, sizeof(e.Car), "%s", s_raceCar ? s_raceCar->Name : "");
    const time_t now = time(NULL);
    const struct tm *tm = localtime(&now);
    if (tm) strftime(e.Date, sizeof(e.Date), "%Y-%m-%d", tm);
    else e.Date[0] = 0;
    const int rank = AddLap(sp, &e);
    if (!rank) { Log_Info("[racegame] best laps of %s: %s not among the ten fastest", s_sp[sp].Name, l); return 0; }
    WriteTimes();
    Log_Info("[racegame] best laps of %s: %s is %d%s", s_sp[sp].Name, l, rank, rank == 1 ? " (the best)" : "");
    return rank;
}

// ---- the race ----------------------------------------------------------------------------------------------------------------------

static int Absolute(const char *p) { return p[0] == '/' || p[0] == '\\' || (isalpha((unsigned char)p[0]) && p[1] == ':'); }

// The player's ghosts checked against each track's checkpoints (RACEMOD.CPP RaceMod_GhostsCheck), once a run at the start: a lap of his own
// that missed one -- driven before the track had it: Polar Island's, 2026-10-28, after a shortcut was found -- marked in Best laps
// (missed=), listed after the laps that count and not the track's best. A lap with no ghost can't be checked: it stays as it is.
static void CheckGhosts(void) {
    ReadTimes();
    int changed = 0;
    for (int sp = 0; sp < s_nbSp; sp++) {
        const char *race = s_sp[sp].Trial[0] ? s_sp[sp].Trial : s_sp[sp].Race;
        if (!race[0]) continue;
        char path[ADELINE_MAX_PATH];
        if (Absolute(race)) snprintf(path, sizeof(path), "%s", race);
        else GetResPath(path, ADELINE_MAX_PATH, race);
        S32 lap = 0;
        const int missed = (int)RaceMod_GhostsCheck(s_sp[sp].Name, path, &lap);
        if (lap <= 0) continue;
        // (and one marked before that counts now -- its checkpoints reaching further, 2026-10-29: the mark taken off)
        for (int k = 0; k < s_nbTimes[sp]; k++) {
            T_RG_TIME t = s_times[sp][k];
            if (t.Lap != lap || (t.Missed != 0) == (missed != 0)) continue;
            // (out of its place, and in again after the laps that count)
            for (int j = k; j + 1 < s_nbTimes[sp]; j++) s_times[sp][j] = s_times[sp][j + 1];
            s_nbTimes[sp]--;
            t.Missed = missed;
            AddLap(sp, &t);
            changed = 1;
            k = -1;
            Log_Info(missed ? "[racegame] best laps of %s: %.2f s missed checkpoint %d -- marked invalid" : "[racegame] best laps of %s: %.2f s counts -- its mark taken off",
                     s_sp[sp].Name, lap / 1000.0, missed);
        }
    }
    if (changed) WriteTimes();
}

// A race file's lines copied, the files it names (its lines, *_path=; its raised road, raised=; its lanes, lanes=) found beside the game's
// data -- the race file the engine reads names them whole: it opens them as they are named, whatever the game's working folder
// (lanes= was left out until 2026-10-29: the opponents' passing found its file only with the game started in its own folder)
static void CopyResolved(FILE *in, FILE *f) {
    char line[1024];
    while (fgets(line, sizeof(line), in)) {
        char *eq = strchr(line, '=');
        if (eq && line[0] != '#') {
            *eq = 0;
            const size_t n = strlen(line);
            char *v = eq + 1;
            while (*v == ' ') v++;
            Trim(v);
            if (((n > 5 && !strcmp(line + n - 5, "_path")) || !strcmp(line, "raised") || !strcmp(line, "lanes")) && v[0] && !Absolute(v)) {
                char full[ADELINE_MAX_PATH];
                GetResPath(full, ADELINE_MAX_PATH, v);
                fprintf(f, "%s=%s\n", line, full);
            } else fprintf(f, "%s=%s\n", line, v);
        } else fputs(line, f);
    }
}

// The race: the special's race file (or its time trial's), the files it names found beside the game's data, then the car and the race
// game's keys -- and the difficulty chosen (`level`, -1 none: after the file's own, so it counts) -- written to RACE_NOW.TXT in the user's
// folder and loaded in place of any other. `watch`: a ghost of the track's to play back (Best laps), not a race.
static int s_onlineRace = 0;                // StartRace: a race with other players (online=)
static int s_onlineQual = 0;                // ... its qualifying lap (online_qualifying=)

// The race's power-ups, for a time trial's file: an online race is one, with the race's mushrooms and what comes of them
static void CopyPowerUps(const char *race, FILE *f) {
    static const char *const keys[] = {"powerups=", "penguin_mode=", "mushroom=", "penguin=", "oil=", "fake=", "laser_models=", "oil_icon=", "gold_icon=", "superjet_model=", "twinsen_small=", "haunt=", "haunt_balloons="};
    char path[ADELINE_MAX_PATH], line[512];
    GetResPath(path, ADELINE_MAX_PATH, race);
    FILE *in = fopen(path, "r");
    if (!in) return;
    while (fgets(line, sizeof(line), in))
        for (size_t i = 0; i < sizeof(keys) / sizeof(keys[0]); i++)
            if (!strncmp(line, keys[i], strlen(keys[i]))) { fputs(line, f); break; }
    fclose(in);
}
static int StartRace(int sp, int trial, const T_RG_CAR *car, int level, const char *watch = NULL) {
    const T_RG_SPECIAL *s = &s_sp[sp];
    char src[ADELINE_MAX_PATH], out[ADELINE_MAX_PATH];
    GetResPath(src, ADELINE_MAX_PATH, trial && s->Trial[0] ? s->Trial : s->Race);
    GetCfgPath(out, ADELINE_MAX_PATH, "RACE_NOW.TXT");
    FILE *in = fopen(src, "r");
    if (!in) { Log_Warn("[racegame] %s's race file %s could not be read", s->Name, src); return 0; }
    FILE *f = fopen(out, "w");
    if (!f) { fclose(in); Log_Warn("[racegame] %s could not be written", out); return 0; }
    fprintf(f, "# %s: %s, %s (RACEGAME.CPP)\n", s_title, s->Name, trial ? "a time trial" : "a race");
    CopyResolved(in, f);
    fclose(in);
    if (car) fprintf(f, car->Line ? "# %s\n%s\n" : "# %s\ndrive_as=%s\n", car->Name, car->Drive);
    // (its stats, which the race drives it by: RACEMOD.CPP car_accel= car_top= car_handling=)
    if (car && car->Rated)
        fprintf(f, "# its stats, in stars of 5\ncar_accel=%.1f\ncar_top=%.1f\ncar_handling=%.1f\n", car->Stars[0], car->Stars[1], car->Stars[2]);
    if (s->Scene >= 0) fprintf(f, "start_scene=%d\n", (int)s->Scene);
    // (a time trial's laps as chosen -- 0 endless -- a race's, a sprint's and a ghost played back the track's own)
    s_raceLapCount = trial && !s->Sprint && !(watch && watch[0]) ? s_trialLaps : SpecialLaps(sp);
    fprintf(f, "start_in_car=1\nrace_laps=%d\nend_to_menu=%d\n", s_raceLapCount, (int)s_endMs);
    if (trial) fprintf(f, "trial=1\n");
    // (a sprint's time trial: its runs, each from the start again -- RACEMOD.CPP SprintRunAgain)
    // (online, one: everyone's race ends at the finish line. Back on the grid for another run while the others raced on, the sweep of 2026-10-31)
    if (trial && s->Sprint && !(watch && watch[0])) fprintf(f, "trial_runs=%d\n", s_onlineRace ? 1 : s_trialLaps);
    // (a time trial's ghost car: the track it is of, the car it names, which ghost is raced -- or the ghost played back)
    if (trial) {
        ReadSettings();
        fprintf(f, "ghost_name=%s\nghost_car=%s\nghost=%d\n", s->Name, car ? car->Name : "Twinsen's car", s_onlineRace ? 0 : s_ghost);
        if (s_onlineRace) { fprintf(f, "online=1\n"); if (s_onlineQual) fprintf(f, "online_qualifying=1\n"); else CopyPowerUps(s->Race, f); }
        // (another player's: its file -- the "Other" page)
        if (s_ghost == 8) fprintf(f, "ghost_file=%s\n", s_ghostOther);
        if (watch && watch[0]) fprintf(f, "ghost_watch=%s\n", watch);
    }
    // (a qualifying lap or none, the player's answer -- QualifyingPage: the first race always has one)
    else if (s_qualifyNow >= 0) fprintf(f, s_qualifyNow ? "qualifying=1\n" : "qualifying=0\ngrid_back=1\n");
    if (level >= 0 && level <= 2) fprintf(f, "# the difficulty chosen: %s\ndifficulty=%d\n", s_levelName[level], level);
    // (the camera's view the player chose: Options, or V in the race before)
    ReadSettings();
    fprintf(f, "# the camera's view: 0 inside the car, 1 just behind, 2 further back\ncamera=%d\n", s_camera);
    fclose(f);
    s_raceSp = sp; s_raceTrial = trial; s_raceCar = car; s_raceOver = 0; s_raceLevel = level; s_trialKept = 0; s_storyOn = 0; s_raceOnline = s_onlineRace;
    if (watch != s_raceWatch) snprintf(s_raceWatch, sizeof(s_raceWatch), "%s", watch ? watch : "");
    Log_Info("[racegame] %s: %s with %s%s%s%s", s->Name, watch ? "its ghost played back" : trial ? "a time trial" : "a race", car ? car->Name : "Twinsen's car",
             level >= 0 && level <= 2 ? ", difficulty " : "", level >= 0 && level <= 2 ? s_levelName[level] : "",
             trial || s_qualifyNow < 0 ? "" : s_qualifyNow ? ", a qualifying lap first" : ", no qualifying: from the back of the grid");
    s_raceQualify = trial ? -1 : s_qualifyNow;
    s_qualifyNow = -1;
    RaceMod_LoadFile(out);
    // (the first run: the controls and the power-ups before the race -- once; not with others waiting at the start)
    if (!s_onlineRace) Introduction(sp, trial);
    return 1;
}

// ---- the menu ----------------------------------------------------------------------------------------------------------------------

// The ghost page's track and what it has (GhostPage): the laps of the player's best and the game's three (0: none), and how many beaten
static S32 s_gpLap[5];
// ... and the other players' ghosts of it (RaceMod_GhostOthers: the "Other" row says how many; OthersPage lists them)
static T_RACE_GHOST_OTHER s_others[RG_OTHERS_SHOWN];
static int s_nbOthers = 0, s_gpOthers = 0;
static int s_gpBeaten = 0;
static int GhostLevelOpen(int level) { return level == 0 || s_gpBeaten >= level; }   // (0 Easy, 1 Medium, 2 Hard, 3 Extreme)
// A ghost page row's place in s_gpLap: 1 Easy .. 4 Extreme (0 the player's own)
static int GhostRowK(S32 num) { return num == RG_ID_GHOST_EXTREME ? 4 : 1 + num - RG_ID_GHOST_EASY; }
// The player's ghost's name: "Your best lap", "Your recorded lap" when a faster lap of the list has none (driven before ghosts were
// kept), or "Shared ghost" when one shared with them (their GHOSTS folder) is quicker than theirs
static const char *OwnLapName(int sp, S32 lap, S32 mine) { return !mine ? "Shared ghost" : BestOf(sp) && BestOf(sp)->Lap < lap ? "Your recorded lap" : "Your best lap"; }
static const char *s_gpOwnName = "Your best lap";

static char s_screenName[RG_SCREENS][64];   // ScreenPage's rows
// A special still behind its code (special_lock=)
static int SpecialLocked(int sp) { return s_sp[sp].Code[0] && !Unlocked(s_sp[sp].Id); }

S32 RaceGame_RowDisabled(S32 num) {
    if (!s_on) return 0;
    if (num >= RG_ID_SPECIAL && num < RG_ID_SPECIAL + s_nbSpecials) return SpecialLocked(s_spIndex[num - RG_ID_SPECIAL]);
    if (num == RG_ID_GHOST_OWN) return !s_gpLap[0];
    if ((num >= RG_ID_GHOST_EASY && num <= RG_ID_GHOST_HARD) || num == RG_ID_GHOST_EXTREME) return !s_gpLap[GhostRowK(num)] || !GhostLevelOpen(GhostRowK(num) - 1);
    if (num == RG_ID_STORY_CONTINUE) return !HasStorySave();
    if (num == RG_ID_STORY_LOAD) return !s_storyLoadable;
    if (num == RG_ID_SCRAPBOOK) return !CardsAll();
    if (num >= RG_ID_ACH_FIRST && num < RG_ID_ACH_FIRST + 7) return AchRowDisabled(num - RG_ID_ACH_FIRST);
    return (num == RG_ID_STORY && (!s_story || !s_storyFile[0])) || (num == RG_ID_TRACKS && (!s_tracks || !s_nbTracks));
}

// Every line the menus draw goes through here, into the font's code page: a whole line that has a row in the game's table of languages
// (RACETX.TXT) is drawn in the game's language -- so a line given in English anywhere in this file is translated with no more said --
// and a line built from parts is built from T("...") parts, each a row (tools/RaceTx/racetx.py check finds one that isn't).
#define T(english) RaceTx(english)
static void Label(char *string, const char *utf8) { CopyUtf8ToCp850(string, 256, RaceTx_Line(utf8)); }

// the renderer's row by what draws the picture: SDL3's GPU by the graphics card's own interface under it, Direct3D 12 on Windows (Vulkan
// where the card has none), as a player knows it
static const char *RendererLabel() {
    static char line[48];
    const GpuRendererBackendId id = GpuRenderer_ActiveBackend();
    if (id == GPU_RENDERER_BACKEND_OPENGL) return "Renderer: OpenGL";
    if (id != GPU_RENDERER_BACKEND_SDL3GPU) return "Renderer: Software";
    const char *title = GpuRenderer_DriverTitle();
    snprintf(line, sizeof(line), "Renderer: %s", title ? title : "SDL3 GPU");
    return line;
}
// The engine's own settings on the race game's Options pages (OptionPage), said the one way: what it is, then what it is set to. The
// engine's words for them come from three places and say it three ways ("Vsync ON", "Scenes start afresh", and the 1997 text's own).
enum { OPT_RESOLUTION = 2115, OPT_VSYNC = 2116, OPT_VIDEO_SIZE = 2107, OPT_PICTURE_SIZE = 2124, OPT_QUALITY = 2119, OPT_BILINEAR = 2118, OPT_DISTANCE = 2122,
       OPT_DETAIL = 45, OPT_TEXT_LANGUAGE = 2103, OPT_VOICE_LANGUAGE = 2104, OPT_SUBTITLES = 2109, OPT_SCENE_KEEP = 2125, OPT_STEREO = 2105, OPT_CONTROLS = 2112 };
static int OptionText(S32 num, char *string) {
    extern S32 TerrainLodFar;               // 3DEXT/TERRAIN.CPP
    const char *text;
    switch (num) {
    case OPT_VSYNC: text = DisplayVSync ? "Vsync: On" : "Vsync: Off"; break;
    case OPT_VIDEO_SIZE: text = VideoFullScreen ? "Films: fitted to the screen" : "Films: original size"; break;
    case OPT_PICTURE_SIZE: text = PictureSize ? "Pictures: fitted to the screen" : "Pictures: original size"; break;
    case OPT_BILINEAR: {
        const int on = GpuRenderer_ActiveBackend() != GPU_RENDERER_BACKEND_NONE ? DisplayTexFilter : PolyTexFilter != POLY_TEX_FILTER_OFF;
        text = on ? "Smooth textures: On" : "Smooth textures: Off";
        break;
    }
    case OPT_DISTANCE: text = TerrainLodFar ? "Far ground: simplified" : "Far ground: full detail"; break;
    case OPT_SUBTITLES: text = FlagDisplayText ? "Subtitles: On" : "Subtitles: Off"; break;
    case OPT_SCENE_KEEP: text = SceneKeep ? "Scenes: stay as you left them" : "Scenes: start afresh"; break;
    case OPT_STEREO: text = ReverseStereo ? "Swap left and right: On" : "Swap left and right: Off"; break;
    case RG_ID_GAME_MOVIE_CAMERA: text = AllCameras ? "Movie camera: On" : "Movie camera: Off"; break;
    // (the game's German calls it "Auflösung", the resolution's own word)
    case OPT_DETAIL: text = "Level of detail"; break;
    case OPT_CONTROLS: text = "Controls"; break;
    case RG_ID_GAME_CAMERA: text = "Camera"; break;
    default: return 0;
    }
    Label(string, text);
    return 1;
}

S32 RaceGame_MenuText(S32 num, char *string) {
    // (the main menu's Quit: this player's game left for the player menu, whose own Quit ends the game -- the user, 2026-11-12)
    if (s_on && num == RG_ID_QUIT) { Label(string, "Quit to the player menu"); return 1; }
    if (s_on && num == RG_ID_REPLAY_END) { Label(string, "End the replay"); return 1; }
    if (s_on && OptionText(num, string)) return 1;
    // (the bug reports' rows and the pause menu's are past the screens': a row out of this range has no words, and they stood blank)
    if (!s_on || num < RG_ID_STORY || (num >= RG_ID_SCREEN + RG_SCREENS && (num < RG_ID_REPORTS || num > RG_ID_PLAYER_LAST) && num != RG_ID_RENDERER && num != RG_ID_FOCUS_PAUSE && num != RG_ID_STORY_DEMO && num != RG_ID_STORY_LOAD && num != RG_ID_SCRAPBOOK && (num < RG_ID_KEYS_FOOT || num > RG_ID_KEYS_TWO) && (num < RG_ID_OPT_DISPLAY || num > RG_ID_OPT_UPDATES))) return 0;
    // (a player's row: its name, marked when it is this game's)
    // (an achievement's row, a bowler's, the walk round the alley)
    if (num >= RG_ID_ACH_FIRST && num < RG_ID_ACH_FIRST + 7) { char row[160]; AchRowLabel(num - RG_ID_ACH_FIRST, row, sizeof(row)); Label(string, row); return 1; }
    if (num >= RG_ID_BOWL_FIRST && num < RG_ID_BOWL_FIRST + 4) { Label(string, BowlerName(num - RG_ID_BOWL_FIRST)); return 1; }
    if (num == RG_ID_BOWL_WALK) { Label(string, "Walk round the alley"); return 1; }
    if (num >= RG_ID_PLAYER_FIRST && num <= RG_ID_PLAYER_FIRST + 3) {
        const int k = num - RG_ID_PLAYER_FIRST;
        char row[96];
        snprintf(row, sizeof(row), "%s%s", k == PlayerIndexNow() ? "* " : "", PlayerNameAt(k));
        Label(string, row);
        return 1;
    }
    switch (num) {
    case RG_ID_PLAYER: { char row[96]; snprintf(row, sizeof(row), T("Player: %s"), PlayerNow()); Label(string, row); return 1; }
    case RG_ID_ACHIEVEMENTS: { char row[64]; snprintf(row, sizeof(row), T("Achievements: %d of %d"), AchievementsEarned(), AchievementsAll()); Label(string, row); return 1; }
    case RG_ID_SCRAPBOOK: { char row[64]; snprintf(row, sizeof(row), T("Scrapbook: %d of %d"), CardsGot(), CardsAll()); Label(string, row); return 1; }
    case RG_ID_PLAYER_NEW: Label(string, "New player..."); return 1;
    case RG_ID_STORY: Label(string, "Story Mode"); return 1;
    case RG_ID_STORY_NEW: Label(string, "New story"); return 1;
    case RG_ID_STORY_DEMO: Label(string, "Play Demo"); return 1;
    case RG_ID_STORY_CONTINUE: Label(string, "Continue the story"); return 1;
    case RG_ID_STORY_LOAD: Label(string, "Load Save"); return 1;
    case RG_ID_STORY_TWO: Label(string, s_storyTwo && RaceNet_Local() ? "Two players: Zoe is player 2" : "Two players"); return 1;
    case RG_ID_STORY_LEVEL: {
        char row[64];
        snprintf(row, sizeof(row), T("Difficulty: %s"), T(s_levelName[s_storyLevel >= 0 && s_storyLevel <= 2 ? s_storyLevel : 1]));
        Label(string, row);
        return 1;
    }
    case RG_ID_QUIT_NO: Label(string, "No"); return 1;
    case RG_ID_QUIT_YES: Label(string, "Yes"); return 1;
    case RG_ID_ONLINE: Label(string, "Multiplayer"); return 1;
    case RG_ID_LOCAL: Label(string, "Two players on this PC"); return 1;
    case RG_ID_LOCAL_SIDE: Label(string, "Side by side"); return 1;
    case RG_ID_LOCAL_STACK: Label(string, "One above the other"); return 1;
    case RG_ID_LOCAL_SCREENS: Label(string, "One on each screen"); return 1;
    case RG_ID_ONLINE_HOST: Label(string, "Host a race"); return 1;
    case RG_ID_ONLINE_JOIN: Label(string, "Join a race"); return 1;
    case RG_ID_ONLINE_BACK: Label(string, "Back"); return 1;
    case RG_ID_SCREEN + 0: case RG_ID_SCREEN + 1: case RG_ID_SCREEN + 2: case RG_ID_SCREEN + 3: case RG_ID_SCREEN + 4: case RG_ID_SCREEN + 5:
        Label(string, s_screenName[num - RG_ID_SCREEN]); return 1;
    case RG_ID_TRACKS: Label(string, "Track select"); return 1;
    case RG_ID_RACING: Label(string, "Racing"); return 1;
    case RG_ID_SHARED: Label(string, "Shared tracks"); return 1;
    case RG_ID_REPORT_BUG: Label(string, "Report bug"); return 1;
    case RG_ID_REQUEST_FEATURE: Label(string, "Request feature"); return 1;
    case RG_ID_PAUSE_CAR: Label(string, "Change car"); return 1;
    case RG_ID_PAUSE_TRACK: Label(string, "Change track"); return 1;
    case RG_ID_PAUSE_MAIN: Label(string, "Main menu"); return 1;
    case RG_ID_RESTART: Label(string, s_raceWatch[0] ? "Watch again from the start" : s_raceTrial ? "Restart the time trial" : "Restart the race"); return 1;
    case RG_ID_SPECIALS: Label(string, "Specials"); return 1;
    case RG_ID_TIMES: Label(string, "Best laps"); return 1;
    case RG_ID_RACE: Label(string, "Race"); return 1;
    case RG_ID_TRIAL: Label(string, "Time trial"); return 1;
    case RG_ID_QUALIFY: Label(string, "Qualifying lap"); return 1;
    case RG_ID_SKIP: Label(string, "Skip: start at the back of the grid"); return 1;
    case RG_ID_KEYS_FOOT: Label(string, "Keyboard: on foot"); return 1;
    case RG_ID_KEYS_CAR: Label(string, "Keyboard: in the car"); return 1;
    case RG_ID_PAD_FOOT: Label(string, "Controller: on foot"); return 1;
    case RG_ID_PAD_CAR: Label(string, "Controller: in the car"); return 1;
    case RG_ID_KEYS_TWO: Label(string, "Two players, one keyboard"); return 1;   // (the game's own Controls row changes the keys)
    case RG_ID_OPT_DISPLAY: Label(string, "Display"); return 1;
    case RG_ID_OPT_GRAPHICS: Label(string, "Graphics"); return 1;
    case RG_ID_OPT_SOUND: Label(string, "Sound"); return 1;
    case RG_ID_OPT_LANGUAGE: Label(string, "Language and text"); return 1;
    case RG_ID_OPT_GAMEPLAY: Label(string, "Gameplay"); return 1;
    case RG_ID_OPT_UPDATES: Label(string, "Updates and feedback"); return 1;
    case RG_ID_CAMERA: Label(string, s_cameraLabel[s_camera >= 0 && s_camera <= 2 ? s_camera : 2]); return 1;
    case RG_ID_MINIMAP: Label(string, s_minimap ? "Mini-map: On" : "Mini-map: Off"); return 1;
    case RG_ID_RACE_SKY: Label(string, s_raceSky ? "Sky in races: On" : "Sky in races: Off"); return 1;
    case RG_ID_FOCUS_PAUSE: Label(string, PauseOnFocusLoss ? "On losing focus: pause" : "On losing focus: keep playing"); return 1;
    case RG_ID_RENDERER: Label(string, RendererLabel()); return 1;
    case RG_ID_REPORTS: Label(string, "Bug reports"); return 1;
    case RG_ID_REPORT_MODE: Label(string, s_reportLabel[s_reports]); return 1;
    case RG_ID_REPORT_NOW: Label(string, "Send a bug report"); return 1;
    case RG_ID_UPDATES_PAGE: Label(string, "Updates"); return 1;
    case RG_ID_UPDATE_MODE: Label(string, s_updateLabel[s_updates == 1 ? 1 : 0]); return 1;
    case RG_ID_UPDATE_CHECK: Label(string, s_checkLabel[s_updateCheck >= 0 && s_updateCheck <= 2 ? s_updateCheck : 0]); return 1;
    case RG_ID_UPDATE_NOW: Label(string, "Check for updates now"); return 1;
    case RG_ID_WINDOW: Label(string, DisplayFullScreen ? "Window mode: full screen (F11)" : "Window mode: window (F11)"); return 1;
    case RG_ID_EASY: case RG_ID_MEDIUM: case RG_ID_HARD: Label(string, s_levelName[num - RG_ID_EASY]); return 1;
    case RG_ID_GHOST_NONE: Label(string, "No ghost"); return 1;
    case RG_ID_GHOST_OTHER: {
        char line[64];
        if (s_gpOthers > 0) snprintf(line, sizeof(line), T("Other people's ghosts (%d)"), s_gpOthers);
        else snprintf(line, sizeof(line), "Other people's ghosts");
        Label(string, line);
        return 1;
    }
    case RG_ID_GHOST_IMPORT: Label(string, "Import ghosts..."); return 1;
    case RG_ID_GHOST_SHARE: Label(string, "Share my ghosts..."); return 1;
    case RG_ID_OTHER_FIRST: case RG_ID_OTHER_FIRST + 1: case RG_ID_OTHER_FIRST + 2: case RG_ID_OTHER_FIRST + 3: case RG_ID_OTHER_FIRST + 4: {
        // (whose, and the lap: a long name cut to fit the row)
        const T_RACE_GHOST_OTHER *o = &s_others[num - RG_ID_OTHER_FIRST];
        char who[24], time[24], line[64];
        snprintf(who, sizeof(who), "%s", o->Driver);
        if (strlen(o->Driver) >= sizeof(who) - 1) snprintf(who + sizeof(who) - 4, 4, "...");
        TimeText(time, sizeof(time), o->Lap);
        snprintf(line, sizeof(line), "%s  %s", who, time);
        Label(string, line);
        return 1;
    }
    case RG_ID_LAPS_1: case RG_ID_LAPS_1 + 1: case RG_ID_LAPS_1 + 2: case RG_ID_LAPS_1 + 3: {
        char line[32];
        const int n = s_trialLapsChoice[num - RG_ID_LAPS_1];
        snprintf(line, sizeof(line), s_lapsRuns ? (n == 1 ? T("%d run") : T("%d runs")) : n == 1 ? T("%d lap") : T("%d laps"), n);
        Label(string, line);
        return 1;
    }
    case RG_ID_LAPS_ENDLESS: Label(string, "Endless: until you stop"); return 1;
    case RG_ID_GHOST_OWN:
    case RG_ID_GHOST_EASY: case RG_ID_GHOST_MEDIUM: case RG_ID_GHOST_HARD: case RG_ID_GHOST_EXTREME: {
        // (with its lap's time; a level not open yet: what opens it)
        const char *const what[5] = {s_gpOwnName, "Easy ghost", "Medium ghost", "Hard ghost", "Extreme ghost"};
        static const char *const before[5] = {"", "", "Easy", "Medium", "Hard"};
        const int k = num == RG_ID_GHOST_OWN ? 0 : GhostRowK(num);
        char line[96], time[24];
        if (k >= 2 && !GhostLevelOpen(k - 1)) snprintf(line, sizeof(line), T("%s: beat %s"), T(what[k]), T(before[k]));
        else if (!s_gpLap[k]) snprintf(line, sizeof(line), k ? T("%s: none") : T("Your best lap: none yet"), T(what[k]));
        else { TimeText(time, sizeof(time), s_gpLap[k]); snprintf(line, sizeof(line), "%s  %s", T(what[k]), time); }
        Label(string, line);
        return 1;
    }
    }
    if (num >= RG_ID_SPECIAL && num < RG_ID_SPECIAL + s_nbSpecials) { Label(string, s_sp[s_spIndex[num - RG_ID_SPECIAL]].Name); return 1; }
    string[0] = 0;
    return 1;
}

static void SetRow(U16 *menu, S32 row, U16 id) {
    menu[4 + row * 2 + 0] = 0;
    menu[4 + row * 2 + 1] = id;
}

// A page of the menu: the menu's backdrop put back (the menu's picture, or the scene shaded behind it), a header line over the rows.
static void Page(const char *header, S32 y) {
    CopyScreen(Screen, Log);
    BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
    if (header && header[0]) {
        char text[256];
        Label(text, header);
        DrawSingleString(UI_CENTER_X, y + UI_VCENTER_OFS, text);
    }
}

// DoGameMenu for a page of the race game's: MENU_RELAYOUT when the window was resized and the picture fitted to it -- the backdrop made
// again at the new size, the page (its header, its text) to be drawn again over it before the menu is asked again (each page's loop
// goes round for any row it doesn't know)
static S32 Menu(U16 *menu) {
    const S32 was = MenuRelayoutReturns;
    MenuRelayoutReturns = 1;
    const S32 select = DoGameMenu(menu);
    MenuRelayoutReturns = was;
    return select;
}

// A page's own loop (the car, Best laps, the controls and power-ups): the window resized and the picture fitted to it -- the backdrop
// made again at the new size, the page to be laid out and drawn again (non-zero)
static int Refitted(void) {
    if (!Res_ApplyWindowFit()) return 0;
    Menu_RepaintAfterWindowFit();
    Page(NULL, 0);
    return 1;
}

// A line of text centred on x, with the menus' dark shadow.
static void Text(S32 x, S32 y, const char *utf8, S32 colour) {
    char text[256];
    Label(text, utf8);
    const S32 w = SizeFont(text);
    ColorFont(BLACK);
    Font(x - w / 2 + 3, y + 3, text);
    ColorFont(colour);
    Font(x - w / 2, y, text);
}

// The same no wider than `width`: on two lines (y the first's, the second's a line under it) broken at the space nearest its middle when
// it doesn't fit on one -- else on one, a line down.
static void TextFitted(S32 x, S32 y, S32 width, const char *utf8, S32 colour) {
    char text[256];
    utf8 = RaceTx_Line(utf8);
    Label(text, utf8);
    const size_t n = strlen(utf8);
    if (SizeFont(text) <= width || n < 3) { Text(x, y + 13, utf8, colour); return; }
    size_t cut = 0;
    for (size_t i = 1; i + 1 < n; i++)
        if (utf8[i] == ' ' && (!cut || (i > n / 2 ? i - n / 2 : n / 2 - i) < (cut > n / 2 ? cut - n / 2 : n / 2 - cut))) cut = i;
    if (!cut) { Text(x, y + 13, utf8, colour); return; }
    char first[256];
    snprintf(first, sizeof(first), "%.*s", (int)cut, utf8);
    Text(x, y, first, colour);
    Text(x, y + 26, utf8 + cut + 1, colour);
}

// A key that steps a page's choice (the arrows, the pad's d-pad or stick, edge-only as DoGameMenu has them): -1 left, 1 right, 0 none.
// (the pad's way followed every pass: the pass it is pushed, MyKey holds the pad's own scancode, K_GAMEPAD_BASE up, for "press any
// key" -- the way left unrecorded then, the next pass took it for a new push and stepped again: "it skips over 1 car in every
// horizontal step", a player on a controller, 2026-10-26)
// (the menus' one way of stepping since 2026-11-26 -- MENU_INPUT.CPP MenuInput_TakeStep: the arrows, the keypad, the stick and the d-pad,
// a step a press and, held, again after 350 ms every 90 ms, as the game's own menus; the stick read with the game's own deadzone and
// its snap to the four ways -- it was read here by another reader, square and without them, and an arrow held stepped once)
static S32 Step(S32 *padDir) {
    (void)padDir;
    if (MenuInput_TakeStep(MENU_INPUT_LEFT)) { InitWaitNoKey(); return -1; }
    if (MenuInput_TakeStep(MENU_INPUT_RIGHT)) { InitWaitNoKey(); return 1; }
    return 0;
}

// A mouse button let go this pass (the menus' mouse on): 1 the left, 2 the right; where, in (*x, *y). s_clickWas primed as a page opens.
static S32 s_clickWas = 0;
static int Clicked(S32 *x, S32 *y) {
    const S32 now = Click & 3;
    const S32 released = s_clickWas & ~now;
    s_clickWas = now;
    if (!released || !FlagMenuMouse) return 0;
    *x = (S32)MouseX;
    *y = (S32)MouseY;
    return released & 1 ? 1 : 2;
}

// (a pad's A picks and its B goes back, as in the game's menus: INPUT.CPP MenuPad_*)
// The mouse moved since the last pass (the menus' mouse on): its place in (*x, *y). A list's row under it is chosen as the game's own
// menus do (hover), only as it moves -- a pointer left still never takes the choice back from the keys. s_hoverX primed as a page opens.
static S32 s_hoverX = -1, s_hoverY = -1;
static int Hovered(S32 *x, S32 *y) {
    const S32 mx = (S32)MouseX, my = (S32)MouseY;
    const int moved = mx != s_hoverX || my != s_hoverY;
    s_hoverX = mx;
    s_hoverY = my;
    if (!moved || !FlagMenuMouse) return 0;
    *x = mx;
    *y = my;
    return 1;
}

static int Confirmed(void) {
    return MenuPad_Input() & I_RETURN || Input & I_ACTION_M || MyKey == K_ENTER || MyKey == K_NUMPAD_ENTER || MyKey == K_SPACE || MenuPad_Accept();
}
static int Escaped(void) { return MyKey == K_ESC || Input & I_MENUS || MenuPad_Back(); }

#define RG_ORANGE 243                       // the palette's fire orange, for the pages' headers
#define RG_GREY (3 * 16 + 11)               // the greyed rows' colour (GAMEMENU.CPP COUL_TEXT_MENU_DISABLE)

// The palette's colour nearest to (r, g, b) (0..255 each), in the menus' palette (LBA2's own: the menu's picture is drawn in it)
static U8 NearestColour(int r, int g, int b) {
    const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
    if (!pal) return LBAWHITE;
    int best = 0;
    long bd = 0x7FFFFFFF;
    for (int j = 1; j < 256; j++) {
        const long dr = pal[j * 3] - r, dg = pal[j * 3 + 1] - g, db = pal[j * 3 + 2] - b;
        const long d = 3 * dr * dr + 4 * dg * dg + 2 * db * db;
        if (d < bd) { bd = d; best = j; }
    }
    return (U8)best;
}

// A five-pointed star, point up, centred on (cx, cy), `r` its points' radius: filled `fill` (0 to 1, from the left: half a star is its
// left half) in gold, the rest dim, with the menus' dark shadow under it. Drawn straight into the page (Log), clipped to the screen.
#define RG_STAR_R 11                        // a star's radius
#define RG_STAR_STEP 26                     // ... one to the next
static void Star(S32 cx, S32 cy, S32 r, double fill, U8 gold, U8 dim, U8 shadow) {
    double px[10], py[10];
    for (int k = 0; k < 10; k++) {
        const double a = -3.14159265358979 / 2 + k * 3.14159265358979 / 5, rr = k & 1 ? r * 0.42 : r;
        px[k] = rr * cos(a);
        py[k] = rr * sin(a);
    }
    const S32 split = (S32)floor(-r + fill * 2 * r + 0.5);
    for (int pass = 0; pass < 2; pass++) {
        const S32 off = pass ? 0 : 2;       // (the shadow first, 2 pixels down and right)
        for (S32 dy = -r - 1; dy <= r + 1; dy++)
            for (S32 dx = -r - 1; dx <= r + 1; dx++) {
                const S32 x = cx + dx + off, y = cy + dy + off;
                if (x < 0 || y < 0 || x >= (S32)ModeDesiredX || y >= (S32)ModeDesiredY) continue;
                // (the pixel's centre inside the star: even-odd crossings of its ten edges)
                const double tx = dx, ty = dy;
                int inside = 0;
                for (int i = 0, j = 9; i < 10; j = i++)
                    if ((py[i] > ty) != (py[j] > ty) && tx < (px[j] - px[i]) * (ty - py[i]) / (py[j] - py[i]) + px[i]) inside = !inside;
                if (!inside) continue;
                ((U8 *)Log)[TabOffLine[y] + x] = pass ? (dx < split ? gold : dim) : shadow;
            }
    }
}

// A car's stats under its name: a row each -- its label, then five stars, full, half or empty -- the rows `step` apart from y. The
// rows' labels and stars a block centred on cx.
static const char *const s_statName[3] = {"Acceleration", "Top speed", "Handling"};
static void TextAt(S32 x, S32 y, const char *cp850, S32 colour);
// (the stars' radius, one to the next, and the gap after the labels: the car grid's smaller -- StatsSized)
static void StatsSized(S32 cx, S32 y, S32 step, const T_RG_CAR *c, S32 starR, S32 starStep, S32 gap);
static void Stats(S32 cx, S32 y, S32 step, const T_RG_CAR *c) { StatsSized(cx, y, step, c, RG_STAR_R, RG_STAR_STEP, 18); }
static void StatsSized(S32 cx, S32 y, S32 step, const T_RG_CAR *c, S32 starR, S32 starStep, S32 gap) {
    static U8 gold = 0, dim = 0, shadow = 0;
    static const U8 *paletteWas = NULL;
    const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
    if (pal != paletteWas) {
        paletteWas = pal;
        gold = NearestColour(255, 200, 40);
        dim = NearestColour(64, 58, 52);
        shadow = NearestColour(0, 0, 0);
    }
    char text[256];
    S32 labels = 0;
    for (int k = 0; k < 3; k++) {
        Label(text, s_statName[k]);
        const S32 w = SizeFont(text);
        if (w > labels) labels = w;
    }
    const S32 stars = 4 * starStep + 2 * starR + 2, x0 = cx - (labels + gap + stars) / 2, sx = x0 + labels + gap + starR;
    for (int k = 0; k < 3; k++) {
        Label(text, s_statName[k]);
        TextAt(x0, y + k * step, text, RG_GREY);
        // (the stars' middle level with the text's: its capitals about 26 pixels tall from where it is drawn)
        const S32 sy = y + k * step + 13;
        for (int n = 0; n < 5; n++) {
            const double fill = c->Stars[k] - n;
            Star(sx + n * starStep, sy, starR, fill <= 0 ? 0 : fill >= 1 ? 1 : fill, gold, dim, shadow);
        }
    }
}

// The car: its body turning on the page, its name under it, its stats (when RACEGAME.TXT gives them) under that; left and right go
// through the cars, Enter takes it, Esc goes back. The car taken (its index), or -1.
// (2026-10-20, the stats' three rows: the box 156 tall where it was 200, under the menu picture's title as before; what it is for in
// the header, "Choose your car for a race", and the car's number in the box's top right corner, where the line "Car 1 of 12, for a
// race" was under the name -- the keys still on the 480-tall canvas)
#define RG_CAR_BOTTOM 286
#define RG_STAT_LINE 26
static void Padlock(S32 cx, S32 cy);
static void PageLoopStart(S32 *padDir);
static int Nav(S32 *padDir, S32 *dx, S32 *dy);
static int PageKeys(int at, int n, int rows);
static void PageLeave(void);
static int GridUpDown(int at, int dy, int n, int cols);
static int CarPage(const char *what, int trial) {
    if (s_nbCars <= 0) return -1;
    if (s_car < 0 || s_car >= s_nbCars) s_car = 0;
    // (2026-10-20: a car locked -- the pumpkin F1 until a race is won -- or for time trials only is shown but can't be taken: the page
    // opens on the car chosen last if it can be, else on the first that can, the Halloween buggy)
    if (!CarFor(s_car, trial)) {
        s_car = 0;
        while (s_car + 1 < s_nbCars && !CarFor(s_car, trial)) s_car++;
        if (!CarFor(s_car, trial)) s_car = 0;
    }
    S32 padDir;
    PageLoopStart(&padDir);
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    // (the cars with stats: the box higher and shorter, their three rows under the name -- a list without them laid out as before)
    int rated = 0;
    for (int i = 0; i < s_nbCars; i++) rated |= s_cars[i].Rated;
    const S32 boxTop = 130, boxBottom = rated ? RG_CAR_BOTTOM : 330;
    S32 x0 = cx - 230, x1 = cx + 230, y0 = boxTop + oy, y1 = boxBottom + oy;
    int chosen = -2;
    S32 start = TimerRefHR, codeKey = MyKey;
    char typed[5] = "";
    s_allCarsAt = 0;
    while (chosen == -2) {
        ManageTime();
        MyGetInput();
        // (the window resized: the page laid out again at the new size)
        if (Refitted()) {
            cx = UI_CENTER_X; oy = UI_VCENTER_OFS;
            x0 = cx - 230; x1 = cx + 230; y0 = boxTop + oy; y1 = boxBottom + oy;
        }
        AllCarsCode(&codeKey, typed);
        S32 step = Step(&padDir);
        // (the mouse: a click on the box's left or right quarter the car before or after, in its middle this one; the right button back)
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        if (click == 2) chosen = -1;
        else if (click == 1 && my >= y0 && my <= y1 && mx >= x0 && mx <= x1) {
            if (mx < x0 + (x1 - x0) / 4) step = -1;
            else if (mx > x1 - (x1 - x0) / 4) step = 1;
            else if (CarFor(s_car, trial)) { WaitNoInput(); chosen = s_car; }
        }
        if (step) { s_car = (s_car + step + s_nbCars) % s_nbCars; start = TimerRefHR; }
        // (a car not seen yet measured first, under the backdrop drawn next: RaceMod_DrawBody)
        RaceMod_DrawBody(x0 + 2, y0 + 2, x1 - 2, y1 - 2, s_cars[s_car].Body, 0, 1, s_cars[s_car].Anim);
        // the page: the backdrop, the header, the box with the car, its name and the keys
        const S32 last = rated ? y1 + 3 * RG_STAT_LINE + 66 : y1 + 82;   // (the keys' line)
        const S32 top = y0 - 36, bottom = last + 38 < (S32)ModeDesiredY ? last + 38 : (S32)ModeDesiredY - 1;
        CopyBlock(0, top, (S32)ModeDesiredX - 1, bottom, Screen, 0, top, Log);
        char header[96];
        snprintf(header, sizeof(header), rated ? T("Choose your car for %s") : T("Choose your car"), what);
        Text(cx, y0 - 34, header, RG_ORANGE);
        ShadeBoxBlk(x0, y0, x1, y1, MENU_SHADE_LVL);
        RaceMod_DrawBody(x0 + 2, y0 + 2, x1 - 2, y1 - 2, s_cars[s_car].Body, (S32)(((TimerRefHR - start) / 3 + 3072) & 4095), 0, s_cars[s_car].Anim);
        // (a car locked: dark, a padlock over it and how it is won; one for time trials only, on the page for a race: dimmed, and so said)
        const int locked = CarLocked(s_car), takeable = CarFor(s_car, trial);
        if (!takeable) ShadeBoxBlk(x0 + 2, y0 + 2, x1 - 2, y1 - 2, locked ? 10 : 7);
        if (locked) {
            Padlock(cx, (y0 + y1) / 2 - 28);
            TextFitted(cx, y1 - 62, x1 - x0 - 24, s_cars[s_car].Hint[0] ? s_cars[s_car].Hint : "Win a race to unlock", RG_ORANGE);
        } else if (!takeable) Text(cx, y1 - 38, "For time trials", RG_ORANGE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        char name[160];
        snprintf(name, sizeof(name), "%s", s_cars[s_car].Name);
        Text(cx, y1 + 8, name, takeable ? LBAWHITE : RG_GREY);
        char count[64];
        if (rated) {
            if (s_cars[s_car].Rated) Stats(cx, y1 + 42, RG_STAT_LINE, &s_cars[s_car]);
            char text[256];
            snprintf(count, sizeof(count), T("%d of %d"), s_car + 1, s_nbCars);
            Label(text, count);
            TextAt(x1 - 12 - SizeFont(text), y0 + 6, text, RG_GREY);
        } else {
            snprintf(count, sizeof(count), T("Car %d of %d, for %s"), s_car + 1, s_nbCars, what);
            Text(cx, y1 + 46, count, RG_GREY);
        }
        Text(cx, last, takeable ? "Left, right: car    Enter: race    Esc: back" : "Left, right: car    Esc: back", RG_GREY);
        if (s_allCarsAt && TimerRefHR - s_allCarsAt < RG_ALL_CARS_MS) Text(cx, y0 + 6, "All cars unlocked", RG_ORANGE);
        BoxStaticAdd(0, top, (S32)ModeDesiredX - 1, bottom);
        BoxUpdate();
        if (chosen != -2) break;
        if (Confirmed()) { WaitNoInput(); if (takeable) chosen = s_car; }
        else if (Escaped()) chosen = -1;
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    return chosen;
}

// Track select open: on (tracks=1, with tracks), and its code given this run (or none asked: no tracks_code=).
static int TracksOpen(void) { return s_tracks && s_nbTracks > 0 && (!s_tracksCode[0] || s_tracksOpen); }
// A special or track Best laps shows: Track select's only once it is open.
static int TimesShown(int sp) { return sp >= 0 && sp < s_nbSp && (!s_sp[sp].Track || s_sp[sp].Shared || TracksOpen()); }

// ---- Best laps' last page: every track's best lap, and their sum (2026-10-27) --------------------------------------------------------
// The user: "Under "Best Laps" Let's add a new page in at the end of loop so it's page 17 that's a list of each track name, along with a
// users best time, then at the bottom show the total time to complete all the laps. Also add a button in that generates an image to the
// clipboard in the format "Track name", "Time", "Car used", along with a sum of best at the bottom of the image"; then "If a user selects
// their sum of best, then play back all track ghosts in order".

// A line two-thirds the font's size (the font has one size: drawn full size where it goes, read back over a colour the text hasn't got,
// the picture put back, then drawn two-thirds down, nearest pixel -- as RACEMOD.CPP's display lines are). `align`: -1 from x, 0 centred
// on it, 1 ending at it.
#define RG_SMALL_NUM 2
#define RG_SMALL_DEN 3
#define RG_SMALL_H 40
static void SmallText(S32 x, S32 y, const char *utf8, S32 colour, int align) {
    char buf[256];
    Label(buf, utf8);
    const S32 fw = SizeFont(buf) + 4, fh = RG_SMALL_H, sw = fw * RG_SMALL_NUM / RG_SMALL_DEN;
    const S32 W = (S32)ModeDesiredX, H = (S32)ModeDesiredY;
    const S32 sx0 = align < 0 ? x : align > 0 ? x - sw : x - sw / 2;
    S32 px0 = sx0, py0 = y;
    if (px0 + fw > W) px0 = W - fw;
    if (py0 + fh > H) py0 = H - fh;
    if (fw > 1024 || px0 < 0 || py0 < 0) return;
    RaceMod_ShrunkText(buf, colour, 3, px0, py0, fw, fh, sx0, y, RG_SMALL_NUM, RG_SMALL_DEN);
}
// ... cut with "..." to no wider than `width` (at its small size)
static void SmallFitted(S32 x, S32 y, S32 width, const char *utf8, S32 colour, int align) {
    char text[256], cut[260], probe[256];
    utf8 = RaceTx_Line(utf8);
    snprintf(text, sizeof(text), "%s", utf8);
    snprintf(cut, sizeof(cut), "%s", text);
    Label(probe, text);
    size_t n = strlen(text);
    while (n > 4 && SizeFont(probe) * RG_SMALL_NUM / RG_SMALL_DEN > width) {
        n--;
        while (n > 0 && (text[n] & 0xC0) == 0x80) n--;      // (not inside a UTF-8 letter)
        snprintf(cut, sizeof(cut), "%.*s...", (int)n, text);
        Label(probe, cut);
    }
    SmallText(x, y, cut, colour, align);
}
// A line of the big letters about x where it fits in `width`, of the small ones where it does not: a language's longer words (the car
// grid's two lines side by side ran into each other in French)
static void TextRoom(S32 x, S32 y, S32 width, const char *utf8, S32 colour) {
    char probe[256];
    utf8 = RaceTx_Line(utf8);
    Label(probe, utf8);
    if (SizeFont(probe) <= width) Text(x, y, utf8, colour);
    else SmallFitted(x, y + 6, width, utf8, colour, 0);
}
// ... in lines no wider than `width`, `step` apart, from x, at most `most` of them (the last cut with "..." where more is left)
static void SmallWrapped(S32 x, S32 y, S32 width, S32 step, const char *utf8, S32 colour, int most) {
    char line[256], probe[256];
    utf8 = RaceTx_Line(utf8);
    const char *p = utf8;
    for (int k = 0; k < most && *p; k++) {
        while (*p == ' ') p++;
        size_t n = 0;
        for (const char *q = p; *q;) {
            const char *end = q;
            while (*end && *end != ' ') end++;
            const size_t len = (size_t)(end - p);
            if (len >= sizeof(line)) break;
            memcpy(line, p, len);
            line[len] = 0;
            Label(probe, line);
            if (n && SizeFont(probe) * RG_SMALL_NUM / RG_SMALL_DEN > width) break;
            n = len;
            q = end;
            while (*q == ' ') q++;
        }
        if (!n) break;
        snprintf(line, sizeof(line), "%.*s", (int)n, p);
        p += n;
        while (*p == ' ') p++;
        if (k == most - 1 && *p) {
            // (more than the lines hold: the rest on the last one, cut)
            const size_t used = strlen(line);
            snprintf(line + used, sizeof(line) - used, " %s", p);
            SmallFitted(x, y + k * step, width, line, colour, -1);
        } else SmallText(x, y + k * step, line, colour, -1);
    }
}

// The player's name, as Share my ghosts keeps it (GHOST_NAME.TXT beside the ghosts); "" none
static void GhostOwnerName(char *out, size_t size) {
    out[0] = 0;
    char path[ADELINE_MAX_PATH];
    GetCfgPath(path, ADELINE_MAX_PATH, "GHOST_NAME.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    if (fgets(out, (int)size, f)) {
        size_t n = strlen(out);
        while (n && (out[n - 1] == '\n' || out[n - 1] == '\r' || out[n - 1] == ' ')) out[--n] = 0;
    }
    fclose(f);
}

// The sum of best: every track shown's best lap added up (ms), and how many have none
static S32 SumOfBest(int *missing) {
    S32 sum = 0;
    *missing = 0;
    for (int sp = 0; sp < s_nbSp; sp++) {
        if (!TimesShown(sp)) continue;
        if (const T_RG_TIME *best = BestOf(sp)) sum += best->Lap;
        else (*missing)++;
    }
    return sum;
}

// The list drawn in (x0..x1) from y: each track shown, its best lap -- and with `cars`, the car it was driven in (the picture) -- rows
// `step` apart. The y under the last.
static S32 AllBestRows(S32 x0, S32 x1, S32 y, S32 step, int cars, S32 nameW = 190) {
    const S32 timeX = cars ? x0 + 24 + nameW + 84 : x1 - 24, carX = timeX + 22;
    for (int sp = 0; sp < s_nbSp; sp++) {
        if (!TimesShown(sp)) continue;
        char time[24];
        const T_RG_TIME *best = BestOf(sp);
        if (best) TimeText(time, sizeof(time), best->Lap);
        else snprintf(time, sizeof(time), "--:--.--");
        SmallFitted(x0 + 24, y, cars ? nameW : x1 - x0 - 150, s_sp[sp].Name, LBAWHITE, -1);
        SmallText(timeX, y, time, best ? RG_ORANGE : RG_GREY, 1);
        if (cars && best) SmallFitted(carX, y, x1 - 16 - carX, best->Car, LBAWHITE, -1);
        y += step;
    }
    return y;
}

// The picture of it (Copy as an image): drawn apart from the screen in the game's fixed-width font, doubled, each column lined up, and saved
// as "Best laps.png" beside the settings and put on the clipboard. Non-zero: on the clipboard. It was drawn over the screen and taken from
// it, and with the seventeenth row it no longer fitted a 480-high window: "Couldn't copy it", the user, 2026-10-31, who also asked for
// "a fixed width font, and the car used for the lap ... just the image generated with one directly to the clipboard".
#define RG_PIC_CELL 16
#define RG_PIC_LINE 22
#define RG_PIC_MARGIN 24
extern U8 Font8x8[];

static void PicText(U8 *rgb, S32 w, S32 h, S32 x, S32 y, const char *text, const U8 *colour) {
    text = RaceTx_Line(text);
    for (const unsigned char *p = (const unsigned char *)text; *p; p++) {
        // (the font's ASCII: a letter past it a question mark, once)
        if (*p >= 0x80 && (*p & 0xC0) == 0x80) continue;
        const U8 *glyph = &Font8x8[(*p < 0x80 ? *p : '?') * 8];
        for (S32 r = 0; r < 16; r++)
            for (S32 c = 0; c < 16; c++) {
                if (!(glyph[r / 2] & (0x80 >> (c / 2)))) continue;
                const S32 px = x + c, py = y + r;
                if (px >= 0 && px < w && py >= 0 && py < h) memcpy(rgb + ((size_t)py * w + px) * 3, colour, 3);
            }
        x += RG_PIC_CELL;
    }
}

static int AllBestPicture(void) {
    static const U8 back[3] = {18, 22, 34}, edge[3] = {96, 116, 140}, white[3] = {255, 255, 255}, orange[3] = {255, 170, 40}, grey[3] = {170, 176, 186};
    // the columns, as wide as what's in them
    int nameW = 10, carW = 8, shownTracks = 0;
    for (int sp = 0; sp < s_nbSp; sp++) {
        if (!TimesShown(sp)) continue;
        shownTracks++;
        const T_RG_TIME *best = BestOf(sp);
        if ((int)strlen(s_sp[sp].Name) > nameW) nameW = (int)strlen(s_sp[sp].Name);
        if (best && (int)strlen(best->Car) > carW) carW = (int)strlen(best->Car);
    }
    char name[64], title[128], time[24], line[96];
    GhostOwnerName(name, sizeof(name));
    if (name[0]) snprintf(title, sizeof(title), T("%s's best laps"), name);
    else snprintf(title, sizeof(title), "Best laps");
    // (the game's name, RACEGAME.TXT's title= -- Little Big Racing Adventure since 2026-11-25, the Halloween edition's before)
    const char *const game = s_title[0] ? s_title : "Little Big Racing Adventure";
    int missing;
    const S32 sum = SumOfBest(&missing);
    TimeText(time, sizeof(time), sum);
    if (missing) snprintf(line, sizeof(line), T("Sum of best  %s  (%d without a lap)"), time, missing);
    else snprintf(line, sizeof(line), T("Sum of best  %s"), time);
    const int timeW = 9, chars = nameW + 2 + timeW + 2 + carW;
    int cols = chars;
    if ((int)strlen(game) > cols) cols = (int)strlen(game);
    if ((int)strlen(title) > cols) cols = (int)strlen(title);
    const S32 w = RG_PIC_MARGIN * 2 + cols * RG_PIC_CELL, h = RG_PIC_MARGIN * 2 + (6 + shownTracks + 2) * RG_PIC_LINE;
    U8 *rgb = (U8 *)malloc((size_t)w * h * 3);
    if (!rgb) return 0;
    for (S32 i = 0; i < w * h; i++) memcpy(rgb + (size_t)i * 3, (i < w * 2 || i >= w * (h - 2) || i % w < 2 || i % w >= w - 2) ? edge : back, 3);
    const S32 x0 = RG_PIC_MARGIN;
    S32 y = RG_PIC_MARGIN;
    PicText(rgb, w, h, x0 + (cols - (int)strlen(title)) * RG_PIC_CELL / 2, y, title, orange);
    y += RG_PIC_LINE;
    PicText(rgb, w, h, x0 + (cols - (int)strlen(game)) * RG_PIC_CELL / 2, y, game, grey);
    y += RG_PIC_LINE * 2;
    const S32 timeX = x0 + (nameW + 2) * RG_PIC_CELL, carX = timeX + (timeW + 2) * RG_PIC_CELL;
    PicText(rgb, w, h, x0, y, "Track name", grey);
    PicText(rgb, w, h, timeX, y, "Time", grey);
    PicText(rgb, w, h, carX, y, "Car used", grey);
    y += RG_PIC_LINE;
    for (S32 x = x0; x < w - RG_PIC_MARGIN; x++) memcpy(rgb + ((size_t)(y - 3) * w + x) * 3, edge, 3);
    y += RG_PIC_LINE / 2;
    for (int sp = 0; sp < s_nbSp; sp++) {
        if (!TimesShown(sp)) continue;
        const T_RG_TIME *best = BestOf(sp);
        char lap[24];
        if (best) TimeText(lap, sizeof(lap), best->Lap);
        else snprintf(lap, sizeof(lap), "--:--.--");
        PicText(rgb, w, h, x0, y, s_sp[sp].Name, white);
        PicText(rgb, w, h, timeX + (timeW - (int)strlen(lap)) * RG_PIC_CELL, y, lap, best ? orange : grey);
        if (best) PicText(rgb, w, h, carX, y, best->Car, white);
        y += RG_PIC_LINE;
    }
    y += RG_PIC_LINE / 2;
    PicText(rgb, w, h, x0, y, line, orange);
    char path[ADELINE_MAX_PATH];
    GetCfgPath(path, ADELINE_MAX_PATH, "Best laps.png");
    const int saved = SaveRgbPNG(path, rgb, w, h);
    const int ok = RaceUpdate_ClipboardImage(rgb, w, h, saved ? path : NULL);
    Log_Info("[racegame] Best laps: the sum of best %s as a picture (%d x %d) -- %s, %s %s", time, (int)w, (int)h,
             ok ? "on the clipboard" : "NOT on the clipboard", saved ? "saved as" : "NOT saved as", path);
    free(rgb);
    return ok;
}

// Console (tests): the picture made now (racepicture)
void RaceGame_TestPicture(void) { AllBestPicture(); }

// "Watch the sum of best": the player's best lap of every track played back, one after another -- each once (RACEMOD.CPP GhostWatch asks
// RaceGame_WatchDone at its end), then the next track's.
static int s_watchList[RG_MAX_ENTRIES], s_watchListN = 0, s_watchListAt = 0, s_watchNext = 0;
static char s_watchListPath[RG_MAX_ENTRIES][ADELINE_MAX_PATH];

static int WatchListStart(void) {
    s_watchListN = s_watchListAt = s_watchNext = 0;
    for (int sp = 0; sp < s_nbSp && s_watchListN < RG_MAX_ENTRIES; sp++) {
        S32 lap = 0, mine = 1;
        if (!TimesShown(sp) || !RaceMod_GhostFind(s_sp[sp].Name, 1, s_watchListPath[s_watchListN], ADELINE_MAX_PATH, &lap, NULL, 0, &mine, NULL, 0) || lap <= 0)
            continue;
        s_watchList[s_watchListN++] = sp;
    }
    Log_Info("[racegame] Best laps: the sum of best played back -- %d track(s) with a best lap of the player's", s_watchListN);
    if (!s_watchListN) return 0;
    s_lastSp = s_watchList[0];
    return StartRace(s_watchList[0], 1, NULL, -1, s_watchListPath[0]);
}

// RACEMOD.CPP: a ghost played back has come to its lap's end. Non-zero: one of the sum of best's -- the race goes back to the menu, which
// starts the next (RaceGame_Menu); zero: it goes round again.
S32 RaceGame_WatchDone(void) {
    if (!RaceGame_On() || s_watchListN <= 0) return 0;
    if (s_watchListAt + 1 >= s_watchListN) {
        Log_Info("[racegame] the sum of best played back: the last track's done");
        s_watchListN = 0;
        return 1;
    }
    s_watchNext = 1;
    return 1;
}

// Best laps (2026-10-25, the user: "Let's simplify the Best laps screen, let's show the users top 5 times for each track. At the bottom have a
// watch section, where they can either watch their best time, or watch a ghost, and when "Watch ghost" is selected left/right goes from
// easy/medium/hard in a loop. If the user has the track name selected, then left/right cycle through tracks instead"): the track's five
// fastest laps, and under them Watch -- the player's best lap, or one of the game's ghosts. Up and down choose the track's row or one of
// the two to watch; left and right change the track, or the ghost (Easy, Medium, Hard, round); Enter watches it (non-zero: the race game
// starts it). Esc or a click goes back.
#define RG_TIMES_SHOWN 5
static int TimesPage(void) {
    ReadTimes();
    S32 padDir;
    PageLoopStart(&padDir);
    // (the track raced or chosen last -- a special, or one of Track select's once it is open)
    int sp = s_raceSp >= 0 && TimesShown(s_raceSp) ? s_raceSp : TimesShown(s_lastSp) ? s_lastSp : 0, flag = 1, done = 0;
    while (sp + 1 < s_nbSp && !TimesShown(sp)) sp++;
    int shown = 0;
    for (int i = 0; i < s_nbSp; i++) shown += TimesShown(i);
    // (and after them, with two or more, the page of every track's best lap: page s_nbSp -- "page 17" with Track select open)
    const int all = s_nbSp;
    const int pages = shown + (shown > 1);
    int copied = 0;                         // (the picture just put on the clipboard: said under the keys till the page changes)
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    S32 x0 = cx - 280, x1 = cx + 280, y0 = 20 + oy, y1 = 466 + oy;
    static const char *const levelName[4] = {"Easy", "Medium", "Hard", "Extreme"};
    // (the track's ghosts: the player's best lap, the game's four -- looked for as the page turns to it)
    char ownPath[ADELINE_MAX_PATH], levelPath[4][ADELINE_MAX_PATH];
    S32 ownLap = 0, ownMine = 1, levelLap[4] = {0, 0, 0, 0};
    // (the row chosen: 0 the track, 1 the player's best lap, 2 a ghost; and the ghost shown)
    int of = -1, row = 0, level = 0, watch = 0;
    while (!done) {
        ManageTime();
        MyGetInput();
        // (the window resized: the page laid out and drawn again at the new size)
        if (Refitted()) {
            cx = UI_CENTER_X; oy = UI_VCENTER_OFS;
            x0 = cx - 280; x1 = cx + 280; y0 = 20 + oy; y1 = 466 + oy;
            flag = 1;
        }
        if (sp < s_nbSp && of != sp) {
            of = sp;
            ownLap = 0;
            RaceMod_GhostFind(s_sp[sp].Name, 1, ownPath, ADELINE_MAX_PATH, &ownLap, NULL, 0, &ownMine, NULL, 0);
            for (int k = 0; k < 4; k++) {
                levelLap[k] = 0;
                RaceMod_GhostFind(s_sp[sp].Name, k < 3 ? 3 + k : 7, levelPath[k], ADELINE_MAX_PATH, &levelLap[k], NULL, 0, NULL, NULL, 0);
            }
            // (the ghost shown: the hardest the player has unlocked on the track -- Easy at first, Medium once Easy is beaten, ... Extreme
            // once Hard is: the user, 2026-10-27, "let's have the ghost time shown to be the time of the highest ghost they've unlocked")
            ReadSettings();
            const int open = s_beaten[sp] < 3 ? s_beaten[sp] : 3;
            level = -1;
            for (int k = open; k >= 0 && level < 0; k--) if (levelLap[k]) level = k;
            if (level < 0) { level = 0; for (int k = 0; k < 4; k++) if (levelLap[k]) { level = k; break; } }
            flag = 1;
        }
        const int anyGhost = sp < s_nbSp && (levelLap[0] || levelLap[1] || levelLap[2] || levelLap[3]);
        // (a row there is something on: the track always, the best lap once there is one, a ghost once there is one; on the last page the
        // sum of best -- watched -- and Copy as an image)
        int missingLaps = 0;
        const S32 sumOfBest = sp == all ? SumOfBest(&missingLaps) : 0;
        const int rowOpen[3] = {1, sp == all ? sumOfBest > 0 : ownLap > 0, sp == all ? sumOfBest > 0 : anyGhost};
        if (!rowOpen[row]) row = 0;
        S32 mx, my;
        // (the right button leaves, as on every page: any click left it)
        if (Clicked(&mx, &my) == 2) done = 1;
        // up and down: the row
        S32 dir = 0;
        // (the stick and the d-pad too, through the menus' own reader -- only a pad's triggers moved it: the menu audit, 2026-11-26)
        if (MenuInput_TakeStep(MENU_INPUT_UP)) { InitWaitNoKey(); dir = -1; }
        else if (MenuInput_TakeStep(MENU_INPUT_DOWN)) { InitWaitNoKey(); dir = 1; }
        for (int k = 1; dir && k < 3; k++) {
            const int r = ((row + dir * k) % 3 + 3) % 3;
            if (rowOpen[r]) { row = r; flag = 1; break; }
        }
        // left and right: the track, or the ghost
        const S32 step = Step(&padDir);
        if (step && row == 0 && pages > 1) {
            do sp = (sp + step + s_nbSp + 1) % (s_nbSp + 1);
            while (!(sp == all ? shown > 1 : TimesShown(sp)));
            copied = 0;
            flag = 1;
        } else if (step && row == 2 && sp < s_nbSp) {
            for (int k = 1; k <= 4; k++) {
                const int l = ((level + step * k) % 4 + 4) % 4;
                if (levelLap[l]) { level = l; break; }
            }
            flag = 1;
        }
        if (flag) {
            flag = 0;
            Page(NULL, 0);
            ShadeBoxBlk(x0, y0, x1, y1, MENU_SHADE_LVL);
            DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
            Text(cx, y0 + 8, "Best laps", RG_ORANGE);
            // (which of how many: 16 tracks once Track select is open)
            if (pages > 2) {
                int at = 0;
                for (int i = 0; i <= sp && i <= s_nbSp; i++) at += i == all ? shown > 1 : TimesShown(i);
                char count[32], text[64];
                snprintf(count, sizeof(count), T("%d of %d"), at, pages);
                Label(text, count);
                TextAt(x1 - 16 - SizeFont(text), y0 + 8, text, RG_GREY);
            }
            if (sp == all) {
                // the last page: every track's best lap, the sum of best -- Enter watches them all, one after another -- and the picture
                const S32 allY[3] = {y0 + 44, y0 + 344, y0 + 378};
                DrawCadre(x0 + 36, allY[row] - 5, x1 - 36, allY[row] + 31, ALL_ANGLES);
                Text(cx, allY[0], "All tracks", row == 0 ? RG_ORANGE : LBAWHITE);
                AllBestRows(x0 + 24, x1 - 24, y0 + 80, 16, 0);
                char time[24], line[96];
                // (the sum as the page is drawn: the one worked out above was for the page before a left or right)
                const S32 sumNow = SumOfBest(&missingLaps);
                TimeText(time, sizeof(time), sumNow);
                if (missingLaps) snprintf(line, sizeof(line), T("Sum of best  %s  (%d without a lap)"), time, missingLaps);
                else snprintf(line, sizeof(line), T("Sum of best  %s"), time);
                Text(cx, allY[1], line, row == 1 ? RG_ORANGE : sumNow > 0 ? LBAWHITE : RG_GREY);
                Text(cx, allY[2], copied > 0 ? "Copied to the clipboard!" : copied < 0 ? "Couldn't copy it" : "Copy as an image",
                     row == 2 ? RG_ORANGE : sumNow > 0 ? LBAWHITE : RG_GREY);
                SmallText(cx, y0 + 418, row == 0 ? "Left, right: track    Up, down: choose    Esc: back"
                                        : row == 1 ? "Enter: watch every best lap, one after another    Esc: back"
                                                   : "Enter: copy a picture of them    Esc: back", RG_GREY, 0);
                BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
                goto drawn;
            }
            {
            // the rows that can be chosen framed when chosen: the track, the two to watch
            const S32 rowY[3] = {y0 + 44, y0 + 286, y0 + 324};
            DrawCadre(x0 + 36, rowY[row] - 5, x1 - 36, rowY[row] + 31, ALL_ANGLES);
            Text(cx, rowY[0], s_nbSp ? s_sp[sp].Name : "No tracks", row == 0 ? RG_ORANGE : LBAWHITE);
            // the five fastest laps
            if (sp < s_nbSp && !s_nbTimes[sp]) {
                Text(cx, y0 + 130, "No laps yet: drive a time trial!", RG_GREY);
                Text(cx, y0 + 166, "Its fastest lap goes here.", RG_GREY);
            }
            // (in the order of their times: a lap that missed a checkpoint where its time puts it, grey, unnumbered -- the others numbered
            // as they rank. Kept after them all, it was out of sight under five that count)
            int order[RG_MAX_TIMES], shown = sp < s_nbSp ? s_nbTimes[sp] : 0;
            for (int k = 0; k < shown; k++) {
                int j = k;
                for (; j > 0 && s_times[sp][order[j - 1]].Lap > s_times[sp][k].Lap; j--) order[j] = order[j - 1];
                order[j] = k;
            }
            for (int k = 0, rank = 0; k < shown && k < RG_TIMES_SHOWN; k++) {
                const T_RG_TIME *t = &s_times[sp][order[k]];
                char time[24], line[200];
                TimeText(time, sizeof(time), t->Lap);
                if (t->Missed) snprintf(line, sizeof(line), T("--  %s   Invalid lap"), time);   // (which checkpoint: BESTTIMES.TXT's missed=)
                else snprintf(line, sizeof(line), "%d.  %s   %s", ++rank, time, t->Car);
                char text[256];
                Label(text, line);
                // (a long car name cut to the page's width: "Twinsen's Halloween buggy" ran past its edge)
                for (size_t n = strlen(text); n > 12 && SizeFont(text) > x1 - x0 - 96; n--) snprintf(text + n - 3, 4, "...");
                const S32 y = y0 + 92 + k * 28;
                ColorFont(BLACK);
                Font(x0 + 54 + 3, y + 3, text);
                ColorFont(t->Missed ? RG_GREY : rank == 1 ? RG_ORANGE : LBAWHITE);
                Font(x0 + 54, y, text);
            }
            // Watch: the player's best lap, a ghost of the game's
            Text(cx, y0 + 248, "Watch", RG_ORANGE);
            char line[160], time[24];
            if (ownLap > 0) { TimeText(time, sizeof(time), ownLap); snprintf(line, sizeof(line), "%s  %s", T(OwnLapName(sp, ownLap, ownMine)), time); }
            else snprintf(line, sizeof(line), "Your best lap: none yet");
            Text(cx, rowY[1], line, row == 1 ? RG_ORANGE : ownLap > 0 ? LBAWHITE : RG_GREY);
            if (anyGhost) { TimeText(time, sizeof(time), levelLap[level]); snprintf(line, sizeof(line), T("Ghost:  %s  %s"), T(levelName[level]), time); }
            else snprintf(line, sizeof(line), "No ghosts for this track");
            Text(cx, rowY[2], line, row == 2 ? RG_ORANGE : anyGhost ? LBAWHITE : RG_GREY);
            // the keys
            Text(cx, y0 + 382, row == 0 ? "Left, right: track    Up, down: choose" : row == 2 ? "Left, right: ghost    Up, down: choose"
                                                                                   : "Up, down: choose", RG_GREY);
            Text(cx, y0 + 410, row == 0 ? "Esc: back" : "Enter: watch    Esc: back", RG_GREY);
            BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
            }
        drawn:;
        }
        // (a frame every pass, drawn or not -- a box of it put up again: a present happens only for one -- the mouse's pointer goes with
        // it, and the engine's control socket is served at a present)
        BoxStaticAdd(x0, y1 - 40, x1, y1 - 8);
        BoxUpdate();
        if (Confirmed()) {
            WaitNoInput();
            if (sp == all) {
                if (row == 1 && sumOfBest > 0) { watch = 3; done = 1; }
                else if (row == 2 && sumOfBest > 0) { copied = AllBestPicture() ? 1 : -1; flag = 1; }
            } else if ((row == 1 && ownLap > 0) || (row == 2 && levelLap[level] > 0)) { watch = row; done = 1; }
        } else if (Escaped()) done = 1;
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    // (the sum of best: every track's best lap of the player's played back in turn)
    if (watch == 3) return WatchListStart();
    // (the lap played back: the track's time trial, its car driven along the ghost)
    if (watch && sp < s_nbSp) {
        const char *path = watch == 1 ? ownPath : levelPath[level];
        Log_Info("[racegame] Best laps: %s's %s played back (%s)", s_sp[sp].Name, watch == 1 ? "best lap" : levelName[level], path);
        s_lastSp = sp;
        return StartRace(sp, 1, NULL, -1, path);
    }
    return 0;
}

// ---- the power-ups, the controls, the qualifying -------------------------------------------------------------------------------------

// The console's screenshot (PERSO.CPP takes it in the game's loop) taken on these pages too, as they stand drawn -- in the menus'
// palette, which they are shown in
static void Shot(void) {
    char path[ADELINE_MAX_PATH];
    int png = 0;
    if (!Console_HasPendingScreenshot(path, sizeof(path), &png)) return;
    // (under a GPU renderer what the window shows: Log over the 3D target -- a page in the game, the case file's, over the scene it
    // leaves see-through; Log alone showed index 0 black)
    if (png) {
        if (GpuRenderer_IsActive()) Control_ScreenshotTo(path);
        else SavePNG(path, Log, (S32)ModeDesiredX, (S32)ModeDesiredY, PtrPalNormal);
    }
    Console_ClearPendingScreenshot();
    Log_Info("[racegame] screenshot %s", path);
}
// A page's frame shown: the whole screen put up again, the console's screenshot taken of it when one is asked for
static void Present(void) {
    BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
    Shot();
    BoxUpdate();
}

// A line of text from x (its left end), with the menus' dark shadow; already in the font's code page.
static void TextAt(S32 x, S32 y, const char *cp850, S32 colour) {
    ColorFont(BLACK);
    Font(x + 3, y + 3, (char *)cp850);
    ColorFont(colour);
    Font(x, y, (char *)cp850);
}

// A sentence from (x, y), broken between words into lines no wider than `width`, `step` apart: the lines drawn.
static int Wrapped(S32 x, S32 y, S32 width, S32 step, const char *utf8, S32 colour) {
    char text[512], line[512];
    CopyUtf8ToCp850(text, sizeof(text), RaceTx_Line(utf8));
    int lines = 0;
    const char *p = text;
    while (*p) {
        while (*p == ' ') p++;
        size_t n = 0;
        // (word by word while the line still fits: at least one word a line)
        for (const char *q = p; *q;) {
            const char *end = q;
            while (*end && *end != ' ') end++;
            const size_t len = (size_t)(end - p);
            if (len >= sizeof(line)) break;
            memcpy(line, p, len);
            line[len] = 0;
            if (n && SizeFont(line) > width) break;
            n = len;
            q = end;
            while (*q == ' ') q++;
        }
        if (!n) break;
        memcpy(line, p, n);
        line[n] = 0;
        TextAt(x, y + lines * step, line, colour);
        lines++;
        p += n;
    }
    return lines;
}

// A page's frame: the menu's backdrop, a box shaded darker than the menus' (a page of text over the menu's picture) and framed as they
// are, the page's header in it
#define RG_PAGE_HALF 300                    // the box's half width
#define RG_PAGE_TOP 8                       // ... its top and bottom on the 480-tall canvas
#define RG_PAGE_BOTTOM 472
#define RG_PAGE_SHADE 13
#define RG_LINE 26                          // a line of text
static void PageFrame(const char *header) {
    const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    Page(NULL, 0);
    ShadeBoxBlk(cx - RG_PAGE_HALF, RG_PAGE_TOP + oy, cx + RG_PAGE_HALF, RG_PAGE_BOTTOM + oy, RG_PAGE_SHADE);
    DrawCadre(cx - RG_PAGE_HALF, RG_PAGE_TOP + oy, cx + RG_PAGE_HALF, RG_PAGE_BOTTOM + oy, ALL_ANGLES);
    Text(cx, RG_PAGE_TOP + oy + 8, header, RG_ORANGE);
}

// The controls: the keys the race game uses (the game's defaults -- Options, Controller changes the keyboard's), then a pad's.
// (2026-10-19: and, on a track whose race lets Twinsen out of his car to explore -- RACEMOD.CPP on_foot=, the Temple of Bú's secret
// party -- the action key's row, its lines a little closer: two more rows over the page's own keys at its foot)
// (2026-10-21: and the handbrake's -- Shift, a pad's Y: RACEMOD.CPP RaceMod_Handbrake -- P and Esc on one row as a pad's Back and Start
// are, the rows a little higher and the gamepad's heading closer: the lines as far apart as the rows shown leave room for, RG_LINE at the
// most -- 23 with the action key's rows, as before -- so that the page fits at 480 high whichever rows it shows)
#define RG_CONTROLS_TOP 44                  // (the first row's top under the page's top)
#define RG_CONTROLS_FOOT 412                // (... and the last row's top no lower than this: clear of the page's keys at its foot)
#define RG_ON_FOOT "Get out / back in"
// A car key's name as the controls' page says it: the first key (or pad button) of one of the car's slots -- INPUT_BINDINGS.CPP CarKeys,
// moved in Options > Controls (2026-11-26) -- the pad's buttons by their usual names
extern void GetKeyText(char *string, U32 scan);   // CONFIG.CPP
static void CarKeyName(char *out, size_t size, S32 slot, int pad) {
    const T_DEF_KEY *k = pad ? &CarPadKeys[slot] : &CarKeys[slot];
    const U32 key = k->Key1 ? k->Key1 : k->Key2;
    if (!key) { snprintf(out, size, T("(none)")); return; }
    // (both Ctrls, the power-up's own two: "Ctrl")
    if (!pad && k->Key1 == K_CTRL && k->Key2 == K_CTRL_RIGHT) { snprintf(out, size, T("Ctrl")); return; }
    if (key >= K_GAMEPAD_BASE && key < K_GAMEPAD_BASE + K_GAMEPAD_COUNT) {
        static const char *const names[K_GAMEPAD_COUNT] = {
            "A button", "B button", "X button", "Y button", "Back", "Guide", "Start", "Left stick press", "Right stick press",
            "Left shoulder", "Right shoulder", "D-pad up", "D-pad down", "D-pad left", "D-pad right", "Left stick up", "Left stick down",
            "Left stick left", "Left stick right", "Right stick up", "Right stick down", "Right stick left", "Right stick right",
            "Left trigger", "Right trigger"};
        snprintf(out, size, "%s", names[key - K_GAMEPAD_BASE]);
        return;
    }
    char name[64];
    GetKeyText(name, key);
    // (the arrows as the page always called them)
    if (key == K_GRAY_UP) snprintf(out, size, T("Up arrow"));
    else if (key == K_GRAY_DOWN) snprintf(out, size, T("Down arrow"));
    else snprintf(out, size, "%s", name);
}
// A car key's name for the race mode's tips (RACEMOD.CPP DriveTipsDraw, Mr. Paul's lesson): the keyboard's, and the pad's after it
void RaceGame_CarKeyName(char *out, size_t size, S32 slot) {
    char key[64], pad[64];
    CarKeyName(key, sizeof(key), slot, 0);
    CarKeyName(pad, sizeof(pad), slot, 1);
    snprintf(out, size, "%s / %s", key, pad);
}
// A key of two players' at one keyboard (TwoKeys) as the pages say it
static void TwoKeyName(char *out, size_t size, int row) {
    const U32 key = TwoKeys[row].Key1 ? TwoKeys[row].Key1 : TwoKeys[row].Key2;
    if (!key) { snprintf(out, size, T("(none)")); return; }
    if (key == K_GRAY_UP) { snprintf(out, size, T("Up arrow")); return; }
    if (key == K_GRAY_DOWN) { snprintf(out, size, T("Down arrow")); return; }
    if (key == PLATFORM_SCANCODE_SLASH) { snprintf(out, size, "/"); return; }
    char name[64];
    GetKeyText(name, key);
    snprintf(out, size, "%s", name);
}
// Steering's two keys on one row: "Left, right" for the arrows, "Left stick" for the stick's two ways
static void SteerName(char *out, size_t size, int pad) {
    const T_DEF_KEY *l = pad ? &CarPadKeys[2] : &CarKeys[2], *r = pad ? &CarPadKeys[3] : &CarKeys[3];
    const U32 left = l->Key1 ? l->Key1 : l->Key2, right = r->Key1 ? r->Key1 : r->Key2;
    if (!pad && left == K_GRAY_LEFT && right == K_GRAY_RIGHT) { snprintf(out, size, T("Left, right")); return; }
    if (pad && left == K_GAMEPAD_LSTICK_LEFT && right == K_GAMEPAD_LSTICK_RIGHT) { snprintf(out, size, T("Left stick")); return; }
    char a[48], b[48];
    CarKeyName(a, sizeof(a), 2, pad);
    CarKeyName(b, sizeof(b), 3, pad);
    snprintf(out, size, "%s, %s", a, b);
}
static void DrawControls(const T_RACE_PAGE *pg) {
    // (the keys as set: the car's own, Options > Controls -- the user, 2026-11-25, "allowing a user to reassign controls for everything
    // including driving controls"; the page used to name the defaults whatever was set)
    static char name[9][64];
    CarKeyName(name[0], sizeof(name[0]), 0, 0);
    CarKeyName(name[1], sizeof(name[1]), 1, 0);
    SteerName(name[2], sizeof(name[2]), 0);
    CarKeyName(name[3], sizeof(name[3]), 5, 0);
    CarKeyName(name[4], sizeof(name[4]), CAR_SLOT_HANDBRAKE, 0);
    CarKeyName(name[5], sizeof(name[5]), 6, 0);
    CarKeyName(name[6], sizeof(name[6]), CAR_SLOT_VIEW, 0);
    CarKeyName(name[7], sizeof(name[7]), 7, 0);
    const char *const keys[][2] = {
        {name[0], "Accelerate"},
        {name[1], "Brake, reverse"},
        {name[2], "Steer"},
        {name[3], "Use your item"},
        {name[4], "Handbrake"},             // (2026-11-23: Z, Shift the inventory's again -- RACEMOD.CPP HandbrakeKey; the gears' row gone,
        {name[5], "Inventory, off the track"},  // the gears always by themselves)
        {name[6], "Camera view"},           // (2026-10-21: RACEMOD.CPP RaceCameraKey -- and the gears' row only for gears by hand, so
        {name[7], RG_ON_FOOT},              // that the page still fits)
        {"P, Esc", "Pause, menu"},
    };
    // (two players on one keyboard: each their side of it, RaceGame_SharedKeys -- the keys as set, TwoKeys. Each game's page says its
    // own player's)
    static char two[2][6][64];
    for (int p = 0; p < 2; p++) {
        const int r = p * TWO_ROWS;
        TwoKeyName(two[p][0], sizeof(two[p][0]), r + TWO_ACCEL);
        TwoKeyName(two[p][1], sizeof(two[p][1]), r + TWO_BRAKE);
        char a[48], b[48];
        TwoKeyName(a, sizeof(a), r + TWO_LEFT);
        TwoKeyName(b, sizeof(b), r + TWO_RIGHT);
        if (TwoKeys[r + TWO_LEFT].Key1 == K_GRAY_LEFT && TwoKeys[r + TWO_RIGHT].Key1 == K_GRAY_RIGHT) snprintf(two[p][2], sizeof(two[p][2]), T("Left, right"));
        else snprintf(two[p][2], sizeof(two[p][2]), "%s, %s", a, b);
        TwoKeyName(two[p][3], sizeof(two[p][3]), r + TWO_ITEM);
        TwoKeyName(two[p][4], sizeof(two[p][4]), r + TWO_HANDBRAKE);
        TwoKeyName(two[p][5], sizeof(two[p][5]), r + TWO_VIEW);
    }
    const char *const keys1[][2] = {
        {two[0][0], "Accelerate"},
        {two[0][1], "Brake, reverse"},
        {two[0][2], "Steer"},
        {two[0][3], "Use your item"},
        {two[0][4], "Handbrake"},
        {two[0][5], "Camera view"},
    };
    const char *const keys2[][2] = {
        {two[1][0], "Accelerate"},
        {two[1][1], "Brake, reverse"},
        {two[1][2], "Steer"},
        {two[1][3], "Use your item"},
        {two[1][4], "Handbrake"},
        {two[1][5], "Camera view"},
    };
    const int guest = s_localGuest > 0 || RaceNet_Local();
    const char *const(*list)[2] = s_localGuest > 0 ? keys2 : guest ? keys1 : keys;
    const size_t nbKeys = guest ? sizeof(keys2) / sizeof(keys2[0]) : sizeof(keys) / sizeof(keys[0]);
    static char padName[7][64];
    CarKeyName(padName[0], sizeof(padName[0]), 0, 1);
    CarKeyName(padName[1], sizeof(padName[1]), 1, 1);
    SteerName(padName[2], sizeof(padName[2]), 1);
    CarKeyName(padName[3], sizeof(padName[3]), 5, 1);
    CarKeyName(padName[4], sizeof(padName[4]), CAR_SLOT_HANDBRAKE, 1);
    CarKeyName(padName[5], sizeof(padName[5]), 7, 1);
    {
        char view[48];
        CarKeyName(view, sizeof(view), CAR_SLOT_VIEW, 1);
        snprintf(padName[6], sizeof(padName[6]), T("%s, Start"), view);
    }
    const char *const pad[][2] = {
        {padName[0], "Accelerate"},
        {padName[1], "Brake, reverse"},
        {padName[2], "Steer"},
        {padName[3], "Use your item"},
        {padName[4], "Handbrake"},
        {padName[5], RG_ON_FOOT},
        {padName[6], "Camera view, menu"},
    };
    const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, kx = cx - RG_PAGE_HALF + 36, ax = cx - 40;
    const int onFoot = pg && pg->OnFoot;
    // (the rows shown and the room for them: the last row's top is the first's, a line for each row, a quarter more and 2 -- the gamepad's
    // heading -- at most RG_CONTROLS_FOOT)
    const int rows = (int)(nbKeys + sizeof(pad) / sizeof(pad[0])) - (onFoot ? 0 : guest ? 1 : 2);
    S32 line = (S32)((RG_CONTROLS_FOOT - RG_CONTROLS_TOP - RG_PAGE_TOP - 2) * 4 / (4 * rows + 1));
    if (line > RG_LINE) line = RG_LINE;
    PageFrame(s_localGuest > 0 ? "Controls: player 2" : guest ? "Controls: player 1" : "Controls");
    S32 y = RG_PAGE_TOP + oy + RG_CONTROLS_TOP;
    char text[256];
    for (size_t i = 0; i < nbKeys; i++) {
        const char *key = list[i][0], *what = list[i][1];
        if (!onFoot && !strcmp(what, RG_ON_FOOT)) continue;
        Label(text, key);
        TextAt(kx, y, text, LBAWHITE);
        Label(text, what);
        TextAt(ax, y, text, RG_GREY);
        y += line;
    }
    y += line / 4;
    Label(text, "With a gamepad");
    TextAt(kx, y, text, RG_ORANGE);
    y += line + 2;
    for (size_t i = 0; i < sizeof(pad) / sizeof(pad[0]); i++) {
        if (!onFoot && !strcmp(pad[i][1], RG_ON_FOOT)) continue;
        Label(text, pad[i][0]);
        TextAt(kx, y, text, LBAWHITE);
        Label(text, pad[i][1]);
        TextAt(ax, y, text, RG_GREY);
        y += line;
    }
}

// The power-ups: the pickups first (what a car drives into for an item), then the track's power-ups `first`.. (RG_PAGE_ITEMS of them a
// page), each in its item box turning as the race shows it, its name and what it does.
#define RG_PAGE_ITEMS 4
#define RG_ICON 52
#define RG_ITEM_LINE 24                     // (the items' lines a little closer, the items further apart)
#define RG_ITEM_STEP 84
static void DrawPowerUps(const T_RACE_PAGE *pg, int first, S32 now) {
    const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, ix = cx - RG_PAGE_HALF + 18, tx = ix + RG_ICON + 16, width = cx + RG_PAGE_HALF - 12 - tx;
    PageFrame("Power-ups");
    S32 y = RG_PAGE_TOP + oy + 38;
    if (!pg || !pg->Count) { Text(cx, y + 100, "No power-ups on this track.", LBAWHITE); return; }
    // (a time trial has no power-ups since 2026-10-19: its laps, as the qualifying laps, go to the best laps)
    if (pg->Trial) { Wrapped(ix, y + 2, cx + RG_PAGE_HALF - 12 - ix, RG_ITEM_LINE, "A time trial: no power-ups, just you and the clock. Its fastest lap goes to Best laps.", LBAWHITE); return; }
    else {
        RaceMod_DrawItem(pg, -1, ix, y, RG_ICON, now);
        Wrapped(tx, y + 2, width, RG_ITEM_LINE, "Drive into these for a power-up in your item box. Ctrl uses it.", LBAWHITE);
    }
    y += RG_ICON + 12;
    char text[256];
    for (int k = first; k < pg->Count && k < first + RG_PAGE_ITEMS; k++, y += RG_ITEM_STEP) {
        RaceMod_DrawItem(pg, pg->Item[k], ix, y, RG_ICON, now);
        Label(text, RaceMod_ItemName(pg, pg->Item[k]));
        TextAt(tx, y - 2, text, RG_ORANGE);
        Wrapped(tx, y - 2 + RG_ITEM_LINE, width, RG_ITEM_LINE, RaceMod_ItemHelp(pg, pg->Item[k]), LBAWHITE);
    }
}

// The track a page shows: the special raced last (or chosen last), its race file read -- once a special
static T_RACE_PAGE s_page;
static int s_pageSp = -1;
static const T_RACE_PAGE *TrackPage(int sp) {
    if (sp < 0 || sp >= s_nbSp) return NULL;
    if (sp != s_pageSp) {
        char path[ADELINE_MAX_PATH];
        GetResPath(path, ADELINE_MAX_PATH, s_sp[sp].Race);
        RaceMod_ReadPage(path, &s_page);
        s_pageSp = sp;
    }
    return &s_page;
}

// The pages in a row: the controls (`controls`), then the power-ups (`items`: the track's, a few a page). Left and right turn them, Enter
// the next (after the last: done), Esc done; the mouse's left button the next, its right done. `intro`: before a race (the first run's).
static void Pages(const T_RACE_PAGE *pg, int controls, int items, int intro) {
    const int itemPages = !items ? 0 : pg && pg->Count ? (pg->Count + RG_PAGE_ITEMS - 1) / RG_PAGE_ITEMS : 1;
    const int pages = (controls ? 1 : 0) + itemPages;
    if (pages <= 0) return;
    S32 padDir;
    PageLoopStart(&padDir);
    int at = 0, done = 0;
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    Log_Info("[racegame] %s: %d page(s)%s", controls && itemPages ? "the controls and the power-ups" : controls ? "the controls" : "the power-ups",
             pages, intro ? " before the race" : "");
    while (!done) {
        ManageTime();
        MyGetInput();
        // (the window resized: the page laid out again at the new size -- it is drawn whole every pass)
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        S32 step = pages > 1 ? Step(&padDir) : 0;
        if (click == 2) done = 1;
        else if (click == 1) { if (at + 1 < pages) at++; else done = 1; }
        if (step && at + step >= 0 && at + step < pages) at += step;
        if (done) break;
        const S32 now = TimerRefHR;
        if (controls && at == 0) DrawControls(pg);
        else DrawPowerUps(pg, (at - (controls ? 1 : 0)) * RG_PAGE_ITEMS, now);
        char keys[160];
        // (the second player's right Ctrl is their Enter, and they have no Esc: RaceGame_SharedKeys)
        const int guest = s_localGuest > 0;
        const char *last = guest ? (intro ? T("Right Ctrl: start") : T("Right Ctrl: back")) : intro ? T("Enter: start") : T("Enter: back");
        if (guest && pages > 1) snprintf(keys, sizeof(keys), T("Page %d of %d    %s"), at + 1, pages, at + 1 < pages ? T("Right Ctrl: next") : last);
        else if (guest) snprintf(keys, sizeof(keys), "%s", last);
        else if (pages > 1) snprintf(keys, sizeof(keys), T("Page %d of %d    %s    Esc: %s"), at + 1, pages, at + 1 < pages ? T("Enter: next") : last, intro ? T("skip") : T("back"));
        else if (intro) snprintf(keys, sizeof(keys), T("%s    Esc: skip"), last);
        else snprintf(keys, sizeof(keys), "Esc: back");
        Text(cx, RG_PAGE_BOTTOM + oy - 32, keys, RG_GREY);
        Present();
        // (a headless run, the console's skipmodals: each page drawn once and turned, as the dialogues are -- no key to wait for)
        if (DbgSkipModals) { if (at + 1 < pages) at++; else done = 1; continue; }
        if (Confirmed()) { WaitNoInput(); if (at + 1 < pages) at++; else done = 1; }
        else if (Escaped()) { WaitNoInput(); done = 1; }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
}

// The first run's: before the player's first race or time trial the controls, before the first race with power-ups its power-ups --
// each once (the settings say so after).
static void Introduction(int sp, int trial) {
    ReadSettings();
    const T_RACE_PAGE *pg = TrackPage(sp);
    const int controls = !s_controlsSeen, items = !trial && pg && pg->Count && !s_powerupsSeen;
    if (!controls && !items) return;
    Pages(pg, controls, items, 1);
    if (controls) s_controlsSeen = 1;
    if (items) s_powerupsSeen = 1;
    WriteSettings();
}

// Story Mode's first race with power-ups, as its grid forms (RACEMOD.CPP): that race's power-ups page, once -- the same once as Track
// select's first race (Introduction, powerups_seen): Story Mode had no page of them but the Options row's, gone since 2026-11-26 (the
// user: "powerups we should show once, either at the start of a new game, or the start of a race/time trial"). Over the scene as it is
// on the screen, the game's clock held while it is up; not with another player in the game. Non-zero: shown -- the scene to be drawn
// whole again.
S32 RaceGame_PowerUpsOnce(const char *raceFile) {
    if (!RaceGame_On() || !s_storyOn || RaceGame_StoryTwo() || RaceNet_Others() > 0 || !raceFile || !raceFile[0]) return 0;
    ReadSettings();
    if (s_powerupsSeen) return 0;
    static T_RACE_PAGE pg;
    if (!RaceMod_ReadPage(raceFile, &pg) || pg.Trial || !pg.Count) {
        Log_Info("[racegame] Story Mode's race: no power-ups page (%s: %s)", raceFile, pg.Trial ? "a time trial" : pg.Count ? "?" : "none read");
        return 0;
    }
    SaveTimer();
    // (the backdrop, Screen: the picture as shown -- on OpenGL outdoors the GPU's frame read back as the palette indices it was drawn
    // with, as the inventory takes it; the page's own loop puts it back under the page every pass, Page)
    extern S32 GpuOverlay_ScreenIndexed(U8 *dst, S32 asShown);
    extern S32 GpuScreenPlateStale;
    if (GpuRenderer_IsActive() && CubeMode == CUBE_EXTERIEUR && GpuOverlay_ScreenIndexed((U8 *)Screen, TRUE)) GpuScreenPlateStale = 1;
    else CopyScreen(Log, Screen);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
    Pages(&pg, 0, 1, 1);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, 0, 0);
    RestoreTimer();
    s_powerupsSeen = 1;
    WriteSettings();
    Log_Info("[racegame] Story Mode's first race with power-ups: their page shown (%d)", (int)pg.Count);
    return 1;
}

// After the car, before a race: a qualifying lap, or none and Twinsen at the back of the grid (the opponents before him in their usual
// order) -- the answer last given chosen first. Not asked for a time trial, on a track with no grid, nor before the player has driven a
// qualifying lap (the first race always has one). Zero: back (Esc), the car page again.
static U16 s_qualMenu[4 + 2 * 3];
static int QualifyingPage(int sp, int trial) {
    s_qualifyNow = -1;
    // (a sprint has no lap to qualify on: its file's own start, qualifying=0)
    if (trial || s_sp[sp].Sprint) return 1;
    ReadSettings();
    const T_RACE_PAGE *pg = TrackPage(sp);
    if (!pg || !pg->Spots) return 1;
    // (a track whose file says qualifying_always=: always one -- Citadel 2 and the Desert, the user, 2026-11-06)
    if (pg->QualifyAlways) {
        s_qualifyNow = 1;
        Log_Info("[racegame] a qualifying lap before every race on this track (qualifying_always=)");
        return 1;
    }
    if (!s_qualified) {
        s_qualifyNow = 1;
        Log_Info("[racegame] the first race: a qualifying lap, not to be skipped");
        return 1;
    }
    s_qualMenu[0] = (U16)(s_skipQualifying ? 2 : 1);
    s_qualMenu[1] = 3;
    s_qualMenu[2] = 280;
    s_qualMenu[3] = 0;
    SetRow(s_qualMenu, 0, RG_ID_BACK);
    SetRow(s_qualMenu, 1, RG_ID_QUALIFY);
    SetRow(s_qualMenu, 2, RG_ID_SKIP);
    for (;;) {
        Page("Qualifying", 128);
        const S32 select = Menu(s_qualMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select != RG_ID_QUALIFY && select != RG_ID_SKIP) continue;
        s_skipQualifying = select == RG_ID_SKIP;
        s_qualifyNow = !s_skipQualifying;
        WriteSettings();
        Page(NULL, 0);
        return 1;
    }
}

// RACEMOD.CPP: a qualifying lap driven (in a race the race game started). The first: qualifying may be skipped from the next race on.
// Every one goes to the track's best laps too (the user, 2026-10-19: "qualifying laps also count for Best laps, as these don't contain
// powerups"), as a lap of its own.
void RaceGame_Qualified(S32 lap) {
    if (!RaceGame_On() || s_raceSp < 0) return;
    RecordLap(lap, lap, 1);
    ReadSettings();
    if (s_qualified) return;
    s_qualified = 1;
    WriteSettings();
    Log_Info("[racegame] the first qualifying lap driven (%.2f s): the next races may skip it", lap / 1000.0);
}

// Options > Updates and feedback > Updates: when a new version is looked for, how it installs (Enter goes round each) and "Check for updates
// now"; what the two do and the updater's last word under them.
#define RG_UPD_ROWS 4
static U16 s_updMenu[4 + 2 * RG_UPD_ROWS];
// (two lines each at most, and the updater's word two more: the page's text below the rows fits the 480-tall canvas)
static const char *const s_checkHelp[3] = {
    "Checks in the background each time the game starts.",
    "Checks in the background once a week.",
    "Checks only when you choose to.",
};
static const char *const s_updateHelp[2] = {"New versions install as you quit.", "You're asked before a new version installs."};
#define RG_UPD_Y 222                        // the rows' centre (six rows: the header at 8, the text under them from 392 to 470)
// The updater's word as the Updates page drew it (its time), and whether Update\status.txt has a newer one -- looked at twice a second
// while the page's menu waits (GAMEMENU.CPP MenuRedrawHook)
static long long s_updDrawnAt = 0;
static S32 UpdateWordChanged(void) {
    static S32 lastLook = 0;
    if ((S32)TimerRefHR - lastLook >= 0 && (S32)TimerRefHR - lastLook < 500) return 0;
    lastLook = TimerRefHR;
    char said[400];
    return UpdateStatus(said, sizeof(said)) != s_updDrawnAt;
}
static void UpdatesPage(void) {
    ReadSettings();
    s_updMenu[0] = 1;
    s_updMenu[1] = RG_UPD_ROWS;
    s_updMenu[2] = RG_UPD_Y;
    s_updMenu[3] = 0;
    SetRow(s_updMenu, 0, RG_ID_BACK);
    SetRow(s_updMenu, 1, RG_ID_UPDATE_CHECK);
    SetRow(s_updMenu, 2, RG_ID_UPDATE_MODE);
    SetRow(s_updMenu, 3, RG_ID_UPDATE_NOW);
    char exe[ADELINE_MAX_PATH];
    GetResPath(exe, ADELINE_MAX_PATH, RG_UPDATER);
    for (;;) {
        const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
        Page("Updates", RG_UPD_Y - (56 * RG_UPD_ROWS) / 2 - 46);
        const S32 textY = RG_UPD_Y + (56 * RG_UPD_ROWS) / 2 + 2 + oy;
        char help[128];
        snprintf(help, sizeof(help), "%s %s", s_checkHelp[s_updateCheck], s_updateHelp[s_updates == 1 ? 1 : 0]);
        const int lines = Wrapped(cx - 280, textY, 560, RG_LINE, help, LBAWHITE);
        // (the updater's last word -- or, while a check started here hasn't said anything yet, that it is checking)
        char status[400], said[400];
        const long long at = UpdateStatus(said, sizeof(said));
        if (!RaceUpdate_Exists(exe)) snprintf(status, sizeof(status), "No updater in the game's folder: install the game again.");
        else if (s_updateStarted && at < s_updateStarted) snprintf(status, sizeof(status), "Checking for a new version...");
        else if (said[0]) snprintf(status, sizeof(status), "%s", said);
        else status[0] = 0;
        if (status[0]) Wrapped(cx - 280, textY + lines * RG_LINE + 2, 560, RG_LINE, status, RG_GREY);
        // (the updater's word watched while the menu waits: a new one -- the check's answer -- and the page is drawn again. Drawn only
        // as the menu was entered, it said "Checking for a new version..." until a key was pressed, the check long over, 2026-10-26)
        s_updDrawnAt = at;
        MenuRedrawHook = UpdateWordChanged;
        const S32 select = Menu(s_updMenu);
        MenuRedrawHook = NULL;
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return; }
        for (S32 i = 0; i < RG_UPD_ROWS; i++) if (s_updMenu[4 + 2 * i + 1] == (U16)select) s_updMenu[0] = (U16)i;
        if (select == RG_ID_UPDATE_CHECK) {
            s_updateCheck = (s_updateCheck + 1) % 3;
            WriteSettings();
            Log_Info("[racegame] updates checked: %s", s_checkKey[s_updateCheck]);
        } else if (select == RG_ID_UPDATE_MODE) {
            s_updates = !s_updates;
            WriteSettings();
            Log_Info("[racegame] updates: %s", s_updateKey[s_updates]);
        } else if (select == RG_ID_UPDATE_NOW && UpdateSpawn(1)) {
            s_updateStarted = (long long)time(NULL);
        }
    }
}

// Bug reports: sent as the player says (the installer's BugReport.cs: `--send-report`, Update\\report_note.txt its kind and the player's words). A crash is known by the marker a run
// leaves in Update\\ until it closes cleanly; the next run's first menu sees it. Asked once, then as they said. Not with the command harness's tests, as UpdateAtStart.
#define RG_REPORT_MARK "Update\\running.txt"
static int s_reportMarked = 0, s_lastRunCrashed = 0;
static int AskPage(const char *what, const char *line, const char *keys);
static int TypePage(const char *what, const char *hint, char *value, int size, int address, int mayBeEmpty);
static void SayPage(const char *what, const char *line);
static int QuitPage(void);

static void ReportClean(void) {
    if (!s_reportMarked) return;
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, RG_REPORT_MARK);
    remove(path);
}

static void ReportMark(void) {
    // (beside another copy of the game, the player asked: the mark is the other's -- RaceUpdate_OneCopy)
    if (Control_IsActive() || RaceUpdate_Tested() || getenv("LBA2_PLAYER2") || RaceUpdate_Beside()) return;
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, RG_REPORT_MARK);
    if (FILE *f = fopen(path, "r")) { fclose(f); s_lastRunCrashed = 1; Log_Info("[racegame] the last run didn't close cleanly"); }
    if (FILE *f = fopen(path, "w")) { fputs("1\n", f); fclose(f); s_reportMarked = 1; BootExit_CleanHook = ReportClean; }
}

static void ReportSend(const char *kind, const char *note) {
    char exe[ADELINE_MAX_PATH], dir[ADELINE_MAX_PATH], path[ADELINE_MAX_PATH];
    GetResPath(exe, ADELINE_MAX_PATH, RG_UPDATER);
    if (!RaceUpdate_Exists(exe)) { Log_Info("[racegame] no updater: no bug report"); return; }
    GetResPath(path, ADELINE_MAX_PATH, "Update\\report_note.txt");
    if (FILE *f = fopen(path, "w")) { fprintf(f, "%s\n%s\n", kind, note); fclose(f); }
    GetResPath(dir, ADELINE_MAX_PATH, "RACEGAME.TXT");
    char *cut = dir + strlen(dir);
    while (cut > dir && cut[-1] != '\\' && cut[-1] != '/') cut--;
    *cut = 0;
    if (!dir[0]) snprintf(dir, sizeof(dir), ".");
    if (RaceUpdate_Tool(exe, "--send-report", dir)) Log_Info("[racegame] a report sent off: %s", kind);
}

static void ReportAfterCrash(void) {
    if (!s_lastRunCrashed) return;
    s_lastRunCrashed = 0;
    if (s_reports == 2) return;
    if (s_reports == 0) {
        const int yes = AskPage("The game stopped unexpectedly last time", "Send a report now, and whenever this happens? It goes on our public GitHub page with the game's log, names and folders removed.", "Enter: yes    Esc: no");
        s_reports = yes ? 1 : 2;
        WriteSettings();
        if (!yes) return;
    }
    ReportSend("crash", "");
}

// Report bug, the main menu's (the user, 2026-11-02: "write a short description of the issue, and submit ... logged on github together with their relevant log files"): the player's
// words with the game's logs, as BugReport.cs sends them. The page says it is public before anything is sent. Request feature the same, no logs ("feature request features ...
// submitted to github in the same way").
#define RG_REPORT_WORDS 120
static void ReportBugPage(int feature) {
    char note[RG_REPORT_WORDS] = "";
    if (feature) {
        if (!TypePage("Request feature", "What would you like?", note, sizeof(note), 0, 0)) return;
        ReportSend("feature", note);
        SayPage("Request feature", "Thanks: your idea is on its way");
        return;
    }
    if (!TypePage("Report bug", "What went wrong?", note, sizeof(note), 0, 0)) return;
    ReportSend("manual", note);
    SayPage("Report bug", "Thanks: your report is on its way, with the game's logs. Names, folders and addresses are taken out first.");
}

// Feedback, the main menu's (the user, 2026-11-02: "put this under a 'Feedback' menu, then have the options on a second menu")
// ---- players and achievements (the user, 2026-11-11/12/13) -------------------------------------------------------------------------
// A player is a folder of User\Players: its saves, best times, ghosts, settings, unlocks, achievements, story and log all in it, and the
// game's configuration copied there as it was made. The folder the game starts in (User\LBA2) is the install's own, no player's: its
// configuration seeds a new player's, the shared tracks are in it, the updater and the bug reports read their settings there (updates=,
// reports=: kept there too as they change), and its log runs alongside the player's. A player chosen, the game carries on in their folder
// without starting again (Directories_SwitchUserDir, ReloadConfigFile); any player can be deleted, the one playing too (the game back in
// the install's folder first); a player's date of birth is asked as they are made (and once of a player from before), and Stella Entities'
// way in stays shut to one under 18 (RaceGame_PlayerAdult: the race file's adult_var=).
#define RG_PLAYERS_MAX 4
#define RG_ADULT_AGE 18
static char s_plName[RG_PLAYERS_MAX][48], s_plDir[RG_PLAYERS_MAX][ADELINE_MAX_PATH], s_plBorn[RG_PLAYERS_MAX][12];
static int s_nbPlayers = 0, s_plNow = -1, s_plAsked = 0;
static char s_plRoot[ADELINE_MAX_PATH], s_plMine[ADELINE_MAX_PATH], s_plNowName[48] = "", s_plShared[ADELINE_MAX_PATH];
static char s_plNowBorn[12] = "";
static LogSink *s_plLog = NULL;
static int s_achRead = 0;                   // (the achievements read from the player's folder: ReadAch)
static int s_scrapRead = 0;                 // (... and the postcards in their scrapbook: ReadScrap)

static void Slashes(char *s) { for (; *s; s++) if (*s == '\\') *s = '/'; }
static void TrimSep(char *s) { size_t n = strlen(s); while (n > 1 && (s[n - 1] == '/' || s[n - 1] == '\\')) s[--n] = 0; }
static int IsDir(const char *path) { SDL_PathInfo info; return SDL_GetPathInfo(path, &info) && info.type == SDL_PATHTYPE_DIRECTORY; }
static int IsFile(const char *path) { SDL_PathInfo info; return SDL_GetPathInfo(path, &info) && info.type == SDL_PATHTYPE_FILE; }

// The install's folder (the one the game started in -- or, started on a player's folder, the LBA2 beside User\Players) and User\Players
static void PlayerRoots(void) {
    if (s_plShared[0]) return;
    char shared[ADELINE_MAX_PATH], parent[ADELINE_MAX_PATH];
    snprintf(shared, sizeof(shared), "%s", Directories_GetSharedUserDir());
    Slashes(shared);
    TrimSep(shared);
    snprintf(parent, sizeof(parent), "%s", shared);
    if (char *slash = strrchr(parent, '/')) *slash = 0;
    const char *last = strrchr(parent, '/');
    if (last && !strcasecmp(last + 1, "Players")) {
        snprintf(s_plRoot, sizeof(s_plRoot), "%s", parent);
        if (char *slash = strrchr(parent, '/')) *slash = 0;
        snprintf(s_plShared, sizeof(s_plShared), "%s/LBA2", parent);
        SDL_CreateDirectory(s_plShared);
    } else {
        snprintf(s_plShared, sizeof(s_plShared), "%s", shared);
        snprintf(s_plRoot, sizeof(s_plRoot), "%s/Players", parent);
    }
}

// The player's name and date of birth kept in their folder (PLAYER.TXT: the name, then born=YYYY-MM-DD)
static void NameIn(const char *dir, char *name, size_t size, char *born, size_t bornSize, const char *otherwise) {
    char path[ADELINE_MAX_PATH];
    snprintf(path, sizeof(path), "%s/PLAYER.TXT", dir);
    snprintf(name, size, "%s", otherwise);
    if (born && bornSize) born[0] = 0;
    if (FILE *f = fopen(path, "r")) {
        char line[64];
        if (fgets(line, sizeof(line), f)) { Trim(line); if (line[0]) snprintf(name, size, "%s", line); }
        while (fgets(line, sizeof(line), f)) { Trim(line); if (!strncmp(line, "born=", 5) && born && bornSize) snprintf(born, bornSize, "%s", line + 5); }
        fclose(f);
    }
}
static void WriteCard(const char *dir, const char *name, const char *born) {
    char path[ADELINE_MAX_PATH];
    snprintf(path, sizeof(path), "%s/PLAYER.TXT", dir);
    if (FILE *f = fopen(path, "w")) { fprintf(f, "%s\n", name); if (born && born[0]) fprintf(f, "born=%s\n", born); fclose(f); }
}

static SDL_EnumerationResult SDLCALL PlayerFolder(void *, const char *dirname, const char *fname) {
    if (s_nbPlayers >= RG_PLAYERS_MAX || fname[0] == '.') return SDL_ENUM_CONTINUE;
    char dir[ADELINE_MAX_PATH];
    snprintf(dir, sizeof(dir), "%s/%s", s_plRoot, fname);
    TrimSep(dir);
    if (!IsDir(dir)) return SDL_ENUM_CONTINUE;
    NameIn(dir, s_plName[s_nbPlayers], sizeof(s_plName[0]), s_plBorn[s_nbPlayers], sizeof(s_plBorn[0]), fname);
    snprintf(s_plDir[s_nbPlayers], sizeof(s_plDir[0]), "%s", dir);
    s_nbPlayers++;
    return SDL_ENUM_CONTINUE;
}

// The players there are (User\Players), and which is playing (-1: none -- the game in the install's folder)
static void ListPlayers(void) {
    PlayerRoots();
    char me[ADELINE_MAX_PATH];
    GetCfgPath(me, ADELINE_MAX_PATH, "");
    Slashes(me);
    TrimSep(me);
    snprintf(s_plMine, sizeof(s_plMine), "%s", me);
    s_nbPlayers = 0;
    SDL_EnumerateDirectory(s_plRoot, PlayerFolder, NULL);
    s_plNow = -1;
    for (int i = 0; i < s_nbPlayers; i++) if (!strcasecmp(s_plDir[i], s_plMine)) s_plNow = i;
    snprintf(s_plNowName, sizeof(s_plNowName), "%s", s_plNow >= 0 ? s_plName[s_plNow] : "");
    snprintf(s_plNowBorn, sizeof(s_plNowBorn), "%s", s_plNow >= 0 ? s_plBorn[s_plNow] : "");
}
static const char *PlayerNameAt(int k) { return k >= 0 && k < s_nbPlayers ? s_plName[k] : ""; }
static int PlayerIndexNow(void) { return s_plNow; }
static const char *PlayerNow(void) {
    if (s_plNow < 0 && !s_nbPlayers) ListPlayers();
    return s_plNowName;
}

// A date of birth as typed (year, month, day -- the user, 2026-11-14, "change the date of birth to yyyy/mm/dd ordering": any of / . - or
// spaces between) into YYYY-MM-DD; 0 if it isn't one
static int ParseBorn(const char *typed, char *out, size_t size) {
    int d = 0, m = 0, y = 0;
    char buf[40];
    snprintf(buf, sizeof(buf), "%s", typed);
    for (char *c = buf; *c; c++) if (!isdigit((unsigned char)*c)) *c = ' ';
    if (sscanf(buf, "%d %d %d", &y, &m, &d) != 3) return 0;
    time_t now = time(NULL);
    struct tm *t = localtime(&now);
    const int thisYear = t ? t->tm_year + 1900 : 2026;
    if (y < 1900 || y > thisYear || m < 1 || m > 12 || d < 1 || d > 31) return 0;
    snprintf(out, size, "%04d-%02d-%02d", y, m, d);
    return 1;
}
// How old someone born then is today (-1: not known)
static int AgeOf(const char *born) {
    int y, m, d;
    if (!born || sscanf(born, "%d-%d-%d", &y, &m, &d) != 3) return -1;
    time_t now = time(NULL);
    struct tm *t = localtime(&now);
    if (!t) return -1;
    int age = t->tm_year + 1900 - y;
    if (t->tm_mon + 1 < m || (t->tm_mon + 1 == m && t->tm_mday < d)) age--;
    return age;
}
// The player playing is 18 or more -- or the game has no players (a test run, the editor's Play): no one to keep out
S32 RaceGame_Replaying(void) { return s_replaying; }
S32 RaceGame_PlayerAdult(void) {
    if (!s_plAsked) return 1;
    return AgeOf(s_plNowBorn) >= RG_ADULT_AGE;
}
// A date of birth asked for: non-zero and `out` filled when one was given
static int AskBorn(const char *who, char *out, size_t size) {
    for (;;) {
        char typed[24] = "";
        char title[80];
        snprintf(title, sizeof(title), T("%s's date of birth"), who);
        if (!TypePage(title, "Year / month / day, e.g. 1997/06/21, then Enter", typed, sizeof(typed), 0, 0)) return 0;
        if (ParseBorn(typed, out, size)) return 1;
        SayPage("Date of birth", "That isn't a date: type the year, the month and the day, e.g. 1997/06/21.");
    }
}

// The per-player settings back as they are before any player's are read, and the files read again for the player now
static void ForgetPlayer(void) {
    s_setRead = 0; s_timesRead = 0; s_achRead = 0; s_scrapRead = 0;
    s_controlsSeen = 0; s_powerupsSeen = 0; s_qualified = 0; s_skipQualifying = 0;
    s_level = 1; s_storyLevel = 1; s_minimap = 1; s_camera = 2; s_raceSky = 0; s_ghost = 0; s_trialLaps = 3;
    s_ghostOther[0] = 0; s_gridCarName[0] = 0; s_setOther[0] = 0; s_nbUnlocked = 0;
    memset(s_beaten, 0, sizeof(s_beaten));
    memset(s_nbTimes, 0, sizeof(s_nbTimes));
    s_other[0] = 0;
}

// The game on in another folder -- a player's, or the install's (NULL) -- from now on: this one's configuration kept, theirs read, their
// log beside the install's
static void SwitchTo(const char *dir) {
    PlayerRoots();
    WriteConfigFile();
    const char *to = dir ? dir : s_plShared;
    Directories_SwitchUserDir(to);
    // (their resolution or renderer made the picture again: the menu's backdrop with it, as after a fit to the window)
    if (ReloadConfigFile(s_plShared)) Menu_RepaintAfterWindowFit();
    ForgetPlayer();
    if (s_plLog) { Log_DestroySink(s_plLog); s_plLog = NULL; }
    if (dir) {
        char log[ADELINE_MAX_PATH], prev[ADELINE_MAX_PATH];
        snprintf(log, sizeof(log), "%s/adeline.log", dir);
        snprintf(prev, sizeof(prev), "%s/adeline.prev.log", dir);
        SDL_RemovePath(prev);
        SDL_RenamePath(log, prev);
        s_plLog = Log_MakeFileSink(log, LOG_DEBUG);
        if (s_plLog) Log_AddSink(s_plLog);
    }
    ListPlayers();
    Log_Info("[racegame] playing: %s (%s)", s_plNow >= 0 ? s_plNowName : "no one", to);
}

// The install's own settings (updates=, update_check=, update_checked=, reports=) kept in its folder, where the updater and the bug
// reports read them, whichever player changed them
static int SharedKey(const char *line) {
    return !strncmp(line, "updates=", 8) || !strncmp(line, "update_check=", 13) || !strncmp(line, "update_checked=", 15) || !strncmp(line, "reports=", 8);
}
static void WriteSharedSettings(void) {
    PlayerRoots();
    char path[ADELINE_MAX_PATH], keep[RG_OTHER_SIZE] = "";
    snprintf(path, sizeof(path), "%s/RACEGAME_SETTINGS.TXT", s_plShared);
    char mine[ADELINE_MAX_PATH];
    SettingsPath(mine);
    Slashes(mine);
    if (!strcasecmp(mine, path)) return;
    if (FILE *in = fopen(path, "r")) {
        char line[512];
        while (fgets(line, sizeof(line), in)) if (!SharedKey(line) && strlen(keep) + strlen(line) + 1 < sizeof(keep)) strcat(keep, line);
        fclose(in);
    }
    if (FILE *f = fopen(path, "w")) {
        fputs(keep, f);
        fprintf(f, "updates=%s\nupdate_check=%s\nupdate_checked=%lld\nreports=%s\n", s_updateKey[s_updates >= 0 && s_updates <= 2 ? s_updates : 0],
                s_checkKey[s_updateCheck], s_updateChecked, s_reportKey[s_reports]);
        fclose(f);
    }
}
// ... and read from there over the player's
static void ReadSharedSettings(void) {
    PlayerRoots();
    char path[ADELINE_MAX_PATH];
    snprintf(path, sizeof(path), "%s/RACEGAME_SETTINGS.TXT", s_plShared);
    FILE *f = fopen(path, "r");
    if (!f) return;
    char line[512];
    while (fgets(line, sizeof(line), f)) {
        Trim(line);
        char *eq = strchr(line, '=');
        if (!eq) continue;
        *eq = 0;
        if (!strcmp(line, "updates")) { for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_updateKey[k])) s_updates = k; }
        else if (!strcmp(line, "update_check")) { for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_checkKey[k])) s_updateCheck = k; }
        else if (!strcmp(line, "update_checked")) s_updateChecked = strtoll(eq + 1, NULL, 10);
        else if (!strcmp(line, "reports")) { for (int k = 0; k < 3; k++) if (!strcmp(eq + 1, s_reportKey[k])) s_reports = k; }
    }
    fclose(f);
}

// A file or folder copied (a folder with everything in it)
static int CopyFile(const char *from, const char *to) {
    FILE *in = fopen(from, "rb");
    if (!in) return 0;
    FILE *out = fopen(to, "wb");
    if (!out) { fclose(in); return 0; }
    char buf[8192];
    size_t n;
    while ((n = fread(buf, 1, sizeof(buf), in)) > 0) fwrite(buf, 1, n, out);
    fclose(out);
    fclose(in);
    return 1;
}

// A new player: a folder of their own, the install's configuration copied in, their name and date of birth
static int MakePlayer(const char *name, const char *born) {
    PlayerRoots();
    char dir[ADELINE_MAX_PATH], cfgFrom[ADELINE_MAX_PATH], cfgTo[ADELINE_MAX_PATH];
    snprintf(dir, sizeof(dir), "%s/%s", s_plRoot, name);
    SDL_CreateDirectory(s_plRoot);
    SDL_CreateDirectory(dir);
    snprintf(cfgFrom, sizeof(cfgFrom), "%s/lba2.cfg", s_plShared);
    snprintf(cfgTo, sizeof(cfgTo), "%s/lba2.cfg", dir);
    if (!IsFile(cfgTo)) CopyFile(cfgFrom, cfgTo);
    WriteCard(dir, name, born);
    Log_Info("[racegame] a new player: %s (%s)", name, dir);
    return IsDir(dir);
}

// A player's folder and everything in it, gone (Delete on the player menu, once asked)
static SDL_EnumerationResult SDLCALL RemoveIn(void *, const char *dirname, const char *fname) {
    char path[ADELINE_MAX_PATH];
    snprintf(path, sizeof(path), "%s/%s", dirname, fname);
    TrimSep(path);
    if (IsDir(path)) SDL_EnumerateDirectory(path, RemoveIn, NULL);
    SDL_RemovePath(path);
    return SDL_ENUM_CONTINUE;
}
static int RemoveFolder(const char *dir) {
    SDL_EnumerateDirectory(dir, RemoveIn, NULL);
    return SDL_RemovePath(dir);
}

// The install's folder, from before players were folders of their own (the user, 2026-11-13: "We should allow all users to be deleted
// without the install being affected ... Everything else is a save file configuration"): what was played there -- saves, best laps, ghosts,
// the story, achievements, settings -- moved into a player of User\Players, named as it was (PLAYER.TXT), or as the player says when asked
// (the name Share my ghosts has, if any, offered); its configuration and settings copied (the install keeps its own), its logs and the shared
// tracks left. Once only (PLAYERS_MOVED.TXT in it after the first look, whether there was anything to move or not): the game, started there
// before a player is chosen, makes files of its own in it (an empty save folder, the best times' file) that are nobody's.
static const char *const s_sharedStays[] = {"lba2.cfg", "RACEGAME_SETTINGS.TXT", "adeline.log", "adeline.prev.log", "Tracks", "crash.txt", "PLAYERS_MOVED.TXT", "REMOTE_CONTROL.TXT"};
static const char *const s_playerMarks[] = {"PLAYER.TXT", "BESTTIMES.TXT", "STORY_NOW.TXT", "ACHIEVEMENTS.TXT", "SCRAPBOOK.TXT", "GHOSTS", "save", "RACE_NOW.TXT"};
static int s_moveFailed = 0;
static char s_moveTo[ADELINE_MAX_PATH];
static SDL_EnumerationResult SDLCALL MoveOut(void *, const char *dirname, const char *fname) {
    for (size_t k = 0; k < sizeof(s_sharedStays) / sizeof(s_sharedStays[0]); k++) if (!strcasecmp(fname, s_sharedStays[k])) return SDL_ENUM_CONTINUE;
    char from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
    snprintf(from, sizeof(from), "%s/%s", dirname, fname);
    TrimSep(from);
    snprintf(to, sizeof(to), "%s/%s", s_moveTo, fname);
    if (!SDL_RenamePath(from, to)) { s_moveFailed++; Log_Warn("[racegame] %s not moved to %s: %s", from, to, SDL_GetError()); }
    return SDL_ENUM_CONTINUE;
}
static void MoveFirstPlayer(void) {
    static int done = 0;
    if (done) return;
    done = 1;
    PlayerRoots();
    char mark[ADELINE_MAX_PATH];
    snprintf(mark, sizeof(mark), "%s/PLAYERS_MOVED.TXT", s_plShared);
    if (IsFile(mark)) return;
    if (FILE *f = fopen(mark, "w")) { fprintf(f, "# the players' own files are in User\\Players (RACEGAME.CPP MoveFirstPlayer)\n"); fclose(f); }
    int played = 0;
    for (size_t k = 0; k < sizeof(s_playerMarks) / sizeof(s_playerMarks[0]); k++) {
        char path[ADELINE_MAX_PATH];
        snprintf(path, sizeof(path), "%s/%s", s_plShared, s_playerMarks[k]);
        if (IsFile(path) || IsDir(path)) played = 1;
    }
    if (!played) return;
    char name[48], born[12];
    NameIn(s_plShared, name, sizeof(name), born, sizeof(born), "");
    char card[ADELINE_MAX_PATH];
    snprintf(card, sizeof(card), "%s/PLAYER.TXT", s_plShared);
    if (!IsFile(card)) {
        char typed[40] = "";
        GhostOwnerName(typed, sizeof(typed));
        SayPage("Who is playing?", "LBRA now keeps a player for each person who plays. Everything played here so far -- your ghost times, best laps, story and achievements -- will be kept under your name.");
        if (!TypePage("Your name", "Type your name, then Enter", typed, sizeof(typed), 0, 0)) typed[0] = 0;
        snprintf(name, sizeof(name), "%s", typed);
    }
    char clean[40];
    int k = 0;
    for (const char *c = name; *c && k < 30; c++) if (isalnum((unsigned char)*c) || *c == ' ' || *c == '-' || *c == '_') clean[k++] = *c;
    clean[k] = 0;
    Trim(clean);
    if (!clean[0]) snprintf(clean, sizeof(clean), T("Player 1"));
    // (a player of that name already there: the next free "<name> 2", "<name> 3")
    snprintf(s_moveTo, sizeof(s_moveTo), "%s/%s", s_plRoot, clean);
    for (int n = 2; IsDir(s_moveTo) && n < 10; n++) snprintf(s_moveTo, sizeof(s_moveTo), "%s/%s %d", s_plRoot, clean, n);
    SDL_CreateDirectory(s_plRoot);
    SDL_CreateDirectory(s_moveTo);
    s_moveFailed = 0;
    SDL_EnumerateDirectory(s_plShared, MoveOut, NULL);
    for (int c = 0; c < 2; c++) {
        const char *file = c ? "RACEGAME_SETTINGS.TXT" : "lba2.cfg";
        char from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
        snprintf(from, sizeof(from), "%s/%s", s_plShared, file);
        snprintf(to, sizeof(to), "%s/%s", s_moveTo, file);
        if (IsFile(from) && !IsFile(to)) CopyFile(from, to);
    }
    const char *slash = strrchr(s_moveTo, '/');
    WriteCard(s_moveTo, slash ? slash + 1 : clean, born);
    Log_Info("[racegame] the install's folder's player moved to %s (%d not moved)", s_moveTo, s_moveFailed);
    AsciiMode = FALSE;
    Page(NULL, 0);
}

// The player menu, the first the game shows (the user, 2026-11-12: "Our first menu needs to be a Player menu ... We should be able to quit
// the currently loaded players game, and go back to the player menu, with a further quit option from this menu to actually exit the game";
// and before: "They may either select an existing user, or create a new user. They should also be able to delete a user account by pressing
// delete, which we should confirm deletion"): the players, New player, Quit the game. Enter (or a click) on a player: on to the main menu
// as them (the game carries on in their folder); Delete on a player: asked, then their folder gone -- the one playing too; Quit the game (or
// Esc): asked, then the game ends.
// Returns 0: on, as the player chosen; 3: quit the game.
#define RG_PL_LINE 44
static int PlayersPage(void) {
    int at = -1;
    MoveFirstPlayer();
    for (;;) {
        ListPlayers();
        const int shown = s_nbPlayers > RG_PLAYERS_MAX ? RG_PLAYERS_MAX : s_nbPlayers;
        const int canNew = s_nbPlayers < RG_PLAYERS_MAX;
        const int n = shown + canNew + 1;
        if (at < 0) at = s_plNow >= 0 && s_plNow < shown ? s_plNow : 0;
        if (at >= n) at = n - 1;
        S32 padDir;
        PageLoopStart(&padDir);
        S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
        int chosen = -2, del = 0;
        while (chosen == -2) {
            ManageTime();
            MyGetInput();
            if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
            const S32 top = RG_PAGE_TOP + oy + 70, keysY = RG_PAGE_BOTTOM + oy - 32;
            S32 dx, dy;
            if (Nav(&padDir, &dx, &dy) && dy) at = (at + dy + n) % n;
            S32 mx, my;
            const int click = Clicked(&mx, &my);
            S32 hx, hy;
            if (Hovered(&hx, &hy) && hy >= top - 8 && hx >= cx - RG_PAGE_HALF && hx <= cx + RG_PAGE_HALF) {
                const int row = (int)((hy - (top - 8)) / RG_PL_LINE);
                if (row < n) at = row;
            }
            if (click == 1 && my >= top - 8 && mx >= cx - RG_PAGE_HALF && mx <= cx + RG_PAGE_HALF) {
                const int row = (int)((my - (top - 8)) / RG_PL_LINE);
                if (row < n) { at = row; chosen = row; }
            } else if (click == 2) chosen = n - 1;
            PageFrame("Who is playing?");
            for (int r = 0; r < n; r++) {
                char line[96];
                if (r < shown) snprintf(line, sizeof(line), r == s_plNow ? T("%s  (playing)") : "%s", s_plName[r]);
                else if (r == shown && canNew) snprintf(line, sizeof(line), "New player...");
                else snprintf(line, sizeof(line), "Quit the game");
                Text(cx, top + r * RG_PL_LINE, line, r == at ? RG_ORANGE : LBAWHITE);
            }
            Text(cx, keysY, at < shown ? "Enter: play   Del: delete   Esc: quit" : "Enter: choose   Esc: quit", RG_GREY);
            Present();
            if (chosen != -2) break;
            if (MyKey == K_SUPPR && at < shown) { WaitNoInput(); del = 1; chosen = at; }
            else if (Confirmed()) { WaitNoInput(); chosen = at; }
            else if (Escaped()) { WaitNoInput(); chosen = n - 1; }
        }
        AsciiMode = FALSE;
        Page(NULL, 0);
        if (del) {
            char line[200];
            snprintf(line, sizeof(line), T("Delete %s? Their saves, ghosts, best laps and achievements go with them, for good."), s_plName[chosen]);
            if (AskPage("Delete a player", line, "Enter: delete    Esc: keep")) {
                char name[48], dir[ADELINE_MAX_PATH];
                snprintf(name, sizeof(name), "%s", s_plName[chosen]);
                snprintf(dir, sizeof(dir), "%s", s_plDir[chosen]);
                // (the one playing: the game back in the install's folder first, their log and configuration let go)
                if (chosen == s_plNow) SwitchTo(NULL);
                if (RemoveFolder(dir)) Log_Info("[racegame] player deleted: %s (%s)", name, dir);
                else { Log_Info("[racegame] player not deleted: %s (%s): %s", name, dir, SDL_GetError()); SayPage("Delete a player", "That player's folder could not be deleted."); }
                at = -1;
            }
            continue;
        }
        if (chosen == n - 1) { if (QuitPage()) return 3; continue; }
        char dir[ADELINE_MAX_PATH] = "", name[48] = "", born[12] = "";
        if (chosen < shown) {
            snprintf(dir, sizeof(dir), "%s", s_plDir[chosen]);
            snprintf(name, sizeof(name), "%s", s_plName[chosen]);
            snprintf(born, sizeof(born), "%s", s_plBorn[chosen]);
            // (a player from before dates of birth: asked once)
            if (!born[0]) {
                if (!AskBorn(name, born, sizeof(born))) continue;
                WriteCard(dir, name, born);
            }
        } else {
            char typed[40] = "";
            if (!TypePage("New player", "Your name", typed, sizeof(typed), 0, 0)) continue;
            char clean[40];
            int k = 0;
            for (const char *c = typed; *c && k < 30; c++) if (isalnum((unsigned char)*c) || *c == ' ' || *c == '-' || *c == '_') clean[k++] = *c;
            clean[k] = 0;
            Trim(clean);
            if (!clean[0]) continue;
            // (a name taken: that player)
            int found = -1;
            for (int i = 0; i < s_nbPlayers; i++) if (!strcasecmp(s_plName[i], clean)) found = i;
            if (found >= 0) { snprintf(dir, sizeof(dir), "%s", s_plDir[found]); snprintf(born, sizeof(born), "%s", s_plBorn[found]); }
            else {
                if (!AskBorn(clean, born, sizeof(born))) continue;
                if (MakePlayer(clean, born)) snprintf(dir, sizeof(dir), "%s/%s", s_plRoot, clean);
            }
            if (found >= 0 && !born[0]) { if (!AskBorn(clean, born, sizeof(born))) continue; WriteCard(dir, clean, born); }
        }
        if (!dir[0]) continue;
        if (strcasecmp(dir, s_plMine)) SwitchTo(dir);
        else ListPlayers();
        Page(NULL, 0);
        return 0;
    }
}

// ---- achievements -------------------------------------------------------------------------------------------------------------------
// Hidden until discovered: each has its island's heading; one not earned yet is shown with its words unreadable, a hint at where to look.
// Earned by the race file's achieve= lines (RACEMOD.CPP: a game variable at a value, or a scene entered), kept in ACHIEVEMENTS.TXT in the player's folder.
// (an achievement in two halves, each earned on its own -- Lead, Part, PartTitle: kept as each half's id, readable each as it is earned, the
// whole earned with both -- the darts', the user, 2026-11-16: "Let's add a two part achievement to darts. Let's have half of it unlocked if
// the player wins a game of darts in 9 darts (the minimum possible), let's have the other half of the achievement for the user checking out
// on 170": RACEMOD.CPP DartLand)
typedef struct { const char *Id, *Group, *Title, *Lead; const char *Part[2], *PartTitle[2]; } T_RG_ACH;
// (in the order the story meets them -- the user, 2026-11-16: "Let's order the achievements by the order which we'd encounter them in the
// game. Polar: Dinofly, Citadel: Darts, Citadel: Wizard Cow, Citadel: Spanked, Moon: Stella En-Titties, Otringal: Bowling" -- then the
// palace's dungeon, and the postcards, found anywhere)
static const T_RG_ACH s_ach[] = {
    {"dinofly", "Polar", "Reunited with old friend"},
    {"darts", "Citadel", "Deadly Darts"},   // (a game won in nine darts, its last visit the 170 checkout: RACEMOD.CPP DartAchieve)
    {"telescope", "Citadel", "Wizard cow love okay"},
    {"spanked", "Citadel", "Got spanked by Zoe"},
    {"sanctum", "Desert", "Fast, and Back"}, // (the Temple of Bú's Sanctum opened by its three sun plates: LBA Assembler RaceTrackStory.BuTemple)
    // (Dottie's pit-stop flask found at the end of her pace notes, in her old camp under the islet across from the Hacienda -- LBA Assembler
    // RaceTrackStory.CoffeeHunt, achieve=beans; the user's plan of 2026-12-20, "Full of Beans")
    {"beans", "Desert", "Full of Beans"},
    {"stella", "Moon", "Stella EnTitties"},
    {"bowling", "Otringal", "Bowling Baby!"},   // (the hidden bowling alley found: a title the page has room for)
    // (Popcorn, the game LBA2 hid on the terminal in Otringal's control tower, played there: POPTERM.CPP calls RaceMod_Achieve; the
    // user, 2026-12-18, 'Let's add an achievement "Found the original Popcorn"')
    {"popcorn", "Otringal", "Found the original Popcorn"},
    {"dungeon", "Palace", "Found the palace dungeon"},
    // (the Wannies' mine skate park, open to ride once Twinsen owns the Hoverboard -- LBA Assembler RaceTrackStory achieve=skatepark; the user,
    // 2026-11-30, "Add it to the achievements menu")
    // (the cloud over the Elevator Platform where God sits, up its lift -- LBA Assembler Heaven.HeavenIsland, scene 406; RaceTrackStory
    // achieve=heaven)
    {"heaven", "Elevator", "Above the clouds"},
    {"skatepark", "Wannies", "Skate park"},
    // (Island CX's secret arcade, its hall (scene 401, LBA Assembler's ArcadeRoom) entered -- RaceTrackStory achieve=arcade; the user,
    // 2026-12-04, "add the arcade location to the achievements so it can be triggered to be viewed in game")
    {"arcade", "Island CX", "Secret arcade"},   // (a title the page has room for: a longer one ran into its scrollbar)
    // (Celebration Island's secret ballroom under the Dark Monk's temple, its hall entered -- LBA Assembler Ballroom.BallroomRoom,
    // RaceTrackStory achieve=ballroom)
    {"ballroom", "Celebration", "Secret ballroom"},
    // (the Mosquibees' flight school on Beacon Head, passed -- LBA Assembler Terrain/Beacon, RACEGLIDE.CPP; RaceTrackStory achieve=beacon:
    // its quest's variable at Graduated)
    {"beacon", "Mosquibees", "Flight school graduate"},
    {"postcards", "Anywhere", "Found every postcard"},
};
#define RG_ACH_N ((int)(sizeof(s_ach) / sizeof(s_ach[0])))
static U8 s_achGot[RG_ACH_N];
static U8 s_achPart[RG_ACH_N][2];
// (s_achRead: with the players, which forget it)
static void AchPath(char *out) { GetCfgPath(out, ADELINE_MAX_PATH, "ACHIEVEMENTS.TXT"); }
static void ReadAch(void) {
    if (s_achRead) return;
    s_achRead = 1;
    memset(s_achGot, 0, sizeof(s_achGot));
    memset(s_achPart, 0, sizeof(s_achPart));
    char path[ADELINE_MAX_PATH], line[128];
    AchPath(path);
    if (FILE *f = fopen(path, "r")) {
        while (fgets(line, sizeof(line), f)) {
            Trim(line);
            for (int i = 0; i < RG_ACH_N; i++) {
                if (!strcmp(line, s_ach[i].Id)) s_achGot[i] = 1;
                for (int p = 0; p < 2; p++) if (s_ach[i].Part[p] && !strcmp(line, s_ach[i].Part[p])) s_achPart[i][p] = 1;
            }
        }
        fclose(f);
    }
    for (int i = 0; i < RG_ACH_N; i++) if (s_ach[i].Part[0] && s_achPart[i][0] && s_achPart[i][1]) s_achGot[i] = 1;
}
static int AchievementsEarned(void) { ReadAch(); int n = 0; for (int i = 0; i < RG_ACH_N; i++) n += s_achGot[i]; return n; }
static int AchievementsAll(void) { return RG_ACH_N; }
S32 RaceGame_Achieved(const char *id) {
    ReadAch();
    for (int i = 0; i < RG_ACH_N; i++) {
        if (!strcmp(id, s_ach[i].Id)) return s_achGot[i];
        for (int p = 0; p < 2; p++) if (s_ach[i].Part[p] && !strcmp(id, s_ach[i].Part[p])) return s_achPart[i][p];
    }
    return 0;
}
S32 RaceGame_Achieve(const char *id, char *title, S32 size) {
    if (!id) return 0;
    ReadAch();
    for (int i = 0; i < RG_ACH_N; i++) {
        // (a half: kept as its own id; the banner its half, or the whole once both are in)
        for (int p = 0; p < 2; p++) {
            if (!s_ach[i].Part[p] || strcmp(id, s_ach[i].Part[p]) || s_achPart[i][p]) continue;
            s_achPart[i][p] = 1;
            char path[ADELINE_MAX_PATH];
            AchPath(path);
            if (FILE *f = fopen(path, "a")) { fprintf(f, "%s\n", id); fclose(f); }
            if (s_achPart[i][0] && s_achPart[i][1]) s_achGot[i] = 1;
            if (title && size > 0) {
                if (s_achGot[i]) snprintf(title, (size_t)size, "%s", s_ach[i].Title);
                else snprintf(title, (size_t)size, "%s, half of it: %s", s_ach[i].Lead, s_ach[i].PartTitle[p]);  // (English to the toast, which draws in the font's code page: RACEMOD.CPP looks a whole line up)
            }
            Log_Info("[racegame] achievement earned: %s, half of %s (%s)%s", id, s_ach[i].Id, s_ach[i].PartTitle[p], s_achGot[i] ? " -- both halves now" : "");
            return 1;
        }
        if (strcmp(id, s_ach[i].Id) || s_achGot[i]) continue;
        s_achGot[i] = 1;
        char path[ADELINE_MAX_PATH];
        AchPath(path);
        if (FILE *f = fopen(path, "a")) { fprintf(f, "%s\n", id); fclose(f); }
        if (title && size > 0) snprintf(title, (size_t)size, "%s", s_ach[i].Title);
        Log_Info("[racegame] achievement earned: %s (%s)", id, s_ach[i].Title);
        return 1;
    }
    return 0;
}

// ---- re-watching and re-exploring (the user, 2026-11-12: "allow a player to either rewatch an Easter egg such as the spanking scene or the wizard
// with the cow, or for special areas such as bowling or the strip club to re-explore them once these things have been unlocked in-game") ----
// An earned achievement with a replay is a row to choose: the story's set started afresh at the egg's scene, its variables as they stood (the race
// file's replay_set=, replay_gold=, applied as the scene loads) -- or, for the bowling alley, a game of bowling as one of its four bowlers.
// (Ms: a clip, back to the menu that long after its scene loads -- the Wizard and the cow seen through the telescope. End: over as game
// variable End[0] comes to End[1] (End[0] 0: none), faded out to the menu -- the race file's replay_end=)
// End[2]: that many ms after it (0: at once). At: where Twinsen stands as it loads (x, y, z, beta; 0 0 0: the scene's start) -- replay_at=
typedef struct { const char *Id; int Scene, Gold, NVars, Vars[4][2]; int Ms; int End[3]; int At[4]; } T_RG_REPLAY;
#define RG_DART_SHOW_VAR 262   // (the darts replay's game variable: RACEMOD.CPP dart_show=)
static const T_RG_REPLAY s_replays[] = {
    // (the spanking, short and to the point -- the user, 2026-11-14: "start with Twinsen on the elevator going down, and fade out again back
    // to the menu after Zoe tells Twinsen to go straight to bed without them coming back up the elevator again": the secret chamber (400,
    // RaceTrackStory.SecretChamber), Twinsen brought in on its lift as it comes down -- the scene's own start, the lift's top -- Chapter 1,
    // Tired, Drunk 1; over as Drunk comes to 2, Scolded, set as her "straight to bed" is said)
    {"spanked", 400, 0, 3, {{253, 1}, {200, 1}, {96, 1}}, 0, {96, 2}},
    // (the Wizard and the cow: the telescope's view itself, a clip -- the cow's field with the telescope's look on (ScopeVar 227 1), the Wizard
    // hopping behind her, and back to the menu: the user, 2026-11-12, "it just needs to be 5 seconds of Twinsen watching the wizard with the
    // cow performing the forward hop motion")
    // (in chapter 1, the storm night the story shows it in: chapter 2 was set after the island had loaded in the storm, and the scene loaded
    // again -- resumed from the menu -- came up in fine weather, CITABAU, a blue sky for the black: the user, 2026-11-14, "Pressing escape,
    // then resuming ... changed the sky colour from black to blue ... go with the night version with black sky")
    {"telescope", 47, 0, 4, {{253, 1}, {56, 5}, {51, 4}, {227, 1}}, 5000},
    {"stella", 390, 0, 1, {{253, 4}}},                             // Stella Entities
    {"bowling", 393, 0, 1, {{253, 5}}},                            // the bowling alley
    // (the Dino-Fly on the dream's Polar Island, on its jetty -- the user, 2026-11-14: "spawn Twinsen next to dinofly, with dinofly already
    // posing the question "Where do you want to go?" Then after Twinsen answers fade back to the menu a couple of seconds later": Twinsen
    // in front of him, facing him (the Dino-Fly at (3456, 1024, 8832), facing 1204); the replay's own variable, 257 (RaceTrackStory.ReplayVar -- 250 until 2026-11-16, the weather egg's too), has him ask at once
    // (Polar/PolarDinofly.cs); over two seconds after his TalkedVar, 194, comes to 1 as the answer is given)
    {"dinofly", 254, 0, 2, {{253, 0}, {257, 1}}, 0, {194, 1, 2000}, {4322, 1024, 8587, 3252}},
    {"dungeon", 159, 0, 1, {{253, 13}}},                           // the Emperor's palace, the room whose fireplace is the way down
    {"postcards", 95, 0, 3, {{253, 14}, {196, 13}, {197, 14}}},    // Celebration Island, every postcard found: the reward told
    // (Deadly Darts: the nine-darter thrown alone at the Tavern's board, scene 3 -- not the Tralu's bar's -- RACEMOD.CPP dart_show=, its
    // variable 262 set as his pose ends: over then, faded to the menu; the user, 2026-11-17)
    {"darts", 3, 0, 1, {{253, 2}}, 0, {RG_DART_SHOW_VAR, 1, 300}},
    // (the Wannies' mine skate park: its street side, scene 403 (LBA Assembler's Terrain/SkatePark -- the mine's rooms made one 3D
    // space), Twinsen on the lift landing (its cell (12, 10), the upper tier) facing south into the park (beta 0) -- a scene's start
    // has no heading of its own: at the scene's he faced the rock two metres off and rode into it -- the Hoverboard in his slot (12, 1))
    {"skatepark", 403, 0, 1, {{12, 1}}, 0, {0, 0, 0}, {6144, 5888, 5120, 0}},
    // (Island CX's secret arcade: the scene's own start, Twinsen in the lift's car as it arrives -- its doors open and he walks out into
    // the hall, the cabinets before him)
    {"arcade", 401, 0, 0, {{0, 0}}},
    // (the ballroom: the scene's own start, Twinsen in at its doors from the passage, the orchestra playing and the couples dancing)
    {"ballroom", 405, 0, 0, {{0, 0}}},
    // (the cloud: the scene's own start, Twinsen out of the lift at the golden path's foot, God on his throne at its head -- in the
    // chapter he can first reach it in, the Wannies' (super up from the lift's foot there, after the Elevator Platform's race))
    {"heaven", 406, 0, 1, {{253, 9}}},
    // (Beacon Head's flight school: Twinsen on the launch deck's root facing out along it, the clockwork wings his (the quest at WingsMade,
    // 4) -- Action at its end and off he goes, as often as the player likes; chapter 10, the Mosquibees')
    {"beacon", 408, 0, 2, {{253, 10}, {368, 4}}, 0, {0, 0, 0}, {27200, 4330, 5632, 3072}},
};
static const T_RG_REPLAY *ReplayOf(int k) {
    for (size_t i = 0; i < sizeof(s_replays) / sizeof(s_replays[0]); i++) if (!strcmp(s_replays[i].Id, s_ach[k].Id)) return &s_replays[i];
    return NULL;
}
static int AchRowDisabled(int k) { ReadAch(); return k < 0 || k >= RG_ACH_N || !s_achGot[k] || !ReplayOf(k) || !s_story || !s_storyFile[0]; }
static void AchRowLabel(int k, char *out, size_t size) {
    ReadAch();
    if (k < 0 || k >= RG_ACH_N) { out[0] = 0; return; }
    // (one in halves, one of them earned: the half readable, the other not yet)
    if (s_ach[k].Lead && !s_achGot[k] && (s_achPart[k][0] || s_achPart[k][1])) {
        snprintf(out, size, "%s: %s: %s, %s", T(s_ach[k].Group), T(s_ach[k].Lead), s_achPart[k][0] ? T(s_ach[k].PartTitle[0]) : "#####", s_achPart[k][1] ? T(s_ach[k].PartTitle[1]) : "#####");
        return;
    }
    snprintf(out, size, "%s: %s", T(s_ach[k].Group), s_achGot[k] ? T(s_ach[k].Title) : "##########");
}
static const char *BowlerName(int k) {
    static const char *const names[4] = {"The monkey monster", "The sailor", "The swordsman monkey", "The green gloom"};   // (the user's four, 2026-11-15)
    return k >= 0 && k < 4 ? names[k] : "";
}
// The best bowling score of a bowler, kept (BOWLING.TXT in the player's folder, four numbers): `score` kept if better (-1: only asked)
S32 RaceGame_BowlingBest(S32 bowler, S32 score) {
    if (bowler < 0 || bowler > 3) return 0;
    int best[4] = {0, 0, 0, 0};
    char path[ADELINE_MAX_PATH];
    GetCfgPath(path, ADELINE_MAX_PATH, "BOWLING.TXT");
    if (FILE *f = fopen(path, "r")) { for (int i = 0; i < 4; i++) if (fscanf(f, "%d", &best[i]) != 1) break; fclose(f); }
    if (score > best[bowler]) {
        best[bowler] = score;
        if (FILE *f = fopen(path, "w")) { fprintf(f, "%d %d %d %d\n", best[0], best[1], best[2], best[3]); fclose(f); }
    }
    return best[bowler];
}
// The story's set started afresh at a replay's scene (and, for a game of bowling, the bowler)
static S32 StartReplay(const T_RG_REPLAY *r, int bowler) {
    char path[ADELINE_MAX_PATH];
    if (!StoryResolved(path)) return 0;
    if (FILE *f = fopen(path, "a")) {
        fprintf(f, "# a replay (RACEGAME.CPP): %s\nstart_scene=%d\n", r->Id, r->Scene);
        for (int i = 0; i < r->NVars; i++) fprintf(f, "replay_set=%d %d\n", r->Vars[i][0], r->Vars[i][1]);
        if (r->Gold > 0) fprintf(f, "replay_gold=%d\n", r->Gold);
        if (r->Ms > 0) fprintf(f, "replay_ms=%d\n", r->Ms);
        if (r->End[0] > 0) fprintf(f, "replay_end=%d %d %d\n", r->End[0], r->End[1], r->End[2]);
        if (r->At[0] || r->At[2]) fprintf(f, "replay_at=%d %d %d %d\n", r->At[0], r->At[1], r->At[2], r->At[3]);
        if (!strcmp(r->Id, "darts")) fprintf(f, "dart_show=%d\n", RG_DART_SHOW_VAR);
        if (bowler >= 0) fprintf(f, "bowling_game=%d\n", bowler);
        fclose(f);
    }
    RaceMod_LoadFile(path);
    s_storyOn = 1;
    s_replaying = 1;
    s_raceSp = -1; s_raceOver = 0; s_raceCar = NULL; s_raceWatch[0] = 0; s_raceLevel = -1;
    Log_Info("[racegame] a replay: %s at scene %d%s", r->Id, r->Scene, bowler >= 0 ? " (a game of bowling)" : "");
    Page(NULL, 0);
    return RACEGAME_STORY_NEW;
}
// The bowling alley: a game as one of its four, or a walk round it as Twinsen
static S32 BowlingPage(const T_RG_REPLAY *r) {
    static U16 menu[4 + 2 * 6];
    menu[0] = 1; menu[1] = 6; menu[2] = 290; menu[3] = 0;
    SetRow(menu, 0, RG_ID_BACK);
    for (int i = 0; i < 4; i++) SetRow(menu, 1 + i, (U16)(RG_ID_BOWL_FIRST + i));
    SetRow(menu, 5, RG_ID_BOWL_WALK);
    for (;;) {
        Page("Bowling", 290 - (56 * 6) / 2 - 50);
        const S32 select = Menu(menu);
        if (select == MENU_RELAYOUT) continue;
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select >= RG_ID_BOWL_FIRST && select < RG_ID_BOWL_FIRST + 4) { if (const S32 go = StartReplay(r, select - RG_ID_BOWL_FIRST)) return go; }
        else if (select == RG_ID_BOWL_WALK) { if (const S32 go = StartReplay(r, -1)) return go; }
    }
}
// The achievements by island, one row each: an earned one with a replay can be chosen; one not earned yet has its words unreadable.
// Non-zero: a replay or a game started (the page's value is what the menu returns)
// The achievements' page (the user, 2026-11-12: "add the heading back for the achievements page, along with a scrollbar, and ... the hint at the
// bottom ... we'll need the scrollbar as we'll be adding more achievements"): Track select's kind of page -- a heading, the list in a frame
// scrolling past the rows that fit (up and down, the mouse wheel, a click or a drag on the scrollbar down its right edge), a line of what an
// earned one can do, the keys. Enter, or a click, on an earned one with a replay: watched or explored again.
#define RG_ACH_LINE 34
static int s_achAt = 0, s_achFirst = 0;     // (where Achievements was left: it opens there again)
static S32 AchievementsPage(void) {
    ReadAch();
    int &at = s_achAt, &first = s_achFirst;
    for (;;) {
        S32 padDir;
        PageLoopStart(&padDir);
        S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
        int chosen = -2;
        while (chosen == -2) {
            ManageTime();
            MyGetInput();
            if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
            const S32 top = RG_PAGE_TOP + oy + 50, keysY = RG_PAGE_BOTTOM + oy - 32, hintY = keysY - 52;
            const int n = RG_ACH_N;
            int rows = (int)((hintY - 16 - top) / RG_ACH_LINE);
            if (rows < 1) rows = 1;
            S32 dx, dy;
            if (at >= n) at = n - 1;
            if (Nav(&padDir, &dx, &dy) && dy) at = (at + dy + n) % n;
            at = PageKeys(at, n, rows);
            if (at < first) first = at;
            if (at >= first + rows) first = at - rows + 1;
            const S32 lx0 = cx - RG_PAGE_HALF + 14, lx1 = cx + RG_PAGE_HALF - 14;
            const S32 bx0 = lx1 - 16, bx1 = lx1 - 2, by0 = top - 2, by1 = top + rows * RG_ACH_LINE - 10;
            const int scrolls = n > rows;
            if (scrolls) {
                const S32 wheel = ConsumeMouseWheelY();
                if (wheel) first -= wheel;
                if (FlagMenuMouse && (Click & 1) && (S32)MouseX >= bx0 - 6 && (S32)MouseX <= bx1 + 6 && (S32)MouseY >= by0 && (S32)MouseY <= by1)
                    first = (int)(((S32)MouseY - by0) * (n - rows + 1) / (by1 - by0 + 1));
                if (first < 0) first = 0;
                if (first > n - rows) first = n - rows;
                if (at < first) at = first;
                if (at >= first + rows) at = first + rows - 1;
            }
            S32 mx, my;
            const int click = Clicked(&mx, &my);
            if (click == 2) chosen = -1;
            else if (Hovered(&mx, &my) && mx >= lx0 && mx <= (scrolls ? bx0 - 8 : lx1) && my >= top - 4) {
                const int row = (int)((my - (top - 4)) / RG_ACH_LINE);
                if (row < rows && first + row < n) at = first + row;
            }
            if (click == 1 && mx >= lx0 && mx <= (scrolls ? bx0 - 8 : lx1) && my >= top - 4) {
                const int row = (int)((my - (top - 4)) / RG_ACH_LINE);
                if (row < rows && first + row < n) { at = first + row; if (!AchRowDisabled(at)) chosen = at; }
            }
            PageFrame("Achievements");
            for (int r = 0; r < rows && first + r < n; r++) {
                const int k = first + r;
                char line[160], text[256];
                AchRowLabel(k, line, sizeof(line));
                Label(text, line);
                TextAt(lx0 + 12, top + r * RG_ACH_LINE, text, k == at ? RG_ORANGE : (AchRowDisabled(k) ? RG_GREY : LBAWHITE));
            }
            if (scrolls) {
                ShadeBoxBlk(bx0, by0, bx1, by1, 10);
                DrawCadre(bx0, by0, bx1, by1, ALL_ANGLES);
                const S32 h = by1 - by0 - 4, thumb = h * rows / n > 18 ? h * rows / n : 18;
                const S32 ty = by0 + 2 + (h - thumb) * first / (n - rows);
                Box(bx0 + 3, ty, bx1 - 3, ty + thumb, RG_ORANGE);
            }
            SmallWrapped(cx - RG_PAGE_HALF + 30, hintY - 6, 2 * RG_PAGE_HALF - 60, 22, "Choose one you have earned to watch or explore it again", RG_GREY, 2);
            Text(cx, keysY, "Enter: choose    Esc: back", RG_GREY);
            Present();
            if (chosen != -2) break;
            if (Confirmed()) { WaitNoInput(); if (!AchRowDisabled(at)) chosen = at; }
            else if (Escaped()) { PageLeave(); chosen = -1; }
        }
        AsciiMode = FALSE;
        Page(NULL, 0);
        if (chosen < 0) return 0;
        const T_RG_REPLAY *r = ReplayOf(chosen);
        if (!r) continue;
        if (!strcmp(r->Id, "bowling")) { if (const S32 go = BowlingPage(r)) return go; }
        else if (const S32 go = StartReplay(r, -1)) return go;
    }
}

// ---- the scrapbook (the user, 2026-11-24: "let's also add a scrapbook feature that shows every postcard we've gathered, we should probably
// have this as a per player feature so not all post cards have to be collected in a single playthrough") ----------------------------------
// The Little Big Postcards this player has found, in any of their stories: SCRAPBOOK.TXT in the player's folder ("card <n>" a line), each
// put there as it is found (RACEMOD.CPP postcards=: RaceGame_Postcard). The cards -- each one's picture, the place its greeting is from,
// where it was lost, its words -- are the game folder's POSTCARDS.TXT, the build's (LBA Assembler RaceTrackStory.WriteScrapbook):
// "card <n> <picture> <sky r g b> <far hills r g b> <ground r g b>|<place>|<where>|<words>"; the picture 0 a sun, 1 rain, 2 night, 3 lava.
#define RG_CARDS_MAX 16
typedef struct { int Picture; int Sky[3], Far[3], Ground[3]; char Place[64], Where[64], Words[256]; } T_RG_CARD;
static T_RG_CARD s_cards[RG_CARDS_MAX];
static int s_nbCards = -1;                  // (the highest card's number; -1: POSTCARDS.TXT not read yet)
static U8 s_cardGot[RG_CARDS_MAX];
static void ReadCards(void) {
    if (s_nbCards >= 0) return;
    s_nbCards = 0;
    memset(s_cards, 0, sizeof(s_cards));
    char path[ADELINE_MAX_PATH], line[512];
    GetResPath(path, ADELINE_MAX_PATH, "POSTCARDS.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    while (fgets(line, sizeof(line), f)) {
        int n, pic, c[9], used = 0;
        if (sscanf(line, "card %d %d %d %d %d %d %d %d %d %d %d%n", &n, &pic, &c[0], &c[1], &c[2], &c[3], &c[4], &c[5], &c[6], &c[7], &c[8], &used) < 11 || !used) continue;
        if (n < 1 || n > RG_CARDS_MAX) continue;
        T_RG_CARD *cd = &s_cards[n - 1];
        cd->Picture = pic;
        for (int i = 0; i < 3; i++) { cd->Sky[i] = c[i]; cd->Far[i] = c[3 + i]; cd->Ground[i] = c[6 + i]; }
        // (the place, where, the words: '|' between them)
        char *fields[3] = {cd->Place, cd->Where, cd->Words};
        const size_t sizes[3] = {sizeof(cd->Place), sizeof(cd->Where), sizeof(cd->Words)};
        const char *p = line + used;
        while (*p == ' ') p++;
        if (*p == '|') p++;
        for (int k = 0; k < 3; k++) {
            size_t m = 0;
            while (*p && *p != '|' && *p != '\r' && *p != '\n') { if (m + 1 < sizes[k]) fields[k][m++] = *p; p++; }
            fields[k][m] = 0;
            if (*p == '|') p++;
        }
        if (n > s_nbCards) s_nbCards = n;
    }
    fclose(f);
}
static void ScrapPath(char *out) { GetCfgPath(out, ADELINE_MAX_PATH, "SCRAPBOOK.TXT"); }
static void ReadScrap(void) {
    if (s_scrapRead) return;
    s_scrapRead = 1;
    memset(s_cardGot, 0, sizeof(s_cardGot));
    char path[ADELINE_MAX_PATH], line[64];
    ScrapPath(path);
    if (FILE *f = fopen(path, "r")) {
        int n;
        while (fgets(line, sizeof(line), f)) if (sscanf(line, "card %d", &n) == 1 && n >= 1 && n <= RG_CARDS_MAX) s_cardGot[n - 1] = 1;
        fclose(f);
    }
}
static int CardsAll(void) { ReadCards(); return s_nbCards; }
static int CardsGot(void) { ReadCards(); ReadScrap(); int n = 0; for (int i = 0; i < s_nbCards; i++) n += s_cardGot[i]; return n; }
S32 RaceGame_Postcard(S32 card) {
    if (card < 1 || card > RG_CARDS_MAX) return 0;
    ReadScrap();
    if (s_cardGot[card - 1]) return 0;
    s_cardGot[card - 1] = 1;
    char path[ADELINE_MAX_PATH];
    ScrapPath(path);
    if (FILE *f = fopen(path, "a")) { fprintf(f, "card %d\n", (int)card); fclose(f); }
    Log_Info("[racegame] scrapbook: postcard %d kept for the player", (int)card);
    return 1;
}

// The postcards' pictures (the user, 2026-11-26: "Generate applicable pictures for the scrapbook postcards"): the frame the player saw as they
// found the card -- the place it is from, as their own game showed it -- taken a few frames on by RACEMOD.CPP PostcardsFrame, cropped to
// the card's shape and kept beside SCRAPBOOK.TXT as CARD<n>.BMP (24-bit, RG_PIC_W x RG_PIC_H). A card found before there were pictures
// keeps the drawn one: its sky, hills and ground. A picture the game ships for the card -- POSTCARDS/CARD<n>.BMP in the game's folder, the
// same shape -- is shown over both, and no frame is taken for it.
#define RG_PIC_W 160
#define RG_PIC_H 100
#define RG_BIG_W 128                        // (the chosen card's picture under the cards, beside its words)
#define RG_BIG_H 80
#define RG_THUMB_W 91                       // (... and on the card: its picture's inside)
#define RG_THUMB_H 57
static void CardPicPath(char *out, int card) {
    char name[32];
    snprintf(name, sizeof(name), "CARD%02d.BMP", card);
    GetCfgPath(out, ADELINE_MAX_PATH, name);
}
static void CardShippedPath(char *out, int card) {
    char name[40];
    snprintf(name, sizeof(name), "POSTCARDS/CARD%02d.BMP", card);
    GetResPath(out, ADELINE_MAX_PATH, name);
}
static int CardShipped(int card) {
    char path[ADELINE_MAX_PATH];
    CardShippedPath(path, card);
    FILE *f = fopen(path, "rb");
    if (!f) return 0;
    fclose(f);
    return 1;
}
static void PutLE(U8 *p, U32 v, int n) { for (int i = 0; i < n; i++) p[i] = (U8)(v >> (8 * i)); }
static int s_picRead[RG_CARDS_MAX];         // (0 not looked for yet, 1 none, 2 read)
void RaceGame_PostcardPicture(S32 card, const U32 *rgb, S32 w, S32 h) {
    if (card < 1 || card > RG_CARDS_MAX || !rgb || w < RG_PIC_W || h < RG_PIC_H) return;
    if (CardShipped((int)card)) { Log_Info("[racegame] scrapbook: postcard %d has the game's own picture, no frame taken", (int)card); return; }
    // (the middle of the frame in the card's shape, each pixel of the picture the average of the frame's under it)
    S32 cw = w, ch = h;
    if (cw * RG_PIC_H > ch * RG_PIC_W) cw = ch * RG_PIC_W / RG_PIC_H; else ch = cw * RG_PIC_H / RG_PIC_W;
    const S32 ox = (w - cw) / 2, oy = (h - ch) / 2;
    static U8 pix[RG_PIC_W * RG_PIC_H * 3];
    for (int py = 0; py < RG_PIC_H; py++)
        for (int px = 0; px < RG_PIC_W; px++) {
            const S32 x0 = ox + px * cw / RG_PIC_W, x1 = ox + (px + 1) * cw / RG_PIC_W, y0 = oy + py * ch / RG_PIC_H, y1 = oy + (py + 1) * ch / RG_PIC_H;
            U32 r = 0, g = 0, b = 0, n = 0;
            for (S32 y = y0; y < (y1 > y0 ? y1 : y0 + 1); y++)
                for (S32 x = x0; x < (x1 > x0 ? x1 : x0 + 1); x++) {
                    const U32 c = rgb[y * w + x];
                    r += (c >> 16) & 255; g += (c >> 8) & 255; b += c & 255; n++;
                }
            U8 *o = &pix[(py * RG_PIC_W + px) * 3];
            o[0] = (U8)(r / n); o[1] = (U8)(g / n); o[2] = (U8)(b / n);
        }
    // (a BMP: rows bottom up, blue green red)
    U8 head[54] = {'B', 'M'};
    const U32 rowBytes = RG_PIC_W * 3, size = rowBytes * RG_PIC_H;
    PutLE(head + 2, 54 + size, 4); PutLE(head + 10, 54, 4); PutLE(head + 14, 40, 4);
    PutLE(head + 18, RG_PIC_W, 4); PutLE(head + 22, RG_PIC_H, 4); PutLE(head + 26, 1, 2); PutLE(head + 28, 24, 2); PutLE(head + 34, size, 4);
    char path[ADELINE_MAX_PATH];
    CardPicPath(path, card);
    FILE *f = fopen(path, "wb");
    if (!f) { Log_Info("[racegame] scrapbook: postcard %d's picture not written (%s)", (int)card, path); return; }
    fwrite(head, 1, sizeof(head), f);
    for (int y = RG_PIC_H - 1; y >= 0; y--)
        for (int x = 0; x < RG_PIC_W; x++) { const U8 *p = &pix[(y * RG_PIC_W + x) * 3]; const U8 bgr[3] = {p[2], p[1], p[0]}; fwrite(bgr, 1, 3, f); }
    fclose(f);
    s_picRead[card - 1] = 0;
    Log_Info("[racegame] scrapbook: postcard %d's picture taken from the %dx%d frame (%s)", (int)card, (int)w, (int)h, path);
}
// A card's picture in the menus' colours, at the card's size and the chosen card's: read once a page, its colours each the nearest of the
// palette's (a 15-bit colour's nearest kept)
static U8 s_picThumb[RG_CARDS_MAX][RG_THUMB_W * RG_THUMB_H], s_picBig[RG_CARDS_MAX][RG_BIG_W * RG_BIG_H];
static U8 s_nearest[32768], s_nearestHave[32768];
static U8 Nearest15(int r, int g, int b) {
    const int k = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
    if (!s_nearestHave[k]) { s_nearest[k] = NearestColour((r & ~7) + 4, (g & ~7) + 4, (b & ~7) + 4); s_nearestHave[k] = 1; }
    return s_nearest[k];
}
static int CardPicture(int card) {
    if (card < 1 || card > RG_CARDS_MAX) return 0;
    int &state = s_picRead[card - 1];
    if (state) return state == 2;
    state = 1;
    char path[ADELINE_MAX_PATH];
    CardShippedPath(path, card);
    FILE *f = fopen(path, "rb");
    if (!f) {
        CardPicPath(path, card);
        f = fopen(path, "rb");
    }
    if (!f) return 0;
    static U8 pix[RG_PIC_W * RG_PIC_H * 3];
    U8 head[54];
    const int ok = fread(head, 1, 54, f) == 54 && head[0] == 'B' && head[1] == 'M' && head[28] == 24
                   && (head[18] | head[19] << 8) == RG_PIC_W && (head[22] | head[23] << 8) == RG_PIC_H;
    if (ok) {
        fseek(f, (long)(head[10] | head[11] << 8 | head[12] << 16 | (U32)head[13] << 24), SEEK_SET);
        for (int y = RG_PIC_H - 1; y >= 0; y--)
            for (int x = 0; x < RG_PIC_W; x++) {
                U8 bgr[3] = {0, 0, 0};
                if (fread(bgr, 1, 3, f) != 3) break;
                U8 *p = &pix[(y * RG_PIC_W + x) * 3];
                p[0] = bgr[2]; p[1] = bgr[1]; p[2] = bgr[0];
            }
    }
    fclose(f);
    if (!ok) return 0;
    // (each size's pixel the average of the picture's under it)
    struct { U8 *out; int w, h; } sizes[2] = {{s_picThumb[card - 1], RG_THUMB_W, RG_THUMB_H}, {s_picBig[card - 1], RG_BIG_W, RG_BIG_H}};
    for (int s = 0; s < 2; s++)
        for (int y = 0; y < sizes[s].h; y++)
            for (int x = 0; x < sizes[s].w; x++) {
                const int x0 = x * RG_PIC_W / sizes[s].w, x1 = (x + 1) * RG_PIC_W / sizes[s].w, y0 = y * RG_PIC_H / sizes[s].h, y1 = (y + 1) * RG_PIC_H / sizes[s].h;
                int r = 0, g = 0, b = 0, n = 0;
                for (int sy = y0; sy < (y1 > y0 ? y1 : y0 + 1); sy++)
                    for (int sx = x0; sx < (x1 > x0 ? x1 : x0 + 1); sx++) { const U8 *p = &pix[(sy * RG_PIC_W + sx) * 3]; r += p[0]; g += p[1]; b += p[2]; n++; }
                sizes[s].out[y * sizes[s].w + x] = Nearest15(r / n, g / n, b / n);
            }
    state = 2;
    return 1;
}
// (the picture's pixels into the page, clipped to the screen)
static void DrawPicture(S32 x0, S32 y0, const U8 *pic, int w, int h) {
    for (int y = 0; y < h; y++) {
        const S32 sy = y0 + y;
        if (sy < 0 || sy >= (S32)ModeDesiredY) continue;
        for (int x = 0; x < w; x++) {
            const S32 sx = x0 + x;
            if (sx >= 0 && sx < (S32)ModeDesiredX) ((U8 *)Log)[TabOffLine[sy] + sx] = pic[y * w + x];
        }
    }
}

// A card on the page, its top left at (x0, y0): found, its picture -- the frame the player saw as they found it, or one drawn: the sky,
// the far hills, the ground, a sun or rain or stars and a moon or the lava's glow -- in a white border with a stamp; not found, its back,
// the address's lines and the stamp's square, its number
#define RG_CARD_W 100
#define RG_CARD_H 66
#define RG_CARD_GAP 14
static void DrawCard(S32 x0, S32 y0, int n, int got, int chosen) {
    const S32 x1 = x0 + RG_CARD_W, y1 = y0 + RG_CARD_H;
    const T_RG_CARD *cd = &s_cards[n - 1];
    const U8 paper = NearestColour(238, 232, 214), ink = NearestColour(70, 60, 50), red = NearestColour(200, 40, 40);
    if (chosen) Box(x0 - 4, y0 - 4, x1 + 4, y1 + 4, RG_ORANGE);
    else Box(x0 + 4, y0 + 4, x1 + 4, y1 + 4, BLACK);            // (its shadow)
    if (!got) {
        Box(x0, y0, x1, y1, NearestColour(150, 140, 120));
        Box(x0 + 2, y0 + 2, x1 - 2, y1 - 2, NearestColour(196, 188, 166));
        const S32 mid = x0 + RG_CARD_W / 2 + 4;
        Line(mid, y0 + 10, mid, y1 - 10, ink);
        for (int k = 0; k < 3; k++) Line(mid + 8, y0 + 32 + k * 10, x1 - 8, y0 + 32 + k * 10, ink);
        Line(x1 - 24, y0 + 7, x1 - 8, y0 + 7, ink); Line(x1 - 8, y0 + 7, x1 - 8, y0 + 25, ink);
        Line(x1 - 8, y0 + 25, x1 - 24, y0 + 25, ink); Line(x1 - 24, y0 + 25, x1 - 24, y0 + 7, ink);
        char num[8];
        snprintf(num, sizeof(num), "%d", n);
        Text(x0 + RG_CARD_W / 4 + 2, y0 + RG_CARD_H / 2 - 13, num, chosen ? RG_ORANGE : LBAWHITE);
        return;
    }
    Box(x0, y0, x1, y1, paper);
    const S32 ix0 = x0 + 5, iy0 = y0 + 5, ix1 = x1 - 5, iy1 = y1 - 5, horizon = iy0 + (iy1 - iy0) * 55 / 100;
    if (CardPicture(n)) {
        DrawPicture(ix0, iy0, s_picThumb[n - 1], RG_THUMB_W, RG_THUMB_H);
        Box(ix1 - 16, iy0 - 2, ix1 + 1, iy0 + 15, paper);
        Box(ix1 - 13, iy0 + 1, ix1 - 2, iy0 + 12, red);
        return;
    }
    const U8 sky = NearestColour(cd->Sky[0], cd->Sky[1], cd->Sky[2]), far = NearestColour(cd->Far[0], cd->Far[1], cd->Far[2]),
             ground = NearestColour(cd->Ground[0], cd->Ground[1], cd->Ground[2]);
    Box(ix0, iy0, ix1, iy1, sky);
    // (the sun, the moon or the lava's glow behind the hills; rain and stars over the sky)
    const S32 sx = ix0 + (ix1 - ix0) * 30 / 100, sy = iy0 + (horizon - iy0) * 45 / 100;
    if (cd->Picture == 0 || cd->Picture == 2 || cd->Picture == 3) {
        const int r = cd->Picture == 3 ? 11 : 7;
        const U8 disc = cd->Picture == 0 ? NearestColour(250, 220, 90) : cd->Picture == 2 ? NearestColour(230, 230, 210) : NearestColour(250, 150, 50);
        const S32 cy = cd->Picture == 3 ? horizon - 2 : sy;
        for (int dy = -r; dy <= r; dy++) {
            const int w = (int)sqrt((double)(r * r - dy * dy));
            Line(sx - w, cy + dy, sx + w, cy + dy, disc);
        }
        if (cd->Picture == 2) {                                 // (a crescent: the sky over its other side; stars)
            for (int dy = -r; dy <= r; dy++) {
                const int w = (int)sqrt((double)(r * r - dy * dy));
                if (w > 1) Line(sx + 3 - w, cy + dy - 2, sx + 3 + w, cy + dy - 2, sky);
            }
            const U8 star = NearestColour(240, 240, 255);
            for (int k = 0; k < 9; k++) { const S32 px = ix0 + 6 + (k * 37) % (ix1 - ix0 - 10), py = iy0 + 3 + (k * 13) % (horizon - iy0 - 6); Line(px, py, px + 1, py, star); }
        }
    }
    for (S32 x = ix0; x <= ix1; x++) {
        const S32 top = horizon - 7 - (S32)(6 * sin(x * 0.11 + n * 1.7));
        Line(x, top, x, iy1, far);
    }
    for (S32 x = ix0; x <= ix1; x++) {
        const S32 top = horizon + 5 + (S32)(4 * sin(x * 0.07 + n * 2.3));
        Line(x, top, x, iy1, ground);
    }
    if (cd->Picture == 1) {                                     // (rain)
        const U8 rain = NearestColour(170, 180, 200);
        for (int k = 0; k < 16; k++) { const S32 px = ix0 + 4 + (k * 23) % (ix1 - ix0 - 8), py = iy0 + 2 + (k * 11) % (iy1 - iy0 - 12); Line(px, py, px - 3, py + 7, rain); }
    }
    if (cd->Picture == 3) {                                     // (the lava's embers)
        const U8 ember = NearestColour(255, 200, 60);
        for (int k = 0; k < 10; k++) { const S32 px = ix0 + 5 + (k * 29) % (ix1 - ix0 - 10), py = horizon - 4 - (k * 7) % (horizon - iy0 - 4); Line(px, py, px, py + 1, ember); }
    }
    // (the stamp, in the corner)
    Box(ix1 - 16, iy0 - 2, ix1 + 1, iy0 + 15, paper);
    Box(ix1 - 13, iy0 + 1, ix1 - 2, iy0 + 12, red);
}

// The scrapbook's page: the cards in rows of five, each found one its picture, the others face down; under them the chosen card -- found,
// its greeting and its words; not found, where it was lost. The arrows (or a click) choose one; Esc, Enter or the right button: back.
static void ScrapbookPage(void) {
    ReadCards();
    ReadScrap();
    // (the pictures read again, in the palette the page has now)
    memset(s_picRead, 0, sizeof(s_picRead));
    memset(s_nearestHave, 0, sizeof(s_nearestHave));
    const int n = s_nbCards;
    if (n <= 0) return;
    static int s_scrapAt = 0;               // (where the Scrapbook was left: it opens there again)
    int &at = s_scrapAt;
    if (at >= n) at = 0;
    S32 padDir;
    PageLoopStart(&padDir);
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    for (;;) {
        ManageTime();
        MyGetInput();
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
        const int cols = 5;
        const S32 gridW = cols * RG_CARD_W + (cols - 1) * RG_CARD_GAP, left = cx - gridW / 2, top = RG_PAGE_TOP + oy + 68;
        const S32 rows = (n + cols - 1) / cols, below = top + rows * (RG_CARD_H + RG_CARD_GAP) + 4, keysY = RG_PAGE_BOTTOM + oy - 32;
        S32 dx, dy;
        if (Nav(&padDir, &dx, &dy)) {
            if (dx) at = (at + dx + n) % n;
            else if (dy) at = GridUpDown(at, dy, n, cols);
        }
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        if (click == 2) break;
        if (click == 1)
            for (int k = 0; k < n; k++) {
                const S32 x0 = left + (k % cols) * (RG_CARD_W + RG_CARD_GAP), y0 = top + (k / cols) * (RG_CARD_H + RG_CARD_GAP);
                if (mx >= x0 && mx <= x0 + RG_CARD_W && my >= y0 && my <= y0 + RG_CARD_H) at = k;
            }
        PageFrame("Scrapbook");
        char line[320];
        snprintf(line, sizeof(line), T("%d of %d postcards found"), CardsGot(), n);
        SmallText(cx, RG_PAGE_TOP + oy + 40, line, RG_GREY, 0);
        for (int k = 0; k < n; k++)
            DrawCard(left + (k % cols) * (RG_CARD_W + RG_CARD_GAP), top + (k / cols) * (RG_CARD_H + RG_CARD_GAP), k + 1, s_cardGot[k], k == at);
        const T_RG_CARD *cd = &s_cards[at];
        if (s_cardGot[at]) {
            snprintf(line, sizeof(line), T("Greetings from %s!"), cd->Place);
            Text(cx, below, line, RG_ORANGE);
            // (its picture larger, beside its words, where there's room under the cards)
            if (CardPicture(at + 1) && below + 30 + RG_BIG_H + 2 <= keysY - 6) {
                const U8 paper = NearestColour(238, 232, 214);
                Box(left - 3, below + 27, left + RG_BIG_W + 2, below + 32 + RG_BIG_H, paper);
                DrawPicture(left, below + 30, s_picBig[at], RG_BIG_W, RG_BIG_H);
                Wrapped(left + RG_BIG_W + 20, below + 32, gridW - RG_BIG_W - 20, RG_LINE, cd->Words, LBAWHITE);
            } else
                Wrapped(cx - RG_PAGE_HALF + 40, below + 32, 2 * RG_PAGE_HALF - 80, RG_LINE, cd->Words, LBAWHITE);
        } else {
            snprintf(line, sizeof(line), T("Postcard %d: not found yet"), at + 1);
            Text(cx, below, line, RG_GREY);
            snprintf(line, sizeof(line), T("The wind took it somewhere off the race's road: %s."), cd->Where);
            Wrapped(cx - RG_PAGE_HALF + 40, below + 32, 2 * RG_PAGE_HALF - 80, RG_LINE, line, RG_GREY);
        }
        Text(cx, keysY, "Arrows: choose    Esc: back", RG_GREY);
        Present();
        if (Escaped() || Confirmed()) { WaitNoInput(); break; }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
}

// ---- the black car's case file (the user, 2026-11-27: "I like the idea of 'The black car's case file' slowly filling up with clues. This
// would be a new in-game object that Twinsen can open from his inventory and inspect") ---------------------------------------------------
// Opened from the inventory (PERSO.CPP: the race file's case_file= slot -- RACEMOD.CPP RaceMod_CaseFileSlot), a page a clue in the order the
// story meets them. The pages are the game folder's CASEFILE.TXT, the build's (LBA Assembler RaceTrackStory.CaseFile):
// "page <var> <least>|<island>|<title>|<note>|<where>" -- found once game variable <var> is <least> or more: its title, Twinsen's note and
// the black car's photo clipped on; not yet, the island's name and where on the way to look (as the scrapbook's cards not found say).
#define RG_CASE_MAX 24
typedef struct { int Var, Least; char Island[48], Title[96], Note[320], Where[192]; } T_RG_CLUE;
static T_RG_CLUE s_clues[RG_CASE_MAX];
static int s_nbClues = -1;                  // (-1: CASEFILE.TXT not read yet)
static void ReadClues(void) {
    if (s_nbClues >= 0) return;
    s_nbClues = 0;
    memset(s_clues, 0, sizeof(s_clues));
    char path[ADELINE_MAX_PATH], line[1024];
    GetResPath(path, ADELINE_MAX_PATH, "CASEFILE.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    while (fgets(line, sizeof(line), f) && s_nbClues < RG_CASE_MAX) {
        int var, least, used = 0;
        if (sscanf(line, "page %d %d%n", &var, &least, &used) < 2 || !used) continue;
        T_RG_CLUE *c = &s_clues[s_nbClues];
        c->Var = var;
        c->Least = least;
        char *fields[4] = {c->Island, c->Title, c->Note, c->Where};
        const size_t sizes[4] = {sizeof(c->Island), sizeof(c->Title), sizeof(c->Note), sizeof(c->Where)};
        const char *p = line + used;
        while (*p == ' ') p++;
        if (*p == '|') p++;
        for (int k = 0; k < 4; k++) {
            size_t m = 0;
            while (*p && *p != '|' && *p != '\r' && *p != '\n') { if (m + 1 < sizes[k]) fields[k][m++] = *p; p++; }
            fields[k][m] = 0;
            if (*p == '|') p++;
        }
        s_nbClues++;
    }
    fclose(f);
}
static int ClueFound(const T_RG_CLUE *c) { return c->Var >= 0 && c->Var < MAX_VARS_GAME && ListVarGame[c->Var] >= c->Least; }

// The black car's photo, clipped to a found page: a print's white edge, a dusk sky over sand, the car black against it, a paperclip
static void CluePhoto(S32 x, S32 y, S32 w, S32 h) {
    Box(x - 5, y - 5, x + w + 4, y + h + 4, NearestColour(238, 232, 214));
    const S32 horizon = y + h * 3 / 5;
    Box(x, y, x + w - 1, horizon, NearestColour(92, 100, 138));
    Box(x, y + h / 6, x + w - 1, horizon, NearestColour(150, 110, 120));
    Box(x, horizon, x + w - 1, y + h - 1, NearestColour(168, 136, 92));
    const U8 black = NearestColour(14, 14, 18), dark = NearestColour(46, 46, 52);
    const S32 ground = horizon + h / 7, cx = x + w / 2;
    Box(cx - w * 3 / 10, ground - h / 7, cx + w * 3 / 10, ground - h / 30, black);        // its body
    Box(cx - w / 9, ground - h * 2 / 7, cx + w / 7, ground - h / 7, black);              // its cabin
    Box(cx - w / 12, ground - h * 5 / 21, cx + w / 9, ground - h / 6, dark);             // its tinted window
    Box(cx - w * 2 / 9, ground - h / 20, cx - w / 9, ground + h / 30, black);            // its wheels
    Box(cx + w / 9, ground - h / 20, cx + w * 2 / 9, ground + h / 30, black);
    Box(x + w - 34, y - 12, x + w - 26, y + 18, NearestColour(196, 196, 206));            // the paperclip
    Box(x + w - 31, y - 9, x + w - 29, y + 12, NearestColour(120, 120, 132));
}

// The case file: one page at a time, Left/Right to turn it, Esc (or Enter, or the right button) to close it. Headless with the dialogues
// skipped (console `skipmodals`): the first page drawn once and closed. `shot`: a screenshot of the first page drawn (the console's
// `ui casefile`: asked for before the page, the frame pump took it of the dark backdrop first)
void RaceGame_CaseFileTo(const char *shot) {
    s_nbClues = -1;                         // (read again each time: a build since)
    ReadClues();
    memset(s_nearestHave, 0, sizeof(s_nearestHave));
    const int n = s_nbClues;
    if (n <= 0) { Log_Info("[racegame] the case file: no CASEFILE.TXT pages"); return; }
    // (the scene behind it dark: a document read, not the menu's picture -- and under OpenGL the 2D layer opaque over the whole window
    // while it's open, as a film's is: its index 0 is see-through over the 3D picture in play, and the scene showed behind the page;
    // what a menu had pinned put back after)
    memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
    S32 wasOpaque[4];
    GpuRenderer_GetOverlayOpaqueRect(&wasOpaque[0], &wasOpaque[1], &wasOpaque[2], &wasOpaque[3]);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);
    static int s_caseAt = -1;               // (the page left last: it opens there again; first, the newest found)
    if (s_caseAt < 0 || s_caseAt >= n) { s_caseAt = 0; for (int k = 0; k < n; k++) if (ClueFound(&s_clues[k])) s_caseAt = k; }
    int &at = s_caseAt;
    int found = 0;
    for (int k = 0; k < n; k++) found += ClueFound(&s_clues[k]);
    Log_Info("[racegame] the case file opened: %d of %d clues, page %d", found, n, at + 1);
    S32 padDir;
    PageLoopStart(&padDir);
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    for (;;) {
        ManageTime();
        MyGetInput();
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
        S32 dx, dy;
        if (Nav(&padDir, &dx, &dy) && dx) at = (at + dx + n) % n;
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        if (click == 2) break;
        if (click == 1) at = (at + (mx < cx ? n - 1 : 1)) % n;
        PageFrame("The black car's case file");
        char line[400];
        snprintf(line, sizeof(line), T("%d of %d clues    Page %d of %d"), found, n, at + 1, n);
        SmallText(cx, RG_PAGE_TOP + oy + 40, line, RG_GREY, 0);
        const T_RG_CLUE *c = &s_clues[at];
        // (the note's small lines no wider than 400: each is drawn at full size first, half as wide again, and a line too wide for the
        // screen at that size isn't drawn at all -- SmallText)
        const S32 width = 400, left = cx - width / 2, keysY = RG_PAGE_BOTTOM + oy - 32;
        if (ClueFound(c)) {
            Text(cx, RG_PAGE_TOP + oy + 70, c->Island, RG_ORANGE);
            CluePhoto(cx - 100, RG_PAGE_TOP + oy + 112, 200, 112);
            Text(cx, RG_PAGE_TOP + oy + 244, c->Title, LBAWHITE);
            SmallWrapped(left, RG_PAGE_TOP + oy + 284, width, 22, c->Note, LBAWHITE, 6);
        } else {
            Text(cx, RG_PAGE_TOP + oy + 70, c->Island, RG_GREY);
            snprintf(line, sizeof(line), T("Nothing on %s yet."), c->Island);
            Text(cx, RG_PAGE_TOP + oy + 160, line, RG_GREY);
            if (c->Where[0]) SmallWrapped(left, RG_PAGE_TOP + oy + 204, width, 22, c->Where, RG_GREY, 4);
        }
        Text(cx, keysY, "Left/Right: turn the page    Esc: close", RG_GREY);
        if (shot && shot[0]) { Console_RequestScreenshot(shot, 1); shot = NULL; }
        Present();
        if (DbgSkipModals == 1) break;
        if (Escaped() || Confirmed()) { WaitNoInput(); break; }
    }
    AsciiMode = FALSE;
    GpuRenderer_SetOverlayOpaqueRect(wasOpaque[0], wasOpaque[1], wasOpaque[2], wasOpaque[3]);
    FirstTime = AFF_ALL_FLIP;
    Log_Info("[racegame] the case file closed at page %d", at + 1);
}
void RaceGame_CaseFile(void) { RaceGame_CaseFileTo(NULL); }

static void ReportsPage(void) {
    static U16 menu[4 + 2 * 3];
    ReadSettings();
    if (!menu[1]) menu[0] = 1;
    menu[1] = 3; menu[2] = 240; menu[3] = 0;
    SetRow(menu, 0, RG_ID_BACK);
    SetRow(menu, 1, RG_ID_REPORT_MODE);
    SetRow(menu, 2, RG_ID_REPORT_NOW);
    for (;;) {
        Page("Bug reports", 240 - (56 * 3) / 2 - 46);
        Wrapped(UI_CENTER_X - 280, 240 + 84 + 8 + UI_VCENTER_OFS, 560, RG_LINE, "A report goes on the game's public GitHub page with the game's log. Names, folders and addresses are taken out first.", LBAWHITE);
        const S32 select = Menu(menu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return; }
        if (select == RG_ID_REPORT_MODE) { s_reports = (s_reports + 1) % 3; WriteSettings(); menu[0] = 1; }
        else if (select == RG_ID_REPORT_NOW) {
            menu[0] = 2;
            char note[64] = "";
            if (TypePage("What went wrong?", "A few words", note, sizeof(note), 0, 1)) {
                ReportSend("manual", note);
                SayPage("Bug reports", "Thanks: your report is on its way");
            }
        }
    }
}

// Options > Graphics, the renderer's row
static void RendererRow(void) {
    // (the window made again, the choice kept in lba2.cfg's Renderer for the next start -- a card that can't start it leaves the game as
    // it was, RENDER_SWITCH.CPP)
    // (each press the next of the three -- the user, 2026-12-28: "my game offers rendering options of software or opengl, didn't we add
    // other options": SDL3's GPU was only on the engine's own Display page. One asked for that couldn't start left software on: the next
    // press goes on past it, else it would be asked for again and again and the one after it never reached)
    static const GpuRendererBackendId choices[3] = {GPU_RENDERER_BACKEND_NONE, GPU_RENDERER_BACKEND_OPENGL, GPU_RENDERER_BACKEND_SDL3GPU};
    static int asked = -1;
    const GpuRendererBackendId active = GpuRenderer_ActiveBackend();
    if (asked < 0 || (active != GPU_RENDERER_BACKEND_NONE && active != choices[asked]))
        for (asked = 2; asked > 0 && choices[asked] != active;) asked--;
    asked = (asked + 1) % 3;
    const GpuRendererBackendId want = choices[asked];
    if (Renderer_ApplyChoice(want)) {
        ConfigFile_MarkRendererSetThisRun();
        WriteConfigFile();
    }
    // (the whole picture drawn again on the new window when the game goes on: its partial redraws -- the boxes round what moves -- would
    // go on over a picture the new renderer never drew, black boxes round the actors until the next whole redraw)
    FirstTime = AFF_ALL_FLIP;
    Log_Info("[racegame] the renderer: %s (asked for %s)", GpuRenderer_BackendName(GpuRenderer_ActiveBackend()),
             want == GPU_RENDERER_BACKEND_NONE ? "software" : GpuRenderer_BackendName(want));
}

// Options' pages, the race game's own (the user, 2027-01-01: "we just need to look at restructuring the menu so it's more organised and
// intuitive"): each setting under what it is about, and under nothing else -- what the window does (Display), what the picture is drawn
// with (Graphics), the sound, the words, the game itself, and the game's updates with the ways to write to us. They were the 1997 game's
// pages with what had come since added to them: Display, Advanced options and "Window and updates" had the window mode twice, the renderer
// away from the picture's quality, and losing the focus -- asked for, there, and looked for twice -- below the mini-map.
// The rows by the engine's own ids (GAMEMENU.CPP MENU_ID_*, its GameOption_Pick does what they say), or the race game's.
enum { OPT_ROW = 0, OPT_ROW_DETAIL = 7, OPT_ROW_TEXT_LANGUAGE = 8, OPT_ROW_VOICE_LANGUAGE = 9 };   // (the rows Left and Right turn: MENU_TYPE_*)
#define OPT_ROWS 8
#define OPT_Y 284                           // (the rows' middle: seven under a header, clear of the window's top)
// (a page's title, over its first row: none where it would lie on the title picture's ADVENTURE, a 480-tall screen with many rows)
static S32 OptionTitleY(S32 y, S32 nb) {
    const S32 at = y - (56 * nb) / 2 - 46;
    return (at + UI_VCENTER_OFS) * 480 < 66 * (S32)ModeDesiredY ? -1 : at;
}
static S32 s_optLanguage = -1;
static S32 OptionLanguageTurned(void) { return s_optLanguage != Language; }   // (the page's header in the new language too)
static S32 OptionRows(S32 page, U16 (*rows)[2]) {
    S32 nb = 0;
    const int gpu = GpuRenderer_ActiveBackend() != GPU_RENDERER_BACKEND_NONE;
#define OPT_ADD(type, id) do { rows[nb][0] = (U16)(type); rows[nb][1] = (U16)(id); nb++; } while (0)
    OPT_ADD(OPT_ROW, RG_ID_BACK);
    switch (page) {
    case RG_ID_OPT_DISPLAY:
        if (Window_SupportsWindowedMode()) OPT_ADD(OPT_ROW, RG_ID_WINDOW);
        OPT_ADD(OPT_ROW, OPT_RESOLUTION);
        OPT_ADD(OPT_ROW, RG_ID_FOCUS_PAUSE);
        OPT_ADD(OPT_ROW, OPT_VSYNC);
        OPT_ADD(OPT_ROW, OPT_VIDEO_SIZE);
        OPT_ADD(OPT_ROW, OPT_PICTURE_SIZE);
        break;
    case RG_ID_OPT_GRAPHICS:
        OPT_ADD(OPT_ROW, RG_ID_RENDERER);
        if (gpu) OPT_ADD(OPT_ROW, OPT_QUALITY);
        OPT_ADD(OPT_ROW, OPT_BILINEAR);
        if (gpu) OPT_ADD(OPT_ROW, OPT_DISTANCE);
        OPT_ADD(OPT_ROW_DETAIL, OPT_DETAIL);
        OPT_ADD(OPT_ROW, RG_ID_RACE_SKY);
        break;
    case RG_ID_OPT_LANGUAGE:
        OPT_ADD(OPT_ROW_TEXT_LANGUAGE, OPT_TEXT_LANGUAGE);
        OPT_ADD(OPT_ROW_VOICE_LANGUAGE, OPT_VOICE_LANGUAGE);
        OPT_ADD(OPT_ROW, OPT_SUBTITLES);
        break;
    case RG_ID_OPT_GAMEPLAY:
        OPT_ADD(OPT_ROW, RG_ID_MINIMAP);
        OPT_ADD(OPT_ROW, OPT_SCENE_KEEP);
        break;
    case RG_ID_OPT_UPDATES:
        OPT_ADD(OPT_ROW, RG_ID_UPDATES_PAGE);
        OPT_ADD(OPT_ROW, RG_ID_REPORTS);
        OPT_ADD(OPT_ROW, RG_ID_REPORT_BUG);
        OPT_ADD(OPT_ROW, RG_ID_REQUEST_FEATURE);
        break;
    }
#undef OPT_ADD
    return nb;
}
static const char *OptionTitle(S32 page) {
    switch (page) {
    case RG_ID_OPT_DISPLAY: return "Display";
    case RG_ID_OPT_GRAPHICS: return "Graphics";
    case RG_ID_OPT_LANGUAGE: return "Language and text";
    case RG_ID_OPT_GAMEPLAY: return "Gameplay";
    default: return "Updates and feedback";
    }
}
static void OptionPage(S32 page) {
    static U16 left[RG_ID_OPT_UPDATES - RG_ID_OPT_DISPLAY + 1];   // (each page's row left last: it opens there again)
    U16 *at = &left[page - RG_ID_OPT_DISPLAY], menu[4 + 2 * OPT_ROWS], rows[OPT_ROWS][2];
    ReadSettings();
    for (;;) {
        // (the rows each time round: two are there only while a graphics card draws)
        const S32 nb = OptionRows(page, rows);
        menu[0] = 1; menu[1] = (U16)nb; menu[2] = OPT_Y; menu[3] = 0;
        for (S32 i = 0; i < nb; i++) {
            menu[4 + 2 * i] = rows[i][0]; menu[4 + 2 * i + 1] = rows[i][1];
            if (rows[i][1] == *at) menu[0] = (U16)i;
        }
        const S32 top = OptionTitleY(OPT_Y, nb);
        // (the picture behind dimmed in the game as the game's own pages in Options have it)
        Page(NULL, 0);
        if (FlagShadeMenu) ShadeBoxBlk(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1, SCREEN_SHADE_LVL);
        if (top >= 0) {
            char title[256];
            Label(title, OptionTitle(page));
            DrawSingleString(UI_CENTER_X, top + UI_VCENTER_OFS, title);
        }
        s_optLanguage = Language;
        MenuRedrawHook = OptionLanguageTurned;
        const S32 select = Menu(menu);
        MenuRedrawHook = NULL;
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return; }
        *at = menu[4 + 2 * menu[0] + 1];
        switch (select) {
        case RG_ID_WINDOW: ToggleDisplayFullscreen(); break;
        case RG_ID_FOCUS_PAUSE: FocusPause_Toggle(); break;
        case RG_ID_RENDERER: RendererRow(); break;
        case RG_ID_MINIMAP:
            s_minimap = !s_minimap;
            WriteSettings();
            Log_Info("[racegame] the mini-map: %s", s_minimap ? "on" : "off");
            break;
        case RG_ID_RACE_SKY:
            s_raceSky = !s_raceSky;
            WriteSettings();
            Log_Info("[racegame] the sky in races: %s", s_raceSky ? "on" : "off");
            break;
        case RG_ID_UPDATES_PAGE: UpdatesPage(); break;
        case RG_ID_REPORTS: ReportsPage(); break;
        case RG_ID_REPORT_BUG: case RG_ID_REQUEST_FEATURE: ReportBugPage(select == RG_ID_REQUEST_FEATURE); break;
        default: GameOption_Pick(select); break;
        }
    }
}

// GAMEMENU.CPP GereControllerMenu: the race game's Controls -- the keyboard's page and the controller's, each on foot and in the car (the
// user, 2026-11-25: "We need to be able to rebind keys for both controller and keyboard, and perhaps the same key binded one way for when
// twinsen is in a car and another when he isn't"; docs/plan/REBIND_PLAN.md); the game's own page when the race game isn't on.
static U16 s_ctlMenu[4 + 2 * 6];
U16 *RaceGame_ControllerMenu(U16 *menu) {
    if (!RaceGame_On() || !menu) return menu;
    const U16 at = s_ctlMenu[1] == 6 ? s_ctlMenu[0] : 1;
    s_ctlMenu[1] = 6;
    s_ctlMenu[2] = menu[2];
    s_ctlMenu[3] = menu[3];
    SetRow(s_ctlMenu, 0, menu[4 + 1]);      // (the game's own Back)
    SetRow(s_ctlMenu, 1, RG_ID_KEYS_FOOT);
    SetRow(s_ctlMenu, 2, RG_ID_KEYS_CAR);
    SetRow(s_ctlMenu, 3, RG_ID_PAD_FOOT);
    SetRow(s_ctlMenu, 4, RG_ID_PAD_CAR);
    SetRow(s_ctlMenu, 5, RG_ID_KEYS_TWO);
    s_ctlMenu[0] = at;
    return s_ctlMenu;
}
S32 RaceGame_ControllerRow(S32 num) {
    if (!RaceGame_On()) return 0;
    switch (num) {
    case RG_ID_KEYS_FOOT: Config_FootTitle("On foot"); MenuConfig(); Config_FootTitle(NULL); return 1;
    case RG_ID_KEYS_CAR: MenuConfigCar(); return 1;
    case RG_ID_PAD_FOOT: Config_FootTitle("On foot"); MenuGamepadConfig(); Config_FootTitle(NULL); return 1;
    case RG_ID_PAD_CAR: MenuGamepadConfigCar(); return 1;
    case RG_ID_KEYS_TWO: MenuConfigTwo(); return 1;
    }
    return 0;
}

// GAMEMENU.CPP GereCameraMenu: the Camera page -- the game's own two cameras, then its movie camera (the cut scenes' own
// angles) and the race's view (inside the car, just behind, further back -- camera=; a race on takes it at once, RACEMOD.CPP):
// every camera setting on one page; the game's own page when the race game isn't on.
static U16 s_camMenu[4 + 2 * 8];
U16 *RaceGame_CameraMenu(U16 *menu) {
    if (!RaceGame_On() || !menu || menu[1] + 2 > 8) return menu;
    const int nb = menu[1];
    const U16 at = s_camMenu[1] == nb + 2 ? s_camMenu[0] : 1;
    // (the row that opens the further options stays the last one)
    const int more = nb > 0 && menu[4 + 2 * (nb - 1) + 1] == RG_ID_CAMERA_MORE;
    memcpy(s_camMenu, menu, (4 + 2 * nb) * sizeof(U16));
    SetRow(s_camMenu, nb - more, RG_ID_GAME_MOVIE_CAMERA);
    SetRow(s_camMenu, nb - more + 1, RG_ID_CAMERA);
    if (more) SetRow(s_camMenu, nb + 1, RG_ID_CAMERA_MORE);
    s_camMenu[1] = (U16)(nb + 2);
    // (eight rows: lower where the window has the room, so its title stands clear of the title picture's)
    if (ModeDesiredY >= 600) s_camMenu[2] = (U16)(menu[2] + 40);
    s_camMenu[0] = at;
    return s_camMenu;
}
S32 RaceGame_CameraRow(S32 num) {
    if (!RaceGame_On() || (num != RG_ID_CAMERA && num != RG_ID_GAME_MOVIE_CAMERA)) return 0;
    if (num == RG_ID_GAME_MOVIE_CAMERA) {
        AllCameras ^= 1;
        Log_Info("[racegame] the movie camera: %s", AllCameras ? "on" : "off");
        return 1;
    }
    ReadSettings();
    s_camera = (s_camera + 1) % 3;
    WriteSettings();
    if (s_raceSp >= 0 && !s_raceOver) RaceMod_SetCameraView(s_camera);
    Log_Info("[racegame] %s", s_cameraLabel[s_camera]);
    return 1;
}

// GAMEMENU.CPP, before each of the game's own pages in Options shows its rows: the page's title as the race game's own pages have theirs
// (RACEGAME.H RG_TITLE_*).
U16 *RaceGame_Titled(U16 *menu, S32 title) {
    static const char *const titles[] = {"Options", "Sound", "Controls", "Camera"};
    if (!RaceGame_On() || !menu || title < 0 || title > RG_TITLE_CAMERA) return menu;
    const S32 top = OptionTitleY(menu[2], menu[1]);
    if (top >= 0) {
        char text[256];
        Label(text, titles[title]);
        DrawSingleString(UI_CENTER_X, top + UI_VCENTER_OFS, text);
    }
    return menu;
}

// GAMEMENU.CPP GereVolumeMenu: the volumes, then which ear is which; the game's own page when the race game isn't on.
static U16 s_volMenu[4 + 2 * 6];
U16 *RaceGame_VolumeMenu(U16 *menu) {
    if (!RaceGame_On() || !menu || menu[1] + 1 > 6) return menu;
    const int nb = menu[1];
    const U16 at = s_volMenu[1] == nb + 1 ? s_volMenu[0] : 1;
    memcpy(s_volMenu, menu, (4 + 2 * nb) * sizeof(U16));
    SetRow(s_volMenu, nb, OPT_STEREO);
    s_volMenu[1] = (U16)(nb + 1);
    s_volMenu[0] = at;
    return s_volMenu;
}

// GAMEMENU.CPP OptionsMenu: the race game's options, a list of its pages (OptionPage) with the game's own Controls and Camera among them --
// every camera setting on one page (the user, 2026-11-25, "we should have one single menu for all camera items"); the game's own menu when
// the race game isn't on.
static U16 s_optMenu[4 + 2 * 9];
U16 *RaceGame_OptionsMenu(U16 *menu) {
    static const U16 pages[] = {RG_ID_BACK, RG_ID_OPT_GAMEPLAY, RG_ID_OPT_DISPLAY, RG_ID_OPT_GRAPHICS, RG_ID_OPT_SOUND, RG_ID_OPT_LANGUAGE, OPT_CONTROLS, RG_ID_GAME_CAMERA,
                                RG_ID_OPT_UPDATES};
    const int nb = sizeof(pages) / sizeof(pages[0]);
    if (!RaceGame_On() || !menu) return menu;
    for (int i = 0; i < nb; i++) SetRow(s_optMenu, i, pages[i]);
    if (!s_optMenu[1]) s_optMenu[0] = 1;    // (opens on the first page, and then on the one left last)
    s_optMenu[1] = (U16)nb;
    // (nine rows: the list a little lower, its top row clear of the title's ADVENTURE -- a short screen scrolls it, GameMenuLayout)
    s_optMenu[2] = (U16)(menu[2] + 40);
    s_optMenu[3] = menu[3];
    return s_optMenu;
}

S32 RaceGame_OptionsRow(S32 num) {
    if (!RaceGame_On()) return 0;
    switch (num) {
    case RG_ID_OPT_SOUND: {
        extern S32 GereVolumeMenu(void);
        GereVolumeMenu();
        return 1;
    }
    case RG_ID_GAME_CAMERA: {
        extern S32 GereCameraMenu(void);
        GereCameraMenu();
        return 1;
    }
    case RG_ID_OPT_DISPLAY: case RG_ID_OPT_GRAPHICS: case RG_ID_OPT_LANGUAGE: case RG_ID_OPT_GAMEPLAY: case RG_ID_OPT_UPDATES:
        OptionPage(num);
        return 1;
    }
    return 0;
}

// ---- Track select ------------------------------------------------------------------------------------------------------------------
// (2026-10-22 -- the user: "Pull all tracks into LBRA under Track select, but temporarily password gate them with the password 1234", in
// the order RACEGAME.TXT's track= lines give; "a car selection dialogue that displays more than one car ... 7 cars x 7, let's pull all
// cars into LBRA, and give them all their own stats"; "Car selection should only be for 'Track select'": the specials keep their car page)

static int ModePage(int sp);
static int s_onlinePick = 0;                // the host choosing the track of an online race: Track select's ModePage is OnlinePick
static int OnlinePick(int sp);
static void Plot(S32 x, S32 y, U8 colour, S32 size);

// A key of the four ways (the arrows, the pad's d-pad or stick; edge-only, as Step): *dx, *dy -1, 0 or 1. Non-zero: one was struck.
static int Nav(S32 *padDir, S32 *dx, S32 *dy) {
    (void)padDir;
    *dx = *dy = 0;
    // (the shared steps, as Step)
    if (MenuInput_TakeStep(MENU_INPUT_LEFT)) *dx = -1;
    else if (MenuInput_TakeStep(MENU_INPUT_RIGHT)) *dx = 1;
    else if (MenuInput_TakeStep(MENU_INPUT_UP)) *dy = -1;
    else if (MenuInput_TakeStep(MENU_INPUT_DOWN)) *dy = 1;
    else return 0;
    InitWaitNoKey();
    return 1;
}

// Page Up and Down, Home, End in a list of `n` rows `rows` to a page: the row they go to from `at` (a press each), or `at`
static int PageKeys(int at, int n, int rows) {
    int to = at;
    if (MyKey == K_GRAY_PAGE_UP) to = at - rows;
    else if (MyKey == K_GRAY_PAGE_DOWN) to = at + rows;
    else if (MyKey == K_GRAY_HOME) to = 0;
    else if (MyKey == K_GRAY_END) to = n - 1;
    else return at;
    InitWaitNoKey();
    if (to < 0) to = 0;
    if (to > n - 1) to = n - 1;
    return to;
}

// A page left by Esc (or a pad's B, a right click): what is held then picks nothing on the page under it
static void PageLeave(void) {
    InitWaitNoInput(I_JOY | I_FIRE | I_MENUS | I_ACTION);
    InitWaitNoKey();
    MenuInput_Suppress(MENU_INPUT_ALL);
}

// Up or down a grid of `n` in rows of `cols` from `at`: the same column a row up or down; past the last row back to the top row's same
// column, and from a row whose column the short last row hasn't, to the last; past the top to the last row's same column (or the row
// above it). (Down past the end went into another column, the car grid; the Scrapbook stopped at its ends: the menu audit, 2026-11-26)
static int GridUpDown(int at, int dy, int n, int cols) {
    if (n <= 0 || cols <= 0) return at;
    const int lastRow = (n - 1) / cols;
    int t = at + dy * cols;
    if (dy > 0 && t >= n) t = at / cols < lastRow ? n - 1 : at % cols;
    else if (dy < 0 && t < 0) { t = lastRow * cols + at % cols; if (t >= n) t -= cols; }
    if (t < 0) t = 0;
    if (t >= n) t = n - 1;
    return t;
}

// A page's own loop begins: the backdrop up, the keys of the page before let go.
static void PageLoopStart(S32 *padDir) {
    Page(NULL, 0);
    BoxUpdate();
    ManageTime();
    InitWaitNoKey();
    InitWaitNoInput(I_JOY | I_FIRE | I_MENUS | I_ACTION);
    *padDir = 0;
    MenuInput_Suppress(MENU_INPUT_ALL);     // (a way held as the page opens steps nothing till let go)
    AsciiMode = TRUE;
    s_clickWas = Click & 3;
    s_hoverX = (S32)MouseX;                 // (where the pointer is as the page opens: only a move chooses)
    s_hoverY = (S32)MouseY;
    ConsumeMouseWheelY();                   // (the page before's unread notches: GAMEMENU.CPP DoGameMenu)
}

// The code Track select asks for (RACEGAME.TXT tracks_code=), or Story Mode (story_code=): `what` the page's title, `want` the code.
// Digits (the keyboard's row or its keypad), Backspace, Enter to try it, Esc back. Each digit shown as a star; a wrong code says so and
// empties. Non-zero: given right -- open for the rest of the run (not kept: the user, "temporarily password gate them").
#define RG_CODE_MAX 12
static int CodePage(const char *what, const char *want) {
    S32 padDir;
    PageLoopStart(&padDir);
    char code[RG_CODE_MAX + 1] = "";
    int n = 0, wrong = 0, result = -1;
    S32 lastKey = 0, cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    Log_Info("[racegame] %s: asking for its code", what);
    while (result < 0) {
        ManageTime();
        MyGetInput();
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
        // (a key struck: MyKey is the key held, pass after pass -- a digit taken as it goes down)
        const S32 key = MyKey;
        if (key != lastKey) {
            lastKey = key;
            int digit = -1;
            if (key >= K_1 && key <= K_9) digit = 1 + (int)(key - K_1);
            else if (key == K_0) digit = 0;
            else if (key >= K_NUMPAD_1 && key <= K_NUMPAD_9) digit = 1 + (int)(key - K_NUMPAD_1);
            else if (key == K_NUMPAD_0) digit = 0;
            if (digit >= 0 && n < RG_CODE_MAX) { code[n++] = (char)('0' + digit); code[n] = 0; wrong = 0; }
            else if (key == K_BACKSPACE && n > 0) code[--n] = 0;
        }
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        // the page: a box with what it asks, the stars, and the keys
        const S32 x0 = cx - 230, x1 = cx + 230, y0 = 150 + oy, y1 = 352 + oy;
        Page(NULL, 0);
        ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        Text(cx, y0 + 14, what, RG_ORANGE);
        Text(cx, y0 + 52, "Enter the code", LBAWHITE);
        // (a gold dot for each digit, then a dim one blinking where the next goes; the font's '*' sits too high and small)
        static U8 gold = 0, dim = 0, shadow = 0;
        static const U8 *paletteWas = NULL;
        const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
        if (pal != paletteWas) {
            paletteWas = pal;
            gold = NearestColour(255, 200, 40);
            dim = NearestColour(110, 100, 90);
            shadow = NearestColour(0, 0, 0);
        }
        const int dots = n + (n < RG_CODE_MAX ? 1 : 0);
        const S32 step = 30, dx0 = cx - (dots - 1) * step / 2, dy = y0 + 108;
        for (int k = 0; k < dots; k++) {
            if (k == n && (TimerRefHR / 400) % 2) continue;
            const U8 c = k < n ? gold : dim;
            for (int pass = 0; pass < 2; pass++)
                for (S32 ry = -8; ry <= 8; ry++)
                    for (S32 rx = -8; rx <= 8; rx++)
                        if (rx * rx + ry * ry <= (k < n ? 64 : 20)) Plot(dx0 + k * step + rx + (pass ? 0 : 2), dy + ry + (pass ? 0 : 2), pass ? c : shadow, 1);
        }
        if (wrong) Text(cx, y0 + 132, "Wrong code", RG_ORANGE);
        Text(cx, y1 - 38, "Enter: open    Esc: back", RG_GREY);
        Present();
        if (click == 2 || Escaped()) result = 0;
        else if (Confirmed()) {
            WaitNoInput();
            if (n && !strcmp(code, want)) result = 1;
            else if (n) {
                wrong = 1;
                Log_Info("[racegame] %s: a wrong code (%d digits)", what, n);
                n = 0;
                code[0] = 0;
            }
        }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    if (result) Log_Info("[racegame] %s: the code given, open for this run", what);
    return result;
}

static int SharedManage(int buildNow);
static int SharedFolderChanged(void);
static void SharedOpenFolder(void);
// Track select's tracks, in RACEGAME.TXT's order, each with its best lap: up and down (or the mouse) to choose, Enter the track's race or
// time trial (ModePage), Esc back. Non-zero: a race is set up.
// (30, was 24: at 24 a name's apostrophe -- "14. Emperor's Palace" -- reached up to the line above's, the user, 2026-10-22; spaced out, the
// list scrolls)
// `shared`: the Shared tracks page instead -- the shared tracks, and after them a row to add or remove them (SharedManage)
#define RG_TRACK_LINE 30
static int TracksPage(int shared) {
    int list[RG_MAX_ENTRIES + 1], n = 0, at = 0;
    // (the host of a race between players picks from the shared tracks too, after Track select's)
    for (int i = 0; i < s_nbSp; i++)
        if (s_sp[i].Track && (s_sp[i].Shared == shared || (s_onlinePick && !shared))) {
            if (i == s_lastTrack) at = n;
            list[n++] = i;
        }
    const int tracks = n;
    // (and after them: the folder's new files built in, when it has changed since the game was built -- the user, 2026-11-03: "just pick up
    // all tracks in a shared track folder"; the setup's window; the folder itself)
    const int fresh = shared && SharedFolderChanged();
    if (fresh) list[n++] = -4;
    if (shared) { list[n++] = -3; list[n++] = -5; }
    // (opened on it: what there is to do first)
    if (fresh) { at = tracks; Log_Info("[racegame] Shared tracks: the folder has changed since the game was built -- its new tracks offered"); }
    if (n <= 0) return 0;
    ReadTimes();
    int first = 0;
    for (;;) {
        S32 padDir;
        PageLoopStart(&padDir);
        S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
        int chosen = -2;
        while (chosen == -2) {
            ManageTime();
            MyGetInput();
            if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
            // (the rows that fit between the header and the best lap's line over the keys, the list scrolling past them -- room kept above
            // and below for its "..." marks)
            // (the Shared tracks page: room for three lines under the list)
            const S32 top = RG_PAGE_TOP + oy + 50, keysY = RG_PAGE_BOTTOM + oy - 32, bestY = keysY - 30 - (shared ? 2 * RG_LINE : 0);
            const int rows = (int)((bestY - 16 - top) / RG_TRACK_LINE);
            S32 dx, dy;
            if (at >= n) at = n - 1;
            if (Nav(&padDir, &dx, &dy) && dy) at = (at + dy + n) % n;
            at = PageKeys(at, n, rows);
            if (at < first) first = at;
            if (at >= first + rows) first = at - rows + 1;
            const S32 lx0 = cx - RG_PAGE_HALF + 14, lx1 = cx + RG_PAGE_HALF - 14;
            // the scrollbar (2026-10-26 -- the user: "add a scrollbar to the "Track Select" window"): down the list's right edge, its thumb
            // the rows shown of them all, where they are; a click or a drag on it scrolls there, as the mouse wheel does over the page --
            // the track chosen kept among the rows shown
            const S32 bx0 = lx1 - 16, bx1 = lx1 - 2, by0 = top - 2, by1 = top + rows * RG_TRACK_LINE - 10;
            const int scrolls = n > rows;
            if (scrolls) {
                const S32 wheel = ConsumeMouseWheelY();
                if (wheel) first -= wheel;
                if (FlagMenuMouse && (Click & 1) && (S32)MouseX >= bx0 - 6 && (S32)MouseX <= bx1 + 6 && (S32)MouseY >= by0 && (S32)MouseY <= by1)
                    first = (int)(((S32)MouseY - by0) * (n - rows + 1) / (by1 - by0 + 1));
                if (first < 0) first = 0;
                if (first > n - rows) first = n - rows;
                if (at < first) at = first;
                if (at >= first + rows) at = first + rows - 1;
            }
            S32 mx, my;
            const int click = Clicked(&mx, &my);
            if (click == 2) chosen = -1;
            else if (Hovered(&mx, &my) && mx >= lx0 && mx <= (scrolls ? bx0 - 8 : lx1) && my >= top - 4) {
                const int row = (int)((my - (top - 4)) / RG_TRACK_LINE);
                if (row < rows && first + row < n) at = first + row;
            }
            if (click == 1 && mx >= lx0 && mx <= (scrolls ? bx0 - 8 : lx1) && my >= top - 4) {
                const int row = (int)((my - (top - 4)) / RG_TRACK_LINE);
                if (row < rows && first + row < n) { at = first + row; chosen = list[at]; }
            }
            PageFrame(shared ? "Shared tracks" : "Track select");
            for (int r = 0; r < rows && first + r < n; r++) {
                const int k = first + r, sp = list[k];
                const S32 y = top + r * RG_TRACK_LINE;
                // (the chosen one in orange -- no frame round it: it didn't fit the line, the user, 2026-10-22)
                char line[160], text[256];
                if (sp == -4) snprintf(line, sizeof(line), "Build in the folder's new tracks");
                else if (sp == -5) snprintf(line, sizeof(line), "Open the shared tracks folder");
                else if (sp < 0) snprintf(line, sizeof(line), "Add or remove tracks...");
                else snprintf(line, sizeof(line), "%d. %s", k + 1, T(s_sp[sp].Name));
                Label(text, line);
                TextAt(lx0 + 12, y, text, k == at ? RG_ORANGE : LBAWHITE);
            }
            // (more above or below: the scrollbar, its thumb the rows shown -- in the place of the "..." marks it had)
            if (scrolls) {
                ShadeBoxBlk(bx0, by0, bx1, by1, 10);
                DrawCadre(bx0, by0, bx1, by1, ALL_ANGLES);
                const S32 h = by1 - by0 - 4, thumb = h * rows / n > 18 ? h * rows / n : 18;
                const S32 ty = by0 + 2 + (h - thumb) * first / (n - rows);
                Box(bx0 + 3, ty, bx1 - 3, ty + thumb, RG_ORANGE);
            }
            // the track's best lap, under the list (the names take the page's width) -- on the Shared tracks page's last row, what the setup
            // said of them, or how to get one
            if (list[at] < 0) {
                const char *say = list[at] == -4 ? "The folder has changed since the game was built: build in what is there now. The game closes, and starts again with them in a few minutes."
                    : list[at] == -5 ? "Put .lbrtrack files here, as many as you like, then come back: the game offers to build them in."
                    : s_sharedStatus[0] ? s_sharedStatus
                    : tracks ? "Add a track a friend shared, or take one out: the game builds them in again, which takes a few minutes."
                    : "No shared tracks yet. Draw one in LBA Assembler and share it (Share for LBRA), or add one a friend sent you.";
                SmallWrapped(cx - RG_PAGE_HALF + 30, bestY - 6, 2 * RG_PAGE_HALF - 60, 22, say, RG_GREY, 3);
            } else {
                const int sp = list[at];
                char line[160], best[24];
                if (BestOf(sp)) {
                    TimeText(best, sizeof(best), BestOf(sp)->Lap);
                    snprintf(line, sizeof(line), T("Best lap: %s"), best);
                } else snprintf(line, sizeof(line), "No best lap yet");
                Text(cx, bestY, line, RG_GREY);
            }
            Text(cx, keysY, "Enter: choose    Esc: back", RG_GREY);
            Present();
            if (chosen != -2) break;
            if (Confirmed()) { WaitNoInput(); chosen = list[at]; }
            else if (Escaped()) { PageLeave(); chosen = -1; }
        }
        AsciiMode = FALSE;
        Page(NULL, 0);
        if (chosen == -3 || chosen == -4) {
            if (SharedManage(chosen == -4)) return 0;
            continue;
        }
        if (chosen == -5) { SharedOpenFolder(); continue; }
        if (chosen < 0) return 0;
        s_lastTrack = chosen;
        Log_Info("[racegame] %s: %s", shared ? "Shared tracks" : "Track select", s_sp[chosen].Name);
        if (ModePage(chosen)) return 1;
    }
}

// Track select from the main menu: its code first when RACEGAME.TXT asks one (once a run), then its tracks. Non-zero: a race is set up.
static int TrackSelect(void) {
    if (!s_tracks || s_nbTracks <= 0) return 0;
    // (the host of an online race picks from them all: the code is for Track select's own races)
    if (s_tracksCode[0] && !s_tracksOpen && !s_onlinePick) {
        if (!CodePage("Track select", s_tracksCode)) return 0;
        s_tracksOpen = 1;
    }
    return TracksPage(0);
}

// ---- Story Mode -------------------------------------------------------------------------------------------------------------------
// (2026-10-29: LBA2 played as a game, every island's track raced where the story has it -- RACEMOD.CPP's set, story_file= -- behind a
// code, story_code=)

static U16 s_storyMenu[4 + 2 * 7];
extern S32 IsExistSavedGame(void);          // GAMEMENU.CPP: the player has a save in the game's list
extern S32 ChoosePlayerName(S32 mess, S32 flagflip, S32 flagnew);   // ... its list of saves: non-zero, one chosen (GamePathname)
static int LocalPage(int story);
static int LevelPage(int story);
static void StorySave(char *path) { GetSavePath(path, ADELINE_MAX_PATH, RG_STORY_SAVE); }
static int HasStorySave(void) {
    char path[ADELINE_MAX_PATH];
    StorySave(path);
    return ExistsFileOrDir(path);
}
// A file copied whole over another; non-zero: done
static int CopyWhole(const char *from, const char *to) {
    FILE *in = fopen(from, "rb");
    if (!in) return 0;
    FILE *out = fopen(to, "wb");
    if (!out) { fclose(in); return 0; }
    char buf[16384];
    size_t n;
    int ok = 1;
    while ((n = fread(buf, 1, sizeof(buf), in)) > 0) if (fwrite(buf, 1, n, out) != n) { ok = 0; break; }
    fclose(in);
    if (fclose(out)) ok = 0;
    return ok;
}
// The story's place kept: current.lba -- the game saves it as the menu opens -- copied to story.lba (the race game's races have current.lba
// too, so the story keeps its own)
static void KeepStory(void) {
    char cur[ADELINE_MAX_PATH], story[ADELINE_MAX_PATH];
    GetSavePath(cur, ADELINE_MAX_PATH, CURRENTSAVE_FILENAME);
    StorySave(story);
    if (ExistsFileOrDir(cur) && CopyWhole(cur, story)) Log_Info("[racegame] the story kept: %s", story);
}

// The story's place kept as each scene is entered (OBJECT.CPP AffScene, beside the game's own autosave), the retail game's checkpoint for
// the story too. Until 2026-11-05 story.lba was written by KeepStory alone, as the menu opened with Esc, and a scene change wrote only
// autosave.lba -- which Continue never reads: a game over in Citadel Island's sewers and Continue the story put Twinsen back in his
// house, where the menu had last been opened (the user's log: "game over (... cube 17)" and the story continued from the save kept at
// cube 1). Now it is the scene last entered, as the retail game's autosave is.
// Not in a race or a time trial of the race game's (StartRace clears s_storyOn: their scenes are not the story's), nor while Twinsen is
// at the wheel on a story island's track (RaceMod_CarRacing): the scenes a lap drives through are the race's, and a save made on its way
// round would put him back in his car mid-lap with nothing of the race. Nor with the run's autosaves off (--no-autosave), nor once he is
// dead: a game over keeps the scene before.
void RaceGame_SceneEntered(void) {
    // (player 2's Zoe keeps nothing: the story is player 1's)
    if (s_storyZoe) return;
    // (with two players, player 2's game told to load the scene too, whatever the run's autosaves -- not a race's laps: RaceGame_StoryShare)
    if (RaceGame_StoryTwo() && !RaceMod_CarRacing()) RaceGame_StoryShare();
    if (!s_storyOn || s_replaying || Save_AutoDisabled() || RaceMod_CarRacing() || ListObjet[NUM_PERSO].LifePoint <= 0) return;
    char story[ADELINE_MAX_PATH];
    StorySave(story);
    CurrentSaveGameTo(RG_STORY_SAVE);
    Log_Info("[racegame] the story kept as scene %d was entered: %s", (int)NumCube, story);
}

// Story Mode with two players: this game is player 1's with player 2's joined (RaceNet_Local: hosting at this PC), or player 2's (Zoe)
int RaceGame_StoryTwo(void) { return s_storyOn && s_storyTwo && RaceNet_Local() && RaceNet_Others() > 0; }
static void IdentifyGame(void);
int RaceGame_StoryZoe(void) { return s_storyZoe; }
// The game starting a new story (RACEMOD.CPP RaceMod_NewGameScene): whether it's the demo -- asked once, then forgotten
int RaceGame_TakeStoryDemo(void) { const int d = s_storyDemo; s_storyDemo = 0; return d; }
// (player 2's game, Zoe, started straight into a game -- a test's run, with no race game menu to wait in (StoryZoePage): it joins from the
// game, once, and the first save player 1's sends replaces whatever it began)
// (... and before the game's menus at all, with no race game menu to wait in -- a test's run, PERSO.CPP: joined, the first save player
// 1's sends waited for (two minutes at most) and its path put in `path`. Non-zero: there is one to load)
int RaceGame_StoryZoeWait(char *path, int size) {
    if (!getenv("LBA2_STORY_ZOE") || RaceGame_On()) return 0;
    RaceGame_StoryZoeJoin();
    if (!s_storyZoe) return 0;
    char load[RACENET_STORY_PATH];
    int cube = -1;
    for (int ms = 0; ms < 120000; ms += 50) {
        SDL_PumpEvents();
        if (RaceNet_Error()[0]) break;
        if (RaceNet_TakeStoryLoad(load, sizeof(load), &cube)) {
            snprintf(path, size, "%s", load);
            Log_Info("[racegame] two players: Zoe starts in the story at scene %d (%s)", cube, load);
            return 1;
        }
        SDL_Delay(50);
    }
    Log_Warn("[racegame] two players: no story from player 1's game");
    return 0;
}

void RaceGame_StoryZoeJoin(void) {
    static int tried = 0;
    if (tried || s_storyZoe || !getenv("LBA2_STORY_ZOE")) return;
    tried = 1;
    const char *port = getenv("LBA2_PLAYER2");
    if (!port || atoi(port) <= 0) return;
    char address[32];
    snprintf(address, sizeof(address), "127.0.0.1:%s", port);
    IdentifyGame();
    if (!RaceNet_Join(address, "Zoe")) { Log_Warn("[racegame] two players: Zoe's game could not join player 1's: %s", RaceNet_Error()); return; }
    s_storyZoe = 1; s_storyOn = 1; s_localGuest = 1;
    Log_Info("[racegame] two players: this game is Zoe's, joined from the game -- waiting for player 1's story");
}
// (player 1's: the story as it is now saved for player 2's game -- a save of its own, zoe.lba, player 1's own story.lba left as it is -- and
// player 2's told to load it: as player 2 joins (even in his car), and as each scene is entered. Non-zero: told)
int RaceGame_StoryShare(void) {
    if (!RaceGame_StoryTwo() || ListObjet[NUM_PERSO].LifePoint <= 0) return 0;
    char zoe[ADELINE_MAX_PATH];
    // (on the disk before player 2's game is told of it, not left to the saves' thread)
    const S32 collecting = SaveWriter_Collect(FALSE);
    GetSavePath(zoe, ADELINE_MAX_PATH, RG_ZOE_SAVE);
    CurrentSaveGameTo(RG_ZOE_SAVE);
    SaveWriter_Collect(collecting);
    RaceNet_StoryLoad(zoe, (int)NumCube);
    Log_Info("[racegame] two players: player 2 told to load the story at scene %d (%s)", (int)NumCube, zoe);
    return 1;
}

// Whether the story is what is played: Story Mode's New story, Continue or Load, its demo, an achievement played again, and player 2's
// game of a story for two (Zoe's) -- not a race, a time trial or a ghost's race from Track select or the Racing menu, nor an online race
// or two players' at one PC (StartRace clears s_storyOn). A game with no race game's menus (LBA Assembler's Play, a test's run) is the
// story's unless `storymode 0` has said it isn't. For the story's objects, which are in the story only (RACEMOD.CPP StoryOnly).
static int s_storyTold = 0;                 // (tests: `storymode` has said which)
int RaceGame_StoryPlayed(void) {
    if (s_storyOn || s_storyZoe) return 1;
    return RaceGame_On() || s_storyTold ? 0 : 1;
}

// (tests: the run played as Story Mode's story -- the console's `storymode` -- as if the menu had started it: its scene changes keep
// story.lba, RaceGame_SceneEntered. A headless run has no menu to choose Story Mode from.)
void RaceGame_StoryTest(int on) {
    s_storyOn = on ? 1 : 0;
    s_storyTold = 1;
    Log_Info("[racegame] tests: the story %s", s_storyOn ? "played (Story Mode)" : "not played");
}

// The story's set as the engine reads it: STORY_NOW.TXT in the user's folder, each track= line's file copied beside it (STORY_TRACK<n>.TXT)
// with the files it names found beside the game's data (CopyResolved) and the camera's view the player chose. Non-zero: written, its
// path in `out`.
static int StoryResolved(char *out) {
    char src[ADELINE_MAX_PATH];
    if (Absolute(s_storyFile)) snprintf(src, sizeof(src), "%s", s_storyFile);
    else GetResPath(src, ADELINE_MAX_PATH, s_storyFile);
    GetCfgPath(out, ADELINE_MAX_PATH, "STORY_NOW.TXT");
    FILE *in = fopen(src, "r");
    if (!in) { Log_Warn("[racegame] Story Mode: %s could not be read", src); return 0; }
    FILE *f = fopen(out, "w");
    if (!f) { fclose(in); Log_Warn("[racegame] Story Mode: %s could not be written", out); return 0; }
    ReadSettings();
    fprintf(f, "# %s: Story Mode's set (RACEGAME.CPP, from %s)\n", s_title, s_storyFile);
    char line[1024];
    int n = 0, ok = 1;
    while (fgets(line, sizeof(line), in)) {
        int island, when, first, last, used = 0;
        if (strncmp(line, "track=", 6) || sscanf(line + 6, "%d %d %d %d %n", &island, &when, &first, &last, &used) != 4 || !used) { fputs(line, f); continue; }
        char file[ADELINE_MAX_PATH], from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH], name[32];
        snprintf(file, sizeof(file), "%s", line + 6 + used);
        Trim(file);
        if (Absolute(file)) snprintf(from, sizeof(from), "%s", file);
        else GetResPath(from, ADELINE_MAX_PATH, file);
        snprintf(name, sizeof(name), "STORY_TRACK%d.TXT", ++n);
        GetCfgPath(to, ADELINE_MAX_PATH, name);
        FILE *ti = fopen(from, "r"), *to_f = ti ? fopen(to, "w") : NULL;
        if (!ti || !to_f) { Log_Warn("[racegame] Story Mode: %s could not be copied to %s", from, to); ok = 0; }
        else {
            CopyResolved(ti, to_f);
            fprintf(to_f, "# the camera's view: 0 inside the car, 1 just behind, 2 further back\ncamera=%d\n", s_camera);
            // (the story's difficulty, over the track's own: a race against opponents has the levels' numbers -- else it is nothing)
            fprintf(to_f, "# the story's difficulty (Story Mode): %s\ndifficulty=%d\n", s_levelName[s_storyLevel], s_storyLevel);
        }
        if (ti) fclose(ti);
        if (to_f) fclose(to_f);
        fprintf(f, "track=%d %d %d %d %s\n", island, when, first, last, to);
    }
    fclose(in);
    fclose(f);
    return ok;
}

// Story Mode from the main menu: its code first when RACEGAME.TXT asks one (once a run), then New story or Continue (with a story kept).
// RACEGAME_STORY_NEW or RACEGAME_STORY_CONTINUE, the story's set loaded; 0 back.
// Player 2's game, Zoe, in Story Mode with two players (LBA2_STORY_ZOE): no lobby -- it waits for player 1's game to send the story
// (RaceNet_TakeStoryLoad: its save, as player 1 entered a scene or as this game joined), puts it in current.lba and goes on with it as
// Continue does, Story Mode's set loaded. Later loads are taken in the game (RACEMOD.CPP StoryTwo). The session ended: quit.
static S32 StoryZoePage(void) {
    s_storyZoe = 1;
    S32 padDir;
    PageLoopStart(&padDir);
    Log_Info("[racegame] two players: this game is Zoe's -- waiting for player 1's story");
    for (;;) {
        ManageTime();
        MyGetInput();
        if (RaceNet_Error()[0] || !RaceNet_On()) { AsciiMode = FALSE; return RG_ID_QUIT; }
        char load[RACENET_STORY_PATH], cur[ADELINE_MAX_PATH], path[ADELINE_MAX_PATH];
        int cube = -1;
        if (RaceNet_TakeStoryLoad(load, sizeof(load), &cube)) {
            GetSavePath(cur, ADELINE_MAX_PATH, CURRENTSAVE_FILENAME);
            if (!CopyWhole(load, cur)) { Log_Warn("[racegame] two players: player 1's story %s could not be put in %s", load, cur); continue; }
            if (!StoryResolved(path)) { AsciiMode = FALSE; return RG_ID_QUIT; }
            RaceMod_LoadFile(path);
            s_storyOn = 1;
            s_raceSp = -1; s_raceOver = 0; s_raceCar = NULL; s_raceWatch[0] = 0; s_raceLevel = -1;
            Log_Info("[racegame] two players: Zoe joins the story at scene %d (%s)", cube, load);
            AsciiMode = FALSE;
            Page(NULL, 0);
            return RACEGAME_STORY_CONTINUE;
        }
        Page(NULL, 0);
        Text(UI_CENTER_X, 220 + UI_VCENTER_OFS, "You are Zoe", RG_ORANGE);
        Text(UI_CENTER_X, 270 + UI_VCENTER_OFS, "Waiting for Twinsen's story", RG_GREY);
        Present();
    }
}

static S32 StoryMode(void) {
    if (!s_story || !s_storyFile[0]) return 0;
    // (the code, story_code=, is New story's alone: the demo is open to all, and Continue goes on with whichever story is kept)
    const int saved = HasStorySave();
    s_storyLoadable = IsExistSavedGame() > 0;
    ReadSettings();
    s_storyMenu[0] = (U16)(saved ? 3 : 1);
    const int rows = RG_STORY_TWO_ON ? 7 : 6;
    s_storyMenu[1] = (U16)rows;
    s_storyMenu[2] = 298;
    s_storyMenu[3] = 0;
    SetRow(s_storyMenu, 0, RG_ID_BACK);
    SetRow(s_storyMenu, 1, RG_ID_STORY_DEMO);
    SetRow(s_storyMenu, 2, RG_ID_STORY_NEW);
    SetRow(s_storyMenu, 3, RG_ID_STORY_CONTINUE);
    SetRow(s_storyMenu, 4, RG_ID_STORY_LOAD);
    SetRow(s_storyMenu, 5, RG_ID_STORY_LEVEL);
    if (RG_STORY_TWO_ON) SetRow(s_storyMenu, 6, RG_ID_STORY_TWO);
    for (;;) {
        // (the title and the line under the rows kept clear of them however many there are)
        Page("Story Mode", 298 - (56 * rows) / 2 - 50);
        // (the line just under the rows' last, where its letters fit whole on the screen: under six rows on a 480-tall one they ran off
        // its bottom, so it is left out there)
        const S32 under = 298 - (50 * rows + 6 * (rows - 1)) / 2 + (rows - 1) * 56 + 25 + 14 + UI_VCENTER_OFS;
        if (under + 30 <= (S32)ModeDesiredY) Text(UI_CENTER_X, under, "Win the islands' races to unlock cars", RG_GREY);
        const S32 select = Menu(s_storyMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        // (the story's difficulty: its page, then back here -- the row says the level chosen)
        if (select == RG_ID_STORY_LEVEL) { LevelPage(1); s_storyMenu[0] = 5; continue; }
        // (Load Save: the game's own list of saves -- the autosave among them -- as its Load menu shows it; a save chosen is loaded as
        // that menu loads it, with the story's set: after a game over the player had only Continue, the story's own last scene, the user
        // 2026-11-28)
        if (select == RG_ID_STORY_LOAD) {
            if (!ChoosePlayerName(41, FALSE, FALSE)) { s_storyMenu[0] = 4; continue; }
            char path[ADELINE_MAX_PATH];
            if (!StoryResolved(path)) { s_storyMenu[0] = 4; continue; }
            RaceMod_LoadFile(path);
            s_storyOn = 1;
            s_storyDemo = 0;
            s_raceSp = -1; s_raceOver = 0; s_raceCar = NULL; s_raceWatch[0] = 0; s_raceLevel = -1;
            Log_Info("[racegame] Story Mode: a save loaded, %s (%s)", GamePathname, path);
            Page(NULL, 0);
            return RACEGAME_STORY_LOAD;
        }
        // (two players: player 2's game started on its half or screen, as Zoe -- then New story or Continue as with one)
        if (select == RG_ID_STORY_TWO) {
            if (!(s_storyTwo && RaceNet_Local()) && LocalPage(1)) s_storyTwo = 1;
            s_storyMenu[0] = (U16)(saved ? 3 : 1);
            continue;
        }
        if (select != RG_ID_STORY_NEW && select != RG_ID_STORY_CONTINUE && select != RG_ID_STORY_DEMO) continue;
        // (New story: its code first, when RACEGAME.TXT asks one -- once a run)
        if (select == RG_ID_STORY_NEW && s_storyCode[0] && !s_storyOpen) {
            if (!CodePage("Story Mode", s_storyCode)) { s_storyMenu[0] = 2; continue; }
            s_storyOpen = 1;
        }
        // (a new story or the demo: its difficulty first -- the one chosen last first; Esc there is Story Mode's page again)
        if ((select == RG_ID_STORY_NEW || select == RG_ID_STORY_DEMO) && LevelPage(1) < 0) { s_storyMenu[0] = (U16)(select == RG_ID_STORY_DEMO ? 1 : 2); continue; }
        s_storyDemo = select == RG_ID_STORY_DEMO;
        if (select == RG_ID_STORY_CONTINUE) {
            char cur[ADELINE_MAX_PATH], story[ADELINE_MAX_PATH];
            GetSavePath(cur, ADELINE_MAX_PATH, CURRENTSAVE_FILENAME);
            StorySave(story);
            // (a story's save cut short or damaged: said, and the current save left as it is)
            extern S32 LoadGameCheckFile(const char *path);
            extern void ShowSaveDamaged(void);
            if (!LoadGameCheckFile(story)) { ShowSaveDamaged(); s_storyMenu[0] = 3; continue; }
            if (!CopyWhole(story, cur)) { Log_Warn("[racegame] the story: %s could not be put in %s", story, cur); continue; }
        }
        char path[ADELINE_MAX_PATH];
        if (!StoryResolved(path)) continue;
        RaceMod_LoadFile(path);
        s_storyOn = 1;
        s_raceSp = -1; s_raceOver = 0; s_raceCar = NULL; s_raceWatch[0] = 0; s_raceLevel = -1;
        Log_Info("[racegame] Story Mode: %s (%s)", select == RG_ID_STORY_DEMO ? "the demo (Citadel Island)" : select == RG_ID_STORY_NEW ? "a new story" : "the story continued", path);
        Page(NULL, 0);
        return select == RG_ID_STORY_CONTINUE ? RACEGAME_STORY_CONTINUE : RACEGAME_STORY_NEW;
    }
}

// The car grid (Track select's): every car of the game, 7 by 7 a page, each drawn small -- once, as its page opens, kept (s_thumb) -- the
// one chosen large on the right, turning as the car page's do, its name and its stats under it. The arrows (or a pad) go through the
// cars, a row up and down, page to page past the ends; Page up and Page down a page; Enter (or a click on the car chosen, or its big
// box) takes it, Esc goes back. The car taken (its place in s_grid), or -1. Letters typed look for a car by its name and Tab (or a click
// on the line that says so) goes through the cars strongest in a stat: GridFilter.
#define RG_GRID_COLS 7
#define RG_GRID_ROWS 7
#define RG_GRID_PAGE (RG_GRID_COLS * RG_GRID_ROWS)
#define RG_CELL_W 44
#define RG_CELL_H 40
#define RG_THUMB_BETA 3456                  // the small cars' turn: three quarters from the front
static U8 s_thumb[RG_GRID_PAGE][RG_CELL_W * RG_CELL_H];
static int s_thumbPage = -1;                // the page s_thumb holds (-1: none) ...
static S32 s_thumbX = 0, s_thumbY = 0;      // ... drawn with its grid here

// The cars the grid shows (the user, 2026-10-30: "Let's add some filters on the car select dialog to let a user find a car easier, perhaps
// a name search, or filtering by stats"): those with the letters typed anywhere in their names, and with a stat chosen those with
// RG_FILTER_STARS or more of it, the strongest first. A letter or a stat that would leave no car isn't taken: the view is never empty.
#define RG_GRID_FILTERS 4
#define RG_FILTER_STARS 3.5
#define RG_FIND_MAX 24
#define RG_FIND_SAID_MS 1500                // ("No car called ..." said this long)
static const char *const s_gridFilterName[RG_GRID_FILTERS] = {"All cars", "Acceleration", "Top speed", "Handling"};
static int s_gridView[RG_MAX_GRID], s_nbGridView = 0;
static int NameHas(const char *name, const char *find) {
    for (; *name; name++) {
        size_t k = 0;
        while (find[k] && tolower((unsigned char)name[k]) == find[k]) k++;
        if (!find[k]) return 1;
    }
    return !find[0];
}
// (the view changed: the car chosen kept if it is still in it, else the first; the small cars drawn again)
static void GridViewChanged(int car, int *sel, int *pages, const char *find, int stat);
static int GridFilter(const char *find, int stat) {
    int view[RG_MAX_GRID], n = 0;
    for (int i = 0; i < s_nbGrid; i++) {
        if ((!NameHas(s_grid[i].Name, find) && !NameHas(RaceTx_Line(s_grid[i].Name), find)) || (stat && s_grid[i].Stars[stat - 1] < RG_FILTER_STARS)) continue;
        // (the strongest first; cars as strong in the grid's order)
        int at = n++;
        for (; stat && at > 0 && s_grid[view[at - 1]].Stars[stat - 1] < s_grid[i].Stars[stat - 1]; at--) view[at] = view[at - 1];
        view[at] = i;
    }
    if (!n) return 0;
    memcpy(s_gridView, view, n * sizeof(view[0]));
    s_nbGridView = n;
    return 1;
}

static void GridViewChanged(int car, int *sel, int *pages, const char *find, int stat) {
    *sel = 0;
    for (int i = 0; i < s_nbGridView; i++) if (s_gridView[i] == car) *sel = i;
    *pages = (s_nbGridView + RG_GRID_PAGE - 1) / RG_GRID_PAGE;
    s_thumbPage = -1;
    Log_Info("[racegame] the car grid: \"%s\", %s: %d cars", find, s_gridFilterName[stat], s_nbGridView);
}

// The page's small cars drawn into s_thumb: each measured in the car page's box (RaceMod_DrawBody keeps it), its cell's backdrop put
// back and shaded, the car drawn in it, a car still locked dimmed.
static void GridThumbs(int page, S32 gx, S32 gy, S32 cx, S32 oy) {
    const clock_t start = clock();
    int drawn = 0;
    for (int k = 0; k < RG_GRID_PAGE; k++) {
        const int idx = page * RG_GRID_PAGE + k;
        if (idx >= s_nbGridView) break;
        const T_RG_CAR *c = &s_grid[s_gridView[idx]];
        const S32 x = gx + (k % RG_GRID_COLS) * RG_CELL_W, y = gy + (k / RG_GRID_COLS) * RG_CELL_H;
        if (c->Body >= 0) RaceMod_DrawBody(cx - 228, 132 + oy, cx + 228, RG_CAR_BOTTOM - 2 + oy, c->Body, 0, 1, c->Anim);
        CopyBlock(x, y, x + RG_CELL_W - 1, y + RG_CELL_H - 1, Screen, x, y, Log);
        ShadeBoxBlk(x, y, x + RG_CELL_W - 1, y + RG_CELL_H - 1, MENU_SHADE_LVL);
        if (c->Body >= 0) { RaceMod_DrawBody(x + 2, y + 2, x + RG_CELL_W - 3, y + RG_CELL_H - 3, c->Body, RG_THUMB_BETA, 0, c->Anim); drawn++; }
        if (Locked(c)) ShadeBoxBlk(x + 1, y + 1, x + RG_CELL_W - 2, y + RG_CELL_H - 2, 10);
        for (S32 r = 0; r < RG_CELL_H; r++) memcpy(&s_thumb[k][r * RG_CELL_W], (U8 *)Log + TabOffLine[y + r] + x, RG_CELL_W);
    }
    s_thumbPage = page; s_thumbX = gx; s_thumbY = gy;
    Log_Info("[racegame] the car grid: page %d, %d cars drawn small in %d ms", page + 1, drawn, (int)((clock() - start) * 1000 / CLOCKS_PER_SEC));
}

// A frame two pixels wide inside (x0, y0)-(x1, y1).
static void FrameBox(S32 x0, S32 y0, S32 x1, S32 y1, U8 colour) {
    for (S32 x = x0; x <= x1; x++) { Plot(x, y0, colour, 2); Plot(x, y1 - 1, colour, 2); }
    for (S32 y = y0; y <= y1; y++) { Plot(x0, y, colour, 2); Plot(x1 - 1, y, colour, 2); }
}

// A car page with a time limit, online: asked each frame, it says when time is up, s_pageLeft the seconds it has left. The car it is on is taken
static int (*s_pageOver)(void) = NULL;
static int s_pageLeft = 0;

static int GridPage(const char *what, int trial) {
    if (s_nbGrid <= 0) return -1;
    // (the car chosen last, by its name; one that can't be taken for this -- the pumpkin F1 still locked -- the first that can)
    ReadSettings();
    if (s_gridCarName[0])
        for (int i = 0; i < s_nbGrid; i++) if (!strcmp(s_grid[i].Name, s_gridCarName)) { s_gridCar = i; break; }
    int sel = s_gridCar >= 0 && s_gridCar < s_nbGrid ? s_gridCar : 0;
    if (!TakenFor(&s_grid[sel], trial)) {
        sel = 0;
        while (sel + 1 < s_nbGrid && !TakenFor(&s_grid[sel], trial)) sel++;
    }
    char find[RG_FIND_MAX + 1] = "", refused[RG_FIND_MAX + 2] = "";
    int stat = 0;
    S32 refusedAt = 0;
    GridFilter(find, stat);
    int pages = (s_nbGridView + RG_GRID_PAGE - 1) / RG_GRID_PAGE;
    S32 padDir;
    PageLoopStart(&padDir);
    // (the backdrop may not be the one the small cars were drawn on: a race's, a window resized)
    s_thumbPage = -1;
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    int chosen = -2, was = -1;
    S32 start = TimerRefHR, codeKey = MyKey, findKey = MyKey;
    char typed[5] = "";
    s_allCarsAt = 0;
    Log_Info("[racegame] the car grid: %d cars on %d page(s), %s chosen", s_nbGrid, pages, s_grid[sel].Name);
    while (chosen == -2) {
        ManageTime();
        MyGetInput();
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; s_thumbPage = -1; }
        if (s_pageOver && s_pageOver()) chosen = TakenFor(&s_grid[s_gridView[sel]], trial) ? s_gridView[sel] : -1;
        // (every car unlocked: the small cars drawn again, none dimmed)
        if (AllCarsCode(&codeKey, typed)) s_thumbPage = -1;
        // (a key struck, as CodePage's: a letter or -- with some typed -- a space for the name looked for, Backspace one back, Tab the next stat)
        const S32 key = MyKey;
        const int letter = key >= K_A && key <= K_Z, typing = letter || (key == K_SPACE && find[0]);
        int nextStat = 0;
        if (key != findKey) {
            findKey = key;
            const int car = s_gridView[sel];
            const size_t n = strlen(find);
            if (typing && n < RG_FIND_MAX) {
                find[n] = letter ? (char)('a' + (key - K_A)) : ' ';
                find[n + 1] = 0;
                if (GridFilter(find, stat)) GridViewChanged(car, &sel, &pages, find, stat);
                else {
                    snprintf(refused, sizeof(refused), "%s", find);
                    refusedAt = TimerRefHR;
                    find[n] = 0;
                }
            } else if (key == K_BACKSPACE && n > 0) {
                find[n - 1] = 0;
                GridFilter(find, stat);
                GridViewChanged(car, &sel, &pages, find, stat);
            } else if (key == K_TAB) nextStat = 1;
        }
        // the layout: the grid on the left, the car chosen on the right
        // (the stats' labels in the menus' font are about 200 wide: the panel takes half the canvas, the grid the other half)
        const S32 gx = cx - 314, gy = 50 + oy, gx1 = gx + RG_GRID_COLS * RG_CELL_W, gy1 = gy + RG_GRID_ROWS * RG_CELL_H;
        const S32 px0 = cx + 4, px1 = cx + 316, py0 = 46 + oy, py1 = 198 + oy, pcx = (px0 + px1) / 2;
        S32 dx, dy;
        if (!typing && Nav(&padDir, &dx, &dy)) {
            if (dx) sel = ((sel + dx) % s_nbGridView + s_nbGridView) % s_nbGridView;
            else sel = GridUpDown(sel, dy, s_nbGridView, RG_GRID_COLS);
        } else if (MyKey == K_PAGE_DOWN || MyKey == K_PAGE_UP) {
            const int page = ((sel / RG_GRID_PAGE + (MyKey == K_PAGE_DOWN ? 1 : -1)) % pages + pages) % pages;
            sel = page * RG_GRID_PAGE + sel % RG_GRID_PAGE;
            if (sel >= s_nbGridView) sel = s_nbGridView - 1;
            InitWaitNoKey();
        }
        // (the mouse: a click on a car chooses it, on the car chosen -- or its big box -- takes it; the right button back)
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        int take = 0;
        if (click == 2) chosen = -1;
        else if (click == 1 && mx >= gx && mx < gx1 && my >= gy && my < gy1) {
            const int idx = (sel / RG_GRID_PAGE) * RG_GRID_PAGE + (int)((my - gy) / RG_CELL_H) * RG_GRID_COLS + (int)((mx - gx) / RG_CELL_W);
            if (idx < s_nbGridView) { if (idx == sel) take = 1; else sel = idx; }
        } else if (click == 1 && mx >= px0 && mx <= px1 && my >= py0 && my <= py1) take = 1;
        else if (click == 1 && mx >= px0 && mx <= px1 && my >= gy1 + 30 && my <= gy1 + 66) nextStat = 1;
        if (nextStat) {
            // (the next stat with a car to show: all cars always has, the letters having left one)
            const int car = s_gridView[sel];
            do stat = (stat + 1) % RG_GRID_FILTERS; while (!GridFilter(find, stat));
            GridViewChanged(car, &sel, &pages, find, stat);
        }
        if (s_gridView[sel] != was) { was = s_gridView[sel]; start = TimerRefHR; }
        const T_RG_CAR *c = &s_grid[s_gridView[sel]];
        const int page = sel / RG_GRID_PAGE;
        // (the car chosen measured first, in the car page's box, under the backdrop drawn next; then the page's small cars when it is new)
        RaceMod_DrawBody(cx - 228, 132 + oy, cx + 228, RG_CAR_BOTTOM - 2 + oy, c->Body, 0, 1, c->Anim);
        if (page != s_thumbPage || gx != s_thumbX || gy != s_thumbY) GridThumbs(page, gx, gy, cx, oy);
        // the page: the backdrop, the header, the grid
        CopyScreen(Screen, Log);
        char header[96];
        if (s_pageOver) snprintf(header, sizeof(header), T("Choose your car: %d s"), s_pageLeft);
        else snprintf(header, sizeof(header), T("Choose your car for %s"), what);
        // (the header over the menu picture's title: a shaded strip under it)
        ShadeBoxBlk(cx - 318, 4 + oy, cx + 316, 38 + oy, MENU_SHADE_LVL);
        Text(cx, 8 + oy, header, RG_ORANGE);
        ShadeBoxBlk(gx - 4, gy - 4, gx1 + 3, gy1 + 3, MENU_SHADE_LVL);
        for (int k = 0; k < RG_GRID_PAGE && page * RG_GRID_PAGE + k < s_nbGridView; k++) {
            const S32 x = gx + (k % RG_GRID_COLS) * RG_CELL_W, y = gy + (k / RG_GRID_COLS) * RG_CELL_H;
            for (S32 r = 0; r < RG_CELL_H; r++) memcpy((U8 *)Log + TabOffLine[y + r] + x, &s_thumb[k][r * RG_CELL_W], RG_CELL_W);
        }
        DrawCadre(gx - 4, gy - 4, gx1 + 3, gy1 + 3, ALL_ANGLES);
        {
            const int k = sel % RG_GRID_PAGE;
            const S32 x = gx + (k % RG_GRID_COLS) * RG_CELL_W, y = gy + (k / RG_GRID_COLS) * RG_CELL_H;
            FrameBox(x, y, x + RG_CELL_W - 1, y + RG_CELL_H - 1, RG_ORANGE);
        }
        char text[256], line[96];
        snprintf(line, sizeof(line), T("Page %d of %d"), page + 1, pages);
        Text((gx + gx1) / 2, gy1 + 10, line, RG_GREY);
        // (under it what is looked for, and beside it the stat)
        if (s_allCarsAt && TimerRefHR - s_allCarsAt < RG_ALL_CARS_MS) TextRoom((gx + gx1) / 2, gy1 + 36, gx1 - gx, "All cars unlocked", RG_ORANGE);
        else if (refused[0] && TimerRefHR - refusedAt < RG_FIND_SAID_MS) {
            snprintf(line, sizeof(line), T("No car called %s"), refused);
            TextRoom((gx + gx1) / 2, gy1 + 36, gx1 - gx, line, RG_ORANGE);
        } else if (find[0]) {
            snprintf(line, sizeof(line), T("Name: %s"), find);
            TextRoom((gx + gx1) / 2, gy1 + 36, gx1 - gx, line, LBAWHITE);
        } else TextRoom((gx + gx1) / 2, gy1 + 36, gx1 - gx, "Type a name to search", RG_GREY);
        snprintf(line, sizeof(line), T("Tab: %s"), T(s_gridFilterName[stat]));
        TextRoom(pcx, gy1 + 36, px1 - px0, line, stat ? LBAWHITE : RG_GREY);
        // the car chosen: turning in its box, dark and padlocked while it is locked, its name and stats under it
        const int locked = Locked(c), takeable = TakenFor(c, trial);
        ShadeBoxBlk(px0, py0, px1, py1, MENU_SHADE_LVL);
        RaceMod_DrawBody(px0 + 2, py0 + 2, px1 - 2, py1 - 2, c->Body, (S32)(((TimerRefHR - start) / 3 + 3072) & 4095), 0, c->Anim);
        if (!takeable) ShadeBoxBlk(px0 + 2, py0 + 2, px1 - 2, py1 - 2, locked ? 10 : 7);
        if (locked) {
            Padlock(pcx, (py0 + py1) / 2 - 32);
            TextFitted(pcx, py1 - 60, px1 - px0 - 20, c->Hint[0] ? c->Hint : "Win a race to unlock", RG_ORANGE);
        } else if (!takeable) Text(pcx, py1 - 36, "For time trials", RG_ORANGE);
        DrawCadre(px0, py0, px1, py1, ALL_ANGLES);
        snprintf(line, sizeof(line), T("%d of %d"), sel + 1, s_nbGridView);
        Label(text, line);
        TextAt(px1 - 10 - SizeFont(text), py0 + 6, text, RG_GREY);
        TextFitted(pcx, py1 + 6, px1 - px0 - 8, c->Name, takeable ? LBAWHITE : RG_GREY);
        if (c->Rated) StatsSized(pcx, py1 + 64, RG_STAT_LINE, c, 8, 18, 8);
        // the keys
        Text(cx, 404 + oy, "Arrows: car    Page up, down: page", RG_GREY);
        Text(cx, 440 + oy, takeable ? "Enter: race    Esc: back" : "Esc: back", RG_GREY);
        Present();
        if (chosen != -2) break;
        if (take && takeable) { WaitNoInput(); chosen = s_gridView[sel]; }
        else if (typing) {}
        else if (Confirmed()) { WaitNoInput(); if (takeable) chosen = s_gridView[sel]; }
        else if (Escaped()) {
            // (Esc: what is filtered let go first, then back)
            if (find[0] || stat) {
                const int car = s_gridView[sel];
                find[0] = 0; stat = 0;
                GridFilter(find, stat);
                GridViewChanged(car, &sel, &pages, find, stat);
                WaitNoInput();
            } else chosen = -1;
        }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    if (chosen >= 0) {
        s_gridCar = chosen;
        snprintf(s_gridCarName, sizeof(s_gridCarName), "%s", s_grid[chosen].Name);
        WriteSettings();
    }
    return chosen;
}


// A race's difficulty, on a track with levels: easy, medium or hard -- the one chosen last first -- kept for the next time. The level
// (0-2), or -1 for Back. `story`: the story's (s_storyLevel, every race of the story -- 2026-11-06), not the race game's.
static int LevelPage(int story) {
    int *const chosen = story ? &s_storyLevel : &s_level;
    s_levelMenu[0] = (U16)(1 + *chosen);
    s_levelMenu[1] = 4;
    s_levelMenu[2] = 280;
    s_levelMenu[3] = 0;
    SetRow(s_levelMenu, 0, RG_ID_BACK);
    SetRow(s_levelMenu, 1, RG_ID_EASY);
    SetRow(s_levelMenu, 2, RG_ID_MEDIUM);
    SetRow(s_levelMenu, 3, RG_ID_HARD);
    for (;;) {
        Page(story ? "Story difficulty" : "Difficulty", 280 - (56 * 4) / 2 - 50);
        // (what the levels do, under the rows -- every track's since 2026-11-06: opponents, not the Temple's monsters alone)
        Text(UI_CENTER_X, 400 + UI_VCENTER_OFS, "Easy: slower opponents, fewer items", RG_GREY);
        Text(UI_CENTER_X, 436 + UI_VCENTER_OFS, "Hard: quicker opponents, aimed attacks", RG_GREY);
        const S32 select = Menu(s_levelMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return -1; }
        if (select < RG_ID_EASY || select > RG_ID_HARD) continue;
        *chosen = select - RG_ID_EASY;
        WriteSettings();
        Log_Info("[racegame] %sdifficulty: %s", story ? "the story's " : "", s_levelName[*chosen]);
        return *chosen;
    }
}

// A time trial's laps: 1, 3, 5, 10 or endless (s_trialLaps, kept) -- a sprint's runs, from the start line to the finish and back to the
// start for the next (RACEMOD.CPP trial_runs=, SprintRunAgain). Non-zero: chosen; 0: Back or Esc.
static U16 s_lapsMenu[4 + 2 * 6];
static int LapsPage(int runs) {
    ReadSettings();
    s_lapsRuns = runs;
    s_lapsMenu[0] = 2;
    s_lapsMenu[1] = 6;
    s_lapsMenu[2] = 308;
    s_lapsMenu[3] = 0;
    SetRow(s_lapsMenu, 0, RG_ID_BACK);
    for (int r = 0; r < 5; r++) {
        SetRow(s_lapsMenu, r + 1, (U16)(RG_ID_LAPS_1 + r));
        if (s_trialLapsChoice[r] == s_trialLaps) s_lapsMenu[0] = (U16)(r + 1);
    }
    for (;;) {
        Page(runs ? "How many runs?" : "How many laps?", 92);
        const S32 select = Menu(s_lapsMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select < RG_ID_LAPS_1 || select > RG_ID_LAPS_ENDLESS) continue;
        s_trialLaps = s_trialLapsChoice[select - RG_ID_LAPS_1];
        WriteSettings();
        if (s_trialLaps) Log_Info("[racegame] the time trial: %d lap(s)", s_trialLaps);
        else Log_Info("[racegame] the time trial: endless, until the player stops");
        return 1;
    }
}

// A time trial's ghost to race (2026-10-25, the user: "To race a ghost, let's first have the user select the track, then Time Trial, then add
// a screen so they can choose to race a ghost, either their best time, or the easy/medium/hard ghost"): no ghost, the player's best lap
// (once there is one), or the game's Easy ghost -- its Medium once Easy is beaten, its Hard once Medium is, its Extreme once Hard is. The
// one chosen last first. The ghost (RACEMOD.CPP ghost=: 0, 1, 3, 4, 5, 7), or -1 for Back.
// "Other" (2026-10-26 -- the user: "update the "Race a ghost" screen so they can select a specific person's ghost relevant to the track
// they're about to drive. Let's add this as an "Other" option, that then lists all of the installed ghosts from other people relevant to
// that track"): OthersPage -- ghost=8, the file chosen.
//
// The other players' ghosts of a track (RACEMOD.CPP RaceMod_GhostOthers: each person's quickest, the quickest first), a row each, and
// "Import ghosts..." and "Share my ghosts..." under them -- the setup beside the game (Update\LBRA-Setup.exe) does those, its own window
// over the game's: a zip a friend shared, or .ghost files, into the user's GHOSTS; the player's own ghosts into a zip, under their name.
// The page drawn again when the GHOSTS folder changes (an import done while it waits). Non-zero: a ghost chosen (s_ghostOther).
static U32 s_othersSig = 0;
static S32 OthersChanged(void) {
    static S32 lastLook = 0;
    if ((S32)TimerRefHR - lastLook >= 0 && (S32)TimerRefHR - lastLook < 1000) return 0;
    lastLook = TimerRefHR;
    return RaceMod_GhostFolderSignature() != s_othersSig;
}
static int OthersPage(int sp) {
    static U16 menu[4 + 2 * 9];
    char exe[ADELINE_MAX_PATH], folder[ADELINE_MAX_PATH];
    GetResPath(exe, ADELINE_MAX_PATH, RG_UPDATER);
    RaceMod_GhostFolder(folder, sizeof(folder));
    AddDirIfNot(folder);
    const char *said = NULL;
    menu[0] = 1;
    for (;;) {
        s_othersSig = RaceMod_GhostFolderSignature();
        s_nbOthers = RaceMod_GhostOthers(s_sp[sp].Name, s_others, RG_OTHERS_SHOWN);
        int nb = 0;
        SetRow(menu, nb++, RG_ID_BACK);
        for (int k = 0; k < s_nbOthers; k++) SetRow(menu, nb++, (U16)(RG_ID_OTHER_FIRST + k));
        SetRow(menu, nb++, RG_ID_GHOST_IMPORT);
        SetRow(menu, nb++, RG_ID_GHOST_SHARE);
        // (the one chosen last first, when it is still there)
        if (menu[0] >= nb) menu[0] = 1;
        for (int k = 0; k < s_nbOthers; k++) if (!SDL_strcasecmp(s_others[k].Path, s_ghostOther) && menu[0] == 1) menu[0] = (U16)(1 + k);
        menu[1] = (U16)nb;
        menu[2] = (U16)(nb > 6 ? 270 : 250);
        menu[3] = 0;
        Page(NULL, 0);
        Text(UI_CENTER_X, 8 + UI_VCENTER_OFS, "Other people's ghosts", LBAWHITE);
        const S32 below = menu[2] + (nb * 56) / 2 + 8 + UI_VCENTER_OFS;
        const char *line = said ? said : !s_nbOthers ? "None of this track yet. Import a zip of ghosts a friend shared, or share yours." : NULL;
        if (line) Wrapped(UI_CENTER_X - 280, below, 560, RG_LINE, line, RG_GREY);
        MenuRedrawHook = OthersChanged;
        const S32 select = Menu(menu);
        MenuRedrawHook = NULL;
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select == RG_ID_GHOST_IMPORT || select == RG_ID_GHOST_SHARE) {
            const int import = select == RG_ID_GHOST_IMPORT;
            if (!RaceUpdate_Exists(exe)) said = "The game's folder has no setup to do that: install the game again.";
            else if (RaceUpdate_Tool(exe, import ? "--import-ghosts" : "--export-ghosts", folder))
                said = import ? "Choose the zip (or .ghost files) in the window that opened." : "Give your name and where to save the zip in the window that opened.";
            else said = "It couldn't be started.";
            continue;
        }
        if (select >= RG_ID_OTHER_FIRST && select < RG_ID_OTHER_FIRST + s_nbOthers) {
            const T_RACE_GHOST_OTHER *o = &s_others[select - RG_ID_OTHER_FIRST];
            snprintf(s_ghostOther, sizeof(s_ghostOther), "%s", o->Path);
            Log_Info("[racegame] %s's time trial: against %s's ghost (%.2f s, %s)", s_sp[sp].Name, o->Driver, o->Lap / 1000.0, o->Path);
            Page(NULL, 0);
            return 1;
        }
    }
}

static U16 s_ghostMenu[4 + 2 * 8];
static int GhostPage(int sp) {
    ReadSettings();
    S32 mine = 1;
    for (int k = 0; k < 5; k++) {
        char path[ADELINE_MAX_PATH];
        s_gpLap[k] = 0;
        RaceMod_GhostFind(s_sp[sp].Name, k == 0 ? 1 : k < 4 ? 2 + k : 7, path, sizeof(path), &s_gpLap[k], NULL, 0, k ? NULL : &mine, NULL, 0);
    }
    s_gpBeaten = s_beaten[sp];
    s_gpOwnName = OwnLapName(sp, s_gpLap[0], mine);
    s_gpOthers = RaceMod_GhostOthers(s_sp[sp].Name, s_others, RG_OTHERS_SHOWN);
    static const U16 ids[7] = {RG_ID_GHOST_NONE, RG_ID_GHOST_OWN, RG_ID_GHOST_EASY, RG_ID_GHOST_MEDIUM, RG_ID_GHOST_HARD, RG_ID_GHOST_EXTREME, RG_ID_GHOST_OTHER};
    static const int modes[7] = {0, 1, 3, 4, 5, 7, 8};
    static const char *const what[6] = {"no ghost", "against the player's best lap", "against the Easy ghost", "against the Medium ghost",
                                        "against the Hard ghost", "against the Extreme ghost"};
    // (eight rows, 50 high with 6 between: centred lower than the main menu's seven, the last just inside the 480-tall canvas)
    s_ghostMenu[1] = 8;
    s_ghostMenu[2] = 284;
    s_ghostMenu[3] = 0;
    SetRow(s_ghostMenu, 0, RG_ID_BACK);
    for (int r = 0; r < 7; r++) SetRow(s_ghostMenu, r + 1, ids[r]);
    // (the row chosen last, if it is there to choose -- else no ghost)
    s_ghostMenu[0] = 1;
    for (int r = 0; r < 7; r++) if (modes[r] == s_ghost && !RaceGame_RowDisabled(ids[r])) s_ghostMenu[0] = (U16)(r + 1);
    for (;;) {
        // (the header over the menu picture's title, in white -- orange was lost in the title's own orange letters, and a shaded strip
        // under it doesn't show over the picture)
        Page(NULL, 0);
        Text(UI_CENTER_X, 8 + UI_VCENTER_OFS, "Race a ghost", LBAWHITE);
        const S32 select = Menu(s_ghostMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return -1; }
        if (select == RG_ID_GHOST_OTHER) {
            // (another player's: chosen on its own page -- or Back, this page again)
            if (OthersPage(sp)) {
                s_ghost = 8;
                WriteSettings();
                return s_ghost;
            }
            s_gpOthers = RaceMod_GhostOthers(s_sp[sp].Name, s_others, RG_OTHERS_SHOWN);
            continue;
        }
        for (int r = 0; r < 6; r++)
            if (select == ids[r] && !RaceGame_RowDisabled(ids[r])) {
                s_ghost = modes[r];
                WriteSettings();
                Log_Info("[racegame] %s's time trial: %s", s_sp[sp].Name, what[r]);
                return s_ghost;
            }
    }
}

// RACEMOD.CPP: the game's ghost of `level` ("Easy", "Medium", "Hard", "Extreme") beaten on the race's track: kept, and the next opened.
// The levels it opens ("Medium", "Hard and Extreme", ...), or NULL when it opens none (Extreme, or beaten before).
const char *RaceGame_GhostBeaten(const char *level) {
    if (!RaceGame_On() || s_raceSp < 0 || s_raceSp >= s_nbSp || !level) return NULL;
    const int n = !strcmp(level, "Easy") ? 1 : !strcmp(level, "Medium") ? 2 : !strcmp(level, "Hard") ? 3 : !strcmp(level, "Extreme") ? 4 : 0;
    ReadSettings();
    if (!n || n <= s_beaten[s_raceSp]) return NULL;
    // (the levels open: Medium from 1, Hard from 2, Extreme from 3 -- a harder ghost's time beaten racing an easier one opens the ones
    // past it too)
    const int was = s_beaten[s_raceSp] < 3 ? s_beaten[s_raceSp] : 3, now = n < 3 ? n : 3;
    s_beaten[s_raceSp] = n;
    WriteSettings();
    static const char *const names[4] = {"", "Medium", "Hard", "Extreme"};
    static char opened[48];
    opened[0] = 0;
    for (int k = was + 1; k <= now; k++)
        snprintf(opened + strlen(opened), sizeof(opened) - strlen(opened), "%s%s", k == was + 1 ? "" : k == now ? " and " : ", ", names[k]);
    if (!opened[0]) return NULL;
    Log_Info("[racegame] %s: the %s ghost beaten%s%s%s", s_sp[s_raceSp].Name, level, opened ? ", " : "", opened ? opened : "", opened ? " open" : "");
    return opened;
}

void RaceGame_GhostChosen(int mode) {
    if (!RaceGame_On()) return;
    ReadSettings();
    s_ghost = mode;
    WriteSettings();
}

// RACEMOD.CPP: the race's track's game's ghosts beaten so far: 0 none, 1 Easy .. 4 Extreme (0 outside the race game).
int RaceGame_GhostBeatenLevel(void) {
    if (!RaceGame_On() || s_raceSp < 0 || s_raceSp >= s_nbSp) return 0;
    ReadSettings();
    return s_beaten[s_raceSp];
}

// A special's race or time trial; then (a race on a track with levels) its difficulty, or (a time trial) its ghost; then the car -- Esc
// there back to the difficulty or the ghost. Non-zero: the race is set up.
static int ModePage(int sp) {
    if (s_onlinePick) return OnlinePick(sp);
    s_modeMenu[0] = (U16)(s_lastTrial ? 2 : 1);
    s_modeMenu[1] = 3;
    s_modeMenu[2] = 280;
    s_modeMenu[3] = 0;
    SetRow(s_modeMenu, 0, RG_ID_BACK);
    SetRow(s_modeMenu, 1, RG_ID_RACE);
    SetRow(s_modeMenu, 2, RG_ID_TRIAL);
    for (;;) {
        Page(s_sp[sp].Name, 128);
        const S32 select = Menu(s_modeMenu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select != RG_ID_RACE && select != RG_ID_TRIAL) continue;
        const int trial = select == RG_ID_TRIAL;
        s_lastTrial = trial;
        // (a race on a track with levels: its difficulty first; then the car; then a race's qualifying lap, or none -- Esc on the
        // qualifying page is the car page again, Esc on the car page the difficulty again)
        int lapsChosen = 0;
        for (;;) {
            int level = -1;
            if (!trial && s_sp[sp].Levels && (level = LevelPage(0)) < 0) break;
            // (a time trial: its laps -- a sprint's runs -- then the ghost to race; Esc on the car page is the ghost page again, Esc there
            // the laps page)
            if (trial && !lapsChosen && !(lapsChosen = LapsPage(s_sp[sp].Sprint))) break;
            if (trial && GhostPage(sp) < 0) {
                lapsChosen = 0;
                continue;
            }
            // (a special's car page -- its own few cars, one at a time -- or Track select's car grid, every car: 2026-10-22)
            const char *what = trial ? T("a time trial") : T("a race");
            int car;
            while ((car = s_sp[sp].Track ? GridPage(what, trial) : CarPage(what, trial)) >= 0 && !QualifyingPage(sp, trial)) {}
            if (car >= 0) { if (StartRace(sp, trial, s_sp[sp].Track ? &s_grid[car] : &s_cars[car], level)) return 1; break; }
            if (level < 0 && !trial) break;
        }
    }
}

// The Specials page's code (special_lock=; the user, 2026-11-02: "If a user types 0000 whilst on the specials menu let's unlock the Thanksgiving track"), watched while its menu
// waits (MenuRedrawHook): the first special still locked, for good once typed, its cars with it.
static S32 s_spKeyWas = 0;
static char s_spTyped[8];
static int s_spOpened = -1;
static S32 SpecialCodeTyped(void) {
    for (int k = 0; k < s_nbSpecials; k++) {
        const T_RG_SPECIAL *sp = &s_sp[s_spIndex[k]];
        if (!SpecialLocked(s_spIndex[k])) continue;
        if (!CodeTyped(&s_spKeyWas, s_spTyped, sp->Code)) return 0;
        char cars[32];
        snprintf(cars, sizeof(cars), "%scars", sp->Id);
        AddUnlocked(sp->Id);
        AddUnlocked(cars);
        WriteSettings();
        s_spOpened = k;
        Log_Info("[racegame] Specials: the code typed, %s unlocked", sp->Name);
        return 1;
    }
    return 0;
}

static void Plot(S32 x, S32 y, U8 colour, S32 size);

// A strip hanging from the foot of a row, clear of its words (special_lock='s banner: the user, 2026-11-02: "perhaps we could temporarily put a 'Under development' banner over it"): gold, its ends hazard stripes.
void RaceGame_RowOver(S32 num, S32 x, S32 y) {
    if (!s_on || num < RG_ID_SPECIAL || num >= RG_ID_SPECIAL + s_nbSpecials) return;
    const T_RG_SPECIAL *sp = &s_sp[s_spIndex[num - RG_ID_SPECIAL]];
    if (!sp->Banner[0]) return;
    static U8 gold = 0, black = 0;
    static const U8 *paletteWas = NULL;
    const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
    if (pal != paletteWas) { paletteWas = pal; gold = NearestColour(235, 185, 60); black = NearestColour(0, 0, 0); }
    const S32 w = 244, h = 24, x0 = x - w / 2, y0 = y + 15, stripes = 18;
    for (S32 dy = 0; dy < h; dy++)
        for (S32 dx = 0; dx < w; dx++) {
            const int end = dx < stripes || dx >= w - stripes;
            Plot(x0 + dx, y0 + dy, end && ((dx + dy) / 6) % 2 ? black : gold, 1);
        }
    SmallText(x, y0 - 2, sp->Banner, black, 0);
    // (static: a moving box is wiped from the picture after its frame, and the row isn't drawn again till the cursor moves -- the banner flashed, the user, 2026-11-02)
    BoxStaticAdd(x0, y0, x0 + w, y0 + h);
}

static int SpecialsPage(void) {
    if (s_nbSpecials <= 0) return 0;
    int last = 0;
    for (int k = 0; k < s_nbSpecials; k++) if (s_spIndex[k] == s_lastSp && !SpecialLocked(s_spIndex[k])) last = k;
    s_spMenu[0] = (U16)(1 + last);
    s_spMenu[1] = (U16)(1 + s_nbSpecials);
    s_spMenu[2] = 280;
    s_spMenu[3] = 0;
    SetRow(s_spMenu, 0, RG_ID_BACK);
    for (int i = 0; i < s_nbSpecials; i++) SetRow(s_spMenu, 1 + i, (U16)(RG_ID_SPECIAL + i));
    int opened = 0;
    s_spTyped[0] = 0; s_spKeyWas = 0;
    for (;;) {
        Page("Specials", 280 - (56 * (1 + s_nbSpecials)) / 2 - 50);
        // (just unlocked: the cursor on its row, and the page says so)
        if (s_spOpened >= 0) { s_spMenu[0] = (U16)(1 + s_spOpened); s_spOpened = -1; opened = 1; }
        if (opened) SmallText(UI_CENTER_X, 280 + (56 * (1 + s_nbSpecials)) / 2 + 40 + UI_VCENTER_OFS, "Unlocked", RG_ORANGE, 0);
        MenuRedrawHook = SpecialCodeTyped;
        const S32 select = Menu(s_spMenu);
        MenuRedrawHook = NULL;
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select < RG_ID_SPECIAL || select >= RG_ID_SPECIAL + s_nbSpecials) continue;
        if (SpecialLocked(s_spIndex[select - RG_ID_SPECIAL])) continue;
        s_lastSp = s_spIndex[select - RG_ID_SPECIAL];
        if (ModePage(s_lastSp)) return 1;
    }
}

// ---- the congratulations ------------------------------------------------------------------------------------------------------------

// A pixel block of the page (Log), clipped to the screen.
static void Plot(S32 x, S32 y, U8 colour, S32 size) {
    for (S32 dy = 0; dy < size; dy++)
        for (S32 dx = 0; dx < size; dx++) {
            const S32 px = x + dx, py = y + dy;
            if (px >= 0 && py >= 0 && px < (S32)ModeDesiredX && py < (S32)ModeDesiredY) ((U8 *)Log)[TabOffLine[py] + px] = colour;
        }
}

// A padlock centred on (cx, cy), in gold with the menus' dark shadow: its shackle (a thick ring's upper half and its legs), its body and
// its keyhole. Drawn straight into the page, as the stars are.
static void Padlock(S32 cx, S32 cy) {
    static U8 gold = 0, dark = 0, shadow = 0;
    static const U8 *paletteWas = NULL;
    const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
    if (pal != paletteWas) {
        paletteWas = pal;
        gold = NearestColour(235, 185, 60);
        dark = NearestColour(70, 45, 15);
        shadow = NearestColour(0, 0, 0);
    }
    const S32 halfW = 22, top = cy - 4, bottom = cy + 26, ringY = top, outer = 17, inner = 10;
    for (int pass = 0; pass < 2; pass++) {
        const S32 off = pass ? 0 : 3;
        const U8 c = pass ? gold : shadow;
        for (S32 dy = -outer; dy <= bottom - cy; dy++)
            for (S32 dx = -halfW; dx <= halfW; dx++) {
                const S32 y = cy + dy;
                // (the body)
                int in = y >= top && y <= bottom;
                // (the shackle: the ring's upper half over the body, its legs down into it)
                const S32 ry = y - ringY, d2 = dx * dx + ry * ry;
                if (!in && ry <= 0 && d2 <= outer * outer && d2 >= inner * inner) in = 1;
                if (in) Plot(cx + dx + off, y + off, c, 1);
            }
    }
    // the keyhole
    for (S32 dy = -4; dy <= 4; dy++)
        for (S32 dx = -4; dx <= 4; dx++)
            if (dx * dx + dy * dy <= 16) Plot(cx + dx, top + 11 + dy, dark, 1);
    for (S32 dy = 0; dy < 10; dy++) Plot(cx - 1, top + 13 + dy, dark, 3);
}

// Fireworks over the page (2026-10-20 -- the user: "Let's also add some on screen fireworks to accompany the firework.mp3 sound"): rockets
// rising from the foot of the screen with a spark of a trail, bursting near their top into a ring of sparks that fly out, fall, fade
// through their colour's shades and twinkle out -- red, gold, green, blue, violet, orange or white, the menus' palette's nearest. Drawn
// into the page (Log) like the stars, a few pixels each.
#define RG_FW_SPARKS 640
#define RG_FW_ROCKETS 8
#define RG_FW_KINDS 7
#define RG_FW_SHADES 4
typedef struct { float X, Y, VX, VY; S32 Born, Life; U8 Kind, On; } T_RG_SPARK;
typedef struct { float X, Y, VX, VY, Top; U8 Kind, On; } T_RG_ROCKET;
static T_RG_SPARK s_spark[RG_FW_SPARKS];
static T_RG_ROCKET s_rocket[RG_FW_ROCKETS];
static U8 s_fwShade[RG_FW_KINDS][RG_FW_SHADES];
static U32 s_fwSeed = 1;

static float FwRandom(void) {
    s_fwSeed = s_fwSeed * 1664525u + 1013904223u;
    return (float)(s_fwSeed >> 8) / 16777216.0f;
}

static void FwColours(void) {
    static const U8 *paletteWas = NULL;
    const U8 *pal = PtrPalNormal ? PtrPalNormal : PtrPal;
    if (pal == paletteWas) return;
    paletteWas = pal;
    static const int rgb[RG_FW_KINDS][3] = {{255, 70, 50}, {255, 205, 60}, {90, 255, 110}, {100, 165, 255}, {215, 110, 255}, {255, 140, 30}, {255, 255, 255}};
    // (dimmed no further than this: the menu picture's night is a dark violet, and a spark dimmer still came out in its colours, lost in it)
    static const float level[RG_FW_SHADES] = {1.0f, 0.88f, 0.74f, 0.6f};
    for (int k = 0; k < RG_FW_KINDS; k++)
        for (int l = 0; l < RG_FW_SHADES; l++)
            s_fwShade[k][l] = NearestColour((int)(rgb[k][0] * level[l]), (int)(rgb[k][1] * level[l]), (int)(rgb[k][2] * level[l]));
}

// A rocket off the foot of the screen, in its left or right third (the car's box is in the middle), to burst two fifths to nine tenths of
// the way up.
static void FwLaunch(void) {
    static int left = 0;
    for (int i = 0; i < RG_FW_ROCKETS; i++) {
        T_RG_ROCKET *r = &s_rocket[i];
        if (r->On) continue;
        const float w = (float)ModeDesiredX, h = (float)ModeDesiredY, across = 0.04f + 0.24f * FwRandom();
        left = !left;
        r->X = w * (left ? across : 1 - across);
        r->Y = h + 4;
        r->VX = (FwRandom() - 0.5f) * 0.05f;
        r->VY = -(0.42f + 0.16f * FwRandom()) * h / 480;
        r->Top = h * (0.1f + 0.5f * FwRandom());
        r->Kind = (U8)(FwRandom() * RG_FW_KINDS) % RG_FW_KINDS;
        r->On = 1;
        return;
    }
}

// A burst where a rocket got to: a ring of sparks flying out, a few of them white.
static void FwBurst(const T_RG_ROCKET *r, S32 now) {
    const int n = 60 + (int)(FwRandom() * 36);
    const float speed = (0.13f + 0.08f * FwRandom()) * (float)ModeDesiredY / 480;
    for (int k = 0, i = 0; k < n && i < RG_FW_SPARKS; i++) {
        T_RG_SPARK *p = &s_spark[i];
        if (p->On) continue;
        const float a = 6.2831853f * (k + FwRandom() * 0.6f) / n, v = speed * (0.55f + 0.45f * FwRandom());
        p->X = r->X; p->Y = r->Y;
        p->VX = cosf(a) * v; p->VY = sinf(a) * v;
        p->Born = now; p->Life = 900 + (S32)(FwRandom() * 700);
        p->Kind = FwRandom() < 0.12f ? (U8)(RG_FW_KINDS - 1) : r->Kind;
        p->On = 1;
        k++;
    }
}

// The rockets and the sparks `dt` ms on: rising (slowing) and bursting, flying out (slowing) and falling.
static void FwStep(S32 now, S32 dt) {
    const float g = 0.00030f * (float)ModeDesiredY / 480;
    for (int i = 0; i < RG_FW_ROCKETS; i++) {
        T_RG_ROCKET *r = &s_rocket[i];
        if (!r->On) continue;
        r->VY += g * dt;
        r->X += r->VX * dt; r->Y += r->VY * dt;
        if (r->Y <= r->Top || r->VY >= -0.05f) { FwBurst(r, now); r->On = 0; }
    }
    const float drag = 1 - 0.0011f * dt;
    for (int i = 0; i < RG_FW_SPARKS; i++) {
        T_RG_SPARK *p = &s_spark[i];
        if (!p->On) continue;
        if (now - p->Born >= p->Life) { p->On = 0; continue; }
        p->VX *= drag; p->VY = p->VY * drag + g * 0.4f * dt;
        p->X += p->VX * dt; p->Y += p->VY * dt;
    }
}

static void FwDraw(S32 now) {
    for (int i = 0; i < RG_FW_ROCKETS; i++) {
        const T_RG_ROCKET *r = &s_rocket[i];
        if (!r->On) continue;
        // (its head white, a trail of gold sparks under it)
        Plot((S32)r->X - 1, (S32)r->Y - 1, s_fwShade[RG_FW_KINDS - 1][0], 3);
        for (int k = 1; k <= 5; k++)
            if (FwRandom() < 0.8f) Plot((S32)(r->X - r->VX * k * 10 + (FwRandom() - 0.5f) * 3), (S32)(r->Y - r->VY * k * 10), s_fwShade[1][k < 3 ? k - 1 : 3], 1 + (k < 3));
    }
    for (int i = 0; i < RG_FW_SPARKS; i++) {
        const T_RG_SPARK *p = &s_spark[i];
        if (!p->On) continue;
        const float age = (float)(now - p->Born) / p->Life;
        // (bright for half its life, then a shade darker in steps -- twinkling out over its last third)
        if (age > 0.66f && FwRandom() < 0.4f) continue;
        const int shade = age < 0.5f ? 0 : age < 0.68f ? 1 : age < 0.84f ? 2 : 3;
        Plot((S32)p->X - (age < 0.2f), (S32)p->Y - (age < 0.2f), s_fwShade[p->Kind][shade], age < 0.2f ? 3 : age < 0.6f ? 2 : 1);
        // (and a streak behind it, a shade darker)
        const int tail = shade + 1 < RG_FW_SHADES ? shade + 1 : RG_FW_SHADES - 1;
        Plot((S32)(p->X - p->VX * 18), (S32)(p->Y - p->VY * 18), s_fwShade[p->Kind][tail], 1);
    }
}

// The congratulations for a car a race has just unlocked (the user, 2026-10-20: "play this sound E:\dump\LBAAssembler\sounds\firework.mp3
// and play a congratulations message on screen featuring the F1 Pumpkin car, with a message saying they've unlocked the pumpkin for use
// in time trials"): on the menu's own picture (the Halloween night the race game opens on -- not the race's scene, its display and its
// last message left in it, which the menu after a race has behind it) fireworks, "Congratulations!", the car turning in its box, the race
// won and the car unlocked -- RACESOUNDS/FIREWORK.WAV playing. Enter, Esc or a click (after a moment: the keys the race was driven with
// aren't taken for it) or the sound's end and a little more: the menu, its backdrop as it was.
#define RG_CELEBRATE_LEAST 9000             // shown this long at least ...
#define RG_CELEBRATE_MOST 32000             // ... and at most (the fireworks sound and RG_CELEBRATE_AFTER: 30 s)
#define RG_CELEBRATE_AFTER 1500
#define RG_CELEBRATE_ARMED 800              // the keys taken from this far in
static void CelebratePage(int car) {
    if (car < 0 || car >= s_nbCars) return;
    const T_RG_CAR *c = &s_cars[car];
    Page(NULL, 0);
    BoxUpdate();
    ManageTime();
    InitWaitNoKey();
    InitWaitNoInput(I_JOY | I_FIRE | I_MENUS | I_ACTION);
    AsciiMode = TRUE;
    s_clickWas = Click & 3;
    FwColours();
    memset(s_spark, 0, sizeof(s_spark));
    memset(s_rocket, 0, sizeof(s_rocket));
    s_fwSeed = (U32)time(NULL) * 2654435761u + 1;
    // (the menu's picture in the backdrop's place -- the backdrop kept, and put back after)
    const size_t screenBytes = (size_t)TabOffLine[1] * (size_t)ModeDesiredY;
    U8 *backdrop = (U8 *)malloc(screenBytes);
    if (backdrop) memcpy(backdrop, Screen, screenBytes);
    char picture[ADELINE_MAX_PATH];
    GetResPath(picture, ADELINE_MAX_PATH, SCREEN_HQR_NAME);
    Image_LoadStretched(picture, Screen, PCR_MENU);
    int refitted = 0;
    S32 soundMs = 0;
    const U32 sound = RaceMod_PlaySound("FIREWORK.WAV", &soundMs);
    S32 length = soundMs + RG_CELEBRATE_AFTER;
    if (length < RG_CELEBRATE_LEAST) length = RG_CELEBRATE_LEAST;
    if (length > RG_CELEBRATE_MOST) length = RG_CELEBRATE_MOST;
    const S32 start = TimerRefHR;
    S32 last = start, nextLaunch = start + 150;
    int salvo = 3, done = 0, frames = 0;
    S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    char won[160], line1[160], line2[160];
    snprintf(won, sizeof(won), T("You won the %s race!"), s_raceSp >= 0 && s_raceSp < s_nbSp ? T(s_sp[s_raceSp].Name) : "");
    if (s_raceSp < 0 || s_raceSp >= s_nbSp) snprintf(won, sizeof(won), "You won the race!");
    snprintf(line1, sizeof(line1), T("%s is unlocked"), T(c->Name));
    snprintf(line2, sizeof(line2), c->TrialOnly ? T("for your time trials!") : T("for your races!"));
    Log_Info("[racegame] congratulations: %s (%s %s), fireworks for %.1f s%s", won, line1, line2, length / 1000.0,
             sound == 0xFFFFFFFF ? ", no sound" : "");
    while (!done) {
        ManageTime();
        MyGetInput();
        // (the window resized: the picture again at the new size -- the backdrop made again after, not the one kept)
        if (Refitted()) {
            cx = UI_CENTER_X; oy = UI_VCENTER_OFS; FwColours();
            Image_LoadStretched(picture, Screen, PCR_MENU);
            refitted = 1;
        }
        const S32 now = TimerRefHR;
        S32 dt = now - last;
        if (dt < 0) dt = 0;
        if (dt > 250) dt = 250;
        last = now;
        // the rockets: a salvo of four, then one every half second or so (now and then two), none over the last two seconds
        if (now - start < length - 2000 && now >= nextLaunch) {
            FwLaunch();
            if (FwRandom() < 0.3f) FwLaunch();
            nextLaunch = now + (salvo > 0 ? 150 + (S32)(FwRandom() * 150) : 280 + (S32)(FwRandom() * 480));
            if (salvo > 0) salvo--;
        }
        // (in steps of a 60th of a second at most, however long the frame took: the sparks fly as far in a slow frame as in quick ones)
        for (S32 done = 0; done < dt;) {
            const S32 step = dt - done > 16 ? 16 : dt - done;
            done += step;
            FwStep(now - dt + done, step);
        }
        frames++;
        // (laid out as the car page is, under the picture's title: the header, the box, the words under it)
        const S32 x0 = cx - 175, x1 = cx + 175, y0 = 130 + oy, y1 = 280 + oy;
        // (the car measured first, under the backdrop: RaceMod_DrawBody)
        RaceMod_DrawBody(x0 + 2, y0 + 2, x1 - 2, y1 - 2, c->Body, 0, 1, c->Anim);
        // the page: the picture, the fireworks over its night sky, the car in its box, the words
        CopyScreen(Screen, Log);
        FwDraw(now);
        Text(cx, y0 - 34, "Congratulations!", RG_ORANGE);
        ShadeBoxBlk(x0, y0, x1, y1, MENU_SHADE_LVL);
        RaceMod_DrawBody(x0 + 2, y0 + 2, x1 - 2, y1 - 2, c->Body, (S32)(((now - start) / 3 + 3072) & 4095), 0, c->Anim);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        TextFitted(cx, y1 + 6, (S32)ModeDesiredX - 40, won, LBAWHITE);
        Text(cx, y1 + 66, line1, RG_ORANGE);
        Text(cx, y1 + 92, line2, RG_ORANGE);
        Text(cx, y1 + 150, "Enter: continue", RG_GREY);
        Present();
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        if (now - start >= length) done = 1;
        else if (now - start >= RG_CELEBRATE_ARMED && (click || Confirmed() || Escaped())) { WaitNoInput(); done = 1; }
    }
    RaceMod_StopSound(sound);
    // (the menu's backdrop as it was -- or, the window resized meanwhile, made again at its size)
    if (refitted) Menu_RepaintAfterWindowFit();
    else if (backdrop) memcpy(Screen, backdrop, screenBytes);
    free(backdrop);
    AsciiMode = FALSE;
    InitWaitNoKey();
    Page(NULL, 0);
    Log_Info("[racegame] congratulations over after %.1f s (%d frames)", (TimerRefHR - start) / 1000.0, frames);
}

// The main menu's Quit asked again (2026-10-30, the user: "Add a confirmation if a user selects "Quit" via the menu, to confirm they want
// to exit the game. Clicking the x on the window should not trigger a confirmation": the window's X doesn't come through here). No first,
// so that Enter pressed twice doesn't leave the game. Non-zero: quit; 0: No or Esc.
static U16 s_quitMenu[4 + 2 * 2];
static U16 s_onlineMenu[4 + 2 * 4];
static U16 s_localMenu[4 + 2 * 4];
static U16 s_screenMenu[4 + 2 * (RG_SCREENS + 1)];
// ---- online races (NETRACE.CPP) --------------------------------------------------------------------------------------------------------

// A line typed in: letters, digits, what an address has, Backspace, Ctrl+V. Non-zero: Enter
#define RG_TYPED_MAX 119
#define RG_LOBBY_ROW 34                     // the lobby: a line's height
#define RG_LOBBY_ROWS 5                     // the players it lists
#define RG_VOTE_MS 30000                    // a round: how long the vote lasts ...
#define RG_CARS_MS 60000                    // ... and the choice of cars (the user, 2026-11-01: "each user gets 60 seconds to select a car")
#define RG_GRID_SHOWN_MS 6000               // ... and the grid is shown
#define RG_CHAT_SHOWN 4                     // the lobby's chat: the lines shown ...
#define RG_CHAT_LINE 18                     // ... their height
// The letter a key types (0: none), on a page that takes typing
static int TypedChar(S32 key, SDL_Keymod mod, int address) {
    if (key >= K_A && key <= K_Z) return (mod & SDL_KMOD_SHIFT ? 'A' : 'a') + (int)(key - K_A);
    if (key >= K_1 && key <= K_9) return '1' + (int)(key - K_1);
    if (key == K_0) return '0';
    if (key >= K_NUMPAD_1 && key <= K_NUMPAD_9) return '1' + (int)(key - K_NUMPAD_1);
    if (key == K_NUMPAD_0) return '0';
    if (key == SDL_SCANCODE_PERIOD || key == K_NUMPAD_PERIOD) return '.';
    if (address && key == SDL_SCANCODE_SEMICOLON) return ':';
    if (address && key == SDL_SCANCODE_LEFTBRACKET) return '[';
    if (address && key == SDL_SCANCODE_RIGHTBRACKET) return ']';
    if (key == K_MOINS) return '-';
    return 0;
}

static int TypePage(const char *what, const char *hint, char *value, int size, int address, int mayBeEmpty = 0) {
    S32 padDir;
    PageLoopStart(&padDir);
    int n = (int)strlen(value), result = -1;
    if (size > RG_TYPED_MAX + 1) size = RG_TYPED_MAX + 1;
    S32 lastKey = 0, cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
    // (the keyboard's own characters, as typed: KEYBOARD.CPP TypedText -- every one, punctuation too, however fast. Once any has come
    // that way the polled key no longer types, or a letter went in twice; a key put in by the control harness, with no text events,
    // still types through the poll as before. LBRA issue #9)
    int typedEvents = 0;
    TypedText_Start();
    while (result < 0) {
        ManageTime();
        MyGetInput();
        if (Refitted()) { cx = UI_CENTER_X; oy = UI_VCENTER_OFS; }
        char typed[64];
        for (S32 got = TypedText_Take(typed, sizeof(typed)), i = 0; i < got; i++) {
            typedEvents = 1;
            const char t = typed[i];
            if (t == '') { if (n > 0) value[--n] = 0; continue; }
            // (an address: its letters, digits and . : [ ] - only, no spaces; words: anything printable, no space to begin with)
            if (address ? !(isalnum((unsigned char)t) || strchr(".:[]-", t)) : (t == ' ' && !n)) continue;
            if (n < size - 1) { value[n++] = t; value[n] = 0; }
        }
        const S32 key = MyKey;
        if (key != lastKey) {
            lastKey = key;
            const SDL_Keymod mod = SDL_GetModState();
            int c = typedEvents ? 0 : TypedChar(key, mod, address);
            if (!c && !typedEvents && !address && key == K_SPACE && n) c = ' ';
            if ((mod & SDL_KMOD_CTRL) && key == K_V) {
                // (an address sent in a chat: no spaces; words keep theirs, a line break a space)
                if (char *pasted = SDL_GetClipboardText()) {
                    for (const char *s = pasted; *s && n < size - 1; s++)
                        if (!isspace((unsigned char)*s)) { if ((unsigned char)*s >= 32 && (unsigned char)*s < 127) value[n++] = *s; }
                        else if (!address && n && value[n - 1] != ' ') value[n++] = ' ';
                    value[n] = 0;
                    SDL_free(pasted);
                }
            }
            else if (c && n < size - 1) { value[n++] = (char)c; value[n] = 0; }
            else if (!typedEvents && key == K_BACKSPACE && n > 0) value[--n] = 0;
        }
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        // (a bug report's words run to more than a line: room for four)
        const S32 x0 = cx - 270, x1 = cx + 270, y0 = 150 + oy, y1 = (size > 64 ? 400 : 352) + oy;
        Page(NULL, 0);
        ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        Text(cx, y0 + 14, what, RG_ORANGE);
        // (a prompt wider than the box comes down in smaller letters, on as many lines as it takes: at this size it ran out of both sides of it, the user's picture, 2026-11-02)
        char wide[128];
        Label(wide, hint);
        S32 under = 0;
        if (SizeFont(wide) > x1 - x0 - 32) under = (Wrapped(x0 + 24, y0 + 48, x1 - x0 - 48, RG_LINE, hint, LBAWHITE) - 1) * RG_LINE;
        else Text(cx, y0 + 52, hint, LBAWHITE);
        if (size > 64) Wrapped(x0 + 24, y0 + 86 + under, x1 - x0 - 48, RG_LINE, value, LBAWHITE);
        else Text(cx, y0 + 96 + under, value, LBAWHITE);
        Text(cx, y1 - 38, "Enter: go on    Esc: back", RG_GREY);
        Present();
        if (click == 2 || Escaped()) result = 0;
        // (Enter only: Space is a letter here)
        else if (MenuPad_Input() & I_RETURN || MyKey == K_ENTER || MyKey == K_NUMPAD_ENTER || MenuPad_Accept()) { WaitNoInput(); if (n || mayBeEmpty) result = 1; }
    }
    TypedText_Stop();
    AsciiMode = FALSE;
    Page(NULL, 0);
    return result;
}

// What the player must read, a line or several (split by \n): Enter or Esc goes on
#define RG_SAY_LINE 34
#define RG_SAY_LINES 8
#define RG_SAY_WIDE 38                      // characters to a line of the box in the big font: longer ones broken at a space
// What the player must read, and Enter or Esc to answer: 1 Enter, 0 Esc
static int AskPage(const char *what, const char *line, const char *keys) {
    int answer = 1;
    char copy[480];
    Log_Info("[racegame] %s: %s", what, line);
    // (the line in the game's language before it is cut into the box's lines)
    snprintf(copy, sizeof(copy), "%s", RaceTx_Line(line));
    const char *lines[RG_SAY_LINES];
    int nbLines = 0;
    for (char *s = copy; s && nbLines < RG_SAY_LINES;) {
        lines[nbLines++] = s;
        char *cut = strchr(s, '\n');
        const size_t len = cut ? (size_t)(cut - s) : strlen(s);
        if (len > RG_SAY_WIDE) {
            char *space = s + RG_SAY_WIDE;
            while (space > s && *space != ' ') space--;
            if (space > s) cut = space;
        }
        if (cut) *cut++ = 0;
        s = cut;
    }
    S32 padDir;
    PageLoopStart(&padDir);
    for (;;) {
        ManageTime();
        MyGetInput();
        const S32 high = nbLines > 2 ? 130 + nbLines * RG_SAY_LINE : 160;
        const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, x0 = cx - 290, x1 = cx + 290, y0 = 250 - high / 2 + oy, y1 = y0 + high;
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        Page(NULL, 0);
        ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        Text(cx, y0 + 14, what, RG_ORANGE);
        for (int i = 0; i < nbLines; i++) Text(cx, y0 + (nbLines > 2 ? 54 : 62) + i * RG_SAY_LINE, lines[i], LBAWHITE);
        Text(cx, y1 - 38, keys, RG_GREY);
        Present();
        if (click == 2 || Escaped()) { answer = 0; WaitNoInput(); break; }
        if (Confirmed()) { WaitNoInput(); break; }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    return answer;
}

static void SayPage(const char *what, const char *line) { AskPage(what, line, "Enter: go on"); }

// The player's name, the address last joined and the port hosted on: ONLINE.TXT in the user's folder
static char s_netName[RACENET_NAME + 1] = "", s_netAddress[64] = "", s_netPassword[64] = "", s_netPort[8] = "";
static const T_RG_CAR *s_netCar = NULL;     // the car chosen for online races (none: Twinsen's)
static int s_netSp = -1, s_onlineLaps = 3;
static int s_netQualify = 1;                // the host's: a qualifying lap, or a grid dealt at random

static void ReadOnline(void) {
    char path[ADELINE_MAX_PATH], line[128];
    GetCfgPath(path, ADELINE_MAX_PATH, "ONLINE.TXT");
    if (FILE *f = fopen(path, "r")) {
        while (fgets(line, sizeof(line), f)) {
            line[strcspn(line, "\r\n")] = 0;
            if (!strncmp(line, "name=", 5)) snprintf(s_netName, sizeof(s_netName), "%s", line + 5);
            else if (!strncmp(line, "address=", 8)) snprintf(s_netAddress, sizeof(s_netAddress), "%s", line + 8);
            else if (!strncmp(line, "port=", 5)) snprintf(s_netPort, sizeof(s_netPort), "%s", line + 5);
            else if (!strncmp(line, "laps=", 5)) s_onlineLaps = atoi(line + 5) > 0 ? atoi(line + 5) : 3;
            else if (!strncmp(line, "qualifying=", 11)) s_netQualify = atoi(line + 11) != 0;
        }
        fclose(f);
    }
    if (!s_netName[0]) {
        const char *user = getenv("USERNAME");
        snprintf(s_netName, sizeof(s_netName), "%s", user && user[0] ? user : "Twinsen");
    }
}

// What this game has to have in common with the others': the tracks and the cars -- this menu's file, every race file. It comes from the build that made them, so two
// games with the same key drive the same roads and draw the same cars, whatever else differs between their builds. The version is only to tell people.
static uint32_t HashFile(uint32_t h, const char *file) {
    char path[ADELINE_MAX_PATH];
    GetResPath(path, ADELINE_MAX_PATH, file);
    FILE *f = fopen(path, "rb");
    if (!f) return h;
    for (int c = fgetc(f); c != EOF; c = fgetc(f)) h = (h ^ (uint8_t)c) * 16777619u;
    fclose(f);
    return h;
}

static void IdentifyGame(void) {
    uint32_t h = HashFile(2166136261u, "RACEGAME.TXT");
    for (int i = 0; i < s_nbSp; i++) { h = HashFile(h, s_sp[i].Race); h = HashFile(h, s_sp[i].Trial); }
    char path[ADELINE_MAX_PATH], line[128], version[32] = "(this build)";
    GetResPath(path, ADELINE_MAX_PATH, "Update/install.json");
    if (FILE *f = fopen(path, "r")) {
        while (fgets(line, sizeof(line), f)) {
            char *at = strstr(line, "\"version\"");
            if (!at || !(at = strchr(at + 9, '"'))) continue;
            char *end = strchr(++at, '"');
            if (end) { *end = 0; snprintf(version, sizeof(version), "%s", at); }
        }
        fclose(f);
    }
    // (and its shared tracks: two games' keys differ by them -- RACEGAME.TXT's shared= lines and their race files -- and a player turned away
    // is told the other's version, which then says so)
    if (s_nbShared > 0) {
        const size_t used = strlen(version);
        snprintf(version + used, sizeof(version) - used, " +%d shared", s_nbShared);
    }
    RaceNet_SetGame(h, version);
    Log_Info("[racegame] online: this game is %s, key %08x", version, (unsigned)h);
}

static void WriteOnline(void) {
    char path[ADELINE_MAX_PATH];
    GetCfgPath(path, ADELINE_MAX_PATH, "ONLINE.TXT");
    if (FILE *f = fopen(path, "w")) {
        fprintf(f, "name=%s\naddress=%s\nport=%s\nlaps=%d\nqualifying=%d\n", s_netName, s_netAddress, s_netPort, s_onlineLaps, s_netQualify);
        fclose(f);
    }
}

// Track select's ModePage while the host picks: the laps and their car
static int OnlinePick(int sp) {
    if (!s_sp[sp].Sprint && !LapsPage(0)) return 0;
    const int car = s_sp[sp].Track ? GridPage("an online race", 1) : CarPage("an online race", 1);
    if (car < 0) return 0;
    s_netCar = s_sp[sp].Track ? &s_grid[car] : &s_cars[car];
    s_netSp = sp;
    s_onlineLaps = s_trialLaps > 0 ? s_trialLaps : 3;
    return 1;
}

static int StartOnline(int sp, int laps, int qualifying) {
    const int kept = s_trialLaps;
    s_trialLaps = laps;
    s_onlineRace = 1;
    s_onlineQual = qualifying;
    RaceNet_InRace(1);
    const int started = StartRace(sp, 1, s_netCar, -1);
    s_onlineRace = s_onlineQual = 0;
    s_trialLaps = kept;
    return started;
}

// ---- two players at one PC ---------------------------------------------------------------------------------------------------------------
//
// Two copies of the game, each in its own window, racing as an online race does over this PC's own network: the engine has one camera, one screen buffer and one
// hero, all globals, and this leaves it so. The first game moves into its half of the screen (or its own screen) and starts the second, which joins by itself
// (LBA2_PLAYER2), has its own saves, is silent, and never takes the keyboard's focus. The second player has a pad if there is one for them, and W A S D on the
// keyboard either way (RaceGame_SharedKeys); the first has the arrows, and a pad with two of them.
#define RG_LOCAL_PORT 21998
#define RG_LOCAL_MAX_W 1280                 // the picture's size at most: two games drawing a big one each is a lot for a software renderer ...
#define RG_LOCAL_MAX_H 720
#define RG_LOCAL_MIN_H 480                  // ... and at least: the pages are laid out for this height
static SDL_Window *s_localWindow = NULL;    // the first game's window, moved: where to put it back
static SDL_Rect s_localWas;
static int s_localWasFull = 0;
static U32 s_localResW = 0, s_localResH = 0;
static S32 s_localIgnoredFocus = 0;         // the focus rule before the two games: given back with the window

// The picture's size for a window of w x h: its shape, within the limits
static void LocalPicture(int w, int h, int *rw, int *rh) {
    double s = 1;
    if (h * s > RG_LOCAL_MAX_H) s = (double)RG_LOCAL_MAX_H / h;
    if (w * s > RG_LOCAL_MAX_W) s = (double)RG_LOCAL_MAX_W / w;
    if (h * s < RG_LOCAL_MIN_H) s = (double)RG_LOCAL_MIN_H / h;
    // (a width the engine takes: Res_ValidateDimensions)
    *rw = (int)(w * s) & ~7;
    if (*rw > RES_MAX_W) *rw = RES_MAX_W;
    *rh = (int)(h * s) & ~1;
}

static void LocalEnd(void) {
    if (!s_localWindow) return;
    SDL_SetWindowBordered(s_localWindow, true);
    // (the picture first: a switch sets the window to its size)
    if (s_localResW && Res_Switch(s_localResW, s_localResH)) Menu_RepaintAfterWindowFit();
    SDL_SetWindowSize(s_localWindow, s_localWas.w, s_localWas.h);
    SDL_SetWindowPosition(s_localWindow, s_localWas.x, s_localWas.y);
    if (s_localWasFull) SDL_SetWindowFullscreen(s_localWindow, true);
    Joystick_UsePad(0);
    // (alone again, the window in the background does as the player chose: PauseOnFocusLoss)
    FocusPause_PadsInBackground(FOCUS_PADS_TWO_PLAYERS, 0);
    Timer_SetIgnoreFocus(s_localIgnoredFocus);
    s_localWindow = NULL;
    Log_Info("[racegame] two players: this window put back");
}

// The two rectangles taken: the second game started, this one moved. Non-zero: both ready
// (tests: Story Mode with two players started from the console -- `storytwo` -- as the Story Mode page's Two players row does, but with
// no windows moved: hosting at this PC and player 2's game started as Zoe at `x,y,w,h` (LBA2_P2_HEADLESS: headless). Non-zero: started)
int RaceGame_StoryTwoTest(int x, int y, int w, int h) {
    IdentifyGame();
    if (!RaceNet_HostLocal("Player 1", RG_LOCAL_PORT)) { Log_Warn("[racegame] tests: two players: %s", RaceNet_Error()); return 0; }
    char folder[ADELINE_MAX_PATH], from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
    GetCfgPath(folder, ADELINE_MAX_PATH, "Player2");
    SDL_CreateDirectory(folder);
    static const char *const kept[] = {"lba2.cfg", "RACEGAME_SETTINGS.TXT"};
    for (size_t i = 0; i < sizeof(kept) / sizeof(kept[0]); i++) {
        GetCfgPath(from, ADELINE_MAX_PATH, kept[i]);
        snprintf(to, sizeof(to), "%s/%s", folder, kept[i]);
        SDL_CopyFile(from, to);
    }
    RaceNet_SpawnStory(1);
    const int ok = RaceNet_SpawnPlayer2(RG_LOCAL_PORT, folder, x, y, w, h, w & ~7, h & ~1, 0, 1);
    RaceNet_SpawnStory(0);
    if (!ok) { Log_Warn("[racegame] tests: two players: %s", RaceNet_Error()); RaceNet_Stop(); return 0; }
    s_storyTwo = 1;
    s_storyOn = 1;
    Log_Info("[racegame] tests: Story Mode with two players -- player 2's game started as Zoe");
    return 1;
}

static int LocalStart(const SDL_Rect *oneWhole, const SDL_Rect *twoWhole) {
    SDL_Rect oneAt = *oneWhole, twoAt = *twoWhole;
    const SDL_Rect *one = &oneAt, *two = &twoAt;
    int pads = 0;
    SDL_JoystickID *ids = SDL_GetGamepads(&pads);
    SDL_free(ids);
    if (const char *test = getenv("LBA2_LOCAL_PADS")) pads = atoi(test);
    int windows = 0;
    SDL_Window **list = SDL_GetWindows(&windows);
    SDL_Window *window = list && windows > 0 ? list[0] : NULL;
    SDL_free(list);
    if (!window) return 0;
    // (in window mode each keeps its title bar, to be moved by: the user, 2026-11-01, "Our split screen view in window mode has no title bar to
    // be able to relocate it with". The bars take their height out of the two halves)
    const int titled = !(SDL_GetWindowFlags(window) & SDL_WINDOW_FULLSCREEN);
    if (titled) {
        int top = 0, left = 0, bottom = 0, right = 0;
        SDL_GetWindowBordersSize(window, &top, &left, &bottom, &right);
        if (top <= 0) top = 31;
        oneAt.y += top; oneAt.h -= top;
        twoAt.y += top; twoAt.h -= top;
    }
    IdentifyGame();
    if (!RaceNet_HostLocal("Player 1", RG_LOCAL_PORT)) { SayPage("Two players", RaceNet_Error()); return 0; }
    // (player 2's folder: this game's settings and unlocked cars, its own saves and log)
    char folder[ADELINE_MAX_PATH], from[ADELINE_MAX_PATH], to[ADELINE_MAX_PATH];
    GetCfgPath(folder, ADELINE_MAX_PATH, "Player2");
    SDL_CreateDirectory(folder);
    static const char *const kept[] = {"lba2.cfg", "RACEGAME_SETTINGS.TXT"};
    for (size_t i = 0; i < sizeof(kept) / sizeof(kept[0]); i++) {
        GetCfgPath(from, ADELINE_MAX_PATH, kept[i]);
        snprintf(to, sizeof(to), "%s/%s", folder, kept[i]);
        SDL_CopyFile(from, to);
    }
    int rw, rh;
    LocalPicture(two->w, two->h, &rw, &rh);
    // (with two pads each player has one; with one it is player 2's, and player 1 has the keyboard)
    if (!RaceNet_SpawnPlayer2(RG_LOCAL_PORT, folder, two->x, two->y, two->w, two->h, rw, rh, pads >= 2 ? 1 : 0, titled)) {
        SayPage("Two players", RaceNet_Error());
        RaceNet_Stop();
        return 0;
    }
    // this game: its place, its picture, and going on while the other window is the one clicked in
    SDL_GetWindowPosition(window, &s_localWas.x, &s_localWas.y);
    SDL_GetWindowSize(window, &s_localWas.w, &s_localWas.h);
    if (!s_localWindow) s_localIgnoredFocus = Timer_IgnoresFocus();
    s_localWindow = window;
    s_localResW = ModeDesiredX; s_localResH = ModeDesiredY;
    FocusPause_PadsInBackground(FOCUS_PADS_TWO_PLAYERS, 1);
    Timer_SetIgnoreFocus(1);
    s_localWasFull = (SDL_GetWindowFlags(window) & SDL_WINDOW_FULLSCREEN) != 0;
    if (s_localWasFull) SDL_SetWindowFullscreen(window, false);
    SDL_SetWindowBordered(window, titled != 0);
    SDL_SetWindowPosition(window, one->x, one->y);
    SDL_SetWindowSize(window, one->w, one->h);
    if (!getenv("LBA2_LOCAL_AREA")) SDL_RaiseWindow(window);
    LocalPicture(one->w, one->h, &rw, &rh);
    // (the menu's picture is the old size till it is made again)
    if (Res_Switch((U32)rw, (U32)rh)) Menu_RepaintAfterWindowFit();
    // (and a switch sets the window to the picture's size, smaller than its half or screen: Player 1's sat in a corner of a real screen, the user's three, 2026-10-31)
    SDL_SetWindowSize(window, one->w, one->h);
    SDL_SetWindowPosition(window, one->x, one->y);
    Page(NULL, 0);
    if (pads < 2) Joystick_UsePad(-1);
    return 1;
}

// A screen by where it is from the main one: two the same model tell a player nothing by name
static void ScreenName(char *out, size_t size, SDL_DisplayID id) {
    SDL_Rect r, m;
    SDL_zero(r);
    SDL_zero(m);
    SDL_GetDisplayBounds(id, &r);
    SDL_GetDisplayBounds(SDL_GetPrimaryDisplay(), &m);
    if (id == SDL_GetPrimaryDisplay()) { snprintf(out, size, T("Main, %dx%d"), r.w, r.h); return; }
    const int upDown = r.y + r.h / 2 < m.y ? -1 : r.y + r.h / 2 > m.y + m.h ? 1 : 0, leftRight = r.x + r.w / 2 < m.x ? -1 : r.x + r.w / 2 > m.x + m.w ? 1 : 0;
    // (where it is from the main one, a row of the table each: "Above left" is one phrase in every language)
    static const char *const where[3][3] = {{"Above left", "Above", "Above right"}, {"Left", "Other", "Right"}, {"Below left", "Below", "Below right"}};
    snprintf(out, size, "%s, %dx%d", T(where[upDown + 1][leftRight + 1]), r.w, r.h);
}

// Which screen a player is on: rows of the PC's screens. Its SDL_DisplayID, or 0
static SDL_DisplayID ScreenPage(const char *who, const SDL_DisplayID *ids, int count, SDL_DisplayID taken) {
    int rows = 0;
    SDL_DisplayID row[RG_SCREENS];
    SetRow(s_screenMenu, rows, RG_ID_ONLINE_BACK);
    for (int i = 0; i < count && rows < RG_SCREENS; i++) {
        if (ids[i] == taken) continue;
        ScreenName(s_screenName[rows], sizeof(s_screenName[0]), ids[i]);
        row[rows] = ids[i];
        SetRow(s_screenMenu, rows + 1, (U16)(RG_ID_SCREEN + rows));
        rows++;
    }
    s_screenMenu[0] = 1;
    s_screenMenu[1] = (U16)(rows + 1);
    s_screenMenu[2] = 280;
    s_screenMenu[3] = 0;
    for (;;) {
        Page(who, 128 - 28 * (rows > 3 ? rows - 3 : 0));
        const S32 select = Menu(s_screenMenu);
        if (select == RG_ID_ONLINE_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select >= RG_ID_SCREEN && select < RG_ID_SCREEN + rows) return row[select - RG_ID_SCREEN];
    }
}

static int LobbyPage(void);

// The keyboard shared, every input poll (INPUT.CPP MyGetInput). The second player's game gets its keys from Windows and reads them as the first player's are read;
// the first's leaves those keys alone (S would save the game, W is the action key). Enter's I_RETURN goes with the item key: the same key picks in the menus.
static int s_testKeys = -1;
void RaceGame_TestKeys(int down) { s_testKeys = down; }

// Before the game reads the keyboard: the first player's game, in a race, leaves the second player's keys alone
void RaceGame_KeysBefore(void) {
    if (s_localGuest > 0 || !RaceNet_Local() || s_gameMenus) return;
    // (player 2's keys as set -- INPUT_BINDINGS.H TwoKeys, Options > Controls, "Two players, one keyboard")
    for (int i = TWO_ROWS; i < TWO_KEYS; i++) {
        const U32 keys[2] = {TwoKeys[i].Key1, TwoKeys[i].Key2};
        for (int k = 0; k < 2; k++) {
            if (!keys[k] || keys[k] >= 256) continue;
            TabKeys[keys[k]] = 0;
            if (MyKey == (S32)keys[k]) MyKey = 0;
        }
    }
}

// One of player 1's keys at a shared keyboard (TwoKeys row 0-6) held -- and taken from the game, which reads it no other way
static int TwoHeld(int row) {
    int held = 0;
    const U32 keys[2] = {TwoKeys[row].Key1, TwoKeys[row].Key2};
    for (int k = 0; k < 2; k++) {
        if (!keys[k] || keys[k] >= 256) continue;
        if (TabKeys[keys[k]]) held = 1;
        TabKeys[keys[k]] = 0;
        if (MyKey == (S32)keys[k]) MyKey = 0;
    }
    return held;
}

void RaceGame_SharedKeys(void) {
    if (s_localGuest > 0) {
        const int down = s_testKeys >= 0 ? s_testKeys : RaceNet_SharedKeys();
        if (down & RACENET_KEY_UP) Input |= I_UP;
        if (down & RACENET_KEY_DOWN) Input |= I_DOWN;
        if (down & RACENET_KEY_LEFT) Input |= I_LEFT;
        if (down & RACENET_KEY_RIGHT) Input |= I_RIGHT;
        // (and the menus' steps: a press each and its repeat, as the first player's arrows -- added to Input after its no-repeat, a held arrow
        // stepped every pass on the race game's pages, and the game's own menus didn't move: the menu audit, 2026-11-26)
        MenuInput_Inject((down & RACENET_KEY_UP ? MENU_INPUT_UP : 0) | (down & RACENET_KEY_DOWN ? MENU_INPUT_DOWN : 0) |
                         (down & RACENET_KEY_LEFT ? MENU_INPUT_LEFT : 0) | (down & RACENET_KEY_RIGHT ? MENU_INPUT_RIGHT : 0));
        if (down & RACENET_KEY_ITEM) Input |= I_COMPORTEMENT | I_RETURN;
        if (down & RACENET_KEY_HANDBRAKE) Bindings_Inject(CAR_SLOT_HANDBRAKE);     // (RACEMOD.CPP HandbrakeKey)
        if (down & RACENET_KEY_VIEW) Bindings_Inject(CAR_SLOT_VIEW);
    }
    else if (RaceNet_Local()) {
        // (the first player, on the left of the screen, has the left of the keyboard in a race, the same keys as RaceNet_SharedKeys's other
        // side: a player's report, 2026-10-31, W A S D was the player on the right's. In the menus the arrows and Enter still work here:
        // the car grid's search is typed)
        // (player 1's keys as set: TwoKeys rows 0-6, Options > Controls)
        if (s_gameMenus) return;
        const int up = TwoHeld(TWO_ACCEL), down = TwoHeld(TWO_BRAKE), left = TwoHeld(TWO_LEFT), right = TwoHeld(TWO_RIGHT), item = TwoHeld(TWO_ITEM),
                  brake = TwoHeld(TWO_HANDBRAKE), view = TwoHeld(TWO_VIEW);
        Input &= ~(U32)(I_SAVE | I_ACTION_ALWAYS);
        if (up) Input |= I_UP;
        if (down) Input |= I_DOWN;
        if (left) Input |= I_LEFT;
        if (right) Input |= I_RIGHT;
        if (item) Input |= I_COMPORTEMENT;
        if (brake) Bindings_Inject(CAR_SLOT_HANDBRAKE);
        if (view) Bindings_Inject(CAR_SLOT_VIEW);
    }
}

// The first player's game has gone: the second's race is over, and its menu closes it (RaceGame_Menu)
S32 RaceGame_LocalGuest(void) { return s_localGuest > 0; }

S32 RaceGame_LocalAlone(void) {
    if (s_localGuest <= 0) return 0;
    s_raceOver = 1;
    return 1;
}

// Two players on this PC. Non-zero: a race is set up
static int LocalPage(int story) {
    if (!s_localMenu[1]) s_localMenu[0] = 1;
    s_localMenu[1] = 4;
    s_localMenu[2] = 280;
    s_localMenu[3] = 0;
    SetRow(s_localMenu, 0, RG_ID_ONLINE_BACK);
    SetRow(s_localMenu, 1, RG_ID_LOCAL_SIDE);
    SetRow(s_localMenu, 2, RG_ID_LOCAL_STACK);
    SetRow(s_localMenu, 3, RG_ID_LOCAL_SCREENS);
    for (;;) {
        Page("Two players", 128);
        const S32 select = Menu(s_localMenu);
        if (select == RG_ID_ONLINE_BACK || select == 1000) { Page(NULL, 0); return 0; }
        SDL_Rect one, two;
        int windows = 0;
        SDL_Window **list = SDL_GetWindows(&windows);
        SDL_DisplayID here = list && windows > 0 ? SDL_GetDisplayForWindow(list[0]) : 0;
        SDL_free(list);
        if (select == RG_ID_LOCAL_SCREENS) {
            int count = 0;
            SDL_DisplayID *ids = SDL_GetDisplays(&count);
            SDL_DisplayID a = 0, b = 0;
            if (count < 2) SayPage("Two players", "This PC has one screen");
            else if ((a = ScreenPage("The screen for player 1", ids, count, 0)) != 0) b = ScreenPage("The screen for player 2", ids, count, a);
            SDL_free(ids);
            if (!a || !b) continue;
            SDL_GetDisplayBounds(a, &one);
            SDL_GetDisplayBounds(b, &two);
        }
        else if (select == RG_ID_LOCAL_SIDE || select == RG_ID_LOCAL_STACK) {
            SDL_Rect all;
            if (!here || !SDL_GetDisplayUsableBounds(here, &all)) continue;
            // (a test on a PC someone is using: this part of the screen, not all of it)
            if (const char *area = getenv("LBA2_LOCAL_AREA")) sscanf(area, "%d,%d,%d,%d", &all.x, &all.y, &all.w, &all.h);
            one = two = all;
            if (select == RG_ID_LOCAL_SIDE) { one.w = all.w / 2; two.x = all.x + one.w; two.w = all.w - one.w; }
            else { one.h = all.h / 2; two.y = all.y + one.h; two.h = all.h - one.h; }
        }
        else continue;
        // (the name saved for internet games stays as it is: the lobby's laps, WriteOnline, would have saved "Player 1" over it. This game
        // is Player 1 to the session by RaceNet_HostLocal, and in its lobby by RaceNet_Local)
        // (for the story, player 2's game started as Zoe: its own page waits for the story -- StoryZoePage)
        RaceNet_SpawnStory(story);
        const int started = LocalStart(&one, &two);
        RaceNet_SpawnStory(0);
        if (!started) continue;
        if (story) { Page(NULL, 0); return 1; }
        if (LobbyPage()) return 1;
    }
}

// A round's vote, for the track (the user, 2026-11-01: "let's have a vote for a track to race"). Every game's own page, the votes as they come in; the host ends it when
// time is up or all have voted, the track with the most votes winning, a tie drawn, and with no votes at all any of them. Zero: the session ended
static int s_routerTold = 0;
static int s_carDone = 0;
static int VoteWinner(const int *list, int n) {
    int counts[RG_MAX_ENTRIES], most = 0, ties = 0;
    RaceNet_Votes(counts, RG_MAX_ENTRIES, NULL);
    for (int i = 0; i < n; i++) if (counts[list[i]] > most) most = counts[list[i]];
    for (int i = 0; i < n; i++) if (counts[list[i]] == most) ties++;
    int pick = rand() % ties;
    for (int i = 0; i < n; i++)
        if (counts[list[i]] == most && pick-- == 0) { Log_Info("[racegame] online: %s won the vote, %d vote(s), %d tied", s_sp[list[i]].Name, most, ties); return list[i]; }
    return list[0];
}

static int VotePage(void) {
    int list[RG_MAX_ENTRIES], n = 0, at = 0, mine = -1;
    for (int i = 0; i < s_nbSp; i++) if (s_sp[i].Track) list[n++] = i;
    if (n <= 0) return 0;
    const int rows = (n + 1) / 2, host = RaceNet_IsHost();
    S32 padDir;
    PageLoopStart(&padDir);
    Log_Info("[racegame] online: the vote, %d tracks", n);
    for (;;) {
        ManageTime();
        MyGetInput();
        int left = 0;
        if (RaceNet_Error()[0] || !RaceNet_On()) return 0;
        if (RaceNet_Stage(&left, NULL) != RACENET_STAGE_VOTE) break;
        int counts[RG_MAX_ENTRIES], players = 1;
        const int voted = RaceNet_Votes(counts, RG_MAX_ENTRIES, &players);
        if (host && (left <= 0 || voted >= players)) {
            RaceNet_SetStage(RACENET_STAGE_CARS, RG_CARS_MS, VoteWinner(list, n));
            break;
        }
        S32 dx, dy;
        if (Nav(&padDir, &dx, &dy)) {
            if (dy) at = (at + dy + n) % n;
            else if (dx) at = at < rows ? (at + rows < n ? at + rows : at) : at - rows;
        }
        const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, x0 = cx - 340, x1 = cx + 340, y0 = 30 + oy, y1 = 450 + oy, colW = 330;
        // (the rows closer, and their names smaller, where the shared tracks make more than the page holds at a lobby's line apart -- and past
        // a smaller line's room, the rows scroll with the one chosen)
        const S32 room = (y1 - 80) - (y0 + 54), rowH = rows * RG_LOBBY_ROW <= room ? RG_LOBBY_ROW : room / rows >= 22 ? room / rows : 22;
        const int shown = (int)(room / rowH) < rows ? (int)(room / rowH) : rows;
        const int atRow = at < rows ? at : at - rows;
        static int top = 0;
        if (atRow < top) top = atRow;
        if (atRow >= top + shown) top = atRow - shown + 1;
        if (top > rows - shown) top = rows - shown;
        if (top < 0) top = 0;
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        Page(NULL, 0);
        ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        char line[128];
        snprintf(line, sizeof(line), T("Vote for a track: %d s"), (left + 999) / 1000);
        Text(cx, y0 + 12, line, RG_ORANGE);
        for (int i = 0; i < n; i++) {
            const int col = i >= rows;
            const int row = i - (col ? rows : 0);
            if (row < top || row >= top + shown) continue;
            const S32 x = cx + (col ? colW / 2 : -colW / 2), y = y0 + 54 + (row - top) * rowH;
            if (click == 1 && mx >= x - colW / 2 && mx < x + colW / 2 && my >= y && my < y + rowH) { at = i; mine = -2; }
            const int votes = counts[list[i]];
            if (votes) snprintf(line, sizeof(line), "%s: %d", s_sp[list[i]].Name, votes);
            else snprintf(line, sizeof(line), "%s", s_sp[list[i]].Name);
            // (a row a line high: a long name smaller, not on two)
            const S32 colour = i == at ? RG_ORANGE : list[i] == mine ? LBAWHITE : RG_GREY;
            char shown[256];
            Label(shown, line);
            if (SizeFont(shown) <= colW - 10 && rowH >= RG_LOBBY_ROW - 4) Text(x, y + 2, line, colour);
            else SmallFitted(x, y + rowH / 4, colW - 10, line, colour, 0);
        }
        snprintf(line, sizeof(line), T("%d of %d voted"), voted, players);
        Text(cx, y1 - 72, line, RG_GREY);
        Text(cx, y1 - 38, "Arrows: track    Enter: vote", RG_GREY);
        Present();
        if (Confirmed() || mine == -2) {
            WaitNoInput();
            mine = list[at];
            RaceNet_Vote(mine);
            Log_Info("[racegame] online: voted for %s", s_sp[mine].Name);
        }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    return 1;
}

// A minute for a car: the page closes on the car it's on when time is up, or the host moves on; a car that can't be taken keeps the one from before
static int CarsOver(void) {
    int left = 0;
    const int stage = RaceNet_Stage(&left, NULL);
    s_pageLeft = (left + 999) / 1000;
    return stage != RACENET_STAGE_CARS || left <= 0 || RaceNet_Error()[0] || !RaceNet_On();
}

// A key in the lobby's chat: what TypePage takes, and what people say
static int ChatChar(S32 key, SDL_Keymod mod) {
    const int shift = (mod & SDL_KMOD_SHIFT) != 0;
    if (shift && key == K_1) return '!';
    if (key == SDL_SCANCODE_SLASH) return shift ? '?' : '/';
    if (key == SDL_SCANCODE_COMMA) return ',';
    if (key == SDL_SCANCODE_APOSTROPHE) return '\'';
    return TypedChar(key, mod, 0);
}

static void CarRound(void) {
    if (s_nbGrid > 0) {
        s_pageOver = CarsOver;
        const int car = GridPage("an online race", 1);
        s_pageOver = NULL;
        if (car >= 0) s_netCar = &s_grid[car];
    }
    RaceNet_CarChosen();
    Log_Info("[racegame] online: the car: %s", s_netCar ? s_netCar->Name : "Twinsen's car");
}

// Who is here, and what happens next. Non-zero: a race is set up
static int LobbyPage(void) {
    S32 padDir;
    PageLoopStart(&padDir);
    const int local = RaceNet_Local();
    const int host = RaceNet_IsHost() && !local, picks = RaceNet_IsHost();
    int result = -1;
    // (rounds: a vote and a minute for cars. Two players at one PC, the first player picks)
    const int rounds = !local && s_localGuest <= 0;
    char chat[RACENET_CHAT + 1] = "";
    S32 chatKey = MyKey;
    char said[220] = "", outside[64] = "", inside[64] = "", address[100] = "", failed[256] = "";
    Log_Info("[racegame] online: the lobby, %s", picks ? "hosting" : "joined");
    RaceNet_InRace(0);
    if (picks) RaceNet_RaceOver();
    if (host) {
        int track = -1;
        if (RaceNet_Stage(NULL, &track) == RACENET_STAGE_RACE) RaceNet_SetStage(RACENET_STAGE_LOBBY, 0, -1);
    }
    while (result < 0) {
        ManageTime();
        MyGetInput();
        // (the chat's room: rounds have a taller box)
        const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, x0 = cx - 330, x1 = cx + 330, y0 = (rounds ? 24 : 60) + oy, y1 = (rounds ? 462 : 430) + oy;
        if (rounds && MyKey != chatKey) {
            chatKey = MyKey;
            const size_t n = strlen(chat);
            const SDL_Keymod mod = SDL_GetModState();
            int c = ChatChar(chatKey, mod);
            if (!c && chatKey == K_SPACE && n) c = ' ';
            if (c && n < RACENET_CHAT) { chat[n] = (char)c; chat[n + 1] = 0; }
            else if (chatKey == K_BACKSPACE && n) chat[n - 1] = 0;
        }
        int ok = 0;
        const int answered = host && RaceNet_Router(&ok, said, sizeof(said), outside, sizeof(outside), inside, sizeof(inside));
        if (answered && !s_routerTold) {
            s_routerTold = 1;
            // (the user, 2026-10-30: "if it fails alert the user")
            if (!ok) SayPage("Players on the internet can't join yet", said);
            PageLoopStart(&padDir);
        }
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        Page(NULL, 0);
        ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
        DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
        const int connected = RaceNet_Connected();
        int stageLeft = 0, stageTrack = -1;
        const int stage = rounds ? RaceNet_Stage(&stageLeft, &stageTrack) : RACENET_STAGE_LOBBY;
        char stageLine[128] = "";
        if (stage == RACENET_STAGE_CARS) snprintf(stageLine, sizeof(stageLine), T("Next: %s"), stageTrack >= 0 && stageTrack < s_nbSp ? T(s_sp[stageTrack].Name) : "?");
        else if (stage == RACENET_STAGE_QUALIFYING) snprintf(stageLine, sizeof(stageLine), "Qualifying: waiting for the others");
        else if (stage == RACENET_STAGE_GRID) snprintf(stageLine, sizeof(stageLine), T("The grid: %s"), stageTrack >= 0 && stageTrack < s_nbSp ? T(s_sp[stageTrack].Name) : "?");
        Text(cx, y0 + 14, stageLine[0] ? stageLine : local || s_localGuest > 0 ? "Two players" : host ? "Hosting an online race" : connected ? "In an online race" : "Joining ...", RG_ORANGE);
        S32 y = y0 + 52;
        const char *ipv6 = host ? RaceNet_Ipv6() : "";
        if (host && stage != RACENET_STAGE_GRID) {
            if (!answered) Text(cx, y, "Asking the router to open the port ...", RG_GREY);
            else {
                // (a router that won't open it by UPnP still says its address, and a port forwarded by hand works all the same)
                snprintf(address, sizeof(address), "%s %s:%d", ok ? T("Friends join:") : T("Port forwarded by hand?"), outside[0] ? outside : T("(not known)"), RaceNet_Port());
                Text(cx, y, ok || outside[0] ? address : "The router didn't open the port", ok ? LBAWHITE : RG_ORANGE);
                snprintf(address, sizeof(address), T("In this house: %s:%d"), inside[0] ? inside : T("(not known)"), RaceNet_Port());
                Text(cx, y + RG_LOBBY_ROW, address, RG_GREY);
            }
            y += RG_LOBBY_ROW * 2;
            if (ipv6[0]) {
                snprintf(address, sizeof(address), "IPv6: %s", ipv6);
                Text(cx, y, address, RG_GREY);
                y += RG_LOBBY_ROW;
            }
        }
        const int others = RaceNet_Others();
        char line[120];
        // (at one PC, Player 1 and Player 2 in both windows: a name saved for internet games came back after a race, ReadOnline. The user,
        // 2026-10-31, "PlayerA" on the left and "Player 1" on the right)
        if (stage == RACENET_STAGE_GRID) {
            // (the grid's order, with the times that made it)
            char who[RACENET_NAME + 1];
            int ms = 0;
            for (int i = 0; i < RG_LOBBY_ROWS + (rounds ? 1 : 3) && RaceNet_GridOf(i, who, sizeof(who), &ms); i++) {
                if (ms) snprintf(line, sizeof(line), "%d. %s  %d:%02d.%02d", i + 1, who, ms / 60000, ms / 1000 % 60, ms / 10 % 100);
                else snprintf(line, sizeof(line), "%d. %s", i + 1, who);
                Text(cx, y0 + 66 + i * RG_LOBBY_ROW, line, LBAWHITE);
            }
        }
        const int listed = stage != RACENET_STAGE_GRID;
        // (the race just run, each player's time by the name and "still racing" by one still out: the lobby says how it went, and goes on
        // saying it as the others come in. Until 2026-12-10 the only word of it was the race's own list, caught in the picture behind
        // this page as the first car home left the road -- the other player's "lap 3" for good, whatever he did after)
        const int ownMs = RaceNet_SelfFinish();
        if (ownMs > 0) snprintf(line, sizeof(line), T("%s (you)  %d:%02d.%02d"), local ? T("Player 1") : s_netName, ownMs / 60000, ownMs / 1000 % 60, ownMs / 10 % 100);
        else snprintf(line, sizeof(line), T("%s (you)"), local ? T("Player 1") : s_netName);
        if (listed) Text(cx, y, line, LBAWHITE);
        y += RG_LOBBY_ROW;
        const int rows = !listed ? 0 : host ? RG_LOBBY_ROWS - (ipv6[0] ? 3 : 2) - (rounds ? 1 : 0) : RG_LOBBY_ROWS;
        for (int i = 0; i < others && i < rows; i++) {
            T_RACENET_PLAYER who;
            if (!RaceNet_Other(i, &who)) continue;
            if (i == rows - 1 && others > rows) snprintf(line, sizeof(line), T("and %d more"), others - rows + 1);
            else if (!who.Pending && who.Finish > 0) snprintf(line, sizeof(line), "%s  %d:%02d.%02d", who.Name, who.Finish / 60000, who.Finish / 1000 % 60, who.Finish / 10 % 100);
            else snprintf(line, sizeof(line), "%s%s", who.Name, who.Pending ? T(" (asked for the password)") : who.InRace ? T(" (still racing)") : "");
            Text(cx, y, line, who.Pending ? RG_GREY : LBAWHITE);
            y += RG_LOBBY_ROW;
        }
        // (the host's settings for the round, on the same keys as a page's rows)
        if (rounds && picks && stage == RACENET_STAGE_LOBBY) {
            S32 dx, dy;
            if (Nav(&padDir, &dx, &dy)) {
                static const int laps[] = {1, 3, 5, 10};
                int l = 0;
                while (l < 3 && laps[l] < s_onlineLaps) l++;
                if (dx) s_onlineLaps = laps[(l + dx + 4) % 4];
                if (dy) s_netQualify = !s_netQualify;
                WriteOnline();
            }
            snprintf(line, sizeof(line), s_onlineLaps == 1 ? T("Left, Right: %d lap    Up, Down: %s") : T("Left, Right: %d laps    Up, Down: %s"), s_onlineLaps, s_netQualify ? T("qualifying lap") : T("no qualifying"));
            Text(cx, y1 - (rounds ? 174 : 140), line, LBAWHITE);
        }
        if (host && s_netPassword[0]) { snprintf(line, sizeof(line), T("Password: %s"), s_netPassword); Text(cx, y1 - (rounds ? 208 : 106), line, RG_GREY); }
        if (rounds) {
            // (the chat: the last lines said, what is being typed under them)
            char said[RACENET_NAME + RACENET_CHAT + 4];
            int count = 0;
            while (count < RACENET_CHAT_LINES && RaceNet_ChatLine(count, said, sizeof(said))) count++;
            for (int i = count > RG_CHAT_SHOWN ? count - RG_CHAT_SHOWN : 0, row = 0; i < count; i++, row++)
                if (RaceNet_ChatLine(i, said, sizeof(said))) SmallFitted(x0 + 16, y1 - 134 + row * RG_CHAT_LINE, x1 - x0 - 32, said, LBAWHITE, -1);
            if (chat[0]) { snprintf(said, sizeof(said), "> %s", chat); SmallFitted(x0 + 16, y1 - 60, x1 - x0 - 32, said, RG_ORANGE, -1); }
            else SmallFitted(x0 + 16, y1 - 60, x1 - x0 - 32, "Type to chat", RG_GREY, -1);
        }
        // (each window its own player's keys: both said player 2's, the user, 2026-10-31, "the same controls for both cars")
        // (the keys as set: TwoKeys, Options > Controls, "Two players, one keyboard")
        if (s_localGuest > 0 || local) {
            const int r = s_localGuest > 0 ? TWO_ROWS : 0;
            char k[4][48], hint[2][200];
            TwoKeyName(k[0], sizeof(k[0]), r + TWO_ACCEL);
            TwoKeyName(k[1], sizeof(k[1]), r + TWO_LEFT);
            TwoKeyName(k[2], sizeof(k[2]), r + TWO_BRAKE);
            TwoKeyName(k[3], sizeof(k[3]), r + TWO_RIGHT);
            if (TwoKeys[r + TWO_ACCEL].Key1 == K_GRAY_UP && TwoKeys[r + TWO_LEFT].Key1 == K_GRAY_LEFT)
                snprintf(hint[0], sizeof(hint[0]), T("Player %d: the arrow keys"), r ? 2 : 1);
            else
                snprintf(hint[0], sizeof(hint[0]), T("Player %d: %s %s %s %s"), r ? 2 : 1, k[0], k[1], k[2], k[3]);
            TwoKeyName(k[0], sizeof(k[0]), r + TWO_ITEM);
            TwoKeyName(k[1], sizeof(k[1]), r + TWO_HANDBRAKE);
            TwoKeyName(k[2], sizeof(k[2]), r + TWO_VIEW);
            snprintf(hint[1], sizeof(hint[1]), T("%s item, %s handbrake, %s view"), k[0], k[1], k[2]);
            Text(cx, y1 - 140, hint[0], RG_GREY);
            Text(cx, y1 - 106, hint[1], RG_GREY);
        }
        if (picks && RaceNet_Turned()[0]) Text(cx, y1 - (rounds ? 242 : 72), RaceNet_Turned(), RG_ORANGE);
        // (the host's Enter picks the track, then their car; the second player's Enter on one keyboard is right Ctrl: Enter goes to the first's window,
        // RaceGame_SharedKeys. The user, 2026-10-31: "What does Enter do, does it pick the track, or pick the car?")
        if (!rounds) Text(cx, y1 - 38, picks ? "Enter: track and car    Esc: leave" : s_localGuest > 0 ? "Right Ctrl: pick your car" : "Enter: pick your car    Esc: leave", RG_GREY);
        else if (stage == RACENET_STAGE_LOBBY) Text(cx, y1 - 38, picks ? "Enter: vote for a track    Esc: leave" : "Waiting for the host    Esc: leave", RG_GREY);
        else {
            snprintf(line, sizeof(line), stage == RACENET_STAGE_CARS ? T("Others are choosing cars: %d s") : T("Starting ..."), (stageLeft + 999) / 1000);
            Text(cx, y1 - 38, line, RG_GREY);
        }
        Present();
        // (it ended: the host left, or refused this game)
        const char *error = RaceNet_Error();
        if (error[0] || (!RaceNet_On())) { snprintf(failed, sizeof(failed), "%s", error[0] ? error : "The game ended"); result = 0; break; }
        // (a race with a password: the host has asked for it)
        if (!picks && RaceNet_PasswordAsked()) {
            char password[64] = "";
            if (!TypePage("This race has a password", "Ask the host for it", password, sizeof(password), 0)) { result = 0; break; }
            RaceNet_SendPassword(password);
            PageLoopStart(&padDir);
            continue;
        }
        // the round, as the host leads it
        if (rounds) {
            if (stage != RACENET_STAGE_CARS) s_carDone = 0;
            if (stage == RACENET_STAGE_VOTE) {
                if (!VotePage()) { snprintf(failed, sizeof(failed), "%s", RaceNet_Error()[0] ? RaceNet_Error() : "The game ended"); result = 0; break; }
                PageLoopStart(&padDir);
                continue;
            }
            if (stage == RACENET_STAGE_CARS && !s_carDone) {
                s_carDone = 1;
                CarRound();
                PageLoopStart(&padDir);
                continue;
            }
            if (picks) {
                if (stage == RACENET_STAGE_CARS && (stageLeft <= 0 || RaceNet_CarsChosen())) {
                    if (s_netQualify) {
                        RaceNet_SetStage(RACENET_STAGE_QUALIFYING, 0, stageTrack);
                        RaceNet_Announce(s_sp[stageTrack].Name, 1, 1);
                        result = StartOnline(stageTrack, 1, 1);
                        if (result) break;
                        continue;
                    }
                    RaceNet_DealGrid(0);
                    RaceNet_SetStage(RACENET_STAGE_GRID, RG_GRID_SHOWN_MS, stageTrack);
                }
                else if (stage == RACENET_STAGE_QUALIFYING && RaceNet_QualifyingOver()) {
                    RaceNet_DealGrid(1);
                    RaceNet_SetStage(RACENET_STAGE_GRID, RG_GRID_SHOWN_MS, stageTrack);
                }
                else if (stage == RACENET_STAGE_GRID && stageLeft <= 0) {
                    RaceNet_SetStage(RACENET_STAGE_RACE, 0, stageTrack);
                    RaceNet_Announce(s_sp[stageTrack].Name, s_onlineLaps, 0);
                    result = StartOnline(stageTrack, s_onlineLaps, 0);
                    if (result) break;
                    continue;
                }
            }
        }
        char track[96];
        int laps = 0, qualifying = 0;
        if (!host && RaceNet_Announced(track, sizeof(track), &laps, &qualifying)) {
            int sp = -1;
            for (int i = 0; i < s_nbSp; i++) if (!strcmp(s_sp[i].Name, track)) sp = i;
            if (sp < 0) { snprintf(failed, sizeof(failed), T("This game doesn't have %s"), track); result = 0; break; }
            // (joined with the race on: their car first, as no one is waiting)
            if (RaceNet_Late() && !s_netCar && s_nbGrid > 0) {
                const int car = GridPage("an online race", 1);
                if (car >= 0) s_netCar = &s_grid[car];
            }
            result = StartOnline(sp, laps, qualifying);
            if (result) break;
            continue;
        }
        // (Esc with something typed takes that back, and only Enter is Enter: W is the action key, a letter here)
        if (chat[0] && Escaped()) { chat[0] = 0; WaitNoInput(); chatKey = MyKey; continue; }
        if ((click == 2 || Escaped()) && s_localGuest <= 0) { result = 0; break; }
        if (rounds) {
            const int enter = MyKey == K_ENTER || MyKey == K_NUMPAD_ENTER || MenuPad_Accept();
            if (enter && chat[0]) { WaitNoInput(); RaceNet_Say(chat); chat[0] = 0; chatKey = MyKey; }
            // (the host, every one here: on to the vote)
            else if (picks && stage == RACENET_STAGE_LOBBY && (enter || click == 1)) {
                WaitNoInput();
                Log_Info("[racegame] online: the host starts the vote: %d lap(s), %s", s_onlineLaps, s_netQualify ? "a qualifying lap" : "a random grid");
                RaceNet_SetStage(RACENET_STAGE_VOTE, RG_VOTE_MS, -1);
            }
        }
        else if (Confirmed() || click == 1) {
            WaitNoInput();
            if (picks) {
                s_onlinePick = 1;
                const int picked = TrackSelect();
                s_onlinePick = 0;
                if (picked && s_netSp >= 0) {
                    RaceNet_Announce(s_sp[s_netSp].Name, s_onlineLaps, 0);
                    result = StartOnline(s_netSp, s_onlineLaps, 0);
                }
            }
            else if (connected && s_nbGrid > 0) {
                const int car = GridPage("an online race", 1);
                if (car >= 0) s_netCar = &s_grid[car];
            }
            if (result < 0) PageLoopStart(&padDir);
        }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    if (!result) {
        RaceNet_Stop();
        LocalEnd();
        if (failed[0] && s_localGuest <= 0) SayPage("Online race", failed);
    }
    return result > 0;
}

// Online race, on the main menu. Non-zero: a race is set up
// Host a race or Join a race: everyone on the newest version, so no one is turned away at the door (the user, 2026-11-01: "let's force an update check, and trigger
// the update automatically if a user wishes to continue"). The updater asked now, whatever the player's check setting; what it finds it downloads, this page waiting.
// A new version: Enter closes the game and the updater, told so (Update\update_now.txt), installs it and starts the game again; Esc goes back. No answer -- no internet,
// no updater, a check that hangs -- and the game goes on: the host still turns away another version. Not with the command harness's tests, as UpdateAtStart.
#define RG_GATE_WAIT_MS 15000               // no word from the updater by then, on without it (a download goes on as long as it needs)
static int s_updateQuit = 0;                // the player said yes: the menu closes the game
static void GateFrame(const char *line, const char *keys) {
    const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS, x0 = cx - 290, x1 = cx + 290, y0 = 170 + oy, y1 = 330 + oy;
    Page(NULL, 0);
    ShadeBoxBlk(x0, y0, x1, y1, RG_PAGE_SHADE);
    DrawCadre(x0, y0, x1, y1, ALL_ANGLES);
    Text(cx, y0 + 14, "Online race", RG_ORANGE);
    Text(cx, y0 + 62, line, LBAWHITE);
    Text(cx, y1 - 38, keys, RG_GREY);
    Present();
}
static int UpdateGate(void) {
    if (((Control_IsActive() || RaceUpdate_Tested()) && !getenv("LBA2_UPDATE_GATE")) || getenv("LBA2_PLAYER2")) return 1;
    const long long started = (long long)time(NULL);
    if (!UpdateSpawn(1)) return 1;
    S32 padDir;
    PageLoopStart(&padDir);
    const S32 t0 = TimerRefHR;
    char said[400];
    int found = 0;
    for (;;) {
        ManageTime();
        MyGetInput();
        const long long at = UpdateStatus(said, sizeof(said));
        const int fresh = at >= started;
        if (fresh && !strncmp(said, "Version ", 8)) { found = 1; break; }
        const int loading = fresh && !strncmp(said, "Downloading", 11);
        if (fresh && !loading && strncmp(said, "Checking", 8)) break;
        if (!loading && TimerRefHR - t0 > RG_GATE_WAIT_MS) { Log_Info("[racegame] online: no word from the updater: on without it"); break; }
        GateFrame(loading ? "Downloading a new version ..." : "Checking for a new version ...", "Esc: back");
        if (Escaped()) { WaitNoInput(); AsciiMode = FALSE; Page(NULL, 0); return 0; }
    }
    if (!found) { Log_Info("[racegame] online: the updater says: %s", said); AsciiMode = FALSE; Page(NULL, 0); return 1; }
    Log_Info("[racegame] online: the updater says: %s", said);
    char version[64] = "";
    sscanf(said + 8, "%63[^:]", version);
    char line[96];
    snprintf(line, sizeof(line), T("Version %s is ready"), version);
    int yes = 0;
    for (;;) {
        ManageTime();
        MyGetInput();
        S32 mx, my;
        const int click = Clicked(&mx, &my);
        GateFrame(line, "Enter: update now    Esc: back");
        if (click == 2 || Escaped()) { WaitNoInput(); break; }
        if (click == 1 || Confirmed()) { WaitNoInput(); yes = 1; break; }
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    if (!yes) return 0;
    char now[ADELINE_MAX_PATH];
    GetResPath(now, ADELINE_MAX_PATH, "Update\\update_now.txt");
    if (FILE *f = fopen(now, "w")) { fputs("1\n", f); fclose(f); }
    Log_Info("[racegame] online: updating now: the game closes");
    s_updateQuit = 1;
    return 0;
}

static int OnlinePage(void) {
    ReadOnline();
    // (a race has just ended: its players are still here)
    if (RaceNet_On() && LobbyPage()) return 1;
    s_onlineMenu[0] = 1;
    s_onlineMenu[1] = 4;
    s_onlineMenu[2] = 280;
    s_onlineMenu[3] = 0;
    SetRow(s_onlineMenu, 0, RG_ID_ONLINE_BACK);
    SetRow(s_onlineMenu, 1, RG_ID_ONLINE_HOST);
    SetRow(s_onlineMenu, 2, RG_ID_ONLINE_JOIN);
    SetRow(s_onlineMenu, 3, RG_ID_LOCAL);
    for (;;) {
        Page("Multiplayer", 128);
        const S32 select = Menu(s_onlineMenu);
        if (select == RG_ID_ONLINE_BACK || select == 1000) { Page(NULL, 0); return 0; }
        if (select == RG_ID_LOCAL) {
            if (LocalPage(0)) return 1;
            continue;
        }
        if (select != RG_ID_ONLINE_HOST && select != RG_ID_ONLINE_JOIN) continue;
        if (!UpdateGate()) {
            if (s_updateQuit) return 0;
            continue;
        }
        if (!TypePage("Your name", "What the other players see", s_netName, sizeof(s_netName), 0)) continue;
        if (select == RG_ID_ONLINE_HOST && !TypePage("A password for this race", "Empty: no password", s_netPassword, sizeof(s_netPassword), 0, 1)) continue;
        // (the user's router wouldn't open 21997 by UPnP and has no room for another forward, 2026-11-01: the port it already sends here will do)
        if (select == RG_ID_ONLINE_HOST && !s_netPort[0]) snprintf(s_netPort, sizeof(s_netPort), "%d", RACENET_PORT);
        if (select == RG_ID_ONLINE_HOST && !TypePage("The port to host on", "The one your router sends here", s_netPort, sizeof(s_netPort), 1)) continue;
        if (select == RG_ID_ONLINE_HOST && (atoi(s_netPort) < 1 || atoi(s_netPort) > 65535)) { s_netPort[0] = 0; SayPage("Online race", "A port is a number from 1 to 65535"); continue; }
        if (select == RG_ID_ONLINE_JOIN && !TypePage("Join a race", "The address the host gave you", s_netAddress, sizeof(s_netAddress), 1)) continue;
        WriteOnline();
        IdentifyGame();
        const int on = select == RG_ID_ONLINE_HOST ? RaceNet_Host(s_netName, s_netPassword, (unsigned short)atoi(s_netPort)) : RaceNet_Join(s_netAddress, s_netName);
        if (!on) { SayPage("Online race", RaceNet_Error()); continue; }
        s_routerTold = 0;
        if (LobbyPage()) return 1;
    }
}

static int QuitPage(void) {
    s_quitMenu[0] = 0;
    s_quitMenu[1] = 2;
    s_quitMenu[2] = 280;
    s_quitMenu[3] = 0;
    SetRow(s_quitMenu, 0, RG_ID_QUIT_NO);
    SetRow(s_quitMenu, 1, RG_ID_QUIT_YES);
    for (;;) {
        Page("Quit the game?", 280 - (56 * 2) / 2 - 50);
        const S32 select = Menu(s_quitMenu);
        if (select == RG_ID_QUIT_NO || select == 1000) { Page(NULL, 0); return 0; }
        if (select == RG_ID_QUIT_YES) return 1;
    }
}

// The race as it was set up: its track, race or time trial, difficulty, ghost and laps -- or the ghost played back again -- in the car given
static int RaceAgain(const T_RG_CAR *car) {
    // (a race restarted as it was chosen: its qualifying lap again, or from the back of the grid again)
    if (!s_raceTrial && !s_raceWatch[0]) s_qualifyNow = s_raceQualify;
    return StartRace(s_raceSp, s_raceTrial, car, s_raceLevel, s_raceWatch[0] ? s_raceWatch : NULL);
}

// The shared tracks folder (User\LBA2\Tracks) as a key: its .lbrtrack files' names in ASCII lower case, in byte order, each with its length,
// FNV-1a -- the setup's SharedTracks.FolderKey, which it writes as shared_folder= when it builds them in. Non-zero: the folder differs.
static uint32_t FnvByte(uint32_t h, unsigned char b) { return (h ^ b) * 16777619u; }
static int SharedFolderChanged(void) {
    char dir[ADELINE_MAX_PATH];
    PlayerRoots(); snprintf(dir, ADELINE_MAX_PATH, "%s/Tracks", s_plShared);   // (the shared tracks: the install's, every player's)
    int count = 0;
    char **names = SDL_GlobDirectory(dir, "*.lbrtrack", SDL_GLOB_CASEINSENSITIVE, &count);
    static char lower[RG_MAX_ENTRIES][128];
    int n = 0;
    for (int i = 0; names && i < count && n < RG_MAX_ENTRIES; i++) {
        snprintf(lower[n], sizeof(lower[n]), "%s", names[i]);
        for (char *c = lower[n]; *c; c++) if (*c >= 'A' && *c <= 'Z') *c = (char)(*c + 32);
        n++;
    }
    qsort(lower, (size_t)n, sizeof(lower[0]), [](const void *a, const void *b) { return strcmp((const char *)a, (const char *)b); });
    uint32_t h = 2166136261u;
    for (int i = 0; i < n; i++) {
        char full[ADELINE_MAX_PATH], size[32];
        // (the length by the file's own name, as it is on disk)
        for (int k = 0; names && k < count; k++) {
            if (SDL_strcasecmp(names[k], lower[i])) continue;
            snprintf(full, sizeof(full), "%s/%s", dir, names[k]);
            break;
        }
        SDL_PathInfo info;
        snprintf(size, sizeof(size), "%llu", SDL_GetPathInfo(full, &info) ? (unsigned long long)info.size : 0ull);
        for (const char *c = lower[i]; *c; c++) h = FnvByte(h, (unsigned char)*c);
        h = FnvByte(h, 0);
        for (const char *c = size; *c; c++) h = FnvByte(h, (unsigned char)*c);
        h = FnvByte(h, 0);
    }
    SDL_free(names);
    char key[16];
    snprintf(key, sizeof(key), "%08x", (unsigned)h);
    // (a game built before the key was written: built from an empty folder)
    const char *built = s_sharedFolder[0] ? s_sharedFolder : "811c9dc5";
    return strcmp(key, built) != 0;
}

// The folder opened in Explorer (made first: the game's first look at it)
static void SharedOpenFolder(void) {
    char dir[ADELINE_MAX_PATH], url[ADELINE_MAX_PATH + 16];
    PlayerRoots(); snprintf(dir, ADELINE_MAX_PATH, "%s/Tracks", s_plShared);   // (the shared tracks: the install's, every player's)
    SDL_CreateDirectory(dir);
    snprintf(url, sizeof(url), "file:///%s", dir);
    for (char *c = url; *c; c++) if (*c == '\\') *c = '/';
    if (!SDL_OpenURL(url)) Log_Warn("[racegame] the shared tracks folder couldn't be opened (%s): %s", dir, SDL_GetError());
    else Log_Info("[racegame] the shared tracks folder opened: %s", dir);
}

// Shared tracks' "Add or remove tracks...": the setup's window for them (its SharedTracks.cs, LBRA-Setup.exe --shared-tracks <the game's
// folder>), this page waiting on it. Building them there writes Update\shared_now.txt, "build": the game closes, and the setup builds them
// into it and starts it again, an update's way (its Updater.Update); its window closed without, "closed". Non-zero: the game closes.
#define RG_SHARED_NOW "Update\\shared_now.txt"
static int SharedManage(int buildNow) {
    char exe[ADELINE_MAX_PATH], dir[ADELINE_MAX_PATH], now[ADELINE_MAX_PATH];
    GetResPath(exe, ADELINE_MAX_PATH, RG_UPDATER);
    GetResPath(now, ADELINE_MAX_PATH, RG_SHARED_NOW);
    GetResPath(dir, ADELINE_MAX_PATH, "RACEGAME.TXT");
    char *cut = dir + strlen(dir);
    while (cut > dir && cut[-1] != '\\' && cut[-1] != '/') cut--;
    *cut = 0;
    if (!dir[0]) snprintf(dir, sizeof(dir), ".");
    remove(now);
    const char *said = NULL;
    if (!RaceUpdate_Exists(exe)) said = "The game's folder has no setup to do that: install the game again.";
    else if (!RaceUpdate_Tool(exe, buildNow ? "--build-shared-tracks" : "--shared-tracks", dir)) said = "The setup couldn't be started.";
    S32 padDir;
    PageLoopStart(&padDir);
    int result = -1;
    S32 looked = (S32)TimerRefHR;
    while (result < 0) {
        ManageTime();
        MyGetInput();
        if (!said && (S32)TimerRefHR - looked >= 400) {
            looked = (S32)TimerRefHR;
            if (FILE *f = fopen(now, "r")) {
                char word[16] = "";
                if (!fgets(word, sizeof(word), f)) word[0] = 0;
                fclose(f);
                remove(now);
                result = !strncmp(word, "build", 5);
                Log_Info("[racegame] shared tracks: the setup %s", result ? "builds them in: the game closes" : "window closed");
            }
        }
        const S32 cx = UI_CENTER_X, oy = UI_VCENTER_OFS;
        PageFrame("Shared tracks");
        Wrapped(cx - RG_PAGE_HALF + 30, RG_PAGE_TOP + oy + 80, 2 * RG_PAGE_HALF - 60, RG_LINE,
                said ? said : buildNow ? "Building the folder's tracks in: the game closes, and it starts again with them in a few minutes."
                : "Add or remove tracks in the setup's window that opened. Building them in closes the game, and it starts again with them in a few minutes.", LBAWHITE);
        Text(cx, RG_PAGE_BOTTOM + oy - 32, "Esc: back", RG_GREY);
        Present();
        if (result >= 0) break;
        if (Escaped() || (said && Confirmed())) result = 0;
    }
    AsciiMode = FALSE;
    Page(NULL, 0);
    if (result == 1) s_updateQuit = 1;
    return result == 1;
}

// Racing, the main menu's (the user, 2026-11-02: "The main menu is too big"): everything that starts a race. Its result: 0 back on the main menu, else GameMenu's. Opens where it was last left.
static S32 RacingPage(void) {
    static U16 menu[4 + 2 * 6];
    static U16 last = 2;
    menu[0] = last; menu[1] = 6; menu[2] = 305; menu[3] = 0;
    SetRow(menu, 0, RG_ID_BACK);
    SetRow(menu, 1, RG_ID_TRACKS);
    SetRow(menu, 2, RG_ID_SPECIALS);
    SetRow(menu, 3, RG_ID_ONLINE);
    SetRow(menu, 4, RG_ID_TIMES);
    // (last: the rows before it where they were)
    SetRow(menu, 5, RG_ID_SHARED);
    for (;;) {
        Page("Racing", 305 - (56 * 6) / 2 - 50);
        const S32 select = Menu(menu);
        if (select == RG_ID_BACK || select == 1000) { Page(NULL, 0); return 0; }
        for (S32 i = 1; i < 6; i++) if (menu[4 + 2 * i + 1] == (U16)select) menu[0] = last = (U16)i;
        switch (select) {
        case RG_ID_TRACKS:
            if (TrackSelect()) return RACEGAME_START;
            break;
        case RG_ID_SPECIALS:
            if (SpecialsPage()) return RACEGAME_START;
            break;
        case RG_ID_SHARED:
            if (TracksPage(1)) return RACEGAME_START;
            if (s_updateQuit) { RaceNet_Stop(); LocalEnd(); return RG_ID_QUIT; }
            break;
        case RG_ID_ONLINE:
            if (OnlinePage()) return RACEGAME_START;
            if (s_updateQuit) { RaceNet_Stop(); LocalEnd(); return RG_ID_QUIT; }
            break;
        case RG_ID_TIMES:
            if (TimesPage()) return RACEGAME_START;
            break;
        }
    }
}

// Esc in a race or a time trial, one player's (the user, 2026-11-02: "instead of showing the main menu with a 'Resume game' option, let's have a separate menu"): Main menu added
// to their four, the way to everything else. Its result is GameMenu's, or RG_ID_PAUSE_MAIN.
static S32 PausePage(void) {
    static U16 menu[4 + 2 * 5];
    menu[0] = 0; menu[1] = 5; menu[2] = 280; menu[3] = 0;
    SetRow(menu, 0, RG_ID_RESUME);
    SetRow(menu, 1, RG_ID_RESTART);
    SetRow(menu, 2, RG_ID_PAUSE_CAR);
    SetRow(menu, 3, RG_ID_PAUSE_TRACK);
    SetRow(menu, 4, RG_ID_PAUSE_MAIN);
    for (;;) {
        const S32 select = Menu(menu);
        switch (select) {
        case MENU_RELAYOUT: continue;
        case 1000:
        case RG_ID_RESUME:
        case RG_ID_PAUSE_MAIN:
            return select;
        case RG_ID_RESTART:
            Log_Info("[racegame] restart: %s's %s again", s_sp[s_raceSp].Name, s_raceTrial ? "time trial" : "race");
            if (RaceAgain(s_raceCar)) { Page(NULL, 0); return RACEGAME_START; }
            break;
        case RG_ID_PAUSE_CAR: {
            const int sp = s_raceSp, trial = s_raceTrial, track = s_sp[sp].Track != 0;
            const int car = track ? GridPage(trial ? T("a time trial") : T("a race"), trial) : CarPage(trial ? T("a time trial") : T("a race"), trial);
            if (car >= 0) {
                Log_Info("[racegame] change car: %s's %s again", s_sp[sp].Name, trial ? "time trial" : "race");
                if (RaceAgain(track ? &s_grid[car] : &s_cars[car])) { Page(NULL, 0); return RACEGAME_START; }
            }
            break;
        }
        case RG_ID_PAUSE_TRACK:
            if (TrackSelect()) return RACEGAME_START;
            break;
        }
        for (S32 i = 0; i < 5; i++) if (menu[4 + 2 * i + 1] == (U16)select) menu[0] = (U16)i;
        Page(NULL, 0);
    }
}

static S32 GameMenu(S32 inGame);
S32 RaceGame_Menu(S32 inGame) {
    ReportAfterCrash();
    s_gameMenus++;
    const S32 result = GameMenu(inGame);
    s_gameMenus--;
    return result;
}

static S32 GameMenu(S32 inGame) {
    Read();
    // (the story played: its place kept, the game having saved it in current.lba as the menu opened -- when it did: with SavingEnable off,
    // Twinsen dead or out of sight or the phantom scene, GAMEMENU.CPP leaves current.lba as it was, perhaps a race's, and the story keeps
    // the scene it last entered, RaceGame_SceneEntered)
    if (inGame && s_storyOn && !s_replaying && SavingEnable) KeepStory();
    // (a replay's clip over, or a replay ended from its menu: the game left, back to the Achievements page -- RACEGAME_TO_MENU)
    if (inGame && s_replaying && RaceMod_ReplayOver()) { s_replaying = 0; s_storyOn = 0; s_backToAch = 1; Page(NULL, 0); return RACEGAME_TO_MENU; }
    if (!inGame && s_backToAch) { s_backToAch = 0; s_replayCode = AchievementsPage(); if (s_replayCode) return s_replayCode; }
    // (the sum of best played back: a track's best lap over -- the next track's straight on, no menu)
    if (s_watchNext && s_watchListN > 0) {
        s_watchNext = 0;
        s_watchListAt++;
        const int sp = s_watchList[s_watchListAt];
        Log_Info("[racegame] the sum of best played back: %d of %d, %s", s_watchListAt + 1, s_watchListN, s_sp[sp].Name);
        s_lastSp = sp;
        if (StartRace(sp, 1, NULL, -1, s_watchListPath[s_watchListAt])) { Page(NULL, 0); return RACEGAME_START; }
        s_watchListN = 0;
    }
    // (the menu shown in a played-back list's run -- Esc -- leaves the list where it is: Resume goes on with it; anything else, below, ends it)
    // (a race that has just unlocked a car: the congratulations first, once)
    if (s_celebrate >= 0) {
        const int car = s_celebrate;
        s_celebrate = -1;
        CelebratePage(car);
    }
    const int resume = inGame && !s_raceOver;
    // (Restart, 2026-10-25 -- the user: "We should also add in a restart menu option": in a race of the race game's, going on or just over;
    // the greyed Story Mode left out for it)
    const int restart = inGame && s_raceSp >= 0 && s_raceSp < s_nbSp && !RaceNet_On();
    // (the second player's game, at one PC: straight to the first's, and it goes when they do. LBA2_PLAYER2 is the port)
    if (s_localGuest < 0) {
        const char *port = getenv("LBA2_PLAYER2");
        s_localGuest = port && atoi(port) > 0 ? 1 : 0;
        if (s_localGuest) {
            ReadOnline();
            snprintf(s_netName, sizeof(s_netName), "Player 2");
            char address[32];
            snprintf(address, sizeof(address), "127.0.0.1:%s", port);
            IdentifyGame();
            if (!RaceNet_Join(address, s_netName)) return RG_ID_QUIT;
        }
    }
    // (the first menu met: who is playing -- not in a test run or a second player's game, nor once a player is chosen and the game started
    // again for them, LBRA_PLAYER_CHOSEN)
    if (!inGame && !s_plAsked && !s_localGuest && !getenv("LBRA_PLAYER_CHOSEN") && (!RaceUpdate_Tested() || getenv("LBRA_TEST_PLAYERS"))) {
        s_plAsked = 1;
        const int pl = PlayersPage();
        if (pl == 1 || pl == 3) { RaceNet_Stop(); LocalEnd(); return RG_ID_QUIT; }
    }
    if (s_localGuest && !resume && getenv("LBA2_STORY_ZOE")) return StoryZoePage();
    if (s_localGuest && !resume) return LobbyPage() ? RACEGAME_START : RG_ID_QUIT;
    // (an online race over: back with its players)
    if (RaceNet_On() && !resume && OnlinePage()) return RACEGAME_START;
    // (a race or time trial going on, one player's: the pause menu first, the main menu behind it. Not online, the story's or a ghost being watched: those change no car or track)
    const int paused = resume && restart && !s_storyOn && !s_raceWatch[0];
    if (paused) {
        const S32 pause = PausePage();
        if (pause != RG_ID_PAUSE_MAIN) return pause;
        Page(NULL, 0);
    }
    S32 nb = 0;
    if (resume && !paused) SetRow(s_mainMenu, nb++, RG_ID_RESUME);
    // (the story's game saved from its menu, as its save key does -- the user, 2026-11-24: "It's already possible to save the game with the
    // save hotkeys, let's add an option into the menu also": the game's own Save game, GAMEMENU.CPP's case 73, its list of saves to name it in)
    if (resume && !paused && s_storyOn && !s_replaying && s_raceSp < 0) SetRow(s_mainMenu, nb++, RG_ID_SAVE);
    // (a replay: a way out of it, back to the Achievements page -- the user, 2026-11-12, "I had no way of qutting back to the menu from attempting
    // to re-watch an achievement")
    if (inGame && s_replaying) SetRow(s_mainMenu, nb++, RG_ID_REPLAY_END);
    if (restart && !paused) SetRow(s_mainMenu, nb++, RG_ID_RESTART);
    if (!restart || s_story) SetRow(s_mainMenu, nb++, RG_ID_STORY);
    const S32 racing = nb;
    SetRow(s_mainMenu, nb++, RG_ID_RACING);
    SetRow(s_mainMenu, nb++, RG_ID_OPTIONS);
    // (Feedback in the Options menu -- RaceGame_OptionsMenu: the user, 2026-11-25, "Next time we release a build move Feedback into the
    // Options Menu")
    // (what this player has found: on every main menu -- the title's, the story's, after a race or a time trial (the user, 2026-11-14:
    // "Can we make sure all menu's are uniform please? This menu still misses the achievements option - after finishing a race"))
    SetRow(s_mainMenu, nb++, RG_ID_ACHIEVEMENTS);
    SetRow(s_mainMenu, nb++, RG_ID_SCRAPBOOK);
    SetRow(s_mainMenu, nb++, RG_ID_QUIT);
    s_mainMenu[0] = (U16)(resume && !paused ? 0 : racing);
    // (back from Options -- the game's own page, this menu built again after it: on Options, not Racing or Resume -- the menu audit,
    // 2026-11-26)
    static U16 s_mainBack = 0;
    for (S32 i = 0; s_mainBack && i < nb; i++) if (s_mainMenu[4 + 2 * i + 1] == s_mainBack) s_mainMenu[0] = (U16)i;
    s_mainBack = 0;
    s_mainMenu[1] = (U16)nb;
    // (eight or nine rows from 290 ran off the bottom of a 480-tall screen, Quit cut in half: the user's picture, 2026-10-31. Now a list
    // longer than the screen's room scrolls, GAMEMENU_MOUSE.CPP GameMenuLayout -- the user, 2026-11-14: "We can add a scrollbar if menus
    // require it, we don't have to force them all to fit")
    s_mainMenu[2] = (U16)(nb > 6 ? 290 : 300);
    s_mainMenu[3] = 0;
    for (;;) {
        const S32 select = Menu(s_mainMenu);
        // (the window resized: the backdrop is made again -- shaded in a race -- and the rows go on it)
        if (select == MENU_RELAYOUT) continue;
        // (Quit too: No puts the menu back as it was)
        if (select != 1000 && select != RG_ID_RESUME && select != RG_ID_QUIT && select != MENU_RELAYOUT) s_watchListN = 0;
        switch (select) {
        case 1000:
            // (Esc behind the pause menu: back to it)
            if (paused) {
                Page(NULL, 0);
                const S32 pause = PausePage();
                if (pause != RG_ID_PAUSE_MAIN) return pause;
                break;
            }
            if (resume) return 1000;
            break;
        case RG_ID_OPTIONS:
            s_mainBack = RG_ID_OPTIONS;
            return select;
        case RG_ID_RESUME:
        case RG_ID_SAVE:
            return select;
        case RG_ID_REPLAY_END:
            s_replaying = 0; s_storyOn = 0; s_backToAch = 1;
            Page(NULL, 0);
            return RACEGAME_TO_MENU;
        case RG_ID_ACHIEVEMENTS:
            { s_replayCode = AchievementsPage(); if (s_replayCode) return s_replayCode; }
            break;
        case RG_ID_SCRAPBOOK:
            ScrapbookPage();
            break;
        case RG_ID_QUIT:
            // (this player's game left for the player menu, whose own Quit ends the game -- the user, 2026-11-12)
            {
                const int pl = PlayersPage();
                if (pl == 1 || pl == 3) {
                    // (the port taken off the router: a game that crashes leaves it to its lease)
                    RaceNet_Stop();
                    LocalEnd();
                    return RG_ID_QUIT;
                }
            }
            break;
        case RG_ID_RACING:
            if (const S32 race = RacingPage()) return race;
            break;
        case RG_ID_STORY:
            if (const S32 story = StoryMode()) return story;
            break;
        case RG_ID_RESTART:
            // (the race as it was set up: its track, race or time trial, car, difficulty, ghost and laps -- or the ghost played back again)
            Log_Info("[racegame] restart: %s's %s again", s_sp[s_raceSp].Name, s_raceWatch[0] ? "ghost played back" : s_raceTrial ? "time trial" : "race");
            if (RaceAgain(s_raceCar)) { Page(NULL, 0); return RACEGAME_START; }
            break;
        }
        // (the main menu again: its page put back; DoGameMenu draws its rows)
        for (S32 i = 0; i < nb; i++) if (s_mainMenu[4 + 2 * i + 1] == (U16)select) s_mainMenu[0] = (U16)i;
        Page(NULL, 0);
    }
}

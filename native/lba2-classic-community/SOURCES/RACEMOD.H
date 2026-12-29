#ifndef RACEMOD_H
#define RACEMOD_H

#include <SYSTEM/ADELINE_TYPES.H>
#include <SYSTEM/LIMITS.H> // ADELINE_MAX_PATH

// The race-track options of the engine (RACEMOD.CPP). All off unless the level editor names a car setup file in LBA2_RACETRACK_FILE.

#define RACE_MAX_GEARS 8

typedef struct {
    S32 Gears;                    // 1..RACE_MAX_GEARS
    S32 GearTop[RACE_MAX_GEARS];  // top speed of each gear, world units per second
    S32 Accel;                    // speed gained per ms of throttle, in thousandths (4000 = the original car's 4), for a gear whose top speed is RACE_REF_TOP
    S32 Brake;                    // speed lost per ms of braking, thousandths
    S32 Coast;                    // speed lost per ms with neither pedal (and above the gear's top speed), thousandths
    S32 Reverse;                  // top speed backwards
    S32 Steer;                    // turn per second, 4096ths of a turn
    S32 Automatic;                // the gears change by themselves
    S32 Hud;                      // gear, speed and lap times on screen
    S32 HasLine;                  // a start line to count laps at
    S32 LineCubeX, LineCubeZ;     // the island cube it is in
    S32 LineX0, LineZ0, LineX1, LineZ1; // its ends, cube-local world units
    S32 LineDirX, LineDirZ;       // the way a lap crosses it (any length)
} T_RACE_CAR;

// The top speed the acceleration is given for: the original buggy's (BUGGY.CPP MAX_SPEED).
#define RACE_REF_TOP 3800

// TRUE when the engine was started for a race-track mod.
S32 RaceMod_Active(void);
S32 RaceMod_Racing(void);         // a qualifying lap or a race under way (its count-down too), not the car only driven about
void RaceMod_Achieve(const char *id);   // an achievement earned by the engine's own code (POPTERM.CPP: Popcorn played at the tower's terminal), its toast shown
const char *RaceMod_FerryFilm(const char *name);        // the film to play for the one asked of PlayAcf: one of the ferry's own (FERRY<n>.SMK) in a crossing film's place, some crossings
S32 RaceMod_FerryFloor(S32 x, S32 z, S32 top, S32 *y);   // a car ferry's deck under the car's point: its height into *y (car_ferry=)
void RaceMod_FerryKeep(S32 *x, S32 *z, S32 (*floorAt)(S32 x, S32 z));   // the car's move on a car ferry's deck kept off its edges over the sea (car_ferry=)
void RaceMod_FerryFoot(S32 ox, S32 oy, S32 oz, S32 *x, S32 *y, S32 *z);        // ... and Twinsen's on foot on the giant taxi's, from (ox, oy, oz)
S32 RaceMod_HoverFloor(S32 *y);
S32 RaceMod_CarInventory(void);   // the sea's surface under a hired hovercraft: its height into *y (hovercraft=)
S32 RaceMod_StoryAccel(void);
S32 RaceMod_DrivenBody(S32 *anim);   // with no race on: the share (%) of the buggy's acceleration an island's own car has (ISLANDCARS.TXT)
const T_RACE_CAR *RaceMod_Car(void);

// TRUE while the picture is the race's own and keeps the view it is composed for, whatever gfx_fov and gfx_iso_view say (EXTFOV.H,
// ISOVIEW.H): Twinsen in the car or about to be put in it as the scene opens, and, after a race, till its end's own scene is over and the
// controls are the player's again.
S32 RaceMod_KeepsView(void);

// The current gear (1..Gears), and gear changes: X up, Z down (edges of the keys), or by themselves.
S32 RaceMod_Gear(void);
void RaceMod_HoverAshore(void); // (got out of the hired hovercraft before its talk place: onto that place, off the bow)
void RaceMod_ResetGear(void);
void RaceMod_UpdateGear(S32 speed);

// The laps: called every frame the hero drives, with his position (cube-local); a lap is counted when the move since the last call
// crosses the start line the right way.
void RaceMod_Lap(S32 x, S32 z);

// Every frame before the scene is drawn: the grid and the count-down, and the opponents moved along their lines and their cars put there,
// in the player's scene.
void RaceMod_Frame(void);

// TRUE for an opponent's car in this scene: its engine loop (SampleAlways) is heard from Twinsen's car -- panned, louder and pitched by
// RaceMod_Frame -- and the game's own screen-based panning (PERSO.CPP, the scripts' SAMPLE_ALWAYS) leaves it alone.
S32 RaceMod_EngineHeard(S32 num);

// TRUE while the player's car stands on the grid, before the count-down's GO, and for a moment after a hit (RaceMod_CarHit).
S32 RaceMod_Held(void);
S32 RaceMod_HeldSpeed(S32 speed, S32 ms);
S32 RaceMod_FadeFromWhite(void);

// The display (gear, speed, lap times, checkpoints, race position), drawn over the scene while the hero drives.
void RaceMod_Draw(void);

// The ghost car (RACEMOD.CPP's ghost section): a track's ghost to race -- `mode` 1 the player's own, 2 the fastest of all, 3/4/5 the game's
// Easy/Medium/Hard, 6 the fastest of the player's own and the shared ones, 7 the game's Extreme -- its file, lap (ms), car, whether it is
// the player's own and its level (the game's ghosts'); non-zero when there is one. The ghosts' folder (the user's GHOSTS).
S32 RaceMod_GhostFind(const char *track, S32 mode, char *path, S32 size, S32 *lap, char *car, S32 carSize, S32 *mine, char *level, S32 levelSize);
void RaceMod_GhostFolder(char *out, S32 size);
// Another player's ghost of a track, in the user's GHOSTS (shared with him: the race game's "Import ghosts"): its file, lap, car and whose.
typedef struct {
    char Path[ADELINE_MAX_PATH];
    S32 Lap;
    char Car[96], Driver[48];
} T_RACE_GHOST_OTHER;
// A track's ghosts from other people -- the quickest of each person's, the quickest first, at most `max`; how many there are in all.
S32 RaceMod_GhostOthers(const char *track, T_RACE_GHOST_OTHER *out, S32 max);
// the player's ghosts of a track checked against its race file's checkpoints (marked invalid= in their files): his own one's first missed
// checkpoint (0: none, or no ghost of his) and its lap
S32 RaceMod_GhostsCheck(const char *track, const char *race, S32 *ownLap);
// What the user's GHOSTS folder holds now (its ghosts' count and newest change): a page showing them sees one come in
U32 RaceMod_GhostFolderSignature(void);

// A raised road (the car file's raised=<file>): a floor of its own, over the ground. While an object is moved the ground's height under
// it is the road's where the road passes (RaceMod_FloorFor: for something at height y; RaceMod_FloorForNothing afterwards: the ground
// alone again), and the hero is kept inside its edges (RaceMod_Rail: moving from (ox, oy, oz) to (*nx, *nz), cube-local).
void RaceMod_FloorFor(S32 y);
void RaceMod_FloorForNothing(void);
void RaceMod_Rail(S32 ox, S32 oy, S32 oz, S32 *nx, S32 *nz);
// ... and never under the surface of the road he stood on: moving from (ox, oy, oz) to (nx, *ny, nz), after everything else has had its
// say (an actor's box against him lowers him to see whether he stands on it).
void RaceMod_Floor(S32 ox, S32 oy, S32 oz, S32 nx, S32 *ny, S32 nz);
// ... and where the cars drive where they like (open_area=), inside the area, as between walls: moving from (ox, oy, oz) to (*nx, *nz).
void RaceMod_OpenWall(S32 ox, S32 oy, S32 oz, S32 *nx, S32 *nz);

// gravity=<k>, a rollercoaster of a lap: k where the hero is on the raised road (0 anywhere else and without the key), and the road's
// slope the way he faces and its banking. The slope pulls at his car k x RACE_GRAVITY x its sine; up a climb the engine holds RaceMod_ClimbShare of the
// gear's top speed; speed over the gear's top is lost at RACE_OVERSPEED_DRAG of the excess a second, and RACE_RAIL_DRAG a second
// more of that excess while the road's rail holds the car (RaceMod_RailTouched: since it was last asked). Over its top gear's speed the car
// steers as much quicker as it goes faster, and a banked bend turns it (RACE_BANK_STEER): what it gathers down a drop it can take
// through the bend at the foot of it.
#define RACE_GRAVITY 5000.0          // world units a second squared: a cell is about a metre
#define RACE_CLIMB 0.6               // the share of the top speed lost up a climb, per unit of slope (and of k)
#define RACE_OVERSPEED_DRAG 0.5
#define RACE_RAIL_DRAG 2000.0
#define RACE_BANK_STEER 2.2          // a banked bend turns the car: its steering is quicker by this much per unit of banking
double RaceMod_Gravity(double *slope, double *bank);
double RaceMod_ClimbShare(double gravity, double slope);
S32 RaceMod_RailTouched(void);

// A jump's flight (the hero's animation 200-295, each island's and each jump's own, played by his track script) flown at the car's speed at the take-off: the flight's clock run
// that many times as fast as its own speed, the same arc (jump_speed=<lo> <hi>: the bounds; 0: off). RaceMod_JumpClock before the hero's
// animation is moved on, RaceMod_JumpClockAfter after; declared where they are called, OBJECT.CPP (they take the engine's T_OBJ_3D).

// Whether Celebration Island is drawn from its file with the statue (CELEBRA2) rather than the one before it rises (CELEBRAT), given
// whether it has risen in the game (variable 79): a race-track mod's file says which (statue=1, statue=0), else the game does.
S32 RaceMod_StatueShown(S32 risen);

// The island view's marks while a hovercraft is hired (hovercraft=): which car record (ListBuggy[0] or [1]) is the hovercraft, -1 none, with
// the BODY.HQR and ANIM.HQR entries to draw it as (HOLOPLAN.CPP); and 1 while ListBuggy[1] holds the other vehicle, parked where he left it
// (the hovercraft, or his own car: drawn as the buggy).
S32 RaceMod_HoloHovercraft(S32 *body, S32 *anim);
S32 RaceMod_HoloKept(void);

// While racing, a car that goes into the lava or the sea is put back on the road behind where it was (rescue=0: as in the game, it
// burns or drowns Twinsen). GereCodesJeu asks: non-zero, and Twinsen is not to die there.
S32 RaceMod_Rescue(void);
// Once a frame from the main loop, before the scene is drawn: a sprint's story -- its intro, its end followed up (the dream's waking up or
// the race again), the wake line (RACEMOD.CPP sprint=, wake=). A new game's first scene: a set's dream=, else `scene`.
void RaceMod_Story(void);
S32 RaceMod_NewGameScene(S32 scene);

// While racing, a hit on Twinsen in his car (a land mine) stops the car dead and holds it for a moment, and costs him no life:
// non-zero when it is such a hit.
S32 RaceMod_CarHit(void);
S32 RaceMod_LaserCar(void);                 // Twinsen drives a laser car: his car's gun fires laser bolts
S32 RaceMod_LaserThrow(S32 numobj);         // FICHE.CPP: the buggy's gun's shot, a laser bolt instead (non-zero: fired)

// While racing, an island drawn from another file than its own (the car file's island_file=): that file's name, or NULL.
const char *RaceMod_IslandFile(S32 island);
// ... and the palette (RESS.HQR entry, an XPL) and sky (a SKYSEA entry) it is drawn with there, or -1: its island's own
S32 RaceMod_IslandPalette(S32 island);
S32 RaceMod_IslandSky(S32 island);
int RaceMod_NoSky(void);

// While racing, the hero's car carried round a vertical loop (the car file's loop=): non-zero when it is, with its new place in
// *nx..*nz (DoAnimExt). Stands the car level again whenever nothing pitches it.
S32 RaceMod_Loop(S32 ox, S32 oy, S32 oz, S32 *nx, S32 *ny, S32 *nz);

// A test pilot for headless runs (the console's `autodrive`): on, the player's car is driven along the first opponent's line. Its input,
// ORed into the frame's own.
void RaceMod_AutoDrive(int on, double lookCells, double sideCells);
void RaceMod_AutoPace(double percent);     // ... at that percent of the line's speed (100: the line's own)
U32 RaceMod_AutoInput(void);

// The race camera's view (race file camera=): 0 inside the car, 1 just behind it, 2 further back -- as V changes it during a race (the
// console's `raceview`, for headless tests).
void RaceMod_SetCameraView(int view);

// scene_keep (SCENEKEEP.CPP): why a scene may not be kept or resumed (NULL: it may), what of the race it was left in, and its actors past the cube's
// edges (MAX_OBJETS bytes) taken with it and put back.
const char *RaceMod_SceneKeepNot(S32 scene);
U32 RaceMod_SceneKeepStamp(void);
void RaceMod_SceneKeepMarks(U8 *marks);
void RaceMod_SceneResumed(const U8 *marks);

// The race game's pages (RACEGAME.CPP: the power-ups, the controls, the qualifying): what a track's race file hands out, read from its
// keys alone -- nothing of a race on is touched -- each power-up's name and what it does, and its item box drawn as the race draws it.
#define RACE_PAGE_ITEMS 16
typedef struct {
    S32 Count, Item[RACE_PAGE_ITEMS];       // the power-ups a car can get there (RACEMOD.CPP's numbers), in the item box's order
    S32 Trial;                              // a time trial's file: a can of Gazogem at GO and every lap, nothing else
    S32 Manual;                             // its car's gears changed by hand (X up, Z down)
    S32 Spots;                              // its grid's spots (grid=): with none, no qualifying lap decides anything
    S32 Fuse;                               // penguin_mode=fuse
    S32 OnFoot;                             // on_foot=: Twinsen gets out of his car to explore (the Temple of Bu's secret party)
    S32 QualifyAlways;                      // qualifying_always=: a qualifying lap before every race there, never skipped
    S32 Balloons;                           // haunt_balloons=: its ghost a bunch of balloons
    S32 Pickup, Oil, Gold, Ghost;           // the item boxes' models: the pickups' body (a mushroom's actor, from its scene in SCENE.HQR),
                                            // oil_icon=, gold_icon=, haunt='s icon (-1 none)
} T_RACE_PAGE;
S32 RaceMod_ReadPage(const char *path, T_RACE_PAGE *page);   // non-zero: the file was read
const char *RaceMod_ItemName(const T_RACE_PAGE *page, S32 item);   // "Nitro penguin"
const char *RaceMod_ItemHelp(const T_RACE_PAGE *page, S32 item);   // what it does and how it is used (Ctrl), a sentence or two
// An item's box, `size` pixels across at (x0, y0), the item turning in it; item -1: the pickups' own look (what the cars drive into)
void RaceMod_DrawItem(const T_RACE_PAGE *page, S32 item, S32 x0, S32 y0, S32 size, S32 now);
// text (code page 850) drawn full size at (px0, py0), fw x fh, and again num/den the size from (sx0, sy0): the race's small text
void RaceMod_ShrunkText(const char *cp850, S32 colour, S32 shadow, S32 px0, S32 py0, S32 fw, S32 fh, S32 sx0, S32 sy0, S32 num, S32 den);

#endif

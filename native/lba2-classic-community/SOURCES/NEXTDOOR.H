#ifndef NEXTDOOR_H
#define NEXTDOOR_H

#include <SYSTEM/ADELINE_TYPES.H>

/* Who stands in the cubes beside this one.
 *
 * A scene's actors are its own: the game loads one scene at a time, so of the
 * island's other cubes only the ground and the scenery are drawn, and everyone
 * in them comes out of nothing as Twinsen crosses the edge (and is gone again
 * behind him). Here each outside scene round the current one is read as well,
 * its actors' scripts are run on a copy of it until they settle, and whoever
 * those scripts leave standing there is drawn in his place, with the animation
 * they gave him.
 *
 * Nothing of the game is touched by it. The scripts are run by an interpreter
 * of this file's own, on the copy, with a copy of the game's variables: what
 * they say, play, give or take is left out, and Twinsen is far away to them.
 * The clock stands still for them, so they stop where they wait, which is how
 * the scene stands the moment he comes into it. A scene is worked out again
 * when something its scripts asked for has changed: a game variable, the money,
 * the keys, the magic, his behaviour, an item in use.
 *
 * Drawn, they are part of the background, as the scenery is: nothing bumps into
 * them or is aimed at them until their scene is the current one. */

/* A frame's work: which scenes stand beside this one, and those not worked out
   yet, or out of date. Called once a frame, and as a scene starts (whole: all
   of it at once). */
void NextDoor_Frame(S32 whole);

/* Drawn with the background: after the ground and the scenery. */
void NextDoor_Draw(void);

/* A scene's people choose where they start by dice (LF_RND, as their scripts
   start): the same throw for the scene seen from beside as for the scene he then
   walks into, or they would stand elsewhere as he crosses. GERELIFE.CPP asks:
   TRUE, a throw of 0 to n - 1 in `value`; FALSE: any other time, its own dice */
S32 NextDoor_Dice(S32 actor, S32 n, S32 *value);

/* For the console: a scene worked out now, written to `path` (one line an
   actor); FALSE: no such scene outside. And what stands where, in words. */
S32 NextDoor_Dump(S32 scene, const char *path);
extern S32 NextDoor_DumpHere(const char *path); // the scene he is in, the same way
void NextDoor_Say(void (*print)(const char *line));
/* Left undrawn, or drawn again (the console's: to see, and time, the one and
   the other) */
void NextDoor_Show(S32 on);

/* What RACEMOD.CPP knows of a scene's car ferry (car_ferry=, ferry_pilot=): its
   actor (-1: the deck is its own), its deck's entity and body, and its pilot's
   entity, body, place on it and turn. 0: no ferry there */
typedef struct {
    S32 Ferry, DeckEntity, DeckBody;
    S32 PilotEntity, PilotBody, PilotX, PilotY, PilotZ, PilotTurn;
} T_ND_FERRY;
S32 RaceMod_NextDoorFerry(S32 scene, T_ND_FERRY *ferry);

/* What RACEMOD.CPP knows of an actor of another scene */
S32 RaceMod_NextDoorOn(void);                                              /* the whole of it on */
S32 RaceMod_NextDoorAway(S32 scene, S32 actor, S32 body, S32 x, S32 y, S32 z); /* not there now: a race on, the story's only (the island's x, z) */
void RaceMod_NextDoorPlace(S32 scene, S32 actor, S32 *x, S32 *y, S32 *z, S32 *beta); /* put aside there (actor_at=) */
void RaceMod_NextDoorPoint(S32 scene, S32 point, S32 *x, S32 *y, S32 *z);  /* and its points */
S32 RaceMod_NextDoorBand(S32 *x, S32 *y, S32 *z);                          /* past its cube's edge (cube_shift_marks) */
void RaceMod_NextDoorFlip(void);                                           /* the whole picture drawn again next frame */

#endif

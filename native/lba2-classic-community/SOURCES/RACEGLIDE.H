// RACEGLIDE.H -- Beacon Head's flight school on the island of the Mosquibees: Old Tock's clockwork wings (RACEGLIDE.CPP).
#ifndef RACEGLIDE_H
#define RACEGLIDE_H

#include <SYSTEM/ADELINE_TYPES.H>

// The race file's glide_* lines (RACEMOD.CPP hands each one over): TRUE when the key was one of them.
S32 RaceGlide_Key(const char *key, const char *value);
// A new race file: no course.
void RaceGlide_Reset(void);
// The hero's direction step (OBJECT.CPP DoDir): TRUE while he flies (or as Action on the launch deck sends him off), when the wings turn
// him and the behaviour's walking and Action are left out.
S32 RaceGlide_Dir(void);
// The hero's move outside (EXTFUNC.CPP DoAnimExt): in flight the wings move him and set the new position; TRUE then, and the caller skips
// the game's ground, gravity and collisions.
S32 RaceGlide_Frame(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz);
// The wings on his back, a frame (RACEMOD.CPP's frame: folded while he walks, spread in flight)
void RaceGlide_People(void);
// The sort (RACEMOD.CPP RaceMod_DrawnAfter): TRUE when actor a is drawn after actor b -- the wings over his back while it faces the camera
S32 RaceGlide_DrawnAfter(S32 a, S32 b);
// The flight's hoops, clock and spring over the scene; the result after (RACEMOD.CPP RaceMod_Draw)
void RaceGlide_Draw(void);
// (and RaceGlide_DoorTo(T_OBJET *, const T_ZONE *), declared where it is called -- OBJECT.CPP -- as the game's types are: a door zone taken,
// a glide_door's own place and facing for Twinsen)
// In flight now (the console's `when glide`)
S32 RaceGlide_Flying(void);
// TRUE for the course's scene (RACEMOD.CPP RaceMod_SceneKeepNot)
S32 RaceGlide_Has(S32 scene);

#endif

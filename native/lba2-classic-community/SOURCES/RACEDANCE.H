// RACEDANCE.H -- the secret ballroom's dancing couples (RACEDANCE.CPP).
#ifndef RACEDANCE_H
#define RACEDANCE_H

#include <SYSTEM/ADELINE_TYPES.H>

// The ballroom's couples round the dance floor, a frame (RACEMOD.CPP's frame): each couple's middle carried along the line of dance, the
// couple turning about it, each partner set at its side of the middle facing the other. Nothing outside the ballroom's scene.
void RaceDance_Frame(void);
// Where a couple is now, for the console's tests (FALSE: no such couple in this scene)
S32 RaceDance_Couple(S32 k, S32 *leader, S32 *follower, S32 *x, S32 *z);
// TRUE for the ballroom's scene (RACEMOD.CPP RaceMod_SceneKeepNot)
S32 RaceDance_Has(S32 scene);

#endif

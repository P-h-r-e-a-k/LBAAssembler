// RACEAIM.H -- free aim with the laser pistol (RACEAIM.CPP).
#ifndef RACEAIM_H
#define RACEAIM_H

#include <SYSTEM/ADELINE_TYPES.H>
#include <OBJECT/AFF_OBJ.H>

// The frame's keys (RACEMOD.CPP RaceMod_FilterInput): a tap of the fire button takes him into free aim and out of it, Esc out of it; in
// it the arrows move the aim and the fire button held down fires, and none of those keys reach the game.
U32 RaceAim_Input(U32 input);
// TRUE while the view is his shoulder's (outside: coming, on, or going back): every other camera stands aside
S32 RaceAim_HasView(void);
// The view put over his shoulder for the frame about to be drawn (PERSO.CPP): TRUE when it has moved, the whole scene to be drawn again
S32 RaceAim_PlaceView(void);
// Out of it at once, the view as it was before (a change of scene: OBJECT.CPP ChangeCube)
void RaceAim_Drop(void);
// The bolt of a shot fired in free aim (FICHE.CPP F_THROW_OBJ_3D): where it starts, which way it goes, how fast; FALSE for any other
S32 RaceAim_Throw(S32 numobj, S32 *x, S32 *y, S32 *z, S32 *alpha, S32 *beta, S32 *speed);
// The hero as he is drawn (OBJECT.CPP, round his ObjectDisplay): `before` TRUE has him hold the pistol out at what he aims at, FALSE
// puts his frame back as it was
void RaceAim_Pose(T_OBJ_3D *obj, S32 before);
// The crosshair and the keys' words, over the scene (RACEMOD.CPP RaceMod_Draw)
void RaceAim_Draw(void);

#endif

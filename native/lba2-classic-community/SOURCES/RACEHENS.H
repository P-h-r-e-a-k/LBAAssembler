// RACEHENS.H -- the Francos' farm's barley field and its ten clockwork hens (RACEHENS.CPP).
#ifndef RACEHENS_H
#define RACEHENS_H

#include <SYSTEM/ADELINE_TYPES.H>

// A frame of the field (RACEMOD.CPP's frame): the hens along the rows, the barley they peck, a hen hit and its burst's parts, the round.
void RaceHens_Frame(void);
// The round's count and the barley left, over the scene (RACEMOD.CPP's display)
void RaceHens_Draw(void);
// A saved game loaded: the round, if he is in the field, begins again (RACEMOD.CPP RaceMod_GameLoaded)
void RaceHens_Loaded(void);
// TRUE for an actor Twinsen's ball and every other extra fly through: the field's barley, which he walks round (EXTRA.CPP
// ExtraCheckObjCol)
S32 RaceHens_FliesThrough(S32 numobj);
// A hen of the round's still loose
S32 RaceHens_Loose(S32 numobj);
// HitObj's: the actor hit is a hen of the field's round -- it bursts, the hit done with
S32 RaceHens_Struck(S32 numobj);
// The round for a test (the console's `hens <what>`): 0 the state logged, 1 the nearest hen hit, 2 every hen hit, 3 the field eaten bare
void RaceHens_Test(S32 what);
// TRUE for the barley field's scene (RACEMOD.CPP RaceMod_SceneKeepNot)
S32 RaceHens_Has(S32 scene);

#endif

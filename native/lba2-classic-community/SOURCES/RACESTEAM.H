// RACESTEAM.H -- steam that pushes back and never kills: the Francos' refinery's jets (RACESTEAM.CPP).
#ifndef RACESTEAM_H
#define RACESTEAM_H

#include <SYSTEM/ADELINE_TYPES.H>

// A race file's line: steam_zone= (RACEMOD.CPP's reader); all of them forgotten before the story's file is read again
void RaceSteam_Key(const char *key, char *v);
void RaceSteam_Reset(void);
// A frame (RACEMOD.CPP's): where Twinsen has walked clear of the jets, and his way back out of one
void RaceSteam_Frame(void);
// OBJECT.CPP's zones that hurt: TRUE where zone `ptrz` is one of these jets -- done here, not by HitObj
S32 RaceSteam_Zone(S32 numobj, const T_ZONE *ptrz);

#endif

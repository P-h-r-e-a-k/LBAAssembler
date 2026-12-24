// RACESKATE.H -- the Wannies' mine skate park: the Hoverboard in park mode (RACESKATE.CPP).
#ifndef RACESKATE_H
#define RACESKATE_H

#include <SYSTEM/ADELINE_TYPES.H>
#include <OBJECT/AFF_OBJ.H>

// The race file's skate_* lines (RACEMOD.CPP hands each one over): TRUE when the key was one of them.
S32 RaceSkate_Key(const char *key, const char *value);
// A new race file: no park, no shapes.
void RaceSkate_Reset(void);
// Park mode now: a skate_park= scene outside, Twinsen on the Hoverboard (the protopack's or the jet-pack's behaviour).
S32 RaceSkate_On(void);
// TRUE for a park's scene (RACEMOD.CPP RaceMod_SceneKeepNot)
S32 RaceSkate_Has(S32 scene);
// The hero's direction step (OBJECT.CPP DoDir): TRUE in park mode, where the board's own frame turns him and the behaviour's walking is
// left out.
S32 RaceSkate_Dir(void);
// The hero's move outside (EXTFUNC.CPP DoAnimExt): in park mode the board moves him -- the ground, ramps, airs -- and sets the new
// position; TRUE then, and the caller skips the game's ground, gravity and collisions (the cube's edges are still the game's).
S32 RaceSkate_Frame(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz);
// The game's Action key (talking, searching) for the hero now: in park mode only standing about on the board (OBJECT.CPP DoDir)
S32 RaceSkate_MayAct(void);
// The score and the combo going, over the scene (RACEMOD.CPP RaceMod_Draw)
void RaceSkate_Draw(void);
// The board's state now, and a state's number by its name (off, ground, quarter, air, rail, bail, burnt, lip; -1 none such): the console's
// `when skate <state>` (CONSOLE_CMD.CPP, CONTROL.CPP) -- a scripted run's trick pressed in the air, at the coping
S32 RaceSkate_ModeNow(void);
S32 RaceSkate_ModeByName(const char *name);
// The view while he rides in the park (RACEMOD.CPP RaceCameraEye, FOLLOWCAM.CPP's own-eye hook): the eye's place and the point looked at;
// FALSE off the board, out of the park, or while the player turns the camera by hand
S32 RaceSkate_Camera(S32 *eye, S32 *target);
// The hero as he is drawn on the board (OBJECT.CPP, round his ObjectDisplay): `before` TRUE poses him -- his heading, pitch and lean, his
// legs, arms and the board on its bones, over the frame of his animation -- FALSE puts his frame back as it was
void RaceSkate_Pose(T_OBJ_3D *obj, S32 before);
// The park's Wannie skaters round their loops, a frame (RACEMOD.CPP's frame, whoever is on the board or not)
void RaceSkate_People(void);

#endif

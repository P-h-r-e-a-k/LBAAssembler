#ifndef SCENEKEEP_H
#define SCENEKEEP_H

#include <SYSTEM/ADELINE_TYPES.H>

/* Scenes kept as they were left (#538).
 *
 * The original starts every scene afresh: ChangeCube clears the one left and
 * LoadScene reads the next from the scene file, so a scene walked back into is
 * put back at its authored start. Across an outdoor seam a couple of steps
 * either way are enough to see its people pop back to where they began.
 *
 * With scene_keep at N, the last N outdoor scenes left across an outdoor
 * scene's edge are kept, and walking back into one the same way resumes it
 * instead. With scene_keep_indoors on as well, a scene left or entered through
 * a door (an interior on either side of a change-of-scene zone) is kept and
 * resumed too. Off, a door works as in the original: the street outside a house
 * starts afresh when Twinsen comes back out, and a room when he comes back in,
 * which is how a room a player has got stuck in is put back. What
 * is kept is what a save keeps of a scene (SaveContexteScene: its objects, the
 * patches its scripts made, its extras, zones, incrusts and flows), with its
 * cube variables, its little keys and its animated textures; it comes back the
 * way a load brings back a save's (LoadContexteScene, InitLoadedObjs). Twinsen
 * and everything the game carries from scene to scene are not part of it.
 *
 * A kept scene resumes only if nothing it started from has changed since it
 * was left: no game variable its scripts have read, no item they have asked for
 * used or put away, not the magic level, not the buggy's place, not the island's
 * file (its weather). Its objects' initialisation reads those, and resuming
 * skips it, so a scene whose world moved on while it was away starts afresh as
 * the original's does (and one whose scripts check a variable only as they start
 * still sees it). A variable no script of the scene read, such as the flag a
 * neighbour sets on a first visit, does not stop it. Money is not looked at:
 * scripts read it as Twinsen buys, not as they start. Leaving or
 * entering any other way (a script's change of scene, a death, a load, a new
 * game) never resumes one; a load and a new game forget them all, and no save
 * holds one.
 *
 * What a scene's scripts set as they start is the other half: resuming skips
 * that too. The island's scenery is shown or hidden by game variables each scene
 * sets for itself (3DEXT/DECORS.CPP: Citadel Island's 42 clears 165 for a sewer
 * plate of its, 49 sets it). One that another scene has changed since goes back
 * to what it was as the scene was left, if the scene, starting again now, would
 * set it again whatever happened: nothing asked before it but variables, and
 * those as they were. If not, the scene starts afresh.
 *
 * And one variable is a clock: the travelling merchant's round of the desert
 * (80) goes on in every scene there is of it, whoever is in view. The object
 * that stands for him is the one to start afresh, the scene resumes.
 *
 * The race mod (RACEMOD.CPP RaceMod_SceneKeepNot) says when none may be kept or
 * resumed: with a race, a chase or a ghost under way, in a car on an island
 * with a track, with two players, and in the rooms whose people the engine
 * runs itself. Nor is one with cinema_mode on. They are all forgotten then.
 *
 * What a kept scene costs: 276 bytes an object, 16 a zone, 68 an extra, and
 * 6 KB besides -- about 25 KB for a scene of 80 objects, 60 KB for one of
 * 200. It is allocated to measure as a scene is left, and off costs nothing.
 *
 * An enhancement, not a retail fix: off by default. Off, none of this runs. */

#define SCENE_KEEP_MAX 4 /* scene_keep's ceiling */

/* How many scenes are kept (0 = off), and whether scenes crossed into or out of
   through a door are kept too: lba2.cfg SceneKeep and SceneKeepIndoors
   (CONFIG_FILE.CPP's rows), console scene_keep and scene_keep_indoors. */
extern S32 SceneKeep;
extern S32 SceneKeepIndoors;

/* What the scene's life scripts do with the game's variables, said by
   GERELIFE.CPP beside each: an object's life begins a pass, a variable is about
   to be read, or set, or to take the label the object's track is at, a
   condition's function (LF_) to be asked. */
extern void SceneKeep_Life(U8 numobj);
extern void SceneKeep_Asks(S32 func);
extern void SceneKeep_Reads(S32 var);
extern void SceneKeep_Writes(S32 var);
extern void SceneKeep_WritesTrack(S32 var);

/* A change-of-scene zone takes Twinsen into a scene (OBJECT.CPP
   GereZoneChangeCube). FlagChgCube alone does not say it here: the race mod
   asks for changes of its own with the zones' 1, its lifts' and its rescues'. */
extern void SceneKeep_Zone(S32 cube);

/* ChangeCube's three (OBJECT.CPP): Leave before it clears the scene left,
   Arrive once LoadScene and the island have read the next, Resume where a load
   would put a save's scene back. Arrive answers whether the scene resumes. */
extern void SceneKeep_Leave(S32 oldcube);
extern S32 SceneKeep_Arrive(void);
extern void SceneKeep_Resume(void);

#endif /* SCENEKEEP_H */

/* ARCADE: the arcade's cabinets played full screen (the user, 2026-12-03: a video arcade on Island CX, its games played by Twinsen).
 * The first cabinet is Encounter HD, Mickael "Dbug" Pointier's Oric game (Defence Force), ported natively with his permission
 * (SOURCES/ENCOUNTER, its own library). */
#ifndef ARCADE_H
#define ARCADE_H

#include <SYSTEM/ADELINE_TYPES.H>

/* The cabinet's game until the player steps away (F10). The game stays where it was left for the next time, the same run.
   frames > 0: a test -- it leaves by itself after that many of the game's frames, and `shot` (a PNG path, or NULL) takes the
   last one. Returns 0 when the game's files are not there. */
S32 Arcade_PlayEncounter(S32 frames, const char *shot);

/* Game variable 344, ArcadeGame: a cabinet's script sets it to the cabinet's game (1 = Encounter) as Twinsen presses Action at it;
   Arcade_Frame (the main loop's, each frame) plays that game and sets it back to 0 */
#define ARCADE_VAR 344
void Arcade_Frame(void);

/* The player's progress in the cabinet's game rides with the saves: <save>.ENC beside <save>.LBA (ENCAPI.H EncApi_*Progress).
   A new game forgets it (InitGame); a save writes it, or removes a stale one (SaveGame); a load reads it and closes the game
   left open (LoadGame); a save deleted or renamed in the menu takes it along. */
void Arcade_NewGame(void);
void Arcade_GameSaved(const char *save);
void Arcade_GameLoaded(const char *save);
void Arcade_SaveDeleted(const char *save);

#endif

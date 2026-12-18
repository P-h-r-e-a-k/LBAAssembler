/* POPTERM: Popcorn on the computer terminal in Otringal's control tower (scene 85), where Adeline meant it to be -- see
 * POPTERM.CPP. */
#ifndef POPTERM_H
#define POPTERM_H

#include <SYSTEM/ADELINE_TYPES.H>

/* Popcorn full screen until it quits (Esc at its menu, as on DOS). With ms > 0, a test: it leaves by itself once that much of
   Popcorn's time has passed, run in fixed steps, the last picture written to shot. 1 played; 0 its files are missing. */
S32 PopTerm_Play(S32 ms, const char *shot);

/* LM_POPCORN, Twinsen's Action at the terminal in the tower: Popcorn asked for, played by PopTerm_Frame */
void PopTerm_Request(void);
/* The main loop's, each frame: the game asked for played, the game time standing still while it is, the scene faded back in */
void PopTerm_Frame(void);

#endif

#ifndef FOCUS_PAUSE_H
#define FOCUS_PAUSE_H

#include <SYSTEM/ADELINE_TYPES.H>

/* (LBA Assembler's own) Whether the game stops while its window is in the background: the
 * player's choice, lba2.cfg PauseOnFocusLoss (1 pause, the default and the original game's
 * behaviour; 0 keep playing), Options, console pause_on_focus_loss.
 *
 * Stopping is three things that follow the one choice: the game clock (TIMER.CPP), the sound
 * (FOCUS_AUDIO.CPP), and the loops with a clock of their own -- a film, the arcade, the
 * terminal -- which ask FocusPause_Stopped(). Kept running, the controller keeps driving the
 * game from the background too. */

/* The choice; set it through its settings row (CONFIG_FILE.CPP) so the hook below runs. */
extern S32 PauseOnFocusLoss;

/* The settings row's hook, and the boot's once the cfg is read: hands the choice to the
   clock, the sound and the controller. */
void FocusPause_Apply(S32 pause);

/* The Options rows: the other choice, applied and kept in lba2.cfg. */
void FocusPause_Toggle(void);

/* Whether the game stands still now for being in the background: as the clock does, so never
   in a run that ignores the focus (Timer_SetIgnoreFocus). */
S32 FocusPause_Stopped(void);

/* Who wants the controller to keep reaching the game while another window has the focus:
   the choice above, and two players at one PC (each window's pad goes on while the other
   window is the one clicked in). The controller listens in the background while either does. */
#define FOCUS_PADS_KEEP_PLAYING 1
#define FOCUS_PADS_TWO_PLAYERS 2
void FocusPause_PadsInBackground(S32 who, S32 on);

/* The console's focus command: a focus edge without the desktop's focus moving. */
void FocusPause_RegisterCommands(void);

#endif /* FOCUS_PAUSE_H */

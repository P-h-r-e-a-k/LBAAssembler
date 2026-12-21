#include "FOCUS_PAUSE.H"

#include "CONFIG_FILE.H" /* ConfigFile_Setting, WriteConfigValue */
#include "CONSOLE/CONSOLE.H"
#include "SETTINGS.H"    /* Settings_Apply */
#include <SYSTEM/LOG.H>
#include <SYSTEM/TIMER.H>  /* Timer_SetPauseOnFocusLoss, Timer_IgnoresFocus */
#include <SYSTEM/WINDOW.H> /* AppActive, AppFocusAudio_SetPauseOnFocusLoss */

#include <SDL3/SDL_events.h>
#include <SDL3/SDL_hints.h>
#include <SDL3/SDL_timer.h>
#include <SDL3/SDL_video.h>

#include <stdlib.h>
#include <string.h>

S32 PauseOnFocusLoss = TRUE;

static S32 s_padsInBackground = 0;

void FocusPause_PadsInBackground(S32 who, S32 on) {
    const S32 was = s_padsInBackground;
    if (on)
        s_padsInBackground |= who;
    else
        s_padsInBackground &= ~who;
    /* SDL takes this hint at any time; off, a pad's input is dropped while another window has
       the focus */
    if ((was != 0) != (s_padsInBackground != 0))
        SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, s_padsInBackground ? "1" : "0");
}

void FocusPause_Apply(S32 pause) {
    PauseOnFocusLoss = pause ? TRUE : FALSE;
    Timer_SetPauseOnFocusLoss(PauseOnFocusLoss);
    AppFocusAudio_SetPauseOnFocusLoss(PauseOnFocusLoss != FALSE);
    FocusPause_PadsInBackground(FOCUS_PADS_KEEP_PLAYING, !PauseOnFocusLoss);
}

void FocusPause_Toggle(void) {
    const T_SETTING *setting = ConfigFile_Setting("PauseOnFocusLoss");
    if (setting != NULL)
        Settings_Apply(setting, !PauseOnFocusLoss);
    else
        FocusPause_Apply(!PauseOnFocusLoss);
    WriteConfigValue("PauseOnFocusLoss", PauseOnFocusLoss);
    Log_Info("[focus] in the background: %s", PauseOnFocusLoss ? "the game pauses" : "the game keeps playing");
}

S32 FocusPause_Stopped(void) {
    /* (with the clock: a run that keeps ticking in the background -- the control harness,
       two players at one PC -- keeps its films and machines going there too) */
    return (!AppActive && PauseOnFocusLoss && !Timer_IgnoresFocus()) ? TRUE : FALSE;
}

/* The window's focus edge, put on SDL's own queue (thread-safe, so a timer may push it too): the clock, the sound, a film and the
   menus take it as they take an Alt-Tab. */
static void PushFocus(bool gained) {
    int count = 0;
    SDL_Window **windows = SDL_GetWindows(&count);
    SDL_Event event;
    SDL_zero(event);
    event.type = gained ? SDL_EVENT_WINDOW_FOCUS_GAINED : SDL_EVENT_WINDOW_FOCUS_LOST;
    event.window.windowID = (windows != NULL && count > 0) ? SDL_GetWindowID(windows[0]) : 0;
    SDL_free(windows);
    SDL_PushEvent(&event);
}

static Uint32 SDLCALL FocusBack(void *userdata, SDL_TimerID timer, Uint32 interval) {
    (void)userdata;
    (void)timer;
    (void)interval;
    PushFocus(true);
    return 0;
}

/* focus [lost|gained|away <ms>]: the choice above tried without the desktop's focus moving. "away" gives the focus back after ms
   on a timer of its own, as the desktop would: a paused game's frames wait on its clock, so nothing the game schedules by tick
   comes round to give it back. With no word: the choice, and the game clock against the wall clock. An edge stands in for a
   player's Alt-Tab, so a run that ignores the desktop's focus (--listen, --ignore-focus, --headless, a batch run) follows these
   edges from the first one on. */
static void cmd_focus(int argc, const char *argv[]) {
    if (argc < 2) {
        Log_Info("[focus] game clock %u ms, wall clock %u ms; in the background %s", (unsigned)TimerRefHR,
                 (unsigned)SDL_GetTicks(), PauseOnFocusLoss ? "the game pauses" : "the game keeps playing");
        return;
    }
    if (!strcmp(argv[1], "away") && argc >= 3 && atoi(argv[2]) > 0) {
        Timer_SetIgnoreFocus(0);
        PushFocus(false);
        SDL_AddTimer((Uint32)atoi(argv[2]), FocusBack, NULL);
        Log_Info("[focus] lost, back in %d ms", atoi(argv[2]));
        return;
    }
    const bool gained = !strcmp(argv[1], "gained");
    if (!gained && strcmp(argv[1], "lost")) {
        Console_Print("focus [lost|gained|away <ms>]");
        return;
    }
    Timer_SetIgnoreFocus(0);
    PushFocus(gained);
    Log_Info("[focus] %s", gained ? "gained" : "lost");
}

void FocusPause_RegisterCommands(void) {
    Console_RegisterCommandEx("focus", cmd_focus, "The window's focus lost or gained, as an Alt-Tab gives it",
                              "focus [lost|gained|away <ms>]",
                              "With no word, logs the game clock against the wall clock and what the game does in the "
                              "background (cfg PauseOnFocusLoss, cvar pause_on_focus_loss). away: lost now, gained after ms. "
                              "A run that ignores focus follows these edges from the first one on.");
}

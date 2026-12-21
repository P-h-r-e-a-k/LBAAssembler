/* The game clock while the window is in the background (TIMER.CPP HandleEventsTimer).
 *
 * A player chooses whether the game pauses there (lba2.cfg PauseOnFocusLoss, the default
 * and the original game's behaviour) or keeps playing. A pause drops the time spent away:
 * a lock alone is transparent and would credit the whole absence on return, ending every
 * deadline on TimerRefHR at once. The timer releases only the lock it took itself, so a
 * focus gain never frees a lock held by someone else, and a choice changed while the window
 * is away never leaves the clock stopped. A window that never had the focus keeps running.
 *
 * Driven in fixed-dt mode, so the wall clock is virtual and every step is 16 ms.
 * CPP-only host test; compiles the real TIMER.CPP.
 */
#include "../test_harness.h"
#include <SYSTEM/TIMER.H>

#include <string.h>

/* The window layer's focus flag, which the event pump updates after the timer has seen the
   event (ManageEvents). Kept in step here so the timer sees what it sees in the game. */
bool AppActive = true;

static void focus(bool gained) {
    PlatformEvent event;
    memset(&event, 0, sizeof(event));
    event.type = gained ? PLATFORM_EVENT_WINDOW_FOCUS_GAINED : PLATFORM_EVENT_WINDOW_FOCUS_LOST;
    HandleEventsTimer(&event);
    AppActive = gained;
}

static void ticks(int n) {
    for (int i = 0; i < n; i++) {
        Timer_FixedDtAdvance();
        ManageTime();
    }
}

static U32 start(S32 pause) {
    Timer_SetIgnoreFocus(0);
    Timer_SetPauseOnFocusLoss(pause);
    Timer_EnableFixedDt(16);
    ManageTime();
    return TimerRefHR;
}

static void test_a_pause_drops_the_time_away(void) {
    const U32 t0 = start(1);
    ticks(10);
    ASSERT_EQ_INT(160, (int)(TimerRefHR - t0));

    focus(false);
    ticks(100); /* 1.6 s in another window */
    ASSERT_EQ_INT(160, (int)(TimerRefHR - t0));

    focus(true);
    ManageTime();
    ASSERT_EQ_INT(160, (int)(TimerRefHR - t0)); /* not 1760: nothing caught up on */

    ticks(10);
    ASSERT_EQ_INT(320, (int)(TimerRefHR - t0));
}

static void test_keep_playing_runs_the_clock_away(void) {
    const U32 t0 = start(0);
    focus(false);
    ticks(100);
    ASSERT_EQ_INT(1600, (int)(TimerRefHR - t0));
    focus(true);
    ticks(10);
    ASSERT_EQ_INT(1760, (int)(TimerRefHR - t0));
}

static void test_a_choice_changed_while_away_frees_the_clock(void) {
    const U32 t0 = start(1);
    focus(false);
    ticks(10);
    Timer_SetPauseOnFocusLoss(0);
    focus(true);
    ticks(10);
    ASSERT_EQ_INT(160, (int)(TimerRefHR - t0));

    /* and from the next time away, the game keeps playing */
    focus(false);
    ticks(5);
    ASSERT_EQ_INT(240, (int)(TimerRefHR - t0));
    focus(true);
}

static void test_a_focus_gain_keeps_a_lock_it_did_not_take(void) {
    const U32 t0 = start(1);
    AppActive = false; /* the window's first focus, as at start-up */
    LockTimer();       /* someone else's lock, a render say */
    focus(true);
    ticks(5);
    ASSERT_EQ_INT(0, (int)(TimerRefHR - t0));
    UnlockTimer();
    ManageTime();
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0)); /* a lock is transparent: its 5 steps credited */
}

static void test_a_window_never_focused_keeps_running(void) {
    const U32 t0 = start(1);
    AppActive = false; /* started behind another window */
    focus(false);
    ticks(5);
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0));
    focus(true);
}

static void test_a_batch_run_ignores_the_focus(void) {
    const U32 t0 = start(1);
    Timer_SetIgnoreFocus(1);
    ASSERT_EQ_INT(1, (int)Timer_IgnoresFocus());
    focus(false);
    ticks(5);
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0));
    focus(true);
    Timer_SetIgnoreFocus(0);
    ASSERT_EQ_INT(0, (int)Timer_IgnoresFocus());
}

int main(void) {
    RUN_TEST(test_a_pause_drops_the_time_away);
    RUN_TEST(test_keep_playing_runs_the_clock_away);
    RUN_TEST(test_a_choice_changed_while_away_frees_the_clock);
    RUN_TEST(test_a_focus_gain_keeps_a_lock_it_did_not_take);
    RUN_TEST(test_a_window_never_focused_keeps_running);
    RUN_TEST(test_a_batch_run_ignores_the_focus);
    TEST_SUMMARY();
    return test_failures != 0;
}

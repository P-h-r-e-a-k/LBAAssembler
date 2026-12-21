/* The game clock while a script is paused at a breakpoint (SCRIPT_BREAKPOINT.CPP).
 *
 * The per-frame loop stops running scripts at a breakpoint but still moves every object, so
 * the clock has to stand still with them: with it running, a lift mid-ride (MOVE.CPP
 * GetDeltaMove) would fly past its stop for as long as the pause lasts, the script that stops
 * it at its point being the part paused. The paused time is dropped when the script runs on,
 * as the window in the background's is (UnlockTimerDropping), and a step's re-pause keeps the
 * one hold it has rather than taking another.
 *
 * Driven in fixed-dt mode, so the wall clock is virtual and every step is 16 ms.
 * CPP-only host test; compiles the real SCRIPT_BREAKPOINT.CPP and TIMER.CPP.
 */
#include "../test_harness.h"
#include <SYSTEM/TIMER.H>

#include "SCRIPT_BREAKPOINT.H"

/* TIMER.CPP's focus handling reads the window layer's flag; no focus events here. */
bool AppActive = true;

static void ticks(int n) {
    for (int i = 0; i < n; i++) {
        Timer_FixedDtAdvance();
        ManageTime();
    }
}

static U32 start(void) {
    ScriptBreakpoint_Clear();
    Timer_EnableFixedDt(16);
    ManageTime();
    return TimerRefHR;
}

static void test_a_breakpoint_holds_the_clock(void) {
    const U32 t0 = start();
    ScriptBreakpoint_Add(3, 1, 5);
    ticks(5);
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0));

    ASSERT_EQ_INT(1, (int)ScriptBreakpoint_Hit(3, 1, 5));
    ticks(100); /* 1.6 s looking at the paused script */
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0));

    /* continue: the console re-enters the paused actor's script, whose instruction runs */
    ScriptBreakpoint_Resume(0);
    ASSERT_EQ_INT(0, (int)ScriptBreakpoint_Hit(3, 1, 5));
    ScriptBreakpoint_SettleAfterResume();
    ASSERT_EQ_INT(0, (int)ScriptBreakpoint_IsPaused());
    ManageTime();
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0)); /* not 1680: the pause is not caught up on */

    ScriptBreakpoint_Clear();
    ticks(5);
    ASSERT_EQ_INT(160, (int)(TimerRefHR - t0));
}

static void test_a_step_keeps_the_one_hold(void) {
    const U32 t0 = start();
    ScriptBreakpoint_Add(3, 1, 5);
    ASSERT_EQ_INT(1, (int)ScriptBreakpoint_Hit(3, 1, 5));

    /* step: the paused instruction runs, and the next one pauses again */
    ScriptBreakpoint_Resume(1);
    ASSERT_EQ_INT(0, (int)ScriptBreakpoint_Hit(3, 1, 5));
    ASSERT_EQ_INT(1, (int)ScriptBreakpoint_Hit(3, 1, 7));
    ScriptBreakpoint_SettleAfterResume();
    ASSERT_EQ_INT(1, (int)ScriptBreakpoint_IsPaused());
    ticks(50);
    ASSERT_EQ_INT(0, (int)(TimerRefHR - t0));

    ScriptBreakpoint_Clear();
    ScriptBreakpoint_Resume(0);
    ASSERT_EQ_INT(0, (int)ScriptBreakpoint_Hit(3, 1, 7));
    ScriptBreakpoint_SettleAfterResume();
    ticks(5);
    ASSERT_EQ_INT(80, (int)(TimerRefHR - t0)); /* running: one hold taken, one given back */
}

int main(void) {
    RUN_TEST(test_a_breakpoint_holds_the_clock);
    RUN_TEST(test_a_step_keeps_the_one_hold);
    TEST_SUMMARY();
    return test_failures != 0;
}

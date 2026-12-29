/* The game clock over a stalled machine (TIMER.CPP STALL_MS).
 *
 * The game's loop stops for as long as the machine does: the disk or the graphics card held
 * by another program, the window held by its title bar. The next reading of the clock banks
 * 200 ms of it at most, so nothing covers the whole stall in one step, and what was left out
 * is counted (Timer_StallsDropped).
 *
 * The clock is the test's own, through Record_ClockHook, which ManageTime offers each reading.
 * CPP-only host test; compiles the real TIMER.CPP.
 */
#include "../test_harness.h"
#include <SYSTEM/TIMER.H>

bool AppActive = true;

static U32 s_now = 0;
static bool s_mine = false;

extern "C" void Record_ClockHook(U32 *now) {
    if (s_mine)
        *now = s_now;
}

extern "C" U32 LastTime;

static U32 start(U32 now) {
    s_mine = true;
    s_now = now;
    LastTime = now;
    ManageTime();
    return TimerRefHR;
}

static void pass(U32 ms) {
    s_now += ms;
    ManageTime();
}

static void test_frames_are_banked_whole(void) {
    const U32 t0 = start(5000), d0 = Timer_StallsDropped();
    for (int i = 0; i < 10; i++)
        pass(16);
    pass(120);
    pass(200);
    ASSERT_EQ_INT(480, (int)(TimerRefHR - t0));
    ASSERT_EQ_INT(0, (int)(Timer_StallsDropped() - d0));
}

static void test_a_stall_is_cut(void) {
    const U32 t0 = start(5000), d0 = Timer_StallsDropped();
    pass(16);
    pass(1424);
    ASSERT_EQ_INT(216, (int)(TimerRefHR - t0));
    ASSERT_EQ_INT(1224, (int)(Timer_StallsDropped() - d0));
    pass(16); /* and on from there */
    ASSERT_EQ_INT(232, (int)(TimerRefHR - t0));
}

static void test_a_long_lock_is_cut(void) {
    const U32 t0 = start(5000);
    LockTimer();
    pass(90);
    UnlockTimer();
    ManageTime();
    ASSERT_EQ_INT(90, (int)(TimerRefHR - t0));
    LockTimer();
    pass(3000);
    UnlockTimer();
    ManageTime();
    ASSERT_EQ_INT(290, (int)(TimerRefHR - t0));
}

static void test_the_clock_wraps(void) {
    const U32 t0 = start(0xFFFFFFF0u);
    pass(32);
    ASSERT_EQ_INT(32, (int)(TimerRefHR - t0));
    const U32 t1 = start(0xFFFFFFF0u);
    pass(5000);
    ASSERT_EQ_INT(200, (int)(TimerRefHR - t1));
}

static void test_the_pinned_clock_keeps_its_step(void) {
    s_mine = false;
    Timer_EnableFixedDt(1000);
    ManageTime();
    const U32 t0 = TimerRefHR;
    Timer_FixedDtAdvance();
    ManageTime();
    ASSERT_EQ_INT(1000, (int)(TimerRefHR - t0));
}

int main(void) {
    RUN_TEST(test_frames_are_banked_whole);
    RUN_TEST(test_a_stall_is_cut);
    RUN_TEST(test_a_long_lock_is_cut);
    RUN_TEST(test_the_clock_wraps);
    RUN_TEST(test_the_pinned_clock_keeps_its_step);
    TEST_SUMMARY();
    return test_failures != 0;
}

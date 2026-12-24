/* X87REAL.H's X87Round and X87Fistp round by the x87 control word, whatever it was set to.
 *
 * The polygon fillers set the x87 control word with fldcw (truncation for their spans), and the 3D
 * routines round through X87Round with whatever mode that left (issue 801 is a case of it), so what
 * X87Round does under a control word set that way is part of what the game draws. lrintl rounds by the
 * current mode; where long double is the x87's, the current mode is the control word's.
 *
 * LIB386/3D and LIB386/pol_work are built with -fno-math-errno so GCC emits lrintl as one fistp in line
 * rather than a library call. This file is built the same way and pins that the inline form still reads
 * the control word: a conversion through SSE (cvtsd2si, cvttsd2si) reads MXCSR instead, which fldcw does
 * not touch, and fails the truncating and directed cases here.
 *
 * Only where long double is the x87's (LDBL_MANT_DIG 64) with GCC or Clang on x86, the only hosts with an
 * x87 control word to set; elsewhere it reports a skip and passes.
 */

#include "test_harness.h"

#include <float.h>
#include <math.h>
#include <stdio.h>

#include "3D/X87REAL.H"
#include "POLYGON/ROUNDCHOP.H"

#if LDBL_MANT_DIG == 64 && (defined(__GNUC__) || defined(__clang__)) && (defined(__x86_64__) || defined(__i386__))
#define HAVE_X87_CW 1

static unsigned short ReadCw(void) {
    unsigned short cw;
    __asm__ __volatile__("fnstcw %0" : "=m"(cw));
    return cw;
}

static void WriteCw(unsigned short cw) { __asm__ __volatile__("fldcw %0" : : "m"(cw)); }

/* the control word's rounding field, bits 10-11 */
enum { RC_NEAREST = 0, RC_DOWN = 1, RC_UP = 2, RC_TRUNC = 3 };

/* what each mode makes of v, worked out without the FPU's mode: floorl, ceill and truncl do not read it */
static long double Expected(long double v, int rc) {
    switch (rc) {
    case RC_DOWN: return floorl(v);
    case RC_UP: return ceill(v);
    case RC_TRUNC: return truncl(v);
    default: {
        const long double f = floorl(v), d = v - f;
        if (d < 0.5L) return f;
        if (d > 0.5L) return f + 1;
        return fmodl(f, 2.0L) == 0 ? f : f + 1; /* a tie: to the even one */
    }
    }
}

static const long double Values[] = {2.5L, -2.5L, 3.5L, -3.5L, 2.7L, -2.7L, 0.5L, -0.5L, 1.25L, -1.75L, 123456.5L, -123456.5L, 1e9L + 0.5L};

static void test_round_follows_control_word(void) {
    const unsigned short saved = ReadCw();
    for (int rc = RC_NEAREST; rc <= RC_TRUNC; rc++) {
        WriteCw((unsigned short)((saved & ~0x0C00) | (rc << 10)));
        for (size_t k = 0; k < sizeof(Values) / sizeof(Values[0]); k++) {
            /* (through a volatile, so the compiler folds nothing at the mode it was built with) */
            volatile long double v = Values[k];
            const S32 want = (S32)Expected(v, rc);
            const S32 round = X87Round(v), fistp = X87Fistp(v);
            WriteCw(saved);
            if (round != want || fistp != want)
                printf("  mode %d, %.2Lf: X87Round %d, X87Fistp %d, the mode's %d\n", rc, (long double)v, (int)round, (int)fistp, (int)want);
            ASSERT_EQ_INT(want, round);
            ASSERT_EQ_INT(want, fistp);
            WriteCw((unsigned short)((saved & ~0x0C00) | (rc << 10)));
        }
    }
    WriteCw(saved);
}
#endif

/* ROUNDCHOP.H's scope: both units truncate inside it, and each has its caller's mode back after it, by whichever way it is left.
 * lrint is SSE's where the target has it (MXCSR), lrintl the x87's (the control word). */
static void ChopLeftEarly(int early, long *sse, long *x87) {
    volatile double d = -2.75;
    volatile long double l = 2.75L;
    RoundChop chop;
    *sse = lrint(d);
    *x87 = lrintl(l);
    if (early) return;
    *sse += 10 * lrint(d);
}

static void test_round_chop_scope(void) {
    volatile double d = -2.75;
    volatile long double l = 2.75L;
    for (int early = 0; early < 2; early++) {
        long sse = 0, x87 = 0;
        ASSERT_EQ_INT(-3, (int)lrint(d));
        ASSERT_EQ_INT(3, (int)lrintl(l));
        ChopLeftEarly(early, &sse, &x87);
        ASSERT_EQ_INT(early ? -2 : -22, (int)sse);
        ASSERT_EQ_INT(2, (int)x87);
        ASSERT_EQ_INT(-3, (int)lrint(d));
        ASSERT_EQ_INT(3, (int)lrintl(l));
    }
    {
        /* one inside another: the inner one gives truncation back, not round-to-nearest */
        RoundChop outer;
        long sse = 0, x87 = 0;
        ChopLeftEarly(1, &sse, &x87);
        const int after = (int)lrint(d), after87 = (int)lrintl(l);
        ASSERT_EQ_INT(-2, after);
        ASSERT_EQ_INT(2, after87);
    }
}

int main(void) {
    RUN_TEST(test_round_chop_scope);
#ifdef HAVE_X87_CW
    RUN_TEST(test_round_follows_control_word);
#else
    printf("  SKIP no x87 control word on this host (LDBL_MANT_DIG %d)\n", (int)LDBL_MANT_DIG);
#endif
    TEST_SUMMARY();
    return test_failures != 0;
}

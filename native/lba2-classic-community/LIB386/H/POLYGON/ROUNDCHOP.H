#pragma once

/* Truncation while a triangle is set up and filled, and the caller's rounding mode back at the end of the scope: the 1997
 * fillers' fldcw [Status_Int] / fldcw [Status_Float] pair.
 *
 * It is done for every triangle drawn, thousands a frame, and the C library's fegetround and fesetround are slow at it:
 * MinGW's go through a general routine that took about 200 ns for a triangle's three calls, a tenth of the frame in a scene
 * of many small ones. On x86 the two control words are written here directly, about 5 ns: the x87's, and SSE's where the
 * target has it. Elsewhere the library does it.
 *
 * The control words are written by volatile statements that also count as touching memory, so the compiler keeps the loads
 * and stores around them on their own side, as it does around the library's calls. */

#if (defined(__GNUC__) || defined(__clang__)) && (defined(__i386__) || defined(__x86_64__))
#define ROUNDCHOP_X86 1
#else
#include <fenv.h>
#endif

class RoundChop {
  public:
#ifdef ROUNDCHOP_X86
    RoundChop() {
        unsigned short chop;
        __asm__ __volatile__("fnstcw %0" : "=m"(Cw) : : "memory");
        chop = (unsigned short)(Cw | 0x0C00);
        __asm__ __volatile__("fldcw %0" : : "m"(chop) : "memory");
#ifdef __SSE__
        unsigned int chopSse;
        __asm__ __volatile__("stmxcsr %0" : "=m"(Mxcsr) : : "memory");
        chopSse = Mxcsr | 0x6000u;
        __asm__ __volatile__("ldmxcsr %0" : : "m"(chopSse) : "memory");
#endif
    }
    ~RoundChop() {
        __asm__ __volatile__("fldcw %0" : : "m"(Cw) : "memory");
#ifdef __SSE__
        __asm__ __volatile__("ldmxcsr %0" : : "m"(Mxcsr) : "memory");
#endif
    }

  private:
    unsigned short Cw;
#ifdef __SSE__
    unsigned int Mxcsr;
#endif
#else
    RoundChop() : Saved(fegetround()) { fesetround(FE_TOWARDZERO); }
    ~RoundChop() { fesetround(Saved); }

  private:
    int Saved;
#endif
    RoundChop(const RoundChop &);
    RoundChop &operator=(const RoundChop &);
};

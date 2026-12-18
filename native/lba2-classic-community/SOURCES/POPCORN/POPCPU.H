/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 *
 * The state the original program works on: its registers and flags, and the PC's first megabyte, which holds its own
 * image (code, data, stack) where DOS loads it, the BIOS data area and the CGA's video memory at B800:0000.
 * POPCODE.CPP, translated from POPCORN.EXE routine by routine, works on these exactly as the original instructions do;
 * POPMACHINE.CPP is the PC around it (the BIOS, DOS, the keyboard, the mouse, the speaker, the clock).
 *
 * Flags follow a 386 in real mode -- the machines the 1997 version was made for: shifts count modulo 32, MUL sets ZF/SF
 * from the low half. Only CF, ZF, SF and OF are kept; the program never reads PF or AF. */
#ifndef POPCPU_H
#define POPCPU_H

#include <stdint.h>

namespace Popcorn {

// Where DOS put the program: its PSP at 0800:0000 and its image at 0810:0000 (the reference runner's choice, so that the
// segment values the program keeps in its memory are the same in both)
enum : uint16_t { PSP_SEG = 0x0800, LOAD_SEG = 0x0810, CODE_SEG = LOAD_SEG + 0x1DAA, STACK_SEG = LOAD_SEG + 0x1D8A };

struct Cpu {
    union { uint16_t ax; struct { uint8_t al, ah; }; };
    union { uint16_t bx; struct { uint8_t bl, bh; }; };
    union { uint16_t cx; struct { uint8_t cl, ch; }; };
    union { uint16_t dx; struct { uint8_t dl, dh; }; };
    uint16_t si = 0, di = 0, bp = 0, sp = 0;
    uint16_t ds = 0, es = 0, ss = 0;
    static const uint16_t cs = CODE_SEG;
    bool cf = false, zf = false, sf = false, of = false, df = false, ifl = true;

    uint8_t *ram = nullptr;   // 1 MB (+ a little, for word accesses at its very end)

    Cpu() : ax(0), bx(0), cx(0), dx(0) {}

    // ---- memory ------------------------------------------------------------------------------------------------------
    uint8_t &m8(uint16_t seg, uint16_t off) { return ram[(((uint32_t)seg << 4) + off) & 0xFFFFF]; }
    uint16_t r16(uint16_t seg, uint16_t off) { return (uint16_t)(m8(seg, off) | (m8(seg, (uint16_t)(off + 1)) << 8)); }
    void w16(uint16_t seg, uint16_t off, uint16_t v) {
        m8(seg, off) = (uint8_t)v;
        m8(seg, (uint16_t)(off + 1)) = (uint8_t)(v >> 8);
    }
    void push16(uint16_t v) {
        sp = (uint16_t)(sp - 2);
        w16(ss, sp, v);
    }
    uint16_t pop16() {
        const uint16_t v = r16(ss, sp);
        sp = (uint16_t)(sp + 2);
        return v;
    }
    uint16_t flagsWord() const {
        return (uint16_t)(0x0002 | (cf ? 0x0001 : 0) | (zf ? 0x0040 : 0) | (sf ? 0x0080 : 0) | (ifl ? 0x0200 : 0) |
                          (df ? 0x0400 : 0) | (of ? 0x0800 : 0));
    }
    void setFlagsWord(uint16_t f) {
        cf = f & 0x0001;
        zf = f & 0x0040;
        sf = f & 0x0080;
        ifl = f & 0x0200;
        df = f & 0x0400;
        of = f & 0x0800;
    }
    int step() const { return df ? -1 : 1; }

    // ---- arithmetic -------------------------------------------------------------------------------------------------
    void zs8(uint8_t r) { zf = r == 0; sf = (r & 0x80) != 0; }
    void zs16(uint16_t r) { zf = r == 0; sf = (r & 0x8000) != 0; }

    uint8_t add8(uint8_t a, uint8_t b, int c = 0) {
        const unsigned r = (unsigned)a + b + c;
        const uint8_t v = (uint8_t)r;
        cf = r > 0xFF;
        of = ((a ^ v) & (b ^ v) & 0x80) != 0;
        zs8(v);
        return v;
    }
    uint16_t add16(uint16_t a, uint16_t b, int c = 0) {
        const uint32_t r = (uint32_t)a + b + c;
        const uint16_t v = (uint16_t)r;
        cf = r > 0xFFFF;
        of = ((a ^ v) & (b ^ v) & 0x8000) != 0;
        zs16(v);
        return v;
    }
    uint8_t adc8(uint8_t a, uint8_t b) { return add8(a, b, cf ? 1 : 0); }
    uint16_t adc16(uint16_t a, uint16_t b) { return add16(a, b, cf ? 1 : 0); }
    uint8_t sub8(uint8_t a, uint8_t b, int c = 0) {
        const unsigned r = (unsigned)a - b - c;
        const uint8_t v = (uint8_t)r;
        cf = (unsigned)a < (unsigned)b + c;
        of = ((a ^ b) & (a ^ v) & 0x80) != 0;
        zs8(v);
        return v;
    }
    uint16_t sub16(uint16_t a, uint16_t b, int c = 0) {
        const uint32_t r = (uint32_t)a - b - c;
        const uint16_t v = (uint16_t)r;
        cf = (uint32_t)a < (uint32_t)b + c;
        of = ((a ^ b) & (a ^ v) & 0x8000) != 0;
        zs16(v);
        return v;
    }
    uint8_t sbb8(uint8_t a, uint8_t b) { return sub8(a, b, cf ? 1 : 0); }
    uint16_t sbb16(uint16_t a, uint16_t b) { return sub16(a, b, cf ? 1 : 0); }
    uint8_t logic8(uint8_t v) { cf = of = false; zs8(v); return v; }
    uint16_t logic16(uint16_t v) { cf = of = false; zs16(v); return v; }
    uint8_t inc8(uint8_t a) { const uint8_t v = (uint8_t)(a + 1); of = v == 0x80; zs8(v); return v; }
    uint16_t inc16(uint16_t a) { const uint16_t v = (uint16_t)(a + 1); of = v == 0x8000; zs16(v); return v; }
    uint8_t dec8(uint8_t a) { const uint8_t v = (uint8_t)(a - 1); of = v == 0x7F; zs8(v); return v; }
    uint16_t dec16(uint16_t a) { const uint16_t v = (uint16_t)(a - 1); of = v == 0x7FFF; zs16(v); return v; }
    uint8_t neg8(uint8_t a) { const uint8_t v = (uint8_t)(0 - a); cf = a != 0; of = a == 0x80; zs8(v); return v; }
    uint16_t neg16(uint16_t a) { const uint16_t v = (uint16_t)(0 - a); cf = a != 0; of = a == 0x8000; zs16(v); return v; }

    // ---- shifts and rotates (the count masked to 5 bits, as a 386 does; a count of 0 changes nothing) ---------------
    uint8_t shl8(uint8_t a, unsigned n) {
        n &= 0x1F;
        if (!n) return a;
        const unsigned r = (unsigned)a << n;
        const uint8_t v = (uint8_t)r;
        cf = n <= 8 ? ((r >> 8) & 1) != 0 : false;
        of = (((v >> 7) & 1) != 0) != cf;
        zs8(v);
        return v;
    }
    uint16_t shl16(uint16_t a, unsigned n) {
        n &= 0x1F;
        if (!n) return a;
        const uint32_t r = (uint32_t)a << n;
        const uint16_t v = (uint16_t)r;
        cf = n <= 16 ? ((r >> 16) & 1) != 0 : false;
        of = (((v >> 15) & 1) != 0) != cf;
        zs16(v);
        return v;
    }
    uint8_t shr8(uint8_t a, unsigned n) {
        n &= 0x1F;
        if (!n) return a;
        cf = n <= 8 ? ((a >> (n - 1)) & 1) != 0 : false;
        const uint8_t v = n < 8 ? (uint8_t)(a >> n) : 0;
        of = n == 1 ? (a & 0x80) != 0 : false;
        zs8(v);
        return v;
    }
    uint16_t shr16(uint16_t a, unsigned n) {
        n &= 0x1F;
        if (!n) return a;
        cf = n <= 16 ? ((a >> (n - 1)) & 1) != 0 : false;
        const uint16_t v = n < 16 ? (uint16_t)(a >> n) : 0;
        of = n == 1 ? (a & 0x8000) != 0 : false;
        zs16(v);
        return v;
    }
    uint8_t rcl8(uint8_t a, unsigned n) {
        n = (n & 0x1F) % 9;
        for (unsigned i = 0; i < n; i++) {
            const bool out = (a & 0x80) != 0;
            a = (uint8_t)((a << 1) | (cf ? 1 : 0));
            cf = out;
        }
        if (n) of = (((a >> 7) & 1) != 0) != cf;
        return a;
    }
    uint8_t rcr8(uint8_t a, unsigned n) {
        n = (n & 0x1F) % 9;
        for (unsigned i = 0; i < n; i++) {
            const bool out = (a & 1) != 0;
            a = (uint8_t)((a >> 1) | (cf ? 0x80 : 0));
            cf = out;
        }
        if (n) of = (((a >> 7) ^ (a >> 6)) & 1) != 0;
        return a;
    }
    uint16_t ror16(uint16_t a, unsigned n) {
        n &= 0x1F;
        if (!n) return a;
        const unsigned k = n & 15;
        const uint16_t v = k ? (uint16_t)((a >> k) | (a << (16 - k))) : a;
        cf = (v & 0x8000) != 0;
        of = (((v >> 15) ^ (v >> 14)) & 1) != 0;
        return v;
    }

    // ---- multiply and divide ----------------------------------------------------------------------------------------
    void mul8(uint8_t b) {
        ax = (uint16_t)(al * b);
        cf = of = ah != 0;
        zs8(al);
    }
    void mul16(uint16_t b) {
        const uint32_t r = (uint32_t)ax * b;
        ax = (uint16_t)r;
        dx = (uint16_t)(r >> 16);
        cf = of = dx != 0;
        zs16(ax);
    }
    void imul16(uint16_t b) {
        const int32_t r = (int32_t)(int16_t)ax * (int16_t)b;
        ax = (uint16_t)r;
        dx = (uint16_t)((uint32_t)r >> 16);
        cf = of = r != (int32_t)(int16_t)ax;
        zs16(ax);
    }
    void div8(uint8_t b);       // divide errors end the program, as DOS would (POPMACHINE.CPP)
    void div16(uint16_t b);
    void idiv16(uint16_t b);
};

}

#endif

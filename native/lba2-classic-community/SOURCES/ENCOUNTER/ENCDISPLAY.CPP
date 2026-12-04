// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// display.s (and the arrow drawing of game_utils.s): sprites, the proportional font, rectangles, the frame, the fades.
//
// Where his routines take several frames of 6502 time (the cross fade, the big copies) the port spends the same time:
// Cycles() lets the frames pass as the original's CPU would, so the effects show the same way.
#include "ENCPORT.H"

namespace Encounter {

// ==== CPU time ==========================================================================================================

// 6502 time in this file: his instruction cycles (exact\asmcycles.py), +1 for each indexed read crossing a page
// (PageCross), +1 for each taken branch crossing a page as Oricutron counts it: the page of the branch's opcode against
// the target's (exact\dis.py marks them b*).

// The 200 Hz ticks come 4993 cycles apart. In the game's time (the 50 Hz interrupt's 884 and each tick's usual 75
// taken out) the frame's first three fall here; the game meets those it is busy for, and their time beyond the usual
// (the sound's) delays it there and then.
static const int kIrqTickAt[3] = {4993 - 884, 2 * 4993 - 884 - 75, 3 * 4993 - 884 - 2 * 75};

void Port::Cycles(int n) {
    int from = cycleDebt;               // where this stretch of the game's time starts in the frame
    cycleDebt += n;
    chunkCycles += n;
    for (;;) {
        if (irqTicksDone < 3 && cycleDebt >= kIrqTickAt[irqTicksDone] && VW("_IrqCallback50hz", 1) != 0 &&
            V("_IrqCounter") > 1) {
            // a tick before the stretch's start came while the time was not the game's (a load): no delay then
            const bool busy = from < kIrqTickAt[irqTicksDone];
            irqTicksDone++;
            IrqTick();
            if (busy) {
                cycleDebt += irqTickExtra;
                chunkCycles += irqTickExtra;
            }
            continue;
        }
        if (cycleDebt < cyclesPerFrame) break;
        cycleDebt -= cyclesPerFrame;
        m.WaitIRQ();
        // an interrupt longer than usual (keys, the countdown's second, the sound) takes its time from the game's
        const int extra = irqExtraCycles + irqEarlyExtraCycles;
        cycleDebt += extra;
        chunkCycles += extra;
        irqExtraCycles = irqEarlyExtraCycles = 0;
        from = 0;
    }
}

uint16_t Port::Mul40(uint8_t line) {
    return (uint16_t)(M((uint16_t)(A("_gTableMulBy40Low") + line)) | (M((uint16_t)(A("_gTableMulBy40High") + line)) << 8));
}
uint8_t Port::DivBy6(uint8_t x) { return M((uint16_t)(A("_gTableDivBy6") + x)); }
uint8_t Port::Modulo6(uint8_t x) { return M((uint16_t)(A("_gTableModulo6") + x)); }

// ==== blits =============================================================================================================

// A sprite with its mask in the top two bits of each byte (00 erase, 01/10 partial, 11 keep the background)
void Port::BlitSprite() {
    uint16_t source = VW("_gDrawSourceAddress"), target = VW("_gDrawAddress");
    const uint16_t tableMask = A("_TableMask");
    uint8_t h = V("_gDrawHeight");
    const int bplLoopX = Taken(A("_BlitSprite") + 49), bneLoopY = Taken(A("_BlitSprite") + 77);
    Cycles(6 + 32);                                                   // jsr, the two pointers, ldx height
    do {
        int8_t y = (int8_t)(V("_gDrawWidth") - 1);
        int c = 9;                                                    // stx saveY, ldy width, dey
        do {
            const uint8_t s = M((uint16_t)(source + (uint8_t)y));
            uint8_t &t = M((uint16_t)(target + (uint8_t)y));
            t = (uint8_t)(((t & M((uint16_t)(tableMask + (s >> 6)))) | s) & (63 + 64));
            // lda (src),y rol rol rol and tax lda (dst),y and _TableMask,x ora (src),y and sta (dst),y dey bpl
            c += 39 + bplLoopX + 2 * PageCross(source, (uint8_t)y) + PageCross(target, (uint8_t)y) + PageCross(tableMask, s >> 6);
            y--;
        } while (y >= 0);
        c -= bplLoopX - 2;                                            // the last bpl falls through
        c += 15 + (((source & 0xFF) + V("_gSourceStride")) > 0xFF ? 4 : 0);   // clc lda adc sta bcc (inc)
        c += 13 + (((target & 0xFF) + 40) > 0xFF ? 4 : 0);
        c += 5 + (h != 1 ? bneLoopY : 2);                             // ldx saveY, dex, bne
        source = (uint16_t)(source + V("_gSourceStride"));
        target += 40;
        Cycles(c);
    } while (--h);
    Cycles(6);
}

// A straight copy (no mask)
void Port::BlitRectangle() {
    uint16_t source = VW("_gDrawSourceAddress"), target = VW("_gDrawAddress");
    uint8_t h = V("_gDrawHeight");
    const int bplLoopX = Taken(A("_BlitRectangle") + 32), bneLoopY = Taken(A("_BlitRectangle") + 58);
    Cycles(6 + 32);                                                   // jsr, the two pointers, ldx height
    do {
        int8_t y = (int8_t)(V("_gDrawWidth") - 1);
        int c = 6;                                                    // ldy width, dey
        do {
            M((uint16_t)(target + (uint8_t)y)) = M((uint16_t)(source + (uint8_t)y));
            c += 13 + bplLoopX + PageCross(source, (uint8_t)y);       // lda (src),y sta (dst),y dey bpl
            y--;
        } while (y >= 0);
        c -= bplLoopX - 2;                                            // the last bpl falls through
        c += 15 + (((source & 0xFF) + V("_gSourceStride")) > 0xFF ? 4 : 0);   // clc lda adc sta bcc (inc)
        c += 13 + (((target & 0xFF) + 40) > 0xFF ? 4 : 0);
        c += 2 + (h != 1 ? bneLoopY : 2);                             // dex, bne
        source = (uint16_t)(source + V("_gSourceStride"));
        target += 40;
        Cycles(c);
    } while (--h);
    Cycles(6);
}

// ==== the proportional font (12x14 italics) =============================================================================

// The string at _gDrawExtraData at (_gDrawPosX, _gDrawPosY) of the buffer at _gDrawAddress: white text over black
// when the pattern has pixels, black over white otherwise. 13 + n moves down n scanlines, a negative byte moves the pen.
void Port::PrintFancyFont() {
    const bool orMode = (V("_gDrawPattern") & 63) != 0;
    const uint8_t eorValue = orMode ? 0x00 : 0x7F;
    uint16_t baseLine = (uint16_t)(VW("_gDrawAddress") + Mul40(V("_gDrawPosY")));
    uint16_t message = VW("_gDrawExtraData");
    uint8_t x_position = V("_gDrawPosX");
    uint8_t &prevChar = V("reg1"), &curChar = V("reg2");
    const uint16_t font = A("_gFont12x14"), fontWidth = A("_gFont12x14Width"), shiftBuffer = A("_gShiftBuffer");
    // jsr; the and/or mode (or: bne taken, ldy ldx; and: bne, ldy ldx, bne); the four code patches, the baseline,
    // the message pointer, the position, the kerning reset
    Cycles(6 + 6 + (orMode ? 7 : 9) + 77 + PageCross(A("_gTableMulBy40Low"), V("_gDrawPosY")) +
           PageCross(A("_gTableMulBy40High"), V("_gDrawPosY")));
    // bmi negative_value, bne loop_character: both cross a page in EN
    const int bmiNegativeValue = Taken(A("continue_mode") + 68), bneLoopCharacter = Taken(A("negative_value") + 11);
    // continue: inc messagePtr, bne (or the inc of the high byte), bne loop_character
    auto next = [&]() { message++; Cycles(((message & 0xFF) ? 8 : 12) + bneLoopCharacter); };
    curChar = 0;
    for (;;) {
        prevChar = curChar;
        const uint8_t c = M(message);
        curChar = c;
        Cycles(16);                                                   // lda sta, ldy #0, lda (messagePtr),y sta
        if (!c) { Cycles(3); break; }                                 // beq end_of_string
        if (c & 0x80) {
            x_position = (uint8_t)(x_position + c);       // kerning by hand
            Cycles(2 + bmiNegativeValue + 8);                         // beq, bmi, clc adc sta
            next();
            continue;
        }
        if (c == 13) {
            // carriage return: back to the left margin, down by the scanline count that follows
            x_position = V("_gDrawPosX");
            message++;
            const uint8_t lines = M(message);
            // beq bmi cmp bne, lda sta, inc (bne / inc); lda (messagePtr),y tax clc lda adc sta lda adc sta, bne continue
            Cycles(8 + 7 + ((message & 0xFF) ? 8 : 12) + 29 + PageCross(A("_gTableMulBy40Low"), lines) +
                   PageCross(A("_gTableMulBy40High"), lines) + 3);
            baseLine = (uint16_t)(baseLine + Mul40(lines));
            next();
            continue;
        }
        const uint8_t index = (uint8_t)(c - 32);
        uint8_t widthChar = M((uint16_t)(fontWidth + index));
        uint16_t fontPtr = (uint16_t)(font + (uint8_t)(index * 2));
        // beq bmi cmp bne (taken); sec sbc tax ldy width,x sty asl clc adc sta lda adc sta
        Cycles(9 + 29 + PageCross(fontWidth, index));
        GetKerningValue();
        const uint8_t x = (uint8_t)(x_position - V("reg3"));
        const unsigned nextX = (unsigned)x + widthChar + 1;   // +1: the characters don't touch
        x_position = (uint8_t)nextX;
        uint16_t target = (uint16_t)(baseLine + DivBy6(x) + (nextX > 0xFF ? 1 : 0));
        const uint16_t shiftTable = (uint16_t)(shiftBuffer + Modulo6(x) * 128);
        // the position, the target, the shift table pointer, dec width_char
        Cycles(75 + PageCross(A("_gTableDivBy6"), x) + PageCross(A("_gTableModulo6"), x));
        widthChar--;
        do {
            uint16_t scanline = target;
            int cc = 14;                                              // the scanline pointer, ldx #14
            for (int line = 0; line < 14; line++) {
                const uint8_t v = (uint8_t)((M(fontPtr) & 63) << 1);
                const uint8_t left = M((uint16_t)(shiftTable + v)) ^ eorValue;
                uint8_t &t0 = M(scanline);
                t0 = orMode ? (uint8_t)(t0 | left) : (uint8_t)(t0 & left);
                const uint8_t right = M((uint16_t)(shiftTable + v + 1)) ^ eorValue;
                uint8_t &t1 = M((uint16_t)(scanline + 1));
                t1 = orMode ? (uint8_t)(t1 | right) : (uint8_t)(t1 & right);
                // the two bytes (shift table reads, the and/ora (scanlinePtr),y at y=1)
                cc += 62 + PageCross(shiftTable, v) + PageCross(shiftTable, (uint8_t)(v + 1)) + PageCross(scanline, 1);
                cc += 13 + (((fontPtr & 0xFF) + 95 * 2) > 0xFF ? 4 : 0);   // the font pointer
                cc += 13 + (((scanline & 0xFF) + 40) > 0xFF ? 4 : 0);      // the scanline pointer
                cc += 2 + (line < 13 ? 3 : 2);                              // dex, bne
                fontPtr += 95 * 2;
                scanline += 40;
            }
            target++;
            cc += (target & 0xFF) ? 8 : 12;                          // inc targetPtr (bne / inc)
            fontPtr = (uint16_t)(fontPtr - (95 * 2 * 14 - 1));
            widthChar = (uint8_t)(widthChar - 6);
            cc += 28 + ((widthChar & 0x80) ? 2 + 3 : 3);              // the font pointer back, width -= 6, bpl (jmp)
            Cycles(cc);
        } while (!(widthChar & 0x80));
        next();
    }
    SetVW("_gDrawExtraData", (uint16_t)(message + 1));
    Cycles(26);                                                       // end_of_string: the pointer, rts
}

// Bubble sort of the kerning table by (first, second) character
void Port::SortKerningTable() {
    const uint16_t t = A("_gFont12x14Kerning");
    auto pc = [&](int off, uint8_t x) { return PageCross((uint16_t)(t + off), x); };
    // beq end_pass, bne no_swap, bcs no_swap, bne compare_loop, bne restart: all cross a page in EN
    const int beqEndPass = Taken(A("compare_loop") + 3), bneNoSwap = Taken(A("compare_loop") + 10);
    const int bcsNoSwap = Taken(A("compare_loop") + 18), bneCompareLoop = Taken(A("no_swap") + 3);
    const int bneRestart = Taken(A("end_pass") + 2);
    int c = 6;                                                        // jsr
    bool swapped;
    do {
        swapped = false;
        c += 5;                                                       // ldx stx
        for (uint8_t x = 0;; x = (uint8_t)(x + 3)) {
            const uint8_t next0 = M((uint16_t)(t + x + 3));
            c += 4 + pc(3, x);
            if (!next0) { c += beqEndPass; break; }                   // beq end_pass
            bool swap;
            const uint8_t cur0 = M((uint16_t)(t + x));
            c += 2 + 4 + pc(0, x);
            if (next0 < cur0) { swap = true; c += 3; }
            else if (next0 > cur0) { swap = false; c += 2 + bneNoSwap; }   // bne no_swap
            else {
                swap = M((uint16_t)(t + x + 4)) < M((uint16_t)(t + x + 1));
                c += 2 + 2 + 4 + pc(4, x) + 4 + pc(1, x) + (swap ? 2 : bcsNoSwap);   // bcs no_swap
            }
            if (swap) {
                for (int i = 0; i < 3; i++) {
                    const uint8_t a = M((uint16_t)(t + x + i));
                    M((uint16_t)(t + x + i)) = M((uint16_t)(t + x + 3 + i));
                    M((uint16_t)(t + x + 3 + i)) = a;
                    c += 20 + pc(i, x) + pc(3 + i, x);                // ldy lda sta tya sta
                }
                c += 5;                                               // inc tmp0
                swapped = true;
            }
            c += 6;                                                   // inx inx inx
            if (!(uint8_t)(x + 3)) { c += 2; break; }
            c += bneCompareLoop;                                      // bne compare_loop
        }
        c += 3 + (swapped ? bneRestart : 2);                          // lda tmp0, bne restart
        if (c > 4000) { Cycles(c); c = 0; }
    } while (swapped);
    Cycles(c + 6);
}

void Port::GetKerningValue() {
    uint8_t &kerning = V("reg3");
    kerning = 0;
    const uint8_t prev = V("reg1"), cur = V("reg2");
    // jsr; lda #0 sta tax lda prev_char; beq (taken: rts)
    if (!prev) { Cycles(6 + 10 + Taken(A("_GetKerningValue") + 7) + 6); return; }   // nothing for the first character
    const uint16_t t = A("_gFont12x14Kerning");
    const int beqEndKerning = Taken(A("loop_kerning") + 3), bneLoopKerning = Taken(A("next_pair") + 3);
    int c = 6 + 10 + 2;
    for (uint8_t x = 0;; x = (uint8_t)(x + 3)) {
        const uint8_t a = M((uint16_t)(t + x));
        c += 4 + PageCross(t, x);                                     // lda table,x
        if (!a) { Cycles(c + beqEndKerning + 6); return; }            // beq end_kerning: rts
        c += 2 + 3;                                                   // beq, cmp prev_char
        if (a > prev) { Cycles(c + 2 + 3 + 6); return; }              // bcc, bne end_kerning: rts
        if (a == prev) {
            c += 2 + 2 + 4 + PageCross((uint16_t)(t + 1), x) + 3;     // bcc bne, lda table+1,x cmp cur_char
            const uint8_t b = M((uint16_t)(t + x + 1));
            if (b > cur) { Cycles(c + 2 + 3 + 6); return; }
            if (b == cur) {
                kerning = M((uint16_t)(t + x + 2));
                Cycles(c + 2 + 2 + 4 + PageCross((uint16_t)(t + 2), x) + 3 + 6);   // bcc bne, lda sta, rts
                return;
            }
        }
        c += 3 + 6;                                                   // bcc next_pair, inx inx inx
        if (!(uint8_t)(x + 3)) { Cycles(c + 2 + 6); return; }         // bne falls through: rts
        c += bneLoopKerning;                                          // bne loop_kerning
    }
}

// ==== rectangles ========================================================================================================

void Port::DrawFilledRectangle() {
    const uint8_t posX = V("_gDrawPosX"), pattern = V("_gDrawPattern");
    const uint16_t baseLine = (uint16_t)(VW("_gDrawAddress") + Mul40(V("_gDrawPosY")));
    const uint8_t leftOffset = DivBy6(posX);
    uint16_t drawPtr = (uint16_t)(baseLine + leftOffset);
    const uint16_t maskLeft = A("_gBitPixelMaskLeft"), maskRight = A("_gBitPixelMaskRight");
    const uint8_t lm = M((uint16_t)(maskLeft + Modulo6(posX))) | 64, lmi = lm ^ 0x3F;
    const uint8_t xr = (uint8_t)(posX + V("_gDrawWidth") - 1);
    const uint8_t byteCount = (uint8_t)(DivBy6(xr) - leftOffset);
    const uint8_t rm = M((uint16_t)(maskRight + Modulo6(xr))) | 64, rmi = rm ^ 0x3F;
    uint8_t h = V("_gDrawHeight");
    const int bneLoopNextLine = Taken(A("next_line") + 14);           // crosses a page in EN
    {
        // jsr; the base line, drawPtr, the left mask, byteCount, the right mask, ldx height (each table read by index)
        const uint8_t posY = V("_gDrawPosY");
        Cycles(6 + 125 + PageCross(A("_gTableMulBy40Low"), posY) + PageCross(A("_gTableMulBy40High"), posY) +
               PageCross(A("_gTableDivBy6"), posX) + PageCross(A("_gTableModulo6"), posX) +
               PageCross(maskLeft, Modulo6(posX)) + PageCross(A("_gTableDivBy6"), xr) +
               PageCross(A("_gTableModulo6"), xr) + PageCross(maskRight, Modulo6(xr)));
    }
    do {
        int c = 6;                                                    // stx tmp5, lda tmp1
        if (!byteCount) {
            // start and end in the same byte
            const uint8_t fill = pattern & lm & rm;
            const uint8_t keep = (uint8_t)(((lm & rm) | 64) ^ 0x3F);
            M(drawPtr) = (uint8_t)((M(drawPtr) & keep) | fill);
            c += 2 + 45 + 3;                                          // bne, the masks, lda and ora sta, jmp next_line
        } else {
            M(drawPtr) = (uint8_t)((M(drawPtr) & lmi) | (pattern & lm));
            uint8_t y = 0;
            for (uint8_t x = byteCount; --x;) { y++; M((uint16_t)(drawPtr + y)) = pattern; }
            y++;
            M((uint16_t)(drawPtr + y)) = (uint8_t)((M((uint16_t)(drawPtr + y)) & rmi) | (pattern & rm));
            // bne (taken), the left byte, lda pattern ldx; repeat_loop: dex beq iny sta (zp),y bne per middle byte,
            // dex beq (taken); the right byte (lda (tmp0),y at y = byteCount)
            c += 3 + 29 + 7 + 15 * (byteCount - 1) + 5 + 29 + PageCross(drawPtr, byteCount);
        }
        c += 13 + (((drawPtr & 0xFF) + 40) > 0xFF ? 4 : 0);           // clc lda adc sta bcc (inc)
        c += 5 + (h != 1 ? bneLoopNextLine : 2);                      // ldx dex, bne loop_next_line
        drawPtr += 40;
        Cycles(c);
    } while (--h);
    Cycles(6);
}

void Port::DrawHorizontalLine() {
    const uint8_t saved = V("_gDrawHeight");
    V("_gDrawHeight") = 1;
    Cycles(6 + 13);                                                   // jsr, lda pha lda sta
    DrawFilledRectangle();
    V("_gDrawHeight") = saved;
    Cycles(14);                                                       // pla sta rts
}

void Port::DrawVerticalLine() {
    const uint8_t saved = V("_gDrawWidth");
    V("_gDrawWidth") = 1;
    Cycles(6 + 13);                                                   // jsr, lda pha lda sta
    DrawFilledRectangle();
    V("_gDrawWidth") = saved;
    Cycles(14);                                                       // pla sta rts
}

// The 12 text lines under the picture (his loop leaves $BD00-$BEDF alone)
void Port::ClearTextWindow() {
    for (int x = 0; x < 256; x++) {
        M((uint16_t)(0xBB80 + 40 * 16 + x)) = ' ';
        M((uint16_t)(0xBFDF - 255 + x)) = ' ';
    }
    const int bneLoop = Taken(A("_ClearTextWindow") + 11);
    Cycles(6 + 4 + 256 * (12 + bneLoop) - (bneLoop - 2) + 6);         // jsr, lda ldx, sta sta dex bne, rts
}

// ==== the scene picture =================================================================================================

void Port::AddFancyImageFrame() {
    const uint16_t ib = A("_ImageBuffer");
    // the white and black line at the very top
    for (int x = 40; x; x--) {
        M((uint16_t)(ib + 40 * 0 - 1 + x)) = 0x7F;
        M((uint16_t)(ib + 40 * 1 - 1 + x)) = 0x40;
    }
    // the junctions at the top left and right
    M((uint16_t)(ib + 40 * 1 + 0)) = 0x60;
    M((uint16_t)(ib + 40 * 1 + 39)) = 0x41;
    // the white and black line on each side
    uint16_t p = (uint16_t)(ib + 40 * 2);
    int c = 6 + 2 + (40 * 19 - 1) + 24;                               // jsr, the top lines, the pointer, the junctions
    const int bneLoopSides = Taken(A("loop_sides") + 32);
    for (int x = 128 - 2 - 3; x; x--, p += 40) {
        M(p) = (uint8_t)((M(p) & 0xEF) | 0x60);
        M((uint16_t)(p + 39)) = (uint8_t)((M((uint16_t)(p + 39)) & 0xFD) | 0x41);
        // the two read-modify-writes (lda (tmp0),y at y=39), the pointer (bcc or inc), dex bne
        c += 47 + PageCross(p, 39) + (((p & 0xFF) + 40) > 0xFF ? 4 : 0) + (x > 1 ? 2 + bneLoopSides : 4);
    }
    Cycles(c + 2 + (20 * 39 - 1) + 24 + 6);                           // the bottom lines, the junctions, rts
    // the three lines at the bottom
    for (int x = 20; x; x--) {
        M((uint16_t)(ib + 40 * 126 - 1 + x)) = 0x7F;
        M((uint16_t)(ib + 40 * 126 - 1 + 40 - 20 + x)) = 0x7F;
        M((uint16_t)(ib + 40 * 125 - 1 + x)) = 0x40;
        M((uint16_t)(ib + 40 * 127 - 1 + x)) = 0x40;
        M((uint16_t)(ib + 40 * 125 - 1 + 40 - 20 + x)) = 0x40;
        M((uint16_t)(ib + 40 * 127 - 1 + 40 - 20 + x)) = 0x40;
    }
    // the junctions at the bottom left and right
    M((uint16_t)(ib + 40 * 125 + 0)) = 0x70;
    M((uint16_t)(ib + 40 * 125 + 39)) = 0x43;
    M((uint16_t)(ib + 40 * 126 + 0)) = 0x5F;
    M((uint16_t)(ib + 40 * 126 + 39)) = 0x7E;
}

void Port::BlitBufferToHiresWindow() {
    Cycles(6);                                                        // jsr
    AddFancyImageFrame();
    DrawArrows();
    Cycles(-6);                                                       // falls into NoFrameNoArrows
    BlitBufferToHiresWindowNoFrameNoArrows();
}

void Port::BlitBufferToHiresWindowNoFrameNoArrows() {
    M((uint16_t)(A("_ImageBuffer") + 40 * 128)) = ATTRIBUTE_TEXT;     // force back to TEXT
    Cycles(6 + 2 + 4);                                                // jsr, lda sta
    CrossFadeBufferToHiresWindow();
    Cycles(6);                                                        // rts
}

// Six passes of an ordered dither from the screen to the buffer; each pass also eats two seconds of the clock
void Port::CrossFadeBufferToHiresWindow() {
    SetVW("_gDrawPatternAddress", (uint16_t)(A("_6x6DitherMatrix") + 6 * 2));
    Cycles(6 + 14);                                                   // jsr, the pattern pointer, ldx #1
    for (int x = 1; x != 13; x += 2) {
        int c = 7;                                                    // txa pha cpx
        if (x == 5) {
            M(0xBB80 + 40 * 0) = ATTRIBUTE_HIRES | 128;               // half way: the HIRES attribute turns white
            c += 8;
        } else {
            c += 3;
        }
        Cycles(c);
        BlendBufferToHiresWindowInternal();
        // Dom thought 6 seconds was too short, he lost when he was busy with the clay and the water
        c = 4;                                                        // sei cli
        for (int i = 0; i < 4; i++) {
            CountSecondDown();
            c += 6 + countSecondCycles;
        }
        const uint16_t pattern = VW("_gDrawPatternAddress");
        SetVW("_gDrawPatternAddress", (uint16_t)(pattern + 6 * 2));
        c += 12 + (((pattern & 0xFF) + 12) > 0xFF ? 8 : 3);          // clc lda adc sta, bcc (or the inc)
        c += 12 + (x + 2 != 13 ? 3 : 2);                              // pla tax inx inx cpx, bne (no page cross for Oricutron)
        Cycles(c);
    }
    Cycles(6);
}

void Port::BlendBufferToHiresWindowInternal() {
    uint16_t source = A("_ImageBuffer"), screen = 0xA000;
    const uint16_t patterns = VW("_gDrawPatternAddress");
    const uint16_t modulo = A("_gTableModulo6");
    const int bneLoopNextLine = Taken(A("auto_screen_ptr3__") + 41);
    Cycles(6 + 58);                                                   // jsr, the pointers
    for (int x = 0; x < 128; x++) {
        const uint8_t m6 = Modulo6((uint8_t)x);
        const uint8_t pattern = M((uint16_t)(patterns + m6));
        int c = 16 + PageCross(modulo, x) + PageCross(patterns, m6);
        for (int y = 39; y >= 0; y--) {
            uint8_t &s = M((uint16_t)(screen + y));
            s = (uint8_t)(((s ^ M((uint16_t)(source + y))) & pattern) ^ s);
            c += 24 + 3 * PageCross(screen, y);                       // lda eor and eor sta dey bpl
        }
        c -= 1;                                                       // the last bpl falls through
        c += 24 + (((source & 0xFF) + 40) > 0xFF ? 26 : 3);           // the four pointers, bcc (or the four incs)
        c += 4 + (x < 127 ? bneLoopNextLine : 2);                     // inx cpx bne
        source += 40;
        screen += 40;
        Cycles(c);
    }
    Cycles(6);
}

void Port::BlitBufferToHiresWindowInternal() {
    const uint16_t ib = A("_ImageBuffer");
    const int bneLoop = Taken(A("_BlitBufferToHiresWindowInternal") + 123);
    Cycles(6 + 2);                                                    // jsr, ldx #0
    uint8_t x = 0;
    do {
        for (int page = 0; page < 20; page++) M((uint16_t)(0xA000 + 256 * page + x)) = M((uint16_t)(ib + 256 * page + x));
        x--;
        Cycles(182 + (x ? bneLoop : 2));                              // 20 x (lda sta), dex, bne
    } while (x);
    Cycles(6);
}

// The bottom of the arrow block, made into 6 characters of the ALT charset (";<=>?@")
void Port::PatchArrowCharacters() {
    const uint16_t ib = A("_ImageBuffer"), chars = A("_gArrowCharacters");
    int c = 6 + 4;                                                    // jsr, ldx ldy
    const int bneLoop = Taken(A("PatchArrowCharacters") + 60);
    for (int x = 0; x < 6; x++) {
        for (int line = 0; line < 8; line++) {
            M((uint16_t)(chars + x * 8 + line)) = M((uint16_t)(ib + 40 * (128 + line) + 17 + x));
            c += 9 + PageCross((uint16_t)(ib + 40 * (128 + line) + 17), x);     // lda abs,x  sta abs,y
        }
        c += 8 + 4 + (x < 5 ? bneLoop : 2);                           // tya clc adc tay, inx cpx, bne
    }
    Cycles(c + 6);
}

// game_utils.s: the arrow block and the arrows of the directions the scene has
void Port::DrawArrows() {
    uint8_t &flags = V("_gFlagDirections");
    flags = (uint8_t)((flags << 2) | 3);      // the two background blocks are always drawn
    const uint16_t table = A("_BlitDataTable");
    int c = 6 + 16;                                                   // jsr, the mask, ldx #0
    const int beqEnd = Taken(A("loop_draw_arrow") + 3), bccSkipDraw = Taken(A("loop_draw_arrow") + 11);
    for (uint8_t x = 0;; x = (uint8_t)(x + 7)) {
        const uint8_t op = M((uint16_t)(table + x));
        c += 4 + PageCross(table, x);
        if (!op) { c += beqEnd; break; }
        c += 2 + 4 + 6;                                               // beq, sta BlitOperation, lsr
        const bool draw = flags & 1;
        flags >>= 1;
        if (draw) {
            // bcc, the six fields (width and height stored with absolute addressing: 4 each), txa pha
            c += 2 + 44 + 5;
            for (int i = 1; i <= 6; i++) c += PageCross((uint16_t)(table + i), x);
            Cycles(c);
            c = 6;                                                    // pla tax, after the blit
            V("width") = M((uint16_t)(table + x + 5));
            V("height") = M((uint16_t)(table + x + 6));
            BlitBloc(MW((uint16_t)(table + x + 1)), MW((uint16_t)(table + x + 3)), op);
        } else {
            c += bccSkipDraw;                                         // bcc skip_draw
        }
        c += 11;                                                      // txa clc adc tax, jmp
    }
    Cycles(c);
    PatchArrowCharacters();
    flags = 0;
    Cycles(2 + 4 + 6);
}

// $31 = AND (zp),y   $11 = ORA (zp),y
void Port::BlitBloc(uint16_t source, uint16_t target, uint8_t op) {
    uint8_t &height = V("height");
    const uint8_t width = V("width");
    int c = 6;                                                        // jsr
    // bne loop_x: in EN at $7BFE, back into its own page as Oricutron counts it (the opcode's page); bne loop_y
    // crosses a page in EN
    const int bneLoopX = Taken(A("BlitOperation") + 8), bneLoopY = Taken(A("BlitOperation") + 40);
    do {
        c += 6;                                                       // ldy #0, ldx width
        for (uint8_t y = 0; y < width; y++) {
            uint8_t &t = M((uint16_t)(target + y));
            const uint8_t s = M((uint16_t)(source + y));
            t = (uint8_t)((op == 0x31 ? (t & s) : (t | s)) | 64);
            // lda (tmp1),y ora (tmp0),y ora #64 sta (tmp1),y iny dex bne
            c += 22 + bneLoopX + PageCross(target, y) + PageCross(source, y);
        }
        c += -(bneLoopX - 2) + 44;                                    // the last bne falls through; the pointers, dec
        source = (uint16_t)(source + width);
        target += 40;
        c += height != 1 ? bneLoopY : 2;                              // bne loop_y
    } while (--height);
    Cycles(c + 6);
}

// ==== tables ============================================================================================================

// GetFancyFontColumnMerged; adds its 6502 time (jsr, 14 reads, and, rts) to *cycles
static uint8_t ColumnMerged(Port &p, uint16_t font, uint8_t y, int *cycles) {
    uint8_t a = 0;
    *cycles += 6 + 58 + 6;
    for (int line = 0; line < 14; line++) {
        a |= p.M((uint16_t)(font + 190 * line + y));
        *cycles += PageCross((uint16_t)(font + 190 * line), y);
    }
    return a & 63;
}

// The width of each of the 95 characters: where the rightmost pixel of its one or two bytes is; the space is 4
void Port::ComputeFancyFontWidth() {
    const uint16_t font = A("_gFont12x14"), widths = A("_gFont12x14Width");
    int c = 6 + 2;                                                    // jsr, ldx #0
    for (uint8_t x = 0; x < 95; x++) {
        uint8_t y = (uint8_t)(x * 2 + 1);
        c += 8;                                                       // txa asl tay iny
        uint8_t a = ColumnMerged(*this, font, y, &c);
        uint8_t w;
        if (a) { w = 12; c += 2 + 2 + 3; }                            // beq, ldy #12, bne
        else {
            y--;
            c += 3 + 2;                                               // beq taken, dey
            a = ColumnMerged(*this, font, y, &c);
            w = a ? 6 : 0;
            c += a ? 2 + 2 : 3 + 2;                                   // beq, ldy
        }
        if (a) {
            for (;;) {
                const bool carry = a & 1;
                a >>= 1;
                if (carry) { c += 2 + 3; break; }                     // lsr, bcs taken
                c += 2 + 2 + 2 + 3;                                   // lsr bcs dey jmp
                w--;
            }
        }
        M((uint16_t)(widths + x)) = w;
        c += 2 + 5 + 2 + 2 + (x < 94 ? 3 : 2);                        // tya sta inx cpx bne
    }
    M(widths) = 4;      // 6 is too spaced out
    Cycles(c + 2 + 4 + 6);
}

// The 64 patterns of 6 pixels shifted by 0 to 5 pixels, as pairs of bytes
void Port::GenerateShiftBuffer() {
    uint16_t dst = A("_gShiftBuffer");
    int c = 6 + 14 + 64 * 27 - 1 + 2;                                 // jsr, pointers, the fill loop, ldx #5
    for (int x = 0, y = 0; x < 64; x++) {
        M((uint16_t)(dst + y++)) = (uint8_t)x;
        M((uint16_t)(dst + y++)) = 0;
    }
    const int bneLoopScrollOuter = Taken(A("loop_scroll_inner") + 21);   // crosses a page in EN
    for (int pass = 5; pass; pass--) {
        const uint16_t src = dst;
        dst = (uint16_t)(dst + 64 * 2);
        c += 26 + 64 * 41 - 1 + 2 + (pass > 1 ? bneLoopScrollOuter : 2);   // pointers, the inner loop, dex bne
        for (int y = 0; y < 64 * 2; y += 2) {
            const uint8_t a = M((uint16_t)(src + y));
            M((uint16_t)(dst + y)) = a >> 1;
            M((uint16_t)(dst + y + 1)) = (uint8_t)((((a & 1) << 6) | M((uint16_t)(src + y + 1))) >> 1);
            c += PageCross(src, y) + PageCross(src, y + 1);           // lda (tmp0),y / ora (tmp0),y
        }
    }
    Cycles(c + 6);
}

// y*40 for the 128 scanlines, and x/6, x%6 for 0-255
void Port::GenerateMul40Table() {
    const uint16_t lo = A("_gTableMulBy40Low"), hi = A("_gTableMulBy40High");
    M(lo) = 0;
    M(hi) = 0;
    int c = 6 + 10;                                                   // jsr, ldx stx stx
    const int bneLoop = Taken(A("_GenerateMul40Table") + 28);
    for (int x = 0; x < 127; x++) {
        const unsigned v = (unsigned)M((uint16_t)(lo + x)) + 40;
        M((uint16_t)(lo + x + 1)) = (uint8_t)v;
        M((uint16_t)(hi + x + 1)) = (uint8_t)(M((uint16_t)(hi + x)) + (v > 0xFF ? 1 : 0));
        c += 28 + bneLoop + PageCross(lo, x) + PageCross(hi, x);
    }
    c += -(bneLoop - 2) + 8;                                          // the last bne; ldx stx stx
    const uint16_t div6 = A("_gTableDivBy6"), mod6 = A("_gTableModulo6");
    for (int x = 0; x < 256; x++) {
        M((uint16_t)(div6 + x)) = (uint8_t)(x / 6);
        M((uint16_t)(mod6 + x)) = (uint8_t)(x % 6);
        c += x % 6 == 5 ? 40 : 34;                                    // the modulo wraps: ldy #0, inc tmp0+1
    }
    Cycles(c - 1 + 6);
}

}

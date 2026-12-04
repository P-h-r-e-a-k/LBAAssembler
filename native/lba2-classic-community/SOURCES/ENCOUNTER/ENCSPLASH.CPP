// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The splash: splash_main.c, splash_utils.s and distorter.s (costable.s's table is his bytes in memory), routine by
// routine (registers itself as MODULE_SPLASH). The Severn Software and Defence Force logos rise out of the river with
// their rippling reflection while the settings menu (keyboard, audio, joystick) runs underneath, then the loading
// message, the save, and on to the intro.
//
// 6502 time. The logo animation has no frame wait at all: it runs as fast as his 6502 code goes, so every routine
// here charges Port::Cycles() with the cycles of his code, path by path, instruction by instruction where the screen
// changes (a store is made before the cycles of the instruction that makes it are charged: an interrupt can only come
// between instructions, and the store is then already on screen). His C was compiled by lcc65 into SplashProgram.o:
// the counts of its compiled code come from that binary; every count was checked against a cycle-exact run of his own
// program (TESTING: E:\dump\TEMP\dec04\enc\intro\ref6502.py) event by event.
//
// Also here, shared with the intro (ENCINTRO.CPP): the kernel's and the OSDK library's routines with their 6502 time
// (namespace SplashIntro): Port's own kernel routines charge none (see the report).
#include "ENCPORT.H"
#include <cstdio>
#include <functional>

namespace Encounter {

// ==== the save file on the LBRA host =================================================================================
// LOADER_HIGH_SCORES is the 512-byte save file ("SAVESTRT", the version, the high scores, the achievements, the
// Monkey King scores, the settings, the launch count, "SAVE-END"). His loader reads and writes its two sectors of the
// floppy; natively the disk files are read-only, so the host keeps the player's copy:
//   SplashIntroReadSaveFile(data, size)   fill data with the player's copy and return true; false = the disk's own
//   SplashIntroWriteSaveFile(data, size)  keep data (what his SaveFileAt writes to the floppy)
std::function<bool(uint8_t *data, int size)> SplashIntroReadSaveFile;
std::function<void(const uint8_t *data, int size)> SplashIntroWriteSaveFile;

namespace SplashIntro {

enum { SAVE_FILE_SIZE = 512 };

// Test hook: "E label" when one of his routines is entered, "X label" when it returns, "P label" when a loop of his
// passes that label, at the cycle his code does
void Trace(Port &p, const char *event) { if (p.onTrace) p.onTrace(event); }

// ==== kernel_main.s ===================================================================================================

// _WaitIRQ: natively the host's frame. Port::WaitIRQ counts its 6502 time itself, the jsr that calls it included
// (its callers here leave that jsr out)
void WaitIRQ(Port &p) { p.WaitIRQ(); }

// _WaitFramesAsm: param0 frames (16-bit), counted down around WaitIRQ
void WaitFrames(Port &p, uint16_t frames) {
    Trace(p, "E _WaitFramesAsm");
    p.SetVW("_param0", frames);
    uint8_t &lo = p.V("_param0", 0), &hi = p.V("_param0", 1);
    if (!lo) {
        p.Cycles(3 + 2 + 3 + 2);
        if (!hi) { p.Cycles(6); Trace(p, "X _WaitFramesAsm"); return; }
        p.Cycles(1);
    } else {
        p.Cycles(3 + 3);
    }
    for (;;) {
        WaitIRQ(p);
        lo--;
        p.Cycles(5);
        if (lo) { p.Cycles(3); continue; }
        p.Cycles(2);
        hi--;
        p.Cycles(5);
        if (!(hi & 0x80)) { p.Cycles(3); continue; }
        p.Cycles(2 + 6);
        break;
    }
    Trace(p, "X _WaitFramesAsm");
}

// _System_InstallIRQ_SimpleVbl: the VIA timer and the vector (natively the host's), the counters, the callback
void System_InstallIRQ_SimpleVbl(Port &p) {
    p.System_InstallIRQ_SimpleVbl();
    p.Cycles(88);
}

// _System_RestoreIRQ_SimpleVbl: gives the interrupt back to the system (natively nothing; see the report)
void System_RestoreIRQ_SimpleVbl(Port &p) {
    p.System_RestoreIRQ_SimpleVbl();
    p.Cycles(34);
}

// ==== the OSDK library (lib/memset.s, lib/memcpy.s) ===================================================================

// memset(dest, value, count): the count's low byte negated into X, the pages in Y; the store loop's address is
// patched so that each page ends on X=0; the bytes go in ascending order. From the entry to the RTS; never called
// with 0 here (his memset would then return through a byte it pushed).
void Memset(Port &p, uint16_t a, uint8_t v, uint16_t n) {
    Trace(p, "E _memset");
    const uint8_t neg = (uint8_t)(0 - (n & 0xFF));
    const int pages = ((n >> 8) + ((n & 0xFF) ? 1 : 0)) & 0xFF;    // his Y: a count of $FFxx gives 0 pages
    p.Cycles(94);                                            // the parameters, the counts, the patched loop
    uint16_t base = (uint16_t)(a - neg);
    int x = neg;
    for (int page = 0; page < pages; page++) {
        for (; x < 256; x++) {
            p.M((uint16_t)(base + x)) = v;
            p.Cycles(5 + 2 + (x == 255 ? 2 : 3));            // sta abs,x / inx / bne
        }
        x = 0;
        base = (uint16_t)(base + 256);
        p.Cycles(6 + 2 + (page + 1 < pages ? 3 : 2));        // inc (the loop's page) / dey / bne
    }
    p.Cycles(2 + 2 + 6);                                     // ldx / lda (the destination returned) / rts
    Trace(p, "X _memset");
}

// memcpy(dest, source, count): the same loop with lda abs,x (one more cycle when the index crosses a page)
void Memcpy(Port &p, uint16_t d, uint16_t s, uint16_t n) {
    Trace(p, "E _memcpy");
    const uint8_t neg = (uint8_t)(0 - (n & 0xFF));
    const int pages = ((n >> 8) + ((n & 0xFF) ? 1 : 0)) & 0xFF;    // his Y: a count of $FFxx gives 0 pages
    if (!pages) { p.Cycles(90); Trace(p, "X _memcpy"); return; }
    p.Cycles(125);                                           // get_2ptr, the counts, the two patched pointers
    uint16_t sb = (uint16_t)(s - neg), db = (uint16_t)(d - neg);
    int x = neg;
    for (int page = 0; page < pages; page++) {
        for (; x < 256; x++) {
            p.Cycles(4 + PageCross(sb, x));                  // lda abs,x
            p.M((uint16_t)(db + x)) = p.M((uint16_t)(sb + x));
            p.Cycles(5 + 2 + (x == 255 ? 2 : 3));            // sta abs,x / inx / bne
        }
        x = 0;
        sb = (uint16_t)(sb + 256);
        db = (uint16_t)(db + 256);
        p.Cycles(6 + 6 + 2 + (page + 1 < pages ? 3 : 2));    // inc / inc / dey / bne
    }
    p.Cycles(6);
    Trace(p, "X _memcpy");
}

// ==== display_basic.s =================================================================================================

// _FillPaperInk: paper and ink attributes at the start of <lines> lines from addr (the last line's bne falls through)
static void FillPaperInk(Port &p, uint16_t addr, int lines, uint8_t paper, uint8_t ink) {
    for (int i = 0; i < lines; i++, addr = (uint16_t)(addr + 40)) {
        p.Cycles(2 + 3);
        p.M(addr) = paper;
        p.Cycles(6 + 2 + 3);
        p.M((uint16_t)(addr + 1)) = ink;
        p.Cycles(6 + 6 + 24 + 2 + (i + 1 < lines ? 3 : 2));  // sta / jsr _Add40ToTmp0 / dex / bne
    }
}

// _HiresAsm: switch to HIRES with this paper and ink (the character set saved first when coming from TEXT)
void Hires(Port &p, uint8_t paper, uint8_t ink) {
    Trace(p, "E _HiresAsm");
    p.SetVW("_param0", (uint16_t)(paper | (ink << 8)));
    if (!p.V("_gIsHires")) {
        p.Cycles(173);                                       // lda / bne / the inline parameters of MEMCPY
        Memcpy(p, 0x9900, 0xB500, 8 * 96);
        p.Cycles(2);
        p.V("_gIsHires") = 1;
        p.Cycles(4 + 184);
    } else {
        p.Cycles(191);
    }
    Memset(p, 0xBB80, paper, 0xBFE0 - 0xBB80);               // first the TEXT area in the paper colour
    p.Cycles(184);
    Memset(p, 0xA000, paper, 0xBFE0 - 0xA000);               // then the rest of the screen (the character sets too)
    p.Cycles(2);
    p.M(0xBFDF) = ATTRIBUTE_HIRES;
    p.Cycles(4);
    WaitIRQ(p);
    WaitIRQ(p);
    p.Cycles(2 + 3 + 2 + 3 + 2 + 6);                         // tmp0 = $a000, ldx #200, jsr _FillPaperInk
    FillPaperInk(p, 0xA000, 200, paper, ink);                // paper and ink on the 200 HIRES lines
    p.Cycles(6 + 2 + 3 + 2 + 3 + 2);                         // rts, tmp0 = the TEXT line 25, ldx #3
    FillPaperInk(p, 0xBB80 + 40 * 25, 3, paper, ink);        // and on the last three TEXT lines
    p.Cycles(6);
    Trace(p, "X _HiresAsm");
}

// _TextAsm: switch to TEXT with this paper and ink: every line cleared, its ink attribute in column 1
void Text(Port &p, uint8_t paper, uint8_t ink) {
    Trace(p, "E _TextAsm");
    p.SetVW("_param0", (uint16_t)(paper | (ink << 8)));
    if (p.V("_gIsHires")) {
        p.Cycles(190);
        Memset(p, 0xA000, paper, 0xBFE0 - 0xA000);
        p.Cycles(2);
        p.M(0xBFDF) = ATTRIBUTE_TEXT;
        p.Cycles(4);
        WaitIRQ(p);
        WaitIRQ(p);
        p.Cycles(167);
        Memcpy(p, 0xB500, 0x9900, 8 * 96);                   // the character set back
        p.Cycles(2);
        p.V("_gIsHires") = 0;
        p.Cycles(4 + 3);
    } else {
        p.Cycles(192);
        Memset(p, 0xBB80, paper, 0xBFE0 - 0xBB80);
    }
    p.Cycles(2 + 3 + 2 + 3 + 2);                             // tmp0 = $bb80, ldx #0
    uint16_t at = 0xBB80;
    for (int line = 0; line < 28; line++, at = (uint16_t)(at + 40)) {
        p.Cycles(2 + 2);                                     // lda #32 / ldy #39
        for (int y = 39; y != 1; y--) {
            p.M((uint16_t)(at + y)) = 32;
            p.Cycles(6 + 2 + 2 + (y != 2 ? 3 : 2));          // sta (tmp0),y / dey / cpy #1 / bne
        }
        p.Cycles(3);
        p.M((uint16_t)(at + 1)) = ink;
        p.Cycles(6 + 6 + 24 + 2 + 2 + (line < 27 ? 3 : 2));  // sta / jsr _Add40ToTmp0 / inx / cpx / bne
    }
    p.Cycles(6);
    Trace(p, "X _TextAsm");
}

// ---- the text printer (_PrintStringInternal and its helpers) with its 6502 time -----------------------------------

// _IncrementParam0 called with jsr: its cost (inc, bne, inc on a carry, rts, and the jsr)
static int IncrementParam0(Port &p) {
    const uint16_t v = (uint16_t)(p.VW("_param0") + 1);
    p.SetVW("_param0", v);
    return (v & 0xFF) ? 6 + 5 + 3 + 6 : 6 + 5 + 2 + 5 + 6;
}

// _Add40ToPrintAddress: the next line; its cost with the jsr. (Port::Add40ToPrintAddress counts its time as it goes:
// here the time is counted where his code spends it.)
static int Add40ToPrintAddress(Port &p) {
    p.SetVW("_gPrintAddress", (uint16_t)(p.VW("_gPrintAddress") + 40));
    return 6 + 24;
}

// _PrintSpacesIfAny (from the entry to the RTS): the pending spaces, unless the line was just wrapped
static void PrintSpacesIfAny(Port &p) {
    uint8_t &spaces = p.V("_spaceCounter");
    p.Cycles(4);
    if (!spaces) { p.Cycles(3 + 6); return; }
    p.Cycles(2 + 4);
    if (p.V("_wasTruncated")) {
        p.Cycles(3 + 2);
        spaces = 0;
        p.Cycles(4 + 6);
        return;
    }
    p.Cycles(2 + 2 + 3);
    const uint16_t at = p.VW("_gPrintAddress");
    uint8_t &pos = p.V("_gPrintPos");
    uint8_t y = pos;
    for (uint8_t x = spaces; x; x--) {
        p.M((uint16_t)(at + y)) = ' ';
        y++;
        p.Cycles(6 + 2 + 2 + (x > 1 ? 3 : 2));
    }
    pos = y;
    p.Cycles(3 + 2);
    spaces = 0;
    p.Cycles(4 + 6);
}

// _MovePointerToAfterPrefixIfFound (from the entry to the RTS)
static void MovePointerToAfterPrefixIfFound(Port &p) {
    const uint16_t ptr = p.VW("_param0");
    uint8_t y = 0;
    p.Cycles(2);
    for (;;) {
        const uint8_t c = p.M((uint16_t)(ptr + y));
        p.Cycles(5 + PageCross(ptr, y) + 2);
        if (!c) { p.Cycles(1 + 6); return; }
        p.Cycles(2 + 2);
        if (c == '$') { p.Cycles(1); break; }
        y++;
        p.Cycles(2);
        if (!y) { p.Cycles(2); break; }                      // bne loop falls through after 256 characters
        p.Cycles(3);
    }
    p.SetVW("_param0", (uint16_t)(ptr + y));
    p.Cycles(2 + 2 + 3 + 3 + 3 + 2 + 3 + 6);
}

// _PrintStringInternal: the string at _param0 at _gPrintAddress + _gPrintPos, word-wrapped at _gPrintWidth; "_"
// toggles the highlight, "$" is a prefix marker, TEXT_CRLF goes to the next line. The same text printer as
// Port::PrintStringInternal, with its 6502 time and its stores made at their cycle.
void PrintStringInternal(Port &p) {
    Trace(p, "E _PrintStringInternal");
    p.Cycles(4);
    if (p.V("_gPrintRemovePrefix")) {
        p.Cycles(2 + 6);
        MovePointerToAfterPrefixIfFound(p);
    } else {
        p.Cycles(3);
    }
    uint8_t &isHighlighted = p.V("_isHighlighted"), &spaceCounter = p.V("_spaceCounter"), &wasTruncated = p.V("_wasTruncated");
    uint8_t &lineTruncated = p.V("_gPrintLineTruncated"), &lastCharacter = p.V("_lastCharacter"), &lengthFixing = p.V("_lengthFixing");
    uint8_t &printPos = p.V("_gPrintPos");
    // _gPrintTerminator and _gPrintWidth are immediates of his code (self-modified); they live in memory here too
    uint8_t &terminator = p.V("_gPrintTerminator");
    uint8_t &quitIfSpace = p.V("_gPrintQuitIfSpace");
    p.Cycles(2);
    isHighlighted = 0; spaceCounter = 0; wasTruncated = 0; lineTruncated = 0; lastCharacter = 0;
    p.Cycles(4 + 4 + 4 + 3 + 4 + 3);
    p.V("_gPrintPosStart") = printPos;
    p.Cycles(3);

    auto abort = [&]() {                                     // lda #0 / sta / sta / rts
        p.Cycles(2);
        terminator = 0;
        quitIfSpace = 0;
        p.Cycles(4 + 4 + 6);
        Trace(p, "X _PrintStringInternal");
    };
    for (;;) {
        p.Cycles(2);
        lengthFixing = 0;
        p.Cycles(4);
        uint8_t y = 0;
        const uint16_t ptr = p.VW("_param0");
        uint8_t a = p.M(ptr);
        p.Cycles(5 + 2);                                     // lda (_param0),y / cmp #" "
        bool normal = false, space = false;
        if (a == ' ') {
            p.Cycles(4);                                     // beq taken, across a page
            space = true;
        } else {
            p.Cycles(2 + 2);
            if (a == TEXT_CRLF) {
                p.Cycles(3 + 2);
                wasTruncated = 0;
                p.Cycles(4);
                printPos = 0;
                p.Cycles(3);
                p.Cycles(Add40ToPrintAddress(p));
                p.Cycles(IncrementParam0(p) + 3);
                continue;
            }
            p.Cycles(2 + 2);
            if (a == '_') {
                p.Cycles(3);
                lengthFixing++;                              // the word starts with "_"
                p.Cycles(6);
                normal = true;
            } else {
                p.Cycles(2 + 2);
                if (a == '$') {
                    p.Cycles(3 + 2 + 4);
                    if (!p.V("_gPrintRemovePrefix")) {
                        // printed as a space, except after an apostrophe
                        p.Cycles(3 + 4 + 2);
                        if (lastCharacter == '\'') {
                            p.Cycles(3);
                            p.Cycles(IncrementParam0(p) + 3);
                            continue;
                        }
                        p.Cycles(2);
                        space = true;
                    } else {
                        p.Cycles(2 + 3);
                        printPos = p.V("_gPrintPosStart");   // reset the starting position
                        p.Cycles(3);
                        p.Cycles(IncrementParam0(p) + 3);
                        continue;
                    }
                } else {
                    p.Cycles(2 + 2);
                    if (a != terminator) {
                        p.Cycles(3);
                        normal = true;
                    } else {
                        p.Cycles(2 + 6);
                        PrintSpacesIfAny(p);
                        abort();
                        return;
                    }
                }
            }
        }
        if (space) {
            spaceCounter++;
            p.Cycles(6 + 4);
            if (quitIfSpace) { p.Cycles(3); abort(); return; }
            p.Cycles(2);
            p.Cycles(IncrementParam0(p) + 3);
            continue;
        }
        (void)normal;
        // Find the length of the next word
        y++;
        p.Cycles(2);
        for (;;) {
            a = p.M((uint16_t)(ptr + y));
            p.Cycles(5 + PageCross(ptr, y) + 4);
            if (a == terminator) { p.Cycles(3); break; }
            p.Cycles(2 + 2);
            if (a == ' ') { p.Cycles(3); break; }
            p.Cycles(2 + 2);
            if (a == '$') { p.Cycles(3); break; }
            p.Cycles(2 + 2);
            if (a == TEXT_CRLF) { p.Cycles(3); break; }
            p.Cycles(2 + 2);
            if (a == '_') {
                p.Cycles(2);
                lengthFixing++;
                p.Cycles(6);
            } else {
                p.Cycles(3);
            }
            y++;
            p.Cycles(2);
            if (!y) { p.Cycles(2); break; }
            p.Cycles(3);
        }
        // Does it fit?
        const uint8_t x = y;
        uint8_t sum = (uint8_t)(y - lengthFixing);            // sec / sbc: no borrow out of the word length
        unsigned t = (unsigned)sum + printPos;                // clc / adc
        sum = (uint8_t)t;
        t = (unsigned)sum + spaceCounter + (t > 0xFF ? 1 : 0); // adc with the carry of the first add
        sum = (uint8_t)t;
        const uint8_t diff = (uint8_t)(sum - p.V("_gPrintWidth"));
        p.Cycles(2 + 2 + 2 + 4 + 2 + 3 + 4 + 2);
        if (diff & 0x80) {
            p.Cycles(3);
        } else if (diff == 0) {
            p.Cycles(2 + 3);
        } else {
            // Does not fit
            p.Cycles(2 + 2 + 2);
            wasTruncated = 1;
            p.Cycles(4);
            lineTruncated = 1;
            p.Cycles(3 + 2);
            printPos = 0;
            p.Cycles(3);
            p.Cycles(Add40ToPrintAddress(p));
        }
        p.Cycles(3 + 6);                                     // stx tmp0 / jsr _PrintSpacesIfAny
        PrintSpacesIfAny(p);
        p.Cycles(3);
        // Print the actual word
        for (uint8_t n = x; n; n--) {
            const uint16_t q = p.VW("_param0");
            uint8_t c = p.M(q);
            p.Cycles(2 + 5 + IncrementParam0(p) + 2);
            if (c == '_') {
                p.Cycles(2 + 4);
                if (p.V("_gShowHighlights")) {
                    p.Cycles(2 + 4 + 2);
                    isHighlighted ^= 128;
                    p.Cycles(4);
                } else {
                    p.Cycles(3);
                }
                p.Cycles(3);
            } else {
                p.Cycles(3 + 4 + 3);
                c |= isHighlighted;
                p.M((uint16_t)(p.VW("_gPrintAddress") + printPos)) = c;
                p.Cycles(6);
                lastCharacter = c;
                p.Cycles(4);
                printPos++;
                p.Cycles(5);
            }
            p.Cycles(2 + (n > 1 ? 3 : 2));                   // dex / bne
        }
        p.Cycles(2);
        isHighlighted = 0;
        wasTruncated = 0;
        p.Cycles(4 + 4 + 3);
    }
}

// PrintStringAt (common.h): param0 = message, gPrintAddress = address, gPrintPos = 0, jsr _PrintStringInternal (the
// caller's compiled code is charged by the caller)
void PrintStringAt(Port &p, uint16_t message, uint16_t address) {
    p.SetVW("_param0", message);
    p.SetVW("_gPrintAddress", address);
    p.V("_gPrintPos") = 0;
    PrintStringInternal(p);
}

// ==== keyboard.s ======================================================================================================

// _ReadKeyNoBounce: the newest key of the buffer, 0 if none or if it is the key read last time (from the entry to the
// RTS). His _ReadKey takes the key out of the buffer with the interrupts off (php / sei ... plp): a frame that falls in
// there comes after it. (Port::ReadKeyNoBounce counts its time before taking the key out, so a frame there could add
// a key in between: the same three lines here, in his order.)
uint8_t ReadKeyNoBounce(Port &p) {
    Trace(p, "E _ReadKeyNoBounce");
    p.Cycles(6 + 3);                                         // jsr _ReadKey / php
    uint8_t &count = p.V("gInternalKeyPressedCount");
    uint8_t x = 0;
    int c = 2 + 4;                                           // sei / ldx gInternalKeyPressedCount
    if (count) {
        x = p.V("gInternalKeyPressedCount", count);          // lda gInternalKeyPressedCount,x: the buffer follows it
        c += 2 + 4 + PageCross(p.A("gInternalKeyPressedCount"), count) + 6 + 2 + 2 + 4 + 6;   // ... dec tax lda plp rts
        count--;
    } else {
        c += 3 + 2 + 2 + 4 + 6;                              // beq no_key: lda #0 / tax / plp / rts
    }
    uint8_t &old = p.V("oldKey");
    c += 4;                                                  // cpx oldKey
    if (x == old) {
        x = 0;
        c += 3 + 2 + 6;                                      // beq retz: ldx #0 / rts
    } else {
        old = x;
        c += 2 + 4 + 2 + (x == 0 ? 3 + 2 + 6 : 2 + 6);       // stx oldKey / cpx #0 / beq
    }
    p.Cycles(c);
    Trace(p, "X _ReadKeyNoBounce");
    return x;
}

// ==== lib/joystick.s ==================================================================================================

// joystick_type_select: the joystick reader his keyboard interrupt calls is patched to the chosen interface (natively
// the keyboard scan reads no joystick; the patched pointer is kept as his code leaves it)
void joystick_type_select(Port &p) {
    Trace(p, "E _joystick_type_select");
    const uint8_t y = p.V("_OsdkJoystickType");
    p.Cycles(4 + 2);
    if (y >= 6) { p.Cycles(3 + 6); Trace(p, "X _joystick_type_select"); return; }
    p.Cycles(2 + 3 + 2 + 4);
    p.V("patch_joystick", 1) = p.V("keyboard_list_low", y);
    p.Cycles(4 + 4);
    p.V("patch_joystick", 2) = p.V("keyboard_list_high", y);
    p.Cycles(4 + 4 + 6);
    Trace(p, "X _joystick_type_select");
}

// ==== audio.s / akyplayer.s: the calls his modules make (the sound itself is ENCAUDIO's) =============================

// PlayMusic(mixer, music) (common.h): param0 and MusicMixerMask set by the caller's code, then _StartMusic, which
// arms the player (Port::StartMusic) only when the music is enabled. Its time, from the entry to the RTS: the header
// scan skips one PSG (four bytes) for every three channels of the song.
void StartMusic(Port &p, uint8_t mixerMask, uint16_t music) {
    Trace(p, "E _StartMusic");
    const bool enabled = p.V("_gMusicEnabled") != 0;
    int c = 4 + 2;                                           // lda _gMusicEnabled / beq
    if (enabled) {
        c += 50 + PageCross(music, 1);                       // ... lda (ptr_music),y: the channel count
        uint8_t acca = p.M((uint16_t)(music + 1));
        for (;;) {                                           // scan_header_loop
            c += 27;
            const bool carry = acca >= 3;
            const uint8_t a = (uint8_t)(acca - 3);
            if (!a) { c += 1; break; }                       // beq end_header_loop
            acca = a;
            c += 5;                                          // sta ACCA / bcs
            if (!carry) break;
            c += 1;
        }
        c += 34 + 18;                                        // end_header_loop ... rts
    } else {
        c += 1 + 6;
    }
    p.StartMusic(mixerMask, music);
    p.Cycles(c);
    Trace(p, "X _StartMusic");
}

// _PsgStopSound: the three volumes to 0, an update of the chip asked for (Port::PsgStopSound)
void PsgStopSound(Port &p) {
    Trace(p, "E _PsgStopSound");
    p.PsgStopSound();
    p.Cycles(2 + 3 + 3 + 3 + 2 + 4 + 6);
    Trace(p, "X _PsgStopSound");
}

// _EndMusic (= _ByteStreamCommand_STOP_MUSIC): the music's channels released, the player stopped, then a jmp to
// _PsgStopSound (all of it Port::StopMusic)
void EndMusic(Port &p) {
    Trace(p, "E _EndMusic");
    p.StopMusic();
    p.Cycles(2 + 4 + 4 + 2 + 4 + 3);
    Trace(p, "E _PsgStopSound");
    p.Cycles(2 + 3 + 3 + 3 + 2 + 4 + 6);
    Trace(p, "X _PsgStopSound");
    Trace(p, "X _EndMusic");
}

// _PsgStopSoundAndForceUpdate: the music lets go of its channels, _PsgStopSound, then it falls into SoundUpdate50hz,
// which writes the registers into the AY at once ("the default StopSound only works if the IRQ is running"). The
// update's time is the audio port's count of it (psgCycle).
void PsgStopSoundAndForceUpdate(Port &p) {
    Trace(p, "E _PsgStopSoundAndForceUpdate");
    const int before = p.psgCycle;
    p.PsgStopSoundAndForceUpdate();
    const int update = p.psgCycle - before - (2 + 4 + 6);
    p.Cycles(2 + 4 + 6);
    Trace(p, "E _PsgStopSound");
    p.Cycles(2 + 3 + 3 + 3 + 2 + 4 + 6);
    Trace(p, "X _PsgStopSound");
    p.Cycles(update);
    Trace(p, "X _PsgStopSoundAndForceUpdate");
}

// ==== the loader (loader_api.h) =======================================================================================

// LoadFileAt: natively Port::LoadFileAt (the drive's time through Port::loadFrames); the save file comes from the host
void LoadFileAt(Port &p, int fileIndex, uint16_t addr) {
    p.LoadFileAt(fileIndex, addr);
    if (fileIndex == p.Def("LOADER_HIGH_SCORES") && SplashIntroReadSaveFile) {
        uint8_t data[SAVE_FILE_SIZE];
        if (SplashIntroReadSaveFile(data, SAVE_FILE_SIZE))
            for (int i = 0; i < SAVE_FILE_SIZE; i++) p.M((uint16_t)(addr + i)) = data[i];
    }
}

// SaveFileAt: his loader writes the file's sectors back to the floppy; natively the host keeps it. (Both his calls come
// after System_RestoreIRQ_SimpleVbl: no frame counts while the drive writes.)
void SaveFileAt(Port &p, int fileIndex, uint16_t addr) {
    p.V("_LoaderEntryIndex") = (uint8_t)fileIndex;
    p.SetVW("_LoaderAddressLow", addr);
    char event[32];
    snprintf(event, sizeof event, "L save%d", fileIndex);
    Trace(p, event);
    if (fileIndex == p.Def("LOADER_HIGH_SCORES") && SplashIntroWriteSaveFile) {
        uint8_t data[SAVE_FILE_SIZE];
        for (int i = 0; i < SAVE_FILE_SIZE; i++) data[i] = p.M((uint16_t)(addr + i));
        SplashIntroWriteSaveFile(data, SAVE_FILE_SIZE);
    }
}

// lib/header.s osdk_start (the module's entry; the splash's and the intro's headers clear no .bss): the module id,
// the C stack pointer, the hardware stack pointer saved for _exit (never called), then a jmp to main()
void OsdkStart(Port &p, int module, uint16_t stack) {
    p.V("_osdk_dbg_module") = (uint8_t)module;
    p.SetVW("sp", stack);
    p.V("exitldx", 1) = 0xFD;                                 // the stack pointer the loader enters the modules with
    p.Cycles(2 + 4 + 2 + 2 + 3 + 2 + 3 + 2 + 4 + 3);
}

}   // namespace SplashIntro

namespace {

using namespace SplashIntro;

// splash_main.c / splash_utils.s constants
enum { MENU_KEYBOARD_LAYOUT = 0, MENU_AUDIO_SETTINGS = 1, MENU_JOYSTICK_INTERFACE = 2 };
enum { AUDIO_SILENT = 0, AUDIO_EFFECTS = 1, AUDIO_MUSIC = 2, AUDIO_EFFECTS_AND_MUSIC = 3 };
enum { JOYSTICK_INTERFACE_NOTHING = 0, JOYSTICK_INTERFACE_TELESTRAT = 3, JOYSTICK_INTERFACE_DKTRONICS = 5 };
// score.h save_game_file: the offsets his compiler gave the struct
enum { SAVE_ACHIEVEMENTS = 469, SAVE_MONKEY_FAST = 495, SAVE_MONKEY_SLOW = 497, SAVE_JOYSTICK = 499,
       SAVE_KEYBOARD = 500, SAVE_MUSIC = 501, SAVE_SOUND = 502, SAVE_LAUNCH_COUNT = 503 };

struct Splash {
    Port &p;
    explicit Splash(Port &port) : p(port) {}
    void c(int n) { p.Cycles(n); }
    uint8_t &V(const char *label, int off = 0) { return p.V(label, off); }
    uint8_t &M(uint16_t a) { return p.M(a); }

    // splash_main.c
    void ApplySettings();
    void HandleSettingsMenu();
    int DisplayLogosWithPreshift();
    void Main();
    // splash_utils.s
    void CheckOptionMenuInput();
    // distorter.s
    void GenerateTables();
    void GenerateLogoPreshiftsAsm();
    void WriteColorAttributes();
    bool CheckMenuOrQuit();
    int SetupColorsAsm();
    int SetupColorsAnimatedAsm();
    int ShowLogoAnimation();
    int ContinueLogoAnimation();
    void YLoop();
    void Copy38Top();
    void Copy38Bottom();
    void Clear38Columns();
    // lcc65's function frame (enter / leave, from their entry to their RTS): <regs> of its 2-byte registers saved on
    // the C stack and restored (17 and 16 cycles a byte), the frame pointers. The C stack never crosses a page here.
    void Enter(int regs) { c(regs ? 15 + 17 * 2 * regs - 1 + 115 : 15 + 1 + 115); }
    void Leave(int regs) { c(regs ? 40 + 16 * 2 * regs - 1 + 57 : 40 + 1 + 57); }
    void SetupColors(uint8_t pT, uint8_t iT, uint8_t pB, uint8_t iB) {
        V("_setupColorsPaper", 0) = pT; V("_setupColorsInk", 0) = iT;
        V("_setupColorsPaper", 1) = pB; V("_setupColorsInk", 1) = iB;
    }
};

// ==== splash_main.c ===================================================================================================

// The music (the jingle) or silence, and the joystick interface, as set
void Splash::ApplySettings() {
    Trace(p, "E _ApplySettings");
    V("tmp0") = V("_gMusicEnabled");                         // his compiler's temporary
    c(4 + 3 + 2);
    if (V("_gMusicEnabled")) {
        // MusicMixerMask=1+2+4 is overwritten at once by PlayMusic's own mask (his compiler dropped it)
        V("_MusicMixerMask") = 1 + 2 + 4 + 8 + 16 + 32;
        c(2 + 3 + 2 + 3 + 2 + 4 + 6);
        StartMusic(p, 1 + 2 + 4 + 8 + 16 + 32, p.A("_JingleMusic"));
        c(3);
    } else {
        c(1 + 2);
        V("_MusicMixerMask") = 0;
        c(4 + 2 + 6);
        PsgStopSound(p);
    }
    c(4);
    V("_OsdkJoystickType") = V("_gJoystickType");
    c(4 + 2 + 3);
    joystick_type_select(p);                                 // jmp: its RTS returns from ApplySettings
    Trace(p, "X _ApplySettings");
}

// The settings menu on the three TEXT lines under the picture: UP/DOWN choose the line, LEFT/RIGHT the value,
// SPACE/RETURN end the splash. Called with the key just read (_gMenuKeyOption); redraws when something changed.
void Splash::HandleSettingsMenu() {
    Trace(p, "E _HandleSettingsMenu");
    c(2 + 2 + 6);
    Enter(8);
    V("_gPrintWidth") = 38;
    V("_gPrintPos") = 0;
    p.SetVW("_gPrintAddress", 0xBB80 + 40 * 25 + 1);
    c(55);
    const uint8_t key = V("_gMenuKeyOption");
    int16_t position = (int16_t)p.VW("_MenuPosition");
    auto setPosition = [&](int16_t v) { position = v; p.SetVW("_MenuPosition", (uint16_t)v); };
    auto changed = [&]() { V("_MenuShouldDraw") = 1; V("_UsedMenu") = 1; };

    // switch (gMenuKeyOption): below 6 and above 12 tested first, 6..12 through a jump table, then 32
    c(1);                                                    // bvc taken
    enum { DEFAULT, UP, DOWN, LEFTRIGHT, QUIT } target = DEFAULT;
    if (key < 6) {
        c(2 + 3);
    } else {
        c(3 + 12 + 1);
        if (key > 12) {
            c(2 + 3 + 18);
            if (key == KEY_SPACE) { c(1); target = QUIT; }
            else c(3);
        } else {
            // his compiler's jump table: tmp0 = the case's entry, whose address is patched into the operand of "jump"
            // (self-modified code). tmp0's high byte stays: see LEFT/RIGHT below.
            const uint16_t entry = (uint16_t)(p.A("Lsplash_main191") + 2 * (key - 6));
            p.SetVW("tmp0", entry);
            V("jump", 1) = M(entry);
            V("jump", 2) = M((uint16_t)(entry + 1));
            c(3 + 56 + 3);
            switch (key) {
            case KEY_UP: target = UP; break;
            case KEY_LEFT: case KEY_RIGHT: target = LEFTRIGHT; break;
            case KEY_DOWN: target = DOWN; break;
            case KEY_RETURN: target = QUIT; break;
            default: break;                                  // 10 and 11: the default
            }
        }
    }
    switch (target) {
    case QUIT:
        V("_ShouldQuit") = 1;
        c(2 + 4 + 3);
        break;
    case UP:
        c(4 + 2);
        if ((position & 0xFF) == 0) c(6); else c(1);
        setPosition((int16_t)(position - 1));
        c(20 + 1 + 2);
        if (position < 0) { c(12); setPosition(2); } else c(1);
        changed();
        c(13);
        break;
    case DOWN:
        c(6 + 2);
        if (((position + 1) & 0xFF) == 0) c(6); else c(1);
        setPosition((int16_t)(position + 1));
        c(14 + 1 + 2);
        if (position > 2) { c(10); setPosition(0); } else c(1);
        changed();
        c(13);
        break;
    case LEFTRIGHT:
        // switch (MenuPosition): his compiled code copies only MenuPosition's low byte into tmp0, then compares tmp0 as
        // a 16-bit value with 1 and 2; its high byte still holds the jump table entry's page ($16), so in his build
        // neither the audio line nor the joystick line takes LEFT/RIGHT: the menu is only redrawn (and marked used).
        V("tmp0") = (uint8_t)position;
        c(13);
        if (position == MENU_KEYBOARD_LAYOUT) {
            c(1 + 8);
            uint8_t &layout = V("_gKeyboardLayout");
            if (key == KEY_LEFT) {
                c(9);
                if (layout == KEYBOARD_QWERTY) { layout = KEYBOARD_QWERTZ; c(9); }
                else { c(1 + 22); layout--; }
            } else {
                c(1 + 11);
                if (layout == KEYBOARD_QWERTZ) { layout = KEYBOARD_QWERTY; c(9); }
                else { c(1 + 22); layout++; }
            }
        } else {
            const uint8_t stale = V("tmp0", 1);
            c(18);
            if (((V("tmp0") ^ MENU_AUDIO_SETTINGS) | stale) != 0) {
                c(1 + 18);
                if (((V("tmp0") ^ MENU_JOYSTICK_INTERFACE) | stale) == 0) {
                    c(1);
                    uint8_t &joystick = V("_gJoystickType");
                    do {
                        c(8);
                        if (key == KEY_LEFT) {
                            c(9);
                            if (joystick == JOYSTICK_INTERFACE_NOTHING) { joystick = JOYSTICK_INTERFACE_DKTRONICS; c(8 + 1 + 1); }
                            else { c(1 + 22); joystick--; }
                        } else {
                            c(1 + 1 + 11);
                            if (joystick == JOYSTICK_INTERFACE_DKTRONICS) { joystick = JOYSTICK_INTERFACE_NOTHING; c(8 + 1); }
                            else { c(1 + 19); joystick++; }
                        }
                        c(11);
                        // temporary, to avoid freezing the code when selecting the Telestrat
                        if (joystick == JOYSTICK_INTERFACE_TELESTRAT) c(1 + 1);
                    } while (joystick == JOYSTICK_INTERFACE_TELESTRAT);
                    V("_OsdkJoystickType") = joystick;
                    c(16);
                    joystick_type_select(p);
                    c(3);
                } else {
                    c(3);                                    // not one of the three lines: nothing
                }
            } else {
                c(3);                                        // MENU_AUDIO_SETTINGS
                uint8_t &selection = V("_gAudioSelection");
                c(8);
                if (key == KEY_LEFT) {
                    c(9);
                    if (selection == AUDIO_SILENT) { selection = AUDIO_EFFECTS_AND_MUSIC; c(8 + 1); }
                    else { c(1 + 22); selection--; }
                } else {
                    c(1 + 11);
                    if (selection == AUDIO_EFFECTS_AND_MUSIC) { selection = AUDIO_SILENT; c(8 + 1); }
                    else { c(1 + 19); selection++; }
                }
                c(23);
                if (selection & AUDIO_MUSIC) c(10); else c(1);
                V("_gMusicEnabled") = (selection & AUDIO_MUSIC) ? 1 : 0;
                c(36);
                if (selection & AUDIO_EFFECTS) c(10); else c(1);
                V("_gSoundEnabled") = (selection & AUDIO_EFFECTS) ? 1 : 0;
                c(27);
                ApplySettings();
            }
        }
        changed();
        c(10);
        break;
    case DEFAULT:
        break;
    }

    c(12);
    if (V("_MenuShouldDraw")) {
        c(1);
        // The selected line's ink is yellow, the others blue
        const uint16_t mp = p.VW("_MenuPosition");
        c(10);
        if (mp == 0) c(13 + 5 + 13); else c(1 + 8 + 5 + 1 + 1 + 10);
        c(3);
        M(0xBB80 + 40 * 25) = mp == 0 ? 6 : 4;
        c(4 + 20);
        if (mp == 1) c(13 + 5 + 13); else c(1 + 8 + 5 + 1 + 10);
        c(3);
        M(0xBB80 + 40 * 26) = mp == 1 ? 6 : 4;
        c(4 + 20);
        if (mp == 2) c(13 + 8 + 13); else c(1 + 8 + 8 + 1 + 10);
        c(3 + 3 + 3 + 3 + 3);
        M(0xBB80 + 40 * 27) = mp == 2 ? 6 : 4;
        c(4 + 2 + 3 + 2 + 3 + 2 + 3 + 2 + 3 + 2 + 3 + 6);

        // Keyboard
        PrintStringAt(p, p.A("_Text_OptionKeyboard"), 0xBB80 + 40 * 25 + 1);
        const uint8_t layout = V("_gKeyboardLayout");
        c(9);
        uint16_t text;
        if (layout == KEYBOARD_QWERTY) { text = p.A("_Text_Qwerty"); c(23); }
        else {
            c(1 + 11);
            if (layout == KEYBOARD_AZERTY) { text = p.A("_Text_Azerty"); c(23 + 30); }
            else { text = p.A("_Text_Qwertz"); c(1 + 20 + 30); }
        }
        c(41);
        PrintStringAt(p, text, 0xBB80 + 40 * 25 + 21);

        // Audio (Music + Effects)
        c(31);
        PrintStringAt(p, p.A("_Text_OptionAudio"), 0xBB80 + 40 * 26 + 1);
        c(75);
        PrintStringAt(p, p.VW("_gAudioOptionsArray", 2 * V("_gAudioSelection")), 0xBB80 + 40 * 26 + 21);

        // Joystick
        c(31);
        PrintStringAt(p, p.A("_Text_OptionJoystick"), 0xBB80 + 40 * 27 + 1);
        c(75);
        PrintStringAt(p, p.VW("_gJoystickOptionsArray", 2 * V("_gJoystickType")), 0xBB80 + 40 * 27 + 21);

        V("_MenuShouldDraw") = 0;
        c(6);
    } else {
        c(3);
    }
    c(3);
    Leave(8);
    Trace(p, "X _HandleSettingsMenu");
}

// ==== splash_utils.s ==================================================================================================

// _CheckOptionMenuInput: the menu working during the pre-calculations: a key goes to _HandleSettingsMenu
void Splash::CheckOptionMenuInput() {
    Trace(p, "E _CheckOptionMenuInput");
    c(6);
    const uint8_t x = ReadKeyNoBounce(p);
    V("_gMenuKeyOption") = x;
    c(4);
    if (x) {
        c(2 + 3);
        HandleSettingsMenu();                                // jmp: its RTS returns from here
    } else {
        c(3 + 6);
    }
    Trace(p, "X _CheckOptionMenuInput");
}

// ==== distorter.s =====================================================================================================

// _GenerateTables: CosTable patched to 0..3 (x*3/255) with its *40 variant, and the HIRES line start addresses
void Splash::GenerateTables() {
    Trace(p, "E _GenerateTables");
    const uint16_t cos = p.A("_CosTable"), cos40 = p.A("_CosTableTimes40"), vs = p.A("vsoffset_table");
    const uint16_t low = p.A("_HiresLineLow"), high = p.A("_HiresLineHigh");
    c(2);
    for (int x = 0; x < 256; x++) {
        const uint8_t v = M((uint16_t)(cos + x));
        uint8_t y;
        if (v < 85) { y = 0; c(4 + 2 + 2 + 3); }
        else if (v < 170) { y = 1; c(4 + 2 + 2 + 2 + 2 + 2 + 3); }
        else if (v < 255) { y = 2; c(4 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 3); }
        else { y = 3; c(4 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2); }
        c(2);
        M((uint16_t)(cos + x)) = y;                          // rewritten in the 0 to 3 range for the horizontal distortion
        c(5 + 4 + PageCross(vs, y));
        M((uint16_t)(cos40 + x)) = M((uint16_t)(vs + y));    // and the *40 variant for the vertical offset
        c(5 + 2 + (x < 255 ? 3 : 2));
    }
    c(2);
    M(low) = 0x00;
    c(4 + 2);
    M(high) = 0xA0;
    c(4 + 2);
    for (int x = 0; x < 199; x++) {
        const unsigned lo = M((uint16_t)(low + x)) + 40u;
        c(2 + 4 + PageCross(low, x) + 2);
        M((uint16_t)(low + x + 1)) = (uint8_t)lo;
        c(5 + 4 + PageCross(high, x) + 2);
        M((uint16_t)(high + x + 1)) = (uint8_t)(M((uint16_t)(high + x)) + (lo > 0xFF ? 1 : 0));
        c(5 + 2 + 2 + (x < 198 ? 3 : 2));
    }
    c(6);
    Trace(p, "X _GenerateTables");
}

// _GenerateLogoPreshiftsAsm: _LabelPicture1.._LabelPicture5, each the previous one shifted right by one pixel (74
// lines of 40 bytes), with the menu read after each line
void Splash::GenerateLogoPreshiftsAsm() {
    Trace(p, "E _GenerateLogoPreshiftsAsm");
    const uint16_t lo = p.A("_DistorterTableLo"), hi = p.A("_DistorterTableHi");
    uint8_t &oldByte = V("OldByte");
    c(2);
    for (int x = 0; x < 5; x++) {
        p.SetVW("_ptrSrc", (uint16_t)(M((uint16_t)(lo + x)) | (M((uint16_t)(hi + x)) << 8)));
        p.SetVW("_ptrDst", (uint16_t)(M((uint16_t)(lo + x + 1)) | (M((uint16_t)(hi + x + 1)) << 8)));
        c(35);
        for (int line = 74; line; line--) {
            Trace(p, "P LoopDisplayMakeShiftedLogo_Y");
            const uint16_t src = p.VW("_ptrSrc"), dst = p.VW("_ptrDst");
            c(2);
            oldByte = 0;
            c(3);
            for (int y = 0; y < 40; y++) {
                const uint8_t a = M((uint16_t)(src + y));
                c(5 + PageCross(src, y) + 3 + 2 + 2 + 3 + 2);
                M((uint16_t)(dst + y)) = (uint8_t)((((a & 63) >> 1) | oldByte) | 64);
                c(6 + 4 + 2 + 10);
                oldByte = (uint8_t)((a & 1) << 5);
                c(3 + 2 + 2 + (y < 39 ? 4 : 2));             // sta / iny / cpy / bne (across a page)
            }
            const unsigned s = (src & 0xFF) + 40u;
            p.SetVW("_ptrSrc", (uint16_t)(src + 40));
            c(s > 0xFF ? 2 + 3 + 2 + 3 + 2 + 5 + 2 : 2 + 3 + 2 + 3 + 3);
            const unsigned d = (dst & 0xFF) + 40u;
            p.SetVW("_ptrDst", (uint16_t)(dst + 40));
            c(d > 0xFF ? 3 + 2 + 3 + 2 + 5 : 3 + 2 + 3 + 3);
            c(2 + 3 + 6);
            CheckOptionMenuInput();
            c(4 + 2 + 2 + (line > 1 ? 4 : 2));
        }
        c(4 + 2 + 2 + 2 + (x < 4 ? 4 : 2));
    }
    c(6);
    Trace(p, "X _GenerateLogoPreshiftsAsm");
}

// WriteColorAttributes: paper and ink at the start of every <_setupSpacing>th line (top half / bottom half colours)
void Splash::WriteColorAttributes() {
    Trace(p, "E WriteColorAttributes");
    const uint16_t low = p.A("_HiresLineLow"), high = p.A("_HiresLineHigh");
    uint8_t &setupY = V("_setupY");
    c(2);
    setupY = 0;
    c(3);
    for (;;) {
        const uint8_t x = setupY;
        const uint16_t dst = (uint16_t)(M((uint16_t)(low + x)) | (M((uint16_t)(high + x)) << 8));
        p.SetVW("_ptrDst", dst);
        const int half = x >= 125 ? 1 : 0;
        c(3 + 4 + PageCross(low, x) + 3 + 4 + PageCross(high, x) + 3 + 2 + 2 + 2 + 2 + 2 + 4);
        M(dst) = V("_setupColorsPaper", half);
        c(6 + 2 + 4);
        M((uint16_t)(dst + 1)) = V("_setupColorsInk", half);
        c(6 + 2 + 3 + 3);
        const unsigned next = setupY + (unsigned)V("_setupSpacing");
        setupY = (uint8_t)next;
        c(3 + 2);
        // cmp #200 / bcc: the carry of the add is lost (the spacing never makes it wrap)
        if (setupY < 200) { c(3); continue; }
        c(2);
        break;
    }
    c(6);
    Trace(p, "X WriteColorAttributes");
}

// CheckMenuOrQuit: one key read into _gMenuKeyOption; RETURN, SPACE or _ShouldQuit end (true = carry set); any other
// key goes to the menu
bool Splash::CheckMenuOrQuit() {
    Trace(p, "E CheckMenuOrQuit");
    c(6);
    const uint8_t x = ReadKeyNoBounce(p);
    V("_gMenuKeyOption") = x;
    c(4 + 2);
    bool quit = false;
    if (x == KEY_RETURN) { c(3); quit = true; }
    else {
        c(2 + 2);
        if (x == KEY_SPACE) { c(3); quit = true; }
        else {
            c(2 + 4);
            if (V("_ShouldQuit")) { c(3); quit = true; }
            else {
                c(2 + 2);
                if (x) { c(2 + 6); HandleSettingsMenu(); }
                else c(3);
            }
        }
    }
    c(2 + 6);
    Trace(p, "X CheckMenuOrQuit");
    return quit;
}

// _SetupColorsAsm: the new colours written every 16th line, then every 8th, 4th, 2nd and every line, idling
// spacing/2 frames between the passes while the menu is read; 1 when the player wants to go on
int Splash::SetupColorsAsm() {
    Trace(p, "E _SetupColorsAsm");
    uint8_t &spacing = V("_setupSpacing");
    uint8_t &waitCount = V("wait_count");
    c(2);
    spacing = 16;
    c(3);
    for (;;) {
        c(6);
        WriteColorAttributes();
        c(3 + 2);
        const uint8_t half = spacing >> 1;
        if (half) {
            c(2);
            waitCount = half;
            c(4);
            for (;;) {
                WaitIRQ(p);
                c(6);
                if (CheckMenuOrQuit()) {
                    c(3 + 2 + 2 + 6);
                    Trace(p, "X _SetupColorsAsm");
                    return 1;
                }
                c(2);
                waitCount--;
                c(6);
                if (waitCount) { c(3); continue; }
                c(2);
                break;
            }
        } else {
            c(3);
        }
        spacing >>= 1;
        c(5);
        if (spacing) { c(3); continue; }
        c(2 + 3);
        break;
    }
    c(2 + 2 + 6);
    Trace(p, "X _SetupColorsAsm");
    return 0;
}

// _SetupColorsAnimatedAsm: the same passes, the river rippling on (two frames of the animation per pass)
int Splash::SetupColorsAnimatedAsm() {
    Trace(p, "E _SetupColorsAnimatedAsm");
    uint8_t &spacing = V("_setupSpacing");
    c(2);
    spacing = 16;
    c(3);
    for (;;) {
        c(6);
        WriteColorAttributes();
        c(2);
        V("_skipTop") = 0;                                   // force redraw each pass
        c(3 + 2);
        V("_frameCount") = 2;
        c(3 + 6);
        if (ContinueLogoAnimation()) {
            c(2 + 3 + 2 + 2 + 6);
            Trace(p, "X _SetupColorsAnimatedAsm");
            return 1;
        }
        c(2 + 2);
        spacing >>= 1;
        c(5);
        if (spacing) { c(3); continue; }
        c(2);
        break;
    }
    c(2 + 2 + 6);
    Trace(p, "X _SetupColorsAnimatedAsm");
    return 0;
}

// _ShowLogoAnimation: the logo rises line by line (top redrawn while it moves) over its rippling reflection
int Splash::ShowLogoAnimation() {
    Trace(p, "E _ShowLogoAnimation");
    c(2);
    V("_skipTop") = 0;
    c(3);
    const int r = ContinueLogoAnimation();
    Trace(p, "X _ShowLogoAnimation");
    return r;
}

// _ContinueLogoAnimation (frame_loop): <_frameCount>-1 frames of the animation from the current _position, as fast
// as the 6502 goes; 1 when the player wants to go on
int Splash::ContinueLogoAnimation() {
    Trace(p, "E _ContinueLogoAnimation");
    const uint16_t low = p.A("_HiresLineLow"), high = p.A("_HiresLineHigh");
    uint8_t &frameCount = V("_frameCount"), &position = V("_position"), &angle = V("_angle");
    for (;;) {
        Trace(p, "P frame_loop");
        frameCount--;
        c(5 + 2);
        if (!frameCount) {
            c(1 + 2 + 2 + 6);
            Trace(p, "X _ContinueLogoAnimation");
            return 0;
        }
        p.SetVW("_ptrSrc", (uint16_t)(V("_DistorterTableLo") | (V("_DistorterTableHi") << 8)));
        const uint8_t top = (uint8_t)(125 - position);
        p.SetVW("_ptrDst", (uint16_t)(M((uint16_t)(low + top)) | (M((uint16_t)(high + top)) << 8)));
        const uint8_t bottom = (uint8_t)((position >> 1) + 125);
        p.SetVW("_ptrDstBottom", (uint16_t)(M((uint16_t)(low + bottom)) | (M((uint16_t)(high + bottom)) << 8)));
        // angle2..4 (tmp4, tmp4+1, tmp5) all start at _angle, then _angle moves on by 5; sourceOffset (tmp6) and _y at 0
        V("tmp4", 0) = angle;
        V("tmp4", 1) = angle;
        V("tmp5") = angle;
        angle = (uint8_t)(angle + 5);
        p.SetVW("tmp6", 0);
        V("_y") = 0;
        c(98 + PageCross(low, top) + PageCross(high, top) + PageCross(low, bottom) + PageCross(high, bottom));
        YLoop();
        c(6);
        if (CheckMenuOrQuit()) {
            c(4 + 2 + 2 + 6);
            Trace(p, "X _ContinueLogoAnimation");
            return 1;
        }
        c(2 + 3);
        if (V("_skipTop")) { c(4); continue; }               // already stopped: the position stays
        c(2 + 3 + 2 + 2 + 3);
        const uint8_t limit = (uint8_t)(V("_height") + 5);
        if (limit < position) { c(3); }
        else {
            c(2);
            if (limit == position) c(3);
            else {
                c(2);
                position++;
                c(5 + 4);
                continue;
            }
        }
        V("_skipTop")++;                                     // set_stopmoving
        c(5 + 4);
    }
}

// y_loop: the first _position lines of the logo at the top (unless stationary), and on odd lines the distorted,
// compressed reflection at the bottom, going up from the river's edge
void Splash::YLoop() {
    const uint16_t cos = p.A("_CosTable"), cos40 = p.A("_CosTableTimes40");
    const uint16_t lo = p.A("_DistorterTableLo"), hi = p.A("_DistorterTableHi");
    uint8_t &y = V("_y");
    // his frame-local aliases: angle2 = tmp4, angle3 = tmp4+1, angle4 = tmp5, offset = tmp2, sumOffset = tmp3,
    // sourceOffset = tmp6, srcPtr = tmp0
    uint8_t &angle2 = V("tmp4", 0), &angle3 = V("tmp4", 1), &angle4 = V("tmp5"), &offset = V("tmp2");
    for (;;) {
        c(3 + 2);
        if (!(y < V("_position"))) { c(6); return; }
        c(1 + 3 + 2);
        if (!V("_skipTop")) {
            c(6);
            Copy38Top();
            const uint16_t dst = p.VW("_ptrDst"), src = p.VW("_ptrSrc");
            p.SetVW("_ptrDst", (uint16_t)(dst + 40));
            c(2 + 3 + 2 + 3 + 2 + ((dst & 0xFF) + 40 > 0xFF ? 5 : 1));
            p.SetVW("_ptrSrc", (uint16_t)(src + 40));
            c(2 + 3 + 2 + 3 + 2 + ((src & 0xFF) + 40 > 0xFF ? 5 : 1));
        } else {
            c(1);
        }
        c(3 + 2 + 2);
        if (y & 1) {
            c(3 + 3 + 2);
            if (y < V("_height")) {
                angle2 = (uint8_t)(angle2 + 5);
                const int cross = PageCross(cos, angle2) + PageCross(cos, angle3);
                offset = (uint8_t)(M((uint16_t)(cos + angle2)) + M((uint16_t)(cos + angle3)));
                angle3 = (uint8_t)(angle3 + 7);
                angle4 = (uint8_t)(angle4 + 11);
                // sumOffset = sourceOffset + the vertical distortion; srcPtr = DistorterTable[offset] + sumOffset
                const uint16_t sumOffset = (uint16_t)(p.VW("tmp6") + M((uint16_t)(cos40 + angle4)));
                p.SetVW("tmp3", sumOffset);
                p.SetVW("tmp0", (uint16_t)((M((uint16_t)(lo + offset)) | (M((uint16_t)(hi + offset)) << 8)) + sumOffset));
                c(100 + cross + PageCross(cos40, angle4) + PageCross(lo, offset) + PageCross(hi, offset));
                Copy38Bottom();
            } else {
                // early out: the source picture has run out (it is padded with paper-colour rows)
                c(1);
            }
            // bottom_advance
            const uint16_t sourceOffset = (uint16_t)(p.VW("tmp6") + 80);
            p.SetVW("tmp6", sourceOffset);
            c(2 + 3 + 2 + 3 + 2 + ((sourceOffset & 0xFF) < 80 ? 5 : 1));
            const uint16_t b = p.VW("_ptrDstBottom");
            p.SetVW("_ptrDstBottom", (uint16_t)(b - 40));
            c(2 + 3 + 2 + 3 + 2 + ((b & 0xFF) < 40 ? 5 : 1));
        } else {
            c(1);
        }
        y++;                                                 // skip_bottom_odd_lines
        c(5 + 3 + 3);
    }
}

// Copy38Top: bytes 39 down to 2 of the line from (_ptrSrc) to (_ptrDst) (the attributes in 0 and 1 untouched)
void Splash::Copy38Top() {
    const uint16_t src = p.VW("_ptrSrc"), dst = p.VW("_ptrDst");
    c(2);
    for (int y = 39; y >= 2; y--) {
        c((y < 39 ? 2 : 0) + 5 + PageCross(src, y));
        M((uint16_t)(dst + y)) = M((uint16_t)(src + y));
        c(6);
    }
    c(6);
}

// Copy38Bottom: the same from (srcPtr = tmp0) to (_ptrDstBottom)
void Splash::Copy38Bottom() {
    const uint16_t src = p.VW("tmp0"), dst = p.VW("_ptrDstBottom");
    c(2);
    for (int y = 39; y >= 2; y--) {
        c((y < 39 ? 2 : 0) + 5 + PageCross(src, y));
        M((uint16_t)(dst + y)) = M((uint16_t)(src + y));
        c(6);
    }
    c(6);
}

// _Clear38Columns: bytes 2..39 of the 200 HIRES lines to 64 (the attributes untouched)
void Splash::Clear38Columns() {
    Trace(p, "E _Clear38Columns");
    c(2 + 3 + 2 + 3 + 2);
    uint16_t dst = 0xA000;
    for (int x = 200; x; x--) {
        c(2 + 2);
        for (int y = 39; y >= 2; y--) {
            M((uint16_t)(dst + y)) = 64;
            c(6 + (y > 2 ? 2 : 0));
        }
        const bool carry = (dst & 0xFF) + 40 > 0xFF;
        dst = (uint16_t)(dst + 40);
        p.SetVW("_ptrDstBottom", dst);
        c(2 + 3 + 2 + 3 + (carry ? 2 + 5 : 3) + 2 + (x > 1 ? 2 + 3 : 3));
    }
    c(6);
    Trace(p, "X _Clear38Columns");
}

// ==== splash_main.c ===================================================================================================

// The two logos (Severn Software, then Defence Force), again and again while the player uses the menu; 1 when the
// player asked to go on
int Splash::DisplayLogosWithPreshift() {
    Trace(p, "E _DisplayLogosWithPreshift");
    auto ret = [&](int r) { Trace(p, "X _DisplayLogosWithPreshift"); return r; };
    c(16);
    Hires(p, 16 + 0, 4);
    c(68);
    Memset(p, 0xA000, 64, 8000);
    c(8);
    GenerateTables();                                        // patches CosTable in place, then derives _CosTableTimes40
    c(8);
    HandleSettingsMenu();                                    // the menu present from the start
    const uint16_t imageBuffer = p.A("_ImageBuffer");
    auto setLogo = [&](uint16_t picture) {                   // GenerateLogoPreshifts(p): DistorterTable[0] = p
        p.SetVW("_param0", picture);
        V("_DistorterTableLo") = (uint8_t)picture;
        V("_DistorterTableHi") = (uint8_t)(picture >> 8);
    };
    do {
        // Scroll the Severn Software up the river: the logo is 51 lines tall, from line 97 to 147
        SetupColors(16 + 0, 7, 16 + 4, 6);
        c(32);
        if (SetupColorsAsm()) { c(14 + 10); return ret(1); }
        c(14 + 1 + 1);
        setLogo((uint16_t)(imageBuffer + 97 * 40));
        c(30);
        GenerateLogoPreshiftsAsm();
        V("_height") = 53;
        V("_position") = 0;
        V("_frameCount") = 200;
        c(26);
        if (ShowLogoAnimation()) { c(11 + 10); return ret(1); }
        c(11 + 1);
        SetupColors(16 + 7, 7, 16 + 4, 4);
        c(32);
        if (SetupColorsAnimatedAsm()) { c(14 + 10); return ret(1); }
        c(14 + 1);
        c(8);
        Clear38Columns();

        // Scroll the Defence Force logo up the river: the logo is 74 lines tall, from line 5 to 78
        setLogo((uint16_t)(imageBuffer + 5 * 40));
        c(30);
        GenerateLogoPreshiftsAsm();
        V("_height") = 73;
        V("_position") = 74 + 5;
        V("_frameCount") = 100;
        SetupColors(16 + 7, 0, 16 + 4, 0);
        c(50);
        if (SetupColorsAsm()) { c(14 + 10); return ret(1); }
        c(14 + 1);
        c(8);
        if (ShowLogoAnimation()) { c(11 + 10); return ret(1); }
        c(11 + 1);
        SetupColors(16 + 7, 7, 16 + 4, 4);
        c(32);
        if (SetupColorsAnimatedAsm()) { c(14 + 10); return ret(1); }
        c(14 + 1);
        c(8);
        Clear38Columns();
        c(12);
        if (!V("_UsedMenu")) break;                          // the user did not use the menu: one loop only
        c(3);
    } while (true);
    c(1 + 10);
    return ret(0);
}

// main(): the font, the logos picture and the save file; the settings; the logos and the menu; the loading message;
// the launch counted and the settings saved (SHIFT held: the achievements reset); then the intro
void Splash::Main() {
    OsdkStart(p, MODULE_SPLASH, p.A("osdk_stack"));
    const uint16_t save = p.A("_gSaveGameFile");
    // Load the charset (the typewriter font), the first picture and the save file
    c(26);
    LoadFileAt(p, p.Def("LOADER_FONT_TYPEWRITER_6x8"), 0x9900);
    c(26);
    LoadFileAt(p, p.Def("INTRO_PICTURE_LOGOS"), p.A("_ImageBuffer"));
    c(26);
    LoadFileAt(p, p.Def("LOADER_HIGH_SCORES"), save);
    // The achievements copied to high memory, and the settings
    c(68);
    Memcpy(p, p.A("_gAchievements"), (uint16_t)(save + SAVE_ACHIEVEMENTS), ACHIEVEMENT_BYTE_COUNT);
    V("_gKeyboardLayout") = M((uint16_t)(save + SAVE_KEYBOARD));
    V("_gMusicEnabled") = M((uint16_t)(save + SAVE_MUSIC));
    V("_gSoundEnabled") = M((uint16_t)(save + SAVE_SOUND));
    p.SetVW("_gMonkeyKingSlowBestScoreBCD", p.MW((uint16_t)(save + SAVE_MONKEY_SLOW)));
    p.SetVW("_gMonkeyKingFastBestScoreBCD", p.MW((uint16_t)(save + SAVE_MONKEY_FAST)));
    V("_gJoystickType") = M((uint16_t)(save + SAVE_JOYSTICK));
    c(70);
    if (V("_gSoundEnabled")) { V("_gAudioSelection") |= AUDIO_EFFECTS; c(10); } else c(1);
    c(9);
    if (V("_gMusicEnabled")) { V("_gAudioSelection") |= AUDIO_MUSIC; c(13); } else c(1);
    c(8);
    ApplySettings();

    // The IRQ installed, so the keyboard works
    c(8);
    System_InstallIRQ_SimpleVbl(p);

    // The Severn Software and Defence Force logos
    c(8);
    DisplayLogosWithPreshift();

    // The screen cleared, even if the player pressed a key
    SetupColors(16 + 0, 7, 16 + 0, 6);
    c(32);
    SetupColorsAsm();
    c(68);
    Memset(p, 0xA000, 64, 8000);
    c(68);
    Memset(p, 0xBB80 + 40 * 25, 32, 40 * 3);

    c(8);
    System_RestoreIRQ_SimpleVbl(p);
    c(8);
    EndMusic(p);
    c(8);
    PsgStopSoundAndForceUpdate(p);

    // An informative message for the player to be patient during the loading
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = 0;
    const uint8_t launchCount = M((uint16_t)(save + SAVE_LAUNCH_COUNT));
    c(92);
    PrintStringAt(p, p.VW("_gLoadingMessagesArray", 2 * (launchCount & 3)), 0xBB80 + 40 * 25);

    // The launch counted, the settings written back
    M((uint16_t)(save + SAVE_LAUNCH_COUNT)) = (uint8_t)(launchCount + 1);
    c(87);
    Memcpy(p, (uint16_t)(save + SAVE_ACHIEVEMENTS), p.A("_gAchievements"), ACHIEVEMENT_BYTE_COUNT);
    M((uint16_t)(save + SAVE_KEYBOARD)) = V("_gKeyboardLayout");
    M((uint16_t)(save + SAVE_MUSIC)) = V("_gMusicEnabled");
    M((uint16_t)(save + SAVE_SOUND)) = V("_gSoundEnabled");
    M((uint16_t)(save + SAVE_JOYSTICK)) = V("_gJoystickType");
    c(71);
    // SHIFT (left or right) held: the achievements reset
    if ((V("_KeyBank", 4) | V("_KeyBank", 7)) & 16) {
        M((uint16_t)(save + SAVE_LAUNCH_COUNT)) = 0;
        c(72);
        Memset(p, (uint16_t)(save + SAVE_ACHIEVEMENTS), 0, ACHIEVEMENT_BYTE_COUNT);
    } else {
        c(1);
    }
    c(26);
    SaveFileAt(p, p.Def("LOADER_HIGH_SCORES"), save);

    // Back to the loader: the intro
    c(23);
    Trace(p, "E END");
    p.InitializeFileAt(p.Def("LOADER_INTRO_PROGRAM"));
}

void RunSplash(Port &p) {
    Splash s(p);
    s.Main();
}

const RegisterModule registerSplash({"LOADER_SPLASH_PROGRAM", "SplashProgram.o", "symbols_SplashProgram", MODULE_SPLASH, &RunSplash});

}   // namespace

// (called by Port::Run: the linker keeps this file, and its registration above, in the engine's link)
void LinkSplashModule() {}

}

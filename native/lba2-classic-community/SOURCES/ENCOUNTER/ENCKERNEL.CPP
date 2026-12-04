// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The resident kernel: kernel_main.s, keyboard.s, display_basic.s, time.s and input_utils.s, routine by routine.
#include "ENCPORT.H"
#include <cstdio>
#include <cstring>

namespace Encounter {

// ==== memory ============================================================================================================

uint16_t Port::A(const char *label) {
    auto it = labelCache.find(label);
    if (it != labelCache.end()) return it->second;
    const uint16_t a = m.Sym(label);
    if (!a && !m.HasSym(label) && missing.insert(label).second) fprintf(stderr, "Encounter: no label %s\n", label);
    labelCache[label] = a;
    return a;
}

int Port::Taken(uint16_t at) {
    // a branch opcode is xxx10000 (bpl bmi bvc bvs bcc bcs bne beq): anything else is a wrong label or offset
    if ((M(at) & 0x1F) != 0x10) {
        char where[32];
        snprintf(where, sizeof where, "branch at $%04X", at);
        if (missing.insert(where).second) fprintf(stderr, "Encounter: no %s\n", where);
    }
    return BranchTaken(at, (uint16_t)(at + 2 + (int8_t)M((uint16_t)(at + 1))));
}

void Port::LoadModuleSymbols(const char *file) {
    m.ClearSymbols();
    m.LoadSymbols("symbols_Loader");
    m.LoadSymbols("symbols_Kernel");
    if (file) m.LoadSymbols(file);
    labelCache.clear();
}

int Port::Def(const char *name) { return m.Def(name); }

// loader_api.h: LoaderEntryIndex=fileIndex; LoaderAddress=address; LoadFileFromDirectory();
void Port::LoadFileAt(int fileIndex, uint16_t addr) {
    V("_LoaderEntryIndex") = (uint8_t)fileIndex;
    SetVW("_LoaderAddressLow", addr);
    if (!m.LoadFileAt(fileIndex, addr)) fprintf(stderr, "Encounter: file %d missing\n", fileIndex);
    // The drive's time: on the Oric the interrupt (the clock, the music) runs on while the sectors come in
    loadExitCycles = -1;
    if (onWaitIRQ) { onWaitIRQ(chunkCycles); onWaitIRQ(-2); }     // test: a load ends a stretch of 6502 time too
    chunkCycles = 0;
    const int frames = loadFrames ? loadFrames(fileIndex) : 0;
    for (int i = 0; i < frames; i++) { cycleDebt = 0; m.WaitIRQ(); }
    if (loadExitCycles >= 0) cycleDebt = loadExitCycles;     // where in the frame his load returned
    else if (frames) cycleDebt = 0;
    if (frames) irqExtraCycles = irqEarlyExtraCycles = 0;    // within the drive's time
}

// ==== OSDK library time: lib/memset.s, lib/memcpy.s (body + rts) ========================================================

// (sp),y reads of the C stack's parameters: one more cycle when they cross a page
int Port::StackReadCross(std::initializer_list<int> ys) {
    const uint16_t sp = VW("sp");
    int c = 0;
    for (int y : ys) c += PageCross(sp, y);
    return c;
}

int Port::MemsetCycles(uint16_t n) {
    const int pages = (n >> 8) + ((n & 0xFF) ? 1 : 0);      // the Y count
    const int c = StackReadCross({0, 1, 2, 4, 5});
    if (!pages) return c + 67 + 3 + 10;
    return c + 103 + 10 * n + 10 * pages;                    // 10 a byte; inc/dey/bne a page
}

int Port::MemcpyCycles(uint16_t src, uint16_t n) {
    const int pages = (n >> 8) + ((n & 0xFF) ? 1 : 0);
    int c = StackReadCross({0, 1, 2, 3, 4, 5});             // get_2ptr, then the count
    if (!pages) return c + 90;
    // lda $xxxx,x with the patched base (src - tmp): a page crossed when base low + x passes $FF
    const uint8_t tmp = (uint8_t)(0 - (n & 0xFF));
    uint16_t base = (uint16_t)(src - tmp);
    int x = tmp;
    for (int i = 0; i < n; i++) {
        c += PageCross(base, x);
        if (++x == 256) { x = 0; base = (uint16_t)(base + 256); }
    }
    return c + 130 + 14 * n + 16 * pages;
}

// kernel_main.s: jsr _InlineMemset / .word dest / .byt value,0 / .word size: the caller's jsr, lda #6,
// _InlineParamsToStack (jsr, 6 bytes copied, rts: 150), jmp _memset
void Port::InlineMemset(uint16_t a, uint8_t v, uint16_t n) {
    Memset(a, v, n);
    Cycles(6 + 2 + 6 + 150 + 3 + MemsetCycles(n));
}

// lda fill_value / jsr _InlineMemsetA: the value goes in through tmp2 and (sp),y
void Port::InlineMemsetA(uint16_t a, uint8_t v, uint16_t n) {
    Memset(a, v, n);
    Cycles(6 + 3 + 2 + 6 + 150 + 2 + 3 + 6 + 3 + MemsetCycles(n));
}

void Port::InlineMemcpy(uint16_t d, uint16_t s, uint16_t n) {
    Memcpy(d, s, n);
    Cycles(6 + 2 + 6 + 150 + 3 + MemcpyCycles(s, n));
}

// ==== kernel_main.s =====================================================================================================

void Port::System_InstallIRQ_SimpleVbl() {
    V("_IrqCounter") = 4;
    V("_VblCounter") = 0;
    // Reset the patchable IRQ callback to default (no-op)
    SetVW("_IrqCallback50hz", A("_DoNothing"), 1);
    // The count starts again: this frame's ticks all come at its end (Port::Irq), none in Port::Cycles
    irqTicksDone = 3;
}

void Port::System_RestoreIRQ_SimpleVbl() {
    // Natively the interrupt is the host's frame; nothing to give back.
}

// Waits for the next IRQ (whatever CPU time was being counted is spent waiting). 6502 time: the jsr and the
// lda _VblCounter before it; after the interrupt the cmp / beq loop ends and returns: 11 or 14 cycles (12)
void Port::WaitIRQ() {
    Cycles(6);
    if (onWaitIRQ) onWaitIRQ(chunkCycles);
    Cycles(3);
    cycleDebt = 0;
    m.WaitIRQ();
    // An interrupt longer than usual returns later; the 200 Hz ticks that came during the wait cost nothing
    cycleDebt = 12 + irqExtraCycles;
    irqExtraCycles = irqEarlyExtraCycles = 0;
    chunkCycles = 0;
}

// Counted as reached by jsr (6502 time: _WaitFramesAsm)
void Port::WaitFrames(uint16_t frames) {
    // _WaitFramesAsm: param0 counts down; zero frames returns at once
    SetVW("_param0", frames);
    Cycles(6 + 3 + ((frames & 0xFF) ? 3 : 2 + 3 + ((frames >> 8) ? 3 : 2 + 6)));
    if (!frames) return;
    for (;;) {
        WaitIRQ();
        uint8_t &lo = V("_param0", 0), &hi = V("_param0", 1);
        Cycles(5);
        if (--lo) { Cycles(3); continue; }
        Cycles(2 + 5);
        if ((int8_t)--hi >= 0) { Cycles(3); continue; }
        Cycles(2 + 6);
        return;
    }
}

void Port::Panic() {
    // Stop the program while blinking the bottom right corner with psychedelic colors
    for (;;) {
        M(0xBFDF) = 16 + 1;
        M(0xBFDF) = 16 + 2;
        WaitIRQ();
    }
}

// ==== keyboard.s ========================================================================================================

// The 50 Hz keyboard task after the matrix scan: the key now down goes into the 5-key buffer if it was not down before
// 6502 time: the interrupt's usual 884 cycles have no key down. A key down makes it longer -- the time the game loses
// that frame (irqExtraCycles, set afresh each frame: GameCountdownTimer, later in the same interrupt, adds to it):
// - the matrix scan of a row with a key in it: the eight columns (62 each, 69 for a key down, the last bcc falls
//   through) instead of the row's beq skip2;
// - _ReadKeyInternal stopping at the key instead of scanning the eight rows (121);
// - the buffer: a new key (39), the same key still down (19), the buffer full (27) instead of no key (13).
void Port::ReadKeyboard() {
    m.ReadKeyboardMatrix();
    const uint16_t bank = A("_KeyBank");
    int extra = 0;
    for (int row = 0; row < 8; row++) {
        const uint8_t keys = M((uint16_t)(bank + row));
        if (keys) extra += 8 * (62 + PageCross(bank, row)) - 2 + 7 * __builtin_popcount(keys);
    }
    const uint8_t x = ReadKeyInternal();
    for (int row = 7; row >= 0; row--) {
        uint8_t a = M((uint16_t)(bank + row)) & 0xEF;
        if (!a) continue;
        int bit = 0;
        while (!(a & 1)) { a >>= 1; bit++; }
        extra += 2 + 14 * (7 - row) + 10 + 7 * (bit + 1) - 1 + 30 + PageCross(A("tab_ascii"), (uint8_t)(row * 8 + bit)) - 121;
        break;
    }
    uint8_t &last = V("gInternalLastKeyPressed");
    if (x && x != last) {
        uint8_t &count = V("gInternalKeyPressedCount");
        if (count < KEYBOARD_BUFFER_SIZE) {
            V("gInternalKeyPressedBuffer", count) = x;
            count++;
            extra += 39 - 13;
        } else {
            extra += 27 - 13;
        }
    } else if (x) {
        extra += 19 - 13;
    }
    last = x;
    irqExtraCycles = extra;
}

// The code of the first key found in the matrix (rows 7 to 0, column 4 -- the modifiers -- ignored); 0 if none
uint8_t Port::ReadKeyInternal() {
    const uint16_t bank = A("_KeyBank"), table = A("tab_ascii");
    for (int x = 7; x >= 0; x--) {
        uint8_t a = M(bank + x) & 0xEF;
        if (!a) continue;
        int y = -1;
        bool carry;
        do { y++; carry = a & 1; a >>= 1; } while (!carry);
        return M((uint16_t)(table + ((x * 8 + y) & 0xFF)));
    }
    return 0;
}

// Takes the newest key of the buffer. 6502 time: jsr, php, sei, ldx, beq, then lda abs,x, dec, tax, lda, plp, rts.
// The key is taken before the time is spent: his sei keeps the interrupt (which adds keys) out of the read and the dec
uint8_t Port::ReadKey() {
    uint8_t &count = V("gInternalKeyPressedCount");
    if (!count) { Cycles(6 + 9 + 3 + 2 + 2 + 4 + 6); return 0; }
    const uint8_t key = V("gInternalKeyPressedBuffer", count - 1);
    const int cross = PageCross(A("gInternalKeyPressedBuffer") - 1, count);
    count--;
    Cycles(6 + 9 + 2 + 4 + cross + 6 + 2 + 2 + 4 + 6);
    return key;
}

// Entered by ResetInput's jmp (its caller counts the way in)
void Port::WaitReleasedKey() {
    for (;;) {
        WaitIRQ();
        const uint8_t k = ReadKey();
        Cycles(2);                                    // cpx #0
        if (!k) break;
        Cycles(3);                                    // bne _WaitReleasedKey
    }
    Cycles(2 + 6);
}

// Read a single key, same as before but no repeating.
uint8_t Port::ReadKeyNoBounce() {
    Cycles(6);
    const uint8_t x = ReadKey();
    uint8_t &old = V("oldKey");
    if (x == old) { Cycles(4 + 3 + 2 + 6); return 0; }      // cpx oldKey, beq retz: ldx #0, rts
    old = x;
    Cycles(4 + 2 + 4 + 2 + (x ? 2 + 6 : 3 + 2 + 6));
    return x;
}

uint8_t Port::WaitKey() {
    Cycles(6);
    if (onTrace) onTrace("WaitKey");
    uint8_t x;
    do { WaitIRQ(); x = ReadKeyNoBounce(); Cycles(x ? 2 : 3); } while (!x);
    if (onTrace) onTrace("WaitKeyDone");
    Cycles(6);
    return x;
}

// Wait for a keypress: the pound sign, redefined as an ENTER symbol, shows at the bottom right meanwhile
void Port::ByteStreamCommand_WAIT_KEYPRESS() {
    const uint16_t at = 0xBB80 + 40 * 22 + 38;
    const uint8_t saved = M(at);
    M(at) = 95;
    Cycles(6 + 4 + 3 + 2 + 4);
    V("_gInputKey") = WaitKey();
    Cycles(3 + 4 + 4 + 6);
    M(at) = saved;
}

// ==== display_basic.s ===================================================================================================

// 6502 time in display_basic.s: each routine counts the JSR that called it, its body and its RTS.

void Port::PrintSpacesIfAny() {
    uint8_t &spaces = V("_spaceCounter");
    if (!spaces) { Cycles(6 + 4 + 3 + 6); return; }
    if (!V("_wasTruncated")) {
        const uint16_t at = VW("_gPrintAddress");
        uint8_t &pos = V("_gPrintPos");
        uint8_t y = pos;
        uint8_t x = spaces;
        Cycles(37 + 13 * x);
        do { M((uint16_t)(at + y)) = ' '; y++; } while (--x);
        pos = y;
    } else {
        Cycles(6 + 4 + 2 + 4 + 3 + 6 + 6);
    }
    spaces = 0;
}

void Port::MovePointerToAfterPrefixIfFound() {
    const uint16_t p = VW("_param0");
    uint8_t y = 0;
    int c = 6 + 2;                                    // jsr, ldy #0
    for (;;) {
        const uint8_t ch = M((uint16_t)(p + y));
        c += 5 + PageCross(p, y);
        if (!ch) { Cycles(c + 3 + 6); return; }
        if (ch == '$') { c += 2 + 2 + 3; break; }
        c += 2 + 2 + 2 + 2 + 3;                      // beq cmp beq iny bne
        y++;
        if (!y) { c -= 1; break; }                    // bne loop falls through after 256 characters
    }
    SetVW("_param0", (uint16_t)(p + y));
    Cycles(c + 18 + 6);
}

void Port::IncrementParam0() {
    const uint16_t p = (uint16_t)(VW("_param0") + 1);
    SetVW("_param0", p);
    Cycles((p & 0xFF) ? 6 + 5 + 3 + 6 : 6 + 5 + 2 + 5 + 6);
}

void Port::Add40ToPrintAddress() {
    SetVW("_gPrintAddress", (uint16_t)(VW("_gPrintAddress") + 40));
    Cycles(6 + 24);
}

void Port::PrintStringAt(uint16_t message, uint16_t address) {
    SetVW("_param0", message);
    SetVW("_gPrintAddress", address);
    V("_gPrintPos") = 0;
    PrintStringInternal();
}

void Port::PrintString(uint16_t message) {
    SetVW("_param0", message);
    PrintStringInternal();
}

// The text printer: word wrapping at _gPrintWidth, "_" toggles the highlight (inverse) of a word, "$" marks where a
// word starts once its prefix is removed, TEXT_CRLF goes to the next line.
void Port::PrintStringInternal() {
    // jsr; lda _gPrintRemovePrefix, beq; the clearing (27)
    if (V("_gPrintRemovePrefix")) { Cycles(6 + 4 + 2); MovePointerToAfterPrefixIfFound(); }
    else Cycles(6 + 4 + 3);
    Cycles(27);
    uint8_t &isHighlighted = V("_isHighlighted"), &spaceCounter = V("_spaceCounter"), &wasTruncated = V("_wasTruncated");
    uint8_t &lineTruncated = V("_gPrintLineTruncated"), &lastCharacter = V("_lastCharacter"), &lengthFixing = V("_lengthFixing");
    uint8_t &printPos = V("_gPrintPos");
    // _gPrintTerminator and _gPrintWidth are immediates of his code (self-modified); they live in memory here too
    uint8_t &terminator = V("_gPrintTerminator");
    uint8_t &quitIfSpace = V("_gPrintQuitIfSpace");
    isHighlighted = 0; spaceCounter = 0; wasTruncated = 0; lineTruncated = 0; lastCharacter = 0;
    V("_gPrintPosStart") = printPos;

    auto abort = [&]() { terminator = 0; quitIfSpace = 0; Cycles(16); };     // lda sta sta rts
    for (;;) {
        uint8_t y = 0;
        lengthFixing = 0;
        const uint16_t p = VW("_param0");
        uint8_t a = M(p);
        bool normal = false;
        // ldy sty lda cmp #" " (13), then the compares: 2 for each cmp, 2 / 3 for each beq (4 when the taken branch
        // crosses a page as Oricutron counts it: beq space, beq carriage_return)
        if (a == ' ') {
            spaceCounter++;
            if (quitIfSpace) { Cycles(13 + 4 + 10 + 3); abort(); return; }
            Cycles(13 + 4 + 10 + 2 + 3);
            IncrementParam0();
            continue;
        } else if (a == TEXT_CRLF) {
            wasTruncated = 0;
            printPos = 0;
            Cycles(13 + 4 + 4 + 9);
            Add40ToPrintAddress();
            IncrementParam0();
            Cycles(3);
            continue;
        } else if (a == '_') {
            lengthFixing++;                  // the word starts with "_"
            normal = true;
            Cycles(13 + 8 + 3 + 6);
        } else if (a == '$') {
            Cycles(13 + 12 + 3 + 2 + 4);
            if (!V("_gPrintRemovePrefix")) {
                // printed as a space, except after an apostrophe
                Cycles(3 + 4 + 2);
                if (lastCharacter != '\'') {
                    spaceCounter++;
                    if (quitIfSpace) { Cycles(2 + 10 + 3); abort(); return; }
                    Cycles(2 + 10 + 2);
                } else {
                    Cycles(3);
                }
                IncrementParam0();
                Cycles(3);
                continue;
            }
            printPos = V("_gPrintPosStart");  // reset the starting position
            Cycles(2 + 6);
            IncrementParam0();
            Cycles(3);
            continue;
        } else if (a != terminator) {
            normal = true;
            Cycles(13 + 14 + 2 + 3);
        } else {
            Cycles(13 + 14 + 2 + 2);
        }
        if (!normal) {
            PrintSpacesIfAny();
            abort();
            return;
        }
        // Find the length of the next word
        y++;
        int c = 2;                                                    // iny
        for (;;) {
            a = M((uint16_t)(p + y));
            c += 5 + PageCross(p, y) + 4;                             // lda (param0),y; cmp _gPrintTerminator
            if (a == terminator) { c += 3; break; }
            if (a == ' ') { c += 2 + 2 + 3; break; }
            if (a == '$') { c += 2 + 4 + 2 + 3; break; }
            if (a == TEXT_CRLF) { c += 2 + 8 + 2 + 3; break; }
            c += 2 + 12 + 2;                                          // the four beq not taken, cmp #"_"
            if (a == '_') { lengthFixing++; c += 2 + 6; } else c += 3;
            y++;
            c += 2 + 3;                                               // iny, bne
            if (!y) { c -= 1; break; }
        }
        // Does it fit?
        const uint8_t x = y;
        uint8_t sum = (uint8_t)(y - lengthFixing);            // sec / sbc: no borrow out of the word length
        unsigned t = (unsigned)sum + printPos;                // clc / adc
        sum = (uint8_t)t;
        t = (unsigned)sum + spaceCounter + (t > 0xFF ? 1 : 0); // adc with the carry of the first add
        sum = (uint8_t)t;
        const uint8_t diff = (uint8_t)(sum - V("_gPrintWidth"));
        c += 21;                                                      // tya tax sec sbc clc adc adc cmp
        if (diff & 0x80) c += 3;                                      // bmi
        else if (diff == 0) c += 2 + 3;                               // beq
        else {
            // Does not fit
            wasTruncated = 1;
            lineTruncated = 1;
            printPos = 0;
            Cycles(c + 2 + 2 + 14);
            c = 0;
            Add40ToPrintAddress();
        }
        Cycles(c + 3);                                                // stx tmp0
        PrintSpacesIfAny();
        c = 3;                                                        // ldx tmp0
        // Print the actual word
        for (uint8_t n = x; n; n--) {
            const uint16_t q = VW("_param0");
            uint8_t ch = M(q);
            Cycles(c + 2 + 5);                                        // ldy #0, lda (param0),y
            IncrementParam0();
            c = 2;                                                    // cmp #"_"
            if (ch == '_') {
                c += 2 + 4;
                if (V("_gShowHighlights")) { isHighlighted ^= 128; c += 2 + 4 + 2 + 4; }
                else c += 3;
                c += 3;                                               // jmp next_car
            } else {
                ch |= isHighlighted;
                M((uint16_t)(VW("_gPrintAddress") + printPos)) = ch;
                lastCharacter = ch;
                printPos++;
                c += 3 + 22;
            }
            c += 2 + (n > 1 ? 3 : 2);                                 // dex, bne
        }
        isHighlighted = 0;
        wasTruncated = 0;
        Cycles(c + 13);                                               // lda #0, sta, sta, jmp loop
    }
}

void Port::TextAsm(uint8_t paper, uint8_t ink) {
    SetVW("_param0", (uint16_t)(paper | (ink << 8)));
    if (V("_gIsHires")) {
        Memset(0xA000, paper, 0xBFE0 - 0xA000);
        M(0xBFDF) = ATTRIBUTE_TEXT;
        WaitIRQ();
        WaitIRQ();
        Memcpy(0xB500, 0x9900, 8 * 96);
        V("_gIsHires") = 0;
    } else {
        Memset(0xBB80, paper, 0xBFE0 - 0xBB80);
    }
    uint16_t at = 0xBB80;
    for (int line = 0; line < 28; line++) {
        for (int x = 39; x != 1; x--) M((uint16_t)(at + x)) = 32;
        M((uint16_t)(at + 1)) = ink;
        at += 40;
    }
}

void Port::HiresAsm(uint8_t paper, uint8_t ink) {
    SetVW("_param0", (uint16_t)(paper | (ink << 8)));
    if (!V("_gIsHires")) {
        Memcpy(0x9900, 0xB500, 8 * 96);
        V("_gIsHires") = 1;
    }
    Memset(0xBB80, paper, 0xBFE0 - 0xBB80);      // first fill the TEXT area with the paper colour
    Memset(0xA000, paper, 0xBFE0 - 0xA000);      // then the rest of the screen (including the charsets)
    M(0xBFDF) = ATTRIBUTE_HIRES;
    WaitIRQ();
    WaitIRQ();
    FillPaperInk(0xA000, 200, paper, ink);       // paper and ink on the 200 lines of HIRES
    FillPaperInk(0xBB80 + 40 * 25, 3, paper, ink);   // and on the last three lines of TEXT
}

void Port::FillPaperInk(uint16_t addr, int lines, uint8_t paper, uint8_t ink) {
    for (int i = 0; i < lines; i++, addr += 40) {
        M(addr) = paper;
        M((uint16_t)(addr + 1)) = ink;
    }
}

void Port::UnlockAchievement(uint8_t achievement) {
    V("_param0") = achievement;
    uint8_t &b = V("_gAchievements", achievement >> 3);
    const uint8_t v = b | (uint8_t)(1 << (achievement & 7));
    if (v != b) {
        b = v;
        V("_gAchievementsChanged") = 1;
    }
}

void Port::SetKeyboardLayout() {
    static const char layouts[3][7] = {
        {'A', 'Z', 'Q', 'W', 'Y', ':', 'M'},     // QWERTY
        {'Q', 'W', 'A', 'Z', 'Y', 'M', ','},     // AZERTY
        {'A', 'Y', 'Q', 'W', 'Z', ':', 'M'},     // QWERTZ
    };
    static const uint8_t scanCodes[7] = {8 * 6 + 5, 8 * 2 + 5, 8 * 1 + 6, 8 * 6 + 7, 8 * 6 + 0, 8 * 3 + 2, 8 * 2 + 0};
    const uint8_t layout = V("_gKeyboardLayout");
    const int which = layout == KEYBOARD_AZERTY ? 1 : layout == KEYBOARD_QWERTZ ? 2 : 0;
    // His code pushes the seven values and pops them back against the scan codes in reverse: value i -> scan code i
    for (int i = 0; i < 7; i++) V("_KeyboardASCIIMapping", scanCodes[i]) = (uint8_t)layouts[which][i];
}

// ==== time.s ============================================================================================================

void Port::StartClock() { Cycles(6 + 2 + 4 + 6); V("_auto_nop_rts") = 0xEA; }    // OPCODE_NOP
void Port::StopClock() { Cycles(6 + 2 + 4 + 6); V("_auto_nop_rts") = 0x60; }     // OPCODE_RTS

// countSecondCycles: the 6502 time the call took (its path through the digits), for callers outside the interrupt
void Port::CountSecondDown() {
    if (V("_auto_nop_rts") == 0x60) { countSecondCycles = 6; return; }   // patched to RTS when the countdown is stopped
    int c = 2 + 12;                                       // nop; lda eor sta cmp
    // Make the ":" between the hour and minute blink every second
    uint8_t &dots = V("_TimeMinutesDots");
    dots ^= 0x1A;
    if (dots == ':') {
        c += 2;
        uint8_t *digits[5] = {&V("_TimeSeconds", 1), &V("_TimeSeconds", 0), &V("_TimeMinutes", 1), &V("_TimeMinutes", 0), &V("_TimeHours")};
        static const uint8_t wrapTo[4] = {'9', '5', '9', '5'};
        for (int level = 0;; level++) {
            c += 12;                                      // ldx dex stx cpx
            if (--*digits[level] != '0' - 1) { c += 3; break; }
            if (level == 4) {
                // Count-down reached zero: stop the counter and show 0:00:00 instead of 9:59:59
                StopClock();
                for (uint8_t *d : digits) *d = '0';
                V("_TimeOut") = 1;                       // the game sees the GAME OVER condition
                countSecondCycles = c + 2 + 22 + 6 + 6;
                return;
            }
            c += 2 + 6;                                   // bne falls through; ldx #9/#5, stx
            *digits[level] = wrapTo[level];
        }
    } else {
        c += 3;
    }
    DisplayClock();
    countSecondCycles = c + 119;                          // DisplayClock: ldx, 8 x (lda sta dex bpl), rts
}

void Port::DisplayClock() {
    const uint16_t src = A("_TimeHours") - 1;
    for (int x = 7; x >= 0; x--) M((uint16_t)(0xBB80 + 16 * 40 + 39 - 6 - 1 - 2 + x)) = M((uint16_t)(src + x));
}

// In the interrupt's 50 Hz duties. Its usual path (dec, bne, rts) is part of the interrupt's 884 cycles; once a second
// it takes longer (bne falls through, lda sta jsr, CountSecondDown): the 6502 time the game loses then
void Port::GameCountdownTimer() {
    uint8_t &ms = V("_TimeMilliseconds");
    if (--ms) return;
    ms = 50;
    CountSecondDown();
    irqExtraCycles += -1 + 2 + 4 + 6 + countSecondCycles;
}

// ==== input_utils.s =====================================================================================================

void Port::ResetInput() {
    Cycles(6 + 29 + 3);                               // jsr, the stores, jmp _WaitReleasedKey
    V("_gAskQuestion") = 1;
    V("_gInputBufferPos") = 0;
    V("_gInputBuffer") = 0;
    V("_gInputErrorCounter") = 0;
    V("_gInputKey") = 0;
    V("_gInputShift") = 0;
    V("_gInputDone") = 0;
    V("_gWordCount") = 0;
    WaitReleasedKey();      // remove any key in the buffer and wait for the keys to be released
}

void Port::InputCheckKey() {
    Cycles(6);
    if (onInputCheckKey) onInputCheckKey();
    uint8_t &err = V("_gInputErrorCounter");
    Cycles(3 + (err ? 2 + 5 : 3));
    if (err) err--;
    const uint8_t x = ReadKeyNoBounce();
    V("_gInputKey") = x;
    if (!x) { Cycles(3 + 3 + 6); return; }
    const uint16_t bank = A("_KeyBank");
    const bool shift = ((M(bank + 4) | M(bank + 7)) & 16) != 0;      // the two shift keys share a column
    Cycles(3 + 2 + 2 + 4 + 4 + 2 + (shift ? 2 + 2 : 3) + 3 + 6);
    V("_gInputShift") = shift ? 1 : 0;
}

void Port::InputDeleteCharacter() {
    uint8_t &pos = V("_gInputBufferPos");
    if (!pos) { Cycles(6 + 3 + 3 + 6); return; }
    Cycles(6 + 3 + 2 + 2 + 3 + 2 + 5 + 6);
    pos--;
    V("_gInputBuffer", pos) = 0;
}

void Port::InputDelete() {
    uint8_t &pos = V("_gInputBufferPos");
    if (!pos) { Cycles(6 + 3 + 3 + 6); return; }
    if (!(V("_KeyBank", 2) & 16)) {
        Cycles(6 + 3 + 2 + 4 + 2 + 2);
        InputDeleteCharacter();
        Cycles(2 + 2 + 3);                             // ldx ldy, jmp _PlaySoundAsmXY
        PlaySoundAsmXY("_KeyClickHData");
        return;
    }
    // With CTRL down the whole word goes
    Cycles(6 + 3 + 2 + 4 + 2 + 3);
    for (;;) {
        const bool space = V("_gInputBuffer", pos - 1) == 32;
        Cycles(4 + PageCross(A("_gInputBuffer") - 1, pos) + 2 + (space ? 3 : 2));
        if (space) break;
        InputDeleteCharacter();
        Cycles(2 + (pos ? 3 : 2));
        if (!pos) break;
    }
    InputDeleteCharacter();
    Cycles(2 + 2 + 6);                                 // ldx ldy, jsr _PlaySoundAsmXY
    PlaySoundAsmXY("_Swoosh");
    V("_gAskQuestion") = 1;
    Cycles(2 + 3 + 6);
}

// lcc65's frame helpers (lib): enter saves <regs> register pairs, the old frame and the sizes, then sets fp / sp;
// leave restores them. Body + rts; their (zp),y accesses are taken as not crossing a page
int Port::EnterCycles(int regs) { return regs ? 129 + 34 * regs : 131; }
int Port::LeaveCycles(int regs) { return regs ? 96 + 32 * regs : 98; }

// _PlaySoundAsmXY: lda _gSoundEnabled, beq; on: sei, the pointer and the player's state, cli; rts
int Port::PlaySoundCycles() { return V("_gSoundEnabled") ? 4 + 2 + 2 + 3 + 3 + 2 + 4 + 4 + 2 + 4 + 2 + 4 + 2 + 6 : 4 + 3 + 6; }

// _PlaySoundAsmXY as reached (the caller's jsr or jmp charged by the caller). Its sei holds off the interrupt until the
// cli: a 200 Hz tick that falls on the stores comes after them and already plays the new sound. So the sound starts
// once lda _gSoundEnabled, beq and sei are counted, and the rest of the routine's time comes after it.
void Port::PlaySoundAsmXY(uint16_t soundData) {
    const int total = PlaySoundCycles();
    if (!V("_gSoundEnabled")) { Cycles(total); return; }
    Cycles(4 + 2 + 2);
    PlaySound(soundData);
    Cycles(total - (4 + 2 + 2));
}

}

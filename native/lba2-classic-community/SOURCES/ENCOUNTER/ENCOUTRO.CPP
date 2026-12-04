// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The outro: outro_main.c, outro_utils.s and score.s, routine by routine; outro_text.s's and score.s's texts are his
// bytes in memory, used as they are (registers itself as MODULE_OUTRO).
//
// After the game: the detective's desk, the ending's message, the time bonus, the Monkey King bonus, the new
// achievements, the high-score table with its name prompt, the save, then his credits over the typewriter music, and
// back to the intro.
//
// 6502 time. His C was compiled by lcc65 into OutroProgram.o; every Cycles() charge here is the time of his compiled
// code for that stretch, path by path, counted on the binary (see the "his compiled code" notes; the counts were taken
// with a cycle-exact 6502 interpreter over his own OutroProgram.o and checked against his original in Oricutron; a taken
// branch crossing a page is counted as Oricutron counts it: the page of the branch's opcode against the target's).
// The library calls (memset, memcpy, sprintf, PrintStringInternal) are charged by what they do (Osdk* below).
#include "ENCPORT.H"
#include <algorithm>
#include <cstdio>
#include <functional>

namespace Encounter {

// ==== the save file on the LBRA host =================================================================================
// His loader reads and writes LOADER_HIGH_SCORES -- the 512-byte save file: "SAVESTRT", the version, the 24 high
// scores, the achievements, the Monkey King best scores, the settings, "SAVE-END" -- straight from and to its two
// sectors of the floppy (the outro saves it after a new high score or new achievements, and once more after the
// credits). Natively the disk files are read-only, so the host keeps the player's copy:
//   OutroReadSaveFile(data, size)   fill data with the player's saved copy and return true; false = the disk's own
//   OutroWriteSaveFile(data, size)  persist data: what his SaveFileAt writes to the disk
// (The splash and intro read and write the same file: see the report -- one shared pair of hooks belongs in Port.)
std::function<bool(uint8_t *data, int size)> OutroReadSaveFile;
std::function<void(const uint8_t *data, int size)> OutroWriteSaveFile;
// Tests only: the frames his drive takes to write the file (none = instant), like Port::loadFrames for loads
std::function<int(int fileIndex)> OutroSaveFrames;

namespace {

enum { SCORE_COUNT = 24 };                          // score.h (game_enums.h: the achievements, the end conditions)
// score.h: score_entry = int score (+32768), condition, player_score, name[15]
enum { ENTRY_SIZE = 19, ENTRY_SCORE = 0, ENTRY_CONDITION = 2, ENTRY_NAME = 4, NAME_SIZE = 15 };
// score.h: save_game_file (the offsets his compiler gave the struct)
enum { SAVE_ACHIEVEMENTS = 8 + 5 + SCORE_COUNT * ENTRY_SIZE, SAVE_MONKEY_FAST = 495, SAVE_MONKEY_SLOW = 497 };
enum { TEXT_LINE = 40 };
// his compiled AddSprite macro (outro_main.c): the five stores and the jsr _BlitSprite
enum { ADD_SPRITE_GLUE = 64 };

static int16_t S16(uint16_t v) { return (int16_t)v; }
static int PageCross(uint16_t base, int index) { return ((base & 0xFF) + index) > 0xFF ? 1 : 0; }

struct Outro {
    Port &p;
    explicit Outro(Port &port) : p(port) {}

    uint8_t &M(uint16_t a) { return p.M(a); }
    void Trace(const char *what) { if (p.onTrace) p.onTrace(what); }

    // Every call below takes `glue`: the 6502 time of his compiled code that sets the call up (the arguments, the
    // registers), from the binary at that call site; the jsr and the routine's own time are added here.
    // ---- OSDK library (lib/memset.s, lib/memcpy.s, lib/printf.s, lib/itoa.s) ----------------------------------
    void Memset(int glue, uint16_t a, uint8_t v, uint16_t n);
    void Memcpy(int glue, uint16_t d, uint16_t s, uint16_t n);
    void Sprintf(int glue, uint16_t dest, uint16_t format, std::initializer_list<int> args, bool tailCall = false);
    void PrintStringAt(int glue, uint16_t message, uint16_t address);
    void PrintStringInternal();
    // ---- kernel calls as his C macros make them (common.h) ----------------------------------------------------
    void PlaySound(int glue, uint16_t data);
    void WaitFrames(int glue, uint16_t frames);
    void UnlockAchievement(int glue, uint8_t a);
    void LoadFileAt(int glue, int index, uint16_t address);
    void SaveFileAt(int glue, int index, uint16_t address);
    void AddSprite(int width, int height, int stride, int srcOffset, int dstOffset);
    void BlitBufferToHiresWindow();
    void BlitBufferToHiresWindowNoFrameNoArrows();
    void CrossFadeBufferToHiresWindow();
    void joystick_type_select();
    void OsdkStart();
    // lcc65's runtime: a C function's ldx #locals / lda #registers / jsr enter, and its jmp leave (Port: the bodies)
    int Enter(int regs) { return 2 + 2 + 6 + p.EnterCycles(regs); }
    int Leave(int regs) { return 3 + p.LeaveCycles(regs); }

    // ---- outro_main.c -------------------------------------------------------------------------------------------
    void PrintKeyboardMenu();
    void PrintStatusMessage(int glue, uint8_t color, uint16_t message);
    void PrintStatusMessageAsm();
    void SaveScoreFile();
    void PlayFlipClick();
    void ApplyTimeBonus();
    void ApplyMonkeyKingBonus();
    void ShowNewAchievements();
    void HandleHighScore();
    bool Wait(int frameCount);
    bool DisplayText(uint16_t text, int delay);
    void Main();
};

// ==== 6502 time of shared routines ======================================================================================
// Port::BlitSprite and Port::AddFancyImageFrame charge display.s's exact time in this module's layout (per byte, per
// line, every page crossing: the same counts as his _BlitSprite and _AddFancyImageFrame here), so the outro takes their
// charge as it is. (It used to top them up from a measurement of vbl and cycleDebt, but those carry the interrupt's
// own extra time too, which is not the routine's: the game's own cycles are not kept apart outside Port::Cycles.)

// ==== his C runtime and library: 6502 time =============================================================================
// mul16u (shift and add over 16 steps: [op1:tmp] shifted left together, op2 added on each bit of op1 shifted out), jsr
// not included
static int Mul16uCycles(uint16_t op1, uint16_t op2) {
    int c = 2 + 3 + 3 + 2;                                  // lda sta sta ldy #16
    uint16_t tmp = 0;
    for (int i = 0; i < 16; i++) {
        const bool tmpTop = tmp & 0x8000;
        tmp = (uint16_t)(tmp << 1);
        const bool bit = op1 & 0x8000;
        op1 = (uint16_t)((op1 << 1) | (tmpTop ? 1 : 0));
        c += 5 + 5 + 5 + 5;                                 // asl rol rol rol
        if (bit) {
            const uint32_t sum = (uint32_t)tmp + op2;
            tmp = (uint16_t)sum;
            c += 2 + 2 + 18;                                // bcc, clc, lda adc sta x 2
            if (sum > 0xFFFF) { op1 = (uint16_t)((op1 & 0xFF00) | ((op1 + 1) & 0xFF)); c += 2 + 5; }   // inc op1
            else c += 3;
        } else {
            c += 3;
        }
        c += 2 + (i < 15 ? 3 : 2);                          // dey bne
    }
    return c + 3 + 3 + 6;                                   // ldx lda rts
}

// mul16i: a negative op1 made positive, the product negated back
static int Mul16iCycles(int16_t op1, uint16_t op2) {
    if (op1 >= 0) return 3 + 3 + Mul16uCycles((uint16_t)op1, op2);              // lda bpl mul16u (its rts returns)
    return 3 + 2 + 2 + 2 + 3 + 3 + 2 + 3 + 3 + 6 + Mul16uCycles((uint16_t)(0 - op1), op2) + 2 + 2 + 3 + 2 + 2 + 3 + 6;
}

// div16i: the signs taken off (unsign), div16u (16 steps of shift and trial subtraction), the sign put back.
// div16u sits after the texts, so where it is depends on the language: its loop's bne back to udiv2 crosses a page
// in some (EN: $4115 to $40FC), 4 cycles there instead of 3. (Taken branches are timed as Oricutron times them, his
// reference machine: the page of the branch's opcode against the target's.)
static int Div16iCycles(int16_t op1, int16_t op2, uint16_t div16u) {
    const int loopBranch = 3 + ((((div16u + 0x2B) ^ (div16u + 0x12)) & 0xFF00) ? 1 : 0);
    int c = 3 + 3 + 3 + 6;                                  // lda eor pha jsr unsign
    uint16_t a = (uint16_t)op1, b = (uint16_t)op2;
    c += 3 + (op1 < 0 ? 2 + 2 + 2 + 3 + 3 + 2 + 3 + 3 : 3);
    c += 3 + (op2 < 0 ? 2 + 2 + 2 + 3 + 3 + 2 + 3 + 3 : 3) + 6;
    if (op1 < 0) a = (uint16_t)(0 - a);
    if (op2 < 0) b = (uint16_t)(0 - b);
    c += 6 + 3 + 3 + 2 + 2 + 3 + 3 + 2 + 5 + 5;             // jsr div16u; lda ora beq lda sta sta ldx asl rol
    uint16_t rem = 0;
    for (int i = 15; i >= 0; i--) {
        rem = (uint16_t)((rem << 1) | ((a >> i) & 1));
        c += 5 + 5 + 2 + 3 + 3 + 2 + 3 + 3;                 // rol rol sec lda sbc tay lda sbc
        if (rem >= b) { rem = (uint16_t)(rem - b); c += 2 + 3 + 3; } else c += 3;
        c += 5 + 5 + 2 + (i ? loopBranch : 2);              // rol rol dex bne
    }
    c += 3 + 3 + 6;                                         // ldx lda rts
    c += 4 + 2;                                             // pla bmi
    c += ((op1 < 0) != (op2 < 0)) ? 1 + 2 + 2 + 3 + 2 + 2 + 3 + 6 : 3 + 6;
    return c;
}

// ==== the OSDK library ================================================================================================

// lib/memset.s, lib/memcpy.s: their time is Port::MemsetCycles / MemcpyCycles (body and rts)
void Outro::Memset(int glue, uint16_t a, uint8_t v, uint16_t n) {
    p.Cycles(glue + 6 + p.MemsetCycles(n));
    p.Memset(a, v, n);
}

void Outro::Memcpy(int glue, uint16_t d, uint16_t s, uint16_t n) {
    p.Cycles(glue + 6 + p.MemcpyCycles(s, n));
    p.Memcpy(d, s, n);
}

// lib/printf.s sprintf: the conversions his outro's formats use -- %c, %s, %d (itoa), %u -- and any other character
// after % printed as itself (his "%%"); the destination gets the terminating 0. The arguments are 16-bit values (a
// string's address for %s). Time: walked the way printf.s walks the format (jsr to rts); a tail call (jmp _sprintf)
// takes 3 where a jsr takes 6.
void Outro::Sprintf(int glue, uint16_t dest, uint16_t format, std::initializer_list<int> args, bool tailCall) {
    auto arg = args.begin();
    auto next = [&]() { return arg != args.end() ? (uint16_t)*arg++ : (uint16_t)0; };
    const uint16_t sp = p.VW("sp");
    uint8_t argY = 4;                                       // saveptrarg: the next argument on the C stack
    uint16_t d = dest;
    int c = glue + (tailCall ? 3 : 6) + 62 + PageCross(sp, 0) + PageCross(sp, 1) + PageCross(sp, 2) + PageCross(sp, 3);
    // jsr printvect, jmp storechar: sta abs, inc storechar+1 (and +2 when the low byte wraps), rts
    auto put = [&](uint8_t ch) { M(d) = ch; d++; c += 6 + 3 + 4 + 6 + ((d & 0xFF) ? 3 : 2 + 6) + 6; };
    // prtsloop: the string at s, then ldy saveptrform / jmp formloop
    auto prts = [&](uint16_t s) {
        uint8_t y = 0;
        for (;;) {
            const uint8_t ch = M((uint16_t)(s + y));
            c += 5 + PageCross(s, y) + 2;                   // lda (op2),y tax
            if (!ch) { c += 3; break; }                     // beq endprts
            c += 2;
            put(ch);
            c += 2;                                         // iny
            y++;
            if (y) c += 3;                                  // bne prtsloop
            else { c += 2 + 5 + 3; s = (uint16_t)(s + 256); }   // inc op2+1, jmp prtsloop
        }
        c += 4 + 3;                                         // ldy saveptrform, jmp formloop
    };
    // nextarg: the next 16-bit argument into op2
    auto nextArg = [&]() {
        c += 6 + 4 + 5 + PageCross(sp, argY) + 3 + 2 + 5 + PageCross(sp, argY + 1) + 3 + 2 + 4 + 6;
        argY = (uint8_t)(argY + 2);
        return next();
    };
    uint8_t y = 0;
    for (;;) {
        const uint8_t ch = M((uint16_t)(format + y));
        c += 5 + PageCross(format, y) + 2;                  // formloop: lda (tmp),y tax
        if (!ch) { c += 3; break; }                         // beq endform
        c += 2 + 2;                                         // cmp #'%'
        if (ch != '%') {
            c += 2;
            put(ch);                                        // charput
            c += 2 + 3;                                     // iny bne formloop
            y++;
            continue;
        }
        c += 3;                                             // beq formfield
        y++;
        const uint8_t spec = M((uint16_t)(format + y));
        c += 2 + 5 + PageCross(format, y);                  // formfield: iny lda (tmp),y
        if (spec == 'd' || spec == 'u') {
            c += spec == 'd' ? 2 + 3 : 2 + 2 + 2 + 3;       // cmp beq printint / printuint
            c += 2 + 4;                                     // iny sty saveptrform
            const uint16_t v = nextArg();
            // itoa / uitoa: the sign; a udiv10 per digit, pushed; popped into bufconv
            const bool negative = spec == 'd' && S16(v) < 0;
            c += 6 + (spec == 'd' ? 2 + 4 + 3 + (negative ? 2 + 2 + 4 + 2 + 2 + 3 + 3 + 2 + 3 + 3 : 3 + 2 + 4 + 3) : 2 + 4 + 3);
            uint16_t q = negative ? (uint16_t)(0 - v) : v;
            char digits[8];
            int count = 0;
            do {
                // udiv10: lda ldx clc; 16 x (rol rol rol cmp bcc [sbc] dex bne); rol rol rts
                int u = 6 + 2 + 2 + 2;
                uint8_t r = 0;
                for (int b = 15; b >= 0; b--) {
                    r = (uint8_t)((r << 1) | ((q >> b) & 1));
                    u += 5 + 5 + 2 + 2;
                    if (r >= 10) { r = (uint8_t)(r - 10); u += 2 + 2; } else u += 3;
                    u += 2 + (b ? 3 : 2);
                }
                u += 5 + 5 + 6;
                q = (uint16_t)(q / 10);
                digits[count++] = (char)('0' + r);
                c += u + 3 + 2 + 3 + 3 + (q ? 3 : 2);       // pha iny lda ora bne
            } while (q);
            c += 4 + (negative ? 2 + 2 : 3);                // lda bufconv beq (inx)
            c += count * (4 + 2 + 2 + 5 + 2 + 2 + 3) - 1;   // pla clc adc sta inx dey bne
            c += 2 + 5 + 2 + 2 + 6;                         // lda sta ldx lda rts
            c += 3 + 3 + 2 + 3;                             // stx sta ldy jmp prtsloop
            // the digits from bufconv (its address is his: the page crossings are its own)
            const uint16_t buf = p.A("bufconv");
            uint8_t len = 0;
            if (negative) M((uint16_t)(buf + len++)) = '-';
            for (int i = count - 1; i >= 0; i--) M((uint16_t)(buf + len++)) = (uint8_t)digits[i];
            M((uint16_t)(buf + len)) = 0;
            prts(buf);
            y++;
            continue;
        }
        if (spec == 's') {
            c += 2 + 2 + 2 + 2 + 2 + 2 + 2 + 3;             // cmp beq: d u f, s taken
            c += 2 + 4 + 4;                                 // iny sty ldy
            c += 5 + PageCross(sp, argY) + 3 + 2 + 5 + PageCross(sp, argY + 1) + 3 + 2 + 4 + 2;
            argY = (uint8_t)(argY + 2);
            prts(next());
            y++;
            continue;
        }
        if (spec == 'c') {
            c += 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 3;     // cmp beq: d u f s, c taken
            c += 4 + 4 + 5 + PageCross(sp, argY) + 2 + 2 + 2 + 4 + 4 + 3;   // sty ldy lda tax iny iny sty ldy jmp charput
            argY = (uint8_t)(argY + 2);
            put((uint8_t)next());
            c += 2 + 3;                                     // iny bne formloop
            y++;
            continue;
        }
        // %f and %x are not in the outro's formats; anything else: jmp charput prints the character itself
        c += 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 2 + 3;
        put(spec);
        c += 2 + 3;
        y++;
    }
    // endform: sprintf mode (printvect is storechar): the terminating 0 goes out too
    c += 4 + 2 + 2 + 4 + 2 + 2 + 2;
    put(0);
    c += 6;
    p.Cycles(c);
}

// common.h PrintStringAt: param0, gPrintAddress, gPrintPos=0 (the glue), jsr _PrintStringInternal -- his printer, here
// in this file: Port::PrintStringAt prints the same but charges more time than his (see PrintStringInternal)
void Outro::PrintStringAt(int glue, uint16_t message, uint16_t address) {
    p.Cycles(glue);
    p.SetVW("_param0", message);
    p.SetVW("_gPrintAddress", address);
    p.V("_gPrintPos") = 0;
    p.Cycles(6);                                            // jsr _PrintStringInternal
    PrintStringInternal();
}

// ==== kernel calls as his C macros make them (common.h) =================================================================

// common.h PlaySound: param0=data; jsr _PlaySoundAsm (audio.s: ldx/ldy from param0, then _PlaySoundAsmXY)
void Outro::PlaySound(int glue, uint16_t data) {
    p.SetVW("_param0", data);
    p.Cycles(glue + 6 + 3 + 3);
    p.PlaySoundAsmXY(data);                                 // (the sound started at its sei: a tick falling due then plays it)
}

// common.h WaitFrames: param0=frames; jsr _WaitFramesAsm (Port: from the jsr on)
void Outro::WaitFrames(int glue, uint16_t frames) {
    p.Cycles(glue);
    p.WaitFrames(frames);
}

// common.h UnlockAchievement: param0=achievement; jsr _UnlockAchievementAsm (kernel: the bit set, the flag raised)
void Outro::UnlockAchievement(int glue, uint8_t a) {
    const bool already = p.V("_gAchievements", a >> 3) & (1 << (a & 7));
    p.Cycles(glue + 6 + 3 + 2 + 2 + 2 + 2 + 2 + 3 + 2 + 2 + 3 + 3 + 2 + 2 + 4 + 2 + 5 + 5 + (already ? 3 + 6 : 2 + 6 + 2 + 4 + 6));
    p.UnlockAchievement(a);
}

// loader_api.h LoadFileAt: LoaderEntryIndex, LoaderAddress, jsr _LoadFileFromDirectory (the drive's time is the
// loader's: Port::LoadFileAt)
void Outro::LoadFileAt(int glue, int index, uint16_t address) {
    p.Cycles(glue + 6);
    p.LoadFileAt(index, address);
    if (index == p.Def("LOADER_HIGH_SCORES") && OutroReadSaveFile) {
        // The player's own copy instead of the disk's default table
        uint8_t data[512];
        const int size = p.Def("LOADER_HIGH_SCORES_SIZE");
        for (int i = 0; i < size && i < 512; i++) data[i] = M((uint16_t)(address + i));
        if (OutroReadSaveFile(data, size))
            for (int i = 0; i < size && i < 512; i++) M((uint16_t)(address + i)) = data[i];
    }
    Trace("Load");
}

// loader_api.h SaveFileAt: his loader writes the file's sectors back to the disk. Natively: the host's hook.
void Outro::SaveFileAt(int glue, int index, uint16_t address) {
    p.Cycles(glue + 6);
    p.V("_LoaderEntryIndex") = (uint8_t)index;
    p.SetVW("_LoaderAddressLow", address);
    const int size = p.Def("LOADER_HIGH_SCORES_SIZE");
    if (OutroWriteSaveFile) {
        uint8_t data[512];
        for (int i = 0; i < size && i < 512; i++) data[i] = M((uint16_t)(address + i));
        OutroWriteSaveFile(data, size);
    }
    // The drive's time: the interrupt runs on while the sectors go out (tests replay the original's), as in
    // Port::LoadFileAt -- his loader's own loop, not _WaitIRQ
    if (p.onWaitIRQ) { p.onWaitIRQ(p.chunkCycles); p.onWaitIRQ(-2); }    // test: the drive's time ends a stretch
    p.chunkCycles = 0;
    const int frames = OutroSaveFrames ? OutroSaveFrames(index) : 0;
    for (int i = 0; i < frames; i++) { p.cycleDebt = 0; p.m.WaitIRQ(); }
    if (frames) p.cycleDebt = 0;
    Trace("Save");
}

// common.h's AddSprite macro (outro_main.c): gDrawWidth/Height, gSourceStride, the source in the sprite sheet that
// gSpritBasePointer points at, the destination in ImageBuffer, then jsr _BlitSprite. His compiled stores take 54
// cycles; 48 when the source offset is 0 (one 16-bit add less), 2 less when the height equals the stride (the value
// already in A).
void Outro::AddSprite(int width, int height, int stride, int srcOffset, int dstOffset) {
    p.V("_gDrawWidth") = (uint8_t)width;
    p.V("_gDrawHeight") = (uint8_t)height;
    p.V("_gSourceStride") = (uint8_t)stride;
    const uint16_t src = (uint16_t)(p.VW("_gSpritBasePointer") + srcOffset), dst = (uint16_t)(p.A("_ImageBuffer") + dstOffset);
    p.SetVW("_gDrawSourceAddress", src);
    p.SetVW("_gDrawAddress", dst);
    p.Cycles((srcOffset ? 54 : 48) - (height == stride ? 2 : 0));
    p.BlitSprite();                                         // (its jsr and its time are the Port's)
}

// display.s _BlitBufferToHiresWindow as the outro links it: AddFancyImageFrame, outro_utils.s's _DrawArrows (a plain
// rts), then on into _BlitBufferToHiresWindowNoFrameNoArrows (its rts returns for both). The caller's ldy #0 and jsr.
void Outro::BlitBufferToHiresWindow() {
    p.Cycles(2 + 6);
    p.AddFancyImageFrame();                                 // (its jsr and its time are the Port's)
    p.Cycles(6 + 6);                                        // jsr _DrawArrows: rts
    p.M((uint16_t)(p.A("_ImageBuffer") + 40 * 128)) = ATTRIBUTE_TEXT;     // force back to TEXT
    p.Cycles(2 + 4);
    CrossFadeBufferToHiresWindow();
    p.Cycles(6);                                            // rts
}

// display.s _BlitBufferToHiresWindowNoFrameNoArrows, called on its own (main's end): the caller's ldy #0 and jsr
void Outro::BlitBufferToHiresWindowNoFrameNoArrows() {
    p.Cycles(2 + 6);
    p.M((uint16_t)(p.A("_ImageBuffer") + 40 * 128)) = ATTRIBUTE_TEXT;     // force back to TEXT
    p.Cycles(2 + 4);
    CrossFadeBufferToHiresWindow();
    p.Cycles(6);
}

// display.s _CrossFadeBufferToHiresWindow as the outro links it: its four Count1SecondsDown are outro_utils.s's rts
// (the outro has no clock). The six passes are Port::BlendBufferToHiresWindowInternal.
void Outro::CrossFadeBufferToHiresWindow() {
    p.SetVW("_gDrawPatternAddress", (uint16_t)(p.A("_6x6DitherMatrix") + 6 * 2));
    p.Cycles(6 + 14);                                       // jsr, the pattern pointer, ldx #1
    for (int x = 1; x != 13; x += 2) {
        int c = 7;                                          // txa pha cpx
        if (x == 5) {
            p.M(0xBB80 + 40 * 0) = ATTRIBUTE_HIRES | 128;   // half way: the HIRES attribute turns white
            c += 8;
        } else {
            c += 3;
        }
        p.Cycles(c);
        Trace("Blend");
        p.BlendBufferToHiresWindowInternal();
        c = 2 + 4 * (6 + 6) + 2;                            // sei, 4 x jsr Count1SecondsDown (rts), cli
        const uint16_t pattern = p.VW("_gDrawPatternAddress");
        p.SetVW("_gDrawPatternAddress", (uint16_t)(pattern + 6 * 2));
        c += 12 + (((pattern & 0xFF) + 12) > 0xFF ? 8 : 3);  // clc lda adc sta, bcc (or the inc)
        c += 12 + (x + 2 != 13 ? 3 : 2);                    // pla tax inx inx cpx, bne
        p.Cycles(c);
    }
    p.Cycles(6);
}

// lib/joystick.s: the joystick reader his keyboard interrupt calls is patched to the interface the player chose
// (natively the keyboard scan does not read joysticks; the patched pointer is kept as his code leaves it)
void Outro::joystick_type_select() {
    const uint8_t y = p.V("_OsdkJoystickType");
    p.Cycles(6 + 4 + 2 + 2);
    if (y >= 6) { p.Cycles(3 + 6); return; }
    const uint16_t patch = (uint16_t)(p.A("patch_joystick") + 1);
    M(patch) = M((uint16_t)(p.A("keyboard_list_low") + y));
    M((uint16_t)(patch + 1)) = M((uint16_t)(p.A("keyboard_list_high") + y));
    p.Cycles(3 + 2 + 4 + 4 + 4 + 4 + 4 + 6);
}

// lib/header.s osdk_start (the module's entry): clear the .bss pages up to the C stack, stamp the module id, set the C
// stack pointer, keep the hardware stack pointer for _exit, then main(). The page count and the first page are his
// code's own operands (ldx #pages, sta page*256,y): the symbol maps define __bss_clear_start twice (the kernel's map
// is appended to each module's), so the code bytes are the reliable copy.
void Outro::OsdkStart() {
    const uint16_t entry = p.A("osdk_start"), store = p.A("osdk_bss_store");
    const int pages = M((uint16_t)(entry + 1));
    uint16_t start = (uint16_t)(M((uint16_t)(store + 1)) | (M((uint16_t)(store + 2)) << 8));
    int c = 2 + 2;                                          // ldx #pages, beq
    if (pages) {
        c += 2;                                             // lda #0
        for (int page = 0; page < pages; page++) {
            for (int i = 0; i < 256; i++) M((uint16_t)(start + i)) = 0;
            start = (uint16_t)(start + 256);
            M((uint16_t)(store + 2))++;                     // inc osdk_bss_store+2: the store's self-modified page
            c += 2 + 256 * (5 + 2 + 3) - 1 + 6 + 2 + 3;     // ldy, 256 x (sta abs,y iny bne), inc dex bne
        }
        c -= 1;                                             // the last bne falls through
    } else {
        c += 1;                                             // beq taken
    }
    p.V("_osdk_dbg_module") = MODULE_OUTRO;
    p.SetVW("sp", p.A("osdk_stack"));
    // exitldx+1: the hardware stack pointer at the entry (tsx), $FD under the loader's jsr
    M((uint16_t)(p.A("exitldx") + 1)) = 0xFD;
    c += 2 + 4 + 2 + 2 + 3 + 2 + 3 + 2 + 4 + 3;             // lda sta tsx, sp, ldy, stx, jmp _main
    p.Cycles(c);
}

// ==== outro_main.c ====================================================================================================
// His compiled C's time: the numbers are his compiled code's own (OutroProgram.o, block by block), path by path; the
// library and kernel calls add theirs above.

// His keyboard menu: the 33 options drawn, the key read, the cursor moved or the name edited, the name line printed --
// round and round with no wait (about 1.9 frames a turn), until RETURN (or ENTER) with at least one letter.
void Outro::PrintKeyboardMenu() {
    p.Cycles(Enter(8));
    int8_t selectedOption = 0;
    int8_t capsLock = 0;

    // Clean the window
    Memset(70, 0xBB80 + 40 * 18 + 1, 32, 39);
    Memset(62, 0xBB80 + 40 * 19 + 1, 32, 39);
    Memset(62, 0xBB80 + 40 * 20 + 1, 32, 39);
    Memset(62, 0xBB80 + 40 * 21 + 1, 32, 39);

    PrintStatusMessage(15, 2, p.A("_gTextHighScoreAskForName"));   // "New highscore! Your name please?"

    // The two rows of literals his compiler copies onto the stack: {"'", ".", ":"} and {"CAPS", "ERASE", "ENTER"}
    const uint16_t punctuation[3] = {p.A("Loutro_main172"), p.A("Loutro_main174"), p.A("Loutro_main176")};
    const uint16_t commands[3] = {p.A("Loutro_main180"), p.A("Loutro_main182"), p.A("Loutro_main184")};
    const uint8_t codes[3] = {KEY_FUNCT, KEY_DEL, KEY_RETURN};

    while (true) {
        // The loop head (the shift keys, the literal tables, the counters, j = 0, i = 0): 221 cycles to the first option
        p.Cycles(221);
        uint16_t scanline = 0xBB80 + 40 * 18 + 1;
        // The two shift keys are on the same column
        const int8_t shifted = (int8_t)(((((p.V("_KeyBank", 4) | p.V("_KeyBank", 7)) & 16) << 1) ^ capsLock));
        int8_t option = 0;
        int8_t letter = (int8_t)('A' + shifted);
        int8_t selectedLetter = 0;

        for (int j = 0; j < 3; j++) {
            for (int i = 0; i < 11; i++) {
                // One option, with his stores at their cycle (his frame at $46CA: none of his (fp),y reads crosses a
                // page). The position: scanline + mul16i(i, 3) kept in the frame, car = 0, the test i < 9 (113)
                const uint16_t pos = (uint16_t)(scanline + i * 3);
                p.Cycles(113 + Mul16iCycles((int16_t)i, 3));
                int8_t car = 0;
                if (i < 9) {
                    // car = letter, the letter's store at pos+1
                    p.Cycles(2 + 51);
                    car = letter;
                    M((uint16_t)(pos + 1)) = (uint8_t)letter;
                    // option 29 is followed by the space; else the next letter. (tya ldx stx, then option's sign
                    // extension: its bpl at $17FE, always taken, goes to $1802 -- 4 cycles as Oricutron counts the
                    // page of the branch's opcode; the compare's 19)
                    p.Cycles(12 + 19);
                    if (option == 29) { p.Cycles(2 + 8); letter = ' '; }
                    else { p.Cycles(3 + 11 + 20); letter++; }
                } else if (i < 10) {
                    // (i >= 9: the bpl crosses from page $17 to $18, 4) the punctuation: its row of literals copied
                    // into the frame, car = its character, the string printed (_param0, _gPrintAddress, _gPrintPos =
                    // 0), jmp to the selection test
                    car = (int8_t)M(punctuation[j]);
                    PrintStringAt(4 + 27 + 3 + 4 + 113 + 11 + 53 + 35 + 11 + 53 + 51, punctuation[j], (uint16_t)(pos + 1));
                    p.Cycles(3);
                } else {
                    // the commands: both rows of literals copied (the second copy loop's bne crosses from page $19 to
                    // $18: 4, twice), car = the command's key code, its name printed
                    car = (int8_t)codes[j];
                    PrintStringAt(4 + 27 + 2 + 3 + 4 + 113 + 4 + 58 + 11 + 37 + 15 + 11 + 53 + 51, commands[j], (uint16_t)(pos + 1));
                }
                // The selected option: attribute 2 (and its character remembered), else 3
                p.Cycles(46);
                if (selectedOption == option) {
                    p.Cycles(2 + 30);
                    M(pos) = 2;
                    p.Cycles(13);
                    selectedLetter = car;
                } else {
                    p.Cycles(3 + 30);
                    M(pos) = 3;
                }
                // option++, i++, i < 11
                option++;
                p.Cycles(83 + (i + 1 < 11 ? 5 : 3));
            }
            // scanline += 40, j++, j < 3: the next row's i = 0 and its test, or the ldy before the key read
            scanline += 40;
            p.Cycles(18 + 28 + 27 + (j + 1 < 3 ? 5 + 8 + 32 : 3 + 2));
        }

        Trace("ReadKeyNoBounce");
        int8_t car = (int8_t)p.ReadKeyNoBounce();
        // From the key read to the jsr _sprintf, path by path (his compiled switch, measured on the binary)
        int c = 0;
        const uint8_t key = (uint8_t)car;
        if ((car >= 'A') && (car <= 'Z')) {
            selectedOption = 30;              // Move the virtual cursor to the space character if the player is typing
            selectedLetter = (int8_t)(car + shifted);
            car = KEY_SPACE;
            c += 91;
        }
        if ((car == ' ') && (selectedLetter < KEY_SPACE)) {
            // If the user pressed space on one of the three commands on the right, we replace that by some alternate command
            if (selectedLetter == KEY_FUNCT) {
                capsLock = (int8_t)(32 - capsLock);
                car = 0;
                c += 110;
            } else {
                car = selectedLetter;
                c += 71;
            }
        }

        uint8_t &inputPos = p.V("_gInputBufferPos");
        switch (car) {
        case KEY_UP: selectedOption = (int8_t)(selectedOption - 11); c += 568; break;
        case KEY_DOWN: selectedOption = (int8_t)(selectedOption + 11); c += 568; break;
        case KEY_LEFT: selectedOption--; c += 561; break;
        case KEY_RIGHT: selectedOption++; c += 558; break;
        case KEY_DEL:
            c += inputPos > 0 ? 563 : 543;
            if (inputPos > 0) inputPos--;
            break;
        case KEY_SPACE:
            c += selectedLetter && inputPos < 15 ? 609 : 558;
            if (selectedLetter && inputPos < 15) p.V("_gInputBuffer", inputPos++) = (uint8_t)selectedLetter;
            break;
        case KEY_RETURN:
            if (inputPos > 0) {               // We want at least one character
                p.Cycles(c + 247 - 3 + Leave(8));     // (247 to leave, its jmp included)
                return;
            }
            c += 543;
            break;
        default:
            c += car ? 485 : 454;
            break;
        }
        (void)key;
        if (selectedOption < 0) { selectedOption += 33; c += car == KEY_UP ? 39 : 43; }
        if (selectedOption >= 33) { selectedOption -= 33; c += 36; }

        p.V("_gInputBuffer", inputPos) = 0;
        const bool blink = p.V("_VblCounter") & 32;
        const bool steady = blink || (p.V("_gInputKey") == KEY_RETURN);
        c += blink ? -7 : steady ? 2 : 0;
        c += p.V("_gInputErrorCounter") ? 2 : 0;
        Sprintf(c, (uint16_t)(p.VW("_gStatusMessageLocation") + 40 + 1), p.A("Loutro_main220"),      // "%c>%s%c "
                {p.V("_gInputErrorCounter") ? 1 : 2, p.A("_gInputBuffer"), steady ? 32 : 32 | 128});
        p.Cycles(3);                                        // jmp to the loop head
    }
}

// common.h PrintStatusMessage: param0.ptr=message; param1.uchar=color; jsr _PrintStatusMessageAsm -- which in the
// outro is outro_main.c's own C version below, not bytestream.s's
void Outro::PrintStatusMessage(int glue, uint8_t color, uint16_t message) {
    p.SetVW("_param0", message);
    p.V("_param1") = color;
    p.Cycles(glue + 6);
    PrintStatusMessageAsm();
}

// sprintf's arguments, then jmp _sprintf (its rts returns for both)
void Outro::PrintStatusMessageAsm() {
    Sprintf(116, (uint16_t)(p.VW("_gStatusMessageLocation") + 1), p.A("Loutro_main229"),      // "%c%s"
            {p.V("_param1"), p.VW("_param0")}, true);
}

void Outro::SaveScoreFile() {
    Memcpy(62, (uint16_t)(p.A("_gSaveGameFile") + SAVE_ACHIEVEMENTS), p.A("_gAchievements"), ACHIEVEMENT_BYTE_COUNT);
    SaveFileAt(20, p.Def("LOADER_HIGH_SCORES"), p.A("_gSaveGameFile"));
    p.V("_gAchievementsChanged") = 0;
    p.Cycles(2 + 4 + 6);
}

// The callers' jsr is theirs
void Outro::PlayFlipClick() {
    uint8_t &flip = p.V("_flip");
    p.Cycles(12 + (flip ? 11 : 12));
    if (flip) { PlaySound(10, p.A("_KeyClickLData")); p.Cycles(3); }
    else PlaySound(10, p.A("_KeyClickHData"));
    flip = (uint8_t)(1 - flip);
    p.Cycles(12 + 31);
}

// "1:59:39": the bonus counts each digit of the remaining time down, see TimeBonusInfoTable (his data: 1800 per hour,
// 300 per 10 minutes, 30 per minute, 5 per 10 seconds, 1 per second)
void Outro::ApplyTimeBonus() {
    p.Cycles(Enter(2));
    uint16_t timeBonusInfoPtr = p.A("_TimeBonusInfoTable");
    const uint16_t ptrTimeString = p.VW("_ptrTimeString");
    const uint16_t scoreLine = 0xBB80 + 16 * 40 + 1;

    // Show the score in yellow to move the attention to it
    WaitFrames(20, 50);
    Sprintf(86, scoreLine, p.A("_gTextBaseScore"), {3, p.VW("_gScore")});
    WaitFrames(10, 50);

    p.Cycles(12);
    if (p.V("_gGameOverCondition") == e_SCORE_SOLVED_THE_CASE) {
        p.Cycles(4);                                        // (his beq crosses from page $1E to $1F: 4)
        // Add the time as bonus points (half a point per remaining second)
        for (;;) {
            // (char offset: sign-extended; the digit compared as a signed char)
            const int8_t offset = (int8_t)M((uint16_t)(timeBonusInfoPtr + 2));
            const uint16_t digitAddress = (uint16_t)(ptrTimeString + offset);
            uint8_t &digit = M(digitAddress);
            p.Cycles(36 + (offset >= 0 ? 3 : 4) + 37 + ((int8_t)digit >= 0 ? 3 : 4) + 13 + 3);
            if ((int8_t)digit > '0') {
                p.Cycles(2 + 8 + (offset >= 0 ? 3 : 4) + 37 + ((int8_t)digit >= 0 ? 3 : 4) + 6 + (digit ? 3 : 2 + 5) + 48 +
                         PageCross(timeBonusInfoPtr, 1) + 6);
                digit--;
                p.SetVW("_gScore", (uint16_t)(p.VW("_gScore") + p.m.W(timeBonusInfoPtr)));
                PlayFlipClick();
                WaitFrames(10, 5);
                p.Cycles(3);
            } else {
                p.Cycles(3 + 18);
                timeBonusInfoPtr += 3;
            }
            Sprintf(86, scoreLine, p.A("_gTextBaseScore"), {3, p.VW("_gScore")});
            p.Cycles(14 + PageCross(timeBonusInfoPtr, 1));
            if (!p.m.W(timeBonusInfoPtr)) { p.Cycles(3 + 3); break; }
            p.Cycles(2 + 3);
        }
    } else {
        p.Cycles(2 + 3);
        Sprintf(78, 0xBB80 + 40 * 24, p.A("_gTextNoTimeBonus"), {1, 0});
        WaitFrames(10, 50 * 2);
    }

    // Erase the remaining time
    Memset(66, ptrTimeString, 32, 7);
    WaitFrames(10, 50 * 2);
    p.Cycles(Leave(2));
}

void Outro::ApplyMonkeyKingBonus() {
    p.Cycles(Enter(3));
    // Select the highest of the two possible scores
    const uint16_t slow = p.VW("_gMonkeyKingSlowSessionBest"), fast = p.VW("_gMonkeyKingFastSessionBest");
    uint16_t bonus_score = slow > fast ? slow : fast;
    p.Cycles(slow > fast ? 16 + 2 + 17 : 16 + 3 + 14);
    p.Cycles(18);
    if (!bonus_score) { p.Cycles(2 + 3 + Leave(3)); return; }
    p.Cycles(3 + 13);
    for (;;) {
        // while (bonus_score)
        p.Cycles(6);
        if (!bonus_score) break;
        p.Cycles(2 + 3);
        Sprintf(84, 0xBB80 + 40 * 24, p.A("_gTextMonkeyBonus"), {5, bonus_score});
        p.Cycles(2 + 6);
        PlayFlipClick();
        WaitFrames(10, 5);
        const uint16_t decount = bonus_score > 10 ? 10 : 1;
        p.Cycles(bonus_score > 10 ? 10 + 2 + 10 + 3 : 10 + 3 + 10);
        bonus_score = (uint16_t)(bonus_score - decount);
        p.SetVW("_gScore", (uint16_t)(p.VW("_gScore") + decount));
        Sprintf(157, 0xBB80 + 16 * 40 + 1, p.A("_gTextBaseScore"), {3, p.VW("_gScore")});
    }
    p.Cycles(3 + Leave(3));
}

// gSaveGameFile.achievements = the achievements from the disk, gAchievements = the ones unlocked now
void Outro::ShowNewAchievements() {
    static_assert(ACHIEVEMENT_COUNT_ == 50, "his loop counts 50 achievements");
    p.Cycles(Enter(6) + 34);
    int unlockedCount = 0;
    int achievementDelay = 70;
    uint8_t achievementOffset = 0;
    uint8_t achievementMask = 1;
    const uint16_t saved = (uint16_t)(p.A("_gSaveGameFile") + SAVE_ACHIEVEMENTS);
    for (int entry = 0; entry < ACHIEVEMENT_COUNT_; entry++) {
        const uint16_t messagePointer = (uint16_t)(p.A("_AchievementMessages") + entry * 2);
        const uint16_t achievementMessage = p.m.W(messagePointer);
        p.Cycles(70 + PageCross(messagePointer, 1));
        if (achievementMask == 0) {
            p.Cycles(2 + 22);
            achievementMask = 1;
            achievementOffset++;
        } else {
            p.Cycles(3);
        }
        // Is it unlocked?
        const uint8_t achievementByte = p.V("_gAchievements", achievementOffset) & achievementMask;
        p.Cycles(50);
        if (achievementByte) {
            unlockedCount++;
            p.Cycles(3 + 5 + ((unlockedCount & 0xFF) ? 3 : 2 + 5) + 64);
            // Is it a new unlock (ie: not unlocked in the save game)
            if (achievementByte & ~M((uint16_t)(saved + achievementOffset))) {
                p.Cycles(3);
                M((uint16_t)(saved + achievementOffset)) |= achievementMask;
                p.V("_gAchievementsChanged") = 1;
                Sprintf(170, 0xBB80 + 40 * 24, p.A("_gTextNewAchievement"), {5, 3, achievementMessage, 0});
                p.Cycles(2 + 6);
                PlayFlipClick();
                WaitFrames(30, (uint16_t)(1 + achievementDelay));
                p.Cycles(10 + 3);
                if (achievementDelay > 10) {
                    p.Cycles(2 + 18);
                    achievementDelay -= 3;
                } else {
                    p.Cycles(3);
                }
            } else {
                p.Cycles(2 + 3);
            }
        } else {
            p.Cycles(2 + 3);
        }
        achievementMask = (uint8_t)(achievementMask << 1);
        p.Cycles(17 + 5 + 3 + 10 + 3 + (entry + 1 < ACHIEVEMENT_COUNT_ ? 2 + 3 : 3));
    }

    p.Cycles(6);
    if (unlockedCount) {
        p.Cycles(3);
        Memset(60, 0xBB80 + 40 * 25, 0, 40);   // Clear the background before printing the text line to avoid having garbage on the right side
        const int16_t product = (int16_t)(unlockedCount * 100);
        p.Cycles(62 + 6 + Mul16iCycles((int16_t)unlockedCount, 100) + 28 + 6 + Div16iCycles(product, ACHIEVEMENT_COUNT_, p.A("div16u")));
        Sprintf(30, 0xBB80 + 40 * 25, p.A("_Text_AchievementCount"), {product / ACHIEVEMENT_COUNT_});
        WaitFrames(10, 50 * 3);
    } else {
        p.Cycles(2 + 3);
    }

    // Erase the achievements before proceeding to asking the player name
    Memset(62, 0xBB80 + 40 * 24, 32, 40 * 2);
    WaitFrames(10, 50 * 1);
    p.Cycles(Leave(6));
}

// display.s's SetKeyboardLayout's time (kernel): the layout's seven keys pushed and popped into the mapping table
static int SetKeyboardLayoutCycles(Port &p) {
    const uint8_t layout = p.V("_gKeyboardLayout");
    const int x = layout == 1 ? 0 : layout == 2 ? 14 : 7;
    int c = layout == 1 ? 4 + 2 + 3 + 2 : layout == 2 ? 4 + 2 + 2 + 2 + 3 + 2 + 3 : 4 + 2 + 2 + 2 + 2 + 2 + 3;
    c += 2;
    const uint16_t table = p.A("KeyboardLayoutAzerty");
    for (int i = 0; i < 7; i++) c += 4 + PageCross(table, x + i) + 2 + 3 + 2 + (i < 6 ? 3 : 2);
    c += 2 + 7 * 18 - 1 + 6;
    return c;
}

void Outro::HandleHighScore() {
    p.Cycles(Enter(6));
    uint16_t ptrScore = p.A("_gHighScores");
    const uint16_t file = p.A("_gSaveGameFile");

    // Load the highscores from the disk
    LoadFileAt(30, p.Def("LOADER_HIGH_SCORES"), file);

    // Check the minigame highscore. (Sic: "!best == saved" compares the saved score with 0 or 1 -- his precedence;
    // kept as it is: the saved Monkey King scores only change when that odd test passes.)
    const uint16_t slowBest = p.VW("_gMonkeyKingSlowBestScoreBCD"), fastBest = p.VW("_gMonkeyKingFastBestScoreBCD");
    p.Cycles(slowBest ? 19 : 23);
    if ((uint16_t)(slowBest ? 0 : 1) == p.m.W((uint16_t)(file + SAVE_MONKEY_SLOW))) {
        p.Cycles(34 + 22);
        p.m.SetW((uint16_t)(file + SAVE_MONKEY_SLOW), slowBest);
        p.V("_gAchievementsChanged") = 1;
    } else {
        p.Cycles(35);
    }
    p.Cycles(fastBest ? 19 : 24);                           // (here his beq crosses from page $23 to $24: 4)
    if ((uint16_t)(fastBest ? 0 : 1) == p.m.W((uint16_t)(file + SAVE_MONKEY_FAST))) {
        p.Cycles(34 + 22);
        p.m.SetW((uint16_t)(file + SAVE_MONKEY_FAST), fastBest);
        p.V("_gAchievementsChanged") = 1;
    } else {
        p.Cycles(35);
    }

    // Show a congratulation/failure message related to their actual ending condition
    p.V("_gPrintWidth") = 40;
    p.V("_gPrintTerminator") = 0;
    const uint16_t messagePointer = (uint16_t)(p.A("_gScoreConditionsArray") + p.V("_gGameOverCondition") * 2);
    PrintStringAt(81 + PageCross(messagePointer, 1), p.m.W(messagePointer), 0xBB80 + 40 * 18);

    p.Cycles(2 + 6);
    ApplyTimeBonus();
    p.Cycles(2 + 6);
    ApplyMonkeyKingBonus();

    // If the player got a cumulated score of 10000 or more, they get an achievement for it
    p.Cycles(12 + 3);
    if (S16(p.VW("_gScore")) > 9999) { p.Cycles(2); UnlockAchievement(5, ACHIEVEMENT_OVER_9999); }
    else p.Cycles(3);
    p.Cycles(2 + 6);
    ShowNewAchievements();

    p.Cycles(8);
    for (int entry = 0; entry < SCORE_COUNT; entry++) {
        // Check if our score is higher than the next one in the list
        const int16_t score = S16((uint16_t)(p.m.W((uint16_t)(ptrScore + ENTRY_SCORE)) - 32768));
        const int diff = (int)score - (int)S16(p.VW("_gScore"));
        const bool overflow = diff < -32768 || diff > 32767;
        p.Cycles(64 + PageCross(ptrScore, 1) + (overflow ? 2 + 2 : 3));
        if (S16(p.VW("_gScore")) > score) {
            p.Cycles(3 + 13);
            // First, we scroll down the rest, but since we don't have "memmov" we need to manually start from the end
            // else the result will be corrupted because of overwrites.
            uint16_t ptrScoreCopy = (uint16_t)(p.A("_gHighScores") + (SCORE_COUNT - 1) * ENTRY_SIZE);
            for (;;) {
                p.Cycles(36);
                if (!(ptrScoreCopy > ptrScore)) { p.Cycles(2); break; }
                p.Cycles(4 + 78);                           // (his bcc back crosses from page $25 to $24: 4)
                ptrScoreCopy -= ENTRY_SIZE;
                // his self-modified copy loop: lda src,x / sta dst,x / inx / cpx #19 / bne
                int c = 0;
                for (int i = 0; i < ENTRY_SIZE; i++) {
                    M((uint16_t)(ptrScoreCopy + ENTRY_SIZE + i)) = M((uint16_t)(ptrScoreCopy + i));
                    c += 4 + PageCross(ptrScoreCopy, i) + 5 + 2 + 2 + (i + 1 < ENTRY_SIZE ? 3 : 2);
                }
                p.Cycles(c);
            }

            // Ask the player their name
            p.SetVW("_gStatusMessageLocation", 0xBB80 + 40 * 25);
            p.Cycles(10 + 2 + 6 + SetKeyboardLayoutCycles(p));
            p.SetKeyboardLayout();
            p.Cycles(2 + 6);
            PrintKeyboardMenu();
            p.Cycles(2 + 6);
            p.WaitReleasedKey();

            const uint8_t inputPos = p.V("_gInputBufferPos");
            p.m.SetW((uint16_t)(ptrScore + ENTRY_SCORE), (uint16_t)(p.VW("_gScore") + 32768));
            M((uint16_t)(ptrScore + ENTRY_CONDITION)) = p.V("_gGameOverCondition");   // Need to get that from the game
            // (player_score is left as the entry that was there had it: his code does not set it)
            Memset(156, (uint16_t)(ptrScore + ENTRY_NAME), ' ', NAME_SIZE);              // Fill the entry with spaces
            // Force the name to the right to be formatted like the rest of the default scores
            Memcpy(114, (uint16_t)(ptrScore + ENTRY_NAME + NAME_SIZE - inputPos), p.A("_gInputBuffer"), inputPos);

            // This is a highscore
            UnlockAchievement(5, ACHIEVEMENT_GOT_A_HIGHSCORE);
            p.Cycles(6);
            if (entry == 0) {
                // Which also happens to be the best score
                p.Cycles(2);
                UnlockAchievement(5, ACHIEVEMENT_GOT_THE_BEST_SCORE);
            } else {
                p.Cycles(3);
            }

            // Save back the highscores in the slot
            p.V("_gAchievementsChanged") = 1;
            p.Cycles(2 + 4 + Leave(6));
            return;
        }
        p.Cycles(2 + 3 + 18 + 5 + 3 + 10 + 3);
        ptrScore += ENTRY_SIZE;
        if (entry + 1 < SCORE_COUNT) p.Cycles(2 + 3);
        else p.Cycles(3);
    }
    p.Cycles(Leave(6));
}

// Waits a number of frames while watching the keys: 1 as soon as SPACE or RETURN comes (any other key is dropped).
// The caller's jsr is the caller's.
bool Outro::Wait(int frameCount) {
    p.Cycles(Enter(2) + 23);
    for (;;) {
        p.Cycles(36);                                       // while (frameCount--)
        if (!frameCount--) { p.Cycles(2 + 2 + 2 + Leave(2)); return false; }
        p.Cycles(3 + 2);
        p.WaitIRQ();                                        // jsr _VSync
        p.Cycles(2);
        const uint8_t k = p.ReadKey();
        p.Cycles(38);                                       // k=ReadKey(); its compare with KEY_RETURN
        if (k == KEY_RETURN) {
            p.Cycles(3);
        } else {
            p.Cycles(2 + 13);
            if (k != ' ') { p.Cycles(3); continue; }
            p.Cycles(2);
        }
        WaitFrames(10, 4);
        p.Cycles(2 + 2 + Leave(2));
        return true;
    }
}

// One page of the credits: the text drawn in TextBuffer, wiped in column by column, held, wiped out the same way.
// The caller's arguments and jsr are the caller's.
bool Outro::DisplayText(uint16_t text, int delay) {
    Trace("DisplayText");
    p.Cycles(Enter(5));
    uint16_t screenPtr = 0xBB80 + 40 * 16;
    uint16_t sourcePtr = p.A("_TextBuffer");

    Memset(82, sourcePtr, ' ', 40 * 12);          // erase the bottom part of the screen
    Memcpy(66, screenPtr, sourcePtr, 40 * 12);    // Force erase the screen in case there was still something there

    p.V("_gPrintWidth") = 40;
    p.V("_gPrintTerminator") = TEXT_END;
    PrintStringAt(47, text, sourcePtr);

    // Appear: per row his mul16i(y,40), the two pointers, the byte; per column the pointers moved, then Wait(1)
    p.Cycles(8);
    for (int x = 0; x < 40; x++) {
        int c = 8;
        for (int y = 0; y < 12; y++) {
            M((uint16_t)(screenPtr + y * 40)) = M((uint16_t)(sourcePtr + y * 40));
            c += 22 + 6 + Mul16iCycles((int16_t)y, 40) + 59 + (y < 11 ? 24 : 23);
        }
        screenPtr++;
        sourcePtr++;
        c += 5 + ((screenPtr & 0xFF) ? 3 : 2 + 5) + 5 + ((sourcePtr & 0xFF) ? 3 : 2 + 5) + 28;
        p.Cycles(c);
        const bool skip = Wait(1);
        p.Cycles(12);
        if (skip) { p.Cycles(2 + 2 + 2 + Leave(5)); return true; }
        p.Cycles(3 + (x + 1 < 40 ? 26 : 24));
    }

    // Wait a bit (a SPACE or RETURN here only cuts the wait short: his code ignores what Wait returns)
    p.Cycles(38);
    Wait(delay);
    p.Cycles(8);

    // Disappear
    for (int x = 0; x < 40; x++) {
        screenPtr--;
        sourcePtr--;
        int c = 44;
        for (int y = 0; y < 12; y++) {
            M((uint16_t)(screenPtr + y * 40)) = ' ';
            // (the row loop's bmi back jumps from page $28 to page $27: taken, it costs 4)
            c += 22 + 6 + Mul16iCycles((int16_t)y, 40) + 36 + (y < 11 ? 25 : 23);
        }
        p.Cycles(c + 28);
        const bool skip = Wait(1);
        p.Cycles(12);
        if (skip) { p.Cycles(2 + 2 + 2 + Leave(5)); return true; }
        p.Cycles(3 + (x + 1 < 40 ? 26 : 24 + 2 + 2));
    }
    p.Cycles(Leave(5));
    return false;
}

// kernel_main.s _System_InstallIRQ_SimpleVbl's time (sei, the old vectors kept, the new ones set, the counters, cli)
static const int INSTALL_IRQ_CYCLES = 88;
// _System_RestoreIRQ_SimpleVbl: sei, the vectors back, cli, rts
static const int RESTORE_IRQ_CYCLES = 34;

// audio.s _StartMusic's time (jsr not included): the header walked to the patterns, the player patched
static int StartMusicCycles(Port &p, uint16_t music) {
    if (!p.V("_gMusicEnabled")) return 4 + 3 + 6;
    int c = 4 + 2 + 2 + 4 + 4 + 3 + 3 + 3 + 3 + 2 + 5 + PageCross(music, 1) + 3 + 2 + 3 + 2 + 3 + 3 + 2 + 3;
    uint8_t count = p.M((uint16_t)(music + 1));
    for (;;) {
        c += 2 + 3 + 2 + 3 + 3 + 2 + 3 + 3 + 2 + 2;         // the next header entry; lda ACCA sec sbc #3
        const bool borrow = count < 3;
        count = (uint8_t)(count - 3);
        if (!count) { c += 3; break; }
        c += 2 + 3;
        if (!borrow) { c += 3; continue; }
        c += 2;
        break;
    }
    return c + 46 + 6;
}

void Outro::Main() {
    Trace("Main");
    // Install the 50hz IRQ
    p.Cycles(2 + 6 + INSTALL_IRQ_CYCLES);
    p.System_InstallIRQ_SimpleVbl();

    p.V("_OsdkJoystickType") = p.V("_gJoystickType");
    p.Cycles(10);
    joystick_type_select();

    // We need to preload all the images before we start the music
    LoadFileAt(20, p.Def("OUTRO_PICTURE_DESK"), p.A("_ImageBuffer"));                // Load the desk picture
    LoadFileAt(20, p.Def("OUTRO_SPRITE_DESK"), p.A("_SecondImageBuffer"));           // Paper + glass of whisky
    LoadFileAt(20, p.Def("OUTRO_SPRITE_PHOTOS"), p.A("_ThirdImageBuffer"));          // Photos + glass of whisky
    LoadFileAt(20, p.Def("LOADER_MUSIC_TYPEWRITER"), p.A("_TypewriterMusic"));

    Memset(62, 0xBB80 + 40 * 16 + 15, 16 + 0, 10);     // Erase the bottom \/ of the arrow block
    BlitBufferToHiresWindow();                          // Show the empty desk

    p.SetVW("_gSpritBasePointer", p.A("_SecondImageBuffer"));
    p.Cycles(12);

    AddSprite(28, 92, 40, 0, 35 * 40 + 6);          // Add the letter
    AddSprite(10, 62, 40, 30, 61 * 40 + 30);        // Add the glass of whisky
    BlitBufferToHiresWindow();

    // Ask the name
    p.Cycles(2);
    p.ResetInput();

    p.Cycles(2 + 6);
    HandleHighScore();

    p.Cycles(9);
    if (p.V("_gAchievementsChanged")) {
        // Save back the highscores in the slot
        p.Cycles(2 + 6);
        SaveScoreFile();
    } else {
        p.Cycles(1);
    }

    // Just to let the last click sound to keep playing
    WaitFrames(10, 4);

    AddSprite(10, 55, 40, 63 * 40 + 30, 5 * 40 + 1);   // Add the Polaroid camera
    BlitBufferToHiresWindow();

    // Now we start the typewriter music
    p.V("_Psgmixer") = 255;
    const uint16_t music = p.A("_TypewriterMusic");
    p.SetVW("_param0", music);                          // common.h PlayMusic: param0.ptr=music; MusicMixerMask=mixer
    p.V("_MusicMixerMask") = 0 + 2 + 4 + 0 + 16 + 32;
    p.Cycles(21 + 6 + StartMusicCycles(p, music));
    p.StartMusic(0 + 2 + 4 + 0 + 16 + 32, music);

    // Each page: its call (42 cycles of arguments and the jsr), then the test of what it returned: on (15) or out
    // to the end (17; the last page's test is the other way round: 14 on, 15 out)
    auto page = [&](uint16_t text, int delay) {
        p.Cycles(42 + 6);
        const bool skip = DisplayText(text, delay);
        p.Cycles(skip ? 17 : 15);
        return skip;
    };
    bool skipped = false;
    do {
        // =============================== Thank you ===============================
        p.SetVW("_gSpritBasePointer", p.A("_ThirdImageBuffer"));
        p.Cycles(12);
        if (page(p.A("_gTextThanks"), 50 * 5)) { skipped = true; break; }

        AddSprite(17, 75, 20, 0, 37 * 40 + 20);                 // Add the first photo hidden behind the glass
        AddSprite(10, 62, 20, 152 * 20 + 10, 61 * 40 + 30);     // Add the glass of whisky on top of the glass
        BlitBufferToHiresWindow();

        // =============================== Credits ===============================
        if (page(p.A("_gTextCredits"), 50 * 8)) { skipped = true; break; }

        AddSprite(17, 75, 20, 20 * 76, 56 * 40 + 13);           // Add the second photo
        BlitBufferToHiresWindow();

        // =============================== Additional Credits ===============================
        if (page(p.A("_gTextAdditionalCredits"), 50 * 8)) { skipped = true; break; }

        AddSprite(10, 25, 20, 20 * 213, 84 * 40 + 30);          // Lower the glass content
        BlitBufferToHiresWindow();

        // =============================== About the game ===============================
        if (page(p.A("_gTextGameDescription"), 50 * 12)) { skipped = true; break; }

        AddSprite(10, 61, 20, 20 * 152, 48 * 40 + 16);          // Add the third photo (Missing girl)
        p.Cycles(11);
        if (p.V("_gGameOverCondition") == e_SCORE_SOLVED_THE_CASE) {
            AddSprite(10, 14, 20, 20 * 258, (45 + 48) * 40 + 16);   // Patch the image with "Rescued" if the player actually won
        } else {
            p.Cycles(1);
        }
        AddSprite(10, 22, 20, 20 * 215 + 10, 88 * 40 + 30);     // Lower the glass content even more
        BlitBufferToHiresWindow();

        // =============================== External Information ===============================
        if (page(p.A("_gTextExternalInformation"), 50 * 12)) { skipped = true; break; }

        AddSprite(10, 20, 20, 20 * 238, 92 * 40 + 30);          // Lower the glass content even more
        BlitBufferToHiresWindow();

        // =============================== Greetings ===============================
        p.Cycles(42 + 6);
        if (DisplayText(p.A("_gTextGreetings"), 50 * 16)) { p.Cycles(15); skipped = true; break; }
        p.Cycles(14);

        AddSprite(10, 17, 20, 20 * 238 + 10, 96 * 40 + 30);     // Lower the glass content even more
        BlitBufferToHiresWindow();
    } while (false);

    if (!skipped) {
        UnlockAchievement(5, ACHIEVEMENT_WATCHED_THE_OUTRO);
        p.Cycles(9);
        if (p.V("_gAchievementsChanged")) {
            // Save back the highscores in the slot
            p.Cycles(2 + 6);
            SaveScoreFile();
        } else {
            p.Cycles(1);
        }
    }

    // EndCredits:
    Memset(62, 0xBB80 + 40 * 16, ' ', 40 * 12);        // erase the bottom part of the screen

    Memset(60, p.A("_ImageBuffer"), 64, 40 * 128);     // Erase the image in the view
    BlitBufferToHiresWindowNoFrameNoArrows();

    p.Cycles(2 + 6 + RESTORE_IRQ_CYCLES);
    p.System_RestoreIRQ_SimpleVbl();
    // _ByteStreamCommand_STOP_MUSIC (_EndMusic): the mixer mask, the loop index, the player patched off, jmp
    // _PsgStopSound (the volumes to 0, an update asked)
    p.Cycles(2 + 6 + 2 + 4 + 4 + 2 + 4 + 3 + 2 + 3 + 3 + 3 + 2 + 4 + 6);
    p.StopMusic();
    // audio.s _PsgStopSoundAndForceUpdate: the music lets go of its channels, _PsgStopSound, then it falls into
    // SoundUpdate50hz, which writes the AY at once. The update's time is the audio port's count of it (psgCycle), as
    // in the splash.
    p.Cycles(2 + 6);
    const int psgBefore = p.psgCycle;
    p.PsgStopSoundAndForceUpdate();
    const int update = std::max(0, p.psgCycle - psgBefore - (2 + 4 + 6));
    p.Cycles(2 + 4 + 6 + 2 + 3 + 3 + 3 + 2 + 4 + 6 + update);

    // Quit and return to the intro (his main jumps to the loader, which loads and runs it)
    p.Cycles(20 + 3);
    Trace("InitializeFileAt");
    p.InitializeFileAt(p.Def("LOADER_INTRO_PROGRAM"));
}

// ==== display_basic.s _PrintStringInternal =============================================================================
// His text printer, with his exact 6502 time, its screen stores made at their cycle (the Port's printer makes them all
// at once). The string at _param0 printed at _gPrintAddress + _gPrintPos, word-wrapped at _gPrintWidth: per
// space, carriage return, prefix mark, highlight mark, and per word its length scan, the fit test (and the wrap), the
// pending spaces, its characters. The terminator and the width are the operands his code patches (they live at
// _gPrintTerminator and _gPrintWidth). From its entry to its rts; the caller's jsr not included.
void Outro::PrintStringInternal() {
    const uint8_t width = p.V("_gPrintWidth");
    const bool removePrefix = p.V("_gPrintRemovePrefix") != 0, showHighlights = p.V("_gShowHighlights") != 0;
    uint8_t &terminator = p.V("_gPrintTerminator"), &quitIfSpace = p.V("_gPrintQuitIfSpace");
    uint8_t &isHighlighted = p.V("_isHighlighted"), &spaceCounter = p.V("_spaceCounter");
    uint8_t &wasTruncated = p.V("_wasTruncated"), &lineTruncated = p.V("_gPrintLineTruncated");
    uint8_t &lastCharacter = p.V("_lastCharacter"), &lengthFixing = p.V("_lengthFixing");
    uint8_t &pos = p.V("_gPrintPos"), &posStart = p.V("_gPrintPosStart");
    const uint16_t psi = p.A("_PrintStringInternal");
    // His beq space ($0EFA) and beq carriage_return ($0EFE) jump from page $0E to page $0F: taken, 4 cycles each, as
    // Oricutron counts a taken branch (the page of the branch's opcode against the target's)
    const int spaceBranch = 3 + ((((psi + 0x25) ^ (psi + 0x4A)) & 0xFF00) ? 1 : 0);
    const int crBranch = 3 + ((((psi + 0x29) ^ (psi + 0x58)) & 0xFF00) ? 1 : 0);
    int c = 0;
    auto param0 = [&]() { return p.VW("_param0"); };
    // jsr _IncrementParam0: inc _param0, bne skip (inc _param0+1), rts
    auto increment = [&]() {
        const uint16_t s = (uint16_t)(param0() + 1);
        p.SetVW("_param0", s);
        c += 6 + 5 + ((s & 0xFF) ? 3 : 2 + 5) + 6;
    };
    // jsr _Add40ToPrintAddress
    auto add40 = [&]() {
        p.SetVW("_gPrintAddress", (uint16_t)(p.VW("_gPrintAddress") + 40));
        c += 6 + 24;
    };
    // one sta (_gPrintAddress),y with y = _gPrintPos, made at its cycle
    auto store = [&](uint8_t v) {
        c += 6;
        p.Cycles(c);
        c = 0;
        M((uint16_t)(p.VW("_gPrintAddress") + pos)) = v;
    };
    // jsr _PrintSpacesIfAny: the pending spaces printed, unless the line was just wrapped
    auto spacesIfAny = [&]() {
        c += 6 + 4;                                         // jsr, ldx _spaceCounter
        if (!spaceCounter) { c += 3 + 6; return; }
        c += 2 + 4;                                         // beq, lda _wasTruncated
        if (wasTruncated) {
            c += 3;
        } else {
            c += 2 + 2 + 3;                                 // bne, lda #' ', ldy _gPrintPos
            uint8_t x = spaceCounter;
            do {
                store(' ');
                pos++;
                c += 2 + 2 + (x != 1 ? 3 : 2);              // iny dex bne
            } while (--x);
            c += 3;                                         // sty _gPrintPos
        }
        spaceCounter = 0;
        c += 2 + 4 + 6;                                     // lda #0 sta _spaceCounter rts
    };
    auto abort = [&]() {
        terminator = 0;
        quitIfSpace = 0;
        c += 2 + 4 + 4 + 6;
        p.Cycles(c);
    };
    c += 4;                                                 // lda _gPrintRemovePrefix
    if (removePrefix) {
        // jsr _MovePointerToAfterPrefixIfFound: _param0 moved to the '$' if the string has one
        c += 2 + 6 + 2;
        const uint16_t s = param0();
        for (uint8_t y = 0;; y++) {
            const uint8_t a = M((uint16_t)(s + y));
            c += 5 + PageCross(s, y);
            if (!a) { c += 3 + 6; break; }
            c += 2 + 2;
            if (a == '$') {
                c += 3 + 2 + 2 + 3 + 3 + 3 + 2 + 3 + 6;
                p.SetVW("_param0", (uint16_t)(s + y));
                break;
            }
            c += 2 + 2 + 3;
        }
    } else {
        c += 3;
    }
    // the resets, _gPrintPosStart
    isHighlighted = 0; spaceCounter = 0; wasTruncated = 0; lineTruncated = 0; lastCharacter = 0;
    posStart = pos;
    c += 2 + 4 + 4 + 4 + 3 + 4 + 3 + 3;
    for (;;) {
        lengthFixing = 0;
        const uint16_t s = param0();
        const uint8_t a = M(s);
        c += 2 + 4 + 5 + 2;                                 // loop: ldy sty lda (_param0),y cmp #' '
        bool space = false;
        if (a == ' ') {
            c += spaceBranch;
            space = true;
        } else {
            c += 2 + 2;                                     // cmp #TEXT_CRLF
            if (a == TEXT_CRLF) {
                c += crBranch + 2 + 4 + 3;                  // beq, lda #0, sta _wasTruncated, sta _gPrintPos
                wasTruncated = 0;
                pos = 0;
                add40();
                increment();
                c += 3;
                continue;
            }
            c += 2 + 2;                                     // cmp #'_'
            if (a == '_') {
                c += 3 + 6;                                 // highlighter_character: inc _lengthFixing
                lengthFixing = 1;
            } else {
                c += 2 + 2;                                 // cmp #'$'
                if (a == '$') {
                    c += 3 + 2 + 4;                         // lda #' ' ldx _gPrintRemovePrefix
                    if (removePrefix) {
                        c += 2 + 3 + 3;                     // active_suffix: the position back to the start
                        pos = posStart;
                        increment();
                        c += 3;
                        continue;
                    }
                    c += 3 + 4 + 2;                         // space_except_after_apostrophe: ldx cpx
                    if (lastCharacter == '\'') { c += 3; increment(); c += 3; continue; }
                    c += 2;
                    space = true;
                } else {
                    c += 2 + 2;                             // cmp #terminator, bne normal_character
                    if (a == terminator) {
                        c += 2;                             // quit
                        spacesIfAny();
                        abort();
                        return;
                    }
                    c += 3;
                }
            }
        }
        if (space) {
            spaceCounter++;
            c += 6 + 4;                                     // inc _spaceCounter, lda _gPrintQuitIfSpace
            if (quitIfSpace) { c += 3; abort(); return; }
            c += 2;
            increment();
            c += 3;
            continue;
        }
        // normal_character: the word's length (its '_' counted in _lengthFixing)
        uint8_t y = 1;
        c += 2;
        for (;;) {
            const uint8_t w = M((uint16_t)(s + y));
            c += 5 + PageCross(s, y) + 4;                   // lda (_param0),y cmp _gPrintTerminator
            if (w == terminator) { c += 3; break; }
            c += 2 + 2;
            if (w == ' ') { c += 3; break; }
            c += 2 + 2;
            if (w == '$') { c += 3; break; }
            c += 2 + 2;
            if (w == TEXT_CRLF) { c += 3; break; }
            c += 2 + 2;
            if (w == '_') { c += 2 + 6; lengthFixing++; } else c += 3;
            c += 2;                                         // iny
            if (!++y) { c += 2; break; }
            c += 3;
        }
        const uint8_t length = y;
        // Does it fit? tya tax sec sbc clc adc adc cmp: his signed (bmi) test, the first add's carry in the second
        c += 2 + 2 + 2 + 4 + 2 + 3 + 4 + 2;
        const unsigned first = (uint8_t)(length - lengthFixing) + pos;
        const uint8_t end = (uint8_t)((first & 0xFF) + spaceCounter + (first > 0xFF ? 1 : 0));
        const uint8_t diff = (uint8_t)(end - width);
        if (diff & 0x80) {
            c += 3;
        } else if (!diff) {
            c += 2 + 3;
        } else {
            c += 2 + 2 + 2 + 4 + 3 + 2 + 3;                 // the wrap
            wasTruncated = 1;
            lineTruncated = 1;
            pos = 0;
            add40();
        }
        p.V("tmp0") = length;                               // stx tmp0
        c += 3;
        spacesIfAny();
        c += 3;                                             // ldx tmp0
        // loop_print_word: the word (a 256-character word prints 256: dex from 0)
        uint8_t x = length;
        do {
            const uint8_t ch = M(param0());
            c += 2 + 5;                                     // ldy #0 lda (_param0),y
            increment();
            c += 2;                                         // cmp #'_'
            if (ch == '_') {
                c += 2 + 4;                                 // bne, lda _gShowHighlights
                if (showHighlights) { c += 2 + 4 + 2 + 4 + 3; isHighlighted ^= 0x80; }
                else c += 3 + 3;
            } else {
                c += 3 + 4 + 3;                             // bne, ora _isHighlighted, ldy _gPrintPos
                const uint8_t v = (uint8_t)(ch | isHighlighted);
                store(v);
                lastCharacter = v;
                pos++;
                c += 4 + 5;                                 // sta _lastCharacter, inc _gPrintPos
            }
            c += 2 + (x != 1 ? 3 : 2);                      // dex bne
        } while (--x);
        isHighlighted = 0;
        wasTruncated = 0;
        c += 2 + 4 + 4 + 3;                                 // lda sta sta jmp loop
    }
}

void OutroEntry(Port &p) {
    Outro o(p);
    o.OsdkStart();
    o.Main();
}

const RegisterModule outroModule({"LOADER_OUTRO_PROGRAM", "OutroProgram.o", "symbols_OutroProgram", MODULE_OUTRO, &OutroEntry});

}  // namespace

// (for Port::Run to call, like LinkSplashModule / LinkIntroModule: the linker then keeps this file, and its
// registration above, in the engine's link. Its declaration belongs in ENCPORT.H -- the lead's file.)
void LinkOutroModule();
void LinkOutroModule() {}

}  // namespace Encounter

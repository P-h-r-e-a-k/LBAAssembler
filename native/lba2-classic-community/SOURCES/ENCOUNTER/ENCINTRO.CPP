// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The intro: intro_main.c and intro_utils.s (intro_text.s's texts, intro_music.s, the tables and the pictures are his
// bytes in memory), routine by routine (registers itself as MODULE_INTRO). The attract mode turns its pages -- the
// title picture with its colour-cycled logo, the three pages of the manual, the leaderboard, the achievements and the
// private investigator's office scrolling into view -- until ESC (or UP/DOWN); then the typewriter types his story on
// its sheet of paper, and on to the game.
//
// 6502 time, as in the splash (ENCSPLASH.CPP): every routine charges Port::Cycles() with the cycles of his code, path
// by path; where the screen changes, a store is made before the cycles of the instruction that makes it are charged
// (an interrupt can only come between instructions, and the store is then already on screen). His C was compiled by
// lcc65 into IntroProgram.o: the counts of its compiled code come from that binary, block by block (a branch counted
// not taken, then +1 when taken, +1 more when it crosses a page). Every count was checked against a cycle-exact run
// of his own program (TESTING: E:\dump\TEMP\dec04\enc\intro\ref6502.py) event by event.
//
// Convention: a caller charges its JSR (in the cycles of its compiled block), the routine from its first instruction
// to its RTS; Port::WaitIRQ charges its own JSR.
#include "ENCPORT.H"
#include <cstdio>
#include <initializer_list>
#include <vector>

namespace Encounter {

// The kernel's and the OSDK library's routines with their 6502 time, shared with the splash (ENCSPLASH.CPP)
namespace SplashIntro {
void Trace(Port &p, const char *event);
void WaitIRQ(Port &p);
void WaitFrames(Port &p, uint16_t frames);
void System_InstallIRQ_SimpleVbl(Port &p);
void System_RestoreIRQ_SimpleVbl(Port &p);
void Memset(Port &p, uint16_t a, uint8_t v, uint16_t n);
void Memcpy(Port &p, uint16_t d, uint16_t s, uint16_t n);
void Hires(Port &p, uint8_t paper, uint8_t ink);
void Text(Port &p, uint8_t paper, uint8_t ink);
void PrintStringInternal(Port &p);
void PrintStringAt(Port &p, uint16_t message, uint16_t address);
uint8_t ReadKeyNoBounce(Port &p);
void joystick_type_select(Port &p);
void StartMusic(Port &p, uint8_t mixerMask, uint16_t music);
void EndMusic(Port &p);
void PsgStopSoundAndForceUpdate(Port &p);
void LoadFileAt(Port &p, int fileIndex, uint16_t addr);
void SaveFileAt(Port &p, int fileIndex, uint16_t addr);
void OsdkStart(Port &p, int module, uint16_t stack);
}   // namespace SplashIntro

namespace {

using namespace SplashIntro;

// intro.h
enum { INTRO_TITLE_PICTURE = 0, INTRO_USER_MANUAL_PAGE1 = 1, INTRO_LEADERBOARD = 2, INTRO_USER_MANUAL_PAGE2 = 3,
       INTRO_ACHIEVEMENTS = 4, INTRO_USER_MANUAL_PAGE3 = 5, INTRO_STORY = 6, INTRO_COUNT = 7 };
// score.h / game_enums.h
enum { SCORE_COUNT = 24, SCORE_ENTRY_SIZE = 19, SCORE_NAME = 4, SCORE_CONDITION = 2, SCORE_CONDITION_COUNT = 10 };
enum { SAVE_ACHIEVEMENTS = 469, SAVE_LAUNCH_COUNT = 503, ACHIEVEMENT_BYTES = 7, ACHIEVEMENTS = 50,
       WATCHED_THE_INTRO = 10 };
enum { OPCODE_AND_ABS_X = 0x3D, OPCODE_LDA_ABS_X = 0xBD };

// ==== the loader (loader_api.h): LoadFileUncompressedAt ==============================================================

// OSDK FilePack's LZ77 packer (filepack/sources/lz_pack.cpp: LZ77_Compress, its binary-tree matcher), which packed
// the pictures his intro keeps packed in memory. Natively the disk files are read unpacked; packing them again gives
// the bytes of his floppy, byte for byte (checked against FilePack's own output for the three pictures).
std::vector<uint8_t> Lz77Compress(const std::vector<uint8_t> &data) {
    enum { MAX_SIZE = 16, MAX_OFFSET = (1 << 12) + 1, ROOT = MAX_OFFSET, SEARCH_SIZE = MAX_SIZE + 1 };
    const int n = (int)data.size();
    std::vector<uint8_t> src(data);
    src.resize(n + 64, 0);                                   // the packer reads past the end: zeroes there
    struct Node { int s = -1, l = -1, p = -1, b = -1; };     // smaller / larger branch, parent, which branch of it
    std::vector<Node> tree(MAX_OFFSET + 3);
    auto T = [&](int i) -> Node & { return tree[(size_t)(i + 1)]; };   // T(-1): the dummy entry the C code writes into
    std::vector<uint8_t> out;
    int offsetSrc = 0, nbRec = 1, maskAt = 0, bestMatch = 0, bestNode = 0;
    uint8_t andValue = 0;
    while (offsetSrc + nbRec - 1 < n) {
        if (!andValue) {
            andValue = 1;
            maskAt = (int)out.size();
            out.push_back(0);
        }
        while (nbRec > 0) {
            const int numTree = offsetSrc % MAX_OFFSET;
            Node *cur = &T(numTree);
            if (cur->p >= 0) {                               // take the old string at this place out of the tree
                int branch;
                if (cur->s < 0 || cur->l < 0) {
                    branch = cur->l;
                    if (branch >= 0) {
                        T(branch).p = cur->p;
                        T(branch).b = cur->b;
                    } else {
                        branch = cur->s;
                        if (branch >= 0) {
                            T(branch).p = cur->p;
                            T(branch).b = cur->b;
                        } else {
                            branch = -1;
                        }
                    }
                } else {
                    branch = cur->s;
                    Node *dl = &T(branch);
                    if (dl->l < 0) {
                        cur->s = dl->s;
                    } else {
                        while (dl->l >= 0) {
                            branch = dl->l;
                            dl = &T(branch);
                        }
                        T(dl->p).l = dl->s;
                    }
                    T(dl->s).p = dl->p;
                    T(dl->s).b = dl->b;
                    dl->s = cur->s;
                    dl->l = cur->l;
                    T(dl->s).p = branch;
                    T(dl->l).p = branch;
                    dl->p = cur->p;
                    dl->b = cur->b;
                }
                if (!cur->b) T(cur->p).s = branch;
                else T(cur->p).l = branch;
            }
            cur->l = -1;
            cur->s = -1;
            int node = T(ROOT).s;
            if (node < 0) {
                T(numTree).p = ROOT;
                T(numTree).b = 0;
                T(ROOT).s = numTree;
                bestMatch = 0;
            } else {
                bestMatch = 2;
                bestNode = 0;
                for (;;) {
                    int i = numTree - node;
                    if (i < 0) i += MAX_OFFSET;
                    const int base = offsetSrc - i;
                    int si = 0;
                    while (src[(size_t)(base + si)] == src[(size_t)(offsetSrc + si)]) {
                        if (si == SEARCH_SIZE) break;
                        si++;
                    }
                    const int delta = src[(size_t)(base + si)] - src[(size_t)(offsetSrc + si)];
                    if (si == SEARCH_SIZE && !delta) {       // the same string: the new one replaces the old node
                        T(numTree) = T(node);
                        Node &nt = T(numTree);
                        if (!nt.b) T(nt.p).s = numTree;
                        else T(nt.p).l = numTree;
                        T(nt.s).p = numTree;
                        T(nt.l).p = numTree;
                        T(node).p = -1;
                        bestMatch = MAX_SIZE + 2;
                        bestNode = node;
                        break;
                    }
                    if (si > bestMatch) {
                        bestMatch = si;
                        bestNode = node;
                    }
                    if (delta >= 0) {
                        const int k = T(node).l;
                        if (k < 0) {
                            T(numTree).p = node;
                            T(node).l = numTree;
                            T(numTree).b = -1;
                            break;
                        }
                        node = k;
                    } else {
                        const int k = T(node).s;
                        if (k < 0) {
                            T(numTree).p = node;
                            T(node).s = numTree;
                            T(numTree).b = 0;
                            break;
                        }
                        node = k;
                    }
                }
            }
            if (--nbRec > 0) offsetSrc++;
        }
        nbRec = bestMatch;
        if (nbRec > 2 && offsetSrc + nbRec <= n) {           // a back reference: 4 bits of length, 12 of offset
            int i = (offsetSrc % MAX_OFFSET) - bestNode;
            if (i < 0) i += MAX_OFFSET;
            const int v = ((nbRec - 3) << 12) | (i - 1);
            out.push_back((uint8_t)v);
            out.push_back((uint8_t)(v >> 8));
        } else {                                             // a literal byte
            out[(size_t)maskAt] |= andValue;
            out.push_back(src[(size_t)offsetSrc]);
            nbRec = 1;
        }
        offsetSrc++;
        andValue = (uint8_t)(andValue << 1);
    }
    return out;
}

// _InitializeFileFromDirectory: the file's place on the floppy, for _LoadData (natively nothing to find)
void InitializeFileFromDirectory(Port &p, int fileIndex) {
    p.V("_LoaderEntryIndex") = (uint8_t)fileIndex;
    char event[32];
    snprintf(event, sizeof event, "I file%d", fileIndex);
    Trace(p, event);
}

// _LoadData with the file's packed size: its sectors as they are, the packed bytes, not unpacked. The drive's time as
// Port::LoadFileAt (Port::loadFrames).
void LoadData(Port &p, int fileIndex, uint16_t addr, int size) {
    p.SetVW("_LoaderAddressLow", addr);
    std::vector<uint8_t> keep(p.m.mem, p.m.mem + 65536), raw;
    const int rawSize = p.m.FileSize(fileIndex);
    if (rawSize > 0 && p.m.LoadFileAt(fileIndex, addr))
        for (int i = 0; i < rawSize; i++) raw.push_back(p.M((uint16_t)(addr + i)));
    std::copy(keep.begin(), keep.end(), p.m.mem);
    if (raw.empty()) fprintf(stderr, "Encounter: file %d missing\n", fileIndex);
    const std::vector<uint8_t> packed = Lz77Compress(raw);
    for (int i = 0; i < size && i < (int)packed.size(); i++) p.M((uint16_t)(addr + i)) = packed[(size_t)i];
    p.loadExitCycles = -1;
    if (p.onWaitIRQ) { p.onWaitIRQ(p.chunkCycles); p.onWaitIRQ(-2); }
    p.chunkCycles = 0;
    const int frames = p.loadFrames ? p.loadFrames(fileIndex) : 0;
    for (int i = 0; i < frames; i++) { p.cycleDebt = 0; p.m.WaitIRQ(); }
    if (p.loadExitCycles >= 0) p.cycleDebt = p.loadExitCycles;
    else if (frames) p.cycleDebt = 0;
}

// ==== the OSDK library: sprintf, rand32 and the compiler's 16-bit multiply / divide ==================================

// itoa (lib/itoa.s): op2 as decimal text into bufconv, a '-' first when negative; its time from the entry to the RTS.
// udiv10 takes one more cycle each time the partial remainder reaches 10.
int Itoa(Port &p, uint16_t v) {
    const uint16_t buf = p.A("bufconv");
    int c = 2 + 4 + 3;                                       // ldy #0 / sty bufconv / lda op2+1
    const bool minus = (v & 0x8000) != 0;
    if (minus) {
        c += 2 + 2 + 4 + 2 + 2 + 3 + 3 + 2 + 3 + 3;          // bpl / '-' into bufconv / op2 = -op2
        p.M(buf) = '-';
        v = (uint16_t)(0 - v);
    } else {
        c += 3 + 2 + 4 + 3;                                  // bpl uitoa: ldy #0 / sty bufconv / jmp itoaloop
        p.M(buf) = 0;
    }
    uint8_t digits[8];
    int n = 0;
    do {
        c += 6 + 2 + 2 + 2;                                  // jsr udiv10: lda #0 / ldx #16 / clc
        unsigned acc = 0, carry = 0;
        uint16_t q = v;
        for (int bit = 0; bit < 16; bit++) {                 // rol op2 / rol op2+1 / rol a / cmp #10 / bcc / sbc
            const unsigned top = (unsigned)(q >> 15);
            q = (uint16_t)((q << 1) | carry);
            acc = (acc << 1) | top;
            c += 5 + 5 + 2 + 2;
            if (acc >= 10) { acc -= 10; carry = 1; c += 2 + 2; }
            else { carry = 0; c += 3; }
            c += 2 + (bit < 15 ? 3 : 2);                     // dex / bne
        }
        q = (uint16_t)((q << 1) | carry);
        c += 5 + 5 + 6;                                      // rol op2 / rol op2+1 / rts
        digits[n++] = (uint8_t)acc;
        v = q;
        c += 3 + 2 + 3 + 3 + (v ? 3 : 2);                    // pha / iny / lda / ora / bne itoaloop
    } while (v);
    int x = 0;
    c += 4;                                                  // lda bufconv
    if (p.M(buf)) { c += 2 + 2; x = 1; } else c += 3;        // beq poploop / inx
    for (int i = n - 1; i >= 0; i--) {                       // poploop
        p.M((uint16_t)(buf + x++)) = (uint8_t)('0' + digits[i]);
        c += 4 + 2 + 2 + 5 + 2 + 2 + (i ? 3 : 2);
    }
    p.M((uint16_t)(buf + x)) = 0;
    return c + 2 + 5 + 2 + 2 + 6;
}

// sprintf (lib/printf.s in his kernel), from the entry to the RTS, for the formats of the intro: %s, %c, %d, and any
// other letter after a '%' printed as itself (his "%%"). Every character goes out through printvect -> storechar (a
// self-modified sta), made at its cycle, and the terminator too. (Port::Sprintf has no %s and counts its time in one
// block: this one is the same code with %s and its time where it is spent.) The C stack's (sp),y reads never cross a
// page here.
void Sprintf(Port &p, uint16_t dest, uint16_t format, std::initializer_list<uint16_t> args) {
    Trace(p, "E _sprintf");
    auto arg = args.begin();
    auto nextArg = [&]() -> uint16_t { return arg != args.end() ? *arg++ : 0; };
    uint16_t d = dest;
    auto store = [&](uint8_t ch) {                           // jsr printvect / jmp storechar / sta / inc / bne (inc) / rts
        p.Cycles(6 + 3);
        p.M(d) = ch;
        d++;
        p.Cycles(4 + 6 + ((d & 0xFF) ? 3 : 2 + 6) + 6);
    };
    auto prts = [&](uint16_t str) {                          // prtsloop .. endprts (ldy saveptrform / jmp formloop)
        uint8_t y = 0;
        for (;;) {
            const uint8_t ch = p.M((uint16_t)(str + y));
            p.Cycles(5 + PageCross(str, y) + 2);
            if (!ch) { p.Cycles(3 + 4 + 3); return; }
            p.Cycles(2);
            store(ch);
            y++;
            p.Cycles(2);
            if (y) p.Cycles(3);
            else { p.Cycles(2 + 5 + 3); str = (uint16_t)(str + 256); }
        }
    };
    p.Cycles(2 + 4 + 2 + 4 + 2 + 5 + 4 + 2 + 5 + 4 + 2);    // printvect = storechar; storechar's operand = dest
    p.Cycles(5 + 3 + 2 + 5 + 3 + 2 + 4 + 2);                 // printf: the format into tmp; saveptrarg; ldy #0
    const uint16_t buf = p.A("bufconv");
    uint8_t y = 0;
    for (;;) {
        const uint8_t ch = p.M((uint16_t)(format + y));
        p.Cycles(5 + PageCross(format, y) + 2);              // formloop: lda (tmp),y / tax
        if (!ch) { p.Cycles(3); break; }
        p.Cycles(2 + 2);                                     // beq / cmp #'%'
        uint8_t out = ch;
        if (ch == '%') {
            p.Cycles(3 + 2);                                 // beq formfield / iny
            y++;
            const uint8_t spec = p.M((uint16_t)(format + y));
            p.Cycles(5 + PageCross(format, y) + 2);          // lda (tmp),y / cmp #'d'
            if (spec == 'd') {
                p.Cycles(3 + 2 + 4 + 6 + 34);                // printint: iny / sty saveptrform / jsr nextarg
                y++;
                const int c = Itoa(p, nextArg());
                p.Cycles(6 + c + 3 + 3 + 2 + 3);             // jsr itoa / stx sta op2 / ldy #0 / jmp prtsloop
                prts(buf);
                continue;
            }
            p.Cycles(2 + 2 + 2 + 2 + 2 + 2);                 // cmp 'u' / cmp 'f' / cmp 's', not taken
            if (spec == 's') {
                p.Cycles(3 + 36);                            // beq printstr: the string's pointer into op2
                y++;
                prts(nextArg());
                continue;
            }
            p.Cycles(2 + 2);                                 // cmp 'c'
            if (spec == 'c') {
                p.Cycles(3 + 30);                            // beq printchar: the character, then charput
                out = (uint8_t)nextArg();
            } else {
                p.Cycles(2 + 2 + 2 + 3);                     // cmp 'x', jmp charput: the letter itself
                out = spec;
            }
        } else {
            p.Cycles(2);                                     // beq formfield not taken
        }
        store(out);                                          // charput
        y++;
        p.Cycles(2);
        if (!y) { p.Cycles(2); break; }                      // bne formloop falls into endform after 256
        p.Cycles(3);
    }
    p.Cycles(4 + 2 + 2 + 4 + 2 + 2 + 2);                     // endform: printvect is storechar: the terminator
    store(0);
    p.V("storechar", 1) = (uint8_t)d;
    p.V("storechar", 2) = (uint8_t)(d >> 8);
    p.Cycles(6);
    Trace(p, "X _sprintf");
}

// mul16i (lcc65's int multiply, in his kernel) with a positive first operand: a bpl into mul16u, the 16 shift and
// add steps. Its time with the jsr; the product returned.
int Mul16iCycles(uint16_t op1, uint16_t op2, uint16_t *product) {
    int c = 6 + 3 + 3 + 2 + 3 + 3 + 2;                       // jsr / lda / bpl mul16u / lda #0 / sta sta / ldy #16
    uint16_t tmp = 0, o1 = op1;
    for (int i = 0; i < 16; i++) {
        const unsigned carry = (unsigned)(tmp >> 15);
        tmp = (uint16_t)(tmp << 1);
        const unsigned bit = (unsigned)(o1 >> 15);
        o1 = (uint16_t)((o1 << 1) | carry);
        c += 5 + 5 + 5 + 5;                                  // asl tmp / rol tmp+1 / rol op1 / rol op1+1
        if (!bit) {
            c += 3;
        } else {
            const unsigned sum = (unsigned)tmp + op2;
            tmp = (uint16_t)sum;
            c += 2 + 2 + 3 + 3 + 3 + 3 + 3 + 3;
            if (sum > 0xFFFF) { c += 2 + 5; o1++; } else c += 3;
        }
        c += 2 + (i < 15 ? 3 : 2);                           // dey / bne
    }
    if (product) *product = tmp;
    return c + 3 + 3 + 6;
}

// div16i with both operands positive: unsign, div16u (16 restoring steps), the sign; its time with the jsr
int Div16iCycles(uint16_t op1, uint16_t op2, uint16_t *quotient) {
    int c = 6 + 3 + 3 + 3 + 6 + 18 + 6;                      // jsr / lda eor pha / jsr unsign (both bpl taken) / jsr
    c += 3 + 3 + 2 + 2 + 3 + 3 + 2 + 5 + 5;                  // div16u: op2 != 0, tmp = 0, ldx #16, asl / rol op1
    uint16_t o1 = op1, r = 0;
    unsigned carry = (unsigned)(o1 >> 15);
    o1 = (uint16_t)(o1 << 1);
    for (int i = 0; i < 16; i++) {
        r = (uint16_t)((r << 1) | carry);
        c += 5 + 5 + 2 + 3 + 3 + 2 + 3 + 3;
        unsigned q;
        if (r >= op2) { r = (uint16_t)(r - op2); q = 1; c += 2 + 3 + 3; }
        else { q = 0; c += 3; }
        carry = (unsigned)(o1 >> 15);
        o1 = (uint16_t)((o1 << 1) | q);
        c += 5 + 5 + 2 + (i < 15 ? 3 : 2);
    }
    if (quotient) *quotient = o1;
    return c + 3 + 3 + 6 + 4 + 2 + 3 + 6;                    // ldx lda rts / pla bmi / lda rts
}

// ==== the intro =======================================================================================================

struct Intro {
    Port &p;
    explicit Intro(Port &port) : p(port) {}
    void c(int n) { p.Cycles(n); }
    uint8_t &V(const char *label, int off = 0) { return p.V(label, off); }
    uint8_t &M(uint16_t a) { return p.M(a); }
    // lcc65's frame: ldx #locals / lda #regs (or txa) / jsr enter, and enter itself; leave (the caller's jmp counted by
    // the caller). The C stack never crosses a page here.
    void Enter(int regs) { c(2 + 2 + 6 + p.EnterCycles(regs)); }
    void Leave(int regs) { c(p.LeaveCycles(regs)); }

    // intro_main.c
    void Main();
    int FadeToBlack();
    int DisplayIntroPage();
    int DisplayUserManual(uint16_t message);
    int DisplayStory();
    int TypeWriterPrintCharacter(uint16_t message);
    int DisplayHighScoresTable();
    int DisplayAchievements();
    // intro_utils.s
    int Wait2Asm(uint8_t frames, uint8_t referenceFrame);
    int WaitAsm(uint16_t frames);
    int WaitAndFadeAsm(uint16_t frames);
    void InitPaperSheet();
    void DisplayPaperSheet();
    void DisplayPaperSheetLoop();
    void CarriageReturn();
    // the module's library code
    void file_unpack_raw(uint16_t dest, uint16_t source, uint16_t size);
    uint8_t rand32();
    // the kernel's
    void PlaySoundAsm(uint16_t data);
    void PlaySoundAsmXY(uint16_t data);
    void UnlockAchievementAsm(uint8_t achievement);
};

// ==== kernel: audio.s, display_basic.s ================================================================================

// _PlaySoundAsm: the C entry, the sound's address from param0 into X / Y, then _PlaySoundAsmXY
void Intro::PlaySoundAsm(uint16_t data) {
    Trace(p, "E _PlaySoundAsm");
    c(3 + 3);
    PlaySoundAsmXY(data);
    Trace(p, "X _PlaySoundAsm");
}

// _PlaySoundAsmXY: the sound effect armed (Port::PlaySound) if sound effects are on. (Its sei .. cli holds a frame off
// until the cli; nothing of the intro's is seen in between.)
void Intro::PlaySoundAsmXY(uint16_t data) {
    Trace(p, "E _PlaySoundAsmXY");
    p.PlaySound(data);
    c(p.PlaySoundCycles());
    Trace(p, "X _PlaySoundAsmXY");
}

// _UnlockAchievementAsm: the achievement's bit set in gAchievements (on the screen page's last bytes), and
// gAchievementsChanged when it was not set yet (Port::UnlockAchievement, with its time and its stores at their cycle)
void Intro::UnlockAchievementAsm(uint8_t achievement) {
    Trace(p, "E _UnlockAchievementAsm");
    const uint16_t at = (uint16_t)(p.A("_gAchievements") + (achievement >> 3));
    const uint8_t v = M(at) | M((uint16_t)(p.A("_BitMaskArray") + (achievement & 7)));
    c(3 + 2 + 2 + 2 + 2 + 2 + 3 + 2 + 2 + 3 + 3 + 2 + 2 + 4 + 2 + 5 + 5);
    if (v == M(at)) {
        c(3 + 6);
    } else {
        c(2);
        M(at) = v;
        c(6 + 2);
        V("_gAchievementsChanged") = 1;
        c(4 + 6);
    }
    Trace(p, "X _UnlockAchievementAsm");
}

// ==== intro_main.c ====================================================================================================

// The screen cleared from the top and the bottom towards the middle (HIRES: three lines at a time, the TEXT lines
// under the picture first; TEXT: one line at a time), a frame for each step; 1 if a key cut it short
int Intro::FadeToBlack() {
    Trace(p, "E _FadeToBlack");
    Enter(6);
    int height, blocHeight;
    uint16_t ptrTop, ptrBottom;
    c(6);
    if (V("_gIsHires")) {
        height = 200 / 2;
        blocHeight = 3;
        ptrTop = 0xA000;
        ptrBottom = (uint16_t)(ptrTop + 200 * 40);
        c(104);
        Memset(p, 0xBB80 + 25 * 40, 0, 3 * 40);              // the last 3 lines of the TEXT part of the HIRES screen
        c(3);
    } else {
        height = 28 / 2;
        blocHeight = 1;
        ptrTop = 0xBB80;
        ptrBottom = (uint16_t)(ptrTop + 28 * 40);
        c(1 + 38);
    }
    c(8);
    for (int y = 0;;) {
        // y <= height / blocHeight: the three operands sign-extended (bpl taken), then div16i
        uint16_t q;
        c(10 + 1 + 13 + 1 + 13 + 1 + 33);
        c(Div16iCycles((uint16_t)height, (uint16_t)blocHeight, &q) - 6);
        c(20 + 1);                                           // the signed compare (bvc taken)
        if (y > (int16_t)q) {
            c(2 + 1 + 7);
            Leave(6);
            Trace(p, "X _FadeToBlack");
            return 0;
        }
        c(2 + 3);
        uint16_t blocSize;
        c(10 + 1 + 31);
        c(Mul16iCycles((uint16_t)blocHeight, 40, &blocSize) - 6);
        c(76);
        Memset(p, ptrTop, 0, blocSize);
        ptrTop = (uint16_t)(ptrTop + blocSize);
        ptrBottom = (uint16_t)(ptrBottom - blocSize);
        c(122);
        Memset(p, ptrBottom, 0, blocSize);
        c(18);
        const int r = WaitAsm(1);
        c(14);
        if (r) {
            c(7);
            Leave(6);
            Trace(p, "X _FadeToBlack");
            return 1;
        }
        y++;
        c(1 + 10 + 1 + 10 + 1 + 6);                          // y++ (a char: sign-extended, inc, bne taken)
    }
}

// The title: the picture unpacked, the game's title painted yellow on top, the key hint and the copyright under it,
// then five seconds of the logo's ink colour-cycled from GradientTable, and the fade
int Intro::DisplayIntroPage() {
    Trace(p, "E _DisplayIntroPage");
    Enter(6);
    const uint16_t imageBuffer = p.A("_ImageBuffer"), title = p.A("_UnCompressedGameTitle");
    c(68);
    file_unpack_raw(imageBuffer, p.A("_CompressedTitleImage"), 8000);
    c(18);
    // Paint the logo: yellow paper, yellow ink at the start of its 39 lines
    uint16_t ptr = title;
    for (int y = 0; y < 39; y++) {
        M(ptr) = 16 + 3;
        M((uint16_t)(ptr + 1)) = 3;
        ptr = (uint16_t)(ptr + 40);
        c(54 + 7 + 1 + 12 + 1 + (y + 1 < 39 ? 2 + 1 : 2));
    }
    // "for some reason, using the compressed picture ended up with a corrupted last line" (his words)
    c(68);
    Memcpy(p, (uint16_t)(imageBuffer + 40 * 2), title, 40 * 39);
    c(16);
    Hires(p, 16 + 3, 4);
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = TEXT_END;
    c(43);
    PrintStringAt(p, p.A("_Text_KeyControls"), 0xBB80 + 40 * 25);
    V("_gPrintTerminator") = TEXT_END;
    c(37);
    PrintStringAt(p, p.A("_Text_TitleCopyright"), 0xBB80 + 40 * 26);
    c(68);
    Memcpy(p, 0xA000, imageBuffer, 8000);
    c(8);
    // Colour cycle the logo
    const uint16_t gradient = p.A("_GradientTable");
    for (int frame = 0; frame < 50 * 5;) {
        uint16_t at = 0xA000 + 40 * 3 + 1;
        const uint16_t g = (uint16_t)(gradient + (frame & 127));
        c(48);
        for (int y = 0; y < 39; y++) {
            c(64);
            M(at) = M((uint16_t)(g + y)) & 7;                // magenta ink
            at = (uint16_t)(at + 40);
            c(6 + 18 + 7 + 1 + 12 + 1 + (y + 1 < 39 ? 2 + 1 + 1 : 2));   // the bmi back crosses a page
        }
        c(18);
        const int r = WaitAsm(1);
        c(14);
        if (r) {
            c(7);
            Leave(6);
            Trace(p, "X _DisplayIntroPage");
            return 1;
        }
        frame++;
        c(1 + 7 + 1 + 12 + 1);
        if (frame < 50 * 5) c(2 + 3);
        else c(2 + 1);
    }
    c(8);
    const int r = FadeToBlack();
    c(15);
    Leave(6);
    Trace(p, "X _DisplayIntroPage");
    return r;
}

// A page of the manual in TEXT, fifteen seconds (or a quarter of an hour's quarter... gWaitAndFadeMultiplicator times),
// then the fade
int Intro::DisplayUserManual(uint16_t message) {
    Trace(p, "E _DisplayUserManual");
    Enter(0);
    c(16);
    Text(p, 16 + 3, 0);
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = TEXT_END;
    c(53);
    PrintStringAt(p, message, 0xBB80 + 40 * 1 + 2);
    c(18);
    const int r = WaitAndFadeAsm(50 * 15);
    c(15);
    Leave(0);
    Trace(p, "X _DisplayUserManual");
    return r;
}

// The private investigator's office and his typewriter. In the attract mode the two pictures scroll past each other
// (the office going up, the typewriter coming up from the bottom) and back; when the game starts, the composite picture
// at once, then the second music, and the typewriter types his story on its sheet of paper.
int Intro::DisplayStory() {
    Trace(p, "E _DisplayStory");
    Enter(8);
    int result = 0;
    const uint16_t imageBuffer = p.A("_ImageBuffer"), imageBuffer2 = p.A("_ImageBuffer2");
    c(34);
    Hires(p, 16, 0);
    // Decompress the images
    c(68);
    file_unpack_raw(imageBuffer, p.A("_CompressedOfficeImage"), 8000);
    c(68);
    file_unpack_raw(imageBuffer2, p.A("_CompressedTypeWriterImage"), 8000);
    c(12);
    if (!V("_gGameStarting")) {
        // The parallax scroll, only in the attract mode
        c(1 + 64);
        uint16_t bufferTop = imageBuffer, bufferBottom = imageBuffer2;
        uint16_t screenTop = 0xA000, screenBottom = (uint16_t)(0xA000 + 40 * 200);
        uint16_t sizeTop = 8000, sizeBottom = 0;
        for (int y = 0; y <= 100;) {
            c(74);
            Memcpy(p, screenTop, bufferTop, sizeTop);
            c(74);
            Memcpy(p, screenBottom, bufferBottom, sizeBottom);
            bufferTop = (uint16_t)(bufferTop + 40);
            sizeTop = (uint16_t)(sizeTop - 40 * 2);
            screenBottom = (uint16_t)(screenBottom - 40 * 2);
            sizeBottom = (uint16_t)(sizeBottom + 40 * 2);
            c(90);
            const int r = WaitAsm(1);
            c(14);
            if (r) { c(7); Leave(8); Trace(p, "X _DisplayStory"); return 1; }
            y++;
            c(1 + 7 + 1 + 12 + 1);
            if (y <= 100) c(2 + 3); else c(2 + 1);
        }
        c(18);
        int r = WaitAsm(50 * 2);
        c(14);
        if (r) { c(7); Leave(8); Trace(p, "X _DisplayStory"); return 1; }
        // and back. (The first pass starts with the sizes the first loop left: sizeTop is -80, and memcpy then copies
        // nothing, its page count being 0; sizeBottom is 8080, from 80 bytes above the screen.)
        c(1 + 8);
        for (int y = 0; y < 45;) {
            c(74);
            Memcpy(p, screenTop, bufferTop, sizeTop);
            c(74);
            Memcpy(p, screenBottom, bufferBottom, sizeBottom);
            bufferTop = (uint16_t)(bufferTop - 40 * 2);
            sizeTop = (uint16_t)(sizeTop + 40 * 2 * 2);
            screenBottom = (uint16_t)(screenBottom + 40 * 2 * 2);
            sizeBottom = (uint16_t)(sizeBottom - 40 * 2 * 2);
            c(90);
            r = WaitAsm(1);
            c(14);
            if (r) { c(7); Leave(8); Trace(p, "X _DisplayStory"); return 1; }
            y += 2;
            c(1 + 30 + 1);
            if (y < 45) c(2 + 3); else c(2 + 1);
        }
        V("_gStoryShownAlready") = 1;
        c(24);
        r = WaitAsm(50 * 2);
        c(14);
        if (r) { c(7); Leave(8); Trace(p, "X _DisplayStory"); return 1; }
        c(1);
    } else {
        // Just show directly the composite image with the office and the typewriter
        c(3 + 68);
        Memcpy(p, 0xA000, (uint16_t)(imageBuffer + 40 * 57), 40 * 86);
        c(68);
        Memcpy(p, 0xA000 + 40 * 86, imageBuffer2, 40 * 114);
    }
    c(12);
    if (V("_gGameStarting")) {
        c(1);
        // Now we start the second music
        c(22);
        StartMusic(p, 0 + 2 + 4 + 0 + 16 + 32, p.A("_TypewriterMusic"));
        // The composite image into the image buffer, to rebuild the background
        c(68);
        Memcpy(p, imageBuffer2, 0xA000, 8000);
        // The paper: white, a one pixel outline at its left and right (39 columns), black at the top and the bottom
        c(68);
        Memset(p, imageBuffer, 127, 8000);
        c(8);
        for (int y = 0; y < 200;) {
            uint16_t at;
            c(Mul16iCycles((uint16_t)y, 40, &at) + 28 - 6);
            M((uint16_t)(imageBuffer + at)) = 127 & ~32;
            c(62 - 6);
            c(Mul16iCycles((uint16_t)y, 40, &at));
            M((uint16_t)(imageBuffer + at + 38)) = 127 & ~1;
            c(34);
            y++;
            c(7 + 1 + 12 + 1);
            if (y < 200) c(2 + 1 + 1); else c(2);            // the bmi back crosses a page
        }
        c(68);
        Memset(p, imageBuffer, 64, 39);                      // top is black
        c(68);
        Memset(p, (uint16_t)(imageBuffer + 40 * 199), 64, 39);   // bottom is black
        p.SetVW("_gPrintAddress", (uint16_t)(imageBuffer + 40 * 8 + 1));
        p.SetVW("_gXPos", 0);
        p.SetVW("_gYPos", 0);
        c(36);
        InitPaperSheet();
        // "By using || it's possible to early exit the function when the player presses a key"
        c(28);
        result = TypeWriterPrintCharacter(p.A("_Text_TypeWriterMessage"));
        c(14);
        if (!result) {
            c(18);
            result = WaitAsm(50 * 2);
            c(14);
            if (!result) c(1);
        } else {
            c(1);
        }
        if (result) { result = 1; c(22 + 1); } else c(18);
        // And we restore the main music track
        c(38);
        EndMusic(p);
    } else {
        c(3);
    }
    c(8);
    const int r = FadeToBlack();
    c(53);
    Leave(8);
    Trace(p, "X _DisplayStory");
    return r | result;
}

// The typewriter: his message character by character into the paper (ImageBuffer), each with its key sound (the ping
// near the end of a line) and the paper redrawn coming out of the machine; a carriage return moves the paper up and
// the carriage back. RETURN, SPACE or ESC ends it: 1.
int Intro::TypeWriterPrintCharacter(uint16_t message) {
    Trace(p, "E _TypeWriterPrintCharacter");
    Enter(7);
    uint16_t line = p.VW("_gPrintAddress");
    c(35);
    // rand() & n: rand32, then randseedTop & 0x7fff (his macro's two branches cost 21 or 1 + 18)
    auto randTop = [&]() -> uint16_t {
        c(8);
        const uint8_t a = rand32();
        c(14);
        if (a) c(21); else c(1 + 18);
        return (uint16_t)(p.VW("_randseedTop") & 0x7FFF);
    };
    auto exitWith = [&](int r) {
        c(7);
        Leave(7);
        Trace(p, "X _TypeWriterPrintCharacter");
        return r;
    };
    for (;;) {
        // car = *message++ (a char: sign-extended)
        const uint8_t car = M(message);
        message++;
        c(44 + ((car & 0x80) ? 2 : 1));
        c(26);
        if (!car) { c(1); return exitWith(0); }
        c(3 + 10);
        if (car == 10 || car == 13) {
            c(car == 10 ? 1 : 7);
            p.SetVW("_gPrintAddress", (uint16_t)(p.VW("_gPrintAddress") + 40 * 8));
            line = p.VW("_gPrintAddress");
            c(38);
            CarriageReturn();
            const uint16_t r = randTop();
            c(33);
            if (WaitAsm((uint16_t)(20 + (r & 15)))) { c(14 + 1); return exitWith(1); }
            c(14 + 3);
            continue;
        }
        c(7 + 1 + 13);
        if (car == ' ') {
            c(1 + 2);
            const uint8_t referenceFrame = V("_VblCounter");
            c(23 + 1);
            if ((int16_t)p.VW("_gXPos") > 35) { c(2 + 16); PlaySoundAsm(p.A("_PingData")); c(3); }
            else { c(2 + 1 + 16); PlaySoundAsm(p.A("_SpaceBarData")); }
            const uint16_t x = (uint16_t)(p.VW("_gXPos") + 1);
            p.SetVW("_gXPos", x);
            c((x & 0xFF) ? 8 + 1 : 8 + 6);
            line++;
            c((line & 0xFF) ? 7 + 1 : 7 + 5);
            c(8);
            DisplayPaperSheet();
            const uint16_t r = randTop();
            c(43);
            if (Wait2Asm((uint8_t)(4 + (r & 7)), referenceFrame)) { c(14 + 1); return exitWith(1); }
            c(14 + 3);
            continue;
        }
        c(3);
        c(2);
        const uint8_t referenceFrame = V("_VblCounter");
        c(94 + 1);
        const uint16_t charset = (uint16_t)(0x9900 + (car - 32) * 8);
        if ((int16_t)p.VW("_gXPos") > 35) { c(2 + 16); PlaySoundAsm(p.A("_PingData")); c(3); }
        else { c(2 + 1 + 16); PlaySoundAsm(p.A("_TypeWriterData")); }
        // line[40*k] = (charset[k]^63)|64, the 8 lines of the character
        uint8_t b = M(charset);
        c(14 + ((b & 0x80) ? 2 : 1));
        for (int k = 0; k < 8; k++) {
            c(k < 7 ? 37 : 40);
            M((uint16_t)(line + 40 * k)) = (uint8_t)((b ^ 63) | 64);
            if (k < 7) {
                b = M((uint16_t)(charset + k + 1));
                c(6 + 48 + ((b & 0x80) ? 2 : 1));
            }
        }
        const uint16_t x = (uint16_t)(p.VW("_gXPos") + 1);
        p.SetVW("_gXPos", x);
        c((x & 0xFF) ? 6 + 8 + 1 : 6 + 8 + 6);
        line++;
        c((line & 0xFF) ? 7 + 1 : 7 + 5);
        c(8);
        DisplayPaperSheet();
        const uint16_t r = randTop();
        c(43);
        if (Wait2Asm((uint8_t)(3 + (r & 7)), referenceFrame)) { c(14); return exitWith(1); }
        c(14 + 1);
    }
}

// The leaderboard: the 24 entries (name, score, how the game ended) one every 10 frames, then 7 seconds and the fade
int Intro::DisplayHighScoresTable() {
    Trace(p, "E _DisplayHighScoresTable");
    Enter(5);
    uint16_t ptrScore = p.A("_gHighScores");
    c(26);
    Text(p, 16 + 0, 7);
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = TEXT_END;
    c(43);
    PrintStringAt(p, p.A("_Text_Leaderboard"), 0xBB80 + 40 * 0 + 0);
    c(8);
    const uint16_t conditions = p.A("_gScoreConditionsArray");
    for (int entry = 0; entry < SCORE_COUNT;) {
        const uint16_t at = (uint16_t)(p.VW("_gPrintAddress") + 40);
        p.SetVW("_gPrintAddress", at);
        c(108);
        Memcpy(p, at, (uint16_t)(ptrScore + SCORE_NAME), 15);
        const int16_t score = (int16_t)(uint16_t)(p.MW(ptrScore) - 32768);
        c(160);
        Sprintf(p, (uint16_t)(at + 15 + 0), p.A("Lintro_main236"), {6, (uint16_t)score});   // "%c%d"
        const uint8_t condition = M((uint16_t)(ptrScore + SCORE_CONDITION));
        c(38);
        if (condition < SCORE_CONDITION_COUNT) {
            c(1);
            // (score>9999)?1:0: 9999 - score, its sign corrected when it overflows
            const int diff = 9999 - (int)score;
            const bool overflow = diff > 32767 || diff < -32768;
            c(12 + (overflow ? 2 : 1));
            int extra;
            if (score > 9999) { extra = 1; c(2 + 12 + 1); }
            else { extra = 0; c(2 + 1 + 8); }
            c(151);
            Sprintf(p, (uint16_t)(at + 20 + extra), p.A("Lintro_main241"),
                    {p.MW((uint16_t)(conditions + 2 * condition))});   // "%s"
        } else {
            c(3);
        }
        ptrScore = (uint16_t)(ptrScore + SCORE_ENTRY_SIZE);
        c(36);
        const int r = WaitAsm(10);
        c(14);
        if (r) { c(7); Leave(5); Trace(p, "X _DisplayHighScoresTable"); return 1; }
        entry++;
        c(1 + 7 + 1 + 12 + 1);
        if (entry < SCORE_COUNT) c(2 + 3); else c(2 + 1 + 1);   // the bpl out crosses a page
    }
    c(18);
    const int r = WaitAndFadeAsm(50 * 7);
    c(15);
    Leave(5);
    Trace(p, "X _DisplayHighScoresTable");
    return r;
}

// The 50 achievements, two to a line (the locked ones as "?"), and the percentage unlocked; 5 seconds, the fade
int Intro::DisplayAchievements() {
    Trace(p, "E _DisplayAchievements");
    Enter(6);
    c(16);
    Text(p, 16 + 4, 7);
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = TEXT_END;
    int unlockedCount = 0;
    uint8_t achievementOffset = 0, achievementMask = 1;
    p.SetVW("_gPrintAddress", 0xBB80 + 40 * 0 + 0 + 40 + 1 + 40);
    c(52);
    const uint16_t messages = p.A("_AchievementMessages"), achievements = p.A("_gAchievements");
    for (int entry = 0; entry < ACHIEVEMENTS;) {
        uint16_t message = p.MW((uint16_t)(messages + 2 * entry));
        c(62);
        if (!achievementMask) {
            achievementMask = 1;
            achievementOffset++;
            c(22);
        } else {
            c(1);
        }
        c(46);
        if (!(M((uint16_t)(achievements + achievementOffset)) & achievementMask)) {
            message = p.A("_Text_AchievementStillLocked");
            c(13);
        } else {
            unlockedCount++;
            c(1 + 7 + 1);
        }
        // Column 0 carries the line's blue paper; column 20 restores the white ink that the left entry's terminator
        // (OSDK 2.0 sprintf writes a 0 = ink black) destroyed (his words)
        const uint8_t colour = (entry & 1) ? 7 : 16 + 4;
        c(18);
        c((entry & 1) ? 12 + 1 : 1 + 10);
        const uint16_t at = p.VW("_gPrintAddress");
        c(23);
        M((uint16_t)(at - 1)) = colour;
        c(76);
        Sprintf(p, at, p.A("Lintro_main241"), {message});    // "%s"
        p.SetVW("_gPrintAddress", (uint16_t)(at + 20));
        achievementMask = (uint8_t)(achievementMask << 1);
        c(35);
        entry++;
        c(7 + 1 + 12 + 1);
        if (entry < ACHIEVEMENTS) c(2 + 3); else c(2 + 1);
    }
    c(8);
    if (unlockedCount) {
        uint16_t product, percent;
        c(68 - 6 + Mul16iCycles((uint16_t)unlockedCount, 100, &product));
        c(34 - 6 + Div16iCycles(product, ACHIEVEMENTS, &percent));
        c(36);
        Sprintf(p, 0xBB80 + 40 * 0, p.A("_Text_AchievementCount"), {percent});
        c(3);
    } else {
        c(1 + 48);
        Sprintf(p, 0xBB80 + 40 * 0, p.A("_Text_AchievementNone"), {});
    }
    c(18);
    const int r = WaitAndFadeAsm(50 * 5);
    c(15);
    Leave(6);
    Trace(p, "X _DisplayAchievements");
    return r;
}

// main(): the font, the pictures (kept packed), the save file's achievements, the typewriter's music; the attract
// mode until the player asks for the game; the typewriter; the save if an achievement changed; the loading message,
// and on to the game.
void Intro::Main() {
    Enter(1);
    c(26);
    LoadFileAt(p, p.Def("LOADER_FONT_TYPEWRITER_6x8"), 0x9900);    // the typewriter font
    // "Loading data perturbs the music playing, so to avoid scruntches we preload the big bitmaps" (his words)
    c(14);
    InitializeFileFromDirectory(p, p.Def("LOADER_PICTURE_TITLE"));
    c(42);
    LoadData(p, p.Def("LOADER_PICTURE_TITLE"), p.A("_CompressedTitleImage"), p.Def("LOADER_PICTURE_TITLE_SIZE_COMPRESSED"));
    c(26);
    LoadFileAt(p, p.Def("LOADER_PICTURE_GAME_TITLE"), p.A("_UnCompressedGameTitle"));
    // The high score table and the achievements
    const uint16_t save = p.A("_gSaveGameFile");
    c(26);
    LoadFileAt(p, p.Def("LOADER_HIGH_SCORES"), save);
    c(68);
    Memcpy(p, p.A("_gAchievements"), (uint16_t)(save + SAVE_ACHIEVEMENTS), ACHIEVEMENT_BYTES);
    // The two pictures of the "private investigator" intro
    c(14);
    InitializeFileFromDirectory(p, p.Def("INTRO_PICTURE_PRIVATE_INVESTIGATOR"));
    c(42);
    LoadData(p, p.Def("INTRO_PICTURE_PRIVATE_INVESTIGATOR"), p.A("_CompressedOfficeImage"),
             p.Def("INTRO_PICTURE_PRIVATE_INVESTIGATOR_SIZE_COMPRESSED"));
    c(14);
    InitializeFileFromDirectory(p, p.Def("INTRO_PICTURE_TYPEWRITER"));
    c(45);
    LoadData(p, p.Def("INTRO_PICTURE_TYPEWRITER"), p.A("_CompressedTypeWriterImage"), p.Def("INTRO_PICTURE_TYPEWRITER_COMPRESSED"));
    c(26);
    LoadFileAt(p, p.Def("LOADER_MUSIC_TYPEWRITER"), p.A("_TypewriterMusic"));
    // Install the IRQ so we can use the keyboard
    c(8);
    System_InstallIRQ_SimpleVbl(p);
    V("_OsdkJoystickType") = V("_gJoystickType");
    c(16);
    joystick_type_select(p);
    c(22);
    StartMusic(p, 1 + 2 + 4 + 8 + 16 + 32, p.A("_IntroMusic"));
    c(3);
    // The attract mode. (His switch has no case for gIntroPage 7, which it reaches after the story: nothing is shown
    // and it starts again at 0.)
    const uint16_t table = p.A("Lintro_main276");
    for (;;) {
        c(12);
        if (V("_gShouldExit")) { c(1); break; }
        c(3 + 34 + 1 + 2 + 1 + 12 + 1);
        const uint8_t page = V("_gIntroPage");
        if (page <= 6) {
            // his compiler's jump table: the case's address patched into the operand of "jump" (self-modified code)
            c(2 + 1 + 56);
            V("jump", 1) = M((uint16_t)(table + 2 * page));
            V("jump", 2) = M((uint16_t)(table + 2 * page + 1));
            c(3);
            switch (page) {
            case INTRO_TITLE_PICTURE: c(8); DisplayIntroPage(); break;
            case INTRO_USER_MANUAL_PAGE1: c(28); DisplayUserManual(p.A("_Text_GameInstructionsPage1")); break;
            case INTRO_LEADERBOARD: c(8); DisplayHighScoresTable(); break;
            case INTRO_USER_MANUAL_PAGE2: c(28); DisplayUserManual(p.A("_Text_GameInstructionsPage2")); break;
            case INTRO_ACHIEVEMENTS: c(8); DisplayAchievements(); break;
            case INTRO_USER_MANUAL_PAGE3: c(28); DisplayUserManual(p.A("_Text_GameInstructionsPage3")); break;
            default:
                c(8);
                DisplayStory();
                V("_param0") = WATCHED_THE_INTRO;
                c(11);
                UnlockAchievementAsm(WATCHED_THE_INTRO);
                break;
            }
            if (page != INTRO_STORY) c(3);
        } else {
            c(2 + 3);
        }
        c(11);
        if (V("_gIntroPage") < INTRO_COUNT) {
            V("_gIntroPage")++;
            c(22);
        } else {
            c(1);
            V("_gIntroPage") = 0;
            c(6);
        }
    }
    c(8);
    EndMusic(p);
    // Now we display the typewriter
    V("_gGameStarting") = 1;
    c(14);
    const int r = DisplayStory();
    c(14 + (r ? 0 : 1));
    // Fade to black
    c(8);
    FadeToBlack();
    c(8);
    System_RestoreIRQ_SimpleVbl(p);
    c(8);
    EndMusic(p);
    c(8);
    PsgStopSoundAndForceUpdate(p);
    c(9);
    if (V("_gAchievementsChanged")) {
        // Save back the highscores in the slot
        c(26);
        SaveFileAt(p, p.Def("LOADER_HIGH_SCORES"), save);
        c(2);
        V("_gAchievementsChanged") = 0;
        c(4);
    } else {
        c(1);
    }
    // Ensure that the screen is erased even if the player pressed a key
    c(68);
    Memset(p, 0xA000, 64, 8000);
    // Show some informative message for the player to patient during loading
    V("_gPrintWidth") = 40;
    V("_gPrintTerminator") = 0;
    const uint8_t launch = M((uint16_t)(save + SAVE_LAUNCH_COUNT));
    c(92);
    PrintStringAt(p, p.MW((uint16_t)(p.A("_gLoadingMessagesArray") + 2 * (launch & 3))), 0xBB80 + 40 * 25);
    // Quit and return to the loader
    c(26);
    Trace(p, "E END");
    p.InitializeFileAt(p.Def("LOADER_GAME_PROGRAM"));
}

// ==== intro_utils.s ===================================================================================================

// _Wait2Asm: until VblCounter - referenceFrame reaches frames (8 bits) or RETURN / SPACE / ESC is pressed (then 4
// more frames): 1 for a key
int Intro::Wait2Asm(uint8_t frames, uint8_t referenceFrame) {
    Trace(p, "E _Wait2Asm");
    V("_param0", 0) = frames;
    V("_param0", 1) = 0;
    V("_param1") = referenceFrame;
    for (;;) {
        const uint8_t elapsed = (uint8_t)(V("_VblCounter") - referenceFrame);
        c(3 + 2 + 3 + 3);
        if (elapsed >= frames) {
            c(3 + 2 + 2 + 6);                                // wait_return_0
            Trace(p, "X _Wait2Asm");
            return 0;
        }
        c(2);
        WaitIRQ(p);
        c(6);
        const uint8_t key = ReadKeyNoBounce(p);
        c(2);
        if (key == KEY_RETURN) { c(3); break; }
        c(2 + 2);
        if (key == KEY_SPACE) { c(3); break; }
        c(2 + 2);
        if (key == KEY_ESC) { c(3); break; }
        c(2 + 3);
    }
    // key_pressed: WaitFrames(4)
    c(2 + 3 + 2 + 3 + 6);
    WaitFrames(p, 4);
    c(3 + 2 + 2 + 6);                                        // jmp wait_return_1
    Trace(p, "X _Wait2Asm");
    return 1;
}

// _WaitAsm: frames frames (16 bits), watching the keys: ESC / UP / DOWN end the attract mode (gShouldExit), LEFT goes
// back a page, RIGHT forward (both return 1 at once); any other key shows the key hint on the last TEXT line (not on
// the title, nor when the game starts). 1 for a key that ended it.
int Intro::WaitAsm(uint16_t frames) {
    Trace(p, "E _WaitAsm");
    p.SetVW("_param0", frames);
    uint8_t &lo = V("_param0", 0), &hi = V("_param0", 1);
    auto ret = [&](int r, const char *) {
        c(r ? 2 + 2 + 6 : 2 + 2 + 6);
        Trace(p, "X _WaitAsm");
        return r;
    };
    for (;;) {
        c(3);
        if (!lo) {
            c(2 + 3);
            if (!hi) { c(4); return ret(0, "wait_return_0"); }   // beq across a page
            c(2);
            hi--;
            c(5);
        } else {
            c(3);
        }
        lo--;
        c(5);
        WaitIRQ(p);
        c(6);
        const uint8_t key = ReadKeyNoBounce(p);
        if (!key) { c(3); continue; }
        c(2 + 2);
        if (key == KEY_ESC || key == KEY_UP || key == KEY_DOWN) {
            c(key == KEY_ESC ? 4 : key == KEY_UP ? 2 + 2 + 4 : 2 + 2 + 2 + 2 + 4);   // the beq across a page
            V("_gShouldExit") = 1;
            c(2 + 4);
            return ret(1, "exit_pressed");
        }
        c(2 + 2 + 2 + 2 + 2 + 2);
        if (key == KEY_LEFT) {
            c(4);
            // left_pressed: "go back a page (quadruple reading delay)". The new page goes into gIntroPage, then a beq
            // that only branches when the page wrapped round to 0: from every other page his code falls into
            // right_pressed, which puts the multiplicator back to 1.
            p.SetVW("_gWaitAndFadeMultiplicator", 4);
            c(2 + 4 + 2 + 4);
            uint8_t page = (uint8_t)(V("_gIntroPage") + (INTRO_COUNT - 2));
            c(4 + 2 + 2 + 2);
            bool zero;
            if (page < INTRO_COUNT) {
                c(3);
                zero = false;                                // the cmp: page != 7
            } else {
                c(2 + 2);
                page = (uint8_t)(page - INTRO_COUNT);
                zero = page == 0;
            }
            V("_gIntroPage") = page;
            c(4);
            if (zero) { c(4); return ret(1, "wait_return_1"); }
            c(2);
        } else {
            c(2 + 2);
            if (key != KEY_RIGHT) {
                c(2);
                // Any other key: the hint, unless on the title picture or when the game is starting
                c(4 + 2);
                if (V("_gIntroPage") == INTRO_TITLE_PICTURE) { c(3); continue; }
                c(2 + 4);
                if (V("_gGameStarting")) { c(3); continue; }
                c(2);
                const uint16_t keep = p.VW("_gPrintAddress");
                c(3 + 3 + 3 + 3);
                V("_gPrintWidth") = 40;
                V("_gPrintTerminator") = TEXT_END;
                c(2 + 4 + 2 + 4);
                p.SetVW("_param0", p.A("_Text_KeyControls"));
                c(2 + 3 + 2 + 3);
                p.SetVW("_gPrintAddress", 0xBB80 + 40 * 27);
                c(2 + 3 + 2 + 3);
                V("_gPrintPos") = 0;
                c(2 + 3 + 6);
                PrintStringInternal(p);
                p.SetVW("_gPrintAddress", keep);
                c(4 + 3 + 4 + 3 + 3);
                // (param0, the frame count, now holds the hint's end: his loop goes on from there)
                continue;
            }
            c(4);
        }
        // right_pressed: "go forward a page (normal reading delay)"
        p.SetVW("_gWaitAndFadeMultiplicator", 1);
        c(2 + 4 + 2 + 4 + 4);                                // the beq across a page
        return ret(1, "wait_return_1");
    }
}

// _WaitAndFadeAsm: frames times gWaitAndFadeMultiplicator (its low byte), WaitAsm, then FadeToBlack if no key ended it
int Intro::WaitAndFadeAsm(uint16_t frames) {
    Trace(p, "E _WaitAndFadeAsm");
    p.SetVW("_param0", frames);
    const uint8_t x = (uint8_t)(V("_gWaitAndFadeMultiplicator") - 1);
    c(4 + 2);
    if (!x) {
        c(3);
    } else {
        // param0 += its first value, x times (16 bits)
        p.SetVW("tmp0", frames);
        c(2 + 3 + 3 + 3 + 3);
        frames = (uint16_t)(frames * (uint16_t)(x + 1));
        c((2 + 3 + 3 + 3 + 3 + 3 + 3 + 2 + 3) * x - 1);
    }
    c(6);
    int r = WaitAsm(frames);
    if (r) {
        c(3);
    } else {
        c(2 + 6);
        r = FadeToBlack();
    }
    c(6);
    Trace(p, "X _WaitAndFadeAsm");
    return r;
}

// _InitPaperSheet: the paper's source pointer (ImageBuffer - 1 + (gYPos+2) * 320) and its height ((gYPos+2) * 8)
void Intro::InitPaperSheet() {
    Trace(p, "E _InitPaperSheet");
    uint16_t base = (uint16_t)(p.A("_ImageBuffer") - 1);
    p.SetVW("_gSourcePtrBase", base);
    c(2 + 4 + 2 + 4);
    const uint8_t x = (uint8_t)(V("_gYPos") + 2);
    c(4 + 2 + 2 + 2 + 2 + 2 + 2);
    V("_gPaperSheetHeight") = (uint8_t)(x << 3);
    c(4 + 2);
    if (!x) {
        c(3);
    } else {
        c(2);
        for (uint8_t n = x; n; n--) {
            base = (uint16_t)(base + 0x140);
            c(2 + 4 + 2 + 4 + 4 + 2 + 4 + 2 + (n > 1 ? 3 : 2));
        }
        p.SetVW("_gSourcePtrBase", base);
    }
    c(6);
    Trace(p, "X _InitPaperSheet");
}

// _DisplayPaperSheet: the paper as it comes out of the machine, from the cached source pointer; the border beside the
// paper (left of it at the start of a line, right of it past the middle) is the typewriter picture's. Falls into
// _DisplayPaperSheetLoop.
void Intro::DisplayPaperSheet() {
    Trace(p, "E _DisplayPaperSheet");
    const uint16_t destBase = 0xA000 + 144 * 40 - 1;         // PAPER_DEST_BASE
    const uint16_t borderBase = (uint16_t)(p.A("_ImageBuffer2") + 5759);
    p.SetVW("_param0", p.VW("_gSourcePtrBase"));
    c(4 + 3 + 4 + 3);
    p.SetVW("_param1", destBase);
    c(2 + 3 + 2 + 3);
    const uint8_t xpos = V("_gXPos");
    c(4 + 2);
    uint8_t width;
    if (xpos < 19) {
        // Left border: borderWidth = 19 - gXPos, destOffset = borderWidth, sourceOffset = 0
        c(2);
        width = (uint8_t)(19 - xpos);
        c(2 + 2 + 4);
        V("_TypeWriterBorderWidth") = width;
        V("_param2", 1) = width;
        V("_param2", 0) = 0;
        c(4 + 3 + 2 + 3);
        p.SetVW("_TypeWriterBorderRead", borderBase);
        p.SetVW("_TypeWriterBorderWrite", destBase);
        c(2 + 4 + 2 + 4 + 2 + 4 + 2 + 4 + 3);
    } else {
        // Right border: borderWidth = gXPos - 18, sourceOffset = width - 1, destOffset = 0, borderOffset = 40 - width
        c(4);                                                // bcs right_border, across a page
        width = (uint8_t)(xpos - 18);
        V("_TypeWriterBorderWidth") = width;
        V("_param2", 0) = (uint8_t)(width - 1);
        V("_param2", 1) = 0;
        c(4 + 2 + 2 + 4 + 2 + 2 + 3 + 2 + 3);
        const uint8_t offset = (uint8_t)(40 - width);
        p.SetVW("_TypeWriterBorderRead", (uint16_t)(borderBase + offset));
        p.SetVW("_TypeWriterBorderWrite", (uint16_t)(destBase + offset));
        c(2 + 2 + 4 + 2 + 2 + 4 + 2 + 2 + 4 + 2 + 2 + 4 + 2 + 2 + 4 + 2 + 2 + 4);
    }
    V("_TypeWriterPaperWidth") = (uint8_t)(40 - width);
    c(2 + 2 + 4 + 4);
    DisplayPaperSheetLoop();
    Trace(p, "X _DisplayPaperSheet");
}

// _DisplayPaperSheetLoop: from the bottom of the paper up, a scanline at a time: the source goes back by
// TableRotateOffset (1, 2 or 3 lines: the paper bending away out of the machine), stops at the top of the paper;
// the scanlines of the roller are left alone; each line copies the paper (darkened by the dither pattern where
// TableDitherPatternOffset has one) and the border, through his self-modified loop
void Intro::DisplayPaperSheetLoop() {
    Trace(p, "E _DisplayPaperSheetLoop");
    const uint16_t rotate = p.A("_TableRotateOffset"), dither = p.A("_TableDitherPatternOffset");
    const uint16_t aBorderRead = p.A("_TypeWriterBorderRead"), aBorderWrite = p.A("_TypeWriterBorderWrite");
    const uint16_t aPaperRead = p.A("_TypeWriterPaperRead"), aPaperWrite = p.A("_TypeWriterPaperWrite");
    const uint16_t aMask = (uint16_t)(p.A("paper_mask") + 1), aOpcode = p.A("paper_and_opcode");
    const uint16_t aOffset = p.A("paper_bne_offset"), aHeight = p.A("_gPaperSheetHeight");
    const uint16_t limit = (uint16_t)(p.A("_ImageBuffer") - 1);
    const uint16_t rollerTop = 0xA000 + 120 * 40 - 1, rollerBottom = 0xA000 + 126 * 40 - 1;
    uint16_t src = p.VW("_param0"), dst = p.VW("_param1");
    const uint8_t sourceOffset = V("_param2", 0), destOffset = V("_param2", 1);
    auto done = [&]() {
        p.SetVW("_param0", src);
        p.SetVW("_param1", dst);
        c(6);
        Trace(p, "X _DisplayPaperSheetLoop");
    };
    uint8_t y = 0;
    c(2);
    for (;;) {
        // destPtr -= 40
        c(2 + 3 + 2 + 3);
        c((dst & 0xFF) >= 40 ? 3 : 2 + 5);
        dst = (uint16_t)(dst - 40);
        // sourcePtr -= TableRotateOffset[y]
        const uint8_t r = M((uint16_t)(rotate + y));
        c(2 + 3 + 4 + PageCross(rotate, y) + 3);
        c((src & 0xFF) >= r ? 3 : 2 + 5);
        src = (uint16_t)(src - r);
        // TypeWriterBorderRead -= 40, TypeWriterBorderWrite -= 40
        for (uint16_t a : {aBorderRead, aBorderWrite}) {
            const uint16_t v = p.MW(a);
            c(2 + 4 + 2 + 4);
            c((v & 0xFF) >= 40 ? 3 : 2 + 6);
            p.SetMW(a, (uint16_t)(v - 40));
        }
        // if (sourcePtr < ImageBuffer-1) break
        c(3 + 2);
        if ((src >> 8) < (limit >> 8)) { c(3); done(); return; }
        c(2);
        if ((src >> 8) == (limit >> 8)) {
            c(2 + 3 + 2);
            if ((src & 0xFF) < (limit & 0xFF)) { c(2); done(); return; }
            c(3);
        } else {
            c(3);
        }
        // Skip the roller zone (the physical roller must not be overwritten)
        bool draw;
        const uint8_t dh = (uint8_t)(dst >> 8), dl = (uint8_t)dst;
        c(3 + 2);
        if (dh < (rollerTop >> 8)) { c(3); draw = true; }
        else {
            c(2 + 2);
            if (dh >= (rollerBottom >> 8) + 1) { c(3); draw = true; }
            else {
                c(2 + 2);
                if (dh != (rollerTop >> 8)) {                // check_bot
                    c(3 + 3 + 2);
                    if (dl < (uint8_t)((rollerBottom & 0xFF) + 1)) { c(3); draw = false; } else { c(2); draw = true; }
                } else {
                    c(2 + 3 + 2);
                    if (dl >= (rollerTop & 0xFF)) { c(3); draw = false; } else { c(2 + 3); draw = true; }
                }
            }
        }
        if (draw) {
            // PaperRead = sourcePtr + sourceOffset, PaperWrite = destPtr + destOffset (the operands of his loop)
            const uint16_t read = (uint16_t)(src + sourceOffset), write = (uint16_t)(dst + destOffset);
            p.SetMW(aPaperRead, read);
            p.SetMW(aPaperWrite, write);
            c(2 + 3 + 3 + 4 + 3 + 2 + 4 + 2 + 3 + 3 + 4 + 3 + 2 + 4);
            // Dithering: the AND with the mask, or (pattern $7F) the AND patched into a LDA and the branch shortened
            const uint8_t pattern = M((uint16_t)(dither + y));
            c(4 + PageCross(dither, y) + 2);
            if (pattern == 0x7F) {
                M(aOpcode) = OPCODE_LDA_ABS_X;
                M(aOffset) = 256 - 9;
                c(2 + 2 + 2 + 3 + 4 + 4);
            } else {
                M(aMask) = pattern;
                M(aOpcode) = OPCODE_AND_ABS_X;
                M(aOffset) = 256 - 11;
                c(3 + 4 + 2 + 2 + 4 + 4);
            }
            const bool masked = M(aOpcode) == OPCODE_AND_ABS_X;
            const uint8_t mask = M(aMask);
            uint8_t x = V("_TypeWriterPaperWidth");
            c(2);
            bool first = true;
            do {
                // lda #mask (the first time round, or always when masked) / and or lda abs,x / sta abs,x / dex / bne
                if (first || masked) c(2);
                first = false;
                c(4 + PageCross(read, x));
                const uint8_t v = M((uint16_t)(read + x));
                M((uint16_t)(write + x)) = masked ? (uint8_t)(mask & v) : v;
                c(5);
                x--;
                c(2 + (x ? 3 : 2));
            } while (x);
            x = V("_TypeWriterBorderWidth");
            const uint16_t bRead = p.MW(aBorderRead), bWrite = p.MW(aBorderWrite);
            c(2);
            do {
                c(4 + PageCross(bRead, x));
                M((uint16_t)(bWrite + x)) = M((uint16_t)(bRead + x));
                c(5);
                x--;
                c(2 + (x ? 3 : 2));
            } while (x);
        }
        // skip_draw
        y++;
        c(2 + 2);
        if (y == M(aHeight)) { c(3); done(); return; }
        c(2 + 3);
    }
}

// _CarriageReturn: the paper up one text line (8 scanlines), its sound, then the carriage back to the start of the
// line 4 columns at a time, the paper redrawn at each step
void Intro::CarriageReturn() {
    Trace(p, "E _CarriageReturn");
    V("_gYPos")++;                                           // (only its low byte: gYPos is an int)
    c(6);
    p.SetVW("_gSourcePtrBase", (uint16_t)(p.VW("_gSourcePtrBase") + 0x140));
    c(2 + 4 + 2 + 4 + 4 + 2 + 4);
    V("_gPaperSheetHeight") = (uint8_t)(V("_gPaperSheetHeight") + 8);
    c(4 + 2 + 2 + 4);
    c(6);
    DisplayPaperSheet();
    c(2 + 2 + 6);
    PlaySoundAsmXY(p.A("_ScrollPageData"));
    for (;;) {
        const uint8_t x = V("_gXPos");
        c(4 + 2);
        if (x < 3) { c(3); break; }                          // gXPos <= 2, stop
        c(2 + 2 + 2);
        if (x < 4) { c(3); break; }                          // underflow (went negative), stop
        c(2);
        V("_gXPos") = (uint8_t)(x - 4);
        c(4 + 6);
        DisplayPaperSheet();
        c(3);
    }
    p.SetVW("_gXPos", 1);
    c(2 + 4 + 2 + 4 + 3);
    DisplayPaperSheet();                                     // tail call: its RTS returns from CarriageReturn
    Trace(p, "X _CarriageReturn");
}

// ==== the module's library code (lib/unpack.s, lib/rand.s's rand32) ===================================================

// file_unpack_raw(dest, source, size): FilePack's LZ77 stream unpacked into dest until size bytes are out (a back
// reference can go a little past it, as on the Oric). Its time from the entry to the RTS.
void Intro::file_unpack_raw(uint16_t dest, uint16_t source, uint16_t size) {
    Trace(p, "E _file_unpack_raw");
    const uint16_t end = (uint16_t)(dest + size);
    c(20 + 20 + 28 + 3 + 7);
    uint16_t s = source, d = dest;
    uint8_t mask = 1;                                        // reg0: the token bits; 1 = reload
    for (;;) {
        // lsr reg0 / bne: a new byte of 8 token bits when it runs out
        Trace(p, "P unpack_loop");
        c(5);
        const uint8_t shifted = (uint8_t)(mask >> 1);
        bool literal;
        if (shifted) {
            literal = mask & 1;
            mask = shifted;
            c(3);
        } else {
            const uint8_t b = M(s);
            s++;
            c(2 + 5 + 5 + ((s & 0xFF) ? 3 : 2 + 5) + 2 + 3);
            literal = b & 1;
            mask = (uint8_t)(0x80 | (b >> 1));
        }
        uint8_t length;
        if (literal) {
            c(2 + 5);
            M(d) = M(s);
            s++;
            c(6 + 5 + ((s & 0xFF) ? 3 + 1 : 2 + 5) + 2 + 3);   // (the bne crosses a page)
            length = 1;
        } else {
            const uint8_t b0 = M(s), b1 = M((uint16_t)(s + 1));
            const uint16_t offset = (uint16_t)((b0 | ((b1 & 15) << 8)) + 1);
            length = (uint8_t)((b1 >> 4) + 3);
            const uint16_t from = (uint16_t)(d - offset);
            c(3 + 1 + 65 + PageCross(s, 1));                 // (the bcc to back_copy crosses a page)
            for (uint8_t y = 0; y < length;) {
                c(5 + PageCross(from, y));
                M((uint16_t)(d + y)) = M((uint16_t)(from + y));
                y++;
                c(6 + 2 + 3 + (y < length ? 3 : 2));
            }
            s = (uint16_t)(s + 2);                           // adc #1 with the cpy's carry: the token's 2 bytes
            c(2 + 3 + 2 + 3 + ((s & 0xFF) >= 2 ? 3 : 2 + 5 + 3));
        }
        // _UnpackEndLoop: dest += length; until dest reaches the end
        const unsigned sum = (unsigned)(d & 0xFF) + length;
        d = (uint16_t)(d + length);
        c(2 + 3 + 3 + 3 + (sum > 0xFF ? 2 + 5 : 3) + 3 + 3 + 3);
        if (d < end) { c(3 + 1); continue; }                // (the bcc back crosses a page)
        c(2 + 6);
        break;
    }
    Trace(p, "X _file_unpack_raw");
}

// rand32: randseed = randseed * 214013 + 2531011 (lib/mult32.s's mul32u: 32 shift steps, an add for every 1 bit of the
// old seed). Returns A, the new seed's top byte (his rand() macro tests it). Its time from the entry to the RTS.
// In IntroProgram.o mul32u sits across a page ($42E7-$4328): both its branches cross it (bcc SHIFT_R -> ROTATE_R and
// bne ROTATE_R -> SHIFT_R, 4 cycles taken), so a 0 bit takes 70 cycles (shifts 20, bcc 4, ROTATE_R 40, dex 2, bne 4)
// and a 1 bit 103 (bcc 2 and the add 35 instead); the last bne falls through (2). (The game's copy, in one page,
// takes 68 / 102: Port::Rand32's figures.)
uint8_t Intro::rand32() {
    Trace(p, "E _rand32");
    const uint16_t a = p.A("_randseedLow");
    uint32_t seed = (uint32_t)M(a) | ((uint32_t)M((uint16_t)(a + 1)) << 8) | ((uint32_t)M((uint16_t)(a + 2)) << 16) |
                    ((uint32_t)M((uint16_t)(a + 3)) << 24);
    int ones = 0;
    for (uint32_t s = seed; s; s >>= 1) ones += (int)(s & 1);
    c(48 + 6 + 16 + 32 * 70 - 2 + 33 * ones + 6 + 38 + 6);
    seed = seed * 214013u + 2531011u;
    for (int i = 0; i < 4; i++) M((uint16_t)(a + i)) = (uint8_t)(seed >> (8 * i));
    Trace(p, "X _rand32");
    return (uint8_t)(seed >> 24);
}

// lib/header.s osdk_start, then main()
void RunIntro(Port &p) {
    OsdkStart(p, MODULE_INTRO, p.A("osdk_stack"));
    Intro(p).Main();
}

const RegisterModule registerIntro({"LOADER_INTRO_PROGRAM", "IntroProgram.o", "symbols_IntroProgram", MODULE_INTRO, &RunIntro});

}   // namespace

// (called by Port::Run: the linker keeps this file, and its registration above, in the engine's link)
void LinkIntroModule() {}

}   // namespace Encounter

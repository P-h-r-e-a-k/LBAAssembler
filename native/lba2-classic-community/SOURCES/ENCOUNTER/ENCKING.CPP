// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// _PlayMonkeyKing (game_utils.s) and the Monkey King handheld (monkey_king_main.s), routine by routine.
//
// The player reaches it with USE GAME once the handheld game (TAKE GAME, child's bedroom) has its batteries (USE
// BATTERIES): game_text.s _UseGame shows the picture of the handheld being played and calls _PlayMonkeyKing. The menu's
// QUIT (DOWN DOWN then SPACE or RETURN) leaves it, back to the game where it was.
//
// His minigame program monkey_king.o is loaded at _Minigame ($D6A0) and its data (the sprites, the sprite tables, the
// LCD digit patterns, the sound effects) is used there as it is; its labels come from symbols_MonkeyKing, loaded over
// the game's map while it runs (that map holds the game's labels too, at the same addresses).
//
// 6502 time. Every Cycles() charge is his instructions' time on the path taken (kingasm.py's listing of his source
// against monkey_king.o), +1 for each indexed read that crosses a page (computed from the real addresses) and +1 for
// each taken branch that crosses one (only the ones marked "crosses a page" below do). Each routine charges its own
// jsr. The kernel routines it calls are charged by their paths: _ReadKeyNoBounce, _PlaySoundAsmXY, _VSync, and the
// OSDK's _memcpy/_memset behind MEMCPY/MEMSET.
#include "ENCPORT.H"
#include <cstdio>

namespace Encounter {

namespace {

// Tests only: all the 6502 time this file charged
long long kingCharged = 0;

int PageCross(uint16_t base, int index) { return ((base & 0xFF) + index) > 0xFF ? 1 : 0; }

// ==== the kernel's MEMCPY / MEMSET (params.h, kernel_main.s, the OSDK library) ========================================
// jsr _InlineMemcpy / .word dest / .word src / .word size: _InlineParamsToStack copies the six inline bytes to the C
// stack (sp), leaves tmp0 = 6 and tmp1 = the first inline byte; the OSDK's _memcpy leaves op1/op2/tmp and its own
// self-modified loop operands (memcpyloop+1/+2 and +4/+5). All those bytes stay in memory as his code leaves them.
// site: the address of the jsr in his _PlayMonkeyKing.

// _InlineParamsToStack's time for this site (the hardware stack's own page crossing is left out: his stack pointer
// stays far from $FD there)
int InlineParamsCycles(uint16_t site) {
    const uint16_t ret = (uint16_t)(site + 2);                       // the jsr's return address on the stack
    int c = 3 + 2 + 4 + 3 + 4 + 3 + 2 + 3 + 4 + 5;                   // sta tmp0 .. sta $0103,x
    c += ((ret & 0xFF) + 6 > 0xFF) ? 2 + 7 : 3;                      // bcc no_carry / inc $0104,x
    c += 5;                                                          // inc tmp1
    c += ((ret & 0xFF) == 0xFF) ? 2 + 5 : 3;                         // bne no_inc / inc tmp1+1
    c += 3 + 2;                                                      // ldy tmp0, dey
    for (int y = 5; y >= 0; y--) c += 5 + PageCross((uint16_t)(site + 3), y) + 6 + 2 + (y ? 3 : 2);
    return c + 6;
}

void InlineParams(Port &p, uint16_t site, const uint8_t params[6]) {
    const uint16_t sp = p.VW("sp");
    for (int i = 0; i < 6; i++) p.M((uint16_t)(sp + i)) = params[i];
    p.V("tmp0") = 6;
    p.SetVW("tmp1", (uint16_t)(site + 3));
}

// The OSDK's size split: tmp = -size_lo, x starts there, y = the number of 256-byte blocks begun
void OsdkSize(Port &p, uint16_t size, uint8_t &tmp, uint8_t &blocks, int &c) {
    const uint16_t sp = p.VW("sp");
    tmp = (uint8_t)(0 - (size & 0xFF));
    blocks = (uint8_t)((size >> 8) + ((size & 0xFF) ? 1 : 0));
    p.V("tmp") = tmp;
    c += 2 + 2 + 2 + 5 + PageCross(sp, 4) + 3 + 2 + 2 + 2 + 5 + PageCross(sp, 5) + 2 + 2;   // ldy #4 .. tay
    c += blocks ? 2 : 3;                                                                     // beq return
}

void InlineMemcpyAt(Port &p, uint16_t site, uint16_t dest, uint16_t src, uint16_t size) {
    const uint8_t params[6] = {(uint8_t)dest, (uint8_t)(dest >> 8), (uint8_t)src, (uint8_t)(src >> 8), (uint8_t)size, (uint8_t)(size >> 8)};
    InlineParams(p, site, params);
    int c = 6 + 2 + 6 + InlineParamsCycles(site) + 3;                // jsr _InlineMemcpy, lda #6, jsr, jmp _memcpy
    // get_2ptr
    const uint16_t sp = p.VW("sp");
    p.SetVW("op1", dest);
    p.SetVW("op2", src);
    c += 6 + 2 + 5 + PageCross(sp, 0) + 3 + 2 + 5 + PageCross(sp, 1) + 3 + 2 + 5 + PageCross(sp, 2) + 3 + 2 + 5 + PageCross(sp, 3) + 3 + 6;
    uint8_t tmp, blocks;
    OsdkSize(p, size, tmp, blocks, c);
    if (blocks) {
        c += 42;                                                     // the four self-modified operands
        const uint16_t loop = p.A("memcpyloop");
        uint16_t from = (uint16_t)(src - tmp), to = (uint16_t)(dest - tmp);
        p.SetMW((uint16_t)(loop + 1), from);
        p.SetMW((uint16_t)(loop + 4), to);
        uint8_t x = tmp;
        for (int b = blocks; b; b--) {
            do {
                p.M((uint16_t)(to + x)) = p.M((uint16_t)(from + x));
                c += 4 + PageCross(from, x) + 5 + 2;
                x++;
                c += x ? 3 : 2;
            } while (x);
            from = (uint16_t)(from + 256);
            to = (uint16_t)(to + 256);
            p.M((uint16_t)(loop + 2))++;
            p.M((uint16_t)(loop + 5))++;
            c += 6 + 6 + 2 + (b > 1 ? 3 : 2);
        }
    }
    p.Cycles(c + 6);                                                 // rts
    kingCharged += c + 6;
}

// jsr _InlineMemset / .word dest / .byt value,0 / .word size (his MEMSET(address,size,value) macro)
void InlineMemsetAt(Port &p, uint16_t site, uint16_t dest, uint8_t value, uint16_t size) {
    const uint8_t params[6] = {(uint8_t)dest, (uint8_t)(dest >> 8), value, 0, (uint8_t)size, (uint8_t)(size >> 8)};
    InlineParams(p, site, params);
    int c = 6 + 2 + 6 + InlineParamsCycles(site) + 3;                // jsr _InlineMemset, lda #6, jsr, jmp _memset
    const uint16_t sp = p.VW("sp");
    p.SetVW("op1", dest);
    p.M((uint16_t)(p.A("patch_memsetret_x") + 1)) = (uint8_t)dest;
    p.M((uint16_t)(p.A("patch_memsetret_a") + 1)) = (uint8_t)(dest >> 8);
    c += 2 + 5 + PageCross(sp, 0) + 3 + 4 + 2 + 5 + PageCross(sp, 1) + 3 + 4 + 2 + 5 + PageCross(sp, 2) + 3;   // .. pha
    uint8_t tmp, blocks;
    OsdkSize(p, size, tmp, blocks, c);
    if (blocks) {
        c += 2 + 3 + 3 + 4 + 3 + 2 + 4 + 4;                          // the self-modified operand, pla
        const uint16_t loop = p.A("memsetloop");
        uint16_t to = (uint16_t)(dest - tmp);
        p.SetMW((uint16_t)(loop + 1), to);
        uint8_t x = tmp;
        for (int b = blocks; b; b--) {
            do {
                p.M((uint16_t)(to + x)) = value;
                c += 5 + 2;
                x++;
                c += x ? 3 : 2;
            } while (x);
            to = (uint16_t)(to + 256);
            p.M((uint16_t)(loop + 2))++;
            c += 6 + 2 + (b > 1 ? 3 : 2);
        }
    }
    p.Cycles(c + 2 + 2 + 6);                                         // ldx #dest_lo, lda #dest_hi, rts
    kingCharged += c + 10;
}

// NMOS 6502 ADC in decimal mode (his _ScoreIncrement adds under SED)
uint8_t AdcDecimal(uint8_t a, uint8_t b, uint8_t &carry) {
    int al = (a & 0x0F) + (b & 0x0F) + carry;
    if (al >= 0x0A) al = ((al + 0x06) & 0x0F) + 0x10;
    int r = (a & 0xF0) + (b & 0xF0) + al;
    if (r >= 0xA0) r += 0x60;
    carry = r >= 0x100 ? 1 : 0;
    return (uint8_t)r;
}

enum { GAME_SPEED_UP = 250, GAME_DELAY = 64, CRANE_DELAY = 32, GIRDER_DELAY = 128, GIRDER_RAND_MASK = 7, GIRDER_COUNT_MAIN = 5 };
enum { STATUS_PLAYING = 0, STATUS_COLLIDED = 1, STATUS_FELL = 2, STATUS_WON = 3 };
enum { CRANE_DOWN = 0, CRANE_MID = 1, CRANE_HIGH = 2 };
enum { MENU_SLOW = 0, MENU_FAST = 1, MENU_QUIT = 2 };

// ==== monkey_king_main.s ==============================================================================================
// The minigame's state: its page-zero variables and BSS tables in memory at his addresses; here only their addresses
// and the sprite numbers (his SPRITE(label) = label - _FirstSprite), taken from symbols_MonkeyKing.
struct King {
    Port &p;
    // .zero
    uint16_t ptr_src, ptr_dst, current_score_bcd, current_score, rand_low, rand_high, tmp_width, tmp_height, b_tmp1,
        b_tmp2, player_status, mario_jmp_count, death_counter, hero_position, zp_y, crane_status, crane_position,
        hook_position, kong_position, fixation_count, game_speed_up, game_speed_tick, game_tick, crane_tick, girder_tick,
        girder_spawn_tick, kong_throw, menu_option, zp_start, zp_end;
    // .bss and the tables in his program
    uint16_t ScanlineTableLow, ScanlineTableHigh, SpriteDisplayState, SpriteRequestedState, SpriteTableLow,
        SpriteTableHigh, SpriteTableScreenX, SpriteTableScreenY, SpriteTableWidth, SpriteTableHeight, HookSequence_Start,
        HookSequence_End, TableCollisionCount, TableCollisionSrc, TableCollisionDst, SevenDigitPatterns, BottomGraphics,
        BssStart, BssEndClear, autoPatch, autoXRefresh, autoXPatch, slowBest, slowSession;
    // sprites
    uint8_t FirstBarrel, SecondFloorBarrel, BarrelInsertionLeft, BarrelInsertionMiddle, BarrelInsertionRight, LastBarrel,
        BarrelStartLeft, BarrelStartMiddle, BarrelStartRight, FirstGirder, FirstKong, FirstKongFalling, LastKong,
        FirstPlatform, FirstPlatformFalling, FirstHook, LastHook, FirstMario, FirstFloorMario, MarioLader_1,
        SecondFloorMario, MarioLader_2, ThirdFloorMario, MarioJump, FirstMarioJump, LastMario, FirstCrane, FirstCraneHook,
        FirstVictoryPose, LastCrane, FirstMarioHand, FirstCraneStick, FirstHeart, BestScore, GameMenuOption, CraneLabel,
        PlayerLives, LastSprite;
    int spriteCount;
    int refineCrossings = 0;                    // _RefineCharacters' page-crossing reads (the same every call)

    explicit King(Port &port);
    uint8_t &Z(uint16_t a) { return p.M(a); }
    uint8_t &SRS(int i) { return p.M((uint16_t)(SpriteRequestedState + i)); }
    void C(int n) { kingCharged += n; p.Cycles(n); }
    void Trace(const char *what) { if (p.onTrace) p.onTrace(what); }
    uint8_t S(const char *label) { return (uint8_t)(p.A(label) - p.A("_FirstSprite")); }

    void Main();
    void Init();
    uint8_t GameLoop();
    bool MarioEndSequence(uint8_t x);
    bool MarioCollideSequence();
    void RestartHero();
    void FullDeath();
    bool MarioFallSequence();
    bool MarioWinSequence();
    void LongDelay();
    void BlinkTemporization128();
    void BlinkTemporization(uint8_t x);
    void HandleCollisions();
    uint8_t GetRand();
    void CheckJumpPoints();
    void ScoreIncrementMulti(uint8_t x);
    void ScoreIncrement();
    void UpdateSessionScoreBest();
    void ScoreDisplay();
    void PrintScoreDigit(uint8_t a, uint8_t &x, bool called);
    void SpriteDraw(uint8_t x, uint8_t y);
    void SpriteErase(uint8_t x, uint8_t y);
    void HandleCrane();
    void MoveHero();
    uint8_t HeroMoveLeft(uint8_t y);
    void FlushKey();
    uint8_t WaitKey();
    uint8_t HandleKeys(uint8_t y);
    uint8_t HeroMoveRight(uint8_t y);
    uint8_t HeroMoveDown(uint8_t y);
    uint8_t HeroMoveUp(uint8_t y);
    uint8_t HeroMoveSpace(uint8_t y);
    uint8_t ScrollLeftTable(uint8_t y, uint8_t x);
    void MoveBarrels();
    void HandlePlatforms();
    void MoveGirders();
    void MoveKong();
    void RefreshAllSprites();
    void PatchSprites();
    void RefineCharacters(int call = 6);
    void DisplayCharsetMatrix();
    void ClearMemory();
    void GenerateScanlineTable();
    void GameInits();
    void RemoveLife();
    void DisplayLives();
    void Sound(const char *data);
    void Bleep() { Sound("_GameTickData"); }
    void Bloop() { Sound("_JumpData"); }
    void Success() { Sound("_SuccessData"); }
    // the kernel's routines it calls
    uint8_t ReadKeyNoBounce();
    void VSync();
};

King::King(Port &port) : p(port) {
    ptr_src = p.A("ptr_src"); ptr_dst = p.A("ptr_dst"); current_score_bcd = p.A("current_score_bcd");
    current_score = p.A("current_score"); rand_low = p.A("rand_low"); rand_high = p.A("rand_high");
    tmp_width = p.A("tmp_width"); tmp_height = p.A("tmp_height"); b_tmp1 = p.A("b_tmp1"); b_tmp2 = p.A("b_tmp2");
    player_status = p.A("player_status"); mario_jmp_count = p.A("mario_jmp_count"); death_counter = p.A("death_counter");
    hero_position = p.A("hero_position"); zp_y = p.A("zp_y"); crane_status = p.A("crane_status");
    crane_position = p.A("crane_position"); hook_position = p.A("hook_position"); kong_position = p.A("kong_position");
    fixation_count = p.A("fixation_count"); game_speed_up = p.A("game_speed_up"); game_speed_tick = p.A("game_speed_tick");
    game_tick = p.A("game_tick"); crane_tick = p.A("crane_tick"); girder_tick = p.A("girder_tick");
    girder_spawn_tick = p.A("girder_spawn_tick"); kong_throw = p.A("kong_throw"); menu_option = p.A("menu_option");
    zp_start = p.A("_zp_start_"); zp_end = p.A("_zp_end_");

    ScanlineTableLow = p.A("ScanlineTableLow"); ScanlineTableHigh = p.A("ScanlineTableHigh");
    SpriteDisplayState = p.A("SpriteDisplayState"); SpriteRequestedState = p.A("SpriteRequestedState");
    SpriteTableLow = p.A("SpriteTableLow"); SpriteTableHigh = p.A("SpriteTableHigh");
    SpriteTableScreenX = p.A("SpriteTableScreenX"); SpriteTableScreenY = p.A("SpriteTableScreenY");
    SpriteTableWidth = p.A("SpriteTableWidth"); SpriteTableHeight = p.A("SpriteTableHeight");
    HookSequence_Start = p.A("HookSequence_Start"); HookSequence_End = p.A("HookSequence_End");
    TableCollisionCount = p.A("TableCollisionCount"); TableCollisionSrc = p.A("TableCollisionSrc");
    TableCollisionDst = p.A("TableCollisionDst"); SevenDigitPatterns = p.A("SevenDigitPatterns");
    BottomGraphics = p.A("_BottomGraphics"); BssStart = p.A("_BssStart_"); BssEndClear = p.A("_BssEndClear_");
    autoPatch = p.A("_auto_patch");
    // His two "auto_x_offset = *+1" labels are local to their routines (the map keeps one name for both): the
    // immediate operand of the adc in each routine's loop_y
    autoXRefresh = (uint16_t)(p.A("_RefreshAllSprites") + 0x35);
    autoXPatch = (uint16_t)(p.A("_PatchSprites") + 0x31);
    slowBest = p.A("_gMonkeyKingSlowBestScoreBCD");
    slowSession = p.A("_gMonkeyKingSlowSessionBest");

    FirstBarrel = S("FirstBarrel"); SecondFloorBarrel = S("SecondFloorBarrel");
    BarrelInsertionLeft = S("BarrelInsertionLeft"); BarrelInsertionMiddle = S("BarrelInsertionMiddle");
    BarrelInsertionRight = S("BarrelInsertionRight"); LastBarrel = S("LastBarrel");
    BarrelStartLeft = S("BarrelStartLeft"); BarrelStartMiddle = S("BarrelStartMiddle"); BarrelStartRight = S("BarrelStartRight");
    FirstGirder = S("FirstGirder"); FirstKong = S("FirstKong"); FirstKongFalling = S("FirstKongFalling"); LastKong = S("LastKong");
    FirstPlatform = S("FirstPlatform"); FirstPlatformFalling = S("FirstPlatformFalling"); FirstHook = S("FirstHook");
    LastHook = S("LastHook"); FirstMario = S("FirstMario"); FirstFloorMario = S("FirstFloorMario");
    MarioLader_1 = S("MarioLader_1"); SecondFloorMario = S("SecondFloorMario"); MarioLader_2 = S("MarioLader_2");
    ThirdFloorMario = S("ThirdFloorMario"); MarioJump = S("MarioJump"); FirstMarioJump = S("FirstMarioJump");
    LastMario = S("LastMario"); FirstCrane = S("FirstCrane"); FirstCraneHook = S("FirstCraneHook");
    FirstVictoryPose = S("FirstVictoryPose"); LastCrane = S("LastCrane"); FirstMarioHand = S("FirstMarioHand");
    FirstCraneStick = S("FirstCraneStick"); FirstHeart = S("FirstHeart"); BestScore = S("BestScore");
    GameMenuOption = S("GameMenuOption"); CraneLabel = S("CraneLabel"); PlayerLives = S("PlayerLives");
    LastSprite = S("_LastSprite");
    spriteCount = LastSprite;                   // SPRITE_COUNT = _LastSprite-_FirstSprite

    for (int x = 0; x < 10; x++)
        for (int part = 0; part < 4; part++)
            for (int k = 0; k < 16; k++) refineCrossings += PageCross((uint16_t)(BottomGraphics + 40 * k + 10 * part), x);
    for (int x = 0; x < 20; x++)
        for (int part = 0; part < 2; part++)
            for (int k = 0; k < 8; k++) refineCrossings += PageCross((uint16_t)(BottomGraphics + 40 * (16 + k) + 20 * part), x);
}

// ---- the kernel's routines, with their time ----------------------------------------------------------------------

// _ReadKeyNoBounce (keyboard.s) from the jsr: its path depends on the buffer and oldKey
uint8_t King::ReadKeyNoBounce() {
    C(6 + 6 + 3 + 2);                           // jsr _ReadKeyNoBounce, jsr _ReadKey, php, sei (interrupt held off)
    const uint8_t count = p.V("gInternalKeyPressedCount");
    const uint8_t old = p.V("oldKey");
    uint8_t raw = 0;
    int c;
    if (count) {
        raw = p.V("gInternalKeyPressedBuffer", count - 1);
        c = 4 + 2 + 4 + PageCross((uint16_t)(p.A("gInternalKeyPressedBuffer") - 1), count) + 6 + 2 + 2 + 4 + 6;
    } else {
        c = 4 + 3 + 2 + 2 + 4 + 6;
    }
    const uint8_t x = p.ReadKeyNoBounce();
    if (raw == old) c += 4 + 3 + 2 + 6;                   // cpx oldKey, beq retz, ldx #0, rts
    else if (!raw) c += 4 + 2 + 4 + 2 + 3 + 2 + 6;        // .. stx oldKey, cpx #0, beq retz, ldx #0, rts
    else c += 4 + 2 + 4 + 2 + 2 + 6;                      // .. stx oldKey, cpx #0, rts
    C(c);
    return x;
}

// _VSync (kernel_main.s, the same code as _WaitIRQ): waits until _VblCounter changes. Port::WaitIRQ charges it all:
// jsr + lda before the interrupt, cmp/beq/rts after it
void King::VSync() {
    kingCharged += 6 + 3 + 12;
    p.WaitIRQ();
}

// Bleep / Bloop / Success: one of his three sound effects through _PlaySoundAsmXY
void King::Sound(const char *data) {
    C(6 + 2 + 2 + 3 + p.PlaySoundCycles());    // jsr, ldx #<data, ldy #>data, jmp _PlaySoundAsmXY (44 on, 13 off)
    if (p.V("_gSoundEnabled")) p.PlaySound(data);
}

// ---- _main ---------------------------------------------------------------------------------------------------------

// _main: saves page zero, prepares the charset, the screen tables and the sprites; then the menu, the games, and on
// QUIT page zero back and return
void King::Main() {
    C(6);                                       // jsr _Minigame
    Trace("King:main");
    Init();
    for (;;) {                                  // game_retry_loop
        FlushKey();
        GameInits();
        // Draw the player lives (3 lives)
        C(2 + 2);
        SpriteDraw(PlayerLives, 3);
        // Show all the sprites: the menu shows every segment of the LCD lit, like the real handheld
        C(2 + 2);
        SpriteDraw(0, LastSprite);
        C(2 + 3);
        Z(menu_option) = 0;
        uint8_t x;
        for (;;) {                              // menu_loop
            C(2 + 2);
            SpriteErase(GameMenuOption, 3);
            int c = 2 + 3;                      // lda #1, ldx menu_option
            x = Z(menu_option);
            if (x & 0x80) { c += 2 + 2; x = 2; } else c += 3;        // bpl not_negative / ldx #2
            c += 2;                             // cpx #3
            if (x >= 3) { c += 2 + 2; x = 0; } else c += 3;          // bcc not_overflow / ldx #0
            Z(menu_option) = x;
            SRS(GameMenuOption + x) = 1;
            c += 3 + 5 + 2;                     // stx menu_option, sta SpriteRequestedState+..,x, cpx #MENU_QUIT
            if (x == MENU_QUIT) {
                C(c + 4);                       // beq end_score_display (crosses a page)
            } else {
                c += 2 + 4 + 4 + 2;             // the slow mode best score, cpx #MENU_FAST
                uint16_t best = slowBest;
                if (x == MENU_FAST) { c += 2 + 4 + 4; best = p.A("_gMonkeyKingFastBestScoreBCD"); } else c += 3;
                Z((uint16_t)(current_score_bcd + 1)) = p.M((uint16_t)(best + 1));
                Z(current_score_bcd) = p.M(best);
                C(c + 3 + 3);
                ScoreDisplay();
            }
            RefreshAllSprites();
            Trace("King:menu");
            const uint8_t key = WaitKey();
            Trace("King:key");
            c = 2;                              // cpx #KEY_SPACE
            if (key == KEY_SPACE) { C(c + 3); break; }
            c += 2 + 2;
            if (key == KEY_RETURN) { C(c + 3); break; }
            c += 2 + 2;
            if (key == KEY_DOWN) { C(c + 3 + 5 + 3); Z(menu_option)++; continue; }
            c += 2 + 2;
            if (key == KEY_UP) { C(c + 3 + 5 + 3); Z(menu_option)--; continue; }
            C(c + 2 + 3);                       // jmp menu_loop
        }
        // exit_menu_loop
        x = Z(menu_option);
        C(3 + 2);
        if (x == MENU_QUIT) {
            C(2 + 2);
            for (int i = 0; i < 256; i++) p.M((uint16_t)i) = p.M((uint16_t)(0x200 + i));
            C(256 * 13 - 1);                    // lda $0200,x  sta $00,x  inx  bne
            Trace("King:quit");
            C(6);                               // rts
            return;
        }
        C(3 + 2);                               // bne start_game, cpx #MENU_FAST
        if (x == MENU_FAST) { C(2 + 5); Z(game_speed_tick) >>= 1; } else C(3);   // Double the game tick

        // Erase everything but the crane label and the lives
        C(2 + 2);
        SpriteErase(0, CraneLabel);
        RefreshAllSprites();
        C(2 + 3 * 4);
        Z((uint16_t)(current_score_bcd + 1)) = 0;
        Z(current_score_bcd) = 0;
        Z(current_score) = 0;
        Z((uint16_t)(current_score + 1)) = 0;
        BlinkTemporization128();
        // One life goes to the player
        RemoveLife();
        C(2 + 4);
        SRS(FirstMario) = 1;
        RefreshAllSprites();
        BlinkTemporization128();

        // Stay in the game loop while the hero still has some lives to spare
        for (;;) {                              // game_loop
            VSync();
            Trace("King:loop");
            x = GameLoop();
            if (!x) continue;
            if (!MarioEndSequence(x)) break;    // FullDeath: back to the selection menu
        }
    }
}

// The start of _main: page zero saved, the charsets, the screen tables and the sprites prepared
void King::Init() {
    C(2);                                       // ldx #0
    for (int x = 0; x < 256; x++) p.M((uint16_t)(0x200 + x)) = p.M((uint16_t)x);
    C(256 * 14 - 1);                            // lda $00,x  sta $0200,x  inx  bne
    RefineCharacters();
    DisplayCharsetMatrix();
    ClearMemory();
    GenerateScanlineTable();
    PatchSprites();
}

// game_loop after its _VSync, up to the jmp game_loop (0) or the branch to MarioEndSequence (player_status)
uint8_t King::GameLoop() {
    ScoreDisplay();
    MoveHero();
    // Move items
    C(3);
    if (!Z(game_tick)) {
        C(2 + 3 + 3);
        Z(game_tick) = Z(game_speed_tick);
        Bleep();                                // the "click"
        CheckJumpPoints();
        HandlePlatforms();
        MoveBarrels();
        MoveKong();
        DisplayLives();
    } else {
        C(3);
    }
    Z(game_tick)--;
    C(5 + 5);
    if (--Z(game_speed_up)) C(3);
    else { C(2 + 2 + 3 + 5); Z(game_speed_up) = GAME_SPEED_UP; Z(game_speed_tick)--; }
    MoveGirders();
    HandleCrane();
    RefreshAllSprites();
    HandleCollisions();
    const uint8_t x = Z(player_status);
    C(3);
    if (!x) { C(2 + 3); return 0; }             // jmp game_loop
    C(3);                                       // bne MarioEndSequence
    return x;
}

// MarioEndSequence: the end of a life, by how it ended. False: the last life is gone (FullDeath)
bool King::MarioEndSequence(uint8_t x) {
    C(2 + 3 * 5 + 2);
    Z(player_status) = STATUS_PLAYING;
    Z(game_tick) = 0;
    Z(crane_status) = 0;
    Z(crane_position) = CRANE_DOWN;
    Z(hook_position) = 0;
    if (x == STATUS_COLLIDED) { C(3); return MarioCollideSequence(); }
    C(2 + 2);
    if (x == STATUS_FELL) { C(4); return MarioFallSequence(); }      // beq crosses a page
    C(2 + 3);
    return MarioWinSequence();
}

// MarioCollideSequence: the hero blinks 8 times, then a life goes (or the game ends)
bool King::MarioCollideSequence() {
    Trace("King:collide");
    C(2 + 3);
    Z(death_counter) = 8;
    Bloop();
    for (;;) {                                  // blink_loop
        BlinkTemporization128();
        const uint8_t x = Z(hero_position);
        C(3 + 4 + PageCross(SpriteRequestedState, x) + 2 + 5);
        SRS(x) ^= 1;
        RefreshAllSprites();
        Bleep();
        C(5);
        if (--Z(death_counter)) C(3); else { C(2); break; }
    }
    // Was it the last life?
    C(2 + 4 + PageCross(SpriteDisplayState, PlayerLives));
    if (!p.M((uint16_t)(SpriteDisplayState + PlayerLives))) { C(4); FullDeath(); return false; }   // beq crosses a page
    C(2);
    RemoveLife();
    RestartHero();
    return true;
}

// RestartHero: the hero back at the start, the platforms and kong redrawn, a pause
void King::RestartHero() {
    // Erase lower crane with hook and mario
    C(2 + 4);
    SRS(FirstVictoryPose) = 0;
    RefreshAllSprites();
    LongDelay();
    HandlePlatforms();
    MoveKong();
    RefreshAllSprites();
    LongDelay();
    C(2 + 3);
    Z(hero_position) = FirstMario;
    // Erase the first barrels
    C(2 + 2);
    SpriteErase(0, 3);
    RefreshAllSprites();
    C(3 + 3 + 2 + 3);
    Z(game_tick) = Z(game_speed_tick);
    Z(mario_jmp_count) = 0;
    FlushKey();
    Trace("King:restart");
    C(3);                                       // jmp game_loop
}

// FullDeath: the session's best score, then back to the selection menu
void King::FullDeath() {
    Trace("King:gameover");
    UpdateSessionScoreBest();
    C(3);                                       // jmp game_retry_loop
}

// MarioFallSequence: the hero falls off the third floor, then blinks like a collision
bool King::MarioFallSequence() {
    BlinkTemporization128();
    const uint8_t x = Z(hero_position);
    C(3 + 2 + 5);
    SRS(x) = 0;
    C(2 + 2 + 3 + 5 + 3);                       // .. jmp MarioCollideSequence
    Z(hero_position) = (uint8_t)(MarioJump + 2);
    SRS(MarioJump + 2) = 1;
    return MarioCollideSequence();
}

// MarioWinSequence: the hero caught the hook: up with the crane, a platform fixation goes, 20 points; the fourth
// sends kong down (blinking platforms, 20 more points, hearts, the achievement)
bool King::MarioWinSequence() {
    Trace("King:win");
    // Move mario and the crate to the upper level
    BlinkTemporization128();
    // Erase all crane graphics
    C(2 + 2);
    SpriteErase(FirstCrane, (uint8_t)(LastCrane - FirstCrane));
    // Erase previous mario position
    C(2 + 4);
    SRS(MarioJump) = 0;
    // Draw upper crane with hook and mario
    C(2 + 4);
    SRS(FirstCrane + 2) = 1;
    // Remove one of the hooks and redraw them
    C(5);
    Z(fixation_count)--;
    HandlePlatforms();
    RefreshAllSprites();
    // Increment score
    C(2);
    ScoreIncrementMulti(20);
    // Check if it was the last platform
    C(3);
    if (!Z(fixation_count)) {
        C(2);
        // No more platform under kong: they blink, and only then fall
        C(2 + 3);
        Z(death_counter) = 4;
        for (;;) {                              // platform_blink
            C(2 + 2);
            for (int i = 0; i < 3; i++) {
                const uint8_t x = (uint8_t)(FirstPlatform + i);
                C(4 + PageCross(SpriteRequestedState, x) + 2 + 5 + 2 + 2 + (i < 2 ? 3 : 2));
                SRS(x) ^= 1;
            }
            RefreshAllSprites();
            Bleep();
            BlinkTemporization128();
            C(5);
            if (--Z(death_counter)) C(3); else { C(2); break; }
        }
        // Erase the old kong
        C(2 + 2);
        SpriteErase(FirstKong, (uint8_t)(LastKong - FirstKong));
        C(2 + 4 * 3);
        SRS(FirstPlatform + 0) = 0;
        SRS(FirstPlatform + 1) = 0;
        SRS(FirstPlatform + 2) = 0;
        // Display the fallen down platforms as well as kong
        C(2 + 4 * 4);
        SRS(FirstPlatformFalling + 0) = 1;
        SRS(FirstPlatformFalling + 1) = 1;
        SRS(FirstPlatformFalling + 2) = 1;
        SRS(FirstKongFalling) = 1;
        RefreshAllSprites();
        // Another 20 points bonus
        C(2);
        ScoreIncrementMulti(20);
        // Small hearts
        C(2 + 3);
        Z(death_counter) = 20;
        for (;;) {                              // hearts_blink
            const uint8_t d = --Z(death_counter);
            C(5 + 3 + 2 + 4 + 3 + 2 + 2 + 4);
            SRS(FirstHeart + 0) = d & 1;
            SRS(FirstHeart + 1) = (d >> 1) & 1;
            RefreshAllSprites();
            Bleep();
            C(2);
            BlinkTemporization(64);
            C(3);
            if (Z(death_counter)) C(3); else { C(2); break; }
        }
        // The achievement, written straight into _gAchievements (not through _UnlockAchievement)
        const uint16_t ach = (uint16_t)(p.A("_gAchievements") + ACHIEVEMENT_MONKEY_FALL / 8);
        const uint8_t bit = (uint8_t)(1 << (ACHIEVEMENT_MONKEY_FALL & 7));
        C(2 + 4);
        if (p.M(ach) & bit) C(3);
        else {
            C(2 + 4 + 4 + 2 + 4);
            p.M(ach) |= bit;
            p.V("_gAchievementsChanged") = 1;
        }
    } else {
        C(3);
    }
    // not_last_platform: move down to the intermediate level, erase the previous victory graphics
    C(2 + 4 * 2);
    SRS(FirstCrane + 2) = 0;
    SRS(FirstVictoryPose + 0) = 0;
    // Draw the crane with the hook and mario
    C(2 + 4 * 3);
    SRS(FirstCrane + 1) = 1;
    SRS(FirstCraneHook + 4) = 1;
    SRS(MarioJump) = 1;
    RefreshAllSprites();
    BlinkTemporization128();
    // Move down to the lower level
    C(2 + 4 * 3);
    SRS(FirstCrane + 1) = 0;
    SRS(FirstCraneHook + 4) = 0;
    SRS(MarioJump) = 0;
    // Draw the lower crane with the hook and mario
    C(2 + 4 * 2);
    SRS(FirstCrane + 0) = 1;
    SRS(FirstVictoryPose + 0) = 1;
    RefreshAllSprites();
    BlinkTemporization128();
    C(3);
    if (!Z(fixation_count)) { C(2 + 2 + 3); Z(fixation_count) = 4; } else C(3);
    C(3);                                       // jmp RestartHero
    RestartHero();
    return true;
}

// LongDelay: 25 frames
void King::LongDelay() {
    C(6 + 2);
    for (int y = 25; y; y--) {
        VSync();
        C(2 + (y > 1 ? 3 : 2));
    }
    C(6);
}

// BlinkTemporization_128 / BlinkTemporization: a busy loop of x * 256 rounds (x = 0: 256)
void King::BlinkTemporization128() { C(6 + 2 + 1798 * 128 + 5); }
void King::BlinkTemporization(uint8_t x) { C(6 + 1798 * (x ? x : 256) + 5); }

// HandleCollisions: the hero against the girders (on the ladder, in a second-floor jump) and the jump to the hook
void King::HandleCollisions() {
    const uint8_t y = Z(hero_position);
    int c = 6 + 3;
    const uint8_t checks[3][2] = {{(uint8_t)(FirstMarioJump + 2), (uint8_t)(FirstGirder + 3)},
                                  {(uint8_t)(FirstMarioJump + 3), (uint8_t)(FirstGirder + 2)},
                                  {MarioLader_2, (uint8_t)(FirstGirder + 0)}};
    for (const auto &check : checks) {
        c += 2;                                 // cpy
        if (y != check[0]) { c += 3; continue; }
        c += 2 + 4;
        if (SRS(check[1])) {                    // MarioDeadSequence
            C(c + 3 + 2 + 3 + 6);
            Z(player_status) = STATUS_COLLIDED;
            return;
        }
        c += 2;
    }
    c += 2;                                     // cpy #SPRITE(MarioJump)
    if (y == MarioJump) {
        // 2 = mario falling, 3 = mario winning by getting the hook
        c += 2 + 2 + 4;
        uint8_t x = STATUS_FELL;
        if (SRS(FirstCraneHook + 4)) { c += 2 + 2; x++; } else c += 3;
        c += 3;
        Z(player_status) = x;
    } else {
        c += 3;
    }
    C(c + 6);
}

// _GetRand: rand = rand * 17 + $3611, with his carries (the high byte's carry goes into the low byte's add)
uint8_t King::GetRand() {
    C(6 + 3 + 3 + 3 + 4 * (2 + 5) + 2 + 3 + 3 + 3 + 3 + 3 + 4 + 2 + 3 + 3 + 2 + 3 + 6);
    const uint8_t hi = Z(rand_high), lo = Z(rand_low);
    const uint16_t shifted = (uint16_t)(((hi << 8) | lo) << 4);      // asl / rol b_tmp1, four times
    const uint8_t a = (uint8_t)shifted;
    Z(b_tmp1) = (uint8_t)(shifted >> 8);
    int sum = a + lo;                                                // clc, adc rand_low
    const uint8_t low = (uint8_t)sum;
    sum = Z(b_tmp1) + hi + (sum >> 8);                               // lda b_tmp1, adc rand_high
    Z(rand_high) = (uint8_t)sum;
    sum = low + 0x11 + (sum >> 8);                                   // pla, adc #$11
    Z(rand_low) = (uint8_t)sum;
    sum = Z(rand_high) + 0x36 + (sum >> 8);                          // lda rand_high, adc #$36
    Z(rand_high) = (uint8_t)sum;
    return Z(rand_high);
}

// _CheckJumpPoints: a jump over a barrel scores (1 point on the first floor, 2 on the second)
void King::CheckJumpPoints() {
    const uint8_t y = Z(hero_position);
    int c = 6 + 3;
    const uint8_t jumps[4][3] = {{(uint8_t)(FirstMarioJump + 0), (uint8_t)(FirstBarrel + 0), 1},
                                 {(uint8_t)(FirstMarioJump + 1), (uint8_t)(FirstBarrel + 3), 1},
                                 {(uint8_t)(FirstMarioJump + 2), (uint8_t)(SecondFloorBarrel + 1), 2},
                                 {(uint8_t)(FirstMarioJump + 3), (uint8_t)(SecondFloorBarrel + 2), 2}};
    for (const auto &jump : jumps) {
        c += 2;                                 // cpy
        if (y != jump[0]) { c += 3; continue; }
        c += 2 + 4;
        if (!SRS(jump[1])) { c += 3; continue; }
        C(c + 2);
        c = 0;
        for (int i = 0; i < jump[2]; i++) ScoreIncrement();
    }
    C(c + 6);
}

// _ScoreIncrementMulti: x points one by one, each with its sound and a pause (death_counter is the loop's counter)
void King::ScoreIncrementMulti(uint8_t x) {
    C(6 + 3);
    Z(death_counter) = x;
    Bloop();
    for (;;) {                                  // score_loop
        ScoreIncrement();
        ScoreDisplay();
        Success();
        RefineCharacters();
        C(2);
        BlinkTemporization(32);
        C(5);
        if (--Z(death_counter)) C(3); else { C(2 + 6); break; }
    }
}

// _ScoreIncrement: one point: the BCD score (decimal mode), an extra life at 300, the best score of the mode, and the
// binary score
void King::ScoreIncrement() {
    int c = 6 + 3 + 3 + 2 + 2 + 2;              // jsr, pha, php, sei, sed, clc
    uint8_t carry = 0;
    const uint16_t bcdLow = (uint16_t)(current_score_bcd + 1);
    Z(bcdLow) = AdcDecimal(Z(bcdLow), 1, carry);
    Z(current_score_bcd) = AdcDecimal(Z(current_score_bcd), 0, carry);
    c += 3 + 2 + 3 + 3 + 2 + 3;
    // Extra life at 300 points
    c += 2 + 3;
    if (Z(current_score_bcd) == 0x03) {
        c += 2 + 2 + 3;
        if (Z(bcdLow) == 0x00) { c += 2 + 2 + 4; SRS(PlayerLives + 2) = 1; } else c += 3;
    } else {
        c += 3;
    }
    // The slow or the fast best score, by the mode
    c += 3 + 2 + 2;
    const uint8_t x = (uint8_t)(Z(menu_option) << 1);
    const uint8_t hi = Z(current_score_bcd), lo = Z(bcdLow);
    c += 3 + 4 + PageCross(slowBest, x);
    bool newHigh;
    if (hi < p.M((uint16_t)(slowBest + x))) { c += 3; newHigh = false; }
    else if (hi == p.M((uint16_t)(slowBest + x))) {
        c += 2 + 3;
        c += 3 + 4 + PageCross((uint16_t)(slowBest + 1), x);
        const uint8_t best = p.M((uint16_t)(slowBest + 1 + x));
        if (lo < best) { c += 3; newHigh = false; }
        else if (lo == best) { c += 2 + 3; newHigh = false; }
        else { c += 2 + 2; newHigh = true; }
    } else {
        c += 2 + 2 + 3;
        newHigh = true;
    }
    if (newHigh) {
        c += 3 + 5 + 3 + 5 + 2 + 4;
        p.M((uint16_t)(slowBest + x)) = hi;
        p.M((uint16_t)(slowBest + 1 + x)) = lo;
        SRS(BestScore) = 1;
    }
    c += 4 + 5;                                 // plp, inc current_score
    if (!++Z(current_score)) { c += 2 + 5; Z((uint16_t)(current_score + 1))++; } else c += 3;
    C(c + 4 + 6);                               // pla, rts
}

// _UpdateSessionScoreBest: the session's best (binary) score of the mode
void King::UpdateSessionScoreBest() {
    int c = 6 + 3 + 2 + 2;
    const uint8_t x = (uint8_t)(Z(menu_option) << 1);
    const uint8_t hi = Z((uint16_t)(current_score + 1)), lo = Z(current_score);
    c += 3 + 4 + PageCross((uint16_t)(slowSession + 1), x);
    bool newBest;
    const uint8_t bestHi = p.M((uint16_t)(slowSession + 1 + x));
    if (hi < bestHi) { c += 3; newBest = false; }
    else if (hi == bestHi) {
        c += 2 + 3;
        c += 3 + 4 + PageCross(slowSession, x);
        const uint8_t bestLo = p.M((uint16_t)(slowSession + x));
        if (lo < bestLo) { c += 3; newBest = false; }
        else if (lo == bestLo) { c += 2 + 3; newBest = false; }
        else { c += 2 + 2; newBest = true; }
    } else {
        c += 2 + 2 + 3;
        newBest = true;
    }
    if (newBest) {
        c += 3 + 5 + 3 + 5;
        p.M((uint16_t)(slowSession + 1 + x)) = hi;
        p.M((uint16_t)(slowSession + x)) = lo;
    }
    C(c + 6);
}

// ScoreDisplay: the four BCD digits as LCD digits in the bottom graphics (the last one falls into PrintScoreDigit)
void King::ScoreDisplay() {
    C(6 + 2);
    uint8_t x = 0;
    C(3 + 8);
    PrintScoreDigit((uint8_t)(Z(current_score_bcd) >> 4), x, true);
    C(3 + 2);
    PrintScoreDigit(Z(current_score_bcd) & 15, x, true);
    C(3 + 8);
    PrintScoreDigit((uint8_t)(Z((uint16_t)(current_score_bcd + 1)) >> 4), x, true);
    C(3 + 2);
    PrintScoreDigit(Z((uint16_t)(current_score_bcd + 1)) & 15, x, false);
}

// PrintScoreDigit: digit a (5 bytes of SevenDigitPatterns) into column 36+x of the bottom graphics, lines 14 to 22
void King::PrintScoreDigit(uint8_t a, uint8_t &x, bool called) {
    int c = (called ? 6 : 0) + 3 + 2 + 2 + 2 + 3 + 2 + 2 + 3 + 2 + 2 + 3 + 2;
    Z(b_tmp1) = a;
    const uint8_t times5 = (uint8_t)((uint8_t)(a << 2) + a);
    const int lo = times5 + (SevenDigitPatterns & 0xFF);
    const uint16_t src = (uint16_t)(((SevenDigitPatterns >> 8) + (lo >> 8)) << 8 | (lo & 0xFF));
    p.SetMW(ptr_src, src);
    static const int lines[5][3] = {{14, -1, -1}, {15, 16, 17}, {18, -1, -1}, {19, 20, 21}, {22, -1, -1}};
    for (int y = 0; y < 5; y++) {
        const uint8_t v = p.M((uint16_t)(src + y));
        c += 5 + PageCross(src, y) + (y < 4 ? 2 : 0);
        for (int line : lines[y]) {
            if (line < 0) continue;
            p.M((uint16_t)(BottomGraphics + 36 + 40 * line + x)) = v;
            c += 5;
        }
    }
    x++;
    C(c + 2 + 6);                               // inx, rts
}

// SpriteDraw / SpriteErase: y sprites from x shown / hidden (y = 0: 256)
void King::SpriteDraw(uint8_t x, uint8_t y) {
    const int n = y ? y : 256;
    for (int i = 0; i < n; i++) SRS((uint8_t)(x + i)) = 1;
    C(6 + 2 + 3 + 12 * n - 1 + 6);
}

void King::SpriteErase(uint8_t x, uint8_t y) {
    const int n = y ? y : 256;
    for (int i = 0; i < n; i++) SRS((uint8_t)(x + i)) = 0;
    C(6 + 2 + 12 * n - 1 + 6);
}

// HandleCrane: once started, the crane goes up a level and its hook swings through HookSequence, one step per
// CRANE_DELAY frames; then the stick and the crane are drawn
void King::HandleCrane() {
    int c = 6 + 3;
    if (!Z(crane_status)) {
        c += 3;
    } else {
        c += 2 + 5;
        if (--Z(crane_tick)) {
            c += 3;
        } else {
            c += 2 + 2 + 3 + 3;
            Z(crane_tick) = CRANE_DELAY;
            uint8_t x = Z(crane_position);
            bool endMid = false;
            if (!x) {
                c += 2 + 5 + 3;                 // down: inc crane_position
                Z(crane_position)++;
            } else {
                c += 3 + 2;
                if (--x) {
                    c += 3;
                    endMid = true;
                } else {
                    c += 2 + 3 + 2;             // mid
                    if (Z(hook_position) == HookSequence_End - HookSequence_Start) { c += 3; endMid = true; }
                    else { c += 2 + 5 + 3; Z(hook_position)++; }
                }
            }
            if (endMid) {
                c += 2 + 3 + 3 + 3;
                Z(crane_position) = 0;
                Z(crane_status) = 0;
                Z(hook_position) = 0;
            }
        }
    }
    // Display the crane control handle
    const uint8_t a = Z(crane_status);
    SRS(FirstCraneStick + 1) = a;
    SRS(FirstCraneStick + 0) = a ^ 1;
    c += 3 + 2 + 5 + 2 + 2 + 5;
    // Erase all crane graphics
    C(c + 2 + 2);
    SpriteErase(FirstCrane, (uint8_t)(LastCrane - FirstCrane));
    // Draw the crane at its position
    c = 2 + 3 + 5;
    SRS(FirstCrane + Z(crane_position)) = CRANE_MID;
    // Draw the hook at its position.
    // Quirk kept: hook_position reaches 13 = HookSequence_End-HookSequence_Start for one crane step: the byte read is
    // then the first byte of MoveHero's code (ldx = $A2), so the 1 goes to SpriteRequestedState+162, past the table
    // (a BSS byte nothing reads), and no hook shows for that step
    c += 3 + 2;
    if (Z(crane_position) == CRANE_MID) {
        const uint8_t h = Z(hook_position);
        c += 2 + 3 + 4 + PageCross(HookSequence_Start, h) + 2 + 2 + 5;
        SRS(p.M((uint16_t)(HookSequence_Start + h))) = 1;
    } else {
        c += 3;
    }
    C(c + 6);
}

// MoveHero: the jump in progress lands, or the keyboard moves the hero; then mario's sprite, his hand on the crane
// stick, and a "click" when he moved
void King::MoveHero() {
    C(6 + 2 + 2);
    SpriteErase(FirstMario, (uint8_t)(LastMario - FirstMario));
    uint8_t y = Z(hero_position);
    int c = 3 + 3;
    if (Z(mario_jmp_count)) {
        c += 2 + 5;
        if (--Z(mario_jmp_count)) {
            c += 3;
        } else {
            c += 2 + 2;
            if (y == FirstMarioJump + 0) { c += 2 + 2 + 3; y = FirstFloorMario; }
            else {
                c += 3 + 2;
                if (y == FirstMarioJump + 1) { c += 2 + 2 + 3; y = (uint8_t)(FirstFloorMario + 3); }
                else {
                    c += 3 + 2;
                    if (y == FirstMarioJump + 2) { c += 2 + 2 + 3; y = (uint8_t)(SecondFloorMario + 1); }
                    else {
                        c += 3 + 2;
                        if (y == FirstMarioJump + 3) { c += 2 + 2 + 3; y = (uint8_t)(SecondFloorMario + 2); }
                        else c += 3 + 3;
                    }
                }
            }
        }
        C(c);
    } else {
        C(c + 3);
        y = HandleKeys(y);                      // y: the hero's position all along
    }
    // Draw the new position
    c = 2 + 5 + 2 + 4 + 4 + 2;
    SRS(y) = 1;
    // Mario's arm
    SRS(FirstMarioHand + 0) = 0;
    SRS(FirstMarioHand + 1) = 0;
    if (y == ThirdFloorMario) {
        c += 2 + 3 + 2 + 5 + 2 + 2 + 5;
        const uint8_t a = Z(crane_status);
        SRS(FirstMarioHand + 1) = a;
        SRS(FirstMarioHand + 0) = a ^ 1;
    } else {
        c += 3;
    }
    c += 3;
    if (y == Z(hero_position)) { C(c + 3 + 6); return; }
    C(c + 2 + 3);
    Z(hero_position) = y;
    Bloop();                                    // the "click"
    C(6);
}

// HeroMoveLeft: third floor: left (at the crane stick: start the crane); second floor (reversed): one step unless a
// barrel is there; first floor: one step left unless a barrel is there
uint8_t King::HeroMoveLeft(uint8_t y) {
    int c = 2;
    if (y >= ThirdFloorMario + 1) {
        c += 2 + 2;
        if (y >= MarioJump) { C(c + 3 + 6); return y; }
        C(c + 2 + 2 + 6);
        return (uint8_t)(y - 1);
    }
    c += 3 + 2;
    if (y == ThirdFloorMario) {
        // Activate the crane
        C(c + 2 + 2 + 3 + 6);
        Z(crane_status) = 1;
        return y;
    }
    c += 3 + 2;
    if (y >= SecondFloorMario) {
        c += 2 + 2;
        if (y >= MarioLader_2) { C(c + 3 + 6); return y; }
        const uint8_t x = (uint8_t)(y - (SecondFloorMario - SecondFloorBarrel));
        c += 2 + 2 + 2 + 2 + 2 + 4 + PageCross(SpriteRequestedState, x);
        if (SRS(x)) { C(c + 3 + 2 + 3 + 6); Z(player_status) = STATUS_COLLIDED; return y; }
        C(c + 2 + 2 + 6);
        return (uint8_t)(y + 1);
    }
    c += 3 + 2;
    if (y < FirstFloorMario + 1) { C(c + 3 + 6); return y; }
    const uint8_t x = (uint8_t)(y - (FirstFloorMario - FirstBarrel));
    c += 2 + 2 + 2 + 2 + 2 + 4 + PageCross((uint16_t)(SpriteRequestedState - 1), x);
    if (p.M((uint16_t)(SpriteRequestedState - 1 + x))) { C(c + 3 + 2 + 3 + 6); Z(player_status) = STATUS_COLLIDED; return y; }
    C(c + 2 + 2 + 6);
    return (uint8_t)(y - 1);
}

// _FlushKey: drops the keys waiting
void King::FlushKey() {
    C(6);
    while (ReadKeyNoBounce()) C(3);
    C(2 + 6);
}

// _WaitKey: polls _ReadKeyNoBounce until it gives a key -- a busy loop, no wait for the interrupt between polls
uint8_t King::WaitKey() {
    C(6);
    for (;;) {
        const uint8_t x = ReadKeyNoBounce();
        if (x) { C(2 + 6); return x; }
        C(3);
        // Once the buffer is empty and oldKey is 0, every poll gives 0 again until the interrupt brings a key: his loop
        // spins (56 cycles a poll) up to the next frame; natively the thread waits for it there
        if (!p.V("gInternalKeyPressedCount") && !p.V("oldKey")) p.WaitIRQ();
    }
}

// HandleKeys: the key of this frame moves the hero
uint8_t King::HandleKeys(uint8_t y) {
    C(6);
    const uint8_t x = ReadKeyNoBounce();
    int c = 2;
    if (x == KEY_LEFT) { C(c + 3); return HeroMoveLeft(y); }
    c += 2 + 2;
    if (x == KEY_RIGHT) { C(c + 3); return HeroMoveRight(y); }
    c += 2 + 2;
    if (x == KEY_DOWN) { C(c + 4); return HeroMoveDown(y); }         // beq crosses a page
    c += 2 + 2;
    if (x == KEY_UP) { C(c + 4); return HeroMoveUp(y); }             // beq crosses a page
    c += 2 + 2;
    if (x == KEY_SPACE) { C(c + 4); return HeroMoveSpace(y); }       // beq crosses a page
    C(c + 2 + 6);
    return y;
}

// HeroMoveRight: off the third floor's right end (a fall); third floor: right; second floor (reversed): one step
// unless a barrel is there; first floor: one step right unless a barrel is there
uint8_t King::HeroMoveRight(uint8_t y) {
    int c = 2;
    if (y == ThirdFloorMario + 2) {
        // 0=playing 1=mario collide 2=mario fell 3=mario win
        C(c + 2 + 2 + 2 + 3 + 6);
        Z(player_status) = STATUS_FELL;
        return (uint8_t)(MarioJump + 1);
    }
    c += 3 + 2;
    if (y >= ThirdFloorMario) {
        c += 2 + 2;
        if (y >= MarioJump - 1) { C(c + 4 + 6); return y; }         // bcs crosses a page
        C(c + 2 + 2 + 6);
        return (uint8_t)(y + 1);
    }
    c += 3 + 2;
    if (y >= SecondFloorMario + 1) {
        c += 2 + 2;
        if (y >= MarioLader_2) { C(c + 4 + 6); return y; }          // bcs crosses a page
        const uint8_t x = (uint8_t)(y - (SecondFloorMario - SecondFloorBarrel));
        c += 2 + 2 + 2 + 2 + 2 + 4 + PageCross((uint16_t)(SpriteRequestedState - 1), x);
        if (p.M((uint16_t)(SpriteRequestedState - 1 + x))) { C(c + 3 + 2 + 3 + 6); Z(player_status) = STATUS_COLLIDED; return y; }
        C(c + 2 + 2 + 6);
        return (uint8_t)(y - 1);
    }
    c += 4 + 2;                                 // bcc check_first_floor crosses a page
    if (y >= SecondFloorMario - 1) { C(c + 3 + 6); return y; }
    const uint8_t x = (uint8_t)(y - (FirstFloorMario - FirstBarrel));
    c += 2 + 2 + 2 + 2 + 2 + 4 + PageCross(SpriteRequestedState, x);
    if (SRS(x)) { C(c + 3 + 2 + 3 + 6); Z(player_status) = STATUS_COLLIDED; return y; }
    C(c + 2 + 2 + 6);
    return (uint8_t)(y + 1);
}

// HeroMoveDown: down the ladders
uint8_t King::HeroMoveDown(uint8_t y) {
    int c = 2;
    if (y >= MarioLader_2) {
        c += 2 + 2;
        if (y >= ThirdFloorMario + 1) { C(c + 3 + 6); return y; }
        C(c + 2 + 2 + 6);
        return (uint8_t)(y - 1);
    }
    c += 3 + 2;
    if (y != SecondFloorMario) { C(c + 3 + 6); return y; }
    C(c + 2 + 2 + 6);
    return (uint8_t)(y - 1);
}

// HeroMoveUp: up the ladders
uint8_t King::HeroMoveUp(uint8_t y) {
    int c = 2;
    if (y >= MarioLader_2 - 1) {
        c += 2 + 2;
        if (y >= ThirdFloorMario) { C(c + 3 + 6); return y; }
        C(c + 2 + 2 + 6);
        return (uint8_t)(y + 1);
    }
    c += 3 + 2;
    if (y != MarioLader_1) { C(c + 3 + 6); return y; }
    C(c + 2 + 2 + 6);
    return (uint8_t)(y + 1);
}

// HeroMoveSpace: a jump from one of the five jump points (the last one: to the crane's hook)
uint8_t King::HeroMoveSpace(uint8_t y) {
    const uint8_t points[5][2] = {{FirstFloorMario, FirstMarioJump},
                                  {(uint8_t)(FirstFloorMario + 3), (uint8_t)(FirstMarioJump + 1)},
                                  {(uint8_t)(SecondFloorMario + 1), (uint8_t)(FirstMarioJump + 2)},
                                  {(uint8_t)(SecondFloorMario + 2), (uint8_t)(FirstMarioJump + 3)},
                                  {(uint8_t)(ThirdFloorMario + 2), MarioJump}};
    int c = 0;
    for (const auto &point : points) {
        c += 2;
        if (y != point[0]) { c += 3; continue; }
        // validate_jump
        C(c + 2 + 2 + 3 + 3 + 3 + 6);
        Z(mario_jmp_count) = Z(game_speed_tick);
        return point[1];
    }
    C(c + 6);
    return y;
}

// ScrollLeftTable: x barrels from y move one step down their track; returns the one that leaves it
uint8_t King::ScrollLeftTable(uint8_t y, uint8_t x) {
    int c = 6 + 4 + PageCross(SpriteRequestedState, y) + 3;
    const uint8_t ejected = SRS(y);
    do {
        c += 4 + PageCross((uint16_t)(SpriteRequestedState + 1), y) + 5 + 2 + 5 + 2 + 2;
        SRS(y) = SRS(y + 1);
        SRS(y + 1) = 0;
        y++;
        x--;
        c += x ? 3 : 2;
    } while (x);
    C(c + 4 + 6);
    return ejected;
}

// MoveBarrels: a barrel on the hero's spot ends the life; else all the barrels move one step (the three columns under
// kong feed the third floor)
void King::MoveBarrels() {
    int c = 6 + 2 + 3;
    Z(b_tmp1) = 6;
    for (;;) {                                  // outer_loop
        uint8_t y = Z(b_tmp1);
        c += 3 + 4 + PageCross((uint16_t)(TableCollisionCount - 1), y) + 3;
        Z(b_tmp2) = p.M((uint16_t)(TableCollisionCount - 1 + y));
        c += 4 + PageCross((uint16_t)(TableCollisionSrc - 1), y) + 4 + PageCross((uint16_t)(TableCollisionDst - 1), y) + 2;
        uint8_t x = p.M((uint16_t)(TableCollisionSrc - 1 + y));
        y = p.M((uint16_t)(TableCollisionDst - 1 + y));
        for (;;) {                              // loop
            c += 4 + PageCross(SpriteRequestedState, x);
            if (SRS(x)) {
                c += 2 + 4 + PageCross(SpriteRequestedState, y);
                if (SRS(y)) {
                    C(c + 2 + 2 + 3 + 6);
                    Z(player_status) = STATUS_COLLIDED;
                    return;
                }
                c += 3;
            } else {
                c += 3;
            }
            x++;
            y++;
            c += 2 + 2 + 5;
            if (--Z(b_tmp2)) c += 3; else { c += 2; break; }
        }
        c += 5;
        if (--Z(b_tmp1)) c += 3; else { c += 2; break; }
    }
    C(c);
    // Scroll the first series
    C(2 + 2);
    ScrollLeftTable(0, (uint8_t)(LastBarrel - FirstBarrel - 1));
    // Scroll the three top ones
    const uint8_t insertion[3] = {BarrelInsertionLeft, BarrelInsertionMiddle, BarrelInsertionRight};
    for (int i = 0; i < 3; i++) {
        C(2 + 2);
        const uint8_t a = ScrollLeftTable((uint8_t)(LastBarrel + 3 * i), 2);
        C(4 + 4);
        SRS(insertion[i]) |= a;
    }
    C(6);
}

// HandlePlatforms: the platforms and their remaining fixations (hooks)
void King::HandlePlatforms() {
    // Start by erasing all the platform data
    C(6 + 2 + 2);
    SpriteErase(FirstPlatform, (uint8_t)(LastHook - FirstPlatform));
    int c = 2 + 3;
    uint8_t y = Z(fixation_count);
    if (!y) {
        c += 4;                                 // beq skip crosses a page
    } else {
        c += 2;
        do {
            SRS(FirstHook - 1 + y) = 1;
            y--;
            c += 5 + 2 + (y ? 4 : 2);           // bne loop crosses a page
        } while (y);
    }
    c += 2 + 2 + 2;
    for (int i = 0; i < 3; i++) SRS(FirstPlatform + i) = 1;
    C(c + 3 * 12 - 1 + 6);
}

// MoveGirders: every GIRDER_DELAY frames the girders move one step; a new one comes at random intervals
void King::MoveGirders() {
    int c = 6 + 5;
    if (--Z(girder_tick)) { C(c + 3 + 6); return; }
    c += 2 + 2 + 3 + 2;
    Z(girder_tick) = GIRDER_DELAY;
    // Move them all by one tick
    for (int x = 0; x < GIRDER_COUNT_MAIN - 1; x++) {
        SRS(FirstGirder + x) = SRS(FirstGirder + 1 + x);
        c += 4 + PageCross((uint16_t)(SpriteRequestedState + FirstGirder + 1), x) + 5 + 2 + 2 + (x < GIRDER_COUNT_MAIN - 2 ? 3 : 2);
    }
    // And clear/set the last one depending on the random
    uint8_t a = 0;
    c += 2 + 5;
    if ((int8_t)--Z(girder_spawn_tick) >= 0) {
        c += 3;
    } else {
        C(c + 2);
        c = 0;
        a = GetRand() & GIRDER_RAND_MASK;
        Z(girder_spawn_tick) = a;
        a = 1;
        c += 2 + 3 + 2;
    }
    SRS(FirstGirder + GIRDER_COUNT_MAIN - 1) = a;
    C(c + 4 + 6);
}

// MoveKong: kong throws the barrel he holds, or moves / starts a throw at random; then his sprites
void King::MoveKong() {
    // Start by erasing all the kong data
    C(6 + 2 + 2);
    SpriteErase(FirstKong, (uint8_t)(LastKong - FirstKong));
    int c = 3;
    if (Z(kong_throw)) {
        // Throw a barrel
        c += 2 + 2 + 3 + 2 + 2 + 3;
        Z(kong_throw) = 0;
        uint8_t x = BarrelStartLeft, y = Z(kong_position);
        if (!y) c += 3;
        else {
            c += 2 + 2 + 2;
            x = BarrelStartMiddle;
            if (!--y) c += 3; else { c += 2 + 2; x = BarrelStartRight; }
        }
        SRS(x) = 1;
        c += 5 + 3;                             // jmp end
    } else {
        // And now move kong
        C(c + 3);
        c = 0;
        GetRand();
        const uint8_t x = Z(kong_position), a = Z(rand_low);
        c += 3 + 3 + 2;
        // Quirk kept, flag-exact: "right" ends with bcc after cpx #2; with kong further right than 2 (never in play)
        // the carry is set and it falls into throw_barrel and on into left
        bool carry = false, toThrow = false, toLeft = false;
        if (a < 40) { c += 3; toThrow = true; carry = false; }
        else {
            c += 2 + 2;
            if (a < 140) { c += 3; toLeft = true; }
            else {
                c += 2 + 2;
                if (a >= 220) c += 3;
                else {
                    c += 2 + 2;                 // right: cpx #2
                    if (x == 2) c += 3;
                    else {
                        c += 2 + 5;
                        Z(kong_position)++;
                        carry = x >= 2;
                        if (!carry) c += 3; else { c += 2; toThrow = true; }
                    }
                }
            }
        }
        if (toThrow) {
            c += 2 + 3;
            Z(kong_throw) = 1;
            if (!carry) c += 3; else { c += 2; toLeft = true; }
        }
        if (toLeft) {
            c += 2;
            if (!x) c += 3; else { c += 2 + 5; Z(kong_position)--; }
        }
    }
    // end: draw him
    c += 2 + 3;
    uint8_t a = 0, x = Z(kong_position);
    if (!x) c += 3;
    else {
        c += 2 + 2;
        if (x == 1) { c += 3 + 2 + 2; a = 4; }
        else { c += 2 + 2 + 2 + 2 + 2; a = 8; }
    }
    x = (uint8_t)(a + 1);
    uint8_t y = 3;
    c += 2 + 2 + 2 + 3;
    if (!Z(kong_throw)) c += 3; else { c += 2 + 2 + 2; y--; x--; }
    c += 3 + 2;
    Z(b_tmp1) = y;
    for (;;) {                                  // loop_draw
        SRS(FirstKong + x) = 1;
        x++;
        c += 5 + 2 + 5;
        if (--Z(b_tmp1)) c += 3; else { c += 2; break; }
    }
    C(c + 6);
}

// _RefreshAllSprites: every sprite whose state changed is XORed onto the screen (rows 200+ are the bottom graphics),
// then the bottom graphics go to the charsets (jmp _RefineCharacters)
void King::RefreshAllSprites() {
    C(6 + 2);
    for (int x = 0; x < spriteCount; x++) {
        int c = 4 + PageCross(SpriteRequestedState, x) + 4 + PageCross(SpriteDisplayState, x);
        const uint8_t want = SRS(x);
        uint8_t &shown = p.M((uint16_t)(SpriteDisplayState + x));
        if (want == shown) {
            c += 4;                             // beq skip_sprite crosses a page
        } else {
            c += 2 + 5;
            shown = want;                       // Update the sprite status
            uint16_t src = (uint16_t)(p.M((uint16_t)(SpriteTableLow + x)) | p.M((uint16_t)(SpriteTableHigh + x)) << 8);
            const uint8_t w = p.M((uint16_t)(SpriteTableWidth + x));
            const uint8_t sx = p.M((uint16_t)(SpriteTableScreenX + x));
            p.SetMW(ptr_src, src);
            Z(tmp_width) = w;
            Z(tmp_height) = p.M((uint16_t)(SpriteTableHeight + x));
            p.M(autoXRefresh) = sx;
            Z(zp_y) = p.M((uint16_t)(SpriteTableScreenY + x));
            c += 4 + PageCross(SpriteTableLow, x) + 3 + 4 + PageCross(SpriteTableHigh, x) + 3;
            c += 4 + PageCross(SpriteTableWidth, x) + 3 + 4 + PageCross(SpriteTableHeight, x) + 3;
            c += 4 + PageCross(SpriteTableScreenX, x) + 4 + 4 + PageCross(SpriteTableScreenY, x) + 3;
            for (;;) {                          // loop_y
                const uint8_t y = Z(zp_y)++;
                const int lo = p.M((uint16_t)(ScanlineTableLow + y)) + sx;
                const uint16_t dst = (uint16_t)(((p.M((uint16_t)(ScanlineTableHigh + y)) + (lo >> 8)) << 8) | (lo & 0xFF));
                p.SetMW(ptr_dst, dst);
                c += 3 + 5 + 2 + 4 + PageCross(ScanlineTableLow, y) + 2 + 3 + 4 + PageCross(ScanlineTableHigh, y) + 2 + 3 + 2;
                uint8_t yy = 0;
                do {
                    p.M((uint16_t)(dst + yy)) ^= p.M((uint16_t)(src + yy));
                    c += 5 + PageCross(src, yy) + 5 + PageCross(dst, yy) + 6 + 2 + 3;
                    yy++;
                    c += yy != w ? 3 : 2;
                } while (yy != w);
                src = (uint16_t)(src + w);
                p.SetMW(ptr_src, src);
                c += 2 + 3 + 3 + 3 + 3 + 2 + 3 + 5;
                if (--Z(tmp_height)) c += 4;    // bne loop_y crosses a page
                else { c += 2; break; }
            }
        }
        c += 2 + 2 + (x + 1 < spriteCount ? 4 : 2);   // bne loop_sprite crosses a page
        C(c);
    }
    C(3);                                       // jmp _RefineCharacters
    RefineCharacters(0);
}

// _PatchSprites: at startup, each sprite marked (bit 7 of its screen X) is masked with the picture under it, so the
// LCD segments keep the handheld's printed background
void King::PatchSprites() {
    C(6 + 2);
    for (int x = 0; x < spriteCount; x++) {
        uint8_t sx = p.M((uint16_t)(SpriteTableScreenX + x));
        int c = 4 + PageCross(SpriteTableScreenX, x);
        if (!(sx & 0x80)) {
            c += 3;
        } else {
            c += 2 + 2 + 5 + 4;
            sx &= 127;
            p.M((uint16_t)(SpriteTableScreenX + x)) = sx;      // Write back the patched value
            p.M(autoXPatch) = sx;
            Z(zp_y) = p.M((uint16_t)(SpriteTableScreenY + x));
            uint16_t src = (uint16_t)(p.M((uint16_t)(SpriteTableLow + x)) | p.M((uint16_t)(SpriteTableHigh + x)) << 8);
            p.SetMW(ptr_src, src);
            const uint8_t w = p.M((uint16_t)(SpriteTableWidth + x));
            Z(tmp_width) = w;
            Z(tmp_height) = p.M((uint16_t)(SpriteTableHeight + x));
            c += 4 + PageCross(SpriteTableScreenY, x) + 3 + 4 + PageCross(SpriteTableLow, x) + 3 + 4 + PageCross(SpriteTableHigh, x) + 3;
            c += 4 + PageCross(SpriteTableWidth, x) + 3 + 4 + PageCross(SpriteTableHeight, x) + 3;
            for (;;) {                          // loop_y
                const uint8_t y = Z(zp_y)++;
                const int lo = p.M((uint16_t)(ScanlineTableLow + y)) + sx;
                const uint16_t dst = (uint16_t)(((p.M((uint16_t)(ScanlineTableHigh + y)) + (lo >> 8)) << 8) | (lo & 0xFF));
                p.SetMW(ptr_dst, dst);
                c += 3 + 5 + 2 + 4 + PageCross(ScanlineTableLow, y) + 2 + 3 + 4 + PageCross(ScanlineTableHigh, y) + 2 + 3 + 2;
                uint8_t yy = 0;
                do {
                    // Screen byte, inverse/hires bits masked out, masks the sprite data
                    p.M((uint16_t)(src + yy)) = p.M((uint16_t)(dst + yy)) & 0x3F & p.M((uint16_t)(src + yy));
                    c += 5 + PageCross(dst, yy) + 2 + 5 + PageCross(src, yy) + 6 + 2 + 3;
                    yy++;
                    c += yy != w ? 3 : 2;
                } while (yy != w);
                src = (uint16_t)(src + w);
                p.SetMW(ptr_src, src);
                c += 2 + 3 + 3 + 3 + 3 + 2 + 3 + 5;
                if (--Z(tmp_height)) c += 3; else { c += 2; break; }
            }
        }
        c += 2 + 2 + (x + 1 < spriteCount ? 3 : 2);
        C(c);
    }
    C(6);
}

// _RefineCharacters: the 24 lines of bottom graphics into the charsets the last three TEXT lines show: the first 16
// lines into STD characters 32-111, the last 8 into ALT characters 32-71 (call: 6 by jsr, 0 when the jmp from
// _RefreshAllSprites was charged there)
void King::RefineCharacters(int call) {
    C(call + 3 + 2 + 3 + 2 + 3 + 2 + 2 + 2);    // pha txa pha tya pha, sec, ldx #9, ldy #9*16
    int crossings = refineCrossings;
    int y = 9 * 16;
    for (int x = 9; x >= 0; x--) {
        for (int part = 0; part < 4; part++)
            for (int k = 0; k < 16; k++)
                p.M((uint16_t)(0x9800 + 32 * 8 + k + 16 * 10 * part + y)) = p.M((uint16_t)(BottomGraphics + 40 * k + 10 * part + x));
        C(64 * 9 + 2 + 2 + 2 + 2 + (x ? 2 + 3 : 3));     // tya sbc tay, dex, bmi / jmp loop_column_std
        y -= 16;
    }
    C(2 + 2 + 2);                               // sec, ldx #19, ldy #19*8
    y = 19 * 8;
    for (int x = 19; x >= 0; x--) {
        for (int part = 0; part < 2; part++)
            for (int k = 0; k < 8; k++)
                p.M((uint16_t)(0x9C00 + 32 * 8 + k + 20 * 8 * part + y)) = p.M((uint16_t)(BottomGraphics + 40 * (16 + k) + 20 * part + x));
        C(16 * 9 + 2 + 2 + 2 + 2 + (x ? 3 : 2));
        y -= 8;
    }
    C(crossings + 4 + 2 + 4 + 2 + 4 + 6);       // pla tay pla tax pla, rts
}

// _DisplayCharsetMatrix: the last three TEXT lines show characters 32 and up (the third line in the ALT charset)
void King::DisplayCharsetMatrix() {
    uint8_t y = 32;
    for (int x = 0; x < 40; x++) {
        p.M((uint16_t)(0xBB80 + 40 * 25 + x)) = y++;
        p.M((uint16_t)(0xBB80 + 40 * 26 + x)) = y++;
    }
    for (int x = 32; x < 40 + 32; x++) p.M((uint16_t)(0xBB80 + 40 * 27 - 32 + x)) = (uint8_t)x;
    p.M((uint16_t)(0xBB80 + 40 * 27)) = 9 + 128;  // Alternate charset
    C(6 + 2 + 2 + 40 * 25 - 1 + 2 + 40 * 14 - 1 + 2 + 4 + 6);
}

// _ClearMemory: his page-zero variables and his BSS to zero (the sta's operand is patched page by page)
void King::ClearMemory() {
    const int n = zp_end - zp_start;
    for (int x = n; x; x--) Z((uint16_t)((zp_start - 1 + x) & 0xFF)) = 0;
    const int pages = (BssEndClear - BssStart + 255) / 256;
    for (int x = 0; x < pages; x++) {
        const uint16_t base = p.MW(autoPatch);
        uint8_t y = 0;
        do { p.M((uint16_t)(base + y)) = 0; y--; } while (y);
        p.M((uint16_t)(autoPatch + 1))++;
    }
    C(6 + 2 + 2 + (n * 9 - 1) + 2 + 2 + pages * (2 + 256 * 10 - 1 + 6 + 2 + 3) - 1 + 6);
}

// _GenerateScanlineTable: the address of each of the 200 HIRES lines, then of the 24 lines of bottom graphics
void King::GenerateScanlineTable() {
    int c = 6 + 2 + 4 + 2 + 4 + 2;
    p.M(ScanlineTableLow) = 0x00;
    p.M(ScanlineTableHigh) = 0xA0;
    auto line = [&](int x, int last) {
        const int lo = p.M((uint16_t)(ScanlineTableLow - 1 + x)) + 40;
        p.M((uint16_t)(ScanlineTableLow + x)) = (uint8_t)lo;
        p.M((uint16_t)(ScanlineTableHigh + x)) = (uint8_t)(p.M((uint16_t)(ScanlineTableHigh - 1 + x)) + (lo >> 8));
        c += 2 + 4 + PageCross((uint16_t)(ScanlineTableLow - 1), x) + 2 + 5 + 4 + PageCross((uint16_t)(ScanlineTableHigh - 1), x) + 2 + 5 + 2 + 2;
        c += x < last ? 3 : 2;
    };
    for (int x = 1; x < 200; x++) line(x, 199);
    p.M((uint16_t)(ScanlineTableLow + 200)) = (uint8_t)BottomGraphics;
    p.M((uint16_t)(ScanlineTableHigh + 200)) = (uint8_t)(BottomGraphics >> 8);
    c += 2 + 5 + 2 + 5 + 2;
    for (int x = 201; x < 224; x++) line(x, 223);
    C(c + 6);
}

// GameInits: the random generator's seed and the game's parameters (the score, kong and the sprites stay as they are)
void King::GameInits() {
    C(6 + 2 + 3 + 2 + 3 + 2 + 3 * 5 + 5 * 6 + 6);
    Z(rand_low) = 23;
    Z(rand_high) = 35;
    Z(player_status) = 0;
    Z(game_tick) = 0;
    Z(crane_status) = 0;
    Z(crane_position) = 0;
    Z(hook_position) = 0;
    Z(game_speed_up) = GAME_SPEED_UP;
    Z(game_speed_tick) = GAME_DELAY;
    Z(hero_position) = FirstMario;
    Z(crane_tick) = 1;
    Z(girder_tick) = GIRDER_DELAY;
    Z(fixation_count) = 4;
}

// _RemoveLife: the first life slot empties (DisplayLives moves the others down)
void King::RemoveLife() {
    C(6 + 2 + 4 + 6);
    SRS(PlayerLives + 0) = 0;
}

// DisplayLives: an empty life slot is filled from the next one
void King::DisplayLives() {
    int c = 6 + 4;
    const int lives = PlayerLives;
    if (!SRS(lives + 0)) {
        c += 2 + 4;
        if (SRS(lives + 1)) {
            SRS(lives + 0) = SRS(lives + 1);
            SRS(lives + 1) = 0;
            C(c + 2 + 4 + 2 + 4 + 6);
            return;
        }
        c += 3;
    } else {
        c += 3;
    }
    c += 4;
    if (SRS(lives + 1)) { C(c + 3 + 6); return; }
    c += 2 + 4;
    if (!SRS(lives + 2)) { C(c + 3 + 6); return; }
    SRS(lives + 1) = SRS(lives + 2);
    SRS(lives + 2) = 0;
    C(c + 2 + 4 + 2 + 4 + 6);
}

// _PlayMonkeyKing's copies after the picture's blit: the screen's bottom half and the charset area saved, the font
// moved, the picture's bottom part shown and its bottom graphics kept; then the lower border cleared
void SaveScreen(Port &p) {
    const uint16_t entry = p.A("_PlayMonkeyKing"), image = p.A("_ImageBuffer");
    InlineMemcpyAt(p, (uint16_t)(entry + 0x1B), p.A("_SavedData1"), 0xA000 + 5120, 3040);       // Save the bottom half of screen memory
    InlineMemcpyAt(p, (uint16_t)(entry + 0x24), p.A("_SavedData2"), 0x9900, 1792);              // Save the charset area data
    InlineMemcpyAt(p, (uint16_t)(entry + 0x2D), 0xB500, 0x9900, 8 * 96);                        // Move the font from TEXT to HIRES location
    InlineMemcpyAt(p, (uint16_t)(entry + 0x36), 0xA000 + 5120, (uint16_t)(image + 5120), 2880); // The bottom 2880 bytes of the image
    InlineMemcpyAt(p, (uint16_t)(entry + 0x3F), p.A("_SavedData3"), (uint16_t)(image + 8000), 960);   // Preserve the bottom part of the image
    // Erase graphics in the lower border to avoid glitches during loading
    for (int x = 40 * 3 - 1; x >= 0; x--) p.M((uint16_t)(0xBB80 + 40 * 25 + x)) = 32 | 128;
    p.Cycles(2 + 2 + 40 * 3 * 10 - 1);
    kingCharged += 2 + 2 + 40 * 3 * 10 - 1;
}

// After the minigame: the game's module id back, the screen's bottom half and the charset area restored, the buffers
// cleared
void RestoreScreen(Port &p) {
    const uint16_t entry = p.A("_PlayMonkeyKing"), image = p.A("_ImageBuffer");
    p.Cycles(2 + 4);
    kingCharged += 2 + 4;
    p.V("_osdk_dbg_module") = MODULE_GAME;      // OSDK_MODULE_ID
    // Restore whatever graphics mode we had
    InlineMemcpyAt(p, (uint16_t)(entry + 0x71), 0xA000 + 5120, p.A("_SavedData1"), 3040);       // the bottom half of screen memory
    InlineMemcpyAt(p, (uint16_t)(entry + 0x7A), 0x9900, p.A("_SavedData2"), 1792);              // the bottom charset area data
    // Force clear the upper memory buffers: MEMSET(_ImageBuffer,_ArkosMusic-_ImageBuffer,64) -- the masking buffer
    InlineMemsetAt(p, (uint16_t)(entry + 0x83), image, 64, (uint16_t)(p.A("_ArkosMusic") - image));
}

}   // namespace

// ==== game_utils.s ====================================================================================================

// _PlayMonkeyKing: the handheld's picture and program in, the screen bottom and the charsets saved, the minigame, then
// everything back, the caches invalidated, the fonts reloaded and the clock started again.
// Port::module stays MODULE_GAME meanwhile: his interrupt keeps calling the game's _GameCountdownTimer (its milliseconds
// run on, the stopped clock makes CountSecondDown return at once); the module id he stamps is the debugger's only.
void Port::PlayMonkeyKing() {
    auto Charge = [&](int n) { kingCharged += n; Cycles(n); };
    Charge(6);                                  // jsr _PlayMonkeyKing (CALL_NATIVE)
    // The Monkey King minigame fully repaints the HIRES window with its own image, so any bubbles previously on screen
    // are gone -- drop them from the recovery state before LoadScene runs after the minigame returns
    ClearBubbleCount();
    Charge(6 + 2 + 4 + 6);
    // Stop the clock so it does not damage the HIRES content
    StopClock();
    Charge(6 + 2 + 4 + 6);
    // Load the HIRES picture (8000 bytes, then the 960 bytes of its bottom graphics)
    Charge(2 + 4 + 2 + 4 + 2 + 4 + 6);
    LoadFileAt(Def("LOADER_MONKEY_KING_HIRES"), A("_ImageBuffer"));
    // Copy the image: the top 5120 bytes
    BlitBufferToHiresWindowInternal();
    SaveScreen(*this);
    // The minigame's program (bare-linked at _Minigame)
    Charge(2 + 4 + 2 + 4 + 2 + 4 + 6);
    LoadFileAt(Def("LOADER_MONKEY_KING"), A("_Minigame"));
    // Debugger: MonkeyKing is bare-linked, so it carries no module-id stamp of its own: module 4 over the whole minigame
    Charge(2 + 4);
    V("_osdk_dbg_module") = MODULE_KING;
    // Launch the game, with its labels
    m.LoadSymbols("symbols_MonkeyKing");
    labelCache.clear();
    {
        King king(*this);
        king.Main();
    }
    LoadModuleSymbols("symbols_GameProgram");
    if (onTrace) onTrace("King:back");
    RestoreScreen(*this);
    BlitBufferToHiresWindowInternal();          // Copy the top 5120 bytes with the image content
    // Invalidate the cached data
    Charge(2 + 4 + 4);
    V("_gCurrentSpriteSheetIndex") = 255;
    V("_gCurrentMusicFileIndex") = 255;
    // Reload the font data
    Charge(6);
    LoadFonts();
    if (onTrace) onTrace("King:done");
    // Start the game clock again
    StartClock();
    Charge(3 + 2 + 4 + 6);                      // jmp _StartClock
}

}

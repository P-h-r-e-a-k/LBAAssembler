// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The game module: game_main.c and game_utils.s, routine by routine.
#include "ENCPORT.H"
#include <cstdio>
#include <cstring>

namespace Encounter {

enum { OPCODE_NOP = 0xEA, OPCODE_RTS = 0x60 };

// ==== game_main.c =======================================================================================================

// 6502 time: lcc65's code for it (no locals: no enter / leave); every callee counts its own jsr
void Port::LoadScene() {
    const uint8_t loc = V("_gCurrentLocation");
    SetVW("_gCurrentLocationPtr", (uint16_t)(A("_gLocations") + loc * 8));
    V("_gSceneImage") = (uint8_t)(Def("LOADER_PICTURE_LOCATIONS_START") + loc);
    Cycles(6 + 78);                                    // jsr; loc * 8 + _gLocations, the image, _param0

    // Run the Scene "preload" script
    PlayStream(A("_ScenePreLoadScript"));

    // Set the byte stream pointer
    const uint16_t streamPtr = (uint16_t)(VW("_gCurrentLocationPtr") + 6);
    Cycles(52 + PageCross(streamPtr, 1));              // tmp0 = ptr + 6, the two (tmp0),y reads, the delay reset
    SetByteStream(MW(streamPtr));

    Cycles(2 + 3);                                     // lda #20 sta _param0
    ClearMessageWindow(16 + 4);

    Cycles(22 + 6);                                    // the loader's index and address, ldy, jsr
    LoadFileAt(V("_gSceneImage"), A("_ImageBuffer"));

    // LoadFileAt just clobbered the buffer's previous content, but the HIRES window still holds the old scene with any
    // speech bubbles painted on top: recover them straight off the screen before the script re-runs
    Cycles(2);                                         // ldy #0
    RestoreBubblesFromHires();

    // And run the first set of commands for this scene
    Cycles(2);
    HandleByteStream();

    Cycles(4 + 3);                                     // lda sta
    if (V("_gGameOverCondition")) { Cycles(2 + 6); return; }    // game over: the rest of the information is not drawn

    // The scene information goes *after* the script, else the moved items would not appear until the next refresh
    Cycles(3 + 2);
    PrintSceneInformation();

    Cycles(2 + 3 - 6);                                 // ldy, jmp _BlitBufferToHiresWindow
    BlitBufferToHiresWindow();
}

// 6502 time: lcc65's code for it (jsr, ldx/lda, jsr enter ... jmp leave); the branches to Lgame_main150 cross a page
uint8_t Port::AskInputCallback() {
    Cycles(6 + 2 + 2 + 6 + EnterCycles(0) + 2);
    // Normal inputs
    HandleByteStream();
    const uint8_t leave = 2 + 2 + 3 + LeaveCycles(0);
    Cycles(4);
    if (V("_gGameOverCondition") != 0) {
        Cycles(2 + 4 + 3 + 4);
        if (VW("_gCurrentStream") == 0) { Cycles(2 + leave); return e_WORD_QUIT; }
        Cycles(4);
    } else {
        Cycles(4);
    }

    // When the hours digit reaches zero the "hurry up" sequence plays
    Cycles(4 + 2);
    if (V("_TimeHours") == '0') {
        Cycles(2 + 4);
        if (!V("_OneHourAlarmWarningShown")) {
            Cycles(2 + 2 + 4 + 6 + 2 + 4 + 6 + 2 + 3 + 2 + 3);
            const uint16_t savedStream = VW("_gCurrentStream");
            SetVW("_param0", A("_OneHourAlarmWarning"));
            PlayStreamAsm();
            Cycles(2 + 5 + 4 + 2 + 5 + 4 + 2 + 4 + 4 + 3);
            SetVW("_gCurrentStream", savedStream);
            V("_OneHourAlarmWarningShown") = 1;
            if (V("_gActionMenuCount")) { Cycles(2 + leave); return e_WORD_SKIP; }   // leave the input wait so the inputs get redrawn
            Cycles(3);
        } else {
            Cycles(3);
        }
    } else {
        Cycles(3);
    }
    Cycles(4 + 3);
    if (V("_TimeOut")) {
        Cycles(2 + 2 + 4 + 6 + 2 + 4 + 6 + 2 + 3 + 2 + 3);
        const uint16_t savedStream = VW("_gCurrentStream");
        SetVW("_param0", A("_TimeOutGameOver"));
        PlayStreamAsm();
        Cycles(2 + 5 + 4 + 2 + 5 + 4 + leave);
        SetVW("_gCurrentStream", savedStream);
        return e_WORD_QUIT;
    }
    Cycles(3 + 4 + 3);
    if (!V("_gActionMenuCount")) { Cycles(2 + 2); HandleKeywordHighlight(); }
    else Cycles(3);
    Cycles(leave);
    return e_WORD_CONTINUE;
}

// The OSDK's mul16i (lib) for a * b, jsr to rts: mul16u's 16 shifts, each adding b when a bit of a comes out
static int Mul16iCycles(uint16_t a, uint16_t b) {
    int c = 6 + 3;                                                    // jsr, lda op1+1
    const bool negative = a & 0x8000;
    if (negative) { c += 2 + 18 + 6; a = (uint16_t)(0 - a); }         // bpl, negate, jsr mul16u
    else c += 3;                                                      // bpl mul16u
    uint16_t product = 0, m = a;
    c += 10;                                                          // lda sta sta ldy #16
    for (int i = 0; i < 16; i++) {
        const bool out = m & 0x8000;
        m = (uint16_t)((m << 1) | (product >> 15));
        product = (uint16_t)(product << 1);
        c += 20;                                                      // asl rol rol rol
        if (out) {
            const unsigned sum = (unsigned)product + b;
            product = (uint16_t)sum;
            c += 2 + 20;                                              // bcc, clc lda adc sta lda adc sta
            if (sum > 0xFFFF) { m = (uint16_t)((m & 0xFF00) | ((m + 1) & 0xFF)); c += 2 + 5; }   // bcc, inc op1
            else c += 3;
        } else {
            c += 3;
        }
        c += 2 + (i < 15 ? 3 : 2);                                    // dey bne
    }
    c += 3 + 3 + 6;                                                   // ldx lda rts
    if (negative) c += 2 + 2 + 3 + 2 + 2 + 3 + 6;                     // negate the product, rts
    return c;
}

// 6502 time: lcc65's code (enter with one register variable, the item id; (fp),y page crossings not counted)
void Port::DropItem() {
    const uint8_t itemId = V("_gWordBuffer", 1);
    const uint16_t items = A("_gItems");
    const int leave = 3 + LeaveCycles(1);                             // jmp leave
    Cycles(6 + 2 + 2 + 6 + EnterCycles(1) + 20);                      // jsr, ldx lda jsr enter; the id, cmp #e_ITEM_COUNT_
    bool error = itemId >= e_ITEM_COUNT_;
    if (error) Cycles(3);                                             // bcs
    else {
        // _gItems[id].location: id * 6 through mul16i
        Cycles(2 + 21 + Mul16iCycles(itemId, 6) + 31 + 24);
        error = M((uint16_t)(items + itemId * 6 + 2)) != e_LOC_INVENTORY;
        Cycles(error ? 2 : 3);                                        // beq Lgame_main161
    }
    if (error) {
        Cycles(10);                                                   // the message
        PrintErrorMessage(A("_gTextErrorDropNotHave"));    // "You can only drop something you have"
        Cycles(3 + leave);                                            // jmp Lgame_main162
        return;
    }
    const uint16_t itemPtr = (uint16_t)(items + itemId * 6);
    const uint8_t linkedItemId = M(itemPtr + 3);
    // itemPtr = &_gItems[id] into the frame, linkedItemId = itemPtr->associated_item, lda sta _param0
    Cycles(21 + Mul16iCycles(itemId, 6) + 34 + 28 + 13 + 5);
    ClearMessageWindow(16 + 4);
    M(itemPtr + 2) = V("_gCurrentLocation");
    Cycles(38 + 15);                                                  // itemPtr->location, the linked id, cmp #255
    if (linkedItemId != 255) {
        // Break the link between the two items
        const uint16_t linkedItemPtr = (uint16_t)(items + linkedItemId * 6);
        M(itemPtr + 3) = 255;
        M(linkedItemPtr + 3) = 255;
        Cycles(3 + 25 + Mul16iCycles(linkedItemId, 6) + 34 + 36 + 36 + 52);   // bne; the linked pointer, the two 255s, the flags
        if (M(itemPtr + 4) & ITEM_FLAG_IS_CONTAINER) {
            // A container drops with its content
            M(linkedItemPtr + 2) = V("_gCurrentLocation");
            Cycles(2 + 38 + 20);                                      // beq, the location, the parameters
            DispatchStream(A("_gDropItemMappingsArray"), linkedItemId);
        } else {
            Cycles(3);
        }
    } else {
        Cycles(2 + 3);                                                // bne, jmp Lgame_main165
    }
    Cycles(16);                                                       // the parameters
    DispatchStream(A("_gDropItemMappingsArray"), itemId);
    Cycles(leave);
}

// 6502 time: lcc65's code (no frame: jsr, ldy #0, the calls, rts)
uint8_t Port::ProcessAnswer() {
    Cycles(6 + 2);
    const bool found = FindActionMapping();
    Cycles(3 + 3 + 3);
    if (found) {
        Cycles(2 + 2);
        RunAction();
        Cycles(4);
        if (V("_gGameOverCondition") != 0) { Cycles(2 + 2 + 2 + 6); return e_WORD_QUIT; }
        // Continue, clear the prompt
        const uint8_t t = V("_gTextAskInput");
        Cycles(3 + 2 + 4 + 3 + (t & 0x80 ? 2 + 2 : 3) + 3 + 3 + 3 + (t ? 2 + 2 + 4 : 3));
        if (V("_gTextAskInput")) V("_gTextAskInput") = 0;
    } else {
        Cycles(3);
    }
    Cycles(2 + 2 + 6);
    return e_WORD_CONTINUE;
}

void Port::LoadFonts() {
    LoadFileAt(Def("LOADER_FONT_6x8"), 0xB500);
    LoadFileAt(Def("LOADER_FONT_PALATINO_12x14"), A("_gFont12x14"));
}

void Port::GameInitializations() {
    // erase the screen
    Memset(0xA000, 0, 8000);

    // Install the 50hz IRQ, and patch it to include the game countdown timer
    System_InstallIRQ_SimpleVbl();
    SetVW("_IrqCallback50hz", A("_GameCountdownTimer"), 1);
    V("_OsdkJoystickType") = V("_gJoystickType");
    // (joystick_type_select: no joystick interface natively; the host maps pads onto the keys)

    // Setup the Hires/Text mixed graphic mode
    InitializeGraphicMode();

    // Load the charset
    LoadFonts();

    // Perform some initializations for the text display system
    ComputeFancyFontWidth();
    GenerateShiftBuffer();
    GenerateMul40Table();
    SortKerningTable();
    SetKeyboardLayout();

    // In normal gameplay, the player starts from the marketplace with an empty inventory
    V("_gCurrentLocation") = e_LOC_MARKETPLACE;

    SetVW("_gScore", 0);
    SetVW("_gCurrentStream", 0);
    SetVW("_gStreamSkipPoint", 0);
    SetVW("_gDelayStream", 0);
    V("_gGameOverCondition") = 0;
    V("_gInventoryOffset") = 0;
    V("_gActionMenuCount") = 0;

    // The redefined characters to draw the bottom part of the directional arrows \v/
    Memcpy(0xBB80 + 16 * 40 + 15, A("_gTextBottomArrow"), 8);

    LoadScene();
    DisplayClock();
    ResetInput();
}

void Port::GameMain() {
    UnlockAchievement(ACHIEVEMENT_LAUNCHED_THE_GAME);

    GameInitializations();

    SetVW("_gStatusMessageLocation", 0xBB80 + 40 * 21);
    V("_gInputMaxSize") = 35;
    SetVW("_gAnswerProcessingCallback", A("_ProcessAnswer"));
    WaitReleasedKey();
    SetVW("_gInputMessage", A("_gTextAskInput"));
    AskInput();

    // Clear the bottom of the screen: the compiled C's six parameter bytes through (sp),y (62 cycles), jsr _memset
    Memset(0xBB80 + 40 * 17, 16 + 0, 40 * 11);
    Cycles(62 + 6 + MemsetCycles(40 * 11));
    M(0xBB80 + 40 * 16 + 1) = 3;             // highlight the score
    Cycles(2 + 4);

    // Just to let the last click sound to keep playing (param0 set: lda sta lda sta)
    Cycles(2 + 3 + 2 + 3);
    WaitFrames(4);

    System_RestoreIRQ_SimpleVbl();

    // Quit and go to the high scores/credits
    InitializeFileAt(Def("LOADER_OUTRO_PROGRAM"));
}

// ==== game_utils.s ======================================================================================================

// The list of selectable options, over 4 lines and as many columns as needed (18, 12, 9, 7 or 6 characters wide)
uint8_t Port::RefreshActionMenu() {
    uint8_t &selected = V("_gKeywordMenuSelected");
    const uint8_t count = V("_gKeywordMenuEntryCount");
    if (selected >= count) selected = 0;
    SkipDisabledItem();

    uint8_t result = e_WORD_COUNT_;      // no valid item selected
    uint16_t screenPtr = 0xBB80 + 40 * 18;
    SetVW("_gScreenPtr", screenPtr);
    uint8_t width;
    if (count < 8 + 1) width = 40 * 4 - 18;
    else if (count < 12 + 1) width = 40 * 4 - 12;
    else if (count < 16 + 1) width = 40 * 4 - 9;
    else if (count < 20 + 1) width = 40 * 4 - 7;
    else width = 40 * 4 - 6;

    const uint16_t entries = VW("_gKeywordMenuEntries");
    for (uint8_t y = 0; y < V("_gKeywordMenuEntryCount"); ) {
        const uint8_t a = M((uint16_t)(entries + y));
        V("_param0") = a;
        uint8_t colour;
        if (a == V("_gDisabledItemId")) colour = 6;                    // cyan text for the disabled item
        else if (y == V("_gKeywordMenuSelected")) { result = a; colour = 2; }   // green
        else colour = 7;                                               // white
        screenPtr = VW("_gScreenPtr");
        M((uint16_t)(screenPtr + 1)) = colour;
        GetKeywordString();
        SetVW("_param0", VW("_gKeywordString"));
        SetVW("_gPrintAddress", (uint16_t)(screenPtr + 2));
        V("_gPrintQuitIfSpace") = 1;          // enable truncation
        V("_gPrintPos") = 0;
        PrintStringInternal();
        SetVW("_gScreenPtr", (uint16_t)(VW("_gScreenPtr") + 40));
        const uint8_t old = y;
        y++;
        if ((old & 3) == 3) SetVW("_gScreenPtr", (uint16_t)(VW("_gScreenPtr") - width));   // next column
    }
    return result;
}

void Port::GetKeywordString() {
    const uint8_t a = V("_param0");
    if (a == e_WORD_COUNT_) {
        SetVW("_gKeywordString", A("_CancelText"));
        return;
    }
    if (a < 128) {
        ByteStreamComputeItemPtrIndexX(a, 0);
        const uint16_t itemPtr = VW("_gStreamItemPtr");
        uint16_t ks = MW(itemPtr);
        SetVW("_gKeywordString", ks);
        uint8_t y = 0;
        for (;;) {
            const uint8_t c = M((uint16_t)(ks + y));
            if (!c) return;
            if (c == '_') break;
            y++;
            if (!y) break;
        }
        SetVW("_gKeywordString", (uint16_t)(ks + y + 1));
        return;
    }
    // Find the verb in the table
    for (uint16_t p = A("_gWordsArray");; p += 3) {
        const uint8_t id = M((uint16_t)(p + 2));
        if (id == e_WORD_COUNT_) { ResetInputAfterCommand(); return; }   // not supposed to happen
        if (id == V("_param0")) { SetVW("_gKeywordString", MW(p)); return; }
    }
}

void Port::PrintKeywordBuffer() {
    uint16_t tmp2 = (uint16_t)(VW("_gStatusMessageLocation") + 40 + 1);
    M(tmp2) = 2;              // green
    M((uint16_t)(tmp2 + 1)) = '>';
    tmp2 += 2;
    uint8_t &bufferPosition = V("buffer_position");
    bufferPosition = 0;
    for (uint8_t x = 0; x < MAX_WORDS; x++) {
        const uint8_t word = V("_gWordBuffer", x);
        if (word == e_WORD_COUNT_) break;
        V("_param0") = word;
        GetKeywordString();
        // Printed in the command field as if the player had typed it
        const uint16_t ks = VW("_gKeywordString");
        uint8_t y = 0;
        for (;;) {
            const uint8_t c = M((uint16_t)(ks + y));
            if (!c || c == ' ') break;
            M((uint16_t)(tmp2 + y)) = c;
            y++;
            if (!++bufferPosition) break;
        }
        M((uint16_t)(tmp2 + y)) = ' ';
        y++;
        bufferPosition++;
        tmp2 += y;
    }
    // Complete the rest of the line with spaces to erase whatever was there before
    uint8_t y = 0;
    for (uint8_t x = bufferPosition; x < 37; x++, y++) M((uint16_t)(tmp2 + y)) = ' ';
}

// 1 = accept the key, 0 = refuse it
uint8_t Port::ValidateInputSpace() {
    Cycles(6 + 3 + 2);                                    // jsr, lda _gInputKey, cmp
    if (V("_gInputKey") >= KEY_SPACE + 1) { Cycles(2 + 2 + 6); return 1; }     // a displayable character
    Cycles(3 - 6);                                        // bcc check_input: the rest is ValidateInputReturn's
    return ValidateInputReturn();
}

uint8_t Port::ValidateInputReturn() {
    Cycles(6);
    ParseInputBuffer();          // each word into a token id
    uint8_t x = V("_gWordCount");
    Cycles(3);
    if (!x) {
        Cycles(3);
        PrintActionMenu();       // no keyword: the action menu
        Cycles(3 + 2 + 6);
        return 1;
    }
    Cycles(2);
    for (; x; x--) {
        Cycles(4 + 2);
        if (V("_gWordBuffer", x - 1) == e_WORD_COUNT_) { Cycles(3 + 2 + 6); return 0; }   // all the words must be valid
        Cycles(2 + 2 + (x > 1 ? 3 : 2));
    }
    // Then the number of words must suit the instruction
    FindActionMapping();
    const uint16_t ptr = VW("_gActionMappingPtr");
    x = M((uint16_t)(ptr + 1)) & 3;
    const uint8_t key = V("_gInputKey");
    Cycles(2 + 5 + PageCross(ptr, 1) + 2 + 2 + 3 + 2);
    uint8_t ok;
    if (key == KEY_RETURN) { ok = (uint8_t)(x + 1) == V("_gWordCount") ? 1 : 0; Cycles(3 + 2 + 3 + (ok ? 3 : 2 + 3)); }
    else if (key == KEY_SPACE) { ok = x >= V("_gWordCount") ? 1 : 0; Cycles(2 + 2 + 3 + 3 + (ok ? 3 : 2 + 3)); }
    else { ok = 1; Cycles(2 + 2 + 2 + 3); }
    Cycles(2 + 6);                                        // ldx #0/#1, rts
    return ok;
}

// The same case everywhere, accents folded (his build's charset puts them on { } | @ ^); spaces end a keyword.
// 6502 time per language: his #ifdef LANGUAGE_FR / LANGUAGE_NO compares after the letter tests.
uint8_t Port::ConvertChar(uint8_t c) {
    if (c == ' ') { Cycles(6 + 12); return 0; }           // spaces stop the scan (keywords are one word)
    if (c >= 'A' && c <= 'Z') { Cycles(6 + 21); return c | 32; }
    int t = 6 + 5 + 2 + (c < 'A' ? 3 : 2 + 2 + 3);         // bne, cmp #"A", bcc / cmp #"Z"+1, bcs
    uint8_t r = c;
    if (m.Language() == "FR") {
        // é è ê à ô as his build stores them ({ } | @ ^)
        if (c == '{') { t += 2 + 3 + 2 + 6; r = 'e'; }
        else if (c == '}') { t += 4 + 2 + 3 + 2 + 6; r = 'e'; }
        else if (c == '|') { t += 4 + 4 + 2 + 2 + 2 + 6; r = 'e'; }
        else if (c == '@') { t += 4 + 4 + 2 + 3 + 2 + 2 + 2 + 6; r = 'a'; }
        else if (c == '^') { t += 4 + 4 + 5 + 5 + 2 + 2 + 2 + 6; r = 'o'; }
        else t += 4 + 4 + 5 + 5 + 5 + 6;
        Cycles(t);
        return r;
    }
    if (m.Language() == "NO") {
        // æ ø å as { } |, and Æ Ø Å as A O A (those never get here: the letters return first)
        if (c == '{') { t += 2 + 3 + 2 + 6; r = 'a'; }
        else if (c == '}') { t += 9 + 2 + 3 + 2 + 6; r = 'o'; }
        else if (c == '|') { t += 9 + 9 + 2 + 3 + 2 + 6; r = 'a'; }
        else t += 9 + 9 + 9 + 6;
        Cycles(t);
        return r;
    }
    Cycles(t + 6);
    return r;
}

bool Port::FindActionMapping() {
    uint16_t p = A("_gActionMappingsArray");
    Cycles(6 + 10);
    for (;; p += 4) {
        SetVW("_gActionMappingPtr", p);
        const uint8_t id = M(p);
        if (id == e_WORD_COUNT_) { Cycles(2 + 5 + 2 + 3 + 10); return false; }
        if (id == V("_gWordBuffer", 0)) { Cycles(2 + 5 + 2 + 2 + 3 + 3 + 10); return true; }
        Cycles(2 + 5 + 2 + 2 + 3 + 2 + 18 + 3);
    }
}

void Port::RunAction() {
    const uint16_t ptr = VW("_gActionMappingPtr");
    SetVW("_param1", MW((uint16_t)(ptr + 2)));          // all the commands use the stream pointer
    const uint8_t flags = M((uint16_t)(ptr + 1));
    Cycles(6 + 31 + PageCross(ptr, 2) + PageCross(ptr, 3) + PageCross(ptr, 1));
    // The tail calls (jmp) stand for the callee's jsr: each callee counts jsr 6, so 3 - 6 (5 - 6 for jmp (ind)).
    // Its branches to play_native_code_callback, play_script_callback, error_unknown_item (the first item's) and
    // error_item_not_present (the first item's) go to other pages in NO
    const uint16_t ra = A("_RunAction");
    if (!(flags & FLAG_MAPPING_STREAM)) { Cycles(Taken(ra + 18) + 5 - 6); CallNative(VW("_param1")); return; }
    Cycles(2 + 2 + 2);
    if (flags & FLAG_MAPPING_STREAM_CALLBACK) {
        SetVW("_gCurrentStream", VW("_param1"));
        Cycles(Taken(ra + 23) + 12 + 3 - 6);
        PlayStreamAsm_gCurrentStream();
        return;
    }
    Cycles(2 + 3 + 2);
    // The commands that need one or two items
    const uint8_t item1 = V("_gWordBuffer", 1);
    auto present = [&](uint8_t item, int bneNotPresent) {
        Cycles(2);
        ByteStreamComputeItemPtr(item);
        const uint16_t ip = VW("_gStreamItemPtr");
        const uint8_t loc = M((uint16_t)(ip + 2));
        Cycles(2 + 5 + PageCross(ip, 2) + 2);
        if (loc == e_LOC_INVENTORY) { Cycles(3); return true; }
        Cycles(2 + 3);
        if (loc == V("_gCurrentLocation")) { Cycles(2); return true; }
        Cycles(bneNotPresent);
        return false;
    };
    auto error = [&](const char *text) { Cycles(13 - 6); PrintErrorMessage(A(text)); };
    if (item1 >= e_ITEM_COUNT_) { Cycles(Taken(ra + 29)); error("_gTextErrorUnknownItem"); return; }
    if (!present(item1, Taken(ra + 44))) { error("_gTextErrorItemNotPresent"); return; }
    V("_param0") = 16 + 4;
    Cycles(2 + 3);
    ClearMessageWindowAsm();
    const uint16_t ptr2 = VW("_gActionMappingPtr");
    Cycles(2 + 5 + PageCross(ptr2, 1) + 2 + 2);
    if ((M((uint16_t)(ptr2 + 1)) & 3) == 2) {
        Cycles(3 + 3 + 2);
        const uint8_t item2 = V("_gWordBuffer", 2);
        if (item2 >= e_ITEM_COUNT_) { Cycles(3); error("_gTextErrorUnknownItem"); return; }
        if (!present(item2, Taken(A("second_item_available") - 2))) { error("_gTextErrorItemNotPresent"); return; }
        // First item, dispatcher table, second item
        V("_param0") = V("_gWordBuffer", 1);
        V("_param2") = V("_gWordBuffer", 2);
        Cycles(15 - 6);
        DispatchStream2();
        return;
    }
    V("_param0") = V("_gWordBuffer", 1);
    Cycles(2 + 9 - 6);
    DispatchStreamAsm();
}

// 6502 time: jsr, lda #0 ldx _gWordCount, beq, ldx (or ldx #86), rts
uint8_t Port::ProcessContainerAnswer() {
    if (!V("_gWordCount")) { Cycles(6 + 5 + 3 + 2 + 6); return (uint8_t)e_ITEM_COUNT_; }
    Cycles(6 + 5 + 2 + 3 + 6);
    return V("_gWordBuffer", 0);
}

void Port::HandleKeywordHighlight() {
    // SHIFT redraws the item list with highlights
    uint8_t &should = V("_ShouldShowKeyWords");
    should = V("_KeyBank", 4) & 16;
    Cycles(6 + 10 + 3);
    // An input error on an actual item highlights the items too
    if (V("_gInputErrorCounter")) {
        Cycles(2 + 3 + 2);
        bool force = V("_gWordCount") >= 1;
        if (force) Cycles(3);
        else {
            const uint16_t cb = VW("_gAnswerProcessingCallback"), pc = A("_ProcessContainerAnswer");
            Cycles(2 + 3 + 2);
            if ((cb & 0xFF) != (pc & 0xFF)) Cycles(3);
            else {
                Cycles(2 + 3 + 2);
                force = (cb >> 8) == (pc >> 8);
                Cycles(force ? 2 : 3);
            }
        }
        if (force) { Cycles(2 + 4); should = 16; }
    } else {
        Cycles(3);
    }
    // Only redrawn when the state changes
    Cycles(4 + 4);
    if (should != V("_ShowingKeyWords")) {
        Cycles(2 + 4 + 4);
        V("_gShowHighlights") = should;
        V("_ShowingKeyWords") = should;
        PrintSceneObjects();
        PrintInventory();
    } else {
        Cycles(3);
    }
    Cycles(6);
}

// Everything found at the current location, scrolled (SHIFT+UP/DOWN) and clamped when it does not fit
// (6502 time: jsr + body + rts, as everywhere; PrintStringInternalAX = sta/stx _param0 + PrintStringInternal)
void Port::PrintSceneObjects() {
    const uint16_t tb = A("_TemporaryBuffer479");
    Cycles(6);
    ClearTemporaryBuffer479();
    Cycles(60);                                                       // the blue paper, print pos, max offset, ldx
    for (int i = 0; i < 10; i++) M((uint16_t)(tb + 40 * i)) = 16 + 4;   // blue paper
    V("_gPrintPos") = 0;
    V("_gInventoryMaxOffset") = (uint8_t)-3;
    // How many items are here
    uint8_t &remaining = V("_remaining");
    remaining = 0;
    // bne loop_search, and the second loop's bne loop_print (next_item+5)
    const int bneLoopSearch = Taken(A("not_here") + 3), bneLoopPrint = Taken(A("loop_print") + 40);
    for (uint8_t x = 0; x < e_ITEM_COUNT_; x++) {
        Cycles(2);                                                    // txa
        ByteStreamComputeItemPtr(x);
        const uint16_t itemPtr = VW("_gStreamItemPtr");
        const bool here = M((uint16_t)(itemPtr + 2)) == V("_gCurrentLocation");
        if (here) remaining++;
        Cycles(2 + 5 + PageCross(itemPtr, 2) + 3 + (here ? 2 + 6 : 3) + 4 + (x + 1 < e_ITEM_COUNT_ ? bneLoopSearch : 2));
    }
    Cycles(4);                                                        // lda _remaining
    if (!remaining) {
        Cycles(2 + 17 + 6);                                           // beq, the address and text, jsr ..AX
        SetVW("_gPrintAddress", (uint16_t)(tb + 1));
        PrintString(A("_gTextNothingHere"));
    } else {
        Cycles(3 + 20 + 6);
        V("_gPrintWidth") = 36;
        SetVW("_gPrintAddress", (uint16_t)(tb + 2));
        PrintString(A("_gTextCanSee"));
        Cycles(8);                                                    // lda #RTS, sta _nop_or_rts, ldx #0
        V("_nop_or_rts") = OPCODE_RTS;
        for (uint8_t x = 0; x < e_ITEM_COUNT_; x++) {
            Cycles(2 + 3);                                            // txa pha
            ByteStreamComputeItemPtr(x);
            const uint16_t itemPtr = VW("_gStreamItemPtr");
            Cycles(2 + 5 + PageCross(itemPtr, 2) + 3);
            if (M((uint16_t)(itemPtr + 2)) != V("_gCurrentLocation")) {
                Cycles(3 + 8 + 2 + (x + 1 < e_ITEM_COUNT_ ? bneLoopPrint : 2));   // bne; pla tax inx cpx bne
                continue;
            }
            Cycles(2);
            PrintSeparatorIfNeeded();          // separators only after the first word
            V("_nop_or_rts") = OPCODE_NOP;
            const uint16_t ip = VW("_gStreamItemPtr");
            Cycles(6 + 2 + 5 + PageCross(ip, 1) + 4 + 5 + PageCross(ip, 0));
            PrintStringAndMoveToNextLineIfNeeded(MW(ip));
            remaining--;
            Cycles(6 + 8 + 2 + (x + 1 < e_ITEM_COUNT_ ? bneLoopPrint : 2));   // dec; pla tax inx cpx bne
        }
        // Final dot?
        Cycles(3 + 4);
        if (V("_gPrintPos") < V("_gPrintWidth")) { Cycles(2 + 4 + 6); PrintString(A("_gTextDot")); }
        else Cycles(3);
    }
    // Clamp the scroll position. His code tests the V flag left by the last ADC (always clear here) after a CMP,
    // so it is the sign of (offset - max), not a true signed compare.
    uint8_t a = V("_gInventoryOffset");
    Cycles(3 + 3 + 3);                                                // lda cmp bvc
    if (!((uint8_t)(a - V("_gInventoryMaxOffset")) & 0x80)) { a = V("_gInventoryMaxOffset"); Cycles(2 + 3); }
    else Cycles(3);
    Cycles(2);
    if (a & 0x80) { a = 0; Cycles(2 + 2); }
    else Cycles(3);
    V("_gInventoryOffset") = a;
    // Blit the buffer to the screen
    Cycles(3 + 12 + 3 + (a ? 2 + 27 * a - 1 : 3));                   // sta, the source, ldx, the 40 steps
    uint16_t src = tb;
    for (uint8_t x = a; x; x--) src += 40;
    SetVW("_BlittInventorySrc", src);
    InlineMemcpy(0xBB80 + 40 * 18, src, 40 * 4);
    Cycles(6);
}

void Port::PrintSeparatorIfNeeded() {
    if (V("_nop_or_rts") == OPCODE_RTS) { Cycles(6 + 6); return; }
    Cycles(6 + 2 + 2 + 2);                                            // jsr, nop, lda #remaining, cmp #1
    if (V("_remaining") == 1) {
        Cycles(Taken(A("_remaining") + 3) + 4);                       // beq use_and (crosses a page in EN), lda ldx
        PrintStringAndMoveToNextLineIfNeeded(A("_gTextAnd"));    // the last item: "and"
    } else {
        Cycles(2 + 3 + 4);
        if (V("_gPrintPos") < V("_gPrintWidth")) {
            Cycles(2 + 4);
            PrintStringAndMoveToNextLineIfNeeded(A("_gTextComma"));  // comma, unless the line is full
            Cycles(3);
        } else {
            Cycles(Taken(A("_remaining") + 10));                      // bcs print_space (crosses a page in EN)
        }
    }
    Cycles(3 + 4);
    if (V("_gPrintPos") < V("_gPrintWidth")) { Cycles(2 + 4); PrintStringAndMoveToNextLineIfNeeded(A("_gTextSpace")); }
    else Cycles(3);
    Cycles(6);
}

void Port::PrintStringAndMoveToNextLineIfNeeded(uint16_t message) {
    Cycles(6 + 6);                                                    // jsr, PrintStringInternalAX's sta/stx
    PrintString(message);
    Cycles(3);
    if (V("_gPrintLineTruncated")) { V("_gInventoryMaxOffset")++; Cycles(2 + 5 + 6); }
    else Cycles(3 + 6);
}

void Port::ClearTemporaryBuffer479() { Cycles(6); InlineMemset(A("_TemporaryBuffer479"), 32, 40 * 10); Cycles(6); }

void Port::BlittTemporaryBuffer479() { Cycles(6); InlineMemcpy(0xBB80 + 40 * 24, A("_TemporaryBuffer479"), 40 * 4); Cycles(6); }

// Two passes into a buffer (less flicker): the containers with something inside and their content, then the rest
void Port::PrintInventory() {
    const uint16_t tb = A("_TemporaryBuffer479");
    uint8_t &count = V("_gCurrentItemCount");
    count = 0;
    Cycles(6 + 5);
    ClearTemporaryBuffer479();
    Cycles(24);
    V("_gPrintWidth") = 38;
    V("_gPrintRemovePrefix") = 1;

    SetVW("_gScreenPtr", tb);
    // The two loops' branches: loop_item's three to skip_item and the bne loop_item at its skip_item (+100), the
    // single items' two bne skip_item (+10, +17) and the bne loop_single_items (+63, crosses a page in EN)
    const uint16_t loopItem = A("loop_item"), loopSingle = A("loop_single_items");
    const int beqNotContainer = Taken(loopItem + 10), beqEmpty = Taken(loopItem + 17), bneNotCarried = Taken(loopItem + 24);
    const int bneLoopItem = Taken(loopItem + 100);
    const int bneHasContent = Taken(loopSingle + 10), bneNotCarried2 = Taken(loopSingle + 17);
    const int bneLoopSingle = Taken(loopSingle + 63);
    for (uint8_t a = 0; a != e_ITEM_COUNT_; a++) {
        const int next = 4 + 2 + 2 + 2 + (a + 1 != e_ITEM_COUNT_ ? bneLoopItem : 2);   // pla clc adc cmp bne
        Cycles(3);                                                    // pha
        ByteStreamComputeDualItemPtr(a);
        const uint16_t itemPtr = VW("_gStreamItemPtr");
        Cycles(2 + 5 + PageCross(itemPtr, 4) + 2);
        if (!(M((uint16_t)(itemPtr + 4)) & ITEM_FLAG_IS_CONTAINER)) { Cycles(beqNotContainer + next); continue; }
        Cycles(2 + 2 + 5 + PageCross(itemPtr, 3) + 2);
        if (M((uint16_t)(itemPtr + 3)) == 255) { Cycles(beqEmpty + next); continue; }
        Cycles(2 + 2 + 5 + PageCross(itemPtr, 2) + 2);
        if (M((uint16_t)(itemPtr + 2)) != e_LOC_INVENTORY) { Cycles(bneNotCarried + next); continue; }
        Cycles(2);
        PrintInventorySetColor();
        Cycles(17 + 4 + 6);                                           // print pos and address, the separator, AX
        V("_gPrintPos") = 0;
        SetVW("_gPrintAddress", VW("_gScreenPtr"));
        PrintString(A("_gColoredSeparator"));
        Cycles(2 + 5 + PageCross(itemPtr, 1) + 4 + 5 + PageCross(itemPtr, 0) + 6);
        PrintString(MW(VW("_gStreamItemPtr")));               // the container
        Cycles(4 + 6);
        PrintString(A("_gColonSeparator"));
        const uint16_t assocPtr = VW("_gStreamAssociatedItemPtr");
        Cycles(2 + 5 + PageCross(assocPtr, 1) + 4 + 5 + PageCross(assocPtr, 0) + 6);
        PrintString(MW(assocPtr));                            // its content
        count += 2;
        SetVW("_gScreenPtr", (uint16_t)(VW("_gScreenPtr") + 40));
        Cycles(10 + 18 + next);                                       // inc inc, the next line
    }
    Cycles(2);
    for (uint8_t a = 0; a != e_ITEM_COUNT_; a++) {
        const int next = 4 + 2 + 2 + 2 + (a + 1 != e_ITEM_COUNT_ ? bneLoopSingle : 2);
        Cycles(3);
        ByteStreamComputeItemPtr(a);
        const uint16_t itemPtr = VW("_gStreamItemPtr");
        Cycles(2 + 5 + PageCross(itemPtr, 3) + 2);
        if (M((uint16_t)(itemPtr + 3)) != 255) { Cycles(bneHasContent + next); continue; }
        Cycles(2 + 2 + 5 + PageCross(itemPtr, 2) + 2);
        if (M((uint16_t)(itemPtr + 2)) != e_LOC_INVENTORY) { Cycles(bneNotCarried2 + next); continue; }
        Cycles(2);
        PrintInventoryComputeScreenPtr();
        PrintInventorySetColor();
        Cycles(17 + 4 + 6);
        V("_gPrintPos") = 0;
        SetVW("_gPrintAddress", VW("_gScreenPtr"));
        PrintString(A("_gColoredSeparator"));
        Cycles(2 + 5 + PageCross(itemPtr, 1) + 4 + 5 + PageCross(itemPtr, 0) + 6);
        PrintString(MW(VW("_gStreamItemPtr")));
        count++;
        Cycles(5 + next);
    }
    BlittTemporaryBuffer479();
    V("_gPrintRemovePrefix") = 0;
    Cycles(2 + 4 + 6);
}

void Port::PrintInventorySetColor() {
    // The ink alternates cyan / yellow along the list
    const uint8_t c = V("_gCurrentItemCount");
    const bool cyan = ((c & 1) ^ ((c >> 1) & 1)) != 0;
    V("_gColoredSeparator") = cyan ? 7 : 3;
    Cycles(6 + 20 + (cyan ? 2 + 2 : 3) + 4 + 6);
}

void Port::PrintInventoryComputeScreenPtr() {
    uint16_t p = A("_TemporaryBuffer479");
    const uint8_t n = V("_gCurrentItemCount");
    for (uint8_t x = n; x; x--) p += 20;
    SetVW("_gScreenPtr", p);
    // beq end_line, or the loop: 20 cycles and the bne loop_line a line, the last bne falling through
    const uint16_t routine = A("_PrintInventoryComputeScreenPtr");
    const int beqEndLine = Taken(routine + 10), bneLoopLine = Taken(routine + 26);
    Cycles(6 + 13 + (n ? 2 + (20 + bneLoopLine) * n - (bneLoopLine - 2) : beqEndLine) + 6);
}

void Port::CleanWindowIfNecessary() {
    if (!V("_gShouldCleanWindow")) return;
    for (int line = 18; line <= 21; line++) Memset((uint16_t)(0xBB80 + 40 * line + 1), 32, 39);
    V("_gShouldCleanWindow") = 0;
    V("_gKeywordMenuSelected") = 0;
}

bool Port::ItemFilter(uint16_t filter) {
    const uint8_t loc = M((uint16_t)(VW("_gStreamItemPtr") + 2));
    if (filter == A("_AllContainersItemsFilterCallback")) {
        if (V("_gCurrentItem") >= e_ITEM__Last_Container + 1) return false;
        return loc == V("_gCurrentLocation") || loc == e_LOC_INVENTORY;
    }
    if (filter == A("_AllItemsFilterCallback")) return loc == V("_gCurrentLocation") || loc == e_LOC_INVENTORY;
    if (filter == A("_AllSceneItemsFilterCallback")) return loc == V("_gCurrentLocation");
    if (filter == A("_AllInventoryItemsFilterCallback")) return loc == e_LOC_INVENTORY;
    return false;    // _ItemFilteredOut
}

void Port::BuildContainerList() { BuildItemSetCallback(A("_AllContainersItemsFilterCallback")); }

// The items worth offering after the verb chosen
void Port::BuildContextualItemList() {
    const uint8_t x = V("_gWordCount");
    V("_gDisabledItemId") = V("_gWordBuffer", x - 1);   // the previous word (the verb, then the first item)
    const uint8_t verb = V("_gWordBuffer", 0);
    if (verb == e_WORD_TAKE) BuildItemSetCallback(A("_AllSceneItemsFilterCallback"));          // TAKE: here only
    else if (verb == e_WORD_DROP) BuildItemSetCallback(A("_AllInventoryItemsFilterCallback")); // DROP: carried only
    else BuildItemSetCallback(A("_AllItemsFilterCallback"));
}

void Port::BuildItemSetCallback(uint16_t filter) {
    SetVW("_gKeywordItemsFilter", filter);
    BuildItemList();
}

void Port::BuildItemList() {
    SetVW("_gKeywordMenuEntries", A("_TemporaryBuffer479"));
    V("_gKeywordMenuEntryCount") = 0;
    for (uint8_t x = 0; x != e_ITEM_COUNT_; x++) {
        ByteStreamComputeItemPtr(x);
        V("_gCurrentItem") = x;
        if (ItemFilter(VW("_gKeywordItemsFilter"))) AddItemEntry(x);
    }
    AddItemEntry(e_WORD_COUNT_);       // a "Cancel" entry closes the list
}

void Port::AddItemEntry(uint8_t a) {
    uint8_t &count = V("_gKeywordMenuEntryCount");
    M((uint16_t)(VW("_gKeywordMenuEntries") + count)) = a;
    count++;
}

// The player moves north, south, east, west, up or down
void Port::PlayerMove() {
    const uint8_t y = (uint8_t)(V("_gWordBuffer") - e_WORD_NORTH);
    const uint16_t ptr = VW("_gCurrentLocationPtr");
    const uint8_t loc = M((uint16_t)(ptr + y));
    Cycles(6 + 16 + PageCross(ptr, y));                // jsr; sec lda sbc tay lda (ptr),y cmp
    if (loc == e_LOC_NONE) {
        // "Can't go there": his code reaches _UnlockAchievementAsmA with the byte index in A but takes the bit from
        // whatever _param0 holds -- kept as it is
        Cycles(Taken(A("_PlayerMove") + 10) + 2);      // beq wrong_direction (crosses a page in EN), lda #
        UnlockAchievementAsmA(ACHIEVEMENT_WRONG_DIRECTION);
        SetVW("_param0", A("_gTextErrorInvalidDirection"));
        Cycles(10 + 3 - 6);                            // the message pointer, jmp _PrintErrorMessageShortAsm
        PrintErrorMessageShortAsm();
        return;
    }
    V("_gCurrentLocation") = loc;
    Cycles(2 + 3 + 2 + 2 + 6);                         // beq, sta, ldx ldy jsr _PlaySoundAsmXY
    PlaySoundAsmXY("_KeyClickHData");
    Cycles(3 - 6);                                     // jmp _LoadScene
    LoadScene();
}

void Port::UnlockAchievementAsmA(uint8_t a) {
    uint8_t &b = V("_gAchievements", a >> 3);
    const uint8_t v = b | (uint8_t)(1 << (V("_param0") & 7));
    // jsr; the byte's address, the bit (lda _BitMaskArray,x), ldy, ora (tmp0),y cmp (tmp0),y
    int c = 6 + 43 + PageCross(A("_BitMaskArray"), V("_param0") & 7);
    if (v != b) {
        b = v;
        V("_gAchievementsChanged") = 1;
        c += 2 + 12;                                   // beq, sta lda sta
    } else {
        c += 3;
    }
    Cycles(c + 6);
}

// 6502 time: game_utils.s, reached by jsr (RunAction's jmp (_param1) counts the way in). The error messages are
// lda ldx jmp _PrintErrorMessageAsmAX: sta stx, then _PrintErrorMessageAsm (its jsr counted there: -6)
void Port::TakeItem() {
    auto error = [&](const char *text) { Cycles(2 + 2 + 3 + 6 - 6); PrintErrorMessage(A(text)); };
    const uint8_t itemId = V("_gWordBuffer", 1);
    Cycles(6 + 3 + 2);                                                // jsr, lda cmp
    if (itemId == e_WORD_COUNT_) { Cycles(2 + 3 - 6); PrintSceneObjects(); return; }    // cancelled
    V("_gCurrentItem") = itemId;
    Cycles(3 + 3);                                                    // bne keep_going, sta
    ByteStreamComputeItemPtr(itemId);
    uint16_t itemPtr = VW("_gStreamItemPtr");
    const uint8_t loc = M((uint16_t)(itemPtr + 2));
    Cycles(2 + 5 + PageCross(itemPtr, 2) + 2);                        // ldy lda (ptr),y cmp
    if (loc == e_LOC_INVENTORY) { Cycles(2); error("_gTextErrorAlreadyHaveItem"); return; }
    Cycles(3 + 3);                                                    // bne, cmp _gCurrentLocation
    if (loc != V("_gCurrentLocation")) { Cycles(2); error("_gTextErrorItemNotPresent"); return; }
    Cycles(Taken(A("check_if_in_scene") + 2) + 3 + 2);                // beq check_inventory_space, lda cmp
    if (V("_gCurrentItemCount") >= 8) { Cycles(2); error("_gTextErrorInventoryFull"); return; }
    Cycles(3 + 2 + 5 + PageCross(itemPtr, 4) + 2);                    // bcc, ldy lda (ptr),y and
    if (M((uint16_t)(itemPtr + 4)) & ITEM_FLAG_IMMOVABLE) {
        // Each immovable item says why
        V("_param0") = V("_gCurrentItem");
        SetVW("_param1", A("_gImmovableItemMappingsArray"));
        Cycles(2 + 16 + 3 - 6);                                       // beq, the parameters, jmp _DispatchStream
        DispatchStreamAsm();
        return;
    }
    auto executeBytestream = [&]() {
        V("_param0") = V("_gCurrentItem");
        SetVW("_param1", A("_gTakeItemMappingsArray"));
        Cycles(16 + 3 - 6);                                           // the parameters, jmp _DispatchStream
        DispatchStreamAsm();
    };
    Cycles(3 + 2 + 5 + PageCross(itemPtr, 5));                        // beq, ldy lda (ptr),y
    if (!M((uint16_t)(itemPtr + 5))) { Cycles(2); executeBytestream(); return; }

    // The item needs a container
    Cycles(3 + 3 + 2);                                                // bne query_container, lda cmp
    if (V("_gWordCount") >= 3) {
        // already given as the third word (COMBINE WATER BUCKET -> TAKE WATER BUCKET)
        V("_gCurrentAssociatedItem") = V("_gWordBuffer", 2);
        Cycles(2 + 3 + 3 + 3);                                        // bcc, lda sta, jmp validate_answer
    } else {
        Cycles(3 + 18 + 10 + 12 + 10 + 10);                           // bcc; push, the callback, push, the message, the flags
        const uint8_t savedItem = V("_gCurrentItem");
        const uint16_t previousCallback = VW("_gAnswerProcessingCallback");
        SetVW("_gAnswerProcessingCallback", A("_ProcessContainerAnswer"));
        const uint16_t previousInputMessage = VW("_gInputMessage");
        SetVW("_gInputMessage", A("_gTextCarryInWhat"));
        V("_gInputAcceptsEmpty") = 1;
        V("_gContainerRequestMode") = 1;     // arrows off, ESC aborts
        AskInput();                          // "Carry it in what?"
        V("_gInputDone") = 0;
        V("_gContainerRequestMode") = 0;
        V("_gCurrentAssociatedItem") = V("_gWordBuffer", 0);
        SetVW("_gInputMessage", previousInputMessage);
        SetVW("_gAnswerProcessingCallback", previousCallback);
        V("_gInputAcceptsEmpty") = 0;
        V("_gCurrentItem") = savedItem;
        Cycles(15 + 28 + 6 + 7);                                      // the flags, the answer, pull back, the item
        ByteStreamComputeItemPtr(savedItem);
    }
    // Validate the answer
    const uint8_t container = V("_gCurrentAssociatedItem");
    Cycles(3 + 2);                                                    // lda cmp #e_WORD_SKIP
    if (container == e_WORD_SKIP) { Cycles(3 + 3 - 6); PrintSceneObjects(); return; }    // cancelled
    Cycles(2 + 2);                                                    // beq, cmp #e_ITEM_COUNT_
    if (container == e_ITEM_COUNT_) { Cycles(2 + 3 - 6); PrintSceneObjects(); return; }
    Cycles(3 + 3 + 2);                                                // bne validate_container, lda cmp
    itemPtr = VW("_gStreamItemPtr");
    if (container >= e_ITEM__Last_Container + 1) { Cycles(2); error("_gTextErrorNotAContainer"); return; }
    uint8_t mask = 1;
    for (uint8_t x = container; x; x--) mask <<= 1;
    // bcc, tax lda cpx, beq (taken) / the shifts (asl dex bne); ldy and (ptr),y
    Cycles(3 + 6 + (container ? 2 + 7 * container - 1 : 3) + 2 + 5 + PageCross(itemPtr, 5));
    if (!(mask & M((uint16_t)(itemPtr + 5)))) { Cycles(3); error("_gTextErrorNotAContainer"); return; }
    Cycles(2 + 3 + 2);                                                // beq, lda ldx
    ByteStreamComputeItemPtrIndexX(container, 2);
    const uint16_t containerPtr = VW("_gStreamAssociatedItemPtr");
    const uint8_t containerLoc = M((uint16_t)(containerPtr + 2));
    Cycles(2 + 5 + PageCross(containerPtr, 2) + 2);                   // ldy lda (ptr),y cmp
    if (containerLoc != e_LOC_INVENTORY) {
        Cycles(2 + 3);                                                // beq, cmp _gCurrentLocation
        if (containerLoc != V("_gCurrentLocation")) { Cycles(2); error("_gTextErrorMissingContainer"); return; }
    }
    // Room in the inventory: 8 if the container is already carried, else 7
    const uint8_t threshold = containerLoc == e_LOC_INVENTORY ? 8 : 7;
    // beq; ldy lda (ptr),y ldx cmp, bne (or inx), cpx
    Cycles(3 + 2 + 5 + PageCross(containerPtr, 2) + 2 + 2 + (containerLoc == e_LOC_INVENTORY ? 2 + 2 : 3) + 3);
    if (threshold < V("_gCurrentItemCount")) { Cycles(2); error("_gTextErrorInventoryFull"); return; }
    M((uint16_t)(containerPtr + 2)) = e_LOC_INVENTORY;      // the container goes into the inventory
    Cycles(3 + 8 + 2 + 5 + PageCross(containerPtr, 3) + 2);           // bcs, lda sta, ldy lda (ptr),y cmp
    if (M((uint16_t)(containerPtr + 3)) != 255) { Cycles(2); error("_gTextErrorAlreadyFull"); return; }
    // Both the item and an empty container
    M((uint16_t)(itemPtr + 3)) = container;
    M((uint16_t)(containerPtr + 3)) = V("_gCurrentItem");
    Cycles(Taken(A("check_if_container_empty") + 6) + 18 + 3);        // beq, lda sta lda sta, jmp execute_bytestream
    executeBytestream();
}

void Port::PrintActionMenu() {
    V("_gActionMenuCount")++;
    V("_gWordCount") = 0;
    V("_gShouldCleanWindow") = 1;
    WaitReleasedKey();
    for (;;) {
        CleanWindowIfNecessary();
        V("_gMaxWordIndex") = 1;
        // Depending on the context: a list of commands or a list of items
        if (VW("_gAnswerProcessingCallback") == A("_ProcessContainerAnswer")) {
            BuildContainerList();
        } else if (!V("_gWordCount")) {
            // Default input mode: the verb
            V("_gDisabledItemId") = 255;
            V("_gKeywordMenuEntryCount") = 12 + 1;     // +1 for CANCEL
            SetVW("_gKeywordMenuEntries", A("_gActionMappingMenu"));
        }
        const uint8_t x = RefreshActionMenu();
        V("_gWordBuffer", V("_gWordCount")) = x;
        if (FindActionMapping()) V("_gMaxWordIndex") = (uint8_t)((M((uint16_t)(VW("_gActionMappingPtr") + 1)) & 3) + 1);
        PrintKeywordBuffer();
        // The input loop runs the main handler, so the scene animations and the time out still happen
        do {
            V("_gInputKey") = ReadKeyNoBounce();
            if (AskInputCallback() != e_WORD_CONTINUE) V("_gInputKey") = KEY_ESC;
            WaitIRQ();
        } while (!V("_gInputKey"));
        if (CheckMenuKeys()) return;
        // Keep the selection between 0 and the entry count
        uint8_t sel = V("_gKeywordMenuSelected");
        if (sel & 0x80) sel = (uint8_t)(sel + V("_gKeywordMenuEntryCount"));
        if (sel >= V("_gKeywordMenuEntryCount")) sel = 0;
        V("_gKeywordMenuSelected") = sel;
        SkipDisabledItem();
    }
}

void Port::SkipDisabledItem() {
    uint8_t &sel = V("_gKeywordMenuSelected");
    if (M((uint16_t)(VW("_gKeywordMenuEntries") + sel)) == V("_gDisabledItemId")) sel++;
}

// true when the menu closes (his code pops its caller's return address)
bool Port::CheckMenuKeys() {
    const uint8_t key = V("_gInputKey");
    uint8_t &sel = V("_gKeywordMenuSelected");
    auto escape = [&]() {
        V("_gWordCount") = 0;
        V("_gWordBuffer", 0) = e_WORD_SKIP;
        PrintSceneObjects();
        ResetInput();
        V("_gActionMenuCount")--;
        return true;
    };
    if (key == KEY_UP) { sel--; return false; }
    if (key == KEY_DOWN) { sel++; return false; }
    if (key == KEY_LEFT) { sel = (uint8_t)(sel - 4); return false; }
    if (key == KEY_RIGHT) { sel = (uint8_t)(sel + 4); return false; }
    if (key == KEY_DEL && V("_gWordCount")) {
        // Delete the selected word
        V("_gWordCount")--;
        V("_gShouldCleanWindow") = 1;
        return false;
    }
    if (key == KEY_DEL) return false;
    if (key == KEY_ESC) return escape();
    if (key != KEY_SPACE && key != KEY_RETURN) return false;
    // validate
    uint8_t x = V("_gWordCount");
    const uint8_t a = V("_gWordBuffer", x);
    if (a == V("_gDisabledItemId")) return false;     // can't select it
    if (a == e_WORD_COUNT_) return escape();          // CANCEL
    x++;
    if (x < V("_gMaxWordIndex")) {
        // more words to come
        V("_gWordCount")++;
        V("_gShouldCleanWindow") = 1;
        BuildContextualItemList();
        return false;
    }
    V("_param0") = 16 + 4;
    ClearMessageWindowAsm();
    if (VW("_gAnswerProcessingCallback") == A("_ProcessContainerAnswer")) {
        V("_gInputKey") = 0;
        V("_gInputDone") = 1;
        V("_gActionMenuCount")--;
        return true;
    }
    RunWordBufferCommand();
    V("_gActionMenuCount")--;
    return true;
}

void Port::PrintSceneInformation() {
    // The score: sprintf((char*)0xbb80+16*40+1,gTextScore,gScore); his parameters go on the C stack: (sp),y stores
    Cycles(6 + 66);
    Sprintf(0xBB80 + 16 * 40 + 1, A("_gTextScore"), {(int16_t)VW("_gScore")});
    PrintSceneDirections();
    PrintSceneObjects();
    Cycles(3 - 6);                                                    // jmp _PrintInventory: its rts is ours
    PrintInventory();
}

void Port::PrintSceneDirections() {
    uint8_t bit = 1, flags = 0;
    const uint16_t loc = VW("_gCurrentLocationPtr");
    int c = 6 + 11;
    for (int y = 0; y < e_DIRECTION_COUNT_; y++, bit <<= 1) {
        c += 5 + PageCross(loc, y) + 2;
        if (M((uint16_t)(loc + y)) != e_LOC_NONE) { flags |= bit; c += 2 + 11; }
        else c += 3;
        c += 9 + (y + 1 < e_DIRECTION_COUNT_ ? 3 : 2);              // asl iny cpy bne
    }
    V("_gFlagDirections") = flags;
    Cycles(c + 6);
}

void Port::InputArrows() {
    if (V("_gContainerRequestMode")) {
        // "Carry it in what?": the arrows do nothing and ESC aborts quietly
        if (V("_gInputKey") == KEY_ESC) {
            V("_gWordBuffer", 0) = e_WORD_SKIP;
            V("_gWordCount") = 1;
            V("_gInputDone") = 1;
        }
        return;
    }
    if (V("_gInputBufferPos")) { PlayErrorSound(); return; }     // something typed already
    V("_gWordCount") = 1;
    uint8_t word = 0;
    bool store = false;
    const uint16_t bank = A("_KeyBank");
    // Diagonals: with a direction or fire down, wait up to 7/50th of a second for the other key
    if (M(bank + 4) & (MATRIX_KEY_UP + MATRIX_KEY_LEFT + MATRIX_KEY_DOWN + MATRIX_KEY_RIGHT + MATRIX_KEY_SPACE)) {
        for (int x = 7; x; x--) {
            const uint8_t y = M(bank + 4);
            if ((y & MATRIX_KEY_UP) && (y & (MATRIX_KEY_LEFT + MATRIX_KEY_RIGHT + MATRIX_KEY_SPACE))) { word = e_WORD_UP; store = true; break; }
            if ((y & MATRIX_KEY_DOWN) && (y & (MATRIX_KEY_LEFT + MATRIX_KEY_RIGHT + MATRIX_KEY_SPACE))) { word = e_WORD_DOWN; store = true; break; }
            WaitIRQ();
        }
    }
    if (!store) {
        const uint8_t key = V("_gInputKey");
        if (key == KEY_ESC) { word = e_WORD_HELP; store = true; }
        else if (key == KEY_LEFT) { word = e_WORD_WEST; store = true; }
        else if (key == KEY_RIGHT) { word = e_WORD_EAST; store = true; }
        else {
            const bool ctrl = M(bank + 2) & 16;
            const bool shift = (M(bank + 4) | M(bank + 7)) & 16;
            if (!ctrl && !shift) {
                if (key == KEY_UP) { word = e_WORD_NORTH; store = true; }
                else if (key == KEY_DOWN) { word = e_WORD_SOUTH; store = true; }
            }
            if (!store && !(shift && !ctrl)) {
                if (key == KEY_UP) { word = e_WORD_UP; store = true; }
                else if (key == KEY_DOWN) { word = e_WORD_DOWN; store = true; }
            }
            if (!store) {
                // SHIFT scrolls the list of what is here: UP moves the offset on, anything else back
                if (key == KEY_UP) V("_gInventoryOffset")++;
                else V("_gInventoryOffset")--;
                PrintSceneObjects();
                return;
            }
        }
    }
    V("_gWordBuffer", 0) = word;
    V("_gWordBuffer", 1) = e_WORD_COUNT_;      // sentinel so the printing stops
    PrintKeywordBuffer();
    ShortWait();                                // half a second
    RunWordBufferCommand();
}

void Port::RunWordBufferCommand() {
    CallNative(VW("_gAnswerProcessingCallback"));
    ResetInputAfterCommand();
}

void Port::ResetInputAfterCommand() {
    // reset_input
    ResetInput();
    V("_gWordBuffer", 0) = e_WORD_SKIP;        // no double execution when ENTER follows
    V("_gAskQuestion") = 1;
}

// Each word of the input buffer becomes a word id (or e_WORD_COUNT_ when it matches nothing reachable)
void Port::ParseInputBuffer() {
    V("_gWordBuffer", 0) = V("_gWordBuffer", 1) = V("_gWordBuffer", 2) = e_WORD_COUNT_;
    V("_gWordCount") = 0;
    const uint16_t input = A("_gInputBuffer");
    // main_loop's beq done (+15), store_word's bne main_loop, next_item's bcc / bne search_items_loop
    const int beqDone = Taken(A("_ParseInputBuffer") + 15), bneMainLoop = Taken(A("store_word") + 8);
    const int bccSearchItems = Taken(A("compare_item") + 37), bneSearchItems = Taken(A("compare_item") + 41);
    Cycles(6 + 16);
    uint8_t y = 0;
    for (;;) {
        uint8_t c = M((uint16_t)(input + y));
        Cycles(4 + PageCross(input, y));
        if (!c) { Cycles(beqDone + 6); return; }
        Cycles(2 + 2);
        if (c == ' ') { y++; Cycles(2 + 2 + 3); continue; }
        Cycles(3 + 3);                                        // bne not_space, sty tmp2
        const uint8_t start = y;
        do {
            y++;
            c = M((uint16_t)(input + y));
            Cycles(2 + 4 + PageCross(input, y));
            if (!c) { Cycles(3); break; }
            Cycles(2 + 2 + (c != ' ' ? 3 : 2));
        } while (c != ' ');
        const uint8_t end = y;
        SetVW("_param0", (uint16_t)(input + start));
        uint8_t x = e_WORD_COUNT_;
        bool found = false;
        Cycles(25);
        if (!V("_gWordCount")) {
            Cycles(2 + 10);
            // the verbs first
            for (uint16_t p = A("_gWordsArray");; p += 3) {
                const uint8_t id = M((uint16_t)(p + 2));
                Cycles(2 + 5 + PageCross(p, 2) + 2);
                if (id == e_WORD_COUNT_) { Cycles(3); break; }
                x = id;
                SetVW("_param1", MW(p));
                Cycles(2 + 2 + 2 + 5 + PageCross(p, 0) + 3 + 2 + 5 + PageCross(p, 1) + 3);
                if (KeywordCompare()) { found = true; Cycles(2); break; }
                // next_verb: clc lda adc sta, bcc (inc tmp5+1, bne when it carries)
                Cycles(3 + 10 + (((p & 0xFF) + 3) > 0xFF ? 2 + 5 + 3 : 3));
            }
        } else {
            Cycles(3);
        }
        if (!found) {
            Cycles(12);
            // then the items, by the name after the "_" of their description, if they are here or carried
            uint16_t p = A("_gItems");
            for (x = 0;; x++, p += 6) {
                Cycles(2);
                if (x == e_ITEM_COUNT_) { x = e_WORD_COUNT_; Cycles(2 + 2 + 3); break; }
                const uint16_t desc = MW(p);
                Cycles(3 + 22 + PageCross(p, 0) + PageCross(p, 1));
                uint8_t yy = 0;
                for (;;) {
                    const uint8_t d = M((uint16_t)(desc + yy));
                    Cycles(5 + PageCross(desc, yy));
                    if (!d) { Cycles(3); break; }
                    yy++;
                    Cycles(2 + 2 + 2 + (d == '_' ? 2 : 3));
                    if (d == '_') break;
                }
                SetVW("_param1", (uint16_t)(desc + yy));
                Cycles(18);
                const bool same = KeywordCompare();
                // next_item: inx clc lda adc sta, bcc (inc, bne when it carries); both cross a page in EN
                const int next = 2 + 10 + (((p & 0xFF) + 6) > 0xFF ? 2 + 5 + bneSearchItems : bccSearchItems);
                if (!same) { Cycles(3 + next); continue; }
                const uint8_t loc = M((uint16_t)(p + 2));
                Cycles(2 + 2 + 5 + PageCross(p, 2) + 2);
                if (loc == e_LOC_INVENTORY) { Cycles(3); break; }
                Cycles(2 + 3);
                if (loc == V("_gCurrentLocation")) { Cycles(3); break; }
                Cycles(2 + next);
            }
        }
        V("_gWordBuffer", V("_gWordCount")) = x;
        V("_gWordCount")++;
        y = end;
        Cycles(15 + bneMainLoop);                             // store_word: ldy stx inc, ldy tmp3, bne main_loop
    }
}

bool Port::KeywordCompare() {
    const uint16_t a = VW("_param0"), b = VW("_param1");
    uint8_t y = 0;
    Cycles(6 + 2);
    for (;;) {
        Cycles(5 + PageCross(a, y));
        const uint8_t c1 = ConvertChar(M((uint16_t)(a + y)));
        V("_param2") = c1;
        Cycles(3 + 5 + PageCross(b, y));
        const uint8_t c2 = ConvertChar(M((uint16_t)(b + y)));
        Cycles(3);
        if (c2 != c1) { Cycles(3 + 6); return false; }
        Cycles(2 + 3);
        if (!c1) { Cycles(3 + 6); return true; }
        y++;
        Cycles(2 + 2 + (y ? 3 : 2));
        if (!y) { Cycles(6); return true; }
    }
}

// 6502 time: game_utils.s's _AskInput instruction by instruction, the (zp),y reads +1 on a page crossing
void Port::AskInput() {
    Cycles(6);
    ResetInput();               // also clears gInputDone
    const uint16_t background = A("_gPrintMessageBackground");
    // The branches whose cost depends on the build's layout: main_loop's bne done_and_quit and beq inner_loop,
    // print_cursor's beq inner_loop, quit_return's beq quit_done and the bne restore_loop
    const uint16_t ask = A("_AskInput");
    const int bneDoneAndQuit = Taken(ask + 5), beqInnerLoop = Taken(ask + 9), beqInnerLoop2 = Taken(A("print_cursor") + 12);
    const int beqQuitDone = Taken(A("quit_return") + 4), bneRestoreLoop = Taken(A("restore_loop") + 6);
    for (;;) {
        // main_loop
        if (V("_gInputDone")) { Cycles(3 + bneDoneAndQuit + 6); return; }
        Cycles(3 + 2 + 3);
        uint16_t status = VW("_gStatusMessageLocation");
        if (V("_gAskQuestion")) {
            V("_gAskQuestion") = 0;
            const bool message = M(VW("_gInputMessage")) != 0;
            Cycles(2 + 2 + 3 + 5 + PageCross(VW("_gInputMessage"), 0) + (message ? 2 : 3));
            if (message) {
                // Save the area under the prompt (offsets 1..39, the attribute stays)
                Cycles(2);
                for (int y = 39; y; y--) {
                    M((uint16_t)(background - 1 + y)) = M((uint16_t)(status + y));
                    Cycles(5 + PageCross(status, y) + 5 + 2 + (y > 1 ? 3 : 2));
                }
                SetVW("_param0", VW("_gInputMessage"));
                V("_param1") = 2;
                Cycles(3 + 3 + 3 + 3 + 2 + 3);
                PrintStatusMessageAsm();
            }
            // Erase the prompt area
            status = VW("_gStatusMessageLocation");
            Cycles(2 + 2 + 39 * (6 + 2 + 2 + 3) - 1);
            for (int y = 41; y != 80; y++) M((uint16_t)(status + y)) = ' ';
        } else {
            Cycles(beqInnerLoop);                     // beq inner_loop taken
        }
        // inner loop: until a key comes
        uint8_t key;
        for (;;) {
            const uint8_t answer = AskInputCallback();
            Cycles(2 + (answer == e_WORD_CONTINUE ? 3 : 2 + 6));
            if (answer != e_WORD_CONTINUE) return;
            InputCheckKey();
            // The input line: "%c>%s%c " with red after an error, green otherwise, and the blinking cursor
            status = VW("_gStatusMessageLocation");
            uint8_t y = 41;
            Cycles(2 + 2 + 3 + (V("_gInputErrorCounter") ? 2 + 2 : 3) + 6 + 2 + 2 + 6 + 2);
            M((uint16_t)(status + y)) = V("_gInputErrorCounter") ? 1 : 2;
            y++;
            M((uint16_t)(status + y)) = '>';
            const uint16_t input = A("_gInputBuffer");
            for (uint8_t x = 0;; x++) {
                y++;
                const uint8_t c = M((uint16_t)(input + x));
                Cycles(2 + 4 + PageCross(input, x) + (c ? 2 + 6 + 2 + 3 : 3));
                if (!c) break;
                M((uint16_t)(status + y)) = c;
            }
            uint8_t cursor = 32;
            Cycles(2 + 3 + 2);
            if (V("_gInputKey") != KEY_RETURN) {
                cursor = 32 & V("_VblCounter");
                Cycles(2 + 3 + (cursor ? 3 : 2 + 2));
                if (!cursor) cursor = 32 + 128;     // inverse: the cursor shows
            } else {
                Cycles(3);
            }
            M((uint16_t)(status + y)) = cursor;
            y++;
            M((uint16_t)(status + y)) = 32;        // trailing space (cleans up after a delete)
            Cycles(6 + 2 + 2 + 6);
            WaitIRQ();
            key = V("_gInputKey");
            Cycles(3 + (key ? 2 : beqInnerLoop2));
            if (key) break;
        }
        if (key == KEY_DEL) { Cycles(2 + 2); InputDelete(); Cycles(3); continue; }
        Cycles(2 + 3 + 2);                            // cmp #KEY_DEL, bne not_del, cmp #KEY_RETURN
        if (key == KEY_RETURN) {
            Cycles(3);
            if (onTrace) onTrace("Return");
            bool valid = ValidateInputReturn() != 0;
            Cycles(2 + (valid ? 3 : 2));
            if (!valid) {
                const bool words = V("_gWordCount") != 0;
                Cycles(3 + (words ? 3 : 2));
                if (!words) {
                    valid = V("_gInputAcceptsEmpty") != 0;
                    Cycles(4 + (valid ? 2 : 3));
                }
            }
            if (!valid) { InputError(); Cycles(3); continue; }
            Cycles(3 + 4 + 3 + 4);                    // the callback's address into the jsr
            const uint8_t answer = CallNative(VW("_gAnswerProcessingCallback"));
            Cycles(2 + (answer == e_WORD_CONTINUE ? 2 : 3));
            if (answer == e_WORD_CONTINUE) {
                ResetInput();
                V("_gAskQuestion") = 1;
                Cycles(2 + 3 + 3);
                continue;
            }
            // quit: put back what was under the prompt
            const bool message = M(VW("_gInputMessage")) != 0;
            Cycles(2 + 5 + PageCross(VW("_gInputMessage"), 0) + (message ? 2 : beqQuitDone));
            if (message) {
                status = VW("_gStatusMessageLocation");
                Cycles(2);
                for (int y = 39; y; y--) {
                    M((uint16_t)(status + y)) = M((uint16_t)(background - 1 + y));
                    Cycles(4 + PageCross(background - 1, y) + 6 + 2 + (y > 1 ? bneRestoreLoop : 2));
                }
            }
            Cycles(6);
            return;
        }
        Cycles(2 + 2);                                // beq handle_return not taken, cmp #KEY_UP
        if (key >= KEY_UP && key < KEY_ESC + 1) { Cycles(2 + 2 + 3); InputArrows(); Cycles(3); continue; }
        Cycles(key < KEY_UP ? 3 : 2 + 2 + 2);         // bcc handle_default / cmp, bcs on
        InputDefaultKey();
        Cycles(3);
    }
}

void Port::InputDefaultKey() {
    Cycles(6);
    if (!ValidateInputSpace()) { Cycles(3 - 6); InputError(); return; }      // beq _InputError: no jsr of its own
    uint8_t key = V("_gInputKey");
    Cycles(2 + 3 + 2);
    if (key < 32) { Cycles(3 + 6); return; }                                // not displayable: bcc InputQuit (rts)
    Cycles(2);
    if (V("_gInputShift")) Cycles(3 + 3);
    else if (key < 'A') Cycles(3 + 2 + 2 + 3);
    else if (key > 'Z') Cycles(3 + 2 + 2 + 2 + 2 + 3);
    else Cycles(3 + 2 + 2 + 2 + 2 + 2 + 2 + 3);
    if (!V("_gInputShift") && key >= 'A' && key <= 'Z') {
        key |= 32;                              // lower case unless SHIFT
        V("_gInputKey") = key;
    }
    const uint8_t pos = V("_gInputBufferPos");
    if (pos >= V("_gInputMaxSize")) { Cycles(3 + 3 + 3 - 6); InputError(); return; }    // no room
    Cycles(3 + 3 + 2 + 3 + 5 + 2 + 2 + 5 + 3 + 2 + 2 + 3);
    V("_gInputBuffer", pos) = key;
    V("_gInputBuffer", pos + 1) = 0;
    V("_gInputBufferPos") = (uint8_t)(pos + 1);
    PlaySoundAsmXY("_KeyClickLData");
}

// Reached by jsr from AskInput, by a branch from InputDefaultKey (which takes the 6 back)
void Port::InputError() {
    Cycles(6 + 2 + 3 - 6);                      // lda #25, sta; then falls into _PlayErrorSound
    V("_gInputErrorCounter") = 25;
    PlayErrorSound();
}

void Port::PlayErrorSound() { Cycles(6 + 2 + 2 + 3); PlaySoundAsmXY("_ErrorPlop"); }

// The list of all the action words, with alternating coloured separators (CALL_NATIVE from the HELP script)
// 6502 time: game_utils.s, reached by jsr (RunAction's jmp (_param1) counts the way in); each _PrintStringInternalAX
// is the caller's lda/ldx (or the table reads) and sta/stx, then PrintStringInternal (its jsr counted there)
void Port::ShowHelp() {
    V("_param0") = 16 + 4;           // blue paper
    Cycles(6 + 5);                                     // jsr, lda sta
    ClearMessageAndInventoryWindow();
    V("_gPrintWidth") = 38;
    SetVW("_gPrintAddress", 0xBB80 + 40 * 18 + 1);
    V("_gPrintPos") = 0;
    Cycles(24);                                        // the width, the address, ldy sty sty
    uint8_t counter = 0;
    const uint16_t words = A("_gWordsArray");
    // beq end_loop, beq end_truncate, bne loop_keyword: other pages in FR
    const int beqEndLoop = Taken(A("loop_keyword") + 3), beqEndTruncate = Taken(A("end_counter_reset") + 10);
    const int bneLoopKeyword = Taken(A("next_keyword") + 5);
    uint8_t y = 0;
    do {
        Cycles(4 + PageCross((uint16_t)(words + 1), y));      // ldx words+1,y
        if (!M((uint16_t)(words + y + 1))) { Cycles(beqEndLoop); break; }    // pointer MSB 0 ends the list
        counter++;                                     // resets at the start of a new line
        Cycles(2 + 5 + 3);                             // beq, inc tmp2, lda _gPrintPos
        if (!V("_gPrintPos")) { counter = 0; Cycles(2 + 3); }
        else Cycles(3);
        Cycles(3 + 4 + PageCross(words, y) + 6);       // sty tmp3, lda words,y, sta/stx
        PrintString(MW((uint16_t)(words + y)));
        Cycles(3);                                     // ldx _gPrintLineTruncated
        if (V("_gPrintLineTruncated")) { counter = 0; Cycles(2 + 3); }    // a wrap counts as a new line
        else Cycles(beqEndTruncate);
        Cycles(3 + 4);                                 // lda cmp
        if (V("_gPrintPos") < V("_gPrintWidth")) {     // line full: no separator
            V("_gColoredSeparator") = (uint8_t)(((counter & 1) << 2) | 3);
            Cycles(2 + 15 + 4 + 6);                    // bcs, the colour, lda ldx, sta/stx
            PrintString(A("_gColoredSeparator"));
        } else {
            Cycles(3);
        }
        y = (uint8_t)(y + 3);
        Cycles(9 + (y ? bneLoopKeyword : 2));          // ldy iny iny iny, bne
    } while (y);
    Cycles(4 + 6);                                     // lda ldx, sta/stx
    PrintString(A("_gTextUseShiftToHighlight"));
    Cycles(3 - 6);                                     // jmp _WaitKey
    WaitKey();
}

// ==== OSDK sprintf (the formats his texts use) ==========================================================================

// The OSDK library's sprintf (lib/printf.s, lib/itoa.s), with its 6502 time: the format is walked with (tmp),y,
// every character goes out through printvect -> storechar (a self-modified sta), numbers through itoa / udiv10
void Port::Sprintf(uint16_t dest, uint16_t format, std::initializer_list<int> args) {
    auto arg = args.begin();
    uint16_t d = dest;
    int argOffset = 4;                                                // saveptrarg: after the destination and the format
    // jsr _sprintf; printvect = storechar; the destination into storechar; printf: the format pointer, saveptrarg
    int c = 6 + 12 + 2 + 5 + 4 + 2 + 5 + 4 + 2 + StackReadCross({0, 1}) + 5 + 3 + 2 + 5 + 3 + 2 + 4 + StackReadCross({2, 3}) + 2;
    auto store = [&](uint8_t ch) {                                     // jsr printvect, jmp storechar, sta, inc, bne, rts
        M(d++) = ch;
        c += 6 + 3 + 4 + 6 + ((d & 0xFF) ? 3 : 2 + 6) + 6;
    };
    const uint16_t buf = A("bufconv");
    auto printString = [&](uint16_t str) {                             // prtsloop over (op2),y, then endprts
        for (int y = 0;; y++) {
            const uint8_t ch = M((uint16_t)(str + y));
            c += 5 + PageCross(str, y) + 2;
            if (!ch) { c += 3; break; }
            c += 2;
            store(ch);
            c += 2 + 3;
        }
        c += 4 + 3;
    };
    auto nextArg = [&]() {                                             // jsr nextarg: two (sp),y reads
        c += 6 + 34 + StackReadCross({argOffset, argOffset + 1});
        argOffset += 2;
        return arg != args.end() ? *arg++ : 0;
    };
    auto itoa = [&](int value, bool isSigned) {
        uint16_t v = (uint16_t)value;
        int digits[8], n = 0;
        if (isSigned) {
            c += 6 + 2 + 4 + 3;                                       // jsr itoa, ldy, sty bufconv, lda op2+1
            if (v & 0x8000) { c += 2 + 2 + 4 + 2 + 2 + 3 + 3 + 2 + 3 + 3; v = (uint16_t)(0 - v); }
            else c += 3 + 2 + 4 + 3;                                  // bpl uitoa: ldy sty jmp
        } else {
            c += 6 + 2 + 4 + 3;
        }
        const bool minus = isSigned && (value & 0x8000);
        do {
            // udiv10: 16 shift-subtract steps
            int cu = 6 + 6;                                           // jsr, lda #0 ldx #16 clc
            uint16_t q = v;
            unsigned acc = 0, carry = 0;
            for (int bit = 0; bit < 16; bit++) {
                const unsigned out = (q >> 15) & 1;
                q = (uint16_t)((q << 1) | carry);
                acc = (acc << 1) | out;
                cu += 14;
                if (acc >= 10) { acc -= 10; carry = 1; cu += 2 + 2; } else { carry = 0; cu += 3; }
                cu += 2 + (bit < 15 ? 3 : 2);
            }
            q = (uint16_t)((q << 1) | carry);
            cu += 10 + 6;                                             // rol rol rts
            c += cu;
            digits[n++] = (int)acc;
            v = q;
            c += 3 + 2 + 3 + 3 + (v ? 3 : 2);                         // pha iny lda ora bne
        } while (v);
        c += 4 + (minus ? 2 + 2 : 3);                                 // lda bufconv, beq / inx
        c += 20 * n - 1 + 17;                                         // poploop, the terminator, ldx lda rts
        int x = minus ? 1 : 0;
        if (minus) M(buf) = '-';
        else M(buf) = 0;
        for (int i = n - 1; i >= 0; i--) M((uint16_t)(buf + x++)) = (uint8_t)('0' + digits[i]);
        M((uint16_t)(buf + x)) = 0;
    };
    for (uint16_t y = 0;; y++) {
        const uint16_t f = (uint16_t)(format + y);
        const uint8_t ch = M(f);
        c += 5 + PageCross(format, y) + 2;                            // lda (tmp),y, tax
        if (!ch) { c += 3; break; }
        c += 2 + 2;                                                   // beq, cmp #'%'
        if (ch != '%') { c += 2; store(ch); c += 2 + 3; continue; }
        c += 3 + 2;                                                   // beq formfield, iny
        y++;
        const uint8_t spec = M((uint16_t)(format + y));
        c += 5 + PageCross(format, y) + 2;
        if (spec == 'd' || spec == 'u') {
            c += spec == 'd' ? 3 : 2 + 2 + 3;
            c += 2 + 4;                                               // iny, sty saveptrform
            const int v = nextArg();
            itoa(v, spec == 'd');
            c += 3 + 3 + 2 + 3;                                       // stx sta op2, ldy #0, jmp prtsloop
            printString(buf);
        } else if (spec == 'c') {
            c += 2 + (2 + 2) * 3 + 2 + 3;                             // past d u f s, to c
            c += 4 + 4 + 5 + StackReadCross({argOffset}) + 2 + 2 + 2 + 4 + 4 + 3;
            argOffset += 2;
            const int v = arg != args.end() ? *arg++ : 0;
            store((uint8_t)v);
            c += 2 + 3;
        } else {
            // not used by the game module; %% and unknown letters print the '%' itself
            c += 2 + (2 + 2) * 5 + 3;
            store('%');
            c += 2 + 3;
        }
    }
    // endform: printvect is storechar, so the terminator goes out too
    c += 4 + 2 + 2 + 4 + 2 + 2 + 2;
    M(d) = 0;
    c += 6 + 3 + 4 + 6 + (((uint16_t)(d + 1) & 0xFF) ? 3 : 2 + 6) + 6;
    c += 6;
    Cycles(c);
}

// ==== native routines by address ========================================================================================
// Script CALL_NATIVE, the answer callback and the action table point at his routines by address; each maps to its port.

uint8_t Port::CallNative(uint16_t addr) {
    struct Entry { const char *label; uint8_t (*fn)(Port &); };
    static const Entry table[] = {
        {"_ProcessAnswer", [](Port &p) { return p.ProcessAnswer(); }},
        {"_ProcessContainerAnswer", [](Port &p) { return p.ProcessContainerAnswer(); }},
        {"_PlayerMove", [](Port &p) { p.PlayerMove(); return (uint8_t)0; }},
        {"_TakeItem", [](Port &p) { p.TakeItem(); return (uint8_t)0; }},
        {"_DropItem", [](Port &p) { p.DropItem(); return (uint8_t)0; }},
        {"_ShowHelp", [](Port &p) { p.ShowHelp(); return (uint8_t)0; }},
        {"_PlayMonkeyKing", [](Port &p) { p.PlayMonkeyKing(); return (uint8_t)0; }},
        {"_Reset", [](Port &p) { p.ResetMachine(); return (uint8_t)0; }},
    };
    for (const Entry &e : table)
        if (m.HasSym(e.label) && A(e.label) == addr) return e.fn(*this);
    for (auto &extra : nativeExtras)
        if (m.HasSym(extra.first.c_str()) && A(extra.first.c_str()) == addr) return extra.second();
    const std::string *name = m.SymAt(addr);
    fprintf(stderr, "Encounter: no native routine for $%04X (%s)\n", addr, name ? name->c_str() : "?");
    return 0;
}

}

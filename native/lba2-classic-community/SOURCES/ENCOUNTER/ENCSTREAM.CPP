// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// bytestream.s: the script interpreter, command by command. The scripts themselves are his bytes in memory.
#include "ENCPORT.H"
#include <cstdio>

namespace Encounter {

enum {
    COMMAND_END = 0, COMMAND_RECTANGLE, COMMAND_FILL_RECTANGLE, COMMAND_TEXT, COMMAND_WHITE_BUBBLE, COMMAND_BLACK_BUBBLE,
    COMMAND_WAIT, COMMAND_BITMAP, COMMAND_FADE_BUFFER, COMMAND_JUMP, COMMAND_JUMP_IF_TRUE, COMMAND_JUMP_IF_FALSE,
    COMMAND_INFO_MESSAGE, COMMAND_DISPLAY_IMAGE, COMMAND_DISPLAY_IMAGE_ONLY, COMMAND_END_AND_REFRESH, COMMAND_ERROR_MESSAGE,
    COMMAND_SET_ITEM_LOCATION, COMMAND_SET_ITEM_FLAGS, COMMAND_UNSET_ITEM_FLAGS, COMMAND_SET_ITEM_DESCRIPTION,
    COMMAND_SET_LOCATION_DIRECTION, COMMAND_UNLOCK_ACHIEVEMENT, COMMAND_INCREASE_SCORE, COMMAND_GAME_OVER,
    COMMAND_CLEAR_FULL_TEXT_AREA, COMMAND_SET_SCENE_IMAGE, COMMAND_DISPLAY_IMAGE_NOBLIT, COMMAND_CLEAR_TEXT_AREA,
    COMMAND_GOSUB, COMMAND_RETURN, COMMAND_DO_ONCE, COMMAND_SET_CUT_SCENE, COMMAND_PLAY_SOUND, COMMAND_WAIT_RANDOM,
    COMMAND_START_CLOCK, COMMAND_STOP_CLOCK, COMMAND_END_AND_PARTIAL_REFRESH, COMMAND_LOAD_MUSIC, COMMAND_STOP_MUSIC,
    COMMAND_WAIT_KEYPRESS, COMMAND_QUICK_MESSAGE, COMMAND_SET_SKIP_POINT, COMMAND_SET_PLAYER_LOCATION,
    COMMAND_SET_CURRENT_ITEM, COMMAND_CALL_NATIVE, COMMAND_COMBINE_ITEMS, COMMAND_KEYPRESS_MESSAGE, COMMAND_CLEAR_BUBBLES,
    COMMAND_SET_STRIDE, COMMAND_DISPLAY_IMAGE_NO_CLEAR_TEXT, _COMMAND_COUNT
};
enum { OPERATOR_CHECK_ITEM_LOCATION = 0, OPERATOR_CHECK_ITEM_FLAG, OPERATOR_CHECK_PLAYER_LOCATION, OPERATOR_CHECK_ITEM_CONTAINER, OPERATOR_CHECK_ADDRESS_VALUE };
enum { MAX_BUBBLE = 4 };

// ==== helpers his C code reaches through macros (common.h) ==============================================================

void Port::SetByteStream(uint16_t stream) { SetVW("_gCurrentStream", stream); SetVW("_gDelayStream", 0); }
void Port::PlayStream(uint16_t stream) { SetVW("_param0", stream); PlayStreamAsm(); }
void Port::DispatchStream(uint16_t table, uint8_t id) { V("_param0") = id; SetVW("_param1", table); DispatchStreamAsm(); }
void Port::ClearMessageWindow(uint8_t paper) { V("_param0") = paper; ClearMessageWindowAsm(); }
void Port::PrintErrorMessage(uint16_t message) { SetVW("_param0", message); PrintErrorMessageAsm(); }
void Port::PrintStatusMessage(uint8_t colour, uint16_t message) { SetVW("_param0", message); V("_param1") = colour; PrintStatusMessageAsm(); }

// ==== the interpreter ===================================================================================================

// 6502 time in this file: bytestream.s instruction by instruction. Every routine counts the jsr that reached it
// and its rts; a command counts HandleByteStream's jsr $0000 (RunCommand: 6); a jmp to a routine that counts its
// own jsr is 3 - 6. (zp),y reads through the stream pointer: +1 when they cross a page (SC).

// No delay: 0. Else one frame of it goes and 1
bool Port::DecrementDelayStream() {
    uint8_t &lo = V("_gDelayStream", 0), &hi = V("_gDelayStream", 1);
    if (!(lo | hi)) { Cycles(6 + 3 + 3 + 2 + 6); return false; }
    Cycles(6 + 3 + 3 + 3 + 3 + (lo ? 3 : 2 + 5) + 5 + 2 + 6);
    if (!lo) hi--;
    lo--;
    return true;
}

uint8_t Port::ByteStreamGetNextByte() {
    const uint16_t s = VW("_gCurrentStream");
    const uint8_t v = M(s);
    Cycles(6 + 2 + 5 + 5 + (((s + 1) & 0xFF) ? 3 : 2 + 5) + 2 + 6);
    SetVW("_gCurrentStream", (uint16_t)(s + 1));
    return v;
}

uint8_t Port::StreamByte(uint8_t y) { return M((uint16_t)(VW("_gCurrentStream") + y)); }

// _ByteStreamMoveByA: body + rts (the way in -- lda #n, jmp or jsr -- is the caller's)
void Port::ByteStreamMoveByA(uint8_t a) { Cycles(22); SetVW("_gCurrentStream", (uint16_t)(VW("_gCurrentStream") + a)); }

// The page crossing of a (_gCurrentStream),y read
static int SC(Port &p, int y) { return PageCross(p.VW("_gCurrentStream"), y); }

// audio.s _StartMusic with the music enabled, from its entry to the rts: the pointers, then the header walked past one
// PSG entry (four bytes) for every three channels of the song, then the player patched
static int StartMusicCycles(Port &p, uint16_t music) {
    int c = 4 + 2 + 50 + PageCross(music, 1);
    uint8_t count = p.M((uint16_t)(music + 1));
    for (;;) {                                               // scan_header_loop
        c += 27;
        const bool carry = count >= 3;
        count = (uint8_t)(count - 3);
        if (!count) { c += 1; break; }                       // beq end_header_loop
        c += 5;                                              // sta, bcs
        if (!carry) break;
        c += 1;
    }
    return c + 34 + 18;
}

// Runs the current stream until it stops, waits or ends; cut scenes run their delays here, skippable with a key
void Port::HandleByteStream() {
    Cycles(6);
    if (DecrementDelayStream()) { Cycles(4 + 6); return; }        // still in a delay (bne end_stream crosses a page)
    Cycles(2 + 3 + 3);
    if (!VW("_gCurrentStream")) { Cycles(4 + 6); return; }        // beq end_stream crosses a page
    Cycles(2 + 17);
    SetVW("_gDrawAddress", 0xA000);                // by default the draw commands go to the screen
    V("_gCurrentStreamStop") = 0;
    const uint16_t table = A("_ByteStreamCallbacks");
    do {
        const uint8_t command = ByteStreamGetNextByte();
        Cycles(2 + 3);
        if (command >= _COMMAND_COUNT) Panic();    // a corrupted stream
        Cycles(2 + 2 + 4 + PageCross(table, command * 2) + 4 + 4 + PageCross(table + 1, command * 2) + 4);
        RunCommand(command);
        const bool cut = V("_gStreamCutScene") != 0;
        Cycles(3 + (cut ? 2 : 3));
        if (cut) {
            for (;;) {
                if (!DecrementDelayStream()) { Cycles(3); break; }
                Cycles(2);
                WaitIRQ();
                // With a skip point, a key jumps straight there (skips the intro sequence at the market place)
                Cycles(3 + 3);
                if (!VW("_gStreamSkipPoint")) { Cycles(3); continue; }
                Cycles(2);
                if (!ReadKeyNoBounce()) { Cycles(3); continue; }
                Cycles(2 + 26);
                SetVW("_gCurrentStream", VW("_gStreamSkipPoint"));
                SetVW("_gStreamSkipPoint", 0);
                SetVW("_gDelayStream", 0);
                break;                             // falls into check_stream_end
            }
        }
        Cycles(3 + (V("_gCurrentStreamStop") ? 2 : 4));       // beq loop_next_command crosses a page
    } while (!V("_gCurrentStreamStop"));
    Cycles(6);
}

void Port::RunCommand(uint8_t command) {
    Cycles(6);                                      // HandleByteStream's jsr $0000
    switch (command) {
    case COMMAND_END: Cycles(2 - 3); ByteStreamCommandEndWithStopCode(FLAG_END_STREAM); break;
    case COMMAND_RECTANGLE:
    case COMMAND_FILL_RECTANGLE: ByteStreamCommandFetchRectangleData(); Cycles(3 - 6); DrawFilledRectangle(); break;
    case COMMAND_TEXT: ByteStreamCommand_TEXT(); break;
    case COMMAND_WHITE_BUBBLE: ByteStreamCommand_BUBBLE(64); break;     // white on black
    case COMMAND_BLACK_BUBBLE: ByteStreamCommand_BUBBLE(127); break;
    case COMMAND_WAIT: {
        V("_gDelayStream", 0) = ByteStreamGetNextByte();
        Cycles(3 + 3 + (V("_gStreamCutScene") ? 3 : 2 + 2 + 3) + 6);
        if (!V("_gStreamCutScene")) V("_gCurrentStreamStop") = FLAG_WAIT;   // in a cut scene a WAIT does not end the run
        break;
    }
    case COMMAND_BITMAP: ByteStreamCommand_BITMAP(); break;
    case COMMAND_FADE_BUFFER: Cycles(3 - 6); BlitBufferToHiresWindow(); break;
    case COMMAND_JUMP: Cycles(-3); ByteStreamCommand_JUMP(); break;
    case COMMAND_JUMP_IF_TRUE: Cycles(2 + 3); ByteStreamCommand_JUMP_IF(true); break;
    case COMMAND_JUMP_IF_FALSE: Cycles(2); ByteStreamCommand_JUMP_IF(false); break;
    case COMMAND_INFO_MESSAGE: Cycles(-6); ByteStreamCommand_INFO_MESSAGE(); break;
    case COMMAND_DISPLAY_IMAGE:
        ByteStreamCommand_DISPLAY_IMAGE_NOBLIT();
        Cycles(3 - 6);
        BlitBufferToHiresWindow();
        break;
    case COMMAND_DISPLAY_IMAGE_ONLY:
        Cycles(6 - 6);
        ByteStreamCommand_DISPLAY_IMAGE_NO_CLEAR_TEXT();
        Cycles(3 - 6);
        BlitBufferToHiresWindow();
        break;
    case COMMAND_END_AND_REFRESH: Cycles(2 + 3 - 3); ByteStreamCommandEndWithStopCode(FLAG_END_STREAM | FLAG_REFRESH_SCENE); break;
    case COMMAND_ERROR_MESSAGE: Cycles(-6); ByteStreamCommand_ERROR_MESSAGE(); break;
    case COMMAND_SET_ITEM_LOCATION: ByteStreamCommand_SET_ITEM_LOCATION(); break;
    case COMMAND_SET_ITEM_FLAGS:
    case COMMAND_UNSET_ITEM_FLAGS: {
        Cycles(2);
        ByteStreamFetchItemID(0);
        const uint16_t p = VW("_gStreamItemPtr");
        Cycles(5 + SC(*this, 1) + 2 + 5 + PageCross(p, 4) + 6 + 2 + 3);
        if (command == COMMAND_SET_ITEM_FLAGS) M((uint16_t)(p + 4)) |= StreamByte(1);
        else M((uint16_t)(p + 4)) &= StreamByte(1);     // the mask holds the bits to keep
        ByteStreamMoveByA(2);
        break;
    }
    case COMMAND_SET_ITEM_DESCRIPTION: {
        Cycles(2);
        ByteStreamFetchItemID(0);
        Cycles(2 + 6);
        ByteStreamMoveByA(1);
        Cycles(2 + 3 + 6 + 2 + 3 + 6);
        SetMW(VW("_gStreamItemPtr"), VW("_gCurrentStream"));
        FindNullTerminator();
        break;
    }
    case COMMAND_SET_LOCATION_DIRECTION: {
        Cycles(2 + 5 + SC(*this, 0));
        ByteStreamComputeLocationPtr(StreamByte(0));
        const uint8_t direction = StreamByte(1);
        Cycles(2 + 5 + SC(*this, 1) + 3 + 2 + 5 + SC(*this, 2) + 3 + 6);
        M((uint16_t)(VW("_gStreamLocationPtr") + direction)) = StreamByte(2);
        PrintSceneDirections();
        Cycles(2 + 3);
        ByteStreamMoveByA(3);
        break;
    }
    case COMMAND_UNLOCK_ACHIEVEMENT: {
        // _UnlockAchievementAsm: the byte, the bit, ora / cmp (tmp0),y and the store when it changes
        const uint8_t a = StreamByte(0);
        const uint16_t at = (uint16_t)(A("_gAchievements") + (a >> 3));
        const bool changes = (M(at) | (1 << (a & 7))) != M(at);
        Cycles(2 + 5 + SC(*this, 0) + 3 + 6 + 3 + 20 + 3 + 2 + 2 + 4 + PageCross(A("_BitMaskArray"), a & 7) + 2 +
               5 + PageCross(at, 0) + 5 + PageCross(at, 0) + (changes ? 2 + 6 + 2 + 4 : 3) + 6 + 2 + 3);
        UnlockAchievement(a);
        ByteStreamMoveByA(1);
        break;
    }
    case COMMAND_INCREASE_SCORE: {
        // The points are zeroed after use so a second run gives nothing
        Cycles(2 + 2 + 5 + SC(*this, 0) + 4 + 4 + 2 + 6 + 2 + 5 + SC(*this, 1) + 4 + 4 + 2 + 6 + 2 + 3);
        const uint16_t s = VW("_gCurrentStream");
        unsigned lo = (unsigned)M(s) + V("_gScore", 0);
        V("_gScore", 0) = (uint8_t)lo;
        M(s) = 0;
        unsigned hi = (unsigned)M((uint16_t)(s + 1)) + V("_gScore", 1) + (lo > 0xFF ? 1 : 0);
        V("_gScore", 1) = (uint8_t)hi;
        M((uint16_t)(s + 1)) = 0;
        ByteStreamMoveByA(2);
        break;
    }
    case COMMAND_GAME_OVER:
        Cycles(2 + 5 + SC(*this, 0) + 4);
        V("_gGameOverCondition") = StreamByte(0);
        StopClock();                                 // also stop the clock to be fair to the player
        Cycles(2 + 3);
        ByteStreamMoveByA(1);
        break;
    case COMMAND_CLEAR_FULL_TEXT_AREA:
        V("_param0") = ByteStreamGetNextByte();
        Cycles(3 + 3 - 6);
        ClearMessageAndInventoryWindow();
        break;
    case COMMAND_SET_SCENE_IMAGE:
        Cycles(2 + 5 + SC(*this, 0) + 3 + 8 + 6 + 6);
        V("_gSceneImage") = StreamByte(0);
        LoadFileAt(V("_gSceneImage"), A("_ImageBuffer"));
        Cycles(2 + 3);
        ByteStreamMoveByA(1);
        break;
    case COMMAND_DISPLAY_IMAGE_NOBLIT: Cycles(-6); ByteStreamCommand_DISPLAY_IMAGE_NOBLIT(); break;
    case COMMAND_CLEAR_TEXT_AREA:
        V("_param0") = ByteStreamGetNextByte();
        Cycles(3 + 3 - 6);
        ClearMessageWindowAsm();
        break;
    case COMMAND_GOSUB: {
        // One level only: RETURN comes back after the two address bytes
        const uint16_t s = VW("_gCurrentStream");
        Cycles(18 + 2 + 5 + SC(*this, 0) + 2 + 2 + 5 + SC(*this, 1) + 3 + 3 + 6);
        SetVW("_gStreamReturnPtr", (uint16_t)(s + 2));
        SetVW("_gCurrentStream", MW(s));
        break;
    }
    case COMMAND_RETURN: Cycles(12 + 6); SetVW("_gCurrentStream", VW("_gStreamReturnPtr")); break;
    case COMMAND_DO_ONCE: {
        const uint16_t s = VW("_gCurrentStream");
        const uint8_t counter = M(s);
        Cycles(2 + 5 + SC(*this, 0));
        if (!counter) {
            Cycles(2 + 2 + 5 + SC(*this, 1) + 2 + 2 + 5 + SC(*this, 2) + 3 + 3 + 6);
            SetVW("_gCurrentStream", MW((uint16_t)(s + 1)));
            break;
        }
        Cycles(3 + 2 + 2 + 2 + 6 + 2 + 3);
        M(s) = (uint8_t)(counter - 1);               // the counter in the script itself goes down
        ByteStreamMoveByA(3);
        break;
    }
    case COMMAND_SET_CUT_SCENE:
        Cycles(2 + 5 + SC(*this, 0) + 3 + 2 + 3);
        V("_gStreamCutScene") = StreamByte(0);
        ByteStreamMoveByA(1);
        break;
    case COMMAND_PLAY_SOUND:
        Cycles(4);
        if (V("_gSoundEnabled")) {
            Cycles(2 + 2 + 5 + SC(*this, 0) + 3 + 2 + 5 + SC(*this, 1) + 3 + 6 + 3 + 3);   // ..., jsr _PlaySoundAsm: ldx ldy
            SetVW("_param0", MW(VW("_gCurrentStream")));
            PlaySoundAsmXY(VW("_param0"));
        } else {
            Cycles(3);
        }
        Cycles(2 + 3);
        ByteStreamMoveByA(2);
        break;
    case COMMAND_WAIT_RANDOM: {
        V("_gDelayStream", 0) = ByteStreamGetNextByte();
        Cycles(3);
        Rand32();
        const uint8_t mask = ByteStreamGetNextByte();
        V("_gDelayStream", 0) = (uint8_t)((mask & V("_randseedLow", 0)) + V("_gDelayStream", 0));
        Cycles(2 + 4 + 2 + 3 + 3 + 3 + (V("_gStreamCutScene") ? 3 : 2 + 2 + 3) + 6);
        if (!V("_gStreamCutScene")) V("_gCurrentStreamStop") = FLAG_WAIT;
        break;
    }
    case COMMAND_START_CLOCK: Cycles(3 - 6); StartClock(); break;
    case COMMAND_STOP_CLOCK: Cycles(3 - 6); StopClock(); break;
    case COMMAND_END_AND_PARTIAL_REFRESH: Cycles(2 + 3 - 3); ByteStreamCommandEndWithStopCode(FLAG_END_STREAM | FLAG_PARTIAL_REFRESH); break;
    case COMMAND_LOAD_MUSIC: {
        const uint8_t x = ByteStreamGetNextByte();
        Cycles(4);
        if (x != V("_gCurrentMusicFileIndex")) {
            // only loaded when it is not already the one in memory
            Cycles(2 + 4 + 4 + 2 + 4 + 2 + 4 + 6);
            V("_gCurrentMusicFileIndex") = x;
            LoadFileAt(x, A("_ArkosMusic"));
        } else {
            Cycles(3);
        }
        Cycles(4);
        if (V("_gMusicEnabled")) {
            Cycles(2 + 2 + 4 + 2 + 3 + 2 + 3 + 3);           // jmp _StartMusic
            V("_MusicMixerMask") = 1 + 2 + 4 + 8 + 16 + 32;   // all three channels
            SetVW("_param0", A("_ArkosMusic"));
            StartMusic(V("_MusicMixerMask"), A("_ArkosMusic"));
            Cycles(StartMusicCycles(*this, A("_ArkosMusic")));   // its time (Port::StartMusic charges none)
        } else {
            Cycles(3 + 6);
        }
        break;
    }
    case COMMAND_STOP_MUSIC:
        // _ByteStreamCommand_STOP_MUSIC is _EndMusic: the mask, the loop index, the player patched off, jmp _PsgStopSound
        // (the volumes to 0, an update asked, rts); Port::StopMusic charges none of it
        Cycles(2 + 4 + 4 + 2 + 4 + 3 + 2 + 3 + 3 + 3 + 2 + 4 + 6);
        StopMusic();
        break;
    case COMMAND_WAIT_KEYPRESS: Cycles(-6); ByteStreamCommand_WAIT_KEYPRESS(); break;
    case COMMAND_QUICK_MESSAGE: Cycles(-6); ByteStreamCommand_QUICK_MESSAGE(); break;
    case COMMAND_SET_SKIP_POINT: {
        V("_gStreamSkipPoint", 0) = ByteStreamGetNextByte();
        Cycles(3);
        V("_gStreamSkipPoint", 1) = ByteStreamGetNextByte();
        Cycles(3 + 6);
        break;
    }
    case COMMAND_SET_PLAYER_LOCATION: V("_gCurrentLocation") = ByteStreamGetNextByte(); Cycles(3 + 6); break;
    case COMMAND_SET_CURRENT_ITEM: V("_gCurrentItem") = ByteStreamGetNextByte(); Cycles(3 + 6); break;
    case COMMAND_CALL_NATIVE: {
        const uint8_t lo = ByteStreamGetNextByte();
        Cycles(4);
        const uint8_t hi = ByteStreamGetNextByte();
        Cycles(4 + 3 - 6);
        CallNative((uint16_t)(lo | (hi << 8)));
        break;
    }
    case COMMAND_COMBINE_ITEMS: ByteStreamCommand_COMBINE_ITEMS(); break;
    case COMMAND_KEYPRESS_MESSAGE:
        ByteStreamCommand_QUICK_MESSAGE();
        WaitAfterMessage();                          // 75 frames
        Cycles(3 - 6);
        ByteStreamCommand_WAIT_KEYPRESS();
        break;
    case COMMAND_CLEAR_BUBBLES: Cycles(2 + 4 + 6); ClearBubbleCount(); break;
    case COMMAND_SET_STRIDE: V("_gSourceStride") = ByteStreamGetNextByte(); Cycles(4 + 6); break;
    case COMMAND_DISPLAY_IMAGE_NO_CLEAR_TEXT: Cycles(-6); ByteStreamCommand_DISPLAY_IMAGE_NO_CLEAR_TEXT(); break;
    }
}

// Reached by jsr (counted here); _PlayStreamAsm falls into it
void Port::PlayStreamAsm() {
    Cycles(6 + 12 - 6);
    SetVW("_gCurrentStream", VW("_param0"));
    PlayStreamAsm_gCurrentStream();
}

void Port::PlayStreamAsm_gCurrentStream() {
    Cycles(6 + 11);
    V("_gDelayStream", 0) = 0;
    V("_gCurrentStreamStop") = 0;
    V("_gStreamCutScene") = 0;
    for (;;) {
        WaitIRQ();
        HandleByteStream();          // eventually a delay if gDelayStream is set
        Cycles(3 + 2);
        if (V("_gCurrentStreamStop") & FLAG_END_STREAM) { Cycles(3); break; }
        Cycles(2 + 3);
        if (V("_gCurrentStream", 0)) { Cycles(3); continue; }
        Cycles(2 + 3);
        if (V("_gCurrentStream", 1)) { Cycles(3); continue; }
        Cycles(2 + 6);
        return;
    }
    const uint8_t stop = V("_gCurrentStreamStop");
    Cycles(3 + 2);
    if (stop & FLAG_REFRESH_SCENE) { Cycles(2 + 3 - 6); LoadScene(); return; }
    Cycles(3 + 3 + 2);
    if (stop & FLAG_PARTIAL_REFRESH) { Cycles(2 - 6); RefreshSceneInformation(); }
    else Cycles(3 + 6);
}

// Counted as reached by jsr: PlayStreamAsm falls into it (-6), PrintErrorMessageAsm jumps (3 - 6)
void Port::RefreshSceneInformation() {
    Cycles(6 + 2 + 3);
    V("_param0") = 16 + 4;
    ClearMessageWindowAsm();
    Cycles(3 - 6);
    PrintSceneInformation();
}

// _param0 = the id looked for, _param1 = a table of (id, stream) entries ending with MAPPING_DEFAULT
void Port::DispatchStreamAsm() {
    Cycles(6);
    for (;;) {
        Cycles(3 + 3);
        V("_gCurrentItem") = V("_param0");
        bool redirected = false;
        for (;;) {
            const uint16_t t = VW("_param1");
            const uint8_t id = M(t);
            Cycles(2 + 5 + 3);
            if (id == V("_param0")) { Cycles(3 + 2 + 3); PlayMatchedStream(1); return; }
            Cycles(2 + 2);
            if (id == MAPPING_REDIRECT) {
                // retry with another table
                Cycles(3 + 2 + 5 + PageCross(t, 1) + 3 + 2 + 5 + PageCross(t, 2) + 3 + 4 + 3 + 3);
                SetVW("_param1", MW((uint16_t)(t + 1)));
                redirected = true;
                break;
            }
            Cycles(2 + 2);
            if (id == MAPPING_DEFAULT) { Cycles(3 + 2 + 3); PlayMatchedStream(1); return; }
            Cycles(2 + 2 + 3 + 2 + 3 + (((t & 0xFF) + 3) > 0xFF ? 2 + 5 + 3 : 3));
            SetVW("_param1", (uint16_t)(t + 3));
        }
        if (!redirected) return;
    }
}

// Reached by a branch or jmp (no jsr): the stream pointer at (_param1),y, then jmp _PlayStreamAsm
void Port::PlayMatchedStream(uint8_t y) {
    const uint16_t t = VW("_param1");
    Cycles(5 + PageCross(t, y) + 3 + 2 + 5 + PageCross(t, y + 1) + 3 + 3 - 6);
    SetVW("_param0", MW((uint16_t)(t + y)));
    PlayStreamAsm();
}

// COMBINE: (first, second) looked up sorted; with no match, a container plus an item that needs one is a TAKE
void Port::DispatchStream2() {
    uint8_t &p0 = V("_param0"), &p2 = V("_param2");
    V("_gCurrentItem") = p0;
    Cycles(6 + 3 + 3 + 3 + (p0 < p2 ? 3 : 2 + (p0 == p2 ? 3 : 2 + 3 + 3 + 3)) + 2);
    if (p0 > p2) { const uint8_t t = p0; p0 = p2; p2 = t; }
    const uint16_t t = VW("_param1");
    uint8_t y = 0;
    for (;;) {
        const uint8_t first = M((uint16_t)(t + y));
        Cycles(5 + PageCross(t, y) + 2 + 2);
        y++;
        const uint8_t second = M((uint16_t)(t + y));
        Cycles(5 + PageCross(t, y) + 2 + 2);
        y++;
        if (second == MAPPING_DEFAULT) { Cycles(3); break; }
        Cycles(2 + 3);
        if (first == p0) {
            Cycles(2 + 3);
            if (second == p2) { Cycles(3); PlayMatchedStream(y); return; }
            Cycles(2);
        } else {
            Cycles(3);
        }
        Cycles(2 + 2 + 3);
        y += 2;
    }
    // No match: y is on the default stream
    Cycles(3 + 2);
    if (p0 >= e_ITEM__Last_Container + 1) { Cycles(3); PlayMatchedStream(y); return; }
    Cycles(2 + 3 + 3 + 3);
    ByteStreamComputeItemPtr(p2);
    const uint16_t ip = VW("_gStreamItemPtr");
    Cycles(2 + 5 + PageCross(ip, 5) + 3 + 3 + 4);
    if (!M((uint16_t)(ip + 5))) { Cycles(3); PlayMatchedStream(y); return; }
    Cycles(2 + 3 + 3 + 3 + 3 + 2 + 3 + 2 + 3 + 3 - 6);
    V("_gWordBuffer", 1) = p2;     // item
    V("_gWordBuffer", 2) = p0;     // container
    V("_gWordBuffer", 0) = e_WORD_TAKE;
    V("_gWordCount") = 3;
    TakeItem();
}

uint8_t Port::ByteStreamFetchLocationID(uint8_t y) {
    const uint8_t loc = StreamByte(y);
    Cycles(6 + 5 + SC(*this, y) + 2 + (loc == e_LOC_CURRENT ? 2 + 4 : 3) + 2 + 6);
    return loc == e_LOC_CURRENT ? V("_gCurrentLocation") : loc;
}

// Falls into _ByteStreamComputeItemPtr (which counts a jsr of its own: taken back)
void Port::ByteStreamFetchItemID(uint8_t y) {
    uint8_t item = StreamByte(y);
    Cycles(6 + 5 + SC(*this, y) + 2 + (item == e_ITEM_CURRENT ? 2 + 3 : 3) + 2 - 6);
    if (item == e_ITEM_CURRENT) item = V("_gCurrentItem");
    ByteStreamComputeItemPtr(item);
}

// 6502 time: jsr + body + rts. ComputeItemPtr keeps X (stx/ldx tmp1) around IndexX.
void Port::ByteStreamComputeItemPtr(uint8_t item) { Cycles(6 + 3 + 2 + 3 + 6); ByteStreamComputeItemPtrIndexX(item, 0); }

void Port::ByteStreamComputeItemPtrIndexX(uint8_t item, int x) {
    SetVW("_gStreamItemPtr", (uint16_t)(A("_gItems") + item * 6), x);
    Cycles(6 + 92);
}

void Port::ByteStreamComputeDualItemPtr(uint8_t item) {
    ByteStreamComputeItemPtr(item);
    const uint16_t itemPtr = VW("_gStreamItemPtr");
    const uint8_t assoc = M((uint16_t)(itemPtr + 3));
    Cycles(6 + 2 + 5 + PageCross(itemPtr, 3) + 2 + 6);       // jsr, ldy #3, lda (zp),y, cmp #255, rts
    if (assoc != 255) { Cycles(2 + 2); ByteStreamComputeItemPtrIndexX(assoc, 2); }
    else Cycles(3);
}

void Port::ByteStreamComputeLocationPtr(uint8_t loc) {
    SetVW("_gStreamLocationPtr", (uint16_t)(((loc * 8) & 0xFFFF) + A("_gLocations")));
    Cycles(6 + 62);
}

// From END (lda #, falls in: 2 + the 3 taken back by the caller), END_AND_* (lda #, bne: 2 + 3)
void Port::ByteStreamCommandEndWithStopCode(uint8_t code) {
    Cycles(3 + 20);
    V("_gCurrentStreamStop") = code;
    SetVW("_gCurrentStream", 0);
    V("_gDelayStream", 0) = 0;                // only the low byte, as his code does
}

// Counted as reached by a branch (3); its rts ends the command
void Port::ByteStreamCommand_JUMP() {
    Cycles(3 + 2 + 5 + SC(*this, 0) + 2 + 2 + 5 + SC(*this, 1) + 3 + 3 + 6);
    SetVW("_gCurrentStream", MW(VW("_gCurrentStream")));
}

// JUMP_IF_TRUE / JUMP_IF_FALSE <label> <operator> <operands>. The jump's branch is patched to beq / bne: taken = jump
void Port::ByteStreamCommand_JUMP_IF(bool ifTrue) {
    const uint8_t op = StreamByte(2);
    Cycles(4 * 4 + 2 + 4 + 2 + 5 + SC(*this, 2));
    bool check;
    int stay;                                       // the way on when the jump is not taken: lda #n, jmp, MoveByA
    uint8_t length;
    if (op == OPERATOR_CHECK_ITEM_LOCATION) {
        Cycles(2 + 2);
        ByteStreamFetchItemID(3);
        const uint8_t loc = ByteStreamFetchLocationID(4);
        const uint16_t ip = VW("_gStreamItemPtr");
        Cycles(2 + 5 + PageCross(ip, 2));
        check = loc == M((uint16_t)(ip + 2));
        length = 5;
        stay = 3 + 2;                               // jmp _ByteStreamMoveBy5
    } else {
        Cycles(3 + 2);
        if (op == OPERATOR_CHECK_PLAYER_LOCATION) {
            Cycles(3 + 2);
            const uint8_t loc = ByteStreamFetchLocationID(3);
            Cycles(2 + 4);
            check = loc == V("_gCurrentLocation");
            length = 4;
            stay = 2 + 3;
        } else {
            Cycles(2 + 2);
            if (op == OPERATOR_CHECK_ITEM_CONTAINER) {
                Cycles(3 + 2);
                ByteStreamFetchItemID(3);
                const uint16_t ip = VW("_gStreamItemPtr");
                Cycles(5 + SC(*this, 4) + 2 + 5 + PageCross(ip, 3));
                check = StreamByte(4) == M((uint16_t)(ip + 3));
                length = 5;
                stay = 3 + 2;
            } else {
                Cycles(2 + 2);
                if (op == OPERATOR_CHECK_ADDRESS_VALUE) {
                    Cycles(3 + 2 + 5 + SC(*this, 3) + 4 + 2 + 5 + SC(*this, 4) + 4 + 2 + 5 + SC(*this, 5) + 4);
                    check = M((uint16_t)(StreamByte(3) | (StreamByte(4) << 8))) == StreamByte(5);
                    length = 6;
                    stay = 2 + 3;
                } else {   // OPERATOR_CHECK_ITEM_FLAG (and anything else)
                    Cycles(2 + 2);
                    ByteStreamFetchItemID(3);
                    const uint16_t ip = VW("_gStreamItemPtr");
                    Cycles(5 + SC(*this, 4) + 2 + 5 + PageCross(ip, 4));
                    check = (StreamByte(4) & M((uint16_t)(ip + 4))) != 0;
                    length = 5;
                    stay = 2;                       // falls into _ByteStreamMoveBy5
                }
            }
        }
    }
    if (check == ifTrue) ByteStreamCommand_JUMP();
    else { Cycles(2 + stay); ByteStreamMoveByA(length); }
}

void Port::ByteStreamCommand_SET_ITEM_LOCATION() {
    Cycles(2);
    ByteStreamFetchItemID(0);
    uint8_t loc = StreamByte(1);
    Cycles(5 + SC(*this, 1) + 2 + (loc == e_LOC_CURRENT ? 2 + 4 : 3));
    if (loc == e_LOC_CURRENT) loc = V("_gCurrentLocation");
    const uint16_t p = VW("_gStreamItemPtr");
    M((uint16_t)(p + 2)) = loc;
    Cycles(2 + 6 + 3 + 2);
    // An item leaving the inventory leaves its container (or, for a container, takes its content along)
    if (loc != e_LOC_INVENTORY) {
        const uint8_t assoc = M((uint16_t)(p + 3));
        Cycles(2 + 2 + 5 + PageCross(p, 3) + 2);
        if (assoc != 255) {
            Cycles(2 + 3 + 2 + 6 + 4);
            M((uint16_t)(p + 3)) = 255;
            ByteStreamComputeItemPtr(assoc);
            const uint16_t q = VW("_gStreamItemPtr");
            M((uint16_t)(q + 3)) = 255;
            const bool container = (M((uint16_t)(q + 4)) & ITEM_FLAG_IS_CONTAINER) != 0;
            Cycles(2 + 6 + 2 + 5 + PageCross(q, 4) + 2 + (container ? 3 : 2 + 2 + 3 + 6));
            if (!container) M((uint16_t)(q + 2)) = loc;
        } else {
            Cycles(3);
        }
    } else {
        Cycles(3);
    }
    Cycles(2 + 3);
    ByteStreamMoveByA(2);
}

void Port::ByteStreamCommand_COMBINE_ITEMS() {
    uint8_t destinationLocation = V("_gCurrentLocation"), destinationContainer = 255;
    Cycles(3 + 3 + 2 + 3);
    for (uint8_t y = 0; y < 3; y++) {
        // each source item goes, remembering where it was and in what (_CombineProcessSourceItem, by jsr)
        const uint8_t source = StreamByte(y);
        Cycles(2 + 6 + 5 + SC(*this, y) + 2);
        if (source == 255) { Cycles(3 + 6); continue; }
        Cycles(2);
        ByteStreamComputeDualItemPtr(source);
        const uint16_t p = VW("_gStreamItemPtr");
        const uint8_t loc = M((uint16_t)(p + 2));
        Cycles(2 + 5 + PageCross(p, 2) + 3 + (loc != V("_gCurrentLocation") ? 2 + 3 : 3));
        if (loc != V("_gCurrentLocation")) destinationLocation = loc;
        M((uint16_t)(p + 2)) = e_LOC_GONE_FOREVER;
        const uint8_t assoc = M((uint16_t)(p + 3));
        Cycles(2 + 6 + 2 + 5 + PageCross(p, 3) + 2);
        if (assoc != 255) {
            Cycles(2 + 3 + 2 + 6 + 6);
            destinationContainer = assoc;
            M((uint16_t)(VW("_gStreamAssociatedItemPtr") + 3)) = 255;
        } else {
            Cycles(3 + 6);
        }
    }
    const uint8_t destinationID = StreamByte(3);
    Cycles(2 + 5 + SC(*this, 3) + 3 + 3 + 2);
    bool inContainer = false;
    if (destinationContainer != 255) {
        Cycles(2);
        ByteStreamComputeItemPtr(destinationContainer);
        const uint16_t c = VW("_gStreamItemPtr");
        const bool gone = M((uint16_t)(c + 2)) == e_LOC_GONE_FOREVER;
        Cycles(2 + 5 + PageCross(c, 2) + 2 + (gone ? 3 : 2));
        if (!gone) {
            Cycles(3);
            ByteStreamComputeItemPtr(destinationID);
            const uint16_t p = VW("_gStreamItemPtr");
            const bool needs = M((uint16_t)(p + 5)) != 0;
            Cycles(2 + 5 + PageCross(p, 5) + (needs ? 2 : 3));
            if (needs) {
                // the result goes into the container
                Cycles(2 + 3 + 6 + 2 + 3 + 6);
                M((uint16_t)(p + 2)) = destinationLocation;
                M((uint16_t)(p + 3)) = destinationContainer;
                ByteStreamComputeItemPtr(destinationContainer);
                inContainer = destinationID != 0;
                Cycles(3 + (inContainer ? 3 : 2));
                if (inContainer) M((uint16_t)(VW("_gStreamItemPtr") + 3)) = destinationID;
            }
        }
    } else {
        Cycles(3);
    }
    if (!inContainer) {
        Cycles(3);
        ByteStreamComputeItemPtr(destinationID);
        const uint16_t p = VW("_gStreamItemPtr");
        Cycles(2 + 3 + 6 + 2);
        M((uint16_t)(p + 2)) = destinationLocation;
        M((uint16_t)(p + 3)) = 255;
    }
    Cycles(2 + 6 + 2 + 3);
    ByteStreamMoveByA(4);
}

// Reached by falling in from SET_ITEM_DESCRIPTION; its jmp _ByteStreamMoveByA ends the command
void Port::FindNullTerminator() {
    const uint16_t s = VW("_gCurrentStream");
    uint8_t y = 0;
    Cycles(2);
    for (;;) {
        const uint8_t c = M((uint16_t)(s + y));
        Cycles(5 + PageCross(s, y) + (c ? 2 : 3));
        if (!c) break;
        y++;
        Cycles(2 + (y ? 3 : 2));
        if (!y) break;
    }
    y++;
    Cycles(2 + 2 + 3);
    ByteStreamMoveByA(y);
}

// By jsr from RECTANGLE / FILL_RECTANGLE (which add their jmp _DrawFilledRectangle)
void Port::ByteStreamCommandFetchRectangleData() {
    // x, y, width, height, pattern
    static const char *fields[5] = {"_gDrawPosX", "_gDrawPosY", "_gDrawWidth", "_gDrawHeight", "_gDrawPattern"};
    Cycles(6 + 2);
    for (uint8_t y = 0; y < 5; y++) {
        V(fields[y]) = StreamByte(y);
        Cycles(5 + SC(*this, y) + 5 + 2 + 2 + (y < 4 ? 3 : 2));
    }
    Cycles(3 + 2);                    // jmp _ByteStreamMoveBy5: lda #5
    ByteStreamMoveByA(5);
}

void Port::ByteStreamCommand_TEXT() {
    Cycles(2 + 5 + SC(*this, 0) + 4 + 2 + 5 + SC(*this, 1) + 4 + 2 + 5 + SC(*this, 2) + 4 + 2 + 3 + 2 + 4 + 3 + 2 + 4);
    V("_gDrawPosX") = StreamByte(0);
    V("_gDrawPosY") = StreamByte(1);
    V("_gDrawPattern") = StreamByte(2);
    SetVW("_gDrawExtraData", (uint16_t)(VW("_gCurrentStream") + 3));
    PrintFancyFont();                 // moves the extra data pointer past the string
    Cycles(4 + 3 + 4 + 3 + 6);
    SetVW("_gCurrentStream", VW("_gDrawExtraData"));
}

// ==== messages ==========================================================================================================

// _PrintStatusMessageAddr's body (its way in is the caller's), then jmp _Adjust_gStreamNextPtr (body + rts)
void Port::PrintStatusMessageAt(uint16_t tmp0, uint16_t tmp1) {
    // _PrintStatusMessageAddr: colour, the rest of the line cleared, then the message (on both lines for double height)
    Cycles(19 + 38 * 19 - 1 + 38);
    uint8_t y = 1;
    M((uint16_t)(tmp0 + y)) = V("_param1");
    M((uint16_t)(tmp1 + y)) = V("_param1");
    do {
        y++;
        M((uint16_t)(tmp0 + y)) = 32;
        M((uint16_t)(tmp1 + y)) = 32;
    } while (y != 39);
    tmp0 += 2;
    tmp1 += 2;
    const uint16_t message = VW("_param0");
    y = 0;
    for (;;) {
        const uint8_t c = M((uint16_t)(message + y));
        Cycles(5 + PageCross(message, y) + (c ? 2 + 6 + 6 + 2 + 3 : 3));
        if (!c) break;
        M((uint16_t)(tmp0 + y)) = c;
        M((uint16_t)(tmp1 + y)) = c;
        y++;
    }
    // The pointer after the string
    Cycles(3 + 24);
    SetVW("_gStreamNextPtr", (uint16_t)(message + y + 1));
}

void Port::PrintStatusMessageAsm() {
    Cycles(6 + 18);
    const uint16_t at = VW("_gStatusMessageLocation");
    PrintStatusMessageAt(at, at);
}

void Port::PrintStatusMessageNextLineAsm() {
    Cycles(6 + 27);
    const uint16_t at = (uint16_t)(VW("_gStatusMessageLocation") + 40);
    PrintStatusMessageAt(at, at);
}

void Port::PrintErrorMessageShortAsm() {
    Cycles(6 + 2 + 3 + 3 + 2 + 3);
    V("_param1") = 1;               // red
    PrintStatusMessageNextLineAsm();
    PlayErrorSound();
    Cycles(4 + 3 - 6);              // pla, jmp _WaitAfterMessageCommon
    WaitAfterMessageCommon(50);     // a short pause after the message
}

void Port::PrintErrorMessageAsm() {
    Cycles(6);
    PlayErrorSound();
    Cycles(12 + 6 - 6);
    SetVW("_gCurrentStream", VW("_param0"));
    ByteStreamCommand_ERROR_MESSAGE();
    Cycles(2 + 3 + 3 + 3 - 6);
    SetVW("_gCurrentStream", 0);
    RefreshSceneInformation();
}

// _WaitAfterMessageCommon: param0 = the frames, jmp _WaitFramesAsm. Counted as reached by jsr; the entries before it:
// LongWait / ShortWait / WaitAfterMessage: lda #, (bne): their jsr and 2 + 3 or 2
void Port::WaitAfterMessageCommon(uint8_t frames) { Cycles(6 + 3 + 2 + 3 + 3 - 6); WaitFrames(frames); }
void Port::LongWaitAfterMessage() { Cycles(2 + 3 - 0); WaitAfterMessageCommon(150); }
void Port::ShortWait() { Cycles(2 + 3); WaitAfterMessageCommon(12); }
void Port::WaitAfterMessage() { Cycles(2); WaitAfterMessageCommon(75); }

// Counted as reached by jsr; INFO_MESSAGE ends with jmp _LongWaitAfterMessage
void Port::ByteStreamCommand_INFO_MESSAGE() {
    Cycles(6);
    ByteStreamCommand_QUICK_MESSAGE();
    Cycles(3 - 6);
    LongWaitAfterMessage();
}

void Port::ByteStreamCommand_QUICK_MESSAGE() {
    Cycles(6 + 37 + 6);
    SetVW("_param0", VW("_gCurrentStream"));
    V("_param1") = 10;                                  // double height
    PrintStatusMessageAt(0xBB80 + 40 * 20, 0xBB80 + 40 * 21);
    Cycles(12 + 6);
    SetVW("_gCurrentStream", VW("_gStreamNextPtr"));    // past the string
}

void Port::ByteStreamCommand_ERROR_MESSAGE() {
    Cycles(6 + 2 + 3);
    V("_param0") = 16 + 5;          // the window goes purple
    ClearMessageWindowAsm();
    Cycles(3 - 6);
    ByteStreamCommand_INFO_MESSAGE();
}

// _ClearMessageAndInventoryWindow (jsr, ldx, jmp), _ClearMessageWindowAsmX (jsr, stx, ldx), _ClearMessageWindowAsm (jsr, ldx)
void Port::ClearMessageAndInventoryWindow() { Cycles(6 + 2 + 3); ClearWindowLines(1 + 23 + 4 - 18 - 1); }
void Port::ClearMessageWindowAsmX(uint8_t paper) { Cycles(3); V("_param0") = paper; ClearMessageWindowAsm(); }
void Port::ClearMessageWindowAsm() { Cycles(6 + 2); ClearWindowLines(1 + 23 - 18 - 1); }

// The framed window from line 17: a "/~~~\" top, <lines> cleared lines with the paper colour, a "<===#" bottom.
// 6502 time: the top (37 + 36 x 13 - 1 + 8 + Add40ToTmp0), each line (2 + 2 + 39 x 11 - 1 + 3 + 6 + Add40ToTmp0 +
// dex, bne), the bottom (27 + 36 x 13 - 1 + 14); _Add40ToTmp0 = jsr + 18 + rts
void Port::ClearWindowLines(int lines) {
    Cycles(37 + 36 * 13 - 1 + 8 + 30 + lines * (2 + 2 + 39 * 11 - 1 + 3 + 6 + 30 + 2 + 3) - 1 + 27 + 36 * 13 - 1 + 14);
    const uint8_t paper = V("_param0");
    uint16_t tmp0 = 0xBB80 + 40 * 17;
    uint8_t y = 0;
    M(tmp0) = paper & 7;
    M((uint16_t)(tmp0 + 1)) = '/';
    for (y = 2; y != 38; y++) M((uint16_t)(tmp0 + y)) = 127;
    M((uint16_t)(tmp0 + y)) = '\\';
    tmp0 += 40;
    for (int x = lines; x; x--) {
        for (y = 39; y; y--) M((uint16_t)(tmp0 + y)) = 32;
        M(tmp0) = paper;
        tmp0 += 40;
    }
    M(tmp0) = paper & 7;
    M((uint16_t)(tmp0 + 1)) = '<';
    for (y = 2; y != 38; y++) M((uint16_t)(tmp0 + y)) = '=';
    M((uint16_t)(tmp0 + y)) = '#';
}

// Counted as reached by jsr; ends with jmp _DrawHorizontalLine, whose rts is this routine's
void Port::DrawRectangleOutlineAsm() {
    const uint8_t x0 = V("_param0", 0), y0 = V("_param0", 1), w = V("_param1", 0), h = V("_param1", 1);
    V("_gDrawPattern") = V("_param2");
    // left side
    V("_gDrawPosX") = x0;
    V("_gDrawPosY") = (uint8_t)(y0 + 1);
    V("_gDrawHeight") = (uint8_t)(h - 2);
    Cycles(6 + 34);                                                   // jsr, the pattern, X, Y + 1, the height - 2
    DrawVerticalLine();
    // right side
    V("_gDrawPosX") = (uint8_t)(x0 + w - 1);
    Cycles(16);                                                       // clc lda adc sec sbc sta
    DrawVerticalLine();
    // top side
    V("_gDrawPosX") = (uint8_t)(x0 + 1);
    V("_gDrawPosY")--;
    V("_gDrawWidth") = (uint8_t)(w - 2);
    Cycles(26);                                                       // ldx inx stx, dec, ldx dex dex stx
    DrawHorizontalLine();
    // bottom side
    V("_gDrawPosY") = (uint8_t)(y0 + h - 1);
    Cycles(16 + 3 - 6);                                               // clc lda adc sec sbc sta, jmp (not a jsr)
    DrawHorizontalLine();
}

// ==== images ============================================================================================================

// Counted as reached by jsr (DISPLAY_IMAGE); falls into NO_CLEAR_TEXT
void Port::ByteStreamCommand_DISPLAY_IMAGE_NOBLIT() {
    Cycles(6 + 2 + 3);
    V("_param0") = 16 + 4;
    ClearMessageWindowAsm();
    Cycles(-6);
    ByteStreamCommand_DISPLAY_IMAGE_NO_CLEAR_TEXT();
}

// Counted as reached by jsr; ends with jmp _LoadFileFromDirectory (whose rts ends it: the load's time)
void Port::ByteStreamCommand_DISPLAY_IMAGE_NO_CLEAR_TEXT() {
    // The HIRES window gets a non-scene image: the bubbles on it are gone
    Cycles(6 + 6 + 2 + 4 + 6);
    ClearBubbleCount();
    const uint8_t image = ByteStreamGetNextByte();
    Cycles(4 + 2 + 4 + 2 + 4 + 3);
    LoadFileAt(image, A("_ImageBuffer"));
}

void Port::ByteStreamCommand_BITMAP() {
    const uint8_t sheet = ByteStreamGetNextByte();
    Cycles(4);
    if (sheet != V("_gCurrentSpriteSheetIndex")) {
        // only loaded when it is not already the one in memory
        Cycles(2 + 4 + 4 + 2 + 4 + 2 + 4 + 6);
        V("_gCurrentSpriteSheetIndex") = sheet;
        LoadFileAt(sheet, A("_SecondImageBuffer"));
    } else {
        Cycles(3);
    }
    V("_gDrawWidth") = ByteStreamGetNextByte();
    V("_gDrawHeight") = ByteStreamGetNextByte();
    V("_gDrawSourceAddress", 0) = ByteStreamGetNextByte();
    V("_gDrawSourceAddress", 1) = ByteStreamGetNextByte();
    V("_gDrawAddress", 0) = ByteStreamGetNextByte();
    V("_gDrawAddress", 1) = ByteStreamGetNextByte();
    Cycles(6 * 4);
    BlitSprite();
    Cycles(2 + 4 + 6);
    V("_gSourceStride") = 40;     // SET_STRIDE is one shot
}

void Port::InitializeGraphicMode() {
    ClearTextWindow();
    M(0xBB80 + 40 * 0) = ATTRIBUTE_HIRES;     // black until it needs to turn white (|128)
    M(0xA000 + 40 * 128) = ATTRIBUTE_TEXT;    // switch to TEXT
    M(0xBB80 + 40 * 16) = 7;                  // the line with the arrows and the clock
    M(0xBB80 + 40 * 17) = 6;
    V("_param0") = 16 + 4;                    // blue background for the log
    ClearMessageWindowAsm();
    for (int line = 24; line <= 27; line++) M((uint16_t)(0xBB80 + 40 * line)) = 16;   // black for the inventory
    Memcpy(A("_g7DigitDisplayChars"), A("_gSevenDigitDisplay"), 8 * 11);   // the ALT charset digits
}

// ==== speech bubbles ====================================================================================================

// Counted from his jsr (RunCommand's) on; ends with jmp _BlitBubbles. bytestream.s sits at the same address in every
// build, and none of these loops' branches leaves its page: a taken branch costs 3 here.
void Port::ByteStreamCommand_BUBBLE(uint8_t pattern) {
    V("_gDrawPattern") = pattern;
    // Drawn into the image buffer, then the bubble boxes go to the screen at the end (no flicker, and a scene refresh
    // that re-blits the buffer keeps them)
    SetVW("_gDrawAddress", A("_ImageBuffer"));
    Cycles((pattern == 64 ? 2 + 3 : 2) + 16);           // ldx #pattern (white: bne draw_bubble), stx, the draw address
    const uint8_t count = ByteStreamGetNextByte();
    V("_BubbleScene") = V("_gCurrentLocation");        // the bubbles belong to this scene
    const uint16_t coordinates = VW("_gCurrentStream");
    uint8_t &curChar = V("reg2"), &prevChar = V("reg1");
    Cycles(29);                                         // stx _count, the scene, the stream pointer kept, ldx stx

    // The outlines
    for (uint8_t tmpCount = count; tmpCount; tmpCount--) {
        uint8_t x = (uint8_t)(ByteStreamGetNextByte() - 1);
        V("_param0", 0) = x;
        V("_BubblesX", tmpCount - 1) = M((uint16_t)(A("_gTableDivBy6") + x));   // pixel X-1 as a byte column
        Cycles(17 + PageCross(A("_gTableDivBy6"), x));                         // dex stx, lda _gTableDivBy6,x, ldy sta
        x = (uint8_t)(ByteStreamGetNextByte() - 1);
        V("_param0", 1) = x;
        V("_BubblesY", tmpCount - 1) = x;
        Cycles(15);                                     // dex stx ldy txa sta
        ByteStreamGetNextByte();                          // offset Y
        V("_param1", 0) = 2 + 2;                          // initial width
        V("_param1", 1) = 15 + 2;                         // initial height
        V("_param2") = V("_gDrawPattern");
        curChar = 0;
        Cycles(23);                                     // the width, the height, the pattern, cur_char
        uint8_t &w = V("_param1", 0);
        for (;;) {
            prevChar = curChar;
            Cycles(8);                                  // ldx stx (prev_char)
            const uint8_t c = ByteStreamGetNextByte();
            curChar = c;
            if (!c) { Cycles(4 + 3); break; }           // stx, beq end_compute_size
            Cycles(4 + 2);                              // stx, beq
            if (!(c & 0x80)) {
                // a character: its width + 1, less the kerning with the previous one
                w = (uint8_t)(w + M((uint16_t)(A("_gFont12x14Width") - 32 + c)) + 1);
                Cycles(2 + 12 + PageCross((uint16_t)(A("_gFont12x14Width") - 32), c));   // bmi, sec lda adc sta
                GetKerningValue();
                w = (uint8_t)(w - V("reg3"));
                Cycles(12 + (w ? 3 : 2));               // sec lda sbc sta, bne loop_compute_size
                if (w) continue;
            } else {
                Cycles(3);                              // bmi offset
            }
            // a signed offset (AV, To...)
            w = (uint8_t)(w + c);
            Cycles(10 + (w ? 3 : 2));                   // clc txa adc sta, bne loop_compute_size
            if (w) continue;
            break;
        }
        V("_BubblesWidth", tmpCount - 1) = w;
        // The byte width the outline spans, for the final blit
        const uint8_t right = (uint8_t)(V("_param0", 0) + w - 1);
        V("_BubblesByteWidth", tmpCount - 1) =
            (uint8_t)(M((uint16_t)(A("_gTableDivBy6") + right)) - V("_BubblesX", tmpCount - 1) + 1);
        // the width kept, the right pixel, lda _gTableDivBy6,x, sbc _BubblesX-1,y, the byte width kept
        Cycles(45 + PageCross(A("_gTableDivBy6"), right) + PageCross((uint16_t)(A("_BubblesX") - 1), tmpCount));
        DrawRectangleOutlineAsm();
        Cycles(5 + (tmpCount != 1 ? 3 : 2));            // dec tmpCount, bne loop_bubble
    }
    Cycles(28);                                         // the pattern inverted, the stream pointer back, ldx stx

    // The rectangles filled with the opposite colour
    V("_gDrawPattern") ^= 63;
    SetVW("_gCurrentStream", coordinates);
    for (uint8_t tmpCount = count; tmpCount; tmpCount--) {
        V("_gDrawPosX") = ByteStreamGetNextByte();
        Cycles(4);                                      // stx
        V("_gDrawPosY") = ByteStreamGetNextByte();
        Cycles(4);                                      // stx
        ByteStreamGetNextByte();
        V("_gDrawHeight") = 15;
        Cycles(6);                                      // lda sta
        while (ByteStreamGetNextByte()) Cycles(3);      // bne loop_compute_size
        V("_gDrawWidth") = (uint8_t)(V("_BubblesWidth", tmpCount - 1) - 2);
        // bne, ldx sec, lda _BubblesWidth-1,x, sbc sta
        Cycles(2 + 15 + PageCross((uint16_t)(A("_BubblesWidth") - 1), tmpCount));
        DrawFilledRectangle();
        Cycles(5 + (tmpCount != 1 ? 3 : 2));            // dec tmpCount, bne loop_bubble
    }
    Cycles(28);                                         // the pattern inverted back, the stream pointer back, ldx stx

    // The text in the original colour
    V("_gDrawPattern") ^= 63;
    SetVW("_gCurrentStream", coordinates);
    for (uint8_t tmpCount = count; tmpCount; tmpCount--) {
        V("_gDrawPosX") = (uint8_t)(ByteStreamGetNextByte() + 1);
        Cycles(6);                                      // inx stx
        V("_gDrawPosY") = ByteStreamGetNextByte();
        Cycles(4);                                      // stx
        V("_gDrawPosY") = (uint8_t)(V("_gDrawPosY") + ByteStreamGetNextByte());
        V("_gDrawHeight") = 15;
        SetVW("_gDrawExtraData", VW("_gCurrentStream"));
        Cycles(32);                                     // clc txa adc sta, lda sta, the stream pointer to the font
        PrintFancyFont();
        SetVW("_gCurrentStream", VW("_gDrawExtraData"));
        Cycles(14 + 5 + (tmpCount != 1 ? 3 : 2));       // the stream pointer back, dec tmpCount, bne loop_bubble
    }

    // Append this call's bubbles to the persistent list, then blit all of them from the buffer to the screen
    uint8_t y = V("_BubbleCount");
    Cycles(7);                                          // ldx ldy
    for (uint8_t x = count; x; x--, y++) {
        V("_BubbleListX", y) = V("_BubblesX", x - 1);
        V("_BubbleListY", y) = V("_BubblesY", x - 1);
        V("_BubbleListWidth", y) = V("_BubblesByteWidth", x - 1);
        // the three lda (by X, from list - 1) sta, iny dex, bne copy_loop
        Cycles(31 + (x != 1 ? 3 : 2) + PageCross((uint16_t)(A("_BubblesX") - 1), x) +
               PageCross((uint16_t)(A("_BubblesY") - 1), x) + PageCross((uint16_t)(A("_BubblesByteWidth") - 1), x));
    }
    V("_BubbleCount") = y;
    Cycles(4 + 20 + 10);                                // sty, the two addresses, lda sta tmp4, jmp _BlitBubbles
    BlitBubbles(A("_ImageBuffer"), 0xA000, V("_BubbleCount"));
}

void Port::ClearBubbleCount() { V("_BubbleCount") = 0; }

// The bubbles still on the screen go back into the freshly loaded image buffer (same scene only)
// Counted as reached by jsr
void Port::RestoreBubblesFromHires() {
    Cycles(6 + 4 + 4);                                                // jsr, lda cmp
    if (V("_gCurrentLocation") != V("_BubbleScene")) { Cycles(2 + 12); ClearBubbleCount(); return; }   // beq, falls in
    const uint8_t count = V("_BubbleCount");
    Cycles(3 + 4);                                                    // beq scene_match, lda _BubbleCount
    if (!count) { Cycles(3 + 6); return; }                            // beq end: rts
    Cycles(2 + 3 + 18 + 20);                                          // beq, sta tmp4, jsr _ClearBubbleCount, the pointers
    ClearBubbleCount();     // the script re-runs and draws them again
    BlitBubbles(0xA000, A("_ImageBuffer"), count);
}

// From the label on (no jsr): _RestoreBubblesFromHires falls into it
void Port::BlitBubbles(uint16_t source, uint16_t target, uint8_t bubbleCount) {
    V("_gDrawHeight") = 17;          // outline + fill = 15 + 2
    V("_gSourceStride") = 40;
    Cycles(12);
    for (; bubbleCount; bubbleCount--) {
        const uint8_t line = V("_BubbleListY", bubbleCount - 1);
        const uint16_t offset = (uint16_t)(M((uint16_t)(A("_gTableMulBy40Low") + line)) +
                                           (M((uint16_t)(A("_gTableMulBy40High") + line)) << 8) +
                                           V("_BubbleListX", bubbleCount - 1));
        SetVW("_gDrawSourceAddress", (uint16_t)(offset + source));
        SetVW("_gDrawAddress", (uint16_t)(offset + target));
        V("_gDrawWidth") = V("_BubbleListWidth", bubbleCount - 1);
        // ldx tmp4, the lists (by X = the count, from list - 1), the line's offset, the two addresses, the width
        Cycles(81 + PageCross((uint16_t)(A("_BubbleListY") - 1), bubbleCount) +
               PageCross(A("_gTableMulBy40Low"), line) + PageCross(A("_gTableMulBy40High"), line) +
               PageCross((uint16_t)(A("_BubbleListX") - 1), bubbleCount) +
               PageCross((uint16_t)(A("_BubbleListWidth") - 1), bubbleCount));
        BlitRectangle();
        Cycles(5 + (bubbleCount != 1 ? 4 : 2));                       // dec tmp4, bne loop (crosses a page)
    }
    Cycles(6);
}

// ==== OSDK rand32: seed = seed * 214013 + 2531011 ======================================================================

// 6502 time (lib/mult32.s): jsr, the old seed and 214013 into tmp0 / tmp2 (48), jsr mul32u, + 2531011 (38), rts; mul32u:
// 16, 32 x (shift 20 + bcc 3 + rotate 40 + dex 2 + bne 3) - 1, + 34 more for every 1 bit of the multiplier, rts
void Port::Rand32() {
    const uint16_t a = A("_randseedLow");
    uint32_t seed = (uint32_t)M(a) | ((uint32_t)M((uint16_t)(a + 1)) << 8) | ((uint32_t)M((uint16_t)(a + 2)) << 16) |
                    ((uint32_t)M((uint16_t)(a + 3)) << 24);
    int ones = 0;
    for (uint32_t s = seed; s; s >>= 1) ones += s & 1;
    Cycles(6 + 48 + 6 + 16 + 32 * 68 - 1 + 34 * ones + 6 + 38 + 6);
    seed = seed * 214013u + 2531011u;
    for (int i = 0; i < 4; i++) M((uint16_t)(a + i)) = (uint8_t)(seed >> (8 * i));
}

}

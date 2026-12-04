// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
//
// The game's code, ported routine by routine from his sources (code/*.s, code/*.c) to C++. Every routine keeps his
// name and the variables stay in the machine's memory at his own addresses (found through his build's symbol maps), so
// his scripts, texts and tables run byte for byte and the port can be checked against the original at any point.
//
//   ENCKERNEL.CPP   kernel_main.s, keyboard.s, display_basic.s, time.s, input_utils.s (the resident part)
//   ENCGAME.CPP     game_main.c, game_utils.s
//   ENCSTREAM.CPP   bytestream.s (the script interpreter)
//   ENCDISPLAY.CPP  display.s
//   ENCRUN.CPP      the module chain and the interrupt
//   ENCAUDIO.CPP    audio.s, akyplayer.s and the AY-3-8912 itself
//   ENCSPLASH.CPP   splash_main.c, splash_utils.s           (registers itself)
//   ENCINTRO.CPP    intro_main.c, intro_utils.s, distorter.s (registers itself)
//   ENCOUTRO.CPP    outro_main.c, outro_utils.s, score.s     (registers itself)
//   ENCKING.CPP     _PlayMonkeyKing (game_utils.s) and monkey_king_main.s
#pragma once
#include "ENCMACHINE.H"
#include "game_enums.h"
#include <initializer_list>
#include <set>

namespace Encounter {

// His InitializeFileAt never returns: the next module replaces the current one. Natively that unwinds to the module
// dispatcher, which loads and starts the next one.
struct ModuleSwitch { int fileIndex; };

// The modules other than the game (ENCSPLASH.CPP, ENCINTRO.CPP, ENCOUTRO.CPP) register themselves from their own
// file: the loader define of their program, the program, its symbol map, the module id and the entry (his main()).
class Port;
struct ModuleEntry { const char *define, *program, *symbols; int id; void (*main)(Port &); };
std::vector<ModuleEntry> &ModuleRegistry();
struct RegisterModule { explicit RegisterModule(const ModuleEntry &e) { ModuleRegistry().push_back(e); } };
// Each module's file's anchor: Port::Run calls them, so a static library's link keeps the files and their RegisterModule
void LinkSplashModule();
void LinkIntroModule();
void LinkOutroModule();

// Module numbers as his loader stores them in _osdk_dbg_module
enum Module { MODULE_SPLASH = 0, MODULE_INTRO = 1, MODULE_GAME = 2, MODULE_OUTRO = 3, MODULE_KING = 4 };

// Text commands (scripting.h)
enum { TEXT_END = 255, TEXT_CRLF = 254 };

// Stream flags (scripting.h)
enum { FLAG_IS_RUNNING = 0, FLAG_END_STREAM = 1, FLAG_WAIT = 2, FLAG_REFRESH_SCENE = 4, FLAG_PARTIAL_REFRESH = 8 };
enum { FLAG_MAPPING_DEFAULT = 0, FLAG_MAPPING_STREAM = 4, FLAG_MAPPING_STREAM_CALLBACK = 8 };
enum { MAPPING_DEFAULT = 255, MAPPING_REDIRECT = 254 };

// params.h
enum { ATTRIBUTE_TEXT = 26, ATTRIBUTE_HIRES = 31 };   // 50 Hz
enum { MATRIX_KEY_UP = 8, MATRIX_KEY_LEFT = 32, MATRIX_KEY_DOWN = 64, MATRIX_KEY_RIGHT = 128, MATRIX_KEY_SPACE = 1 };
enum { KEYBOARD_QWERTY = 0, KEYBOARD_AZERTY = 1, KEYBOARD_QWERTZ = 2 };
enum { MAX_WORDS = 3 };
enum { KEYBOARD_BUFFER_SIZE = 5 };

// 6502 time: an indexed read (abs,x / abs,y / (zp),y) takes one more cycle when base + index crosses a page
inline int PageCross(uint16_t base, int index) { return ((base & 0xFF) + index) > 0xFF ? 1 : 0; }
// A taken branch: 3 cycles, 4 when its target is in another page than the branch's own opcode (as Oricutron counts it)
inline int BranchTaken(uint16_t opcodeAddr, uint16_t targetAddr) { return ((opcodeAddr ^ targetAddr) & 0xFF00) ? 4 : 3; }

class Port {
public:
    explicit Port(Machine &machine) : m(machine) {}
    Machine &m;

    // ---- the run --------------------------------------------------------------------------------------------
    // The game thread's entry: the kernel's boot (KernelEntry), then module after module as they chain.
    void Run();
    const char *firstModule = "LOADER_SPLASH_PROGRAM";   // the module the boot starts (a test can start at another)
    int  module = -1;               // the running module (Module)
    void StartModule(int fileIndex);
    void InitializeFileAt(int fileIndex);   // [[noreturn]] -- throws ModuleSwitch

    // ---- memory -----------------------------------------------------------------------------------------------
    uint16_t A(const char *label);                       // address of one of his labels; missing ones are logged once
    uint8_t &V(const char *label, int off = 0) { return m.mem[(uint16_t)(A(label) + off)]; }
    uint16_t VW(const char *label, int off = 0) { return m.W((uint16_t)(A(label) + off)); }
    void SetVW(const char *label, uint16_t v, int off = 0) { m.SetW((uint16_t)(A(label) + off), v); }
    uint8_t &M(uint16_t a) { return m.mem[a]; }
    uint16_t MW(uint16_t a) { return m.W(a); }
    void SetMW(uint16_t a, uint16_t v) { m.SetW(a, v); }
    void Memset(uint16_t a, uint8_t v, uint16_t n) { for (uint16_t i = 0; i < n; i++) m.mem[(uint16_t)(a + i)] = v; }
    void Memcpy(uint16_t d, uint16_t s, uint16_t n) { for (uint16_t i = 0; i < n; i++) m.mem[(uint16_t)(d + i)] = m.mem[(uint16_t)(s + i)]; }
    int  Def(const char *name);                          // a LOADER_xxx define of his floppy description
    std::set<std::string> missing;                       // labels asked for but not in the maps
    std::unordered_map<const char *, uint16_t> labelCache;   // by the literal's pointer; cleared when modules change
    void LoadModuleSymbols(const char *file);
    void Irq();                                          // the host frame's interrupt duties (200 Hz x4 + 50 Hz)
    std::function<void()> onInputCheckKey;               // test hook: the game is waiting for a key
    std::function<void(const char *)> onTrace;           // test hook: "Return" accepted, "WaitKey" entered, "WaitKeyDone"
    std::function<int(int)> loadFrames;                  // frames a file load takes (the drive's time); none = instant
    int loadExitCycles = -1;                             // test: set by loadFrames, the game time into the frame at the load's end
    std::function<void(int)> onWaitIRQ;                  // test hook: WaitIRQ entered, with the 6502 time since the last one
    int chunkCycles = 0;                                 // test: the 6502 time since the last WaitIRQ

    // ---- loader (natively: files straight into memory) --------------------------------------------------------
    void LoadFileAt(int fileIndex, uint16_t addr);

    // ---- kernel_main.s ---------------------------------------------------------------------------------------
    void System_InstallIRQ_SimpleVbl();
    void System_RestoreIRQ_SimpleVbl();
    void WaitIRQ();
    void WaitFrames(uint16_t frames);                    // _WaitFramesAsm
    void Panic();
    std::function<void()> irqCallback50hz;               // _IrqCallback50hz (the game patches in its clock)

    // ---- keyboard.s -------------------------------------------------------------------------------------------
    void ReadKeyboard();                                 // the 50 Hz part after the matrix scan
    uint8_t ReadKeyInternal();
    uint8_t ReadKey();
    uint8_t ReadKeyNoBounce();
    void WaitReleasedKey();
    uint8_t WaitKey();
    void ByteStreamCommand_WAIT_KEYPRESS();

    // ---- display_basic.s --------------------------------------------------------------------------------------
    void PrintSpacesIfAny();
    void MovePointerToAfterPrefixIfFound();
    void PrintStringInternal();                          // string at _param0, at _gPrintAddress + _gPrintPos
    void PrintStringAt(uint16_t message, uint16_t address);
    void PrintString(uint16_t message);
    void IncrementParam0();
    void Add40ToPrintAddress();
    void TextAsm(uint8_t paper, uint8_t ink);
    void HiresAsm(uint8_t paper, uint8_t ink);
    void FillPaperInk(uint16_t addr, int lines, uint8_t paper, uint8_t ink);
    void UnlockAchievement(uint8_t achievement);
    void SetKeyboardLayout();

    // ---- time.s -----------------------------------------------------------------------------------------------
    bool clockRunning = false;                           // _auto_nop_rts: NOP = running, RTS = stopped
    void StartClock();
    void StopClock();
    void CountSecondDown();
    int countSecondCycles = 0;                           // the last CountSecondDown's 6502 time (its path)
    int irqExtraCycles = 0;                              // the 50 Hz interrupt's time over its usual 884 (keys, the
                                                         // countdown's second, the sound's 50 Hz tick)
    int irqEarlyExtraCycles = 0;                         // the sound's time in the 200 Hz ticks that fell during the
                                                         // game's wait (Port::Irq): lost only by a game busy then
    int irqTicksDone = 0;                                // the frame's 200 Hz ticks already run (met by a busy game)
    int irqTickExtra = 0;                                // the last IrqTick's time beyond the usual
    bool IrqTick();                                      // one 200 Hz tick (true: the fourth, with the 50 Hz duties)
    void DisplayClock();
    void GameCountdownTimer();

    // ---- input_utils.s ----------------------------------------------------------------------------------------
    void ResetInput();
    void InputCheckKey();
    void InputDeleteCharacter();
    void InputDelete();
    void InputDefaultKey();
    void InputError();
    void PlayErrorSound();

    // ---- CPU time: routines that take frames of 6502 time spend them here too -----------------------------------
    void Cycles(int n);
    // The taken cost of the branch at <at> in his loaded code (one of his labels + the branch's offset), its target read
    // from its operand: the FR and NO builds place his routines at other page offsets than EN, so no constant holds
    int Taken(uint16_t at);
    int StackReadCross(std::initializer_list<int> ys);  // page crossings of (sp),y reads
    int MemsetCycles(uint16_t n);                        // OSDK _memset: body + rts
    int MemcpyCycles(uint16_t src, uint16_t n);          // OSDK _memcpy: body + rts
    void InlineMemset(uint16_t a, uint8_t v, uint16_t n);    // MEMSET() of params.h, with its time
    void InlineMemsetA(uint16_t a, uint8_t v, uint16_t n);   // MEMSET_A()
    void InlineMemcpy(uint16_t d, uint16_t s, uint16_t n);   // MEMCPY()
    int cycleDebt = 0;
    int PlaySoundCycles();                               // _PlaySoundAsmXY: body + rts (sound effects on or off)
    void PlaySoundAsmXY(uint16_t soundData);             // _PlaySoundAsmXY with its time, the sound started at its sei
    void PlaySoundAsmXY(const char *label) { PlaySoundAsmXY(A(label)); }
    int EnterCycles(int regs);                           // lcc65's enter (frame setup): body + rts
    int LeaveCycles(int regs);                           // lcc65's leave: body + rts
    // A frame is 4 x 4993 cycles (his VIA timer, IRQ_TIMER_200HZ); his interrupt takes ~75 cycles a 200 Hz tick and
    // ~884 on the 50 Hz one when no sound or music plays (measured in his build): the game keeps the rest
    int cyclesPerFrame = 4 * 4993 - (3 * 75 + 884);

    // ---- game_main.c ------------------------------------------------------------------------------------------
    void GameMain();
    void GameInitializations();
    void LoadScene();
    uint8_t AskInputCallback();
    void DropItem();
    uint8_t ProcessAnswer();
    void LoadFonts();

    // ---- game_utils.s -----------------------------------------------------------------------------------------
    uint8_t RefreshActionMenu();
    void GetKeywordString();
    void PrintKeywordBuffer();
    uint8_t ValidateInputSpace();
    uint8_t ValidateInputReturn();
    uint8_t ConvertChar(uint8_t c);
    bool FindActionMapping();
    void RunAction();
    uint8_t ProcessContainerAnswer();
    void HandleKeywordHighlight();
    void PrintSceneObjects();
    void PrintSeparatorIfNeeded();
    void PrintStringAndMoveToNextLineIfNeeded(uint16_t message);
    void ClearTemporaryBuffer479();
    void BlittTemporaryBuffer479();
    void PrintInventory();
    void PrintInventorySetColor();
    void PrintInventoryComputeScreenPtr();
    void CleanWindowIfNecessary();
    bool ItemFilter(uint16_t filter);
    void BuildContainerList();
    void BuildContextualItemList();
    void BuildItemSetCallback(uint16_t filter);
    void BuildItemList();
    void AddItemEntry(uint8_t a);
    void PlayerMove();
    void UnlockAchievementAsmA(uint8_t a);
    void TakeItem();
    void PrintActionMenu();
    void SkipDisabledItem();
    bool CheckMenuKeys();
    void PrintSceneInformation();
    void PrintSceneDirections();
    void InputArrows();
    void RunWordBufferCommand();
    void ResetInputAfterCommand();
    void ParseInputBuffer();
    bool KeywordCompare();
    void AskInput();
    void ShowHelp();
    void PlayMonkeyKing();
    void ResetMachine();
    void Sprintf(uint16_t dest, uint16_t format, std::initializer_list<int> args);
    uint8_t CallNative(uint16_t addr);                  // one of his routines by address -> its port; returns X
    std::vector<std::pair<std::string, std::function<uint8_t()>>> nativeExtras;   // other modules' routines

    // ---- bytestream.s -----------------------------------------------------------------------------------------
    void SetByteStream(uint16_t stream);
    void PlayStream(uint16_t stream);
    void DispatchStream(uint16_t table, uint8_t id);
    void ClearMessageWindow(uint8_t paper);
    void PrintErrorMessage(uint16_t message);
    void PrintStatusMessage(uint8_t colour, uint16_t message);
    bool DecrementDelayStream();
    uint8_t ByteStreamGetNextByte();
    uint8_t StreamByte(uint8_t y);
    void ByteStreamMoveByA(uint8_t a);
    void HandleByteStream();
    void RunCommand(uint8_t command);
    void PlayStreamAsm();
    void PlayStreamAsm_gCurrentStream();
    void RefreshSceneInformation();
    void DispatchStreamAsm();
    void PlayMatchedStream(uint8_t y);
    void DispatchStream2();
    uint8_t ByteStreamFetchLocationID(uint8_t y);
    void ByteStreamFetchItemID(uint8_t y);
    void ByteStreamComputeItemPtr(uint8_t item);
    void ByteStreamComputeItemPtrIndexX(uint8_t item, int x);
    void ByteStreamComputeDualItemPtr(uint8_t item);
    void ByteStreamComputeLocationPtr(uint8_t loc);
    void ByteStreamCommandEndWithStopCode(uint8_t code);
    void ByteStreamCommand_JUMP();
    void ByteStreamCommand_JUMP_IF(bool ifTrue);
    void ByteStreamCommand_SET_ITEM_LOCATION();
    void ByteStreamCommand_COMBINE_ITEMS();
    void FindNullTerminator();
    void ByteStreamCommandFetchRectangleData();
    void ByteStreamCommand_TEXT();
    void PrintStatusMessageAt(uint16_t tmp0, uint16_t tmp1);
    void PrintStatusMessageAsm();
    void PrintStatusMessageNextLineAsm();
    void PrintErrorMessageShortAsm();
    void PrintErrorMessageAsm();
    void WaitAfterMessageCommon(uint8_t frames);
    void LongWaitAfterMessage();
    void ShortWait();
    void WaitAfterMessage();
    void ByteStreamCommand_INFO_MESSAGE();
    void ByteStreamCommand_QUICK_MESSAGE();
    void ByteStreamCommand_ERROR_MESSAGE();
    void ClearMessageAndInventoryWindow();
    void ClearMessageWindowAsmX(uint8_t paper);
    void ClearMessageWindowAsm();
    void ClearWindowLines(int lines);
    void DrawRectangleOutlineAsm();
    void ByteStreamCommand_DISPLAY_IMAGE_NOBLIT();
    void ByteStreamCommand_DISPLAY_IMAGE_NO_CLEAR_TEXT();
    void ByteStreamCommand_BITMAP();
    void InitializeGraphicMode();
    void ByteStreamCommand_BUBBLE(uint8_t pattern);
    void ClearBubbleCount();
    void RestoreBubblesFromHires();
    void BlitBubbles(uint16_t source, uint16_t target, uint8_t bubbleCount);
    void Rand32();

    // ---- display.s --------------------------------------------------------------------------------------------
    uint16_t Mul40(uint8_t line);
    uint8_t DivBy6(uint8_t x);
    uint8_t Modulo6(uint8_t x);
    void BlitSprite();
    void BlitRectangle();
    void PrintFancyFont();
    void SortKerningTable();
    void GetKerningValue();
    void DrawFilledRectangle();
    void DrawHorizontalLine();
    void DrawVerticalLine();
    void ClearTextWindow();
    void AddFancyImageFrame();
    void BlitBufferToHiresWindow();
    void BlitBufferToHiresWindowNoFrameNoArrows();
    void CrossFadeBufferToHiresWindow();
    void BlendBufferToHiresWindowInternal();
    void BlitBufferToHiresWindowInternal();
    void PatchArrowCharacters();
    void DrawArrows();
    void BlitBloc(uint16_t source, uint16_t target, uint8_t op);
    void ComputeFancyFontWidth();
    void GenerateShiftBuffer();
    void GenerateMul40Table();

    // ---- audio (audio.s / akyplayer.s) ------------------------------------------------------------------------
    void PlaySound(uint16_t soundData);                  // _PlaySoundAsm / _PlaySoundAsmXY
    void PlaySound(const char *label) { PlaySound(A(label)); }
    void StartMusic(uint8_t mixerMask, uint16_t music);  // his PlayMusic(mixer,music): the mask, param0, _StartMusic
    void StopMusic();                                    // _EndMusic = _ByteStreamCommand_STOP_MUSIC
    void EndMusic() { StopMusic(); }
    void PlayMusicFrame();                               // _PlayMusicFrame (the interrupt's 50 Hz tick)
    void SoundUpdate50hz();                              // SoundUpdate50hz (the interrupt's 50 Hz tick)
    void SoundUpdateHighSpeed();                         // IrqTasksHighSpeed (the interrupt, every 200 Hz tick)
    void PsgStopSound();                                 // _PsgStopSound
    void PsgStopSoundAndForceUpdate();                   // _PsgStopSoundAndForceUpdate (writes the AY at once)
    void PsgSetVirtualAndActualRegister(uint8_t reg, uint8_t value);   // _PsgSetVirtualAndActualRegister
    void PsgSetRegister(uint8_t reg, uint8_t value);     // _PsgSetRegister: one register written into the AY

    // The AY-3-8912 for the host (ENCAUDIO.CPP). Every write into the chip goes into a queue stamped with its time
    // on the Oric's 1 MHz clock (one 200 Hz tick = PSG_TICK_CYCLES; the 50 Hz duties write on a frame's 4th tick);
    // AudioRender, called from the host's audio thread, plays them through the emulated chip. Mono, as on the Oric.
    // Level: unity gain never clips. +-32767 is the largest swing the chip can make (all three channels jumping
    // between silence and volume 15 together); one tone at volume 15 is a +-5461 square wave (-15.6 dBFS).
    static constexpr int PSG_TICK_CYCLES = 4993;         // VIA timer 1 period: IRQ_TIMER_200HZ (19966/4) + 2
    int  AudioRender(int16_t *out, int samples, int sampleRate);   // mono PCM, any thread; returns samples
    void AudioReset();                                   // the host restarts the game: drop the queued writes
    float audioGain = 1.0f;                              // 1 = unity (never clips); louder is clamped
    int   audioLatencyFrames = 3;                        // how far the sound plays behind the frames (50 Hz frames)
    std::function<void(uint8_t reg, uint8_t value, uint64_t cycle)> onPsgWrite;   // test hook: every AY write
    uint8_t  psgRegs[16] = {};                           // the AY's registers as last written (game/interrupt side)
    uint64_t psgTick = 0;                                // 200 Hz ticks so far: the AY's time line
    int      psgCycle = 0;                               // 6502 cycles into the current tick (the writes' times)
    int      audioIrqCycles = 0;                         // 6502 cycles of the interrupt's audio work, last frame
    int      audioIrqCount = 0;                          // ... of this frame so far
    struct PsgWrite { uint64_t cycle; uint8_t reg, value; };
    struct AySynth {                                     // the chip itself, owned by the audio thread
        uint8_t regs[16] = {};
        int tone[3] = {}, toneOut[3] = {}, noiseCount = 0, envCount = 0, envSegment = 0, envLevel = 0;
        uint32_t lfsr = 1;
        double phase = 0, level = 0, eventTime = 0, dcIn = 0, dcOut = 0;
        bool started = false;
        std::vector<PsgWrite> pending;
    };
    std::mutex psgLock;                                  // guards the queue, psgProduced and the two flags
    std::vector<PsgWrite> psgQueue;
    uint64_t psgProduced = 0;                            // every write before this time is in the queue
    bool     audioListening = false, audioResync = true;
    AySynth  ay;
};

}

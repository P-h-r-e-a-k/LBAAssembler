/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 *
 * The PC around the translated program (POPCODE.CPP): DOS's loader, the BIOS and DOS services it calls (video modes and
 * pixels, the keyboard, the wait, files, the mouse driver), its ports (the CGA's status and colour registers, the
 * keyboard's, the speaker's), and the clock.
 *
 * Time: the CPU takes none; time moves only at the program's waits -- the BIOS wait (int 15h AH=86h), a second read of
 * the CGA status port from the same instruction (to the next edge of the vertical retrace, 70.086 times a second as
 * on the VGA cards the 1997 version was made for), and a key read with no key. Where it polls with no wait -- for a key
 * through the BIOS, or in the two loops that watch its own keyboard handler's variables -- a millisecond passes every
 * 100,000 polls or 1,000 passes, as a 386 would take. The BIOS tick count follows that time. Played,
 * that time follows the real one: the program runs ahead to the host's clock and waits there for the next frame.
 * Under a test script it never waits, and its events log line by line as the reference runner's do. */
#ifndef POPMACHINE_H
#define POPMACHINE_H

#include "POPCPU.H"

#include <condition_variable>
#include <cstdio>
#include <deque>
#include <mutex>
#include <string>
#include <thread>
#include <vector>

namespace Popcorn {

struct LongJump {};                  // mov sp,[1405h] / jmp 1D7h: back to the main menu
struct ProgramExit { int code; };    // int 21h AH=4Ch
struct Stopped {};                   // the host closed the game

struct InputEvent {
    int64_t t;                       // ns of the program's time it reaches the program at (its first wait from then)
    enum Kind { Key, Mouse, Stop, MouseMove } kind;
    uint8_t scan, ascii;             // Key: the XT scancode and its ASCII; down or up
    bool down;
    int16_t x, y;                    // Mouse: the driver's position (its own units: 0-639 by 0-199) and buttons;
                                     // MouseMove: a move by that much, kept inside the range the program set
    uint8_t buttons;
};

struct SpeakerEvent { int64_t t; uint16_t port; uint8_t value; };

class Machine : public Cpu {
  public:
    static const int64_t RETRACE_PERIOD = 14268184;   // ns: 800 x 449 dots at 25.175 MHz (VGA, 320 x 200)
    static const int64_t RETRACE_LENGTH = 63555;      // ns bit 3 of 3DAh stays set: two lines

    Machine();
    virtual ~Machine();

    // The program from POPCORN.EXE's bytes: its image where DOS would load it, relocated; the PSP, the BIOS's data and
    // vectors. False when the file is not the 1997 version this port was made from.
    bool Load(const std::vector<uint8_t> &exe);
    // Where the program's high-score file POPCORN.HSC is kept (written), and the one it starts from when that is missing
    void SetScoreFiles(const std::string &keep, const std::string &original);

    virtual void Main() = 0;          // the program, from its entry
    virtual void KeyboardIrq() = 0;   // its int 9 handler, called as the keyboard's interrupt

    // ---- played: the program on a thread of its own, a frame at a time ----------------------------------------------
    void Start();                                  // the thread started, held until the first RunTo
    void RunTo(int64_t limit);                     // the program runs until its time reaches limit (or it waits for a key)
    void Post(const InputEvent &e);                // host thread: an event, at the time of the last RunTo's start
    void Stop();                                   // the thread stopped and joined
    bool Finished() const { return finished; }
    int ExitCode() const { return exitCode; }      // int 21h 4Ch's; below 0 the port's own (see ProgramExit's throws)
    int64_t Now() const { return t; }

    // ---- scripted (tests): events given up front, the program run on the calling thread to the end or a stop --------
    void RunScripted(std::vector<InputEvent> script, FILE *trace, int64_t limit);

    // ---- what the host shows and plays -----------------------------------------------------------------------------
    // The screen as the CGA shows it now, 200 lines of colour indices 0-15 (the CGA's colours): 320 wide in its 4-colour
    // graphics, 640 in its 2-colour graphics and 80-column text, 320 in 40-column text, whose characters are drawn with
    // font (256 x 8 bytes, a byte a line, its top bit the leftmost dot; null: no characters). Returns the width.
    int Screen(uint8_t *out, const uint8_t *font) const;
    static unsigned int Colour(int index);         // 0xRRGGBB of a CGA colour
    std::vector<SpeakerEvent> TakeSpeaker();       // the speaker's port writes since the last call, in time order
    uint8_t VideoMode() const { return videoMode; }
    bool mousePresent = true;                      // a mouse driver answers int 33h

    // ---- the PC's services, called by the translated program ---------------------------------------------------------
    uint8_t In8(uint16_t port, uint16_t at);
    void Out8(uint16_t port, uint8_t v, uint16_t at);
    void Int(uint8_t n, uint16_t next);
    void Spin(uint16_t at);                        // a pass through a loop that waits on the keyboard interrupt alone
    void BadTarget(uint16_t target, uint16_t at);
    void StackSlip(uint16_t at);

    // (the retraces counted, for the tests' pictures; a callback at each)
    int64_t retraces = 0;
    void (*onRetrace)(Machine &, void *) = nullptr;
    void *onRetraceUser = nullptr;
    uint32_t MemoryCrc() const;

  protected:
    void Advance(int64_t to);
    void AfterService();
    void DeliverInput();
    void DeliverIrq();
    void SetTicks();
    bool Int9Hooked() const;
    void Log(const char *kind, uint16_t pc, const char *fmt = nullptr, ...);
    void Block();

    void Int10(uint16_t pc);
    void Int16(uint8_t fn, uint16_t pc);
    void Int21(uint16_t pc);
    void Int33(uint16_t pc);

    std::vector<uint8_t> mem;           // the first megabyte
    uint32_t imageLen = 0;
    int64_t t = 0;                      // ns

    // input
    std::vector<InputEvent> script;     // scripted
    size_t scriptAt = 0;
    std::deque<InputEvent> posted;      // played: the host's, not yet due
    std::deque<uint16_t> keyq;          // the BIOS's buffer: scan << 8 | ASCII
    std::deque<uint8_t> irqPending;     // scancodes for the program's own handler
    bool irqNow = false;
    uint8_t port60 = 0, port61 = 0;
    int16_t mouseX = 0, mouseY = 0;
    uint8_t mouseButtons = 0;
    int16_t mouseRange[4] = {0, 639, 0, 199};
    long idlePolls = 0, spinCount = 0;
    uint16_t lastPollPc = 0xFFFF;
    int64_t lastPollT = -1;

    // video
    uint8_t videoMode = 3, modeReg = 0, colourReg = 0x30;

    // files
    std::string scoreKeep, scoreOriginal;
    std::vector<FILE *> files;           // DOS handle - 5
    std::vector<SpeakerEvent> speaker;
    std::mutex speakerLock;

    // the run
    bool scripted = false;
    FILE *trace = nullptr;
    int64_t limit = 0;
    std::thread game;
    std::mutex lock;
    std::condition_variable cv;
    bool gameTurn = false, stopping = false, finished = false, running = false;
    bool stopAsked = false;
    int exitCode = 0;
};

}

// A call that comes back with the stack above where it was: the routine called popped its return address (0x08A7,
// 0x4544: "pop ax" and on), so its RET went to its caller's caller, and the caller here was left. It returns too,
// at once, and its own caller checks the same way: as many levels as the words popped. (The program has no RET n.)
// Below where it was: words left on the stack, which the original never does (StackSlip, for the trace).
#define POP_AFTER_CALL(at)                                                                                             \
    if (sp != sp_) {                                                                                                   \
        if ((uint16_t)(sp - sp_) < 0x8000) return;                                                                     \
        StackSlip(at);                                                                                                 \
    }
#define CALL(fn, ret, at)                                                                                              \
    do {                                                                                                               \
        const uint16_t sp_ = sp;                                                                                       \
        push16(ret);                                                                                                   \
        fn();                                                                                                          \
        POP_AFTER_CALL(at)                                                                                             \
    } while (0)
#define CALLI(target, ret, at)                                                                                         \
    do {                                                                                                               \
        const uint16_t t_ = (target);                                                                                  \
        const uint16_t sp_ = sp;                                                                                       \
        push16(ret);                                                                                                   \
        Dispatch(t_, at);                                                                                              \
        POP_AFTER_CALL(at)                                                                                             \
    } while (0)

#endif

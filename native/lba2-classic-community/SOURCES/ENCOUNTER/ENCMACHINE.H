// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
//
// The port's core. His programs and data sit in a 64 KB memory at the addresses his own build gave them, so his
// scripts, texts and tables are used byte for byte; the code that works on them is native C++ (ENCGAME.CPP etc.),
// written routine by routine from his 6502 and C.
//
// The game runs on its own thread. Wherever his code waits for the next 50 Hz interrupt (WaitIRQ / VSync / WaitFrames)
// the thread hands control back to the host, which does the interrupt's duties (keyboard, the clock, sound) once per
// frame and draws the screen. So his blocking loops port as they are, and the host keeps the frame rate.
#pragma once
#include <stdint.h>
#include <atomic>
#include <condition_variable>
#include <functional>
#include <mutex>
#include <string>
#include <thread>
#include <unordered_map>
#include <vector>
#include "ENCSCREEN.H"

namespace Encounter {

// Oric key codes as his keyboard table gives them (params.h; keyboard.s tab_ascii). Letters are upper-case ASCII.
enum Key : uint8_t {
    KEY_LSHIFT = 1, KEY_RSHIFT = 2, KEY_LCTRL = 3, KEY_RCTRL = 4, KEY_FUNCT = 5,
    KEY_UP = 6, KEY_LEFT = 7, KEY_DOWN = 8, KEY_RIGHT = 9, KEY_ESC = 10, KEY_DEL = 11, KEY_RETURN = 12, KEY_SPACE = 32,
};

class Machine {
public:
    uint8_t mem[65536];
    Screen  screen;

    // --- data -------------------------------------------------------------------------------------
    // root: the folder with the shared files (pictures, fonts, music); lang: its EN/FR/NO subfolder with that
    // language's programs, symbol maps and floppybuilderscript.txt (the disk's file list, in file-index order).
    bool Open(const std::string &root, const std::string &lang);
    uint16_t Sym(const char *name) const;            // address of a label of his build ("_gScore"); 0 if missing
    bool HasSym(const char *name) const;
    const std::string *SymAt(uint16_t addr) const;   // a label at this address (for native callbacks)
    bool LoadSymbols(const char *file);              // add a module's symbol map (Game, Intro...)
    void ClearSymbols();
    int  FileCount() const { return (int)files.size(); }
    bool LoadFileAt(int index, uint16_t addr);       // a disk file, unpacked, at addr (his LoadFileAt)
    int  FileSize(int index) const;
    bool LoadProgram(const char *name, uint16_t addr);   // GameProgram.o etc. from the language folder
    int  Def(const char *name) const;
    const std::string &Language() const { return lang; }                // a #define of his floppy_description.h (LOADER_xxx); -1 if missing

    // --- memory -----------------------------------------------------------------------------------
    uint8_t &B(uint16_t a) { return mem[a]; }
    uint16_t W(uint16_t a) const { return (uint16_t)(mem[a] | (mem[(uint16_t)(a + 1)] << 8)); }
    void SetW(uint16_t a, uint16_t v) { mem[a] = (uint8_t)v; mem[(uint16_t)(a + 1)] = (uint8_t)(v >> 8); }

    // --- frames (game thread side) ----------------------------------------------------------------
    void WaitIRQ();                  // until the next 50 Hz frame
    void WaitFrames(int n) { while (n-- > 0) WaitIRQ(); }
    bool Stopping() const { return stopping; }

    // --- keyboard ---------------------------------------------------------------------------------
    // The host says which Oric keys are down (by his key codes / ASCII); ReadKeyboard turns that into the matrix
    // (_KeyBank) exactly as his scan would, once per frame.
    void SetKeysDown(const std::vector<uint8_t> &keys) { std::lock_guard<std::mutex> l(keyLock); keysDown = keys; }

    // --- host side --------------------------------------------------------------------------------
    // Start the game thread on <entry>; each Frame() runs the interrupt's 50 Hz duties, lets the game run to its next
    // wait, then renders the screen. Stop() ends the thread at its next wait.
    void Start(std::function<void()> entry);
    void Frame();
    void Stop();
    ~Machine() { Stop(); }

    // Interrupt duties, set by the modules (ReadKeyboard is the machine's own; music, sound, the game's clock...)
    std::vector<std::function<void()>> irq50;
    uint32_t vbl = 0;                // frames run

    void ReadKeyboardMatrix();       // _KeyBank from the keys down

private:
    std::string root, lang;
    std::vector<std::string> files;  // disk file index -> path
    std::unordered_map<std::string, uint16_t> syms;
    std::unordered_map<uint16_t, std::string> labels;
    std::unordered_map<std::string, int> defines;

    std::mutex keyLock;
    std::vector<uint8_t> keysDown;

    std::thread game;
    std::mutex lock;
    std::condition_variable cv;
    bool gameTurn = false, gameRunning = false;
    std::atomic<bool> stopping{false};
};

// Thrown inside the game thread to unwind it when the host stops the game.
struct StopGame {};

}

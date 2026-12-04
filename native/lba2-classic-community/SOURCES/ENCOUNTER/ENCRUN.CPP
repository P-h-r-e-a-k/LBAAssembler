// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The run: the kernel's boot, the modules chaining into each other, and the interrupt's duties each frame.
#include "ENCPORT.H"
#include <algorithm>
#include <cstdio>

namespace Encounter {

// kernel_main.s _KernelEntry: install the interrupt, then the first module (the splash)
void Port::Run() {
    LinkSplashModule();
    LinkIntroModule();
    LinkOutroModule();
    LoadModuleSymbols(nullptr);
    m.LoadProgram("KernelProgram.o", 0x400);
    System_InstallIRQ_SimpleVbl();
    int next = Def(firstModule);
    for (;;) {
        try {
            StartModule(next);
            return;                       // a module that returns ends the game
        } catch (const ModuleSwitch &s) {
            next = s.fileIndex;
        }
    }
}

// loader_api.h InitializeFileAt(fileIndex, &ModuleStartText), as every module of his calls it: the loader's entry index and
// address set, then InitializeFileFromDirectory -- natively the next module started by Port::Run
void Port::InitializeFileAt(int fileIndex) {
    V("_LoaderEntryIndex") = (uint8_t)fileIndex;
    SetVW("_LoaderAddressLow", A("_ModuleStartText"));
    throw ModuleSwitch{fileIndex};
}

std::vector<ModuleEntry> &ModuleRegistry() {
    static std::vector<ModuleEntry> modules;
    return modules;
}

static void RunGameModule(Port &p) { p.GameMain(); }

// The loader puts the module's program at _ModuleStartText and runs it; natively its symbols come along
void Port::StartModule(int fileIndex) {
    std::vector<ModuleEntry> modules = {{"LOADER_GAME_PROGRAM", "GameProgram.o", "symbols_GameProgram", MODULE_GAME, &RunGameModule}};
    for (const ModuleEntry &e : ModuleRegistry()) modules.push_back(e);
    for (const ModuleEntry &info : modules) {
        if (Def(info.define) != fileIndex) continue;
        LoadModuleSymbols(nullptr);
        const uint16_t start = A("_ModuleStartText");
        LoadModuleSymbols(info.symbols);
        m.LoadProgram(info.program, start);
        module = info.id;
        V("_osdk_dbg_module") = (uint8_t)info.id;
        info.main(*this);
        return;
    }
    fprintf(stderr, "Encounter: module %d not ported yet\n", fileIndex);
    for (;;) WaitIRQ();
}

// One 200 Hz tick of the interrupt: the sound effects, and on the frame's fourth the 50 Hz duties (true then).
// irqTickExtra: its time beyond the usual (75 a tick, 884 on the fourth), the sound's work over its silent path
// (15 cycles a tick, 30 more for the 50 Hz update); the 50 Hz duties' own extras go into irqExtraCycles.
bool Port::IrqTick() {
    constexpr int SILENT_TICK = 15, SILENT_50HZ = 30;
    uint8_t &counter = V("_IrqCounter");
    const int before = counter == 4 ? 0 : audioIrqCount;    // a frame's first tick starts the count afresh
    SoundUpdateHighSpeed();
    if (--counter) {
        irqTickExtra = std::max(0, audioIrqCount - before - SILENT_TICK);
        return false;
    }
    counter = 4;
    V("_VblCounter")++;
    ReadKeyboard();
    PlayMusicFrame();
    SoundUpdate50hz();
    const uint16_t callback = VW("_IrqCallback50hz", 1);
    if (module == MODULE_GAME && callback == A("_GameCountdownTimer")) GameCountdownTimer();
    else if (callback == A("_DoNothing")) irqExtraCycles -= 15 - 6;     // its rts against the countdown's dec, bne, rts
    else {
        for (auto &extra : nativeExtras)
            if (m.HasSym(extra.first.c_str()) && A(extra.first.c_str()) == callback) { extra.second(); break; }
    }
    irqTickExtra = std::max(0, audioIrqCount - before - SILENT_TICK - SILENT_50HZ);
    return true;
}

// The host frame's interrupt: the 200 Hz ticks the game did not meet while busy (Port::Cycles runs those), which
// fell during its wait, then the fourth with the 50 Hz duties, whose time delays the game's code after its WaitIRQ
void Port::Irq() {
    // Until System_InstallIRQ_SimpleVbl has run, the Oric's ROM handler has the interrupt: none of his code runs
    if (VW("_IrqCallback50hz", 1) == 0) return;
    // Up to the tick with the 50 Hz duties: as many as _IrqCounter has left (System_InstallIRQ_SimpleVbl sets it back to
    // four mid-frame: then all four come here)
    int early = 0;
    for (int tick = 0; tick < 4; tick++) {
        if (IrqTick()) {
            irqExtraCycles += irqTickExtra;
            break;
        }
        early += irqTickExtra;
    }
    irqEarlyExtraCycles = early;
    irqTicksDone = 0;
}

// ==== the reset =====================================================================================================

void Port::ResetMachine() {
    // _Reset jumps through the reset vector: the Oric boots the disk again
    throw ModuleSwitch{Def("LOADER_SPLASH_PROGRAM")};
}

}

// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The engine's side of the port: see ENCAPI.H.
#include "ENCAPI.H"
#include "ENCPORT.H"
#include <cstdio>
#include <cstring>
#include <memory>
#include <mutex>

namespace {
std::unique_ptr<Encounter::Machine> s_machine;
std::unique_ptr<Encounter::Port> s_port;
std::string s_first;
std::mutex s_audioLock;   // the host's audio thread (EncApi_Audio) against EncApi_Open / EncApi_Close

// ---- the progress (see ENCAPI.H) -------------------------------------------------------------------------------------
// His game at its command prompt: AskInput's key wait, called from GameMain (not the "Carry it in what?" one inside a
// command, nor his action menu's own loop). There everything his game knows is in his memory, and a fresh AskInput
// carries on from it as the original does after each command: the input reset, the prompt shown, the scene's streams
// and the clock running on. The game thread stops at that wait once a frame while the player thinks; inside a
// command, a scene's stream or Monkey King it stops elsewhere, and the progress stays as it was at the last prompt.
struct Progress {
    std::string lang;                  // EN / FR / NO: his programs and their addresses differ per language
    uint32_t build = 0;                // his programs and the game's symbol map (FNV-1a): another build's memory is not his
    uint8_t psg[16] = {};              // the AY's registers (the envelope's shape is written only when it changes)
    std::vector<uint8_t> mem;          // empty: no progress
};
Progress s_progress;
std::string s_lang;
uint32_t s_build = 0;
bool s_promptNext = false;             // game thread: InputCheckKey at the top-level prompt, its WaitIRQ next
bool s_atPrompt = false;               // game thread sets, host reads after the frame (the machine's handoff orders them)
const char kProgressMagic[8] = {'E', 'N', 'C', 'P', 'R', 'O', 'G', '1'};

bool ReadFile(const std::string &path, std::vector<uint8_t> &out) {
    FILE *f = fopen(path.c_str(), "rb");
    if (!f) return false;
    out.clear();
    uint8_t buf[16384];
    size_t n;
    while ((n = fread(buf, 1, sizeof buf, f)) > 0) out.insert(out.end(), buf, buf + n);
    fclose(f);
    return true;
}

uint32_t BuildOf(const std::string &root, const std::string &lang) {
    uint32_t h = 2166136261u;
    static const char *const files[] = {"KernelProgram.o", "GameProgram.o", "symbols_GameProgram"};
    for (const char *name : files) {
        std::vector<uint8_t> d;
        if (!ReadFile(root + "/" + lang + "/" + name, d)) return 0;
        for (uint8_t b : d) h = (h ^ b) * 16777619u;
    }
    return h ? h : 1;
}

// The game module, resumed at its prompt: StartModule's symbols, his memory as the progress has it, then GameMain from its
// AskInput on (ENCGAME.CPP Port::GameMain), and the modules chaining on as Port::Run has them
void RunResumed(Encounter::Port &p, const Progress &progress) {
    using namespace Encounter;
    p.LoadModuleSymbols("symbols_GameProgram");
    memcpy(p.m.mem, progress.mem.data(), sizeof p.m.mem);
    p.module = MODULE_GAME;
    {
        std::lock_guard<std::mutex> l(p.psgLock);
        memcpy(p.psgRegs, progress.psg, sizeof p.psgRegs);
    }
    int next;
    try {
        p.AskInput();
        // GameMain's end: the bottom of the screen cleared, the score highlighted, the last click's sound let play, the outro
        p.Memset(0xBB80 + 40 * 17, 16 + 0, 40 * 11);
        p.M(0xBB80 + 40 * 16 + 1) = 3;
        p.WaitFrames(4);
        p.System_RestoreIRQ_SimpleVbl();
        p.InitializeFileAt(p.Def("LOADER_OUTRO_PROGRAM"));
        return;
    } catch (const ModuleSwitch &s) {
        next = s.fileIndex;
    }
    for (;;) {
        try {
            p.StartModule(next);
            return;
        } catch (const ModuleSwitch &s) {
            next = s.fileIndex;
        }
    }
}

// ---- his save file (see ENCAPI.H EncApi_SetScoreFile): the splash and intro read and write it, and so does the outro ----
std::string s_scoreFile;

bool ReadScoreFile(uint8_t *data, int size) {
    std::vector<uint8_t> d;
    if (s_scoreFile.empty() || !ReadFile(s_scoreFile, d)) return false;
    // (his layout: "SAVESTRT" ... "SAVE-END"; anything else is not his file, and his disk's table stands)
    if ((int)d.size() != size || size < 16 || memcmp(d.data(), "SAVESTRT", 8) != 0 || memcmp(&d[size - 8], "SAVE-END", 8) != 0)
        return false;
    memcpy(data, d.data(), (size_t)size);
    return true;
}

void WriteScoreFile(const uint8_t *data, int size) {
    if (s_scoreFile.empty() || size <= 0) return;
    const std::string temp = s_scoreFile + ".new";
    FILE *f = fopen(temp.c_str(), "wb");
    if (!f) return;
    const bool ok = fwrite(data, 1, (size_t)size, f) == (size_t)size;
    if (fclose(f) != 0 || !ok) {
        remove(temp.c_str());
        return;
    }
    remove(s_scoreFile.c_str());      // (Windows' rename does not replace)
    if (rename(temp.c_str(), s_scoreFile.c_str()) != 0) remove(temp.c_str());
}

void CloseLocked() {
    if (s_machine) s_machine->Stop();
    s_port.reset();
    s_machine.reset();
    s_promptNext = s_atPrompt = false;
}
}

namespace Encounter {
extern std::function<bool(uint8_t *data, int size)> SplashIntroReadSaveFile, OutroReadSaveFile;
extern std::function<void(const uint8_t *data, int size)> SplashIntroWriteSaveFile, OutroWriteSaveFile;
}

extern "C" void EncApi_SetScoreFile(const char *path) {
    s_scoreFile = path ? path : "";
    Encounter::SplashIntroReadSaveFile = Encounter::OutroReadSaveFile = ReadScoreFile;
    Encounter::SplashIntroWriteSaveFile = Encounter::OutroWriteSaveFile = WriteScoreFile;
}

extern "C" int EncApi_Open(const char *root, const char *lang, const char *firstModule) {
    std::lock_guard<std::mutex> l(s_audioLock);
    CloseLocked();
    s_machine.reset(new Encounter::Machine());
    if (!s_machine->Open(root, lang)) {
        fprintf(stderr, "Encounter: the game's files are not in %s/%s\n", root, lang);
        s_machine.reset();
        return 0;
    }
    s_lang = lang;
    s_build = BuildOf(root, lang);
    s_port.reset(new Encounter::Port(*s_machine));
    const bool fresh = firstModule && firstModule[0];
    if (fresh) {
        s_first = firstModule;
        s_port->firstModule = s_first.c_str();
    }
    bool resume = false;
    if (!fresh && !s_progress.mem.empty()) {
        resume = s_progress.lang == s_lang && s_progress.build == s_build;
        if (!resume) {
            fprintf(stderr, "Encounter: the progress kept is for another %s; the game starts afresh\n",
                    s_progress.lang == s_lang ? "build of the game's files" : "language");
            s_progress = Progress();
        }
    }
    Encounter::Port *port = s_port.get();
    // (the prompt: InputCheckKey runs only in AskInput's key wait, and that loop's next WaitIRQ is the frame's wait)
    port->onInputCheckKey = [port]() {
        s_promptNext = port->module == Encounter::MODULE_GAME && port->V("_gContainerRequestMode") == 0 &&
                       port->V("_gActionMenuCount") == 0;
    };
    port->onWaitIRQ = [](int) {
        s_atPrompt = s_promptNext;
        s_promptNext = false;
    };
    s_machine->irq50 = {[port]() { port->Irq(); }};
    if (resume) {
        const Progress progress = s_progress;
        s_machine->Start([port, progress]() { RunResumed(*port, progress); });
    } else {
        s_machine->Start([port]() { port->Run(); });
    }
    return resume ? 2 : 1;
}

extern "C" int EncApi_IsOpen(void) { return s_machine != nullptr; }

extern "C" void EncApi_Keys(const unsigned char *codes, int count) {
    if (!s_machine) return;
    std::vector<uint8_t> down(codes, codes + (count > 0 ? count : 0));
    s_machine->SetKeysDown(down);
}

extern "C" void EncApi_Frame(void) {
    if (!s_machine) return;
    s_atPrompt = false;
    s_machine->Frame();
}

extern "C" void EncApi_KeepProgress(void) {
    if (!s_port) return;
    switch (s_port->module) {
    case Encounter::MODULE_GAME:
        if (!s_atPrompt) return;
        s_progress.lang = s_lang;
        s_progress.build = s_build;
        {
            std::lock_guard<std::mutex> l(s_port->psgLock);
            memcpy(s_progress.psg, s_port->psgRegs, sizeof s_progress.psg);
        }
        s_progress.mem.assign(s_machine->mem, s_machine->mem + sizeof s_machine->mem);
        return;
    case Encounter::MODULE_KING:
        return;                        // inside a command: the prompt's progress stands
    default:
        if (!s_progress.mem.empty()) s_progress = Progress();   // his splash, intro or outro: no game under way
        return;
    }
}

extern "C" int EncApi_HasProgress(void) { return s_progress.mem.empty() ? 0 : 1; }

// The file: "ENCPROG1", the language (2 bytes), the build (4, little-endian), the AY's 16 registers, the 64 KB
extern "C" int EncApi_SaveProgress(const char *path) {
    if (!path || !path[0]) return 0;
    if (s_progress.mem.size() != 65536) {
        remove(path);
        return 0;
    }
    FILE *f = fopen(path, "wb");
    if (!f) return 0;
    uint8_t head[8 + 2 + 4 + 16];
    memcpy(head, kProgressMagic, 8);
    head[8] = s_progress.lang.size() > 0 ? (uint8_t)s_progress.lang[0] : 0;
    head[9] = s_progress.lang.size() > 1 ? (uint8_t)s_progress.lang[1] : 0;
    for (int i = 0; i < 4; i++) head[10 + i] = (uint8_t)(s_progress.build >> (8 * i));
    memcpy(head + 14, s_progress.psg, 16);
    const bool ok = fwrite(head, 1, sizeof head, f) == sizeof head &&
                    fwrite(s_progress.mem.data(), 1, s_progress.mem.size(), f) == s_progress.mem.size();
    if (fclose(f) != 0 || !ok) {
        remove(path);
        return 0;
    }
    return 1;
}

extern "C" int EncApi_LoadProgress(const char *path) {
    {
        std::lock_guard<std::mutex> l(s_audioLock);
        CloseLocked();
    }
    s_progress = Progress();
    std::vector<uint8_t> d;
    if (!path || !ReadFile(path, d)) return 0;
    if (d.size() != 8 + 2 + 4 + 16 + 65536 || memcmp(d.data(), kProgressMagic, 8) != 0) {
        fprintf(stderr, "Encounter: %s is not a progress of the game's\n", path);
        return 0;
    }
    Progress p;
    p.lang.assign((const char *)&d[8], 2);
    for (int i = 0; i < 4; i++) p.build |= (uint32_t)d[10 + i] << (8 * i);
    memcpy(p.psg, &d[14], 16);
    p.mem.assign(d.begin() + 30, d.end());
    s_progress = p;
    return 1;
}

extern "C" void EncApi_ForgetProgress(void) {
    {
        std::lock_guard<std::mutex> l(s_audioLock);
        CloseLocked();
    }
    s_progress = Progress();
}

extern "C" const unsigned char *EncApi_Pixels(void) { return s_machine ? s_machine->screen.pixels : nullptr; }

extern "C" unsigned int EncApi_Colour(int index) { return Encounter::kPalette[index & 7]; }

extern "C" int EncApi_Module(void) { return s_port ? s_port->module : -1; }

extern "C" void EncApi_Close(void) {
    std::lock_guard<std::mutex> l(s_audioLock);
    CloseLocked();
}

extern "C" int EncApi_Audio(short *out, int samples, int rate) {
    if (!out || samples <= 0) return 0;
    std::lock_guard<std::mutex> l(s_audioLock);
    if (!s_port) {
        memset(out, 0, sizeof(short) * (size_t)samples);
        return samples;
    }
    return s_port->AudioRender(out, samples, rate);
}

extern "C" void EncApi_AudioGain(float gain) {
    std::lock_guard<std::mutex> l(s_audioLock);
    if (s_port) s_port->audioGain = gain;
}

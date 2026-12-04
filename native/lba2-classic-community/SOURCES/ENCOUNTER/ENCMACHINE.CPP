// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The port's core: see ENCMACHINE.H.
#include "ENCMACHINE.H"
#include <cstdio>
#include <cstdlib>
#include <cstring>

namespace Encounter {

static bool ReadWhole(const std::string &path, std::vector<uint8_t> &out) {
    FILE *f = fopen(path.c_str(), "rb");
    if (!f) return false;
    fseek(f, 0, SEEK_END);
    const long n = ftell(f);
    fseek(f, 0, SEEK_SET);
    out.resize(n > 0 ? (size_t)n : 0);
    const size_t got = n > 0 ? fread(out.data(), 1, (size_t)n, f) : 0;
    fclose(f);
    return got == out.size();
}

static std::string Trim(const std::string &s) {
    size_t a = 0, b = s.size();
    while (a < b && (s[a] == ' ' || s[a] == '\t')) a++;
    while (b > a && (s[b - 1] == ' ' || s[b - 1] == '\t' || s[b - 1] == '\r' || s[b - 1] == '\n')) b--;
    return s.substr(a, b - a);
}

bool Machine::Open(const std::string &rootDir, const std::string &language) {
    root = rootDir;
    lang = language;
    memset(mem, 0, sizeof mem);
    syms.clear();
    labels.clear();
    files.clear();
    screen.Reset();

    // The disk's files in index order, from the language's floppybuilderscript.txt ("AddFile ..\build\files\x.hir")
    FILE *f = fopen((root + "/" + lang + "/floppybuilderscript.txt").c_str(), "r");
    if (!f) return false;
    char line[1024];
    while (fgets(line, sizeof line, f)) {
        std::string s = Trim(line);
        if (s.compare(0, 7, "AddFile") != 0) continue;
        s = Trim(s.substr(7));
        const size_t semi = s.find(';');
        if (semi != std::string::npos) s = Trim(s.substr(0, semi));
        const size_t slash = s.find_last_of("\\/");
        const std::string name = slash == std::string::npos ? s : s.substr(slash + 1);
        // Programs are per language; the other files too when the language has its own copy, else the shared one
        const bool program = name.size() > 2 && name.compare(name.size() - 2, 2, ".o") == 0;
        std::string path = program ? root + "/" + lang + "/" + name : root + "/" + lang + "/files/" + name;
        if (!program) {
            if (FILE *probe = fopen(path.c_str(), "rb")) fclose(probe);
            else path = root + "/files/" + name;
        }
        files.push_back(path);
    }
    fclose(f);

    // The loader's defines (file indexes, sizes) from floppy_description.h
    defines.clear();
    if (FILE *d = fopen((root + "/" + lang + "/floppy_description.h").c_str(), "r")) {
        char def[512];
        while (fgets(def, sizeof def, d)) {
            char name[256], value[64];
            if (sscanf(def, "#define %255s %63s", name, value) != 2) continue;
            if (value[0] == '$') defines[name] = (int)strtol(value + 1, nullptr, 16);
            else defines[name] = (int)strtol(value, nullptr, 10);
        }
        fclose(d);
    }
    return LoadSymbols("symbols_Loader") && LoadSymbols("symbols_Kernel");
}

int Machine::Def(const char *name) const {
    auto it = defines.find(name);
    return it == defines.end() ? -1 : it->second;
}

bool Machine::LoadSymbols(const char *file) {
    FILE *f = fopen((root + "/" + lang + "/" + file).c_str(), "r");
    if (!f) return false;
    char line[512];
    while (fgets(line, sizeof line, f)) {
        unsigned addr;
        char name[256];
        if (sscanf(line, "%x %255s", &addr, name) != 2) continue;
        syms[name] = (uint16_t)addr;           // a module's map loaded later wins: its labels are the live ones
        labels[(uint16_t)addr] = name;
    }
    fclose(f);
    return true;
}

void Machine::ClearSymbols() {
    syms.clear();
    labels.clear();
}

uint16_t Machine::Sym(const char *name) const {
    auto it = syms.find(name);
    return it == syms.end() ? 0 : it->second;
}

bool Machine::HasSym(const char *name) const { return syms.count(name) != 0; }

const std::string *Machine::SymAt(uint16_t addr) const {
    auto it = labels.find(addr);
    return it == labels.end() ? nullptr : &it->second;
}

int Machine::FileSize(int index) const {
    if (index < 0 || index >= (int)files.size()) return 0;
    FILE *f = fopen(files[index].c_str(), "rb");
    if (!f) return 0;
    fseek(f, 0, SEEK_END);
    const long n = ftell(f);
    fclose(f);
    return (int)n;
}

bool Machine::LoadFileAt(int index, uint16_t addr) {
    if (index < 0 || index >= (int)files.size()) return false;
    std::vector<uint8_t> data;
    if (!ReadWhole(files[index], data)) return false;
    for (size_t i = 0; i < data.size(); i++) mem[(uint16_t)(addr + i)] = data[i];
    return true;
}

bool Machine::LoadProgram(const char *name, uint16_t addr) {
    std::vector<uint8_t> data;
    if (!ReadWhole(root + "/" + lang + "/" + name, data)) return false;
    for (size_t i = 0; i < data.size(); i++) mem[(uint16_t)(addr + i)] = data[i];
    return true;
}

// --- keyboard --------------------------------------------------------------------------------------
// keyboard.s ReadKeyboard: row x of _KeyBank has bit y set while the key tab_ascii[x*8+y] is down.
void Machine::ReadKeyboardMatrix() {
    const uint16_t bank = Sym("_KeyBank"), table = Sym("_KeyboardASCIIMapping");
    if (!bank || !table) return;
    std::vector<uint8_t> down;
    { std::lock_guard<std::mutex> l(keyLock); down = keysDown; }
    for (int x = 0; x < 8; x++) {
        uint8_t row = 0;
        for (int y = 0; y < 8; y++) {
            const uint8_t code = mem[(uint16_t)(table + x * 8 + y)];
            if (!code) continue;
            for (uint8_t k : down) if (k == code) { row |= (uint8_t)(1 << y); break; }
        }
        mem[(uint16_t)(bank + x)] = row;
    }
}

// --- frames ----------------------------------------------------------------------------------------
void Machine::Start(std::function<void()> entry) {
    Stop();
    stopping = false;
    gameTurn = false;
    gameRunning = true;
    game = std::thread([this, entry]() {
        {
            std::unique_lock<std::mutex> l(lock);
            cv.wait(l, [this] { return gameTurn; });
        }
        try {
            if (!stopping) entry();
        } catch (const StopGame &) {
        }
        std::lock_guard<std::mutex> l(lock);
        gameRunning = false;
        gameTurn = false;
        cv.notify_all();
    });
}

void Machine::WaitIRQ() {
    std::unique_lock<std::mutex> l(lock);
    gameTurn = false;
    cv.notify_all();
    cv.wait(l, [this] { return gameTurn; });
    if (stopping) throw StopGame();
}

void Machine::Frame() {
    // The interrupt's 50 Hz duties (the keyboard scan among them), while the game thread is held at its wait
    vbl++;
    for (auto &duty : irq50) duty();

    std::unique_lock<std::mutex> l(lock);
    if (gameRunning) {
        gameTurn = true;
        cv.notify_all();
        cv.wait(l, [this] { return !gameTurn; });
    }
    l.unlock();
    screen.Render(mem);
}

void Machine::Stop() {
    if (!game.joinable()) return;
    {
        std::lock_guard<std::mutex> l(lock);
        stopping = true;
        gameTurn = true;
        cv.notify_all();
    }
    game.join();
    gameRunning = false;
}

}

/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 * The PC around the translated program: see POPMACHINE.H. Every rule here is the reference runner's (the original
 * program run on an emulated CPU, for testing), so that the two can be compared event by event. */
#include "POPMACHINE.H"

#include <algorithm>
#include <cstdarg>
#include <cstring>

namespace Popcorn {

namespace {

const uint32_t MB = 0x100000;
const uint32_t VRAM = 0xB8000;
const uint16_t BIOS_IRET_SEG = 0xF000, BIOS_IRET_OFF = 0xFF53;

uint32_t g_crcTable[256];
bool g_crcReady = false;

uint32_t Crc32(uint32_t crc, const uint8_t *p, size_t n) {
    if (!g_crcReady) {
        for (uint32_t i = 0; i < 256; i++) {
            uint32_t c = i;
            for (int k = 0; k < 8; k++) c = c & 1 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            g_crcTable[i] = c;
        }
        g_crcReady = true;
    }
    crc = ~crc;
    for (size_t i = 0; i < n; i++) crc = g_crcTable[(crc ^ p[i]) & 0xFF] ^ (crc >> 8);
    return ~crc;
}

uint16_t Rd16(const std::vector<uint8_t> &b, size_t at) { return (uint16_t)(b[at] | (b[at + 1] << 8)); }

// The BIOS tick count at time t (ns): the PIT's 1193182 Hz divided by 65536
uint32_t TicksAt(int64_t t) {
    const unsigned __int128 n = (unsigned __int128)(uint64_t)t * 1193182u;
    return (uint32_t)(n / ((unsigned __int128)65536u * 1000000000u));
}

const unsigned int RGBI[16] = {0x000000, 0x0000AA, 0x00AA00, 0x00AAAA, 0xAA0000, 0xAA00AA, 0xAA5500, 0xAAAAAA,
                               0x555555, 0x5555FF, 0x55FF55, 0x55FFFF, 0xFF5555, 0xFF55FF, 0xFFFF55, 0xFFFFFF};
}

// ---- CPU pieces that end the program ---------------------------------------------------------------------------------
void Cpu::div8(uint8_t b) {
    if (!b || ax / b > 0xFF) throw ProgramExit{-1};
    const uint16_t q = (uint16_t)(ax / b), r = (uint16_t)(ax % b);
    al = (uint8_t)q;
    ah = (uint8_t)r;
}
void Cpu::div16(uint16_t b) {
    const uint32_t n = ((uint32_t)dx << 16) | ax;
    if (!b || n / b > 0xFFFF) throw ProgramExit{-1};
    ax = (uint16_t)(n / b);
    dx = (uint16_t)(n % b);
}
void Cpu::idiv16(uint16_t b) {
    const int32_t n = (int32_t)(((uint32_t)dx << 16) | ax);
    const int16_t d = (int16_t)b;
    if (!d) throw ProgramExit{-1};
    const int32_t q = n / d, r = n % d;
    if (q > 32767 || q < -32768) throw ProgramExit{-1};
    ax = (uint16_t)q;
    dx = (uint16_t)r;
}

// ---- loading --------------------------------------------------------------------------------------------------------
Machine::Machine() : mem(MB + 16, 0) { ram = mem.data(); }

Machine::~Machine() {
    Stop();
    for (FILE *f : files)
        if (f) fclose(f);
}

bool Machine::Load(const std::vector<uint8_t> &exe) {
    if (exe.size() != 145606 || exe[0] != 'M' || exe[1] != 'Z') return false;
    const uint16_t cblp = Rd16(exe, 2), cp = Rd16(exe, 4), crlc = Rd16(exe, 6), hdr = Rd16(exe, 8);
    const uint16_t ssInit = Rd16(exe, 0x0E), spInit = Rd16(exe, 0x10), ipInit = Rd16(exe, 0x14), csInit = Rd16(exe, 0x16);
    const uint16_t lfarlc = Rd16(exe, 0x18);
    if (ipInit != 0x0113 || csInit != 0x1DAA || ssInit != 0x1D8A) return false;
    const size_t size = (size_t)(cp - 1) * 512 + (cblp ? cblp : 512);
    imageLen = (uint32_t)(size - hdr * 16);
    std::fill(mem.begin(), mem.end(), 0);
    memcpy(ram + LOAD_SEG * 16, exe.data() + hdr * 16, imageLen);
    for (uint16_t i = 0; i < crlc; i++) {
        const uint16_t off = Rd16(exe, lfarlc + 4 * i), seg = Rd16(exe, lfarlc + 4 * i + 2);
        const uint32_t a = LOAD_SEG * 16 + seg * 16u + off;
        const uint16_t v = (uint16_t)(ram[a] | (ram[a + 1] << 8));
        ram[a] = (uint8_t)(v + LOAD_SEG);
        ram[a + 1] = (uint8_t)((v + LOAD_SEG) >> 8);
    }
    // The PSP: int 20h, the top of memory, the environment, an empty command tail
    uint8_t *psp = ram + PSP_SEG * 16;
    psp[0] = 0xCD;
    psp[1] = 0x20;
    psp[2] = 0x00;
    psp[3] = 0xA0;
    psp[0x2C] = 0x00;
    psp[0x2D] = 0x07;
    psp[0x80] = 0;
    psp[0x81] = 0x0D;
    static const char env[] = "PATH=C:\\\0\0\x01\0C:\\POPCORN.EXE";
    memcpy(ram + 0x7000, env, sizeof env);
    // The BIOS's data: colour 80 x 25, the CGA's CRTC at 3D4h
    ram[0x410] = 0x21;
    ram[0x449] = 3;
    ram[0x44A] = 80;
    ram[0x463] = 0xD4;
    ram[0x464] = 0x03;
    // Every vector to an IRET of the BIOS's; INT 68h unset, as plain DOS leaves it
    ram[0xFFF53] = 0xCF;
    for (int v = 0; v < 256; v++) {
        ram[v * 4] = (uint8_t)BIOS_IRET_OFF;
        ram[v * 4 + 1] = (uint8_t)(BIOS_IRET_OFF >> 8);
        ram[v * 4 + 2] = (uint8_t)BIOS_IRET_SEG;
        ram[v * 4 + 3] = (uint8_t)(BIOS_IRET_SEG >> 8);
    }
    memset(ram + 0x68 * 4, 0, 4);
    ss = (uint16_t)(ssInit + LOAD_SEG);
    sp = spInit;
    ds = es = PSP_SEG;
    setFlagsWord(0x0202);
    t = 0;
    SetTicks();
    videoMode = 3;
    modeReg = 0;
    colourReg = 0x30;
    return true;
}

void Machine::SetScoreFiles(const std::string &keep, const std::string &original) {
    scoreKeep = keep;
    scoreOriginal = original;
}

uint32_t Machine::MemoryCrc() const {
    const uint32_t img = LOAD_SEG * 16, stk = STACK_SEG * 16;
    uint32_t c = Crc32(0, ram + img, stk - img);
    c = Crc32(c, ram + stk + 0x200, img + imageLen - stk - 0x200);
    return Crc32(c, ram + VRAM, 0x4000);
}

void Machine::Log(const char *kind, uint16_t pc, const char *fmt, ...) {
    if (!trace) return;
    char detail[256] = "";
    if (fmt) {
        va_list ap;
        va_start(ap, fmt);
        vsnprintf(detail, sizeof detail, fmt, ap);
        va_end(ap);
    }
    fprintf(trace, "%lld %s %04X %s %08X\n", (long long)t, kind, pc, detail, MemoryCrc());
}

// ---- time -------------------------------------------------------------------------------------------------------------
void Machine::SetTicks() {
    const uint32_t ticks = TicksAt(t);
    ram[0x46C] = (uint8_t)ticks;
    ram[0x46D] = (uint8_t)(ticks >> 8);
    ram[0x46E] = (uint8_t)(ticks >> 16);
    ram[0x46F] = (uint8_t)(ticks >> 24);
}

void Machine::Advance(int64_t to) {
    if (to > t) {
        const int64_t before = t;
        t = to;
        if (!scripted)
            while (t > limit) Block();
        SetTicks();
        const int64_t crossed = t / RETRACE_PERIOD - before / RETRACE_PERIOD;
        for (int64_t k = 0; k < crossed; k++) {
            retraces++;
            if (onRetrace) onRetrace(*this, onRetraceUser);
        }
    }
    DeliverInput();
    idlePolls = 0;
    spinCount = 0;
}

// The key definition's wait for a key and the boss screen's (in a game) watch what the keyboard handler stores: a
// thousand passes are a millisecond, and the keyboard's interrupt comes in at the loop's head
void Machine::Spin(uint16_t at) {
    if (++spinCount >= 1000) {
        Log("spin", at);
        Advance(t + 1000000);
    }
    AfterService();
}

bool Machine::Int9Hooked() const {
    const uint16_t off = (uint16_t)(ram[9 * 4] | (ram[9 * 4 + 1] << 8)), seg = (uint16_t)(ram[9 * 4 + 2] | (ram[9 * 4 + 3] << 8));
    return !(seg == BIOS_IRET_SEG && off == BIOS_IRET_OFF);
}

void Machine::DeliverInput() {
    for (;;) {
        InputEvent e;
        if (scripted) {
            if (scriptAt >= script.size() || script[scriptAt].t > t) break;
            e = script[scriptAt++];
        } else {
            std::lock_guard<std::mutex> l(lock);
            if (posted.empty() || posted.front().t > t) break;
            e = posted.front();
            posted.pop_front();
        }
        if (e.kind == InputEvent::Key) {
            const uint8_t code = e.down ? e.scan : (uint8_t)(e.scan | 0x80);
            if (Int9Hooked()) irqPending.push_back(code);
            else if (e.down) keyq.push_back((uint16_t)((e.scan << 8) | e.ascii));
        } else if (e.kind == InputEvent::Mouse) {
            mouseX = e.x;
            mouseY = e.y;
            mouseButtons = e.buttons;
        } else if (e.kind == InputEvent::MouseMove) {
            mouseX = (int16_t)std::max<int>(mouseRange[0], std::min<int>(mouseRange[1], mouseX + e.x));
            mouseY = (int16_t)std::max<int>(mouseRange[2], std::min<int>(mouseRange[3], mouseY + e.y));
            mouseButtons = e.buttons;
        } else {
            stopAsked = true;
        }
    }
    if (!irqPending.empty() && ifl) irqNow = true;
}

// One keyboard interrupt, after the instruction that waited: the flags, CS and IP on the stack, the program's handler
void Machine::DeliverIrq() {
    const uint8_t code = irqPending.front();
    irqPending.pop_front();
    port60 = code;
    push16(flagsWord());
    push16(cs);
    push16(0);
    ifl = false;
    Log("irq", 0x03E7, "code=%02X", code);
    KeyboardIrq();
}

void Machine::AfterService() {
    if (stopAsked) throw Stopped();
    if (irqNow) {
        irqNow = false;
        DeliverIrq();
    }
}

// ---- ports ------------------------------------------------------------------------------------------------------------
uint8_t Machine::In8(uint16_t port, uint16_t at) {
    if (port == 0x3DA) {
        if (lastPollPc == at && lastPollT == t) {
            const int64_t start = t - t % RETRACE_PERIOD;
            Advance(t - start < RETRACE_LENGTH ? start + RETRACE_LENGTH : start + RETRACE_PERIOD);
            Log("poll", at, "vs=%d", (t % RETRACE_PERIOD) < RETRACE_LENGTH ? 1 : 0);
        }
        lastPollPc = at;
        lastPollT = t;
        const uint8_t v = (t % RETRACE_PERIOD) < RETRACE_LENGTH ? 0x09 : 0x00;
        AfterService();
        return v;
    }
    if (port == 0x60) return port60;
    if (port == 0x61) return port61;
    return 0xFF;
}

void Machine::Out8(uint16_t port, uint8_t v, uint16_t at) {
    if (port == 0x42 || port == 0x43 || port == 0x61) {
        {
            std::lock_guard<std::mutex> l(speakerLock);
            speaker.push_back(SpeakerEvent{t, port, v});
        }
        if (port == 0x61) port61 = v;
        return;
    }
    if (port == 0x3D9) {
        colourReg = v;
        Log("pal", at, "v=%d", v);
        return;
    }
    if (port == 0x3D8) {
        modeReg = v;
        Log("modereg", at, "v=%d", v);
        return;
    }
}

std::vector<SpeakerEvent> Machine::TakeSpeaker() {
    std::lock_guard<std::mutex> l(speakerLock);
    std::vector<SpeakerEvent> out;
    out.swap(speaker);
    return out;
}

// ---- interrupts -------------------------------------------------------------------------------------------------------
void Machine::Int(uint8_t n, uint16_t next) {
    switch (n) {
    case 0x21: Int21(next); break;
    case 0x10: Int10(next); break;
    case 0x16: Int16(ah, next); break;
    case 0x15:
        if (ah == 0x86) {
            const uint32_t us = ((uint32_t)cx << 16) | dx;
            Log("wait", next, "us=%u", us);
            Advance(t + (int64_t)us * 1000);
            cf = false;
        } else {
            cf = true;
        }
        break;
    case 0x33: Int33(next); break;
    default: throw ProgramExit{-2};
    }
    AfterService();
}

void Machine::Int10(uint16_t pc) {
    if (ah == 0x00) {
        videoMode = al & 0x7F;
        ram[0x449] = videoMode;
        if (!(al & 0x80)) {
            if (videoMode == 4 || videoMode == 5 || videoMode == 6) memset(ram + VRAM, 0, 0x4000);
            else
                for (int i = 0; i < 0x2000; i++) {
                    ram[VRAM + i * 2] = 0x20;
                    ram[VRAM + i * 2 + 1] = 0x07;
                }
        }
        static const uint8_t regs[7] = {0x2C, 0x28, 0x2D, 0x29, 0x2A, 0x2E, 0x1E};
        modeReg = videoMode < 7 ? regs[videoMode] : 0x29;
        colourReg = videoMode != 6 ? 0x30 : 0x3F;
        Log("mode", pc, "mode=%d", videoMode);
    } else if (ah == 0x0B) {
        if (bh == 0) colourReg = (uint8_t)((colourReg & 0xF0) | (bl & 0x1F));
        else colourReg = (uint8_t)((colourReg & 0xDF) | ((bl & 1) ? 0x20 : 0));
        Log("pal10", pc, "bh=%d bl=%d", bh, bl);
    } else if (ah == 0x0C && (videoMode == 4 || videoMode == 5)) {
        const uint16_t x = cx, y = dx;
        if (x < 320 && y < 200) {
            uint8_t &b = ram[VRAM + (y & 1) * 0x2000 + (y >> 1) * 80 + (x >> 2)];
            const int sh = 6 - 2 * (x & 3);
            const uint8_t c = (uint8_t)((al & 3) << sh);
            b = (al & 0x80) ? (uint8_t)(b ^ c) : (uint8_t)((b & ~(3 << sh)) | c);
        }
    } else if (ah == 0x0F) {
        al = videoMode;
        ah = (videoMode == 0 || videoMode == 1 || videoMode == 4 || videoMode == 5) ? 40 : 80;
        bh = 0;
    }
}

void Machine::Int16(uint8_t fn, uint16_t pc) {
    if (fn == 0x00 || fn == 0x10) {
        if (keyq.empty()) {
            if (scripted) {
                int64_t next = -1;
                for (size_t i = scriptAt; i < script.size(); i++)
                    if (script[i].kind == InputEvent::Key && script[i].down) {
                        next = script[i].t;
                        break;
                    }
                if (next < 0) throw Stopped();
                Log("keywait", pc);
                Advance(next);
            } else {
                Log("keywait", pc);
                while (keyq.empty()) {
                    Advance(limit + 1);
                    if (stopAsked) throw Stopped();
                }
            }
        }
        uint16_t k = 0;
        if (!keyq.empty()) {
            k = keyq.front();
            keyq.pop_front();
        }
        ax = k;
        Log("key", pc, "ax=%04X", k);
    } else if (fn == 0x01 || fn == 0x11) {
        if (!keyq.empty()) {
            ax = keyq.front();
            zf = false;
        } else {
            zf = true;
            if (++idlePolls >= 100000) {
                Log("idle", pc);
                Advance(t + 1000000);
            }
        }
    } else if (fn == 0x02) {
        al = 0;
    }
}

void Machine::Int33(uint16_t pc) {
    const uint16_t fn = ax;
    if (fn == 0x00) {
        ax = mousePresent ? 0xFFFF : 0;
        bx = 2;
    } else if (fn == 0x03) {
        const int16_t x = std::max(mouseRange[0], std::min(mouseRange[1], mouseX));
        const int16_t y = std::max(mouseRange[2], std::min(mouseRange[3], mouseY));
        bx = mouseButtons;
        cx = (uint16_t)x;
        dx = (uint16_t)y;
    } else if (fn == 0x04) {
        mouseX = (int16_t)cx;
        mouseY = (int16_t)dx;
    } else if (fn == 0x07) {
        mouseRange[0] = (int16_t)cx;
        mouseRange[1] = (int16_t)dx;
    } else if (fn == 0x08) {
        mouseRange[2] = (int16_t)cx;
        mouseRange[3] = (int16_t)dx;
    }
    Log("mouse", pc, "ax=%d", fn);
}

void Machine::Int21(uint16_t pc) {
    const uint8_t fn = ah;
    if (fn == 0x19) {
        al = 2;
    } else if (fn == 0x25) {
        ram[al * 4] = (uint8_t)dx;
        ram[al * 4 + 1] = (uint8_t)(dx >> 8);
        ram[al * 4 + 2] = (uint8_t)ds;
        ram[al * 4 + 3] = (uint8_t)(ds >> 8);
        Log("setvec", pc, "n=%d to=%04X:%04X", al, ds, dx);
    } else if (fn == 0x35) {
        uint16_t off = (uint16_t)(ram[al * 4] | (ram[al * 4 + 1] << 8)), seg = (uint16_t)(ram[al * 4 + 2] | (ram[al * 4 + 3] << 8));
        if (seg == BIOS_IRET_SEG && off == BIOS_IRET_OFF && al == 0x68) off = seg = 0;
        bx = off;
        es = seg;
    } else if (fn == 0x3C || fn == 0x3D) {
        std::string name;
        for (uint16_t o = dx; m8(ds, o); o++) name += (char)m8(ds, o);
        std::string base = name.substr(name.find_last_of("\\:") == std::string::npos ? 0 : name.find_last_of("\\:") + 1);
        for (char &c : base) c = (char)toupper((unsigned char)c);
        FILE *f = nullptr;
        if (base == "POPCORN.HSC" && !scoreKeep.empty()) {
            if (fn == 0x3C) f = fopen(scoreKeep.c_str(), "w+b");
            else {
                f = fopen(scoreKeep.c_str(), (al & 3) ? "r+b" : "rb");
                if (!f && !scoreOriginal.empty()) {
                    // (the first time: the shipped table copied to where the player's is kept)
                    FILE *src = fopen(scoreOriginal.c_str(), "rb");
                    if (src) {
                        std::vector<uint8_t> b(4096);
                        const size_t n = fread(b.data(), 1, b.size(), src);
                        fclose(src);
                        FILE *dst = fopen(scoreKeep.c_str(), "wb");
                        if (dst) {
                            fwrite(b.data(), 1, n, dst);
                            fclose(dst);
                        }
                        f = fopen(scoreKeep.c_str(), (al & 3) ? "r+b" : "rb");
                    }
                }
            }
        }
        if (f) {
            files.push_back(f);
            const int h = (int)files.size() + 4;
            ax = (uint16_t)h;
            cf = false;
            Log("open", pc, "name=%s h=%d create=%s", name.c_str(), h, fn == 0x3C ? "True" : "False");
        } else {
            ax = 2;
            cf = true;
            Log("open-failed", pc, "name=%s", name.c_str());
        }
    } else if (fn == 0x3E) {
        const int h = bx - 5;
        if (h >= 0 && h < (int)files.size() && files[h]) {
            fclose(files[h]);
            files[h] = nullptr;
        }
        cf = false;
    } else if (fn == 0x3F) {
        const int h = bx - 5;
        FILE *f = h >= 0 && h < (int)files.size() ? files[h] : nullptr;
        std::vector<uint8_t> b(cx);
        const size_t n = f && cx ? fread(b.data(), 1, cx, f) : 0;
        for (size_t i = 0; i < n; i++) m8(ds, (uint16_t)(dx + i)) = b[i];
        ax = (uint16_t)n;
        cf = false;
        Log("read", pc, "n=%u", (unsigned)n);
    } else if (fn == 0x40) {
        const int h = bx - 5;
        FILE *f = h >= 0 && h < (int)files.size() ? files[h] : nullptr;
        const uint16_t n = cx;
        if (f) {
            std::vector<uint8_t> b(n);
            for (uint16_t i = 0; i < n; i++) b[i] = m8(ds, (uint16_t)(dx + i));
            fwrite(b.data(), 1, n, f);
            fflush(f);
        }
        ax = n;
        cf = false;
        Log("write", pc, "n=%u", n);
    } else if (fn == 0x42) {
        const int h = bx - 5;
        FILE *f = h >= 0 && h < (int)files.size() ? files[h] : nullptr;
        long pos = 0;
        if (f) {
            fseek(f, (long)(((uint32_t)cx << 16) | dx), al == 0 ? SEEK_SET : al == 1 ? SEEK_CUR : SEEK_END);
            pos = ftell(f);
        }
        ax = (uint16_t)pos;
        dx = (uint16_t)(pos >> 16);
        cf = false;
    } else if (fn == 0x07 || fn == 0x08) {
        Int16(0, pc);
    } else if (fn == 0x09) {
        std::string s;
        for (uint16_t o = dx; m8(ds, o) != '$'; o++) s += (char)m8(ds, o);
        Log("print", pc, "text=%s", s.c_str());
    } else if (fn == 0x4C) {
        Log("exit", pc, "code=%d", al);
        throw ProgramExit{al};
    } else {
        throw ProgramExit{-3};
    }
}

void Machine::BadTarget(uint16_t target, uint16_t at) {
    if (trace) fprintf(trace, "BAD TARGET %04X at %04X\n", target, at);
    throw ProgramExit{-4};
}

void Machine::StackSlip(uint16_t at) {
    if (trace) fprintf(trace, "STACK SLIP after the call at %04X\n", at);
}

// ---- the run ----------------------------------------------------------------------------------------------------------
void Machine::RunScripted(std::vector<InputEvent> s, FILE *tr, int64_t lim) {
    script = std::move(s);
    script.push_back(InputEvent{lim, InputEvent::Stop, 0, 0, false, 0, 0, 0});
    std::stable_sort(script.begin(), script.end(), [](const InputEvent &a, const InputEvent &b) { return a.t < b.t; });
    scriptAt = 0;
    scripted = true;
    trace = tr;
    try {
        Main();
    } catch (const ProgramExit &e) {
        exitCode = e.code;
    } catch (const Stopped &) {
    }
    finished = true;
}

void Machine::Block() {
    std::unique_lock<std::mutex> l(lock);
    gameTurn = false;
    cv.notify_all();
    cv.wait(l, [this] { return gameTurn; });
    if (stopping) throw Stopped();
}

void Machine::Start() {
    Stop();
    stopping = false;
    gameTurn = false;
    finished = false;
    running = true;
    scripted = false;
    limit = 0;
    game = std::thread([this]() {
        {
            std::unique_lock<std::mutex> l(lock);
            cv.wait(l, [this] { return gameTurn; });
        }
        try {
            if (!stopping) Main();
        } catch (const ProgramExit &e) {
            exitCode = e.code;
        } catch (const Stopped &) {
        } catch (const LongJump &) {
        }
        std::lock_guard<std::mutex> l(lock);
        finished = true;
        running = false;
        gameTurn = false;
        cv.notify_all();
    });
}

void Machine::RunTo(int64_t newLimit) {
    std::unique_lock<std::mutex> l(lock);
    if (!running) return;
    if (newLimit > limit) limit = newLimit;
    gameTurn = true;
    cv.notify_all();
    cv.wait(l, [this] { return !gameTurn; });
}

void Machine::Post(const InputEvent &e) {
    std::lock_guard<std::mutex> l(lock);
    InputEvent p = e;
    p.t = std::max<int64_t>(p.t, t);
    posted.push_back(p);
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
    running = false;
}

// ---- the screen -------------------------------------------------------------------------------------------------------
unsigned int Machine::Colour(int index) { return RGBI[index & 15]; }

int Machine::Screen(uint8_t *out, const uint8_t *font) const {
    const uint8_t *vram = ram + VRAM;
    if (modeReg & 0x02) {
        if (modeReg & 0x10) {   // 640 x 200, two colours
            const uint8_t fg = colourReg & 0x0F;
            for (int y = 0; y < 200; y++) {
                const uint8_t *line = vram + (y & 1) * 0x2000 + (y >> 1) * 80;
                for (int xb = 0; xb < 80; xb++)
                    for (int k = 0; k < 8; k++) out[y * 640 + xb * 8 + k] = (line[xb] & (0x80 >> k)) ? fg : 0;
            }
            return 640;
        }
        // 320 x 200, four colours: the background, then cyan, red and white (mode 5's black-and-white bit), cyan,
        // magenta and white (palette 1) or green, red and brown (palette 0), each bright with the intensity bit
        const int hi = colourReg & 0x10 ? 8 : 0;
        uint8_t pal[4] = {(uint8_t)(colourReg & 0x0F), 0, 0, 0};
        static const uint8_t sets[3][3] = {{3, 4, 7}, {3, 5, 7}, {2, 4, 6}};
        const uint8_t *set = (modeReg & 0x04) ? sets[0] : (colourReg & 0x20) ? sets[1] : sets[2];
        for (int i = 0; i < 3; i++) pal[i + 1] = (uint8_t)(set[i] + hi);
        for (int y = 0; y < 200; y++) {
            const uint8_t *line = vram + (y & 1) * 0x2000 + (y >> 1) * 80;
            for (int xb = 0; xb < 80; xb++)
                for (int k = 0; k < 4; k++) out[y * 320 + xb * 4 + k] = pal[(line[xb] >> (6 - 2 * k)) & 3];
        }
        return 320;
    }
    // Text: 25 rows of 8-line characters, each a byte and its colours (the background's top bit is blinking when the
    // mode register's blink bit is set)
    const int cols = (modeReg & 0x01) ? 80 : 40, w = cols * 8;
    for (int row = 0; row < 25; row++)
        for (int col = 0; col < cols; col++) {
            const uint8_t ch = vram[(row * cols + col) * 2], at = vram[(row * cols + col) * 2 + 1];
            const uint8_t fg = at & 0x0F, bg = (uint8_t)((at >> 4) & ((modeReg & 0x20) ? 0x07 : 0x0F));
            for (int y = 0; y < 8; y++) {
                const uint8_t bits = font ? font[ch * 8 + y] : 0;
                uint8_t *o = out + (row * 8 + y) * w + col * 8;
                for (int x = 0; x < 8; x++) o[x] = (bits & (0x80 >> x)) ? fg : bg;
            }
        }
    return w;
}

}

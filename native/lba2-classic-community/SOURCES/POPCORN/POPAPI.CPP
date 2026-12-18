/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 * The engine's interface to the port: see POPAPI.H. */
#include "POPAPI.H"
#include "POPCODE.H"
#include "POPTEXT.H"

#include <algorithm>
#include <atomic>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <cstdlib>
#include <deque>
#include <fstream>
#include <memory>
#include <mutex>
#include <sstream>
#include <string>

using namespace Popcorn;

namespace {

std::unique_ptr<Program> g_prog;
std::mutex g_progLock;               // (the audio thread's reads of g_prog against PopApi_Open and PopApi_Close)
int64_t g_limit = 0;                 // the program's time it has been run to, ns
std::atomic<int64_t> g_now{0};       // its time where it stopped, for the audio thread
int g_mouseButtons = 0;
int g_language = 1;                  // the program's own, French

// ---- the PC speaker -------------------------------------------------------------------------------------------------
// The program sounds its notes on the PIT's channel 2 in its square-wave mode (43h = B6h, the count to 42h low byte then
// high), and puts the speaker on and off with port 61h's two low bits: the gate and the speaker's data. Set to its mode,
// the channel holds its output high, a silent speaker, until its first count is loaded. The writes come stamped with the
// program's own time; the sound plays them a little behind it, so that each lands where it was made.
struct Speaker {
    std::deque<SpeakerEvent> queue;
    int64_t at = -1;                 // the program's time the sound has reached, ns
    uint32_t count = 65536;
    uint8_t low = 0, port61 = 0;
    bool highNext = false, counting = false;
    double phase = 0;                // 0-1 along one period of the square wave
    float lowpass = 0, dcIn = 0, dcOut = 0;

    void Apply(const SpeakerEvent &e) {
        if (e.port == 0x43) {
            highNext = false;
            counting = false;
        } else if (e.port == 0x42) {
            if (!highNext) low = e.value;
            else {
                count = (uint32_t)(low | (e.value << 8)) ? (uint32_t)(low | (e.value << 8)) : 65536u;
                counting = true;
            }
            highNext = !highNext;
        } else if (e.port == 0x61)
            port61 = e.value;
    }
    void Reset() {
        queue.clear();
        at = -1;
        count = 65536;
        low = port61 = 0;
        highNext = counting = false;
        phase = 0;
        lowpass = dcIn = dcOut = 0;
    }
};
Speaker g_speaker;

const int64_t SOUND_LAG = 60000000;          // ns the sound plays behind the program
const int64_t SOUND_FAR = 250000000;         // ns behind at which it catches up, what it missed dropped

}

extern "C" {

void PopApi_Language(int lang) { g_language = lang; }

int PopApi_Open(const char *exePath, const char *scoreKeep, const char *scoreOriginal) {
    PopApi_Close();
    FILE *f = exePath ? fopen(exePath, "rb") : nullptr;
    if (!f) return 0;
    std::vector<uint8_t> exe;
    uint8_t buf[16384];
    size_t n;
    while ((n = fread(buf, 1, sizeof buf, f)) > 0) exe.insert(exe.end(), buf, buf + n);
    fclose(f);
    Translate(exe, g_language);
    std::unique_ptr<Program> p(new Program());
    if (!p->Load(exe)) return 0;
    p->SetScoreFiles(scoreKeep ? scoreKeep : "", scoreOriginal ? scoreOriginal : "");
    p->Start();
    {
        std::lock_guard<std::mutex> l(g_progLock);
        g_prog = std::move(p);
        g_speaker.Reset();
    }
    g_limit = 0;
    g_now = 0;
    g_mouseButtons = 0;
    return 1;
}

int PopApi_IsOpen(void) { return g_prog != nullptr; }

void PopApi_Key(int scan, int ascii, int down) {
    if (!g_prog) return;
    InputEvent e{};
    e.t = g_limit;
    e.kind = InputEvent::Key;
    e.scan = (uint8_t)scan;
    e.ascii = (uint8_t)ascii;
    e.down = down != 0;
    g_prog->Post(e);
}

void PopApi_Mouse(int dx, int dy, int buttons) {
    if (!g_prog || (!dx && !dy && buttons == g_mouseButtons)) return;
    g_mouseButtons = buttons;
    InputEvent e{};
    e.t = g_limit;
    e.kind = InputEvent::MouseMove;
    e.x = (int16_t)dx;
    e.y = (int16_t)dy;
    e.buttons = (uint8_t)buttons;
    g_prog->Post(e);
}

void PopApi_Run(int microseconds) {
    if (!g_prog || microseconds <= 0) return;
    g_limit += (int64_t)microseconds * 1000;
    g_prog->RunTo(g_limit);
    g_now = g_prog->Now();
}

int PopApi_Script(const char *path) {
    if (!g_prog || !path) return 0;
    std::ifstream f(path);
    if (!f) return 0;
    std::vector<InputEvent> events;
    std::string line;
    while (std::getline(f, line)) {
        line = line.substr(0, line.find('#'));
        std::istringstream ls(line);
        std::string t, kind;
        if (!(ls >> t >> kind)) continue;
        InputEvent e{};
        e.t = (int64_t)std::llround(atof(t.c_str()) * 1e6);
        if (kind == "key") {
            std::string scan, dir, ascii = "0";
            ls >> scan >> dir >> ascii;
            e.kind = InputEvent::Key;
            e.scan = (uint8_t)strtol(scan.c_str(), nullptr, 16);
            e.down = dir == "down";
            e.ascii = (uint8_t)strtol(ascii.c_str(), nullptr, 16);
        } else if (kind == "mouse") {
            int x = 0, y = 0, b = 0;
            ls >> x >> y >> b;
            e.kind = InputEvent::Mouse;
            e.x = (int16_t)x;
            e.y = (int16_t)y;
            e.buttons = (uint8_t)b;
        } else if (kind == "stop")
            e.kind = InputEvent::Stop;
        else
            continue;
        events.push_back(e);
    }
    std::stable_sort(events.begin(), events.end(), [](const InputEvent &a, const InputEvent &b) { return a.t < b.t; });
    for (const InputEvent &e : events) g_prog->Post(e);
    return (int)events.size();
}

int PopApi_Screen(unsigned char *out, const unsigned char *font) {
    if (!g_prog) return 0;
    // (the text screens' characters as the language needs them)
    static uint8_t langFont[256 * 8];
    static const unsigned char *madeFrom = nullptr;
    static int madeFor = -1;
    if (font && (madeFrom != font || madeFor != g_language)) {
        madeFrom = font;
        madeFor = g_language;
        if (!TranslateFont(font, langFont, g_language)) memcpy(langFont, font, sizeof langFont);
    }
    return g_prog->Screen(out, font ? langFont : nullptr);
}

unsigned int PopApi_Colour(int index) { return Machine::Colour(index); }

int PopApi_VideoMode(void) { return g_prog ? g_prog->VideoMode() : -1; }

int PopApi_Finished(void) { return g_prog ? g_prog->Finished() : 1; }

int PopApi_ExitCode(void) { return g_prog ? g_prog->ExitCode() : 0; }

long long PopApi_Time(void) { return g_prog ? (long long)g_prog->Now() : 0; }

void PopApi_Close(void) {
    std::unique_ptr<Program> p;
    {
        std::lock_guard<std::mutex> l(g_progLock);
        p = std::move(g_prog);
        g_speaker.Reset();
    }
    if (p) p->Stop();
}

int PopApi_Audio(short *out, int samples, int rate) {
    std::lock_guard<std::mutex> l(g_progLock);
    Speaker &s = g_speaker;
    if (!g_prog || rate <= 0) {
        memset(out, 0, sizeof(short) * (size_t)(samples > 0 ? samples : 0));
        return 0;
    }
    for (const SpeakerEvent &e : g_prog->TakeSpeaker()) s.queue.push_back(e);
    const int64_t now = g_now.load();
    if (s.at < 0 || s.at < now - SOUND_FAR) {
        s.at = now - SOUND_LAG;
        while (!s.queue.empty() && s.queue.front().t <= s.at) {
            s.Apply(s.queue.front());
            s.queue.pop_front();
        }
    }
    const double step = 1e9 / rate;
    const float lp = (float)(1.0 - std::exp(-2.0 * 3.14159265358979 * 7000.0 / rate)), amp = 5200.0f;
    const int OVER = 8;
    double t = (double)s.at;
    for (int i = 0; i < samples; i++, t += step) {
        while (!s.queue.empty() && (double)s.queue.front().t <= t) {
            s.Apply(s.queue.front());
            s.queue.pop_front();
        }
        // The speaker's cone: the channel's square wave while both bits are set and it counts, held out by the channel's
        // high output otherwise while the data bit is, at rest without it -- averaged over the sample, so the notes do not
        // alias
        float level;
        if ((s.port61 & 3) == 3 && s.counting) {
            const double inc = 1193182.0 / s.count / rate / OVER;
            int high = 0;
            for (int k = 0; k < OVER; k++) {
                high += s.phase < 0.5;
                s.phase += inc;
                if (s.phase >= 1.0) s.phase -= std::floor(s.phase);
            }
            level = (float)high / OVER;
        } else
            level = (s.port61 & 2) ? 1.0f : 0.0f;
        s.lowpass += lp * (level * 2.0f * amp - s.lowpass);
        const float y = s.lowpass - s.dcIn + 0.9985f * s.dcOut;
        s.dcIn = s.lowpass;
        s.dcOut = y;
        const float c = y > 32767.0f ? 32767.0f : y < -32768.0f ? -32768.0f : y;
        out[i] = (short)c;
    }
    s.at = (int64_t)t;
    if (s.at > now) s.at = now;      // (the program stopped -- the window out of focus -- the sound waits for it)
    return samples;
}

}

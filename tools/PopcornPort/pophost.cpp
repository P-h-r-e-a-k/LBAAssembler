// Popcorn port test: runs the translated program under a reference-runner script and writes the same trace.txt
//   pophost <POPCORN.EXE> <out_dir> [--script file] [--ms N] [--nomouse] [--every N] [--lang N] [--font file]
//   --lang: the engine's language (POPTEXT.H; 1, French, the original); --font: 256 x 8 bytes for the text screens' frames
#include "POPCODE.H"
#include "POPTEXT.H"

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <sstream>
#include <string>
#include <vector>

using namespace Popcorn;

static std::string g_frames;
static int g_every = 0;
static uint8_t g_font[256 * 8];
static bool g_haveFont = false;

static void SavePpm(Machine &m, const std::string &path) {
    static uint8_t px[640 * 200];
    const int w = m.Screen(px, g_haveFont ? g_font : nullptr);
    FILE *f = fopen(path.c_str(), "wb");
    if (!f) return;
    fprintf(f, "P6 %d 200 255\n", w);
    for (int i = 0; i < w * 200; i++) {
        const unsigned c = Machine::Colour(px[i]);
        const uint8_t rgb[3] = {(uint8_t)(c >> 16), (uint8_t)(c >> 8), (uint8_t)c};
        fwrite(rgb, 1, 3, f);
    }
    fclose(f);
}

static void OnRetrace(Machine &m, void *) {
    if (g_every && m.retraces % g_every == 0) {
        char name[64];
        snprintf(name, sizeof name, "/f%06lld.ppm", (long long)m.retraces);
        SavePpm(m, g_frames + name);
    }
}

int main(int argc, char **argv) {
    if (argc < 3) {
        fprintf(stderr, "pophost <POPCORN.EXE> <out_dir> [--script f] [--ms N] [--nomouse] [--every N]\n");
        return 2;
    }
    const std::string exePath = argv[1], out = argv[2];
    std::string scriptPath;
    double ms = 5000;
    bool mouse = true;
    int lang = 1;
    for (int i = 3; i < argc; i++) {
        if (!strcmp(argv[i], "--script") && i + 1 < argc) scriptPath = argv[++i];
        else if (!strcmp(argv[i], "--ms") && i + 1 < argc) ms = atof(argv[++i]);
        else if (!strcmp(argv[i], "--nomouse")) mouse = false;
        else if (!strcmp(argv[i], "--every") && i + 1 < argc) g_every = atoi(argv[++i]);
        else if (!strcmp(argv[i], "--lang") && i + 1 < argc) lang = atoi(argv[++i]);
        else if (!strcmp(argv[i], "--font") && i + 1 < argc) {
            FILE *ff = fopen(argv[++i], "rb");
            g_haveFont = ff && fread(g_font, 1, sizeof g_font, ff) == sizeof g_font;
            if (ff) fclose(ff);
        }
    }
    std::ifstream in(exePath, std::ios::binary);
    std::vector<uint8_t> exe((std::istreambuf_iterator<char>(in)), std::istreambuf_iterator<char>());
    if (lang != 1 && !Translate(exe, lang)) fprintf(stderr, "no language %d: French\n", lang);
    if (g_haveFont) {
        static uint8_t f[256 * 8];
        if (TranslateFont(g_font, f, lang)) memcpy(g_font, f, sizeof f);
    }
    static Program p;
    if (!p.Load(exe)) {
        fprintf(stderr, "not the 1997 POPCORN.EXE\n");
        return 1;
    }
    std::string dir = exePath.substr(0, exePath.find_last_of("\\/") + 1);
    p.SetScoreFiles(out + "/files/POPCORN.HSC", dir + "POPCORN.HSC");
    p.mousePresent = mouse;
    std::vector<InputEvent> script;
    if (!scriptPath.empty()) {
        std::ifstream sf(scriptPath);
        std::string line;
        while (std::getline(sf, line)) {
            line = line.substr(0, line.find('#'));
            std::istringstream ls(line);
            std::string t, kind;
            if (!(ls >> t >> kind)) continue;
            InputEvent e{};
            e.t = llround(atof(t.c_str()) * 1e6);
            if (kind == "key") {
                std::string scan, dir_, ascii = "0";
                ls >> scan >> dir_;
                ls >> ascii;
                e.kind = InputEvent::Key;
                e.scan = (uint8_t)strtol(scan.c_str(), nullptr, 16);
                e.down = dir_ == "down";
                e.ascii = (uint8_t)strtol(ascii.c_str(), nullptr, 16);
            } else if (kind == "mouse") {
                int x, y, b;
                ls >> x >> y >> b;
                e.kind = InputEvent::Mouse;
                e.x = (int16_t)x;
                e.y = (int16_t)y;
                e.buttons = (uint8_t)b;
            } else if (kind == "stop") {
                e.kind = InputEvent::Stop;
            } else continue;
            script.push_back(e);
        }
    }
    g_frames = out + "/frames";
    if (g_every) p.onRetrace = OnRetrace;
    FILE *trace = fopen((out + "/trace.txt").c_str(), "wb");
    if (getenv("POPHOST_UNBUFFERED")) setvbuf(trace, nullptr, _IONBF, 0);
    p.RunScripted(script, trace, llround(ms * 1e6));
    fclose(trace);
    if (g_every) SavePpm(p, g_frames + "/last.ppm");
    printf("stopped t=%.1f ms retraces %lld\n", p.Now() / 1e6, (long long)p.retraces);
    return 0;
}

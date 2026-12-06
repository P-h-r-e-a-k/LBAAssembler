// ARCHOST: an arcade game run on its own, without the engine -- for its tests. Not part of the game's build (HOST/build_host.sh).
//
//   archost <game: 2 maze, 3 shooter, 4 mine, 5 wack> <ARCADE data folder> <out folder> <frames> [<input script>] [<shots>]
//
// The input script: a line "<frame> <buttons>" holds those buttons from that frame on (UP DOWN LEFT RIGHT FIRE START, or - for none);
// '#' starts a comment. Shots: frame numbers with commas ("60,300,900"), or "every:<n>". Each shot is <out>/f<frame>.png at twice the
// game's size; the sound of the whole run is <out>/audio.wav (mono, 44100); the high scores go in <out>/scores.txt.
// The game's language: ARCHOST_LANG (0 English, 1 French, 2 German, 3 Spanish, 4 Italian, 5 Portuguese; 0 when not set).
#define STB_IMAGE_WRITE_IMPLEMENTATION
#include "../../../LIB386/FILEIO/stb_image_write.h"

#include "../ARCGAME.H"

#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <map>
#include <set>
#include <sstream>
#include <string>
#include <vector>

static unsigned ParseButtons(std::istringstream &in) {
    unsigned b = 0;
    std::string t;
    while (in >> t) {
        if (t[0] == '#') break;
        if (t == "UP") b |= ARC_BTN_UP;
        else if (t == "DOWN") b |= ARC_BTN_DOWN;
        else if (t == "LEFT") b |= ARC_BTN_LEFT;
        else if (t == "RIGHT") b |= ARC_BTN_RIGHT;
        else if (t == "FIRE") b |= ARC_BTN_FIRE;
        else if (t == "START") b |= ARC_BTN_START;
    }
    return b;
}

static void WriteWav(const std::string &path, const std::vector<short> &pcm, int rate) {
    FILE *f = fopen(path.c_str(), "wb");
    if (!f) return;
    const unsigned data = (unsigned)pcm.size() * 2, riff = 36 + data, fmt = 16, byteRate = (unsigned)rate * 2;
    const unsigned short pcmTag = 1, channels = 1, align = 2, bits = 16;
    fwrite("RIFF", 1, 4, f), fwrite(&riff, 4, 1, f), fwrite("WAVEfmt ", 1, 8, f), fwrite(&fmt, 4, 1, f);
    fwrite(&pcmTag, 2, 1, f), fwrite(&channels, 2, 1, f), fwrite(&rate, 4, 1, f), fwrite(&byteRate, 4, 1, f);
    fwrite(&align, 2, 1, f), fwrite(&bits, 2, 1, f), fwrite("data", 1, 4, f), fwrite(&data, 4, 1, f);
    fwrite(pcm.data(), 2, pcm.size(), f);
    fclose(f);
}

int main(int argc, char **argv) {
    if (argc < 5) {
        fprintf(stderr, "archost <game> <ARCADE folder> <out folder> <frames> [<input script>] [<shots>]\n");
        return 2;
    }
    const int game = atoi(argv[1]), frames = atoi(argv[4]);
    const std::string data = argv[2], out = argv[3];
    std::map<int, unsigned> script;
    if (argc > 5 && strcmp(argv[5], "-") != 0) {
        std::ifstream f(argv[5]);
        std::string line;
        while (std::getline(f, line)) {
            std::istringstream in(line);
            int at;
            if (line.empty() || line[0] == '#' || !(in >> at)) continue;
            script[at] = ParseButtons(in);
        }
    }
    std::set<int> shots;
    int every = 0;
    if (argc > 6) {
        std::string s = argv[6];
        if (s.rfind("every:", 0) == 0) every = atoi(s.c_str() + 6);
        else {
            std::istringstream in(s);
            std::string n;
            while (std::getline(in, n, ',')) shots.insert(atoi(n.c_str()));
        }
    }
    const char *lang = getenv("ARCHOST_LANG");
    if (!ArcGame_Open(game, data.c_str(), (out + "/scores.txt").c_str(), lang ? atoi(lang) : 0)) {
        fprintf(stderr, "game %d: its data isn't in %s\n", game, data.c_str());
        return 1;
    }
    const int w = ArcGame_Width(), h = ArcGame_Height(), rate = 44100;
    printf("%s -- %s: %dx%d\n", ArcGame_Title(), ArcGame_Byline(), w, h);
    std::vector<short> pcm;
    unsigned held = 0;
    for (int f = 0; f < frames; f++) {
        auto it = script.find(f);
        if (it != script.end()) held = it->second;
        ArcGame_Frame(held);
        // (a 60th of a second of sound, as the mixer would pull it)
        const size_t at = pcm.size(), n = (size_t)(rate * (f + 1) / 60 - rate * f / 60);
        pcm.resize(at + n);
        ArcGame_Audio(&pcm[at], (int)n, rate);
        if (shots.count(f) || (every > 0 && f % every == 0)) {
            const unsigned char *px = ArcGame_Pixels(), *pal = ArcGame_Palette();
            std::vector<unsigned char> rgb((size_t)w * 2 * h * 2 * 3);
            for (int y = 0; y < h * 2; y++)
                for (int x = 0; x < w * 2; x++) {
                    const unsigned char c = px[(y / 2) * w + x / 2];
                    memcpy(&rgb[((size_t)y * w * 2 + x) * 3], &pal[c * 3], 3);
                }
            char name[64];
            snprintf(name, sizeof name, "/f%05d.png", f);
            stbi_write_png((out + name).c_str(), w * 2, h * 2, 3, rgb.data(), w * 2 * 3);
        }
    }
    WriteWav(out + "/audio.wav", pcm, rate);
    int peak = 0;
    for (short s : pcm) peak = abs(s) > peak ? abs(s) : peak;
    printf("%d frames, sound peak %d\n", frames, peak);
    ArcGame_Close();
    return 0;
}

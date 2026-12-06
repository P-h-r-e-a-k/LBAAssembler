// ARCKIT: see ARCKIT.H.
#include "ARCKIT.H"

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <sstream>

namespace ArcKit {

// ---- the screen ----------------------------------------------------------------------------------------------------------------
void Screen::Fill(int x, int y, int fw, int fh, uint8_t c) {
    const int x0 = std::max(0, x), y0 = std::max(0, y), x1 = std::min(w, x + fw), y1 = std::min(h, y + fh);
    for (int yy = y0; yy < y1; yy++) std::memset(&px[(size_t)yy * w + x0], c, (size_t)std::max(0, x1 - x0));
}

void Screen::Box(int x, int y, int bw, int bh, uint8_t c) {
    Fill(x, y, bw, 1, c);
    Fill(x, y + bh - 1, bw, 1, c);
    Fill(x, y, 1, bh, c);
    Fill(x + bw - 1, y, 1, bh, c);
}

void Screen::Line(int x0, int y0, int x1, int y1, uint8_t c) {
    const int dx = std::abs(x1 - x0), sx = x0 < x1 ? 1 : -1, dy = -std::abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
    int err = dx + dy;
    for (;;) {
        Pixel(x0, y0, c);
        if (x0 == x1 && y0 == y1) break;
        const int e2 = 2 * err;
        if (e2 >= dy) err += dy, x0 += sx;
        if (e2 <= dx) err += dx, y0 += sy;
    }
}

void Screen::Circle(int cx, int cy, int r, uint8_t c, bool filled) {
    for (int y = -r; y <= r; y++)
        for (int x = -r; x <= r; x++) {
            const int d = x * x + y * y;
            if (d > r * r + r) continue;
            if (!filled && d < (r - 1) * (r - 1) + (r - 1)) continue;
            Pixel(cx + x, cy + y, c);
        }
}

void Screen::Draw(const Sprite &s, int x, int y, bool flipX, const uint8_t *remap, int solid) {
    const int left = x - s.ox, top = y - s.oy;
    for (int sy = 0; sy < s.h; sy++) {
        const int py = top + sy;
        if (py < 0 || py >= h) continue;
        for (int sx = 0; sx < s.w; sx++) {
            const int px_ = left + sx;
            if (px_ < 0 || px_ >= w) continue;
            uint8_t c = s.px[(size_t)sy * s.w + (flipX ? s.w - 1 - sx : sx)];
            if (!c) continue;
            if (solid >= 0) c = (uint8_t)solid;
            else if (remap) c = remap[c];
            px[(size_t)py * w + px_] = c;
        }
    }
}

// ---- the sprites -----------------------------------------------------------------------------------------------------------------
bool Sheet::Load(const std::string &path) {
    std::ifstream f(path, std::ios::binary);
    if (!f) return false;
    std::vector<uint8_t> d((std::istreambuf_iterator<char>(f)), std::istreambuf_iterator<char>());
    if (d.size() < 8 + 2 + 768 || std::memcmp(d.data(), "LBRASPR1", 8) != 0) return false;
    size_t at = 8;
    auto u16 = [&]() { const int v = d[at] | (d[at + 1] << 8); at += 2; return v; };
    auto s16 = [&]() { return (int)(int16_t)u16(); };
    const int count = u16();
    std::memcpy(pal, &d[at], 768);
    at += 768;
    sprites.clear();
    for (int i = 0; i < count; i++) {
        if (at + 8 > d.size()) return false;
        Sprite s;
        s.w = u16();
        s.h = u16();
        s.ox = s16();
        s.oy = s16();
        const size_t n = (size_t)s.w * s.h;
        if (at + n > d.size()) return false;
        s.px.assign(d.begin() + (long)at, d.begin() + (long)(at + n));
        at += n;
        sprites.push_back(std::move(s));
    }
    return true;
}

uint8_t Sheet::Nearest(int r, int g, int b) const {
    int best = 1, bestD = 0x7FFFFFFF;
    for (int i = 1; i < 256; i++) {
        const int dr = pal[i * 3] - r, dg = pal[i * 3 + 1] - g, db = pal[i * 3 + 2] - b, d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
        if (d < bestD) bestD = d, best = i;
    }
    return (uint8_t)best;
}

void Sheet::Ramp(uint8_t *table, int fromRamp, int toRamp) const {
    for (int i = 0; i < 256; i++) table[i] = (uint8_t)i;
    for (int k = 0; k < 16; k++) table[fromRamp * 16 + k] = (uint8_t)(toRamp * 16 + k);
}

// ---- the font: the bezel's (ARCADE.CPP PixGlyph) and the punctuation ---------------------------------------------------------------
static const uint8_t *Glyph(char c) {
    static const uint8_t letters[26][7] = {
        {0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11}, {0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E}, {0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E},
        {0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E}, {0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F}, {0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10},
        {0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F}, {0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11}, {0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E},
        {0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C}, {0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11}, {0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F},
        {0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11}, {0x11, 0x11, 0x19, 0x15, 0x13, 0x11, 0x11}, {0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E},
        {0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10}, {0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D}, {0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11},
        {0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E}, {0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04}, {0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E},
        {0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04}, {0x11, 0x11, 0x11, 0x15, 0x15, 0x15, 0x0A}, {0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11},
        {0x11, 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04}, {0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F},
    };
    static const uint8_t digits[10][7] = {
        {0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E}, {0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E}, {0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F},
        {0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E}, {0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02}, {0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E},
        {0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E}, {0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08}, {0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E},
        {0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C},
    };
    struct P {
        char c;
        uint8_t g[7];
    };
    static const P punct[] = {
        {'.', {0, 0, 0, 0, 0, 0x0C, 0x0C}},          {',', {0, 0, 0, 0, 0x0C, 0x04, 0x08}},
        {'!', {0x04, 0x04, 0x04, 0x04, 0x04, 0, 0x04}}, {'?', {0x0E, 0x11, 0x01, 0x02, 0x04, 0, 0x04}},
        {':', {0, 0x0C, 0x0C, 0, 0x0C, 0x0C, 0}},    {';', {0, 0x0C, 0x0C, 0, 0x0C, 0x04, 0x08}},
        {'-', {0, 0, 0, 0x1F, 0, 0, 0}},             {'+', {0, 0x04, 0x04, 0x1F, 0x04, 0x04, 0}},
        {'=', {0, 0, 0x1F, 0, 0x1F, 0, 0}},          {'/', {0x01, 0x01, 0x02, 0x04, 0x08, 0x10, 0x10}},
        {'\'', {0x04, 0x04, 0x08, 0, 0, 0, 0}},      {'"', {0x0A, 0x0A, 0x14, 0, 0, 0, 0}},
        {'(', {0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02}}, {')', {0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08}},
        {'<', {0x02, 0x04, 0x08, 0x10, 0x08, 0x04, 0x02}}, {'>', {0x08, 0x04, 0x02, 0x01, 0x02, 0x04, 0x08}},
        {'*', {0, 0x15, 0x0E, 0x1F, 0x0E, 0x15, 0}}, {'#', {0x0A, 0x0A, 0x1F, 0x0A, 0x1F, 0x0A, 0x0A}},
        {'%', {0x18, 0x19, 0x02, 0x04, 0x08, 0x13, 0x03}}, {'&', {0x0C, 0x12, 0x14, 0x08, 0x15, 0x12, 0x0D}},
        {'_', {0, 0, 0, 0, 0, 0, 0x1F}},
    };
    if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
    if (c >= 'A' && c <= 'Z') return letters[c - 'A'];
    if (c >= '0' && c <= '9') return digits[c - '0'];
    for (const P &p : punct)
        if (p.c == c) return p.g;
    return nullptr;
}

int Font::Width(const std::string &text, int scale) { return text.empty() ? 0 : ((int)text.size() * 6 - 1) * scale; }

void Font::Draw(Screen &s, int x, int y, const std::string &text, uint8_t colour, int scale, int shadow) {
    for (int pass = shadow >= 0 ? 0 : 1; pass < 2; pass++) {
        const int off = pass ? 0 : scale;
        const uint8_t c = pass ? colour : (uint8_t)shadow;
        int cx = x + off;
        for (char ch : text) {
            const uint8_t *g = Glyph(ch);
            if (g)
                for (int r = 0; r < 7; r++)
                    for (int b = 0; b < 5; b++)
                        if (g[r] & (0x10 >> b)) s.Fill(cx + b * scale, y + off + r * scale, scale, scale, c);
            cx += 6 * scale;
        }
    }
}

void Font::Centre(Screen &s, int y, const std::string &text, uint8_t colour, int scale, int shadow) {
    Draw(s, (s.w - Width(text, scale)) / 2, y, text, colour, scale, shadow);
}

// ---- the sound chip ------------------------------------------------------------------------------------------------------------
float NoteHz(const char *name) {
    static const int semis[7] = {9, 11, 0, 2, 4, 5, 7}; // A B C D E F G from C
    if (!name || !name[0]) return 0;
    char l = name[0];
    if (l >= 'a' && l <= 'g') l = (char)(l - 'a' + 'A');
    if (l < 'A' || l > 'G') return 0;
    int semi = semis[l - 'A'], i = 1;
    if (name[i] == '#') semi++, i++;
    else if (name[i] == 'b') semi--, i++;
    const int octave = name[i] >= '0' && name[i] <= '9' ? name[i] - '0' : 4;
    const int midi = 12 * (octave + 1) + semi;
    return 440.0f * std::pow(2.0f, (midi - 69) / 12.0f);
}

Sound Tune(Wave wave, const char *notes, float stepMs, float vol, float duty) {
    Sound out;
    std::istringstream in(notes ? notes : "");
    std::string tok;
    while (in >> tok) {
        int steps = 1;
        const size_t colon = tok.find(':');
        if (colon != std::string::npos) steps = std::max(1, std::atoi(tok.c_str() + colon + 1)), tok = tok.substr(0, colon);
        const float ms = stepMs * steps;
        if (tok == "-") {
            out.push_back({wave, 0, 0, 0, 0, ms, duty});
            continue;
        }
        const float hz = NoteHz(tok.c_str());
        const float gap = std::min(12.0f, ms * 0.15f);
        out.push_back({wave, hz, hz, vol, vol * 0.7f, ms - gap, duty});
        out.push_back({wave, 0, 0, 0, 0, gap, duty});
    }
    return out;
}

void Synth::Play(int voice, const Sound &sound, bool loop) {
    if (voice < 0 || voice >= Voices) return;
    std::lock_guard<std::mutex> g(lock);
    Voice &v = voices[voice];
    v.sound = sound;
    v.loop = loop;
    v.on = !sound.empty();
    v.step = 0;
    v.t = 0;
}

void Synth::Stop(int voice) {
    if (voice < 0 || voice >= Voices) return;
    std::lock_guard<std::mutex> g(lock);
    voices[voice].on = false;
}

void Synth::StopAll() {
    std::lock_guard<std::mutex> g(lock);
    for (Voice &v : voices) v.on = false;
}

bool Synth::Playing(int voice) {
    if (voice < 0 || voice >= Voices) return false;
    std::lock_guard<std::mutex> g(lock);
    return voices[voice].on;
}

void Synth::Render(short *out, int samples, int rate) {
    std::lock_guard<std::mutex> g(lock);
    const double dt = 1.0 / (rate > 0 ? rate : 44100);
    for (int i = 0; i < samples; i++) {
        float mix = 0;
        for (Voice &v : voices) {
            if (!v.on) continue;
            const Tone &t = v.sound[v.step];
            const double len = t.ms / 1000.0, f = len > 0 ? v.t / len : 1;
            const double hz = t.hz0 + (t.hz1 - t.hz0) * f;
            const float vol = (float)(t.vol0 + (t.vol1 - t.vol0) * f);
            float s = 0;
            if (hz > 0 && vol > 0) {
                v.phase += hz * dt;
                v.phase -= std::floor(v.phase);
                switch (t.wave) {
                case Wave::Square: s = v.phase < t.duty ? 1.0f : -1.0f; break;
                case Wave::Triangle: s = (float)(v.phase < 0.5 ? 4 * v.phase - 1 : 3 - 4 * v.phase); break;
                case Wave::Saw: s = (float)(2 * v.phase - 1); break;
                case Wave::Noise:
                    // (a new random level hz times a second: low hz rumbles, high hz hisses)
                    v.noisePhase += hz * dt;
                    while (v.noisePhase >= 1) {
                        v.noisePhase -= 1;
                        v.noise ^= v.noise << 13;
                        v.noise ^= v.noise >> 17;
                        v.noise ^= v.noise << 5;
                        v.noiseOut = (v.noise & 0xFFFF) / 32768.0f - 1.0f;
                    }
                    s = v.noiseOut;
                    break;
                }
                mix += s * vol;
            }
            v.t += dt;
            if (v.t >= len) {
                v.t -= len;
                if (++v.step >= v.sound.size()) {
                    if (v.loop) v.step = 0;
                    else v.on = false;
                }
            }
        }
        float o = mix * volume * 0.25f; // (eight voices at once stay inside the range)
        o = o > 1 ? 1 : (o < -1 ? -1 : o);
        out[i] = (short)(o * 32000);
    }
}

// ---- the high scores --------------------------------------------------------------------------------------------------------------
// The file: one line a score, "<game> <points> <name>"; every game's in it
void Scores::Load(const std::string &path, int g) {
    file = path;
    game = g;
    table.clear();
    std::ifstream f(path);
    std::string line;
    while (std::getline(f, line)) {
        std::istringstream in(line);
        int gg = 0, pts = 0;
        std::string name;
        if (in >> gg >> pts >> name && gg == game) table.push_back({pts, name.substr(0, 3)});
    }
    std::stable_sort(table.begin(), table.end(), [](const Score &a, const Score &b) { return a.points > b.points; });
    if (table.size() > 10) table.resize(10);
    if (table.empty()) // (the cabinet's own table, as it comes from the factory)
        for (int i = 0; i < 10; i++) table.push_back({(10 - i) * 1000, i % 3 == 0 ? "TWN" : (i % 3 == 1 ? "ZOE" : "BAL")});
}

void Scores::Save() {
    if (file.empty()) return;
    std::vector<std::string> keep;
    {
        std::ifstream f(file);
        std::string line;
        while (std::getline(f, line)) {
            std::istringstream in(line);
            int gg = 0;
            if (in >> gg && gg != game) keep.push_back(line);
        }
    }
    std::ofstream f(file, std::ios::trunc);
    for (const std::string &l : keep) f << l << "\n";
    for (const Score &s : table) f << game << " " << s.points << " " << s.name << "\n";
}

bool Scores::Qualifies(int points) const { return points > 0 && (table.size() < 10 || points > table.back().points); }

void Scores::Insert(int points, const std::string &name) {
    table.push_back({points, name.substr(0, 3)});
    std::stable_sort(table.begin(), table.end(), [](const Score &a, const Score &b) { return a.points > b.points; });
    if (table.size() > 10) table.resize(10);
    Save();
}

void Initials::Begin(const std::string &start) {
    name = (start + "AAA").substr(0, 3);
    at = 0;
}

bool Initials::Tick(unsigned pressed) {
    static const char letters[] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ";
    const int n = (int)sizeof(letters) - 1;
    auto index = [&](char c) {
        for (int i = 0; i < n; i++)
            if (letters[i] == c) return i;
        return 0;
    };
    if (pressed & ARC_BTN_UP) name[at] = letters[(index(name[at]) + 1) % n];
    if (pressed & ARC_BTN_DOWN) name[at] = letters[(index(name[at]) + n - 1) % n];
    if ((pressed & ARC_BTN_LEFT) && at > 0) at--;
    if (pressed & (ARC_BTN_RIGHT | ARC_BTN_FIRE | ARC_BTN_START)) {
        if (++at >= 3) {
            at = 2;
            return true;
        }
    }
    return false;
}

} // namespace ArcKit

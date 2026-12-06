// ARCKIT: what Island CX's arcade's own games share -- the screen they draw on, their sprite sheets, the pixel font, the sound chip, the
// high-score tables, the random numbers, and the shape of a game (ArcKit::Game). C++17; the engine sees none of it (ARCGAME.H).
#ifndef ARCKIT_H
#define ARCKIT_H

#include "ARCGAME.H"

#include <algorithm>
#include <cstdint>
#include <memory>
#include <mutex>
#include <string>
#include <vector>

namespace ArcKit {

// ---- the screen: palette indices, 0 black --------------------------------------------------------------------------------------
struct Sprite {
    int w = 0, h = 0, ox = 0, oy = 0; // (ox, oy: the pixel that goes where the sprite is put)
    std::vector<uint8_t> px;          // w * h, 0 not drawn
};

class Screen {
  public:
    Screen(int w, int h) : w(w), h(h), px((size_t)w * h, 0) {}
    int w, h;
    std::vector<uint8_t> px;
    void Clear(uint8_t c) { std::fill(px.begin(), px.end(), c); }
    void Pixel(int x, int y, uint8_t c) {
        if (x >= 0 && y >= 0 && x < w && y < h) px[(size_t)y * w + x] = c;
    }
    void Fill(int x, int y, int fw, int fh, uint8_t c);
    void Box(int x, int y, int bw, int bh, uint8_t c);          // an outline one pixel wide
    void Line(int x0, int y0, int x1, int y1, uint8_t c);
    void Circle(int cx, int cy, int r, uint8_t c, bool filled);
    // A sprite with its origin at (x, y). flipX mirrors it; remap (256 entries) recolours it; solid > 0 draws every pixel of it in
    // that one colour (a flash, a shadow)
    void Draw(const Sprite &s, int x, int y, bool flipX = false, const uint8_t *remap = nullptr, int solid = -1);
};

// ---- the sprites: a sheet written by LBA Assembler (ScriptRoundTrip arcadesprites), drawn from the game's own models ---------------
class Sheet {
  public:
    bool Load(const std::string &path); // "LBRASPR1"
    const Sprite &operator[](int i) const { return sprites[(size_t)i]; }
    int Count() const { return (int)sprites.size(); }
    const uint8_t *Palette() const { return pal; }
    // the nearest of the palette's colours (0 left out)
    uint8_t Nearest(int r, int g, int b) const;
    // a table moving one ramp (16 colours) to another: the ghosts' colours
    void Ramp(uint8_t *table, int fromRamp, int toRamp) const;

  private:
    std::vector<Sprite> sprites;
    uint8_t pal[768] = {};
};

// ---- the font: the bezel's own 5 x 7 letters in 6 x 8 cells, scaled by whole pixels ---------------------------------------------
// A-Z 0-9 and . , ! ? : ; - + = / ' " ( ) < > * # % & _ and the space; lower case is drawn as upper
namespace Font {
int Width(const std::string &text, int scale = 1);
void Draw(Screen &s, int x, int y, const std::string &text, uint8_t colour, int scale = 1, int shadow = -1);
void Centre(Screen &s, int y, const std::string &text, uint8_t colour, int scale = 1, int shadow = -1);
} // namespace Font

// ---- the sound chip: eight voices of square, triangle, saw and noise, each playing one sound at a time ---------------------------
enum class Wave : uint8_t { Square, Triangle, Saw, Noise };

// one step of a sound: its wave, its pitch from hz0 to hz1, its loudness from vol0 to vol1 (0-1), for ms; duty is the square's
struct Tone {
    Wave wave = Wave::Square;
    float hz0 = 440, hz1 = 440, vol0 = 0.5f, vol1 = 0.5f, ms = 100, duty = 0.5f;
};
using Sound = std::vector<Tone>;

// A tune for one voice from notes: "C4 E4 G4 C5 - G4", '-' a rest, "C4:2" two steps long; each step stepMs; a little gap between notes
Sound Tune(Wave wave, const char *notes, float stepMs, float vol, float duty = 0.5f);
float NoteHz(const char *name); // "A4" 440, "C#5", "Bb3"

class Synth {
  public:
    static const int Voices = 8;
    void Play(int voice, const Sound &sound, bool loop = false);
    void Stop(int voice);
    void StopAll();
    bool Playing(int voice);
    void Render(short *out, int samples, int rate); // (the mixer's thread)
    float volume = 0.6f;

  private:
    struct Voice {
        Sound sound;
        bool loop = false, on = false;
        size_t step = 0;
        double t = 0, phase = 0; // (t: seconds into the step)
        uint32_t noise = 0x1234567u;
        float noiseOut = 0;
        double noisePhase = 0;
    };
    Voice voices[Voices];
    std::mutex lock;
};

// ---- the high scores: ten a game, three letters each, kept in one file for every game ------------------------------------------
struct Score {
    int points = 0;
    std::string name = "TWN";
};

class Scores {
  public:
    void Load(const std::string &file, int game);
    void Save();
    const std::vector<Score> &Table() const { return table; }
    int Best() const { return table.empty() ? 0 : table[0].points; }
    bool Qualifies(int points) const;
    void Insert(int points, const std::string &name);

  private:
    std::string file;
    int game = 0;
    std::vector<Score> table;
};

// The three letters typed on a table: up and down change the letter, right or fire the next, left back; done after the third
class Initials {
  public:
    void Begin(const std::string &start = "AAA");
    bool Tick(unsigned pressed); // (true: done)
    const std::string &Name() const { return name; }
    int Cursor() const { return at; }

  private:
    std::string name = "AAA";
    int at = 0;
};

// ---- random numbers (the same from the same seed) -------------------------------------------------------------------------------
class Rng {
  public:
    explicit Rng(uint32_t seed = 0x9E3779B9u) : s(seed ? seed : 1) {}
    uint32_t Next() {
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        return s;
    }
    int Range(int lo, int hi) { return lo + (int)(Next() % (uint32_t)(hi - lo + 1)); } // lo..hi
    bool Chance(int percent) { return (int)(Next() % 100u) < percent; }

  private:
    uint32_t s;
};

// ---- a game ------------------------------------------------------------------------------------------------------------------
struct Env {
    std::string data;   // the ARCADE folder (its sprite sheets)
    std::string scores; // the high-score file
    int language = 0;   // 0 English 1 French 2 German 3 Spanish 4 Italian 5 Portuguese
};

class Game {
  public:
    Game(int w, int h) : screen(w, h) {}
    virtual ~Game() {}
    // one 60th of a second: the buttons held now (Pressed/Held below read them); update and draw onto screen
    void Frame(unsigned buttons) {
        pressed = buttons & ~held;
        held = buttons;
        Tick();
    }
    virtual void Tick() = 0;
    virtual const uint8_t *Palette() const = 0;
    // the bezel's (upper case: A-Z 0-9 : - and the space)
    virtual const char *Title() const = 0;
    virtual const char *Byline() const = 0;
    Screen screen;
    Synth synth;

  protected:
    bool Pressed(unsigned b) const { return (pressed & b) != 0; }
    bool Held(unsigned b) const { return (held & b) != 0; }
    unsigned pressed = 0, held = 0;
};

// the games (each its own file; each returns null when its data isn't there)
std::unique_ptr<Game> MakeMaze(const Env &env);
std::unique_ptr<Game> MakeShooter(const Env &env);
std::unique_ptr<Game> MakeMine(const Env &env);
std::unique_ptr<Game> MakeWack(const Env &env);

} // namespace ArcKit

#endif

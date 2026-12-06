// ARCGAMES: the engine's door to the arcade's own games -- see ARCGAME.H.
#include "ARCGAME.H"
#include "ARCKIT.H"

#include <mutex>

static std::unique_ptr<ArcKit::Game> s_game;
static std::mutex s_gameLock; // (the mixer's thread pulls the sound while the engine's opens and closes)

int ArcGame_Open(int game, const char *dataDir, const char *scoreFile, int language) {
    ArcGame_Close();
    ArcKit::Env env;
    env.data = dataDir ? dataDir : "";
    env.scores = scoreFile ? scoreFile : "";
    env.language = language;
    std::unique_ptr<ArcKit::Game> g;
    switch (game) {
    case ARC_GAME_MAZE: g = ArcKit::MakeMaze(env); break;
    case ARC_GAME_SHOOTER: g = ArcKit::MakeShooter(env); break;
    case ARC_GAME_MINE: g = ArcKit::MakeMine(env); break;
    case ARC_GAME_WACK: g = ArcKit::MakeWack(env); break;
    default: break;
    }
    if (!g) return 0;
    std::lock_guard<std::mutex> lock(s_gameLock);
    s_game = std::move(g);
    return 1;
}

int ArcGame_IsOpen(void) { return s_game ? 1 : 0; }

void ArcGame_Close(void) {
    std::lock_guard<std::mutex> lock(s_gameLock);
    s_game.reset();
}

int ArcGame_Width(void) { return s_game ? s_game->screen.w : 0; }
int ArcGame_Height(void) { return s_game ? s_game->screen.h : 0; }

void ArcGame_Frame(unsigned buttons) {
    if (s_game) s_game->Frame(buttons);
}

const unsigned char *ArcGame_Pixels(void) { return s_game ? s_game->screen.px.data() : nullptr; }
const unsigned char *ArcGame_Palette(void) { return s_game ? s_game->Palette() : nullptr; }

void ArcGame_Audio(short *out, int samples, int rate) {
    std::lock_guard<std::mutex> lock(s_gameLock);
    if (s_game) s_game->synth.Render(out, samples, rate);
    else
        for (int i = 0; i < samples; i++) out[i] = 0;
}

const char *ArcGame_Title(void) { return s_game ? s_game->Title() : ""; }
const char *ArcGame_Byline(void) { return s_game ? s_game->Byline() : ""; }

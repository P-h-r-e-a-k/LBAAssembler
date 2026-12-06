// MAZE: Kash Gobbler -- a sphero eats every kash in the halls of the School of Magic while the school's four ghosts, each its own colour and
// its own mind, chase him. A magic ball (Twinsen's, in its four colours) turns them to soot, rimmed in kash gold, and for a while he may
// eat them; eaten, a ghost's eyes fly home to the wardrobe in the middle and it comes out again. A treasure shows twice a hall below the
// wardrobe. Four halls in turn, each its own maze and its own walls: the Great Hall, the Library, the Greenhouse, the Cellars.
//
// The ghosts: GRUMBLE (moss green) follows the sphero's every step and grows quicker as the kashes run out; LURKSY (lavender) heads for
// the crossing the sphero is coming to; SEEPY (ivory) drifts slowly straight through the walls at him; BLIPPO (crimson) wanders, and every
// few seconds vanishes and pops up somewhere else -- a sparkle shows where a second before. Now and then they all rest, each drifting to
// its own corner.
#include "ARCKIT.H"
#include "ARCSPR_MAZE.H"

#include <algorithm>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>

namespace ArcKit {
namespace {

// ---- the screen and the grid ----------------------------------------------------------------------------------------------------
constexpr int ScreenW = 228, ScreenH = 304;
constexpr int Tile = 12, Cols = 19, Rows = 21;
constexpr int MazeY = 28; // (the maze's top on the screen: the scores above it, the lives below)
constexpr int MazeH = Rows * Tile;
constexpr int Unit = 64; // (positions in 64ths of a pixel)
constexpr int TileU = Tile * Unit, MazeWU = Cols * TileU;
constexpr int Inset = 3; // (a wall's face stands this far back from the corridor's tile)

enum Dir { Right, Left, Up, Down, Still };
constexpr int DX[5] = {1, -1, 0, 0, 0}, DY[5] = {0, 0, -1, 1, 0};
Dir Opposite(Dir d) { return d == Right ? Left : d == Left ? Right : d == Up ? Down : d == Down ? Up : Still; }
int Centre(int tile) { return tile * TileU + TileU / 2; }

// ---- the four halls (19 x 21: # wall, . kash, o magic ball, = the tunnel, H the wardrobe, - its door, S the sphero's start) ----------
// The wardrobe is always walls cols 6-12 rows 8-12, its door at (9, 8); a corridor above it on row 7, below it on row 13.
struct Hall {
    const char *rows[Rows];
};

const Hall Halls[4] = {
    // the Great Hall: a colonnade between two long galleries
    {{"###################", "#o......###......o#", "#.###.#.###.#.###.#", "#.................#", "#.#.#.#.#.#.#.#.#.#",
      "#.................#", "#.###.###.###.###.#", "#...#.........#...#", "#.#.#.###-###.#.#.#", "===.#.#HHHHH#.#.===",
      "#.#.#.#HHHHH#.#.#.#", "#...#.#HHHHH#.#...#", "#.###.#######.###.#", "#.................#", "#.###.#.###.#.###.#",
      "#........S........#", "#.###.#.###.#.###.#", "#o..#.........#..o#", "#.#.###.###.###.#.#", "#.................#",
      "###################"}},
    // the Library: long shelves
    {{"###################", "#...#.........#...#", "#.#.#.#######.#.#.#", "#o#.............#o#", "#.###.#######.###.#",
      "#...#.#.....#.#...#", "###.#.#.###.#.#.###", "#...#.........#...#", "#.###.###-###.###.#", "=.....#HHHHH#.....=",
      "#.#.#.#HHHHH#.#.#.#", "#.#...#HHHHH#...#.#", "#.###.#######.###.#", "#.................#", "#.###############.#",
      "#.#......S......#.#", "#.#.###########.#.#", "#o#.............#o#", "#.###.#######.###.#", "#.................#",
      "###################"}},
    // the Greenhouse: beds of plants in rows
    {{"###################", "#.................#", "#.#######.#######.#", "#o#.....#.#.....#o#", "#.#.###.#.#.###.#.#",
      "#.#.#.........#.#.#", "#.#.#.#######.#.#.#", "#...#.........#...#", "#####.###-###.#####", "=.....#HHHHH#.....=",
      "#####.#HHHHH#.#####", "#.....#HHHHH#.....#", "#.###.#######.###.#", "#.................#", "#####.#.###.#.#####",
      "#.....#..S..#.....#", "#.###.#######.###.#", "#o..#.........#..o#", "#.#.#.#######.#.#.#", "#...#.........#...#",
      "###################"}},
    // the Cellars: vaults within vaults
    {{"###################", "#.................#", "#.###############.#", "#o#...#.....#...#o#", "#.#.#.#.###.#.#.#.#",
      "#.#.#.#.....#.#.#.#", "#.#.#.#.###.#.#.#.#", "#.#.#.........#.#.#", "#.#.#.###-###.#.#.#", "=.....#HHHHH#.....=",
      "#.###.#HHHHH#.###.#", "#.#...#HHHHH#...#.#", "#.#.#.#######.#.#.#", "#.#.#.........#.#.#", "#.#.#.#.###.#.#.#.#",
      "#...#.#..S..#.#...#", "#####.#.###.#.#####", "#o....#.....#....o#", "#.###.#.###.#.###.#", "#.....#.....#.....#",
      "###################"}},
};

// ---- the words on the screen, in the game's six languages (no accents: the font has none) -----------------------------------------
enum Say {
    SayPressFire, SayGameOver, SayLevel, SayHighScores, SayScore, SayBest, SayGetSet, SayGo, SayDemo, SayNewHigh, SayEnterInitials,
    SayCast, SayBonusLife, SayWellDone, SayFollows, SayCutsOff, SayWalls, SayPopsUp, SayHall0, SayHall1, SayHall2, SayHall3, SayKash,
    SayMagicBall, SayGhosts, SayTreasures, SayCount
};

const char *const Words[6][SayCount] = {
    {"PRESS FIRE", "GAME OVER", "LEVEL", "HIGH SCORES", "SCORE", "BEST", "GET SET", "GO!", "DEMO", "NEW HIGH SCORE!", "ENTER YOUR INITIALS",
     "THE GHOSTS", "BONUS SPHERO AT 10000", "WELL DONE!", "FOLLOWS YOUR EVERY STEP", "CUTS YOU OFF", "DRIFTS THROUGH WALLS",
     "POPS UP ANYWHERE", "THE GREAT HALL", "THE LIBRARY", "THE GREENHOUSE", "THE CELLARS", "KASH", "MAGIC BALL", "EACH GHOST",
     "TREASURES"},
    {"APPUIE SUR FEU", "FIN DE PARTIE", "NIVEAU", "MEILLEURS SCORES", "SCORE", "RECORD", "PRETS", "PARTEZ!", "DEMO", "NOUVEAU RECORD!",
     "ENTRE TES INITIALES", "LES FANTOMES", "SPHERO BONUS A 10000", "BRAVO!", "SUIT CHACUN DE TES PAS", "TE COUPE LA ROUTE",
     "TRAVERSE LES MURS", "SURGIT N'IMPORTE OU", "LA GRANDE SALLE", "LA BIBLIOTHEQUE", "LA SERRE", "LES CAVES", "KASH", "BALLE MAGIQUE",
     "CHAQUE FANTOME", "TRESORS"},
    {"DRUECKE FEUER", "SPIEL VORBEI", "LEVEL", "BESTENLISTE", "PUNKTE", "REKORD", "ACHTUNG", "LOS!", "DEMO", "NEUER REKORD!",
     "GIB DEINE INITIALEN EIN", "DIE GEISTER", "BONUS-SPHERO BEI 10000", "GUT GEMACHT!", "FOLGT JEDEM DEINER SCHRITTE",
     "SCHNEIDET DIR DEN WEG AB", "SCHWEBT DURCH WAENDE", "TAUCHT UEBERALL AUF", "DER GROSSE SAAL", "DIE BIBLIOTHEK", "DAS GEWAECHSHAUS",
     "DIE KELLER", "KASH", "ZAUBERBALL", "JEDER GEIST", "SCHAETZE"},
    {"PULSA FUEGO", "FIN DEL JUEGO", "NIVEL", "TABLA DE RECORDS", "PUNTOS", "RECORD", "PREPARADOS", "YA!", "DEMO", "NUEVO RECORD!",
     "ESCRIBE TUS INICIALES", "LOS FANTASMAS", "SPHERO EXTRA A LOS 10000", "BIEN HECHO!", "SIGUE CADA PASO TUYO", "TE CORTA EL PASO",
     "ATRAVIESA LAS PAREDES", "APARECE EN CUALQUIER SITIO", "EL GRAN SALON", "LA BIBLIOTECA", "EL INVERNADERO", "LAS BODEGAS", "KASH",
     "BOLA MAGICA", "CADA FANTASMA", "TESOROS"},
    {"PREMI FUOCO", "FINE PARTITA", "LIVELLO", "MIGLIORI PUNTEGGI", "PUNTI", "RECORD", "PRONTI", "VIA!", "DEMO", "NUOVO RECORD!",
     "INSERISCI LE INIZIALI", "I FANTASMI", "SPHERO EXTRA A 10000", "BEN FATTO!", "SEGUE OGNI TUO PASSO", "TI TAGLIA LA STRADA",
     "ATTRAVERSA I MURI", "SPUNTA OVUNQUE", "IL GRANDE SALONE", "LA BIBLIOTECA", "LA SERRA", "LE CANTINE", "KASH", "SFERA MAGICA",
     "OGNI FANTASMA", "TESORI"},
    {"CARREGA EM FOGO", "FIM DE JOGO", "NIVEL", "TABELA DE RECORDES", "PONTOS", "RECORDE", "PREPARAR", "JA!", "DEMO", "NOVO RECORDE!",
     "ESCREVE AS INICIAIS", "OS FANTASMAS", "SPHERO EXTRA AOS 10000", "MUITO BEM!", "SEGUE CADA PASSO TEU", "CORTA-TE O CAMINHO",
     "ATRAVESSA PAREDES", "APARECE EM QUALQUER LADO", "O GRANDE SALAO", "A BIBLIOTECA", "A ESTUFA", "AS CAVES", "KASH", "BOLA MAGICA",
     "CADA FANTASMA", "TESOUROS"},
};

// ---- the ghosts -----------------------------------------------------------------------------------------------------------------
enum Mind { Grumble, Lurksy, Seepy, Blippo };
const char *const GhostNames[4] = {"GRUMBLE", "LURKSY", "SEEPY", "BLIPPO"};
// each one's ramp, and how far its colours move along it (the model's blue lies high in its ramp)
const int GhostRamp[4] = {8, 13, 3, 4}, GhostShift[4] = {-1, -4, 1, -3};
// where each rests: a corner (tiles; outside the maze, so the grid's ghosts circle the corner's block)
const int RestCol[4] = {Cols - 2, 1, Cols - 3, 1}, RestRow[4] = {-2, -2, Rows - 3, Rows + 1};
const int GhostScore[4] = {250, 500, 1000, 2000};
const int TreasureScore[8] = {100, 300, 500, 700, 1000, 2000, 3000, 5000};

constexpr int DoorCol = 9, DoorRow = 8, AboveDoorRow = 7, TreasureRow = 13;
constexpr int HouseX = 9 * Tile + Tile / 2, HouseY = 10 * Tile + Tile / 2, AboveDoorY = AboveDoorRow * Tile + Tile / 2; // (pixels)
const int SlotX[4] = {HouseX, HouseX, HouseX - 24, HouseX + 24};

enum class GS { Home, Leaving, Out, Eyes, Entering };

struct Ghost {
    Mind mind = Grumble;
    GS state = GS::Home;
    int x = 0, y = 0; // units, its middle
    Dir dir = Left, look = Left;
    bool frightened = false;
    int release = 0;                        // frames before it leaves the wardrobe
    int blink = 0;                          // Blippo: frames to its next vanishing
    int warn = 0, warnCol = 0, warnRow = 0; // Blippo: the warning's frames left, and where it will be
    int sway = 0;                           // Seepy's
    uint8_t remap[256] = {};
};

struct Sphero {
    int x = 0, y = 0;
    Dir dir = Left, want = Still, face = Left;
    int walk = 0, chew = 0; // (frames walked: the legs; frames since the mouth last changed)
    bool open = false, moving = false;
};

struct Particle {
    int x, y, vx, vy, life; // (16ths of a pixel, on the screen)
    uint8_t colour;
};

struct Popup {
    int x, y, life;
    std::string text;
    uint8_t colour;
};

class KashGobbler : public Game {
  public:
    explicit KashGobbler(const Env &env) : Game(ScreenW, ScreenH), lang(std::min(5, std::max(0, env.language))), scoreFile(env.scores) {}

    bool Load(const std::string &dataDir);
    void Tick() override;
    const uint8_t *Palette() const override { return sheet.Palette(); }
    const char *Title() const override { return "KASH GOBBLER"; }
    const char *Byline() const override { return "A SPHERO IN THE SCHOOL OF MAGIC"; }

  private:
    enum class Mode { Title, Ready, Play, Caught, Cleared, Over, Name, Board };
    struct Theme {
        uint8_t hi, light, mid, dark, line, floorA, floorB, floorLine, rim, circle;
        int pattern;
    };

    // ---- the data
    int lang;
    std::string scoreFile;
    Sheet sheet;
    std::vector<Sprite> spr;
    Scores scores;
    Initials initials;
    Rng rng{20261206u};
    uint8_t soot[256] = {};
    uint8_t cBlack = 0, cWhite = 0, cGold = 0, cGoldDark = 0, cCream = 0, cDim = 0, cRed = 0, cGlow = 0, cShade = 0, cBox = 0;
    uint8_t cGhost[4] = {};
    Theme themes[4] = {};
    std::vector<uint8_t> walls[4], wallsLit; // (each hall's picture; the hall's, flashing when cleared)

    // ---- the sounds
    Sound sKash[8], sBall, sGhost, sEyes, sDrone[3], sSpell, sTreasure, sTreasureShows, sExtra[2], sWarn, sBlip, sDizzy, sBonk, sStart[3],
        sClear[3], sOver[3], sTick, sEnter;

    // ---- the state
    Mode mode = Mode::Title;
    int timer = 0, frame = 0, page = 0, pageTimer = 0;
    bool demo = false;
    int score = 0, lives = 0, level = 1, kashLeft = 0, kashEaten = 0, kashTotal = 0;
    bool extraGiven = false;
    char grid[Rows][Cols + 1] = {};
    Sphero hero;
    Ghost ghosts[4];
    int fright = 0, chain = 0;
    int phase = 0, phaseTimer = 0; // (the rest-and-chase timetable: even phases rest, odd ones chase)
    int treasureTimer = 0, treasuresShown = 0;
    int slow = 0, hold = 0, eaten = -1; // (a mouthful's slowing; the hold while a ghost's score shows, and which ghost)
    int kashRun = 0, kashGap = 0;       // (kashes eaten in a row: their notes climb)
    int droneLevel = -1;
    bool eyesPlaying = false;
    int newPlace = -1;
    std::vector<Particle> parts;
    std::vector<Popup> popups;
    std::vector<int> eatenTreasures;

    const char *W(Say s) const { return Words[lang][s]; }
    int HallOf(int lv) const { return ((lv - 1) / 2) % 4; }
    int Hard() const { return std::min(level, 12); } // (how hard it is: 1-12)

    // ---- the grid
    char Cell(int c, int r) const {
        if (r < 0 || r >= Rows) return '#';
        c = ((c % Cols) + Cols) % Cols;
        return grid[r][c];
    }
    static bool Walkable(char ch) { return ch == '.' || ch == 'o' || ch == ' ' || ch == '=' || ch == 'S'; }
    bool Open(int c, int r) const { return Walkable(Cell(c, r)); }

    // ---- the pieces
    void BuildArt();
    void BuildSounds();
    void BuildWalls(int hall, std::vector<uint8_t> &out, bool lit);
    void Sfx(int voice, const Sound &s, bool loop = false) {
        if (!demo) synth.Play(voice, s, loop);
    }
    void Jingle(const Sound *three) {
        if (demo) return;
        for (int i = 0; i < 3; i++) synth.Play(4 + i, three[i]);
    }
    void StartGame(bool asDemo);
    void StartLevel();
    void ResetActors();
    void ToTitle(int toPage);
    void TickTitle();
    void TickReady();
    void TickPlay();
    void TickCaught();
    void TickCleared();
    void TickOver();
    void TickName();
    void TickBoard();
    void ReadStick();
    void MoveHero();
    void MoveGhost(Ghost &g);
    void Blink();
    void Eat(int c, int r);
    void Frighten();
    void AddScore(int pts);
    void Burst(int x, int y, uint8_t colour, int count, int speed);
    void Pop(int x, int y, const std::string &text, uint8_t colour) { popups.push_back({x, y, 60, text, colour}); }
    Dir DemoChoice(int c, int r);
    int SpheroSpeed() const;
    int GhostSpeed(const Ghost &g) const;
    void TargetOf(const Ghost &g, int &tc, int &tr) const;
    void UpdateDrone();

    // ---- drawing
    void DrawPlay(bool flashLit, bool showGhosts, bool showHero);
    void DrawMaze(bool flashLit);
    void DrawHud();
    void DrawHero(int sx, int sy);
    void DrawGhost(const Ghost &g);
    void DrawGhostBody(const Sprite &s, int x, int y, const Ghost &g, bool sooty, bool dither);
    void DrawEyes(const Sprite &s, int x, int y, Dir look, bool sooty, uint8_t colour);
    void DrawParticles();
    void DrawSpriteDither(const Sprite &s, int x, int y, const uint8_t *remap, int phase);
    void Centred(int y, const std::string &t, uint8_t c, int scale = 1) {
        while (scale > 1 && Font::Width(t, scale) > ScreenW - 4) scale--;
        Font::Centre(screen, y, t, c, scale, cBlack);
    }
    void Banner(int y, const std::string &t, uint8_t c);
    void DrawLogo(int y);
    void DrawTitlePage();
    void DrawScoreTable(int top, int highlight);
    const Sprite &HeroSprite(Dir face, int key, bool open) const;
};

// ---- loading: the sheet, the colours, the sphero's mouths painted, the sounds, the halls drawn -------------------------------------
bool KashGobbler::Load(const std::string &dataDir) {
    if (!sheet.Load(dataDir + "/MAZE.SPR") || sheet.Count() < MAZE_COUNT) return false;
    spr.clear();
    for (int i = 0; i < sheet.Count(); i++) spr.push_back(sheet[i]);
    BuildArt();
    BuildSounds();
    scores.Load(scoreFile, ARC_GAME_MAZE);
    for (int h = 0; h < 4; h++) BuildWalls(h, walls[h], false);
    return true;
}

void KashGobbler::BuildArt() {
    cBlack = sheet.Nearest(8, 6, 10);
    cWhite = sheet.Nearest(255, 255, 255);
    cGold = sheet.Nearest(255, 204, 40);
    cGoldDark = sheet.Nearest(200, 140, 20);
    cCream = sheet.Nearest(255, 246, 200);
    cDim = sheet.Nearest(110, 108, 120);
    cRed = sheet.Nearest(230, 60, 50);
    cGlow = sheet.Nearest(200, 180, 255);
    cShade = sheet.Nearest(20, 16, 18);
    cBox = sheet.Nearest(10, 10, 16);
    for (int i = 0; i < 4; i++) cGhost[i] = (uint8_t)(GhostRamp[i] * 16 + (i == Blippo ? 10 : i == Lurksy ? 11 : 12));

    // the ghosts' colours: the model's blue ramp (12) moved to each one's own
    for (int gi = 0; gi < 4; gi++) {
        uint8_t *t = ghosts[gi].remap;
        for (int i = 0; i < 256; i++) t[i] = (uint8_t)i;
        for (int k = 0; k < 16; k++) t[12 * 16 + k] = (uint8_t)(GhostRamp[gi] * 16 + std::min(15, std::max(0, k + GhostShift[gi])));
        ghosts[gi].mind = (Mind)gi;
    }
    // spellbound: soot, the darkest of the warm greys (ramp 14)
    for (int i = 0; i < 256; i++) soot[i] = (uint8_t)i;
    for (int k = 0; k < 16; k++) soot[12 * 16 + k] = (uint8_t)(14 * 16 + 1 + k / 5);

    // the sphero's mouths: where a pose's open frame differs from its shut one is the mouth -- dark, its floor a deep red
    const uint8_t inside = (uint8_t)(14 * 16 + 0), deep = (uint8_t)(14 * 16 + 1), tongue = (uint8_t)(4 * 16 + 1);
    std::vector<std::pair<int, int>> pairs;
    for (int f : {MAZE_SPHERO_RIGHT0S, MAZE_SPHERO_LEFT0S, MAZE_SPHERO_DOWN0S})
        for (int k = 0; k < 7; k++) pairs.push_back({f + k * 2, f + k * 2 + 1});
    for (int k = 0; k < 4; k++) pairs.push_back({MAZE_BIG_K0M0 + k * 2, MAZE_BIG_K0M0 + k * 2 + 1});
    for (auto &p : pairs) {
        const Sprite &shut = spr[(size_t)p.first];
        Sprite &open = spr[(size_t)p.second];
        if (shut.w != open.w || shut.h != open.h) continue;
        std::vector<uint8_t> mask(open.px.size(), 0);
        for (size_t i = 0; i < mask.size(); i++) mask[i] = open.px[i] && shut.px[i] && open.px[i] != shut.px[i];
        for (int y = 0; y < open.h; y++)
            for (int x = 0; x < open.w; x++) {
                const size_t i = (size_t)y * open.w + x;
                if (!mask[i]) continue;
                const bool above = y > 0 && mask[i - open.w], below = y + 1 < open.h && mask[i + open.w];
                open.px[i] = !above ? inside : (!below ? tongue : deep);
            }
    }

    // the halls' walls and floors: stone, shelves, hedges, bricks
    auto R = [](int ramp, int step) { return (uint8_t)(ramp * 16 + step); };
    themes[0] = {R(11, 13), R(11, 10), R(11, 7), R(11, 4), R(11, 5), sheet.Nearest(14, 18, 34), sheet.Nearest(20, 26, 44), R(12, 0), R(11, 2), R(13, 6), 0};
    themes[1] = {R(6, 12), R(1, 12), R(1, 9), R(1, 5), R(1, 6), sheet.Nearest(26, 16, 10), sheet.Nearest(32, 22, 14), R(1, 0), R(1, 2), R(6, 8), 1};
    themes[2] = {R(9, 13), R(9, 10), R(9, 7), R(9, 3), R(9, 5), sheet.Nearest(16, 22, 12), sheet.Nearest(22, 28, 16), R(7, 0), R(9, 1), R(8, 9), 2};
    themes[3] = {R(5, 11), R(5, 8), R(5, 5), R(5, 2), R(5, 3), sheet.Nearest(26, 24, 22), sheet.Nearest(34, 32, 30), R(3, 1), R(5, 1), R(4, 7), 3};
}

// ---- the sounds: all the game's own -------------------------------------------------------------------------------------------------
void KashGobbler::BuildSounds() {
    // a kash: a little coin's ting, its note climbing a pentatonic scale while they're eaten in a row
    const char *scale[8] = {"C6", "D6", "E6", "G6", "A6", "C7", "D7", "E7"};
    for (int i = 0; i < 8; i++) {
        const float hz = NoteHz(scale[i]);
        sKash[i] = {{Wave::Square, hz, hz * 1.02f, 0.30f, 0.20f, 18, 0.25f}, {Wave::Triangle, hz * 2, hz * 2, 0.25f, 0.0f, 40, 0.5f}};
    }
    // the magic ball: a rising shimmer
    sBall = {{Wave::Saw, 300, 1200, 0.45f, 0.40f, 160, 0.5f}, {Wave::Square, 1200, 1800, 0.35f, 0.0f, 120, 0.125f},
             {Wave::Triangle, 1600, 2400, 0.3f, 0.0f, 80, 0.5f}};
    // a ghost eaten: a gulp, then a puff of soot
    sGhost = {{Wave::Square, 180, 900, 0.55f, 0.5f, 90, 0.5f}, {Wave::Square, 900, 1400, 0.45f, 0.3f, 60, 0.25f},
              {Wave::Noise, 3000, 400, 0.45f, 0.0f, 220, 0.5f}};
    // the eyes flying home: quick rising chirps
    sEyes = {{Wave::Square, 900, 1700, 0.18f, 0.12f, 45, 0.25f}, {Wave::Square, 0, 0, 0, 0, 25, 0.5f}};
    // the halls' heartbeat: a soft low double beat, quicker as the kashes run out
    for (int i = 0; i < 3; i++) {
        const float gap = 520.0f - i * 140.0f;
        sDrone[i] = {{Wave::Triangle, 98, 92, 0.55f, 0.2f, 90, 0.5f}, {Wave::Triangle, 0, 0, 0, 0, 60, 0.5f},
                     {Wave::Triangle, 82, 78, 0.5f, 0.15f, 110, 0.5f}, {Wave::Triangle, 0, 0, 0, 0, gap, 0.5f}};
    }
    // spellbound: a slow wobbling organ under everything
    sSpell.clear();
    for (int i = 0; i < 8; i++) {
        const float a = i % 2 ? 233.08f : 196.0f;
        sSpell.push_back({Wave::Square, a, a * (i % 2 ? 0.97f : 1.03f), 0.22f, 0.16f, 140, 0.125f});
    }
    // a treasure: ka-ching; showing: a small chime
    sTreasure = {{Wave::Square, NoteHz("E7"), NoteHz("E7"), 0.4f, 0.3f, 60, 0.25f}, {Wave::Square, NoteHz("B6"), NoteHz("B6"), 0.4f, 0.0f, 160, 0.25f},
                 {Wave::Noise, 8000, 8000, 0.15f, 0.0f, 50, 0.5f}};
    sTreasureShows = Tune(Wave::Triangle, "E6 G6 B6 E7", 55, 0.4f);
    // a bonus sphero: a bright little fanfare (the tune and a line under it)
    sExtra[0] = Tune(Wave::Square, "C6 E6 G6 C7 - G6 C7:3", 75, 0.4f, 0.25f);
    sExtra[1] = Tune(Wave::Triangle, "A5 C6 E6 A6 - E6 A6:3", 75, 0.35f);
    // Blippo's warning, and its pop
    sWarn.clear();
    for (int i = 0; i < 6; i++) sWarn.push_back({Wave::Triangle, 600.0f + i * 90, 1100.0f + i * 90, 0.25f, 0.15f, 70, 0.5f});
    sBlip = {{Wave::Square, 1600, 300, 0.4f, 0.0f, 90, 0.5f}};
    // caught: the sphero's dizzy wobble going down, then the bonk as he falls
    sDizzy.clear();
    for (int i = 0; i < 12; i++) {
        const float hz = 720.0f * std::pow(0.88f, (float)i);
        sDizzy.push_back({Wave::Square, hz * 1.06f, hz * 0.94f, 0.45f, 0.35f, 70, 0.5f});
    }
    sBonk = {{Wave::Triangle, 160, 60, 0.7f, 0.0f, 160, 0.5f}, {Wave::Noise, 600, 200, 0.4f, 0.0f, 120, 0.5f}};
    // the start's tune: a spooky little march in A minor (the tune, a counter-line, the bass)
    sStart[0] = Tune(Wave::Square, "A4 C5 E5 A5 G#5 E5 C5 E5 F5 A5 C6 F5 E5 G#4 B4 E5 A4 C5 E5 A5 B5 C6 D6 E6 C6 A5 E5 G#5 A5:4", 105, 0.40f, 0.25f);
    sStart[1] = Tune(Wave::Triangle, "- E4 - E4 - E4 - E4 - F4 - F4 - E4 - E4 - E4 - E4 - G4 - A4 - E4 - D4 E4:4", 105, 0.30f);
    sStart[2] = Tune(Wave::Triangle, "A2:4 A2:4 F2:4 E2:4 A2:4 C3:4 E2:4 A2:4", 105, 0.55f);
    // a hall cleared: bright and climbing
    sClear[0] = Tune(Wave::Square, "C6 E6 G6 C7 B6 G6 E6 G6 C7:4", 90, 0.40f, 0.25f);
    sClear[1] = Tune(Wave::Triangle, "E5 G5 C6 E6 D6 B5 G5 B5 E6:4", 90, 0.30f);
    sClear[2] = Tune(Wave::Triangle, "C3:2 G2:2 C3:2 G2:2 C3:4", 90, 0.55f);
    // game over: slow, down, minor
    sOver[0] = Tune(Wave::Square, "E5:2 D5:2 C5:2 B4:2 G#4:2 A4:6", 130, 0.40f, 0.5f);
    sOver[1] = Tune(Wave::Triangle, "C5:2 B4:2 A4:2 F4:2 E4:2 C4:6", 130, 0.28f);
    sOver[2] = Tune(Wave::Triangle, "A2:4 D2:4 E2:2 A1:6", 130, 0.55f);
    sTick = {{Wave::Square, 1400, 1400, 0.3f, 0.0f, 30, 0.25f}};
    sEnter = Tune(Wave::Square, "G5 C6 E6 G6:2", 70, 0.4f, 0.25f);

    // all of it louder (the chip mixes eight voices quietly), the halls' heartbeat less so
    auto louder = [](Sound &snd, float k) {
        for (Tone &t : snd) t.vol0 = std::min(1.0f, t.vol0 * k), t.vol1 = std::min(1.0f, t.vol1 * k);
    };
    for (Sound *snd : {&sBall, &sGhost, &sEyes, &sSpell, &sTreasure, &sTreasureShows, &sWarn, &sBlip, &sDizzy, &sBonk, &sTick, &sEnter})
        louder(*snd, 1.8f);
    for (int i = 0; i < 8; i++) louder(sKash[i], 1.8f);
    for (int i = 0; i < 2; i++) louder(sExtra[i], 1.8f);
    for (int i = 0; i < 3; i++) louder(sStart[i], 1.8f), louder(sClear[i], 1.8f), louder(sOver[i], 1.8f), louder(sDrone[i], 1.2f);
}

// ---- a hall's picture: the floor, the walls standing back from the corridors with rounded corners, bevelled and patterned ------------
void KashGobbler::BuildWalls(int hall, std::vector<uint8_t> &out, bool lit) {
    const Theme &th = themes[hall];
    const int w = ScreenW, h = MazeH;
    out.assign((size_t)w * h, 0);
    auto wallTile = [&](int c, int r) { return r < 0 || r >= Rows || c < 0 || c >= Cols || Halls[hall].rows[r][c] == '#'; };
    // the open ground grown by the inset, round: what's left is wall
    std::vector<uint8_t> ground((size_t)w * h, 0), wall((size_t)w * h, 1);
    for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++) ground[(size_t)y * w + x] = !wallTile(x / Tile, y / Tile);
    for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++) {
            bool near = false;
            for (int dy = -Inset; dy <= Inset && !near; dy++)
                for (int dx = -Inset; dx <= Inset && !near; dx++) {
                    const int xx = x + dx, yy = y + dy;
                    if (dx * dx + dy * dy > Inset * Inset + 1 || xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                    near = ground[(size_t)yy * w + xx] != 0;
                }
            if (near) wall[(size_t)y * w + x] = 0;
        }
    auto isWall = [&](int x, int y) { return x < 0 || y < 0 || x >= w || y >= h || wall[(size_t)y * w + x] != 0; };
    auto hash = [](int x, int y) {
        uint32_t v = (uint32_t)(x * 73856093) ^ (uint32_t)(y * 19349663);
        v ^= v >> 13;
        v *= 0x5bd1e995u;
        return v ^ (v >> 15);
    };
    for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++) {
            uint8_t c;
            if (!isWall(x, y)) {
                // the floor: big flags, boards, soil or stones -- quiet, so the kashes stand out
                const int tx = x / Tile, ty = y / Tile;
                switch (th.pattern) {
                case 0: c = ((tx + ty) & 1) ? th.floorA : th.floorB; break;
                case 1: c = (y % 6 == 0) ? th.floorLine : th.floorA; break;
                case 2: c = (hash(x, y) % 9 == 0) ? th.floorB : th.floorA; break;
                default: c = ((x % 12 == 0) || (y % 12 == 0)) ? th.floorLine : th.floorA; break;
                }
                // the walls' shadow on the floor, below them and to their right
                if (isWall(x - 1, y) || isWall(x, y - 1)) c = th.floorLine;
            } else {
                const bool up = !isWall(x, y - 1), down = !isWall(x, y + 1), left = !isWall(x - 1, y), right = !isWall(x + 1, y);
                if (up) c = th.hi;
                else if (left) c = th.light;
                else if (down || right) c = th.dark;
                else if (!isWall(x, y - 2) || !isWall(x - 2, y)) c = th.light;
                else if (!isWall(x, y + 2) || !isWall(x + 2, y)) c = th.line;
                else {
                    c = th.mid;
                    switch (th.pattern) {
                    case 0: // dressed stone: courses of blocks
                        if (y % 6 == 0 || (x + (y / 6) * 4) % 9 == 0) c = th.line;
                        break;
                    case 1: { // the shelves: rows of books' backs
                        if (y % 5 == 0) c = th.dark;
                        else {
                            const uint32_t b = hash(x / 2, y / 5);
                            c = (b % 5 == 0) ? th.light : (b % 5 == 1 ? th.line : th.mid);
                        }
                        break;
                    }
                    case 2: // the beds' leaves
                        c = (hash(x, y) % 4 == 0) ? th.light : (hash(x + 7, y) % 5 == 0 ? th.line : th.mid);
                        break;
                    default: // bricks
                        if (y % 4 == 0 || (x + ((y / 4) & 1) * 4) % 8 == 0) c = th.line;
                        break;
                    }
                }
                if (lit) c = c == th.hi ? cWhite : ((c == th.dark || c == th.line) ? th.light : th.hi);
            }
            out[(size_t)y * w + x] = c;
        }
    // the wardrobe: its floor darker, a magic circle on it
    for (int y = 9 * Tile - 1; y < 12 * Tile + 1; y++)
        for (int x = 7 * Tile - 1; x < 12 * Tile + 1; x++)
            if (!isWall(x, y)) out[(size_t)y * w + x] = th.rim;
    for (int a = 0; a < 360; a += 2) {
        const float r = a * 3.14159265f / 180.0f;
        const int x = HouseX + (int)std::lround(std::cos(r) * 22), y = HouseY + (int)std::lround(std::sin(r) * 13);
        if (!isWall(x, y)) out[(size_t)y * w + x] = th.circle;
    }
}

// ---- the game's flow ------------------------------------------------------------------------------------------------------------
void KashGobbler::StartGame(bool asDemo) {
    demo = asDemo;
    synth.StopAll();
    score = 0;
    lives = 3;
    level = 1;
    extraGiven = false;
    eatenTreasures.clear();
    rng = Rng(asDemo ? 777u + (uint32_t)frame : 20261206u);
    StartLevel();
    Jingle(sStart);
    timer = demo ? 60 : 215;
    pageTimer = 0;
}

void KashGobbler::StartLevel() {
    const Hall &hall = Halls[HallOf(level)];
    kashLeft = 0;
    for (int r = 0; r < Rows; r++) {
        std::memcpy(grid[r], hall.rows[r], Cols);
        grid[r][Cols] = 0;
        for (int c = 0; c < Cols; c++)
            if (grid[r][c] == '.' || grid[r][c] == 'o') kashLeft++;
    }
    kashTotal = kashLeft;
    kashEaten = 0;
    treasuresShown = 0;
    treasureTimer = 0;
    ResetActors();
    mode = Mode::Ready;
    timer = 120;
}

void KashGobbler::ResetActors() {
    for (int r = 0; r < Rows; r++)
        for (int c = 0; c < Cols; c++)
            if (grid[r][c] == 'S') hero.x = Centre(c), hero.y = Centre(r);
    hero.dir = Open(hero.x / TileU - 1, hero.y / TileU) ? Left : Still;
    hero.face = Left;
    hero.want = Still;
    hero.walk = hero.chew = 0;
    hero.open = hero.moving = false;
    const int lv = Hard();
    for (int i = 0; i < 4; i++) {
        Ghost &g = ghosts[i];
        g.frightened = false;
        g.warn = 0;
        g.blink = 600 - lv * 25;
        g.sway = 0;
        if (i == Grumble) {
            g.state = GS::Out;
            g.x = Centre(DoorCol);
            g.y = Centre(AboveDoorRow);
            g.dir = g.look = Left;
            g.release = 0;
        } else {
            g.state = GS::Home;
            g.x = SlotX[i] * Unit;
            g.y = HouseY * Unit;
            g.dir = g.look = i == Lurksy ? Down : Up;
            // (the later ghosts leave later; less so in the later halls)
            g.release = i == Lurksy ? 40 : (i == Seepy ? std::max(60, 330 - lv * 30) : std::max(120, 600 - lv * 45));
        }
    }
    fright = chain = 0;
    phase = phaseTimer = 0;
    parts.clear();
    popups.clear();
    kashRun = kashGap = 0;
    slow = hold = 0;
    eaten = -1;
    droneLevel = -1;
    eyesPlaying = false;
}

void KashGobbler::ToTitle(int toPage) {
    synth.StopAll();
    demo = false;
    mode = Mode::Title;
    page = toPage;
    pageTimer = 0;
}

int KashGobbler::SpheroSpeed() const {
    const int lv = Hard();
    return lv == 1 ? 77 : (lv < 5 ? 83 : 90); // (1.2, 1.3, 1.4 pixels a frame)
}

int KashGobbler::GhostSpeed(const Ghost &g) const {
    const int lv = Hard();
    if (g.state == GS::Eyes) return 150;
    if (g.state != GS::Out) return 40;
    if (g.frightened) return g.mind == Seepy ? 30 : 42;
    int base = lv == 1 ? 66 : (lv < 5 ? 74 : (lv < 9 ? 79 : 83));
    if (g.mind == Seepy) return base * (lv == 1 ? 50 : (lv < 5 ? 55 : 60)) / 100; // (slow: it goes through walls)
    if (g.mind == Grumble && phase % 2 == 1) {
        // grumpier as the kashes run out
        if (kashLeft * 100 < kashTotal * 15) base = base * 112 / 100;
        else if (kashLeft * 100 < kashTotal * 30) base = base * 106 / 100;
    }
    if (Cell(g.x / TileU, g.y / TileU) == '=') base = base * 55 / 100;
    return base;
}

// where a ghost heads, in tiles
void KashGobbler::TargetOf(const Ghost &g, int &tc, int &tr) const {
    const int hc = hero.x / TileU, hr = hero.y / TileU;
    if (g.state == GS::Eyes) {
        tc = DoorCol, tr = AboveDoorRow;
        return;
    }
    if (phase % 2 == 0) {
        tc = RestCol[g.mind], tr = RestRow[g.mind];
        return;
    }
    tc = hc, tr = hr;
    if (g.mind == Lurksy) {
        // the next crossing on the sphero's way (close by, straight for him)
        const int gc = g.x / TileU, gr = g.y / TileU;
        if (std::abs(gc - hc) + std::abs(gr - hr) <= 3) return;
        const Dir d = hero.dir == Still ? hero.face : hero.dir;
        int c = hc, r = hr;
        for (int i = 0; i < 8; i++) {
            if (!Open(c + DX[d], r + DY[d])) break;
            c += DX[d], r += DY[d];
            const bool side = d == Left || d == Right ? (Open(c, r - 1) || Open(c, r + 1)) : (Open(c - 1, r) || Open(c + 1, r));
            if (side) break;
        }
        tc = c, tr = r;
    }
}

// ---- moving ---------------------------------------------------------------------------------------------------------------------
// how far to the next tile's middle along d (a whole tile from a middle)
static int ToNextMiddle(int x, int y, Dir d) {
    const int cx = Centre(x / TileU), cy = Centre(y / TileU);
    switch (d) {
    case Right: return x < cx ? cx - x : cx + TileU - x;
    case Left: return x > cx ? x - cx : x - (cx - TileU);
    case Down: return y < cy ? cy - y : cy + TileU - y;
    case Up: return y > cy ? y - cy : y - (cy - TileU);
    default: return 0;
    }
}

static void Wrap(int &x) {
    if (x < 0) x += MazeWU;
    if (x >= MazeWU) x -= MazeWU;
}

void KashGobbler::ReadStick() {
    static const unsigned bit[4] = {ARC_BTN_RIGHT, ARC_BTN_LEFT, ARC_BTN_UP, ARC_BTN_DOWN};
    // the direction pressed last is the way he wants to go; let go, any other held instead (one held since before the start counts)
    for (int d = 0; d < 4; d++)
        if (Pressed(bit[d])) hero.want = (Dir)d;
    if (hero.want == Still || !Held(bit[hero.want]))
        for (int d = 0; d < 4; d++)
            if (Held(bit[d])) hero.want = (Dir)d;
}

void KashGobbler::MoveHero() {
    Sphero &h = hero;
    const int c0 = h.x / TileU, r0 = h.y / TileU;
    const bool atMiddle = h.x == Centre(c0) && h.y == Centre(r0);
    // turning back: at once
    if (h.want != Still && h.dir != Still && h.want == Opposite(h.dir)) h.dir = h.want;
    // a turn asked a moment late: back to the middle just passed, and round
    if (!atMiddle && h.want != Still && h.dir != Still && h.want != h.dir && h.want != Opposite(h.dir)) {
        const int past = h.dir == Right ? h.x - Centre(c0) : h.dir == Left ? Centre(c0) - h.x : h.dir == Down ? h.y - Centre(r0) : Centre(r0) - h.y;
        if (past > 0 && past <= 3 * Unit && Open(c0 + DX[h.want], r0 + DY[h.want])) {
            h.x = Centre(c0), h.y = Centre(r0);
            h.dir = h.want;
        }
    }
    int left = SpheroSpeed();
    if (slow > 0) left = left * 3 / 4; // (a mouthful slows him a little)
    h.moving = false;
    for (int guard = 0; left > 0 && guard < 6; guard++) {
        const int c = h.x / TileU, r = h.y / TileU;
        if (h.x == Centre(c) && h.y == Centre(r)) {
            Eat(c, r);
            if (demo) h.want = DemoChoice(c, r);
            if (h.want != Still && Open(c + DX[h.want], r + DY[h.want])) h.dir = h.want;
            else if (h.dir == Still || !Open(c + DX[h.dir], r + DY[h.dir])) {
                h.dir = Still;
                break;
            }
        }
        const int step = std::min(left, ToNextMiddle(h.x, h.y, h.dir));
        h.x += DX[h.dir] * step, h.y += DY[h.dir] * step;
        Wrap(h.x);
        left -= step;
        h.moving = true;
        h.face = h.dir;
    }
    if (h.moving) {
        h.walk++;
        if (++h.chew >= 5) h.chew = 0, h.open = !h.open;
    } else {
        h.open = false;
        h.chew = 0;
    }
}

void KashGobbler::Eat(int c, int r) {
    char &ch = grid[r][((c % Cols) + Cols) % Cols];
    const int px = c * Tile + Tile / 2, py = MazeY + r * Tile + Tile / 2;
    if (ch == '.') {
        ch = ' ';
        AddScore(10);
        kashLeft--, kashEaten++;
        slow = 2;
        kashRun = kashGap > 0 ? std::min(kashRun + 1, 7) : 0;
        kashGap = 24;
        Sfx(0, sKash[kashRun]);
        for (int i = 0; i < 2; i++) parts.push_back({px * 16, py * 16, rng.Range(-12, 12), rng.Range(-26, -14), 10, cGold});
        for (Ghost &g : ghosts)
            if (g.state == GS::Home && g.release > 0) g.release = std::max(0, g.release - 6);
    } else if (ch == 'o') {
        ch = ' ';
        AddScore(50);
        kashLeft--, kashEaten++;
        Sfx(3, sBall);
        Burst(px, py, cGold, 14, 30);
        Frighten();
    } else
        return;
    // the treasure shows when a third of the hall is eaten, and again at three quarters
    if ((treasuresShown == 0 && kashEaten * 3 >= kashTotal) || (treasuresShown == 1 && kashEaten * 4 >= kashTotal * 3)) {
        treasuresShown++;
        treasureTimer = 570;
        Sfx(7, sTreasureShows);
    }
    UpdateDrone();
}

void KashGobbler::Frighten() {
    fright = std::max(150, 480 - (Hard() - 1) * 35);
    chain = 0;
    for (Ghost &g : ghosts) {
        if (g.state == GS::Eyes || g.state == GS::Entering) continue;
        g.frightened = true;
        if (g.state == GS::Out && g.mind != Seepy) g.dir = Opposite(g.dir);
        g.warn = 0;
    }
    synth.Stop(1);
    droneLevel = -1;
    Sfx(1, sSpell, true);
}

void KashGobbler::AddScore(int pts) {
    score += pts;
    if (!demo && !extraGiven && score >= 10000) {
        extraGiven = true;
        lives++;
        synth.Play(4, sExtra[0]);
        synth.Play(5, sExtra[1]);
    }
}

void KashGobbler::Burst(int x, int y, uint8_t colour, int count, int speed) {
    for (int i = 0; i < count; i++) {
        const float a = (float)i / count * 6.2831853f + rng.Range(0, 100) * 0.01f;
        const int s = speed / 2 + rng.Range(0, speed / 2);
        parts.push_back({x * 16, y * 16, (int)(std::cos(a) * s), (int)(std::sin(a) * s) - 8, 18 + rng.Range(0, 12), colour});
    }
}

void KashGobbler::UpdateDrone() {
    if (demo || fright > 0 || mode != Mode::Play) return;
    const int want = kashLeft * 3 > kashTotal * 2 ? 0 : (kashLeft * 3 > kashTotal ? 1 : 2);
    if (want != droneLevel) {
        droneLevel = want;
        synth.Play(1, sDrone[want], true);
    }
}

void KashGobbler::MoveGhost(Ghost &g) {
    const int speed = GhostSpeed(g);
    g.sway++;
    switch (g.state) {
    case GS::Home: {
        // bobbing in its place until it's let out
        const int top = (HouseY - 4) * Unit, bottom = (HouseY + 4) * Unit;
        g.y += g.dir == Up ? -speed : speed;
        if (g.y <= top) g.y = top, g.dir = Down;
        if (g.y >= bottom) g.y = bottom, g.dir = Up;
        g.look = g.dir;
        if (g.release > 0) g.release--;
        else g.state = GS::Leaving;
        return;
    }
    case GS::Leaving: {
        // to the middle, then up through the door
        const int mx = HouseX * Unit;
        if (g.x != mx) {
            const int step = std::min(speed, std::abs(mx - g.x));
            g.look = g.x < mx ? Right : Left;
            g.x += g.x < mx ? step : -step;
        } else {
            g.y -= speed;
            g.look = Up;
            if (g.y <= AboveDoorY * Unit) {
                g.y = AboveDoorY * Unit;
                g.state = GS::Out;
                g.dir = g.look = (g.mind == Lurksy || g.mind == Blippo) ? Right : Left;
            }
        }
        return;
    }
    case GS::Entering: {
        g.y += speed;
        g.look = Down;
        if (g.y >= HouseY * Unit) {
            // home: whole again, out after a moment
            g.y = HouseY * Unit;
            g.state = GS::Home;
            g.frightened = false;
            g.release = 30;
        }
        return;
    }
    default: break;
    }
    // Seepy goes through the walls: straight for its target, swaying
    if (g.mind == Seepy) {
        int tx, ty;
        if (g.state == GS::Eyes) tx = Centre(DoorCol), ty = AboveDoorY * Unit;
        else if (g.frightened) tx = g.x + (g.x - hero.x) * 4, ty = g.y + (g.y - hero.y) * 4; // (away from the sphero)
        else if (phase % 2 == 1) tx = hero.x, ty = hero.y;
        else tx = Centre(RestCol[Seepy]), ty = Centre(RestRow[Seepy]);
        const float dx = (float)(tx - g.x), dy = (float)(ty - g.y), d = std::sqrt(dx * dx + dy * dy);
        if (d > 1) {
            const float s = std::min((float)speed, d), sway = g.state == GS::Eyes ? 0 : std::sin(g.sway * 0.05f) * 0.35f;
            g.x += (int)std::lround(dx / d * s - dy / d * s * sway);
            g.y += (int)std::lround(dy / d * s + dx / d * s * sway);
            g.look = std::fabs(dx) > std::fabs(dy) ? (dx > 0 ? Right : Left) : (dy > 0 ? Down : Up);
        }
        // (never further out than the hall's outer corridors, so the sphero can always reach it)
        g.x = std::max(Centre(1), std::min(Centre(Cols - 2), g.x));
        g.y = std::max(Centre(1), std::min(Centre(Rows - 2), g.y));
        if (g.state == GS::Eyes && std::abs(g.x - tx) < Unit * 2 && std::abs(g.y - ty) < Unit * 2) {
            g.x = tx, g.y = ty;
            g.state = GS::Entering;
        }
        return;
    }
    // the grid's ghosts: at each tile's middle, the way nearest their target (any way, frightened) -- never straight back
    int left = speed;
    for (int guard = 0; left > 0 && guard < 6; guard++) {
        const int c = g.x / TileU, r = g.y / TileU;
        if (g.x == Centre(c) && g.y == Centre(r)) {
            if (g.state == GS::Eyes && c == DoorCol && r == AboveDoorRow) {
                g.state = GS::Entering;
                return;
            }
            int tc, tr;
            TargetOf(g, tc, tr);
            Dir best = Still, options[4];
            long bestD = 0;
            int n = 0;
            for (Dir d : {Up, Left, Right, Down}) {
                if (d == Opposite(g.dir) || !Open(c + DX[d], r + DY[d])) continue;
                options[n++] = d;
                const long ddx = c + DX[d] - tc, ddy = r + DY[d] - tr, dd = ddx * ddx + ddy * ddy;
                if (best == Still || dd < bestD) best = d, bestD = dd;
            }
            if (n == 0) best = Opposite(g.dir);
            else if (g.frightened) best = options[rng.Range(0, n - 1)];
            else if (g.mind == Blippo && g.state == GS::Out && phase % 2 == 1 && rng.Chance(40)) best = options[rng.Range(0, n - 1)];
            g.dir = best;
        }
        const int step = std::min(left, ToNextMiddle(g.x, g.y, g.dir));
        g.x += DX[g.dir] * step, g.y += DY[g.dir] * step;
        Wrap(g.x);
        left -= step;
    }
    g.look = g.dir;
}

// Blippo's vanishing: a sparkle where it will pop up, then it's there
void KashGobbler::Blink() {
    Ghost &b = ghosts[Blippo];
    if (b.state != GS::Out || b.frightened || phase % 2 == 0) {
        b.warn = 0;
        return;
    }
    if (b.warn > 0) {
        if (--b.warn == 0) {
            Burst(b.x / Unit, b.y / Unit + MazeY, cGhost[Blippo], 10, 24);
            b.x = Centre(b.warnCol), b.y = Centre(b.warnRow);
            for (Dir d : {Down, Up, Right, Left})
                if (Open(b.warnCol + DX[d], b.warnRow + DY[d])) b.dir = d;
            b.look = b.dir;
            Burst(b.x / Unit, b.y / Unit + MazeY, cWhite, 10, 24);
            Sfx(7, sBlip);
            b.blink = std::max(300, 620 - Hard() * 30);
        }
    } else if (--b.blink <= 0) {
        // somewhere open, neither near the sphero nor too far from him
        const int hc = hero.x / TileU, hr = hero.y / TileU;
        std::vector<int> spots;
        for (int r = 1; r < Rows - 1; r++)
            for (int c = 1; c < Cols - 1; c++) {
                const char ch = grid[r][c];
                const int d = std::abs(c - hc) + std::abs(r - hr);
                if ((ch == '.' || ch == ' ' || ch == 'o') && d >= 6 && d <= 11) spots.push_back(r * Cols + c);
            }
        if (spots.empty()) {
            b.blink = 60;
            return;
        }
        const int s = spots[(size_t)rng.Range(0, (int)spots.size() - 1)];
        b.warnCol = s % Cols, b.warnRow = s / Cols;
        b.warn = 60;
        Sfx(7, sWarn);
    }
}

// ---- the demo's sphero: at each tile's middle, the way to the nearest kash (or spellbound ghost, or treasure) that keeps clear of the
// ghosts that can catch him -----------------------------------------------------------------------------------------------------
Dir KashGobbler::DemoChoice(int c, int r) {
    const int n = Rows * Cols;
    auto at = [](int cc, int rr) { return rr * Cols + ((cc % Cols) + Cols) % Cols; };
    // how many steps along the corridors each tile is from the nearest ghost that can catch him
    std::vector<int> near((size_t)n, 99), queue;
    for (const Ghost &g : ghosts) {
        const int i = at(g.x / TileU, std::min(Rows - 1, std::max(0, g.y / TileU)));
        if (g.state == GS::Out && !g.frightened && near[(size_t)i] != 0) near[(size_t)i] = 0, queue.push_back(i);
    }
    for (size_t q = 0; q < queue.size(); q++) {
        const int qc = queue[q] % Cols, qr = queue[q] / Cols;
        for (int e = 0; e < 4; e++) {
            if (!Open(qc + DX[e], qr + DY[e])) continue;
            const int ni = at(qc + DX[e], qr + DY[e]);
            if (near[(size_t)ni] == 99) near[(size_t)ni] = near[(size_t)queue[q]] + 1, queue.push_back(ni);
        }
    }
    // Seepy comes straight through the walls, slowly
    const Ghost &sp = ghosts[Seepy];
    if (sp.state == GS::Out && !sp.frightened)
        for (int rr = 0; rr < Rows; rr++)
            for (int cc = 0; cc < Cols; cc++) {
                const float dx = (float)(Centre(cc) - sp.x) / TileU, dy = (float)(Centre(rr) - sp.y) / TileU;
                int &v = near[(size_t)at(cc, rr)];
                v = std::min(v, (int)(std::sqrt(dx * dx + dy * dy) * 1.6f));
            }
    // what he goes for
    std::vector<uint8_t> goal((size_t)n, 0);
    for (int rr = 0; rr < Rows; rr++)
        for (int cc = 0; cc < Cols; cc++) goal[(size_t)at(cc, rr)] = grid[rr][cc] == '.' || grid[rr][cc] == 'o';
    if (fright > 60)
        for (const Ghost &g : ghosts)
            if (g.state == GS::Out && g.frightened && Open(g.x / TileU, g.y / TileU)) goal[(size_t)at(g.x / TileU, g.y / TileU)] = 1;
    if (treasureTimer > 90) goal[(size_t)at(9, TreasureRow)] = 1;

    Dir best = Still;
    int bestCost = 1 << 30;
    std::vector<int> seen((size_t)n);
    for (int d = 0; d < 4; d++) {
        if (!Open(c + DX[d], r + DY[d])) continue;
        const int si = at(c + DX[d], r + DY[d]);
        int cost;
        if (near[(size_t)si] <= 1)
            cost = 100000 - near[(size_t)si] * 1000; // (into a ghost's arms: only if there's nothing else)
        else {
            // breadth first from that tile, never back through this one nor through a tile a ghost reaches as soon as he does
            std::fill(seen.begin(), seen.end(), -1);
            seen[(size_t)at(c, r)] = 0;
            seen[(size_t)si] = 1;
            queue.assign(1, si);
            int found = 200;
            for (size_t q = 0; q < queue.size(); q++) {
                const int qi = queue[q];
                if (goal[(size_t)qi]) {
                    found = seen[(size_t)qi];
                    break;
                }
                const int qc = qi % Cols, qr = qi / Cols;
                for (int e = 0; e < 4; e++) {
                    if (!Open(qc + DX[e], qr + DY[e])) continue;
                    const int ni = at(qc + DX[e], qr + DY[e]);
                    if (seen[(size_t)ni] >= 0 || near[(size_t)ni] <= seen[(size_t)qi] + 1) continue;
                    seen[(size_t)ni] = seen[(size_t)qi] + 1;
                    queue.push_back(ni);
                }
            }
            cost = found * 4 + std::max(0, 6 - near[(size_t)si]) * 14 + rng.Range(0, 2);
            if ((Dir)d == Opposite(hero.dir)) cost += 3; // (a little loath to turn round)
        }
        if (cost < bestCost) bestCost = cost, best = (Dir)d;
    }
    return best;
}

// ---- one frame -----------------------------------------------------------------------------------------------------------------
void KashGobbler::Tick() {
    frame++;
    switch (mode) {
    case Mode::Title: TickTitle(); break;
    case Mode::Ready: TickReady(); break;
    case Mode::Play: TickPlay(); break;
    case Mode::Caught: TickCaught(); break;
    case Mode::Cleared: TickCleared(); break;
    case Mode::Over: TickOver(); break;
    case Mode::Name: TickName(); break;
    case Mode::Board: TickBoard(); break;
    }
}

void KashGobbler::TickReady() {
    DrawPlay(false, true, true);
    Banner(TreasureRow * Tile + MazeY - 1, W((Say)(SayHall0 + HallOf(level))), cCream);
    const std::string get = std::string(W(SayLevel)) + " " + std::to_string(level) + " - " + W(SayGetSet);
    Banner(17 * Tile + MazeY + 2, timer > 30 ? get : W(SayGo), timer > 30 ? cGold : cWhite); // (below the sphero, clear of him)
    if (demo) {
        Centred(MazeY + 7 * Tile - 2, W(SayDemo), cWhite);
        if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
            StartGame(false);
            return;
        }
    }
    if (--timer <= 0) {
        mode = Mode::Play;
        UpdateDrone();
    }
}

void KashGobbler::TickPlay() {
    if (demo) {
        if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
            StartGame(false);
            return;
        }
        if (++pageTimer > 60 * 24) {
            ToTitle(0);
            return;
        }
    } else
        ReadStick();

    // a ghost just eaten: everything holds still a moment, its score showing
    if (hold > 0) {
        hold--;
        DrawPlay(false, true, false);
        return;
    }
    eaten = -1;
    if (slow > 0) slow--;
    if (kashGap > 0) kashGap--;

    // the timetable: rest, chase, rest, chase, a short rest, then chase for good (held while they're spellbound)
    if (fright == 0 && phase < 5) {
        const int lv = Hard();
        const int rest = lv == 1 ? 420 : (lv < 5 ? 360 : 240), chase = lv == 1 ? 1200 : 1500;
        const int len = phase % 2 ? chase : (phase == 4 ? rest / 2 : rest);
        if (++phaseTimer >= len) {
            phase++;
            phaseTimer = 0;
            for (Ghost &g : ghosts)
                if (g.state == GS::Out && g.mind != Seepy) g.dir = Opposite(g.dir);
        }
    }

    MoveHero();
    for (Ghost &g : ghosts) MoveGhost(g);
    Blink();

    // the spell running out
    if (fright > 0 && --fright == 0) {
        for (Ghost &g : ghosts) g.frightened = false;
        synth.Stop(1);
        droneLevel = -1;
        UpdateDrone();
    }
    bool anyEyes = false;
    for (Ghost &g : ghosts) anyEyes |= g.state == GS::Eyes;
    if (anyEyes != eyesPlaying) {
        eyesPlaying = anyEyes;
        if (anyEyes) Sfx(2, sEyes, true);
        else synth.Stop(2);
    }

    // the treasure
    if (treasureTimer > 0) {
        treasureTimer--;
        const int tx = Centre(9), ty = Centre(TreasureRow);
        if (std::abs(hero.x - tx) < 6 * Unit && std::abs(hero.y - ty) < 6 * Unit) {
            const int which = std::min(7, level - 1), pts = TreasureScore[which];
            AddScore(pts);
            Pop(tx / Unit, ty / Unit + MazeY - 8, std::to_string(pts), cCream);
            Burst(tx / Unit, ty / Unit + MazeY, cCream, 12, 26);
            Sfx(3, sTreasure);
            treasureTimer = 0;
            if (!demo) eatenTreasures.push_back(which);
        }
    }

    // meeting the ghosts
    for (int i = 0; i < 4; i++) {
        Ghost &g = ghosts[i];
        if (g.state != GS::Out || std::abs(g.x - hero.x) >= 7 * Unit || std::abs(g.y - hero.y) >= 7 * Unit) continue;
        if (g.frightened) {
            const int pts = GhostScore[std::min(chain, 3)];
            chain++;
            AddScore(pts);
            g.frightened = false;
            g.state = GS::Eyes;
            // (on the grid again for the way home)
            if (g.mind != Seepy) g.x = Centre(g.x / TileU), g.y = Centre(g.y / TileU), g.dir = Up;
            Pop(g.x / Unit, g.y / Unit + MazeY - 4, std::to_string(pts), cGhost[i]);
            Burst(g.x / Unit, g.y / Unit + MazeY, cShade, 16, 30);
            Sfx(3, sGhost);
            hold = 40;
            eaten = i;
        } else {
            mode = Mode::Caught;
            timer = 0;
            synth.Stop(0), synth.Stop(1), synth.Stop(2);
            DrawPlay(false, true, true);
            return;
        }
    }

    // the hall eaten clean
    if (kashLeft == 0) {
        mode = Mode::Cleared;
        timer = 0;
        synth.StopAll();
        Jingle(sClear);
    }
    DrawPlay(false, true, true);
    if (demo) {
        Centred(MazeY + 7 * Tile - 2, W(SayDemo), cWhite);
        if ((frame / 30) % 2) Banner(TreasureRow * Tile + MazeY - 1, W(SayPressFire), cGold);
    }
}

void KashGobbler::TickCaught() {
    // a moment frozen; the ghosts gone, the sphero spins dizzy, falls on his back and lies there seeing stars
    timer++;
    const int x = hero.x / Unit, y = hero.y / Unit + MazeY;
    DrawPlay(false, timer < 50, timer < 50);
    if (timer == 50) Sfx(3, sDizzy);
    if (timer >= 50 && timer < 50 + 72) screen.Draw(spr[(size_t)(MAZE_SPHERO_SPIN0 + ((timer - 50) / 3) % 8)], x, y - 3);
    else if (timer >= 50 + 72) {
        const int k = std::min(3, (timer - 50 - 72) / 6);
        if (timer == 50 + 72 + 12) Sfx(4, sBonk);
        screen.Draw(spr[(size_t)(MAZE_FALL_K0 + k)], x, y - 1);
        if (k == 3)
            for (int s = 0; s < 3; s++) {
                const float a = timer * 0.15f + s * 2.094f;
                screen.Draw(spr[MAZE_SPARK_SMALL], x + (int)(std::cos(a) * 8), y - 9 + (int)(std::sin(a) * 3));
            }
    }
    if (demo && (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START))) {
        StartGame(false);
        return;
    }
    if (timer < 50 + 72 + 90) return;
    lives--;
    if (demo) ToTitle(0);
    else if (lives <= 0) {
        mode = Mode::Over;
        timer = 0;
        synth.StopAll();
        Jingle(sOver);
    } else {
        ResetActors();
        mode = Mode::Ready;
        timer = 100;
    }
}

void KashGobbler::TickCleared() {
    // the hall stands still, then its walls flash
    timer++;
    const bool lit = timer > 50 && timer < 50 + 9 * 8 && ((timer - 50) / 9) % 2 == 0;
    DrawPlay(lit, false, true);
    if (timer > 50) Banner(TreasureRow * Tile + MazeY - 1, W(SayWellDone), cGold);
    if (timer < 50 + 9 * 8 + 40) return;
    if (demo) {
        ToTitle(0);
        return;
    }
    level++;
    StartLevel();
    timer = 100;
}

void KashGobbler::TickOver() {
    timer++;
    DrawPlay(false, false, false);
    Banner(TreasureRow * Tile + MazeY - 1, W(SayGameOver), cRed);
    if (timer > 200 || (timer > 60 && (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)))) {
        if (scores.Qualifies(score)) {
            mode = Mode::Name;
            initials.Begin("AAA");
            timer = 0;
        } else {
            newPlace = -1;
            ToTitle(2);
        }
    }
}

void KashGobbler::TickName() {
    timer++;
    const std::string before = initials.Name();
    const int at = initials.Cursor();
    const bool done = timer > 20 && initials.Tick(pressed);
    if (initials.Name() != before || initials.Cursor() != at) synth.Play(7, sTick);
    screen.Clear(cBox);
    DrawLogo(8);
    Centred(44, W(SayNewHigh), cGold, 2);
    Centred(68, std::to_string(score), cWhite, 2);
    Centred(98, W(SayEnterInitials), cCream);
    const std::string &n = initials.Name();
    for (int i = 0; i < 3; i++) {
        const int x = ScreenW / 2 - 42 + i * 30, y = 126;
        const bool here = i == initials.Cursor();
        Font::Draw(screen, x, y, std::string(1, n[(size_t)i]), here ? cGold : cWhite, 4, cBlack);
        if (here) {
            if ((frame / 12) % 2) screen.Fill(x - 1, y + 31, 22, 2, cGold);
            Font::Draw(screen, x + 7, y - 12, "+", cDim);
            Font::Draw(screen, x + 7, y + 37, "-", cDim);
        }
    }
    // the sphero, and the ghosts watching
    screen.Draw(spr[MAZE_BIG_STAND], ScreenW / 2, 214);
    for (int i = 0; i < 4; i++) {
        const Sprite &gs = spr[(size_t)(MAZE_GHOST_C0 + (frame / 8 + i) % 4)];
        const int gx = 30 + i * 56, gy = 262 + (int)(std::sin(frame * 0.08f + i) * 2);
        DrawGhostBody(gs, gx, gy, ghosts[i], false, false);
        DrawEyes(gs, gx, gy, gx < ScreenW / 2 ? Right : Left, false, cCream);
    }
    if (!done) return;
    scores.Insert(score, initials.Name());
    newPlace = -1;
    for (size_t i = 0; i < scores.Table().size(); i++)
        if (scores.Table()[i].points == score && scores.Table()[i].name == initials.Name()) {
            newPlace = (int)i;
            break;
        }
    synth.Play(4, sEnter);
    mode = Mode::Board;
    timer = 0;
}

void KashGobbler::TickBoard() {
    timer++;
    screen.Clear(cBox);
    DrawLogo(8);
    Centred(44, W(SayHighScores), cCream, 2);
    DrawScoreTable(72, newPlace);
    if (timer > 300 || (timer > 40 && (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)))) {
        newPlace = -1;
        ToTitle(0);
    }
}

// ---- the title: the name and the ghosts, what everything's worth, the high scores, then a demo -- PRESS FIRE all along ---------------
void KashGobbler::TickTitle() {
    const int pageLen[3] = {60 * 9, 60 * 7, 60 * 7};
    if (++pageTimer >= pageLen[page % 3]) {
        pageTimer = 0;
        if (++page == 3) {
            page = 0;
            StartGame(true);
            return;
        }
    }
    DrawTitlePage();
    if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) StartGame(false);
}

void KashGobbler::DrawLogo(int y) {
    // the name in kash gold, cream at the top, with a dark edge
    const std::string name = "KASH GOBBLER";
    const int nw = Font::Width(name, 3), nx = (ScreenW - nw) / 2;
    for (int dy = -1; dy <= 2; dy++)
        for (int dx = -1; dx <= 1; dx++)
            if (dx || dy) Font::Draw(screen, nx + dx, y + dy, name, cShade, 3);
    Font::Draw(screen, nx, y, name, cGoldDark, 3);
    for (int yy = 0; yy < 21; yy++)
        for (int x = 0; x < nw; x++) {
            uint8_t &p = screen.px[(size_t)(y + yy) * ScreenW + nx + x];
            if (p == cGoldDark) p = yy < 6 ? cCream : (yy < 14 ? cGold : cGoldDark);
        }
}

void KashGobbler::DrawScoreTable(int top, int highlight) {
    const auto &t = scores.Table();
    for (size_t i = 0; i < t.size() && i < 10; i++) {
        const int y = top + (int)i * 18;
        const bool hl = (int)i == highlight && (frame / 8) % 2;
        const uint8_t c = hl ? cGold : (i == 0 ? cCream : cWhite);
        char rank[8], pts[16];
        std::snprintf(rank, sizeof rank, "%2d.", (int)i + 1);
        std::snprintf(pts, sizeof pts, "%7d", t[i].points);
        Font::Draw(screen, 34, y + 4, rank, cDim, 1, cBlack);
        Font::Draw(screen, 60, y, t[i].name, c, 2, cBlack);
        Font::Draw(screen, 108, y, pts, c, 2, cBlack);
        if (i == 0) screen.Draw(spr[MAZE_KASHBIG_COIN], 22, y + 7);
    }
}

void KashGobbler::DrawTitlePage() {
    screen.Clear(cBox);
    DrawLogo(10);
    const int t = pageTimer;
    if (page == 0) {
        // the sphero eating his way across a row of kashes; then the ghosts' roll call
        const int sx = (t * 2) % (ScreenW + 60) - 30;
        for (int k = 0; k < 9; k++)
            if (k * 26 + 8 > sx + 4) screen.Draw(spr[MAZE_KASHBIG_COIN], k * 26 + 8, 60);
        screen.Draw(spr[(size_t)(MAZE_BIG_K0M0 + ((t / 4) % 4) * 2 + ((t / 5) % 2))], sx, 54);
        Centred(86, W(SayCast), cCream);
        for (int i = 0; i < 4; i++) {
            if (t < 50 + i * 45) break;
            const int y = 102 + i * 44;
            const Sprite &gs = spr[(size_t)(MAZE_GHOSTBIG_K0 + (frame / 9 + i) % 4)];
            const int gy = y + 16 + (int)(std::sin(frame * 0.07f + i) * 2);
            DrawGhostBody(gs, 32, gy, ghosts[i], false, false);
            DrawEyes(gs, 32, gy, (frame / 90 + i) % 3 == 0 ? Right : Down, false, cCream);
            Font::Draw(screen, 60, y + 6, GhostNames[i], cGhost[i], 2, cBlack);
            Font::Draw(screen, 60, y + 24, W((Say)(SayFollows + i)), cWhite, 1, cBlack);
        }
    } else if (page == 1) {
        // what everything's worth
        int y = 50;
        screen.Draw(spr[MAZE_KASH_DOT], 52, y + 3);
        Font::Draw(screen, 70, y, std::string(W(SayKash)) + "   10", cWhite, 1, cBlack);
        y += 22;
        screen.Draw(spr[(size_t)(MAZE_BALL_M8 + (frame / 15) % 4)], 52, y + 3);
        Font::Draw(screen, 70, y, std::string(W(SayMagicBall)) + "   50", cWhite, 1, cBlack);
        y += 30;
        const Sprite &gs = spr[(size_t)(MAZE_GHOST_C0 + (frame / 8) % 4)];
        DrawGhostBody(gs, 52 + (frame / 3) % 2, y + 2, ghosts[Lurksy], true, false);
        DrawEyes(gs, 52 + (frame / 3) % 2, y + 2, Down, true, cGold);
        Font::Draw(screen, 70, y - 6, W(SayGhosts), cWhite, 1, cBlack);
        Font::Draw(screen, 70, y + 5, "250  500  1000  2000", cGold, 1, cBlack);
        y += 30;
        Centred(y, W(SayTreasures), cCream);
        y += 16;
        for (int i = 0; i < 8; i++) {
            const int x = 30 + (i % 4) * 56, yy = y + 12 + (i / 4) * 42;
            screen.Draw(spr[(size_t)(MAZE_MUSHROOM_F + i)], x, yy);
            const std::string p = std::to_string(TreasureScore[i]);
            Font::Draw(screen, x - Font::Width(p) / 2, yy + 13, p, cWhite, 1, cBlack);
        }
        y += 100;
        Centred(y, W(SayBonusLife), cGold);
        screen.Draw(spr[MAZE_CLOVER_LEAF], 12, y + 3);
        screen.Draw(spr[MAZE_CLOVER_LEAF], ScreenW - 12, y + 3);
    } else {
        Centred(46, W(SayHighScores), cCream, 2);
        DrawScoreTable(74, -1);
    }
    if ((frame / 30) % 2 == 0) Centred(ScreenH - 18, W(SayPressFire), cWhite);
}

// ---- drawing the play ---------------------------------------------------------------------------------------------------------
void KashGobbler::DrawPlay(bool flashLit, bool showGhosts, bool showHero) {
    DrawMaze(flashLit);
    if (showGhosts)
        for (int i = 0; i < 4; i++)
            if (i != eaten) DrawGhost(ghosts[i]);
    if (showHero) DrawHero(hero.x / Unit, hero.y / Unit + MazeY);
    DrawParticles();
    DrawHud();
}

void KashGobbler::DrawMaze(bool flashLit) {
    const int hall = HallOf(level);
    if (flashLit) {
        if (wallsLit.size() != walls[hall].size()) BuildWalls(hall, wallsLit, true);
    } else
        wallsLit.clear();
    const std::vector<uint8_t> &bg = flashLit ? wallsLit : walls[hall];
    screen.Clear(cBox);
    std::memcpy(&screen.px[(size_t)MazeY * ScreenW], bg.data(), bg.size());
    // the wardrobe's door: a shimmer
    const Theme &th = themes[hall];
    const int dy = MazeY + DoorRow * Tile + Tile / 2 - 1;
    for (int x = DoorCol * Tile - 3; x < DoorCol * Tile + Tile + 3; x++) {
        screen.Pixel(x, dy, ((x + frame / 3) % 4 == 0) ? cWhite : cGlow);
        screen.Pixel(x, dy + 1, ((x + frame / 3) % 4 == 2) ? cWhite : th.circle);
    }
    // the kashes, and the magic balls changing colour as Twinsen's do
    for (int r = 0; r < Rows; r++)
        for (int c = 0; c < Cols; c++) {
            const char ch = grid[r][c];
            const int x = c * Tile + Tile / 2, y = MazeY + r * Tile + Tile / 2;
            if (ch == '.') screen.Draw(spr[MAZE_KASH_DOT], x, y);
            else if (ch == 'o') {
                screen.Draw(spr[(size_t)(MAZE_BALL_M8 + (frame / 12) % 4)], x, y);
                if ((frame / 6) % 4 == 0) screen.Pixel(x - 6, y, cWhite), screen.Pixel(x + 6, y, cWhite), screen.Pixel(x, y - 6, cWhite), screen.Pixel(x, y + 6, cWhite);
            }
        }
    // the treasure, blinking when it's about to go
    if (treasureTimer > 0 && (treasureTimer > 120 || (treasureTimer / 6) % 2))
        screen.Draw(spr[(size_t)(MAZE_MUSHROOM_F + std::min(7, level - 1))], 9 * Tile + Tile / 2,
                    MazeY + TreasureRow * Tile + Tile / 2 - 2 + (int)std::lround(std::sin(frame * 0.1f) * 1.5f));
    // Blippo's warning sparkle, a ring closing on it
    const Ghost &b = ghosts[Blippo];
    if (b.warn > 0) {
        const int x = b.warnCol * Tile + Tile / 2, y = MazeY + b.warnRow * Tile + Tile / 2;
        screen.Draw(spr[(b.warn / 4) % 2 ? MAZE_SPARKBIG_BIG : MAZE_SPARK_SMALL], x, y);
        screen.Circle(x, y, 3 + b.warn / 6, cGhost[Blippo], false);
    }
}

void KashGobbler::DrawHud() {
    screen.Fill(0, 0, ScreenW, MazeY - 2, cBox);
    char buf[16];
    Font::Draw(screen, 4, 3, W(SayScore), cDim);
    std::snprintf(buf, sizeof buf, "%d", score);
    Font::Draw(screen, 4, 13, buf, cWhite, 1, cBlack);
    std::snprintf(buf, sizeof buf, "%d", std::max(scores.Best(), demo ? 0 : score));
    Font::Centre(screen, 3, W(SayBest), cDim);
    Font::Centre(screen, 13, buf, cGold, 1, cBlack);
    const std::string lv = W(SayLevel);
    Font::Draw(screen, ScreenW - 4 - Font::Width(lv), 3, lv, cDim);
    std::snprintf(buf, sizeof buf, "%d", level);
    Font::Draw(screen, ScreenW - 4 - Font::Width(buf), 13, buf, cWhite, 1, cBlack);
    // below: the spare lives (clover leaves, as Twinsen's) and the treasures eaten
    const int by = MazeY + MazeH;
    screen.Fill(0, by, ScreenW, ScreenH - by, cBox);
    for (int i = 0; i < lives - 1 && i < 6; i++) screen.Draw(spr[MAZE_CLOVER_LEAF], 10 + i * 13, by + 12);
    const int n = (int)eatenTreasures.size();
    for (int i = 0; i < n && i < 6; i++) screen.Draw(spr[(size_t)(MAZE_MUSHROOM_F + eatenTreasures[(size_t)(n - 1 - i)])], ScreenW - 12 - i * 20, by + 12);
}

const Sprite &KashGobbler::HeroSprite(Dir face, int key, bool open) const {
    switch (face) {
    case Right: return spr[(size_t)(MAZE_SPHERO_RIGHT0S + key * 2 + (open ? 1 : 0))];
    case Left: return spr[(size_t)(MAZE_SPHERO_LEFT0S + key * 2 + (open ? 1 : 0))];
    case Up: return spr[(size_t)(MAZE_SPHERO_UP0 + key)];
    default: return spr[(size_t)(MAZE_SPHERO_DOWN0S + key * 2 + (open ? 1 : 0))];
    }
}

void KashGobbler::DrawHero(int sx, int sy) {
    const Sprite &s = HeroSprite(hero.face, hero.moving ? (hero.walk / 4) % 7 : 0, hero.open);
    screen.Draw(s, sx, sy - 3);
    if (sx < 12) screen.Draw(s, sx + ScreenW, sy - 3);
    if (sx > ScreenW - 12) screen.Draw(s, sx - ScreenW, sy - 3);
}

// A ghost's eyes: two glowing slits near the top of its head, a pixel towards where it looks; spellbound, two small gold dots
void KashGobbler::DrawEyes(const Sprite &s, int x, int y, Dir look, bool sooty, uint8_t colour) {
    int top = -1, sum = 0, n = 0;
    for (int yy = 0; yy < s.h && top < 0; yy++)
        for (int xx = 0; xx < s.w; xx++)
            if (s.px[(size_t)yy * s.w + xx]) top = yy;
    if (top < 0) return;
    const int k = s.w >= 30 ? 2 : 1; // (twice the size on the big ghosts)
    for (int yy = top; yy < std::min(s.h, top + 4 * k); yy++)
        for (int xx = 0; xx < s.w; xx++)
            if (s.px[(size_t)yy * s.w + xx]) sum += xx, n++;
    const int lx = look == Left ? -1 : look == Right ? 1 : 0, ly = look == Up ? -1 : look == Down ? 1 : 0;
    const int hx = x - s.ox + (n ? sum / n : s.w / 2) + lx * k, ey = y - s.oy + top + 4 * k + ly * k;
    if (sooty) {
        screen.Fill(hx - 2 * k, ey, k, k, colour), screen.Fill(hx + 2 * k - (k - 1), ey, k, k, colour);
        return;
    }
    for (int ex : {hx - 3 * k, hx + 2 * k}) {
        screen.Fill(ex, ey - k, 2 * k, 3 * k, cBlack);
        screen.Fill(ex + (lx > 0 ? k : 0), ey - k, k, 3 * k, colour);
    }
}

void KashGobbler::DrawSpriteDither(const Sprite &s, int x, int y, const uint8_t *remap, int ph) {
    const int left = x - s.ox, top = y - s.oy;
    for (int sy = 0; sy < s.h; sy++)
        for (int sx = 0; sx < s.w; sx++) {
            const uint8_t c = s.px[(size_t)sy * s.w + sx];
            if (c && !((left + sx + top + sy + ph) & 1)) screen.Pixel(left + sx, top + sy, remap ? remap[c] : c);
        }
}

void KashGobbler::DrawGhostBody(const Sprite &s, int x, int y, const Ghost &g, bool sooty, bool dither) {
    if (sooty) {
        // spellbound: soot, rimmed in kash gold
        for (int d = 0; d < 4; d++) screen.Draw(s, x + DX[d], y + DY[d], false, nullptr, cGold);
        screen.Draw(s, x, y, false, soot);
    } else if (dither)
        DrawSpriteDither(s, x, y, g.remap, frame / 2);
    else
        screen.Draw(s, x, y, false, g.remap);
}

void KashGobbler::DrawGhost(const Ghost &g) {
    int x = g.x / Unit;
    const int y = g.y / Unit + MazeY + (int)std::lround(std::sin((frame + g.mind * 20) * 0.12f) * 1.2f) - 3;
    const int base = g.look == Left ? MAZE_GHOST_L0 : (g.look == Right ? MAZE_GHOST_R0 : MAZE_GHOST_C0);
    const Sprite &s = spr[(size_t)(base + (frame / 8 + g.mind) % 4)];
    if (g.state == GS::Eyes || g.state == GS::Entering) {
        // only its eyes, flying home, a trail of sparks behind them
        for (int k = 1; k <= 3; k++)
            if ((frame + k) % 2) screen.Pixel(x - DX[g.look] * k * 3, y - 6 - DY[g.look] * k * 3, cGhost[g.mind]);
        DrawEyes(s, x, y, g.look, false, cCream);
        return;
    }
    if (g.mind == Blippo && g.warn > 0 && (g.warn / 3) % 2) return; // (flickering before it goes)
    bool sooty = g.frightened;
    if (sooty && fright < 120 && (fright / 10) % 2) sooty = false; // (the spell wearing off: flashing back)
    if (sooty) x += (frame / 3) % 2;                               // (shivering)
    const bool inWall = g.mind == Seepy && g.state == GS::Out && !Open(g.x / TileU, g.y / TileU);
    for (int copy = -1; copy <= 1; copy++) {
        const int cx = x + copy * ScreenW;
        if (cx < -12 || cx > ScreenW + 12) continue;
        DrawGhostBody(s, cx, y, g, sooty, inWall && !sooty);
        DrawEyes(s, cx, y, g.look, sooty, sooty ? cGold : cCream);
    }
}

void KashGobbler::DrawParticles() {
    for (size_t i = 0; i < parts.size();) {
        Particle &p = parts[i];
        p.x += p.vx, p.y += p.vy, p.vy += 2;
        if (--p.life <= 0) {
            parts[i] = parts.back();
            parts.pop_back();
            continue;
        }
        screen.Pixel(p.x / 16, p.y / 16, p.colour);
        i++;
    }
    for (size_t i = 0; i < popups.size();) {
        Popup &p = popups[i];
        if (--p.life <= 0) {
            popups[i] = popups.back();
            popups.pop_back();
            continue;
        }
        Font::Draw(screen, p.x - Font::Width(p.text) / 2, p.y - (60 - p.life) / 6, p.text, p.colour, 1, cBlack);
        i++;
    }
}

void KashGobbler::Banner(int y, const std::string &t, uint8_t c) {
    const int w = Font::Width(t) + 10;
    screen.Fill((ScreenW - w) / 2, y - 3, w, 13, cBox);
    screen.Box((ScreenW - w) / 2, y - 3, w, 13, cDim);
    Font::Centre(screen, y, t, c, 1, cBlack);
}

} // namespace

std::unique_ptr<Game> MakeMaze(const Env &env) {
    auto g = std::make_unique<KashGobbler>(env);
    if (!g->Load(env.data)) return nullptr;
    return g;
}

} // namespace ArcKit

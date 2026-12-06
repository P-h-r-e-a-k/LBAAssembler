// SHOOTER: SAUCER SIEGE, the arcade's fixed shooter. Baldino's rocket (the ship he crash-lands on Otringal) holds the bottom of the
// screen over Twinsun against the Esmers' saucers, wave after wave, behind four clover leaves that shots eat away.
//
// The rules:
// - A wave flies in along its own curves into its own formation (eight of them, then round again, harder), which sways from side to
//   side, breathes, and creeps lower the longer it lives; a formation that reaches the rocket's row lands, and costs a life.
// - The fleet: drones (gold) drop slow plasma that a bolt can burst; raiders (green) drop fast needles and dive the most; scouts (teal)
//   drop zigzags and weave as they dive; the royal saucer takes two hits, aims its sparks, and once hit (red hot) fires three at a time
//   from the fourth wave. A saucer opens its door and glows before it drops anything. From the second wave saucers leave the formation
//   to dive at the rocket, feet out to land on it, worth double while they dive.
// - The collector, the Esmers' kash collector, hops across the top now and then. Shot, it is worth more the sooner, and spills its kashes
//   (caught, 50, 100, 150...) and one prize: the heart (a shield for one hit), the magic flask (twin bolts for fifteen seconds), the
//   clover (the four leaves grow back).
// - A cleared wave pays for what is left of the clovers. An extra ship at 6,000 points, then every 20,000.
//
// Controls: left and right fly, fire shoots (held, it repeats), start pauses. Fire or start begins a game from the title.
#include "ARCKIT.H"
#include "ARCSPR_SHOOT.H"

#include <algorithm>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>

namespace ArcKit {
namespace {

constexpr int ScreenW = 224, ScreenH = 288;
constexpr float Pi = 3.14159265f;
constexpr float ShipY = 250;                            // the rocket's middle
constexpr int CoverTop = 202, CoverW = 26, CoverH = 24; // the clover leaves
constexpr int CoverCount = 4;
constexpr int Cols = 7, Rows = 6, SlotW = 24, SlotH = 18;
constexpr float FormTop = 46;  // the formation's first row as a wave comes in
constexpr float LandY = 234;   // a saucer in formation whose bottom is this low has landed
constexpr float PlanetY = 264; // the top of Twinsun's curve, at the screen's middle

// (a test build, -DSHOOTER_AUTOPILOT: the demo's pilot flies the player's games too, to play them through by itself, and what
// happens is written to stderr frame by frame)
#ifdef SHOOTER_AUTOPILOT
constexpr bool kAutopilot = true;
#define TESTLOG(...) fprintf(stderr, __VA_ARGS__)
#else
constexpr bool kAutopilot = false;
#define TESTLOG(...) ((void)0)
#endif

// ---- the words on the screen in the game's six languages (the font has no accents) ---------------------------------------------
enum Word {
    W_PRESS_FIRE, W_FREE_PLAY, W_GAME_OVER, W_WAVE, W_GET_READY, W_WAVE_CLEARED, W_CLOVER_BONUS, W_HIGH_SCORES, W_SCORE, W_HI_SCORE,
    W_ENTER_INITIALS, W_FINE_SCORE, W_DEMO, W_PAUSE, W_EXTRA_SHIP, W_SHIELD, W_TWIN_SHOT, W_CLOVERS_REGROW, W_FLEET, W_PTS, W_TWO_HITS,
    W_DIVING, W_VERSUS, W_ROCKET, W_ROYAL, W_SCOUT, W_RAIDER, W_DRONE, W_COLLECTOR, W_PRIZES, W_COUNT
};
const char *const kWords[W_COUNT][6] = {
    {"PRESS FIRE", "APPUIE SUR FEU", "FEUER DRUECKEN", "PULSA FUEGO", "PREMI FUOCO", "PRIME FOGO"},
    {"FREE PLAY", "JEU LIBRE", "FREIES SPIEL", "JUEGO LIBRE", "GIOCO LIBERO", "JOGO LIVRE"},
    {"GAME OVER", "PARTIE TERMINEE", "SPIEL VORBEI", "FIN DEL JUEGO", "FINE PARTITA", "FIM DE JOGO"},
    {"WAVE", "VAGUE", "WELLE", "OLEADA", "ONDATA", "VAGA"},
    {"GET READY", "PREPARE-TOI", "MACH DICH BEREIT", "PREPARATE", "PREPARATI", "PREPARA-TE"},
    {"WAVE CLEARED", "VAGUE REPOUSSEE", "WELLE ABGEWEHRT", "OLEADA SUPERADA", "ONDATA RESPINTA", "VAGA VENCIDA"},
    {"CLOVER BONUS", "BONUS TREFLES", "KLEE-BONUS", "BONUS TREBOLES", "BONUS QUADRIFOGLI", "BONUS TREVOS"},
    {"HIGH SCORES", "MEILLEURS SCORES", "BESTENLISTE", "MEJORES MARCAS", "MIGLIORI PUNTI", "MELHORES PONTOS"},
    {"SCORE", "SCORE", "PUNKTE", "PUNTOS", "PUNTI", "PONTOS"},
    {"HI-SCORE", "RECORD", "REKORD", "RECORD", "RECORD", "RECORDE"},
    {"ENTER YOUR INITIALS", "ENTRE TES INITIALES", "GIB DEINE INITIALEN EIN", "ESCRIBE TUS INICIALES", "INSERISCI LE INIZIALI",
     "ESCREVE AS INICIAIS"},
    {"A FINE SCORE!", "BEAU SCORE !", "TOLLE PUNKTZAHL!", "GRAN PUNTUACION!", "OTTIMO PUNTEGGIO!", "OTIMA PONTUACAO!"},
    {"DEMO", "DEMO", "DEMO", "DEMO", "DEMO", "DEMO"},
    {"PAUSE", "PAUSE", "PAUSE", "PAUSA", "PAUSA", "PAUSA"},
    {"EXTRA SHIP", "VAISSEAU EN PLUS", "EXTRA-SCHIFF", "NAVE EXTRA", "NAVE EXTRA", "NAVE EXTRA"},
    {"SHIELD", "BOUCLIER", "SCHILD", "ESCUDO", "SCUDO", "ESCUDO"},
    {"TWIN SHOT", "TIR DOUBLE", "DOPPELSCHUSS", "DISPARO DOBLE", "COLPO DOPPIO", "TIRO DUPLO"},
    {"CLOVERS REGROW", "LES TREFLES REPOUSSENT", "KLEE WAECHST NACH", "LOS TREBOLES REBROTAN", "I QUADRIFOGLI RICRESCONO",
     "OS TREVOS VOLTAM A CRESCER"},
    {"THE ESMER FLEET", "LA FLOTTE ESMER", "DIE ESMER-FLOTTE", "LA FLOTA ESMER", "LA FLOTTA ESMER", "A FROTA ESMER"},
    {"PTS", "PTS", "PKT", "PTS", "PTI", "PTS"},
    {"2 HITS", "2 COUPS", "2 TREFFER", "2 IMPACTOS", "2 COLPI", "2 TIROS"},
    {"DIVING: DOUBLE", "EN PIQUE: DOUBLE", "IM STURZFLUG: DOPPELT", "EN PICADO: DOBLE", "IN PICCHIATA: DOPPIO", "EM PICADA: DOBRO"},
    {"BALDINO AGAINST THE ESMERS", "BALDINO CONTRE LES ESMERS", "BALDINO GEGEN DIE ESMER", "BALDINO CONTRA LOS ESMERS",
     "BALDINO CONTRO GLI ESMER", "BALDINO CONTRA OS ESMERS"},
    {"BALDINO'S ROCKET", "LA FUSEE DE BALDINO", "BALDINOS RAKETE", "EL COHETE DE BALDINO", "IL RAZZO DI BALDINO",
     "O FOGUETAO DE BALDINO"},
    {"ROYAL SAUCER", "SOUCOUPE ROYALE", "KOENIGS-UFO", "PLATILLO REAL", "DISCO REALE", "DISCO REAL"},
    {"SCOUT", "ECLAIREUR", "SPAEHER", "EXPLORADOR", "ESPLORATORE", "BATEDOR"},
    {"RAIDER", "PILLARD", "RAEUBER", "ASALTANTE", "PREDONE", "SAQUEADOR"},
    {"DRONE", "DRONE", "DROHNE", "DRON", "DRONE", "DRONE"},
    {"COLLECTOR", "COLLECTEUR", "SAMMLER", "RECAUDADOR", "ESATTORE", "COBRADOR"},
    {"SHOOT IT, CATCH ITS PRIZES", "TIRE, ATTRAPE SES PRIX", "TRIFF IHN, FANG DIE PREISE", "DISPARA, ATRAPA SUS PREMIOS",
     "COLPISCI, PRENDI I PREMI", "ACERTA, APANHA OS PREMIOS"},
};

// ---- the formations: seven columns, up to six rows; R royal, S scout, A raider, D drone ---------------------------------------
const char *const kForms[8][Rows] = {
    {"..R.R..", ".SSSSS.", "AAAAAAA", "DDDDDDD", ".DDDDD.", "......."}, // the flotilla
    {"...R...", "..SSS..", ".AAAAA.", "DDDDDDD", ".AAAAA.", "..DDD.."}, // the diamond
    {"R.....R", "SS...SS", "AA.R.AA", "DD.S.DD", "DDAAADD", "DDDDDDD"}, // the two towers
    {"R.R.R.R", "SSSSSSS", ".A.A.A.", "AAAAAAA", "DDDDDDD", "......."}, // the crown
    {".SS.SS.", "SAASAAS", ".S.R.S.", "SAASAAS", ".SS.SS.", "...D..."}, // the clover
    {"R.....R", ".AA.AA.", "..SSS..", "..SRS..", ".AA.AA.", "DD...DD"}, // the cross
    {"A.....A", "SA...AS", "DSA.ASD", ".DSRSD.", "..DDD..", "...D..."}, // the swallow
    {"R.R.R.R", "SSSSSSS", "AAAAAAA", "AAAAAAA", "DDDDDDD", "DDDDDDD"}, // the wall
};

enum class Kind : uint8_t { Drone, Raider, Scout, Royal };
enum class SState : uint8_t { Waiting, Entering, Formation, Diving, Returning, Dead };
enum class BombKind : uint8_t { Plasma, Needle, Zig, Spark };
enum Prize { P_KASH, P_HEART, P_FLASK, P_CLOVER };

struct Saucer {
    Kind kind = Kind::Drone;
    SState st = SState::Waiting;
    int col = 0, row = 0, hp = 1;
    float x = 0, y = 0;                         // its middle
    float sx = 0, sy = 0, cx = 0, cy = 0, t = 0; // its way in: from (sx, sy), bent towards (cx, cy), to its place
    int delay = 0;
    int charge = 0; // > 0: its door open and glowing, something about to drop
    int flash = 0;  // a hit that didn't finish it
    float vx = 0, vy = 0;
    int diveT = 0;
    bool diveBombed = false, angry = false;
};
struct Bolt {
    float x, y;
};
struct Bomb {
    BombKind kind;
    float x, y, vx, vy, x0;
    int t;
};
struct Loot {
    int what;
    float x, y, vx, vy;
    int t;
};
struct Spark { // a particle: kind 0 a dot of its colour, 1 a cinder (its colour from its age), 2 a twinkle
    float x, y, vx, vy;
    int life, max;
    uint8_t c, kind;
};
struct Ring { // a ring growing from r0 to r1 as it fades; filled, a fireball
    float x, y, r0, r1;
    int life, max;
    uint8_t c;
    bool fill = false;
};
struct Ghost { // a sprite's shape flashing white, then yellow, where it blew up
    int sprite;
    float x, y;
    int life;
};
struct Popup {
    float x, y;
    int life;
    std::string text;
    uint8_t c;
};
struct Star {
    float x, y, speed;
    uint8_t c;
};

float Smooth(float t) { return t <= 0 ? 0 : (t >= 1 ? 1 : t * t * (3 - 2 * t)); }

class Siege : public Game {
  public:
    explicit Siege(const Env &e) : Game(ScreenW, ScreenH), env(e) {}
    bool Load();
    void Tick() override;
    const uint8_t *Palette() const override { return sheet.Palette(); }
    const char *Title() const override { return "SAUCER SIEGE"; }
    const char *Byline() const override { return "BALDINO AGAINST THE ESMERS"; }

  private:
    enum class Mode { Title, Play, Enter } mode = Mode::Title;
    enum class Phase { Ready, Fight, Dying, Cleared, Over } phase = Phase::Ready;

    Env env;
    Sheet sheet;
    Scores scores;
    Initials initials;
    Rng rng{0x5A0CE125u}, look{0x0B5E55EDu}; // (rng: the game's own; look: the twinkles, the sparks, the shake)
    int lang = 0;
    unsigned frame = 0;

    // the palette's colours
    uint8_t cWhite = 0, cGrey = 0, cYellow = 0, cGold = 0, cCyan = 0, cRed = 0, cGreen = 0, cOrange = 0, cPink = 0, cShadow = 0;
    uint8_t redHot[256] = {}; // the royal once hit: its gold gone red

    // the title
    int page = 0, pageT = 0, newRank = -1;

    // the game
    bool demo = false, paused = false;
    unsigned lastIn = 0, in = 0, inPressed = 0;
    int phaseT = 0, score = 0, lives = 3, wave = 1, nextExtra = 6000, total = 0;
    int collectorsShot = 0, chain = 0, bonus = 0, shake = 0, humTier = -1, idleT = 0;
    struct Ship {
        float x = 112, vx = 0;
        bool alive = true, shield = false;
        int invuln = 0, twin = 0, cool = 0, repeat = 0;
    } ship;
    struct Form {
        float x = 0, top = FormTop, phase = 0, breath = 0, spread = 1;
        int creepT = 0;
        bool entered = false, retreat = false;
    } form;
    struct Collector {
        bool on = false;
        float x = 0, y = 0, hx0 = 0, hx1 = 0;
        int dir = 1, hop = 0, hopT = 0, pause = 0, t = 0, timer = 900;
    } coll;
    int bombT = 90, diveT = 300;
    std::vector<Saucer> saucers;
    std::vector<Bolt> bolts;
    std::vector<Bomb> bombs;
    std::vector<Loot> loot;
    std::vector<Spark> sparks;
    std::vector<Ring> rings;
    std::vector<Ghost> ghosts;
    std::vector<Popup> popups;
    std::vector<Star> stars;
    std::vector<uint8_t> clover;             // a whole clover leaf, CoverW x CoverH
    std::vector<uint8_t> covers[CoverCount]; // the four, eaten away
    int coverFull = 0;                       // a whole leaf's pixels
    std::vector<uint8_t> planet;             // Twinsun's curve under the rocket, the screen's size, 0 not drawn
    int twinkleStar = -1, twinkleT = 0;

    // the sounds
    Sound sShot, sPop, sClank, sBoom, sBoomLow, sPlasma, sNeedle, sZig, sSparkShot, sDive, sCollector, sChip, sShieldPop, sBurst, sPrize,
        sBlip, sLand, sNextWave;
    Sound jStart, jClear, jLose, jOver, jExtra, jTable, jTitle;

    const char *T(Word w) const { return kWords[w][lang]; }
    int Difficulty() const { return std::min(wave - 1, 14); }

    // ---- setting up
    void MakeColours();
    void MakeSounds();
    void MakeClover();
    void MakePlanet();
    void MakeStars();

    // ---- the game
    void NewGame(bool asDemo);
    void StartWave();
    void SetPhase(Phase p) { phase = p, phaseT = 0; }
    void TickPlay();
    unsigned DemoButtons();
    void UpdateShip();
    void UpdateBolts();
    void UpdateForm();
    void UpdateSaucers();
    void Attack();
    void UpdateBombs();
    void UpdateCollector();
    void UpdateLoot();
    void UpdateEffects();
    void FireBomb(Saucer &s);
    void HitSaucer(Saucer &s);
    void HitCollector();
    void HurtShip();
    void AddScore(int points);
    float SlotX(int col) const { return 112 + form.x + (col - 3) * SlotW * form.spread; }
    float SlotY(int row) const { return form.top + row * SlotH; }
    bool ShipCovers(float x, float y) const;
    bool CoverAt(int x, int y) const;
    void Bite(int x, int y, int r);
    void RegrowCovers();
    int CoverLeft(int i) const { return 34 + i * 52 - CoverW / 2; }
    void Explode(float x, float y, int ramp, int count, float speed);
    void Say(float x, float y, const std::string &text, uint8_t c, int life = 50);

    // ---- drawing
    void Put(int id, float x, float y, const uint8_t *remap = nullptr, int solid = -1);
    void DrawBack();
    void DrawWorld();
    void DrawHud();
    void DrawSaucer(const Saucer &s);
    void DrawCovers();
    void Gradient(int y, const std::string &text, int scale, int ramp, int top, int bottom);
    void Centre(int y, const std::string &text, uint8_t c, int scale = 1) { Font::Centre(screen, y, text, c, scale, cShadow); }
    void Heading(int y, const std::string &text, uint8_t c) { Centre(y, text, c, Font::Width(text, 2) <= ScreenW - 8 ? 2 : 1); }
    void Banner(int y, int h, uint8_t edge); // a dark band across the screen behind a message, its edges lit
    int SaucerSprite(Kind k, int state) const; // state: 0 off, 1 lit, 2 door, 3 feet

    // ---- the title and the table
    void TickTitle();
    void DrawLogoPage();
    void DrawCastPage();
    void DrawTablePage();
    void TickEnter();
};

// ================================================================================================================================
// setting up

bool Siege::Load() {
    if (!sheet.Load(env.data + "/SHOOTER.SPR") || sheet.Count() < SHOOT_COUNT) return false;
    lang = std::max(0, std::min(5, env.language));
    scores.Load(env.scores, ARC_GAME_SHOOTER);
    MakeColours();
    MakeSounds();
    MakeClover();
    MakePlanet();
    MakeStars();
    return true;
}

void Siege::MakeColours() {
    cWhite = sheet.Nearest(250, 250, 250);
    cGrey = sheet.Nearest(170, 170, 160);
    cYellow = 245;
    cGold = sheet.Nearest(240, 190, 90);
    cCyan = sheet.Nearest(120, 230, 240);
    cRed = sheet.Nearest(230, 60, 50);
    cGreen = sheet.Nearest(110, 220, 120);
    cOrange = 242;
    cPink = sheet.Nearest(250, 150, 160);
    cShadow = sheet.Nearest(20, 16, 24);
    sheet.Ramp(redHot, 6, 4);
}

// Every sound and every jingle is the game's own: a bolt's rising zip, the saucers' throb (no march), a dive's falling whistle, the
// collector's bubbling, the kashes' chink climbing with each one caught.
void Siege::MakeSounds() {
    using W = Wave;
    sShot = {{W::Square, 700, 1900, 0.55f, 0.35f, 45, 0.25f}, {W::Square, 1900, 1500, 0.35f, 0.0f, 45, 0.25f}};
    sPop = {{W::Noise, 6000, 3000, 0.9f, 0.5f, 60, 0.5f}, {W::Square, 420, 90, 0.5f, 0.0f, 90, 0.5f}, {W::Noise, 2400, 500, 0.5f, 0, 220, 0.5f}};
    sClank = {{W::Square, 1250, 1180, 0.6f, 0.3f, 50, 0.5f}, {W::Triangle, 2600, 2500, 0.6f, 0.0f, 160, 0.5f}};
    sBoom = {{W::Noise, 3500, 900, 1.0f, 0.7f, 260, 0.5f}, {W::Noise, 900, 90, 0.7f, 0.0f, 900, 0.5f}};
    sBoomLow = {{W::Saw, 260, 40, 0.8f, 0.0f, 900, 0.5f}};
    sPlasma = {{W::Triangle, 460, 170, 0.6f, 0.0f, 110, 0.5f}};
    sNeedle = {{W::Square, 2300, 1300, 0.3f, 0.0f, 45, 0.125f}};
    sZig = {{W::Triangle, 600, 950, 0.5f, 0.3f, 45, 0.5f}, {W::Triangle, 950, 500, 0.3f, 0.0f, 60, 0.5f}};
    sSparkShot = {{W::Saw, 1700, 380, 0.45f, 0.0f, 110, 0.5f}};
    sDive = {{W::Square, 1500, 460, 0.28f, 0.16f, 900, 0.5f}};
    sCollector = Tune(W::Triangle, "E6 B6 G#6 B6 E6 C#7 G#6 C#7", 55, 0.35f);
    sChip = {{W::Noise, 7500, 7500, 0.4f, 0.0f, 30, 0.5f}};
    sShieldPop = {{W::Triangle, 300, 1400, 0.6f, 0.0f, 260, 0.5f}};
    sBurst = {{W::Square, 900, 260, 0.4f, 0.0f, 70, 0.5f}};
    sPrize = Tune(W::Square, "C5 G5 C6 E6 G6:2", 45, 0.5f, 0.25f);
    sBlip = {{W::Square, 880, 880, 0.4f, 0.0f, 35, 0.5f}};
    sLand = {{W::Saw, 90, 50, 0.7f, 0.0f, 700, 0.5f}};
    sNextWave = Tune(W::Square, "C5 G5 C6:3", 70, 0.4f, 0.5f);

    jStart = Tune(W::Square, "G4 C5 E5 G5 - E5 G5:2 C6:4 - D6 C6 G5 A5:4", 85, 0.5f, 0.5f);
    jClear = Tune(W::Square, "C5 E5 G5 C6 B5 G5 A5:2 B5:2 D6:2 C6:6", 70, 0.5f, 0.25f);
    jLose = Tune(W::Triangle, "A5 E5 F5 C5 D5:2 A4:2 G#4:6", 95, 0.7f);
    jOver = Tune(W::Square, "A4:2 G4 E4:2 D4 C4:2 D4 E4 A3:8", 150, 0.45f, 0.5f);
    jExtra = Tune(W::Square, "E6 G6 E6 G6 C7:4", 60, 0.45f, 0.25f);
    jTable = Tune(W::Triangle, "C5 E5 G5 C6 E6 G6 E6 C7:6", 60, 0.7f);
    // the title coming round: a short sting of its own
    jTitle = Tune(W::Square, "E5 B5 G5 E6 - D6 B5 C6 D6 E6:4", 80, 0.5f, 0.25f);
}

// A clover leaf of four hearts, their points meeting in the middle, lit from the top left, a vein down each and a stem below: the
// cover the shots eat into.
void Siege::MakeClover() {
    clover.assign(CoverW * CoverH, 0);
    const float cx = 12.5f, cy = 10.5f;
    const int green = 8;
    for (int y = 0; y < CoverH; y++)
        for (int x = 0; x < CoverW; x++) {
            const float px = x + 0.5f - cx, py = y + 0.5f - cy;
            for (int q = 0; q < 4; q++) {
                const float dx = (q & 1) ? 0.7071f : -0.7071f, dy = (q & 2) ? 0.7071f : -0.7071f; // the leaf's way out
                const float along = px * dx + py * dy, across = -px * dy + py * dx;
                // its two lobes, and the point between them
                const float l1 = (along - 6.6f) * (along - 6.6f) + (across - 2.7f) * (across - 2.7f);
                const float l2 = (along - 6.6f) * (along - 6.6f) + (across + 2.7f) * (across + 2.7f);
                const bool lobe = l1 < 4.4f * 4.4f || l2 < 4.4f * 4.4f;
                const bool point = along > 0.6f && along < 7.5f && std::fabs(across) < along * 0.95f;
                if (!lobe && !point) continue;
                // the light: from the top left, brighter towards the leaf's own middle
                const float lx = px - dx * 6.0f, ly = py - dy * 6.0f, d = std::sqrt(lx * lx + ly * ly) + 0.001f;
                float step = 9.0f + 2.6f * (-(lx * 0.6f + ly * 0.8f) / d) - d * 0.22f;
                if (std::fabs(across) < 0.55f && along > 1.5f && along < 9.5f) step = 6; // the vein
                clover[y * CoverW + x] = (uint8_t)(green * 16 + std::max(4, std::min(13, (int)std::lround(step))));
                break;
            }
        }
    // the stem, down between the lower leaves and away to the right
    for (int y = 12; y < CoverH; y++) {
        const int x = 12 + (y - 12) * (y - 12) / 14;
        for (int k = 0; k < 2; k++)
            if (!clover[y * CoverW + x + k]) clover[y * CoverW + x + k] = (uint8_t)(green * 16 + 6 + k * 2);
    }
    // a darker edge round it all
    const std::vector<uint8_t> copy = clover;
    for (int y = 0; y < CoverH; y++)
        for (int x = 0; x < CoverW; x++) {
            if (!copy[y * CoverW + x]) continue;
            const bool edge = x == 0 || y == 0 || x == CoverW - 1 || y == CoverH - 1 || !copy[y * CoverW + x - 1] ||
                              !copy[y * CoverW + x + 1] || !copy[(y - 1) * CoverW + x] || !copy[(y + 1) * CoverW + x];
            if (edge) clover[y * CoverW + x] = (uint8_t)(green * 16 + 3);
        }
    coverFull = 0;
    for (uint8_t c : clover) coverFull += c ? 1 : 0;
    RegrowCovers();
}

// Twinsun's curve along the bottom: the sea dark under a bright rim of air, a few islands
void Siege::MakePlanet() {
    planet.assign(ScreenW * ScreenH, 0);
    const float r = 700, cyp = PlanetY + r;
    auto hash = [](int x, int y) {
        uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return (int)((h ^ (h >> 16)) & 0xFFFF);
    };
    for (int x = 0; x < ScreenW; x++) {
        const float dx = x + 0.5f - 112, top = cyp - std::sqrt(r * r - dx * dx);
        for (int y = std::max(0, (int)top - 1); y < ScreenH; y++) {
            const float d = y + 0.5f - top;
            uint8_t c;
            if (d < 0) c = 12 * 16 + 5;
            else if (d < 1) c = 10 * 16 + 13;
            else if (d < 2) c = 12 * 16 + 9;
            else if (d < 4) c = 12 * 16 + 5;
            else {
                c = (uint8_t)(12 * 16 + 3 - (d > 12 ? 1 : 0));
                // the islands: blobs of a coarse noise, flattened by the curve
                const int gx = (int)(x / 9.0f), gy = (int)(d / 3.0f);
                const int n = (hash(gx, gy) + hash(gx + 1, gy) + hash(gx, gy + 1)) / 3;
                if (n > 0xA800) c = (uint8_t)(8 * 16 + 3 + ((x + y) % 5 == 0 ? 1 : 0));
            }
            planet[(size_t)y * ScreenW + x] = c;
        }
    }
}

void Siege::MakeStars() {
    stars.clear();
    for (int i = 0; i < 70; i++) {
        const int layer = i % 3;
        Star s;
        s.x = (float)look.Range(0, ScreenW - 1);
        s.y = (float)look.Range(0, ScreenH - 1);
        s.speed = layer == 0 ? 0.10f : (layer == 1 ? 0.25f : 0.55f);
        s.c = layer == 0 ? (uint8_t)(3 * 16 + 5) : (layer == 1 ? (uint8_t)(13 * 16 + 9) : (uint8_t)(3 * 16 + 14));
        stars.push_back(s);
    }
}

// ================================================================================================================================
// the frame

void Siege::Tick() {
    frame++;
    for (Star &s : stars) {
        s.y += s.speed;
        if (s.y >= ScreenH) s.y -= ScreenH, s.x = (float)look.Range(0, ScreenW - 1);
    }
    if (twinkleT > 0) twinkleT--;
    else if (look.Chance(3)) twinkleStar = look.Range(0, (int)stars.size() - 1), twinkleT = 18;
    switch (mode) {
    case Mode::Title: TickTitle(); break;
    case Mode::Play: TickPlay(); break;
    case Mode::Enter: TickEnter(); break;
    }
}

// ================================================================================================================================
// the game

void Siege::NewGame(bool asDemo) {
    demo = asDemo;
    synth.StopAll();
    synth.volume = 0.6f;
    rng = Rng(demo ? 0xDE3011u + (frame & 0xFF) : 0x5A0CE125u + frame);
    score = 0, lives = 3, wave = 1, nextExtra = 6000, collectorsShot = 0, paused = false, idleT = 0, humTier = -1;
    ship = Ship();
    loot.clear(), sparks.clear(), rings.clear(), ghosts.clear(), popups.clear();
    lastIn = held;
    mode = Mode::Play;
    StartWave();
    synth.Play(0, jStart);
}

void Siege::StartWave() {
    const int D = Difficulty();
    const char *const *f = kForms[(wave - 1) % 8];
    saucers.clear();
    bolts.clear(), bombs.clear();
    form = Form();
    if (coll.on) synth.Stop(6);
    coll.on = false, coll.timer = 300 + rng.Range(0, 240);
    bombT = 120, diveT = 360 - std::min(D, 8) * 15;
    RegrowCovers();
    // the way in: rained down by columns, swept in from the sides row by row, or spiralled down from the middle
    const int style = (wave - 1) % 3;
    int order = 0;
    for (int r = 0; r < Rows; r++)
        for (int c = 0; c < Cols; c++) {
            const char ch = f[r][c];
            if (ch == '.' || ch == 0) continue;
            Saucer s;
            s.kind = ch == 'R' ? Kind::Royal : (ch == 'S' ? Kind::Scout : (ch == 'A' ? Kind::Raider : Kind::Drone));
            s.hp = s.kind == Kind::Royal ? 2 : 1;
            s.col = c, s.row = r;
            const float tx = SlotX(c);
            if (style == 0) {
                s.sx = tx + (c - 3) * 6.0f, s.sy = -14.0f - r * 6;
                s.cx = tx - (c - 3) * 10.0f, s.cy = 40.0f + r * 12;
                s.delay = 10 + c * 7 + (Rows - 1 - r) * 3;
            } else if (style == 1) {
                const int side = (r % 2) ? 1 : -1;
                s.sx = side < 0 ? -18.0f : ScreenW + 18.0f, s.sy = 120.0f - r * 10;
                s.cx = 112.0f - side * 30.0f, s.cy = 190.0f - r * 8;
                s.delay = 10 + r * 26 + (side < 0 ? Cols - 1 - c : c) * 5;
            } else {
                const int side = (c % 2) ? 1 : -1;
                s.sx = 112.0f + side * 24.0f, s.sy = -16.0f;
                s.cx = side < 0 ? -50.0f : ScreenW + 50.0f, s.cy = 150.0f;
                s.delay = 10 + order * 5;
            }
            s.x = s.sx, s.y = s.sy;
            saucers.push_back(s);
            order++;
        }
    total = (int)saucers.size();
    SetPhase(Phase::Ready);
    TESTLOG("%u wave %d: %d saucers\n", frame, wave, total);
}

// The demo's pilot: it wants to be under a falling prize, the collector or the lowest saucer, out from under the clovers; it goes to
// the nearest place to that which nothing falling will reach while it gets there and waits, and fires when a saucer is over it
unsigned Siege::DemoButtons() {
    if (!ship.alive) return 0;
    // where each falling thing crosses the rocket's row, and in how many frames
    struct Threat {
        float x, t, reach;
    };
    std::vector<Threat> threats;
    for (const Bomb &b : bombs) {
        if (b.y > ShipY + 6) continue;
        const float t = std::max(0.0f, ShipY - 10 - b.y) / std::max(0.5f, b.vy);
        threats.push_back({b.kind == BombKind::Spark ? b.x + b.vx * t : (b.kind == BombKind::Zig ? b.x0 : b.x), t, b.kind == BombKind::Zig ? 8.0f : 0.0f});
    }
    // (a diver high up is a target; low down, it is a danger wider than a bomb)
    for (const Saucer &s : saucers)
        if (s.st == SState::Diving && s.y > ShipY - 80 && s.y < ShipY + 10)
            threats.push_back({s.x + s.vx * 8, std::max(0.0f, ShipY - s.y) / std::max(1.0f, s.vy), 8.0f});
    auto clear = [&](float x, float from, float to, float reach) {
        for (const Threat &th : threats)
            if (std::fabs(th.x - x) < reach + th.reach && th.t > from && th.t < to) return false;
        return true;
    };
    auto underCover = [&](float x) {
        for (int y = CoverTop; y < CoverTop + CoverH; y += 2)
            if (CoverAt((int)x, y) || CoverAt((int)x - 1, y) || CoverAt((int)x + 1, y)) return true;
        return false;
    };
    float aimX = ship.x, aimY = -1000;
    bool saucerAim = false;
    for (const Saucer &s : saucers)
        if ((s.st == SState::Formation || (s.st == SState::Diving && s.y < ShipY - 80)) &&
            (!saucerAim || s.y > aimY + 4 || (std::fabs(s.y - aimY) <= 4 && std::fabs(s.x - ship.x) < std::fabs(aimX - ship.x))))
            saucerAim = true, aimX = s.x, aimY = s.y;
    if (coll.on && coll.x > 10 && coll.x < ScreenW - 10) aimX = coll.x;
    for (const Loot &l : loot)
        if (l.y > 140) aimX = l.x, saucerAim = false;
    float best = -1, bestCost = 1e9f;
    for (float c = 13; c <= ScreenW - 13; c += 3) {
        const float dist = std::fabs(c - ship.x), arrive = dist / 2.0f;
        bool ok = clear(c, arrive - 14, arrive + 50, 15);
        for (float p = 3; p < dist && ok; p += 3) ok = clear(ship.x + (c > ship.x ? p : -p), p / 2.0f - 12, p / 2.0f + 12, 13);
        if (!ok) continue;
        const float cost = std::fabs(c - aimX) + (saucerAim && underCover(c) ? 60.0f : 0.0f) + dist * 0.15f;
        if (cost < bestCost) bestCost = cost, best = c;
    }
    unsigned b = 0;
    if (best < 0) best = ship.x < 112 ? ScreenW - 13.0f : 13.0f; // (nowhere safe: run for the far side)
    if (best < ship.x - 2) b |= ARC_BTN_LEFT;
    else if (best > ship.x + 2) b |= ARC_BTN_RIGHT;
    bool fire = std::fabs(aimX - ship.x) < 9 && !underCover(ship.x);
    for (const Saucer &s : saucers)
        if (s.st == SState::Diving && s.y < ShipY - 20 && std::fabs(s.x - ship.x) < 9) fire = true;
    if (fire && (frame / 5) % 2 == 0) b |= ARC_BTN_FIRE;
    return b;
}

void Siege::TickPlay() {
    // a player's fire or start ends the demo and begins a game
    if (demo && (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START))) {
        NewGame(false);
        return;
    }
    if (!demo && Pressed(ARC_BTN_START) && (phase == Phase::Fight || phase == Phase::Ready)) {
        paused = !paused;
        synth.Play(7, sBlip);
        if (paused) synth.Stop(4), synth.Stop(5), synth.Stop(6), humTier = -1;
        else if (coll.on) synth.Play(6, sCollector, true);
    }
    if (paused) {
        DrawWorld();
        Banner(140, 34, cGrey);
        Heading(150, T(W_PAUSE), cWhite);
        return;
    }
    phaseT++;
    in = (demo || kAutopilot) ? DemoButtons() : held;
    inPressed = in & ~lastIn;
    lastIn = in;

    UpdateShip();
    UpdateBolts();
    UpdateForm();
    UpdateSaucers();
    if (phase == Phase::Fight && ship.alive && form.entered) Attack();
    UpdateBombs();
    UpdateCollector();
    UpdateLoot();
    UpdateEffects();

    int alive = 0, entering = 0;
    for (const Saucer &s : saucers) {
        if (s.st != SState::Dead) alive++;
        if (s.st == SState::Waiting || s.st == SState::Entering) entering++;
    }
    if (!form.entered && entering == 0) form.entered = true;

    // the formation's throb, quicker as it thins
    const bool throb = (phase == Phase::Fight || phase == Phase::Ready) && alive > 0;
    const int tier = throb ? std::min(5, (total - alive) * 6 / std::max(1, total)) : -1;
    if (tier != humTier) {
        humTier = tier;
        if (tier < 0) synth.Stop(4);
        else {
            const float ms = 520.0f - tier * 70.0f;
            synth.Play(4,
                       {{Wave::Triangle, 130, 175, 0.0f, 0.5f, ms * 0.5f, 0.5f},
                        {Wave::Triangle, 175, 130, 0.5f, 0.0f, ms * 0.5f, 0.5f},
                        {Wave::Triangle, 0, 0, 0, 0, ms * 0.25f, 0.5f}},
                       true);
        }
    }

    switch (phase) {
    case Phase::Ready:
        if (phaseT >= 150) SetPhase(Phase::Fight);
        break;
    case Phase::Fight:
        if (alive == 0) {
            // the wave is over: what it dropped fizzles out, and the rocket is safe till the next
            SetPhase(Phase::Cleared);
            for (const Bomb &b : bombs) Explode(b.x, b.y, -1, 4, 0.6f);
            bombs.clear();
            synth.Stop(5);
            synth.Play(0, jClear);
            bonus = 0;
            for (int i = 0; i < CoverCount; i++) {
                int left = 0;
                for (uint8_t c : covers[i]) left += c ? 1 : 0;
                bonus += left * 200 / std::max(1, coverFull);
            }
            bonus = bonus / 10 * 10;
            TESTLOG("%u cleared, clover bonus %d\n", frame, bonus);
        }
        break;
    case Phase::Dying:
        if (phaseT >= 160) {
            lives--;
            if (demo || lives <= 0) {
                SetPhase(Phase::Over);
                synth.StopAll();
                if (!demo) synth.Play(0, jOver);
                TESTLOG("%u game over: %d\n", frame, score);
            } else {
                ship = Ship();
                ship.invuln = 120;
                bombs.clear();
                SetPhase(Phase::Fight);
            }
        }
        break;
    case Phase::Cleared:
        if (phaseT == 100) AddScore(bonus);
        if (phaseT >= 220) {
            wave++;
            StartWave();
            synth.Play(0, sNextWave);
        }
        break;
    case Phase::Over:
        if (phaseT >= (demo ? 120 : 260)) {
            synth.StopAll();
            synth.volume = 0.6f;
            if (!demo && scores.Qualifies(score)) {
                mode = Mode::Enter;
                initials.Begin("AAA");
                idleT = 0;
            } else {
                mode = Mode::Title;
                page = demo ? 0 : 2, pageT = 0, newRank = -1;
            }
            demo = false;
            return;
        }
        break;
    }
    // the demo plays its forty-five seconds and no more
    if (demo && frame % 60 == 0 && phase != Phase::Over && ++idleT > 45) {
        SetPhase(Phase::Over);
        ship.alive = false;
    }
    if (shake > 0) shake--;
    DrawWorld();
}

void Siege::UpdateShip() {
    if (!ship.alive) return;
    if (ship.invuln > 0) ship.invuln--;
    if (ship.twin > 0) ship.twin--;
    if (ship.cool > 0) ship.cool--;
    const float want = ((in & ARC_BTN_RIGHT) ? 1.0f : 0.0f) - ((in & ARC_BTN_LEFT) ? 1.0f : 0.0f);
    if (want != 0) ship.vx = std::max(-2.2f, std::min(2.2f, ship.vx + want * 0.45f));
    else ship.vx *= 0.65f;
    if (std::fabs(ship.vx) < 0.05f) ship.vx = 0;
    ship.x += ship.vx;
    if (ship.x < 13) ship.x = 13, ship.vx = 0;
    if (ship.x > ScreenW - 13) ship.x = ScreenW - 13, ship.vx = 0;
    // fire: each press, and every so often while held
    if (phase == Phase::Cleared || phase == Phase::Over) return;
    bool fire = false;
    if (inPressed & ARC_BTN_FIRE) fire = true, ship.repeat = 16;
    else if ((in & ARC_BTN_FIRE) && --ship.repeat <= 0) fire = true, ship.repeat = 16;
    const int most = ship.twin > 0 ? 4 : 2;
    if (fire && ship.cool == 0 && (int)bolts.size() + (ship.twin > 0 ? 1 : 0) < most) {
        if (ship.twin > 0) bolts.push_back({ship.x - 5, ShipY - 8}), bolts.push_back({ship.x + 5, ShipY - 8});
        else bolts.push_back({ship.x, ShipY - 12});
        ship.cool = 8;
        synth.Play(1, sShot);
    }
}

void Siege::UpdateBolts() {
    for (size_t i = 0; i < bolts.size();) {
        Bolt &b = bolts[i];
        bool gone = false;
        for (int step = 0; step < 2 && !gone; step++) {
            b.y -= 3.0f;
            const int bx = (int)std::lround(b.x), by = (int)std::lround(b.y);
            if (by < 22) {
                gone = true;
                break;
            }
            // a clover leaf in the way
            for (int k = -3; k <= 0 && !gone; k++)
                if (CoverAt(bx, by + k) || CoverAt(bx - 1, by + k)) Bite(bx, by + k, 2), gone = true;
            if (gone) break;
            // a saucer
            for (Saucer &s : saucers) {
                if (s.st == SState::Dead || s.st == SState::Waiting) continue;
                const float hw = s.kind == Kind::Royal ? 14.0f : 10.0f, hh = s.kind == Kind::Royal ? 7.0f : 6.0f;
                if (std::fabs(b.x - s.x) < hw && b.y - 3 < s.y + hh && b.y + 3 > s.y - hh) {
                    HitSaucer(s);
                    gone = true;
                    break;
                }
            }
            if (gone) break;
            if (coll.on && std::fabs(b.x - coll.x) < 9 && std::fabs(b.y - coll.y) < 7) {
                HitCollector();
                gone = true;
                break;
            }
            // the drones' plasma bursts when hit
            for (size_t j = 0; j < bombs.size(); j++)
                if (bombs[j].kind == BombKind::Plasma && std::fabs(bombs[j].x - b.x) < 3.5f && std::fabs(bombs[j].y - b.y) < 5) {
                    Explode(bombs[j].x, bombs[j].y, -1, 6, 1.0f);
                    synth.Play(7, sBurst);
                    AddScore(10);
                    Say(bombs[j].x, bombs[j].y - 6, "10", cGrey, 30);
                    bombs.erase(bombs.begin() + (long)j);
                    gone = true;
                    break;
                }
        }
        if (gone) bolts.erase(bolts.begin() + (long)i);
        else i++;
    }
}

void Siege::UpdateForm() {
    const int D = Difficulty();
    int alive = 0, minC = 99, maxC = -1;
    float lowest = 0;
    for (const Saucer &s : saucers) {
        if (s.st == SState::Dead) continue;
        alive++;
        minC = std::min(minC, s.col), maxC = std::max(maxC, s.col);
        if (s.st == SState::Formation) lowest = std::max(lowest, SlotY(s.row) + (s.kind == Kind::Royal ? 8.0f : 7.0f));
    }
    if (!alive) return;
    float speed = (0.011f + 0.0012f * D) * (1.0f + 1.6f * (1.0f - alive / (float)std::max(1, total)));
    if (!form.entered) speed *= 0.5f;
    if (phase == Phase::Dying) speed *= 0.6f;
    form.phase += speed;
    form.breath += 0.021f;
    form.spread = 1.0f + 0.05f * std::sin(form.breath);
    // the sway, as wide as the screen lets the outermost columns go
    const float left = (minC - 3) * SlotW * form.spread - 15, right = (maxC - 3) * SlotW * form.spread + 15;
    const float lo = 5 - (112 + left), hi = (ScreenW - 5) - (112 + right);
    const float mid = (lo + hi) / 2, half = std::max(0.0f, (hi - lo) / 2);
    const float target = mid + half * std::sin(form.phase);
    form.x += std::max(-1.6f, std::min(1.6f, target - form.x));
    // the creep, and the landing
    if (form.retreat) {
        form.top -= 1.5f;
        if (form.top <= FormTop) form.top = FormTop, form.retreat = false;
    } else if (form.entered && phase == Phase::Fight && ship.alive) {
        if (++form.creepT >= std::max(16, 50 - 3 * D)) form.creepT = 0, form.top += 1;
        if (lowest >= LandY) {
            TESTLOG("%u landed\n", frame);
            synth.Play(5, sLand);
            HurtShip();
            form.retreat = true;
        }
    }
    // saucers low enough to sit on the clovers crush them
    if (lowest > CoverTop)
        for (const Saucer &s : saucers) {
            if (s.st != SState::Formation) continue;
            const int hw = s.kind == Kind::Royal ? 14 : 10, hh = s.kind == Kind::Royal ? 8 : 7;
            for (int i = 0; i < CoverCount; i++) {
                const int l = CoverLeft(i);
                for (int y = std::max(CoverTop, (int)s.y - hh); y < std::min(CoverTop + CoverH, (int)s.y + hh); y++)
                    for (int x = std::max(l, (int)s.x - hw); x < std::min(l + CoverW, (int)s.x + hw); x++)
                        covers[i][(size_t)(y - CoverTop) * CoverW + (x - l)] = 0;
            }
        }
}

void Siege::UpdateSaucers() {
    const int D = Difficulty();
    for (Saucer &s : saucers) {
        if (s.flash > 0) s.flash--;
        // a red-hot royal smokes
        if (s.angry && s.st != SState::Dead && frame % 6 == 0)
            sparks.push_back({s.x + look.Range(-6, 6), s.y, 0, -0.4f, 20, 20, (uint8_t)(3 * 16 + 6), 0});
        switch (s.st) {
        case SState::Waiting:
            if (--s.delay <= 0) s.st = SState::Entering, s.t = 0;
            break;
        case SState::Entering: {
            s.t += 1.0f / 75.0f;
            const float tx = SlotX(s.col), ty = SlotY(s.row);
            if (s.t >= 1) {
                s.st = SState::Formation, s.x = tx, s.y = ty;
                break;
            }
            const float t = s.t, u = 1 - t;
            s.x = u * u * s.sx + 2 * u * t * s.cx + t * t * tx;
            s.y = u * u * s.sy + 2 * u * t * s.cy + t * t * ty;
            break;
        }
        case SState::Formation:
            s.x = SlotX(s.col);
            s.y = SlotY(s.row) + std::sin(frame * 0.07f + s.col * 0.9f + s.row * 0.4f) * 1.2f;
            if (s.charge > 0 && --s.charge == 0) FireBomb(s);
            break;
        case SState::Diving: {
            s.diveT++;
            if (s.diveT < 26) { // the hop up and out of the formation
                s.vy += 0.07f;
                s.x += s.vx, s.y += s.vy;
                break;
            }
            const float fall = std::min(2.7f, 1.5f + 0.08f * D) * (s.kind == Kind::Royal ? 0.8f : 1.0f);
            s.vy = std::min(fall, s.vy + 0.06f);
            // it steers for the rocket until the last stretch, then holds its course to land
            const float dx = ship.x - s.x;
            if (s.y < ShipY - 70) s.vx = std::max(-1.7f, std::min(1.7f, s.vx + std::max(-0.07f, std::min(0.07f, dx * 0.004f))));
            s.x += s.vx + (s.kind == Kind::Scout ? std::sin(s.diveT * 0.12f) * 1.3f : 0.0f);
            s.y += s.vy;
            s.x = std::max(8.0f, std::min(ScreenW - 8.0f, s.x));
            if (!s.diveBombed && s.y > 110 && s.y < 190 && std::fabs(dx) < 40) FireBomb(s), s.diveBombed = true;
            // into the rocket: both go
            if (ship.alive && ship.invuln == 0 && std::fabs(s.x - ship.x) < 14 && std::fabs(s.y - ShipY) < 12) {
                HurtShip();
                s.hp = 1;
                HitSaucer(s);
                break;
            }
            if (s.y > ScreenH + 14) s.st = SState::Returning, s.y = -14, s.x = SlotX(s.col);
            break;
        }
        case SState::Returning: {
            const float tx = SlotX(s.col), ty = SlotY(s.row), dx = tx - s.x, dy = ty - s.y, d = std::sqrt(dx * dx + dy * dy);
            if (d < 2.5f) s.st = SState::Formation, s.x = tx, s.y = ty;
            else s.x += dx / d * 2.2f, s.y += dy / d * 2.2f;
            break;
        }
        default: break;
        }
    }
}

// What the formation drops, and who leaves it to dive
void Siege::Attack() {
    const int D = Difficulty();
    if (--bombT <= 0) {
        bombT = rng.Range(std::max(14, 46 - 3 * D), std::max(32, 96 - 5 * D));
        int charging = 0;
        for (const Saucer &s : saucers) charging += s.charge > 0 ? 1 : 0;
        if ((int)bombs.size() + charging < std::min(7, 3 + D / 2)) {
            // most often the lowest saucer of the column nearest the rocket, else any
            std::vector<Saucer *> pool;
            const bool near = rng.Chance(55);
            for (Saucer &s : saucers) {
                if (s.st != SState::Formation || s.charge) continue;
                if (near && std::fabs(s.x - ship.x) > 20) continue;
                pool.push_back(&s);
            }
            if (near && !pool.empty()) {
                Saucer *low = pool[0];
                for (Saucer *s : pool)
                    if (s->row > low->row) low = s;
                pool.assign(1, low);
            }
            if (!pool.empty()) pool[(size_t)rng.Range(0, (int)pool.size() - 1)]->charge = 22;
        }
    }
    if (wave >= 2 && --diveT <= 0) {
        diveT = rng.Range(std::max(80, 260 - 15 * D), std::max(150, 420 - 22 * D));
        int diving = 0;
        for (const Saucer &s : saucers) diving += (s.st == SState::Diving) ? 1 : 0;
        if (diving < std::min(3, 1 + D / 3)) {
            std::vector<Saucer *> pool;
            for (Saucer &s : saucers) {
                if (s.st != SState::Formation || s.charge) continue;
                if (s.kind == Kind::Royal && D < 5) continue;
                pool.push_back(&s);
                if (s.kind == Kind::Raider) pool.push_back(&s); // (raiders dive the most)
            }
            if (!pool.empty()) {
                Saucer &s = *pool[(size_t)rng.Range(0, (int)pool.size() - 1)];
                s.st = SState::Diving, s.diveT = 0, s.diveBombed = false;
                s.vx = s.x < ship.x ? -0.9f : 0.9f, s.vy = -1.5f;
                synth.Play(5, sDive);
            }
        }
    }
}

void Siege::FireBomb(Saucer &s) {
    if (!ship.alive || phase != Phase::Fight) return;
    const float D = (float)Difficulty();
    Bomb b{BombKind::Plasma, s.x, s.y + 6, 0, 0, s.x, 0};
    switch (s.kind) {
    case Kind::Drone:
        b.vy = std::min(2.1f, 1.25f + 0.06f * D);
        synth.Play(3, sPlasma);
        break;
    case Kind::Raider:
        b.kind = BombKind::Needle, b.vy = std::min(3.7f, 2.5f + 0.08f * D);
        synth.Play(3, sNeedle);
        break;
    case Kind::Scout:
        b.kind = BombKind::Zig, b.vy = std::min(2.5f, 1.6f + 0.06f * D);
        synth.Play(3, sZig);
        break;
    case Kind::Royal: {
        // aimed at the rocket; once red hot, from the fourth wave, three at a time
        b.kind = BombKind::Spark;
        const float a = std::atan2(ShipY - s.y, ship.x - s.x), v = std::min(2.7f, 1.9f + 0.06f * D);
        const int spread = (s.angry && D >= 3) ? 1 : 0;
        for (int k = -spread; k <= spread; k++) {
            Bomb e = b;
            e.vx = std::cos(a + k * 0.32f) * v, e.vy = std::max(0.9f, std::sin(a + k * 0.32f) * v);
            bombs.push_back(e);
        }
        synth.Play(3, sSparkShot);
        return;
    }
    }
    bombs.push_back(b);
}

void Siege::UpdateBombs() {
    for (size_t i = 0; i < bombs.size();) {
        Bomb &b = bombs[i];
        b.t++;
        if (b.kind == BombKind::Zig) b.y += b.vy, b.x = b.x0 + std::sin(b.t * 0.13f) * 7.0f;
        else b.x += b.vx, b.y += b.vy;
        bool gone = false;
        const int bx = (int)std::lround(b.x), by = (int)std::lround(b.y) + 2;
        if (CoverAt(bx, by) || CoverAt(bx, by - 2)) {
            Bite(bx, by, b.kind == BombKind::Plasma ? 3 : 2);
            gone = true;
        } else if (ship.alive && ShipCovers(b.x, b.y + 1)) {
            HurtShip();
            gone = true;
        } else if (b.y > PlanetY + 4 || b.x < -6 || b.x > ScreenW + 6) {
            for (int k = 0; k < 4; k++)
                sparks.push_back({b.x, PlanetY + 2, look.Range(-10, 10) / 10.0f, -look.Range(4, 14) / 10.0f, 16, 16, cOrange, 1});
            gone = true;
        }
        if (gone) bombs.erase(bombs.begin() + (long)i);
        else i++;
    }
}

void Siege::UpdateCollector() {
    if (!coll.on) {
        int alive = 0;
        for (const Saucer &s : saucers) alive += s.st != SState::Dead ? 1 : 0;
        if (phase == Phase::Fight && form.entered && alive >= 3 && ship.alive && --coll.timer <= 0) {
            coll.on = true;
            coll.dir = rng.Chance(50) ? 1 : -1;
            coll.x = coll.hx0 = coll.dir > 0 ? -14.0f : ScreenW + 14.0f;
            coll.hx1 = coll.hx0 + coll.dir * 46.0f;
            coll.hop = 0, coll.hopT = 0, coll.pause = 0, coll.t = 0;
            synth.Play(6, sCollector, true);
            TESTLOG("%u collector in\n", frame);
        }
        return;
    }
    // hop, stop and look, hop again
    coll.t++;
    if (coll.pause > 0) coll.pause--;
    else {
        coll.hopT++;
        coll.x = coll.hx0 + (coll.hx1 - coll.hx0) * Smooth(coll.hopT / 40.0f);
        if (coll.hopT >= 40) {
            coll.hop++, coll.hopT = 0, coll.pause = 28;
            coll.hx0 = coll.hx1, coll.hx1 = coll.hx0 + coll.dir * (float)rng.Range(36, 56);
        }
    }
    coll.y = 30 + std::sin(coll.t * 0.09f) * 2.0f;
    if (coll.x < -20 || coll.x > ScreenW + 20 || phase == Phase::Over) {
        coll.on = false, coll.timer = 900 + rng.Range(0, 500);
        synth.Stop(6);
    }
}

void Siege::UpdateLoot() {
    for (size_t i = 0; i < loot.size();) {
        Loot &l = loot[i];
        l.t++;
        l.vy = std::min(l.what == P_KASH ? 1.7f : 1.2f, l.vy + 0.05f);
        l.vx *= 0.99f;
        l.x += l.vx, l.y += l.vy;
        if (l.x < 6) l.x = 6, l.vx = -l.vx;
        if (l.x > ScreenW - 6) l.x = ScreenW - 6, l.vx = -l.vx;
        bool gone = false;
        if (ship.alive && std::fabs(l.x - ship.x) < 13 && std::fabs(l.y - ShipY) < 13) {
            gone = true;
            TESTLOG("%u caught %d\n", frame, l.what);
            if (l.what == P_KASH) {
                chain++;
                const int pts = 50 * chain;
                AddScore(pts);
                Say(l.x, l.y - 8, std::to_string(pts), cGold);
                const float hz = NoteHz("G5") * std::pow(2.0f, std::min(chain, 12) / 12.0f);
                synth.Play(6, {{Wave::Triangle, hz, hz, 0.6f, 0.4f, 35, 0.5f}, {Wave::Triangle, hz * 1.5f, hz * 1.5f, 0.6f, 0.0f, 110, 0.5f}});
            } else {
                AddScore(100);
                synth.Play(7, sPrize);
                if (l.what == P_HEART) ship.shield = true, Say(ship.x, ShipY - 24, T(W_SHIELD), cPink, 70);
                if (l.what == P_FLASK) ship.twin = 900, Say(ship.x, ShipY - 24, T(W_TWIN_SHOT), cCyan, 70);
                if (l.what == P_CLOVER) {
                    RegrowCovers();
                    Say(112, CoverTop - 14, T(W_CLOVERS_REGROW), cGreen, 80);
                    for (int c = 0; c < CoverCount; c++)
                        for (int k = 0; k < 5; k++)
                            sparks.push_back({(float)(CoverLeft(c) + look.Range(0, CoverW)), (float)(CoverTop + look.Range(0, CoverH)), 0, -0.3f, 24,
                                              24, 0, 2});
                }
            }
        } else if (l.y > PlanetY + 6) gone = true;
        if (gone) loot.erase(loot.begin() + (long)i);
        else i++;
    }
}

void Siege::UpdateEffects() {
    for (size_t i = 0; i < sparks.size();) {
        Spark &p = sparks[i];
        p.x += p.vx, p.y += p.vy;
        p.vx *= 0.96f, p.vy = p.vy * 0.96f + (p.kind == 1 ? 0.02f : 0.0f);
        if (--p.life <= 0) sparks.erase(sparks.begin() + (long)i);
        else i++;
    }
    for (size_t i = 0; i < rings.size();)
        if (--rings[i].life <= 0) rings.erase(rings.begin() + (long)i);
        else i++;
    for (size_t i = 0; i < ghosts.size();)
        if (--ghosts[i].life <= 0) ghosts.erase(ghosts.begin() + (long)i);
        else i++;
    for (size_t i = 0; i < popups.size();) {
        popups[i].y -= 0.35f;
        if (--popups[i].life <= 0) popups.erase(popups.begin() + (long)i);
        else i++;
    }
}

void Siege::HitSaucer(Saucer &s) {
    if (s.st == SState::Dead) return;
    if (--s.hp > 0) {
        s.flash = 8, s.angry = true;
        synth.Play(7, sClank);
        for (int k = 0; k < 8; k++) sparks.push_back({s.x, s.y, look.Range(-20, 20) / 10.0f, look.Range(-20, 10) / 10.0f, 18, 18, cYellow, 1});
        return;
    }
    static const int value[4] = {20, 30, 40, 150};
    static const int ramp[4] = {6, 8, 10, 6};
    const bool diving = s.st == SState::Diving;
    const int pts = value[(int)s.kind] * (diving ? 2 : 1);
    AddScore(pts);
    Say(s.x, s.y - 8, std::to_string(pts), diving ? cYellow : (s.kind == Kind::Royal ? cGold : cWhite));
    Explode(s.x, s.y, ramp[(int)s.kind], s.kind == Kind::Royal ? 34 : 22, s.kind == Kind::Royal ? 1.6f : 1.2f);
    ghosts.push_back({SaucerSprite(s.kind, 1), s.x, s.y, 6});
    s.st = SState::Dead;
    s.charge = 0;
    synth.Play(2, sPop);
    if (diving) synth.Stop(5);
}

void Siege::HitCollector() {
    const int pts = std::max(100, 500 - 100 * coll.hop);
    AddScore(pts);
    TESTLOG("%u collector shot, hop %d: %d\n", frame, coll.hop, pts);
    Say(coll.x, coll.y + 10, std::to_string(pts), cYellow, 70);
    Explode(coll.x, coll.y, 3, 26, 1.4f);
    ghosts.push_back({SHOOT_COLLECTOR_A, coll.x, coll.y, 6});
    rings.push_back({coll.x, coll.y, 2, 22, 14, 14, cYellow});
    synth.Stop(6);
    synth.Play(2, sPop);
    // its kashes, and one prize: the heart, the flask, the clover in turn (the flask while the clovers are nearly whole)
    const int n = 4 + rng.Range(0, 2);
    for (int k = 0; k < n; k++) loot.push_back({P_KASH, coll.x, coll.y, rng.Range(-14, 14) / 10.0f, -rng.Range(8, 20) / 10.0f, 0});
    int what = P_HEART + collectorsShot % 3;
    if (what == P_CLOVER) {
        int left = 0;
        for (int i = 0; i < CoverCount; i++)
            for (uint8_t c : covers[i]) left += c ? 1 : 0;
        if (left > coverFull * CoverCount * 85 / 100) what = P_FLASK;
    }
    loot.push_back({what, coll.x, coll.y, 0, -1.0f, 0});
    collectorsShot++;
    chain = 0;
    coll.on = false, coll.timer = 900 + rng.Range(0, 500);
}

void Siege::HurtShip() {
    if (!ship.alive || ship.invuln > 0 || phase == Phase::Cleared) return;
    if (ship.shield) {
        ship.shield = false, ship.invuln = 60;
        TESTLOG("%u shield took a hit\n", frame);
        rings.push_back({ship.x, ShipY, 8, 26, 16, 16, cCyan});
        synth.Play(7, sShieldPop);
        return;
    }
    ship.alive = false;
    TESTLOG("%u rocket lost (lives %d)\n", frame, lives);
    Explode(ship.x, ShipY, 12, 40, 2.0f);
    Explode(ship.x, ShipY, -1, 24, 1.4f);
    ghosts.push_back({SHOOT_SHIP_C, ship.x, ShipY, 8});
    rings.push_back({ship.x, ShipY, 4, 16, 18, 18, cWhite, true});
    rings.push_back({ship.x, ShipY, 4, 34, 22, 22, cWhite});
    rings.push_back({ship.x, ShipY, 2, 20, 16, 16, cOrange});
    shake = 22;
    synth.Stop(4), synth.Stop(5), synth.Stop(6);
    humTier = -1;
    coll.on = false;
    synth.Play(2, sBoom);
    synth.Play(3, sBoomLow);
    synth.Play(0, jLose);
    SetPhase(Phase::Dying);
}

void Siege::AddScore(int points) {
    score += points;
    if (score >= nextExtra) {
        nextExtra += 20000;
        if (lives < 6) {
            lives++;
            TESTLOG("%u extra ship\n", frame);
            Say(112, 120, T(W_EXTRA_SHIP), cCyan, 110);
            if (!demo) synth.Play(0, jExtra);
        }
    }
}

// The rocket's shape for what hits it: its nose narrow, its wings wide
bool Siege::ShipCovers(float x, float y) const {
    const float dy = y - ShipY;
    if (dy < -11 || dy > 10) return false;
    const float half = std::min(10.0f, 1.5f + (dy + 11) * 0.5f);
    return std::fabs(x - ship.x) <= half;
}

bool Siege::CoverAt(int x, int y) const {
    if (y < CoverTop || y >= CoverTop + CoverH) return false;
    for (int i = 0; i < CoverCount; i++) {
        const int l = CoverLeft(i);
        if (x >= l && x < l + CoverW) return covers[i][(size_t)(y - CoverTop) * CoverW + (x - l)] != 0;
    }
    return false;
}

// A shot's bite out of a leaf: round, ragged at its edge
void Siege::Bite(int x, int y, int r) {
    for (int i = 0; i < CoverCount; i++) {
        const int l = CoverLeft(i);
        for (int dy = -r - 1; dy <= r + 1; dy++)
            for (int dx = -r - 1; dx <= r + 1; dx++) {
                const int px = x + dx - l, py = y + dy - CoverTop;
                if (px < 0 || py < 0 || px >= CoverW || py >= CoverH) continue;
                const int d2 = dx * dx + dy * dy;
                if (d2 <= r * r || (d2 <= (r + 1) * (r + 1) && rng.Chance(45))) covers[i][(size_t)py * CoverW + px] = 0;
            }
    }
    for (int k = 0; k < 4; k++)
        sparks.push_back({(float)x, (float)y, look.Range(-10, 10) / 10.0f, look.Range(-10, 10) / 10.0f, 14, 14, (uint8_t)(8 * 16 + 9), 0});
    synth.Play(7, sChip);
}

void Siege::RegrowCovers() {
    for (auto &c : covers) c = clover;
}

void Siege::Explode(float x, float y, int ramp, int count, float speed) {
    for (int k = 0; k < count; k++) {
        const float a = look.Range(0, 359) * Pi / 180, v = speed * look.Range(30, 100) / 100.0f;
        const bool cinder = ramp < 0 || k % 3 == 0;
        const int life = look.Range(16, 34);
        const uint8_t c = cinder ? (uint8_t)0 : (uint8_t)(ramp * 16 + look.Range(7, 13));
        sparks.push_back({x, y, std::cos(a) * v, std::sin(a) * v, life, life, c, (uint8_t)(cinder ? 1 : 0)});
    }
    rings.push_back({x, y, 2, 10 + speed * 4, 10, 10, cYellow});
    rings.push_back({x, y, 2, 3 + speed * 3, 10, 10, cWhite, true});
}

void Siege::Say(float x, float y, const std::string &text, uint8_t c, int life) {
    const float half = Font::Width(text) / 2.0f;
    popups.push_back({std::max(half + 2, std::min(ScreenW - half - 2, x)), y, life, text, c});
}

// ================================================================================================================================
// drawing

// A sprite in the world: shaken while the rocket blows up
void Siege::Put(int id, float x, float y, const uint8_t *remap, int solid) {
    const int sx = shake > 6 ? look.Range(-2, 2) : 0, sy = shake > 6 ? look.Range(-1, 1) : 0;
    screen.Draw(sheet[id], (int)std::lround(x) + sx, (int)std::lround(y) + sy, false, remap, solid);
}

int Siege::SaucerSprite(Kind k, int state) const {
    static const int first[4] = {SHOOT_DRONE_OFF, SHOOT_RAIDER_OFF, SHOOT_SCOUT_OFF, SHOOT_ROYAL_OFF};
    return first[(int)k] + state;
}

void Siege::DrawBack() {
    screen.Clear(0);
    for (size_t i = 0; i < stars.size(); i++) {
        const Star &s = stars[i];
        if ((int)i == twinkleStar && twinkleT > 0) {
            if (twinkleT > 4 && twinkleT < 14) screen.Draw(sheet[SHOOT_SPARK_A], (int)s.x, (int)s.y);
            else screen.Pixel((int)s.x, (int)s.y, cWhite);
        } else screen.Pixel((int)s.x, (int)s.y, s.c);
    }
    for (size_t i = 0; i < planet.size(); i++)
        if (planet[i]) screen.px[i] = planet[i];
}

void Siege::DrawCovers() {
    for (int i = 0; i < CoverCount; i++) {
        const int l = CoverLeft(i);
        for (int y = 0; y < CoverH; y++)
            for (int x = 0; x < CoverW; x++)
                if (const uint8_t c = covers[i][(size_t)y * CoverW + x]) screen.Pixel(l + x, CoverTop + y, c);
    }
}

void Siege::DrawSaucer(const Saucer &s) {
    if (s.st == SState::Dead || s.st == SState::Waiting) return;
    int state = (((int)(frame / 6) - s.col - s.row) & 7) < 2 ? 1 : 0; // the lights chasing round the formation
    if (s.st == SState::Diving || s.st == SState::Returning) state = 3;
    if (s.charge > 0) state = 2;
    Put(SaucerSprite(s.kind, state), s.x, s.y, s.angry ? redHot : nullptr, (s.flash > 0 && (s.flash & 2)) ? cWhite : -1);
    // the glow under an open door
    if (s.charge > 0) {
        const uint8_t c = (uint8_t)(241 + (s.charge / 3) % 5);
        const int gy = (int)s.y + (s.kind == Kind::Royal ? 8 : 6);
        screen.Fill((int)s.x - 1, gy, 3, 2, c);
        if (s.charge < 10) screen.Pixel((int)s.x, gy + 2, cYellow);
    }
}

void Siege::DrawWorld() {
    DrawBack();
    DrawCovers();
    // the prizes
    for (const Loot &l : loot) {
        static const int sprite[4] = {SHOOT_ITEM_KASH, SHOOT_ITEM_HEART, SHOOT_ITEM_FLASK, SHOOT_ITEM_CLOVER};
        if (l.what != P_KASH && (frame / 8) % 2) screen.Circle((int)l.x, (int)l.y, 7, cWhite, false);
        Put(sprite[l.what], l.x, l.y);
    }
    // the fleet, the royals over the rest
    for (const Saucer &s : saucers)
        if (s.kind != Kind::Royal) DrawSaucer(s);
    for (const Saucer &s : saucers)
        if (s.kind == Kind::Royal) DrawSaucer(s);
    if (coll.on) {
        const bool blink = coll.pause > 0 ? (frame / 4) % 2 : (frame / 10) % 2;
        Put(blink ? SHOOT_COLLECTOR_B : SHOOT_COLLECTOR_A, coll.x, coll.y);
        if (coll.pause > 0) // its scanning beam while it waits
            for (int y = (int)coll.y + 6; y < (int)coll.y + 6 + coll.pause / 2; y += 2) screen.Pixel((int)coll.x, y, cPink);
    }
    // what falls
    for (const Bomb &b : bombs) {
        const int x = (int)std::lround(b.x), y = (int)std::lround(b.y);
        switch (b.kind) {
        case BombKind::Plasma: {
            const uint8_t hot = (uint8_t)(243 + (b.t / 4) % 3);
            screen.Fill(x - 1, y - 2, 3, 5, 241);
            screen.Fill(x - 2, y - 1, 5, 3, 241);
            screen.Fill(x - 1, y - 1, 3, 3, hot);
            screen.Pixel(x, y, cWhite);
            break;
        }
        case BombKind::Needle:
            screen.Fill(x, y - 4, 1, 6, 8 * 16 + 12);
            screen.Pixel(x, y + 1, cWhite);
            screen.Pixel(x, y - 5, 8 * 16 + 7);
            break;
        case BombKind::Zig:
            screen.Pixel(x, y - 1, 10 * 16 + 12), screen.Pixel(x - 1, y, 10 * 16 + 12), screen.Pixel(x + 1, y, 10 * 16 + 12);
            screen.Pixel(x, y + 1, 10 * 16 + 12), screen.Pixel(x, y, cWhite);
            break;
        case BombKind::Spark: {
            const bool on = (b.t / 3) % 2;
            const uint8_t c = on ? cPink : cRed;
            screen.Pixel(x, y, cWhite);
            screen.Pixel(x - 1, y, c), screen.Pixel(x + 1, y, c), screen.Pixel(x, y - 1, c), screen.Pixel(x, y + 1, c);
            if (on) screen.Pixel(x - 1, y - 1, c), screen.Pixel(x + 1, y + 1, c), screen.Pixel(x + 1, y - 1, c), screen.Pixel(x - 1, y + 1, c);
            break;
        }
        }
    }
    // the rocket's bolts: white cores in a blue glow
    for (const Bolt &b : bolts) {
        const int x = (int)std::lround(b.x), y = (int)std::lround(b.y);
        screen.Fill(x - 1, y - 3, 3, 7, 10 * 16 + 9);
        screen.Fill(x, y - 4, 1, 8, cWhite);
        screen.Pixel(x, y + 4, 10 * 16 + 6);
    }
    // the rocket, its flame under its tail fins
    if (ship.alive && (ship.invuln == 0 || (frame / 3) % 2 == 0)) {
        const int fx = (int)std::lround(ship.x), fy = (int)ShipY + 10;
        const int len = 3 + (int)(frame % 3) + ((in & (ARC_BTN_LEFT | ARC_BTN_RIGHT)) ? 1 : 0);
        for (int k = 0; k < len; k++) {
            const int w = k < len / 2 ? 1 : 0;
            screen.Fill(fx - w, fy + k, 1 + 2 * w, 1, (uint8_t)(245 - std::min(4, k * 4 / std::max(1, len - 1))));
        }
        screen.Pixel(fx - 4, fy - 1 + (int)(frame % 2), 243);
        screen.Pixel(fx + 4, fy - 1 + (int)((frame + 1) % 2), 243);
        Put(ship.vx < -0.9f ? SHOOT_SHIP_L : (ship.vx > 0.9f ? SHOOT_SHIP_R : SHOOT_SHIP_C), ship.x, ShipY);
        if (ship.shield) {
            screen.Circle(fx, (int)ShipY, 15, (uint8_t)(10 * 16 + 9 + (frame / 4) % 4), false);
            if ((frame / 6) % 2) screen.Circle(fx, (int)ShipY, 14, (uint8_t)(10 * 16 + 6), false);
        }
    }
    // sparks, rings, the points
    for (const Spark &p : sparks) {
        if (p.kind == 2) {
            if (p.life > 6) screen.Draw(sheet[SHOOT_SPARK_A], (int)p.x, (int)p.y);
            continue;
        }
        uint8_t c = p.c;
        if (p.kind == 1) c = (uint8_t)(246 - std::min(5, (p.max - p.life) * 6 / std::max(1, p.max)));
        const int x = (int)std::lround(p.x), y = (int)std::lround(p.y);
        screen.Pixel(x, y, c);
        if (p.kind == 1 && p.life > p.max / 2) screen.Pixel(x + 1, y, c);
    }
    for (const Ghost &g : ghosts) Put(g.sprite, g.x, g.y, nullptr, g.life > 3 ? cWhite : cYellow);
    for (const Ring &r : rings) {
        const float k = 1.0f - r.life / (float)r.max;
        const int rad = (int)(r.r0 + (r.r1 - r.r0) * k);
        if (r.fill) {
            // the fireball: white, then yellow to red as it swells, a hotter core inside
            const uint8_t outer = (uint8_t)(246 - std::min(5, (int)(k * 6))), inner = (uint8_t)std::min(246, outer + 2);
            screen.Circle((int)r.x, (int)r.y, rad, outer, true);
            if (rad > 2) screen.Circle((int)r.x, (int)r.y, rad / 2, inner, true);
        } else screen.Circle((int)r.x, (int)r.y, rad, r.life > r.max / 3 ? r.c : (uint8_t)241, false);
    }
    for (const Popup &p : popups)
        if (p.life > 8 || (p.life / 2) % 2) Font::Draw(screen, (int)(p.x - Font::Width(p.text) / 2.0f), (int)p.y, p.text, p.c, 1, cShadow);
    DrawHud();

    // what the phase says
    char line[64];
    switch (phase) {
    case Phase::Ready:
        snprintf(line, sizeof line, "%s %d", T(W_WAVE), wave);
        Heading(158, line, cGold);
        if (!demo && (phaseT / 20) % 3 != 2) Centre(180, T(W_GET_READY), cWhite);
        break;
    case Phase::Cleared:
        Banner(100, phaseT > 40 ? 52 : 34, cGold);
        Heading(110, T(W_WAVE_CLEARED), cGold);
        if (phaseT > 40) {
            const int shown = phaseT >= 100 ? bonus : bonus * (phaseT - 40) / 60 / 10 * 10;
            snprintf(line, sizeof line, "%s %d", T(W_CLOVER_BONUS), shown);
            Centre(138, line, cGreen);
        }
        break;
    case Phase::Over:
        if (!demo) Banner(114, 34, cRed), Heading(124, T(W_GAME_OVER), cRed);
        break;
    default: break;
    }
    if (demo) {
        Centre(26, T(W_DEMO), cGrey);
        if (phase != Phase::Ready && (frame / 30) % 2) Centre(170, T(W_PRESS_FIRE), cWhite);
    }
}

void Siege::DrawHud() {
    char buf[32];
    Font::Draw(screen, 6, 2, T(W_SCORE), cGrey);
    snprintf(buf, sizeof buf, "%06d", score);
    Font::Draw(screen, 6, 11, buf, cWhite);
    const int best = demo ? scores.Best() : std::max(scores.Best(), score);
    Font::Centre(screen, 2, T(W_HI_SCORE), cGrey);
    snprintf(buf, sizeof buf, "%06d", best);
    Font::Centre(screen, 11, buf, cGold);
    const std::string w = T(W_WAVE);
    Font::Draw(screen, ScreenW - 6 - Font::Width(w), 2, w, cGrey);
    snprintf(buf, sizeof buf, "%d", wave);
    Font::Draw(screen, ScreenW - 6 - Font::Width(buf), 11, buf, cCyan);
    // the ships in reserve, the twin bolts' time
    for (int i = 0; i < std::min(5, lives - 1); i++) screen.Draw(sheet[SHOOT_ICON_C], 10 + i * 13, 280);
    if (ship.twin > 0) {
        screen.Draw(sheet[SHOOT_ITEM_FLASK], ScreenW - 52, 280);
        screen.Fill(ScreenW - 44, 279, 40, 3, cShadow);
        screen.Fill(ScreenW - 44, 279, ship.twin * 40 / 900, 3, ship.twin < 180 && (frame / 6) % 2 ? cWhite : cCyan);
    }
}

void Siege::Banner(int y, int h, uint8_t edge) {
    screen.Fill(0, y, ScreenW, h, cShadow);
    screen.Fill(0, y, ScreenW, 1, edge);
    screen.Fill(0, y + h - 1, ScreenW, 1, edge);
}

// Text in a ramp from top to bottom (the logo): drawn in a colour nothing else uses, then each row of it recoloured
void Siege::Gradient(int y, const std::string &text, int scale, int ramp, int top, int bottom) {
    const int w = Font::Width(text, scale), x = (ScreenW - w) / 2, h = 7 * scale;
    const uint8_t mark = 1;
    Font::Draw(screen, x + scale, y + scale, text, cShadow, scale);
    Font::Draw(screen, x, y, text, mark, scale);
    for (int yy = std::max(0, y); yy < std::min(ScreenH, y + h); yy++) {
        const int step = top + (bottom - top) * (yy - y) / std::max(1, h - 1);
        const uint8_t c = (uint8_t)(ramp * 16 + std::max(0, std::min(15, step)));
        for (int xx = std::max(0, x); xx < std::min(ScreenW, x + w); xx++)
            if (screen.px[(size_t)yy * ScreenW + xx] == mark) screen.px[(size_t)yy * ScreenW + xx] = c;
    }
}

// ================================================================================================================================
// the title: the logo, the cast, the table, the demo, round and round

void Siege::TickTitle() {
    pageT++;
    if (page == 0 && pageT == 1) synth.Play(0, jTitle);
    if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
        NewGame(false);
        return;
    }
    static const int length[3] = {540, 600, 420};
    if (pageT >= length[page]) {
        pageT = 0, newRank = -1;
        if (++page >= 3) {
            page = 0;
            NewGame(true);
            return;
        }
    }
    DrawBack();
    if (page == 0) DrawLogoPage();
    else if (page == 1) DrawCastPage();
    else DrawTablePage();
}

void Siege::DrawLogoPage() {
    char buf[32];
    snprintf(buf, sizeof buf, "%s %06d", T(W_HI_SCORE), scores.Best());
    Centre(4, buf, cGold);
    Gradient(22, "SAUCER", 4, 6, 15, 6);
    Gradient(56, "SIEGE", 4, 6, 15, 6);
    Centre(94, T(W_VERSUS), cCyan);
    // the rocket climbing, three saucers round it
    const float bob = std::sin(pageT * 0.05f) * 3.0f, hx = 112, hy = 140 + bob;
    static const Kind kinds[3] = {Kind::Drone, Kind::Scout, Kind::Raider};
    for (int pass = 0; pass < 2; pass++) {
        for (int k = 0; k < 3; k++) {
            const float a = pageT * 0.025f + k * 2.0944f, sx = hx + std::cos(a) * 86.0f, sy = hy - 6 + std::sin(a) * 16.0f;
            if ((std::sin(a) < 0) != (pass == 0)) continue;
            screen.Draw(sheet[SaucerSprite(kinds[k], ((pageT / 6 + k) % 4) < 2 ? 1 : 0)], (int)sx, (int)sy);
        }
        if (pass == 1) continue;
        // three flames from its three nozzles
        static const int nozzle[3][2] = {{0, 11}, {-9, 18}, {8, 18}};
        for (const auto &n : nozzle) {
            const int len = 5 + (pageT + n[0] + 9) % 4;
            for (int k = 0; k < len; k++) {
                const int w = k < len / 3 ? 1 : 0;
                screen.Fill((int)hx + n[0] - w, (int)hy + n[1] + 1 + k, 1 + 2 * w, 1, (uint8_t)(245 - std::min(4, k * 5 / len)));
            }
        }
        screen.Draw(sheet[SHOOT_HERO_A], (int)hx, (int)hy);
    }
    Centre(180, T(W_ROCKET), cWhite);
    // Baldino, who built it and flies it
    screen.Draw(sheet[SHOOT_BALDINO_A], 34, 222);
    Font::Draw(screen, 34 - Font::Width("BALDINO") / 2, 244, "BALDINO", cGrey, 1, cShadow);
    if ((pageT / 30) % 2 == 0) Centre(206, T(W_PRESS_FIRE), cWhite);
    Centre(226, T(W_FREE_PLAY), cGrey);
}

void Siege::DrawCastPage() {
    Heading(14, T(W_FLEET), cGold);
    char buf[64];
    struct Row {
        int sprite;
        Word name;
        const char *points;
        uint8_t colour;
    };
    const Row rows[5] = {
        {SHOOT_ROYAL_LIT, W_ROYAL, "150", cGold},       {SHOOT_SCOUT_LIT, W_SCOUT, "40", cCyan}, {SHOOT_RAIDER_LIT, W_RAIDER, "30", cGreen},
        {SHOOT_DRONE_LIT, W_DRONE, "20", cYellow},      {SHOOT_COLLECTOR_A, W_COLLECTOR, "???", cPink},
    };
    for (int i = 0; i < 5; i++) {
        if (pageT < 20 + i * 24) break;
        const int y = 46 + i * 24;
        const bool lit = ((pageT / 8) + i) % 4 < 2;
        int id = rows[i].sprite;
        if (!lit) id = i < 4 ? id - 1 : SHOOT_COLLECTOR_B;
        screen.Draw(sheet[id], 40, y);
        Font::Draw(screen, 62, y - 8, T(rows[i].name), rows[i].colour, 1, cShadow);
        if (i == 0) snprintf(buf, sizeof buf, "%s %s - %s", rows[i].points, T(W_PTS), T(W_TWO_HITS));
        else snprintf(buf, sizeof buf, "%s %s", rows[i].points, T(W_PTS));
        Font::Draw(screen, 62, y + 2, buf, cWhite, 1, cShadow);
    }
    if (pageT >= 150) Centre(162, T(W_DIVING), cOrange);
    if (pageT >= 180) {
        Centre(180, T(W_PRIZES), cPink);
        const int sprite[4] = {SHOOT_ITEM_KASH, SHOOT_ITEM_HEART, SHOOT_ITEM_FLASK, SHOOT_ITEM_CLOVER};
        const std::string text[4] = {"KASH  50 100 150 ...", T(W_SHIELD), T(W_TWIN_SHOT), T(W_CLOVERS_REGROW)};
        for (int i = 0; i < 4; i++) {
            if (pageT < 196 + i * 16) break;
            const int y = 198 + i * 14;
            screen.Draw(sheet[sprite[i]], 34, y);
            Font::Draw(screen, 46, y - 3, text[i], cWhite, 1, cShadow);
        }
    }
    if ((pageT / 30) % 2 == 0) Centre(254, T(W_PRESS_FIRE), cWhite);
}

void Siege::DrawTablePage() {
    Heading(22, T(W_HIGH_SCORES), cGold);
    const auto &t = scores.Table();
    static const uint8_t medal[3] = {245, 3 * 16 + 13, 6 * 16 + 9};
    char buf[48];
    for (size_t i = 0; i < t.size() && i < 10; i++) {
        const int y = 56 + (int)i * 18;
        // a saucer by each of the top three
        if (i < 3) screen.Draw(sheet[SaucerSprite(i == 0 ? Kind::Royal : (i == 1 ? Kind::Scout : Kind::Raider), ((pageT / 8 + (int)i) % 4) < 2)], 24, y + 3);
        if ((int)i == newRank && (pageT / 8) % 2) continue;
        const uint8_t c = (int)i == newRank ? cCyan : (i < 3 ? medal[i] : cWhite);
        snprintf(buf, sizeof buf, "%2d.", (int)i + 1);
        Font::Draw(screen, 46, y, buf, cGrey, 1, cShadow);
        Font::Draw(screen, 74, y, t[i].name, c, 1, cShadow);
        snprintf(buf, sizeof buf, "%06d", t[i].points);
        Font::Draw(screen, 188 - Font::Width(buf), y, buf, c, 1, cShadow);
    }
    if ((pageT / 30) % 2 == 0) Centre(250, T(W_PRESS_FIRE), cWhite);
}

// The initials: up and down for the letter, fire or right for the next, left back
void Siege::TickEnter() {
    if (pressed) idleT = 0;
    if (pressed & (ARC_BTN_UP | ARC_BTN_DOWN | ARC_BTN_LEFT | ARC_BTN_RIGHT | ARC_BTN_FIRE | ARC_BTN_START)) synth.Play(7, sBlip);
    const bool done = initials.Tick(pressed) || ++idleT > 60 * 30;
    if (done) {
        scores.Insert(score, initials.Name());
        newRank = -1;
        for (size_t i = 0; i < scores.Table().size(); i++)
            if (scores.Table()[i].points == score && scores.Table()[i].name == initials.Name().substr(0, 3)) {
                newRank = (int)i;
                break;
            }
        synth.Play(0, jTable);
        mode = Mode::Title, page = 2, pageT = 0;
        return;
    }
    DrawBack();
    Heading(40, T(W_FINE_SCORE), cGold);
    char buf[32];
    snprintf(buf, sizeof buf, "%06d", score);
    Centre(66, buf, cWhite, 2);
    Centre(100, T(W_ENTER_INITIALS), cCyan);
    const std::string &n = initials.Name();
    for (int i = 0; i < 3; i++) {
        const int x = 112 - 48 + i * 36, y = 134;
        const bool at = i == initials.Cursor();
        Font::Draw(screen, x, y, std::string(1, n[(size_t)i]), at ? cYellow : cWhite, 4, cShadow);
        if (!at) continue;
        // the arrows above and below the letter being typed, and a blinking line under it
        for (int k = 0; k < 4; k++) {
            screen.Fill(x + 9 - k, y - 9 + k, 1 + 2 * k, 1, cGrey);
            screen.Fill(x + 9 - k, y + 36 - k, 1 + 2 * k, 1, cGrey);
        }
        if ((frame / 10) % 2) screen.Fill(x, y + 30, 19, 2, cYellow);
    }
    screen.Draw(sheet[SHOOT_HERO_A], 112, 222 + (int)(std::sin(frame * 0.05f) * 3));
}

} // namespace

std::unique_ptr<Game> MakeShooter(const Env &env) {
    auto g = std::make_unique<Siege>(env);
    if (!g->Load()) return nullptr;
    return g;
}
} // namespace ArcKit

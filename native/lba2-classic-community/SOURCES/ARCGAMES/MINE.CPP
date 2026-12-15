// MINE: "Burrow Bound", the arcade's mine game. A wannie miner crosses the Wannies' mine home to his family: five lanes of rails where
// the mine train's wagons run, the ledge, then five lanes of the lava river crossed on plank rafts, rock slabs and standing stones, to the
// five burrows in the rock where his family waits. Fill all five and the next shift starts, faster, on other tracks. The mine's own
// extras: the wannie's glove (FIRE digs him in and the wagons roll over him), the wannie child's red ball carried home, the fireflies
// over the lava, the runaway wagon the signal lamps and the bell give away, slabs and stones that sink, the lava's fireballs, and the
// miner's lamp, whose oil is his time. The sprites are drawn from the game's own models (MINE.SPR, ScriptRoundTrip's
// ArcadeSpritesMine.cs); the lava, the rafts, the slabs, the rails, the rock and the fireflies are drawn here.
#include "ARCKIT.H"
#include "ARCSPR_MINE.H"

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <sstream>
#include <string>
#include <vector>

namespace ArcKit {
namespace {

// ---- the field -------------------------------------------------------------------------------------------------------------------
constexpr int SW = 240, SH = 320;
constexpr int LANE = 20; // a lane's height and a hop's length
constexpr int HOP = 8;   // the frames of a hop
// the rows: 0 the boardwalk, 1-5 the rails, 6 the ledge, 7-11 the lava, 12 the burrows
constexpr int LEDGE = 6, LAVA0 = 7, TOPLAVA = 11, BURROWS = 12;
constexpr int BX[5] = {40, 80, 120, 160, 200}; // the burrows' middles
constexpr int DIVE = 330;                      // a sinking slab's or stone's cycle: up 180, warning 60, sinking 20, under 50, rising 20
constexpr int FIRE_WARN = 60, FIRE_END = 112;  // a fireball: the lava swells, then it leaps
constexpr int UP = 0, DOWN = 1, LEFT = 2, RIGHT = 3; // (the hero's sprites are in this order)

inline int RowTop(int row) { return 280 - row * LANE; }
inline int RowOfY(int y) { return (299 - y) / LANE; }
inline bool IsRail(int row) { return row >= 1 && row <= 5; }
inline bool IsLava(int row) { return row >= LAVA0 && row <= TOPLAVA; }
inline uint8_t P(int ramp, int step) { return (uint8_t)(ramp * 16 + std::clamp(step, 0, 15)); }
// the palette's fire (its last ramp) and white
constexpr uint8_t FIRE1 = 241, FIRE2 = 242, FIRE3 = 243, FIRE4 = 244, FIRE5 = 245, WHITE = 246;

inline uint32_t Hash(int x, int y, uint32_t s) {
    uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + s * 2246822519u;
    h = (h ^ (h >> 13)) * 1274126177u;
    return h ^ (h >> 16);
}

// ---- the words on the screen, in the game's six languages (without accents: the bezel's letters have none) ------------------------
enum Words {
    TX_PRESS_FIRE, TX_GAME_OVER, TX_LEVEL, TX_HIGH_SCORES, TX_SCORE, TX_HIGH, TX_LAMP, TX_NEW_HIGH, TX_INITIALS, TX_ALL_HOME, TX_BONUS,
    TX_EXTRA, TX_READY, TX_LAMP_OUT, TX_TRAIN, TX_RAFT, TX_SLAB, TX_STONE, TX_FIREFLY, TX_BALL, TX_GLOVE, TX_DIG, TX_BURROW,
    TX_LAVA_BALL, TX_HOWTO, TX_TAGLINE, TX_DEMO, TX_FREE_PLAY, TX_RUNAWAY, TX_COUNT
};
const char *const TEXT[6][TX_COUNT] = {
    {"PRESS FIRE", "GAME OVER", "LEVEL", "HIGH SCORES", "SCORE", "HIGH", "LAMP", "NEW HIGH SCORE!", "ENTER YOUR INITIALS", "ALL HOME!",
     "BONUS", "EXTRA WANNIE!", "READY!", "LAMP OUT!", "MINE TRAIN", "RAFT", "ROCK SLAB", "STONE", "FIREFLY", "RED BALL", "GLOVE",
     "FIRE: DIG", "BURROW", "LAVA BALL", "BRING FIVE WANNIES HOME", "A WANNIE'S WAY HOME", "DEMO", "FREE PLAY", "RUNAWAY WAGON"},
    {"APPUIE SUR FEU", "PARTIE TERMINEE", "NIVEAU", "MEILLEURS SCORES", "SCORE", "RECORD", "LAMPE", "NOUVEAU RECORD!",
     "ENTRE TES INITIALES", "TOUS RENTRES!", "BONUS", "UN WANNIE DE PLUS!", "PRET!", "LAMPE ETEINTE!", "TRAIN DE LA MINE", "RADEAU",
     "DALLE", "PIERRE", "LUCIOLE", "BALLE ROUGE", "GANT", "FEU: CREUSER", "TERRIER", "BOULE DE LAVE", "RAMENE CINQ WANNIES CHEZ EUX",
     "UN WANNIE RENTRE CHEZ LUI", "DEMO", "JEU LIBRE", "WAGON FOU"},
    {"FEUER DRUECKEN", "SPIEL VORBEI", "LEVEL", "BESTENLISTE", "PUNKTE", "REKORD", "LAMPE", "NEUER REKORD!", "GIB DEINE INITIALEN EIN",
     "ALLE DAHEIM!", "BONUS", "EXTRA-WANNIE!", "BEREIT!", "LAMPE AUS!", "GRUBENBAHN", "FLOSS", "STEINPLATTE", "STEIN", "GLUEHWURM",
     "ROTER BALL", "HANDSCHUH", "FEUER: GRABEN", "BAU", "LAVABALL", "BRING FUENF WANNIES HEIM", "EIN WANNIE AUF DEM HEIMWEG", "DEMO",
     "FREIES SPIEL", "WILDE LORE"},
    {"PULSA FUEGO", "FIN DEL JUEGO", "NIVEL", "MEJORES MARCAS", "PUNTOS", "RECORD", "LAMPARA", "NUEVO RECORD!", "ESCRIBE TUS INICIALES",
     "TODOS EN CASA!", "BONUS", "WANNIE EXTRA!", "LISTO!", "SIN LUZ!", "TREN MINERO", "BALSA", "LOSA", "PIEDRA", "LUCIERNAGA",
     "PELOTA ROJA", "GUANTE", "FUEGO: CAVAR", "MADRIGUERA", "BOLA DE LAVA", "LLEVA CINCO WANNIES A CASA", "UN WANNIE VUELVE A CASA",
     "DEMO", "JUEGO LIBRE", "VAGONETA LOCA"},
    {"PREMI FUOCO", "FINE PARTITA", "LIVELLO", "CLASSIFICA", "PUNTI", "RECORD", "LAMPADA", "NUOVO RECORD!", "INSERISCI LE INIZIALI",
     "TUTTI A CASA!", "BONUS", "WANNIE EXTRA!", "PRONTO!", "LAMPADA SPENTA!", "TRENINO DELLA MINIERA", "ZATTERA", "LASTRA", "PIETRA",
     "LUCCIOLA", "PALLA ROSSA", "GUANTO", "FUOCO: SCAVA", "TANA", "PALLA DI LAVA", "PORTA CINQUE WANNIE A CASA",
     "UN WANNIE TORNA A CASA", "DEMO", "GIOCO LIBERO", "CARRELLO IMPAZZITO"},
    {"CARREGA EM FOGO", "FIM DE JOGO", "NIVEL", "MELHORES PONTOS", "PONTOS", "RECORDE", "LAMPADA", "NOVO RECORDE!", "ESCREVE AS INICIAIS",
     "TODOS EM CASA!", "BONUS", "WANNIE EXTRA!", "PRONTO!", "LAMPADA APAGADA!", "COMBOIO DA MINA", "JANGADA", "LAJE", "PEDRA",
     "PIRILAMPO", "BOLA VERMELHA", "LUVA", "FOGO: CAVAR", "TOCA", "BOLA DE LAVA", "LEVA CINCO WANNIES A CASA", "UM WANNIE VOLTA A CASA",
     "DEMO", "JOGO LIVRE", "VAGONETA LOUCA"},
};

// ---- the sounds: all the mine's own -------------------------------------------------------------------------------------------
Tone Tn(Wave w, float hz0, float hz1, float v0, float v1, float ms, float duty = 0.5f) {
    Tone t;
    t.wave = w, t.hz0 = hz0, t.hz1 = hz1, t.vol0 = v0, t.vol1 = v1, t.ms = ms, t.duty = duty;
    return t;
}
Tone Rest(float ms) { return Tn(Wave::Square, 0, 0, 0, 0, ms); }
Sound Join(std::initializer_list<Sound> parts) {
    Sound s;
    for (const Sound &p : parts) s.insert(s.end(), p.begin(), p.end());
    return s;
}
// a tune whose bars are marked with '|'
Sound Notes(Wave w, const char *notes, float stepMs, float vol, float duty = 0.5f) {
    std::string s(notes);
    for (char &c : s)
        if (c == '|') c = ' ';
    return Tune(w, s.c_str(), stepMs, vol, duty);
}
// a bass line on the triangle, a soft brush of noise on each '-'
Sound Bass(const char *notes, float stepMs, float vol) {
    std::istringstream in(notes);
    std::string tok;
    Sound out;
    while (in >> tok) {
        if (tok == "|") continue;
        int steps = 1;
        const size_t colon = tok.find(':');
        if (colon != std::string::npos) steps = std::max(1, std::atoi(tok.c_str() + colon + 1)), tok = tok.substr(0, colon);
        const float ms = stepMs * steps;
        if (tok == "-") {
            out.push_back(Tn(Wave::Noise, 9000, 7000, vol * 0.2f, 0, 18));
            out.push_back(Rest(ms - 18));
            continue;
        }
        const float hz = NoteHz(tok.c_str());
        out.push_back(Tn(Wave::Triangle, hz, hz, vol, vol * 0.5f, ms * 0.85f));
        out.push_back(Rest(ms * 0.15f));
    }
    return out;
}

// the shift's song, D dorian, sixteen bars
const char *const MUSIC_LEAD = "A4 D5 D5 E5 F5:2 E5 D5 | C5 A4 C5 D5 E5:2 C5 - | A4 D5 D5 E5 F5 G5 A5 F5 | G5 E5 C5 E5 D5:3 - | "
                               "F5 A5 A5 G5 F5:2 E5 D5 | E5 G5 G5 F5 E5:2 D5 C5 | D5 F5 E5 D5 C5 A4 C5 E5 | D5:4 A4:2 - - | "
                               "D6 C6 A5 C6 D6:2 A5 - | C6 A5 G5 A5 C6:2 G5 - | F5 G5 A5 C6 D6 C6 A5 G5 | A5:3 G5 F5 E5 D5 E5 | "
                               "F5 A5 A5 G5 F5:2 E5 D5 | E5 G5 G5 F5 E5:2 D5 C5 | D5 F5 E5 D5 C5 E5 G5 E5 | D5:6 - -";
const char *const MUSIC_BASS = "D3 - A3 - D3 - A3 - | C3 - G3 - C3 - G3 - | D3 - A3 - D3 - A3 - | C3 - G3 - D3 - A2 - | "
                               "F3 - C4 - F3 - C4 - | C3 - G3 - C3 - G3 - | Bb2 - F3 - Bb2 - F3 - | D3 - A3 - D3 - A2 - | "
                               "D3 - A3 - D3 - A3 - | C3 - G3 - C3 - G3 - | F3 - C4 - F3 - C4 - | A2 - E3 - A2 - C#3 - | "
                               "F3 - C4 - F3 - C4 - | C3 - G3 - C3 - G3 - | Bb2 - F3 - Bb2 - F3 - | D3 - A3 - D3 - A2 -";

struct Sfx {
    Sound hop, landWood, landStone, bonk, home, firefly, ballUp, ballHome, glove, dig, under, bell, screech, horn, clack, fireWarn,
        fireLeap, squash, sizzle, bloop, burn, lampOut, tick, tock, blip, confirm, extra, spawn;
    Sound startLead, startBass, clearLead, clearBass, loseLead, loseBass, overLead, overBass;
    Sound musicLead, musicBass, hurryLead, hurryBass, titleLead, titleBass;
    Sound blup[4];

    Sfx() {
        const Wave Sq = Wave::Square, Tri = Wave::Triangle, Saw = Wave::Saw, No = Wave::Noise;
        hop = {Tn(No, 2600, 1400, .25f, 0, 18), Tn(Tri, 240, 170, .5f, 0, 42)};          // a soft pat of paws
        landWood = {Tn(Tri, 150, 105, .6f, 0, 60), Tn(No, 500, 300, .12f, 0, 20)};       // planks: a hollow knock
        landStone = {Tn(No, 1100, 600, .3f, 0, 22), Tn(Sq, 190, 160, .18f, 0, 40, .2f)}; // stone: a dry clack
        bonk = {Tn(Sq, 170, 85, .45f, 0, 90), Rest(30), Tn(Tri, 1900, 1900, .18f, 0, 30), Rest(40), Tn(Tri, 2300, 2300, .18f, 0, 30)};
        home = Notes(Sq, "G5 B5 D6 G6:2", 55, .32f, .25f);
        firefly = {Tn(Tri, 1318, 1318, .35f, .2f, 40), Tn(Tri, 1661, 1661, .35f, .2f, 40), Tn(Tri, 1976, 1976, .35f, .2f, 40),
                   Tn(Tri, 2637, 2637, .35f, 0, 140)};
        ballUp = {Tn(Sq, 300, 700, .3f, .3f, 60, .3f), Tn(Sq, 700, 500, .3f, 0, 70, .3f)};
        ballHome = Notes(Sq, "C6 E6 G6 C7 G6 C7:2", 50, .3f, .25f);
        glove = {Tn(Saw, 220, 440, .35f, .35f, 50), Tn(Saw, 440, 440, .35f, 0, 90)};
        dig = {Tn(No, 1500, 600, .5f, .15f, 180), Tn(No, 600, 250, .22f, 0, 140), Tn(Tri, 110, 70, .35f, 0, 80)};
        under = Join({Sound{Tn(No, 300, 2400, .1f, .4f, 160), Tn(No, 2400, 1200, .4f, 0, 120)}, Notes(Sq, "A5 E6", 60, .28f, .25f)});
        bell = {Tn(Sq, 1568, 1568, .3f, .06f, 90), Rest(40), Tn(Sq, 1568, 1568, .3f, .06f, 90), Rest(180)};
        screech = {Tn(Saw, 2300, 1700, .25f, .12f, 300), Tn(Saw, 1700, 1500, .12f, 0, 200)};
        horn = {Tn(Sq, 392, 392, 0, .26f, 30, .4f), Tn(Sq, 392, 392, .26f, .2f, 140, .4f), Rest(50), Tn(Sq, 330, 330, .26f, 0, 260, .4f)};
        clack = {Tn(No, 1800, 900, .2f, 0, 16), Rest(55), Tn(No, 1600, 800, .16f, 0, 16)};
        fireWarn = {Tn(No, 110, 220, .05f, .35f, 950)};
        fireLeap = {Tn(No, 400, 2600, .45f, .1f, 300), Tn(Tri, 500, 120, .3f, 0, 250)};
        squash = {Tn(No, 700, 90, .7f, .15f, 230), Tn(Sq, 120, 40, .45f, 0, 220)};
        sizzle = {Tn(No, 5000, 2500, .5f, .25f, 420), Tn(No, 2500, 900, .25f, 0, 500)};
        bloop = {Tn(Tri, 420, 60, .5f, 0, 420)};
        burn = {Tn(No, 3200, 3200, .55f, .3f, 140), Tn(Saw, 600, 90, .35f, 0, 320)};
        lampOut = {Tn(No, 1200, 300, .3f, 0, 200), Tn(Tri, 600, 140, .4f, 0, 520)};
        tick = {Tn(Sq, 1250, 1250, .2f, 0, 16, .3f)};
        tock = {Tn(Sq, 950, 950, .2f, 0, 16, .3f)};
        blip = {Tn(Sq, 880, 880, .25f, 0, 30, .25f)};
        confirm = {Tn(Sq, 1320, 1320, .3f, 0, 50, .25f), Tn(Sq, 1760, 1760, .3f, 0, 90, .25f)};
        extra = Notes(Sq, "E6 G6 E7 C7 D7 G7:3", 60, .3f, .25f);
        spawn = {Tn(Tri, 660, 990, .22f, 0, 80)};
        for (int k = 0; k < 4; k++) blup[k] = {Tn(Tri, 110.0f + k * 17, 330.0f + k * 35, .22f, 0, 70)};
        // the jingles: a lead and a bass each
        startLead = Notes(Sq, "A4 D5 F5 A5:2 G5 F5 E5 D5 E5 F5:2 D5:4", 95, .4f, .25f);
        startBass = Bass("D3:2 A3:2 D3:2 A3:2 Bb2:2 C3:2 D3:4", 95, .55f);
        clearLead = Notes(Sq, "F5 A5 C6 A5 G5 Bb5 D6 Bb5 A5 C6 F6:4", 85, .4f, .25f);
        clearBass = Bass("F3:4 G3:4 F3:2 C3:2 F2:2", 85, .55f);
        loseLead = Notes(Sq, "F5 E5 D5 A4 - D4:3", 90, .4f, .5f);
        loseBass = Bass("D3:2 A2:2 - D2:3", 90, .55f);
        overLead = Notes(Tri, "A4:2 G4 F4:2 E4 D4:2 C#4 D4:6", 150, .55f);
        overBass = Bass("D3:4 Bb2:4 A2:3 D2:4", 150, .5f);
        musicLead = Notes(Sq, MUSIC_LEAD, 118, .26f, .25f);
        musicBass = Bass(MUSIC_BASS, 118, .42f);
        hurryLead = Notes(Sq, MUSIC_LEAD, 92, .26f, .25f);
        hurryBass = Bass(MUSIC_BASS, 92, .42f);
        // the title coming round: a short sting
        titleLead = Notes(Sq, "D5 A5 F5 D6 - C6 A5 Bb5 A5:4", 85, .4f, .25f);
        titleBass = Bass("D3:4 Bb2:2 A2:2 D3:4", 85, .55f);
    }
};
enum Voice { V_LEAD, V_BASS, V_HERO, V_REWARD, V_HAZARD, V_DEATH, V_AMBIENT, V_UI };

// ---- the tracks: four layouts of the lanes, faster each shift -----------------------------------------------------------------------
// A lane's things in order, each with the gap after it. Rails: 'E' the engine and n wagons, 'W' n empty wagons, 'S' n wagons of stones,
// 'M' n wagons mixed. Lava: 'R' a raft n lanes long, 'L' n rock slabs, 'D' n slabs that sink (from level 2), 'T' a standing stone,
// 'U' a standing stone that sinks (from level 4).
struct Spec {
    char k;
    int n, gap;
};
struct LaneSpec {
    int dir;
    float speed;
    std::vector<Spec> items;
};
struct Layout {
    LaneSpec lane[10]; // the rails' rows 1-5, then the lava's rows 7-11
};

const std::vector<Layout> &Layouts() {
    static const std::vector<Layout> all = {
        Layout{{
            // the old seam
            LaneSpec{-1, 0.55f, {{'W', 1, 90}, {'W', 1, 130}, {'W', 1, 100}}},
            LaneSpec{+1, 0.75f, {{'S', 2, 120}, {'S', 1, 150}}},
            LaneSpec{-1, 0.45f, {{'E', 2, 170}}},
            LaneSpec{+1, 1.15f, {{'W', 1, 160}, {'W', 1, 200}}},
            LaneSpec{-1, 0.80f, {{'E', 1, 110}, {'M', 2, 140}}},
            LaneSpec{+1, 0.50f, {{'R', 3, 60}, {'R', 3, 80}, {'R', 2, 70}}},
            LaneSpec{-1, 0.65f, {{'L', 3, 50}, {'D', 3, 60}, {'L', 2, 70}}},
            LaneSpec{+1, 0.85f, {{'R', 5, 80}, {'R', 4, 100}}},
            LaneSpec{-1, 0.55f, {{'T', 1, 30}, {'T', 1, 44}, {'U', 1, 30}, {'T', 1, 56}, {'T', 1, 36}}},
            LaneSpec{+1, 0.70f, {{'R', 3, 60}, {'R', 2, 56}, {'R', 4, 70}}},
        }},
        Layout{{
            // the deep rails
            LaneSpec{+1, 0.60f, {{'S', 1, 80}, {'W', 2, 120}}},
            LaneSpec{-1, 0.50f, {{'E', 3, 160}}},
            LaneSpec{+1, 1.30f, {{'W', 1, 180}, {'W', 1, 140}}},
            LaneSpec{-1, 0.80f, {{'S', 2, 100}, {'W', 1, 110}}},
            LaneSpec{+1, 0.65f, {{'E', 2, 130}, {'S', 1, 90}}},
            LaneSpec{-1, 0.60f, {{'L', 3, 60}, {'D', 2, 50}, {'L', 3, 70}}},
            LaneSpec{+1, 0.75f, {{'R', 4, 80}, {'R', 2, 60}}},
            LaneSpec{-1, 0.55f, {{'T', 1, 36}, {'T', 1, 30}, {'U', 1, 50}, {'T', 1, 34}}},
            LaneSpec{+1, 0.95f, {{'R', 3, 90}, {'R', 3, 70}}},
            LaneSpec{-1, 0.70f, {{'D', 3, 56}, {'L', 2, 60}, {'R', 3, 60}}},
        }},
        Layout{{
            // the lava falls
            LaneSpec{-1, 0.90f, {{'W', 1, 70}, {'W', 1, 110}, {'S', 1, 90}}},
            LaneSpec{+1, 0.45f, {{'E', 3, 140}}},
            LaneSpec{-1, 0.80f, {{'M', 2, 120}, {'M', 1, 100}}},
            LaneSpec{+1, 1.40f, {{'W', 1, 220}}},
            LaneSpec{-1, 0.60f, {{'E', 1, 90}, {'E', 1, 120}}},
            LaneSpec{+1, 0.70f, {{'R', 2, 60}, {'R', 2, 50}, {'R', 3, 70}}},
            LaneSpec{-1, 0.90f, {{'D', 4, 70}, {'L', 3, 60}}},
            LaneSpec{+1, 0.50f, {{'T', 1, 40}, {'U', 1, 34}, {'T', 1, 40}, {'U', 1, 44}}},
            LaneSpec{-1, 0.80f, {{'R', 4, 70}, {'R', 5, 90}}},
            LaneSpec{+1, 0.60f, {{'L', 3, 50}, {'D', 3, 56}, {'R', 2, 60}}},
        }},
        Layout{{
            // the old wannie's tracks
            LaneSpec{+1, 0.70f, {{'E', 1, 100}, {'W', 2, 120}}},
            LaneSpec{-1, 1.00f, {{'S', 1, 140}, {'S', 1, 110}}},
            LaneSpec{+1, 0.55f, {{'E', 4, 180}}},
            LaneSpec{-1, 0.85f, {{'M', 2, 110}, {'W', 1, 120}}},
            LaneSpec{+1, 1.20f, {{'W', 1, 150}, {'S', 1, 170}}},
            LaneSpec{-1, 0.55f, {{'R', 5, 70}, {'R', 3, 60}}},
            LaneSpec{+1, 0.80f, {{'T', 1, 36}, {'U', 1, 40}, {'T', 1, 30}, {'T', 1, 50}}},
            LaneSpec{-1, 0.70f, {{'D', 3, 60}, {'D', 2, 50}, {'L', 3, 60}}},
            LaneSpec{+1, 1.00f, {{'R', 3, 80}, {'R', 2, 60}}},
            LaneSpec{-1, 0.65f, {{'L', 3, 56}, {'R', 3, 60}, {'D', 2, 50}}},
        }},
    };
    return all;
}

// what a level asks: the speed, the gaps between the wagons and between the things on the lava, what sinks, which hazards, the lamp's oil
struct Rules {
    double mul = 1, railGap = 1, lavaGap = 1;
    bool slabsDive = false, stonesDive = false, runaways = false, fireballs = false;
    int lamp = 1800, runawayGap = 1000, fireGap = 600;
};
Rules RulesFor(int level) {
    Rules r;
    const int n = level - 1;
    r.mul = std::min(1.8, 1.0 + 0.09 * n);
    r.railGap = level <= 4 ? 1.0 : level <= 8 ? 0.85 : 0.75; // (the second round of the tracks is busier, the third busier still)
    r.lavaGap = level <= 4 ? 1.0 : level <= 8 ? 1.1 : 1.2;
    r.slabsDive = level >= 2;
    r.stonesDive = level >= 4;
    r.runaways = level >= 2;
    r.fireballs = level >= 3;
    r.lamp = std::max(22 * 60, 30 * 60 - n * 60);
    r.runawayGap = std::max(360, 1100 - n * 90);
    r.fireGap = std::max(220, 640 - n * 60);
    return r;
}

enum Kind : uint8_t { K_TRAIN, K_RAFT, K_SLABS, K_STONE };
struct Thing {
    Kind kind = K_TRAIN;
    double at = 0; // its left end's place along the lane's loop
    int len = 0, n = 0;
    bool dives = false;
    int phase = 0;
    bool engine = false;
    int cars[6] = {}, carX[6] = {}; // a train's wagons, left to right, and their left ends in it
    int look = 0;                   // a stone's sprite; a raft's grain
};
struct Lane {
    double speed = 0, loop = SW, pad = 0;
    std::vector<Thing> things;
};

enum class Mode { Title, Ready, Play, Dying, Clear, GameOver, Initials };
enum Death { D_SQUASH, D_LAVA, D_SWEPT, D_BURN, D_LAMP };

struct Part {
    float x, y, vx, vy, g;
    int t, life;
    uint8_t c;
    uint8_t kind; // 0 a spark, 1 smoke, 2 dust, 3 light, 4 a lava bubble
};
struct Pop {
    float x, y;
    std::string text;
    int t;
    uint8_t c;
};

class Mine : public Game {
  public:
    explicit Mine(const Env &e) : Game(SW, SH), env(e) {}
    bool Init();
    void Tick() override;
    const uint8_t *Palette() const override { return sheet.Palette(); }
    const char *Title() const override { return "BURROW BOUND"; }
    const char *Byline() const override { return "A WANNIE ACROSS THE MINE"; }

  private:
    // ---- what it is made of
    Env env;
    Sheet sheet;
    Scores scores;
    Initials initials;
    Sfx sfx;
    int lang = 0;
    float sinT[1024] = {};
    uint8_t shade[4][256] = {}; // the palette darkened to 78, 58, 40 and 22 per cent
    uint8_t hot[256] = {};      // the palette red-hot
    struct Box {
        int l = 0, t = 0, r = -1, b = -1;
    };
    std::vector<Box> box; // each sprite's drawn pixels
    std::vector<uint8_t> backdrop, titleBack;
    uint8_t white = 0, gold = 0, grey = 0, dim = 0, red = 0;

    // ---- the game's state
    Mode mode = Mode::Title;
    int page = 0, pageT = 0, modeT = 0, readyLen = 0;
    int newRank = -1; // (the table's newest name, shown off once)
    long frames = 0, clock = 0;
    bool demo = false;
    int demoT = 0, demoDeaths = 0, demoWait = 0;
    Rng rng{0x5EED}, fx{0xF1AE}, demoRng{0xDE70};
    Rules rules;
    int level = 1, score = 0, lives = 0, nextExtra = 10000;
    Lane lanes[13];
    bool filled[5] = {}, ballIn[5] = {};
    int family[5] = {};
    bool musicOn = false, hurry = false;
    int shake = 0, hornWait = 0, clackWait = 0, blupWait = 60;

    struct Hero {
        int row = 0, dir = UP;
        double x = SW / 2;
        bool hopping = false;
        int hopT = 0, toRow = 0;
        double baseX = 0, dx = 0, drift = 0;
        int queued = -1, repeat = 0, daze = 0, dug = 0;
        bool under = false, glove = false, ball = false;
        int best = 0, lamp = 0, spawnT = 0;
        int death = D_SQUASH;
        bool stale = false; // (a direction held as he came out: no hop on it until it's let go -- StepHero)
    } hero;
    struct Runaway {
        bool on = false;
        int row = 1, dir = 1, warn = 0;
        double x = 0, v = 0;
    } runaway;
    int nextRunaway = 0;
    struct Fireball {
        bool on = false;
        int row = LAVA0, t = 0;
        double x = 0, vx = 0;
    } fires[3];
    int nextFire = 0;
    struct Item {
        bool on = false;
        int row = 0, t = 0;
        double x = 0, vx = 0, y = 0;
    } glove, ball, fly;
    int nextGlove = 0, nextBall = 0, nextFly = 0;
    std::vector<Part> parts;
    std::vector<Pop> pops;

    // ---- helpers
    const char *Tx(int id) const { return TEXT[lang][id] ? TEXT[lang][id] : TEXT[0][id]; }
    float FSin(float a) const { return sinT[(int)std::floor(a * (1024 / 6.2831853f)) & 1023]; }
    void Snd(int voice, const Sound &s) { synth.Play(voice, s); }
    void PlayJingle(const Sound &lead, const Sound &bass) {
        synth.Play(V_LEAD, lead);
        synth.Play(V_BASS, bass);
        musicOn = false;
    }
    void StartMusic(bool fast) {
        hurry = fast;
        synth.Play(V_LEAD, fast ? sfx.hurryLead : sfx.musicLead, true);
        synth.Play(V_BASS, fast ? sfx.hurryBass : sfx.musicBass, true);
        musicOn = true;
    }
    void StopMusic() {
        synth.Stop(V_LEAD);
        synth.Stop(V_BASS);
        musicOn = false;
    }

    // the sprites: x the canvas's middle (or the drawn left edge), foot the drawn bottom row; rows from clip down are not drawn
    void Put(int id, int x, int foot, bool flip = false, const uint8_t *remap = nullptr, int solid = -1, int clip = SH);
    void PutLeft(int id, int left, int foot, bool flip = false, const uint8_t *remap = nullptr, int solid = -1, int clip = SH);
    int DrawnWidth(int id) const { return box[(size_t)id].r - box[(size_t)id].l + 1; }

    // ---- the world
    void BuildLanes(const Layout &lay);
    double ThingX(int row, const Thing &th, long t) const {
        const Lane &ln = lanes[row];
        double p = std::fmod(th.at + ln.speed * (double)t, ln.loop);
        if (p < 0) p += ln.loop;
        return p - ln.pad;
    }
    int DiveStage(const Thing &th, long t, int &k) const; // 0 up, 1 warning, 2 sinking, 3 under, 4 rising
    bool Afloat(const Thing &th, long t) const;
    bool WagonAt(int row, double x0, double x1, long t) const;
    const Thing *FootAt(int row, double x, long t, double margin) const;
    bool FireAt(int row, double x, long t) const;
    int BurrowAt(double x) const {
        for (int i = 0; i < 5; i++)
            if (std::abs(x - BX[i]) <= 10) return i;
        return -1;
    }

    // ---- the game
    void NewGame(bool demoRun);
    void StartLevel();
    void ResetHero();
    void StepWorld();
    void StepHero();
    void StartHop(int d);
    void Land();
    void ReachBurrow();
    void Die(int how);
    void StepDeath();
    void AddScore(int pts, double x = -1, double y = -1, uint8_t c = 0);
    void EndDemo();
    int CurrentRow() const { return hero.hopping && hero.hopT * 2 >= HOP ? hero.toRow : hero.row; }
    double HeroY() const; // the hero's feet
    bool SafeMove(int d, int after) const;
    bool BurrowAhead(double x, long t) const;
    int DemoThink();
    void Burst(double x, double y, int n, uint8_t kind, uint8_t c, float speed);

    // ---- the pictures
    void BuildBackdrop();
    void BuildTitleBack();
    void DrawLava(int y0, int y1, bool lanesFlow);
    void DrawBurrow(int cx, int floorY, bool lit, int fam, bool withHero, bool cheer, bool ballThere, int r = 12);
    void DrawRaft(int x0, int top, int len, int seed);
    void DrawSlabs(const Thing &th, int x0, int top);
    void DrawThings();
    void DrawWagons(int row);
    void DrawHero();
    void DrawHazards();
    void DrawItems();
    void DrawFx();
    void DrawHud();
    void DrawGame();
    void DrawFirefly(int x, int y, int t);
    void DrawFireball(int x, int y, int t);
    void Banner(int y, const std::string &text, uint8_t c, int scale = 1);
    void FancyText(int y, const std::string &text, int scale);
    void Darken(int y0, int y1, int level);
    void TickTitle();
    void DrawTitle();
    void TickInitials();
};

// ---- the sprites ------------------------------------------------------------------------------------------------------------------
void Mine::PutLeft(int id, int left, int foot, bool flip, const uint8_t *remap, int solid, int clip) {
    const Sprite &s = sheet[id];
    const Box &b = box[(size_t)id];
    const int l = flip ? s.w - 1 - b.r : b.l;
    const int x0 = left - l, y0 = foot - b.b;
    for (int sy = b.t; sy <= b.b; sy++) {
        const int py = y0 + sy;
        if (py < 0 || py >= screen.h || py >= clip) continue;
        for (int sx = 0; sx < s.w; sx++) {
            const int px = x0 + sx;
            if (px < 0 || px >= screen.w) continue;
            uint8_t c = s.px[(size_t)sy * s.w + (flip ? s.w - 1 - sx : sx)];
            if (!c) continue;
            if (solid >= 0) c = (uint8_t)solid;
            else if (remap) c = remap[c];
            screen.px[(size_t)py * screen.w + px] = c;
        }
    }
}

void Mine::Put(int id, int x, int foot, bool flip, const uint8_t *remap, int solid, int clip) {
    const Sprite &s = sheet[id];
    const Box &b = box[(size_t)id];
    const int l = flip ? s.w - 1 - b.r : b.l;
    PutLeft(id, x - s.ox + l, foot, flip, remap, solid, clip);
}

// ---- the start ----------------------------------------------------------------------------------------------------------------------
bool Mine::Init() {
    if (!sheet.Load(env.data + "/MINE.SPR") || sheet.Count() < MINE_COUNT) return false;
    lang = std::clamp(env.language, 0, 5);
    for (int i = 0; i < 1024; i++) sinT[i] = std::sin(i * 6.2831853f / 1024);
    const uint8_t *pal = sheet.Palette();
    static const float f[4] = {0.78f, 0.58f, 0.4f, 0.22f};
    for (int k = 0; k < 4; k++)
        for (int i = 0; i < 256; i++)
            shade[k][i] = i ? sheet.Nearest((int)(pal[i * 3] * f[k]), (int)(pal[i * 3 + 1] * f[k]), (int)(pal[i * 3 + 2] * f[k])) : 0;
    for (int i = 0; i < 256; i++) {
        const int lum = (pal[i * 3] * 3 + pal[i * 3 + 1] * 4 + pal[i * 3 + 2] * 2) / 9;
        hot[i] = lum < 50 ? P(4, 5) : lum < 100 ? P(4, 10) : lum < 160 ? FIRE1 : FIRE3;
    }
    box.resize((size_t)sheet.Count());
    for (int i = 0; i < sheet.Count(); i++) {
        const Sprite &s = sheet[i];
        Box b;
        b.l = s.w, b.t = s.h;
        for (int y = 0; y < s.h; y++)
            for (int x = 0; x < s.w; x++)
                if (s.px[(size_t)y * s.w + x]) b.l = std::min(b.l, x), b.r = std::max(b.r, x), b.t = std::min(b.t, y), b.b = std::max(b.b, y);
        if (b.r < 0) b = Box{0, 0, 0, 0};
        box[(size_t)i] = b;
    }
    white = sheet.Nearest(250, 250, 240);
    gold = P(6, 11);
    grey = P(3, 10);
    dim = P(3, 7);
    red = P(4, 12);
    scores.Load(env.scores, ARC_GAME_MINE);
    synth.volume = 1.0f;
    BuildBackdrop();
    BuildTitleBack();
    level = 1;
    rules = RulesFor(1);
    BuildLanes(Layouts()[0]);
    return true;
}

// ---- the lanes --------------------------------------------------------------------------------------------------------------------
void Mine::BuildLanes(const Layout &lay) {
    for (Lane &ln : lanes) ln = Lane{};
    for (int i = 0; i < 10; i++) {
        const int row = i < 5 ? 1 + i : LAVA0 + (i - 5);
        const LaneSpec &spec = lay.lane[i];
        Lane &ln = lanes[row];
        ln.speed = spec.dir * spec.speed * rules.mul;
        std::vector<Thing> one;
        double at = 0;
        int longest = 0, index = 0;
        for (const Spec &sp : spec.items) {
            Thing th;
            th.n = sp.n;
            th.at = at;
            switch (sp.k) {
            case 'E':
            case 'W':
            case 'S':
            case 'M': {
                th.kind = K_TRAIN;
                std::vector<int> cars;
                for (int k = 0; k < sp.n; k++)
                    cars.push_back(sp.k == 'W'   ? MINE_WAGON_EMPTY
                                   : sp.k == 'S' ? MINE_WAGON_STONES
                                   : sp.k == 'M' ? (k % 2 ? MINE_WAGON_STONES : MINE_WAGON_EMPTY)
                                                 : (k % 2 ? MINE_WAGON_EMPTY : MINE_WAGON_STONES));
                if (sp.k == 'E') {
                    cars.insert(cars.begin(), MINE_WAGON_ENGINE); // (the engine leads)
                    th.engine = true;
                }
                if (spec.dir > 0) std::reverse(cars.begin(), cars.end());
                th.n = std::min((int)cars.size(), 6);
                int x = 0;
                for (int k = 0; k < th.n; k++) {
                    th.cars[k] = cars[(size_t)k];
                    th.carX[k] = x;
                    x += DrawnWidth(cars[(size_t)k]) + 1;
                }
                th.len = x - 1;
                break;
            }
            case 'R':
                th.kind = K_RAFT;
                th.len = sp.n * LANE - 4;
                th.look = (int)(Hash(row, index, 7) & 255);
                break;
            case 'L':
            case 'D':
                th.kind = K_SLABS;
                th.len = sp.n * LANE - 2;
                th.dives = sp.k == 'D' && rules.slabsDive;
                break;
            default:
                th.kind = K_STONE;
                th.look = index % 2 ? MINE_STONE_ROUND : MINE_STONE_TALL;
                th.len = DrawnWidth(th.look);
                th.dives = sp.k == 'U' && rules.stonesDive;
                break;
            }
            th.phase = (index * 97 + row * 53) % DIVE;
            longest = std::max(longest, th.len);
            at += th.len + (th.kind == K_TRAIN ? std::max(50.0, sp.gap * rules.railGap) : sp.gap * rules.lavaGap);
            one.push_back(th);
            index++;
        }
        // the loop: the pattern again until it is longer than the screen and its longest thing
        const double period = at;
        double loop = 0;
        do {
            for (Thing th : one) {
                th.at += loop;
                th.phase = (th.phase + (int)loop * 7) % DIVE;
                ln.things.push_back(th);
            }
            loop += period;
        } while (loop < SW + longest + 8);
        ln.loop = loop;
        ln.pad = loop - SW;
    }
}

int Mine::DiveStage(const Thing &th, long t, int &k) const {
    k = 0;
    if (!th.dives) return 0;
    const int c = (int)((t + th.phase) % DIVE);
    if (c < 180) {
        k = c;
        return 0;
    }
    if (c < 240) {
        k = c - 180;
        return 1;
    }
    if (c < 260) {
        k = c - 240;
        return 2;
    }
    if (c < 310) {
        k = c - 260;
        return 3;
    }
    k = c - 310;
    return 4;
}

bool Mine::Afloat(const Thing &th, long t) const {
    int k;
    const int st = DiveStage(th, t, k);
    return st <= 1 || (st == 2 && k < 8) || (st == 4 && k >= 12);
}

bool Mine::WagonAt(int row, double x0, double x1, long t) const {
    for (const Thing &th : lanes[row].things) {
        const double x = ThingX(row, th, t);
        if (x + th.len - 3 > x0 && x + 3 < x1) return true;
    }
    if (runaway.on && runaway.row == row) {
        const long k = t - clock;
        double x;
        if (runaway.warn > 0) {
            if (k < runaway.warn) return false;
            x = (runaway.dir > 0 ? -40.0 : SW + 4.0) + runaway.v * (double)(k - runaway.warn);
        } else
            x = runaway.x + runaway.v * (double)k;
        const int len = DrawnWidth(MINE_WAGON_EMPTY);
        if (x + len - 3 > x0 && x + 3 < x1) return true;
    }
    return false;
}

const Thing *Mine::FootAt(int row, double x, long t, double margin) const {
    for (const Thing &th : lanes[row].things) {
        const double l = ThingX(row, th, t);
        if (x >= l + margin && x <= l + th.len - margin && Afloat(th, t)) return &th;
    }
    return nullptr;
}

bool Mine::FireAt(int row, double x, long t) const {
    for (const Fireball &f : fires) {
        if (!f.on || f.row != row) continue;
        const long tt = f.t + (t - clock);
        if (tt < FIRE_WARN + 2 || tt > FIRE_END - 4) continue;
        const double at = f.x + f.vx * (double)(tt - FIRE_WARN);
        if (std::abs(x - at) < 9) return true;
    }
    return false;
}

// ---- the game ----------------------------------------------------------------------------------------------------------------------
void Mine::NewGame(bool demoRun) {
    synth.StopAll();
    musicOn = false;
    demo = demoRun;
    level = 1;
    score = 0;
    lives = 4;
    nextExtra = 10000;
    rng = Rng(0x5EED0000u + (uint32_t)frames * 2654435761u);
    demoRng = Rng(0xDE70u + (uint32_t)frames);
    demoT = demoDeaths = demoWait = 0;
    parts.clear();
    pops.clear();
    hero.glove = false;
    StartLevel();
    ResetHero();
    mode = Mode::Ready;
    modeT = 0;
    readyLen = demo ? 30 : 110;
    PlayJingle(sfx.startLead, sfx.startBass);
}

void Mine::StartLevel() {
    rules = RulesFor(level);
    clock = 0;
    BuildLanes(Layouts()[(size_t)((level - 1) % 4)]);
    static const int FAMILY[5] = {MINE_FAMILY_GRANDMA, MINE_FAMILY_OLD, MINE_FAMILY_CHILD, MINE_FAMILY_DAD, MINE_FAMILY_FIREFLIES};
    for (int i = 0; i < 5; i++) {
        filled[i] = ballIn[i] = false;
        family[i] = FAMILY[(i + level - 1) % 5];
    }
    runaway = Runaway{};
    for (Fireball &f : fires) f = Fireball{};
    glove = ball = fly = Item{};
    nextRunaway = rules.runawayGap / 2 + rng.Range(0, 300);
    nextFire = rules.fireGap / 2 + rng.Range(0, 200);
    nextGlove = 420 + rng.Range(0, 300);
    nextBall = 900 + rng.Range(0, 400);
    nextFly = 500 + rng.Range(0, 300);
}

void Mine::ResetHero() {
    const bool keepGlove = hero.glove;
    hero = Hero{};
    hero.glove = keepGlove;
    hero.row = 0;
    hero.x = SW / 2;
    hero.dir = UP;
    hero.lamp = rules.lamp;
    hero.spawnT = 24;
    hero.stale = true;
    if (hurry && musicOn) StartMusic(false);
}

double Mine::HeroY() const {
    if (!hero.hopping) return RowTop(hero.row) + 16;
    const double p = hero.hopT / (double)HOP;
    const double y0 = RowTop(hero.row) + 16, y1 = RowTop(hero.toRow) + 16;
    return y0 + (y1 - y0) * p - std::sin(p * 3.14159265) * 4;
}

void Mine::AddScore(int pts, double x, double y, uint8_t c) {
    if (demo) return;
    score += pts;
    if (x >= 0) pops.push_back(Pop{(float)x, (float)y, std::to_string(pts), 0, c ? c : white});
    if (score >= nextExtra) {
        nextExtra += 20000;
        lives = std::min(lives + 1, 9);
        pops.push_back(Pop{SW / 2.0f, 172, Tx(TX_EXTRA), -30, FIRE4});
        Snd(V_REWARD, sfx.extra);
    }
}

void Mine::Burst(double x, double y, int n, uint8_t kind, uint8_t c, float speed) {
    for (int i = 0; i < n; i++) {
        const float a = fx.Range(0, 359) * 0.0174533f, s = speed * (0.4f + fx.Range(0, 60) / 100.0f);
        Part p;
        p.x = (float)x, p.y = (float)y, p.vx = std::cos(a) * s, p.vy = std::sin(a) * s - (kind == 1 ? 0.4f : 0);
        p.g = kind == 0 ? 0.08f : kind == 2 ? 0.05f : kind == 1 ? -0.01f : 0;
        p.t = 0, p.life = kind == 1 ? 40 + fx.Range(0, 20) : 18 + fx.Range(0, 14);
        p.c = c, p.kind = kind;
        parts.push_back(p);
    }
}

void Mine::EndDemo() {
    synth.StopAll();
    demo = false;
    mode = Mode::Title;
    page = 0;
    pageT = 0;
    parts.clear();
    pops.clear();
}

void Mine::Tick() {
    frames++;
    switch (mode) {
    case Mode::Title: TickTitle(); return;
    case Mode::Initials: TickInitials(); return;
    default: break;
    }
    modeT++;
    if (demo) {
        demoT++;
        if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
            NewGame(false);
            DrawGame();
            return;
        }
        if (demoT > 2400 || demoDeaths >= 2) {
            EndDemo();
            DrawTitle();
            return;
        }
    }
    StepWorld();
    switch (mode) {
    case Mode::Ready:
        if (modeT >= readyLen) {
            mode = Mode::Play;
            modeT = 0;
            if (!musicOn) StartMusic(false);
        }
        break;
    case Mode::Play: StepHero(); break;
    case Mode::Dying: StepDeath(); break;
    case Mode::Clear:
        if (modeT == 50) {
            AddScore(1000);
            pops.push_back(Pop{SW / 2.0f, 196, std::string(Tx(TX_BONUS)) + " 1000", 0, FIRE4});
            Snd(V_REWARD, sfx.ballHome);
        }
        if (modeT % 12 == 0) Burst(BX[fx.Range(0, 4)], 40, 8, 3, (uint8_t)(fx.Chance(50) ? FIRE5 : P(8, 14)), 1.4f);
        if (modeT >= 230) {
            level++;
            StartLevel();
            ResetHero();
            mode = Mode::Ready;
            modeT = 0;
            readyLen = 100;
            StartMusic(false);
        }
        break;
    case Mode::GameOver:
        if (modeT >= 260) {
            if (demo) {
                EndDemo();
                DrawTitle();
                return;
            }
            synth.StopAll();
            if (scores.Qualifies(score)) {
                mode = Mode::Initials;
                modeT = 0;
                initials.Begin("AAA");
            } else {
                mode = Mode::Title;
                page = 2;
                pageT = 0;
            }
        }
        break;
    default: break;
    }
    if (mode == Mode::Play && !musicOn && !synth.Playing(V_LEAD) && !synth.Playing(V_BASS)) StartMusic(hurry);
    if (mode == Mode::Title || mode == Mode::Initials) return;
    DrawGame();
}

// the lanes' clock, the hazards that come and go, the extras, the effects and the mine's own sounds
void Mine::StepWorld() {
    clock++;
    const bool live = mode == Mode::Play || mode == Mode::Ready || mode == Mode::Dying;
    // a runaway wagon: the signal lamp and the bell first, then it comes through fast
    if (rules.runaways && live && !runaway.on && --nextRunaway <= 0) {
        runaway.on = true;
        runaway.row = rng.Range(1, 5);
        runaway.dir = lanes[runaway.row].speed > 0 ? 1 : -1;
        runaway.v = runaway.dir * std::min(5.0, 3.2 * rules.mul);
        runaway.warn = 90;
        runaway.x = runaway.dir > 0 ? -40.0 : SW + 4.0;
    }
    if (runaway.on) {
        if (runaway.warn > 0) {
            if (runaway.warn % 32 == 26 && mode != Mode::Dying) Snd(V_HAZARD, sfx.bell);
            if (--runaway.warn == 0) Snd(V_HAZARD, sfx.screech);
        } else {
            runaway.x += runaway.v;
            if (fx.Chance(70)) {
                const double wx = runaway.x + (runaway.dir > 0 ? 4 : DrawnWidth(MINE_WAGON_EMPTY) - 4);
                Burst(wx, RowTop(runaway.row) + 17, 1, 0, fx.Chance(50) ? FIRE4 : FIRE5, 1.2f);
            }
            if (runaway.x < -60 || runaway.x > SW + 60) {
                runaway.on = false;
                nextRunaway = rules.runawayGap + rng.Range(0, 400);
            }
        }
    }
    // the lava's fireballs: the lava swells where one will leap
    if (rules.fireballs && live && --nextFire <= 0) {
        for (Fireball &f : fires) {
            if (f.on) continue;
            f.on = true;
            f.t = 0;
            if (IsLava(hero.row) && rng.Chance(60)) {
                f.row = hero.row;
                f.x = std::clamp(hero.x + rng.Range(-30, 30), 12.0, SW - 12.0);
            } else {
                f.row = rng.Range(LAVA0, TOPLAVA);
                f.x = rng.Range(16, SW - 16);
            }
            f.vx = rng.Range(-30, 30) / 100.0;
            if (mode == Mode::Play) Snd(V_HAZARD, sfx.fireWarn);
            break;
        }
        nextFire = rules.fireGap + rng.Range(0, 300);
    }
    for (Fireball &f : fires) {
        if (!f.on) continue;
        if (++f.t == FIRE_WARN && mode == Mode::Play) Snd(V_HAZARD, sfx.fireLeap);
        if (f.t > FIRE_WARN && f.t % 3 == 0) {
            const double x = f.x + f.vx * (f.t - FIRE_WARN);
            const double h = std::sin((f.t - FIRE_WARN) / (double)(FIRE_END - FIRE_WARN) * 3.14159265) * 34;
            Burst(x, RowTop(f.row) + 10 - h, 1, 0, fx.Chance(50) ? FIRE2 : FIRE3, 0.5f);
        }
        if (f.t >= FIRE_END) {
            Burst(f.x + f.vx * (FIRE_END - FIRE_WARN), RowTop(f.row) + 10, 8, 0, FIRE3, 1.2f);
            f.on = false;
        }
    }
    // the glove, on the boardwalk or the ledge
    if (glove.on) {
        if (++glove.t > 660) glove.on = false, nextGlove = 900 + rng.Range(0, 600);
    } else if (live && !hero.glove && --nextGlove <= 0) {
        glove.on = true;
        glove.t = 0;
        glove.row = rng.Chance(50) ? 0 : LEDGE;
        glove.x = 20 + 20 * rng.Range(0, 10);
    }
    // the child's red ball, rolling along the ledge
    if (ball.on) {
        ball.x += ball.vx;
        if (ball.x < 14 || ball.x > SW - 14) ball.vx = -ball.vx;
        if (++ball.t > 900) ball.on = false, nextBall = 1100 + rng.Range(0, 600);
    } else if (live && !hero.ball && --nextBall <= 0) {
        ball.on = true;
        ball.t = 0;
        ball.row = LEDGE;
        ball.x = rng.Chance(50) ? 16 : SW - 16;
        ball.vx = ball.x < SW / 2 ? 0.35 : -0.35;
    }
    // a firefly, wandering over the lava
    if (fly.on) {
        fly.t++;
        fly.x = SW / 2 + 92 * std::sin(fly.t * 0.0105 + fly.vx);
        fly.y = 110 + 40 * std::sin(fly.t * 0.0233 + 1.3 + fly.vx);
        if (fly.t > 640) fly.on = false, nextFly = 600 + rng.Range(0, 500);
    } else if (live && --nextFly <= 0) {
        fly.on = true;
        fly.t = 0;
        fly.vx = rng.Range(0, 628) / 100.0;
    }
    // the effects
    for (Part &p : parts) {
        p.x += p.vx, p.y += p.vy, p.vy += p.g, p.t++;
        if (p.kind == 1) p.vx *= 0.96f;
    }
    parts.erase(std::remove_if(parts.begin(), parts.end(), [](const Part &p) { return p.t >= p.life; }), parts.end());
    for (Pop &p : pops) {
        p.t++;
        if (p.t > 0 && p.t < 40) p.y -= 0.5f;
    }
    pops.erase(std::remove_if(pops.begin(), pops.end(), [](const Pop &p) { return p.t > 75; }), pops.end());
    if (shake > 0) shake--;
    // the lava's bubbles
    if (fx.Chance(35)) {
        const int row = fx.Range(LAVA0, TOPLAVA), x = fx.Range(4, SW - 4);
        if (!FootAt(row, x, clock, -4)) parts.push_back(Part{(float)x, (float)(RowTop(row) + fx.Range(4, 16)), 0, 0, 0, 0, 14, FIRE4, 4});
    }
    // the mine's sounds: the lava's blups, the wagons' wheels on the rail joints by the miner, the engine's horn coming in
    if (mode != Mode::Play) return;
    if (--blupWait <= 0) {
        Snd(V_AMBIENT, sfx.blup[fx.Range(0, 3)]);
        blupWait = 50 + fx.Range(0, 70);
    }
    if (clackWait > 0) clackWait--;
    if (hornWait > 0) hornWait--;
    for (int row = 1; row <= 5; row++) {
        if (std::abs(row - hero.row) > 1) continue;
        for (const Thing &th : lanes[row].things) {
            const double x = ThingX(row, th, clock);
            if (clackWait == 0 && x < hero.x + 30 && x + th.len > hero.x - 30) {
                Snd(V_AMBIENT, sfx.clack);
                clackWait = std::max(10, (int)(24 / std::abs(lanes[row].speed)));
            }
        }
    }
    for (int row = 1; row <= 5; row++)
        for (const Thing &th : lanes[row].things) {
            if (!th.engine || hornWait > 0) continue;
            const double x = ThingX(row, th, clock), was = ThingX(row, th, clock - 1);
            const bool in = lanes[row].speed > 0 ? (was + th.len < 0 && x + th.len >= 0) : (was > SW && x <= SW);
            if (in) {
                Snd(V_HAZARD, sfx.horn);
                hornWait = 240;
            }
        }
}

void Mine::StartHop(int d) {
    Hero &h = hero;
    h.dir = d;
    int to = h.row;
    double dx = 0;
    if (d == UP) to++;
    if (d == DOWN) to--;
    if (d == LEFT) dx = -LANE;
    if (d == RIGHT) dx = LANE;
    if (to < 0 || to > BURROWS) return;
    if (!IsLava(h.row) && dx != 0 && (h.x + dx < 10 || h.x + dx > SW - 10)) return; // (the mine's walls)
    h.hopping = true;
    h.hopT = 0;
    h.toRow = to;
    h.baseX = h.x;
    h.dx = dx;
    h.drift = IsLava(h.row) && FootAt(h.row, h.x, clock, -3) ? lanes[h.row].speed : 0;
    Snd(V_HERO, sfx.hop);
}

void Mine::StepHero() {
    Hero &h = hero;
    if (h.spawnT > 0) h.spawnT--;
    if (h.daze > 0) h.daze--;
    if (h.repeat > 0) h.repeat--;
    // the lamp's oil
    if (--h.lamp <= 0) {
        Die(D_LAMP);
        return;
    }
    if (h.lamp == rules.lamp / 4) StartMusic(true);
    if (h.lamp < rules.lamp / 4 && h.lamp % 30 == 0) Snd(V_UI, (h.lamp / 30) % 2 ? sfx.tick : sfx.tock);

    // dug in: the wagons roll over him
    if (h.dug > 0) {
        const bool over = IsRail(h.row) && WagonAt(h.row, h.x - 7, h.x + 7, clock);
        if (over) h.under = true;
        if (h.dug == 1 && over) return; // (he stays down until the last wagon is by)
        if (--h.dug == 0) {
            Burst(h.x, RowTop(h.row) + 14, 10, 2, P(1, 9), 1.0f);
            if (h.under) {
                AddScore(200, h.x, RowTop(h.row));
                Snd(V_REWARD, sfx.under);
            }
        }
        return;
    }

    static const unsigned BITS[4] = {ARC_BTN_UP, ARC_BTN_DOWN, ARC_BTN_LEFT, ARC_BTN_RIGHT};
    int want = -1;
    if (demo)
        want = h.hopping ? -1 : DemoThink();
    else {
        for (int k = 0; k < 4; k++)
            if (Pressed(BITS[k])) want = k;
        // (a direction still held from the last miner -- his hop up into his burrow -- moved the new one the moment he came out: up onto
        // the rails while he was still blinking in, under the wagons -- the user, 2026-12-15: "after Twinsen successfully gets to the
        // other side the next wannie (frog) that spawns does so directly on the track instead of the safety of the side which can cause
        // it to instantly get squashed". Now a held direction moves him only once every direction has been let go; a fresh press at once)
        if (h.stale && !Held(ARC_BTN_UP | ARC_BTN_DOWN | ARC_BTN_LEFT | ARC_BTN_RIGHT)) h.stale = false;
        if (h.hopping) {
            if (want >= 0 && h.hopT >= HOP - 4) h.queued = want;
            want = -1;
        } else {
            if (want < 0 && h.queued >= 0) want = h.queued;
            if (want < 0 && h.repeat == 0 && !h.stale)
                for (int k = 3; k >= 0; k--)
                    if (Held(BITS[k])) want = k;
            h.queued = -1;
        }
    }

    if (!h.hopping) {
        // carried by what he stands on
        if (IsLava(h.row)) {
            if (!FootAt(h.row, h.x, clock, -3)) {
                Die(D_LAVA);
                return;
            }
            h.x += lanes[h.row].speed;
            if (h.x < 4 || h.x > SW - 4) {
                Die(D_SWEPT);
                return;
            }
        }
        if (want >= 0 && h.daze == 0) StartHop(want);
        else if (!demo && Pressed(ARC_BTN_FIRE) && h.glove && h.row <= LEDGE) {
            h.glove = false;
            h.dug = 84;
            h.under = false;
            Burst(h.x, RowTop(h.row) + 14, 14, 2, P(1, 8), 1.2f);
            Snd(V_HERO, sfx.dig);
        }
    }
    if (h.hopping) {
        h.hopT++;
        h.baseX += h.drift;
        h.x = h.baseX + h.dx * h.hopT / HOP;
        if (h.hopT >= HOP) Land();
        if (mode != Mode::Play) return;
    }

    // what can hit him where he is
    const int row = CurrentRow();
    if (IsRail(row) && WagonAt(row, h.x - 5, h.x + 5, clock)) {
        Die(D_SQUASH);
        return;
    }
    if (IsLava(row) && FireAt(row, h.x, clock)) {
        Die(D_BURN);
        return;
    }
    // the extras within reach
    const double hy = HeroY() - 8;
    if (fly.on && std::abs(fly.x - h.x) < 11 && std::abs(fly.y - hy) < 13) {
        fly.on = false;
        nextFly = 700 + rng.Range(0, 500);
        AddScore(200, fly.x, fly.y - 6, P(8, 14));
        Burst(fly.x, fly.y, 16, 3, P(8, 14), 1.3f);
        Snd(V_REWARD, sfx.firefly);
    }
    if (!h.hopping) {
        if (glove.on && glove.row == h.row && std::abs(glove.x - h.x) < 11) {
            glove.on = false;
            h.glove = true;
            AddScore(100, h.x, RowTop(h.row) - 2);
            Snd(V_REWARD, sfx.glove);
        }
        if (ball.on && ball.row == h.row && std::abs(ball.x - h.x) < 11) {
            ball.on = false;
            h.ball = true;
            Snd(V_REWARD, sfx.ballUp);
        }
    }
}

void Mine::Land() {
    Hero &h = hero;
    h.hopping = false;
    h.row = h.toRow;
    h.x = h.baseX + h.dx;
    h.repeat = 6;
    if (h.row == BURROWS) {
        ReachBurrow();
        return;
    }
    if (h.row > h.best) {
        h.best = h.row;
        AddScore(10);
    }
    if (IsLava(h.row)) {
        const Thing *on = FootAt(h.row, h.x, clock, -3);
        if (!on) {
            Die(D_LAVA);
            return;
        }
        Snd(V_HERO, on->kind == K_RAFT ? sfx.landWood : sfx.landStone);
    }
}

void Mine::ReachBurrow() {
    Hero &h = hero;
    const int i = BurrowAt(h.x);
    if (i < 0 || filled[i]) {
        // the rock, or a burrow already home: bounced back to the lava's last lane, dazed
        h.hopping = true;
        h.hopT = 0;
        h.row = BURROWS;
        h.toRow = TOPLAVA;
        h.baseX = h.x;
        h.dx = 0;
        h.drift = 0;
        h.daze = 30;
        h.dir = DOWN;
        Burst(h.x, RowTop(BURROWS) + 6, 8, 2, P(14, 9), 1.0f);
        Snd(V_HERO, sfx.bonk);
        return;
    }
    filled[i] = true;
    const int bonus = 50 + h.lamp / 60 * 10;
    AddScore(bonus, BX[i], 30, FIRE4);
    Snd(V_REWARD, sfx.home);
    Burst(BX[i], 46, 12, 3, FIRE5, 1.2f);
    if (h.ball) {
        ballIn[i] = true;
        const int pts = family[i] == MINE_FAMILY_CHILD ? 1000 : 500;
        AddScore(pts, BX[i], 18, P(4, 13));
        Snd(V_HAZARD, sfx.ballHome);
    }
    bool all = true;
    for (bool f : filled) all = all && f;
    if (all) {
        mode = Mode::Clear;
        modeT = 0;
        StopMusic();
        PlayJingle(sfx.clearLead, sfx.clearBass);
        return;
    }
    ResetHero();
    Snd(V_UI, sfx.spawn);
}

void Mine::Die(int how) {
    hero.row = CurrentRow();
    hero.death = how;
    hero.hopping = false;
    hero.ball = false;
    hero.glove = false;
    mode = Mode::Dying;
    modeT = 0;
    StopMusic();
    const double y = RowTop(hero.row) + 14;
    switch (how) {
    case D_SQUASH:
        Snd(V_DEATH, sfx.squash);
        Burst(hero.x, y, 16, 2, P(14, 9), 1.6f);
        shake = 10;
        break;
    case D_LAVA:
    case D_SWEPT:
        Snd(V_DEATH, sfx.sizzle);
        Snd(V_HERO, sfx.bloop);
        Burst(hero.x, y - 4, 10, 1, P(3, 11), 0.8f);
        break;
    case D_BURN:
        Snd(V_DEATH, sfx.burn);
        Burst(hero.x, y - 8, 18, 0, FIRE3, 1.8f);
        shake = 6;
        break;
    default: Snd(V_DEATH, sfx.lampOut); break;
    }
    if (how != D_LAMP) PlayJingle(sfx.loseLead, sfx.loseBass);
}

void Mine::StepDeath() {
    if (hero.death == D_LAVA || hero.death == D_SWEPT || hero.death == D_BURN) {
        if (modeT % 5 == 0 && modeT < 60) Burst(hero.x + fx.Range(-5, 5), RowTop(hero.row) + 8, 1, 1, P(3, 10), 0.4f);
    }
    if (hero.death == D_SQUASH && modeT < 50 && modeT % 8 == 0) Burst(hero.x, RowTop(hero.row) + 6, 1, 3, FIRE5, 0.6f);
    if (modeT < 110) return;
    if (demo) demoDeaths++;
    if (--lives <= 0) {
        mode = Mode::GameOver;
        modeT = 0;
        if (!demo) PlayJingle(sfx.overLead, sfx.overBass); // (the demo's end: no lament for a game nobody played)
        return;
    }
    ResetHero();
    mode = Mode::Ready;
    modeT = 0;
    readyLen = 50;
}

// ---- the demo's miner: he looks ahead along the lanes and goes when it is safe ---------------------------------------------------------
bool Mine::SafeMove(int d, int after) const {
    const Hero &h = hero;
    int to = h.row;
    double dx = 0;
    if (d == UP) to++;
    if (d == DOWN) to--;
    if (d == LEFT) dx = -LANE;
    if (d == RIGHT) dx = LANE;
    if (to < 0) return false;
    const double drift = IsLava(h.row) ? lanes[h.row].speed : 0;
    if (to == BURROWS) {
        const double x = h.x + drift * HOP;
        const int b = BurrowAt(x);
        return b >= 0 && !filled[b] && std::abs(x - BX[b]) <= 6;
    }
    if (!IsLava(to) && dx != 0 && (h.x + dx < 10 || h.x + dx > SW - 10)) return false;
    const int hop = d < 0 ? 0 : HOP;
    double x = h.x;
    for (int k = 1; k <= hop + after; k++) {
        const long t = clock + k;
        int row = to;
        if (k <= hop) {
            x = h.x + drift * k + dx * k / hop;
            row = k * 2 < hop ? h.row : to;
        } else if (IsLava(to))
            x += lanes[to].speed;
        if (IsRail(row) && WagonAt(row, x - 8, x + 8, t)) return false;
        if (IsLava(row) && k >= hop && (!FootAt(row, x, t, 4) || x < 14 || x > SW - 14)) return false;
        if (IsLava(row) && FireAt(row, x, t)) return false;
    }
    return true;
}

// whether riding the lava's last lane from x (at clock t) brings him under an empty burrow before his footing ends
bool Mine::BurrowAhead(double x, long t) const {
    const double v = lanes[TOPLAVA].speed;
    for (int k = 0; k < 300; k++, t++, x += v) {
        if (!FootAt(TOPLAVA, x, t, 4) || x < 14 || x > SW - 14) return false;
        const int b = BurrowAt(x);
        if (b >= 0 && !filled[b] && std::abs(x - BX[b]) <= 5) return true;
    }
    return false;
}

int Mine::DemoThink() {
    const Hero &h = hero;
    const bool stay = SafeMove(-1, 24);
    if (demoWait > 0 && stay) {
        demoWait--;
        return -1;
    }
    const double drift = IsLava(h.row) ? lanes[h.row].speed : 0;
    if (h.row == TOPLAVA) {
        if (SafeMove(UP, 0)) return UP;
        if (stay && BurrowAhead(h.x, clock)) return -1;
        if (SafeMove(DOWN, 18)) return DOWN;
    } else if (SafeMove(UP, 18) && (h.row != TOPLAVA - 1 || BurrowAhead(h.x + drift * HOP, clock + HOP))) {
        demoWait = demoRng.Range(0, 8);
        return UP;
    }
    // towards the nearest empty burrow
    double target = SW / 2, best = 1e9;
    for (int i = 0; i < 5; i++)
        if (!filled[i] && std::abs(BX[i] - h.x) < best) best = std::abs(BX[i] - h.x), target = BX[i];
    const int side = target > h.x ? RIGHT : LEFT;
    if (stay && (IsLava(h.row) || std::abs(target - h.x) < 12)) return -1;
    if (h.row <= LEDGE && std::abs(target - h.x) >= 12 && SafeMove(side, 18)) return side;
    if (stay) return -1;
    if (SafeMove(side, 18)) return side;
    if (SafeMove(side ^ 1, 18)) return side ^ 1;
    if (SafeMove(DOWN, 18)) return DOWN;
    return -1;
}

// ---- the pictures -------------------------------------------------------------------------------------------------------------------
// The rock, the beam, the rails, the ledge and the boardwalk: drawn once
void Mine::BuildBackdrop() {
    Screen &s = screen;
    s.Clear(P(3, 1));
    // the rock wall of the burrows
    for (int y = 24; y < 60; y++)
        for (int x = 0; x < SW; x++) {
            const uint32_t h = Hash(x / 3, y / 2, 11), h2 = Hash(x, y, 12);
            int st = 3 + (int)(h % 3);
            const float strata = std::sin(x * 0.05f + y * 0.6f) + std::sin(x * 0.13f - y * 0.3f) * 0.5f;
            if (strata > 1.1f) st--;
            if (strata < -1.2f) st++;
            if (h2 % 23 == 0) st += 2;
            s.Pixel(x, y, P(14, st));
        }
    // the beam the lamps hang from, its bolts
    s.Fill(0, 24, SW, 4, P(1, 7));
    s.Fill(0, 24, SW, 1, P(1, 10));
    s.Fill(0, 27, SW, 1, P(1, 3));
    for (int x = 10; x < SW; x += 40) s.Pixel(x, 25, P(3, 11)), s.Pixel(x + 20, 26, P(3, 9));
    // the lava's far shore under the burrows
    for (int x = 0; x < SW; x++) {
        const int d = 1 + (int)(Hash(x / 2, 0, 13) % 2);
        s.Fill(x, 60 - d, 1, d, P(14, 2));
    }
    // the ledge: its floor, its lip over the lava, its kerb
    for (int y = 160; y < 180; y++)
        for (int x = 0; x < SW; x++) {
            const uint32_t h = Hash(x / 2, y / 2, 21), h2 = Hash(x, y, 22);
            int st = 6 + (int)(h % 3);
            if (h2 % 17 == 0) st = 9;
            if (h2 % 19 == 0) st = 4;
            s.Pixel(x, y, P(14, st));
        }
    for (int x = 0; x < SW; x++) {
        const int d = 2 + (int)(Hash(x / 3, 1, 23) % 2);
        s.Fill(x, 160, 1, d, P(14, 3));
        s.Pixel(x, 160, P(4, 6));
    }
    s.Fill(0, 178, SW, 2, P(14, 4));
    // the rails: ballast, sleepers, the two rails
    for (int row = 1; row <= 5; row++) {
        const int top = RowTop(row);
        for (int y = top; y < top + LANE; y++)
            for (int x = 0; x < SW; x++) {
                const uint32_t h = Hash(x, y, 31 + row);
                s.Pixel(x, y, P(14, 5 + (int)(h % 3) - (h % 29 == 0 ? 2 : 0)));
            }
        s.Fill(0, top, SW, 1, P(14, 3));
        for (int x = (row * 5) % 12; x < SW; x += 12) {
            s.Fill(x, top + 5, 4, 13, P(1, 5));
            s.Fill(x, top + 5, 4, 1, P(1, 8));
            s.Fill(x + 3, top + 6, 1, 12, P(1, 3));
        }
        for (int r = 0; r < 2; r++) {
            const int y = top + (r ? 15 : 7);
            s.Fill(0, y, SW, 1, P(3, 12));
            s.Fill(0, y + 1, SW, 1, P(3, 7));
            s.Fill(0, y + 2, SW, 1, P(1, 2));
        }
    }
    // the boardwalk
    for (int y = 280; y < 300; y++)
        for (int x = 0; x < SW; x++) {
            const int board = (y - 280) / 5, by = (y - 280) % 5;
            const int joint = (int)(Hash(board, 0, 41) % 40);
            int st = 7 + (board % 2) - (by == 4 ? 4 : 0) + (by == 0 ? 2 : 0);
            if ((x + joint) % 47 == 0) st = 3;
            if (Hash(x, y, 42) % 11 == 0) st--;
            s.Pixel(x, y, P(1, st));
            if ((x + joint) % 47 == 2 && by == 2) s.Pixel(x, y, P(3, 9));
        }
    // the bands of the scores and the lamp
    s.Fill(0, 0, SW, 24, P(3, 1));
    s.Fill(0, 23, SW, 1, P(1, 5));
    s.Fill(0, 300, SW, 20, P(3, 1));
    s.Fill(0, 300, SW, 1, P(1, 5));
    backdrop = s.px;
}

void Mine::BuildTitleBack() {
    // the cave's rock, dark, in broad strata
    Screen &s = screen;
    for (int y = 0; y < SH; y++)
        for (int x = 0; x < SW; x++) {
            const uint32_t h = Hash(x / 4, y / 3, 51), h2 = Hash(x, y, 52);
            const float strata = std::sin(x * 0.03f + y * 0.19f) + std::sin(x * 0.09f - y * 0.11f) * 0.6f;
            int st = 1 + (h % 4 == 0 ? 1 : 0) + (strata > 1.1f ? 1 : 0);
            if (h2 % 47 == 0) st++;
            s.Pixel(x, y, P(14, st));
        }
    titleBack = s.px;
}

// The lava, flowing with its lanes' currents
void Mine::DrawLava(int y0, int y1, bool lanesFlow) {
    for (int y = y0; y < y1; y++) {
        const int row = RowOfY(y);
        const float fo = lanesFlow && IsLava(row) ? (float)(lanes[row].speed * 0.45 * clock) : (float)(clock * 0.3);
        const float wob = FSin(y * 0.31f + clock * 0.021f) * 1.3f, ph2 = -y * 0.45f + clock * 0.037f, ph3 = y * 0.9f - clock * 0.013f;
        uint8_t *line = &screen.px[(size_t)y * SW];
        for (int x = 0; x < SW; x++) {
            const float u = x - fo;
            const float v = FSin(u * 0.07f + wob) + 0.7f * FSin(u * 0.19f + ph2) + 0.35f * FSin((x + fo) * 0.05f + ph3);
            line[x] = v < -1.25f ? P(4, 3) : v < -0.55f ? P(4, 6) : v < 0.1f ? P(4, 9) : v < 0.75f ? FIRE1 : v < 1.35f ? FIRE2 : v < 1.8f ? FIRE3 : FIRE4;
        }
    }
}

// A burrow in the rock, r its arch's radius: its arch, its floor, who waits in it -- dark until the miner is home, then lit
void Mine::DrawBurrow(int cx, int floorY, bool lit, int fam, bool withHero, bool cheer, bool ballThere, int r) {
    const int top = floorY - 2 * r + 2, mid = floorY - r + 1, ring = r * r + 5 * r + 6;
    const double k = 12.0 / r;
    for (int y = top - 2; y <= floorY + 1; y++)
        for (int x = cx - r - 2; x <= cx + r + 1; x++) {
            const double dx = x - cx + 0.5, dy = y - mid;
            const double d2 = dx * dx + (y < mid ? dy * dy : 0);
            if (d2 <= r * r) {
                // inside: the dark, or the lamp's light
                const double l = std::sqrt(dx * dx + (y - (top + 4)) * (y - (top + 4))) * k;
                uint8_t c = P(1, (int)(Hash(x, y, 61) % 2));
                if (lit) c = l < 5 ? P(1, 11) : l < 9 ? P(1, 9) : l < 13 ? P(1, 7) : l < 17 ? P(1, 5) : P(1, 3);
                if (y >= floorY - 2) c = lit ? P(1, 6 + (x % 5 == 0 ? -2 : 0)) : P(1, 2);
                screen.Pixel(x, y, c);
            } else if (d2 <= ring && y <= floorY) {
                // the arch's stones
                const int stone = (int)(std::atan2(dy, dx) * r / 3) + (y >= mid ? (y - mid) / 4 : 0);
                screen.Pixel(x, y, P(14, (stone % 2 ? 7 : 5) + (lit ? 1 : 0)));
            }
        }
    // the lamp at the arch's top
    screen.Fill(cx - 1, top - 1, 2, 3, lit ? FIRE4 : P(3, 4));
    if (lit && (frames / 5 + cx) % 9 < 7) screen.Pixel(cx, top, FIRE5);
    if (fam >= 0) {
        if (!withHero) Put(fam, cx, floorY - 1, false, lit ? nullptr : shade[2]);
        else {
            const int bob = cheer && ((frames / 8) % 2) ? 1 : 0;
            Put(fam, cx - 5, floorY - 1 - bob, false, shade[0]);
            Put(cheer && (frames / 12) % 2 ? MINE_FAMILY_CHEER : MINE_FAMILY_MINER, cx + 5, floorY - 1);
        }
    }
    if (ballThere) Put(MINE_BALL_RED, cx - 9, floorY - 1);
}

void Mine::DrawRaft(int x0, int top, int len, int seed) {
    // its shadow on the lava, three planks along the lane, two lashings, the embers where it meets the lava
    screen.Fill(x0 + 1, top + 17, len - 1, 1, P(4, 2));
    for (int p = 0; p < 3; p++) {
        const int y0 = top + 4 + p * 4;
        const int s0 = (int)(Hash(seed, p, 71) % 3), s1 = (int)(Hash(seed, p, 72) % 3);
        for (int x = x0 + s0; x < x0 + len - s1; x++)
            for (int k = 0; k < 4; k++) {
                int st = k == 0 ? 10 : k == 3 ? 4 : 8;
                if (k == 1 && Hash(x / 3, seed + p, 73) % 7 == 0) st = 6;
                if (x == x0 + s0 || x == x0 + len - s1 - 1) st -= 2;
                screen.Pixel(x, y0 + k, P(1, st));
            }
    }
    for (int k = 0; k < 2; k++) {
        const int x = k ? x0 + len - 7 : x0 + 4;
        screen.Fill(x, top + 3, 3, 14, P(6, 7));
        screen.Fill(x, top + 3, 1, 14, P(6, 10));
        for (int y = top + 5; y < top + 16; y += 3) screen.Pixel(x + 2, y, P(6, 4));
    }
    for (int x = x0 + 1; x < x0 + len - 1; x++)
        if (Hash(x, (int)(clock / 6), seed) % 5 == 0) screen.Pixel(x, top + 16, FIRE1 + (int)(Hash(x, (int)clock / 4, 2) % 3));
}

void Mine::DrawSlabs(const Thing &th, int x0, int top) {
    int k;
    const int st = DiveStage(th, clock, k);
    int sink = 0;
    if (st == 2) sink = k / 2;
    if (st == 3) sink = 12;
    if (st == 4) sink = 10 - k / 2;
    const bool warn = st == 1;
    const uint8_t *tone = st >= 2 ? shade[1] : nullptr;
    for (int n = 0; n < th.n; n++) {
        const int sx = x0 + n * LANE, sy = top + 4 + sink;
        if (st == 3) {
            // under: the lava glows over it
            for (int x = sx + 3; x < sx + 15; x++)
                if ((x + clock / 3) % 3) screen.Pixel(x, top + 10, P(4, 7));
            continue;
        }
        const uint32_t h = Hash(n + (int)th.at, 0, 82);
        for (int y = 0; y < 12; y++) {
            if (sy + y > top + 16) break;
            for (int x = 0; x < 18; x++) {
                if ((x == 0 || x == 17) && (y == 0 || y == 11)) continue;
                const int c = y == 0 ? 8 : x == 0 ? 7 : (y == 11 || x == 17) ? 3 : 5 + (int)(Hash(sx + x, y, 81) % 2);
                uint8_t col = P(3, c);
                // the cracks, glowing when it is about to sink
                const bool crack = (x == 4 + (int)(h % 6) + y / 3 && y > 1 && y < 10) || (y == 5 + (int)(h % 3) && x > 9 && x < 15);
                if (crack) col = warn && (clock / 4) % 2 ? FIRE3 : warn ? FIRE1 : P(3, 2);
                if (warn && (y == 11 || x == 0 || x == 17) && (clock / 6) % 2) col = P(4, 9);
                screen.Pixel(sx + x, sy + y, tone ? tone[col] : col);
            }
        }
        if (warn && fx.Chance(8)) parts.push_back(Part{(float)(sx + fx.Range(0, 17)), (float)(top + 16), 0, 0, 0, 0, 12, FIRE4, 4});
    }
}

void Mine::DrawThings() {
    for (int row = LAVA0; row <= TOPLAVA; row++) {
        const int top = RowTop(row);
        for (const Thing &th : lanes[row].things) {
            const int x = (int)std::floor(ThingX(row, th, clock));
            if (x > SW || x + th.len < 0) continue;
            if (th.kind == K_RAFT) DrawRaft(x, top, th.len, th.look);
            else if (th.kind == K_SLABS) DrawSlabs(th, x, top);
            else {
                int k;
                const int st = DiveStage(th, clock, k);
                const int sink = st == 2 ? k : st == 3 ? 20 : st == 4 ? 20 - k : 0;
                const int bob = st == 0 && ((clock + th.phase) / 20) % 4 == 0 ? 1 : 0;
                if (st == 3) {
                    for (int xx = x + 3; xx < x + th.len - 3; xx++)
                        if ((xx + clock / 3) % 3) screen.Pixel(xx, top + 12, P(4, 7));
                } else
                    PutLeft(th.look, x, top + 17 + sink + bob, false, st >= 2 ? shade[1] : nullptr, -1, top + 18);
                if (st == 1) {
                    if ((clock / 5) % 2) screen.Fill(x + 2, top + 17, th.len - 4, 1, FIRE3);
                    if (fx.Chance(10)) parts.push_back(Part{(float)(x + fx.Range(2, th.len - 2)), (float)(top + 17), 0, 0, 0, 0, 12, FIRE4, 4});
                }
            }
        }
    }
}

void Mine::DrawWagons(int row) {
    const int top = RowTop(row);
    const bool flip = lanes[row].speed < 0;
    for (const Thing &th : lanes[row].things) {
        const int x = (int)std::floor(ThingX(row, th, clock));
        if (x > SW || x + th.len < 0) continue;
        for (int k = 0; k < th.n; k++) {
            PutLeft(th.cars[k], x + th.carX[k], top + 18, flip);
            if (k + 1 < th.n) screen.Fill(x + th.carX[k + 1] - 2, top + 13, 3, 1, P(3, 4)); // (the couplings)
        }
    }
    if (runaway.on && runaway.row == row && runaway.warn == 0)
        PutLeft(MINE_WAGON_EMPTY, (int)runaway.x, top + 18 - (int)((clock / 2) % 2), runaway.dir < 0, hot);
}

void Mine::DrawFirefly(int x, int y, int t) {
    // a glow that breathes, the bright tail, the wings beating
    const int glow = (t / 6) % 4;
    if (glow != 0) {
        screen.Circle(x, y + 1, 3, P(8, 9), false);
        screen.Circle(x, y + 1, 2, P(8, glow == 2 ? 15 : 13), true);
    }
    screen.Fill(x, y, 2, 2, glow ? FIRE5 : P(8, 12));
    screen.Pixel(x, y - 1, P(1, 3)), screen.Pixel(x + 1, y - 1, P(1, 3));
    const int w = (t / 2) % 2;
    screen.Pixel(x - 1, y - 2 + w, P(3, 14)), screen.Pixel(x + 2, y - 2 + w, P(3, 14));
    screen.Pixel(x - 2, y - 2 + w, P(3, 11)), screen.Pixel(x + 3, y - 2 + w, P(3, 11));
}

void Mine::DrawFireball(int x, int y, int t) {
    screen.Circle(x, y, 4, FIRE1, true);
    screen.Circle(x, y, 3, FIRE3, true);
    screen.Circle(x, y - 1, 1, (t / 3) % 2 ? FIRE5 : WHITE, true);
    screen.Pixel(x - 2, y + 4, FIRE2), screen.Pixel(x + 1, y + 5, FIRE1);
}

void Mine::DrawHazards() {
    // the signal lamps at the rails' ends: red and flashing on the lane a runaway wagon is coming down
    for (int row = 1; row <= 5; row++) {
        const int y = RowTop(row) + 2;
        for (int side = 0; side < 2; side++) {
            const int x = side ? SW - 3 : 1;
            const bool alarm = runaway.on && runaway.row == row && runaway.warn > 0 && (runaway.dir > 0) == (side == 0);
            screen.Fill(x, y + 2, 2, 5, P(3, 5));
            screen.Fill(x, y, 2, 2, alarm ? ((clock / 6) % 2 ? FIRE1 : P(4, 4)) : P(8, 8));
            if (alarm && (clock / 6) % 2) screen.Circle(x + 1, y + 1, 3, P(4, 10), false);
        }
    }
    // the fireballs: the lava swells, then they leap
    for (const Fireball &f : fires) {
        if (!f.on) continue;
        const int y = RowTop(f.row) + 10;
        if (f.t < FIRE_WARN) {
            const int r = 1 + f.t * 5 / FIRE_WARN;
            screen.Circle((int)f.x, y, r, (f.t / 4) % 2 ? FIRE3 : FIRE1, false);
            if (f.t > FIRE_WARN / 2) screen.Circle((int)f.x, y, 1, FIRE4, true);
        } else {
            const double p = (f.t - FIRE_WARN) / (double)(FIRE_END - FIRE_WARN);
            const int x = (int)(f.x + f.vx * (f.t - FIRE_WARN));
            const int h = (int)(std::sin(p * 3.14159265) * 34);
            for (int k = 1; k < 4; k++) screen.Pixel(x, y - h + k * 3 * (p < 0.5 ? 1 : -1), FIRE2);
            DrawFireball(x, y - h, f.t);
        }
    }
}

void Mine::DrawItems() {
    if (glove.on && (glove.t < 540 || (glove.t / 4) % 2)) {
        const int y = RowTop(glove.row) + 15 - ((glove.t / 15) % 2);
        if ((glove.t / 10) % 6 == 0) screen.Circle((int)glove.x, y - 6, 8, FIRE4, false);
        Put(MINE_GLOVE_ITEM, (int)glove.x, y);
    }
    if (ball.on && (ball.t < 800 || (ball.t / 4) % 2)) Put(MINE_BALL_RED, (int)ball.x, RowTop(ball.row) + 15, ((int)ball.x / 3) % 2);
    if (fly.on) DrawFirefly((int)fly.x, (int)fly.y, fly.t);
}

void Mine::DrawHero() {
    const Hero &h = hero;
    const int x = (int)std::lround(h.x);
    const int foot = (int)std::lround(HeroY());
    if (mode == Mode::Clear) return; // (home in his burrow)
    if (mode == Mode::Dying) {
        const int t = modeT, top = RowTop(h.row);
        switch (h.death) {
        case D_SQUASH:
            Put(MINE_SQUASH_FLAT, x, top + 18, false, nullptr, t < 8 && (t / 2) % 2 ? WHITE : -1);
            for (int k = 0; k < 3; k++) {
                const float a = t * 0.15f + k * 2.094f;
                screen.Pixel(x + (int)(std::cos(a) * 7), top + 4 + (int)(std::sin(a) * 2), FIRE5);
            }
            return;
        case D_LAMP: Put(MINE_HERO_DOWN0, x, top + 16, false, t < 40 ? nullptr : shade[std::min(3, (t - 40) / 15)]); return;
        default: {
            // the lava takes him: red-hot, sinking, then gone in its bubbles
            const int sink = std::min(24, t / 2);
            const int id = h.dir * 4;
            if (h.death == D_BURN && t < 16) Put(id, x, top + 16, false, nullptr, (t / 2) % 2 ? WHITE : FIRE4);
            else if (sink < 24) Put(id, x, top + 16 + sink, false, (t / 3) % 2 ? hot : shade[1], -1, top + 17);
            if (t > 30 && t % 10 == 0) parts.push_back(Part{(float)x + fx.Range(-4, 4), (float)(top + 14), 0, 0, 0, 0, 16, FIRE4, 4});
            return;
        }
        }
    }
    if (mode == Mode::GameOver) return;
    if (h.spawnT > 0 && (h.spawnT / 3) % 2) return;
    if (h.dug > 0) {
        // dug in: a mound with his head out
        const int top = RowTop(h.row);
        Put(MINE_HERO_DOWN0, x, top + 16, false, nullptr, -1, top + 9);
        for (int k = -7; k <= 7; k++) {
            const int hgt = 4 - std::abs(k) / 2;
            screen.Fill(x + k, top + 17 - hgt, 1, hgt, P(1, 6 + ((k + 8 + (int)clock / 8) % 2) * 2));
        }
        return;
    }
    if (h.hopping) screen.Fill(x - 4, RowTop(h.toRow) + 16, 9, 1, P(3, 2)); // (his shadow where he lands)
    const int frame = h.hopping ? 1 + std::min(2, h.hopT * 3 / HOP) : 0;
    Put(h.dir * 4 + frame, x, foot);
    if (h.ball) Put(MINE_BALL_RED, x + (h.dir == LEFT ? -4 : 4), foot - 17);
    if (h.daze > 0)
        for (int k = 0; k < 3; k++) {
            const float a = h.daze * 0.3f + k * 2.094f;
            screen.Pixel(x + (int)(std::cos(a) * 6), foot - 20 + (int)(std::sin(a) * 2), FIRE5);
        }
    // the miner's lamp on his head
    if (!h.hopping && (frames / 4) % 8 != 0) screen.Pixel(x + (h.dir == LEFT ? -3 : h.dir == RIGHT ? 3 : 0), foot - 17, FIRE5);
}

void Mine::DrawFx() {
    for (const Part &p : parts) {
        const int x = (int)p.x, y = (int)p.y;
        const float f = p.t / (float)p.life;
        switch (p.kind) {
        case 0: screen.Pixel(x, y, f < 0.5f ? p.c : FIRE1); break;
        case 1: {
            const uint8_t c = P(3, std::max(3, (p.c & 15) - (int)(f * 6)));
            screen.Pixel(x, y, c), screen.Pixel(x + 1, y, c);
            if (f < 0.6f) screen.Pixel(x, y - 1, c), screen.Pixel(x + 1, y - 1, c);
            break;
        }
        case 2: screen.Pixel(x, y, p.c); break;
        case 3:
            screen.Pixel(x, y, p.c);
            if (f < 0.4f) screen.Pixel(x + 1, y, p.c), screen.Pixel(x, y + 1, p.c);
            break;
        default: {
            // a lava bubble: it swells and bursts
            if (p.t < 9) {
                const int r = p.t / 3;
                screen.Circle(x, y, r, p.t < 6 ? FIRE3 : FIRE4, r == 0);
            } else
                screen.Pixel(x - (p.t - 8), y - 1, FIRE4), screen.Pixel(x + (p.t - 8), y - 1, FIRE4), screen.Pixel(x, y - (p.t - 8), FIRE5);
            break;
        }
        }
    }
    for (const Pop &p : pops) {
        if (p.t < 0 || (p.t > 55 && (p.t / 3) % 2)) continue;
        const int w = Font::Width(p.text);
        const int x = std::clamp((int)p.x - w / 2, 2, SW - w - 2);
        Font::Draw(screen, x, (int)p.y, p.text, p.c, 1, P(3, 1));
    }
}

void Mine::Banner(int y, const std::string &text, uint8_t c, int scale) {
    const int w = Font::Width(text, scale);
    const int x = (SW - w) / 2;
    screen.Fill(x - 6, y - 4, w + 12, 7 * scale + 8, P(3, 1));
    screen.Box(x - 6, y - 4, w + 12, 7 * scale + 8, P(1, 8));
    Font::Draw(screen, x, y, text, c, scale, P(4, 3));
}

void Mine::Darken(int y0, int y1, int lvl) {
    if (lvl <= 0) return;
    const uint8_t *t = shade[std::min(3, lvl - 1)];
    for (int y = y0; y < y1; y++)
        for (int x = 0; x < SW; x++) screen.px[(size_t)y * SW + x] = t[screen.px[(size_t)y * SW + x]];
}

void Mine::DrawHud() {
    char buf[32];
    Font::Draw(screen, 6, 3, Tx(TX_SCORE), gold);
    std::snprintf(buf, sizeof buf, "%06d", demo ? 0 : score);
    Font::Draw(screen, 6, 13, buf, white);
    const char *hi = Tx(TX_HIGH);
    Font::Draw(screen, (SW - Font::Width(hi)) / 2, 3, hi, gold);
    std::snprintf(buf, sizeof buf, "%06d", std::max(scores.Best(), demo ? 0 : score));
    Font::Centre(screen, 13, buf, white);
    const char *lv = Tx(TX_LEVEL);
    Font::Draw(screen, SW - 6 - Font::Width(lv), 3, lv, gold);
    std::snprintf(buf, sizeof buf, "%d", level);
    Font::Draw(screen, SW - 6 - Font::Width(buf), 13, buf, white);
    if (demo) {
        if ((frames / 30) % 2) Font::Centre(screen, 307, Tx(TX_PRESS_FIRE), white);
        else Font::Centre(screen, 307, Tx(TX_DEMO), gold);
        return;
    }
    // the miners to come, what he carries, the lamp's oil
    for (int i = 0; i < std::min(lives - 1, 6); i++) Put(MINE_ICON_LIFE, 10 + i * 11, 315);
    if (hero.glove) Put(MINE_GLOVE_ITEM, 82, 316);
    if (hero.ball) Put(MINE_BALL_RED, 96, 314);
    const char *lamp = Tx(TX_LAMP);
    const int bx = 232 - 80, lw = Font::Width(lamp);
    Font::Draw(screen, bx - 6 - lw, 307, lamp, gold);
    const int full = mode == Mode::Play || mode == Mode::Dying ? std::max(0, hero.lamp) : rules.lamp;
    const int w = full * 78 / std::max(1, rules.lamp);
    screen.Box(bx, 306, 80, 9, P(3, 6));
    const bool low = full < rules.lamp / 4;
    const uint8_t c = low ? ((frames / 8) % 2 ? P(4, 10) : FIRE1) : full < rules.lamp / 2 ? FIRE2 : FIRE4;
    screen.Fill(bx + 1, 307, w, 7, c);
    screen.Fill(bx + 1, 307, w, 1, low ? FIRE2 : FIRE5);
    if (w > 0) {
        // its flame
        const int fxp = bx + 1 + w, fl = (int)(frames / 3) % 3;
        screen.Pixel(fxp, 309, FIRE5), screen.Pixel(fxp, 310, FIRE4), screen.Pixel(fxp + 1, 310 - fl % 2, FIRE3);
        screen.Pixel(fxp, 308 - (fl == 2), FIRE3);
    }
}

void Mine::DrawGame() {
    screen.px = backdrop;
    DrawLava(60, 160, true);
    // the lamps on the beam, between the burrows
    for (int k = 0; k < 6; k++) {
        const int x = 20 + k * 40;
        screen.Fill(x, 28, 1, 2, P(3, 6));
        screen.Fill(x - 1, 30, 3, 4, P(3, 4));
        screen.Pixel(x, 31, (Hash(k, (int)(frames / 5), 91) % 6) ? FIRE4 : FIRE2);
        screen.Pixel(x, 32, FIRE3);
    }
    for (int i = 0; i < 5; i++) {
        const bool child = ballIn[i] && family[i] == MINE_FAMILY_CHILD;
        DrawBurrow(BX[i], 58, filled[i], child ? MINE_FAMILY_BALL : family[i], filled[i], mode == Mode::Clear, ballIn[i] && !child);
    }
    DrawThings();
    DrawItems();
    const bool dug = hero.dug > 0 && mode == Mode::Play;
    if (dug) DrawHero();
    for (int row = 5; row >= 1; row--) DrawWagons(row);
    DrawHazards();
    if (!dug) DrawHero();
    DrawFx();
    if (shake > 0) {
        const int s = (shake % 4 < 2) ? 1 : -1;
        for (int y = 24; y < 300; y++) {
            uint8_t *line = &screen.px[(size_t)y * SW];
            if (s > 0) std::memmove(line + 1, line, SW - 1);
            else std::memmove(line, line + 1, SW - 1);
        }
    }
    if (mode == Mode::Dying && hero.death == D_LAMP) Darken(24, 300, std::min(3, modeT / 20 + 1));
    DrawHud();
    char buf[48];
    switch (mode) {
    case Mode::Ready:
        std::snprintf(buf, sizeof buf, "%s %d", Tx(TX_LEVEL), level);
        Banner(162, buf, gold);
        if ((modeT / 8) % 4 != 0 && !demo) Font::Centre(screen, 186, Tx(TX_READY), white, 1, P(3, 1));
        break;
    case Mode::Dying:
        if (hero.death == D_LAMP) Banner(166, Tx(TX_LAMP_OUT), FIRE3);
        break;
    case Mode::Clear: Banner(164, Tx(TX_ALL_HOME), FIRE4, 2); break;
    case Mode::GameOver:
        Darken(24, 300, std::min(2, modeT / 30 + 1));
        Banner(150, Tx(TX_GAME_OVER), red, 2);
        break;
    default: break;
    }
}

// The title's big words: lit from above like the lava's glow, a dark edge round them
void Mine::FancyText(int y, const std::string &text, int scale) {
    const int w = Font::Width(text, scale), h = 7 * scale;
    Screen m(w + 4, h + 4);
    Font::Draw(m, 2, 2, text, 1, scale);
    const int x0 = (SW - w) / 2 - 2, y0 = y - 2;
    static const uint8_t GRAD[] = {FIRE5, FIRE5, FIRE4, FIRE4, FIRE3, FIRE3, FIRE2, FIRE2, FIRE1, FIRE1, P(4, 11), P(4, 9)};
    for (int yy = 0; yy < m.h; yy++)
        for (int xx = 0; xx < m.w; xx++) {
            if (m.px[(size_t)yy * m.w + xx]) continue;
            bool edge = false;
            for (int dy = -1; dy <= 1 && !edge; dy++)
                for (int dx = -1; dx <= 1 && !edge; dx++) {
                    const int nx = xx + dx, ny = yy + dy;
                    edge = nx >= 0 && ny >= 0 && nx < m.w && ny < m.h && m.px[(size_t)ny * m.w + nx];
                }
            if (edge) screen.Pixel(x0 + xx, y0 + yy, P(4, 2));
        }
    for (int yy = 0; yy < m.h; yy++)
        for (int xx = 0; xx < m.w; xx++)
            if (m.px[(size_t)yy * m.w + xx]) screen.Pixel(x0 + xx + 1, y0 + yy + scale, P(3, 1)); // (the shadow)
    for (int yy = 0; yy < m.h; yy++)
        for (int xx = 0; xx < m.w; xx++) {
            if (!m.px[(size_t)yy * m.w + xx]) continue;
            const int g = std::clamp((yy - 2) * 12 / std::max(1, h), 0, 11);
            uint8_t c = GRAD[g];
            if (g < 8 && (yy == 0 || !m.px[(size_t)(yy - 1) * m.w + xx])) c = WHITE; // (the strokes' tops catch the light)
            screen.Pixel(x0 + xx, y0 + yy, c);
        }
}

// ---- the title: the name, the cast, the high scores, then the demo -------------------------------------------------------------------
void Mine::TickTitle() {
    pageT++;
    clock++;
    if (page == 0 && pageT == 1) PlayJingle(sfx.titleLead, sfx.titleBass);
    if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
        NewGame(false);
        DrawGame();
        return;
    }
    static const int LEN[3] = {330, 480, 330};
    if (pageT >= LEN[page]) {
        if (page == 2) newRank = -1;
        pageT = 0;
        if (++page == 3) {
            NewGame(true);
            DrawGame();
            return;
        }
    }
    for (Part &p : parts) p.x += p.vx, p.y += p.vy, p.vy += p.g, p.t++;
    parts.erase(std::remove_if(parts.begin(), parts.end(), [](const Part &p) { return p.t >= p.life; }), parts.end());
    DrawTitle();
}

void Mine::DrawTitle() {
    screen.px = titleBack;
    char buf[48];
    const char *hi = Tx(TX_HIGH);
    Font::Draw(screen, (SW - Font::Width(hi)) / 2, 3, hi, gold);
    std::snprintf(buf, sizeof buf, "%06d", scores.Best());
    Font::Centre(screen, 13, buf, white);
    const bool blink = (pageT / 25) % 2 == 0;
    if (page == 0) {
        FancyText(34, "BURROW", 4);
        FancyText(70, "BOUND", 4);
        Font::Centre(screen, 108, Tx(TX_TAGLINE), P(6, 12), 1, P(3, 1));
        // the miner on his way home, his grandma and the child waiting in the burrow's light, the engine going by below
        screen.Fill(0, 196, SW, 6, P(14, 5));
        screen.Fill(0, 196, SW, 1, P(14, 8));
        screen.Fill(0, 201, SW, 1, P(14, 3));
        Put(MINE_BIG_MINER, 62, 196);
        DrawBurrow(178, 195, true, -1, false, false, false, 34);
        Put(MINE_BIG_GRANDMA, 172, 194);
        Put(MINE_BIG_CHILD, 198, 194 - ((pageT / 14) % 6 == 0 ? 2 : 0));
        for (int x = 2 - (int)(pageT / 2) % 12 + 12; x < SW + 12; x += 12) {
            screen.Fill(x - 12, 268, 5, 14, P(1, 4));
            screen.Fill(x - 12, 268, 5, 1, P(1, 7));
        }
        screen.Fill(0, 272, SW, 1, P(3, 11)), screen.Fill(0, 273, SW, 1, P(3, 6));
        screen.Fill(0, 279, SW, 1, P(3, 12)), screen.Fill(0, 280, SW, 1, P(3, 7));
        const int ex = (int)(pageT * 1.4) % 520 - 110;
        if (ex > -100 && ex < SW + 10) {
            PutLeft(MINE_BIGENGINE_SIDE, ex, 282);
            if (pageT % 6 == 0) Burst(ex + 63, 235, 1, 1, P(3, 12), 0.5f);
        }
        DrawLava(286, 300, false);
        if (blink) Font::Centre(screen, 208, Tx(TX_PRESS_FIRE), white, 2, P(4, 3));
        Font::Centre(screen, 307, Tx(TX_FREE_PLAY), dim);
    } else if (page == 1) {
        FancyText(26, "BURROW BOUND", 2);
        Font::Centre(screen, 46, Tx(TX_HOWTO), P(6, 12), 1, P(3, 1));
        struct Row {
            int word;
            const char *pts;
            uint8_t c;
        };
        const Row rows[8] = {{-1, "", white},         {TX_BURROW, "", white}, {TX_FIREFLY, "200", white},   {TX_BALL, "500", white},
                             {TX_GLOVE, "100", white}, {TX_TRAIN, "", red},    {TX_RAFT, "", P(6, 12)}, {TX_LAVA_BALL, "", red}};
        for (int i = 0; i < 8; i++) {
            if (pageT < 20 + i * 26) break;
            const int y = 64 + i * 28, ix = 36;
            switch (i) {
            case 0: Put(MINE_HERO_RIGHT0 + (pageT / 8) % 4, ix, y + 18); break;
            case 1: DrawBurrow(ix, y + 20, true, -1, false, false, false); break;
            case 2: DrawFirefly(ix, y + 10, pageT); break;
            case 3: Put(MINE_BALL_RED, ix, y + 14); break;
            case 4: Put(MINE_GLOVE_ITEM, ix, y + 16); break;
            case 5: Put(MINE_WAGON_ENGINE, ix, y + 20); break;
            case 6: {
                screen.Fill(2, y + 3, 62, 17, P(4, 6));
                DrawRaft(4, y, 18, 3);
                Thing slab;
                slab.n = 1;
                DrawSlabs(slab, 24, y);
                PutLeft(MINE_STONE_ROUND, 44, y + 17);
                break;
            }
            default: DrawFireball(ix, y + 10, pageT); break;
            }
            std::string name = i == 0 ? "WANNIE" : Tx(rows[i].word);
            if (i == 6) name = std::string(Tx(TX_RAFT)) + " " + Tx(TX_SLAB) + " " + Tx(TX_STONE);
            Font::Draw(screen, 66, y + 4, name, rows[i].c, 1, P(3, 1));
            if (i == 1) Font::Draw(screen, 66, y + 14, std::string("50 + ") + Tx(TX_LAMP), grey);
            else if (i == 4) Font::Draw(screen, 66, y + 14, Tx(TX_DIG), grey);
            else if (i == 5) Font::Draw(screen, 66, y + 14, Tx(TX_RUNAWAY), grey);
            if (rows[i].pts[0]) Font::Draw(screen, 232 - Font::Width(rows[i].pts), y + 4, rows[i].pts, FIRE4);
        }
        if (blink) Font::Centre(screen, 296, Tx(TX_PRESS_FIRE), white, 1, P(4, 3));
    } else {
        FancyText(36, Tx(TX_HIGH_SCORES), 2);
        const auto &t = scores.Table();
        for (size_t i = 0; i < t.size(); i++) {
            const int y = 70 + (int)i * 20;
            const bool fresh = (int)i == newRank;
            const uint8_t c = fresh ? ((pageT / 4) % 2 ? white : FIRE3) : i == 0 ? ((pageT / 6) % 2 ? FIRE4 : FIRE5) : i < 3 ? gold : grey;
            if (fresh) Font::Draw(screen, 30, y, ">", FIRE4);
            std::snprintf(buf, sizeof buf, "%2d", (int)i + 1);
            Font::Draw(screen, 44, y, buf, c, 1, P(3, 1));
            std::snprintf(buf, sizeof buf, "%06d", t[i].points);
            Font::Draw(screen, 84, y, buf, c, 1, P(3, 1));
            Font::Draw(screen, 160, y, t[i].name, c, 1, P(3, 1));
        }
        static const int FAM[5] = {MINE_FAMILY_GRANDMA, MINE_FAMILY_OLD, MINE_FAMILY_CHILD, MINE_FAMILY_DAD, MINE_FAMILY_FIREFLIES};
        for (int k = 0; k < 5; k++) Put(FAM[k], 40 + k * 40, 290 - ((pageT / 10 + k) % 4 == 0 ? 1 : 0));
        if (blink) Font::Centre(screen, 304, Tx(TX_PRESS_FIRE), white, 1, P(4, 3));
    }
    for (const Part &p : parts) {
        const float f = p.t / (float)p.life;
        const uint8_t c = P(3, std::max(4, 12 - (int)(f * 8)));
        screen.Pixel((int)p.x, (int)p.y, c), screen.Pixel((int)p.x + 1, (int)p.y, c);
    }
}

// ---- the initials ---------------------------------------------------------------------------------------------------------------------
void Mine::TickInitials() {
    modeT++;
    if (pressed & (ARC_BTN_UP | ARC_BTN_DOWN | ARC_BTN_LEFT)) synth.Play(V_UI, sfx.blip);
    if (initials.Tick(pressed)) {
        scores.Insert(score, initials.Name());
        newRank = -1;
        for (size_t i = 0; i < scores.Table().size() && newRank < 0; i++)
            if (scores.Table()[i].points == score && scores.Table()[i].name == initials.Name()) newRank = (int)i;
        synth.Play(V_UI, sfx.confirm);
        mode = Mode::Title;
        page = 2;
        pageT = 0;
        DrawTitle();
        return;
    }
    if (pressed & (ARC_BTN_RIGHT | ARC_BTN_FIRE | ARC_BTN_START)) synth.Play(V_UI, sfx.confirm);
    screen.px = titleBack;
    char buf[32];
    FancyText(46, Tx(TX_NEW_HIGH), 2);
    std::snprintf(buf, sizeof buf, "%06d", score);
    Font::Centre(screen, 80, buf, white, 2, P(3, 1));
    Font::Centre(screen, 112, Tx(TX_INITIALS), gold, 1, P(3, 1));
    const std::string &name = initials.Name();
    for (int i = 0; i < 3; i++) {
        const int x = SW / 2 - 52 + i * 36, y = 140;
        const bool at = i == initials.Cursor();
        screen.Fill(x - 2, y - 4, 32, 38, at ? P(1, 4) : P(3, 2));
        screen.Box(x - 2, y - 4, 32, 38, at && (modeT / 8) % 2 ? FIRE4 : P(1, 8));
        Font::Draw(screen, x + 4, y + 4, std::string(1, name[(size_t)i]), at ? FIRE5 : white, 4, P(3, 1));
        if (at) {
            // the arrows: up and down change the letter
            for (int k = 0; k < 3; k++) screen.Fill(x + 14 - k, y - 9 + k, 1 + 2 * k, 1, gold);
            for (int k = 0; k < 3; k++) screen.Fill(x + 14 - k, y + 39 - k, 1 + 2 * k, 1, gold);
        }
    }
    screen.Fill(0, 296, SW, 6, P(14, 5));
    screen.Fill(0, 296, SW, 1, P(14, 8));
    Put(MINE_BIG_MINER, 62, 296);
    DrawBurrow(178, 295, true, -1, false, false, false, 34);
    Put(MINE_BIG_GRANDMA, 172, 294);
    Put(MINE_BIG_CHILD, 198, 294);
}

} // namespace

std::unique_ptr<Game> MakeMine(const Env &env) {
    auto g = std::make_unique<Mine>(env);
    if (!g->Init()) return nullptr;
    return g;
}
} // namespace ArcKit

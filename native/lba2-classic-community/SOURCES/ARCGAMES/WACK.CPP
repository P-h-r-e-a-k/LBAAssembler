// WACK: "Wack-a-Wannie", the arcade's whack game. The whack machine's face as the player stands at it: the backboard at the top (the score,
// the best, the shift, its quota and its clock behind dark glass under a lit header), then the sloping deck -- a dig site on Wannies
// Island, packed earth, rocks and timber props -- with nine burrows in three rows, and a padded bumper along its front. Wannies pop up out
// of the burrows and the player bonks them back down with a padded mallet: the stick aims it straight at a burrow (no arrow the middle
// one, UP the back middle, UP+LEFT the back left, DOWN+RIGHT the front right...), FIRE swings it. A shift is forty seconds and a quota of
// bonks: meet it by the bell and the next shift comes, quicker and busier, with a bonus for the overtime; miss it and the game is over.
//
// The cast: the MINER (a red hard hat, 10), the DIGGER with his pick-axe (a green hat; quick, 20), the FOREMAN (big, a gold hat: the
// first bonk knocks his hat off, the second counts, 50), the LAMP-BEARER (leave him: bonked, he drops his lantern and the deck goes dark
// for four seconds), the GRANDMA with her plate of tart (leave her too: the mallet splats her tart and she tut-tuts, -100) and the CLOVER
// BOX (five seconds more on the clock). Bonks in a row without a miss build a combo: x2 at 5, x3 at 10, x4 at 20. Nobody is ever hurt:
// the wannies wear hard hats, the mallet is padded and they love the game. The sprites are drawn from the game's own models (WACK.SPR,
// ScriptRoundTrip's ArcadeSpritesWack.cs); the machine, the deck, the burrows, the mallet, the hats, the lantern and the splat are drawn
// here.
#include "ARCKIT.H"
#include "ARCSPR_WACK.H"

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <sstream>
#include <string>
#include <vector>

namespace ArcKit {
namespace {

// ---- the machine's face ----------------------------------------------------------------------------------------------------------------
constexpr int SW = 240, SH = 320;
constexpr int DECK_TOP = 78, DECK_BOTTOM = 298;          // the deck, between the backboard and the bumper
constexpr int ROWY[3] = {136, 200, 268};                 // the burrows' middles, the back row to the front
constexpr int COLX[3][3] = {{70, 120, 170}, {58, 120, 182}, {46, 120, 194}};
constexpr int HRX[3] = {15, 18, 22}, HRY[3] = {5, 6, 8};   // a burrow's mouth
constexpr int MRX[3] = {21, 25, 30}, MRY[3] = {8, 10, 12}; // the ring of dug earth round it
constexpr float RSCALE[3] = {0.70f, 0.84f, 1.0f};          // (the rows' sprites: WACK.SPR's three sizes)
constexpr int DEPTH[3] = {21, 25, 30};                     // a wannie's feet below his burrow's middle when he is right up
constexpr int SHIFT_LEN = 40 * 60, SHIFT_MAX = 60 * 60, LIGHTS_LEN = 4 * 60, CLOVER_TIME = 5 * 60;
constexpr int OVERTIME_PTS = 50; // (each bonk past the quota, paid at the bell)
constexpr int SWING_HIT = 3, SWING_AGAIN = 6, SWING_END = 10; // the swing's frames: it lands on the third, another may start on the sixth

inline uint8_t P(int ramp, int step) { return (uint8_t)(ramp * 16 + std::clamp(step, 0, 15)); }
// the palette's fire (its last ramp) and white
constexpr uint8_t FIRE1 = 241, FIRE2 = 242, FIRE3 = 243, FIRE4 = 244, FIRE5 = 245, WHITE = 246;

inline uint32_t Hash(int x, int y, uint32_t s) {
    uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + s * 2246822519u;
    h = (h ^ (h >> 13)) * 1274126177u;
    return h ^ (h >> 16);
}
inline float HalfWidth(int y) { return 72.0f + (y - DECK_TOP) * 48.0f / (DECK_BOTTOM - DECK_TOP); } // (the deck narrows to the back)
// smooth value noise, 0-1
inline float VNoise(float x, float y, uint32_t s) {
    const int xi = (int)std::floor(x), yi = (int)std::floor(y);
    float fx = x - xi, fy = y - yi;
    fx = fx * fx * (3 - 2 * fx), fy = fy * fy * (3 - 2 * fy);
    auto V = [&](int a, int b) { return (Hash(a, b, s) & 1023) / 1023.0f; };
    const float a = V(xi, yi) + (V(xi + 1, yi) - V(xi, yi)) * fx, b = V(xi, yi + 1) + (V(xi + 1, yi + 1) - V(xi, yi + 1)) * fx;
    return a + (b - a) * fy;
}

// ---- the cast ------------------------------------------------------------------------------------------------------------------------
enum Kind { K_MINER, K_DIGGER, K_FOREMAN, K_LAMP, K_GRANDMA, K_CLOVER, K_COUNT };
enum State { S_EMPTY, S_RISE, S_UP, S_SINK, S_HATLESS, S_BONKED, S_DROP, S_SPLAT, S_GONE };
// each kind's first sprite in the back, middle and front rows; its poses follow it
const int SPR[K_COUNT][3] = {
    {WACK_MINERB_UP, WACK_MINERM_UP, WACK_MINERF_UP},       {WACK_DIGGERB_UP, WACK_DIGGERM_UP, WACK_DIGGERF_UP},
    {WACK_FOREMANB_UP, WACK_FOREMANM_UP, WACK_FOREMANF_UP}, {WACK_LAMPB_UP, WACK_LAMPM_UP, WACK_LAMPF_UP},
    {WACK_GRANDMAB_UP, WACK_GRANDMAM_UP, WACK_GRANDMAF_UP}, {WACK_CLOVERB_BOX, WACK_CLOVERM_BOX, WACK_CLOVERF_BOX},
};
enum Pose { PO_UP = 0, PO_DUCK = 1, PO_WIDE = 1, PO_DROP = 1, PO_HIPS = 1, PO_WAGA = 2, PO_WAGB = 3 };
// where each kind's head is looked for (shares of its sprite's width): clear of the pick, the raised hand, the tart
const float HEADWIN[K_COUNT][2] = {{0.25f, 0.85f}, {0.42f, 0.80f}, {0.30f, 0.80f}, {0.45f, 0.85f}, {0.40f, 0.72f}, {0.0f, 1.0f}};
const int HATRAMP[K_COUNT] = {4, 8, 6, -1, -1, -1}; // the hard hats: red, green, gold
const int POINTS[K_COUNT] = {10, 20, 50, 0, -100, 0};

// ---- the words on the screen, in the game's six languages (without accents: the bezel's letters have none) ------------------------
enum Words {
    TX_PRESS_FIRE, TX_GAME_OVER, TX_HIGH_SCORES, TX_SCORE, TX_BEST, TX_SHIFT, TX_QUOTA, TX_TIME, TX_NEW_HIGH, TX_INITIALS, TX_QUOTA_MET,
    TX_OVERTIME, TX_QUOTA_MISSED, TX_LIGHTS_OUT, TX_TUT_TUT, TX_DEMO, TX_FREE_PLAY, TX_COMBO, TX_AGAIN, TX_MINER, TX_DIGGER, TX_FOREMAN,
    TX_LAMP, TX_GRANDMA, TX_CLOVER, TX_W_MINER, TX_W_DIGGER, TX_W_FOREMAN, TX_W_LAMP, TX_W_GRANDMA, TX_W_CLOVER, TX_HOWTO, TX_AIM,
    TX_NO_ARROW, TX_FIRE_WACK, TX_BEAT_BELL, TX_IN_A_ROW, TX_MISS_LOST, TX_TAGLINE, TX_COMBO_LOST, TX_COUNT
};
const char *const TEXT[6][TX_COUNT] = {
    {"PRESS FIRE", "GAME OVER", "HIGH SCORES", "SCORE", "BEST", "SHIFT", "QUOTA", "TIME", "NEW HIGH SCORE!", "ENTER YOUR INITIALS",
     "QUOTA MET!", "OVERTIME BONUS", "QUOTA MISSED", "LIGHTS OUT!", "TUT TUT!", "DEMO", "FREE PLAY", "COMBO", "AGAIN!", "MINER",
     "DIGGER", "FOREMAN", "LAMP-BEARER", "GRANDMA", "CLOVER BOX", "10", "QUICK! 20", "TWO BONKS: 50", "LEAVE HIM: LIGHTS OUT",
     "DON'T SPLAT HER TART", "+5 SECONDS", "HOW TO PLAY", "AIM WITH THE STICK", "NO ARROW: THE MIDDLE", "FIRE: WACK!",
     "MEET THE QUOTA BY THE BELL", "IN A ROW", "A MISS: COMBO LOST", "BONK THE WANNIES BACK DOWN", "COMBO LOST"},
    {"APPUIE SUR FEU", "PARTIE TERMINEE", "MEILLEURS SCORES", "SCORE", "RECORD", "POSTE", "QUOTA", "TEMPS", "NOUVEAU RECORD!",
     "ENTRE TES INITIALES", "QUOTA ATTEINT!", "PRIME D'HEURES SUP", "QUOTA MANQUE", "PLUS DE LUMIERE!", "TSS TSS!", "DEMO", "JEU LIBRE",
     "COMBO", "ENCORE!", "MINEUR", "PIOCHEUR", "CONTREMAITRE", "PORTE-LAMPE", "MAMIE", "BOITE TREFLE", "10", "VITE! 20",
     "DEUX COUPS: 50", "LAISSE-LE: PLUS DE LUMIERE", "N'ECRASE PAS SA TARTE", "+5 SECONDES", "COMMENT JOUER", "VISE AVEC LE MANCHE",
     "SANS FLECHE: LE MILIEU", "FEU: VLAN!", "FAIS LE QUOTA AVANT LA CLOCHE", "D'AFFILEE", "RATE: COMBO PERDU",
     "RENVOIE LES WANNIES DANS LEUR TROU", "COMBO PERDU"},
    {"FEUER DRUECKEN", "SPIEL VORBEI", "BESTENLISTE", "PUNKTE", "REKORD", "SCHICHT", "SOLL", "ZEIT", "NEUER REKORD!",
     "GIB DEINE INITIALEN EIN", "SOLL ERFUELLT!", "UEBERSTUNDEN-BONUS", "SOLL VERFEHLT", "LICHT AUS!", "TZ TZ TZ!", "DEMO",
     "FREIES SPIEL", "COMBO", "NOCHMAL!", "BERGMANN", "HAUER", "VORARBEITER", "LAMPENTRAEGER", "OMA", "KLEEKISTE", "10", "FLINK! 20",
     "ZWEI TREFFER: 50", "LASS IHN: SONST LICHT AUS", "NICHT AUF OMAS KUCHEN", "+5 SEKUNDEN", "SO WIRD GESPIELT",
     "MIT DEM HEBEL ZIELEN", "OHNE PFEIL: DIE MITTE", "FEUER: HAU DRAUF!", "ERFUELL DAS SOLL VOR DER GLOCKE", "IN FOLGE",
     "DANEBEN: COMBO WEG", "HAU DIE WANNIES ZURUECK INS LOCH", "COMBO WEG"},
    {"PULSA FUEGO", "FIN DEL JUEGO", "MEJORES MARCAS", "PUNTOS", "RECORD", "TURNO", "CUOTA", "TIEMPO", "NUEVO RECORD!",
     "ESCRIBE TUS INICIALES", "CUOTA CUMPLIDA!", "PLUS HORAS EXTRA", "CUOTA NO CUMPLIDA", "SIN LUZ!", "TSK TSK!", "DEMO",
     "JUEGO LIBRE", "COMBO", "OTRA VEZ!", "MINERO", "EXCAVADOR", "CAPATAZ", "FAROLERO", "ABUELA", "CAJA TREBOL", "10", "RAPIDO! 20",
     "DOS GOLPES: 50", "DEJALO: SE VA LA LUZ", "NO APLASTES SU TARTA", "+5 SEGUNDOS", "COMO SE JUEGA", "APUNTA CON LA PALANCA",
     "SIN FLECHA: EL CENTRO", "FUEGO: ZAS!", "CUMPLE LA CUOTA ANTES DE LA CAMPANA", "SEGUIDOS", "FALLO: COMBO PERDIDO",
     "DEVUELVE A LOS WANNIES A SU AGUJERO", "COMBO PERDIDO"},
    {"PREMI FUOCO", "FINE PARTITA", "CLASSIFICA", "PUNTI", "RECORD", "TURNO", "QUOTA", "TEMPO", "NUOVO RECORD!", "INSERISCI LE INIZIALI",
     "QUOTA RAGGIUNTA!", "BONUS STRAORDINARI", "QUOTA MANCATA", "LUCI SPENTE!", "TSK TSK!", "DEMO", "GIOCO LIBERO", "COMBO", "ANCORA!",
     "MINATORE", "SCAVATORE", "CAPOSQUADRA", "PORTALANTERNA", "NONNA", "SCATOLA TRIFOGLIO", "10", "VELOCE! 20", "DUE COLPI: 50",
     "LASCIALO: LUCI SPENTE", "NON SPIACCICARE LA TORTA", "+5 SECONDI", "COME SI GIOCA", "MIRA CON LA LEVA", "SENZA FRECCIA: IL CENTRO",
     "FUOCO: COLPISCI!", "FAI LA QUOTA PRIMA DELLA CAMPANA", "DI FILA", "MANCATO: COMBO PERSO", "RIMANDA I WANNIE NELLA TANA", "COMBO PERSO"},
    {"CARREGA EM FOGO", "FIM DE JOGO", "MELHORES PONTOS", "PONTOS", "RECORDE", "TURNO", "QUOTA", "TEMPO", "NOVO RECORDE!",
     "ESCREVE AS INICIAIS", "QUOTA CUMPRIDA!", "BONUS HORAS EXTRA", "QUOTA FALHADA", "LUZES APAGADAS!", "TSK TSK!", "DEMO",
     "JOGO LIVRE", "COMBO", "OUTRA VEZ!", "MINEIRO", "ESCAVADOR", "CAPATAZ", "PORTA-LANTERNA", "AVO", "CAIXA TREVO", "10", "RAPIDO! 20",
     "DUAS PANCADAS: 50", "DEIXA-O: APAGA A LUZ", "NAO ESMAGUES A TARTE", "+5 SEGUNDOS", "COMO SE JOGA", "APONTA COM A ALAVANCA",
     "SEM SETA: O MEIO", "FOGO: BATE!", "CUMPRE A QUOTA ANTES DA CAMPAINHA", "SEGUIDOS", "FALHA: COMBO PERDIDO",
     "MANDA OS WANNIES DE VOLTA A TOCA", "COMBO PERDIDO"},
};

// ---- the sounds: all the machine's own -------------------------------------------------------------------------------------------
Tone Tn(Wave w, float hz0, float hz1, float v0, float v1, float ms, float duty = 0.5f) {
    Tone t;
    t.wave = w, t.hz0 = hz0, t.hz1 = hz1, t.vol0 = v0, t.vol1 = v1, t.ms = ms, t.duty = duty;
    return t;
}
Tone Rest(float ms) { return Tn(Wave::Square, 0, 0, 0, 0, ms); }
// a tune whose bars are marked with '|'
Sound Notes(Wave w, const char *notes, float stepMs, float vol, float duty = 0.5f) {
    std::string s(notes);
    for (char &c : s)
        if (c == '|') c = ' ';
    return Tune(w, s.c_str(), stepMs, vol, duty);
}
// a bass line on the triangle, the "pah" of an oom-pah (a brush of noise) on each '-'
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
            out.push_back(Tn(Wave::Noise, 8000, 6000, vol * 0.22f, 0, 20));
            out.push_back(Rest(ms - 20));
            continue;
        }
        const float hz = NoteHz(tok.c_str());
        out.push_back(Tn(Wave::Triangle, hz, hz, vol, vol * 0.4f, ms * 0.8f));
        out.push_back(Rest(ms * 0.2f));
    }
    return out;
}

// the shift's song: a bouncy oom-pah in G, sixteen bars
const char *const MUSIC_LEAD = "G4 - B4 D5 G5:2 D5 B4 | C5 - E5 G5 E5:2 C5 A4 | D5 - F#5 A5 D6:2 C6 A5 | B5 G5 A5 F#5 G5:2 - - | "
                               "G4 - B4 D5 G5:2 D5 B4 | C5 - E5 G5 E5:2 C5 E5 | D5 C5 B4 A4 D5 E5 F#5 A5 | G5:4 D5:2 - - | "
                               "E5 E5 G5 E5 D5:2 B4 D5 | C5 C5 E5 C5 B4:2 G4 B4 | A4 B4 C5 D5 E5 F#5 G5 A5 | B5:2 A5 G5 F#5:2 D5 - | "
                               "E5 E5 G5 E5 D5:2 B4 D5 | C5 C5 E5 C5 B4:2 G4 B4 | A4 D5 C5 A4 F#4 A4 C5 F#5 | G5:4 G4:2 - -";
const char *const MUSIC_BASS = "G2 - D3 - G2 - D3 - | C3 - G3 - C3 - G3 - | D3 - A3 - D3 - A3 - | G2 - D3 - G2 - B2 - | "
                               "G2 - D3 - G2 - D3 - | C3 - G3 - C3 - G3 - | D3 - A3 - D3 - F#3 - | G2 - D3 - G2 - D3 - | "
                               "E3 - B3 - E3 - B3 - | C3 - G3 - C3 - G3 - | D3 - A3 - D3 - A3 - | G2 - D3 - G2 - B2 - | "
                               "E3 - B3 - E3 - B3 - | C3 - G3 - C3 - G3 - | D3 - A3 - D3 - F#3 - | G2 - D3 - G2 - - -";

struct Sfx {
    Sound whoosh, thump, miss, boing, clank, clankRing, splat, tut, lightsOut, lightsOn, tinkle, clover, whistle, whistleAir, bell, tick,
        blip, confirm, tally, comboLost;
    Sound pop[3], ding[13], comboUp[3];
    Sound quotaLead, quotaHarm, overLead, overBass, titleLead, titleBass, musicLead, musicBass, hurryLead, hurryBass;

    Sfx() {
        const Wave Sq = Wave::Square, Tri = Wave::Triangle, Saw = Wave::Saw, No = Wave::Noise;
        whoosh = {Tn(No, 1200, 4200, .04f, .2f, 60), Tn(No, 4200, 2200, .2f, 0, 70)};
        thump = {Tn(No, 900, 300, .45f, 0, 22), Tn(Tri, 200, 66, .7f, 0, 115)}; // the padded mallet on a hard hat
        miss = {Tn(No, 420, 160, .42f, 0, 80), Tn(Tri, 105, 48, .55f, 0, 110)};  // into the empty burrow's earth
        boing = {Tn(Tri, 260, 620, .3f, .1f, 90), Tn(Tri, 620, 520, .1f, 0, 80)};
        clank = {Tn(No, 3200, 1500, .3f, 0, 35), Tn(Sq, 920, 820, .28f, .08f, 90, .3f)};
        clankRing = {Rest(25), Tn(Sq, 1270, 1200, .18f, 0, 240, .3f)};
        splat = {Tn(No, 2600, 380, .55f, .12f, 170), Tn(No, 380, 120, .22f, 0, 130)};
        tut = {Rest(260), Tn(Sq, 780, 760, .24f, 0, 70, .5f), Rest(100), Tn(Sq, 780, 760, .24f, 0, 70, .5f), Rest(380),
               Tn(Sq, 780, 760, .2f, 0, 70, .5f), Rest(100), Tn(Sq, 780, 760, .2f, 0, 70, .5f)};
        lightsOut = {Tn(Sq, 1900, 260, .24f, .14f, 820, .5f), Tn(No, 220, 90, .16f, 0, 220)};
        lightsOn = {Tn(Sq, 120, 120, .14f, .14f, 40, .5f), Rest(60), Tn(Sq, 120, 120, .14f, .14f, 30, .5f), Rest(40),
                    Tn(Sq, 120, 125, .16f, 0, 220, .5f)};
        tinkle = {Tn(Tri, 3100, 3100, .16f, 0, 40), Rest(30), Tn(Tri, 3700, 3700, .13f, 0, 40), Rest(40), Tn(Tri, 2900, 2900, .1f, 0, 60)};
        clover = Notes(Tri, "C6 E6 G6 C7 E7:3", 48, .38f);
        // the mine's steam whistle: two voices a little apart, so it beats
        whistle = {Tn(Sq, 520, 630, 0, .24f, 80, .45f), Tn(Sq, 630, 640, .24f, .22f, 720, .45f), Tn(Sq, 640, 520, .22f, 0, 320, .45f)};
        whistleAir = {Tn(Saw, 790, 802, 0, .12f, 80), Tn(Saw, 802, 808, .12f, .1f, 720), Tn(Saw, 808, 660, .1f, 0, 320)};
        for (int k = 0; k < 18; k++) bell.push_back(Tn(Sq, 1600, 1600, .26f, .12f, 30, .35f)), bell.push_back(Rest(14));
        bell.push_back(Tn(Sq, 1600, 1600, .22f, 0, 380, .35f));
        tick = {Tn(Sq, 1250, 1250, .2f, 0, 18, .3f)};
        blip = {Tn(Sq, 880, 880, .25f, 0, 30, .25f)};
        confirm = {Tn(Sq, 1320, 1320, .3f, 0, 50, .25f), Tn(Sq, 1760, 1760, .3f, 0, 90, .25f)};
        tally = {Tn(Sq, 1568, 1568, .2f, 0, 30, .25f), Tn(Tri, 3136, 3136, .1f, 0, 60)};
        comboLost = {Tn(Sq, 660, 660, .16f, 0, 60, .25f), Tn(Sq, 440, 440, .16f, 0, 110, .25f)};
        // the pop-up squeaks: the back row's small wannies highest
        const float lo[3] = {700, 560, 440}, hi[3] = {1500, 1200, 950};
        for (int r = 0; r < 3; r++) pop[r] = {Tn(Sq, lo[r], hi[r], .1f, .15f, 45, .25f), Tn(Tri, hi[r], hi[r] * 0.85f, .16f, 0, 45)};
        // the hard hat's ding, a semitone higher for every bonk of a combo
        for (int k = 0; k < 13; k++) {
            const float hz = 1318.5f * std::pow(2.0f, k / 12.0f);
            ding[k] = {Rest(12), Tn(Sq, hz, hz, .15f, 0, 40, .25f), Tn(Tri, hz * 2, hz * 2, .1f, 0, 120)};
        }
        comboUp[0] = Notes(Sq, "D6 G6:2", 55, .22f, .25f);
        comboUp[1] = Notes(Sq, "D6 G6 B6:2", 55, .22f, .25f);
        comboUp[2] = Notes(Sq, "D6 G6 B6 D7:3", 55, .22f, .25f);
        quotaLead = Notes(Sq, "G5 B5 D6 G6:2 D6 G6:4", 66, .26f, .25f);
        quotaHarm = Notes(Tri, "B4 D5 G5 B5:2 G5 B5:4", 66, .32f);
        overLead = Notes(Tri, "D5:2 B4:2 G4:2 - F#4:3 E4:3 D4:2 G3:6", 120, .5f);
        overBass = Bass("G2:4 C3:4 D3:5 G2:8", 120, .45f);
        titleLead = Notes(Sq, "D5 G5 B5 G5 A5 F#5 D5 - E5 G5 C6 B5 A5:2 G5:4", 85, .36f, .25f);
        titleBass = Bass("G2:4 G2:4 C3:4 D3:2 G2:4", 85, .5f);
        musicLead = Notes(Sq, MUSIC_LEAD, 125, .24f, .25f);
        musicBass = Bass(MUSIC_BASS, 125, .4f);
        hurryLead = Notes(Sq, MUSIC_LEAD, 94, .24f, .25f);
        hurryBass = Bass(MUSIC_BASS, 94, .4f);
    }
};
enum Voice { V_LEAD, V_BASS, V_HIT, V_DING, V_POP, V_EVENT, V_SWING, V_UI };

// ---- what a shift asks ------------------------------------------------------------------------------------------------------------------
struct Rules {
    int maxUp = 1, stay = 80, rise = 7, gapMin = 34, gapRand = 30, quota = 15;
    int weight[K_COUNT] = {};
};
Rules RulesFor(int shift) {
    Rules r;
    const int n = shift - 1;
    r.maxUp = shift == 1 ? 1 : shift <= 3 ? 2 : 3;
    r.stay = std::max(33, (int)std::lround(80 * std::pow(0.9, n))); // (a wannie up: 1.3 seconds, down to 0.55)
    r.rise = shift <= 2 ? 7 : shift <= 5 ? 6 : 5;
    r.gapMin = std::max(6, 34 - 4 * n);
    r.gapRand = std::max(8, 30 - 3 * n);
    r.quota = std::min(48, 15 + 4 * n);
    static const int W[4][K_COUNT] = {{100, 0, 0, 0, 0, 3}, {62, 24, 0, 11, 0, 3}, {46, 22, 11, 10, 8, 3}, {40, 24, 11, 12, 10, 3}};
    const int *w = W[shift <= 1 ? 0 : shift == 2 ? 1 : shift <= 4 ? 2 : 3];
    for (int k = 0; k < K_COUNT; k++) r.weight[k] = w[k];
    return r;
}

struct Mole {
    int kind = -1, st = S_EMPTY, t = 0, stay = 0, wait = 0;
    float h = 0, rise = 0.15f, sink = 0.15f;
    bool flip = false, hat = true;
};

// a burrow on the deck: its mouth, its ring of earth, and the ring's front half (drawn again over whoever is in it)
struct Hole {
    int cx = 0, cy = 0, rx = 0, ry = 0, mrx = 0, mry = 0, row = 0;
    std::vector<std::pair<int, uint8_t>> lip;
    // the lowest screen row of a wannie standing in it, in a column: its mouth's front edge
    int Clip(int x) const {
        const float d = (x + 0.5f - cx) / rx;
        return std::fabs(d) < 1 ? cy + (int)(ry * std::sqrt(1 - d * d)) : cy - 1;
    }
};

// what the game reads off a sprite: its drawn box, its feet's middle, its head, the lamp-bearer's raised hand, the grandma's tart
struct Look {
    int l = 0, t = 0, r = -1, b = -1, body = 0;
    int headX = 0, headY = 0, headW = 4;
    int handX = -1, handY = -1;
    int tartX = -1, tartY = -1, tartR = 0;
};

struct Part {
    float x, y, vx, vy, g;
    int t, life;
    uint8_t c, kind; // 0 dust, 1 a spark, 2 a crumb, 3 a clover leaf, 4 glass
};
struct Pop {
    float x, y;
    std::string text;
    int t;
    uint8_t c;
    int scale;
};

enum class Mode { Title, Ready, Play, Bell, Tally, GameOver, Initials };

class Wack : public Game {
  public:
    explicit Wack(const Env &e) : Game(SW, SH), env(e) {}
    bool Init();
    void Tick() override;
    const uint8_t *Palette() const override { return sheet.Palette(); }
    const char *Title() const override { return "WACK-A-WANNIE"; }
    const char *Byline() const override { return "BONK THE WANNIES BACK DOWN"; }

  private:
    // ---- what it is made of
    Env env;
    Sheet sheet;
    Scores scores;
    Initials initials;
    Sfx sfx;
    int lang = 0;
    uint8_t shade[4][256] = {}; // the palette darkened to 78, 58, 40 and 22 per cent
    uint8_t warm[256] = {};     // the palette in a lantern's glow
    std::vector<Look> look;
    std::vector<uint8_t> backdrop, titleBack;
    Hole holes[9];
    int vis[3] = {}; // how far a miner stands above his burrow's middle, right up
    uint8_t white = 0, gold = 0, grey = 0, dim = 0, red = 0;

    // ---- the game's state
    Mode mode = Mode::Title;
    int page = 0, pageT = 0, modeT = 0, newRank = -1;
    long frames = 0;
    bool demo = false;
    int demoT = 0;
    Rng rng{0x3ACC}, fx{0xF1AE}, demoRng{0xDE70};
    Rules rules;
    int shift = 1, score = 0, bonks = 0, combo = 0, shiftT = 0, spawnT = 0, lightsT = 0, metT = -1, cloverWait = 0, lastSpawn = -1;
    int tallyN = 0, tallyExtra = 0, lostT = 0;
    bool lostMiss = false; // (the combo lost to an empty swing, or to the lamp-bearer or the grandma)
    bool quotaMet = false, musicOn = false, hurry = false;
    Mole moles[9];
    struct Mallet {
        float x = 120, y = 150, s = 0.84f;
        int aim = 4, sw = 0, target = 4;
        float impactY = 0;
        bool hit = false;
    } mallet;
    struct Ai {
        int target = -1, delay = 0, aim = 4;
        bool lampDone = false, tartDone = false;
    } ai;
    struct Spark {
        int x = 0, y = 0, t = 99;
        float s = 1;
    } spark;
    struct FlyHat {
        bool on = false;
        float x = 0, y = 0, vx = 0, vy = 0, ang = 0, va = 0;
        int a = 4, hh = 3, dir = 1;
    } hatFly;
    struct Lantern {
        bool on = false, landed = false;
        float x = 0, y = 0, vy = 0, ground = 0, s = 1;
    } lantern;
    std::vector<Part> parts;
    std::vector<Pop> pops;

    // ---- helpers
    const char *Tx(int id) const { return TEXT[lang][id] ? TEXT[lang][id] : TEXT[0][id]; }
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
    static int Mult(int c) { return c >= 20 ? 4 : c >= 10 ? 3 : c >= 5 ? 2 : 1; }
    static int AimOf(unsigned b) {
        const int r = (b & ARC_BTN_UP) ? 0 : (b & ARC_BTN_DOWN) ? 2 : 1, c = (b & ARC_BTN_LEFT) ? 0 : (b & ARC_BTN_RIGHT) ? 2 : 1;
        return r * 3 + c;
    }
    static unsigned StickOf(int b) {
        const int r = b / 3, c = b % 3;
        return (r == 0 ? ARC_BTN_UP : r == 2 ? ARC_BTN_DOWN : 0u) | (c == 0 ? ARC_BTN_LEFT : c == 2 ? ARC_BTN_RIGHT : 0u);
    }
    static bool Hittable(const Mole &m) { return (m.st == S_RISE || m.st == S_UP || m.st == S_SINK || m.st == S_HATLESS) && m.h >= 0.12f; }

    void Measure(int id, int kind, int pose);
    void MakeHole(Hole &h, int cx, int cy, int row);
    void DrawMound(Hole &h, bool keepLip);
    void RedrawLip(const Hole &h);

    // ---- the game
    void NewGame(bool demoRun);
    void StartShift();
    void EndDemo();
    void StepPlay(unsigned stick, bool fire);
    void StepMallet(unsigned stick, bool fire);
    void StepMoles();
    void Spawn();
    int PickKind();
    void Impact();
    void Bonk(int b);
    void AddScore(int pts) { score = std::max(0, score + pts); }
    void Burst(float x, float y, int n, uint8_t kind, uint8_t c, float speed, float up = 0);
    void PopText(float x, float y, const std::string &t, uint8_t c, int scale = 1) {
        pops.erase(std::remove_if(pops.begin(), pops.end(), [&](const Pop &p) { return std::fabs(p.x - x) < 36 && std::fabs(p.y - y) < 14; }), pops.end());
        pops.push_back(Pop{x, y, t, 0, c, scale});
    }
    unsigned DemoThink(bool &fire);
    // where a wannie is: its sprite, its feet, its squash; and its head's top middle on the screen
    int MolePose(int b, int &foot, float &sy, float &e) const;
    bool HeadOf(int b, int &x, int &y, int &w) const;
    float TargetY(int b) const { const int r = b / 3; return ROWY[r] - vis[r] - 18 * RSCALE[r]; }

    // ---- the pictures
    void BuildBackdrop();
    void BuildTitleBack();
    void DrawBody(int id, int x, int foot, bool flip, float sy, const Hole *hole, const uint8_t *remap = nullptr);
    void Plot(int x, int y, uint8_t c, const Hole *hole);
    void DrawHat(float cx, float by, int a, int hh, int ramp, float ang, int dir, const Hole *hole);
    // a hard hat on a head: its top's middle at (x, y), w wide
    void HatOn(int x, int y, int w, int ramp, int dir, const Hole *hole) {
        DrawHat(x + 0.5f, y + std::max(2.0f, w * 0.3f), w / 2 + 1, std::max(3, (int)(w * 0.45f)), ramp, 0, dir, hole);
    }
    void DrawLantern(int x, int y, float s, bool glow, const Hole *hole);
    void DrawSplat(int x, int y, int r, int t, const Hole *hole);
    void DrawClover(int x, int y, float s, int t, const Hole *hole);
    void DrawStars(int x, int y, int w, int t);
    void DrawMole(int b);
    void DrawCastMole(Hole &h, int kind, int pose, float e, bool flip, int t);
    void DrawMallet(float x, float y, float s, int sw, float impactY, bool hit, const uint8_t *remap);
    void DrawSpark();
    void DrawFx();
    void DrawHud();
    void DrawGame();
    void DrawDark();
    void Banner(int y, const std::string &text, uint8_t c, int scale = 1);
    void FancyText(int y, const std::string &text, int scale);
    void Bubble(int x, int y, const std::string &text);
    void Darken(int y0, int y1, int level);
    void TickTitle();
    void DrawTitle();
    void TickInitials();
};

// ---- the sprites --------------------------------------------------------------------------------------------------------------------------
void Wack::Measure(int id, int kind, int pose) {
    const Sprite &s = sheet[id];
    Look L;
    L.l = s.w, L.t = s.h;
    for (int y = 0; y < s.h; y++)
        for (int x = 0; x < s.w; x++)
            if (s.px[(size_t)y * s.w + x]) L.l = std::min(L.l, x), L.r = std::max(L.r, x), L.t = std::min(L.t, y), L.b = std::max(L.b, y);
    if (L.r < 0) {
        look[(size_t)id] = Look{};
        return;
    }
    const int H = L.b - L.t + 1;
    auto At = [&](int x, int y) { return s.px[(size_t)y * s.w + x]; };
    // the feet's middle: the bottom third's pixels
    long sum = 0, n = 0;
    for (int y = L.b - H / 3; y <= L.b; y++)
        for (int x = L.l; x <= L.r; x++)
            if (At(x, y)) sum += x, n++;
    L.body = n ? (int)(sum / n) : s.w / 2;
    L.headX = L.body, L.headY = L.t;
    if (kind >= 0 && kind != K_CLOVER) {
        const int x0 = std::max(0, (int)(s.w * HEADWIN[kind][0])), x1 = std::min(s.w - 1, (int)(s.w * HEADWIN[kind][1]));
        int top = -1;
        for (int y = L.t; y <= L.b && top < 0; y++)
            for (int x = x0; x <= x1; x++)
                if (At(x, y)) {
                    top = y;
                    break;
                }
        if (top < 0) top = L.t;
        // its width: the widest of the rows a little below the hair, each row's run of pixels round the top's column
        int topX = x0;
        for (int x = x0; x <= x1; x++)
            if (At(x, top)) {
                topX = x;
                break;
            }
        int mn = topX, mx = topX;
        for (int y = top + 2; y <= std::min(L.b, top + 2 + H / 9); y++) {
            int a = topX, b = topX;
            if (!At(topX, y)) continue;
            while (a - 1 >= x0 && At(a - 1, y)) a--;
            while (b + 1 <= x1 && At(b + 1, y)) b++;
            if (b - a > mx - mn) mn = a, mx = b;
        }
        // (a head no wider than a little under half the body: past that it is the shoulders)
        L.headX = (mn + mx) / 2, L.headY = top, L.headW = std::clamp(mx - mn + 1, 3, std::max(5, (L.r - L.l + 1) * 9 / 20));
        if (kind == K_LAMP && pose == PO_UP) {
            // the raised hand: the highest pixels left of the head
            for (int y = L.t; y <= L.b && L.handY < 0; y++) {
                int hs = 0, hn = 0;
                for (int x = 0; x < x0; x++)
                    if (At(x, y)) hs += x, hn++;
                if (hn) L.handX = hs / hn, L.handY = y;
            }
        }
        if (kind == K_GRANDMA && pose == PO_UP) {
            // the tart: its red, above her shoulders and left of her head
            int tl = s.w, tr = -1, tt = s.h, tb = -1;
            for (int y = L.t; y <= L.t + H * 45 / 100; y++)
                for (int x = 0; x < (int)(s.w * 0.6f); x++)
                    if ((At(x, y) >> 4) == 4) tl = std::min(tl, x), tr = std::max(tr, x), tt = std::min(tt, y), tb = std::max(tb, y);
            if (tr >= 0) L.tartX = (tl + tr) / 2, L.tartY = (tt + tb) / 2, L.tartR = std::max(2, std::max(tr - tl, tb - tt) / 2);
        }
    }
    look[(size_t)id] = L;
}

// ---- the start ----------------------------------------------------------------------------------------------------------------------------
bool Wack::Init() {
    if (!sheet.Load(env.data + "/WACK.SPR") || sheet.Count() < WACK_COUNT) return false;
    lang = std::clamp(env.language, 0, 5);
    const uint8_t *pal = sheet.Palette();
    static const float f[4] = {0.78f, 0.58f, 0.4f, 0.22f};
    for (int k = 0; k < 4; k++)
        for (int i = 0; i < 256; i++)
            shade[k][i] = i ? sheet.Nearest((int)(pal[i * 3] * f[k]), (int)(pal[i * 3 + 1] * f[k]), (int)(pal[i * 3 + 2] * f[k])) : 0;
    for (int i = 0; i < 256; i++)
        warm[i] = i ? sheet.Nearest(std::min(255, pal[i * 3] * 6 / 5 + 40), std::min(255, pal[i * 3 + 1] * 11 / 10 + 24), pal[i * 3 + 2] * 4 / 5)
                    : 0;
    look.assign((size_t)sheet.Count(), Look{});
    static const int POSES[K_COUNT] = {2, 2, 2, 2, 4, 1};
    for (int i = 0; i < sheet.Count(); i++) Measure(i, -1, 0);
    for (int k = 0; k < K_COUNT; k++)
        for (int r = 0; r < 3; r++)
            for (int p = 0; p < POSES[k]; p++) Measure(SPR[k][r] + p, k, p);
    for (int r = 0; r < 3; r++) {
        const Look &L = look[(size_t)SPR[K_MINER][r]];
        vis[r] = (L.b - L.t + 1) - DEPTH[r];
    }
    white = sheet.Nearest(250, 250, 240);
    gold = P(6, 11);
    grey = P(3, 10);
    dim = P(3, 7);
    red = P(4, 12);
    scores.Load(env.scores, ARC_GAME_WACK);
    synth.volume = 1.0f;
    for (int b = 0; b < 9; b++) MakeHole(holes[b], COLX[b / 3][b % 3], ROWY[b / 3], b / 3);
    BuildBackdrop();
    BuildTitleBack();
    rules = RulesFor(1);
    mallet.x = COLX[1][1], mallet.y = TargetY(4);
    return true;
}

// ---- the game -------------------------------------------------------------------------------------------------------------------------------
void Wack::NewGame(bool demoRun) {
    synth.StopAll();
    musicOn = false;
    demo = demoRun;
    shift = demo ? 3 : 1; // (the demo shows the whole cast)
    score = 0;
    rng = Rng(0x3ACC0000u + (uint32_t)frames * 2654435761u);
    demoRng = Rng(0xDE70u + (uint32_t)frames);
    demoT = 0;
    ai = Ai{};
    parts.clear();
    pops.clear();
    StartShift();
}

void Wack::StartShift() {
    rules = RulesFor(shift);
    for (Mole &m : moles) m = Mole{};
    bonks = 0;
    combo = 0;
    quotaMet = false;
    metT = -1;
    shiftT = SHIFT_LEN;
    spawnT = 40;
    lightsT = 0;
    cloverWait = 300;
    lastSpawn = -1;
    hatFly.on = false;
    lantern.on = false;
    spark.t = 99;
    mode = Mode::Ready;
    modeT = 0;
}

void Wack::EndDemo() {
    synth.StopAll();
    musicOn = false;
    demo = false;
    mode = Mode::Title;
    page = 0;
    pageT = 0;
    parts.clear();
    pops.clear();
}

void Wack::Tick() {
    frames++;
    switch (mode) {
    case Mode::Title: TickTitle(); return;
    case Mode::Initials: TickInitials(); return;
    default: break;
    }
    modeT++;
    unsigned stick = held;
    bool fire = Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START);
    if (demo) {
        demoT++;
        if (fire) {
            NewGame(false);
            DrawGame();
            return;
        }
        if (demoT > 1800) {
            EndDemo();
            DrawTitle();
            return;
        }
        stick = DemoThink(fire);
    }
    StepPlay(stick, fire);
    if (mode == Mode::Title || mode == Mode::Initials) return;
    DrawGame();
}

void Wack::StepPlay(unsigned stick, bool fire) {
    StepMallet(stick, fire);
    StepMoles();
    // the effects
    for (Part &p : parts) p.x += p.vx, p.y += p.vy, p.vy += p.g, p.t++;
    parts.erase(std::remove_if(parts.begin(), parts.end(), [](const Part &p) { return p.t >= p.life; }), parts.end());
    for (Pop &p : pops) p.t++, p.y -= p.t < 30 ? 0.5f : 0.15f;
    pops.erase(std::remove_if(pops.begin(), pops.end(), [](const Pop &p) { return p.t > 75; }), pops.end());
    if (spark.t < 99) spark.t++;
    if (hatFly.on) {
        hatFly.x += hatFly.vx, hatFly.y += hatFly.vy, hatFly.vy += 0.22f, hatFly.ang += hatFly.va;
        if (hatFly.y > SH + 20 || hatFly.x < -20 || hatFly.x > SW + 20) hatFly.on = false;
    }
    if (lantern.on && !lantern.landed) {
        lantern.y += lantern.vy, lantern.vy += 0.3f;
        if (lantern.y >= lantern.ground) {
            lantern.y = lantern.ground;
            if (lantern.vy > 2) {
                lantern.vy = -lantern.vy * 0.35f;
                Snd(V_DING, sfx.tinkle);
                Burst(lantern.x, lantern.y, 4, 4, WHITE, 1.0f, 0.6f);
            } else
                lantern.landed = true;
        }
    }
    if (lightsT > 0) {
        if (--lightsT == 20) Snd(V_EVENT, sfx.lightsOn);
        if (lightsT == 0) lantern.on = false;
    }
    if (metT >= 0 && ++metT > 110) metT = -1;
    if (lostT > 0) lostT--;
    if (cloverWait > 0) cloverWait--;

    switch (mode) {
    case Mode::Ready:
        if (modeT == 24) {
            Snd(V_UI, sfx.whistle);
            Snd(V_EVENT, sfx.whistleAir);
        }
        if (modeT >= (demo ? 70 : 140)) {
            mode = Mode::Play;
            modeT = 0;
            StartMusic(false);
        }
        break;
    case Mode::Play: {
        if (spawnT > 0) spawnT--;
        if (spawnT <= 0 && shiftT > 40) Spawn();
        shiftT--;
        if (shiftT == 600) StartMusic(true);
        if (shiftT > 0 && shiftT <= 300 && shiftT % 60 == 0) Snd(V_UI, sfx.tick);
        if (!musicOn && !synth.Playing(V_LEAD)) StartMusic(hurry);
        if (shiftT <= 0) {
            // the bell: everybody down
            StopMusic();
            Snd(V_UI, sfx.bell);
            for (Mole &m : moles)
                if (m.st == S_RISE || m.st == S_UP || m.st == S_HATLESS) m.st = S_SINK;
            mode = Mode::Bell;
            modeT = 0;
        }
        break;
    }
    case Mode::Bell:
        if (modeT >= 110) {
            modeT = 0;
            if (bonks >= rules.quota) {
                mode = Mode::Tally;
                tallyExtra = bonks - rules.quota;
                tallyN = 0;
            } else {
                mode = Mode::GameOver;
                if (!demo) PlayJingle(sfx.overLead, sfx.overBass); // (the demo's end: no lament for a game nobody played)
            }
        }
        break;
    case Mode::Tally:
        if (modeT > 40 && tallyN < tallyExtra && modeT % 4 == 0) {
            tallyN++;
            AddScore(OVERTIME_PTS);
            Snd(V_UI, sfx.tally);
        }
        if (modeT > 40 + tallyExtra * 4 + (tallyExtra ? 90 : 110)) {
            shift++;
            StartShift();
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
}

// The mallet: it slides to the burrow the stick points at; FIRE swings it, and it lands on the swing's third frame
void Wack::StepMallet(unsigned stick, bool fire) {
    mallet.aim = AimOf(stick);
    const int r = mallet.aim / 3;
    const float tx = (float)COLX[r][mallet.aim % 3], ty = TargetY(mallet.aim);
    mallet.x += (tx - mallet.x) * 0.45f;
    mallet.y += (ty - mallet.y) * 0.45f;
    mallet.s += (RSCALE[r] - mallet.s) * 0.45f;
    if (fire && (mallet.sw == 0 || mallet.sw >= SWING_AGAIN)) {
        mallet.sw = 1;
        mallet.hit = false;
        Snd(V_SWING, sfx.whoosh);
    } else if (mallet.sw > 0)
        mallet.sw++;
    if (mallet.sw == SWING_HIT) {
        // it lands where the stick points now
        mallet.target = mallet.aim;
        mallet.x = tx, mallet.y = ty, mallet.s = RSCALE[r];
        int hx, hy, hw;
        mallet.impactY = Hittable(moles[mallet.target]) && HeadOf(mallet.target, hx, hy, hw) ? (float)hy : (float)ROWY[r] - 2;
        Impact();
    }
    if (mallet.sw > SWING_END) mallet.sw = 0;
}

void Wack::StepMoles() {
    for (int b = 0; b < 9; b++) {
        Mole &m = moles[b];
        m.t++;
        switch (m.st) {
        case S_EMPTY:
            if (m.wait > 0) m.wait--;
            break;
        case S_RISE:
            m.h += m.rise;
            if (m.h >= 1) m.h = 1, m.st = S_UP, m.t = 0;
            break;
        case S_UP:
            if (m.t >= m.stay) m.st = S_SINK;
            break;
        case S_HATLESS:
            if (m.t >= m.stay) m.st = S_SINK;
            break;
        case S_SINK:
            m.h -= m.sink;
            break;
        case S_BONKED:
            if (m.t > 34) m.h -= 0.16f;
            break;
        case S_DROP:
            if (m.t > 40) m.h -= 0.12f;
            break;
        case S_SPLAT:
            if (m.t > 110) m.h -= 0.12f;
            break;
        case S_GONE: m.h = 0; break;
        default: break;
        }
        if (m.st != S_EMPTY && m.st != S_RISE && m.h <= 0) {
            m = Mole{};
            m.wait = 12 + rng.Range(0, 20);
        }
    }
}

int Wack::PickKind() {
    int w[K_COUNT];
    for (int k = 0; k < K_COUNT; k++) w[k] = rules.weight[k];
    for (const Mole &m : moles)
        if (m.st != S_EMPTY && (m.kind == K_LAMP || m.kind == K_GRANDMA || m.kind == K_CLOVER)) w[m.kind] = 0; // (one of each at a time)
    if (cloverWait > 0) w[K_CLOVER] = 0;
    int total = 0;
    for (int k = 0; k < K_COUNT; k++) total += w[k];
    int pick = rng.Range(0, std::max(0, total - 1));
    for (int k = 0; k < K_COUNT; k++) {
        if (pick < w[k]) return k;
        pick -= w[k];
    }
    return K_MINER;
}

void Wack::Spawn() {
    int up = 0;
    for (const Mole &m : moles)
        if (m.st == S_RISE || m.st == S_UP || m.st == S_HATLESS) up++;
    if (up >= rules.maxUp) {
        spawnT = 3;
        return;
    }
    const int kind = PickKind();
    const bool trap = kind == K_LAMP || kind == K_GRANDMA;
    int free[9], n = 0;
    for (int b = 0; b < 9; b++) {
        const Mole &m = moles[b];
        if (m.st != S_EMPTY || m.wait > 0 || b == lastSpawn) continue;
        if (trap && b == mallet.target && mallet.sw > 0 && mallet.sw < SWING_HIT) continue; // (never under a mallet already coming down)
        if (trap && b == mallet.aim && mallet.sw > 0 && mallet.sw < SWING_HIT) continue;
        free[n++] = b;
    }
    if (!n) {
        spawnT = 3;
        return;
    }
    const int b = free[rng.Range(0, n - 1)];
    Mole &m = moles[b];
    m = Mole{};
    m.kind = kind;
    m.st = S_RISE;
    m.flip = rng.Chance(50);
    int rise = rules.rise, stay = rules.stay;
    switch (kind) {
    case K_DIGGER: rise = std::max(3, rise - 2), stay = stay * 7 / 10; break;
    case K_FOREMAN: stay = stay * 11 / 10; break;
    case K_LAMP:
    case K_GRANDMA: stay = stay * 5 / 4; break;
    case K_CLOVER: rise = 4, stay = stay * 11 / 20, cloverWait = 600; break;
    default: break;
    }
    m.rise = 1.0f / rise;
    m.sink = kind == K_DIGGER ? 0.2f : 1.0f / 7;
    m.stay = stay;
    lastSpawn = b;
    spawnT = rules.gapMin + rng.Range(0, rules.gapRand);
    Snd(V_POP, sfx.pop[b / 3]);
}

// The mallet lands
void Wack::Impact() {
    const int b = mallet.target;
    Mole &m = moles[b];
    const Hole &ho = holes[b];
    if (mode != Mode::Play || !Hittable(m)) {
        if (m.st == S_BONKED || m.st == S_DROP || m.st == S_SPLAT) {
            Snd(V_HIT, sfx.boing); // (a wannie already seen to: no harm, no points)
            mallet.hit = true;
            return;
        }
        // a miss: into the empty burrow's earth
        Snd(V_HIT, sfx.miss);
        Burst((float)ho.cx, (float)ho.cy + 1, 10, 0, P(1, 7), 1.3f * RSCALE[ho.row], 0.8f);
        if (mode == Mode::Play) {
            if (combo >= 5) Snd(V_EVENT, sfx.comboLost), lostT = 60, lostMiss = true;
            combo = 0;
        }
        return;
    }
    mallet.hit = true;
    int hx, hy, hw;
    HeadOf(b, hx, hy, hw);
    switch (m.kind) {
    case K_FOREMAN:
        if (m.hat) {
            // his hat goes flying: one bonk more
            m.hat = false;
            m.st = S_HATLESS;
            m.t = 0;
            m.h = 1;
            m.stay = 40 + m.stay / 2;
            hatFly.on = true;
            hatFly.dir = m.flip ? -1 : 1;
            hatFly.x = (float)hx, hatFly.y = (float)hy;
            hatFly.vx = (rng.Chance(50) ? 2.4f : -2.4f) * RSCALE[ho.row];
            hatFly.vy = -4.2f;
            hatFly.ang = 0;
            hatFly.va = hatFly.vx > 0 ? 0.32f : -0.32f;
            hatFly.a = hw / 2 + 1, hatFly.hh = std::max(3, (int)(hw * 0.45f));
            Snd(V_HIT, sfx.clank);
            Snd(V_DING, sfx.clankRing);
            spark = Spark{hx, hy, 0, RSCALE[ho.row] * 0.8f};
            PopText((float)hx, (float)hy - 18, Tx(TX_AGAIN), FIRE4);
            return;
        }
        Bonk(b);
        return;
    case K_LAMP: {
        // he drops his lantern: the lights go out
        m.st = S_DROP;
        m.t = 0;
        int foot;
        float sy, e;
        const int id = SPR[K_LAMP][ho.row];
        const Look &L = look[(size_t)id];
        MolePose(b, foot, sy, e);
        lantern.on = true;
        lantern.landed = false;
        lantern.x = (float)(ho.cx + (m.flip ? L.body - L.handX : L.handX - L.body));
        lantern.y = (float)(foot - (int)((L.b - L.handY) * sy));
        lantern.vy = -1.5f;
        lantern.ground = (float)(ho.cy + ho.mry + 2);
        lantern.s = RSCALE[ho.row];
        lightsT = LIGHTS_LEN;
        if (combo >= 5) lostT = 60, lostMiss = false;
        combo = 0;
        Snd(V_HIT, sfx.thump);
        Snd(V_EVENT, sfx.lightsOut);
        PopText(120, 150, Tx(TX_LIGHTS_OUT), FIRE4, 2);
        return;
    }
    case K_GRANDMA:
        // the mallet splats her tart
        m.st = S_SPLAT;
        m.t = 0;
        AddScore(POINTS[K_GRANDMA]);
        if (combo >= 5) lostT = 60, lostMiss = false;
        combo = 0;
        Snd(V_HIT, sfx.splat);
        Snd(V_EVENT, sfx.tut);
        {
            const Look &L = look[(size_t)SPR[K_GRANDMA][ho.row]];
            int foot;
            float sy, e;
            MolePose(b, foot, sy, e);
            const float tx = (float)(ho.cx + (m.flip ? L.body - L.tartX : L.tartX - L.body)), ty = (float)(foot - (int)((L.b - L.tartY) * sy));
            Burst(tx, ty, 14, 2, P(2, 14), 1.6f, 1.0f);
            Burst(tx, ty, 8, 2, P(4, 9), 1.4f, 1.0f);
            PopText(tx, ty - 14, "-100", P(4, 11));
        }
        return;
    case K_CLOVER:
        m.st = S_GONE;
        shiftT = std::min(SHIFT_MAX, shiftT + CLOVER_TIME);
        combo++;
        Snd(V_HIT, sfx.thump);
        Snd(V_EVENT, sfx.clover);
        Burst((float)ho.cx, (float)ho.cy - 10, 12, 3, P(8, 10), 1.6f, 1.2f);
        Burst((float)ho.cx, (float)ho.cy - 10, 10, 1, FIRE5, 1.8f, 0.8f);
        PopText((float)ho.cx, (float)ho.cy - 30, Tx(TX_W_CLOVER), P(8, 13));
        return;
    default: Bonk(b); return;
    }
}

void Wack::Bonk(int b) {
    Mole &m = moles[b];
    const Hole &ho = holes[b];
    const int before = Mult(combo);
    combo++;
    const int mult = Mult(combo), pts = POINTS[m.kind] * mult;
    AddScore(pts);
    bonks++;
    int hx, hy, hw;
    HeadOf(b, hx, hy, hw);
    m.st = S_BONKED;
    m.t = 0;
    Snd(V_HIT, sfx.thump);
    Snd(V_DING, sfx.ding[std::min(combo - 1, 12)]);
    spark = Spark{hx, hy, 0, RSCALE[ho.row]};
    PopText((float)hx, (float)hy - 20, "+" + std::to_string(pts), mult > 1 ? FIRE4 : white);
    if (mult > before) {
        Snd(V_EVENT, sfx.comboUp[mult - 2]);
        PopText(120, 230, "X" + std::to_string(mult) + "!", FIRE5, 3);
    }
    if (!quotaMet && bonks >= rules.quota) {
        quotaMet = true;
        metT = 0;
        Snd(V_EVENT, sfx.quotaLead);
        Snd(V_UI, sfx.quotaHarm);
    }
}

void Wack::Burst(float x, float y, int n, uint8_t kind, uint8_t c, float speed, float up) {
    for (int i = 0; i < n; i++) {
        const float a = fx.Range(0, 359) * 0.0174533f, s = speed * (0.4f + fx.Range(0, 60) / 100.0f);
        Part p;
        p.x = x, p.y = y, p.vx = std::cos(a) * s, p.vy = std::sin(a) * s - up;
        p.g = kind == 1 ? 0.02f : kind == 3 ? 0.05f : 0.12f;
        p.t = 0, p.life = kind == 3 ? 40 + fx.Range(0, 20) : 18 + fx.Range(0, 14);
        p.c = c, p.kind = kind;
        parts.push_back(p);
    }
}

// ---- the demo's player: he goes for the wannie about to duck, leaves the grandma and the lamp-bearer be, and now and then slips ------------
unsigned Wack::DemoThink(bool &fire) {
    fire = false;
    if (mode != Mode::Play) return StickOf(ai.aim);
    int best = -1, bestLeft = 1 << 30;
    for (int b = 0; b < 9; b++) {
        const Mole &m = moles[b];
        if (!Hittable(m) || m.h < 0.3f) continue;
        bool want = m.kind != K_LAMP && m.kind != K_GRANDMA;
        if (m.kind == K_LAMP && !ai.lampDone && demoT > 500 && demoRng.Chance(2)) want = true, ai.lampDone = true; // (a slip: the lights go)
        if (m.kind == K_GRANDMA && !ai.tartDone && demoT > 900 && demoRng.Chance(2)) want = true, ai.tartDone = true;
        if (!want && b != ai.target) continue;
        if (!want) continue;
        const int left = m.st == S_SINK ? 0 : m.st == S_RISE ? m.stay + 10 : m.stay - m.t;
        if (left < bestLeft) bestLeft = left, best = b;
    }
    if (best != ai.target) {
        ai.target = best;
        ai.delay = demoRng.Range(3, 12);
        ai.aim = best;
        // (now and then he aims a burrow off)
        if (best >= 0 && demoRng.Chance(7)) {
            const int c = best % 3;
            ai.aim = best - c + (c == 0 ? 1 : c == 2 ? 1 : (demoRng.Chance(50) ? 0 : 2));
        }
    }
    if (ai.target >= 0) {
        if (ai.delay > 0) ai.delay--;
        const int r = ai.aim / 3;
        const bool there = std::fabs(mallet.x - COLX[r][ai.aim % 3]) < 4 && std::fabs(mallet.y - TargetY(ai.aim)) < 4;
        if (ai.delay <= 0 && there && (mallet.sw == 0 || mallet.sw >= SWING_AGAIN + 2)) {
            fire = true;
            ai.delay = 10;
        }
    }
    return StickOf(ai.aim);
}

// ---- where a wannie is --------------------------------------------------------------------------------------------------------------
int Wack::MolePose(int b, int &foot, float &sy, float &e) const {
    const Mole &m = moles[b];
    const Hole &ho = holes[b];
    const int r = ho.row;
    int pose = PO_UP;
    switch (m.kind) {
    case K_MINER:
    case K_DIGGER: pose = m.st == S_BONKED && m.t >= 10 ? PO_DUCK : PO_UP; break;
    case K_FOREMAN: pose = m.st == S_HATLESS || m.st == S_BONKED ? PO_WIDE : PO_UP; break;
    case K_LAMP: pose = m.st == S_DROP ? PO_DROP : PO_UP; break;
    case K_GRANDMA:
        if (m.st == S_SPLAT) pose = m.t < 16 ? PO_UP : m.t < 30 ? PO_HIPS : ((m.t - 30) / 9) % 2 ? PO_WAGB : PO_WAGA;
        break;
    default: break;
    }
    const int id = SPR[m.kind][r] + pose;
    const Look &L = look[(size_t)id];
    const int H = L.b - L.t + 1;
    const int footUp = ho.cy + (m.kind == K_CLOVER ? ho.ry + 2 : DEPTH[r]), footDown = ho.cy + ho.mry + H + 1;
    e = m.h;
    if (m.st == S_UP && m.t < 8) e = 1 + 0.07f * std::sin(m.t / 8.0f * 3.14159f); // (a little overshoot as he pops up)
    foot = (int)std::lround(footDown + (footUp - footDown) * e);
    sy = 1;
    if (m.st == S_BONKED && m.t < 10) sy = 1 - 0.3f * std::sin(m.t / 10.0f * 3.14159f);
    else if (m.st == S_HATLESS && m.t < 8) sy = 1 - 0.2f * std::sin(m.t / 8.0f * 3.14159f);
    else if (m.st == S_RISE) sy = 1 + 0.1f * std::sin(m.h * 3.14159f);
    return id;
}

bool Wack::HeadOf(int b, int &x, int &y, int &w) const {
    const Mole &m = moles[b];
    if (m.kind < 0 || m.st == S_EMPTY) return false;
    int foot;
    float sy, e;
    const int id = MolePose(b, foot, sy, e);
    const Look &L = look[(size_t)id];
    x = holes[b].cx + (m.flip ? L.body - L.headX : L.headX - L.body);
    y = foot - (int)((L.b - L.headY) * sy);
    w = L.headW;
    return true;
}

// ---- the pictures ---------------------------------------------------------------------------------------------------------------------
void Wack::MakeHole(Hole &h, int cx, int cy, int row) {
    h.cx = cx, h.cy = cy, h.row = row;
    h.rx = HRX[row], h.ry = HRY[row], h.mrx = MRX[row], h.mry = MRY[row];
    h.lip.clear();
}

// A burrow: the ring of dug earth, lit from the upper left, and its dark mouth; the ring's front half kept to be drawn again over its wannie
void Wack::DrawMound(Hole &h, bool keepLip) {
    if (keepLip) h.lip.clear();
    const float lift = 1.5f + h.row * 0.5f; // (the ring's crest stands above the deck)
    for (int y = h.cy - h.mry - 3; y <= h.cy + h.mry + 3; y++)
        for (int x = h.cx - h.mrx - 1; x <= h.cx + h.mrx + 1; x++) {
            if (x < 0 || y < 0 || x >= SW || y >= SH) continue;
            const float dx = x + 0.5f - h.cx, dy = y + 0.5f - h.cy;
            const float dh = (dx * dx) / (h.rx * h.rx) + (dy * dy) / (h.ry * h.ry);
            const float dm = (dx * dx) / (h.mrx * h.mrx) + ((dy + lift) * (dy + lift)) / (h.mry * h.mry);
            uint8_t c;
            if (dh <= 1) {
                // the mouth: the far wall faintly lit, the shaft black
                const float v = dy / h.ry;
                c = v < -0.55f ? P(1, 4) : v < -0.15f ? P(1, 2) : v < 0.3f ? P(1, 1) : P(14, 0);
                if (dh > 0.82f && dy < 0) c = P(1, 5); // (the far rim)
            } else if (dm <= 1) {
                // the ring: its crest just round the mouth, its slope down to the deck
                const float ring = std::clamp((std::sqrt(dm) - 0.55f) / 0.45f, 0.0f, 1.0f);
                const float ang = std::atan2(dy, dx);
                float lum = 0.55f - 0.35f * std::cos(ang + 2.3f) - ring * 0.35f;
                if (dy > 0) lum += 0.12f; // (the front slope faces the player)
                const uint32_t n = Hash(x, y, 81 + h.row);
                int st = 4 + (int)std::lround(lum * 6) + (n % 5 == 0 ? 1 : 0) - (n % 7 == 0 ? 1 : 0);
                c = P(1, std::clamp(st, 3, 11));
                if (n % 37 == 0) c = P(3, 7 + (int)(n % 3)); // (a pebble)
            } else {
                // the deck round it: a soft shadow under its front
                if (dy > 0 && dm <= 1.3f) {
                    screen.px[(size_t)y * SW + x] = shade[1][screen.px[(size_t)y * SW + x]];
                    continue;
                }
                continue;
            }
            screen.px[(size_t)y * SW + x] = c;
            if (keepLip && dh > 1 && dy >= -0.5f) h.lip.push_back({y * SW + x, c});
        }
}

void Wack::RedrawLip(const Hole &h) {
    for (const auto &p : h.lip) screen.px[(size_t)p.first] = p.second;
}

// The machine: the cabinet, the deck with its burrows, the timber, the bumper and the backboard -- drawn once
void Wack::BuildBackdrop() {
    Screen &s = screen;
    s.Clear(P(1, 1));
    // the deck and the cabinet's sides beside it
    for (int y = DECK_TOP - 2; y < DECK_BOTTOM; y++) {
        const float hw = HalfWidth(y), depth = (y - DECK_TOP) / (float)(DECK_BOTTOM - DECK_TOP);
        const float wz = (y - DECK_TOP) / (0.55f + depth * 0.9f); // (the deck's own depth: its rows closer together towards the back)
        for (int x = 0; x < SW; x++) {
            const float d = std::fabs(x + 0.5f - 120) - hw;
            uint8_t c;
            if (d > 4) {
                // the cabinet's side: dark stained wood, its grain running down, a bolt here and there
                const uint32_t g = Hash(x, 0, 5), k = Hash(x, y / 9, 6);
                int st = 2 + (g % 3 == 0 ? 1 : 0) + (k % 7 == 0 ? 1 : 0);
                if (d < 7) st += 1;
                c = P(1, st);
                if ((y % 40 == 20) && ((int)d % 16 == 8)) c = P(3, 9);
            } else if (d > 0) {
                // the deck's brass rail
                c = P(6, d < 1.5f ? 13 : d < 2.5f ? 10 : d < 3.5f ? 7 : 4);
            } else {
                // packed earth: broad patches, clods and grit, raked across; the backboard's shadow over its far edge
                const float wx = (x + 0.5f - 120) / hw * 100;
                const float n1 = VNoise(wx / 16, wz / 11, 71), n2 = VNoise(wx / 5, wz / 3.5f, 72);
                const uint32_t g = Hash(x, y, 73);
                float lum = 0.42f + (n1 - 0.5f) * 0.4f + (n2 - 0.5f) * 0.35f + depth * 0.22f;
                if (std::fmod(wz + n1 * 3, 9.0f) < 0.9f) lum -= 0.1f; // (the rake's lines)
                if (y < DECK_TOP + 16) lum -= (DECK_TOP + 16 - y) * 0.02f;
                if (d > -3) lum -= 0.08f;
                const int ramp = n1 > 0.6f && (g & 1 || n1 > 0.68f) ? 1 : 14; // (browner patches, their edges dithered)
                const int st = 2 + (int)std::lround(lum * 8) + (g % 7 == 0 ? 1 : 0) - (g % 11 == 0 ? 1 : 0) + (ramp == 1 ? 2 : 0);
                c = P(ramp, std::clamp(st, 2, 10));
            }
            s.Pixel(x, y, c);
        }
    }
    auto OnDeck = [](int x, int y, int margin) { return y >= DECK_TOP && y < DECK_BOTTOM - 8 && std::fabs(x + 0.5f - 120) < HalfWidth(y) - margin; };
    auto Shadow = [&](int x, int y, int k) {
        if (OnDeck(x, y, 0)) s.px[(size_t)y * SW + x] = shade[k][s.px[(size_t)y * SW + x]];
    };
    auto ClearOfBurrows = [&](int x, int y, int m) {
        for (const Hole &h : holes) {
            const float dx = (x - h.cx) / (float)(h.mrx + m), dy = (y - h.cy) / (float)(h.mry + m);
            if (dx * dx + dy * dy < 1) return false;
        }
        return true;
    };
    // cracks in the dry earth
    for (int k = 0; k < 8; k++) {
        float x = 50.0f + Hash(k, 1, 88) % 140, y = DECK_TOP + 12.0f + Hash(k, 2, 88) % 200, a = (Hash(k, 3, 88) % 628) / 100.0f;
        const int len = 12 + (int)(Hash(k, 4, 88) % 16);
        for (int t = 0; t < len; t++) {
            a += ((int)(Hash(k, t, 89) % 100) - 50) / 110.0f;
            x += std::cos(a), y += std::sin(a) * 0.6f;
            Shadow((int)x, (int)y, 2);
        }
    }
    // grit and pebbles
    for (int k = 0; k < 110; k++) {
        const int y = DECK_TOP + 6 + (int)(Hash(k, 5, 90) % (DECK_BOTTOM - DECK_TOP - 16));
        const float hw = HalfWidth(y) - 5;
        const int x = 120 + (int)((Hash(k, 6, 90) % 2001) / 1000.0f * hw - hw), st = 7 + (int)(Hash(k, 7, 90) % 4);
        if (!OnDeck(x, y, 3)) continue;
        s.Pixel(x, y, P(3, st));
        if (Hash(k, 8, 90) % 3 == 0) s.Pixel(x + 1, y, P(3, st - 2)), Shadow(x + 1, y + 1, 1);
        Shadow(x, y + 1, 1);
    }
    // a few rocks, clear of the burrows
    for (int k = 0, placed = 0; k < 400 && placed < 7; k++) {
        const int y = DECK_TOP + 14 + (int)(Hash(k, 1, 91) % (DECK_BOTTOM - DECK_TOP - 30));
        const float hw = HalfWidth(y) - 10;
        const int x = 120 + (int)((Hash(k, 2, 91) % 2001) / 1000.0f * hw - hw);
        if (!ClearOfBurrows(x, y, 9)) continue;
        const float depth = (y - DECK_TOP) / (float)(DECK_BOTTOM - DECK_TOP);
        const int rr = 2 + (int)(Hash(k, 3, 91) % 3) + (int)(depth * 3), rw = rr + 1 + (int)(Hash(k, 4, 91) % 3);
        for (int yy = -rr - 1; yy <= rr + 3; yy++)
            for (int xx = -rw - 1; xx <= rw + 3; xx++) {
                const float e = (xx * xx) / (float)(rw * rw) + (yy * yy) / (float)(rr * rr);
                if (e > 1) {
                    const float es = ((xx - 2) * (xx - 2)) / (float)(rw * rw) + ((yy - 2) * (yy - 2)) / (float)(rr * rr);
                    if (es <= 1) Shadow(x + xx, y + yy, 2); // (its shadow)
                    continue;
                }
                const float lum = 0.55f - (xx / (float)rw) * 0.3f - (yy / (float)rr) * 0.45f;
                const uint32_t n = Hash(x + xx, y + yy, 92);
                uint8_t c = P(3, std::clamp(4 + (int)std::lround(lum * 7) + (n % 5 == 0 ? -1 : 0), 2, 11));
                if (e > 0.75f && (yy > 0 || xx > 0)) c = P(3, 2); // (its dark edge)
                s.Pixel(x + xx, y + yy, c);
            }
        placed++;
    }
    // the burrows
    for (Hole &h : holes) DrawMound(h, true);
    // the timber: a kerb along the deck's front, and the props at the back corners holding up the beam under the backboard
    for (int y = DECK_BOTTOM - 7; y < DECK_BOTTOM; y++)
        for (int x = 0; x < SW; x++) {
            const int k = y - (DECK_BOTTOM - 7);
            int st = k == 0 ? 10 : k == 1 ? 8 : k < 5 ? 7 : 5;
            if ((x + 7) % 60 < 1) st = 3;
            if (Hash(x / 3, y, 93) % 9 == 0) st--;
            s.Pixel(x, y, P(1, st));
            if ((x + 37) % 60 == 0 && k == 3) s.Pixel(x, y, P(3, 10));
        }
    // (a squared timber from one point to another, w thick, lit on its upper left)
    auto Timber = [&](float x0, float y0, float x1, float y1, float w) {
        const float len = std::max(1.0f, std::hypot(x1 - x0, y1 - y0)), nx = -(y1 - y0) / len, ny = (x1 - x0) / len;
        for (float t = 0; t <= len; t += 0.5f)
            for (float o = -w / 2; o <= w / 2; o += 0.5f) {
                const float px = x0 + (x1 - x0) * t / len + nx * o, py = y0 + (y1 - y0) * t / len + ny * o;
                const float f = (o + w / 2) / w; // (0 the upper left face)
                int st = f < 0.2f ? 9 : f < 0.6f ? 7 : f < 0.9f ? 5 : 3;
                if (Hash((int)(t / 4), (int)(o * 2), 94) % 9 == 0) st--;
                s.Pixel((int)std::lround(px), (int)std::lround(py), P(1, st));
            }
    };
    Timber(20, DECK_TOP - 3, SW - 20, DECK_TOP - 3, 7);
    for (int side = 0; side < 2; side++) {
        const float x = side ? 211.0f : 29.0f, dir = side ? -1.0f : 1.0f;
        Timber(x, DECK_TOP - 8, x, 134, 10);
        s.Fill((int)x - 6, 132, 12, 2, P(1, 2)); // (its foot)
        Timber(x + dir * 4, 112, x + dir * 30, DECK_TOP - 1, 5);
        for (int k = 0; k < 3; k++) s.Pixel((int)x - 2 + k * 2, DECK_TOP - 4 + (k % 2), P(3, 10)); // (the spikes holding it)
    }
    // the bumper: a padded roll of red leather, buttoned, a chrome strip along its top
    s.Fill(0, DECK_BOTTOM, SW, 1, P(3, 12));
    s.Fill(0, DECK_BOTTOM + 1, SW, 1, P(3, 8));
    for (int y = DECK_BOTTOM + 2; y < SH; y++) {
        const float v = (y - DECK_BOTTOM - 2) / (float)(SH - DECK_BOTTOM - 3);
        const int st = std::clamp(12 - (int)std::lround(std::fabs(v - 0.3f) * 15), 3, 12);
        for (int x = 0; x < SW; x++) s.Pixel(x, y, P(4, st - (Hash(x, y, 96) % 13 == 0 ? 1 : 0)));
    }
    for (int x = 10; x < SW; x += 24) {
        const int y = DECK_BOTTOM + 10;
        s.Pixel(x, y, P(4, 3)), s.Pixel(x + 1, y, P(4, 4)), s.Pixel(x, y + 1, P(4, 5));
        s.Pixel(x - 1, y - 1, P(4, 13));
        for (int k = 2; k < 5; k++) s.Pixel(x - k, y - k / 2, P(4, 8)), s.Pixel(x + k, y - k / 2, P(4, 8)); // (the leather's creases)
    }
    // the bumper's plate, for the machine's words
    s.Fill(66, DECK_BOTTOM + 5, 108, 13, P(1, 1));
    s.Box(65, DECK_BOTTOM + 4, 110, 15, P(6, 9));
    s.Box(66, DECK_BOTTOM + 5, 108, 13, P(6, 5));
    // the backboard: dark wood, the header's plaque, the glass panel
    for (int y = 0; y < DECK_TOP - 6; y++)
        for (int x = 0; x < SW; x++) s.Pixel(x, y, P(1, 2 + (Hash(x, y / 7, 97) % 5 == 0 ? 1 : 0)));
    s.Fill(44, 1, 152, 13, P(2, 13));
    s.Box(43, 0, 154, 15, P(6, 9));
    s.Box(44, 1, 152, 13, P(6, 12));
    s.Fill(4, 17, 232, 53, P(12, 1));
    s.Box(3, 16, 234, 55, P(6, 9));
    s.Box(2, 15, 236, 57, P(6, 5));
    for (int k = 0; k < 3; k++) // (the glass's reflections)
        for (int t = 0; t < 30; t++) s.Pixel(150 + k * 6 + t, 68 - t * 5 / 3, P(12, 2));
    backdrop = s.px;
}

void Wack::BuildTitleBack() {
    // the dig's earth in the dark, in broad strata
    Screen &s = screen;
    for (int y = 0; y < SH; y++)
        for (int x = 0; x < SW; x++) {
            const uint32_t h = Hash(x / 4, y / 3, 51), h2 = Hash(x, y, 52);
            const float strata = std::sin(x * 0.03f + y * 0.19f) + std::sin(x * 0.09f - y * 0.11f) * 0.6f;
            int st = 1 + (h % 4 == 0 ? 1 : 0) + (strata > 1.1f ? 1 : 0);
            if (h2 % 47 == 0) st++;
            s.Pixel(x, y, P(1, st));
        }
    titleBack = s.px;
}

void Wack::Plot(int x, int y, uint8_t c, const Hole *hole) {
    if (x < 0 || y < 0 || x >= SW || y >= SH) return;
    if (hole) {
        if (y > hole->Clip(x)) return;
        if (y >= hole->cy) c = shade[y >= hole->cy + hole->ry / 2 ? 1 : 0][c];
    }
    screen.px[(size_t)y * SW + x] = c;
}

// A body sprite: its feet's middle at x, its feet at foot, squashed to sy of its height (from the feet); in a burrow, what is below the
// mouth's front edge is left out and what is down in the shaft darkened
void Wack::DrawBody(int id, int x, int foot, bool flip, float sy, const Hole *hole, const uint8_t *remap) {
    const Sprite &s = sheet[id];
    const Look &L = look[(size_t)id];
    if (L.r < 0) return;
    const int H = L.b - L.t + 1, Hs = std::max(1, (int)std::lround(H * sy));
    for (int k = 0; k < Hs; k++) {
        const int Y = foot - k;
        if (Y < 0 || Y >= SH) continue;
        const int row = L.b - std::min(H - 1, (int)(k / sy));
        for (int sx = L.l; sx <= L.r; sx++) {
            uint8_t c = s.px[(size_t)row * s.w + sx];
            if (!c) continue;
            if (remap) c = remap[c];
            Plot(x + (flip ? L.body - sx : sx - L.body), Y, c, hole);
        }
    }
}

// A hard hat: its brim's middle at (cx, by), a dome a wide and hh high, tipped by ang; red, green or gold, the miners' with a lamp on the
// front (dir: the way the wannie looks), the foreman's with a band and a badge
void Wack::DrawHat(float cx, float by, int a, int hh, int ramp, float ang, int dir, const Hole *hole) {
    const float ca = std::cos(ang), sa = std::sin(ang);
    const int R = a + hh + 3;
    const int lo = ramp == 6 ? 8 : ramp == 8 ? 6 : 7, hi = ramp == 6 ? 14 : ramp == 8 ? 12 : 13;
    for (int y = (int)by - R; y <= (int)by + R; y++)
        for (int x = (int)cx - R; x <= (int)cx + R; x++) {
            const float dx = x + 0.5f - cx, dy = y + 0.5f - by;
            const float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
            uint8_t c = 0;
            if (v <= 0.5f && v >= -hh - 0.5f) {
                const float e = (u * u) / (a * a + 0.5f) + (v * v) / (hh * hh + 0.5f);
                if (e <= 1.0f) {
                    const float l = 0.7f * (-v / hh) - 0.3f * (u / a) + 0.15f;
                    int st = lo + (int)std::lround(std::clamp(l, 0.0f, 1.0f) * (hi - lo));
                    if (std::fabs(u) < 0.7f && v < -1) st++; // (the ridge)
                    c = P(ramp, st);
                    if (ramp == 6) {
                        if (v > -1.6f && v <= -0.5f) c = P(1, 3); // (the foreman's band)
                        if (std::fabs(u + a * 0.4f) < 0.8f && std::fabs(v + hh * 0.62f) < 0.8f) c = WHITE;
                        if (std::fabs(u - dir * a * 0.45f) < 0.9f && std::fabs(v + hh * 0.35f) < 0.9f) c = FIRE5;
                    } else if (std::fabs(u - dir * a * 0.45f) < 1.0f && std::fabs(v + hh * 0.5f) < 1.0f)
                        c = (frames / 6) % 9 ? FIRE5 : FIRE3; // (the lamp)
                }
            } else if (v > 0.5f && v <= 1.6f && std::fabs(u) <= a + 2)
                c = P(ramp, lo - 1 + (u < 0 ? 1 : 0)); // the brim
            if (c) Plot(x, y, c, hole);
        }
}

// The lamp-bearer's lantern, hanging from (x, y): a brass cap and base, the glass alight
void Wack::DrawLantern(int x, int y, float s, bool glow, const Hole *hole) {
    const int w = std::max(4, (int)std::lround(6 * s)), h = std::max(6, (int)std::lround(9 * s)), l = x - w / 2;
    const int gy = y + 2 + (h - 4) / 2;
    if (glow) {
        // its warm light round it
        const int rg = (int)(8 * s) + 3;
        for (int yy = -rg; yy <= rg; yy++)
            for (int xx = -rg; xx <= rg; xx++) {
                const int d2 = xx * xx + yy * yy;
                if (d2 > rg * rg || (d2 > rg * rg / 3 && ((xx + yy + (int)(frames / 5)) & 1))) continue;
                const int px = x + xx, py = gy + yy;
                if (px < 0 || py < 0 || px >= SW || py >= SH || (hole && py > hole->Clip(px))) continue;
                screen.px[(size_t)py * SW + px] = warm[screen.px[(size_t)py * SW + px]];
            }
    }
    Plot(x - 1, y - 1, P(3, 9), hole), Plot(x, y - 2, P(3, 10), hole), Plot(x + 1, y - 1, P(3, 9), hole); // (the handle)
    for (int k = 0; k < h; k++) {
        const int yy = y + k;
        if (k == 0) {
            for (int i = 1; i < w - 1; i++) Plot(l + i, yy, P(6, 7), hole);
        } else if (k == 1 || k == h - 2) {
            for (int i = 0; i < w; i++) Plot(l + i, yy, P(6, i == 0 ? 10 : 8), hole);
        } else if (k == h - 1) {
            for (int i = 1; i < w - 1; i++) Plot(l + i, yy, P(6, 5), hole);
        } else {
            Plot(l, yy, P(6, 9), hole), Plot(l + w - 1, yy, P(6, 6), hole);
            for (int i = 1; i < w - 1; i++) {
                const bool core = std::abs(l + i - x) <= 0 && std::abs(yy - gy) <= 1;
                Plot(l + i, yy, core ? WHITE : (Hash(i, k, (uint32_t)(frames / 4)) % 4 ? FIRE5 : FIRE4), hole);
            }
        }
    }
}

// The tart splatted: cream and jam where the tart was, spreading
void Wack::DrawSplat(int x, int y, int r, int t, const Hole *hole) {
    const float R = r + 1 + std::min(t, 8) * 0.35f;
    for (int yy = -(int)R - 3; yy <= (int)R + 3; yy++)
        for (int xx = -(int)R - 4; xx <= (int)R + 4; xx++) {
            const float ang = std::atan2((float)yy, (float)xx), d = std::sqrt((float)(xx * xx + yy * yy));
            const int spoke = (int)((ang + 3.1416f) * 2.2f);
            const float edge = R * (0.8f + (Hash(spoke, 0, 77) % 100) / 180.0f);
            if (d > edge) continue;
            uint8_t c = d < R * 0.35f ? P(2, 15) : P(2, 13);
            if (Hash(xx, yy, 78) % 6 == 0) c = P(4, 9);
            if (Hash(xx, yy, 79) % 9 == 0) c = P(6, 12);
            Plot(x + xx, y + yy, c, hole);
        }
}

// Stars round a bonked head
void Wack::DrawStars(int x, int y, int w, int t) {
    const float rx = w * 0.9f + 4, ry = 3 + w * 0.12f;
    for (int k = 0; k < 3; k++) {
        const float a = t * 0.22f + k * 2.0944f;
        const int sx = x + (int)std::lround(std::cos(a) * rx), sy = y - 4 + (int)std::lround(std::sin(a) * ry);
        const uint8_t c = (t / 4 + k) % 2 ? FIRE5 : WHITE;
        screen.Pixel(sx, sy, c);
        screen.Pixel(sx - 1, sy, FIRE4), screen.Pixel(sx + 1, sy, FIRE4), screen.Pixel(sx, sy - 1, FIRE4), screen.Pixel(sx, sy + 1, FIRE4);
        if ((t / 3 + k) % 2) screen.Pixel(sx - 2, sy, FIRE3), screen.Pixel(sx + 2, sy, FIRE3);
    }
}

void Wack::DrawMole(int b) {
    const Mole &m = moles[b];
    if (m.st == S_EMPTY || m.st == S_GONE || m.kind < 0) return;
    const Hole &ho = holes[b];
    int foot;
    float sy, e;
    const int id = MolePose(b, foot, sy, e);
    const Look &L = look[(size_t)id];
    DrawBody(id, ho.cx, foot, m.flip, sy, &ho);
    const int dir = m.flip ? -1 : 1;
    auto SX = [&](int px) { return ho.cx + (m.flip ? L.body - px : px - L.body); };
    auto SY = [&](int py) { return foot - (int)((L.b - py) * sy); };
    if (HATRAMP[m.kind] >= 0 && (m.kind != K_FOREMAN || m.hat)) {
        HatOn(SX(L.headX), SY(L.headY), L.headW, HATRAMP[m.kind], dir, &ho);
    }
    if (m.kind == K_LAMP && m.st != S_DROP && L.handY >= 0) DrawLantern(SX(L.handX), SY(L.handY) + 1, RSCALE[ho.row], lightsT == 0, &ho);
    if (m.kind == K_GRANDMA && m.st == S_SPLAT && m.t < 16 && L.tartY >= 0) DrawSplat(SX(L.tartX), SY(L.tartY), L.tartR, m.t, &ho);
    if (m.kind == K_CLOVER) DrawClover(SX(L.l + (L.r - L.l) * 2 / 5), SY(L.t + (L.b - L.t) * 5 / 8), RSCALE[ho.row], m.t, &ho);
}

// The clover box's leaf, painted on its face, and its twinkle
void Wack::DrawClover(int x, int y, float s, int t, const Hole *hole) {
    const int lr = std::max(1, (int)std::lround(2 * s));
    for (int k = 0; k < 4; k++) {
        const int cx = x + (k % 2 ? lr : -lr), cy = y + (k / 2 ? lr : -lr);
        for (int yy = -lr; yy <= lr; yy++)
            for (int xx = -lr; xx <= lr; xx++)
                if (xx * xx + yy * yy <= lr * lr + lr / 2) Plot(cx + xx, cy + yy, xx + yy < -lr / 2 ? P(8, 13) : P(8, 10), hole);
    }
    Plot(x, y, P(8, 7), hole);
    for (int k = 1; k <= lr + 1; k++) Plot(x + k / 2, y + lr + k, P(8, 7), hole);
    const int tw = (t / 3) % 16; // (the twinkle going round)
    if (tw < 4) {
        const int px = x + (int)(std::cos(t * 0.3f) * 9 * s), py = y - (int)(10 * s) + (int)(std::sin(t * 0.3f) * 4 * s);
        Plot(px, py, WHITE, hole);
        if (tw == 1 || tw == 2) Plot(px - 1, py, FIRE5, hole), Plot(px + 1, py, FIRE5, hole), Plot(px, py - 1, FIRE5, hole), Plot(px, py + 1, FIRE5, hole);
    }
}

// The mallet: a padded drum of red leather on a wooden handle, the handle running down to the player's hand off the bottom of the screen;
// raised, coming down, landing (squashed), bouncing back up
void Wack::DrawMallet(float x, float y, float s, int sw, float impactY, bool hit, const uint8_t *remap) {
    float hx = x, hy = y, sxk = 1, syk = 1;
    if (sw == 1) hy = y - 9 * s, sxk = syk = 0.92f;
    else if (sw == 2) hy = y + (impactY - 10 * s - y) * 0.55f;
    else if (sw >= SWING_HIT && sw <= SWING_HIT + 1) {
        hy = impactY - 9 * s;
        sxk = sw == SWING_HIT ? 1.16f : 1.07f, syk = sw == SWING_HIT ? 0.74f : 0.88f;
    } else if (sw > SWING_HIT + 1 && sw <= SWING_END) {
        const float k = (sw - SWING_HIT - 1) / (float)(SWING_END - SWING_HIT - 1);
        const float down = impactY - 9 * s;
        hy = down + (y - down) * (hit ? std::min(1.0f, k * 1.4f) : k);
        if (hit && sw <= SWING_HIT + 3) hy -= 4 * s; // (the bounce)
    }
    const float a = 25 * s * sxk, rr = 13 * s * syk, cap = std::max(2.0f, rr * 0.45f);
    auto Put = [&](int px, int py, uint8_t c) {
        if (remap) c = remap[c];
        screen.Pixel(px, py, c);
    };
    // the handle: from under the head's near end down to the hand, off to the side so the burrow under it shows; thicker as it comes nearer
    const float bx = hx + a * 0.45f, byy = hy + rr * 0.5f;
    const float gx = bx + (SH + 24 - byy) * 0.62f, gy = SH + 24;
    const float len = std::sqrt((gx - bx) * (gx - bx) + (gy - byy) * (gy - byy));
    const float nx = -(gy - byy) / len, ny = (gx - bx) / len;
    for (float k = 0; k <= len; k += 0.6f) {
        const float t = k / len, cx = bx + (gx - bx) * t, cy = byy + (gy - byy) * t, hw = 2.6f * s + t * 4.5f;
        if (cy >= SH) break;
        for (float o = -hw; o <= hw; o += 0.5f) {
            const float f = (o + hw) / (2 * hw);
            const int st = f < 0.12f || f > 0.9f ? 2 : f < 0.35f ? 9 : f < 0.65f ? 7 : 5;
            Put((int)std::lround(cx + nx * o), (int)std::lround(cy + ny * o), P(1, st));
        }
    }
    // the far cap, the drum, the near cap
    auto Cap = [&](float ccx, bool near) {
        for (int yy = (int)(-rr) - 1; yy <= (int)rr + 1; yy++)
            for (int xx = (int)(-cap) - 1; xx <= (int)cap + 1; xx++) {
                const float e = (xx * xx) / (cap * cap + 0.3f) + (yy * yy) / (rr * rr + 0.3f);
                if (e > 1) continue;
                uint8_t c = near ? P(4, 12 - (int)(std::sqrt(e) * 4) - (yy > 0 ? 1 : 0)) : P(4, 6);
                if (e > 0.72f) c = near ? P(6, 11 + (yy < 0 ? 1 : 0)) : P(6, 6); // (the rim)
                Put((int)std::lround(ccx + xx), (int)std::lround(hy + yy), c);
            }
    };
    Cap(hx - a + cap, false);
    for (int yy = (int)(-rr); yy <= (int)rr; yy++) {
        const float v = yy / rr;
        const int st = std::clamp(12 - (int)std::lround((v + 0.55f) * (v + 0.55f) * 4.5f), 4, 13);
        for (int xx = (int)(-a + cap); xx <= (int)(a - cap); xx++) {
            uint8_t c = P(4, st);
            const float band = std::fabs(std::fabs((float)xx) - a * 0.42f);
            if (band < std::max(1.0f, 1.2f * s)) c = P(3, std::clamp(st, 6, 12)); // (the stitched bands)
            if (band < std::max(1.0f, 1.2f * s) && (yy & 1)) c = P(3, std::clamp(st - 3, 3, 9));
            if (std::abs(yy) == (int)rr) c = P(4, std::max(3, st - 3));
            Put((int)std::lround(hx + xx), (int)std::lround(hy + yy), c);
        }
    }
    Cap(hx + a - cap, true);
    if (sw == 2) // (the rush of it)
        for (int k = -1; k <= 1; k++)
            for (int t = 0; t < (int)(8 * s); t++) Put((int)(hx + k * a * 0.6f), (int)(hy - rr - 3 - t), P(3, 12 - t));
}

// BONK!: a starburst where the mallet lands
void Wack::DrawSpark() {
    if (spark.t >= 16) return;
    const float grow = spark.t < 4 ? 0.6f + spark.t * 0.1f : 1.0f, R = 17 * spark.s * grow;
    for (int yy = -(int)R - 1; yy <= (int)R + 1; yy++)
        for (int xx = -(int)R - 1; xx <= (int)R + 1; xx++) {
            const float ang = std::atan2((float)yy, (float)xx * 0.8f), d = std::sqrt(xx * xx * 0.64f + yy * yy);
            const float f = std::fabs(std::fmod(ang * 10 / 6.2832f + 10.5f, 1.0f) - 0.5f) * 2; // (0 at a point, 1 between)
            const float edge = R * (1.0f - f * 0.45f);
            if (d > edge) continue;
            uint8_t c = d > edge - 1.2f ? P(4, 7) : d < R * 0.3f ? WHITE : d < R * 0.55f ? FIRE5 : FIRE4;
            screen.Pixel(spark.x + xx, spark.y - (int)(4 * spark.s) + yy, c);
        }
    const int scale = spark.s > 0.9f ? 2 : 1;
    const std::string word = "BONK!";
    const int w = Font::Width(word, scale);
    Font::Draw(screen, spark.x - w / 2, spark.y - (int)(4 * spark.s) - 7 * scale / 2, word, P(4, 7), scale, P(4, 13));
}

void Wack::DrawFx() {
    for (const Part &p : parts) {
        const int x = (int)p.x, y = (int)p.y;
        switch (p.kind) {
        case 0: screen.Pixel(x, y, p.c), screen.Pixel(x + 1, y, p.c); break;
        case 1: screen.Pixel(x, y, p.t < p.life / 2 ? p.c : FIRE3); break;
        case 2: screen.Pixel(x, y, p.c); break;
        case 3:
            // a clover leaf, spinning
            screen.Pixel(x, y, p.c);
            if ((p.t / 4) % 2) screen.Pixel(x + 1, y, P(8, 8)), screen.Pixel(x, y - 1, P(8, 12));
            else screen.Pixel(x - 1, y, P(8, 8)), screen.Pixel(x, y + 1, P(8, 12));
            break;
        default: screen.Pixel(x, y, (p.t / 3) % 2 ? WHITE : P(10, 13)); break;
        }
    }
    if (lantern.on) DrawLantern((int)lantern.x, (int)lantern.y - (int)(7 * lantern.s), lantern.s, lightsT == 0, nullptr);
}

void Wack::Banner(int y, const std::string &text, uint8_t c, int scale) {
    const int w = Font::Width(text, scale);
    const int x = (SW - w) / 2;
    screen.Fill(x - 6, y - 4, w + 12, 7 * scale + 8, P(1, 1));
    screen.Box(x - 6, y - 4, w + 12, 7 * scale + 8, P(6, 9));
    screen.Box(x - 5, y - 3, w + 10, 7 * scale + 6, P(6, 5));
    Font::Draw(screen, x, y, text, c, scale, P(4, 3));
}

// A speech bubble over (x, y), its tail down to it
void Wack::Bubble(int x, int y, const std::string &text) {
    const int w = Font::Width(text) + 8, h = 13;
    const int l = std::clamp(x - w / 2, 2, SW - w - 2), t = std::max(DECK_TOP, y - h - 6);
    screen.Fill(l + 1, t, w - 2, h, WHITE);
    screen.Fill(l, t + 1, w, h - 2, WHITE);
    screen.Box(l, t, w, h, P(3, 3));
    for (int k = 0; k < 5; k++) screen.Fill(std::clamp(x, l + 4, l + w - 8) + k / 2, t + h - 1 + k, 4 - k * 3 / 4, 1, WHITE);
    Font::Draw(screen, l + 4, t + 3, text, P(4, 6));
}

void Wack::Darken(int y0, int y1, int lvl) {
    if (lvl <= 0) return;
    const uint8_t *t = shade[std::min(3, lvl - 1)];
    for (int y = y0; y < y1; y++)
        for (int x = 0; x < SW; x++) screen.px[(size_t)y * SW + x] = t[screen.px[(size_t)y * SW + x]];
}

// The lights out: the deck dark but for the dropped lantern's glow and the miners' hat lamps; the wannies' eyes in the dark
void Wack::DrawDark() {
    const int e = LIGHTS_LEN - lightsT;
    int level = e < 2 ? 1 : e < 4 ? 2 : 4;
    if (lightsT < 24 && ((lightsT / 3) % 2 == 0 || Hash(lightsT, 0, 7) % 3 == 0)) level = lightsT < 6 ? 0 : 1; // (the lights flicker back)
    if (level == 0) return;
    struct Light {
        float x, y, r;
    };
    std::vector<Light> lights;
    if (lantern.on) lights.push_back({lantern.x, lantern.y - 4 * lantern.s, 30 * lantern.s + 6});
    for (int b = 0; b < 9; b++) {
        const Mole &m = moles[b];
        if (m.st == S_EMPTY || m.h < 0.3f || HATRAMP[m.kind] < 0 || (m.kind == K_FOREMAN && !m.hat)) continue;
        int hx, hy, hw;
        if (HeadOf(b, hx, hy, hw)) lights.push_back({(float)hx + (m.flip ? -1 : 1) * hw * 0.3f, (float)hy, 7 + hw * 0.5f});
    }
    for (int y = DECK_TOP - 6; y < DECK_BOTTOM; y++)
        for (int x = 0; x < SW; x++) {
            int lv = level;
            for (const Light &l : lights) {
                const float dx = x - l.x, dy = (y - l.y) * 1.3f, d2 = dx * dx + dy * dy, r2 = l.r * l.r;
                const int k = d2 < r2 * 0.15f ? 3 : d2 < r2 * 0.45f ? 2 : d2 < r2 ? 1 : 0;
                lv = std::min(lv, level - k);
            }
            if (lv > 0) screen.px[(size_t)y * SW + x] = shade[lv - 1][screen.px[(size_t)y * SW + x]];
        }
    // the eyes
    for (int b = 0; b < 9; b++) {
        const Mole &m = moles[b];
        if (m.st == S_EMPTY || m.st == S_GONE || m.kind == K_CLOVER || m.h < 0.3f) continue;
        int hx, hy, hw;
        if (!HeadOf(b, hx, hy, hw)) continue;
        if ((frames + b * 37) % 100 < 5) continue; // (a blink)
        const int dir = m.flip ? -1 : 1, ey = hy + std::max(2, hw * 2 / 5), ex = hx + dir * std::max(1, hw / 5);
        const bool shut = m.st == S_BONKED;
        const uint8_t c = shut ? P(6, 9) : P(6, 15);
        screen.Pixel(ex - 1, ey, c), screen.Pixel(ex + 2, ey, c);
        if (!shut && hw > 7) screen.Pixel(ex - 1, ey + 1, P(6, 12)), screen.Pixel(ex + 2, ey + 1, P(6, 12));
    }
    if (lantern.on) DrawLantern((int)lantern.x, (int)lantern.y - (int)(7 * lantern.s), lantern.s, false, nullptr);
}

void Wack::DrawHud() {
    char buf[48];
    // the header's bulbs, chasing
    for (int k = 0; k < 7; k++)
        for (int side = 0; side < 2; side++) {
            const int x = side ? 204 + k * 5 : 6 + k * 5;
            const bool on = ((k + (side ? 7 - k * 2 : 0) + (int)(frames / 6)) % 3) == 0;
            screen.Fill(x, 4, 3, 3, on ? FIRE5 : P(1, 5));
            screen.Fill(x, 9, 3, 3, !on ? FIRE4 : P(1, 5));
            if (on) screen.Pixel(x + 1, 5, WHITE);
        }
    Font::Centre(screen, 4, "WACK-A-WANNIE", P(4, 8), 1, P(6, 9));
    // the score and the best
    Font::Draw(screen, 10, 20, Tx(TX_SCORE), gold);
    std::snprintf(buf, sizeof buf, "%06d", score);
    Font::Draw(screen, 10, 30, buf, white, 2, P(12, 0));
    Font::Draw(screen, 10, 50, Tx(TX_BEST), gold);
    std::snprintf(buf, sizeof buf, "%06d", std::max(scores.Best(), demo ? 0 : score));
    Font::Draw(screen, 10, 60, buf, grey);
    // the clock: the seconds left, and its dots running out
    const int secs = (std::max(0, shiftT) + 59) / 60;
    screen.Circle(120, 43, 25, P(6, 9), false);
    screen.Circle(120, 43, 24, P(3, 1), true);
    const int lit = (shiftT * 24 + SHIFT_LEN - 1) / SHIFT_LEN;
    for (int k = 0; k < 24; k++) {
        const float a = -1.5708f + k * 6.2832f / 24;
        const int dx = (int)std::lround(std::cos(a) * 21), dy = (int)std::lround(std::sin(a) * 21);
        screen.Pixel(120 + dx, 43 + dy, k < lit ? (secs <= 10 ? P(4, 12) : FIRE4) : P(3, 4));
    }
    std::snprintf(buf, sizeof buf, "%d", secs);
    const bool alarm = secs <= 10 && mode == Mode::Play && (frames / 8) % 2;
    Font::Draw(screen, 120 - Font::Width(buf, 2) / 2 + 1, 34, buf, alarm ? P(4, 12) : white, 2, P(12, 0));
    const char *tm = Tx(TX_TIME);
    Font::Draw(screen, 120 - Font::Width(tm) / 2 + 1, 52, tm, P(6, 9));
    // the shift and its quota
    std::snprintf(buf, sizeof buf, "%s %d", Tx(TX_SHIFT), shift);
    Font::Draw(screen, 229 - Font::Width(buf), 20, buf, gold);
    const char *q = Tx(TX_QUOTA);
    Font::Draw(screen, 229 - Font::Width(q), 31, q, gold);
    std::snprintf(buf, sizeof buf, "%d/%d", bonks, rules.quota);
    Font::Draw(screen, 229 - Font::Width(buf, 2), 41, buf, quotaMet ? P(8, 13) : white, 2, P(12, 0));
    const int bw = 64, fill = std::min(bw - 2, bonks * (bw - 2) / std::max(1, rules.quota));
    screen.Box(229 - bw, 59, bw, 7, P(3, 6));
    screen.Fill(230 - bw, 60, fill, 5, quotaMet ? P(8, 10) : FIRE3);
    screen.Fill(230 - bw, 60, fill, 1, quotaMet ? P(8, 13) : FIRE5);
    // the bumper's plate
    if (demo) {
        Font::Centre(screen, DECK_BOTTOM + 8, (frames / 40) % 2 ? Tx(TX_PRESS_FIRE) : Tx(TX_DEMO), (frames / 40) % 2 ? white : gold);
    } else if (combo >= 2) {
        std::snprintf(buf, sizeof buf, "%s %d  X%d", Tx(TX_COMBO), combo, Mult(combo));
        Font::Centre(screen, DECK_BOTTOM + 8, buf, Mult(combo) > 1 ? ((frames / 6) % 2 ? FIRE5 : FIRE4) : white);
    } else if (lostT > 0 && (lostT / 6) % 2)
        Font::Centre(screen, DECK_BOTTOM + 8, Tx(lostMiss ? TX_MISS_LOST : TX_COMBO_LOST), P(4, 11));
}

void Wack::DrawGame() {
    screen.px = backdrop;
    DrawHud();
    for (int b = 0; b < 9; b++) {
        DrawMole(b);
        RedrawLip(holes[b]);
        const Mole &m = moles[b];
        int hx, hy, hw;
        if (m.st == S_BONKED && m.t >= 3 && m.h > 0.3f && HeadOf(b, hx, hy, hw)) DrawStars(hx, hy, hw, m.t);
    }
    DrawFx();
    if (lightsT > 0) DrawDark();
    DrawMallet(mallet.x, mallet.y, mallet.s, mallet.sw, mallet.impactY, mallet.hit, lightsT > 20 ? shade[1] : nullptr);
    if (hatFly.on) DrawHat(hatFly.x, hatFly.y, hatFly.a, hatFly.hh, 6, hatFly.ang, hatFly.dir, nullptr); // (knocked off from under the mallet)
    DrawSpark();
    // the words over the deck
    for (int b = 0; b < 9; b++) {
        const Mole &m = moles[b];
        int hx, hy, hw;
        if (m.kind == K_GRANDMA && m.st == S_SPLAT && m.t >= 14 && m.t < 110 && HeadOf(b, hx, hy, hw)) Bubble(hx, hy - 2, Tx(TX_TUT_TUT));
    }
    for (const Pop &p : pops) {
        if (p.t > 55 && (p.t / 3) % 2) continue;
        const int w = Font::Width(p.text, p.scale);
        const int x = std::clamp((int)p.x - w / 2, 2, SW - w - 2);
        Font::Draw(screen, x, (int)p.y, p.text, p.c, p.scale, P(1, 0));
    }
    char buf[64];
    switch (mode) {
    case Mode::Ready:
        std::snprintf(buf, sizeof buf, "%s %d", Tx(TX_SHIFT), shift);
        Banner(150, buf, gold, 2);
        std::snprintf(buf, sizeof buf, "%s %d", Tx(TX_QUOTA), rules.quota);
        if ((modeT / 8) % 4 != 0 || demo) Banner(184, buf, white);
        break;
    case Mode::Play:
        if (metT >= 0 && metT < 100) Banner(166, Tx(TX_QUOTA_MET), (metT / 5) % 2 ? FIRE5 : P(8, 13), 2);
        break;
    case Mode::Bell:
        if (modeT > 30) Banner(166, bonks >= rules.quota ? Tx(TX_QUOTA_MET) : Tx(TX_QUOTA_MISSED), bonks >= rules.quota ? P(8, 13) : red, 2);
        break;
    case Mode::Tally:
        Banner(150, Tx(TX_OVERTIME), gold, 2);
        std::snprintf(buf, sizeof buf, "%d X %d = %d", tallyN, OVERTIME_PTS, tallyN * OVERTIME_PTS);
        Banner(186, buf, white, tallyExtra > 9 ? 1 : 2);
        break;
    case Mode::GameOver:
        Darken(DECK_TOP - 6, DECK_BOTTOM, std::min(2, modeT / 30 + 1));
        Banner(140, Tx(TX_QUOTA_MISSED), red);
        Banner(164, Tx(TX_GAME_OVER), red, 2);
        break;
    default: break;
    }
}

// The title's big words: gold lit from above, a dark edge round them
void Wack::FancyText(int y, const std::string &text, int scale) {
    const int w = Font::Width(text, scale), h = 7 * scale;
    Screen m(w + 4, h + 4);
    Font::Draw(m, 2, 2, text, 1, scale);
    const int x0 = (SW - w) / 2 - 2, y0 = y - 2;
    static const uint8_t GRAD[] = {WHITE, FIRE5, FIRE5, FIRE4, FIRE4, FIRE3, FIRE3, FIRE2, FIRE2, FIRE1, P(4, 11), P(4, 9)};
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
            if (m.px[(size_t)yy * m.w + xx]) screen.Pixel(x0 + xx + 1, y0 + yy + scale, P(1, 0)); // (the shadow)
    for (int yy = 0; yy < m.h; yy++)
        for (int xx = 0; xx < m.w; xx++) {
            if (!m.px[(size_t)yy * m.w + xx]) continue;
            const int g = std::clamp((yy - 2) * 12 / std::max(1, h), 0, 11);
            screen.Pixel(x0 + xx, y0 + yy, GRAD[g]);
        }
}

// A wannie of the title's cast in its own burrow
void Wack::DrawCastMole(Hole &h, int kind, int pose, float e, bool flip, int t) {
    DrawMound(h, true);
    const int id = SPR[kind][h.row] + pose;
    const Look &L = look[(size_t)id];
    const int H = L.b - L.t + 1, footUp = h.cy + (kind == K_CLOVER ? h.ry + 2 : DEPTH[h.row]), footDown = h.cy + h.mry + H + 1;
    const int foot = (int)std::lround(footDown + (footUp - footDown) * e) - ((t / 20) % 6 == 0 ? 1 : 0);
    DrawBody(id, h.cx, foot, flip, 1, &h);
    auto SX = [&](int px) { return h.cx + (flip ? L.body - px : px - L.body); };
    auto SY = [&](int py) { return foot - (L.b - py); };
    if (HATRAMP[kind] >= 0) {
        HatOn(SX(L.headX), SY(L.headY), L.headW, HATRAMP[kind], flip ? -1 : 1, &h);
    }
    if (kind == K_LAMP && L.handY >= 0) DrawLantern(SX(L.handX), SY(L.handY) + 1, RSCALE[h.row], true, &h);
    if (kind == K_CLOVER) DrawClover(SX(L.l + (L.r - L.l) * 2 / 5), SY(L.t + (L.b - L.t) * 5 / 8), RSCALE[h.row], t, &h);
    RedrawLip(h);
}

// ---- the title: the name and the cast, how to play, the high scores, then the demo ------------------------------------------------------------
void Wack::TickTitle() {
    pageT++;
    if (page == 0 && pageT == 1) PlayJingle(sfx.titleLead, sfx.titleBass);
    if (Pressed(ARC_BTN_FIRE) || Pressed(ARC_BTN_START)) {
        NewGame(false);
        DrawGame();
        return;
    }
    if (page == 0)
        for (int i = 0; i < 6; i++)
            if (pageT == 40 + i * 36) Snd(V_POP, sfx.pop[2]);
    if (page == 1) {
        const int k = pageT % 54;
        if (k == 1 && pageT > 20) Snd(V_POP, sfx.pop[0]);
        if (k == 32) Snd(V_SWING, sfx.whoosh);
        if (k == 34) Snd(V_HIT, sfx.thump), Snd(V_DING, sfx.ding[(pageT / 54) % 9]);
    }
    static const int LEN[3] = {640, 540, 360};
    if (pageT >= LEN[page]) {
        if (page == 2) newRank = -1;
        pageT = 0;
        if (++page == 3) {
            page = 0;
            NewGame(true);
            DrawGame();
            return;
        }
    }
    DrawTitle();
}

void Wack::DrawTitle() {
    screen.px = titleBack;
    char buf[48];
    const bool blink = (pageT / 25) % 2 == 0;
    if (page == 0) {
        FancyText(8, "WACK-A-WANNIE", 3);
        Font::Centre(screen, 34, Tx(TX_TAGLINE), P(6, 12), 1, P(1, 0));
        // the cast, two by two, each popping up in its burrow
        static const int ORDER[6] = {K_MINER, K_DIGGER, K_FOREMAN, K_CLOVER, K_LAMP, K_GRANDMA};
        static const int NAME[K_COUNT] = {TX_MINER, TX_DIGGER, TX_FOREMAN, TX_LAMP, TX_GRANDMA, TX_CLOVER};
        static const int SAY[K_COUNT] = {TX_W_MINER, TX_W_DIGGER, TX_W_FOREMAN, TX_W_LAMP, TX_W_GRANDMA, TX_W_CLOVER};
        for (int i = 0; i < 6; i++) {
            const int t = pageT - (40 + i * 36);
            if (t < 0) break;
            const int kind = ORDER[i], cx = i % 2 ? 180 : 60, top = 46 + (i / 2) * 78;
            Hole h;
            MakeHole(h, cx, top + 46, 1);
            int pose = PO_UP;
            if (kind == K_GRANDMA && t > 120) pose = ((t / 40) % 3 == 1) ? PO_HIPS : PO_UP;
            DrawCastMole(h, kind, pose, std::min(kind == K_FOREMAN ? 0.84f : 1.0f, t / 8.0f), i % 2 == 1, t); // (the big fellow up to his belly)
            const bool leave = kind == K_LAMP || kind == K_GRANDMA;
            const uint8_t nc = leave ? P(4, 11) : kind == K_FOREMAN ? FIRE4 : kind == K_CLOVER ? P(8, 13) : white;
            const std::string name = Tx(NAME[kind]), pts = kind == K_GRANDMA ? " -100" : "";
            const int nw = Font::Width(name + pts);
            Font::Draw(screen, cx - nw / 2, top + 58, name, nc, 1, P(1, 0));
            if (!pts.empty()) Font::Draw(screen, cx - nw / 2 + Font::Width(name) + 6, top + 58, pts.substr(1), P(4, 12), 1, P(1, 0));
            // its words, in two lines if need be
            std::string say = Tx(SAY[kind]), l1 = say, l2;
            if (Font::Width(say) > 116) {
                size_t cut = say.rfind(' ', say.size() / 2 + 4);
                if (cut == std::string::npos || cut == 0) cut = say.find(' ');
                if (cut != std::string::npos) l1 = say.substr(0, cut), l2 = say.substr(cut + 1);
            }
            const uint8_t wc = leave ? P(4, 13) : P(6, 13);
            Font::Draw(screen, cx - Font::Width(l1) / 2, top + 68, l1, wc, 1, P(1, 0));
            if (!l2.empty()) Font::Draw(screen, cx - Font::Width(l2) / 2, top + 77, l2, wc, 1, P(1, 0));
        }
        if (blink) Font::Centre(screen, 300, Tx(TX_PRESS_FIRE), white, 1, P(4, 3));
        Font::Centre(screen, 311, Tx(TX_FREE_PLAY), dim);
    } else if (page == 1) {
        FancyText(10, Tx(TX_HOWTO), 2);
        // the stick and the nine burrows it points at
        static const int SEQ[9] = {4, 1, 2, 5, 8, 7, 6, 3, 0};
        const int cyc = pageT / 54, k = pageT % 54, b = SEQ[cyc % 9], r = b / 3, c = b % 3;
        // (the stick seen from above: its gate, its nine places, the ball pushed to one)
        const int sx = 52, sy = 112;
        screen.Circle(sx, sy, 30, P(6, 7), false);
        screen.Circle(sx, sy, 29, P(1, 3), true);
        screen.Circle(sx, sy, 22, P(1, 2), true);
        for (int d = 0; d < 9; d++) {
            const int ddx = d % 3 - 1, ddy = d / 3 - 1;
            const float n = (ddx && ddy) ? 0.72f : 1.0f;
            screen.Fill(sx + (int)(ddx * 25 * n) - 1, sy + (int)(ddy * 25 * n) - 1, 3, 3, d == b ? FIRE5 : P(1, 7));
        }
        const float tilt = std::min(1.0f, k / 6.0f), n = (c != 1 && r != 1) ? 0.72f : 1.0f;
        const int dx = (int)std::lround((c - 1) * 15 * n * tilt), dy = (int)std::lround((r - 1) * 15 * n * tilt);
        for (int w = -1; w <= 1; w++) screen.Line(sx + w, sy, sx + dx + w, sy + dy, P(3, w < 0 ? 10 : w ? 5 : 8));
        screen.Circle(sx + dx, sy + dy, 7, P(4, 8), true);
        screen.Circle(sx + dx - 2, sy + dy - 2, 3, P(4, 11), true);
        screen.Pixel(sx + dx - 3, sy + dy - 3, P(4, 14));
        // the little deck
        for (int hb = 0; hb < 9; hb++) {
            const int hr = hb / 3, hc = hb % 3;
            Hole h;
            MakeHole(h, 172 + (hc - 1) * (30 + hr * 4), 82 + hr * 30, 0);
            h.rx = 10 + hr, h.ry = 4, h.mrx = 13 + hr, h.mry = 6;
            DrawMound(h, true);
            if (hb == b) {
                const float e = k < 6 ? 0 : k < 14 ? (k - 6) / 8.0f : k < 36 ? 1 : std::max(0.0f, 1 - (k - 36) / 8.0f);
                if (e > 0) {
                    const int id = SPR[K_MINER][0] + (k >= 36 ? PO_DUCK : PO_UP);
                    const Look &L = look[(size_t)id];
                    const int H = L.b - L.t + 1, foot = (int)std::lround(h.cy + h.mry + H + 1 + (h.cy + 14 - (h.cy + h.mry + H + 1)) * e);
                    DrawBody(id, h.cx, foot, false, k >= 34 && k < 40 ? 0.8f : 1, &h);
                    const int hx = h.cx + L.headX - L.body, hy = foot - (L.b - L.headY), w = L.headW;
                    HatOn(hx, hy, w, 4, 1, &h);
                    RedrawLip(h);
                    if (k >= 36 && k < 50) DrawStars(hx, hy, w, k);
                }
                if (k > 2) {
                    const int sw = k < 32 ? 0 : k - 31;
                    DrawMallet((float)h.cx, (float)h.cy - 34, 0.55f, sw <= SWING_END ? sw : 0, (float)h.cy - 22, true, nullptr);
                }
            }
        }
        const int y0 = 176;
        Font::Centre(screen, y0, Tx(TX_AIM), white, 1, P(1, 0));
        Font::Centre(screen, y0 + 12, Tx(TX_NO_ARROW), grey, 1, P(1, 0));
        Font::Centre(screen, y0 + 28, Tx(TX_FIRE_WACK), FIRE4, 1, P(1, 0));
        Font::Centre(screen, y0 + 44, Tx(TX_BEAT_BELL), white, 1, P(1, 0));
        std::snprintf(buf, sizeof buf, "%s:", Tx(TX_IN_A_ROW));
        Font::Centre(screen, y0 + 60, buf, gold, 1, P(1, 0));
        Font::Centre(screen, y0 + 72, "5 X2    10 X3    20 X4", FIRE5, 1, P(1, 0));
        Font::Centre(screen, y0 + 88, Tx(TX_MISS_LOST), P(4, 12), 1, P(1, 0));
        if (blink) Font::Centre(screen, 300, Tx(TX_PRESS_FIRE), white, 1, P(4, 3));
    } else {
        FancyText(26, Tx(TX_HIGH_SCORES), 2);
        const auto &t = scores.Table();
        for (size_t i = 0; i < t.size(); i++) {
            const int y = 58 + (int)i * 18;
            const bool fresh = (int)i == newRank;
            const uint8_t c = fresh ? ((pageT / 4) % 2 ? white : FIRE3) : i == 0 ? ((pageT / 6) % 2 ? FIRE4 : FIRE5) : i < 3 ? gold : grey;
            if (fresh) Font::Draw(screen, 30, y, ">", FIRE4);
            std::snprintf(buf, sizeof buf, "%2d", (int)i + 1);
            Font::Draw(screen, 44, y, buf, c, 1, P(1, 0));
            std::snprintf(buf, sizeof buf, "%06d", t[i].points);
            Font::Draw(screen, 84, y, buf, c, 1, P(1, 0));
            Font::Draw(screen, 160, y, t[i].name, c, 1, P(1, 0));
        }
        // three wannies taking turns to peep out
        static const int PEEP[3] = {K_MINER, K_FOREMAN, K_DIGGER};
        for (int k = 0; k < 3; k++) {
            Hole h;
            MakeHole(h, 60 + k * 60, 286, 1);
            const int ph = (pageT + k * 50) % 150;
            const float e = 0.85f * (ph < 10 ? ph / 10.0f : ph < 70 ? 1 : ph < 80 ? 1 - (ph - 70) / 10.0f : 0); // (no higher than his chest)
            DrawCastMole(h, PEEP[k], PO_UP, e, k == 2, pageT);
        }
        if (blink) Font::Centre(screen, 304, Tx(TX_PRESS_FIRE), white, 1, P(4, 3));
    }
}

// ---- the initials ---------------------------------------------------------------------------------------------------------------------
void Wack::TickInitials() {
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
    FancyText(40, Tx(TX_NEW_HIGH), 2);
    std::snprintf(buf, sizeof buf, "%06d", score);
    Font::Centre(screen, 74, buf, white, 2, P(1, 0));
    Font::Centre(screen, 104, Tx(TX_INITIALS), gold, 1, P(1, 0));
    const std::string &name = initials.Name();
    for (int i = 0; i < 3; i++) {
        const int x = SW / 2 - 52 + i * 36, y = 132;
        const bool at = i == initials.Cursor();
        screen.Fill(x - 2, y - 4, 32, 38, at ? P(1, 4) : P(1, 2));
        screen.Box(x - 2, y - 4, 32, 38, at && (modeT / 8) % 2 ? FIRE4 : P(6, 8));
        Font::Draw(screen, x + 4, y + 4, std::string(1, name[(size_t)i]), at ? FIRE5 : white, 4, P(1, 0));
        if (at) {
            // the arrows: up and down change the letter
            for (int k = 0; k < 3; k++) screen.Fill(x + 14 - k, y - 9 + k, 1 + 2 * k, 1, gold);
            for (int k = 0; k < 3; k++) screen.Fill(x + 14 - k, y + 39 - k, 1 + 2 * k, 1, gold);
        }
    }
    // the foreman and the grandma cheering from their burrows
    Hole a, b;
    MakeHole(a, 70, 276, 2);
    MakeHole(b, 170, 276, 2);
    DrawCastMole(a, K_FOREMAN, PO_WIDE, 1, false, modeT);
    DrawCastMole(b, K_GRANDMA, PO_UP, 1, true, modeT + 30);
}

} // namespace

std::unique_ptr<Game> MakeWack(const Env &env) {
    auto g = std::make_unique<Wack>(env);
    if (!g->Init()) return nullptr;
    return g;
}
} // namespace ArcKit

// The game's words in the language it runs in. LBRA's own screens were English whatever the language chosen (the user, 2026-12-10:
// "Everything should be translated into the language that we're currently running in, including all menus"). One table, RACETX.TXT
// -- a row a line, English | French | German | Spanish | Italian | Portuguese (Brazil's, as the game's own text is) -- built in
// as RACETX_TABLE.INC by tools/RaceTx/racetx.py gen, and looked up by the English: the code keeps its English, the log too.
// A row's six lines hold the same % fields in the same order. To keep English-only text out: racetx.py check finds every literal the
// code gives the screen that has no row, RaceTx logs a line asked for that has none, and txwatch 1 logs what is drawn with none.
#include "C_EXTERN.H"
#include "RACETX.H"
#include <SYSTEM/LOG.H>
#include <SYSTEM/STRING.H>
#include <stdlib.h>
#include <string.h>

#define RACETX_LANGS 6
static const char *const s_rows[][RACETX_LANGS] = {
#include "RACETX_TABLE.INC"
};
#define RACETX_ROWS ((int)(sizeof(s_rows) / sizeof(s_rows[0])))
#define RACETX_HASH 8192          // (a power of two, well over the rows)
static int s_slot[RACETX_HASH];
static int s_built = 0;
static char **s_cp = NULL;        // each row's line in the font's code page, made as it is first asked for in this language
static int s_cpLang = -1;
static int s_watch = 0;

static unsigned Hash(const char *s) {
    unsigned h = 2166136261u;
    for (; *s; s++) { h ^= (unsigned char)*s; h *= 16777619u; }
    return h;
}
static void Build(void) {
    if (s_built) return;
    s_built = 1;
    for (int i = 0; i < RACETX_HASH; i++) s_slot[i] = -1;
    for (int i = 0; i < RACETX_ROWS; i++) {
        unsigned h = Hash(s_rows[i][0]) & (RACETX_HASH - 1);
        while (s_slot[h] >= 0) h = (h + 1) & (RACETX_HASH - 1);
        s_slot[h] = i;
    }
    s_cp = (char **)calloc(RACETX_ROWS, sizeof(char *));
}
static int Find(const char *english) {
    Build();
    for (unsigned h = Hash(english) & (RACETX_HASH - 1); s_slot[h] >= 0; h = (h + 1) & (RACETX_HASH - 1))
        if (!strcmp(s_rows[s_slot[h]][0], english)) return s_slot[h];
    return -1;
}

int RaceTx_Language(void) {
    extern S32 Language;
    return Language >= 0 && Language < RACETX_LANGS ? (int)Language : 0;
}

// A line said once: the lines with no row, kept by their hash.
#define RACETX_SAID 512
static int SaidOnce(const char *line) {
    static unsigned said[RACETX_SAID];
    static int n = 0;
    const unsigned h = Hash(line) | 1;
    for (int i = 0; i < n; i++) if (said[i] == h) return 0;
    if (n >= RACETX_SAID) return 0;
    said[n++] = h;
    return 1;
}
static int HasWords(const char *s) {
    int run = 0;
    for (; *s; s++) {
        const unsigned char c = (unsigned char)*s;
        if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c >= 128) { if (++run >= 2) return 1; }
        else run = 0;
    }
    return 0;
}

static const char *Utf8(int row) {
    const char *line = s_rows[row][RaceTx_Language()];
    return line && line[0] ? line : s_rows[row][0];
}
static const char *Cp(int row) {
    const int lang = RaceTx_Language();
    if (lang != s_cpLang) {
        for (int i = 0; i < RACETX_ROWS; i++) if (s_cp[i]) { free(s_cp[i]); s_cp[i] = NULL; }
        s_cpLang = lang;
    }
    if (!s_cp[row]) {
        const char *line = Utf8(row);
        const size_t size = strlen(line) + 1;      // (a line in the code page is never longer than in UTF-8)
        s_cp[row] = (char *)malloc(size);
        if (!s_cp[row]) return line;
        CopyUtf8ToCp850(s_cp[row], size, line);
    }
    return s_cp[row];
}

const char *RaceTx(const char *english) {
    if (!english || !english[0]) return "";
    const int row = Find(english);
    if (row >= 0) return Utf8(row);
    if (HasWords(english) && SaidOnce(english)) Log_Info("[tx] no row: \"%s\"", english);
    return english;
}
const char *RaceTxCp(const char *english) {
    if (!english || !english[0]) return "";
    const int row = Find(english);
    if (row >= 0) return Cp(row);
    if (HasWords(english) && SaidOnce(english)) Log_Info("[tx] no row: \"%s\"", english);
    return english;
}
const char *RaceTx_Line(const char *utf8) {
    if (!utf8 || !utf8[0]) return utf8;
    const int row = Find(utf8);
    if (row >= 0) return Utf8(row);
    if (s_watch && HasWords(utf8) && SaidOnce(utf8)) Log_Info("[tx] drawn: \"%s\"", utf8);
    return utf8;
}
const char *RaceTxCp_Line(const char *cp850) {
    if (!cp850 || !cp850[0]) return cp850;
    const int row = Find(cp850);
    if (row >= 0) return Cp(row);
    if (s_watch && HasWords(cp850) && SaidOnce(cp850)) Log_Info("[tx] drawn: \"%s\"", cp850);
    return cp850;
}
void RaceTx_Watch(int on) { s_watch = on; }

/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 * Popcorn in LBRA's languages: see POPTEXT.H. */
#include "POPTEXT.H"

#include <cstring>

namespace Popcorn {

namespace {

const uint32_t kHeader = 0x200;   // POPCORN.EXE's MZ header: the image starts after it

uint32_t Crc32(const uint8_t *p, size_t n) {
    uint32_t c = 0xFFFFFFFFu;
    for (size_t i = 0; i < n; i++) {
        c ^= p[i];
        for (int k = 0; k < 8; k++) c = (c >> 1) ^ (0xEDB88320u & (0u - (c & 1)));
    }
    return ~c;
}

}

bool Translate(std::vector<uint8_t> &exe, int lang) {
    if (lang < 0 || lang >= 6 || !kTextLanguages[lang].runs) return false;
    const TextLanguage &l = kTextLanguages[lang];
    for (int i = 0; i < l.count; i++) {
        const TextRun &r = l.runs[i];
        if (kHeader + r.at + r.len > exe.size() || Crc32(exe.data() + kHeader + r.at, r.len) != r.crc) return false;
    }
    const uint8_t *b = l.bytes;
    for (int i = 0; i < l.count; i++) {
        memcpy(exe.data() + kHeader + l.runs[i].at, b, l.runs[i].len);
        b += l.runs[i].len;
    }
    return true;
}

bool TranslateFont(const uint8_t *font, uint8_t *out, int lang) {
    if (lang != 5 || !font) return false;
    memcpy(out, font, 256 * 8);
    // ã and õ: the tilde's two rows over the letter's, whose top two rows are clear
    for (int k = 0; k < 2; k++) {
        const uint8_t letter = k ? 'o' : 'a', at = k ? 0x94 : 0x84;
        for (int r = 0; r < 8; r++) out[at * 8 + r] = font[letter * 8 + r];
        out[at * 8 + 0] = font['~' * 8 + 0];
        out[at * 8 + 1] = font['~' * 8 + 1];
    }
    return true;
}

}

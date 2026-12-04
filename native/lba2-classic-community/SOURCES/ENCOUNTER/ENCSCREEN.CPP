// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
// The Oric screen format turned into pixels: see ENCSCREEN.H.
#include "ENCSCREEN.H"

namespace Encounter {

const uint32_t kPalette[8] = { 0x000000, 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF };

static const uint16_t kHiresBase = 0xA000, kHiresChars = 0x9800, kTextBase = 0xBB80, kTextChars = 0xB400;

void Screen::Reset() {
    frames = 0;
    SetMode(0x1A & 7);
}

void Screen::SetMode(uint8_t m) {
    mode = m & 7;
    if (mode & 4) { vidAddr = kHiresBase; chBase = kHiresChars; }
    else          { vidAddr = kTextBase;  chBase = kTextChars; }
}

namespace {
// One scanline's attribute state; every line starts white on black, standard characters, no blink.
struct Line {
    uint8_t fg = 7, bg = 0, textAttrs = 0, blinkMask = 0x3F, chLine = 0;
    uint16_t chData = 0;
};

inline void Block(uint8_t *&out, const Line &l, bool inverse, int data) {
    const uint8_t fg = inverse ? (l.fg ^ 7) : l.fg, bg = inverse ? (l.bg ^ 7) : l.bg;
    for (int mask = 0x20; mask; mask >>= 1) *out++ = (data & mask) ? fg : bg;
}
}

void Screen::Render(const uint8_t *mem) {
    for (int y = 0; y < SCREEN_H; y++) {
        uint8_t *out = &pixels[y * SCREEN_W];
        const int cy = (y >> 3) * 40;
        Line l;
        l.chData = chBase;
        l.chLine = (uint8_t)(y & 7);

        bool hires;
        int rp;
        if (y < 200) {
            if (mode & 4) { hires = true;  rp = vidAddr + y * 40 - 1; }
            else          { hires = false; rp = vidAddr + cy - 1; }
        } else {
            hires = false;
            rp = kTextBase + cy - 1;       // the three rows under a HIRES picture: $BF68 = $BB80 + 25 rows
        }
        int bitmask = (frames & 0x10) ? 0x3F : l.blinkMask;

        for (int b = 0; b < 40; b++) {
            const uint8_t c = mem[(++rp) & 0xFFFF];
            if ((c & 0x60) == 0) {         // a serial attribute: takes effect here, shown as a paper-coloured block
                switch (c & 0x18) {
                case 0x00: l.fg = c & 7; break;
                case 0x08:
                    l.textAttrs = c & 7;
                    l.blinkMask = (c & 4) ? 0x00 : 0x3F;
                    l.chData = (uint16_t)(chBase + ((l.textAttrs & 1) ? 128 * 8 : 0));
                    l.chLine = (uint8_t)((l.textAttrs & 2) ? ((y >> 1) & 7) : (y & 7));
                    break;
                case 0x10: l.bg = c & 7; break;
                case 0x18:
                    SetMode(c & 7);
                    l.chData = (uint16_t)(chBase + ((l.textAttrs & 1) ? 128 * 8 : 0));
                    break;
                }
                Block(out, l, (c & 0x80) != 0, 0);
                if (y < 200) {
                    if (mode & 4) { hires = true;  rp = vidAddr + b + y * 40; }
                    else          { hires = false; rp = vidAddr + b + cy; }
                } else if (hires) {
                    hires = false;
                    rp = kTextBase + b + cy;
                }
                bitmask = (frames & 0x10) ? 0x3F : l.blinkMask;
            } else if (hires) {
                Block(out, l, (c & 0x80) != 0, c & bitmask);
            } else {
                const int ch = c & 0x7F;
                Block(out, l, (c & 0x80) != 0, mem[(l.chData + (ch << 3) + l.chLine) & 0xFFFF] & bitmask);
            }
        }
    }
    frames++;
}

}

// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
//
// The game draws into the same 64 KB memory layout it uses on the Oric (screen at $A000/$BB80, character sets at
// $9800/$B400), and this turns that screen into 240x224 pixels of the Oric's 8 colours, by the same rules the Oric's
// display chip follows: serial attributes (ink, paper, text style, video mode) that hold until the end of the line,
// bit 7 for inverse, the video mode carried from line to line and frame to frame, three text rows under a HIRES picture.
// Kept exact against Dbug's Oricutron (the reference he tests on), so his pictures look as he made them.
#pragma once
#include <stdint.h>

namespace Encounter {

enum { SCREEN_W = 240, SCREEN_H = 224 };

struct Screen {
    uint8_t  mode;       // video mode: bit 2 = HIRES, bit 1 = 50 Hz (the last mode attribute met)
    uint16_t vidAddr;    // where the rows are read from in that mode
    uint16_t chBase;     // character set in that mode
    uint32_t frames;     // frame counter, for blinking text
    uint8_t  pixels[SCREEN_W * SCREEN_H];   // colour indices 0-7

    void Reset();                       // as at power-up (TEXT, 50 Hz)
    void SetMode(uint8_t mode);         // what a video mode attribute does
    void Render(const uint8_t *mem);    // draw one frame from memory, then count it
};

// The Oric's colours as 0xRRGGBB, by index.
extern const uint32_t kPalette[8];

}

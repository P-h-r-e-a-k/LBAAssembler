/* ARCADE: the arcade's cabinets played full screen -- see ARCADE.H.
 *
 * Encounter HD (c) Mickael "Dbug" Pointier / Defence Force, his Oric game ported natively with his permission (the user, 2026-12-03:
 * "DBug's aware of our mod and he's happy for it to ship with Encounter"). His condition, the user quoting him: "As long as it's not a
 * shitty port like the Sinclair Spectrum port" -- so the cabinet shows his screen as the Oric draws it: 240 x 224 pixels in the
 * Oric's eight colours, at a whole number of screen pixels each (no smoothing, no stretching), at the Oric's 50 frames a second,
 * the keys passed through as the Oric's. His own credits are in his game; the bezel carries his name.
 *
 * The game's files are in the game's data, ENCOUNTER\: EN\, FR\ and NO\ (his programs, symbol maps, disk list) and files\ (his
 * pictures, fonts and music, shared). LBA2's French gets his French; every other language his English.
 * Keys: the letters as the player's own keyboard has them, the digits by their place, Space, Return (the keypad's Enter too),
 * Backspace and Delete (his DEL), Esc (his ESC), the arrows, Shift and Ctrl. F10 steps away from the machine. A key held as the
 * cabinet opens (the Action key that opened it) reaches the game only once it has been let go. */
#include "C_EXTERN.H"
#include "AMBIANCE.H" // FadeToBlack: the scene faded back in after the cabinet
#include "ARCADE.H"
#include "ARCGAMES/ARCGAME.H"
#include "RACETX.H"   // (the bezel's words: capitals with no accents, the bezel's letters having none)
#include "CONTROL.H"
#include "DIRECTORIES.H"
#include "ENCOUNTER/ENCAPI.H"
#include "FOCUS_PAUSE.H" // FocusPause_Stopped: the window in the background
#include "INPUT.H"
#include "MUSIC.H"

#include <AIL/PCM_PULL.H>
#include <AIL/SAMPLE.H>

#include <FILEIO/SAVEPNG.H>
#include <GPU/GPURENDERER.H>
#include <PLATFORM/PLATFORM.H>
#include <SVGA/BOX.H>
#include <SVGA/DIRTYBOX.H>

#include <SVGA/SCREEN.H>
#include <SVGA/VIDEO.H>
#include <SYSTEM/KEYBOARD.H>
#include <SYSTEM/KEYBOARD_KEYS.H>
#include <SYSTEM/LOG.H>

#include <SYSTEM/TIMER.H>
#include <SYSTEM/WINDOW.H>

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern S32 Language;
extern void MyGetInput(void);
extern void ManageTime(void);

// The Oric's colours go into palette entries 1-7 while the cabinet is open (0 is black already); the bezel's own colours are
// taken from the rest of the palette
#define ARC_ORIC_FIRST 1

typedef struct { S32 scancode; U8 oric; } T_ARC_KEY;
static const T_ARC_KEY s_fixedKeys[] = {
    {K_SPACE, ENC_KEY_SPACE}, {K_ENTER, ENC_KEY_RETURN}, {K_NUMPAD_ENTER, ENC_KEY_RETURN}, {K_BACKSPACE, ENC_KEY_DEL},
    {K_SUPPR, ENC_KEY_DEL}, {K_ESC, ENC_KEY_ESC}, {K_UP, ENC_KEY_UP}, {K_DOWN, ENC_KEY_DOWN}, {K_LEFT, ENC_KEY_LEFT},
    {K_RIGHT, ENC_KEY_RIGHT}, {K_SHIFT_LEFT, ENC_KEY_LSHIFT}, {K_SHIFT_RIGHT, ENC_KEY_RSHIFT}, {K_CTRL_LEFT, ENC_KEY_LCTRL},
    {K_CTRL_RIGHT, ENC_KEY_LCTRL}, {K_NUMPAD_1, '1'}, {K_NUMPAD_2, '2'}, {K_NUMPAD_3, '3'}, {K_NUMPAD_4, '4'}, {K_NUMPAD_5, '5'},
    {K_NUMPAD_6, '6'}, {K_NUMPAD_7, '7'}, {K_NUMPAD_8, '8'}, {K_NUMPAD_9, '9'}, {K_NUMPAD_0, '0'}, {K_NUMPAD_PLUS, '+'},
    {K_NUMPAD_MOINS, '-'}, {K_NUMPAD_MUL, '*'}, {K_NUMPAD_DIV, '/'}, {K_NUMPAD_PERIOD, '.'},
};
// The keys read by what the player's keyboard prints on them: the letters, and the punctuation his keyboard has
static const S32 s_layoutKeys[] = {
    PLATFORM_SCANCODE_MINUS, PLATFORM_SCANCODE_EQUALS, PLATFORM_SCANCODE_LEFTBRACKET, PLATFORM_SCANCODE_RIGHTBRACKET,
    PLATFORM_SCANCODE_SEMICOLON, PLATFORM_SCANCODE_APOSTROPHE, PLATFORM_SCANCODE_COMMA, PLATFORM_SCANCODE_PERIOD,
    PLATFORM_SCANCODE_SLASH, PLATFORM_SCANCODE_BACKSLASH, PLATFORM_SCANCODE_NONUSHASH,
};

// The sound: his AY chip, played by his own player and effects natively (ENCAUDIO.CPP), pulled by the mixer as it needs it
#define ARC_AUDIO_RATE 44100

static volatile S32 s_audioPulled, s_audioPeak;   // (the log's: what the mixer took while the cabinet was open)
static FILE *s_audioTee;                          // (LBRA_ARCADE_PCM: a test keeps it, mono 16-bit at ARC_AUDIO_RATE)

static void ArcadeAudioFill(void *user, S16 *out, S32 samples) {
    (void)user;
    EncApi_Audio((short *)out, (int)samples, ARC_AUDIO_RATE);
    S32 peak = s_audioPeak;
    for (S32 i = 0; i < samples; i++) {
        const S32 v = out[i] < 0 ? -out[i] : out[i];
        if (v > peak) peak = v;
    }
    s_audioPeak = peak;
    s_audioPulled += samples;
    if (s_audioTee) fwrite(out, sizeof(S16), (size_t)samples, s_audioTee);
}

#define ARC_MAX_DOWN 16
static U8 s_heldAtOpen[PLATFORM_SCANCODE_COUNT];

// What the Oric sees for one of the player's keys (0: nothing)
static U8 OricKeyOf(S32 sc) {
    for (size_t i = 0; i < sizeof(s_fixedKeys) / sizeof(s_fixedKeys[0]); i++)
        if (s_fixedKeys[i].scancode == sc) return s_fixedKeys[i].oric;
    if (sc >= PLATFORM_SCANCODE_1 && sc <= PLATFORM_SCANCODE_9) return (U8)('1' + (sc - PLATFORM_SCANCODE_1));
    if (sc == PLATFORM_SCANCODE_0) return '0';
    int layout = (sc >= PLATFORM_SCANCODE_A && sc <= PLATFORM_SCANCODE_Z);
    for (size_t i = 0; !layout && i < sizeof(s_layoutKeys) / sizeof(s_layoutKeys[0]); i++) layout = s_layoutKeys[i] == sc;
    if (!layout) return 0;
    const U32 c = g_platform.input.keycode(sc, 0);
    if (c >= 'a' && c <= 'z') return (U8)(c - 'a' + 'A');
    // (his keyboard's punctuation, keyboard.s tab_ascii)
    if (c == ',' || c == '.' || c == '-' || c == '/' || c == '+' || c == '(' || c == ')' || c == '\'' || c == '*' || c == '&') return (U8)c;
    return 0;
}

static int ReadOricKeys(U8 *down) {
    int n = 0;
    for (S32 sc = 0; sc < PLATFORM_SCANCODE_COUNT; sc++) {
        const S32 held = CheckKey((U32)sc) != 0;
        if (!held) { s_heldAtOpen[sc] = 0; continue; }
        if (s_heldAtOpen[sc]) continue;              // (held since the cabinet opened: not until it has been let go)
        const U8 k = OricKeyOf(sc);
        if (!k || n >= ARC_MAX_DOWN) continue;
        int dup = 0;
        for (int i = 0; i < n; i++) dup |= down[i] == k;
        if (!dup) down[n++] = k;
    }
    return n;
}

// The nearest of the palette's colours, the Oric's entries left out
static U8 NearestOf(const U8 *pal, int r, int g, int b) {
    int best = 0, bestD = 0x7FFFFFFF;
    for (int i = 16; i < 256; i++) {
        const int dr = pal[i * 3] - r, dg = pal[i * 3 + 1] - g, db = pal[i * 3 + 2] - b;
        const int d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
        if (d < bestD) { bestD = d; best = i; }
    }
    return (U8)best;
}

// The bezel's labels in a small pixel font of its own (5 x 7), drawn at the picture's own pixel size, so they fit the bezel
// at any screen size and sit with the Oric's picture
static const U8 *PixGlyph(char c) {
    static const U8 letters[26][7] = {
        {0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11}, {0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E}, {0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E},
        {0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E}, {0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F}, {0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10},
        {0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F}, {0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11}, {0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E},
        {0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C}, {0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11}, {0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F},
        {0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11}, {0x11, 0x11, 0x19, 0x15, 0x13, 0x11, 0x11}, {0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E},
        {0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10}, {0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D}, {0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11},
        {0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E}, {0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04}, {0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E},
        {0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04}, {0x11, 0x11, 0x11, 0x15, 0x15, 0x15, 0x0A}, {0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11},
        {0x11, 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04}, {0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F},
    };
    static const U8 digits[10][7] = {
        {0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E}, {0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E}, {0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F},
        {0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E}, {0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02}, {0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E},
        {0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E}, {0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08}, {0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E},
        {0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C},
    };
    static const U8 colon[7] = {0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00}, dash[7] = {0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00};
    if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
    if (c >= 'A' && c <= 'Z') return letters[c - 'A'];
    if (c >= '0' && c <= '9') return digits[c - '0'];
    if (c == ':') return colon;
    if (c == '-') return dash;
    return NULL;
}
static S32 PixWidth(const char *t, S32 s) { return t[0] ? ((S32)strlen(t) * 6 - 1) * s : 0; }
static void PixText(S32 x, S32 y, const char *t, S32 s, U8 colour, U8 shadow) {
    for (int pass = 0; pass < 2; pass++) {
        const S32 off = pass ? 0 : s, c = pass ? colour : shadow;
        S32 cx = x + off;
        for (const char *p = t; *p; p++, cx += 6 * s) {
            const U8 *g = PixGlyph(*p);
            if (!g) continue;
            for (int r = 0; r < 7; r++)
                for (int b = 0; b < 5; b++)
                    if (g[r] & (0x10 >> b)) Box(cx + b * s, y + off + r * s, cx + b * s + s - 1, y + off + r * s + s - 1, c);
        }
    }
}

S32 Arcade_PlayEncounter(S32 frames, const char *shot) {
    if (!EncApi_IsOpen()) {
        char root[ADELINE_MAX_PATH];
        GetResPath(root, ADELINE_MAX_PATH, "ENCOUNTER");
        const char *lang = Language == 1 ? "FR" : "EN";
        // (his disk's save -- the cabinet's high scores, achievements, Monkey King's bests -- in the player's folder, for every game)
        char scores[ADELINE_MAX_PATH];
        GetCfgPath(scores, ADELINE_MAX_PATH, "ENCOUNTER.SAV");
        EncApi_SetScoreFile(scores);
        // (LBRA_ENCOUNTER_START: a test starts at another of his modules, LOADER_GAME_PROGRAM for the game itself)
        const int opened = EncApi_Open(root, lang, getenv("LBRA_ENCOUNTER_START"));
        if (!opened) {
            Log_Warn("[arcade] Encounter: its files are not in %s", root);
            return 0;
        }
        Log_Info("[arcade] Encounter %s (%s, %s)", opened == 2 ? "resumed at its prompt, as the save had it" : "started", root, lang);
    }

    // The palette: his eight colours in, the game's kept to put back
    static U8 palWas[768], pal[768];
    memcpy(palWas, PtrPal, 768);
    memcpy(pal, palWas, 768);
    for (int i = 1; i < 8; i++) {
        const unsigned int c = EncApi_Colour(i);
        pal[(ARC_ORIC_FIRST + i - 1) * 3 + 0] = (U8)(c >> 16);
        pal[(ARC_ORIC_FIRST + i - 1) * 3 + 1] = (U8)(c >> 8);
        pal[(ARC_ORIC_FIRST + i - 1) * 3 + 2] = (U8)c;
    }
    pal[0] = pal[1] = pal[2] = 0;
    const U8 cabinet = NearestOf(palWas, 26, 24, 30), rimLight = NearestOf(palWas, 92, 88, 104), rimDark = NearestOf(palWas, 8, 8, 10),
             glass = NearestOf(palWas, 4, 4, 6), marquee = NearestOf(palWas, 255, 196, 64), credit = NearestOf(palWas, 220, 220, 228),
             hint = NearestOf(palWas, 150, 150, 160);
    Palette(pal);

    S32 wasOpaque[4];
    GpuRenderer_GetOverlayOpaqueRect(&wasOpaque[0], &wasOpaque[1], &wasOpaque[2], &wasOpaque[3]);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);

    // The layout: the biggest whole number of pixels a pixel that fits, the picture in the middle
    const S32 W = (S32)ModeDesiredX, H = (S32)ModeDesiredY;
    S32 scale = W / ENC_W < H / ENC_H ? W / ENC_W : H / ENC_H;
    if (scale < 1) scale = 1;
    const S32 pw = ENC_W * scale, ph = ENC_H * scale, px = (W - pw) / 2, py = (H - ph) / 2;

    MyGetInput();
    for (S32 sc = 0; sc < PLATFORM_SCANCODE_COUNT; sc++) s_heldAtOpen[sc] = CheckKey((U32)sc) != 0;

    Log_Info("[arcade] Encounter on the screen: %dx%d at %d (%d,%d)", (int)pw, (int)ph, (int)scale, (int)px, (int)py);

    // The scene's sounds and music hold while he plays; his sound at the game's sample volume
    PauseSamples();
    PauseMusic(FALSE);
    s_audioPulled = s_audioPeak = 0;
    const char *tee = getenv("LBRA_ARCADE_PCM");
    s_audioTee = tee && tee[0] ? fopen(tee, "ab") : NULL;
    void *sound = StartPcmPull(ARC_AUDIO_RATE, ArcadeAudioFill, NULL);
    if (sound) {
        PcmPullGain(sound, (float)SampleVolume / 127.0f);
        PcmPullResume(sound);
    } else
        Log_Info("[arcade] Encounter plays without sound (no sound device)");
    S32 soundOn = 1;
    const U32 start = TimerRefHR;
    S32 done = 0, ran = 0, f10Was = CheckKey(K_F10) != 0;
    for (;;) {
        ManageTime();
        MyGetInput();
        // (the window out of focus, the game set to pause there: the engine's own sound pauses, and the game's clock stands
        // still, where the chip would hold its last note; a test keeping the sound -- LBRA_ARCADE_PCM, its window never
        // focused -- hears it all)
        const S32 soundWanted = (!FocusPause_Stopped() || s_audioTee) ? 1 : 0;
        if (sound && soundOn != soundWanted) {
            soundOn = soundWanted;
            if (soundOn) PcmPullResume(sound);
            else PcmPullPause(sound);
        }
        // (F10 going down: the key held now and not on the poll before -- a held key is what the test harness can give too)
        const S32 f10 = CheckKey(K_F10) != 0;
        if (f10 && !f10Was) break;
        f10Was = f10;
        U8 down[ARC_MAX_DOWN];
        const int n = ReadOricKeys(down);
        EncApi_Keys(down, n);
        // (the Oric's 50 frames a second -- 19.972 ms each, his timer's -- caught up, four at most at once)
        const S32 due = (S32)((U32)(TimerRefHR - start) * 1000u / 19972u);
        if (due - done > 4) done = due - 4;
        while (done < due) {
            EncApi_Frame();
            EncApi_KeepProgress();
            done++;
            ran++;
        }

        // The bezel round the picture, the picture, and his name above it when there is room
        Box(0, 0, W - 1, H - 1, cabinet);
        Box(px - 6, py - 6, px + pw + 5, py + ph + 5, rimLight);
        Box(px - 4, py - 4, px + pw + 5, py + ph + 5, rimDark);
        Box(px - 4, py - 4, px + pw + 3, py + ph + 3, glass);
        const U8 *pix = EncApi_Pixels();
        if (pix) {
            for (S32 y = 0; y < ph; y++) {
                U8 *out = (U8 *)Log + TabOffLine[py + y] + px;
                const U8 *in = pix + (y / scale) * ENC_W;
                for (S32 x = 0; x < ENC_W; x++) {
                    const U8 c = in[x] ? (U8)(ARC_ORIC_FIRST + in[x] - 1) : 0;
                    for (S32 k = 0; k < scale; k++) *out++ = c;
                }
            }
        }
        // His name and the way out: above and below the picture when there is room, else down its sides -- the title down the
        // left in the bezel's own letters, his name under it, the key on the right
        const S32 ls = scale;                                  // (the labels' pixels the picture's size)
        if (py >= 4 * 9 * ls) {
            PixText((W - PixWidth("ENCOUNTER HD", 2 * ls)) / 2, py / 2 - 16 * ls, "ENCOUNTER HD", 2 * ls, marquee, rimDark);
            PixText((W - PixWidth("BY DBUG - DEFENCE FORCE", ls)) / 2, py / 2 + 2 * ls, "BY DBUG - DEFENCE FORCE", ls, credit, rimDark);
            PixText((W - PixWidth(RaceTx("F10: STEP AWAY"), ls)) / 2, py + ph + (H - py - ph - 7 * ls) / 2, RaceTx("F10: STEP AWAY"), ls, hint, rimDark);
        } else if (px >= 6 * 6 * ls) {
            const char *title = "ENCOUNTER";
            const S32 lx = (px - 6 - 5 * ls) / 2;
            S32 ty = py + 8 * ls;
            for (const char *t = title; *t; t++, ty += 9 * ls) {
                const char one[2] = {*t, 0};
                PixText(lx, ty, one, ls, marquee, rimDark);
            }
            PixText((px - 6 - PixWidth("HD", ls)) / 2, ty + 2 * ls, "HD", ls, marquee, rimDark);
            PixText((px - 6 - PixWidth("BY", ls)) / 2, py + ph - 24 * ls, "BY", ls, credit, rimDark);
            PixText((px - 6 - PixWidth("DBUG", ls)) / 2, py + ph - 14 * ls, "DBUG", ls, credit, rimDark);
            const S32 rx = px + pw + 6, rw = W - rx;
            PixText(rx + (rw - PixWidth("F10", ls)) / 2, py + ph - 24 * ls, "F10", ls, hint, rimDark);
            PixText(rx + (rw - PixWidth(RaceTx("LEAVE"), ls)) / 2, py + ph - 14 * ls, RaceTx("LEAVE"), ls, hint, rimDark);
        }
        if (frames > 0 && ran >= frames) {
            if (shot && shot[0]) {
                if (GpuRenderer_IsActive()) Control_ScreenshotTo(shot);
                else SavePNG((char *)shot, Log, W, H, pal);
            }
            break;
        }
        BoxStaticAdd(0, 0, W - 1, H - 1);
        BoxUpdate();
        if (EncApi_Module() < 0 && ran > 50) break;     // (the game's thread is over)
    }

    StopPcmPull(sound);
    if (s_audioTee) {
        fclose(s_audioTee);
        s_audioTee = NULL;
    }
    ResumeMusic(FALSE);
    ResumeSamples();

    Box(0, 0, W - 1, H - 1, 0);
    Palette(palWas);
    GpuRenderer_SetOverlayOpaqueRect(wasOpaque[0], wasOpaque[1], wasOpaque[2], wasOpaque[3]);
    FirstTime = AFF_ALL_FLIP;
    Log_Info("[arcade] Encounter left after %d frames (its sound: %d samples, peak %d, at %d/127; progress %s)", (int)ran,
             (int)s_audioPulled, (int)s_audioPeak, (int)SampleVolume, EncApi_HasProgress() ? "kept" : "none");
    return 1;
}

// ---- the arcade's own games (ARCGAMES): the maze, the shooter, the mine game ------------------------------------------------------
// Each draws a picture of its own size in its own palette at 60 frames a second; the cabinet shows it at a whole number of screen
// pixels a pixel in the bezel, its name above and the way out below. The buttons: the player's own moves (the game's bindings, the
// gamepad's too) and the arrows; fire is the action keys (Space, Alt, W, Ctrl) or Enter; start is Enter. A key held as the cabinet
// opens (the Action that opened it) counts only once it has been let go.

static void ArcGameAudioFill(void *user, S16 *out, S32 samples) {
    (void)user;
    ArcGame_Audio((short *)out, (int)samples, ARC_AUDIO_RATE);
    S32 peak = s_audioPeak;
    for (S32 i = 0; i < samples; i++) {
        const S32 v = out[i] < 0 ? -out[i] : out[i];
        if (v > peak) peak = v;
    }
    s_audioPeak = peak;
    s_audioPulled += samples;
    if (s_audioTee) fwrite(out, sizeof(S16), (size_t)samples, s_audioTee);
}

static U32 ArcButtonsNow(void) {
    U32 b = 0;
    if ((Input & I_UP) || CheckKey(K_UP)) b |= ARC_BTN_UP;
    if ((Input & I_DOWN) || CheckKey(K_DOWN)) b |= ARC_BTN_DOWN;
    if ((Input & I_LEFT) || CheckKey(K_LEFT)) b |= ARC_BTN_LEFT;
    if ((Input & I_RIGHT) || CheckKey(K_RIGHT)) b |= ARC_BTN_RIGHT;
    if ((Input & (I_ACTION_M | I_ACTION_ALWAYS | I_THROW | I_COMPORTEMENT)) || CheckKey(K_SPACE) || CheckKey(K_CTRL_LEFT) ||
        CheckKey(K_CTRL_RIGHT))
        b |= ARC_BTN_FIRE;
    if ((Input & I_RETURN) || CheckKey(K_ENTER) || CheckKey(K_NUMPAD_ENTER)) b |= ARC_BTN_START | ARC_BTN_FIRE;
    return b;
}

// (a test's buttons: LBRA_ARCADE_INPUT names a file of lines "<frame> <buttons>" -- UP DOWN LEFT RIGHT FIRE START, or - -- each held
// from its frame on, as the games' own test program reads them)
#define ARC_SCRIPT_MAX 512
static S32 s_scriptAt[ARC_SCRIPT_MAX];
static U32 s_scriptButtons[ARC_SCRIPT_MAX];
static S32 s_scriptCount;

static void ArcReadScript(void) {
    s_scriptCount = 0;
    const char *path = getenv("LBRA_ARCADE_INPUT");
    FILE *f = path && path[0] ? fopen(path, "r") : NULL;
    if (!f) return;
    char line[256];
    while (s_scriptCount < ARC_SCRIPT_MAX && fgets(line, sizeof line, f)) {
        char *p = line;
        if (*p == '#' || *p < '0' || *p > '9') continue;
        const S32 at = (S32)strtol(p, &p, 10);
        U32 b = 0;
        for (char *t = strtok(p, " \t\r\n"); t && *t != '#'; t = strtok(NULL, " \t\r\n")) {
            if (!strcmp(t, "UP")) b |= ARC_BTN_UP;
            else if (!strcmp(t, "DOWN")) b |= ARC_BTN_DOWN;
            else if (!strcmp(t, "LEFT")) b |= ARC_BTN_LEFT;
            else if (!strcmp(t, "RIGHT")) b |= ARC_BTN_RIGHT;
            else if (!strcmp(t, "FIRE")) b |= ARC_BTN_FIRE;
            else if (!strcmp(t, "START")) b |= ARC_BTN_START;
        }
        s_scriptAt[s_scriptCount] = at;
        s_scriptButtons[s_scriptCount++] = b;
    }
    fclose(f);
}

S32 Arcade_PlayGame(S32 game, S32 frames, const char *shot) {
    char root[ADELINE_MAX_PATH], scores[ADELINE_MAX_PATH];
    GetResPath(root, ADELINE_MAX_PATH, "ARCADE");
    GetCfgPath(scores, ADELINE_MAX_PATH, "ARCADE.SAV");
    if (!ArcGame_Open((int)game, root, scores, (int)Language)) {
        Log_Warn("[arcade] game %d: its files are not in %s", (int)game, root);
        return 0;
    }
    const S32 gw = (S32)ArcGame_Width(), gh = (S32)ArcGame_Height();
    Log_Info("[arcade] %s started (%dx%d, %s)", ArcGame_Title(), (int)gw, (int)gh, root);

    // The game's palette, the scene's kept to put back; the bezel's colours from the game's
    static U8 palWas[768], pal[768];
    memcpy(palWas, PtrPal, 768);
    memcpy(pal, ArcGame_Palette(), 768);
    pal[0] = pal[1] = pal[2] = 0;
    const U8 cabinet = NearestOf(pal, 26, 24, 30), rimLight = NearestOf(pal, 92, 88, 104), rimDark = NearestOf(pal, 8, 8, 10),
             glass = NearestOf(pal, 4, 4, 6), marquee = NearestOf(pal, 255, 196, 64), credit = NearestOf(pal, 220, 220, 228),
             hint = NearestOf(pal, 150, 150, 160);
    Palette(pal);

    S32 wasOpaque[4];
    GpuRenderer_GetOverlayOpaqueRect(&wasOpaque[0], &wasOpaque[1], &wasOpaque[2], &wasOpaque[3]);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);

    const S32 W = (S32)ModeDesiredX, H = (S32)ModeDesiredY;
    S32 scale = W / gw < H / gh ? W / gw : H / gh;
    if (scale < 1) scale = 1;
    const S32 pw = gw * scale, ph = gh * scale, px = (W - pw) / 2, py = (H - ph) / 2;

    MyGetInput();
    U32 heldAtOpen = ArcButtonsNow();
    ArcReadScript();

    PauseSamples();
    PauseMusic(FALSE);
    s_audioPulled = s_audioPeak = 0;
    const char *tee = getenv("LBRA_ARCADE_PCM");
    s_audioTee = tee && tee[0] ? fopen(tee, "ab") : NULL;
    void *sound = StartPcmPull(ARC_AUDIO_RATE, ArcGameAudioFill, NULL);
    if (sound) {
        PcmPullGain(sound, (float)SampleVolume / 127.0f);
        PcmPullResume(sound);
    } else
        Log_Info("[arcade] %s plays without sound (no sound device)", ArcGame_Title());
    S32 soundOn = 1, nextScript = 0;
    U32 scripted = 0;
    const U32 start = TimerRefHR;
    S32 done = 0, ran = 0, f10Was = CheckKey(K_F10) != 0;
    // (LBRA_ARCADE_SHOTS: a test's pictures along the way, "<frame>,<frame>,...", each <shot>_<frame>.png)
    const char *shotsAt = getenv("LBRA_ARCADE_SHOTS");
    for (;;) {
        ManageTime();
        MyGetInput();
        const S32 soundWanted = (!FocusPause_Stopped() || s_audioTee) ? 1 : 0;
        if (sound && soundOn != soundWanted) {
            soundOn = soundWanted;
            if (soundOn) PcmPullResume(sound);
            else PcmPullPause(sound);
        }
        const S32 f10 = CheckKey(K_F10) != 0;
        if (f10 && !f10Was) break;
        f10Was = f10;
        U32 buttons = ArcButtonsNow();
        heldAtOpen &= buttons;
        buttons &= ~heldAtOpen;
        const S32 due = frames > 0 ? ran + 1 : (S32)((U32)(TimerRefHR - start) * ARC_RATE / 1000u);
        if (due - done > 4) done = due - 4;
        while (done < due) {
            while (nextScript < s_scriptCount && s_scriptAt[nextScript] <= ran) scripted = s_scriptButtons[nextScript++];
            ArcGame_Frame((unsigned)(buttons | scripted));
            done++;
            ran++;
            if (shot && shot[0] && shotsAt) {
                char key[16];
                snprintf(key, sizeof key, "%d", (int)ran);
                const char *hit = strstr(shotsAt, key);
                const size_t kl = strlen(key);
                if (hit && (hit == shotsAt || hit[-1] == ',') && (hit[kl] == 0 || hit[kl] == ',')) {
                    char path[ADELINE_MAX_PATH];
                    snprintf(path, sizeof path, "%.*s_%d.png", (int)(strlen(shot) > 4 ? strlen(shot) - 4 : strlen(shot)), shot, (int)ran);
                    // (the game's own picture, gw wide: SavePNG reads rows the screen's width apart)
                    static U8 rgb[256 * 320 * 3];
                    const U8 *src = ArcGame_Pixels();
                    for (S32 i = 0; src && i < gw * gh && i < 256 * 320; i++)
                        for (S32 c = 0; c < 3; c++) rgb[i * 3 + c] = pal[src[i] * 3 + c];
                    if (src && gw * gh <= 256 * 320) SaveRgbPNG(path, rgb, gw, gh);
                }
            }
        }

        Box(0, 0, W - 1, H - 1, cabinet);
        Box(px - 6, py - 6, px + pw + 5, py + ph + 5, rimLight);
        Box(px - 4, py - 4, px + pw + 5, py + ph + 5, rimDark);
        Box(px - 4, py - 4, px + pw + 3, py + ph + 3, glass);
        const U8 *pix = (const U8 *)ArcGame_Pixels();
        if (pix)
            for (S32 y = 0; y < ph; y++) {
                U8 *out = (U8 *)Log + TabOffLine[py + y] + px;
                const U8 *in = pix + (y / scale) * gw;
                for (S32 x = 0; x < gw; x++) {
                    const U8 c = in[x];
                    for (S32 k = 0; k < scale; k++) *out++ = c;
                }
            }
        // The game's name and the way out: down the sides when the picture is tall (it is: the games stand upright), else above and
        // below it
        const S32 ls = scale > 1 ? scale / 2 + 1 : 1, side = px - 6;
        const char *title = ArcGame_Title(), *byline = RaceTx(ArcGame_Byline());
        if (side >= 14 * 6 * ls) {
            PixText((side - PixWidth(title, ls)) / 2, py + 12 * ls, title, ls, marquee, rimDark);
            PixText((side - PixWidth(byline, ls > 1 ? ls - 1 : 1)) / 2, py + 24 * ls, byline, ls > 1 ? ls - 1 : 1, credit, rimDark);
            const S32 rx = px + pw + 6, rw = W - rx;
            // (the keys that always work, whatever the player has bound: the arrows, Space, Enter)
            static const char *const keys[] = {"ARROWS: MOVE", "SPACE: FIRE", "ENTER: START"};
            for (S32 k = 0; k < 3; k++)
                PixText(rx + (rw - PixWidth(RaceTx(keys[k]), ls)) / 2, py + 12 * ls + k * 10 * ls, RaceTx(keys[k]), ls, credit, rimDark);
            PixText(rx + (rw - PixWidth(RaceTx("F10: STEP AWAY"), ls)) / 2, py + ph - 14 * ls, RaceTx("F10: STEP AWAY"), ls, hint, rimDark);
        } else if (py >= 3 * 9 * ls) {
            PixText((W - PixWidth(title, ls)) / 2, py / 2 - 8 * ls, title, ls, marquee, rimDark);
            PixText((W - PixWidth(RaceTx("F10: STEP AWAY"), ls)) / 2, py + ph + (H - py - ph - 7 * ls) / 2, RaceTx("F10: STEP AWAY"), ls, hint, rimDark);
        }
        if (frames > 0 && ran >= frames) {
            if (shot && shot[0]) {
                if (GpuRenderer_IsActive()) Control_ScreenshotTo(shot);
                else SavePNG((char *)shot, Log, W, H, pal);
            }
            break;
        }
        BoxStaticAdd(0, 0, W - 1, H - 1);
        BoxUpdate();
    }

    StopPcmPull(sound);
    if (s_audioTee) {
        fclose(s_audioTee);
        s_audioTee = NULL;
    }
    Log_Info("[arcade] %s left after %d frames (its sound: %d samples, peak %d, at %d/127)", ArcGame_Title(), (int)ran,
             (int)s_audioPulled, (int)s_audioPeak, (int)SampleVolume);
    ArcGame_Close();
    ResumeMusic(FALSE);
    ResumeSamples();

    Box(0, 0, W - 1, H - 1, 0);
    Palette(palWas);
    GpuRenderer_SetOverlayOpaqueRect(wasOpaque[0], wasOpaque[1], wasOpaque[2], wasOpaque[3]);
    FirstTime = AFF_ALL_FLIP;
    return 1;
}

// ---- the player's progress in Encounter, beside each save ----------------------------------------------------------------
// <save>.ENC next to <save>.LBA (the extension replaced: the save menus list every name holding ".LBA")
static void ProgressPathOf(char *out, S32 size, const char *save) {
    snprintf(out, (size_t)size, "%s", save);
    char *dot = strrchr(out, '.');
    const char *slash = strrchr(out, '/'), *back = strrchr(out, '\\');
    if (back > slash) slash = back;
    if (dot && (!slash || dot > slash)) *dot = '\0';
    const size_t len = strlen(out);
    snprintf(out + len, (size_t)size - len, ".ENC");
}

void Arcade_NewGame(void) { EncApi_ForgetProgress(); }

void Arcade_GameSaved(const char *save) {
    char path[ADELINE_MAX_PATH];
    ProgressPathOf(path, ADELINE_MAX_PATH, save);
    if (EncApi_SaveProgress(path)) Log_Debug("[arcade] Encounter's progress saved: %s", path);
}

void Arcade_GameLoaded(const char *save) {
    char path[ADELINE_MAX_PATH];
    ProgressPathOf(path, ADELINE_MAX_PATH, save);
    if (EncApi_LoadProgress(path)) Log_Info("[arcade] Encounter's progress loaded: %s", path);
}

void Arcade_SaveDeleted(const char *save) {
    char path[ADELINE_MAX_PATH];
    ProgressPathOf(path, ADELINE_MAX_PATH, save);
    remove(path);
}

// A cabinet asked for by its scene's script: Twinsen's Action at it sets game variable ARCADE_VAR to the game's number (1, Encounter);
// the game played, the variable back to 0 and the scene faded back in. The game time stands still while he plays.
void Arcade_Frame(void) {
    const S32 game = ListVarGame[ARCADE_VAR];
    if (game != 1 && (game < ARC_GAME_FIRST || game > ARC_GAME_LAST)) return;
    ListVarGame[ARCADE_VAR] = 0;
    Log_Info("[arcade] the cabinet's game %d asked for (game variable %d)", (int)game, ARCADE_VAR);
    SaveTimer();
    if (game == 1) Arcade_PlayEncounter(0, NULL);
    else Arcade_PlayGame(game, 0, NULL);
    // (F10 let go before the scene has the keys again)
    for (int i = 0; i < 200; i++) {
        ManageTime();
        MyGetInput();
        if (!CheckKey(K_F10)) break;
    }
    RestoreTimer();
    FadeToBlack(PtrPalNormal);
    FlagFade = TRUE;
}

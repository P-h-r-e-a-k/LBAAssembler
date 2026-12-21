/* POPTERM: Popcorn on the terminal in Otringal's control tower -- see POPTERM.H.
 *
 * Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), re-released in 1997 with its speed fixed, was to be
 * LBA2's hidden game: the life script's LM_POPCORN still stands in the retail scene 85 (the tower's entrance, Twinsen's Action
 * at its computer terminal), its call to "pop\popcorn.exe" commented out in GERELIFE.CPP and the program left on the CD in
 * UNSUPP\POPCORN. Here the program runs again where it was meant to, natively: POPCORN/ is the original's code translated
 * routine by routine (the port's own library, checked against the original event by event), with no emulator.
 *
 * The program's files are in the game's data, POPCORN\: POPCORN.EXE (the 1997 version, no other) and POPCORN.HSC, the
 * high-score table it starts from. The player's table is kept in the player's folder, POPCORN.HSC, for every game.
 * The screen is the CGA's as a 1997 monitor showed it: the 320 x 200 picture filling a 4:3 screen, whatever the engine's.
 * Keys: the PC's keyboard by the keys' places (the program's J, K and Space are where they always were), the letters as the
 * player's own keyboard prints them; the mouse moves its bat as the DOS mouse driver would. It leaves as it always did:
 * Esc at its menu. */
#include "C_EXTERN.H"
#include "AMBIANCE.H" // FadeToBlack: the scene faded back in after the terminal
#include "CONTROL.H"
#include "DIRECTORIES.H"
#include "FOCUS_PAUSE.H" // FocusPause_Stopped: the window in the background
#include "INPUT.H"
#include "MOUSE_CAPTURE.H"
#include "MUSIC.H"
#include "POPCORN/POPAPI.H"
#include "POPTERM.H"
#include "RACEMOD.H" // RaceMod_Achieve: the achievement for finding it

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
#include <SYSTEM/MOUSE.H>
#include <SYSTEM/TIMER.H>
#include <SYSTEM/WINDOW.H>

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern void MyGetInput(void);
extern void ManageTime(void);
extern U8 Font8x8[]; // (LIB386 AFFSTR.CPP: the PC's own 8 x 8 characters, for the program's text screens)

#define POP_AUDIO_RATE 44100

// The PC keyboard's keys by their places: the XT scancode each of the player's keys sends (the arrows as the keypad's, as an
// XT keyboard's were)
typedef struct { S32 sc; U8 xt; } T_POP_KEY;
static const T_POP_KEY s_keys[] = {
    {PLATFORM_SCANCODE_ESCAPE, 0x01}, {PLATFORM_SCANCODE_1, 0x02}, {PLATFORM_SCANCODE_2, 0x03}, {PLATFORM_SCANCODE_3, 0x04},
    {PLATFORM_SCANCODE_4, 0x05}, {PLATFORM_SCANCODE_5, 0x06}, {PLATFORM_SCANCODE_6, 0x07}, {PLATFORM_SCANCODE_7, 0x08},
    {PLATFORM_SCANCODE_8, 0x09}, {PLATFORM_SCANCODE_9, 0x0A}, {PLATFORM_SCANCODE_0, 0x0B}, {PLATFORM_SCANCODE_MINUS, 0x0C},
    {PLATFORM_SCANCODE_EQUALS, 0x0D}, {PLATFORM_SCANCODE_BACKSPACE, 0x0E}, {PLATFORM_SCANCODE_TAB, 0x0F},
    {PLATFORM_SCANCODE_Q, 0x10}, {PLATFORM_SCANCODE_W, 0x11}, {PLATFORM_SCANCODE_E, 0x12}, {PLATFORM_SCANCODE_R, 0x13},
    {PLATFORM_SCANCODE_T, 0x14}, {PLATFORM_SCANCODE_Y, 0x15}, {PLATFORM_SCANCODE_U, 0x16}, {PLATFORM_SCANCODE_I, 0x17},
    {PLATFORM_SCANCODE_O, 0x18}, {PLATFORM_SCANCODE_P, 0x19}, {PLATFORM_SCANCODE_LEFTBRACKET, 0x1A},
    {PLATFORM_SCANCODE_RIGHTBRACKET, 0x1B}, {PLATFORM_SCANCODE_RETURN, 0x1C}, {PLATFORM_SCANCODE_KP_ENTER, 0x1C},
    {PLATFORM_SCANCODE_LCTRL, 0x1D}, {PLATFORM_SCANCODE_RCTRL, 0x1D}, {PLATFORM_SCANCODE_A, 0x1E}, {PLATFORM_SCANCODE_S, 0x1F},
    {PLATFORM_SCANCODE_D, 0x20}, {PLATFORM_SCANCODE_F, 0x21}, {PLATFORM_SCANCODE_G, 0x22}, {PLATFORM_SCANCODE_H, 0x23},
    {PLATFORM_SCANCODE_J, 0x24}, {PLATFORM_SCANCODE_K, 0x25}, {PLATFORM_SCANCODE_L, 0x26}, {PLATFORM_SCANCODE_SEMICOLON, 0x27},
    {PLATFORM_SCANCODE_APOSTROPHE, 0x28}, {PLATFORM_SCANCODE_GRAVE, 0x29}, {PLATFORM_SCANCODE_LSHIFT, 0x2A},
    {PLATFORM_SCANCODE_BACKSLASH, 0x2B}, {PLATFORM_SCANCODE_NONUSHASH, 0x2B}, {PLATFORM_SCANCODE_Z, 0x2C},
    {PLATFORM_SCANCODE_X, 0x2D}, {PLATFORM_SCANCODE_C, 0x2E}, {PLATFORM_SCANCODE_V, 0x2F}, {PLATFORM_SCANCODE_B, 0x30},
    {PLATFORM_SCANCODE_N, 0x31}, {PLATFORM_SCANCODE_M, 0x32}, {PLATFORM_SCANCODE_COMMA, 0x33}, {PLATFORM_SCANCODE_PERIOD, 0x34},
    {PLATFORM_SCANCODE_SLASH, 0x35}, {PLATFORM_SCANCODE_RSHIFT, 0x36}, {PLATFORM_SCANCODE_KP_MULTIPLY, 0x37},
    {PLATFORM_SCANCODE_LALT, 0x38}, {PLATFORM_SCANCODE_RALT, 0x38}, {PLATFORM_SCANCODE_SPACE, 0x39},
    {PLATFORM_SCANCODE_CAPSLOCK, 0x3A}, {PLATFORM_SCANCODE_F1, 0x3B}, {PLATFORM_SCANCODE_F2, 0x3C}, {PLATFORM_SCANCODE_F3, 0x3D},
    {PLATFORM_SCANCODE_F4, 0x3E}, {PLATFORM_SCANCODE_F5, 0x3F}, {PLATFORM_SCANCODE_F6, 0x40}, {PLATFORM_SCANCODE_F7, 0x41},
    {PLATFORM_SCANCODE_F8, 0x42}, {PLATFORM_SCANCODE_F9, 0x43}, {PLATFORM_SCANCODE_F10, 0x44}, {PLATFORM_SCANCODE_KP_7, 0x47},
    {PLATFORM_SCANCODE_HOME, 0x47}, {PLATFORM_SCANCODE_KP_8, 0x48}, {PLATFORM_SCANCODE_UP, 0x48}, {PLATFORM_SCANCODE_KP_9, 0x49},
    {PLATFORM_SCANCODE_PAGEUP, 0x49}, {PLATFORM_SCANCODE_KP_MINUS, 0x4A}, {PLATFORM_SCANCODE_KP_4, 0x4B},
    {PLATFORM_SCANCODE_LEFT, 0x4B}, {PLATFORM_SCANCODE_KP_5, 0x4C}, {PLATFORM_SCANCODE_KP_6, 0x4D}, {PLATFORM_SCANCODE_RIGHT, 0x4D},
    {PLATFORM_SCANCODE_KP_PLUS, 0x4E}, {PLATFORM_SCANCODE_KP_1, 0x4F}, {PLATFORM_SCANCODE_END, 0x4F}, {PLATFORM_SCANCODE_KP_2, 0x50},
    {PLATFORM_SCANCODE_DOWN, 0x50}, {PLATFORM_SCANCODE_KP_3, 0x51}, {PLATFORM_SCANCODE_PAGEDOWN, 0x51},
    {PLATFORM_SCANCODE_KP_0, 0x52}, {PLATFORM_SCANCODE_INSERT, 0x52}, {PLATFORM_SCANCODE_KP_PERIOD, 0x53},
    {PLATFORM_SCANCODE_DELETE, 0x53}, {PLATFORM_SCANCODE_F11, 0x57}, {PLATFORM_SCANCODE_F12, 0x58},
};
#define POP_KEY_COUNT ((S32)(sizeof(s_keys) / sizeof(s_keys[0])))
static U8 s_keyDown[POP_KEY_COUNT];

// The character the PC's BIOS would give for a key, as the player's keyboard prints it (the keys with none: 0)
static int AsciiOf(S32 sc, U8 xt) {
    switch (xt) {
    case 0x01: return 0x1B;
    case 0x0E: return 0x08;
    case 0x0F: return 0x09;
    case 0x1C: return 0x0D;
    case 0x39: return 0x20;
    default: break;
    }
    if (xt >= 0x3B || xt == 0x1D || xt == 0x2A || xt == 0x36 || xt == 0x38 || xt == 0x3A) return 0;
    const U16 mods = g_platform.input.modifiers();
    if (mods & (PLATFORM_KMOD_CTRL | PLATFORM_KMOD_ALT)) return 0;
    const U32 c = g_platform.input.keycode(sc, (U16)(mods & PLATFORM_KMOD_SHIFT));
    return c >= 0x20 && c < 0x7F ? (int)c : 0;
}

// The sound: the PC speaker, from the program's port writes (POPAPI.CPP), pulled by the mixer as it needs it
static volatile S32 s_audioPulled, s_audioPeak;
static FILE *s_audioTee; // (LBRA_POPCORN_PCM: a test keeps it, mono 16-bit at POP_AUDIO_RATE)

static void PopAudioFill(void *user, S16 *out, S32 samples) {
    (void)user;
    PopApi_Audio((short *)out, (int)samples, POP_AUDIO_RATE);
    S32 peak = s_audioPeak;
    for (S32 i = 0; i < samples; i++) {
        const S32 v = out[i] < 0 ? -out[i] : out[i];
        if (v > peak) peak = v;
    }
    s_audioPeak = peak;
    s_audioPulled += samples;
    if (s_audioTee) fwrite(out, sizeof(S16), (size_t)samples, s_audioTee);
}

// (a test's pictures: the screen as the program left it at <ms>, <shot>_<ms>.png)
static void SaveShot(const char *shot, S32 ms, S32 W, S32 H, const U8 *pal) {
    char path[ADELINE_MAX_PATH];
    if (ms >= 0)
        snprintf(path, sizeof path, "%.*s_%d.png", (int)(strlen(shot) > 4 ? strlen(shot) - 4 : strlen(shot)), shot, (int)ms);
    else
        snprintf(path, sizeof path, "%s", shot);
    if (GpuRenderer_IsActive()) Control_ScreenshotTo(path);
    else SavePNG(path, Log, W, H, (U8 *)pal);
}

S32 PopTerm_Play(S32 ms, const char *shot) {
    char root[ADELINE_MAX_PATH], exe[ADELINE_MAX_PATH], original[ADELINE_MAX_PATH], scores[ADELINE_MAX_PATH];
    GetResPath(root, ADELINE_MAX_PATH, "POPCORN");
    snprintf(exe, sizeof exe, "%s/POPCORN.EXE", root);
    snprintf(original, sizeof original, "%s/POPCORN.HSC", root);
    GetCfgPath(scores, ADELINE_MAX_PATH, "POPCORN.HSC");
    PopApi_Language((int)Language);
    if (!PopApi_Open(exe, scores, original)) {
        Log_Warn("[popcorn] its program is not in %s (POPCORN.EXE, the 1997 version)", root);
        return 0;
    }
    const char *script = getenv("LBRA_POPCORN_INPUT");
    const int scripted = script && script[0] ? PopApi_Script(script) : 0;
    Log_Info("[popcorn] started (%s; scores %s)%s", exe, scores, scripted ? ", a test's input" : "");

    // The CGA's sixteen colours into palette entries 0-15, the scene's palette kept to put back
    static U8 palWas[768], pal[768];
    memcpy(palWas, PtrPal, 768);
    memcpy(pal, palWas, 768);
    for (int i = 0; i < 16; i++) {
        const unsigned int c = PopApi_Colour(i);
        pal[i * 3 + 0] = (U8)(c >> 16);
        pal[i * 3 + 1] = (U8)(c >> 8);
        pal[i * 3 + 2] = (U8)c;
    }
    Palette(pal);

    S32 wasOpaque[4];
    GpuRenderer_GetOverlayOpaqueRect(&wasOpaque[0], &wasOpaque[1], &wasOpaque[2], &wasOpaque[3]);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);

    // The picture: a 4:3 screen as high as the engine's, or as wide where that is narrower, in the middle
    const S32 W = (S32)ModeDesiredX, H = (S32)ModeDesiredY;
    S32 ph = H, pw = H * 4 / 3;
    if (pw > W) {
        pw = W;
        ph = W * 3 / 4;
    }
    const S32 px = (W - pw) / 2, py = (H - ph) / 2;
    Box(0, 0, W - 1, H - 1, 0);
    static S32 srcX[2048];
    S32 mappedFor = 0;

    MyGetInput();
    memset(s_keyDown, 0, sizeof s_keyDown);
    for (S32 k = 0; k < POP_KEY_COUNT; k++) s_keyDown[k] = CheckKey((U32)s_keys[k].sc) ? 2 : 0; // (2: held as it opened, not sent)

    PauseSamples();
    PauseMusic(FALSE);
    s_audioPulled = s_audioPeak = 0;
    const char *tee = getenv("LBRA_POPCORN_PCM");
    s_audioTee = tee && tee[0] ? fopen(tee, "ab") : NULL;
    void *sound = StartPcmPull(POP_AUDIO_RATE, PopAudioFill, NULL);
    if (sound) {
        PcmPullGain(sound, (float)SampleVolume / 127.0f);
        PcmPullResume(sound);
    } else
        Log_Info("[popcorn] plays without sound (no sound device)");

    // (LBRA_POPCORN_SHOTS: a test's pictures along the way, "<ms>,<ms>,...", of Popcorn's own time)
    const char *shotsAt = getenv("LBRA_POPCORN_SHOTS");
    S32 soundOn = 1, mouseAccX = 0, mouseAccY = 0, steps = 0;
    U32 last = TimerRefHR;
    static U8 pix[POP_MAX_W * POP_H];
    for (;;) {
        ManageTime();
        MyGetInput();
        MouseCapture_RequestOrbit(); // (the mouse's motion alone, as the DOS driver had it, the cursor hidden)
        const S32 soundWanted = (!FocusPause_Stopped() || s_audioTee) ? 1 : 0;
        if (sound && soundOn != soundWanted) {
            soundOn = soundWanted;
            if (soundOn) PcmPullResume(sound);
            else PcmPullPause(sound);
        }

        // The keys that changed, as the keyboard would send them; a key held as the terminal opened once it has been let go
        for (S32 k = 0; k < POP_KEY_COUNT; k++) {
            const U8 held = CheckKey((U32)s_keys[k].sc) ? 1 : 0;
            if (s_keyDown[k] == 2) {
                if (!held) s_keyDown[k] = 0;
                continue;
            }
            // (one key of two sharing a code -- Enter and the keypad's -- going up while the other is held sends nothing)
            if (held == s_keyDown[k]) continue;
            s_keyDown[k] = held;
            S32 other = 0;
            for (S32 j = 0; j < POP_KEY_COUNT; j++)
                if (j != k && s_keys[j].xt == s_keys[k].xt && s_keyDown[j] == 1) other = 1;
            if (other) continue;
            PopApi_Key(s_keys[k].xt, held ? AsciiOf(s_keys[k].sc, s_keys[k].xt) : 0, held);
        }
        // The mouse: 640 of the driver's units across the picture, 200 down it
        mouseAccX += MouseXDep * 640;
        mouseAccY += MouseYDep * 200;
        const S32 mdx = mouseAccX / pw, mdy = mouseAccY / ph;
        mouseAccX -= mdx * pw;
        mouseAccY -= mdy * ph;
        PopApi_Mouse((int)mdx, (int)mdy, (int)(((Click & 1) ? 1 : 0) | ((Click & 2) ? 2 : 0)));

        // Its time: the real time that passed, nothing while the window is away and the game pauses there (a tenth of a second
        // at most at once, after a stall); a test's (a time to leave at, or a script of keys) in fixed steps of a 70 Hz
        // screen's frame
        const U32 now = TimerRefHR;
        S32 us = (ms > 0 || scripted) ? 14268 : (!FocusPause_Stopped() ? (S32)(now - last) * 1000 : 0);
        last = now;
        if (us > 100000) us = 100000;
        const long long before = PopApi_Time();
        PopApi_Run((int)us);
        steps++;
        if (shot && shot[0] && shotsAt) {
            // (each time asked for that this step reached)
            for (const char *p = shotsAt; *p;) {
                const long long at = atoll(p) * 1000000LL;
                if (at > before && at <= PopApi_Time()) SaveShot(shot, (S32)(at / 1000000LL), W, H, pal);
                p = strchr(p, ',');
                if (!p) break;
                p++;
            }
        }

        // The picture, its pixels as tall as a 4:3 screen made them
        const int w = PopApi_Screen(pix, Font8x8);
        if (w > 0) {
            if (mappedFor != w) {
                for (S32 x = 0; x < pw && x < 2048; x++) srcX[x] = x * w / pw;
                mappedFor = w;
            }
            for (S32 y = 0; y < ph; y++) {
                U8 *out = (U8 *)Log + TabOffLine[py + y] + px;
                const U8 *in = pix + (y * POP_H / ph) * w;
                for (S32 x = 0; x < pw; x++) out[x] = in[srcX[x]];
            }
        }
        if (PopApi_Finished()) break;
        if (ms > 0 && PopApi_Time() >= (long long)ms * 1000000LL) {
            if (shot && shot[0]) SaveShot(shot, -1, W, H, pal);
            break;
        }
        BoxStaticAdd(0, 0, W - 1, H - 1);
        BoxUpdate();
    }

    const int code = PopApi_ExitCode();
    const long long played = PopApi_Time();
    PopApi_Close();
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
    if (code < 0) Log_Warn("[popcorn] stopped by the port (%d) after %.1f s of its time", code, played / 1e9);
    Log_Info("[popcorn] left after %.1f s of its time, %d steps (its sound: %d samples, peak %d, at %d/127)", played / 1e9,
             (int)steps, (int)s_audioPulled, (int)s_audioPeak, (int)SampleVolume);
    return 1;
}

static S32 s_requested;

void PopTerm_Request(void) { s_requested = 1; }

void PopTerm_Frame(void) {
    if (!s_requested) return;
    s_requested = 0;
    Log_Info("[popcorn] the tower's terminal switched on (LM_POPCORN)");
    SaveTimer();
    // (LBRA_POPCORN_SHOT: where a test's pictures go, <path>_<ms>.png, at LBRA_POPCORN_SHOTS' times)
    PopTerm_Play(0, getenv("LBRA_POPCORN_SHOT"));
    // (Esc, which left the program, let go before the scene has the keys again: it would open the game's menu)
    for (int i = 0; i < 200; i++) {
        ManageTime();
        MyGetInput();
        if (!CheckKey(K_ESC)) break;
    }
    RestoreTimer();
    FadeToBlack(PtrPalNormal);
    FlagFade = TRUE;
    // ("Found the original Popcorn": its toast as the scene comes back, kept for the player from the first time)
    RaceMod_Achieve("popcorn");
}

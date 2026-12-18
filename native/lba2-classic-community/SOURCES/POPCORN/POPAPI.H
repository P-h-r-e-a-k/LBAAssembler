/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 *
 * The port as the engine sees it: a plain C interface, so the engine (C++98) drives the port (C++17, its own library)
 * without seeing its insides. One game at a time: the control tower's terminal's on Otringal, where LBA2's script still
 * calls it (LM_POPCORN).
 *   PopApi_Language  the language the next PopApi_Open's program speaks (the engine's: 0 English, 1 French -- the
 *                  original --, 2 German, 3 Spanish, 4 Italian, 5 Portuguese); see POPTEXT.H
 *   PopApi_Open    POPCORN.EXE's bytes loaded (the 1997 version, 145,606 bytes, no other), its thread started at its entry,
 *                  as DOS starts it; the high-score file kept at scoreKeep, first copied from scoreOriginal
 *   PopApi_Key     a key of the PC's keyboard going down or up: its XT scancode (set 1) and the ASCII its BIOS would give
 *   PopApi_Mouse   the mouse moved by dx, dy in the driver's units (640 across the picture, 200 down it), its buttons
 *                  (1 left, 2 right) as they are now
 *   PopApi_Run     the program's time on by the real time that passed, the program run to there
 *   PopApi_Screen  the CGA's picture now: 200 lines of colour indices 0-15 (the CGA's colours, PopApi_Colour), 320 or 640
 *                  wide (the width returned), text drawn with an 8 x 8 font of 256 characters (a byte a line)
 *   PopApi_Audio   the PC speaker, from the host's audio thread: mono 16-bit PCM at rate
 *   PopApi_Finished  the program has ended: quit from its menu (Esc, as on DOS), or stopped by an error of the port's
 *   PopApi_Close   the thread stopped, everything freed: the next PopApi_Open starts the program afresh, as DOS would */
#ifndef POPAPI_H
#define POPAPI_H

#ifdef __cplusplus
extern "C" {
#endif

#define POP_MAX_W 640
#define POP_H 200

void PopApi_Language(int lang);
int PopApi_Open(const char *exePath, const char *scoreKeep, const char *scoreOriginal); /* 1 started; 0 no file, or another */
int PopApi_IsOpen(void);
void PopApi_Key(int scan, int ascii, int down);
void PopApi_Mouse(int dx, int dy, int buttons);
void PopApi_Run(int microseconds);
int PopApi_Screen(unsigned char *out, const unsigned char *font);
unsigned int PopApi_Colour(int index); /* 0xRRGGBB */
int PopApi_VideoMode(void);            /* the BIOS's mode now: 5 its game and menu, 1 the key definition, 3 the boss screen */
int PopApi_Finished(void);
int PopApi_ExitCode(void);             /* its own (0) when it quit; below 0 the port stopped it (a divide error -1, an
                                          interrupt it has no service for -2/-3, a call to no routine -4) */
long long PopApi_Time(void);           /* the program's time, ns */
void PopApi_Close(void);
int PopApi_Audio(short *out, int samples, int rate); /* any thread; silence when no game is open */
/* A test's input, right after PopApi_Open: the reference runner's script (lines "<ms> key <scancode hex> down|up [ascii hex]",
   "<ms> mouse <x> <y> <buttons>", the driver's position, and "<ms> stop"), each event reaching the program at its first
   wait from that time of its own. The number of events read; 0 no file. */
int PopApi_Script(const char *path);

#ifdef __cplusplus
}
#endif

#endif

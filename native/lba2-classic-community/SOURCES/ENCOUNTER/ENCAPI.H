/* Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
 *
 * The port as the engine sees it: a plain C interface, so the engine (C++98) drives the port (C++17, its own library)
 * without seeing its insides. One game at a time: the cabinet's.
 *   EncApi_Open    the game's files (<root>/<EN|FR|NO>/..., <root>/files/...), its thread started at the boot
 *   EncApi_Keys    the Oric keys held this frame (Encounter::Key codes, capital ASCII for the letters)
 *   EncApi_Frame   one 50 Hz frame: the interrupt, the game up to its next wait, the screen drawn
 *   EncApi_Pixels  that screen: ENC_W x ENC_H colour indices 0-7 (black, red, green, yellow, blue, magenta, cyan, white)
 *   EncApi_Audio   the sound, from the host's audio thread: mono 16-bit PCM, the AY chip played from his own player
 *   EncApi_Close   the thread stopped, everything freed
 * Leaving the cabinet without EncApi_Close keeps the game where it is: the next EncApi_Frame goes on from there. */
#ifndef ENCAPI_H
#define ENCAPI_H

#ifdef __cplusplus
extern "C" {
#endif

#define ENC_W 240
#define ENC_H 224

/* Oric key codes beyond the letters, digits and punctuation (ENCMACHINE.H Key) */
#define ENC_KEY_LSHIFT 1
#define ENC_KEY_RSHIFT 2
#define ENC_KEY_LCTRL 3
#define ENC_KEY_FUNCT 5
#define ENC_KEY_UP 6
#define ENC_KEY_LEFT 7
#define ENC_KEY_DOWN 8
#define ENC_KEY_RIGHT 9
#define ENC_KEY_ESC 10
#define ENC_KEY_DEL 11
#define ENC_KEY_RETURN 12
#define ENC_KEY_SPACE 32

int EncApi_Open(const char *root, const char *lang, const char *firstModule); /* 1: running from the splash, 2: the progress
                                                                                 kept resumed (firstModule NULL); 0: no files */
int EncApi_IsOpen(void);
void EncApi_Keys(const unsigned char *codes, int count);
void EncApi_Frame(void);
const unsigned char *EncApi_Pixels(void);
unsigned int EncApi_Colour(int index); /* 0xRRGGBB */
int EncApi_Module(void);               /* the module running (0 splash, 1 intro, 2 game, 3 outro, 4 Monkey King), -1 none */
void EncApi_Close(void);
int EncApi_Audio(short *out, int samples, int rate); /* any thread; silence when no game is open */
void EncApi_AudioGain(float gain);                 /* 1 = his levels */

/* The player's progress, kept with the host's saves. His game has no save of its own (its disk keeps the scores and the
 * achievements alone), so the progress is the game as it stood at its command prompt: the 64 KB of his memory, which holds
 * all of his game's state while it waits there. EncApi_Open with no firstModule resumes it at that prompt (the first
 * command typed again), straight into his game; a progress from another language or another build of his files is dropped
 * and the game starts from his splash.
 *   EncApi_KeepProgress    after each EncApi_Frame: the progress follows the game at its prompt; his splash, intro and
 *                          outro (a game over, a game won) leave none
 *   EncApi_SaveProgress    the progress to <path>; with none, <path> removed. 1 when written
 *   EncApi_LoadProgress    the game open closed, and <path>'s progress kept for the next EncApi_Open (none if no file). 1 when read
 *   EncApi_ForgetProgress  the game open closed and no progress: a new game of the host's */
/* His disk's save file (LOADER_HIGH_SCORES, 512 bytes: the high-score table, the achievements, Monkey King's bests, his
 * settings, the launch count) kept at <path> for every game of his, whatever the host's save: the cabinet's own scores.
 * Before EncApi_Open; NULL or "" = his disk's own table each time, nothing kept. */
void EncApi_SetScoreFile(const char *path);

void EncApi_KeepProgress(void);
int EncApi_SaveProgress(const char *path);
int EncApi_LoadProgress(const char *path);
void EncApi_ForgetProgress(void);
int EncApi_HasProgress(void);

#ifdef __cplusplus
}
#endif

#endif

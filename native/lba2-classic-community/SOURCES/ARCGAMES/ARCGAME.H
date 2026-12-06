/* ARCGAME: Island CX's arcade's own games, as the engine sees them (ARCADE.CPP opens them full screen in a cabinet's bezel).
 *
 * The games are their own C++17 library, `arcgames` (like `encounter`): the engine talks to them through this header alone. Never part of
 * any upstream contribution.
 *
 * A game is a picture of Width x Height palette indices in the game's own palette (ArcGame_Palette, 256 colours of 0-255), redrawn every
 * ArcGame_Frame -- a 60th of a second -- with the buttons held then; its sound is pulled by the mixer from its own thread
 * (ArcGame_Audio). Its data, the sprites drawn from the game's models, is in the game data's ARCADE folder; its high scores in the
 * player's folder (one file for every game). */
#ifndef ARCGAME_H
#define ARCGAME_H

#ifdef __cplusplus
extern "C" {
#endif

/* the games (game variable 344's values: 1 is Encounter HD, ENCOUNTER/ENCAPI.H) */
#define ARC_GAME_MAZE 2    /* the sphero who eats kashes, the School of Magic's ghosts after him */
#define ARC_GAME_SHOOTER 3 /* Baldino's ship against the Esmers' saucers */
#define ARC_GAME_MINE 4    /* a wannie across the Wannies' mine: the rails, then the lava */
#define ARC_GAME_WACK 5    /* the whack machine: wannies popping up out of nine burrows, bonked back down with a padded mallet */
#define ARC_GAME_FIRST ARC_GAME_MAZE
#define ARC_GAME_LAST ARC_GAME_WACK

/* the buttons, held */
#define ARC_BTN_UP 1
#define ARC_BTN_DOWN 2
#define ARC_BTN_LEFT 4
#define ARC_BTN_RIGHT 8
#define ARC_BTN_FIRE 16
#define ARC_BTN_START 32

#define ARC_RATE 60 /* frames a second */

/* Open a game: its data folder (the game data's ARCADE), its high-score file, the game's language (0 English, 1 French, 2 German,
   3 Spanish, 4 Italian, 5 Portuguese). 0 when its data isn't there. A game already open is closed first. */
int ArcGame_Open(int game, const char *dataDir, const char *scoreFile, int language);
int ArcGame_IsOpen(void);
void ArcGame_Close(void);

int ArcGame_Width(void);
int ArcGame_Height(void);
void ArcGame_Frame(unsigned buttons);
const unsigned char *ArcGame_Pixels(void);  /* Width * Height palette indices */
const unsigned char *ArcGame_Palette(void); /* 768 bytes, 0-255 */

/* the sound: mono, 16-bit, at the mixer's rate; any thread */
void ArcGame_Audio(short *out, int samples, int rate);

/* the cabinet's bezel, for the game open: its name (upper case, the bezel's 5 x 7 letters: A-Z 0-9 : -) and a line under it */
const char *ArcGame_Title(void);
const char *ArcGame_Byline(void);

#ifdef __cplusplus
}
#endif

#endif

#ifndef FILM_FILE_H
#define FILM_FILE_H

/* A film in a file of its own, MPEG-1 with MP2 sound (VIDEO/<NAME>.MPG, PLAYACF.CPP Acf_LooseFilm): read from the disc as it plays
   and decoded by pl_mpeg (LIB386/plmpeg). In true colour and at any size, where the game's own films, Smacker, have 256 colours a
   picture and are 320x200. */

#include <SYSTEM/ADELINE_TYPES.H>
#include "FILM_PICTURE.H"

#define FILM_SOUND_PAIRS 1152 /* the stereo pairs a call of Film_NextSound gives */

typedef struct T_FILM T_FILM;

/* `sound`: a file of MP2 sound alone, heard instead of the film's own; NULL, or one that can't be read: the film's own. NULL returned: the
   film is not there, or no film. */
T_FILM *Film_Open(const char *path, const char *sound);
void Film_Close(T_FILM *film);
S32 Film_Width(const T_FILM *film);
S32 Film_Height(const T_FILM *film);
double Film_Rate(const T_FILM *film); /* pictures a second */
S32 Film_SoundRate(T_FILM *film);     /* stereo pairs a second; 0: a silent film */

/* The film's next picture, good until the next call; FALSE at its end. */
S32 Film_NextPicture(T_FILM *film, T_FILM_PICTURE *picture);
/* Its next FILM_SOUND_PAIRS of sound, 16 bits, left and right; FALSE at its end. Read apart from the pictures, ahead of them. */
S32 Film_NextSound(T_FILM *film, S16 *pairs);

#endif // FILM_FILE_H

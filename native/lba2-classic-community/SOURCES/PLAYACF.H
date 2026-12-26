#ifndef PLAYACF_H
#define PLAYACF_H

#ifdef __cplusplus
extern "C" {
#endif

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
// COPY.ASM

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
typedef void Func_CopyFrameDoubleXY(void *src);
/*
#pragma aux Arg_CopyFrameDoubleXY	"*"	\
	parm caller	[esi]			\
	modify		[eax ebx ecx edx edi]

#pragma	aux (Arg_CopyFrameDoubleXY)	Func_CopyFrameDoubleXY
	*/
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
extern Func_CopyFrameDoubleXY *CopyFrameDoubleXY;

//#pragma	aux	CopyFrameDoubleXY	"*"

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀

#ifdef __cplusplus
}
#endif

// PLAYACF.CPP

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
extern void InitAcf(void);
/* The movie bank on an LBA2 CD in a drive (\LBA2\VIDEO\VIDEO.HQR, or \VIDEO\VIDEO.HQR): an install with no video/ and no disc image
   plays its cinematics from the CD, read from it as each one plays. Into `out`, TRUE when one is there; FALSE with no CD drive or no
   LBA2 CD in one (Windows; elsewhere always FALSE). */
extern S32 Acf_FindOnDisc(char *out, U32 size);
extern void ResetAcfList(void);
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
extern char *GetAcfName(char *name);
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
extern S32 GetNumAcf(const char *name);
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
extern void PlayAllAcf(void);
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/* Contract: PlayAcf fades the video out and leaves the screen BLACK on return
   (SetBlackPal, FlagBlackPal=TRUE). The caller must reveal the next screen --
   in-game via FlagFade + AffScene (LM_PLAY_ACF / TM_PLAY_ACF etc.), or by its own
   FadeToPal (menu win-screen, console preview). A caller that neither fades in nor
   restores will sit on black. */
extern S32 PlayAcf(const char *name);
/* A film is on the screen, wherever it was started from (FlagPlayAcf is the opening film's at the first launch only). */
extern S32 Acf_IsPlaying(void);
/* A film in a file of its own beside the movie bank, <name>.mpg (FILM_FILE.H) or else <name>.smk: its path into `out` and TRUE if it
   is there. PlayAcf plays one for a name the bank's list doesn't have. */
extern S32 Acf_LooseFilm(const char *name, char *out, U32 size);
/* Harness hook: arm a one-shot screenshot inside the next PlayAcf call.
   PlayAcf saves the Log buffer to <path> on the first composited cinema
   frame and exits cleanly via its fin_play label (the normal restore of
   the pre-cutscene scene runs unchanged afterwards). Pass NULL or "" to
   disarm. No-op in null-video-backend builds. Used by the console
   `ui video <name> <path>` verb. */
extern void Video_RequestCapture(const char *path);

#ifdef USE_MVIDEO_SMACKER
void VideoLogEnable(int enable);
int VideoLogIsEnabled(void);
#endif

#endif // PLAYACF_H

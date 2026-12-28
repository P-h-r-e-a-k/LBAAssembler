#ifndef SAVEWRITER_H
#define SAVEWRITER_H

#include <SYSTEM/ADELINE_TYPES.H>

/* The saves the game makes by itself as a scene is entered -- autosave.lba, and Story Mode's story.lba -- written to the disk by a
 * thread of their own, the game going on meanwhile. Each is written whole beside the old one, flushed and put in its place
 * (SaveReplace), and the flush alone takes tens of milliseconds, far more on a busy hard disk: two of them at every scene's edge were
 * a pause seen on the road (the user, 2026-12-27, of the Desert's 56 and 61: "a noticeable pause when switching cubes here").
 * A save the player makes is still written there and then, and nothing reads a save before these are done: the saves' folder is asked
 * for by GetSavePath, which waits for them. */

/*--------------------------------------------------------------------------*/
/* The thread started, before the window and its renderer: an OpenGL driver has something of its own to set up for each thread that
 * starts, and begun at the first scene's edge it cost a frame there of 80 ms. */
extern void SaveWriter_Start(void);
/*--------------------------------------------------------------------------*/
/* TRUE: the saves made from now on are kept for the thread (those before them waited for first). FALSE: they are given to it, together,
 * so that the second does not wait for the first. The value before is returned. */
extern S32 SaveWriter_Collect(S32 on);
/* While saves are collected: this collecting's number, never 0 -- the saves of one number are of the same moment. 0 otherwise. */
extern S32 SaveWriter_Collecting(void);
/*--------------------------------------------------------------------------*/
/* A save kept for the thread, its bytes copied. FALSE when it cannot be (no thread, no memory): the caller writes it. */
extern S32 SaveWriter_Post(const char *path, const void *buffer, U32 size);
/*--------------------------------------------------------------------------*/
/* Until every save given to the thread is on the disk. Returns at once while saves are collected, as none is being written then. */
extern void SaveWriter_Wait(void);
/*--------------------------------------------------------------------------*/

#endif // SAVEWRITER_H

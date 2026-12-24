#ifndef SAVEGAME_H
#define SAVEGAME_H

extern U8 *PtrSave;

/* Layout of the object records LoadContexte reads. AUTO tries the legacy
 * 64-bit stride first and falls back to the 32-bit wire one; that guess is
 * unreliable when the context holds one or two objects, so a caller that knows
 * the layout passes it. SaveLoadLastAbi() reports what the last LoadContexte
 * read (WIRE32 or NATIVE). */
#define SAVELOAD_ABI_AUTO 0
#define SAVELOAD_ABI_WIRE32 1
#define SAVELOAD_ABI_NATIVE 2

#ifndef EDITLBA2
/* Issue #62: bounded reads — set before LoadContexte / load tail; clear after. */
void SaveLoadSetReadLimit(U8 *end_exclusive);
void SaveLoadClearReadLimit(void);

void SaveLoadSetAbi(S32 abi);
S32 SaveLoadLastAbi(void);
#endif

#ifdef DEMO
#define NB_DEMOSAVE 3
extern S32 CurrentDemoSave;
extern S32 NewDemoSave;
extern char *ListDemoSave[NB_DEMOSAVE];

/*--------------------------------------------------------------------------*/
extern S32 SetDemoSaveGame(S32 num);
/*--------------------------------------------------------------------------*/
#endif

/*--------------------------------------------------------------------------*/
extern void Save_SetAutoDisabled(S32 disabled);
extern S32 Save_AutoDisabled(void);
extern void AutoSaveGame(void);
/*--------------------------------------------------------------------------*/
extern void CurrentSaveGame(void);
/* The same save, written to `filename` in the saves' folder instead of current.lba. */
extern void CurrentSaveGameTo(const char *filename);
/*--------------------------------------------------------------------------*/
/* TRUE when the whole save reached the file. FALSE leaves the file GamePathname
 * names as it was (SaveReplace). */
extern S32 SaveGame(S32 flagmess);
/*--------------------------------------------------------------------------*/
extern void LoadGameNumCube(void);
/*--------------------------------------------------------------------------*/
/* FALSE, and PlayerName left alone, when GamePathname names no save. */
extern S32 LoadGamePlayerName(void);
/*--------------------------------------------------------------------------*/
/* The name inside the save at path, into MAX_SIZE_PLAYER_NAME + 1 bytes. FALSE
 * for a file that is no save (empty, or cut short in its first bytes). */
extern S32 ReadSaveName(const char *path, char *name);
/*--------------------------------------------------------------------------*/
/* FALSE when the save GamePathname names is cut short or damaged, or its scene
 * is not in this game. For before a load: InitGame(-1) lets the game being
 * played go. LoadGameCheckFile asks it of another file, and leaves GamePathname
 * as it is. */
extern S32 LoadGameCheck(void);
extern S32 LoadGameCheckFile(const char *path);
/* Scenes past the game's own 222 are the maps', the race tracks' and the
 * story's: this only turns a damaged number away before anything is read. */
#define SAVE_MAX_CUBE 32768
/*--------------------------------------------------------------------------*/
extern U8 *LoadGameScreen(void);
/*--------------------------------------------------------------------------*/
/* LoadContexte() returns SAVELOAD_CTX_ERR on bounds/truncation failure (-1).
 * LoadGame() returns LOADGAME_ERR_CONTEXT (-2) for that and for any other file
 * it cannot read whole; ChangeCube then starts the scene afresh. */
#define SAVELOAD_CTX_ERR ((S32)(-1))
#define LOADGAME_ERR_CONTEXT ((S32)(-2))
extern S32 LoadGame(void);
/*--------------------------------------------------------------------------*/
extern S32 LoadGameOldVersion(void);
/*--------------------------------------------------------------------------*/
extern void SaveContexte(S32 savetimerrefhr);
/*--------------------------------------------------------------------------*/
extern S32 LoadContexte(S32 *savetimerrefhr);
/*--------------------------------------------------------------------------*/
/* The scene's part of the two above, on its own: ChangeCube keeps a scene that
   was left with them (SCENEKEEP.H). LoadContexteScene returns 0 or
   SAVELOAD_CTX_ERR; SaveContexteSceneRoom the most bytes SaveContexteScene can
   write for the scene as it is now, whatever its number of objects. */
extern void SaveContexteScene(void);
extern S32 SaveContexteSceneRoom(void);
extern S32 LoadContexteScene(void);
/*--------------------------------------------------------------------------*/

#ifndef EDITLBA2
/* Issue #62 host harness: --save-load-test <path> on lba2 sets these so
 * ChangeCube can emit SAVE_LOAD_TEST stage lines for the driver script. */
extern S32 SaveLoadTestMode;
#endif

#endif // SAVEGAME_H

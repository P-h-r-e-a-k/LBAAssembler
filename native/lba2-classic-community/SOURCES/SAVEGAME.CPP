/*══════════════════════════════════════════════════════════════════════════*
	     ██▀▀▀ █▀▀▀█ █   █ █▀▀▀▀       █▀▀▀▀ █▀▀▀█ █▄ ▄█ █▀▀▀▀
	     ▀▀▀▀█ ██▀▀█ ██ ▄▀ ██▀▀        ██ ▀█ ██▀▀█ ██▀ █ ██▀▀
	     ▀▀▀▀▀ ▀▀  ▀ ▀▀▀   ▀▀▀▀▀       ▀▀▀▀▀ ▀▀  ▀ ▀▀  ▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

#include "C_EXTERN.H"
#include "FOLLOWCAM.H" /* FollowCamForgetLoan */

#include <stdint.h>

#include <SVGA/SCREEN.H>
#include <GPU/GPURENDERER.H> /* GpuRenderer_IsActive: the save picture as the screen shows it */
#include "DIRECTORIES.H"
#include "SAVEWRITER.H"
#include "IMAGE_LOAD.H" // ImageStaging — scratch for the thumbnail downscale
#include "INPUT.H"

#include <limits.h>
#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <SYSTEM/LOADSAVE.H>
#include <SYSTEM/LOG.H>
#include <SYSTEM/LZ.H>
#include "SAVEGAME_LOAD_BOUNDS.H"

#include <OBJECT/AFF_OBJ.H>

#include "SAVEGAME_WIRE.H" // wire structs + FromWire32 / ToWire32 converters
#include "AMBIANCE.H"

extern char PlayerName[MAX_SIZE_PLAYER_NAME + 1];

extern S32 LastMyJoy;
extern S32 LastMyFire;
extern S32 LastJoyFlag;

#ifndef EDITLBA2
#ifdef __cplusplus
extern "C" U8 *PtrLib3DBufferAnim; // P_ANIM.ASM (lib_3D)
#else
extern U8 *PtrLib3DBufferAnim; // P_ANIM.ASM (lib_3D)
#endif

#pragma aux PtrLib3DBufferAnim "*"
#endif

extern S32 InvSelect; // GAMEMENU.C

U8 *PtrSave;

#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
typedef struct {
    S32 v[4];
} T_REAL_VALUE_HR;
T_REAL_VALUE_HR TempoRealAngle;
S32 LastStepFalling;
S32 LastStepShifting;
#endif

#ifdef DEMO
S32 CurrentDemoSave = 0;
S32 NewDemoSave = 0;

char *ListDemoSave[NB_DEMOSAVE] = {
    "demo0.lba",
    "demo1.lba",
    "demo2.lba"};
#endif

/*══════════════════════════════════════════════════════════════════════════*
    █▀▀█  █   █ █▀▀▀▀ █▀▀▀▀ █▀▀▀▀ █▀▀▀█       █▀▀▀▀ █   █ ██▄ █ █▀▀▀▀ ██▀▀▀
    ██▀▀█ ██  █ ██▀▀  ██▀▀  ██▀▀  ██▀█▀       ██▀▀  ██  █ ██▀██ ██    ▀▀▀▀█
    ▀▀▀▀▀ ▀▀▀▀▀ ▀▀    ▀▀    ▀▀▀▀▀ ▀▀  ▀       ▀▀    ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
#define PtrOpen() PtrSave = Screen

//-------- Lecture
#define LbaRead(ptr, size)      \
    memcpy(ptr, PtrSave, size); \
    PtrSave += size;

#define LbaReadByte(ptr) ptr = *PtrSave++;

/* Words and longs go through memcpy, never a cast: PtrSave sits at any offset,
   odd after the player name, and a compiler may merge two adjacent casts into one
   paired load (LDRD/STRD on 32-bit ARM) that faults with SIGBUS on a misaligned
   address. memcpy promises no alignment and compiles to the same single load. */
#define LbaReadWord(ptr)               \
    do {                               \
        S16 lbaWord_;                  \
        memcpy(&lbaWord_, PtrSave, 2); \
        (ptr) = lbaWord_;              \
        PtrSave += 2;                  \
    } while (0)

#define LbaReadLong(ptr)               \
    do {                               \
        S32 lbaLong_;                  \
        memcpy(&lbaLong_, PtrSave, 4); \
        (ptr) = lbaLong_;              \
        PtrSave += 4;                  \
    } while (0)

//-------- Ecriture
#define LbaWrite(ptr, size)     \
    memcpy(PtrSave, ptr, size); \
    PtrSave += size;

#define LbaWriteByte(val) *PtrSave++ = val;

#define LbaWriteWord(val)              \
    do {                               \
        S16 lbaWord_ = (S16)(val);     \
        memcpy(PtrSave, &lbaWord_, 2); \
        PtrSave += 2;                  \
    } while (0)

#define LbaWriteLong(val)              \
    do {                               \
        S32 lbaLong_ = (S32)(val);     \
        memcpy(PtrSave, &lbaLong_, 4); \
        PtrSave += 4;                  \
    } while (0)

#ifndef EDITLBA2
static U8 *g_save_read_limit = NULL;

void SaveLoadSetReadLimit(U8 *end_exclusive) {
    g_save_read_limit = end_exclusive;
}

void SaveLoadClearReadLimit(void) {
    g_save_read_limit = NULL;
}

static S32 g_save_load_abi = SAVELOAD_ABI_AUTO;
static S32 g_save_load_last_abi = SAVELOAD_ABI_WIRE32;

void SaveLoadSetAbi(S32 abi) {
    g_save_load_abi = abi;
}

S32 SaveLoadLastAbi(void) {
    return g_save_load_last_abi;
}

/* SAVELOAD_CTX_ERR is declared in SAVEGAME.H so RestartValidePos / external
 * callers can compare against the symbolic value rather than `flagload < 0`. */

static S32 SaveLoadRoom(size_t n) {
    if (!g_save_read_limit)
        return TRUE;
    /* Invariant when set: PtrSave <= g_save_read_limit (both point into the
     * same allocation), so the subtraction is well-defined and we just check
     * room. Casts via uintptr_t for "PtrSave + n overflows" were UB-tinged
     * and unnecessary — `n` would have to exceed buffer-relative bytes. */
    return n <= (size_t)(g_save_read_limit - PtrSave);
}

// The game variables past the game's 256 (COMMON.H MAX_VARS_GAME, 2026-11-16): a block of their own right after the scene variables --
// a tag, how many, the values, a check. A save made before has the hero's behaviour there, never the tag: those variables are 0 then.
// (After the scene variables, not at the context's end: a load whose scene's checksum differs stops reading before the end.)
#define SAVE_VARX_TAG 0x58524156u /* "VARX" */
static U32 SaveVarxSum(const S16 *v, S32 n) {
    U32 sum = SAVE_VARX_TAG;
    for (S32 i = 0; i < n; i++)
        sum = sum * 31u + (U16)v[i];
    return sum;
}
static void SaveVarsWide(const S16 *vars) {
    const S32 n = MAX_VARS_GAME - RETAIL_VARS_GAME;
    const U32 tag = SAVE_VARX_TAG, sum = SaveVarxSum(vars + RETAIL_VARS_GAME, n);
    const U16 count = (U16)n;
    memcpy(PtrSave, &tag, 4);
    memcpy(PtrSave + 4, &count, 2);
    memcpy(PtrSave + 6, vars + RETAIL_VARS_GAME, n * sizeof(S16));
    memcpy(PtrSave + 6 + n * sizeof(S16), &sum, 4);
    PtrSave += 6 + n * sizeof(S16) + 4;
}
static void LoadVarsWide(S16 *vars) {
    static S16 tmp[MAX_VARS_GAME - RETAIL_VARS_GAME];
    U32 tag, stored;
    U16 n;
    memset(vars + RETAIL_VARS_GAME, 0, (MAX_VARS_GAME - RETAIL_VARS_GAME) * sizeof(S16));
    if (!SaveLoadRoom(6))
        return;
    memcpy(&tag, PtrSave, 4);
    if (tag != SAVE_VARX_TAG)
        return;
    memcpy(&n, PtrSave + 4, 2);
    if (n > MAX_VARS_GAME - RETAIL_VARS_GAME || !SaveLoadRoom(6 + (size_t)n * sizeof(S16) + 4))
        return;
    memcpy(tmp, PtrSave + 6, n * sizeof(S16));
    memcpy(&stored, PtrSave + 6 + n * sizeof(S16), 4);
    if (stored != SaveVarxSum(tmp, n))
        return;
    memcpy(vars + RETAIL_VARS_GAME, tmp, n * sizeof(S16));
    PtrSave += 6 + n * sizeof(S16) + 4;
}

// The race mod's own block (RACEMOD.CPP RaceMod_SaveBlock -- what a save keeps of it beyond the game's: the poker table he sits at), right
// after the wide variables: a tag, its length, its bytes, a check. A save made before has none there (the hero's behaviour comes next, never
// the tag): RaceMod_LoadBlock is told of none. A block whose check fails is stepped over and told of as none.
#define SAVE_RMOD_TAG 0x444F4D52u /* "RMOD" */
#define SAVE_RMOD_MAX 512
extern int RaceMod_SaveBlock(U8 *out, int max);
extern void RaceMod_LoadBlock(const U8 *in, int n);
static U32 SaveRmodSum(const U8 *b, U32 n) {
    U32 sum = SAVE_RMOD_TAG;
    for (U32 i = 0; i < n; i++)
        sum = sum * 31u + b[i];
    return sum;
}
static void SaveModBlock(void) {
    static U8 buf[SAVE_RMOD_MAX];
    int got = RaceMod_SaveBlock(buf, SAVE_RMOD_MAX);
    if (got < 0 || got > SAVE_RMOD_MAX)
        got = 0;
    const U32 tag = SAVE_RMOD_TAG, sum = SaveRmodSum(buf, (U32)got);
    const U16 n = (U16)got;
    memcpy(PtrSave, &tag, 4);
    memcpy(PtrSave + 4, &n, 2);
    memcpy(PtrSave + 6, buf, n);
    memcpy(PtrSave + 6 + n, &sum, 4);
    PtrSave += 6 + n + 4;
}
static void LoadModBlock(void) {
    U32 tag, stored;
    U16 n;
    if (!SaveLoadRoom(6)) {
        RaceMod_LoadBlock(NULL, 0);
        return;
    }
    memcpy(&tag, PtrSave, 4);
    memcpy(&n, PtrSave + 4, 2);
    if (tag != SAVE_RMOD_TAG || n > SAVE_RMOD_MAX || !SaveLoadRoom(6 + (size_t)n + 4)) {
        RaceMod_LoadBlock(NULL, 0);
        return;
    }
    memcpy(&stored, PtrSave + 6 + n, 4);
    if (stored == SaveRmodSum(PtrSave + 6, n))
        RaceMod_LoadBlock(PtrSave + 6, n);
    else
        RaceMod_LoadBlock(NULL, 0);
    PtrSave += 6 + n + 4;
}

static S32 SaveLoadReadPlayerName(void) {
    S32 i;
    for (i = 0; i <= MAX_SIZE_PLAYER_NAME; i++) {
        if (!SaveLoadRoom(1))
            return FALSE;
        {
            U8 b = *PtrSave++;
            if (i < MAX_SIZE_PLAYER_NAME)
                PlayerName[i] = (char)b;
            if (b == 0) {
                PlayerName[MAX_SIZE_PLAYER_NAME] = 0;
                return TRUE;
            }
        }
    }
    PlayerName[MAX_SIZE_PLAYER_NAME] = 0;
    return FALSE;
}

/* Save payload starts at this offset inside the BufSpeak scratch buffer; the
 * [0, BUFSPEAK_SAVE_OFFSET) prefix holds voice-sample slack. The same literal
 * is hand-rolled at the older SaveGame() / RemapPicture() sites — folding
 * those into this constant is a separate cleanup. */
#define BUFSPEAK_SAVE_OFFSET 50000u

/* Returns bytes read, or 0 on failure. */
static S32 SaveLoadFileToScreen(const char *path) {
    U32 cap = SaveLoadScreenBufferBytes();
    S32 n = LoadSize((char *)path, (U8 *)Screen, (S32)cap);
    if (n <= 0 || n == (S32)INT_MIN)
        return 0;
    PtrSave = (U8 *)Screen;
    SaveLoadSetReadLimit((U8 *)Screen + n); /* what the file holds, not what the buffer does */
    return n;
}

static S32 SaveLoadFileToBufSpeakSave(const char *path) {
    U32 cap = SaveLoadSubbufferBytesFromLeadingSkip(BUFSPEAK_SAVE_OFFSET);
    U8 *base = BufSpeak + BUFSPEAK_SAVE_OFFSET;
    S32 n = LoadSize((char *)path, base, (S32)cap);
    if (n <= 0 || n == (S32)INT_MIN)
        return 0;
    PtrSave = base;
    SaveLoadSetReadLimit(base + n);
    return n;
}

static S32 SaveLoadDecompressIfNeeded(U8 *buf_base, U32 buf_cap, S32 loaded_bytes) {
    U8 *ptrdecomp;
    S32 sizefile;
    S32 compressed_size;

    if (!(NumVersion & SAVE_COMPRESS))
        return TRUE;

    if (!SaveLoadRoom(sizeof(S32)))
        return FALSE;
    memcpy(&sizefile, PtrSave, sizeof(S32));
    PtrSave += sizeof(S32);

    compressed_size = (S32)((buf_base + (U32)loaded_bytes) - PtrSave);
    if (compressed_size < 0)
        return FALSE;

    if (!SaveLoadValidateCompressedStaging(buf_base, buf_cap, PtrSave, (U32)compressed_size, sizefile))
        return FALSE;

    ptrdecomp = PtrSave + sizefile + RECOVER_AREA;
    memmove(ptrdecomp, PtrSave, (size_t)compressed_size); /* a damaged size can make them overlap */
    if (!SaveLoadExpandLZ(PtrSave, (U32)sizefile, ptrdecomp, (U32)compressed_size))
        return FALSE;
    SaveLoadSetReadLimit(PtrSave + sizefile);
    return TRUE;
}

/* The version byte, the cube and the name, which every save starts with.
 * FALSE when the file ends before they do, or for a cube there cannot be. */
static S32 SaveLoadReadHeader(U8 *numversion, S32 *cube) {
    if (!SaveLoadRoom(5))
        return FALSE;
    LbaReadByte(*numversion);
    LbaReadLong(*cube);
    if (*cube < 0 || *cube >= SAVE_MAX_CUBE)
        return FALSE;
    return SaveLoadReadPlayerName();
}

/* What SaveContexte writes, by size: the game's own variables and the scene's;
 * the wide variables' block and the race mod's, each of a length of its own and
 * neither in a save from before them; then up to NbObjets always the same. */
#define SAVE_CTX_VARS (RETAIL_VARS_GAME * 2 + MAX_VARS_CUBE)
#define SAVE_CTX_START_X (1 + 4 + 1 + 1 + 1 + 2)
#define SAVE_CTX_BEFORE_OBJETS                                                          \
    (SAVE_CTX_START_X + 6 * 4 + 1 + 4 + 1 + 1 + 1 + MAX_OBJECTIF + MAX_CUBE +           \
     MAX_INVENTORY * 10 + 4 +                                /* the checksum */         \
     4 * 4 + 2 + 4 + 4 + 2 + 4 + 1 + 4 + 1 + 4 + 4 + 1 + 4 + /* fire to PtrZoneClimb */ \
     MAX_DARTS * 7 * 4)
#define SAVE_CTX_FLOWS_TO_BUGGY (8 * 4 + 1 + 4 * 4 + 2 * 4 + 1 + 3 * 4)
#define SAVE_CTX_AFTER_FLOWS                                                  \
    (SAVE_CTX_FLOWS_TO_BUGGY + 1 + MAX_BUGGYS * (S32)sizeof(S_BUGGY) + \
     MAX_ARDOISE_SAVED + 2 + 4)

/* A cursor over a save's bytes that stays put, and says so, where they end. */
typedef struct {
    const U8 *Ptr;
    U32 Left;
    S32 Short;
} T_SAVE_WALK;

static S32 SaveWalkLong(const U8 *p) {
    S32 v;
    memcpy(&v, p, 4);
    return v;
}

static void SaveWalkSkip(T_SAVE_WALK *w, S32 n) {
    if (w->Short || n < 0 || (U32)n > w->Left) {
        w->Short = TRUE;
        return;
    }
    w->Ptr += n;
    w->Left -= (U32)n;
}

/* A count of 1 or 4 bytes, 0 to max; anything else ends the walk. */
static S32 SaveWalkCount(T_SAVE_WALK *w, S32 size, S32 max) {
    const U8 *p = w->Ptr;
    S32 n;

    SaveWalkSkip(w, size);
    if (w->Short)
        return 0;
    n = size == 1 ? *p : SaveWalkLong(p);
    if (n < 0 || n > max) {
        w->Short = TRUE;
        return 0;
    }
    return n;
}

/* A block of its own (SaveVarsWide, SaveModBlock) if one is here: its tag, how
 * many, `unit` bytes each, a check. */
static void SaveWalkBlock(T_SAVE_WALK *w, U32 tag, S32 max, S32 unit) {
    U16 n;

    if (w->Short || w->Left < 6 || (U32)SaveWalkLong(w->Ptr) != tag)
        return;
    memcpy(&n, w->Ptr + 4, 2);
    if (n > max)
        w->Short = TRUE;
    SaveWalkSkip(w, 6 + (S32)n * unit + 4);
}

/* From after the save's variables past its scene (SaveContexteScene) */
static void SaveWalkScene(T_SAVE_WALK *w, S32 wire) {
    S32 n, i;

    SaveWalkSkip(w, SAVE_CTX_BEFORE_OBJETS);

    n = SaveWalkCount(w, 4, MAX_OBJETS);
    SaveWalkSkip(w, n * (SAVEGAME_OBJ_SCALAR_PREFIX +
                         (wire ? (S32)sizeof(T_OBJ_3D_WIRE32)
                               : (S32)(sizeof(T_OBJ_3D) - sizeof(((T_OBJ_3D *)0)->CurrentFrame)))));

    SaveWalkCount(w, 4, MAX_PATCHES);
    SaveWalkSkip(w, SaveWalkCount(w, 4, INT_MAX)); /* the patches' own size */

    n = SaveWalkCount(w, 1, MAX_EXTRAS);
    SaveWalkSkip(w, n * (wire ? (S32)sizeof(T_EXTRA_WIRE32) : (S32)sizeof(T_EXTRA)));

    n = SaveWalkCount(w, 4, MAX_ZONES);
    SaveWalkSkip(w, n * 4 * 4);

    n = SaveWalkCount(w, 1, MAX_INCRUST_DISP);
    SaveWalkSkip(w, n * (S32)sizeof(T_INCRUST_DISP));

    n = SaveWalkCount(w, 1, MAX_FLOWS);
    for (i = 0; i < n; i++) {
        SaveWalkSkip(w, wire ? (S32)sizeof(S_PART_FLOW_WIRE32) : (S32)sizeof(S_PART_FLOW));
        SaveWalkSkip(w, SaveWalkCount(w, 1, MAX_FLOW_DOTS) * (S32)sizeof(S_ONE_DOT));
    }
}

/* Does a whole save, from after its variables to its last byte, fit in what `w`
 * has left? Walks the sizes LoadContexte and LoadGame read, and changes nothing. */
static S32 SaveLoadWalk(T_SAVE_WALK w, S32 wire, U32 *left) {
    S32 valid;

    SaveWalkScene(&w, wire);
    SaveWalkSkip(&w, SAVE_CTX_AFTER_FLOWS);

    /* The last valid position, after the context (SaveGame) */
    if (w.Short || w.Left < 8)
        return FALSE;
    valid = SaveWalkLong(w.Ptr);
    SaveWalkSkip(&w, 8);
    if (!valid) {
        SaveWalkSkip(&w, 4); /* ValideCube */
        SaveWalkSkip(&w, SaveWalkCount(&w, 4, SIZE_BUFFER_VALIDE_POS));
    }

    *left = w.Left;
    return !w.Short;
}

/* The buggy as the save has it, from `after`, the byte after its variables: read
 * past a scene that isn't taken from the save, changed since. Without it nobody
 * had a buggy any more: one parked on an island was gone, and one he was saved at
 * the wheel of went as he got out of it. */
static void LoadBuggyOnly(const U8 *after) {
    T_SAVE_WALK start, w;
    U32 left;
    S32 wire;

    if (after == NULL || g_save_read_limit == NULL || after >= g_save_read_limit)
        return;
    if ((NumVersion & MASK_NUM_VERSION) != NUM_VERSION)
        return;
    start.Ptr = after;
    start.Left = (U32)(g_save_read_limit - after);
    start.Short = FALSE;
    wire = SaveLoadWalk(start, TRUE, &left);
    if (!wire && !(SaveLoadWalk(start, FALSE, &left) && !left))
        return;
    w = start;
    SaveWalkScene(&w, wire);
    SaveWalkSkip(&w, SAVE_CTX_FLOWS_TO_BUGGY);
    if (w.Short || w.Left < 1 + MAX_BUGGYS * sizeof(S_BUGGY))
        return;
    /* (its object's number is the scene's to say again: INIT_BUGGY) */
    NumBuggy = (U8)(*w.Ptr & ~BUGGY_PRESENT);
    memcpy(ListBuggy, w.Ptr + 1, MAX_BUGGYS * sizeof(S_BUGGY));
    ListBuggy[0].Speed = 0;
    ListBuggy[0].SpeedInc = 0;
    Log_Info("save: scene %d has changed since; it starts afresh, with the buggy as saved (%d, scene %d at %d,%d,%d)",
             (int)NumCube, (int)NumBuggy, (int)ListBuggy[0].Cube, (int)ListBuggy[0].X, (int)ListBuggy[0].Y, (int)ListBuggy[0].Z);
}

/* Is the save from PtrSave, at its picture, to the read limit a whole one? */
static S32 SaveLoadPayloadIsWhole(void) {
    T_SAVE_WALK w;
    U32 left;

    if (!SaveLoadRoom((size_t)(160 * 120) + SAVE_CTX_VARS + SAVE_CTX_START_X + 4))
        return FALSE;
    /* Another version's layout is not known here: LoadContexte has its try. */
    if ((NumVersion & MASK_NUM_VERSION) != NUM_VERSION)
        return TRUE;
    w.Ptr = PtrSave + 160 * 120;
    w.Left = (U32)(g_save_read_limit - w.Ptr);
    w.Short = FALSE;
    SaveWalkSkip(&w, SAVE_CTX_VARS);
    SaveWalkBlock(&w, SAVE_VARX_TAG, MAX_VARS_GAME - RETAIL_VARS_GAME, sizeof(S16));
    SaveWalkBlock(&w, SAVE_RMOD_TAG, SAVE_RMOD_MAX, 1);
    if (w.Short || w.Left < (U32)SAVE_CTX_START_X + 4)
        return FALSE;
    /* A game set to begin at the scene's start is read no further than that
     * (LoadContexte). */
    if (SaveWalkLong(w.Ptr + SAVE_CTX_START_X) == -1)
        return TRUE;
    if (SaveLoadWalk(w, TRUE, &left))
        return TRUE;
    /* The 64-bit layout of an early build. A cut 32-bit save can seem to fit it,
     * with bytes to spare, so it has to end where the file does. */
    return SaveLoadWalk(w, FALSE, &left) && !left;
}

/* The name inside a save, its first bytes read and no more. FALSE for a file
 * that is no save: too short, or no end to the name. */
S32 ReadSaveName(const char *path, char *name) {
    U8 head[5 + MAX_SIZE_PLAYER_NAME + 1];
    S32 handle, n;

    handle = OpenRead(path);
    if (!handle)
        return FALSE;
    n = (S32)Read(handle, head, sizeof(head));
    Close(handle);
    if (n <= 5 || !memchr(head + 5, 0, (size_t)(n - 5)))
        return FALSE;
    strcpy(name, (const char *)head + 5);
    return TRUE;
}

#endif /* !EDITLBA2 */

/*──────────────────────────────────────────────────────────────────────────*/
// Resultat pas terrible
#ifndef EDITLBA2
void RemapPicture(U8 *buf, U32 size) {
    S32 n;
    U8 newpal[256];
    U8 *ptr;
    U8 r, v, b;

    //	if( PtrPal==PtrPalNormal )	return ;
    // Mettre un moyen plus clean !!!!!!
    if (!memcmp(PtrPal, PtrPalNormal, 768))
        return;

    ptr = PtrPal;
    for (n = 0; n < 768; n++)
        *ptr++ >>= 2;

    ptr = PtrPalNormal;
    for (n = 0; n < 768; n++)
        *ptr++ >>= 2;

    //	ptr = PtrPal+10*3 ;
    ptr = PtrPal;
    //	for( n=10; n<245; n++ )
    for (n = 0; n < 255; n++) {
        // ATTENTION: ne pas passer les (*ptr++) directement en
        // parametre sinon, l'empilage du C passerait b,v,r
        r = *ptr++;
        v = *ptr++;
        b = *ptr++;

        newpal[n] = SearchBoundColRGB(r, v, b,
                                      PtrPalNormal, 0, 255);
        //		newpal[n] = SearchBoundColRGB( r, v, b,
        //					       PtrPalNormal, 10, 245 ) ;
    }

    for (n = 0; n < size; n++, buf++) {
        *buf = newpal[*buf];
    }

    ptr = PtrPal;
    for (n = 0; n < 768; n++)
        *ptr++ <<= 2;

    ptr = PtrPalNormal;
    for (n = 0; n < 768; n++)
        *ptr++ <<= 2;
}

#ifdef DEMO
S32 SetDemoSaveGame(S32 num) {
    NewDemoSave = CurrentDemoSave = num;

    if (num < NB_DEMOSAVE) {
        GetSavePath(GamePathname, ADELINE_MAX_PATH, ListDemoSave[CurrentDemoSave]);
        return TRUE;
    }

    return FALSE;
}
#endif // DEMO

/*══════════════════════════════════════════════════════════════════════════*
	  █▀▀▀▄  █    ██▀▀▀ █  ▄▀       █▀▀▀▀ █   █ ██▄ █ █▀▀▀▀ ██▀▀▀
	  ██  █  ██   ▀▀▀▀█ ██▀▄        ██▀▀  ██  █ ██▀██ ██    ▀▀▀▀█
	  ▀▀▀▀   ▀▀   ▀▀▀▀▀ ▀▀  ▀       ▀▀    ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/
/* --no-autosave: stop a run writing the player's save slots as a side effect of merely
   being run. An in-game scene transition calls AutoSaveGame(), so a --load + --tick run that
   walks the hero through a door rewrites autosave.lba on a real install.

   Only the IMPLICIT writes are suppressed. AutoSaveGame is implicit by definition, so it
   checks here. CurrentSaveGame is not: the menu calls it alongside a deliberate Save, and
   suppressing that would leave the Resume slot pointing at an older game than the save the
   player just made. Its implicit callers check Save_AutoDisabled() instead. SaveGame() is
   always explicit (menu Save, and the console's `savebug`, which writes to the bugs
   directory rather than a player slot), so it is never suppressed. */
static S32 AutoSavesDisabled = 0;

void Save_SetAutoDisabled(S32 disabled) {
    AutoSavesDisabled = disabled ? 1 : 0;
}

S32 Save_AutoDisabled(void) {
    return AutoSavesDisabled;
}

// Version Jeu uniquement
void AutoSaveGame() {
#ifndef DEMO
    if (AutoSavesDisabled)
        return;

    U8 memonumversion = NumVersion;
    char memoplayername[MAX_SIZE_PLAYER_NAME + 1];
    char memogamepathname[ADELINE_MAX_PATH];

    if (DemoSlide OR PLAY_THE_END)
        return;

    SaveTimer();

    strcpy(memoplayername, PlayerName);
    strcpy(memogamepathname, GamePathname);

    GetSavePath(GamePathname, ADELINE_MAX_PATH, AUTOSAVE_FILENAME);
    strcpy(PlayerName, AUTOSAVE_NAME);

#ifdef DEBUG_TOOLS
    {
        // ATTENTION : tempo uniquement interne a adeline
        char *pt;

        DefFileBufferInit("C:\\DOS\\EXTEND\\NAME.ME", BufSpeak, 640 * 480);

        pt = DefFileBufferReadString("Poste");

        if (pt AND * pt) {
            strcat(PlayerName, " ");
            strncat(PlayerName, pt, MAX_SIZE_PLAYER_NAME - 9);
        }
    }
#endif

    NumVersion = NUM_VERSION; // Sauvegarde non compactee

    SaveGame(FALSE);

    NumVersion = memonumversion;
    strcpy(PlayerName, memoplayername);
    strcpy(GamePathname, memogamepathname);

    RestoreTimer();
#endif // DEMO
}

/*──────────────────────────────────────────────────────────────────────────*/
void CurrentSaveGame() {
    CurrentSaveGameTo(CURRENTSAVE_FILENAME);
}

/* The current save written to another file of the saves' folder, the same save in every
   other way: CURRENTSAVE_NAME inside it, so it can be copied over current.lba and resumed
   from as the menu's Resume resumes current.lba. The race game's Story Mode keeps its own
   place this way (RACEGAME.CPP RaceGame_SceneEntered, story.lba): its Continue copies that
   file over current.lba and resumes it, and the races played between keep current.lba for
   themselves. */
void CurrentSaveGameTo(const char *filename) {
    U8 memonumversion = NumVersion;
    char memoplayername[MAX_SIZE_PLAYER_NAME + 1];
    char memogamepathname[ADELINE_MAX_PATH];

    if (DemoSlide OR PLAY_THE_END)
        return;

    SaveTimer();

    strcpy(memoplayername, PlayerName);
    strcpy(memogamepathname, GamePathname);

    GetSavePath(GamePathname, ADELINE_MAX_PATH, filename);
    strcpy(PlayerName, CURRENTSAVE_NAME);

#ifdef DEBUG_TOOLS
    {
        // ATTENTION : tempo uniquement interne a adeline
        char *pt;

        DefFileBufferInit("C:\\DOS\\EXTEND\\NAME.ME", BufSpeak, 640 * 480);

        pt = DefFileBufferReadString("Poste");

        if (pt AND * pt) {
            strcat(PlayerName, " ");
            strncat(PlayerName, pt, MAX_SIZE_PLAYER_NAME - 9);
        }
    }
#endif

    NumVersion = NUM_VERSION; // Sauvegarde non compactee

    SaveGame(FALSE);

    NumVersion = memonumversion;
    strcpy(PlayerName, memoplayername);
    strcpy(GamePathname, memogamepathname);

    RestoreTimer();
}
#endif // EDITLBA2

/*──────────────────────────────────────────────────────────────────────────*/
S32 SaveGame(S32 flagmess) {
    S32 written;
    U8 *sizeptr = NULL; // both set and used only when SAVE_COMPRESS is on
    U8 *memoptr = NULL;
    S32 sizefile = 0;
#ifndef EDITLBA2
    S32 savetimerrefhr;
    //	char string[30] ;
    //	S32	x0, y0, x1, y1 ;

    // Image 160x120: capture the whole framebuffer (whatever its width) into the
    // 160x120 save thumbnail. ScaleBox handles non-square scaling — at wider
    // widths the captured frame is squeezed horizontally into the same 4:3
    // thumbnail box; the result is still recognisable in the save-load list and
    // matches the dimensions DrawScreenSave expects.
    //
    // Scale into ImageStaging, not BufSpeak+50000: ScaleBox writes its 160-wide
    // output at a ModeDesiredX row stride, so the scratch must hold
    // 120*ModeDesiredX bytes. The old BufSpeak+50000 → +150000 layout left only
    // a 100 KB gap, which overflowed once ModeDesiredX exceeded ~833 (16:9
    // widescreen, ~848-856), corrupting the bottom rows of the thumbnail.
    // ImageStaging (640*480) holds the scratch for every supported width and is
    // idle during a save. See tests/save_thumbnail.
    // (on a GPU renderer, the picture as the screen shows it -- Log over the GPU's frame: Log alone was black wherever the GPU drew,
    // every outdoor save made on OpenGL, FLOW_A.CPP GpuOverlay_ScreenIndexed)
    // (the saves of one moment, a scene entered, have one picture: made for the first, the GPU's frame read back once)
    static U8 picture[160 * 120];
    static S32 pictureOf = 0;
    if (SaveWriter_Collecting() AND pictureOf == SaveWriter_Collecting()) {
        memcpy(BufSpeak + 150000L, picture, sizeof picture);
    } else {
        static U8 *shown = NULL;
        static size_t shownSize = 0;
        const size_t need = (size_t)ModeDesiredX * (size_t)ModeDesiredY;
        if (GpuRenderer_IsActive() AND shownSize < need) {
            free(shown);
            shown = (U8 *)malloc(need);
            shownSize = shown ? need : 0;
        }
        extern S32 GpuOverlay_ScreenIndexed(U8 *dst, S32 asShown);
        const S32 gpu = GpuRenderer_IsActive() AND shown AND GpuOverlay_ScreenIndexed(shown, TRUE);
        ScaleBox(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1, gpu ? (void *)shown : Log, 0, 0, 159, 119, ImageStaging);
        SaveBlock(ImageStaging, BufSpeak + 150000L, 0, 0, 159, 119);
        RemapPicture(BufSpeak + 150000L, 160 * 120);
        pictureOf = SaveWriter_Collecting();
        memcpy(picture, BufSpeak + 150000L, sizeof picture);
    }

    if (flagmess) {
/*		strcpy( string, "Sauvegarde en cours ..." ) ;
		ColorFont( LBAWHITE ) ;
		// cadre
		x0 = 320 - SizeFont( string )/2 - 50 ;
		x1 = 320 + SizeFont( string )/2 + 50 ;
		y0 = 240-25 ;
		y1 = 240+25 ;
		ShadeBoxBlk( 0, 0, 639, 479, SCREEN_SHADE_LVL ) ;
		BackupAngles( x0, y0, x1, y1 ) ;
		ShadeBoxBlk( x0, y0, x1, y1, MENU_SHADE_LVL ) ;
		DrawCadre( x0, y0, x1, y1, ALL_ANGLES ) ;
		RestoreAngles( x0, y0, x1, y1 ) ;
		Font( x0+50, y0+7, string ) ;
		BoxStaticFullflip() ;
*/	}

/* Close the bracket to read the clock the save should carry, then put it back. That is
   only a round trip while a bracket is open. RestoreTimer no-ops at depth 0, so the
   trailing SaveTimer has nothing to restore and raises the floor to 1 instead: the pair
   is net +1 rather than net 0, and every nested RestoreTimer for the life of the process
   is then inert, because only the outermost one rewinds the clock.

   Nothing complains when that happens. RestoreTimer guards on CmptMemoTimerRef and an
   extra one is free, but SaveTimer does `if (!CmptMemoTimerRef++)` and increments
   whatever the depth, so the mistake is silent at the point it is made and surfaces as a
   clock that stopped rewinding, arbitrarily far away.

   At depth 0 there is nothing to close and TimerRefHR is already the value the bracket
   would have restored, so reading it directly is the same answer without the side
   effect. */
if (CmptMemoTimerRef) {
    RestoreTimer();
    savetimerrefhr = TimerRefHR;
    SaveTimer();
} else {
    savetimerrefhr = TimerRefHR;
}

PtrSave = BufSpeak + 50000L; // old Screen
#else
    PtrSave = (U8 *)Screen;
#endif

if (flagmess) // non AUTOSAVE ni CURRENTSAVE
{
    NumVersion &= SAVE_COMPRESS; // ecrase old num version
    NumVersion |= NUM_VERSION;
}

LbaWriteByte(NumVersion);

#ifdef EDITLBA2
LbaWriteLong(NewCube);
#else
    LbaWriteLong(NumCube);
#endif

LbaWrite(PlayerName, strlen(PlayerName) + 1);

if (NumVersion & SAVE_COMPRESS) {
    sizeptr = PtrSave;
    LbaWriteLong(sizefile);
    memoptr = PtrSave;
}

#ifndef EDITLBA2
LbaWrite(BufSpeak + 150000L, 160 * 120);
#else
    LbaWrite(PtrScreenSave, 160 * 120);
#endif

#ifdef EDITLBA2
SaveContexte(KeepTimerRefHR);
#else
    SaveContexte(savetimerrefhr);
#endif

// sauve position valide si nécessaire
LbaWriteLong(ValidePos);
LbaWriteLong(LastValidePos);

if (!ValidePos) {
    LbaWriteLong(ValideCube);
    LbaWriteLong(SizeOfBufferValidePos);
    LbaWrite(BufferValidePos, SizeOfBufferValidePos);
}

if (NumVersion & SAVE_COMPRESS) // Version compactee
{
    S32 size;

    sizefile = PtrSave - memoptr;

    size = Compress_LZSS((char *)memoptr, (char *)PtrSave, sizefile);
    memcpy(memoptr, PtrSave, size);

    PtrSave = sizeptr;
    LbaWriteLong(sizefile);
    PtrSave = memoptr + size;
}

#ifndef EDITLBA2
/* (on entering a scene, by the saves' own thread: SAVEWRITER.H) */
written = SaveWriter_Collecting() && SaveWriter_Post(GamePathname, BufSpeak + 50000L, PtrSave - (BufSpeak + 50000L));
if (!written)
    written = SaveReplace(GamePathname, BufSpeak + 50000L, PtrSave - (BufSpeak + 50000L));
#else
    written = SaveReplace(GamePathname, (U8 *)Screen, PtrSave - (U8 *)Screen);
#endif

// Save audit trail. Debug level, so it's off by default and surfaces (in
// adeline.log, the terminal, and the F12 overlay alike) only at `--log-level
// debug` / `loglevel debug`. Covers every save path: AutoSaveGame
// (autosave.lba), CurrentSaveGame (current.lba), and the menu's named saves --
// GamePathname distinguishes which, NumCube which scene.
if (written)
    Log_Debug("save: wrote \"%s\" (cube %d)", GamePathname, (int)NumCube);
// (the arcade cabinet's game: the player's progress in it beside the save, ARCADE.CPP)
if (written) {
    extern void Arcade_GameSaved(const char *save);
    Arcade_GameSaved(GamePathname);
}
return written;
}

// Version 4 : LBA II only !! (LoadSize + read limit via SaveLoadFileToScreen)

#ifndef EDITLBA2
/*──────────────────────────────────────────────────────────────────────────*/
void LoadGameNumCube() {
    U8 numversion;
    S32 cube;
    S32 loaded;

    loaded = SaveLoadFileToScreen(GamePathname);
    if (!loaded) {
        SaveLoadClearReadLimit();
        return;
    }

    if (!SaveLoadReadHeader(&numversion, &cube)) {
        SaveLoadClearReadLimit();
        return;
    }

    NumVersion = numversion;
    if (!SaveLoadDecompressIfNeeded((U8 *)Screen, SaveLoadScreenBufferBytes(), loaded)) {
        SaveLoadClearReadLimit();
        return;
    }

    if (!SaveLoadPayloadIsWhole()) {
        SaveLoadClearReadLimit();
        return;
    }
    NewCube = cube;

    PtrSave += 160 * 120; // Skip Image

    // list Var game
    LbaRead(ListVarGame, RETAIL_VARS_GAME * sizeof(ListVarGame[0]));

    SaveLoadClearReadLimit();
}

/*──────────────────────────────────────────────────────────────────────────*/
/* Can the save GamePathname names be loaded? Asked before the game being played
 * is let go, and changes nothing of it. */
S32 LoadGameCheck(void) {
    U8 memonumversion = NumVersion;
    U8 numversion;
    char memoplayername[MAX_SIZE_PLAYER_NAME + 1];
    U8 *base = BufSpeak + BUFSPEAK_SAVE_OFFSET;
    S32 cube, loaded;
    S32 whole = FALSE;

    memcpy(memoplayername, PlayerName, sizeof(memoplayername));

    loaded = SaveLoadFileToBufSpeakSave(GamePathname);
    if (loaded && SaveLoadReadHeader(&numversion, &cube)) {
        NumVersion = numversion;
        whole = SaveLoadDecompressIfNeeded(base, SaveLoadSubbufferBytesFromLeadingSkip(BUFSPEAK_SAVE_OFFSET), loaded) &&
                SaveLoadPayloadIsWhole();
    }
    SaveLoadClearReadLimit();

    NumVersion = memonumversion;
    memcpy(PlayerName, memoplayername, sizeof(memoplayername));

    if (!whole) {
        Log_Warn("save: \"%s\" is cut short or damaged and cannot be loaded", GamePathname);
    } else if (!SceneIsThere(cube)) {
        /* (a map since taken out of the MAPS folder, another build's story: the
         * loader would end the game over it) */
        Log_Warn("save: \"%s\" is in scene %d, which this game has not: it cannot be loaded", GamePathname, (int)cube);
        whole = FALSE;
    }
    return whole;
}

S32 LoadGameCheckFile(const char *path) {
    char memo[ADELINE_MAX_PATH];
    S32 whole;

    snprintf(memo, sizeof(memo), "%s", GamePathname);
    snprintf(GamePathname, ADELINE_MAX_PATH, "%s", path);
    whole = LoadGameCheck();
    snprintf(GamePathname, ADELINE_MAX_PATH, "%s", memo);
    return whole;
}

/*──────────────────────────────────────────────────────────────────────────*/
S32 LoadGamePlayerName() {
#ifndef EDITLBA2
    return ReadSaveName(GamePathname, PlayerName);
#else
    U8 wbyte;
    S32 newcube;

    PtrSave = BufTempo;

    Load(GamePathname, PtrSave);

    LbaReadByte(wbyte); // num version
    LbaReadLong(newcube);

    {
        U8 *ptr = (U8 *)PlayerName;
        do {
            LbaReadByte(wbyte);
            *ptr++ = wbyte;

        } while (wbyte != 0);
    }
    return TRUE;
#endif
}
#endif

#define NB_GAME_CHOICE 5

/*──────────────────────────────────────────────────────────────────────────*/
U8 *LoadGameScreen() {
#ifdef EDITLBA2
    U8 wbyte;
    U8 *ptr;

    PtrSave = BufTempo;

    if (!Load(GamePathname, PtrSave))
        return (NULL);

    LbaReadByte(NumVersion); // num version
    LbaReadLong(NewCube);

    ptr = (U8 *)PlayerName;
    do {
        LbaReadByte(wbyte);
        *ptr++ = wbyte;

    } while (wbyte != 0);

    if (NumVersion & SAVE_COMPRESS) // Version compactee
    {
        U8 *ptrdecomp;
        S32 sizefile;
        S32 size;

        LbaReadLong(sizefile);
        size = FileSize(GamePathname) - (PtrSave - BufTempo);

        ptrdecomp = (U8 *)PtrSave + sizefile + RECOVER_AREA;
        memcpy(ptrdecomp, PtrSave, size);
        ExpandLZ(PtrSave, ptrdecomp, sizefile, 2);
    }

    return (PtrSave);
#else
    {
        S32 loaded;
        U8 numversion;
        U8 *base = BufSpeak + BUFSPEAK_SAVE_OFFSET;

        loaded = SaveLoadFileToBufSpeakSave(GamePathname);
        if (!loaded) {
            SaveLoadClearReadLimit();
            return (NULL);
        }

        if (!SaveLoadReadHeader(&numversion, &NewCube))
            goto load_screen_fail;
        NumVersion = numversion;

        if (!SaveLoadDecompressIfNeeded(base,
                                        SaveLoadSubbufferBytesFromLeadingSkip(BUFSPEAK_SAVE_OFFSET),
                                        loaded))
            goto load_screen_fail;

        if (!SaveLoadRoom(160 * 120)) /* the picture the caller draws */
            goto load_screen_fail;

        SaveLoadClearReadLimit();
        return (PtrSave);
    }
load_screen_fail:
    SaveLoadClearReadLimit();
    return (NULL);
#endif
}

/*──────────────────────────────────────────────────────────────────────────*/
S32 LoadGame(void) {
#ifndef EDITLBA2
    U8 wbyte;
    S32 wlong;
    S32 flaginit = FALSE;
    S32 savetimerrefhr;
    S32 loaded = 0;

    HQ_StopSample();

    /* A file cut short or damaged is refused wherever that shows. */
    loaded = SaveLoadFileToScreen(GamePathname);
    if (!loaded)
        goto loadgame_fail;

    if (!SaveLoadReadHeader(&wbyte, &wlong))
        goto loadgame_fail;
    NumVersion = wbyte;
    NewCube = wlong;

    if (!SaveLoadDecompressIfNeeded((U8 *)Screen, SaveLoadScreenBufferBytes(), loaded))
        goto loadgame_fail;

    if (!SaveLoadPayloadIsWhole())
        goto loadgame_fail;
    PtrSave += 160 * 120;

    flaginit = LoadContexte(&savetimerrefhr);
    if (flaginit == SAVELOAD_CTX_ERR)
        goto loadgame_fail;

    if (flaginit) {
        /* LoadContexte stopped at the scene's start (the save's own wish, or a
         * scene changed since): what follows is not the last valid position. */
        ValidePos = LastValidePos = TRUE;
    } else {
        // recupere position valide si nécessaire
        if (!SaveLoadRoom(8))
            goto loadgame_fail;
        LbaReadLong(ValidePos);
        LbaReadLong(LastValidePos);
    }

    if (!ValidePos) {
        if (!SaveLoadRoom(8))
            goto loadgame_fail;
        LbaReadLong(ValideCube);
        LbaReadLong(SizeOfBufferValidePos);
        if (SizeOfBufferValidePos < 0 || (U32)SizeOfBufferValidePos > (U32)SIZE_BUFFER_VALIDE_POS)
            goto loadgame_fail;
        if (!SaveLoadRoom((size_t)SizeOfBufferValidePos))
            goto loadgame_fail;
        LbaRead(BufferValidePos, SizeOfBufferValidePos);
        /* The program that wrote the file wrote this snapshot too. */
        ValidePosAbi = SaveLoadLastAbi();
    }

    SaveLoadClearReadLimit();

    RestartMusic = TRUE;
    ChoicePalette();

    CameraCenter(0);
    SetTimerHR(savetimerrefhr);
    // (a race-track mod's power-ups belong to the moment they were taken: RACEMOD.CPP)
    { extern void RaceMod_GameLoaded(void); RaceMod_GameLoaded(); }
    // (the arcade cabinet's game: the player's progress in it as the save left it, ARCADE.CPP)
    { extern void Arcade_GameLoaded(const char *save); Arcade_GameLoaded(GamePathname); }

    /* Put the hero's animation on the clock the rest of the scene is on.
     *
     * `InitAnim` stamps `LastTimer` from `TimerRefHR` where it runs, and for the hero that
     * is during boot, before the line above installs the save's clock. Every other actor
     * is stamped after it and comes out on the restored reading; the hero is left on
     * whatever the wall clock said between process start and scene init, which is a
     * different number on every run of the same save. Measured: two runs of one save land
     * two to three milliseconds apart here, and that is enough for him to reach an
     * animation transition a tick apart a couple of hundred ticks later.
     *
     * Shifted rather than assigned, so the interval survives: `NextTimer` is `LastTimer`
     * plus the current frame's own duration, and moving both by one delta keeps that
     * duration while moving where it starts. `Time` goes with them, being the same clock
     * read by the interpolator.
     *
     * Not a loop over every object. The others are already right, and shifting them by
     * this delta is wrong twice over: it moves anchors that are on the correct timeline,
     * and the delta itself is the distance between two saved baselines, which for the
     * shipped saves is tens of minutes and takes whichever sign the two files happen to
     * give it. Measured, that shift takes tick 0 from one diverging object to four. */
    {
        T_OBJ_3D *heroanim = &ListObjet[NUM_PERSO].Obj;

        /* Unsigned throughout. The shift is a difference between two clock readings and
           wraps rather than overflowing, where routing it through S32 would be undefined
           for the large deltas this can legitimately carry: the gap between two saved
           baselines runs to tens of minutes in either direction. */
        U32 shift = (U32)TimerRefHR - heroanim->LastTimer;

        if (shift) {
            heroanim->LastTimer += shift;
            heroanim->NextTimer += shift;
            heroanim->Time += shift;
        }
    }

    /* The last valid position is this place, when the save has him on one: the save holds none then, and it is only taken as he moves off
     * it. A death before that (UseOneClover) puts back what was taken last otherwise -- the new game's start, every variable with it. */
    if (ValidePos && ListObjet[NUM_PERSO].LifePoint > 0) {
        memcpy(&ValideHero, &ListObjet[NUM_PERSO], sizeof(T_OBJET));
        SaveValidePos();
    }

    SaveTimer();

    return flaginit;

loadgame_fail:
    SaveLoadClearReadLimit();
    return LOADGAME_ERR_CONTEXT;
#else
    U8 *ptr;
    U8 wbyte;

    Load(GamePathname, (U8 *)Screen);
    PtrSave = (U8 *)Screen;

    LbaReadByte(NumVersion); // num version
    LbaReadLong(NewCube);

    ptr = (U8 *)PlayerName;
    do {
        LbaReadByte(wbyte);
        *ptr++ = wbyte;

    } while (wbyte != 0);

    if (NumVersion & SAVE_COMPRESS) // Version compactee
    {
        U8 *ptrdecomp;
        S32 sizefile;
        S32 size;

        LbaReadLong(sizefile);
        size = FileSize(GamePathname) - (PtrSave - (U8 *)Screen);

        ptrdecomp = (U8 *)PtrSave + sizefile + RECOVER_AREA;
        memcpy(ptrdecomp, PtrSave, size);
        ExpandLZ(PtrSave, ptrdecomp, sizefile, 2);

        SizeFile = sizefile + (PtrSave - (U8 *)Screen - sizeof(sizefile));
        CompressedSizeFile = size + (PtrSave - (U8 *)Screen);
    } else {
        SizeFile = FileSize(GamePathname);
        CompressedSizeFile = 0;
    }

    PtrSave += 160 * 120;

    LoadContexte(&KeepTimerRefHR);

    // recupere position valide si nécessaire
    LbaReadLong(ValidePos);
    LbaReadLong(LastValidePos);

    if (!ValidePos) {
        LbaReadLong(ValideCube);
        LbaReadLong(SizeOfBufferValidePos);
        LbaRead(BufferValidePos, SizeOfBufferValidePos);
    }

    return FALSE;
#endif
}

/*──────────────────────────────────────────────────────────────────────────*/
S32 LoadGameOldVersion(void) {
    T_INV_OBJ *ptri;
    T_ARROW *ptra;
    S32 n;
    U8 *ptr;
    S32 savetimerrefhr;
    S32 wlong;
    U8 wbyte;
#ifndef EDITLBA2
    S32 loaded_ov = 0;
#endif

#ifndef EDITLBA2
    loaded_ov = SaveLoadFileToScreen(GamePathname);
    if (!loaded_ov) {
        SaveLoadClearReadLimit();
        return FALSE;
    }
#else
    Load(GamePathname, (U8 *)Screen);
    PtrSave = (U8 *)Screen;
#endif

    LbaReadByte(NumVersion); // num version
    LbaReadLong(NewCube);

#ifndef EDITLBA2
    if (!SaveLoadReadPlayerName()) {
        SaveLoadClearReadLimit();
        return FALSE;
    }
#else
    ptr = (U8 *)PlayerName;
    do {
        LbaReadByte(wbyte);
        *ptr++ = wbyte;

    } while (wbyte != 0);
#endif

#ifndef EDITLBA2
    if (!SaveLoadDecompressIfNeeded((U8 *)Screen, SaveLoadScreenBufferBytes(), loaded_ov)) {
        SaveLoadClearReadLimit();
        return FALSE;
    }
#else
    if (NumVersion & SAVE_COMPRESS) // Version compactee
    {
        U8 *ptrdecomp;
        S32 sizefile;
        S32 size;

        LbaReadLong(sizefile);
        size = FileSize(GamePathname) - (PtrSave - (U8 *)Screen);

        ptrdecomp = (U8 *)PtrSave + sizefile + RECOVER_AREA;
        memcpy(ptrdecomp, PtrSave, size);
        ExpandLZ(PtrSave, ptrdecomp, sizefile, 2);

        SizeFile = sizefile + (PtrSave - (U8 *)Screen - sizeof(sizefile));
        CompressedSizeFile = size + (PtrSave - (U8 *)Screen);
    } else {
        SizeFile = FileSize(GamePathname);
        CompressedSizeFile = 0;
    }
#endif

    PtrSave += 160 * 120;

    // list Var game and cube
#ifdef EDITLBA2
    LbaRead(SaveListVarGame, RETAIL_VARS_GAME * sizeof(SaveListVarGame[0]));
    LbaRead(SaveListVarCube, MAX_VARS_CUBE * sizeof(SaveListVarCube[0]));
#else
    LbaRead(ListVarGame, RETAIL_VARS_GAME * sizeof(ListVarGame[0]));
    memset(&ListVarGame[RETAIL_VARS_GAME], 0, (MAX_VARS_GAME - RETAIL_VARS_GAME) * sizeof(ListVarGame[0]));
    LbaRead(ListVarCube, MAX_VARS_CUBE * sizeof(ListVarCube[0]));
#endif

    LbaReadByte(Comportement);

#ifndef EDITLBA2
    SaveComportement = Comportement;
#endif

    LbaReadLong(wlong);

    NbGoldPieces = wlong & 0xFFFF;
    NbZlitosPieces = (wlong >> 16) & 0xFFFF;

    LbaReadByte(MagicLevel);
    LbaReadByte(MagicPoint);
    LbaReadByte(NbLittleKeys);
    LbaReadWord(NbCloverBox);

    LbaReadLong(SceneStartX);
    LbaReadLong(SceneStartY);
    LbaReadLong(SceneStartZ);

    LbaReadLong(StartXCube);
    LbaReadLong(StartYCube);
    LbaReadLong(StartZCube);

    LbaReadByte(Weapon);

    LbaReadLong(savetimerrefhr);

    LbaReadByte(NumObjFollow);

    LbaReadByte(SaveComportementHero);
    LbaReadByte(SaveBodyHero);

    ptra = TabArrow;

    for (n = 0; n < (MAX_OBJECTIF + MAX_CUBE); n++, ptra++) {
        LbaReadByte(wbyte);
        wbyte &= 3; // seuls les 2 bits de poids faible sont
                    // susceptibles de bouger
        ptra->FlagHolo |= wbyte;
    }

    // used inventory
    ptri = TabInv;

    for (n = 0; n < MAX_INVENTORY; n++, ptri++) {
        LbaReadLong(ptri->PtMagie);
        LbaReadLong(ptri->FlagInv);
        LbaReadWord(ptri->IdObj3D);
    }

    // Init position StartPos
#ifndef EDITLBA2
    //	SceneStartX = CubeStartX ;
    //	SceneStartY = CubeStartY ;
    //	SceneStartZ = CubeStartZ ;
    ListObjet[NUM_PERSO].Obj.X = SceneStartX;
    ListObjet[NUM_PERSO].Obj.Y = SceneStartY;
    ListObjet[NUM_PERSO].Obj.Z = SceneStartZ;

    StartXCube = ListObjet[NumObjFollow].Obj.X / SIZE_BRICK_XZ;
    StartYCube = (ListObjet[NumObjFollow].Obj.Y + SIZE_BRICK_Y) / SIZE_BRICK_Y;
    StartZCube = ListObjet[NumObjFollow].Obj.Z / SIZE_BRICK_XZ;

    if (FlagChgCube == 2 OR FlagChgCube == 0) {
        CameraCenter(1);
    } else {
        CameraCenter(0);
    }
#else
    SceneStartX = -1;
#endif

#ifndef EDITLBA2
    SaveLoadClearReadLimit();
#endif
    return TRUE;
}

/*──────────────────────────────────────────────────────────────────────────*/
// Sauvegarde de l'etat du jeu dans PtrSave
/* The most SaveContexteScene can write for the scene as it is now: every object
 * at the wire stride, every patch, and the extras', incrusts' and flows' tables
 * full. */
S32 SaveContexteSceneRoom(void) {
    S32 size = 4 + NbObjets * (SAVEGAME_OBJ_SCALAR_PREFIX + (S32)sizeof(T_OBJ_3D_WIRE32)) + 4 + 4;
    S32 n;

    for (n = 0; n < NbPatches; n++)
        size += ListPatches[n].Size;

    size += 1 + MAX_EXTRAS * (S32)sizeof(T_EXTRA_WIRE32);
    size += 4 + NbZones * 4 * 4;
    size += 1 + MAX_INCRUST_DISP * (S32)sizeof(T_INCRUST_DISP);
    size += 1 + MAX_FLOWS * ((S32)sizeof(S_PART_FLOW_WIRE32) + 1 + MAX_FLOW_DOTS * (S32)sizeof(S_ONE_DOT));

    return size;
}

/* The scene's own state as a save carries it: its objects, the patches its
 * scripts made, its extras, zones, incrusts and flows. SaveContexte writes it
 * between the darts and the camera; SceneKeep_Leave (SCENEKEEP.CPP) writes
 * it alone, to keep a scene that was left. */
void SaveContexteScene(void) {
    T_OBJET *ptrobj;
    S_PART_FLOW *ptrf;
    T_ZONE *ptrz;
    S32 n;
#ifndef EDITLBA2
    U8 wbyte;
    U8 wbyte2;
    U8 *saveptr;
    U8 *saveptr2;
    T_PATCH *ptrpatch;
    T_EXTRA *ptre;
    T_INCRUST_DISP *ptrdisp;
    S_ONE_DOT *ptrpt;
    S32 i;
#endif

    // Objets
    LbaWriteLong(NbObjets); // nb d'objets pour EditLba2

    ptrobj = ListObjet;

    for (n = 0; n < NbObjets; n++, ptrobj++) {
        LbaWriteByte(ptrobj->GenBody);
        LbaWriteByte(ptrobj->Col);
        LbaWriteWord(ptrobj->GenAnim);
        LbaWriteWord(ptrobj->NextGenAnim);
        LbaWriteLong(ptrobj->OldPosX);
        LbaWriteLong(ptrobj->OldPosY);
        LbaWriteLong(ptrobj->OldPosZ);
        LbaWriteLong(ptrobj->Info);
        LbaWriteLong(ptrobj->Info1);
        LbaWriteLong(ptrobj->Info2);
        LbaWriteLong(ptrobj->Info3);

        LbaWrite(&(ptrobj->Coord), sizeof(ptrobj->Coord));

        LbaWriteWord(ptrobj->SizeSHit);
        LbaWriteByte(ptrobj->HitBy);
        LbaWriteByte(ptrobj->HitForce);
        LbaWriteWord(ptrobj->LifePoint);
        LbaWriteWord(ptrobj->OptionFlags);

        //	U8	*PtrAnimAction ;

        LbaWriteWord(ptrobj->Sprite);
        LbaWriteWord(ptrobj->OffsetLabelTrack);

        //	T_OBJ_3D Obj	;
        //	U8	*PtrFile3D ;

        LbaWriteLong(ptrobj->IndexFile3D);

        //	S16	NbBonus ;
        LbaWriteByte(ptrobj->Armure);
        //	U8	CoulObj ;

        LbaWriteWord(ptrobj->XMin);
        LbaWriteWord(ptrobj->XMax);
        LbaWriteWord(ptrobj->YMin);
        LbaWriteWord(ptrobj->YMax);
        LbaWriteWord(ptrobj->ZMin);
        LbaWriteWord(ptrobj->ZMax);

        LbaWriteLong(ptrobj->OldBeta);
        LbaWrite(&(ptrobj->BoundAngle), sizeof(ptrobj->BoundAngle));
        //	U8	*PtrTrack ;
        LbaWriteWord(ptrobj->OffsetTrack);
        LbaWriteWord(ptrobj->SRot);
        LbaWriteWord(ptrobj->OffsetLife);
        LbaWriteWord(ptrobj->AnimDial);
        LbaWriteWord(ptrobj->CarryBy);
        LbaWriteByte(ptrobj->Move);
        LbaWriteByte(ptrobj->ObjCol);
        LbaWriteWord(ptrobj->ZoneSce);
        LbaWriteWord(ptrobj->LabelTrack);
        LbaWriteWord(ptrobj->MemoLabelTrack);
        LbaWriteWord(ptrobj->MemoComportement);
        LbaWriteLong(ptrobj->Flags);
        LbaWriteLong(ptrobj->WorkFlags);
        LbaWriteWord(ptrobj->DoorWidth);
        LbaWriteByte(ptrobj->FlagAnim);
        LbaWriteByte(ptrobj->CodeJeu);
        LbaWrite(&(ptrobj->ExeSwitch), sizeof(ptrobj->ExeSwitch));

        //	S16	MessageChapter[MAX_CHAPTER] ;

        LbaWriteLong(ptrobj->SampleAlways);
        LbaWriteByte(ptrobj->SampleVolume);

        //	T_ZONE	*PtrZoneRail ;

        // on ne veut pas sauver le champ CurrentFrame ; the 136-byte wire form
        // drops it and emits the 32-bit retail layout regardless of host word size.
#ifndef EDITLBA2
        {
            T_OBJ_3D_WIRE32 w32;
            SavegameObj3dToWire32(&(ptrobj->Obj), &w32);
            LbaWrite(&w32, sizeof(w32));
        }
#else
        LbaWrite(&(ptrobj->Obj), sizeof(ptrobj->Obj) - sizeof(ptrobj->Obj.CurrentFrame));
#endif
    }

    //------------- PATCHES -------------
    LbaWriteLong(NbPatches);

#ifdef EDITLBA2
    LbaWriteLong(SizePatches);
    LbaWrite(BufferPatches, SizePatches);
#else
    saveptr = PtrSave;
    PtrSave += 4;

    ptrpatch = ListPatches;

    for (n = 0; n < NbPatches; n++, ptrpatch++) {
        switch (ptrpatch->Size) {
        case 1:
            LbaWriteByte(*(PtrScene + ptrpatch->Offset));
            break;

        case 2:
            LbaWriteWord(*(S16 *)(PtrScene + ptrpatch->Offset));
            break;

        case 4:
            LbaWriteLong(*(S32 *)(PtrScene + ptrpatch->Offset));
            break;

        default:
            LbaWrite(PtrScene + ptrpatch->Offset, ptrpatch->Size);
        }
    }

    *(U32 *)saveptr = (U32)(PtrSave - saveptr - 4);
#endif
    //-----------------------------------

    // Extras
#ifdef EDITLBA2
    LbaWriteByte(NbExtras);
    LbaWrite(ListExtra, sizeof(T_EXTRA) * NbExtras);
#else
    saveptr = PtrSave++;
    wbyte = 0;
    ptre = ListExtra;

    for (n = 0; n < MAX_EXTRAS; n++, ptre++) {
        if (ptre->Sprite != -1) {
            T_EXTRA_WIRE32 ew32;
            SavegameExtraToWire32(ptre, &ew32);
            LbaWrite(&ew32, sizeof(ew32));
            wbyte++;
        }
    }

    *saveptr = wbyte;
#endif

    // Zones
    LbaWriteLong(NbZones); // pour EditLba2

    ptrz = ListZone;

    for (n = 0; n < NbZones; n++, ptrz++) {
        LbaWriteLong(ptrz->Info1);
        LbaWriteLong(ptrz->Info2);
        LbaWriteLong(ptrz->Info3);
        LbaWriteLong(ptrz->Info7);
    }

    // Incrust
#ifdef EDITLBA2
    LbaWriteByte(NbIncrust);
    LbaWrite(ListIncrustDisp, sizeof(T_INCRUST_DISP) * NbIncrust);
#else
    saveptr = PtrSave++;
    wbyte = 0;
    ptrdisp = ListIncrustDisp;

    for (n = 0; n < MAX_INCRUST_DISP; n++, ptrdisp++) {
        if (ptrdisp->Num != -1) {
            LbaWrite(ptrdisp, sizeof(T_INCRUST_DISP));
            wbyte++;
        }
    }

    *saveptr = wbyte;
#endif

    // Flows
    ptrf = ListPartFlow;

#ifndef EDITLBA2
    saveptr = PtrSave++;
    wbyte = 0;

    for (n = 0; n < MAX_FLOWS; n++, ptrf++) {
        if (ptrf->NbDot > 0) {
            S_PART_FLOW_WIRE32 fw32;
            SavegameFlowToWire32(ptrf, &fw32);
            LbaWrite(&fw32, sizeof(fw32));

            ptrpt = ptrf->PtrListDot;
            wbyte2 = 0;
            saveptr2 = PtrSave++;

            for (i = 0; i < ptrf->NbDot; i++, ptrpt++) {
                if (ptrpt->Mode) {
                    LbaWrite(ptrpt, sizeof(S_ONE_DOT));
                    wbyte2++;
                }
            }

            *saveptr2 = wbyte2;
            wbyte++;
        }
    }

    *saveptr = wbyte;
#else
    LbaWriteByte(NbFlows);

    for (n = 0; n < NbFlows; n++, ptrf++) {
        LbaWrite(ptrf, sizeof(S_PART_FLOW));

        LbaWriteByte(NbDots[n]);
        LbaWrite(ListPtrListDot[n], sizeof(S_ONE_DOT) * NbDots[n]);
    }
#endif
}

/*──────────────────────────────────────────────────────────────────────────*/

void SaveContexte(S32 savetimerrefhr) {
    T_INV_OBJ *ptri;
    T_DART *ptrd;
    T_ARROW *ptra;
    S32 n;

    // list vars game et cube
#ifdef EDITLBA2
    LbaWrite(SaveListVarGame, RETAIL_VARS_GAME * sizeof(SaveListVarGame[0]));
    LbaWrite(SaveListVarCube, MAX_VARS_CUBE * sizeof(SaveListVarCube[0]));
#else
    LbaWrite(ListVarGame, RETAIL_VARS_GAME * sizeof(ListVarGame[0]));
    LbaWrite(ListVarCube, MAX_VARS_CUBE * sizeof(ListVarCube[0]));
    // (the slate's pages past the game's five, into the wide variables the save keeps: the save's own room for them is five, as old
    // saves have it -- the race mod's track pages, 2026-11-25)
    for (n = MAX_ARDOISE_SAVED; n < MAX_ARDOISE; n++)
        ListVarGame[ARDOISE_MORE_VAR + n - MAX_ARDOISE_SAVED] = (S16)(n < NbArdoise ? ListArdoise[n] + 1 : 0);
    SaveVarsWide(ListVarGame);
    SaveModBlock();
#endif

    // Globales
    LbaWriteByte(Comportement);

    LbaWriteLong(((NbZlitosPieces << 16) + (NbGoldPieces & 0xFFFF)));
    LbaWriteByte(MagicLevel);
    LbaWriteByte(MagicPoint);
    LbaWriteByte(NbLittleKeys);
    LbaWriteWord(NbCloverBox);

    LbaWriteLong(SceneStartX);
    LbaWriteLong(SceneStartY);
    LbaWriteLong(SceneStartZ);

    LbaWriteLong(StartXCube);
    LbaWriteLong(StartYCube);
    LbaWriteLong(StartZCube);

    LbaWriteByte(Weapon);

    LbaWriteLong(savetimerrefhr);
    LbaWriteByte(NumObjFollow);

    LbaWriteByte(SaveComportementHero);
    LbaWriteByte(SaveBodyHero);

    ptra = TabArrow;

    for (n = 0; n < (MAX_OBJECTIF + MAX_CUBE); n++, ptra++) {
        LbaWriteByte(ptra->FlagHolo);
    }

    // used inventory
    ptri = TabInv;

    for (n = 0; n < MAX_INVENTORY; n++, ptri++) {
        LbaWriteLong(ptri->PtMagie);
        LbaWriteLong(ptri->FlagInv);
        LbaWriteWord(ptri->IdObj3D);
    }

    LbaWriteLong(Checksum);

    // Debut d'incompatibilité des sauvegardes

    LbaWriteLong(LastMyFire);
    LbaWriteLong(LastMyJoy);
    LbaWriteLong(LastInput);
    LbaWriteLong(LastJoyFlag);
    LbaWriteByte(Bulle);
    LbaWriteByte(ActionNormal);
    LbaWriteLong(InventoryAction);
    LbaWriteLong(MagicBall);
    LbaWriteByte(MagicBallType);
    LbaWriteByte(MagicBallCount);
    LbaWriteLong(MagicBallFlags);
    LbaWriteByte(FlagClimbing);
    LbaWriteLong(StartYFalling);
    LbaWriteByte(CameraZone);
    LbaWriteLong(InvSelect);
    LbaWriteLong(ExtraConque);
    LbaWriteByte(PingouinActif);

    LbaWriteLong((U64)PtrZoneClimb);

    // Flechettes
    ptrd = ListDart;

    for (n = 0; n < MAX_DARTS; n++, ptrd++) {
        LbaWriteLong(ptrd->PosX);
        LbaWriteLong(ptrd->PosY);
        LbaWriteLong(ptrd->PosZ);
        LbaWriteLong(ptrd->Alpha);
        LbaWriteLong(ptrd->Beta);
        LbaWriteLong(ptrd->NumCube);
        LbaWriteLong(ptrd->Flags);
    }
    //		LbaWrite( ptrd, sizeof( T_DART ) ) ;

    SaveContexteScene();

    // Infos camera
    LbaWriteLong(VueDistance);
    LbaWriteLong(AlphaCam);
    LbaWriteLong(BetaCam);
    LbaWriteLong(GammaCam);
    LbaWriteLong(AddBetaCam);

    LbaWriteLong(VueOffsetX);
    LbaWriteLong(VueOffsetY);
    LbaWriteLong(VueOffsetZ);

    LbaWriteByte(CinemaMode);
    LbaWriteLong(TimerCinema);
    LbaWriteLong(LastYCinema);
    LbaWriteLong(DebCycleCinema);   // en pixels Y
    LbaWriteLong(DureeCycleCinema); // en TimerRefHR

#ifdef EDITLBA2
    LbaWriteLong(EditClipWindowYMin);
    LbaWriteLong(EditClipWindowYMax);
#else
    RestoreClipWindow();
    LbaWriteLong(ClipWindowYMin);
    LbaWriteLong(ClipWindowYMax);
#endif

    LbaWriteByte(AnimateTexture);

    LbaWriteLong(ParmSampleDecalage);
    LbaWriteLong(ParmSampleFrequence);
    LbaWriteLong(ParmSampleVolume);

    LbaWriteByte(NumBuggy);

    LbaWrite(ListBuggy, sizeof(S_BUGGY) * MAX_BUGGYS);

    // a integrer dans la prochaine version de sauvegarde
    // (the save's room for the game's five; the rest in the wide variables, above)
    LbaWrite(ListArdoise, MAX_ARDOISE_SAVED * sizeof(S8));

    LbaWriteByte(CurrentArdoise);
    LbaWriteByte(NbArdoise);

    LbaWriteLong(VueCamera);
}

/*──────────────────────────────────────────────────────────────────────────*/
// Chargement d'une partie se trouvant dans PtrSave

#ifndef EDITLBA2
#undef LbaRead
#define LbaRead(ptr, size)                      \
    do {                                        \
        if (!SaveLoadRoom((size_t)(size)))      \
            return SAVELOAD_CTX_ERR;            \
        memcpy((ptr), PtrSave, (size_t)(size)); \
        PtrSave += (size_t)(size);              \
    } while (0)

#undef LbaReadByte
#define LbaReadByte(ptr)             \
    do {                             \
        if (!SaveLoadRoom(1))        \
            return SAVELOAD_CTX_ERR; \
        (ptr) = *PtrSave++;          \
    } while (0)

#undef LbaReadWord
#define LbaReadWord(ptr)               \
    do {                               \
        if (!SaveLoadRoom(2))          \
            return SAVELOAD_CTX_ERR;   \
        S16 lbaWord_;                  \
        memcpy(&lbaWord_, PtrSave, 2); \
        (ptr) = lbaWord_;              \
        PtrSave += 2;                  \
    } while (0)

#undef LbaReadLong
#define LbaReadLong(ptr)               \
    do {                               \
        if (!SaveLoadRoom(4))          \
            return SAVELOAD_CTX_ERR;   \
        S32 lbaLong_;                  \
        memcpy(&lbaLong_, PtrSave, 4); \
        (ptr) = lbaLong_;              \
        PtrSave += 4;                  \
    } while (0)

/* Issue #62: read NbObjets objects from PtrSave at the configured stride and
 * validate the decoded ListObjet[] entries.  Returns 1 on read-ok + validate-pass,
 * 0 on validate-fail (typical of wrong-stride misalignment), or SAVELOAD_CTX_ERR (-1)
 * propagated out by the bounded LbaRead* macros on buffer overrun.  Caller may
 * rewind PtrSave and retry with the alternate stride; the bounded macros above
 * are scoped to the LoadContexte translation block, so this helper is placed
 * here to share them. */
static S32 LoadContexteReadObjectsAtStride(S32 use_wire32) {
    S32 n;
    T_OBJET *ptrobj = ListObjet;
    for (n = 0; n < NbObjets; n++, ptrobj++) {
        LbaReadByte(ptrobj->GenBody);
        LbaReadByte(ptrobj->Col);
        LbaReadWord(ptrobj->GenAnim);
        LbaReadWord(ptrobj->NextGenAnim);
        LbaReadLong(ptrobj->OldPosX);
        LbaReadLong(ptrobj->OldPosY);
        LbaReadLong(ptrobj->OldPosZ);
        LbaReadLong(ptrobj->Info);
        LbaReadLong(ptrobj->Info1);
        LbaReadLong(ptrobj->Info2);
        LbaReadLong(ptrobj->Info3);
        LbaRead(&(ptrobj->Coord), sizeof(ptrobj->Coord));
        LbaReadWord(ptrobj->SizeSHit);
        LbaReadByte(ptrobj->HitBy);
        LbaReadByte(ptrobj->HitForce);
        LbaReadWord(ptrobj->LifePoint);
        LbaReadWord(ptrobj->OptionFlags);
        LbaReadWord(ptrobj->Sprite);
        LbaReadWord(ptrobj->OffsetLabelTrack);
        LbaReadLong(ptrobj->IndexFile3D);
        LbaReadByte(ptrobj->Armure);
        LbaReadWord(ptrobj->XMin);
        LbaReadWord(ptrobj->XMax);
        LbaReadWord(ptrobj->YMin);
        LbaReadWord(ptrobj->YMax);
        LbaReadWord(ptrobj->ZMin);
        LbaReadWord(ptrobj->ZMax);
        LbaReadLong(ptrobj->OldBeta);
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
        if (NumVersion < 34) {
            LbaRead(&TempoRealAngle, sizeof(TempoRealAngle));
        } else
#endif
            LbaRead(&(ptrobj->BoundAngle), sizeof(ptrobj->BoundAngle));
        LbaReadWord(ptrobj->OffsetTrack);
        LbaReadWord(ptrobj->SRot);
        LbaReadWord(ptrobj->OffsetLife);
        LbaReadWord(ptrobj->AnimDial);
        LbaReadWord(ptrobj->CarryBy);
        LbaReadByte(ptrobj->Move);
        LbaReadByte(ptrobj->ObjCol);
        LbaReadWord(ptrobj->ZoneSce);
        LbaReadWord(ptrobj->LabelTrack);
        LbaReadWord(ptrobj->MemoLabelTrack);
        LbaReadWord(ptrobj->MemoComportement);
        LbaReadLong(ptrobj->Flags);
        LbaReadLong(ptrobj->WorkFlags);
        LbaReadWord(ptrobj->DoorWidth);
        LbaReadByte(ptrobj->FlagAnim);
        LbaReadByte(ptrobj->CodeJeu);
        LbaRead(&(ptrobj->ExeSwitch), sizeof(ptrobj->ExeSwitch));
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
        if (NumVersion >= 35)
#endif
            LbaReadLong(ptrobj->SampleAlways);
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
        if (NumVersion >= 36)
#endif
            LbaReadByte(ptrobj->SampleVolume);
        if (use_wire32) {
            T_OBJ_3D_WIRE32 w32;
            LbaRead(&w32, sizeof(w32));
            SavegameObj3dFromWire32(&w32, &ptrobj->Obj);
        } else {
            LbaRead(&(ptrobj->Obj), sizeof(ptrobj->Obj) - sizeof(ptrobj->Obj.CurrentFrame));
        }
    }
    /* Validate decoded objects.  A wrong-stride read misaligns the cursor by
     * ~28 bytes per object on 64-bit hosts; IndexFile3D ends up reading bytes
     * from another field and InitLoadedGame's LoadFile3D(garbage) deref segvs
     * (see OBJECT.CPP InitLoadedGame: ptrobj->PtrFile3D = LoadFile3D(...)).
     *
     * Bound rationale: IndexFile3D is an entry into the body HQR's offset
     * table (BufferFile3D) — real values are small (low hundreds in retail).
     * 100000 is a defense-in-depth ceiling, not a tight bound: garbage that
     * happens to fall inside [0, 100000] can still alias a valid-looking
     * offset and corrupt PtrFile3D downstream.  Tighter would require
     * reading the actual entry count from BufferFile3D's header at this
     * point, which we don't currently plumb through.  GenAnim (U16) and
     * GenBody (U8) cannot exceed that ceiling and aren't useful here. */
    for (n = 0; n < NbObjets; n++) {
        if (ListObjet[n].IndexFile3D < -1 || ListObjet[n].IndexFile3D > 100000)
            return 0;
    }
    /* The native (legacy) stride must also leave the hero's animation state whole. Twinsen (object 0) is always an animated body:
     * 1..30 groups (CurrentFrame[30]), at least one frame, and his frame numbers inside the animation. The IndexFile3D range alone
     * passes a wire save read at the wider stride when the scene has few objects, the later ones mostly zeros. An example is a
     * scene of POLAR.ILE, with Twinsen and the engine's Zoe placeholder only. Object 0's Obj then takes its pointer-sized fields
     * and its tail from the next object's first bytes, the save is taken for a legacy one, and NextOfsFrame's garbage crashes
     * ObjectSetInterDep. Read at the wrong stride these fields are something else (zeros, there), so the wire stride is tried, as
     * for any other misread. Only for the native attempt: what the wire read accepts is unchanged. */
    if (!use_wire32 && NbObjets > 0) {
        const T_OBJ_3D *hero = &ListObjet[0].Obj;
        if (hero->NbGroups < 1 || hero->NbGroups > 30 || hero->NbFrames < 1 || hero->NbFrames > 4096
            || hero->LastFrame < 0 || (U32)hero->LastFrame >= hero->NbFrames
            || hero->NextFrame < 0 || (U32)hero->NextFrame >= hero->NbFrames)
            return 0;
    }
    return 1;
}
#endif

/* What SaveContexteScene wrote, read back into a scene LoadScene has just
 * loaded: LoadContexte's middle, and SceneKeep_Resume's whole read
 * (OBJECT.CPP). 0, or SAVELOAD_CTX_ERR from the bounded reads above. */
S32 LoadContexteScene(void) {
#ifdef EDITLBA2
    T_OBJET *ptrobj;
#endif
    S_PART_FLOW *ptrf;
    T_ZONE *ptrz;
    S32 n;
    S32 wlong;
#ifndef EDITLBA2
    T_EXTRA *ptrextra;
    T_PATCH *ptrpatch;
    S_ONE_DOT *ptrdot;
    U8 wbyte2;
    /* Set after the object loop's stride retry resolves; ListExtra and
     * ListPartFlow reads then use the same ABI.  Single-writer assumption:
     * a save is written by one program, so all writeable structs share the
     * same pointer ABI throughout the file. */
    S32 wire32_abi = 0;
#endif
    U8 wbyte;

    // Objets
    LbaReadLong(NbObjets); // nb d'objets pour EditLba2
#ifdef EDITLBA2
    ptrobj = ListObjet;
    for (n = 0; n < NbObjets; n++, ptrobj++) {
        LbaReadByte(ptrobj->GenBody);
        LbaReadByte(ptrobj->Col);
        LbaReadWord(ptrobj->GenAnim);
        LbaReadWord(ptrobj->NextGenAnim);
        LbaReadLong(ptrobj->OldPosX);
        LbaReadLong(ptrobj->OldPosY);
        LbaReadLong(ptrobj->OldPosZ);
        LbaReadLong(ptrobj->Info);
        LbaReadLong(ptrobj->Info1);
        LbaReadLong(ptrobj->Info2);
        LbaReadLong(ptrobj->Info3);
        LbaRead(&(ptrobj->Coord), sizeof(ptrobj->Coord));
        LbaReadWord(ptrobj->SizeSHit);
        LbaReadByte(ptrobj->HitBy);
        LbaReadByte(ptrobj->HitForce);
        LbaReadWord(ptrobj->LifePoint);
        LbaReadWord(ptrobj->OptionFlags);
        LbaReadWord(ptrobj->Sprite);
        LbaReadWord(ptrobj->OffsetLabelTrack);
        LbaReadLong(ptrobj->IndexFile3D);
        LbaReadByte(ptrobj->Armure);
        LbaReadWord(ptrobj->XMin);
        LbaReadWord(ptrobj->XMax);
        LbaReadWord(ptrobj->YMin);
        LbaReadWord(ptrobj->YMax);
        LbaReadWord(ptrobj->ZMin);
        LbaReadWord(ptrobj->ZMax);
        LbaReadLong(ptrobj->OldBeta);
        if (NumVersion < 34) {
            LbaRead(&TempoRealAngle, sizeof(TempoRealAngle));
        } else
            LbaRead(&(ptrobj->BoundAngle), sizeof(ptrobj->BoundAngle));
        LbaReadWord(ptrobj->OffsetTrack);
        LbaReadWord(ptrobj->SRot);
        LbaReadWord(ptrobj->OffsetLife);
        LbaReadWord(ptrobj->AnimDial);
        LbaReadWord(ptrobj->CarryBy);
        LbaReadByte(ptrobj->Move);
        LbaReadByte(ptrobj->ObjCol);
        LbaReadWord(ptrobj->ZoneSce);
        LbaReadWord(ptrobj->LabelTrack);
        LbaReadWord(ptrobj->MemoLabelTrack);
        LbaReadWord(ptrobj->MemoComportement);
        LbaReadLong(ptrobj->Flags);
        LbaReadLong(ptrobj->WorkFlags);
        LbaReadWord(ptrobj->DoorWidth);
        LbaReadByte(ptrobj->FlagAnim);
        LbaReadByte(ptrobj->CodeJeu);
        LbaRead(&(ptrobj->ExeSwitch), sizeof(ptrobj->ExeSwitch));
        if (NumVersion >= 35)
            LbaReadLong(ptrobj->SampleAlways);
        if (NumVersion >= 36)
            LbaReadByte(ptrobj->SampleVolume);
        LbaRead(&(ptrobj->Obj), sizeof(ptrobj->Obj) - sizeof(ptrobj->Obj.CurrentFrame));
    }
#else
    if (NbObjets < 0 || NbObjets > MAX_OBJETS)
        return SAVELOAD_CTX_ERR;
    {
        /* SaveContexte emits the 32-bit wire layout on every host, so almost
         * every save (retail, and everything this port writes) is wire. A save
         * this port wrote *before* the wire writer landed used the wider
         * host-native 64-bit struct stride. The two are not distinguishable by
         * a version byte, so the reader picks the stride by trying one and
         * validating per-object IndexFile3D.
         *
         * Try the NATIVE (wider) stride first, not wire. Reading the wider
         * record from shorter wire data over-runs into the next record, so a
         * genuine wire save reliably fails native validation and is retried as
         * wire; a legacy native save reads correctly here. The reverse order
         * is unsafe: reading the shorter wire record from wider native data
         * stops early inside still-valid bytes, so a native save can spuriously
         * pass the wire read, commit the wrong layout, and SIGSEGV in
         * InitLoadedGame -- including ambiguous multi-object saves the offline
         * probe confirms pass under both hypotheses. Reading the larger record
         * first is the robust discriminator. Verified: 237 retail-wire saves
         * load with zero misreads, and legacy native saves (incl. 1-object)
         * load correctly. LBA2_SAVE_LOAD_ABI forces one path for tests:
         * "32" = wire only, "64" = native only (audit). */
        S32 wire_stride = SAVEGAME_OBJ_SCALAR_PREFIX + (S32)sizeof(T_OBJ_3D_WIRE32);
        S32 native_stride =
            SAVEGAME_OBJ_SCALAR_PREFIX +
            (S32)(sizeof(T_OBJ_3D) - sizeof(((T_OBJ_3D *)0)->CurrentFrame));
        const char *abi_env = getenv("LBA2_SAVE_LOAD_ABI");
        S32 force_wire = (abi_env AND !strcmp(abi_env, "32")) ? 1 : 0;
        S32 force_native = (abi_env AND !strcmp(abi_env, "64")) ? 1 : 0;
        /* A caller that knows the layout overrides the guess and the
         * environment. The valid-position snapshot needs it: SaveContexte
         * writes it as wire, and a scene with one or two objects can pass
         * the native check by chance (#772). */
        if (g_save_load_abi == SAVELOAD_ABI_WIRE32) {
            force_wire = 1;
            force_native = 0;
        } else if (g_save_load_abi == SAVELOAD_ABI_NATIVE) {
            force_wire = 0;
            force_native = 1;
        }
        U8 *obj_checkpoint;
        S32 r;

        /* Room for the records at the narrowest stride they can have. A wire
         * scene that ends the data (a kept one, or a save with little after its
         * objects) has no room for the wider one; the reads below are bounded
         * whichever is tried. */
        if (!SaveLoadRoom((size_t)NbObjets * (size_t)(force_native ? native_stride : wire_stride)))
            return SAVELOAD_CTX_ERR;

        obj_checkpoint = PtrSave;
        if (force_wire) {
            r = LoadContexteReadObjectsAtStride(1 /* wire */);
            wire32_abi = 1;
        } else {
            r = LoadContexteReadObjectsAtStride(0 /* native first */);
            if (r == 1) {
                /* Native validated: a legacy pre-portable-writer save (or a
                 * forced-native audit). It migrates to the wire layout on the
                 * next save. */
                wire32_abi = 0;
                if (!force_native)
                    Log_Warn("Loaded a legacy 64-bit save; it will be migrated "
                             "to the portable format the next time you save.");
            } else if (!force_native) {
                PtrSave = obj_checkpoint;
                r = LoadContexteReadObjectsAtStride(1 /* wire */);
                wire32_abi = 1;
            }
        }
        if (r != 1)
            return SAVELOAD_CTX_ERR;
        g_save_load_last_abi = wire32_abi ? SAVELOAD_ABI_WIRE32 : SAVELOAD_ABI_NATIVE;
    }
#endif

    //------------- PATCHES -------------
    LbaReadLong(NbPatches);

#ifdef EDITLBA2
    LbaReadLong(SizePatches);
    LbaRead(BufferPatches, SizePatches);
#else
    if (NbPatches < 0 || NbPatches > MAX_PATCHES)
        return SAVELOAD_CTX_ERR;

    LbaReadLong(wlong);

    ptrpatch = ListPatches;

    for (n = 0; n < NbPatches; n++, ptrpatch++) {
        // clang-format off
        /* Reject patches whose target falls outside the loaded scene buffer.
         * Each disjunct catches a different way an attacker / corrupt save
         * could push PtrScene+Offset out of bounds. */
        if (ptrpatch->Offset < 0
            || ptrpatch->Size < 0
            || ptrpatch->Offset > PtrSceneMem
            || ptrpatch->Size > PtrSceneMem
            || (S32)((S64)ptrpatch->Offset + (S64)ptrpatch->Size) > PtrSceneMem)
            return SAVELOAD_CTX_ERR;
        // clang-format on

        switch (ptrpatch->Size) {
        case 1:
            LbaReadByte(*(PtrScene + ptrpatch->Offset));
            break;

        case 2:
            LbaReadWord(*(S16 *)(PtrScene + ptrpatch->Offset));
            break;

        case 4:
            LbaReadLong(*(S32 *)(PtrScene + ptrpatch->Offset));
            break;

        default:
            LbaRead(PtrScene + ptrpatch->Offset, ptrpatch->Size);
        }
    }
#endif
    //-----------------------------------

    // Extras

    LbaReadByte(wbyte);

#ifdef EDITLBA2
    NbExtras = wbyte;
#else
    if (wbyte > MAX_EXTRAS)
        return SAVELOAD_CTX_ERR;
#endif

#ifndef EDITLBA2
    if (wire32_abi) {
        if (!SaveLoadRoom((size_t)wbyte * sizeof(T_EXTRA_WIRE32)))
            return SAVELOAD_CTX_ERR;
        for (n = 0; n < wbyte; n++) {
            T_EXTRA_WIRE32 w32;
            LbaRead(&w32, sizeof(w32));
            SavegameExtraFromWire32(&w32, &ListExtra[n]);
        }
    } else
#endif
    {
        LbaRead(ListExtra, sizeof(T_EXTRA) * wbyte);
    }

#ifndef EDITLBA2
    // Magouille pour éviter de changer le format des sauvegardes
    // Pourrait etre changé en version finale en sauvant ProtectActif
    ProtectActif = 0;
    ptrextra = ListExtra;

    for (n = 0; n < wbyte; n++, ptrextra++) {
        if (ptrextra->Flags & EXTRA_PROTECT) {
            ProtectActif = 1;
            break; // 1 seul suffit pour qu'il soit actif
        }
    }
#endif

    // Zones
    LbaReadLong(NbZones); // pour EditLba2

#ifndef EDITLBA2
    if (NbZones < 0 || NbZones > MAX_ZONES)
        return SAVELOAD_CTX_ERR;
#endif

    ptrz = ListZone;

    for (n = 0; n < NbZones; n++, ptrz++) {
        LbaReadLong(ptrz->Info1);
        LbaReadLong(ptrz->Info2);
        LbaReadLong(ptrz->Info3);
        LbaReadLong(ptrz->Info7);

#ifndef EDITLBA2
        switch (ptrz->Type) {
        case 3: // GRM
            if (ptrz->Info2) {
                IncrustGrm(ptrz);
            }
            break;
        }
#endif
    }

    // Incrust
    LbaReadByte(wbyte);

#ifdef EDITLBA2
    NbIncrust = wbyte;
#else
    if (wbyte > MAX_INCRUST_DISP)
        return SAVELOAD_CTX_ERR;
#endif

    LbaRead(ListIncrustDisp, sizeof(T_INCRUST_DISP) * wbyte);

#ifndef EDITLBA2
    for (n = 0; n < wbyte; n++) {
        if ((ListIncrustDisp[n].Type & 0xFF) == INCRUST_PLUIE) {
            FlagRain = TRUE;
            RestartRainSample = TRUE;
        }
    }
#endif

    // Flows
    ptrf = ListPartFlow;

    LbaReadByte(wbyte);

#ifdef EDITLBA2
    NbFlows = wbyte;
#else
    if (wbyte > MAX_FLOWS)
        return SAVELOAD_CTX_ERR;
#endif

    for (n = 0; n < wbyte; n++, ptrf++) {
#ifdef EDITLBA2
        LbaRead(ptrf, sizeof(S_PART_FLOW));
        LbaReadByte(NbDots[n]);
        LbaRead(ListPtrListDot[n], sizeof(S_ONE_DOT) * NbDots[n]);
#else
        ptrdot = ptrf->PtrListDot;
        if (wire32_abi) {
            S_PART_FLOW_WIRE32 fw32;
            if (!SaveLoadRoom(sizeof(fw32)))
                return SAVELOAD_CTX_ERR;
            LbaRead(&fw32, sizeof(fw32));
            SavegameFlowFromWire32(&fw32, ptrf);
        } else {
            LbaRead(ptrf, sizeof(S_PART_FLOW));
        }
        ptrf->PtrListDot = ptrdot;
        LbaReadByte(wbyte2);
        if (wbyte2 > MAX_FLOW_DOTS)
            return SAVELOAD_CTX_ERR;
        LbaRead(ptrf->PtrListDot, sizeof(S_ONE_DOT) * wbyte2);
#endif
    }

    return 0;
}

/*──────────────────────────────────────────────────────────────────────────*/

#ifndef EDITLBA2
/* Can he be put down at (x, y, z) of the scene just loaded? Not where nothing holds him up: a place he was carried through, on the giant
 * taxi's deck high over the sea, say, with the ride gone. */
static S32 SomewhereToStand(S32 x, S32 y, S32 z) {
    if (x <= 0 || x >= SIZE_CUBE_X * SIZE_BRICK_XZ || z <= 0 || z >= SIZE_CUBE_Z * SIZE_BRICK_XZ)
        return FALSE;

    PtrGetShadow(x, y, z);
    if (y - ShadowY > 4 * SIZE_BRICK_Y)
        return FALSE;

    if (CubeMode == CUBE_EXTERIEUR && ShadowY == CalculAltitudeObjet(x, z, 0)) {
        switch (GiveTerrainCodeJeu(x, ShadowY - 1, z) >> 4) {
        case CJ_LAVE:
        case CJ_GAZ:
        case CJ_WATER:
        case CJ_ANIMATED_GAZ:
        case CJ_ANIMATED_WATER:
        case CJ_ANIMATED_LAVE:
        case CJ_ELECTRIC:
            return FALSE;
        }
    }
    return TRUE;
}
#endif

S32 LoadContexte(S32 *savetimerrefhr) {
    T_INV_OBJ *ptri;
    T_DART *ptrd;
    T_ARROW *ptra;
    S32 n;
    S32 wlong;
#ifndef EDITLBA2
    S32 wlong2;
    S32 flaginit = FALSE;
#endif
    U8 wbyte;

    // list Var game and cube
#ifdef EDITLBA2
    LbaRead(SaveListVarGame, RETAIL_VARS_GAME * sizeof(SaveListVarGame[0]));
    LbaRead(SaveListVarCube, MAX_VARS_CUBE * sizeof(SaveListVarCube[0]));
#else
    LbaRead(ListVarGame, RETAIL_VARS_GAME * sizeof(ListVarGame[0]));
    LbaRead(ListVarCube, MAX_VARS_CUBE * sizeof(ListVarCube[0]));
    LoadVarsWide(ListVarGame);
    LoadModBlock();
    const U8 *aftervars = PtrSave;
#endif

    // Globales
    LbaReadByte(Comportement);

#ifndef EDITLBA2
    SaveComportement = Comportement;
#endif

    LbaReadLong(wlong);

    NbGoldPieces = wlong & 0xFFFF;
    NbZlitosPieces = (wlong >> 16) & 0xFFFF;

    LbaReadByte(MagicLevel);
    LbaReadByte(MagicPoint);
    LbaReadByte(NbLittleKeys);
    LbaReadWord(NbCloverBox);

    LbaReadLong(SceneStartX);
    LbaReadLong(SceneStartY);
    LbaReadLong(SceneStartZ);

    LbaReadLong(StartXCube);
    LbaReadLong(StartYCube);
    LbaReadLong(StartZCube);

    LbaReadByte(Weapon);

    LbaReadLong(*savetimerrefhr);

    LbaReadByte(NumObjFollow);

    LbaReadByte(SaveComportementHero);
    LbaReadByte(SaveBodyHero);

    ptra = TabArrow;

    for (n = 0; n < (MAX_OBJECTIF + MAX_CUBE); n++, ptra++) {
        LbaReadByte(wbyte);
        wbyte &= 3; // seuls les 2 bits de poids faible sont
                    // susceptibles de bouger
        ptra->FlagHolo |= wbyte;
    }

    // used inventory
    ptri = TabInv;

    for (n = 0; n < MAX_INVENTORY; n++, ptri++) {
        LbaReadLong(ptri->PtMagie);
        LbaReadLong(ptri->FlagInv);
        LbaReadWord(ptri->IdObj3D);
    }

#ifdef EDITLBA2
    LbaReadLong(Checksum);
#else
    LbaReadLong(wlong);

    if (wlong != Checksum) {
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS)
        Message("Warning: La sauvegarde ne correspond pas au scénario !", TRUE);
#endif
        // (the scene has changed since the save, an update's: it starts afresh, and he starts where he had come into it. The scene's own
        // start is only a place to put him where nothing else does -- on the islands outside often the scene's middle, in the rock)
        if (SomewhereToStand(SceneStartX, SceneStartY, SceneStartZ)) {
            CubeStartX = SceneStartX;
            CubeStartY = SceneStartY;
            CubeStartZ = SceneStartZ;
        }
        SceneStartX = -1;
        LoadBuggyOnly(aftervars);
    }
#endif

#ifndef EDITLBA2
    if (SceneStartX == -1) {
        SceneStartX = CubeStartX;
        SceneStartY = CubeStartY;
        SceneStartZ = CubeStartZ;
        ListObjet[NUM_PERSO].Obj.X = SceneStartX;
        ListObjet[NUM_PERSO].Obj.Y = SceneStartY;
        ListObjet[NUM_PERSO].Obj.Z = SceneStartZ;

        StartXCube = ListObjet[NumObjFollow].Obj.X / SIZE_BRICK_XZ;
        StartYCube = (ListObjet[NumObjFollow].Obj.Y + SIZE_BRICK_Y) / SIZE_BRICK_Y;
        StartZCube = ListObjet[NumObjFollow].Obj.Z / SIZE_BRICK_XZ;

        if (FlagChgCube == 2 OR FlagChgCube == 0) {
            CameraCenter(1);
        } else {
            CameraCenter(0);
        }

        // Magouille : Pour récupérer le body du heros lors d'un
        // START_POS dans EDITLBA2, il est sauvé dans le dernier
        // VAR_CUBE par EDITLBA2

        ListObjet[NUM_PERSO].GenBody = ListVarCube[MAX_VARS_CUBE - 1];

        // (saved at the wheel: he starts in his car, its controls his, as in ChangeCube -- the scene gave him his own on foot, with which
        // the car neither drove nor let him out)
        if (Comportement == C_BUGGY) {
            ListObjet[NUM_PERSO].Move = MOVE_BUGGY_MANUAL;
            ListObjet[NUM_PERSO].WorkFlags |= MANUAL_INTER_FRAME;
        }

        flaginit = TRUE;
    } else
#endif
    {
        // Debut incompatibilité des sauvegardes

#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
        if (NumVersion < 34) // Compatibilité sauvegardes
        {
            LbaReadLong(LastStepFalling);
            LbaReadLong(LastStepShifting);
        }
#endif

        LbaReadLong(LastMyFire);
        LbaReadLong(LastMyJoy);
        LbaReadLong(LastInput);
        LbaReadLong(LastJoyFlag);
        LbaReadByte(Bulle);
        LbaReadByte(ActionNormal);
        LbaReadLong(InventoryAction);
        LbaReadLong(MagicBall);
        LbaReadByte(MagicBallType);
        LbaReadByte(MagicBallCount);
        LbaReadLong(MagicBallFlags);
        LbaReadByte(FlagClimbing);
        LbaReadLong(StartYFalling);

#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS) || defined(EDITLBA2)
        if (NumVersion < 34) // Compatibilité sauvegardes
        {
            LbaRead(&RealFalling, sizeof(RealFalling));
            LbaReadLong(StepFalling);
            LbaRead(&RealShifting, sizeof(RealShifting));
            LbaReadLong(StepShifting);
        }
#endif

        LbaReadByte(CameraZone);
        LbaReadLong(InvSelect);
        LbaReadLong(ExtraConque);
        LbaReadByte(PingouinActif);

        LbaReadLong(wlong);
        PtrZoneClimb = (T_ZONE *)(uintptr_t)(U32)wlong;

        // Flechettes
        ptrd = ListDart;

        for (n = 0; n < MAX_DARTS; n++, ptrd++) {
            LbaReadLong(ptrd->PosX);
            LbaReadLong(ptrd->PosY);
            LbaReadLong(ptrd->PosZ);
            LbaReadLong(ptrd->Alpha);
            LbaReadLong(ptrd->Beta);
            LbaReadLong(ptrd->NumCube);
            LbaReadLong(ptrd->Flags);
        }

        if (LoadContexteScene() == SAVELOAD_CTX_ERR)
            return SAVELOAD_CTX_ERR;

        // Infos camera
        LbaReadLong(VueDistance);
        LbaReadLong(AlphaCam);
        LbaReadLong(BetaCam);
        LbaReadLong(GammaCam);
        LbaReadLong(AddBetaCam);
        /* The file has just decided where the camera is. What a scripted shot
         * was owed back belongs to the game that was running before the load. */
        FollowCamForgetLoan();

        LbaReadLong(VueOffsetX);
        LbaReadLong(VueOffsetY);
        LbaReadLong(VueOffsetZ);

        LbaReadByte(CinemaMode);
        LbaReadLong(TimerCinema);
        LbaReadLong(LastYCinema);
        LbaReadLong(DebCycleCinema);   // en pixels Y
        LbaReadLong(DureeCycleCinema); // en TimerRefHR

#ifdef EDITLBA2
        LbaReadLong(EditClipWindowYMin);
        LbaReadLong(EditClipWindowYMax);
#else
        LbaReadLong(wlong);
        LbaReadLong(wlong2);
        /* wlong/wlong2 are the clip window's top and bottom rows at the save's
           render height: 0..479 for a 640x480 save, 40..439 with the cinema
           bars in. Applying the saved bottom verbatim would pin the 3D view to
           that height at higher resolutions, so it is taken from the top at the
           current height, the two bars being the same height. It has to be right
           here: FixeCinemaMode leaves the window alone once its top is at 40.
           (X already uses the current ClipWindowXMin/XMax globals.) */
        (void)wlong2;
        SetClipWindow(ClipWindowXMin, wlong, ClipWindowXMax, (S32)ModeDesiredY - 1 - wlong);
        MemoClipWindow();
#endif

        LbaReadByte(AnimateTexture);

        LbaReadLong(ParmSampleDecalage);
        LbaReadLong(ParmSampleFrequence);
        LbaReadLong(ParmSampleVolume);

        LbaReadByte(NumBuggy);
        LbaRead(ListBuggy, sizeof(S_BUGGY) * MAX_BUGGYS);

        LbaRead(ListArdoise, MAX_ARDOISE_SAVED * sizeof(S8));

        LbaReadByte(CurrentArdoise);
        LbaReadByte(NbArdoise);
        // (the pages past the game's five from the wide variables -- none in a save from before them)
        for (S32 k = MAX_ARDOISE_SAVED; k < MAX_ARDOISE; k++) {
            const S16 kept = ListVarGame[ARDOISE_MORE_VAR + k - MAX_ARDOISE_SAVED];
            ListArdoise[k] = (S8)(k < NbArdoise && kept > 0 ? kept - 1 : -1);
        }
        if (NbArdoise > MAX_ARDOISE) NbArdoise = MAX_ARDOISE;
        while (NbArdoise > 0 && ListArdoise[NbArdoise - 1] < 0) NbArdoise--;
        if (CurrentArdoise >= NbArdoise) CurrentArdoise = NbArdoise ? NbArdoise - 1 : 0;
        LbaReadLong(VueCamera);
        FollowCamNoteLoadedPitch(); /* the scene, its zones and the view are the file's by now */
    }

#ifndef EDITLBA2
    TimerAniPoly = 0; // reinit animation de l'eau

    InitRain(); // Init Pluie
    LastTimer = 0;

    return flaginit;
#else
    return FALSE;
#endif
}

#ifndef EDITLBA2
#undef LbaRead
#define LbaRead(ptr, size)      \
    memcpy(ptr, PtrSave, size); \
    PtrSave += size;

#undef LbaReadByte
#define LbaReadByte(ptr) ptr = *PtrSave++;

#undef LbaReadWord
#define LbaReadWord(ptr)               \
    do {                               \
        S16 lbaWord_;                  \
        memcpy(&lbaWord_, PtrSave, 2); \
        (ptr) = lbaWord_;              \
        PtrSave += 2;                  \
    } while (0)

#undef LbaReadLong
#define LbaReadLong(ptr)               \
    do {                               \
        S32 lbaLong_;                  \
        memcpy(&lbaLong_, PtrSave, 4); \
        (ptr) = lbaLong_;              \
        PtrSave += 4;                  \
    } while (0)
#endif

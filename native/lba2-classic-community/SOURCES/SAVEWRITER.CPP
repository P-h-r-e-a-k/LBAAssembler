#include "SAVEWRITER.H"

#include "DIRECTORIES.H"

#include <SYSTEM/LIMITS.H>
#include <SYSTEM/LOADSAVE.H>
#include <SYSTEM/LOG.H>

#include <SDL3/SDL_mutex.h>
#include <SDL3/SDL_thread.h>

#include <stdlib.h>
#include <string.h>

#define NB_KEPT 4

typedef struct {
    char Path[ADELINE_MAX_PATH];
    void *Data; // (malloc'd; NULL: a free place)
    U32 Size;
} T_KEPT;

/* The writer's while s_busy is 1, the main thread's otherwise: s_busy is changed and read under s_lock alone. */
static T_KEPT s_kept[NB_KEPT];
static S32 s_failed = 0;

static S32 s_collecting = 0;
static S32 s_number = 0; // (of the last collecting)
static SDL_Mutex *s_lock = NULL;
static SDL_Condition *s_changed = NULL;
static SDL_Thread *s_thread = NULL;
static S32 s_busy = 0, s_quit = 0;

static int SDLCALL WriterThread(void *) {
    SDL_LockMutex(s_lock);
    for (;;) {
        while (!s_busy && !s_quit)
            SDL_WaitCondition(s_changed, s_lock);
        if (!s_busy)
            break;
        SDL_UnlockMutex(s_lock);
        for (S32 n = 0; n < NB_KEPT; n++) {
            if (!s_kept[n].Data)
                continue;
            if (!SaveReplace(s_kept[n].Path, s_kept[n].Data, s_kept[n].Size))
                s_failed++;
            free(s_kept[n].Data);
            s_kept[n].Data = NULL;
        }
        SDL_LockMutex(s_lock);
        s_busy = 0;
        SDL_BroadcastCondition(s_changed);
    }
    SDL_UnlockMutex(s_lock);
    return 0;
}

static void WaitDone(void) {
    if (!s_thread)
        return;
    SDL_LockMutex(s_lock);
    while (s_busy)
        SDL_WaitCondition(s_changed, s_lock);
    SDL_UnlockMutex(s_lock);
    if (s_failed) {
        Log_Warn("save: %d of the saves made on entering a scene could not be written", (int)s_failed);
        s_failed = 0;
    }
}

/* The game ending: what it was writing finished first. */
static void AtExit(void) {
    SaveWriter_Collect(FALSE);
    WaitDone();
    SDL_LockMutex(s_lock);
    s_quit = 1;
    SDL_BroadcastCondition(s_changed);
    SDL_UnlockMutex(s_lock);
    SDL_WaitThread(s_thread, NULL);
    s_thread = NULL;
}

static S32 ThreadStarted(void) {
    static S32 tried = 0;
    if (!tried) {
        tried = 1;
        s_lock = SDL_CreateMutex();
        s_changed = SDL_CreateCondition();
        if (s_lock && s_changed)
            s_thread = SDL_CreateThread(WriterThread, "saves", NULL);
        if (s_thread) {
            Directories_BeforeSaves = SaveWriter_Wait;
            atexit(AtExit);
        } else
            Log_Warn("save: no thread for the saves made on entering a scene, each is waited for");
    }
    return s_thread != NULL;
}

void SaveWriter_Start(void) {
    ThreadStarted();
}

S32 SaveWriter_Collect(S32 on) {
    const S32 was = s_collecting;
    if (on && !was) {
        WaitDone();
    } else if (!on && was) {
        S32 any = 0;
        for (S32 n = 0; n < NB_KEPT; n++)
            any |= s_kept[n].Data != NULL;
        if (any) {
            SDL_LockMutex(s_lock);
            s_busy = 1;
            SDL_BroadcastCondition(s_changed);
            SDL_UnlockMutex(s_lock);
        }
    }
    if (on && !was)
        s_number = s_number % 1000000 + 1;
    s_collecting = on ? 1 : 0;
    return was;
}

S32 SaveWriter_Collecting(void) {
    return s_collecting ? s_number : 0;
}

S32 SaveWriter_Post(const char *path, const void *buffer, U32 size) {
    if (!s_collecting || strlen(path) >= ADELINE_MAX_PATH || !ThreadStarted())
        return FALSE;
    /* (one of the same file replaced: only its last is wanted) */
    S32 place = -1;
    for (S32 n = 0; n < NB_KEPT; n++) {
        if (s_kept[n].Data && !strcmp(s_kept[n].Path, path)) {
            free(s_kept[n].Data);
            s_kept[n].Data = NULL;
        }
        if (!s_kept[n].Data && place < 0)
            place = n;
    }
    if (place < 0)
        return FALSE;
    void *copy = malloc(size ? size : 1);
    if (!copy)
        return FALSE;
    memcpy(copy, buffer, size);
    strcpy(s_kept[place].Path, path);
    s_kept[place].Data = copy;
    s_kept[place].Size = size;
    return TRUE;
}

void SaveWriter_Wait(void) {
    if (!s_collecting)
        WaitDone();
}

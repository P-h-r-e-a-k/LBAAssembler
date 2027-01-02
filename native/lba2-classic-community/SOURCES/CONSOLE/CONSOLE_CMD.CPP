#include <limits.h>
#include <SDL3/SDL_timer.h>
#include "../AUDIO_CONSOLE.H"
#include <SYSTEM/INPUT_FLOW.H>
#include "CONSOLE.H"
#include "CONSOLE_STATE.H"
#include "CONSOLE_GIVE.H"
#include "CONSOLE_SCRIPT.H" // exec, wait
#include "../C_EXTERN.H"
#include <SVGA/CLIP.H>     /* SetClipWindow: the cube jump clears a cutscene letterbox */
#include "../COMMON.H"
#include "../CHEATCOD.H"  // TryExecuteCheatByName, the one verb claim the console offers
#include "../NEXTDOOR.H"
#include "../ZONE_GEOM.H" // ZonePointInBox (zonelist shares the engine's zone box test)
#include "../DIRECTORIES.H"
#include "../HQR_NAMES.H" // cube: SCENE_HQR_NAME, the archive whose entry count bounds the jump
#include "../CONFIG_FILE.H"
#include "../DISTRIB.H"
#include "../FOLLOWCAM.H" // cam_* cvars and the camtrace toggle
#include "../FOCUS_PAUSE.H" // the focus command
#include "../PLAYACF.H"
#include <POLYGON/POLYFILT.H>

extern S32 GfxDitherShading;
#include "../CONFIG.H"
#include "../GAMEMENU.H"
#include "../MUSIC.H"
#include "../AMBIANCE.H"
#include <AIL/SAMPLE.H>
#include "../SAVEGAME.H"
#include "../INPUT.H"
#include "../CONTROL.H" // Control_Input* harness timeline, Control_KeyHold
#include "../RACEGAME.H"
#include "../RACETX.H"
#include "../RACEHENS.H" // hens: the barley field's round for a test
#include "../ARCADE.H" // arcade: the cabinets played full screen
#include "../RECORD.H"  // session recorder: the `rec` verbs
#include "../SCRIPT_BREAKPOINT.H" // breakpoint/continue/step: the editor's embedded Play debugger
#include "../GERELIFE.H"          // DoLife: continue/step re-enter it directly for the paused actor
#include "../GERETRAK.H"          // DoTrack: same, for a paused track script
// K_* scancodes for the `key` command's name table.
#include <SYSTEM/KEYBOARD_KEYS.H>
#include "../JOYSTICK.H"
/* HOLO.H lacks include guards and is pulled in transitively by DEFINES.H. */
#include "../INVENT.H"
#include "../OBJECT.H" // SetAnim (teleport stops the hero's carried animation)
#include "../INCRUST.H" // InitIncrustDisp (lightning)
#include "../GRILLE.H" // colat: WorldColBrick, BufCube
#include "../RES_CATALOG.H"
#include "../RES_SWITCH.H"
#include "CONSOLE_CMD.H" // Console_ApplyPendingResSwitch: res_do_switch's own deferred-apply companion
#include <SYSTEM/WINDOW.H> // Window_IsRendererTextureLocked: res_do_switch's own safety gate
#include "../PERFTRACE.H"
#include "../RENDER_SWITCH.H"   // renderer: Renderer_ApplyChoice
#include "../CONFIG_FILE.H"     // renderer: WriteConfigFile
#include <GPU/GPURENDERER.H>    // renderer: GpuRenderer_ActiveBackend

/* TRUE for a command of a run whose settings last for this run only (autoexec.cfg, `runonly`): what it puts off to a later frame is
   kept out of lba2.cfg there as well (ConfigFile_RunOnlyBegin) */
static bool RunOnlyExecuting() {
    int flags = 0;
    return Console_ScriptExecuting(&flags) && (flags & CONSOLE_SCRIPT_OVERLAY);
}

static bool s_rendererRunOnly = false;   // (asked for by such a run)
static int s_rendererPending = -1;   // (cmd_renderer's switch, made before the next frame: Console_ApplyPendingResSwitch; -1 none)
/* renderer [software|opengl|sdl3gpu]: the renderer from the next frame (the race game's Display page's Renderer row does the same), kept in
   lba2.cfg's Renderer; with no argument, the one in use */
static void cmd_renderer(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("renderer: %s", GpuRenderer_BackendName(GpuRenderer_ActiveBackend()));
        return;
    }
    GpuRendererBackendId want;
    if (!strcmp(argv[1], "software") || !strcmp(argv[1], "sw"))
        want = GPU_RENDERER_BACKEND_NONE;
    else if (!strcmp(argv[1], "opengl") || !strcmp(argv[1], "gl"))
        want = GPU_RENDERER_BACKEND_OPENGL;
    else if (!strcmp(argv[1], "sdl3gpu") || !strcmp(argv[1], "sdl3"))
        want = GPU_RENDERER_BACKEND_SDL3GPU;
    else {
        Console_Print("Usage: renderer [software|opengl|sdl3gpu]");
        return;
    }
    // (not now: the next frame, before it is presented -- Console_ApplyPendingResSwitch. A command off the control socket runs inside
    // the present, PresentFrame's own pre-present hook: switched there, OpenGL was torn down under the present that had called it, and
    // the present went on into its hook, now nothing -- the user's LBRA, 2026-11-20, `renderer software` sent while a line was on
    // screen: Dial > SpeakAnimation > BoxBlit > a call to address 0)
    s_rendererPending = (int)want;
    s_rendererRunOnly = RunOnlyExecuting();
    Console_Print("renderer: %s from the next frame", GpuRenderer_BackendName(want));
}
static void ApplyPendingRenderer(void) {
    if (s_rendererPending < 0) return;
    const GpuRendererBackendId want = (GpuRendererBackendId)s_rendererPending;
    s_rendererPending = -1;
    const bool runOnly = s_rendererRunOnly;
    if (runOnly) ConfigFile_RunOnlyBegin("runonly renderer");
    if (Renderer_ApplyChoice(want)) {
        if (!runOnly) ConfigFile_MarkRendererSetThisRun();
        WriteConfigFile();
    }
    if (runOnly) ConfigFile_RunOnlyEnd();
    /* the whole picture drawn again on the new window: the scene's partial redraws (the boxes round what moves) would go on over a
       picture the new renderer never drew, black boxes round the actors until the next whole redraw */
    FirstTime = AFF_ALL_FLIP;
    Console_Print("renderer: %s", GpuRenderer_BackendName(GpuRenderer_ActiveBackend()));
}
#include "../PERSO.H" /* WriteConfigValue (persist one setting) */
#include "../MOUSE_CAPTURE.H"
#include <SYSTEM/CDTRACKS.H>
#include <SYSTEM/CUE.H>
#include <SYSTEM/DISCIMG.H>
#include <SYSTEM/LOG.H>
#include <SYSTEM/FILES.H>
#include <SYSTEM/STRING.H>
#include <SYSTEM/WINDOW.H>
#include <SVGA/SCREEN.H>
#include <SVGA/DIRTYBOX.H>
#include <dirent.h>
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <sys/stat.h>
#include <time.h>
#include <SYSTEM/TIMER.H>
#include <SYSTEM/DEFFILE.H>
#include "../BOOT_EXIT.H"

/* libconsole cannot include COMMON.H; keep CONSOLE_STATE.H sentinels in sync (compile fails if they drift). */
#if NUM_CUBE_PHANTOM != CONSOLE_NUM_CUBE_PHANTOM_DEFAULT
#error "CONSOLE_STATE.H CONSOLE_NUM_CUBE_PHANTOM_DEFAULT must match COMMON.H NUM_CUBE_PHANTOM"
#endif
#if FLAG_CHAPTER != CONSOLE_LISTVAR_FLAG_CHAPTER
#error "CONSOLE_STATE.H CONSOLE_LISTVAR_FLAG_CHAPTER must match COMMON.H FLAG_CHAPTER"
#endif
#if FLAG_MONEY != CONSOLE_GIVE_IDX_MONEY
#error "CONSOLE_GIVE.H CONSOLE_GIVE_IDX_MONEY must match COMMON.H FLAG_MONEY"
#endif
#if FLAG_CLOVER != CONSOLE_GIVE_IDX_CLOVER
#error "CONSOLE_GIVE.H CONSOLE_GIVE_IDX_CLOVER must match COMMON.H FLAG_CLOVER"
#endif
/* MAX_INVENTORY is ((U8)40) — not a plain preprocessor constant, so it cannot
   be checked with #if. Catch any drift at compile time instead. */
typedef char console_give_max_inventory_check[(MAX_INVENTORY == CONSOLE_GIVE_MAX_INVENTORY) ? 1 : -1];

/* Shared gate for give/savebug: user-facing reason strings (in-scene predicate). */
static const char *console_avail_in_game_scene(void) {
    return Console_AvailInGameScene_FromState(
        FlagPlayAcf ? 1 : 0,
        (const void *)PtrScene,
        NumCube,
        NUM_CUBE_PHANTOM);
}

/** DoFoundObj indexes TabInv[numvar].TabObj3D[IdObj3D] (see T_INV_TABOBJ3D_COUNT). */
static const char *console_give_tabinv_not_ready_reason(S32 numvar) {
    const S16 id = TabInv[numvar].IdObj3D;
    if (id < 0 || id >= (S16)T_INV_TABOBJ3D_COUNT)
        return "Not available: inventory data for this slot is not valid (not in a normal play state).";
    return NULL;
}

/*──────────────────────────────────────────────────────────────────────────*/
/* Command handlers */
/*──────────────────────────────────────────────────────────────────────────*/

static void cmd_cube(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: cube <number>");
        return;
    }
    S32 target = (S32)strtol(argv[1], NULL, 0);
    /* SCENE.HQR keeps cube N at entry N + 1, and its first offset is the entry table's size (entries + 1 words). A cube past the
       last entry ends the game ("Not Enough Memory" from the loader): the retail archive's scenes stop at 221, a mod's go further. */
    {
        char scenePath[ADELINE_MAX_PATH];
        GetResPath(scenePath, ADELINE_MAX_PATH, SCENE_HQR_NAME);
        if (FILE *f = fopen(scenePath, "rb")) {
            U32 tableBytes = 0;
            const S32 ok = fread(&tableBytes, 4, 1, f) == 1 && tableBytes >= 12;
            fclose(f);
            const S32 lastCube = ok ? (S32)(tableBytes / 4) - 3 : -1;
            if (ok && (target < 0 || target > lastCube)) {
                Console_Print("Cube %d is not in %s (its cubes are 0-%d)", target, SCENE_HQR_NAME, lastCube);
                return;
            }
        }
    }
    /* NUM_CUBE_PHANTOM (94) is a reserved sentinel, not a real destination -- InitGrilleExt() special-cases
       NumCube == NUM_CUBE_PHANTOM to skip loading any island (the buggy/vehicle off-the-map-edge case), which
       leaves every per-island HQR header and the terrain buffers it feeds (ground mesh, height map, shadow
       lookups, ...) pointing at nothing. SCENE.HQR happens to have real content at index 94 too ("Empty water
       outside scene"), so this collision is only reachable by asking to enter cube 94 directly, something no
       real gameplay path does (real code reaches phantom mode a different way, by setting NewCube itself, not
       through this command) -- confirmed with gdb: it reliably aborts or segfaults a few frames after landing,
       depending on which of several now-unset buffers gets read first. */
    if (target == NUM_CUBE_PHANTOM) {
        Console_Print("Cube %d is NUM_CUBE_PHANTOM (reserved for the buggy/vehicle off-map state), not enterable directly", target);
        return;
    }
    Console_Close();
    NewCube = target;
    { extern S32 ConsoleCubeJump; ConsoleCubeJump = TRUE; } // (its palette shown on arrival: OBJECT.CPP)
    /* A jump leaves whatever cutscene the old scene was in (a harness's `cube` straight after boot lands mid-way through the
       new game's opening, whose cinema_mode(1) then stayed on for the whole run: letterbox bars, and the Auto camera never ran
       -- PERSO.CPP runs it only outside CinemaMode). As the --load path does (CONTROL.CPP). */
    CinemaMode = FALSE;
    SetClipWindow(0, 0, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
    Console_Print("Cube %d (change on next frame)", NewCube);
}

static void cmd_load(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: load <save_name>");
        return;
    }

    /* Reconstruct full name from all arguments (so names with spaces work). */
    char targetName[MAX_SIZE_PLAYER_NAME + 1];
    targetName[0] = '\0';
    for (int i = 1; i < argc; i++) {
        if (i > 1 && strlen(targetName) + 1 < sizeof(targetName) - 1)
            strcat(targetName, " ");
        if (strlen(targetName) + strlen(argv[i]) < sizeof(targetName) - 1)
            strcat(targetName, argv[i]);
    }

    /* First, try to resolve by player name as printed by listsaves. */
    char pathname[ADELINE_MAX_PATH];
    struct dirent *file;
    DIR *dir;
    char playername[MAX_SIZE_PLAYER_NAME + 1];
    int foundByName = 0;

    GetSavePath(pathname, ADELINE_MAX_PATH, NULL);
    dir = opendir(pathname);
    if (dir) {
        while ((file = readdir(dir)) != NULL) {
            if (ade_strcasestr(file->d_name, ".LBA") == NULL)
                continue;
            GetSavePath(pathname, ADELINE_MAX_PATH, file->d_name);
            struct stat st;
            if (stat(pathname, &st) != 0 || !S_ISREG(st.st_mode))
                continue;
            if (ade_strcasestr(pathname, AUTOSAVE_FILENAME) != NULL || ade_strcasestr(pathname, CURRENTSAVE_FILENAME) != NULL)
                continue;
            GetSavePath(pathname, ADELINE_MAX_PATH, file->d_name);
            if (!ReadSaveName(pathname, playername))
                continue;
            if (playername[0] && strcasecmp(playername, targetName) == 0) {
                /* Found matching save by player name. */
                GetSavePath(GamePathname, ADELINE_MAX_PATH, file->d_name);
                foundByName = 1;
                break;
            }
        }
        closedir(dir);
    }

    /* If no player-name match, fall back to treating input as filename. */
    if (!foundByName) {
        char filename[ADELINE_MAX_PATH];
        size_t len = strlen(targetName);
        if (len >= sizeof(filename))
            len = sizeof(filename) - 1;
        memcpy(filename, targetName, len);
        filename[len] = '\0';

        /* Append .lba if not already present (case-insensitive). */
        const char *dot = strrchr(filename, '.');
        if (!dot || ade_strcasestr(dot, ".lba") != dot) {
            size_t cur = strlen(filename);
            if (cur + 4 < sizeof(filename)) {
                filename[cur + 0] = '.';
                filename[cur + 1] = 'l';
                filename[cur + 2] = 'b';
                filename[cur + 3] = 'a';
                filename[cur + 4] = '\0';
            }
        }

        GetSavePath(GamePathname, ADELINE_MAX_PATH, filename);
        if (!ExistsFileOrDir(GamePathname)) {
            Console_Print("Save not found: %s", targetName);
            return;
        }
    }

    if (!LoadGameCheck()) {
        Console_Print("Save cut short, damaged or of a scene not here, not loaded: %s", targetName);
        return;
    }

    Console_Close();
    FlagLoadGame = TRUE;
    DbgConsoleLoad = 1; /* (cleared once the load is taken up: PERSO.CPP) */
    LoadGameNumCube();
    Console_Print("Loading save: %s", targetName);
}

static void cmd_loadbug(int argc, const char *argv[]) {
    const char *name = (argc >= 2 && argv[1][0]) ? argv[1] : "bug";
    char safeName[MAX_SIZE_PLAYER_NAME + 1];
    size_t i, j;

    for (i = 0, j = 0; name[i] && j < MAX_SIZE_PLAYER_NAME; i++) {
        char c = name[i];
        if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
            safeName[j++] = c;
    }
    safeName[j] = '\0';
    if (j == 0) {
        safeName[0] = 'b';
        safeName[1] = 'u';
        safeName[2] = 'g';
        safeName[3] = '\0';
    }

    char relPath[ADELINE_MAX_PATH];
    snprintf(relPath, sizeof(relPath), "bugs%c%s.lba", '/', safeName);
    GetSavePath(GamePathname, ADELINE_MAX_PATH, relPath);
    if (!ExistsFileOrDir(GamePathname)) {
        Console_Print("Bug save not found: %s", safeName);
        return;
    }

    if (!LoadGameCheck()) {
        Console_Print("Bug save cut short, damaged or of a scene not here, not loaded: %s", safeName);
        return;
    }

    Console_Close();
    FlagLoadGame = TRUE;
    DbgConsoleLoad = 1; /* (cleared once the load is taken up: PERSO.CPP) */
    LoadGameNumCube();
    Console_Print("Loading bug save: %s", safeName);
}

static void cmd_savebug(int argc, const char *argv[]) {
    {
        const char *why = console_avail_in_game_scene();
        if (why) {
            Console_Print("%s", why);
            return;
        }
    }
    const char *name = (argc >= 2 && argv[1][0]) ? argv[1] : "bug";
    /* Sanitize name for filename: keep alphanumeric, dash, underscore. */
    char safeName[MAX_SIZE_PLAYER_NAME + 1];
    size_t i, j;
    for (i = 0, j = 0; name[i] && j < MAX_SIZE_PLAYER_NAME; i++) {
        char c = name[i];
        if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
            safeName[j++] = c;
    }
    safeName[j] = '\0';
    if (j == 0) {
        safeName[0] = 'b';
        safeName[1] = 'u';
        safeName[2] = 'g';
        safeName[3] = '\0';
    }
    char bugsDir[ADELINE_MAX_PATH];
    GetSavePath(bugsDir, ADELINE_MAX_PATH, "bugs");
    AddDirIfNot(bugsDir);
    char relPath[ADELINE_MAX_PATH];
    snprintf(relPath, sizeof(relPath), "bugs%c%s.lba", '/', safeName);
    GetSavePath(GamePathname, ADELINE_MAX_PATH, relPath);
    strncpy(PlayerName, safeName, MAX_SIZE_PLAYER_NAME);
    PlayerName[MAX_SIZE_PLAYER_NAME] = '\0';
    Console_Close();
    NumVersion = NUM_VERSION | SAVE_COMPRESS;
    SaveGame(TRUE);
    Console_Print("Bug save: %s", GamePathname);
}

static void cmd_timer(int argc, const char *argv[]) {
    S32 delta = (argc >= 2 && argv[1][0]) ? (S32)strtol(argv[1], NULL, 0) : 200;
    SetTimerHR(TimerRefHR + (U32)delta);
    Console_Print("Timer +%d (now %u)", delta, (unsigned int)TimerRefHR);
}

extern S32 CameraForced, CameraForce[6], CameraForceWorld[2];
extern S32 ClipZFar, StartZFog;
static void cmd_isoview(int argc, const char *argv[]) {
    if (argc >= 2 && !strcmp(argv[1], "off")) { CameraForced = 0; return; }
    if (argc < 7) { Console_Print("isoview <x> <y> <z> <alpha> <beta> <distance> [lens]"); return; }
    for (int i = 0; i < 6; i++) CameraForce[i] = atoi(argv[i + 1]);
    CameraForceWorld[0] = CameraForce[0] + CurrentCubeX * 32768; CameraForceWorld[1] = CameraForce[2] + CurrentCubeY * 32768;
    CameraForced = 1;
    ClipZFar = 400000; StartZFog = 390000;
    if (argc >= 8) SetProjection(XCentre, YCentre, 128, atoi(argv[7]), atoi(argv[7]));
}

static void cmd_status(int argc, const char *argv[]) {
    char linebuf[128];
    (void)argc;
    (void)argv;
    Console_FormatStatusIslandLine_FromState(linebuf, sizeof(linebuf), Island, NumCube, ListVarGame, CONSOLE_LISTVAR_FLAG_CHAPTER);
    Console_Print("%s", linebuf);
    Console_Print("Obj: %d  Zones: %d  Tracks: %d", NbObjets, NbZones, NbBrickTrack);
    {
        extern volatile S32 NbFramePerSecond;
        extern volatile U32 TimerRefHR;
        Console_Print("FPS: %d  TimerRefHR: %u", NbFramePerSecond, (unsigned int)TimerRefHR);
    }
    Console_Print("Pos: (%d,%d,%d)", Nxw, Nyw, Nzw);
}

/* Per-capture-kind numbering state for unique_shoot_path. */
typedef struct {
    unsigned long stamp;
    int seq;
} T_CAPTURE_SEQ;

/* Build a name under shoot/ that no capture has taken.
 *
 * The stamp has one-second resolution, which is finer than anyone can press a key
 * twice and far coarser than a driver on the control socket can ask: two captures
 * in the same second resolved to one name, and the second quietly replaced the
 * first while reporting success and a path that existed either way. Repeats within
 * a second are numbered from a counter rather than by probing the filesystem,
 * because a screenshot is written during a later present: the first file does not
 * exist yet when the second is named. The probe is the backstop for a second
 * process capturing into the same folder in the same second. */
static void unique_shoot_path(const char *prefix, const char *ext, T_CAPTURE_SEQ *st,
                              char *path, int path_max) {
    char filename[64];
    unsigned long stamp = (unsigned long)time(NULL);
    int spare;

    if (stamp == st->stamp) {
        st->seq++;
    } else {
        st->stamp = stamp;
        st->seq = 0;
    }

    for (spare = 0; spare < 100; spare++) {
        if (st->seq + spare == 0)
            snprintf(filename, sizeof(filename), "%s_%lu.%s", prefix, stamp, ext);
        else
            snprintf(filename, sizeof(filename), "%s_%lu_%d.%s", prefix, stamp,
                     st->seq + spare, ext);
        GetShootPath(path, path_max, filename);
        if (!ExistsFileOrDir(path))
            break;
    }
    st->seq += spare;
}

static int console_parse_count(const char *s, long *out, long least);
static void cmd_screenshot(int argc, const char *argv[]) {
    static T_CAPTURE_SEQ seq = {0, 0};
    char path[ADELINE_MAX_PATH];

    /* screenshot [path]: to that file when one is named (a harness taking a series of shots names them itself), else the next
       free shot_<time>.png in the save folder's shoot directory */
    if (argc >= 2 && argv[1][0])
        snprintf(path, sizeof(path), "%s", argv[1]);
    else
        unique_shoot_path("shot", "png", &seq, path, ADELINE_MAX_PATH);
    // (screenshot <path> <polls>: that many keyboard polls from now, inside a menu too -- CONTROL.CPP Control_ShotAfter)
    long polls = 0;
    if (argc >= 3 && console_parse_count(argv[2], &polls, 1)) {
        Control_ShotAfter(path, (U32)polls);
        Console_Print("Screenshot after %ld poll(s): %s", polls, path);
        return;
    }
    Console_RequestScreenshot(path, 1); /* 1 = PNG via SavePNG in game */
    Console_Print("Screenshot (no console): %s", path);
}

#ifdef ENABLE_POLY_RECORDING
/* polyrec [path]: arm the polygon draw-call recorder for the next frame, the same
   one-shot request Alt+F9 and --polyrec make, reachable mid-session. --polyrec fires
   once at a tick chosen before boot, so comparing two moments meant two runs; from
   here both come from one, with everything else about the process held fixed.
   The buffer is static because AffScene reads SnapshotName on a later frame. */
static void cmd_polyrec(int argc, const char *argv[]) {
    static char path[ADELINE_MAX_PATH];
    static T_CAPTURE_SEQ seq = {0, 0};

    if (argc >= 2 && argv[1][0])
        snprintf(path, sizeof(path), "%s", argv[1]);
    else
        unique_shoot_path("polyrec", "lba2polyrec", &seq, path, ADELINE_MAX_PATH);

    SnapshotName = path;
    SnapshotRequested = 1;
    Console_Print("polyrec: recording next frame to %s", path);
}
#endif

/* Session recording (docs/RECORDING.md).
   rec start [path] [verbose] | rec stop | rec play [path] | rec info [path]

   The path is optional at both ends, which is what makes this a loop somebody can drive
   rather than a pair of commands with filenames to keep track of: `rec start` names the
   session after the time of day, and `rec play` takes the last one recorded. The names
   go through RECORD.CPP rather than being built here, so the in-game button this is
   groundwork for gets the same behaviour without a console. */
static void cmd_rec(int argc, const char *argv[]) {
    if (argc < 2) {
        Record_Report(NULL);
        return;
    }
    if (!strcmp(argv[1], "start")) {
        /* Record_Path rather than the argument: a name with no directory in it is a
           name in the recordings folder, and with no argument at all there is nothing
           else to report. The argument is still what a failure names, because on that
           side there is no resolved path to point at. */
        const char *asked = NULL;
        int verbose = 0;
        int started;
        int i;
        /* A word in any position rather than a flag in a fixed one: the console splits
           a line on spaces and has no option parser, so `rec start verbose` and
           `rec start walk.rec verbose` both have to read. The cost is that a recording
           cannot be called `verbose`, which is a name nobody wants over a word that
           says what it does. */
        for (i = 2; i < argc; i++) {
            if (!strcmp(argv[i], "verbose"))
                verbose = 1;
            else if (asked == NULL)
                asked = argv[i];
        }
        started = Record_Start(asked, verbose);
        Console_Print(started ? "rec: recording to %s" : "rec: cannot record to %s",
                      started ? Record_Path() : (asked ? asked : "the recordings folder"));
        /* Said here rather than left to the one-off line the recorder prints on its
           first tick: that one goes to stderr, and a player who typed this into the
           console is not reading stderr. */
        if (started && verbose)
            Console_Print("rec: verbose telemetry on; every value the digest mixes, "
                          "every tick");
        return;
    }
    if (!strcmp(argv[1], "stop")) {
        Record_Report(NULL);
        Console_Print(Record_Stop() ? "rec: stopped" : "rec: not active");
        return;
    }
    if (!strcmp(argv[1], "play")) {
        const char *asked = (argc >= 3) ? argv[2] : NULL;
        int playing = Record_Play(asked);
        /* Nothing on the no-argument failure: Record_Play has already said which folder
           it found nothing in, which is the more useful half of the answer. */
        if (playing)
            Console_Print("rec: replaying %s", Record_Path());
        else if (asked)
            Console_Print("rec: cannot open %s", asked);
        return;
    }
    if (!strcmp(argv[1], "squeeze") && argc >= 3) {
        Record_Squeeze(argv[2]);
        return;
    }
    if (!strcmp(argv[1], "info")) {
        Record_Report(argc >= 3 ? argv[2] : NULL);
        return;
    }
    Console_Print("rec: start [path] [verbose] | stop | play [path] | info [path]");
}

/* dumpstate [path]: the JSON snapshot --dump-state writes, on demand. The flag
   captures once as a bounded run ends; a session driven from outside wants one per
   probe, to diff two moments against each other rather than two whole runs. */
static void cmd_dumpstate(int argc, const char *argv[]) {
    static T_CAPTURE_SEQ seq = {0, 0};
    char path[ADELINE_MAX_PATH];

    if (argc >= 2 && argv[1][0]) {
        Control_DumpStateTo(argv[1]);
        Console_Print("dumpstate: wrote %s", argv[1]);
        return;
    }
    unique_shoot_path("state", "json", &seq, path, ADELINE_MAX_PATH);
    Control_DumpStateTo(path);
    Console_Print("dumpstate: wrote %s", path);
}

/* nextdoor [on|off|<scene> <path>]: who stands in the cubes beside this one (NEXTDOOR.CPP), them drawn or not, or one outside scene worked out and written, an actor
   a line: number, entity, body (its own number, BODY.HQR's), animation, place, turn, flags, move, on his way, track label, life, why unseen. */
static void nextdoor_line(const char *line) { Console_Print("%s", line); }
static void cmd_nextdoor(int argc, const char *argv[]) {
    if (argc == 2 && (!strcmp(argv[1], "on") || !strcmp(argv[1], "off"))) {
        NextDoor_Show(!strcmp(argv[1], "on"));
        Console_Print("nextdoor: %s", argv[1]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "here")) {
        Console_Print("nextdoor: this scene %s", NextDoor_DumpHere(argv[2]) ? "written" : "can't be written");
        return;
    }
    if (argc >= 3) {
        if (NextDoor_Dump(atoi(argv[1]), argv[2])) Console_Print("nextdoor: scene %s written to %s", argv[1], argv[2]);
        else Console_Print("nextdoor: scene %s isn't one outside, or the file can't be written", argv[1]);
        return;
    }
    NextDoor_Say(nextdoor_line);
}

/* Scancode names for `key`. Only the ones a harness actually reaches for: the two
   Menus bindings the main loop tests, the menu Validate/Cancel keys, and the pad
   equivalents. Anything else can be given as a raw number. */
static const struct {
    const char *name;
    U32 scancode;
} kKeyNames[] = {
    {"esc", K_ESC},
    {"menus", K_F10}, /* the default I_MENUS keyboard binding */
    {"enter", K_ENTER},
    {"space", K_SPACE},
    {"action", K_W},
    {"up", K_GRAY_UP},
    {"down", K_GRAY_DOWN},
    {"left", K_GRAY_LEFT},
    {"right", K_GRAY_RIGHT},
    {"pad-start", K_GAMEPAD_START}, /* the default I_MENUS pad binding */
    {"pad-a", K_GAMEPAD_A},
    {"pad-b", K_GAMEPAD_B},
    {"pad-x", K_GAMEPAD_X},
    {"pad-y", K_GAMEPAD_Y},
};

/* Parse a non-negative count, rejecting trailing garbage and anything below `least`. */
static int console_parse_count(const char *s, long *out, long least) {
    char *end = NULL;
    long v = strtol(s, &end, 10);
    if (end == s || *end != '\0' || v < least)
        return 0;
    *out = v;
    return 1;
}

/* Parse a signed integer, rejecting trailing garbage. A mouse delta is signed, so it
   cannot go through console_parse_count: `mouse -8 0` would be a bad count rather than a
   leftward drag. */
static int console_parse_signed(const char *s, long *out) {
    char *end = NULL;
    long v = strtol(s, &end, 10);
    if (end == s || *end != '\0')
        return 0;
    *out = v;
    return 1;
}

/* Resolve a `key` name or a raw scancode. Returns 0 for unknown, which is also the
   rejected scancode (SDL_SCANCODE_UNKNOWN), so callers can treat 0 as "no key".
   Shared by the `key` command and `ui askchoice --press`. */
static U32 Console_ScancodeFromName(const char *s) {
    if (!s || !s[0])
        return 0;
    char *end = NULL;
    long raw = strtol(s, &end, 0);
    if (end != s && *end == '\0') {
        /* Range-check here rather than leaving it to Control_KeyHold: a rejected arm is
           a silent no-press, and the caller has already been told the key was scheduled. */
        if (raw <= 0 || raw >= CONTROL_KEY_MAX_SCANCODE)
            return 0;
        return (U32)raw;
    }
    for (size_t i = 0; i < sizeof(kKeyNames) / sizeof(kKeyNames[0]); i++)
        if (!strcasecmp(s, kKeyNames[i].name))
            return kKeyNames[i].scancode;
    return 0;
}

/* ui <surface> <path> — open a UI modal in headless-harness mode, capture a
   PNG of a settled frame, then auto-exit.  The first regression surface for
   the widescreen / UI-layout work, designed so each new surface (holomap,
   dialog, menu-options, ...) plugs in as a parallel subcommand using the
   same composite "open / wait / screenshot / close" pattern.

   Optional prefix flag `--black-bg`: clear the scene to black before the UI
   draws over it (cleanroom golden — UI overlay only, no scene bleed). Only
   inventory, dialog and menu-options honour it; surfaces where the scene is
   part of the captured frame (found-object, video, holomap, holoplan,
   pcx-message, slideshow, menu-main, config) ignore it. The flag is cleared
   at the end of the verb so non-harness callers are unaffected. */
static void cmd_ui_dispatch(int argc, const char *argv[]) {
    /* `ui inventory-next <path>`: the capture armed for the next inventory the
       game itself opens (the player's key, through PERSO.CPP's own checks) --
       written and the modal closed as `ui inventory` does; a harness test of
       when the inventory opens at all (the race mod's car, 2026-11-23). */
    if (argc >= 3 && !strcmp(argv[1], "inventory-next")) {
        Inv_RequestCapture(argv[2]);
        Console_Print("ui inventory-next -> %s (armed)", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "inventory")) {
        /* MenuInventory's `tempo` argument is virtual game-ms; under fixed-dt
           16 that's ~31 frames of modal loop -- plenty of room past the
           5-frame capture countdown for the wheel to settle into its base
           state.  Without input the wheel just sits on InvSelect (default 0)
           with no per-item zoom (TIME_BEFORE_ZOOM = 1000 ms is past tempo). */
        Inv_RequestCapture(argv[2]);
        MenuInventory(500);
        Console_Print("ui inventory -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "casefile")) {
        /* The black car's case file (RACEGAME.CPP RaceGame_CaseFile), as the inventory opens it: the screenshot armed for its first
           frame (its page loop takes a pending one -- Shot), headless it closes after that frame (skipmodals). Then the scene faded
           back in, as PERSO.CPP does. */
        extern void RaceGame_CaseFileTo(const char *shot);
        RaceGame_CaseFileTo(argv[2]);
        FadeToBlack(PtrPalNormal);
        FlagFade = TRUE;
        Console_Print("ui casefile -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "holomap")) {
        /* HoloMap fades to black, opens HoloGlobe (the rotating planet view),
           and runs until FlagHoloEnd.  Holo_RequestCapture arms a one-shot
           frame write (Control_ScreenshotTo) inside HoloGlobe's loop after the
           fade-in + zoom-in settle,
           then sets FlagHoloEnd so HoloMap exits cleanly. */
        Holo_RequestCapture(argv[2]);
        HoloMap();
        Console_Print("ui holomap -> %s", argv[2]);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "video")) {
        /* PlayAcf opens an ACF / Smacker cinematic by name and runs the
           playback loop until end-of-file, ESC, or I_MENUS input.
           Video_RequestCapture arms a one-shot SavePNG inside the loop
           after the first composited frame; the PNG is written from Log
           before PlayAcf's tail, so the capture is unaffected by it.
           PlayAcf leaves the screen black on exit (its contract) -- fine
           for this headless capture verb. Useful for regression-testing
           widescreen centring of cutscenes. */
        Video_RequestCapture(argv[3]);
        PlayAcf(argv[2]);
        Console_Print("ui video %s -> %s", argv[2], argv[3]);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "holoplan")) {
        /* Capture the zoomed-in planet/island view for a given island index.
           Drive it through HoloMap so the same pre-render setup the normal
           code path does (PtrMap/ObjPtrMap, dialogue bank, body/anim ptrs,
           clip window, camera save) runs before HoloPlan tries to draw the
           textured globe — calling HoloPlan() directly would segfault inside
           the texture filler.  HoloMode=1 tells HoloMap to dispatch straight
           to HoloPlan(Island) instead of opening HoloGlobe. */
        S32 island = (S32)atoi(argv[2]);
        S32 saved_mode = HoloMode;
        S32 saved_island = Island;
        HoloPlan_RequestCapture(argv[3]);
        HoloMode = 1;
        Island = island;
        HoloMap();
        HoloMode = saved_mode;
        Island = saved_island;
        Console_Print("ui holoplan %d -> %s", (int)island, argv[3]);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "dialog")) {
        /* Dial(text, drawscene) opens a dialogue bubble + portrait for the
           given text-id in the currently-loaded dialogue bank.  Dial_Request-
           Capture arms a one-shot Control_ScreenshotTo (Log; under a GPU
           backend, Log composed over the offscreen target) that fires the
           first time the typewriter completes a page (ret == 0 or 2), then
           sets flagabort so Dial exits cleanly without waiting for input. */
        S32 text_id = (S32)atoi(argv[2]);
        Dial_RequestCapture(argv[3]);
        Dial(text_id, TRUE);
        Console_Print("ui dialog %d -> %s", (int)text_id, argv[3]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-options")) {
        /* OptionsMenu(FALSE) opens the in-game options/pause menu and drives
           DoGameMenu.  Menu_RequestCapture arms a one-shot Control_ScreenshotTo
           inside DoGameMenu's loop (composed: Log over the offscreen target
           under a GPU backend); on capture, DoGameMenu returns 1000 (ESC
           sentinel) and OptionsMenu's case-1000 exits cleanly. */
        Menu_RequestCapture(argv[2]);
        OptionsMenu(FALSE);
        Console_Print("ui menu-options -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "display")) {
        /* Display submenu (Phase 2 runtime-resolution UX). Opens
           DoGameMenu(DisplayMenu) directly via Display_MainCapture,
           skipping the Options-menu detour. Mirrors menu-options's
           pre-fill so the modal composites over a clean background;
           on --black-bg this is solid black per the cleanroom
           convention. */
        if (Console_GetCaptureBlackBg()) {
            memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            Control_ClearCaptureTarget();
        }
        Display_MainCapture(argv[2]);
        Console_Print("ui display -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-advanced")) {
        /* The Advanced options page, opened from Options. Same black-bg
           convention as `display`. */
        if (Console_GetCaptureBlackBg()) {
            memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
        }
        Advanced_MainCapture(argv[2]);
        Console_Print("ui menu-advanced -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-camera")) {
        /* The Camera page, opened from Advanced options. Same black-bg
           convention as `display`. */
        if (Console_GetCaptureBlackBg()) {
            memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
        }
        Camera_MainCapture(argv[2]);
        Console_Print("ui menu-camera -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-camera-more")) {
        /* Its further options. Same black-bg convention as `display`. */
        if (Console_GetCaptureBlackBg()) {
            memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
        }
        CameraMore_MainCapture(argv[2]);
        Console_Print("ui menu-camera-more -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "resolution")) {
        /* Resolution sub-page (the list opened from the Display submenu's
           Resolution row). Built at runtime, so Resolution_MainCapture
           assembles the menu before driving DoGameMenu. Same black-bg
           convention as `display`. */
        if (Console_GetCaptureBlackBg()) {
            memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            Control_ClearCaptureTarget();
        }
        Resolution_MainCapture(argv[2]);
        Console_Print("ui resolution -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-main")) {
        /* Boot-time main menu (Resume / New / Load / Options / Quit).
           Menu_MainCapture does the MainGameMenu setup minus the case-driven
           cinematic side effects, arms the capture, and calls DoGameMenu
           directly. */
        Menu_MainCapture(argv[2]);
        Console_Print("ui menu-main -> %s", argv[2]);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "menu-main-options")) {
        S32 matches = Menu_MainOptionsCapture(argv[2]);
        Console_Print("ui menu-main-options -> %s (presented_matches_rendered=%d)",
                      argv[2], (int)matches);
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "slideshow")) {
        /* End-of-island / end-game still-image montage. SlideShow loads
           pre-rendered screenshots from scrshot.hqr, each shown with a story
           caption via Dial. SlideShow_RequestCapture arms a one-shot frame
           write inside the first frame's Dial typewriter loop, exits the slideshow
           loop cleanly after the capture fires. Centred PCX + letterboxed
           dialog flow — useful for verifying the Dial_Letterbox path.
           NOTE: requires scrshot.hqr in the game data (typically Demo only);
           returns silently if absent. Use `ui pcx-message` below for a path
           that works on standard retail data. */
        SlideShow_RequestCapture(argv[2]);
        SlideShow();
        SlideShow_RequestCapture(NULL); /* disarm if SlideShow exited some other way */
        Console_Print("ui slideshow -> %s", argv[2]);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "pcx-message")) {
        /* EffectPcxMess(pcx, screen, PCX_FADE, mess) — load a screen.hqr PCX
           where Image_LoadFitted puts it, then overlay the given dialog text-id
           from the currently-loaded dialog bank. Same Dial_Letterbox path as
           SlideShow / scripted LM_PCX_MESS_OBJ scenes; usable on standard
           retail data (screen.hqr is present everywhere).
           pcx-idx is an absolute PCR_ value (PCR_LOGO=0, PCR_CDROM=60,
           PCR_ACTIVISION=72, ...). EffectPcxMess internally doubles its arg
           to skip interleaved palettes, so we halve here before passing. */
        /* Optional 5th arg `mode` overrides the WinDial selection via the
           harness-only Dial_ForceFlag: "big" → DIAL_BIG (multi-line big
           message box, end-game style), "full" → DIAL_FUL, "normal" →
           DIAL_DEF. Anything else (or omitted) → leave as the text-id's
           encoded mode. */
        S32 pcx_idx = (S32)atoi(argv[2]);
        S32 text_id = (S32)atoi(argv[3]);
        const char *path = (argc >= 5 && argv[4][0] && strcmp(argv[4], "-") != 0)
                               ? argv[4]
                               : NULL;
        const char *mode = (argc >= 6) ? argv[5] : "";
        S32 forced = 0;
        if (!strcmp(mode, "big"))
            forced = DIAL_BIG;
        else if (!strcmp(mode, "full"))
            forced = DIAL_FUL;
        else if (!strcmp(mode, "normal"))
            forced = DIAL_DEF;
        if (path && path[0])
            Dial_RequestCapture(path);
        Dial_ForceFlag = forced;
        EffectPcxMess((U8)(pcx_idx / 2), (U8 *)Screen, PCX_FADE, text_id);
        Dial_ForceFlag = 0;
        if (path && path[0])
            Dial_RequestCapture(NULL);
        Console_Print("ui pcx-message pcx=%d text=%d mode=%s -> %s",
                      (int)pcx_idx, (int)text_id,
                      mode[0] ? mode : "(default)",
                      path ? path : "(no path)");
        return;
    }
    if (argc >= 3 && !strcmp(argv[1], "config")) {
        /* Controls-remapping screen (keyboard). Config_MainCapture loads the
           menu PCX into Screen (the background MenuConfig normally inherits
           from its Main Menu → Options → Controls invocation chain), arms a
           one-shot Control_ScreenshotTo, and calls MenuConfig directly. */
        Config_MainCapture(argv[2]);
        Console_Print("ui config -> %s", argv[2]);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "askchoice")) {
        /* Dialogue choice list, opened the way LM_ASK_CHOICE does (GERELIFE.CPP):
           fill GameListChoice / GameNbChoices, then call GameAskChoice, which asks
           the question through MyDial, runs DoGameMenu over the options, and speaks
           the chosen line. <question> and each <choice> are text ids in the loaded
           dialogue bank.

              ui askchoice [--pick <key>] [--press <key>] <question-id> <choice-id>...

           The option list is picked automatically (Enter, once DoGameMenu is up), the
           way the other verbs auto-exit their modal, because a selection scheduled from
           out here cannot know when the question line ends. --press names a key held
           from just after the chosen line starts playing: the only moment a Menus or Esc
           press is a fresh one mid-playback, which is the state issue #451 is about.

           Reports MyKey and Input on return, so a caller can see what the modal left
           behind rather than inferring it from what the game does next. */
        int arg = 2;
        U32 press = 0, pickKey = K_ENTER;
        /* --pick <key>: the key that answers the menu, Enter unless given (Esc: what the
           question's Esc takes -- the first answer, or RACEMOD.CPP's esc_last / ESCPICK.TXT) */
        if (argc >= 5 && !strcmp(argv[arg], "--pick")) {
            pickKey = Console_ScancodeFromName(argv[arg + 1]);
            if (!pickKey) {
                Console_Print("ui askchoice: unknown key '%s' (run `key` for the list)", argv[arg + 1]);
                return;
            }
            arg += 2;
        }
        if (argc >= 4 && !strcmp(argv[arg], "--press")) {
            press = Console_ScancodeFromName(argv[arg + 1]);
            if (!press) {
                Console_Print("ui askchoice: unknown key '%s' (run `key` for the list)",
                              argv[arg + 1]);
                return;
            }
            arg += 2;
        }
        if (argc - arg < 2) {
            Console_Print("Usage: ui askchoice [--pick <key>] [--press <key>] <question-id> <choice-id>...");
            return;
        }
        S32 question = (S32)atoi(argv[arg++]);
        GameNbChoices = 0;
        /* GameListChoice is S16[10] (GLOBAL.CPP), normally at most 7 in a real script. */
        for (; arg < argc && GameNbChoices < 7; arg++)
            GameListChoice[GameNbChoices++] = (S16)atoi(argv[arg]);
        /* Restored below: NumObjDial decides who a later dialogue bubble points at, so
           leaving it on the hero would follow the run around. `ui holoplan` saves and
           restores HoloMode/Island for the same reason. */
        S32 saved_objdial = NumObjDial;
        NumObjDial = NUM_PERSO;
        Console_Print("ui askchoice: question=%d choices=%d press=%u", (int)question,
                      (int)GameNbChoices, (unsigned)press);
        AskChoice_RequestDrive(pickKey, press);
        U32 polls0 = Control_KeyPollCount();
        GameAskChoice(question);
        GameNbChoices = 0;
        NumObjDial = (U8)saved_objdial;
        /* linepolls is the chosen line's own wait, which is what a press cuts short; polls
           is the whole modal, most of it the spoken question. Comparing the line alone is
           what lets a caller tell "the press was consumed" from "the press never arrived"
           without depending on the answer outlasting the question in that bank. */
        Console_Print("ui askchoice done: chose=%d polls=%u linepolls=%u MyKey=%d Input=0x%X",
                      (int)GameChoice, (unsigned)(Control_KeyPollCount() - polls0),
                      (unsigned)AskChoice_LastLinePolls(), (int)MyKey, (unsigned)Input);
        return;
    }
    if (argc >= 4 && !strcmp(argv[1], "found-object")) {
        /* DoFoundObj(numvar) opens the found-object cinematic: 3D rotation
           of the discovered item alongside a typewriter dialogue.  numvar
           is the TabInv slot index (e.g. FLAG_BALLE_MAGIQUE).
           DoFoundObj_RequestCapture arms a one-shot frame write that fires
           after the countdown elapses; the hook sets flag=2 so the modal's
           while-loop exits cleanly. */
        S32 numvar = (S32)atoi(argv[2]);
        DoFoundObj_RequestCapture(argv[3]);
        DoFoundObj(numvar);
        Console_Print("ui found-object %d -> %s", (int)numvar, argv[3]);
        return;
    }
    Console_Print("Usage: ui [--black-bg] inventory <path>");
    Console_Print("       ui holomap <path>");
    Console_Print("       ui holoplan <island> <path>");
    Console_Print("       ui video <name> <path>");
    Console_Print("       ui [--black-bg] dialog <text-id> <path>");
    Console_Print("       ui [--black-bg] menu-options <path>");
    Console_Print("       ui menu-main <path>");
    Console_Print("       ui menu-main-options <path>");
    Console_Print("       ui [--black-bg] display <path>");
    Console_Print("       ui [--black-bg] resolution <path>");
    Console_Print("       ui config <path>");
    Console_Print("       ui slideshow <path>");
    Console_Print("       ui pcx-message <pcx-idx> <text-id> [<path>] [big|full|normal]");
    Console_Print("       ui found-object <numvar> <path>");
    Console_Print("       ui askchoice [--pick <key>] [--press <key>] <question-id> <choice-id>...");
}

/* Strip optional `--black-bg` prefix, set the capture-mode flag for the
   duration of the verb, and clear it before returning so subsequent UI
   calls in the same session start from a clean default. */
static void cmd_ui(int argc, const char *argv[]) {
    const char *shifted[16];
    int black_bg = 0;
    if (argc >= 2 && !strcmp(argv[1], "--black-bg")) {
        black_bg = 1;
        int n = argc < 16 ? argc : 16;
        shifted[0] = argv[0];
        for (int i = 1; i < n - 1; i++)
            shifted[i] = argv[i + 1];
        argv = shifted;
        argc--;
    }
    Console_SetCaptureBlackBg(black_bg);
    cmd_ui_dispatch(argc, argv);
    Console_SetCaptureBlackBg(0);
}

/* arcade <encounter|maze|shooter|mine|wack> [frames] [shot.png] -- one of the arcade's cabinets full screen (ARCADE.CPP), as Action at it
   opens it. With frames: a test, it leaves by itself after that many of the game's frames, the last one written to shot. */
static void cmd_arcade(int argc, const char *argv[]) {
    static const char *const names[] = {"encounter", "maze", "shooter", "mine", "wack"}; /* (game i + 1: ARC_GAME_*) */
    S32 game = 0;
    for (S32 i = 0; argc >= 2 && i < 5; i++)
        if (!strcmp(argv[1], names[i])) game = i + 1;
    if (!game) {
        Console_Print("usage: arcade <encounter|maze|shooter|mine|wack> [frames] [shot.png]");
        return;
    }
    const S32 frames = argc >= 3 ? (S32)atoi(argv[2]) : 0;
    const char *shot = argc >= 4 ? argv[3] : NULL;
    const S32 ok = game == 1 ? Arcade_PlayEncounter(frames, shot) : Arcade_PlayGame(game, frames, shot);
    FadeToBlack(PtrPalNormal);
    FlagFade = TRUE;
    if (ok) Console_Print("arcade %s: left", argv[1]);
    else Console_Print("arcade %s: the game's files are missing (%s in the game's data)", argv[1], game == 1 ? "ENCOUNTER" : "ARCADE");
}

/* popcorn [ms] [shot.png] -- Popcorn on the tower's terminal (POPTERM.CPP), as Twinsen's Action at it starts it. With ms: a
   test, it leaves by itself once that much of its time has passed, run in fixed steps, the last picture written to shot. */
static void cmd_popcorn(int argc, const char *argv[]) {
    extern S32 PopTerm_Play(S32 ms, const char *shot);
    const S32 ms = argc >= 2 ? (S32)atoi(argv[1]) : 0;
    const char *shot = argc >= 3 ? argv[2] : NULL;
    const S32 ok = PopTerm_Play(ms, shot);
    FadeToBlack(PtrPalNormal);
    FlagFade = TRUE;
    if (ok) Console_Print("popcorn: left");
    else Console_Print("popcorn: its program is missing (POPCORN\\POPCORN.EXE in the game's data)");
}

static void cmd_give(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: give <item> [count]");
        Console_Print("Items:");
        for (S32 i = 0; i < Console_GiveItemRowCount(); i++)
            Console_Print("  %s", Console_GiveItemNameByRow(i));
        return;
    }

    S32 index = -1;
    S32 count = 1;
    {
        const char *err = NULL;
        if (!Console_GiveParse(argc, argv, &index, &count, &err)) {
            Console_Print("%s", err);
            return;
        }
    }
    {
        const char *why = console_avail_in_game_scene();
        if (why) {
            Console_Print("%s", why);
            return;
        }
    }
    Console_Close();

    if (index < (S32)MAX_INVENTORY) {
        const char *tabwhy = console_give_tabinv_not_ready_reason(index);
        if (tabwhy) {
            Console_Print("%s", tabwhy);
            return;
        }
        /* Grant possession, then refresh the inventory grid. For money the
           value lives in the planet-specific gold/zlitos global — set that
           directly, because InitTabIndir() overwrites ListVarGame[FLAG_MONEY]
           from it (INVENT.CPP). */
        if (index == FLAG_MONEY) {
            // (kashes on Twinsun, zlitos on Zeelich: the two were the wrong way round, and `give money` on Citadel gave zlitos)
            if (MONEY_ZLITOS)
                NbZlitosPieces = count;
            else
                NbGoldPieces = count;
        } else {
            if (count > MAX_S16)
                count = MAX_S16;
            ListVarGame[index] = (S16)count;
        }
        InitTabIndir();
        /* Match script behavior: run found-object cinematic with saved timer context. */
        SaveTimer();
        DoFoundObj(index);
        RestoreTimer();
    } else if (index == FLAG_CLOVER) {
        /* Clover boxes are a separate global with no TabInv slot, so there is
           no found-object cinematic. Grant the boxes and fill them. */
        if (count > MAX_CLOVER_BOX)
            count = MAX_CLOVER_BOX;
        NbCloverBox = (S16)count;
        ListVarGame[FLAG_CLOVER] = (S16)count;
        InitTabIndir();
    }

    if (Console_GiveIsCountItem(index))
        Console_Print("Gave %s x%d", Console_GiveItemName(index), (int)count);
    else
        Console_Print("Gave %s", Console_GiveItemName(index));
}

static void cmd_playvideo(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: playvideo <name>  (a video name -- see listvideos)");
        return;
    }
    // Validate the name up front (PlayAcf returns 0 for both "not found" and normal
    // completion, so its return can't distinguish them). A name the bank's list
    // doesn't have may be a film in a file of its own (VIDEO\<NAME>.MPG or .SMK, Acf_LooseFilm).
    char loose[ADELINE_MAX_PATH];
    if (GetNumAcf(argv[1]) < 0 && !Acf_LooseFilm(argv[1], loose, ADELINE_MAX_PATH)) {
        Console_Print("playvideo: no video named '%s' (run listvideos for names)", argv[1]);
        return;
    }
    /* Preview: PlayAcf leaves the screen black on return (its contract -- callers
       reveal via their own fade-in). A bare preview has no such caller, so it
       snapshots the pre-video screen and fades it back, like cmd_credits. Refuse if we
       can't snapshot rather than run PlayAcf's Cls and strand the screen on black. */
    if (!Log) {
        Console_Print("playvideo: no framebuffer");
        return;
    }
    const U32 savedW = ModeDesiredX, savedH = ModeDesiredY;
    const U32 bufSize = (U32)(ModeDesiredX * ModeDesiredY);
    U8 *savedLog = (U8 *)malloc(bufSize);
    if (!savedLog) {
        Console_Print("playvideo: out of memory for screen snapshot");
        return;
    }
    memcpy(savedLog, Log, bufSize);
    Console_Close();
    PlayAcf(argv[1]);
    /* (the render size changed while it played: the copy is of the old size, and
       the scene is drawn whole next, FirstTime) */
    if (ModeDesiredX == savedW && ModeDesiredY == savedH)
        memcpy(Log, savedLog, bufSize);
    free(savedLog);
    FadeToPal(PtrPal); // PtrPal is unchanged by a bare PlayAcf; fade the screen back in
    Console_Print("Playing video: %s", argv[1]);
}

static void cmd_credits(int argc, const char *argv[]) {
    /* Mode: 0 = "demo wrap" variant (no actors), 1 = "win" variant
       (Twinsen+Zoey). Default to 0. The original engine only invokes Credits
       on win or after the auto-demo, never returning to its prior state, so
       Credits() leaves several global side effects behind (GameInProgress=
       TRUE, main menu screen blitted to Log/Screen, palette black). To make
       console invocation transparent — usable from both the main menu and
       live gameplay without flashing menu graphics or flipping the menu
       into pause-mode — snapshot what Credits will mutate, then restore. */
    S32 mode = 0;
    if (argc >= 2)
        mode = (S32)strtol(argv[1], NULL, 0);
    Console_Close();

    const S32 savedGameInProgress = GameInProgress;
    const U32 bufSize = (U32)(ModeDesiredX * ModeDesiredY);
    U8 *savedLog = (U8 *)malloc(bufSize);
    U8 *savedScreen = (U8 *)malloc(bufSize);
    if (savedLog && Log)
        memcpy(savedLog, Log, bufSize);
    if (savedScreen && Screen)
        memcpy(savedScreen, Screen, bufSize);

    Credits(mode);

    GameInProgress = savedGameInProgress;
    if (savedLog) {
        if (Log)
            memcpy(Log, savedLog, bufSize);
        free(savedLog);
    }
    if (savedScreen) {
        if (Screen)
            memcpy(Screen, savedScreen, bufSize);
        free(savedScreen);
    }

    if (mode == 0) {
        FadeToPal(PtrPalNormal);
        PtrPal = PtrPalNormal;
    }
    /* Push the restored back-buffer to display so the next render (menu draw
       or MainLoop AffScene) starts from the pre-credits frame instead of
       briefly flashing the main menu image Credits left in Log. */
    BoxStaticFullflip();

    Console_Print("Credits done (mode=%d)", (int)mode);
}

/* Console invocation of ShowLogo. Mirrors cmd_credits: ShowLogo writes
   directly into Log + PalettePcx and exits via FadeToBlack — fine in its
   native menu/title flow, disruptive from live gameplay. Snapshot the
   same back-buffers cmd_credits does plus the palette bytes ShowLogo
   overwrites, then restore + flip so the command is transparent from any
   state. The s_slideTable is the extension point for future additions
   (e.g. a community-edition slide); one row per slide. */
static const struct {
    const char *name;
    S32 pcr;
} s_slideTable[] = {
    {"activision", PCR_ACTIVISION},
    {"ea", PCR_EA},
    {"virgin", PCR_VIRGIN},
    {"bumper", PCR_BUMPER},
};

static void cmd_slide(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Available slides:");
        for (size_t i = 0; i < sizeof(s_slideTable) / sizeof(s_slideTable[0]); i++) {
            Console_Print("  %s", s_slideTable[i].name);
        }
        return;
    }

    S32 pcr = -1;
    for (size_t i = 0; i < sizeof(s_slideTable) / sizeof(s_slideTable[0]); i++) {
        if (!strcasecmp(argv[1], s_slideTable[i].name)) {
            pcr = s_slideTable[i].pcr;
            break;
        }
    }
    if (pcr < 0) {
        Console_Print("Unknown slide: %s", argv[1]);
        return;
    }

    Console_Close();

    const U32 bufSize = (U32)(ModeDesiredX * ModeDesiredY);
    U8 *savedLog = (U8 *)malloc(bufSize);
    U8 *savedScreen = (U8 *)malloc(bufSize);
    U8 savedPal[768];
    U8 *savedPtrPal = PtrPal;
    if (savedLog && Log)
        memcpy(savedLog, Log, bufSize);
    if (savedScreen && Screen)
        memcpy(savedScreen, Screen, bufSize);
    memcpy(savedPal, PalettePcx, sizeof(savedPal));

    /* ShowLogo advances TimerRefHR via ManageTime for the slide duration.
       Gameplay AI / animation / movement run off TimerRefHR deltas, so a
       5-second jump on resume wedges movement state machines while
       menu/ESC (no timer dep) still work. SaveTimer/RestoreTimer is the
       standard pattern around modal calls (see cmd_give, MESSAGE.CPP,
       INVENT.CPP). The Init pair swallows any input bits the slide
       loop left set so the next gameplay tick starts clean. */
    SaveTimer();

    ShowLogo(pcr, 5);

    if (savedLog) {
        if (Log)
            memcpy(Log, savedLog, bufSize);
        free(savedLog);
    }
    if (savedScreen) {
        if (Screen)
            memcpy(Screen, savedScreen, bufSize);
        free(savedScreen);
    }
    memcpy(PalettePcx, savedPal, sizeof(savedPal));
    PtrPal = savedPtrPal;
    FadeToPal(PtrPal);
    BoxStaticFullflip();

    InitWaitNoKey();
    InitWaitNoInput(I_FIRE | I_ACTION | I_MENUS);
    RestoreTimer();

    Console_Print("Slide done: %s", argv[1]);
}

/* Set the distributor (cfg `Version` key) for next launch. The cfg key
   name is historic — what's stored is which publisher's edition the
   engine should present (Activision, EA, Virgin, regional variants);
   the user-facing command is named `distrib` to be honest about that.
   Persistence-only: writes to lba2.cfg via DefFileBufferWriteValue.
   Doesn't mutate the in-memory DistribVersion global because several
   derived globals (MessageNoCD, music track table, etc.) are computed
   from it once at startup and won't refresh — partial live application
   would be more confusing than just "takes effect on next launch". */
/* The name/value mapping lives in DISTRIB.H, shared with the boot banner. */

/* Report what the disc-image source is working with. The boot banner is
   deliberately one line, which is not enough to answer the question a rip
   actually raises: my music is silent, why? Everything the answer needs is
   here in one place, ending with the resolution the music path will make for
   each track the disc might carry. */
static void cmd_disc(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;

    DiscImageInfo info;
    if (!DiscImage_GetInfo(&info)) {
        Console_Print("No disc image mounted.");
        Console_Print("An image in the game folder is picked up automatically;");
        Console_Print("an install with the files already extracted does not need one.");
        return;
    }

    Console_Print("Image:      %s", info.path);
    /* Name the mode, not just the stride. MODE1 and MODE2 are both 2352-byte
       raw images and differ only in where the user data starts, so the stride
       alone cannot tell a reader which one they have. */
    const char *mode = (info.sectorSize != 2352) ? "cooked"
                       : (info.dataOffset == 24) ? "MODE2 raw"
                                                 : "MODE1 raw";
    Console_Print("Layout:     %d-byte sectors, %s (data at %d), image starts at byte %ld",
                  info.sectorSize, mode, info.dataOffset, info.base);
    Console_Print("Asset root: /%s   (%d files)", info.assetRoot, (int)info.fileCount);
    if (info.rawSectors > 0) {
        Console_Print("Sectors:    %u raw, so in-image CD audio can be read", (unsigned)info.rawSectors);
    } else if (info.trailingBytes > 0) {
        /* Cooked, but with content past the filesystem. That is almost always a
           container keeping its audio at a different stride, and saying so is
           the difference between "nothing to recover" and "convert this". */
        Console_Print("Sectors:    cooked image, and %ld MB past the filesystem this reader",
                      info.trailingBytes / (1024 * 1024));
        Console_Print("            cannot address. If that is CD audio, convert to bin/cue.");
    } else {
        Console_Print("Sectors:    cooked image, no CD audio in it");
    }

    /* The cue is the table of contents. Without one, in-image audio cannot be
       addressed at all, however much of it the image holds. */
    char resDir[ADELINE_MAX_PATH];
    GetResPath(resDir, ADELINE_MAX_PATH, ""); /* empty leaf yields the base dir */
    char cuePath[ADELINE_MAX_PATH] = "";
    CueTrack toc[CUE_MAX_TRACKS];
    int n = Cue_ReadTocInDir(resDir, cuePath, sizeof(cuePath), toc, CUE_MAX_TRACKS);
    if (n <= 0) {
        Console_Print("Cue:        none found beside the image");
    } else {
        Console_Print("Cue:        %s (%d tracks)", cuePath, n);
        for (int i = 0; i < n; i++) {
            Console_Print("  track %02d  %-5s  %-20s  start %u", toc[i].number,
                          toc[i].isAudio ? "audio" : "data", toc[i].file,
                          (unsigned)toc[i].startFrame);
        }
    }

    /* Which of the two redbook rules this install gets. Reporting the per-track
       mapping unconditionally would lie about the single-file case: GOG's cue
       numbers its one external file as track 2, but that file is music track 8,
       and the engine reaches it by falling back rather than by number. */
    int audioCount = 0;
    const CueTrack *loneExternal = NULL;
    for (int i = 0; i < n; i++) {
        if (!toc[i].isAudio)
            continue;
        audioCount++;
        if (!toc[i].fileIsBinary)
            loneExternal = &toc[i];
    }

    if (audioCount >= 2) {
        Console_Print("Music:      matched by CD track number");
        for (int t = CDTRACKS_FIRST_AUDIO; t <= CDTRACKS_LAST_AUDIO; t++) {
            const char *name = CdTracks_NameForNumber(t);
            const CueTrack *hit = NULL;
            for (int i = 0; i < n; i++) {
                if (toc[i].number == t && toc[i].isAudio) {
                    hit = &toc[i];
                    break;
                }
            }
            if (hit == NULL) {
                Console_Print("  %-9s track %02d  not in this cue", name, t);
            } else if (hit->fileIsBinary) {
                Console_Print("  %-9s track %02d  in image at sector %u", name, t,
                              (unsigned)hit->startFrame);
            } else {
                Console_Print("  %-9s track %02d  file %s", name, t, hit->file);
            }
        }
    } else if (loneExternal != NULL) {
        Console_Print("Music:      one external audio file, %s", loneExternal->file);
        Console_Print("            any track request that misses everywhere else plays it");
    } else {
        Console_Print("Music:      no audio tracks in the cue; music comes from files");
    }
}

static void cmd_distrib(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Current: %d (%s)", (int)DistribVersion, Distrib_Name(DistribVersion));
        Console_Print("Available:");
        for (size_t i = 0; i < (size_t)DistribNameCount; i++) {
            Console_Print("  %d  %s", (int)DistribNames[i].version, DistribNames[i].name);
        }
        return;
    }

    /* Whether the publisher splash is drawn, which is a separate question from
       which release this is: a tree that declares one may not want its logo,
       and a re-release that declares nothing may want one. Same persistence as
       the release itself, because the splash runs once in the boot slideshow
       and reading the key later would not bring it back. */
    if (!strcasecmp(argv[1], "logo")) {
        if (argc < 3) {
            Console_Print("Splash: %s (this run)", Distrib_ShowSplash() ? "ON" : "OFF");
            Console_Print("Usage: distrib logo <on|off>");
            return;
        }
        S32 show;
        if (!strcasecmp(argv[2], "on") || !strcmp(argv[2], "1")) {
            show = TRUE;
        } else if (!strcasecmp(argv[2], "off") || !strcmp(argv[2], "0")) {
            show = FALSE;
        } else {
            Console_Print("distrib logo: bad arg '%s' (use on|off).", argv[2]);
            return;
        }
        if (!WriteConfigValue("ShowDistribLogo", show)) {
            Console_Print("Failed to write cfg");
            return;
        }
        Console_Print("Splash %s (next launch)", show ? "ON" : "OFF");
        return;
    }

    /* Accept numeric (0-5) or table-name. Numeric first so "1" wins
       cleanly without colliding on a future name that happens to start
       with a digit. */
    S32 newVer = -1;
    char *end = NULL;
    long n = strtol(argv[1], &end, 0);
    if (end && *end == '\0' && argv[1][0] != '\0') {
        S32 found = FALSE;
        for (size_t i = 0; i < (size_t)DistribNameCount; i++) {
            if (DistribNames[i].version == (S32)n) {
                newVer = (S32)n;
                found = TRUE;
                break;
            }
        }
        if (!found) {
            Console_Print("Out of range: %ld (valid 0-5)", n);
            return;
        }
    } else {
        for (size_t i = 0; i < (size_t)DistribNameCount; i++) {
            if (!strcasecmp(argv[1], DistribNames[i].name)) {
                newVer = DistribNames[i].version;
                break;
            }
        }
        if (newVer < 0) {
            Console_Print("Unknown distrib: %s", argv[1]);
            return;
        }
    }

    if (!WriteConfigValue("Version", newVer)) {
        Console_Print("Failed to write cfg");
        return;
    }
    Console_Print("Version %d (%s) (next launch)",
                  (int)newVer, Distrib_Name(newVer));
}

static void cmd_listvideos(int argc, const char *argv[]) {
    /* GetAcfName has no size limit; use a safe buffer for long names. */
    char buf[128];
    ResetAcfList();
    while (GetAcfName(buf))
        Console_Print("  %s", buf);
}

static void cmd_playjingle(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: playjingle <1-26>");
        return;
    }
    S32 num = (S32)strtol(argv[1], NULL, 0);
    PlayJingle(num);
    Console_Print("Jingle %d", num);
}

static void cmd_listjingles(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
}

static void cmd_playmusic(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: playmusic <num> [loop 0|1]");
        return;
    }
    S32 num = (S32)strtol(argv[1], NULL, 0);
    S32 loop = 1;
    if (argc >= 3 && argv[2][0]) {
        loop = (S32)strtol(argv[2], NULL, 0) ? 1 : 0;
    }
    PlayMusic(num, loop);
    Console_Print("Music %d (loop=%d)", num, loop);
}

static void cmd_listmusic(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
}

static void cmd_buildinfo(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
    /* Mirror what TheEndInfo() logs at exit: version banner + build info.
     * Same content, two surfaces (atexit log + in-game console).
     * Console_Print splits on '\n', so the bracketing newlines in
     * Version's log-formatting collapse cleanly here. */
    Console_Print("%s", Version ? Version : "(no version)");
    Console_Print("%s", BuildInfo ? BuildInfo : "(no build info)");
}

#ifdef USE_MVIDEO_SMACKER
static void cmd_video(int argc, const char *argv[]) {
    if (argc < 2 || strcmp(argv[1], "help") == 0) {
        Console_Print("video commands:");
        Console_Print("  video log <0|1>");
        return;
    }
    if (strcmp(argv[1], "log") == 0) {
        if (argc < 3) {
            Console_Print("Video logging: %s", VideoLogIsEnabled() ? "ON" : "OFF");
            Console_Print("Usage: video log <0|1>");
            return;
        }
        int flag = (int)strtol(argv[2], NULL, 0);
        VideoLogEnable(flag);
        Console_Print("Video logging: %s", VideoLogIsEnabled() ? "ON" : "OFF");
        return;
    }
    /* video list | video play <name>: the films the game knows, and one played now over whatever is on screen -- a test of the
       cinematics under each renderer (the user, 2026-11-26: "Watching a cutscene with OpenGL turned on looks terrible") */
    if (strcmp(argv[1], "list") == 0) {
        extern char *PtrAcf, *ListAcf, *EndListAcf;
        if (!ListAcf || !EndListAcf || ListAcf >= EndListAcf) { Console_Print("video: no film list"); return; }
        char *keep = PtrAcf, name[13];
        PtrAcf = ListAcf;
        while (GetAcfName(name)) Console_Print("  %s", name);
        PtrAcf = keep;
        return;
    }
    if (strcmp(argv[1], "play") == 0 && argc >= 3) {
        Console_Print("video: playing %s", argv[2]);
        PlayAcf(argv[2]);
        return;
    }
    Console_Print("Unknown video subcommand. Use: video help");
}
#endif

/* `freeze on|off` stops the game on its frame and keeps drawing it (PERSO.H SceneFreeze_Set). With a number it is
   the hang watch's test: the main thread held for n seconds without the event pump -- SYSTEM/CRASH.H Crash_Heartbeat;
   LBRA #36. */
static void cmd_freeze(int argc, const char *argv[]) {
    if (argc >= 2 && (!strcmp(argv[1], "on") || !strcmp(argv[1], "off"))) {
        SceneFreeze_Set(!strcmp(argv[1], "on"));
        Console_Print("freeze: %s", SceneFreeze_IsOn() ? "ON" : "OFF");
        return;
    }
    int seconds = argc >= 2 ? atoi(argv[1]) : 10;
    if (seconds < 1 || seconds > 120) {
        Console_Print("freeze on | off, or freeze <seconds>: 1 to 120");
        return;
    }
    Log_Info("[console] freeze: the main thread held for %d s", seconds);
    SDL_Delay((Uint32)seconds * 1000);
    Log_Info("[console] freeze: over");
}

static const char *const s_hideKindNames[SCENE_HIDE_KINDS] = {"obj", "extra", "flow", "shadow", "rain"};

static void cmd_hide(int argc, const char *argv[]) {
    S32 kind = -1;
    S32 k;

    if (argc >= 2 && !strcmp(argv[1], "none")) {
        SceneHide_Clear();
        Console_Print("hide: nothing hidden");
        return;
    }
    if (argc >= 2) {
        for (k = 0; k < SCENE_HIDE_KINDS; k++) {
            if (!strcmp(argv[1], s_hideKindNames[k]))
                kind = k;
        }
        if (kind < 0) {
            Console_Print("hide: unknown kind '%s' (obj, extra, flow, shadow, rain, none)", argv[1]);
            return;
        }
    }
    if (kind == SCENE_HIDE_SHADOW || kind == SCENE_HIDE_RAIN) {
        S32 on = (argc >= 3) ? (strtol(argv[2], NULL, 0) != 0) : TRUE;
        SceneHide_Set(kind, -1, on);
        Console_Print("hide %s: %s", s_hideKindNames[kind], on ? "ON" : "OFF");
        return;
    }
    if (kind >= 0) {
        S32 n;
        S32 on;
        if (argc < 3) {
            Console_Print("hide %s <n|all> [0|1]", s_hideKindNames[kind]);
            return;
        }
        if (!strcmp(argv[2], "all")) {
            n = -1;
        } else {
            char *end;
            n = (S32)strtol(argv[2], &end, 0);
            if (end == argv[2] || *end || n < 0) {
                Console_Print("hide %s: '%s' is not a number or all", s_hideKindNames[kind], argv[2]);
                return;
            }
        }
        on = (argc >= 4) ? (strtol(argv[3], NULL, 0) != 0) : TRUE;
        if (!SceneHide_Set(kind, n, on)) {
            Console_Print("hide %s: no %s %s", s_hideKindNames[kind], s_hideKindNames[kind], argv[2]);
            return;
        }
        Console_Print("hide %s %s: %s", s_hideKindNames[kind], argv[2], on ? "ON" : "OFF");
        return;
    }
    /* No argument: what is hidden now. */
    {
        char line[160];
        S32 len = 0;
        S32 n;
        line[0] = '\0';
        for (k = 0; k < SCENE_HIDE_KINDS; k++) {
            S32 max = (k == SCENE_HIDE_OBJ)     ? MAX_OBJETS
                      : (k == SCENE_HIDE_EXTRA) ? MAX_EXTRAS
                      : (k == SCENE_HIDE_FLOW)  ? MAX_FLOWS
                                                : 0;
            if (SceneHide_Is(k, -1)) { /* n = -1 asks for the whole kind */
                len += snprintf(line + len, sizeof(line) - (size_t)len, " %s%s", s_hideKindNames[k], max ? ":all" : "");
            } else {
                for (n = 0; n < max && len < (S32)sizeof(line) - 1; n++) {
                    if (SceneHide_Is(k, n))
                        len += snprintf(line + len, sizeof(line) - (size_t)len, " %s:%d", s_hideKindNames[k], (int)n);
                }
            }
            if (len >= (S32)sizeof(line) - 1) { /* snprintf returns what it would have written */
                len = (S32)sizeof(line) - 1;
                break;
            }
        }
        if (len >= (S32)sizeof(line) - 1)
            snprintf(line + sizeof(line) - 5, 5, " ...");
        Console_Print("hidden:%s", len ? line : " nothing");
    }
}

static void cmd_scenelist(int argc, const char *argv[]) {
    S32 count = SceneList_Count();
    S32 i;
    char line[160];
    (void)argc;
    (void)argv;
    Console_Print("scene: %d part(s) in the last frame's sort", (int)count);
    for (i = 0; i < count; i++) {
        SceneList_Describe(i, line, (S32)sizeof(line));
        Console_Print("  %s", line);
    }
}

/* spawn flow|extra <n> on <obj> | at <x> <y> <z>, then any of behind <d>,
   aside <d>, up <d>, age <ms>: stage a part next to any object, so a case
   needs a scene with the body and not the moment the game puts the effect
   there. behind and aside are from the camera, so the same line stages the
   same case under any view; outdoors only. */
static void cmd_spawn(int argc, const char *argv[]) {
    const char *usage = "usage: spawn flow|extra <n> on <obj> | at <x> <y> <z>"
                        " [behind <d>] [aside <d>] [up <d>] [age <ms>]";
    S32 isFlow, num, x, y, z, beta = 0, owner = -1, age = 500, slot;
    S32 behind = 0, aside = 0;
    int i;

    if (argc < 5 || (strcmp(argv[1], "flow") && strcmp(argv[1], "extra"))) {
        Console_Print("%s", usage);
        return;
    }
    isFlow = !strcmp(argv[1], "flow");
    num = atoi(argv[2]);
    if (!strcmp(argv[3], "on")) {
        S32 o = atoi(argv[4]);
        if (o < 0 || o >= NbObjets) {
            Console_Print("spawn: object %d out of range (0..%d)", (int)o, (int)NbObjets - 1);
            return;
        }
        x = ListObjet[o].Obj.X;
        y = ListObjet[o].Obj.Y;
        z = ListObjet[o].Obj.Z;
        beta = ListObjet[o].Obj.Beta;
        owner = o;
        i = 5;
    } else if (!strcmp(argv[3], "at") && argc >= 7) {
        x = atoi(argv[4]);
        y = atoi(argv[5]);
        z = atoi(argv[6]);
        i = 7;
    } else {
        Console_Print("%s", usage);
        return;
    }
    for (; i + 1 < argc; i += 2) {
        S32 v = atoi(argv[i + 1]);
        if (!strcmp(argv[i], "behind"))
            behind = v;
        else if (!strcmp(argv[i], "aside"))
            aside = v;
        else if (!strcmp(argv[i], "up"))
            y += v;
        else if (!strcmp(argv[i], "age"))
            age = v;
        else
            break;
    }
    if (i < argc) {
        Console_Print("%s", usage);
        return;
    }
    if ((behind || aside) && CubeMode == CUBE_INTERIEUR) {
        /* Indoors CameraX/Z is the point the iso view looks at, not an eye. */
        Console_Print("spawn: behind and aside work outdoors only; indoors use at <x> <y> <z>");
        return;
    }
    SceneStage_FromCamera(&x, &z, behind, aside);
    if (isFlow)
        slot = SceneStage_Flow(num, x, y, z, beta, owner, age);
    else
        slot = SceneStage_Extra(num, x, y, z);
    if (slot == -2) {
        Console_Print("spawn: flow %d has landed by age %d ms; try a smaller age", (int)num, (int)age);
        return;
    }
    if (slot < 0) {
        Console_Print("spawn: no %s %d in the game data, or no free slot", argv[1], (int)num);
        return;
    }
    Console_Print("spawn: %s %d at (%d,%d,%d)", argv[1], (int)slot, (int)x, (int)y, (int)z);
}

static void cmd_exit(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
    /* Immediate clean exit requested from console. */
    TheEnd(PROGRAM_OK, "Exit from console");
}

static const char *loglevel_name(LogSeverity sev) {
    switch (sev) {
    case LOG_DEBUG:
        return "debug";
    case LOG_INFO:
        return "info";
    case LOG_WARN:
        return "warn";
    case LOG_ERROR:
        return "error";
    }
    return "info";
}

static void cmd_loglevel(int argc, const char *argv[]) {
    if (argc >= 2) {
        LogSeverity sev;
        if (!Log_ParseLevel(argv[1], &sev)) {
            Console_Print("Unknown level '%s'. Use: debug | info | warn | error",
                          argv[1]);
            return;
        }
        /* The global level gates every sink (file, terminal, and this console),
           so raising it to debug here reveals debug output everywhere. */
        Log_SetLevel(sev);
    }
    Console_Print("log level: %s", loglevel_name(Log_GetLevel()));
}

static void cmd_listsaves(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
    char pathname[ADELINE_MAX_PATH];
    struct dirent *file;
    DIR *dir;
    char playername[MAX_SIZE_PLAYER_NAME + 1];
    S32 nb = 0;

    GetSavePath(pathname, ADELINE_MAX_PATH, NULL);
    dir = opendir(pathname);
    if (!dir) {
        Console_Print("Save directory not found.");
        return;
    }
    while ((file = readdir(dir)) != NULL) {
        if (ade_strcasestr(file->d_name, ".LBA") == NULL)
            continue;
        GetSavePath(pathname, ADELINE_MAX_PATH, file->d_name);
        struct stat st;
        if (stat(pathname, &st) != 0 || !S_ISREG(st.st_mode))
            continue;
        if (ade_strcasestr(pathname, AUTOSAVE_FILENAME) != NULL || ade_strcasestr(pathname, CURRENTSAVE_FILENAME) != NULL)
            continue;
        GetSavePath(pathname, ADELINE_MAX_PATH, file->d_name);
        if (!ReadSaveName(pathname, playername)) {
            Console_Print("  %s (damaged)", file->d_name);
            continue;
        }
        Console_Print("  %s", playername[0] ? playername : file->d_name);
        nb++;
    }
    closedir(dir);
    Console_Print("Saves: %d", nb);
}

static void cmd_listbugs(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
    struct dirent *file;
    DIR *dir;
    S32 nb = 0;
    char pathBugs[ADELINE_MAX_PATH];

    GetSavePath(pathBugs, ADELINE_MAX_PATH, "bugs");
    dir = opendir(pathBugs);
    if (!dir) {
        Console_Print("Bug save directory not found: %s", pathBugs);
        return;
    }
    while ((file = readdir(dir)) != NULL) {
        if (ade_strcasestr(file->d_name, ".LBA") != NULL) {
            Console_Print("  %s", file->d_name);
            nb++;
        }
    }
    closedir(dir);
    Console_Print("Bug saves: %d", nb);
}

/*──────────────────────────────────────────────────────────────────────────*/
/* resolution — runtime render-resolution switch (see docs/RUNTIME_RESOLUTION.md) */
/*──────────────────────────────────────────────────────────────────────────*/

/* The mode tables, bounds, aspect/snap helpers, and the filter-to-display
   list builder live in RES_CATALOG.{H,CPP} (shared with the Display submenu).
   What stays here is the console's own presentation + parse + apply glue. */

static void res_print_list(const ResModeEntry *list, int count, U32 curW, U32 curH) {
    for (int i = 0; i < count; i++) {
        U32 a, b;
        Res_Aspect(list[i].w, list[i].h, &a, &b);
        const bool isCurrent = (list[i].w == curW && list[i].h == curH);
        Console_Print("  %2d: %4ux%-4u  (%2u:%-2u, %-12s)%s", i + 1, list[i].w, list[i].h,
                      a, b, list[i].tag, isCurrent ? "  <- current" : "");
    }
}

/* Parses "WxH" / "WXH" into a validated (w, h). Returns true on success. */
static bool res_parse_wxh(const char *s, U32 *outW, U32 *outH) {
    const char *xp = strchr(s, 'x');
    if (xp == NULL)
        xp = strchr(s, 'X');
    if (xp == NULL || xp == s || xp[1] == '\0')
        return false;
    char *end_w = NULL, *end_h = NULL;
    long w = strtol(s, &end_w, 10);
    long h = strtol(xp + 1, &end_h, 10);
    if (end_w != xp || end_h == NULL || *end_h != '\0')
        return false;
    if (w <= 0 || h <= 0)
        return false;
    if (!Res_ValidateDimensions((U32)w, (U32)h))
        return false;
    *outW = (U32)w;
    *outH = (U32)h;
    return true;
}

/* A resolution switch pending because res_do_switch was asked for one while it
   wasn't yet safe to actually run (see res_do_switch's own comment below).
   Console_ApplyPendingResSwitch (this file) replays the exact same call once
   it is. Last-write-wins if a second request arrives before the first has
   been applied -- run_one_pending (CONTROL_SERVER.CPP) only ever executes one
   console command per presented frame, so in practice this can only happen
   from the interactive console, and the newer request superseding an
   unapplied older one is the sensible behaviour anyway. */
static bool s_resSwitchPending = false;
static U32 s_resSwitchPendingW = 0, s_resSwitchPendingH = 0;
/* `resolution WxH keep`: the switch kept without the keep/revert dialog -- for a scripted run, whose dialog
   can't be answered (under --fixed-dt its countdown runs out at once and reverts): the OpenGL renderer's
   following a size change checked by the harness (2026-11-20). Carried with a deferred switch. */
static bool s_resNoRevert = false, s_resSwitchPendingNoRevert = false;
/* (in Console_ApplyPendingResSwitch's own call: no present is under way) */
static bool s_resBetweenFrames = false;
static bool s_resSwitchPendingRunOnly = false;   // (a deferred switch asked for by autoexec.cfg or `runonly`)

/* Shared "fire the orchestrator, then arm the keep/revert dialog" path. Pulls
   the safety gate, captures the previous (W, H), closes the console so the
   modal isn't occluded by it, then schedules the dialog on the next tick.

   The allowed-reason gate runs BEFORE the lock check below, so a genuinely
   disallowed request (mid-cinematic/dialogue/holomap) is rejected immediately
   with its real reason either way -- deferring is purely about which point in
   a frame this runs at, never about whether the switch is a legal one.

   Deferred instead of run immediately when the renderer's streaming texture is
   currently locked (Window_IsRendererTextureLocked): this can be reached from
   inside PresentFrame's own lock window two ways -- the control socket
   (ControlPrePresent polls it every frame specifically so a driver reaches
   modals too, PERSO.CPP) and the interactive console's own overlay
   (Console_PrePresent, registered right after it) -- and Res_Switch ultimately
   destroys and recreates that same texture (ResizeWindowSurface, WINDOW.CPP).
   Doing that while PresentFrame() still has it locked is a real, reproduced
   crash: PresentFrame's own later SDL_UnlockTexture call then runs against the
   new texture, which was never the one actually locked (confirmed via two
   matching crash dumps, both an Access Violation inside d3d11's texture
   Unmap). Queuing the request and replaying this exact function one frame
   later -- from Console_ApplyPendingResSwitch, called before any lock is ever
   taken -- fixes that without changing anything about the outcome: the same
   revert-countdown arming, the same "Resolution: WxH" text a driver watching
   the socket sees either way, just up to one frame later than an unlocked
   caller (the menu, or the console when it isn't mid-frame) gets. Printing
   that line now rather than waiting for the real apply is what keeps it
   identical either way -- Console_ApplyPendingResSwitch's replay re-checks
   the allowed-reason gate again regardless, so a request that somehow stops
   being legal in that one-frame gap still gets refused, just one console
   message later than this one already promised success; not worth the extra
   complexity of holding this response open across a frame boundary for a
   game-state change unlikely to land within a single frame.

   Deferred on a GPU renderer too, which locks no texture: run inside its
   present, the switch left the present going on with the old size's pixels at
   the new size, and with no renderer to go on into when the new size has no
   target (Renderer_ApplySize). */
static void res_do_switch(U32 newW, U32 newH) {
    const char *why = Res_SwitchAllowedReason();
    if (why) {
        Console_Print("%s", why);
        return;
    }

    if (Window_IsRendererTextureLocked() || (GpuRenderer_IsActive() && !s_resBetweenFrames)) {
        s_resSwitchPending = true;
        s_resSwitchPendingW = newW;
        s_resSwitchPendingH = newH;
        s_resSwitchPendingNoRevert = s_resNoRevert;
        s_resSwitchPendingRunOnly = RunOnlyExecuting();
        Console_Print("Resolution: %ux%u", newW, newH);
        if (newW < UI_CANVAS_W || newH < UI_CANVAS_H)
            Console_Print("  note: below %ux%u the UI is clipped; world render is unaffected.",
                          (unsigned)UI_CANVAS_W, (unsigned)UI_CANVAS_H);
        return;
    }

    /* Revert has to put back what the player had chosen. ModeDesiredX/Y is
       whatever the current scene renders at, which in an interior is smaller
       than the choice. */
    U32 prevW = 0, prevH = 0;
    Res_BaseDimensions(&prevW, &prevH);
    if (!Res_Switch(newW, newH)) {
        Console_Print("resolution: switch to %ux%u failed (see log).", newW, newH);
        return;
    }
    if ((prevW != newW || prevH != newH) && !s_resNoRevert) {
        Res_BeginRevertCountdown(prevW, prevH);
        Console_Close();
    }
    Console_Print("Resolution: %ux%u", newW, newH);

    /* The UI is authored on a 640x480 canvas and centred rather than scaled, so
       below that the menus, inventory and holomap lay out past the screen edge.
       The world still renders correctly, which is what these modes are for, so
       they stay selectable and we say what to expect instead. */
    if (newW < UI_CANVAS_W || newH < UI_CANVAS_H)
        Console_Print("  note: below %ux%u the UI is clipped; world render is unaffected.",
                      (unsigned)UI_CANVAS_W, (unsigned)UI_CANVAS_H);
}

void Console_ApplyPendingResSwitch(void) {
    ApplyPendingRenderer();
    Renderer_ApplyAskedQuality();
    if (!s_resSwitchPending)
        return;
    s_resSwitchPending = false;
    s_resNoRevert = s_resSwitchPendingNoRevert;
    const bool runOnly = s_resSwitchPendingRunOnly;
    if (runOnly) ConfigFile_RunOnlyBegin("runonly resolution");
    s_resBetweenFrames = true;
    res_do_switch(s_resSwitchPendingW, s_resSwitchPendingH);
    s_resBetweenFrames = false;
    if (runOnly) ConfigFile_RunOnlyEnd();
    s_resNoRevert = false;
}

static void cmd_perftrace_print_sink(const char *line) {
    Console_Print("%s", line);
}

static void cmd_perftrace(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("perftrace: active=%d. Use start | stop | reset | status | dump [path] | autodump [path]",
                      Perftrace_IsActive());
        Perftrace_PrintStatus(cmd_perftrace_print_sink);
        return;
    }
    const char *sub = argv[1];
    if (!strcmp(sub, "start")) {
        Perftrace_Reset();
        Perftrace_Start();
        Console_Print("perftrace: capture started.");
        return;
    }
    if (!strcmp(sub, "stop")) {
        Perftrace_Stop();
        Console_Print("perftrace: capture stopped.");
        Perftrace_PrintStatus(cmd_perftrace_print_sink);
        return;
    }
    if (!strcmp(sub, "reset")) {
        Perftrace_Reset();
        Console_Print("perftrace: ring buffer cleared.");
        return;
    }
    if (!strcmp(sub, "status")) {
        Perftrace_PrintStatus(cmd_perftrace_print_sink);
        return;
    }
    if (!strcmp(sub, "dump")) {
        const char *path = (argc >= 3) ? argv[2] : "/tmp/perftrace.txt";
        int rc = Perftrace_Dump(path, 0 /* all available */);
        if (rc == 0)
            Console_Print("perftrace: wrote %s", path);
        else
            Console_Print("perftrace: dump failed (open '%s')", path);
        return;
    }
    if (!strcmp(sub, "autodump")) {
        const char *path = (argc >= 3) ? argv[2] : "/tmp/perftrace.txt";
        Perftrace_SetAutoDumpPath(path);
        Console_Print("perftrace: will dump to '%s' on exit", path);
        return;
    }
    Console_Print("perftrace: unknown subcommand '%s'", sub);
}

static void cmd_resolution(int argc, const char *argv[]) {
    /* Cap intentionally generous so cap-overflow can't silently truncate the
       advanced list as it grows over time. */
    ResModeEntry list[64];

    /* No-args: print the recommended-only list and current resolution. */
    if (argc < 2) {
        const int count = Res_BuildCatalog(list, (int)(sizeof(list) / sizeof(list[0])), false);
        Console_Print("Current: %ux%u", ModeDesiredX, ModeDesiredY);
        Console_Print("Available:");
        res_print_list(list, count, ModeDesiredX, ModeDesiredY);
        Console_Print("Usage: resolution <n> | resolution WxH | resolution native | resolution --all");
        return;
    }

    const char *arg = argv[1];

    /* --all: expand to the advanced list. */
    if (!strcmp(arg, "--all")) {
        const int count = Res_BuildCatalog(list, (int)(sizeof(list) / sizeof(list[0])), true);
        Console_Print("Current: %ux%u", ModeDesiredX, ModeDesiredY);
        Console_Print("Available (advanced):");
        res_print_list(list, count, ModeDesiredX, ModeDesiredY);
        return;
    }

    /* native: snap the current display dims to the nearest valid WxH. */
    if (!strcmp(arg, "native")) {
        U32 dispW = 0, dispH = 0;
        if (!Window_GetDisplayDimensions(&dispW, &dispH)) {
            Console_Print("resolution native: display dimensions unavailable.");
            return;
        }
        U32 nw = Res_SnapNativeW(dispW), nh = Res_SnapNativeH(dispH);
        if (!nw || !nh) {
            Console_Print("resolution native: %ux%u out of supported range (%dx%d - %dx%d).",
                          dispW, dispH, RES_MIN_W, RES_MIN_H,
                          RES_MAX_W, RES_MAX_H);
            return;
        }
        res_do_switch(nw, nh);
        return;
    }

    /* Numeric: pick from the recommended (no --all) list. */
    {
        char *end = NULL;
        long n = strtol(arg, &end, 10);
        if (end && *end == '\0') {
            const int count = Res_BuildCatalog(list, (int)(sizeof(list) / sizeof(list[0])), false);
            if (n < 1 || n > count) {
                Console_Print("resolution: index %ld out of range (1..%d). Run 'resolution' to list.",
                              n, count);
                return;
            }
            const ResModeEntry *e = &list[n - 1];
            res_do_switch(e->w, e->h);
            return;
        }
    }

    /* WxH explicit. */
    {
        U32 w = 0, h = 0;
        if (!res_parse_wxh(arg, &w, &h)) {
            Console_Print("resolution: bad target '%s' (need WxH; W%%8==0; range %dx%d - %dx%d).",
                          arg, RES_MIN_W, RES_MIN_H, RES_MAX_W, RES_MAX_H);
            return;
        }
        s_resNoRevert = argc >= 3 && !strcmp(argv[2], "keep");
        res_do_switch(w, h);
        s_resNoRevert = false;
    }
}

/* vsync [on|off|toggle]: cap the frame rate to the display refresh. No args
   prints the current state. Mirrors the Display-menu Vsync toggle; persists to
   lba2.cfg (VSync key) immediately, the same way the distrib verb does. */
static void cmd_vsync(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Vsync: %s", DisplayVSync ? "ON" : "OFF");
        Console_Print("Usage: vsync <on|off|toggle>");
        return;
    }

    const char *arg = argv[1];
    if (!strcasecmp(arg, "on") || !strcmp(arg, "1")) {
        DisplayVSync = TRUE;
    } else if (!strcasecmp(arg, "off") || !strcmp(arg, "0")) {
        DisplayVSync = FALSE;
    } else if (!strcasecmp(arg, "toggle")) {
        DisplayVSync ^= 1;
    } else {
        Console_Print("vsync: bad arg '%s' (use on|off|toggle).", arg);
        return;
    }

    ConfigFile_MarkVSyncSetThisRun();
    Window_SetVSync(DisplayVSync);
    /* Applied either way; say so separately from whether it was stored, rather
       than reporting a setting that will not survive the run. */
    Console_Print("Vsync: %s", DisplayVSync ? "ON" : "OFF");
    if (!WriteConfigValue("VSync", DisplayVSync)) {
        Console_Print("(this run only: could not write cfg)");
    }
}

/* fixedtimestep [on|off|toggle|<ms>]: issue #358. Throttle the simulation to advance at
   most once per <ms> of game-time (on = 16 = ~60 Hz) so movement/animation stops speeding
   up or freezing above 60 fps (vsync off, high-refresh). off/0 restores per-frame sim.
   Default is on (16); persists to lba2.cfg (FixedTimestep key). See docs/MOVEMENT_FRAMERATE.md. */
static void cmd_fixedtimestep(int argc, const char *argv[]) {
    /* Range and default come from the declaration rather than being written down
       again here: a verb repeating them drifts the moment the row is retuned, and
       these two already disagreed about whether 0 is a value or a rejection. */
    const T_SETTING *decl = ConfigFile_Setting("FixedTimestep");
    const int lo = (decl != NULL) ? (int)decl->min : 0;
    const int hi = (decl != NULL) ? (int)decl->max : 100;
    const int on = (decl != NULL) ? (int)decl->def : 16;

    if (argc >= 2) {
        const char *arg = argv[1];
        if (!strcasecmp(arg, "on")) {
            FixedTimestep = on;
        } else if (!strcasecmp(arg, "off")) {
            FixedTimestep = 0;
        } else if (!strcasecmp(arg, "toggle")) {
            FixedTimestep = FixedTimestep > 0 ? 0 : on;
        } else {
            char *end = NULL;
            const long ms = strtol(arg, &end, 10);
            if (end == arg || *end != '\0' || ms < (long)lo || ms > (long)hi) {
                Console_Print("fixedtimestep: bad arg '%s' (use on|off|toggle|%d..%d).", arg, lo, hi);
                return;
            }
            FixedTimestep = (S32)ms;
        }
        /* After every accepted path and none of the rejected ones, so a bad
           argument does not claim the run set anything. */
        ConfigFile_MarkFixedTimestepSetThisRun();
        if (!WriteConfigValue("FixedTimestep", FixedTimestep)) {
            Console_Print("(this run only: could not write cfg)");
        }
    }

    if (FixedTimestep > 0) {
        Console_Print("FixedTimestep: ON (%d ms, sim <= ~%d fps)", FixedTimestep, 1000 / FixedTimestep);
    } else {
        Console_Print("FixedTimestep: OFF (per-frame simulation)");
    }
    if (argc < 2) {
        Console_Print("Usage: fixedtimestep <on|off|toggle|%d..%d>", lo, hi);
    }
}

/* teleport <x> <y> <z> [beta] | teleport actor <n>: reposition the hero in the current cube.
   Sets ListObjet[NUM_PERSO].Obj coords directly; the next simulated frame re-runs zone detection and
   collision from the new spot. `teleport actor <n>` jumps onto actor n -- the quick way to reach a
   zone-gated interaction without walking. Within-cube only (cross-cube needs ChangeCube). */
/* actorpos <n> <x> <y> <z> [beta]: puts actor n at a place in the scene (and turns it), for trying out where a story's actor stands or
   sits before building it in (2026-11-08: the Tralu's bar's sitters). Its track and life go on as they were. */
static void cmd_actorpos(int argc, const char *argv[]) {
    if (argc < 5) { Console_Print("actorpos <n> <x> <y> <z> [beta]"); return; }
    const int n = atoi(argv[1]);
    if (n < 0 || n >= (int)NbObjets) { Console_Print("actorpos: actor %d out of range (0..%d)", n, (int)NbObjets - 1); return; }
    T_OBJET *a = &ListObjet[n];
    a->Obj.X = atoi(argv[2]); a->Obj.Y = atoi(argv[3]); a->Obj.Z = atoi(argv[4]);
    if (argc >= 6) a->Obj.Beta = atoi(argv[5]) & 4095;
    Console_Print("actorpos: actor %d at (%d,%d,%d) beta %d", n, (int)a->Obj.X, (int)a->Obj.Y, (int)a->Obj.Z, (int)a->Obj.Beta);
}

/* colat <x> <y> <z>: the scene's collision there, as the engine reads it -- WorldColBrick's answer, WorldColBrickFull's for the hero's
   height, and the grid buffer's two bytes (block, sub-brick) of that cell's column from the layer below to four over (2026-11-11: Stella
   Entities' lift, Twinsen held at the shaft's edge) */
static void cmd_colat(int argc, const char *argv[]) {
    if (argc < 4) { Console_Print("colat <x> <y> <z>"); return; }
    // (a room's grid only: outdoors there is none to read, and the read crashed the user's game in Citadel's yard, 2026-12-13)
    if (CubeMode != CUBE_INTERIEUR) { Console_Print("colat: indoors only (this scene is outdoors)"); return; }
    const S32 x = atoi(argv[1]), y = atoi(argv[2]), z = atoi(argv[3]);
    const int col = WorldColBrick(x, y, z), full = WorldColBrickFull(x, y, z, ListObjet[NUM_PERSO].YMax);
    const int cx = x >> 9, cy = y >> 8, cz = z >> 9;
    char line[256]; int n = snprintf(line, sizeof line, "colat (%d,%d,%d) cell %d,%d,%d: col %d full %d |", (int)x, (int)y, (int)z, cx, cy, cz, col, full);
    for (int k = cy - 1; k <= cy + 4 && n < (int)sizeof line - 16; k++)
        if (cx >= 0 && cx < 64 && cz >= 0 && cz < 64 && k >= 0 && k < 25) { const U32 i = cx * 50 + k * 2 + cz * 3200; n += snprintf(line + n, sizeof line - n, " L%d %d:%d", k, BufCube[i], BufCube[i + 1]); }
    Console_Print("%s", line);
}

// sortlog [frames]: the next frames' draw order in the log (SORT.CPP: each thing drawn and its box, each loop the sort breaks)
static void cmd_sortlog(int argc, const char *argv[]) {
    SortLogFrames = argc >= 2 ? atoi(argv[1]) : 1;
    Console_Print("sortlog: the next %d frame(s)", (int)SortLogFrames);
}

// herobody <generic>: the hero's body, as a script's body_obj(0, n) -- GEN_BODY_TUNIQUE (1) his tunic's (the race story's overalls) once
// he has item 4, else his everyday clothes (ChoiceHeroBody)
static void cmd_herobody(int argc, const char *argv[]) {
    if (argc < 2) { Console_Print("herobody <generic>: now %d", (int)ListObjet[NUM_PERSO].GenBody); return; }
    InitBody((U8)atoi(argv[1]), NUM_PERSO);
    Console_Print("herobody: generic %d", (int)ListObjet[NUM_PERSO].GenBody);
}

static void cmd_talktest(int argc, const char *argv[]) {
    extern void TalkTest_Start(int argc, const char *argv[]);
    TalkTest_Start(argc, argv);
}

static void cmd_teleport(int argc, const char *argv[]) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];

    if (argc >= 3 && !strcasecmp(argv[1], "actor")) {
        int n = atoi(argv[2]);
        if (n < 0 || n >= (int)NbObjets) {
            Console_Print("teleport: actor %d out of range (0..%d)", n, (int)NbObjets - 1);
            return;
        }
        T_OBJET *t = &ListObjet[n];
        hero->Obj.X = t->Obj.X;
        hero->Obj.Y = t->Obj.Y;
        hero->Obj.Z = t->Obj.Z;
        SetAnim(NUM_PERSO, GEN_ANIM_RIEN); // stop the carried walk anim
        Console_Print("teleport: hero -> actor %d at (%d,%d,%d)", n, (int)hero->Obj.X, (int)hero->Obj.Y,
                      (int)hero->Obj.Z);
        return;
    }

    if (argc >= 4) {
        hero->Obj.X = atoi(argv[1]);
        hero->Obj.Y = atoi(argv[2]);
        hero->Obj.Z = atoi(argv[3]);
        if (argc >= 5) {
            hero->Obj.Beta = (S16)atoi(argv[4]);
            ClearRealAngle(hero); // (or a turn he was in the middle of turns him straight back)
        }
        // (and his pitch and roll: how the engine turns a body by its three angles can be looked at)
        if (argc >= 6)
            hero->Obj.Alpha = atoi(argv[5]) & 4095;
        if (argc >= 7)
            hero->Obj.Gamma = atoi(argv[6]) & 4095;
        SetAnim(NUM_PERSO, GEN_ANIM_RIEN);
        Console_Print("teleport: hero -> (%d,%d,%d) beta=%d", (int)hero->Obj.X, (int)hero->Obj.Y,
                      (int)hero->Obj.Z, (int)hero->Obj.Beta);
        return;
    }

    Console_Print("Usage: teleport <x> <y> <z> [beta] | teleport actor <n>");
}

/* varcube <n> [value] / vargame <n> [value]: read or set a scene (cube) or game Life variable.
   With no value, prints the current one; with a value, sets it. Lets a console/harness session drive
   quest state directly -- e.g. arm the flag an NPC's script waits on to reach an interaction stage. */
static void cmd_varcube(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: varcube <n> [value]  (n = 0..%d)", MAX_VARS_CUBE - 1);
        return;
    }
    S32 n = atoi(argv[1]);
    if (n < 0 || n >= MAX_VARS_CUBE) {
        Console_Print("varcube: index %d out of range (0..%d)", n, MAX_VARS_CUBE - 1);
        return;
    }
    if (argc >= 3)
        ListVarCube[n] = (U8)atoi(argv[2]);
    Console_Print("varcube[%d] = %d", n, (int)ListVarCube[n]);
}

static void cmd_vargame(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: vargame <n> [value]  (n = 0..%d)", MAX_VARS_GAME - 1);
        return;
    }
    S32 n = atoi(argv[1]);
    if (n < 0 || n >= MAX_VARS_GAME) {
        Console_Print("vargame: index %d out of range (0..%d)", n, MAX_VARS_GAME - 1);
        return;
    }
    if (argc >= 3)
        ListVarGame[n] = (S16)atoi(argv[2]);
    /* Name the index when the game names it, from the table `give` already resolves
       against: reading `vargame[30] = 1` tells you nothing on its own. The formatting
       is a pure function with a test on it, because the line is parsed and the name
       has to go after the value -- see the contract on Console_FormatVarGameLine. */
    char line[96];
    Console_FormatVarGameLine(line, sizeof(line), n, (S32)ListVarGame[n],
                              Console_GiveItemName(n));
    Console_Print("%s", line);
}

/* The named game variables that are not inventory items, so are not in the `give`
   table. Unlike that table these are the real COMMON.H constants rather than mirrored
   literals -- this file includes COMMON.H, so there is nothing here that can drift and
   nothing for an #error guard to pin. Every FLAG_* the header names is listed except
   FLAG_CHAPTER, which cmd_flags prints on its own line, and FLAG_DONT_USE, which the
   header itself marks as not a flag. */
typedef struct {
    S32 index;
    const char *name;
} QuestFlag;

static const QuestFlag s_questFlags[] = {
    /* Not inventory: the header calls it a "magouille", a scenario var standing in
       because the diving suit is not an inventory item. */
    {FLAG_SCAPHANDRE, "divingsuit"},
    {FLAG_CELEBRATION, "celebration"},
    {FLAG_DINO_VOYAGE, "dinovoyage"},
    {FLAG_ACF, "acf1"}, /* cutscene-seen bitmasks, not booleans */
    {FLAG_ACF2, "acf2"},
    {FLAG_ACF3, "acf3"},
    {FLAG_ESC, "scenarsignal"}, /* OBJECT.CPP sets it to "previent scenar" */
    {FLAG_VEHICULE_PRIS, "vehicletaken"},
    {FLAG_PLANETE_ESMER, "esmerplanet"},
};

/* flags [all]: dump every named game Life variable with its value.
   The quest state a save carries is spread over ListVarGame[], and the indices that
   matter have names in COMMON.H -- FLAG_DIPLOME, the four FLAG_DMKEY_*, FLAG_CHAPTER.
   Answering "what has this save done" meant reading --dump-state's bare integers
   against the header by hand, or forty `vargame` calls. This is one command.
   Nonzero rows only by default, since that is the set that says what has happened;
   `flags all` includes the zeros, for confirming something is genuinely unset. */
static const char *quest_flag_name(S32 index) {
    for (U32 i = 0; i < sizeof(s_questFlags) / sizeof(s_questFlags[0]); i++) {
        if (s_questFlags[i].index == index)
            return s_questFlags[i].name;
    }
    return NULL;
}

static void cmd_flags(int argc, const char *argv[]) {
    int showAll = (argc >= 2 && strcasecmp(argv[1], "all") == 0);
    int shown = 0;

    Console_Print("chapter = %d", (int)ListVarGame[FLAG_CHAPTER]);

    /* Walk the array rather than the tables, so rows come out in index order and an
       aliased index (FLAG_DISQUE_ROUTE / FLAG_VISIONNEUSE both being 24) prints once. */
    for (S32 index = 0; index < MAX_VARS_GAME; index++) {
        if (index == FLAG_CHAPTER)
            continue;
        const char *name = Console_GiveItemName(index);
        if (name == NULL)
            name = quest_flag_name(index);
        if (name == NULL)
            continue;
        S32 value = (S32)ListVarGame[index];
        if (value == 0 && !showAll)
            continue;
        Console_Print("  [%3d] %-16s %d", (int)index, name, (int)value);
        shown++;
    }

    if (shown == 0)
        Console_Print("  (no named flag is set; `flags all` lists the zeros too)");
}

/* behaviour [n] | comportement [n]: read or set the hero behaviour (0=Normal 1=Sportif 2=Aggressive
   3=Discreet 4=Protopack ...). Routes through SetComportement so the weapon/body side-effects match a
   real in-game switch. Lets a headless test reach the melee (Aggressive), jump (Sportif) and hide
   (Discreet) input paths without a save fixture in that behaviour. */
/* newgame: what the main menu's New Game does (GAMEMENU.CPP InitGame(1)) -- for a headless test of a game started again in one session
   (a race-track mod's new game after a race: RACEMOD.CPP RaceMod_NewGameScene). */
static void cmd_newgame(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern void InitGame(S32 flagload);
    InitGame(1);
    Console_Print("newgame: a new game, scene %d", (int)NewCube);
}

static void cmd_behaviour(int argc, const char *argv[]) {
    if (argc >= 2) {
        S32 n = atoi(argv[1]);
        if (n < 0 || n >= MAX_COMPORTEMENTS) {
            Console_Print("behaviour: %d out of range (0..%d)", n, MAX_COMPORTEMENTS - 1);
            return;
        }
        SetComportement((U8)n);
    }
    Console_Print("behaviour = %d", (int)Comportement);
}

/* weapon [n]: read or set the hero's active weapon global (FLAG_BALLE_MAGIQUE=1, FLAG_SABRE, FLAG_DART,
   FLAG_SARBACANE, ...). Sets Weapon only; a weapon that is ammo- or inventory-gated may also need its
   ListVarGame flag (use `vargame`). For reaching the various fire paths in a headless test. */
/* magiclevel <level> [points]: the hero's magic level (0-4) and points (default level * 20, full). The ball's throw depends on
   both: no points throws the direct ball that stops at the first thing it meets. */
static void cmd_magic(int argc, const char *argv[]) {
    if (argc >= 2) {
        const int level = atoi(argv[1]);
        MagicLevel = (U8)(level < 0 ? 0 : level > 4 ? 4 : level);
        MagicPoint = (U8)(argc >= 3 ? atoi(argv[2]) : MagicLevel * 20);
    }
    Console_Print("magic: level %d, points %d", (int)MagicLevel, (int)MagicPoint);
}

static void cmd_weapon(int argc, const char *argv[]) {
    if (argc >= 2)
        Weapon = (U8)atoi(argv[1]);
    /* (and with a state, the item's own: the laser pistol fires in its state 2 alone, `weapon 9 2`; his body with it in his hand) */
    if (argc >= 3 && Weapon < MAX_INVENTORY) {
        TabInv[Weapon].IdObj3D = (S16)atoi(argv[2]);
        InitBody(GEN_BODY_TUNIQUE, NUM_PERSO);
    }
    Console_Print("weapon = %d", (int)Weapon);
}

/* lifetrace <objN> | off: trace object N's Life script -- its comportement/track/zone state each
   frame and every condition (LF_*) it evaluates. Reveals whether an NPC's script ever reaches a
   given check and what its gating conditions read. */
static void cmd_lifetrace(int argc, const char *argv[]) {
    if (argc >= 2 && !strcasecmp(argv[1], "off"))
        DbgLifeTraceObj = -1;
    else if (argc >= 2)
        DbgLifeTraceObj = atoi(argv[1]);
    if (DbgLifeTraceObj >= 0)
        Console_Print("lifetrace: object %d", DbgLifeTraceObj);
    else
        Console_Print("lifetrace: off");
}

/* objtrace <objN> | off: log object N's world position, animation and track state every simulated
   frame. `lifetrace` answers what a script decided; this answers where the object actually went,
   which is what turns "its path is offset upwards" into a number that can be diffed against a
   known-good run. */
static void cmd_objtrace(int argc, const char *argv[]) {
    if (argc >= 2 && !strcasecmp(argv[1], "off"))
        DbgObjTraceObj = -1;
    else if (argc >= 2)
        DbgObjTraceObj = atoi(argv[1]);
    if (DbgObjTraceObj >= 0)
        Console_Print("objtrace: object %d", DbgObjTraceObj);
    else
        Console_Print("objtrace: off");
}

/* breakpoint add|remove <objN> <life|track> <offset> | breakpoint clear: the level editor's
   script-window breakpoints, driven over the --listen control socket. A hit pauses the whole
   simulation (PERSO.CPP's per-actor loop stops calling DoTrack/DoLife while paused) and logs
   "[breakpoint] paused ..." -- a `stream on` client sees that line pushed live. See `continue`
   and `step` below to resume. */
static void cmd_breakpoint(int argc, const char *argv[]) {
    if (argc >= 2 && !strcasecmp(argv[1], "clear")) {
        ScriptBreakpoint_Clear();
        Console_Print("breakpoint: cleared");
        return;
    }
    if (argc >= 5 && (!strcasecmp(argv[1], "add") || !strcasecmp(argv[1], "remove"))) {
        S32 actor = atoi(argv[2]);
        S32 kind = !strcasecmp(argv[3], "track") ? 1 : 0;
        S32 offset = atoi(argv[4]);
        if (!strcasecmp(argv[1], "add")) {
            ScriptBreakpoint_Add(actor, kind, offset);
            Console_Print("breakpoint: added actor=%d kind=%d offset=%d", (int)actor, (int)kind, (int)offset);
        } else {
            ScriptBreakpoint_Remove(actor, kind, offset);
            Console_Print("breakpoint: removed actor=%d kind=%d offset=%d", (int)actor, (int)kind, (int)offset);
        }
        return;
    }
    Console_Print("usage: breakpoint add|remove <objN> <life|track> <offset> | breakpoint clear");
}

/* continue | step: resume a script paused at a breakpoint. `step` re-pauses after exactly one
   more instruction; `continue` runs freely until the next breakpoint (or its natural yield). A
   no-op with a message when nothing is paused. */
static void cmd_continue_or_step(S32 singleStep) {
    if (!ScriptBreakpoint_IsPaused()) {
        Console_Print("not paused");
        return;
    }
    S32 actor = ScriptBreakpoint_PausedActor();
    S32 kind = ScriptBreakpoint_PausedKind();
    ScriptBreakpoint_Resume(singleStep);
    if (kind == 0)
        DoLife((U8)actor);
    else
        DoTrack((U8)actor);
    ScriptBreakpoint_SettleAfterResume();
    Console_Print(singleStep ? "step" : "continue");
    /* The resulting state, in the command's OWN response rather than left to the "! [breakpoint]
       paused ..." push event: that event and this response race down two independently-flushed
       channels (ControlServer_Poll flushes queued events before running the next pending command,
       so an event this same call queues is not guaranteed to reach the driver before or after this
       response -- see docs/knowledge/formats/control-socket-protocol.md). A driver that only acts
       on this line never has to resolve that race. */
    if (ScriptBreakpoint_IsPaused())
        Console_Print("paused actor=%d kind=%d offset=%d", (int)ScriptBreakpoint_PausedActor(), (int)ScriptBreakpoint_PausedKind(), (int)ScriptBreakpoint_PausedOffset());
    else
        Console_Print("running");
}
static void cmd_continue(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    cmd_continue_or_step(0);
}
static void cmd_step(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    cmd_continue_or_step(1);
}

/* useitem <n> [frames] [delay] | useitem trace <0|1>: inject a one-frame inventory item-use of
   var-game item n (as MenuInventory would), so an NPC's give-item check (LF_USE_INVENTORY) can be
   driven headlessly. `frames` injects over N frames, `delay` waits N frames first (land past a load
   large-jump on a throttle-skip frame). `trace 1` logs each LF_USE_INVENTORY result. */
static void cmd_useitem(int argc, const char *argv[]) {
    if (argc >= 2 && !strcasecmp(argv[1], "trace")) {
        if (argc >= 3)
            DbgUseItemTrace = atoi(argv[2]) ? 1 : 0;
        Console_Print("useitem trace: %s", DbgUseItemTrace ? "ON" : "OFF");
        return;
    }
    if (argc >= 2) {
        DbgUseItemInject = atoi(argv[1]);
        DbgUseItemInjectN = (argc >= 3) ? atoi(argv[2]) : 1;
        DbgUseItemInjectDelay = (argc >= 4) ? atoi(argv[3]) : 0;
        if (DbgUseItemInjectN < 1)
            DbgUseItemInjectN = 1;
        Console_Print("useitem: inject InventoryAction=%d over %d frame(s), after %d-frame delay",
                      DbgUseItemInject, DbgUseItemInjectN, DbgUseItemInjectDelay);
    } else {
        Console_Print("Usage: useitem <n> [frames] [delay] | useitem trace <0|1>");
    }
}

/* cubetrace <0|1>: log every cube transition (island + from -> to cube) as it happens. Run a
   playthrough (or the demo reel) with it on to trace out the game's cube-to-cube flow map. */
static void cmd_cubetrace(int argc, const char *argv[]) {
    if (argc >= 2)
        DbgCubeTrace = atoi(argv[1]) ? 1 : 0;
    Console_Print("cubetrace: %s", DbgCubeTrace ? "ON" : "OFF");
}

/* storylog <0|1>: log what every script does that a scripted playthrough checks -- lines said (by whom), choices, objects found,
   cube changes, and the game and scene variables each object's Life changed ("[story] ..." lines; GERELIFE.CPP StoryLog_Vars). */
static void cmd_storylog(int argc, const char *argv[]) {
    if (argc >= 2)
        DbgStoryLog = atoi(argv[1]) ? 1 : 0;
    Console_Print("storylog: %s", DbgStoryLog ? "ON" : "OFF");
}

/* `race <phase>`: qualify the qualifying lap, grid, go the race, over (RACEMOD.CPP RaceMod_TestPhase); -1 none of these. */
static int watch_race_phase(const char *name) {
    static const char *const phases[] = {"none", "qualify", "grid", "go", "over"};
    for (int k = 0; k < 5; k++)
        if (!strcasecmp(name, phases[k])) return k;
    return -1;
}

/* when <cond> | cmd | cmd ...   and   until <cond> [every <ticks>] [max <tries>] | cmd | cmd ...
   <cond>: cube <n> | notcube <n> | var <n> <op> <v> | varcube <n> <op> <v>, op one of = != < > <= >=. The commands after the bars
   (';' already splits a console line, so '|' here) run once as the condition holds (when), or every <ticks> until it does (until:
   default every 30, no limit). For scripted runs (CONTROL.CPP Control_AddWatch). */
/* (`near 2,4,10,12 ...`: a bit for each actor of a list; 0 for one actor alone) */
static unsigned long long watch_actor_list(const char *s) {
    if (!strchr(s, ',')) return 0;
    unsigned long long m = 0;
    for (const char *p = s; *p;) {
        const int a = atoi(p);
        if (a >= 0 && a < 64) m |= 1ULL << a;
        const char *c = strchr(p, ',');
        if (!c) break;
        p = c + 1;
    }
    return m;
}
static void cmd_watch(int until, int argc, const char *argv[]) {
    char line[1024] = "", cmds[1024];
    for (int a = 1; a < argc; a++) {
        if (strlen(line) + strlen(argv[a]) + 2 >= sizeof(line))
            break;
        if (a > 1)
            strcat(line, " ");
        strcat(line, argv[a]);
    }
    char *bar = strchr(line, '|');
    if (!bar) {
        Console_Print("%s <cond> %s| cmd | cmd ...  (cond: cube N | notcube N | var N op V | varcube N op V | said N)", until ? "until" : "when",
                      until ? "[every T] [max M] " : "");
        return;
    }
    *bar = '\0';
    snprintf(cmds, sizeof(cmds), "%s", bar + 1);
    for (char *p = cmds; *p; p++)
        if (*p == '|')
            *p = ';';
    /* (`<cond> & <cond>`: both must hold -- the second set as a guard entry of its own, Control_WatchAlso) */
    char *amp = strchr(line, '&');
    char second[512] = "";
    if (amp) {
        *amp = '\0';
        snprintf(second, sizeof(second), "%s", amp + 1);
    }
    const char *tok[16];
    int nt = 0;
    for (char *t = strtok(line, " \t"); t && nt < 16; t = strtok(NULL, " \t"))
        tok[nt++] = t;
    int what = -1, n = 0, op = 0, v = 0, used = 0, every = 30, max = 0;
    static const char *const ops[] = {"=", "!=", "<", ">", "<=", ">="};
    if (nt >= 2 && (!strcasecmp(tok[0], "cube") || !strcasecmp(tok[0], "notcube"))) {
        what = 0; op = strcasecmp(tok[0], "cube") ? 1 : 0; v = atoi(tok[1]); used = 2;
    } else if (nt >= 1 && !strcasecmp(tok[0], "walkdone")) {
        what = 4; op = 0; v = 0; used = 1; /* (no racewalk / walkto / goto going any more) */
    } else if (nt >= 1 && !strcasecmp(tok[0], "free")) {
        what = 9; op = 0; v = 0; used = 1; /* (Twinsen the player's: manual moves, no cut-scene -- CONTROL.CPP control_watch_holds) */
    } else if (nt >= 1 && (!strcasecmp(tok[0], "incar") || !strcasecmp(tok[0], "onfoot"))) {
        what = 5; op = 0; v = strcasecmp(tok[0], "incar") ? 0 : 1; used = 1; /* (Twinsen at the wheel of his car, or not) */
    } else if (nt >= 2 && !strcasecmp(tok[0], "race")) {
        what = 10; op = 0; v = watch_race_phase(tok[1]); used = 2; /* (the race's phase: RACEMOD.CPP RaceMod_TestPhase) */
        if (v < 0) what = -1;
    } else if (nt >= 3 && !strcasecmp(tok[0], "facing")) {
        what = 7; n = atoi(tok[1]); op = 0; v = atoi(tok[2]); used = 3; /* (Twinsen's heading within v of n) */
    } else if (nt >= 2 && !strcasecmp(tok[0], "skate")) {
        extern S32 RaceSkate_ModeByName(const char *name);
        what = 8; op = 0; v = RaceSkate_ModeByName(tok[1]); used = 2; /* (the skate park's board: air, rail, lip... -- RACESKATE.CPP) */
        if (v < 0) what = -1;
    } else if (nt >= 5 && !strcasecmp(tok[0], "near")) {
        what = 6; n = atoi(tok[1]); op = 0; v = atoi(tok[4]); used = 5; /* (actor n within r of x z: Control_WatchPlace) */
    } else if (nt >= 2 && !strcasecmp(tok[0], "said")) {
        what = 3; n = atoi(tok[1]); used = 2; /* (a line said from now on: Control_AddWatch) */
    } else if (nt >= 4 && (!strcasecmp(tok[0], "var") || !strcasecmp(tok[0], "varcube"))) {
        what = strcasecmp(tok[0], "var") ? 2 : 1; n = atoi(tok[1]); v = atoi(tok[3]); used = 4;
        op = -1;
        for (int k = 0; k < 6; k++)
            if (!strcmp(tok[2], ops[k]) || (k == 0 && !strcmp(tok[2], "==")))
                op = k;
    }
    if (what < 0 || op < 0) {
        Console_Print("%s: what condition is that? (cube N | notcube N | var N op V | varcube N op V | said N | walkdone | free | incar | onfoot | race qualify/grid/go/over | near ACTOR X Z R)", until ? "until" : "when");
        return;
    }
    for (int k = used; k + 1 < nt; k += 2) {
        if (!strcasecmp(tok[k], "every")) every = atoi(tok[k + 1]);
        else if (!strcasecmp(tok[k], "max")) max = atoi(tok[k + 1]);
    }
    if (!Control_AddWatch(until, what, n, op, v, every, max, cmds)) {
        Console_Print("%s: out of memory", until ? "until" : "when");
        return;
    }
    if (what == 6) {
        Control_WatchPlace(atoi(tok[2 + (strcasecmp(tok[2], "actor") ? 0 : 1)]), strcasecmp(tok[2], "actor") ? atoi(tok[3]) : INT_MIN);
        Control_WatchActors(watch_actor_list(tok[1]));
        for (int k = 5; k + 2 < nt; k++)
            if (!strcasecmp(tok[k], "offset")) Control_WatchOffset(atoi(tok[k + 1]), atoi(tok[k + 2]));
    }
    for (char *part = second[0] ? second : NULL, *rest = NULL; part; part = rest) {
        /* (each further condition, chained: `near`, `facing`, the scene, the variables -- parsed as the first) */
        char *a2 = strchr(part, '&');
        rest = NULL;
        if (a2) { *a2 = '\0'; rest = a2 + 1; }
        const char *t2[16];
        int n2t = 0;
        for (char *t = strtok(part, " \t"); t && n2t < 16; t = strtok(NULL, " \t"))
            t2[n2t++] = t;
        int w2 = -1, nn = 0, o2 = 0, v2 = 0;
        if (n2t >= 5 && !strcasecmp(t2[0], "near")) {
            w2 = 6; nn = atoi(t2[1]); v2 = atoi(t2[4]);
        } else if (n2t >= 1 && !strcasecmp(t2[0], "walkdone")) {
            w2 = 4;
        } else if (n2t >= 1 && !strcasecmp(t2[0], "free")) {
            w2 = 9;
        } else if (n2t >= 1 && (!strcasecmp(t2[0], "incar") || !strcasecmp(t2[0], "onfoot"))) {
            w2 = 5; v2 = strcasecmp(t2[0], "incar") ? 0 : 1;
        } else if (n2t >= 2 && !strcasecmp(t2[0], "race")) {
            w2 = 10; v2 = watch_race_phase(t2[1]);
            if (v2 < 0) w2 = -1;
        } else if (n2t >= 3 && !strcasecmp(t2[0], "facing")) {
            w2 = 7; nn = atoi(t2[1]); v2 = atoi(t2[2]);
        } else if (n2t >= 2 && !strcasecmp(t2[0], "skate")) {
            extern S32 RaceSkate_ModeByName(const char *name);
            w2 = 8; v2 = RaceSkate_ModeByName(t2[1]);
            if (v2 < 0) w2 = -1;
        } else if (n2t >= 2 && (!strcasecmp(t2[0], "cube") || !strcasecmp(t2[0], "notcube"))) {
            w2 = 0; o2 = strcasecmp(t2[0], "cube") ? 1 : 0; v2 = atoi(t2[1]);
        } else if (n2t >= 4 && (!strcasecmp(t2[0], "var") || !strcasecmp(t2[0], "varcube"))) {
            w2 = strcasecmp(t2[0], "var") ? 2 : 1; nn = atoi(t2[1]); v2 = atoi(t2[3]); o2 = -1;
            for (int k = 0; k < 6; k++)
                if (!strcmp(t2[2], ops[k]) || (k == 0 && !strcmp(t2[2], "==")))
                    o2 = k;
        }
        if (w2 < 0 || o2 < 0 || !Control_AddWatch(0, w2, nn, o2, v2, 1, 0, "")) {
            Console_Print("%s: what condition after & is that? (walkdone | free | incar | onfoot | race PHASE | near ACTOR X Z R | near ACTOR actor M R | facing BETA D | cube N | notcube N | var N op V | varcube N op V)", until ? "until" : "when");
        } else {
            if (w2 == 6) {
                Control_WatchPlace(atoi(t2[2 + (strcasecmp(t2[2], "actor") ? 0 : 1)]), strcasecmp(t2[2], "actor") ? atoi(t2[3]) : INT_MIN);
                Control_WatchActors(watch_actor_list(t2[1]));
                for (int k = 5; k + 2 < n2t; k++)
                    if (!strcasecmp(t2[k], "offset")) Control_WatchOffset(atoi(t2[k + 1]), atoi(t2[k + 2]));
            }
            Control_WatchAlso();
        }
    }
    Console_Print("%s: set (%s)", until ? "until" : "when", cmds);
}
static void cmd_when(int argc, const char *argv[]) { cmd_watch(0, argc, argv); }
static void cmd_until(int argc, const char *argv[]) { cmd_watch(1, argc, argv); }

/* choose <i> [j ...] | clear: the answers (0 the first) the next questions take, in turn, without their menu (GAMEMENU.CPP). */
extern void AskChoice_Queue(S32 pick);
extern S32 AskChoice_QueuedCount(void);
static void cmd_choose(int argc, const char *argv[]) {
    if (argc >= 2 && !strcasecmp(argv[1], "clear"))
        AskChoice_Queue(-1);
    else
        for (int a = 1; a < argc; a++)
            AskChoice_Queue(atoi(argv[a]));
    Console_Print("choose: %d answers queued", (int)AskChoice_QueuedCount());
}

/* mouse_capture: what the window is doing with the mouse right now (free, confined or
   relative). Read-only; mouse_confine is the setting. */
static void cmd_mouse_capture(int argc, const char *argv[]) {
    (void)argc;
    (void)argv;
    Console_Print("mouse_capture: %s", MouseCapture_Name(MouseCapture_Current()));
}

/* camnudge <dBeta> [dAlpha] [frames]: drive the analog camera without a mouse or a gamepad. Feeds
   the same per-frame nudge the right stick and the mouse drag feed, for `frames` frames (default 1,
   i.e. a single-frame stick touch). Positive dBeta orbits the way a right-stick push does. */
static void cmd_camnudge(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: camnudge <dBeta> [dAlpha] [frames]");
        return;
    }
    DbgCamNudgeBeta = atoi(argv[1]);
    DbgCamNudgeAlpha = (argc >= 3) ? atoi(argv[2]) : 0;
    DbgCamNudgeFrames = (argc >= 4) ? atoi(argv[3]) : 1;
    if (DbgCamNudgeFrames < 0)
        DbgCamNudgeFrames = 0;
    Console_Print("camnudge: dBeta %d dAlpha %d over %d frame(s)", DbgCamNudgeBeta, DbgCamNudgeAlpha,
                  DbgCamNudgeFrames);
}

/* Bound on an injected mouse delta, in pixels a poll. */
#define MOUSE_INJECT_MAX 10000

/* mouse <dx> <dy> [polls] [buttons] | mouse off: move the mouse, as a device does.
   Feeds the accumulator ManageMouse drains, so the analog camera, the recorder and the
   menus all see an ordinary mouse. `buttons` is the Click mask (1 left, 2 right, 4
   middle) held for the same span, and defaults to 2, because FlagMouseCameraDrag ships
   on and the orbit only runs while the right button is down. `camnudge` is the shortcut
   past all of this, straight to the nudge; this is the long way round on purpose. */
static void cmd_mouse(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: mouse <dx> <dy> [polls] [buttons] | mouse off");
        Console_Print("Pixels per poll. Buttons: 1 left, 2 right, 4 middle (default 2).");
        Console_Print("Polls are MyGetInput calls, the same clock `key` counts.");
        return;
    }
    if (!strcasecmp(argv[1], "off")) {
        Control_MouseClear();
        Console_Print("mouse: cleared");
        return;
    }
    if (argc < 3) {
        Console_Print("mouse: want a dy as well (run `mouse` for the usage)");
        return;
    }

    long dx = 0, dy = 0, polls = 1, buttons = 2;
    if (!console_parse_signed(argv[1], &dx) || !console_parse_signed(argv[2], &dy)) {
        Console_Print("mouse: bad delta (want two integers)");
        return;
    }
    /* A screen's worth of pixels a poll is already absurd, and the accumulator this
       feeds is an S32 that a held motion adds to on every poll: bound it here rather
       than let a typo wrap it into a camera that orbits backwards. */
    if (dx < -MOUSE_INJECT_MAX || dx > MOUSE_INJECT_MAX || dy < -MOUSE_INJECT_MAX ||
        dy > MOUSE_INJECT_MAX) {
        Console_Print("mouse: delta out of range (want -%d..%d pixels a poll)",
                      MOUSE_INJECT_MAX, MOUSE_INJECT_MAX);
        return;
    }
    if (argc >= 4 && !console_parse_count(argv[3], &polls, 1)) {
        Console_Print("mouse: bad poll count '%s' (want a positive integer)", argv[3]);
        return;
    }
    if (argc >= 5 && !console_parse_count(argv[4], &buttons, 0)) {
        Console_Print("mouse: bad button mask '%s' (want a non-negative integer)", argv[4]);
        return;
    }

    if (!Control_MouseMove((S32)dx, (S32)dy, (U32)buttons, (U32)polls)) {
        Console_Print("mouse: could not schedule");
        return;
    }
    Console_Print("mouse: (%ld, %ld) per poll for %ld poll(s), buttons 0x%lX (now %u)", dx, dy,
                  polls, buttons, (unsigned)Control_KeyPollCount());
}

/* Bound on one injected wheel turn, in notches: the accumulator it feeds holds 8 either way. */
#define WHEEL_INJECT_MAX 8
/* Bound on its delay, in polls: hours of play, and far from wrapping the poll clock. */
#define WHEEL_DELAY_MAX 1000000

/* wheel <notches> [delay] | wheel off: turn the mouse wheel, as a device does. Up is positive.
   The turn lands on one poll, `delay` polls from now, so a menu walk can arm its turns together
   with its keys. */
static void cmd_wheel(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: wheel <notches> [delay] | wheel off");
        Console_Print("Notches up are positive (-%d..%d). Delay in input polls, the clock `key` counts.",
                      WHEEL_INJECT_MAX, WHEEL_INJECT_MAX);
        return;
    }
    if (!strcasecmp(argv[1], "off")) {
        Control_WheelClear();
        Console_Print("wheel: cleared");
        return;
    }
    long notches = 0, delay = 0;
    if (!console_parse_signed(argv[1], &notches) || notches == 0 || notches < -WHEEL_INJECT_MAX ||
        notches > WHEEL_INJECT_MAX) {
        Console_Print("wheel: bad notches '%s' (want a non-zero integer, -%d..%d)", argv[1], WHEEL_INJECT_MAX,
                      WHEEL_INJECT_MAX);
        return;
    }
    if (argc >= 3 && (!console_parse_count(argv[2], &delay, 0) || delay > WHEEL_DELAY_MAX)) {
        Console_Print("wheel: bad delay '%s' (want 0..%d polls)", argv[2], WHEEL_DELAY_MAX);
        return;
    }
    if (!Control_WheelTurn((S32)notches, (U32)delay)) {
        Console_Print("wheel: could not schedule (8 turns already waiting)");
        return;
    }
    Console_Print("wheel: %ld notch(es) in %ld poll(s) (now %u)", notches, delay, (unsigned)Control_KeyPollCount());
}

/* stick <x> <y> [polls] | stick off: hold the gamepad right stick, in SDL axis units
   (-32767..32767, deadzone in JoystickDeadzone). Reports a pad present while it runs,
   because the analog camera asks before it reads the axes. The left stick is not here:
   it reaches the game as scancodes in the key table, which `key` already covers. */
static void cmd_stick(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: stick <x> <y> [polls] | stick off");
        Console_Print("SDL axis units, -32767..32767. Right stick only (the left is keys).");
        return;
    }
    if (!strcasecmp(argv[1], "off")) {
        Control_StickClear();
        Console_Print("stick: centred");
        return;
    }
    if (argc < 3) {
        Console_Print("stick: want a y as well (run `stick` for the usage)");
        return;
    }

    long x = 0, y = 0, polls = 1;
    if (!console_parse_signed(argv[1], &x) || !console_parse_signed(argv[2], &y)) {
        Console_Print("stick: bad axis (want two integers)");
        return;
    }
    if (x < -32767 || x > 32767 || y < -32767 || y > 32767) {
        Console_Print("stick: axis out of range (want -32767..32767)");
        return;
    }
    if (argc >= 4 && !console_parse_count(argv[3], &polls, 1)) {
        Console_Print("stick: bad poll count '%s' (want a positive integer)", argv[3]);
        return;
    }

    if (!Control_StickHold((S16)x, (S16)y, (U32)polls)) {
        Console_Print("stick: could not schedule");
        return;
    }
    Console_Print("stick: (%ld, %ld) for %ld poll(s) (now %u)", x, y, polls,
                  (unsigned)Control_KeyPollCount());
}

/* inputflow [reset]: the per-boundary input counters (SYSTEM/INPUT_FLOW.H).
 *
 * One line per boundary, both sides of each, because the number that matters is
 * the gap between them rather than either column alone. `reset` zeroes them so a
 * socket session can measure one scenario at a time from a running engine
 * instead of paying a boot per measurement. */
static void cmd_inputflow(int argc, const char *argv[]) {
    if (argc >= 2 && !strcmp(argv[1], "reset")) {
        InputFlow_Reset();
        Console_Print("inputflow: reset");
        return;
    }

    Console_Print("b1 sdl->polled: down %u up %u -> rises %u over %u poll(s), gap %d",
                  (unsigned)InputFlow.KeyDownEvents, (unsigned)InputFlow.KeyUpEvents,
                  (unsigned)InputFlow.PolledRises, (unsigned)InputFlow.PollsSampled,
                  (int)InputFlow.KeyDownEvents - (int)InputFlow.PolledRises);
    Console_Print("b2 polled->input: keys %u -> actions %u (masked %u), gap %d",
                  (unsigned)InputFlow.TabKeyRises, (unsigned)InputFlow.InputRises,
                  (unsigned)InputFlow.InputRisesMasked,
                  (int)InputFlow.TabKeyRises - (int)InputFlow.InputRises);
    Console_Print("b3 input->sim: %u frame(s) with an edge, %u skipped, %u of those action edges",
                  (unsigned)InputFlow.FramesWithEdge, (unsigned)InputFlow.FramesWithEdgeSkipped,
                  (unsigned)InputFlow.ActionEdgesSkipped);
}

/* lightning [tenths]: the flash a script's LM_ECLAIR starts (GERELIFE.CPP), so the palette
   strobe can be watched anywhere, at any frame rate, without a storm or the spell. */
static void cmd_lightning(int argc, const char *argv[]) {
    const char *why = console_avail_in_game_scene();
    if (why) {
        Console_Print("%s", why);
        return;
    }
    S32 tenths = (argc >= 2) ? atoi(argv[1]) : 10;
    if (tenths < 1 || tenths > 255) {
        Console_Print("Usage: lightning [tenths], 1 to 255 (a script's range)");
        return;
    }
    const S32 n = InitIncrustDisp(INCRUST_ECLAIR, 0, 0, 0, 0, 0, 1);
    if (n == -1) {
        Console_Print("No free overlay slot for the flash.");
        return;
    }
    ListIncrustDisp[n].TimerEnd = TimerRefHR + tenths * 100;
    Console_Print("lightning: %d.%d s", (int)(tenths / 10), (int)(tenths % 10));
}

/* skipmodals <0|1|2>: abort dialogue modals immediately so a headless run does not hang on a
   give/talk dialog (a modal spins waiting for a keypress while the main tick loop is stalled). */
static void cmd_skipmodals(int argc, const char *argv[]) {
    if (argc >= 2)
        DbgSkipModals = atoi(argv[1]) == 2 ? 2 : (atoi(argv[1]) ? 1 : 0);
    Console_Print("skipmodals: %s", DbgSkipModals == 2 ? "PACED (each page held to be read, turned without a key)"
                                                       : DbgSkipModals ? "ON" : "OFF");
}

/* dialshot <path> [steps]: a picture of the next dialogue a script opens, `steps` steps of its typewriter in (8; or at its page's end),
   its speaker the script's -- who is on the screen while someone speaks. With skipmodals on, the dialogue runs on to the picture and ends
   there. */
static void cmd_dialshot(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("usage: dialshot <path.png> [steps]");
        return;
    }
    const S32 steps = argc >= 3 ? (S32)atoi(argv[2]) : 8;
    Dial_RequestCaptureNext(argv[1], steps);
    Console_Print("dialshot: the next dialogue, %d steps in -> %s", (int)steps, argv[1]);
}

/* storymode <0|1>: the run played as the race game's Story Mode story, as if its menu had started it (RACEGAME.CPP
   RaceGame_StoryTest) -- a headless run has no menu to choose it from. Its scene changes then keep story.lba. */
/* storytwo [x y w h]: tests -- Story Mode with two players: this game hosts at this PC and starts player 2's as Zoe (RACEGAME.CPP
   RaceGame_StoryTwoTest; player 2's window at x y w h, default 0 0 640 480; LBA2_P2_HEADLESS for none, LBA2_P2_LISTEN for its console) */
static void cmd_storytwo(int argc, const char *argv[]) {
    const int x = argc >= 5 ? atoi(argv[1]) : 0, y = argc >= 5 ? atoi(argv[2]) : 0, w = argc >= 5 ? atoi(argv[3]) : 640, h = argc >= 5 ? atoi(argv[4]) : 480;
    Console_Print("storytwo: %s", RaceGame_StoryTwoTest(x, y, w, h) ? "player 2's game started as Zoe" : "failed (see the log)");
}
static void cmd_storymode(int argc, const char *argv[]) {
    const int on = argc >= 2 ? atoi(argv[1]) : 1;
    RaceGame_StoryTest(on);
    Console_Print("storymode: %s", on ? "ON" : "OFF");
}

/* zonelist [type]: list the current cube's scene zones (ListZone) -- box, type, Num and Info fields.
   Zones are invisible to --dump-state (which only reports NbZones), yet they are what drives a
   walkthrough: type 2 (scenaric) sets the hero's ZoneSce, which his Life script reads via
   LF_ZONE_OBJ to award a pickup/fire an event; type 4 (giver) hands an item on action inside the
   box; type 0 changes cube. Printing the boxes turns "walk to the drawer" into a concrete
   `teleport <x> <y> <z>` the harness can drive. Optional [type] filters to one zone type. */
static const char *ZoneTypeName(S32 t) {
    switch (t) {
    case 0:
        return "cube"; // scene transition (Info0..5 = target cube/pos)
    case 1:
        return "camera";
    case 2:
        return "scenaric"; // sets hero ZoneSce = Num -> Life LF_ZONE_OBJ
    case 3:
        return "grid";
    case 4:
        return "giver"; // gives bonus/item on action inside
    case 5:
        return "message";
    case 6:
        return "ladder";
    case 7:
        return "escalator"; // conveyor: Info2 picks the direction
    case 8:
        return "hit";
    case 9:
        return "rail";
    default:
        return "?";
    }
}
static void cmd_zonelist(int argc, const char *argv[]) {
    if (!ListZone || NbZones <= 0) {
        Console_Print("zonelist: no zones (load a scene first)");
        return;
    }
    int filter = (argc >= 2) ? atoi(argv[1]) : -1;
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    Console_Print("zonelist: %d zone(s) in cube %d; hero @ (%d,%d,%d) ZoneSce=%d", (int)NbZones,
                  (int)NumCube, (int)hero->Obj.X, (int)hero->Obj.Y, (int)hero->Obj.Z,
                  (int)hero->ZoneSce);
    T_ZONE *ptrz = ListZone;
    for (S32 n = 0; n < NbZones; n++, ptrz++) {
        if (filter >= 0 && ptrz->Type != filter)
            continue;
        int inside = ZonePointInBox(hero->Obj.X, hero->Obj.Y, hero->Obj.Z, ptrz->X0, ptrz->Y0,
                                    ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1);
        /* Info7 is the flag word that decides whether a zone does anything, and for a camera
           zone it decides how often: ZONE_ON is the enable, ZONE_OBLIGATOIRE re-aims the camera
           every frame the hero is inside, and without it the zone fires once and latches
           ZONE_ACTIVE until he leaves. Printing the raw byte as well as the names, since a zone
           may carry bits this does not name. */
        char flags[64];
        snprintf(flags, sizeof(flags), "%s%s%s%s%s",
                 (ptrz->Info7 & ZONE_INIT_ON) ? "init_on " : "",
                 (ptrz->Info7 & ZONE_ON) ? "on " : "",
                 (ptrz->Info7 & ZONE_ACTIVE) ? "active " : "",
                 (ptrz->Info7 & ZONE_OBLIGATOIRE) ? "forced " : "",
                 (ptrz->Info7 & ZONE_RELEASED) ? "released " : "");

        /* All seven Info slots. Which of them carry meaning depends on the type (docs/ZONES.md
           has the per-type map), and the four beyond Info3 are where the interesting authored
           values live: a camera zone keeps its whole shot there, and Info4..Info6 are its
           BetaCam, GammaCam and VueDistance. Printing only Info0..Info3 hid those entirely, so
           anything comparing what a shot asks for against what the camera actually does had to
           rebuild this command first. */
        Console_Print("  [%2d] %-9s Num=%-4d box=(%d,%d,%d)-(%d,%d,%d) info=%d,%d,%d,%d,%d,%d,%d flags=0x%02x %s%s",
                      (int)n, ZoneTypeName(ptrz->Type), (int)ptrz->Num, (int)ptrz->X0, (int)ptrz->Y0,
                      (int)ptrz->Z0, (int)ptrz->X1, (int)ptrz->Y1, (int)ptrz->Z1, (int)ptrz->Info0,
                      (int)ptrz->Info1, (int)ptrz->Info2, (int)ptrz->Info3, (int)ptrz->Info4,
                      (int)ptrz->Info5, (int)ptrz->Info6, (unsigned)ptrz->Info7,
                      flags, inside ? " <-- HERO" : "");
    }
}

/* Parse a `+`/`,`-separated flag list (e.g. "up+throw") or a raw 0xNNN mask into a bitmask.
   strtok-free so it is safe to call while the `seq` parser holds a strtok context. A "-"/"none"
   token is an empty gap (contributes nothing), so a sequence can release everything for a span. */
static bool parse_input_flags(const char *s, U32 *out) {
    static const struct {
        const char *name;
        U32 bit;
    } flags[] = {
        {"up", I_UP},
        {"down", I_DOWN},
        {"left", I_LEFT},
        {"right", I_RIGHT},
        {"action", I_ACTION_M},
        {"search", I_ACTION_ALWAYS},
        {"throw", I_THROW},
        {"esquive", I_ESQUIVE},
        {"inventory", I_INVENTORY},
        {"holomap", I_HOLOMAP},
    };
    char *end = NULL;
    long v = strtol(s, &end, 0);
    if (end != s && *end == '\0') {
        *out = (U32)v; // raw mask
        return true;
    }
    U32 bits = 0;
    char tok[24];
    size_t ti = 0;
    for (const char *p = s;; p++) {
        if (*p == '+' || *p == ',' || *p == '\0') {
            tok[ti] = '\0';
            if (ti > 0 && strcmp(tok, "-") != 0 && strcasecmp(tok, "none") != 0) {
                U32 b = 0;
                for (size_t i = 0; i < sizeof(flags) / sizeof(flags[0]); i++)
                    if (!strcasecmp(tok, flags[i].name)) {
                        b = flags[i].bit;
                        break;
                    }
                if (!b) {
                    Console_Print("input: unknown flag '%s'", tok);
                    return false;
                }
                bits |= b;
            }
            ti = 0;
            if (*p == '\0')
                break;
        } else if (ti < sizeof(tok) - 1) {
            tok[ti++] = *p;
        }
    }
    *out = bits;
    return true;
}

/* Parse a "start:flags:dur[/...]" timeline spec and schedule it, clearing the timeline first.
   frameBased picks the clock: sim ticks (seq) or rendered frames (fseq). Returns the event count,
   or -1 on a parse error (message printed, timeline left cleared). strtok on "/" is safe here
   because parse_input_flags is strtok-free. */
static int parse_and_schedule_seq(const char *spec, int frameBased) {
    const char *name = frameBased ? "fseq" : "seq";
    Control_InputClear();
    char buf[256];
    snprintf(buf, sizeof(buf), "%s", spec);
    int n = 0;
    for (char *ev = strtok(buf, "/"); ev; ev = strtok(NULL, "/")) {
        char *c1 = strchr(ev, ':');
        char *c2 = c1 ? strchr(c1 + 1, ':') : NULL;
        if (!c1 || !c2) {
            Console_Print("input %s: bad event '%s' (want start:flags:dur)", name, ev);
            Control_InputClear();
            return -1;
        }
        *c1 = '\0';
        *c2 = '\0';
        // strtol (not atol) so a non-numeric or empty start/dur is a reported error, not a silent 0.
        char *e1 = NULL, *e2 = NULL;
        long start = strtol(ev, &e1, 10);
        long dur = strtol(c2 + 1, &e2, 10);
        if (*ev == '\0' || *e1 != '\0' || *(c2 + 1) == '\0' || *e2 != '\0' || start < 0 || dur < 0) {
            Console_Print("input %s: bad start/dur in event (want non-negative integers)", name);
            Control_InputClear();
            return -1;
        }
        U32 bits = 0;
        if (!parse_input_flags(c1 + 1, &bits)) {
            Control_InputClear();
            return -1;
        }
        int ok = frameBased ? Control_InputScheduleFrame((U32)start, (U32)dur, bits)
                            : Control_InputSchedule((U32)start, (U32)dur, bits);
        if (!ok) {
            Console_Print("input %s: too many events (max 16)", name);
            Control_InputClear();
            return -1;
        }
        n++;
    }
    return n;
}

/* input <flags> [ticks] | input seq <t:flags:dur[/...]> | input fseq <f:flags:dur[/...]>
   | input trace <0|1> | input off
   Drive the hero headlessly. seq durations are SIM ticks (docs/plan/INPUT_SIM_PLAN.md) so a hold means
   the same gameplay across --fixed-timestep settings (a throttle-skipped frame consumes no tick).
   fseq durations are RENDERED frames, so a press can be placed on a throttle-skipped frame to
   reproduce the input-edge drop. Flags combine with + or , (or a raw 0xNNN mask). Examples:
     input up 120                    float/walk forward for 120 sim ticks
     input up+throw 30               hold forward and fire together for 30 ticks
     input seq 0:up:60/60:up+throw:30  walk 60 ticks, then walk+fire 30 ticks
     input fseq 3:action:4           press action on rendered frames 3-6 (a skip frame at high refresh)
     input trace 1                   log injected mask + hero anim/pos each sim tick */
/* autodrive <0|1> [look cells] [side cells] [pace %]: a race-track mod's test pilot drives the player's car along the first opponent's line
   (RACEMOD.CPP), or that far to one side of it (to the left of the way it runs, x east and z south: a pilot against a rail) -- at that
   percent of the line's speed (a slower driver: the race's levels' benchmark). */
static void cmd_autodrive(int argc, const char *argv[]) {
    extern void RaceMod_AutoDrive(int on, double lookCells, double sideCells);
    extern void RaceMod_AutoPace(double percent);
    if (argc < 2) {
        Console_Print("Usage: autodrive <0|1> [look ahead, cells] [to the side, cells] [pace, percent of the line's speed]");
        return;
    }
    RaceMod_AutoDrive(atoi(argv[1]), argc >= 3 ? atof(argv[2]) : 0, argc >= 4 ? atof(argv[3]) : 0);
    if (argc >= 5) RaceMod_AutoPace(atof(argv[4]));
    Console_Print("autodrive: %s", atoi(argv[1]) ? "on" : "off");
}

/* pokersim <matches> [plain|fold|call|timid] [rig] [bet size shove commit] [seed]: heads-up poker matches against the grid's fixer played out at
   once, no screen (RACEMOD.CPP RaceMod_PokerSim) -- Twinsen following the hints, folding everything, calling everything, or following
   the hints but folding to the fixer's big bets; the table rigged `rig` in a hundred (default 60); the fixer's play tuned for the run.
   Prints the matches won and the hands each took. */
static void cmd_pokersim(int argc, const char *argv[]) {
    extern void RaceMod_PokerSim(int matches, int policy, int rig, const double *tune, unsigned seed, char *out, int outSize);
    if (argc < 2) {
        Console_Print("Usage: pokersim <matches> [plain|fold|call|timid] [rig %%] [bet size shove commit] [seed]");
        return;
    }
    int policy = 0;
    if (argc >= 3) policy = !strcmp(argv[2], "fold") ? 1 : !strcmp(argv[2], "call") ? 2 : !strcmp(argv[2], "timid") ? 3 : 0;
    const int rig = argc >= 4 ? atoi(argv[3]) : 60;
    double tune[4];
    const int tuned = argc >= 8;
    if (tuned) for (int i = 0; i < 4; i++) tune[i] = atof(argv[4 + i]);
    const unsigned seed = argc >= 9 ? (unsigned)strtoul(argv[8], NULL, 0) : 0;
    char out[2048];
    RaceMod_PokerSim(atoi(argv[1]), policy, rig, tuned ? tune : NULL, seed, out, (int)sizeof(out));
    for (char *line = out; *line;) {
        char *end = strchr(line, '\n');
        if (end) *end = 0;
        Console_Print("%s", line);
        if (!end) break;
        line = end + 1;
    }
}

/* autoshort <0|1> [branches]: the test pilot (autodrive) drives a line with the track's shortcuts taken -- the raised road's branches
   shorter than the way round, the teleporters that come out further round the lap (RACEMOD.CPP BuildShortLine). For the game's Hard
   ghosts. `branches` (1 the first, comma-separated: "2", "1,2"): those branches and no others, over the line's start too -- to try one. */
static void cmd_autoshort(int argc, const char *argv[]) {
    extern void RaceMod_AutoShort(int on, unsigned force);
    if (argc < 2) {
        Console_Print("Usage: autoshort <0|1> [branches]");
        return;
    }
    unsigned force = 0;
    for (const char *p = argc > 2 ? argv[2] : ""; *p; p++)
        if (*p >= '0' && *p <= '9') {
            const int b = atoi(p);
            if (b >= 1 && b <= 32) force |= 1u << (b - 1);
            while (p[1] >= '0' && p[1] <= '9') p++;
        }
    RaceMod_AutoShort(atoi(argv[1]), force);
    Console_Print("autoshort: %s", atoi(argv[1]) ? "on" : "off");
}

/* autoline <0|1> [margin]: the test pilot's line pulled tight across the raised road, its bends cut as wide as the road gives, `margin`
   cells inside its edges (RACEMOD.CPP SmoothAutoLine). For the game's Extreme ghosts. */
static void cmd_autoline(int argc, const char *argv[]) {
    extern void RaceMod_AutoLine(int on, double marginCells);
    if (argc < 2) {
        Console_Print("Usage: autoline <0|1> [margin cells]");
        return;
    }
    RaceMod_AutoLine(atoi(argv[1]), argc > 2 ? atof(argv[2]) : 0);
    Console_Print("autoline: %s", atoi(argv[1]) ? "on" : "off");
}

/* autoslide <0|1> [on degrees] [plan]: the test pilot slides round the bends on the handbrake -- held while the way the car goes is more
   than `on` degrees off the line's bearing, the bends planned at `plan` times the steering's speed (RACEMOD.CPP).
   autoslide 2 [on degrees] [plan] [most degrees]: a slide for its mini-turbo through each bend the line shows ahead that turns `on` to
   `most` degrees in the next 1.1 s. */
static void cmd_autoslide(int argc, const char *argv[]) {
    extern void RaceMod_AutoSlide(int on, double onDeg, double plan, double mostDeg);
    if (argc < 2) {
        Console_Print("Usage: autoslide <0|1|2> [on degrees] [plan] [most degrees]");
        return;
    }
    RaceMod_AutoSlide(atoi(argv[1]), argc > 2 ? atof(argv[2]) : 0, argc > 3 ? atof(argv[3]) : 0, argc > 4 ? atof(argv[4]) : 0);
    Console_Print("autoslide: %s", atoi(argv[1]) ? "on" : "off");
}

/* raceview <0|1|2>: the race camera's view -- 0 inside the car, 1 just behind it, 2 further back -- as V changes it during a race
   (RACEMOD.CPP camera=). For headless tests. */
static void cmd_raceview(int argc, const char *argv[]) {
    extern void RaceMod_SetCameraView(int view);
    if (argc < 2) {
        Console_Print("Usage: raceview <0 inside the car|1 just behind|2 further back>");
        return;
    }
    RaceMod_SetCameraView(atoi(argv[1]));
    Console_Print("raceview: %d", atoi(argv[1]));
}

/* walkto <x z>... | walkto off: Twinsen on foot walked through the points (island units) by the keys a player would press, in any game
   (RACEMOD.CPP RaceMod_WalkTo) -- for headless tests that move him by inputs alone. */
/* (both, 2026-11-07: "... actor <n> [reach]" -- then up to actor n, wherever it has moved, till within reach (800) of it and facing it;
   "... action" -- the action key pressed once at the walk's end; a walk through a door into or out of a building ends there) */
static int walk_extras(int argc, const char *argv[], int *actor, double *reach, int *action) {
    *actor = -1; *reach = 0; *action = 0;
    int end = argc;
    for (int i = 1; i < argc; i++) {
        if (!strcasecmp(argv[i], "action")) { *action = 1; if (i < end) end = i; }
        else if (!strcasecmp(argv[i], "actor") && i + 1 < argc) {
            *actor = atoi(argv[i + 1]);
            if (i < end) end = i;
            if (i + 2 < argc && isdigit((unsigned char)argv[i + 2][0])) { *reach = atof(argv[i + 2]); i++; }
            i++;
        }
    }
    return end;
}

static void cmd_walkto(int argc, const char *argv[]) {
    extern void RaceMod_WalkTo(int n, const double *xz);
    extern void RaceMod_WalkThen(int actor, double reach, int action);
    double xz[64];
    int n = 0, actor, action;
    double reach;
    const int end = walk_extras(argc, argv, &actor, &reach, &action);
    for (int i = 1; i + 1 < end && n < 32; i += 2) { xz[2 * n] = atof(argv[i]); xz[2 * n + 1] = atof(argv[i + 1]); n++; }
    RaceMod_WalkTo(n, xz);
    if (actor >= 0 || action) RaceMod_WalkThen(actor, reach, action);
    Console_Print("walkto: %d point(s)%s%s", n, actor >= 0 ? ", then to an actor" : "", action ? ", then the action key" : "");
}

/* racewalk [+] <x z>... [car] | racewalk off: with a race file's on_foot=, Twinsen out of his car walked on foot through the points (island
   units), then -- with "car" -- to his car and into it (RACEMOD.CPP RaceMod_Walk); "+" first: more points after those given before (a
   command line holds a few). For headless tests of the Temple of Bu's party. */
/* goto <x z>... [actor <n> [reach]] [action] | goto off: each place walked to in turn, outside by a way planned round what is in the
   way (RACEMOD.CPP RaceMod_Goto: the cube's ground, its decors' boxes, water and steps), through scene edges and doors (a door ends one
   place: the next is in the new scene's units) -- only the keys a player would press, for the playthrough by inputs alone (2026-11-07). */
static void cmd_goto(int argc, const char *argv[]) {
    extern void RaceMod_Goto(int n, const double *xz);
    extern void RaceMod_WalkThen(int actor, double reach, int action);
    double xz[64];
    int n = 0, actor, action;
    double reach;
    const int end = walk_extras(argc, argv, &actor, &reach, &action);
    for (int i = 1; i + 1 < end && n < 16; i += 2) { xz[2 * n] = atof(argv[i]); xz[2 * n + 1] = atof(argv[i + 1]); n++; }
    RaceMod_Goto(n, xz);
    if (actor >= 0 || action) RaceMod_WalkThen(actor, reach, action);
    Console_Print("goto: %d place(s)%s%s", n, actor >= 0 ? ", then to an actor" : "", action ? ", then the action key" : "");
}

/* stepend: a scripted run's tick count moved on to its next --exec-at (CONTROL.CPP Control_StepEnd) -- a playthrough step ended as soon
   as what it played is done (its end's state dump and save are the next scheduled), not at a budget sized for the slowest walk */
extern "C" long Control_StepEnd(void);   // (CONTROL.H's C block)
static void cmd_stepend(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    const long t = Control_StepEnd();
    if (t < 0) Console_Print("stepend: nothing scheduled left");
    else Console_Print("stepend: on to tick %ld", t);
}

/* gotomap <file.ppm>: the goto planner's map of the cube Twinsen is in (RACEMOD.CPP RaceMod_GotoMap) */
static void cmd_gotomap(int argc, const char *argv[]) {
    extern void RaceMod_GotoMap(const char *file);
    if (argc < 2) { Console_Print("Usage: gotomap <file.ppm>"); return; }
    RaceMod_GotoMap(argv[1]);
    Console_Print("gotomap: %s", argv[1]);
}

/* turnto <beta> | turnto off: Twinsen turned on the spot by the left / right keys till he faces beta (RACEMOD.CPP RaceMod_TurnTo) --
   the scripted playthrough by inputs, 2026-11-11: facing the water before jumping onto the sewers' floating logs. `walkdone` waits for it. */
extern "C" void RaceMod_TurnTo(int beta);
extern "C" void RaceMod_DriveCap(int kmh);
/* drivecap <km/h> | drivecap 0: the console's drive in the car (racewalk ... car) braked whenever it is over that speed (RACEMOD.CPP) */
static void cmd_drivecap(int argc, const char *argv[]) {
    if (argc < 2) { Console_Print("Usage: drivecap <km/h> | drivecap 0"); return; }
    RaceMod_DriveCap(atoi(argv[1]));
}
static void cmd_turnto(int argc, const char *argv[]) {
    if (argc < 2) { Console_Print("Usage: turnto <beta 0..4095> | turnto off"); return; }
    RaceMod_TurnTo(strcasecmp(argv[1], "off") ? atoi(argv[1]) : -1);
}
// Every extra in use (sprite or body not -1): where it is, what it is, whose -- the things lying about the scene that are no actor
static void cmd_extralist(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    int n = 0;
    for (int i = 0; i < MAX_EXTRAS; i++) {
        const T_EXTRA *e = &ListExtra[i];
        if (e->Sprite == -1) continue;
        Log_Info("[extra] %d: at (%d,%d,%d) sprite %d body %d flags 0x%X info %d owner %d divers %d timeout %d", i, (int)e->PosX, (int)e->PosY, (int)e->PosZ,
                 (int)e->Sprite, (int)e->Body, (unsigned)e->Flags, (int)e->Info, (int)e->Owner, (int)e->Divers, (int)e->TimeOut);
        n++;
    }
    Log_Info("[extra] %d in use in cube %d", n, (int)NumCube);
}

static void cmd_racewalk(int argc, const char *argv[]) {
    extern void RaceMod_Walk(int n, const double *xz, int car, int more);
    extern void RaceMod_WalkThen(int actor, double reach, int action);
    double xz[64];
    int n = 0, car = 0, more = 0, actor, action;
    double reach;
    const int end = walk_extras(argc, argv, &actor, &reach, &action);
    for (int i = 1; i < end; i++) {
        if (i == 1 && !strcmp(argv[i], "+")) { more = 1; continue; }
        if (!strcasecmp(argv[i], "car")) { car = 1; continue; }
        if (!strcasecmp(argv[i], "off")) { n = 0; car = 0; more = 0; break; }
        if (i + 1 < argc && n < 32) { xz[2 * n] = atof(argv[i]); xz[2 * n + 1] = atof(argv[i + 1]); n++; i++; }
    }
    RaceMod_Walk(n, xz, car, more);
    if (actor >= 0 || action) RaceMod_WalkThen(actor, reach, action);
    Console_Print("racewalk: %d point(s)%s%s%s%s", n, more ? " more" : "", car ? ", then into the car" : "", actor >= 0 ? ", then to an actor" : "",
                  action ? ", then the action key" : "");
}

/* racestop <x> <z> <reach>: with a race file's on_foot=, the test pilot's car stopped once it comes within <reach> of the place (island
   units) and Twinsen got out (RACEMOD.CPP RaceMod_StopAt) -- then any racewalk given walks him. */
/* intocar: Twinsen into his car where he stands -- the scene's car actor brought to him (RACEMOD.CPP RaceMod_IntoCarHere). For headless tests
   (drive_in=, 2026-11-15: driven up to a door into an inside scene). */
static void cmd_intocar(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern S32 RaceMod_IntoCarHere(void);
    Console_Print(RaceMod_IntoCarHere() ? "intocar: in his car" : "intocar: no car in this scene");
}

static void cmd_racestop(int argc, const char *argv[]) {
    extern void RaceMod_StopAt(double x, double z, double reach);
    if (argc < 4) { Console_Print("Usage: racestop <x> <z> <reach>"); return; }
    RaceMod_StopAt(atof(argv[1]), atof(argv[2]), atof(argv[3]));
    Console_Print("racestop: within %s of (%s, %s)", argv[3], argv[1], argv[2]);
}

/* raceplan <top%> <accel%> <brake%> <steer%> | raceplan file <setups> <out> [points]: a race-track mod's racing line planned again for a car
   setup scaled by those percentages, and its perfect lap (RACEMOD.CPP RaceMod_PlanLap); with a file, one setup a line ("top accel brake
   steer") and the laps written to <out> ("top accel brake steer lap flat% bends%"). For comparing setups on a track. With [points], each
   setup's plan point by point too, one setup after another ("# setup top accel brake steer", then RACEMOD.CPP PlanPointsOut's lines: each
   point's place, planned speed, bend radius and the raised road's width there) -- for tools/RaceTrackStress/drive.py, how the setup
   handles along the lap. */
static void cmd_raceplan(int argc, const char *argv[]) {
    extern double RaceMod_PlanLap(double topPct, double accelPct, double brakePct, double steerPct, double *flatShare, double *bendShare);
    extern void RaceMod_PlanPointsTo(FILE *f);
    double flat = 0, bend = 0;
    if ((argc == 4 || argc == 5) && !strcmp(argv[1], "file")) {
        FILE *in = fopen(argv[2], "r");
        FILE *out = in ? fopen(argv[3], "w") : NULL;
        FILE *points = out && argc == 5 ? fopen(argv[4], "w") : NULL;
        if (!in || !out || (argc == 5 && !points)) {
            if (in) fclose(in);
            if (out) fclose(out);
            Console_Print("raceplan: can't read %s or write %s", argv[2], argv[3]);
            return;
        }
        char line[256];
        int n = 0;
        while (fgets(line, sizeof(line), in)) {
            double t, a, b, st;
            if (sscanf(line, "%lf %lf %lf %lf", &t, &a, &b, &st) != 4) continue;
            if (points) fprintf(points, "# setup %g %g %g %g\n", t, a, b, st);
            RaceMod_PlanPointsTo(points);
            const double lap = RaceMod_PlanLap(t, a, b, st, &flat, &bend);
            RaceMod_PlanPointsTo(NULL);
            fprintf(out, "%g %g %g %g %.3f %.1f %.1f\n", t, a, b, st, lap, flat * 100, bend * 100);
            n++;
        }
        fclose(in);
        fclose(out);
        if (points) fclose(points);
        Console_Print("raceplan: %d setups -> %s", n, argv[3]);
        return;
    }
    if (argc < 5) { Console_Print("Usage: raceplan <top%> <accel%> <brake%> <steer%> | raceplan file <setups> <out> [points]"); return; }
    const double lap = RaceMod_PlanLap(atof(argv[1]), atof(argv[2]), atof(argv[3]), atof(argv[4]), &flat, &bend);
    if (lap < 0) Console_Print("raceplan: no racing line with its bends' radii");
    else Console_Print("raceplan: a perfect lap %.2f s (flat out %.0f%%, round the bends %.0f%%, between %.0f%%)", lap, flat * 100, bend * 100, 100 - flat * 100 - bend * 100);
}

/* raceitem <n>: Twinsen uses a race-track mod's power-up now (0 fuel, 1 protection, 2 lightning, 3 penguin, 4 super jet-pack, 5 oil);
   raceblast [cells]: a nitro penguin goes off that far ahead of his car (RACEMOD.CPP, tests). */
/* framedump start <video.mp4> [seconds] [fps] | framedump stop: a video of the game recorded from inside it (FRAMEDUMP.CPP). */
static void cmd_framedump(int argc, const char *argv[]) {
    extern int FrameDump_Start(const char *path, int seconds, int fps, int wallClock);
    extern void FrameDump_Stop(void);
    extern int FrameDump_Active(void);
    if (argc >= 3 && !strcmp(argv[1], "start")) {
        const int ok = FrameDump_Start(argv[2], argc >= 4 ? atoi(argv[3]) : 0, argc >= 5 ? atoi(argv[4]) : 60,
                                       argc >= 6 && !strcmp(argv[5], "wall"));
        Console_Print("framedump: %s", ok ? "started" : "failed");
    } else if (argc >= 4 && !strcmp(argv[1], "at")) {
        extern int FrameDump_At(double seconds, const char *cmd);
        char cmd[200] = "";
        for (int i = 3; i < argc; i++) {
            if (i > 3) strncat(cmd, " ", sizeof(cmd) - strlen(cmd) - 1);
            strncat(cmd, argv[i], sizeof(cmd) - strlen(cmd) - 1);
        }
        Console_Print("framedump at %s: %s", argv[2], FrameDump_At(atof(argv[2]), cmd) ? cmd : "(full)");
    } else if (argc >= 2 && !strcmp(argv[1], "stop")) {
        FrameDump_Stop();
        Console_Print("framedump: stopped");
    } else {
        extern double FrameDump_Seconds(void);
        if (FrameDump_Active())
            Console_Print("framedump: recording, %.3f s in", FrameDump_Seconds());
        else
            Console_Print("framedump: idle");
    }
}
/* autopass <0|1> [cells]: the test pilot takes a car close ahead in its lane on the side the other leaves (RACEMOD.CPP). */
static void cmd_autopass(int argc, const char *argv[]) {
    extern void RaceMod_AutoPass(double cells);
    if (argc < 2) { Console_Print("Usage: autopass <0|1> [cells]"); return; }
    RaceMod_AutoPass(atoi(argv[1]) ? (argc >= 3 ? atof(argv[2]) : 1.2) : 0);
    Console_Print("autopass: %s", atoi(argv[1]) ? "on" : "off");
}
static void cmd_raceitem(int argc, const char *argv[]) {
    extern void RaceMod_TestItem(int pu);
    if (argc < 2) { Console_Print("Usage: raceitem <0..5>"); return; }
    RaceMod_TestItem(atoi(argv[1]));
    Console_Print("raceitem: %d", atoi(argv[1]));
}
static void cmd_raceblast(int argc, const char *argv[]) {
    extern void RaceMod_TestBlast(double cells);
    RaceMod_TestBlast(argc >= 2 ? atof(argv[1]) : 1.5);
    Console_Print("raceblast");
}

/* raceattack <n> [item]: opponent n (1 the first) uses a ball power-up now -- 6 yellow, 7 green, 8 red (the default), 9 the fire ball --
   wherever its car is along its line (RACEMOD.CPP, tests). */
static void cmd_raceattack(int argc, const char *argv[]) {
    extern void RaceMod_TestAttack(int n, int pu);
    if (argc < 2) { Console_Print("Usage: raceattack <n> [item]"); return; }
    RaceMod_TestAttack(atoi(argv[1]) - 1, argc >= 3 ? atoi(argv[2]) : 8);
    Console_Print("raceattack: %d", atoi(argv[1]));
}

/* racebox <n> [won]: power-up n into Twinsen's item box -- as a mushroom's (only into a free box, its roulette turning), or with `won` 1 as
   a prize (a golden Gazogem, 11, waits in a second box while the box is full); raceprize <0|1|2>: the roulette wheel's pocket prize now,
   as the car lands under the wheel (0 black, 1 red: the slot machine, 2 the green: the golden Gazogem) (RACEMOD.CPP, tests). */
static void cmd_racebox(int argc, const char *argv[]) {
    extern void RaceMod_TestBox(int pu, int won);
    if (argc < 2) { Console_Print("Usage: racebox <n> [won]"); return; }
    RaceMod_TestBox(atoi(argv[1]), argc >= 3 ? atoi(argv[2]) : 0);
    Console_Print("racebox: %d", atoi(argv[1]));
}
static void cmd_racepicture(int argc, const char *argv[]) {
    extern void RaceGame_TestPicture(void);
    (void)argc; (void)argv;
    RaceGame_TestPicture();
    Console_Print("racepicture");
}
static void cmd_raceback(int argc, const char *argv[]) {
    extern void RaceMod_TestBack(int k);
    RaceMod_TestBack(argc > 1 ? atoi(argv[1]) : 1);
    Console_Print("raceback");
}

static void cmd_racemiss(int argc, const char *argv[]) {
    extern void RaceMod_TestMiss(void);
    (void)argc; (void)argv;
    RaceMod_TestMiss();
    Console_Print("racemiss");
}
/* racelap [seconds] [last] [lost]: the lap taken as driven, the line crossed where the car is (RACEMOD.CPP RaceMod_TestLap). */
static void cmd_racelap(int argc, const char *argv[]) {
    extern void RaceMod_TestLap(S32 ms, int last, int lost);
    S32 ms = 0;
    int last = 0, lost = 0;
    for (int i = 1; i < argc; i++) {
        if (!strcmp(argv[i], "last")) last = 1;
        else if (!strcmp(argv[i], "lost")) last = lost = 1;
        else ms = (S32)(atof(argv[i]) * 1000);
    }
    RaceMod_TestLap(ms, last, lost);
}
/* darthits <t20|d12|bull|25|19>...: the player's next darts land there, no aim (RACEMOD.CPP RaceMod_TestDarts: the darts achievement's tests). */
static void cmd_darthits(int argc, const char *argv[]) {
    extern void RaceMod_TestDarts(int n, const char *const *spots);
    if (argc < 2) { Console_Print("Usage: darthits <t20|d12|bull|25|19>..."); return; }
    RaceMod_TestDarts(argc - 1, argv + 1);
    Console_Print("darthits: %d darts", argc - 1);
}
static void cmd_raceprize(int argc, const char *argv[]) {
    extern void RaceMod_TestPrize(int prize);
    if (argc < 2) { Console_Print("Usage: raceprize <0|1|2>"); return; }
    RaceMod_TestPrize(atoi(argv[1]));
    Console_Print("raceprize: %d", atoi(argv[1]));
}

/* The Temple of Bu's Halloween (RACEMOD.CPP dive=, scare=, haunt=; tests): racedive [place]: a witch dives at Twinsen's car now (from that
   dive place, 1 the first; none: the nearest ahead); racehaunt [n]: his screen haunted as by another car's ghost -- at once, or (n, 1 the
   first opponent) by opponent n's, flying from its car to his; racescare [n]: a scare jumps up beside the road now (none: the nearest).
   Twinsen's own ghost on the other cars: raceitem 12. */
static void cmd_racedive(int argc, const char *argv[]) {
    extern void RaceMod_TestDive(int place);
    RaceMod_TestDive(argc >= 2 ? atoi(argv[1]) : 0);
    Console_Print("racedive");
}
static void cmd_racehaunt(int argc, const char *argv[]) {
    extern void RaceMod_TestHaunt(int from);
    RaceMod_TestHaunt(argc >= 2 ? atoi(argv[1]) : 0);
    Console_Print("racehaunt");
}
static void cmd_racescare(int argc, const char *argv[]) {
    extern void RaceMod_TestScare(int n);
    RaceMod_TestScare(argc >= 2 ? atoi(argv[1]) : 0);
    Console_Print("racescare");
}
/* raceweb [0|1|2|3]: the giant web nearest Twinsen's car (RACEMOD.CPP web=) -- 1 (none) torn now as by his car, the web over his screen
   too; 0 whole again; 2 its spider off up its web; 3 torn now as by another car. */
static void cmd_raceweb(int argc, const char *argv[]) {
    extern void RaceMod_TestWeb(int what);
    RaceMod_TestWeb(argc >= 2 ? atoi(argv[1]) : 1);
    Console_Print("raceweb");
}

/* p2keys: player 2's keys as if down, for tests: no one's keyboard is touched. -1: the keyboard's (RACEGAME.CPP RaceGame_SharedKeys). */
static void cmd_p2keys(int argc, const char *argv[]) {
    if (argc > 1) RaceGame_TestKeys(atoi(argv[1]));
}

/* netstatus: an online race's session, for tests (NETRACE.CPP). */
static void cmd_netstatus(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern int RaceNet_StatusLine(char *out, int size);
    char line[256];
    RaceNet_StatusLine(line, sizeof(line));
    Console_Print("%s", line);
}

static void cmd_raceengine(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern void RaceMod_TestEngine(void);
    RaceMod_TestEngine();
    Console_Print("raceengine");
}

static void cmd_racerescue(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern void RaceMod_TestRescue(void);
    RaceMod_TestRescue();
    Console_Print("racerescue");
}

/* racecars: where every car of a race-track mod's race is (RACEMOD.CPP RaceMod_Cars) -- the editor's minimap asks while it plays one. */
static void cmd_racecars(int argc, const char *argv[]) {
    (void)argc; (void)argv;
    extern int RaceMod_Cars(char lines[][96], int most);
    static char lines[8][96];
    const int n = RaceMod_Cars(lines, 8);
    Console_Print("racecars %d", n);
    for (int i = 0; i < n; i++) Console_Print("%s", lines[i]);
}

/* cartrace: Twinsen's race car each frame -- its place, pitch, roll, speed, fall and the floor under it (RACEMOD.CPP RaceMod_CarTrace). */
static void cmd_cartrace(int argc, const char *argv[]) {
    extern void RaceMod_CarTrace(int on);
    const int on = argc >= 2 ? atoi(argv[1]) : 1;
    RaceMod_CarTrace(on);
    Console_Print("cartrace: %s", on ? "ON" : "OFF");
}

/* hens [state|hit|all|bare]: the farm's barley field's round for a test (RACEHENS.CPP): its state logged, the nearest hen hit, every hen
   hit, the field eaten bare. */
static void cmd_hens(int argc, const char *argv[]) {
    const char *what = argc >= 2 ? argv[1] : "state";
    const int k = !strcasecmp(what, "hit") ? 1 : !strcasecmp(what, "all") ? 2 : !strcasecmp(what, "bare") ? 3 : 0;
    RaceHens_Test(k);
    Console_Print("hens: %s", k == 1 ? "the nearest hit" : k == 2 ? "all hit" : k == 3 ? "the field bare" : "state logged");
}

/* txwatch <0|1>: every line drawn that has words and no row in the game's table of languages, logged once (RACETX.CPP). */
static void cmd_txwatch(int argc, const char *argv[]) {
    const int on = argc >= 2 ? atoi(argv[1]) : 1;
    RaceTx_Watch(on);
    Console_Print("txwatch: %s", on ? "ON" : "OFF");
}

/* racewatch <0|1>: every car's gap to Twinsen's and what holds it, twice a second of a race (RACEMOD.CPP RaceMod_Watch). */
static void cmd_racewatch(int argc, const char *argv[]) {
    extern void RaceMod_Watch(int on);
    const int on = argc >= 2 ? atoi(argv[1]) : 1;
    RaceMod_Watch(on);
    Console_Print("racewatch: %s", on ? "ON" : "OFF");
}

static void cmd_input(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: input <flags> [ticks] | input seq <t:flags:dur[/...]>");
        Console_Print("       input fseq <f:flags:dur[/...]> | input trace <0|1> | input off");
        Console_Print("Flags: up down left right action search throw esquive inventory holomap (+ , 0xNNN)");
        Console_Print("seq durations are SIM ticks; fseq durations are RENDERED frames (edge-drop repro).");
        return;
    }
    if (!strcasecmp(argv[1], "off") || !strcmp(argv[1], "0")) {
        Control_InputClear();
        Console_Print("input: cleared");
        return;
    }
    if (!strcasecmp(argv[1], "trace")) {
        int on = (argc >= 3) ? atoi(argv[2]) : 1;
        Control_InputTrace(on);
        Console_Print("input trace: %s", on ? "on" : "off");
        return;
    }
    if (!strcasecmp(argv[1], "seq") || !strcasecmp(argv[1], "fseq")) {
        int frameBased = !strcasecmp(argv[1], "fseq");
        if (argc < 3) {
            Console_Print("Usage: input %s <start:flags:dur[/start:flags:dur...]>", argv[1]);
            return;
        }
        int n = parse_and_schedule_seq(argv[2], frameBased);
        if (n >= 0)
            Console_Print("input %s: %d event(s) (%s)", argv[1], n,
                          frameBased ? "rendered frames" : "sim ticks");
        return;
    }
    // input <flags> [ticks]: single hold.
    U32 bits = 0;
    if (!parse_input_flags(argv[1], &bits))
        return;
    if (bits == 0) {
        Control_InputClear();
        Console_Print("input: no bits set (nothing to inject)");
        return;
    }
    long ticks = (argc >= 3) ? atol(argv[2]) : 1;
    if (ticks < 1)
        ticks = 1;
    Control_InputHold(bits, (U32)ticks);
    Console_Print("input: 0x%X for %ld sim tick(s)", (unsigned)bits, ticks);
}

/* key <name|scancode> [polls] [delay] | key off
   Hold a key down at the keyboard layer for `polls` input polls, starting `delay` polls
   from now. Unlike `input`, this reaches modal loops -- menus, dialogue, the choice list --
   because it applies where every MyGetInput reads rather than where MainLoop writes.

   Durations are input polls (one MyGetInput), not sim ticks: a modal advances no ticks, so
   a tick-based delay inside one never elapses. In MainLoop a poll is a rendered frame.

   The delay is what makes a press land INSIDE a modal that has not opened yet, and it is
   usually necessary rather than optional. A menu latches whatever is already held when it
   opens (InitWaitNoInput), so a key held from before the modal starts is deliberately
   masked; arm it to land a few polls after. Examples:
     key menus 60          hold F10 for 60 polls, starting now
     key pad-start 200 4   press pad Start 4 polls from now, hold it for 200
     key esc 30 8          press Esc 8 polls from now (past a menu's entry latch) */
static void cmd_key(int argc, const char *argv[]) {
    if (argc < 2) {
        Console_Print("Usage: key <name|scancode> [polls] [delay] | key off");
        Console_Print("Names: esc menus enter space action up down left right");
        Console_Print("       pad-start pad-a pad-b pad-x pad-y (or a raw scancode)");
        Console_Print("Polls are keyboard samples, not frames, so this reaches modals; `input` does not.");
        return;
    }
    if (!strcasecmp(argv[1], "off")) {
        Control_KeyClear();
        Console_Print("key: cleared");
        return;
    }

    U32 sc = Console_ScancodeFromName(argv[1]);
    if (!sc) {
        Console_Print("key: unknown key '%s' (run `key` for the list)", argv[1]);
        return;
    }

    /* strtol with the end pointer, not atol: `key menus sixty` would otherwise mean
       zero, clamp to one poll, and report success having pressed nothing. */
    long polls = 1, delay = 0;
    if (argc >= 3 && !console_parse_count(argv[2], &polls, 1)) {
        Console_Print("key: bad poll count '%s' (want a positive integer)", argv[2]);
        return;
    }
    if (argc >= 4 && !console_parse_count(argv[3], &delay, 0)) {
        Console_Print("key: bad delay '%s' (want a non-negative integer)", argv[3]);
        return;
    }

    if (!Control_KeyHold(sc, (U32)delay, (U32)polls)) {
        Console_Print("key: could not schedule (scancode %u out of range, or too many holds)",
                      (unsigned)sc);
        return;
    }
    Console_Print("key: scancode %u for %ld poll(s) after %ld (now %u)", (unsigned)sc, polls,
                  delay, (unsigned)Control_KeyPollCount());
}

/*──────────────────────────────────────────────────────────────────────────*/
/* Registration */
/*──────────────────────────────────────────────────────────────────────────*/

void Console_RegisterAll(void) {
    /* The cheat names are game content, so the console core cannot know them.
       It offers each typed verb here first and dispatches its own table only if
       nothing claims it. */
    Console_SetVerbClaim(TryExecuteCheatByName);

    /* `exec <name>` reads from the user folder, where autoexec.cfg lives. */
    {
        char userDir[ADELINE_MAX_PATH];
        GetDefaultUserDir(userDir);
        Console_ScriptSetDirectory(userDir);
    }
    Console_ScriptRegister();
    ConfigFile_InstallScriptOverlay();

    Console_RegisterCommandEx("cube", cmd_cube, "Go to cube N (e.g. cube 5)", "cube <number>",
                              "Any state; closes console. Cube change applies next frame.");
    Console_RegisterCommandEx("load", cmd_load, "Load save by player name or file name", "load <save_name>",
                              "Resolves save in save/; closes console then loads.");
    Console_RegisterCommandEx("loadbug", cmd_loadbug, "Load bug save (see listbugs)", "loadbug [name]",
                              "Loads bugs/<name>.lba (default: bug). Closes console.");
    Console_RegisterCommandEx("give", cmd_give, "Give an inventory item by name (run 'give' to list)",
                              "give <item> [count]",
                              "Grants the item and plays the found-object cinematic. Count applies to "
                              "darts/money/gem/penguin/clover. Requires in-game loaded cube (not during video).");
    Console_RegisterCommandEx("playvideo", cmd_playvideo, "Play ACF video by name", "playvideo <name>",
                              "Closes console; plays video if found.");
    Console_RegisterCommandEx("slide", cmd_slide, "Show a distributor or bumper slide",
                              "slide <activision|ea|virgin|bumper>",
                              "Cosmetic; restores the prior screen + palette on exit. Run with no args to list.");
    Console_RegisterCommandEx("disc", cmd_disc, "Show the mounted disc image, its cue and its music map",
                              "(no args)",
                              "Says nothing is mounted on an install with the files extracted. Use it "
                              "when a disc's music is silent: it shows which CD track each theme wants "
                              "and whether the cue describes it.");
    Console_RegisterCommandEx("distrib", cmd_distrib, "Set distributor (Version) for next launch",
                              "distrib <activision|ea|virgin|... | 0-5> | distrib logo <on|off>",
                              "Persists to lba2.cfg (Version, ShowDistribLogo). Run with no args to show "
                              "current. 'logo' turns the publisher splash on or off without changing which "
                              "release this is.");
    Console_RegisterCommandEx("credits", cmd_credits, "Play credits sequence", "credits [0|1]",
                              "Closes console. Mode: 0=bad end (default), 1=good end. Press any key to skip.");
    Console_RegisterCommandEx("listvideos", cmd_listvideos, "List available ACF video names", "(no args)",
                              "Scans game ACF list.");
    Console_RegisterCommandEx("playjingle", cmd_playjingle, "Play jingle 1-26", "playjingle <1-26>", "Plays jingle by index.");
    Console_RegisterCommandEx("playmusic", cmd_playmusic, "Play music track by number [loop]", "playmusic <num> [loop 0|1]",
                              "Optional loop (default 1).");
    Audio_RegisterCommands();
#ifdef USE_MVIDEO_SMACKER
    Console_RegisterCommandEx("video", cmd_video, "Video commands (log)", "video log <0|1>", "Smacker backend only.");
#endif
    Console_RegisterCommandEx("buildinfo", cmd_buildinfo, "Engine version, build timestamp, and CMake flags", "(no args)",
                              "Same string as logged at startup.");
    Console_RegisterCommandEx("exit", cmd_exit, "Exit the game immediately", "(no args)", "Clean shutdown.");
    Console_RegisterCommandEx("freeze", cmd_freeze, "Stop the game on this frame, still drawing it", "freeze on | off | <seconds>",
                              "on: no simulation, the clock held, the scene drawn whole every frame, the same "
                              "each time, so captures show one moment; off: carries on from it. Not saved. "
                              "<seconds>: the hang watch's test instead, the main thread sleeps without the event "
                              "pump: past 8 s the log gets a CRASH hang block.");
    Console_RegisterCommandEx("hide", cmd_hide, "Leave part of the scene out of the frame",
                              "hide obj|extra|flow <n|all> [0|1] | hide shadow|rain [0|1] | hide none",
                              "With freeze on, compare a frame with and without one part to see the "
                              "pixels it owns. A hidden object or extra loses its shadow too; rain is "
                              "the snow as well. scenelist names the numbers. No argument lists what is "
                              "hidden. Not saved.");
    Console_RegisterCommandEx("scenelist", cmd_scenelist, "What the last frame drew: objects, extras, flows",
                              "(no args)",
                              "Objects, extras and particle flows the last frame put in its sort, "
                              "with body and position, so `hide` can name them.");
    Console_RegisterCommandEx("spawn", cmd_spawn, "Put a particle flow or a sprite next to an object",
                              "spawn flow|extra <n> on <obj> | at <x> <y> <z> [behind <d>] [aside <d>] [up <d>] [age <ms>]",
                              "behind and aside are from the camera, outdoors; a flow starts age ms ago "
                              "(default 500), so a frozen frame shows it in flight; an extra holds "
                              "one sprite.");
    Console_RegisterCommandEx("loglevel", cmd_loglevel,
                              "Show or set the log level", "loglevel [debug|info|warn|error]",
                              "Master level for all sinks (this console, adeline.log, and the "
                              "terminal). 'loglevel debug' reveals debug output everywhere. "
                              "Default info; set at launch with --log-level or LBA2_LOG_LEVEL.");
    Console_RegisterCommandEx("listsaves", cmd_listsaves, "List save games (names)", "(no args)", "Reads save/ directory.");
    Console_RegisterCommandEx("listbugs", cmd_listbugs, "List bug saves in bugs directory", "(no args)", "Reads bugs/ directory.");
    Console_RegisterCommandEx("timer", cmd_timer, "Advance timer by N ms (default 200)", "timer [ms]", "Advances high-res timer.");
    Console_RegisterCommandEx("status", cmd_status, "Print island, cube, chapter, objs, FPS, pos", "(no args)",
                              "Snapshot of current game state.");
    Console_RegisterCommandEx("screenshot", cmd_screenshot, "Save next frame as PNG (no console)", "screenshot [path] [polls]",
                              "PNG to the path given, else under shoot/; console closes first.");
#ifdef ENABLE_POLY_RECORDING
    Console_RegisterCommandEx("polyrec", cmd_polyrec, "Record the next frame's polygon draw calls",
                              "polyrec [path]",
                              "ENABLE_POLY_RECORDING builds only. Without a path, writes "
                              "polyrec_<time>.lba2polyrec under shoot/.");
#endif
    Console_RegisterCommandEx("rec", cmd_rec, "Record a session, or replay one",
                              "rec start [path] [verbose] | rec stop | rec play [path] | rec "
                              "info [path]",
                              "Without a path, `start` names the session after the time of day "
                              "under recordings/ and `play` takes the last one recorded. "
                              "`verbose` records every value the state digest mixes, so a "
                              "divergence names the field and not only the tick.");
    Console_RegisterCommandEx("nextdoor", cmd_nextdoor, "Who stands in the cubes beside this one", "nextdoor [on|off|<scene>|here <path>]",
                              "Alone: the scenes round this one and how many of each are in sight. With a scene and a path: that "
                              "scene's actors as its scripts would leave them now, written there, a line each.");
    Console_RegisterCommandEx("dumpstate", cmd_dumpstate, "Write the engine state as JSON",
                              "dumpstate [path]",
                              "Same snapshot as --dump-state, on demand rather than once at exit. "
                              "Without a path, writes state_<time>.json under shoot/. Diffing two "
                              "dumps from one session says what changed between two moments.");
    Console_RegisterCommandEx("arcade", cmd_arcade, "Play an arcade cabinet's game full screen",
                              "arcade <encounter|maze|shooter|mine|wack> [frames] [shot.png]",
                              "Encounter HD (Mickael \"Dbug\" Pointier's Oric game, ported natively) or one of the arcade's own "
                              "games, as its cabinet opens it; F10 steps away. With frames it leaves by itself after that many of its frames, the last written "
                              "to shot.png.");
    Console_RegisterCommandEx("popcorn", cmd_popcorn, "Play Popcorn on the tower's terminal full screen",
                              "popcorn [ms] [shot.png]",
                              "Popcorn (Lacaze & Raynal, 1988/1997), LBA2's hidden game, natively, as Twinsen's Action at the terminal in "
                              "Otringal's control tower starts it; Esc at its menu leaves. With ms it leaves by itself once that much of its "
                              "time has passed (fixed steps; LBRA_POPCORN_INPUT a script of keys, LBRA_POPCORN_SHOTS times for pictures), "
                              "the last picture written to shot.png.");
    Console_RegisterCommandEx("ui", cmd_ui, "Open a UI modal and capture a screenshot",
                              "ui {inventory|holomap|menu-options|menu-advanced|menu-camera|menu-main|config|slideshow} <path> | ui holoplan <island> <path> | ui video <name> <path> | ui {dialog|found-object} <id> <path> | ui pcx-message <pcx-idx> <text-id> [<path>] [big|full|normal] | ui askchoice [--press <key>] <question-id> <choice-id>...",
                              "Composite verb for UI regression fixtures: opens a UI modal "
                              "with a deterministic auto-exit, writes the settled frame to <path> "
                              "via Control_ScreenshotTo (Log; under a GPU backend, Log composed "
                              "over the offscreen target), then closes.  Compose with --load / "
                              "--exec to drive headless captures of UI state.");
    Console_RegisterCommandEx("savebug", cmd_savebug, "Save current game to bugs dir (optional name)", "savebug [name]",
                              "Requires in-game loaded cube (not during video); writes bugs/<name>.lba.");
    Console_RegisterCommandEx("resolution", cmd_resolution,
                              "Switch render resolution at runtime (no args = list)",
                              "resolution [<n> | WxH [keep] | native | --all]",
                              "No args lists recommended modes; <n> picks by index; WxH is arbitrary "
                              "(W%8==0, range 320x200..1920x1024); native snaps to the current display; "
                              "--all expands the list with advanced modes. The switch applies to this "
                              "run only; lba2.cfg keeps the resolution the game boots at.");

    Console_RegisterCommandEx("vsync", cmd_vsync,
                              "Toggle vertical sync (no args = show state)",
                              "vsync [on|off|toggle]",
                              "Caps the frame rate to the display refresh. Persists to lba2.cfg (VSync key).");

    Console_RegisterCommandEx("fixedtimestep", cmd_fixedtimestep,
                              "Throttle the sim to ~60 Hz so movement is frame-rate independent",
                              "fixedtimestep [on|off|toggle|MS]",
                              "Runs the simulation at most once per MS ms of game-time (on = 16). Fixes "
                              "movement speeding up or freezing above 60 fps (vsync off, high-refresh). "
                              "Default on; persists to lba2.cfg (FixedTimestep key).");

    Console_RegisterCommandEx("talktest", cmd_talktest, "Test: does every character of these scenes answer Action?",
                              "talktest <scene>[:<actor>,...] ...",
                              "Twinsen put beside each in turn, Action pressed, the lines that come logged ([talk] ...), then the game ends: TALKTEST.CPP.");
    Console_RegisterCommandEx("teleport", cmd_teleport, "Reposition the hero in the current cube",
                              "teleport <x> <y> <z> [beta [alpha [gamma]]] | teleport actor <n>",
                              "Sets the hero's coords directly; next frame re-runs zones/collision. "
                              "'actor <n>' jumps onto actor n. Within-cube only.");
    Console_RegisterCommandEx("actorpos", cmd_actorpos, "Put an actor at a place in the scene", "actorpos <n> <x> <y> <z> [beta]",
                              "Sets actor n's coords (and beta) directly; its scripts go on.");
    Console_RegisterCommandEx("sortlog", cmd_sortlog, "Log the draw order", "sortlog [frames]", "SORT.CPP: each thing drawn, its box, and each loop the sort breaks, for the next frames.");
    Console_RegisterCommandEx("colat", cmd_colat, "The collision at a place", "colat <x> <y> <z>", "WorldColBrick, WorldColBrickFull and the grid buffer's bytes there.");
    Console_RegisterCommandEx("herobody", cmd_herobody, "Read/set the hero's body", "herobody [generic]",
                              "InitBody(generic, NUM_PERSO), as body_obj(0, n): 1 is his tunic's once he has item 4.");
    Console_RegisterCommandEx("newgame", cmd_newgame, "Start a new game, as the main menu's New Game", "newgame", "InitGame(1).");
    Console_RegisterCommandEx("behaviour", cmd_behaviour, "Read/set hero behaviour (comportement)",
                              "behaviour [0..13]", "0=Normal 1=Sportif 2=Aggressive 3=Discreet 4=Protopack. Routes through SetComportement.");
    Console_RegisterCommandEx("magiclevel", cmd_magic, "Read/set the hero's magic level and points", "magiclevel [level 0-4] [points]",
                              "MagicLevel, and MagicPoint (default level * 20).");
    Console_RegisterCommandEx("weapon", cmd_weapon, "Read/set hero active weapon",
                              "weapon [n] [state]", "Sets the Weapon global (1=magic ball), and its item's state (9 2=the laser pistol, firing). Ammo/inventory may need vargame.");
    Console_RegisterCommandEx("varcube", cmd_varcube, "Read/set a scene (cube) Life variable",
                              "varcube <n> [value]",
                              "Reads the cube var, or sets it with a value. Drives quest state.");
    Console_RegisterCommandEx("vargame", cmd_vargame, "Read/set a game Life variable",
                              "vargame <n> [value]",
                              "Reads the game var, or sets it with a value. Drives quest/inventory state. "
                              "Names the index when the game names it.");
    Console_RegisterCommandEx("flags", cmd_flags, "Dump the named game flags with their values",
                              "flags [all]",
                              "The quest state a save carries: chapter, plus every ListVarGame index "
                              "that has a name (diploma, the four dark-monk keys, inventory). Nonzero "
                              "only; 'all' includes the zeros.");
    Console_RegisterCommandEx("lifetrace", cmd_lifetrace, "Trace an object's Life script",
                              "lifetrace <objN> | lifetrace off",
                              "Logs the object's comportement/track/zone each frame and every LF_ "
                              "condition it evaluates.");
    Console_RegisterCommandEx("framedump", cmd_framedump, "Record a video of the game from inside it (ffmpeg)",
                              "framedump start <video.mp4> [seconds] [fps] [wall] | framedump at <seconds> <command> | framedump stop | framedump",
                              "Every frame piped to ffmpeg (LBA2_FFMPEG) and the effects' mix to <video.mp4>.wav, placed by the "
                              "engine's clock (run with --fixed-dt for the game's own time); LBA2_AUDIO_CAPTURE=1 silences the device.");
    Console_RegisterCommandEx("raceitem", cmd_raceitem, "Race-track test: Twinsen uses a power-up now", "raceitem <0..5>",
                              "0 fuel, 1 protection, 2 lightning, 3 penguin, 4 super jet-pack, 5 oil (RACEMOD.CPP).");
    Console_RegisterCommandEx("raceblast", cmd_raceblast, "Race-track test: a nitro penguin goes off ahead of the car", "raceblast [cells]",
                              "As if another car dropped it; the blast's own rules decide what it does to Twinsen (RACEMOD.CPP).");
    Console_RegisterCommandEx("raceattack", cmd_raceattack, "Race-track test: an opponent throws a magic ball now", "raceattack <n> [item]",
                              "Opponent n (1 the first) uses a ball power-up wherever its car is: 6 yellow, 7 green, 8 red (the default), "
                              "9 the fire ball (RACEMOD.CPP).");
    Console_RegisterCommandEx("racebox", cmd_racebox, "Race-track test: a power-up into Twinsen's item box", "racebox <n> [won]",
                              "As a mushroom's (only into a free box, its roulette turning), or won 1 as a prize: a golden Gazogem (11) "
                              "waits in a second box while the box is full (RACEMOD.CPP).");
    Console_RegisterCommandEx("isoview", cmd_isoview, "Test: the camera held on a place, at an angle (a port beside the game it came from)", "isoview <x> <y> <z> <alpha> <beta> <distance> [lens] | isoview off",
                              "Far clip opened up; the lens, if given, set once (console: test only).");
    Console_RegisterCommandEx("racepicture", cmd_racepicture, "Race game test: Best laps' picture now", "racepicture",
                              "Saves Best laps.png and puts it on the clipboard, unless LBA2_NO_CLIPBOARD is set (RACEGAME.CPP).");
    Console_RegisterCommandEx("raceback", cmd_raceback, "Race-track test: the car sent back for checkpoint k, as a sprint's finish does with it missed", "raceback <k>",
                              "Sets the next checkpoint to k and puts the car before it (RACEMOD.CPP).");
    Console_RegisterCommandEx("racelap", cmd_racelap, "Race-track test: the lap taken as driven", "racelap [seconds] [last] [lost]",
                              "In his car: every checkpoint passed and the line crossed where he is, in that lap time. The first begins the "
                              "lap; `last` ends the race in the place he has, `lost` with everyone home before him (RACEMOD.CPP).");
    Console_RegisterCommandEx("racemiss", cmd_racemiss, "Race-track test: the checkpoint just passed forgotten, as if missed", "racemiss",
                              "The next checkpoint goes back one (RACEMOD.CPP).");
    Console_RegisterCommandEx("darthits", cmd_darthits, "Darts test: where the player's next darts land", "darthits <t20|d12|bull|25|19>...",
                              "Each dart the player throws next lands on the one named, no aim (RACEMOD.CPP).");
    Console_RegisterCommandEx("raceprize", cmd_raceprize, "Race-track test: the roulette wheel's prize now", "raceprize <0|1|2>",
                              "As the car lands under the wheel: 0 black, 1 red (the slot machine), 2 the green (the golden Gazogem) "
                              "(RACEMOD.CPP).");
    Console_RegisterCommandEx("racedive", cmd_racedive, "Race-track test: a witch dives at the car now", "racedive [place]",
                              "From that dive place (1 the first; none: the nearest ahead), as the Temple of Bu's witches do (RACEMOD.CPP dive=).");
    Console_RegisterCommandEx("racehaunt", cmd_racehaunt, "Race-track test: a ghost over Twinsen's screen", "racehaunt [n]",
                              "As another car's ghost power-up haunts it (RACEMOD.CPP haunt=): at once, or flying from opponent n's car "
                              "(1 the first); raceitem 12 is Twinsen's on the others.");
    Console_RegisterCommandEx("racescare", cmd_racescare, "Race-track test: a scare jumps up beside the road now", "racescare [n]",
                              "Scare n (1 the first; none: the nearest), as the Temple of Bu's do (RACEMOD.CPP scare=).");
    Console_RegisterCommandEx("p2keys", cmd_p2keys, "Two players: player 2's keys as if down", "p2keys <mask>", "RACEGAME.CPP.");
    Console_RegisterCommandEx("netstatus", cmd_netstatus, "Online race: who is here, the router's answer", "netstatus", "NETRACE.CPP.");
    Console_RegisterCommandEx("raceengine", cmd_raceengine, "Race-track test: is the car's engine loop playing", "raceengine",
                              "In the log, with the camera view (RACEMOD.CPP).");
    Console_RegisterCommandEx("racerescue", cmd_racerescue, "Race-track test: the car put back on the road now", "racerescue",
                              "As from the sea (RACEMOD.CPP Rescue), the car's place on the lap and the safe place's in the log.");
    Console_RegisterCommandEx("raceweb", cmd_raceweb, "Race-track test: the giant web torn now", "raceweb [0|1|2|3]",
                              "The nearest giant web: 1 (none) torn as by Twinsen's car, the web over his screen too; 0 whole again; "
                              "2 its spider off up its web; 3 torn as by another car (RACEMOD.CPP web=).");
    Console_RegisterCommandEx("racecars", cmd_racecars, "Race-track: where every car is", "racecars",
                              "Twinsen's car and each opponent's, a line each: car <n> <x> <z> <beta> <name> (island units; n -1 "
                              "Twinsen). The editor's minimap asks for it while it plays a race (RACEMOD.CPP).");
    Console_RegisterCommandEx("racewatch", cmd_racewatch, "Race-track test: log every car's gap to Twinsen's twice a second", "racewatch <0|1>",
                              "[racemod] watch lines: the race's time, Twinsen's speed, item and state, then each opponent's gap to him in "
                              "seconds (+ ahead), its speed and state (tools/RaceTrackStress/fun.py).");
    Console_RegisterCommandEx("hens", cmd_hens, "Barley field test: the clockwork hens' round", "hens [state|hit|all|bare]",
                              "[hens] lines: state logs the round; hit bursts the hen nearest Twinsen as his ball would; all bursts "
                              "every hen; bare has the field eaten bare (the gardener then sows it again).");
    Console_RegisterCommandEx("txwatch", cmd_txwatch, "Languages test: log every drawn line with no translation", "txwatch <0|1>",
                              "[tx] drawn lines: a line LBRA's screens draw that has words and no row in RACETX.TXT, once each. Names and "
                              "lines built from parts are listed too: read the list for English left on a screen.");
    Console_RegisterCommandEx("cartrace", cmd_cartrace, "Race-track test: log Twinsen's car each frame", "cartrace <0|1>",
                              "[cartrace] lines: tick, island x y z, pitch and roll (BUGGY.CPP's), speed, falling, the raised road's floor "
                              "under the car and the ground's (RACEMOD.CPP).");
    Console_RegisterCommandEx("raceplan", cmd_raceplan, "Race-track test: the racing line planned for a car setup, its perfect lap",
                              "raceplan <top%> <accel%> <brake%> <steer%> | raceplan file <setups> <out>",
                              "Each percentage scales the race file's car (its gears' top speeds, pull, brakes, steering); the lap at a "
                              "neutral character, and its time flat out, round the bends and between (RACEMOD.CPP RaceMod_PlanLap).");
    Console_RegisterCommandEx("intocar", cmd_intocar, "Test: Twinsen into his car where he stands", "intocar",
                              "The scene's car actor brought to him and taken, as its script does. For headless tests.");
    Console_RegisterCommandEx("racestop", cmd_racestop, "Race-track test: stop the pilot's car near a place and get out",
                              "racestop <x> <z> <reach>",
                              "With a race file's on_foot=1, the test pilot stops the car once it comes within <reach> of the "
                              "place (island units) and gets Twinsen out of it. For headless tests.");
    Console_RegisterCommandEx("goto", cmd_goto, "Test: walk Twinsen to places by a planned way, by the keys a player would press",
                              "goto <x z>... [actor <n> [reach]] [action] (island units outside, the scene's inside) | goto off",
                              "Each place in turn: outside by a way planned round decors, water and steps over the cube's ground, "
                              "through scene edges and doors. For headless tests that go by inputs alone.");
    Console_RegisterCommandEx("stepend", cmd_stepend, "Test: a scripted run on to its next scheduled --exec-at at once",
                              "stepend", "For a playthrough step that is done: its end's dump and save run on the next tick.");
    Console_RegisterCommandEx("gotomap", cmd_gotomap,"Test: the goto planner's map of the cube Twinsen is in, as a PPM picture",
                              "gotomap <file.ppm>", "A pixel a cell of 256: grey ground by height, blue a decor's top, red nowhere to stand.");
    Console_RegisterCommandEx("walkto", cmd_walkto, "Test: walk Twinsen on foot through points by the keys a player would press",
                              "walkto <x z>... [actor <n> [reach]] [action] (island units outside, the scene's inside) | walkto off",
                              "Twinsen on foot, in any game, walked through the points (island units) by the keys a player would "
                              "press: turned towards each, walking once it is about ahead. For headless tests that go by inputs alone.");
    Console_RegisterCommandEx("drivecap", cmd_drivecap, "Hold the console's drive in the car under a speed",
                              "drivecap <km/h> | drivecap 0", "racewalk ... car brakes instead of accelerating while the car is over it.");
    Console_RegisterCommandEx("turnto", cmd_turnto, "Turn Twinsen on the spot by the keys till he faces a heading",
                              "turnto <beta> | turnto off", "Holds left or right, the shorter way, till he faces within 30 of beta (0 = +z, 1024 = +x, 2048 = -z, 3072 = -x). walkdone waits for it.");
    Console_RegisterCommandEx("extralist", cmd_extralist, "List the extras in use (bonuses, projectiles lying about)", "extralist", "Logs each extra with a sprite or body: place, sprite, body, flags, owner.");
    Console_RegisterCommandEx("racewalk", cmd_racewalk, "Race-track test: walk Twinsen on foot through points, then to his car",
                              "racewalk [+] <x z>... [car] [actor <n> [reach]] [action] | racewalk off",
                              "With a race file's on_foot=1 and Twinsen out of his car, walks him through the points (island "
                              "units) and, with car, back to his car and into it. For headless tests.");
    Console_RegisterCommandEx("raceview", cmd_raceview, "Race-track camera view: inside the car, just behind, further back",
                              "raceview <0|1|2>",
                              "With a race-track mod running, changes the race camera's view as the V key does: 0 inside the "
                              "car, 1 just behind it, 2 further back. For headless tests.");
    Console_RegisterCommandEx("autoshort", cmd_autoshort, "Race-track test pilot: drive a line with the track's shortcuts taken",
                              "autoshort <0|1> [branches]",
                              "The autodrive's line with the raised road's branches that are shorter than the way round, and the "
                              "teleporters that come out further round the lap, spliced in (RACEMOD.CPP BuildShortLine).");
    Console_RegisterCommandEx("autopass", cmd_autopass, "Race-track test pilot: overtake a car close ahead instead of following it",
                              "autopass <0|1> [cells]",
                              "A car within six cells ahead in the pilot's lane takes it out to the side the other leaves, up to "
                              "`cells` (1.2) from its line, and back once it is by (RACEMOD.CPP PassOffset).");
    Console_RegisterCommandEx("autoline", cmd_autoline, "Race-track test pilot: drive a line pulled tight across the raised road",
                              "autoline <0|1> [margin cells]",
                              "The autodrive's line smoothed within the raised road's width, the bends cut as wide as the road "
                              "gives, `margin` cells inside its edges (RACEMOD.CPP SmoothAutoLine).");
    Console_RegisterCommandEx("autoslide", cmd_autoslide, "Race-track test pilot: slide round the bends on the handbrake",
                              "autoslide <0|1|2> [on degrees] [plan] [most degrees]",
                              "The handbrake held while the way the car goes is more than `on` degrees off the line's bearing; "
                              "the bends planned at `plan` times the steering's speed (RACEMOD.CPP RaceMod_AutoInput).");
    Console_RegisterCommandEx("autodrive", cmd_autodrive, "Race-track test pilot: drive the player's car along the racing line",
                              "autodrive <0|1> [look cells] [side cells] [pace %]",
                              "With a race-track mod running (LBA2_RACETRACK_FILE), steers and pedals the player's "
                              "car along the first opponent's line while he drives. For headless lap tests.");
    Console_RegisterCommandEx("pokersim", cmd_pokersim, "Play heads-up poker matches against the grid's fixer at once, no screen",
                              "pokersim <matches> [plain|fold|call|timid] [rig %] [bet size shove commit] [seed]",
                              "Twinsen following the hints (plain), folding everything, calling everything or folding to big bets (timid), against the rigged "
                              "table (RACEMOD.CPP RaceMod_PokerSim): the matches won and the hands each took.");
    Console_RegisterCommandEx("objtrace", cmd_objtrace, "Trace an object's position each frame",
                              "objtrace <objN> | objtrace off",
                              "Logs the object's X/Y/Z, animation and track offset every simulated "
                              "frame. Pairs with lifetrace: that says what the script chose, this "
                              "says where the object ended up.");
    Console_RegisterCommandEx("breakpoint", cmd_breakpoint, "Set/clear a script breakpoint",
                              "breakpoint add|remove <objN> <life|track> <offset> | breakpoint clear",
                              "A hit pauses the whole simulation and logs \"[breakpoint] paused "
                              "actor=.. kind=.. offset=..\" (pushed live to a `stream on` client). "
                              "See `continue` and `step`.");
    Console_RegisterCommandEx("continue", cmd_continue, "Resume a script paused at a breakpoint",
                              "continue", "Runs freely until the next breakpoint or the script's own next yield.");
    Console_RegisterCommandEx("step", cmd_step, "Advance a paused script by one instruction",
                              "step", "Executes exactly the next instruction, then re-pauses.");
    Console_RegisterCommandEx("useitem", cmd_useitem, "Inject an inventory item-use (headless)",
                              "useitem <n> [frames] [delay] | useitem trace <0|1>",
                              "Injects InventoryAction=n (drives LF_USE_INVENTORY without menu input); "
                              "'trace 1' logs each result.");
    Console_RegisterCommandEx("mouse_capture", cmd_mouse_capture, "Show what the window does with the mouse",
                              "mouse_capture",
                              "Prints free, confined (cursor kept in the window, see mouse_confine) or "
                              "relative (the mouse camera is orbiting).");
    Console_RegisterCommandEx("storylog", cmd_storylog, "Log every script's lines, choices, items, cube and var changes",
                              "storylog <0|1>",
                              "For a scripted playthrough: \"[story] obj=N ...\" lines for MESSAGE, MESSAGE_OBJ, MESSAGE_ZOE, "
                              "ASK_CHOICE (the choices and the one taken), FOUND_OBJECT, CHANGE_CUBE, and each game or scene "
                              "variable an object's Life changed (obj -1: changed outside a Life).");
    Console_RegisterCommandEx("when", cmd_when, "Run commands once a condition holds",
                              "when <cube N | notcube N | var N op V | varcube N op V | free> | cmd | cmd ...",
                              "For scripted runs: the commands after the bars run once, the first tick the condition holds.");
    Console_RegisterCommandEx("until", cmd_until, "Run commands again and again until a condition holds",
                              "until <cube N | notcube N | var N op V | varcube N op V> [every T] [max M] | cmd | cmd ...",
                              "For scripted runs: the commands run now and every T ticks (30) until the condition holds, or M tries.");
    Console_RegisterCommandEx("choose", cmd_choose, "Queue the answers the next questions take",
                              "choose <i> [j ...] | choose clear",
                              "The next questions (ask_choice) take answer i (0 the first), then j, ... without opening "
                              "their menu; a question with nothing queued opens it as ever.");
    Console_RegisterCommandEx("cubetrace", cmd_cubetrace, "Log every cube transition",
                              "cubetrace <0|1>",
                              "Logs island + from -> to cube on each ChangeCube, tracing the game's "
                              "cube-to-cube flow across a playthrough or the demo reel.");
    FollowCam_RegisterCommands();
    FocusPause_RegisterCommands();
    Console_RegisterCommandEx("inputflow", cmd_inputflow, "Per-boundary input flow counters",
                              "inputflow | inputflow reset",
                              "Counts the input signal on both sides of each layer it crosses and "
                              "reports the gap: events against polled state, polled state against "
                              "action bits, action edges against frames the simulation stepped.");

    Console_RegisterCommandEx("stick", cmd_stick, "Hold the gamepad right stick",
                              "stick <x> <y> [polls] | stick off",
                              "SDL axis units (-32767..32767) held for N input polls, with a "
                              "pad reported present for as long as it runs, which is what the "
                              "analog camera checks before it reads the axes. Right stick only: "
                              "the left one reaches the game as scancodes, so `key` covers it.");
    Console_RegisterCommandEx("mouse", cmd_mouse, "Move the mouse, as a device does",
                              "mouse <dx> <dy> [polls] [buttons] | mouse off",
                              "Pixels per poll into the accumulator ManageMouse drains, with "
                              "the Click mask held over the same span (1 left, 2 right, 4 "
                              "middle; default 2, which is what the drag orbit wants). Drives "
                              "the analog camera through the mouse rather than past it, so a "
                              "session recording carries the motion. `camnudge` is the shortcut "
                              "straight to the nudge.");
    Console_RegisterCommandEx("wheel", cmd_wheel, "Turn the mouse wheel, as a device does",
                              "wheel <notches> [delay] | wheel off",
                              "Notches into the accumulator a wheel event feeds (up is positive), "
                              "on one input poll `delay` polls from now. Several turns may wait at "
                              "once, so a menu walk arms them with its keys.");
    Console_RegisterCommandEx("camnudge", cmd_camnudge, "Inject a manual camera nudge (stick/mouse stand-in)",
                              "camnudge <dBeta> [dAlpha] [frames]",
                              "Feeds the same per-frame nudge the gamepad right stick and the mouse "
                              "drag feed, so the analog camera can be driven headlessly.");
    Console_RegisterCommandEx("lightning", cmd_lightning, "Flash the screen as a storm does",
                              "lightning [tenths]",
                              "Starts the lightning flash a scene script starts, for the given "
                              "tenths of a second (default 10). The flash only, no sound.");
    Console_RegisterCommandEx("skipmodals", cmd_skipmodals, "Auto-advance dialogue modals (headless)",
                              "skipmodals <0|1|2>",
                              "Aborts dialogue modals immediately so a headless run does not hang on a "
                              "give/talk dialog; the script continues past it. 2: a video's pace -- every "
                              "page shown and held to be read, then turned without a key.");
    Console_RegisterCommandEx("dialshot", cmd_dialshot, "Picture of the next dialogue a script opens",
                              "dialshot <path.png> [steps]",
                              "Saves the screen a few steps into the next dialogue (8, or its page's end), its "
                              "speaker the script's own (who is on screen while someone speaks); with skipmodals "
                              "on the dialogue runs on to the picture and ends there.");
    Console_RegisterCommandEx("storytwo", cmd_storytwo, "Race game test: Story Mode with two players, player 2 as Zoe",
                              "storytwo [x y w h]", "Hosts at this PC and starts player 2's game as Zoe (LBA2_P2_HEADLESS, LBA2_P2_LISTEN).");
    Console_RegisterCommandEx("storymode", cmd_storymode, "Race game test: play the run as Story Mode's story",
                              "storymode <0|1>",
                              "As if the race game's Story Mode had started the game: each scene entered keeps "
                              "story.lba, the save its Continue resumes (RACEGAME.CPP). For headless tests.");
    Console_RegisterCommandEx("input", cmd_input, "Inject hero input (drive movement/actions)",
                              "input <flags> [ticks] | input seq <t:flags:dur/...> | input fseq <f:flags:dur/...> | input trace <0|1> | input off",
                              "Holds input bits (up/down/left/right/action/search/throw/esquive/inventory/"
                              "holomap, combine with +) for N SIM ticks, so the harness can walk/turn/act "
                              "the hero the same way at any --fixed-timestep. seq schedules a sim-tick "
                              "timeline; fseq schedules it in rendered frames (to land an edge on a skip frame).");
    Console_RegisterCommandEx("key", cmd_key, "Hold a key down, including inside a modal",
                              "key <name|scancode> [polls] [delay] | key off",
                              "Holds a raw scancode in TabKeys for N input polls, so unlike "
                              "`input` it reaches menus, dialogue and the "
                              "choice list. Names: esc menus enter space action up down left right "
                              "pad-start pad-a pad-b pad-x pad-y. Use [delay] to land a press "
                              "inside a modal that has not opened yet: a menu masks whatever was "
                              "already held when it opened.");
    Console_RegisterCommandEx("zonelist", cmd_zonelist, "List the cube's scene zones (boxes+type)",
                              "zonelist [type]",
                              "Prints each ListZone box, Type (cube/camera/scenaric/giver/message/...), "
                              "Num and Info fields, marking the one the hero is in. The pickup/trigger "
                              "boxes a walkthrough needs; invisible to --dump-state. Optional type filter.");

    Console_RegisterCommandEx("renderer", cmd_renderer, "The renderer: software, OpenGL or SDL3 GPU", "renderer [software|opengl|sdl3gpu]",
                              "RENDER_SWITCH.CPP.");
    Console_RegisterCommandEx("perftrace", cmd_perftrace,
                              "Per-frame timing capture (ring buffer, no log spam)",
                              "perftrace [start | stop | reset | status | dump [path] | autodump [path]]",
                              "Ring buffer of the last 256 frames of (frame, scene, present) timing. "
                              "`start` enables capture, `stop` halts it, `dump` writes a summary file "
                              "(default /tmp/perftrace.txt) with iso vs exterior breakdown. "
                              "`autodump` arms a dump on process exit (useful for headless --exec runs). "
                              "Cost when active is ~1 us/frame; zero when inactive.");

    Console_RegisterCvar("fps", &DebugFps, CONSOLE_CVAR_BOOL, "Frame rate display");
    Console_RegisterCvar("horizon", (void *)&FlagDrawHorizon, CONSOLE_CVAR_BOOL_U8, "Draw horizon/cubes around");
    {
        extern S32 TerrainLodPixels; // 3DEXT/TERRAIN.CPP
        Console_RegisterCvar("terrain_lod", &TerrainLodPixels, CONSOLE_CVAR_INT,
                             "Far ground in blocks no wider than this many pixels (0: every cell, as the game was)");
    }
    {
        extern S32 CutawaySize; // CUTAWAY.CPP
        Console_RegisterCvar("cutaway_size", &CutawaySize, CONSOLE_CVAR_INT,
                             "The circle round Twinsen when the scenery hides him: its size, percent (cutaway: on or off)");
        extern S32 CutawayTest; // CUTAWAY.CPP
        Console_RegisterCvar("cutaway_test", &CutawayTest, CONSOLE_CVAR_BOOL,
                             "Test: the circle round Twinsen open whether the scenery hides him or not (with cutaway on)");
    }
    Console_RegisterCvar("zv", &DrawZVObjets, CONSOLE_CVAR_BOOL, "Draw ZV boxes");

    /* The cheat code's toggle, reachable without typing the cheat. A fixture that
       stands next to something hostile is otherwise racing the hero's health, and
       a hero taking damage plays the hit animation over whatever the fixture came
       to watch. */
    Console_RegisterCvar("godmode", &GodMode, CONSOLE_CVAR_BOOL, "Hero takes no damage");

    /* Which device the last input came from, which the save menu reads to decide
       between typing a name and synthesising one (ChoosePlayerName, GAMEMENU.CPP).
       Only a real key event sets it, so neither branch is reachable from a driven
       run without saying which one is under test. */
    Console_RegisterCvar("input_keyboard", &LastInputWasKeyboard, CONSOLE_CVAR_BOOL,
                         "Last input came from a physical keyboard");

    /* Camera tuning (see docs/CONTROLLER.md). The mouse and stick cvars are
     * registered from their settings tables, with ConfigFile_RegisterCvars. */
    FollowCam_RegisterCvars();
    ConfigFile_RegisterCvars();
    Audio_RegisterCvars();
}

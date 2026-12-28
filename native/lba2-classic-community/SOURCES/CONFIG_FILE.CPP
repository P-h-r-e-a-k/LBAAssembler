#include "C_EXTERN.H"

#include "CONFIG_FILE.H"
#include "CONFIG_OVERLAY.H" /* autoexec.cfg's settings stay out of lba2.cfg */
#include "SETTINGS.H"
#include "CONSOLE/CONSOLE.H" /* Console_SetToggleScancode */
#include "CONSOLE/CONSOLE_SCRIPT.H" /* the hook around a run-only script's commands */
#include "CONTROL.H"         /* Control_Has* / Control_Get*: the per-run overrides */
#include "DIRECTORIES.H"     /* the cfg's path */
#include "DISTRIB.H"         /* Distrib_* : the release the data says it is */
#include "EXTFOV.H"          /* ExteriorFov, the exterior view's row */
#include "FOLLOWCAM.H"       /* the Auto camera's settings */
#include "FOLLOWCAM_CFG.H"   /* and their defaults */
#include "FOCUS_PAUSE.H"      /* PauseOnFocusLoss: the game in the background */
#include "CUTAWAY.H"          /* CutawayOn: the circle round Twinsen */
#include "SCENEKEEP.H"        /* SceneKeep: scenes kept as they were left */
#include "IMAGE_LOAD.H"      /* PictureSize, the dialogue pictures' row */
#include "ISOVIEW.H"         /* InteriorView, the interior view's row */
#include "INPUT.H"           /* Read/WriteInputConfig, Read/WriteGamepadConfig */
#include "RACEGAME.H"        /* RaceGame_On: F11 / Alt+Enter in the race game only */
#include "JOYSTICK.H"        /* JoystickDeadzone */
#include "MOUSE_CAPTURE.H"   /* MouseConfine */
#include "RES_SWITCH.H"
#include "RENDER_SWITCH.H"
#include <PLATFORM/PLATFORM.H> /* PLATFORM_FILTER_*, and why a mode was refused */
#include <POLYGON/POLYFILT.H>  /* PolyTexFilter / EnvTexFilter */
#include <GL/RENDER_GL.H>     /* DisplayTexFilter / RenderQuality (GPU renderer flags) */
extern S32 TerrainLodFar;         /* 3DEXT/TERRAIN.CPP: OpenGL's distant ground (GpuFarDetail) */
#include <SVGA/SCREEN.H>
#include <SYSTEM/KEYBOARD.H>      /* Keyboard_ToggleFullscreen: F11 / Alt+Enter */
#include <SYSTEM/KEYBOARD_KEYS.H> /* K_F12, the console toggle default */
#include <SYSTEM/LOG.H>
#include <SYSTEM/STRING.H>
#include <SYSTEM/WINDOW.H>

extern S32 GfxDitherShading; /* defined in POLYFILT's caller; no header declares it */

#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "AMBIANCE.H"

/*══════════════════════════════════════════════════════════════════════════*
                      █▀▀▀▀ █▀▀▀█ ██▄ █ █▀▀▀▀  █    █▀▀▀▀
                      ██    ██  █ ██▀██ ██▀▀   ██   ██ ▀█
                      ▀▀▀▀▀ ▀▀▀▀▀ ▀▀  ▀ ▀▀     ▀▀   ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

/* What lba2.cfg held for a setting some override may be forcing for this run,
   and what the override forced (-1 when none). WriteConfigFile needs both to
   tell a per-run override apart from a genuine change.

   Every flag here says "this run only" in its own help text, and a run that
   said so must not leave the value behind for the next one: `--fixed-timestep 100`
   once would otherwise throttle every later launch, and `--language Deutsch` for
   one look at the German text would make German the setting. --resolution is
   deliberately not in this list; it is a player-facing preference that persists
   on purpose (see WriteConfigFile). */
static S32 StoredTexFilter = 0;
static S32 EnvTexFilter = -1;
/* How the frame is filtered when stretched to the window: one of
   PLATFORM_FILTER_*. Only this file reads it; the backend holds the mode in use. */
static S32 DisplayPresentFilter = PLATFORM_FILTER_NEAREST;
static S32 StoredPresentFilter = PLATFORM_FILTER_NEAREST;
static S32 EnvPresentFilter = -1;
static S32 StoredFixedTimestep = 16;
static S32 StoredLanguage = 0;
static S32 StoredVSync = TRUE;
/* FlagDisplayText as the player set it. Without speech the text is shown
   whatever the setting says (InitLanguage) and the menu cannot turn it off, so
   the live flag is then no choice of theirs; the Voices row puts this one back
   when it leaves None (StepVoiceLanguage). */
S32 StoredDisplayText = TRUE;
static S32 StoredRenderer = GPU_RENDERER_BACKEND_NONE;
/* The renderer the boot settled on, which is not always the one lba2.cfg names. */
static S32 BootRenderer = GPU_RENDERER_BACKEND_NONE;

/* Where the live value came from, for the five rows a per-run override can force.
   Only those need it: the rule a source decides is what a forced run leaves
   behind, and a row no flag touches keeps its value either way. */
static T_SETTING_SOURCE SourceTexFilter = SETTING_FROM_DEFAULT;
static T_SETTING_SOURCE SourcePresentFilter = SETTING_FROM_DEFAULT;
static T_SETTING_SOURCE SourceFixedTimestep = SETTING_FROM_DEFAULT;
static T_SETTING_SOURCE SourceVSync = SETTING_FROM_DEFAULT;
static T_SETTING_SOURCE SourceRenderer = SETTING_FROM_DEFAULT;

/* The value to write for such a setting: the stored preference while the live
   value is still the one the override forced, otherwise the live value, because
   then something during the run changed it on purpose.

   The comparison is on the value, not on who last wrote it. Settings reached
   through cvars are registered as bare pointers with no on-change hook, so
   setting the same value from the console during an overridden run cannot be
   told from not touching it: that does not persist, while setting a different
   one does. Accepted trade for not growing the cvar API. */
void ConfigFile_NoteBootLanguage(S32 language) {
    StoredLanguage = language;
}

/* -1 when the run was not given the flag, which is what Settings_ValueToPersist wants. */
static S32 ForcedFixedTimestep(void) {
    return Control_HasFixedTimestep() ? (S32)Control_GetFixedTimestep() : -1;
}

static S32 ForcedLanguage(void) {
    return Control_HasLanguage() ? (S32)Control_GetLanguage() : -1;
}

static S32 ForcedVSync(void) {
    return Control_HasVSync() ? (S32)Control_GetVSync() : -1;
}

/* The texture filter is forced by an environment variable rather than a flag,
   so its "was it forced" answer is a variable the read path already sets. */
static S32 ForcedTexFilter(void) {
    return EnvTexFilter;
}

static S32 ForcedPresentFilter(void) {
    return EnvPresentFilter;
}

/* The game switches FollowCamera on and off for a while on its own (FOLLOWCAM.CPP
   FollowCameraChoice), so the live value always counts as forced and the
   player's choice, the stored column, is what is written. */
static S32 LiveFollowCamera(void) {
    return FollowCamera;
}

/* What the boot settled on is this run's and nobody's choice: software where the
   one lba2.cfg names could not start, or what LBA2_GPU_RENDERER asked for. Never
   -1: where the two agree, either is the value to write. */
static S32 ForcedRenderer(void) {
    return BootRenderer;
}

/* The setting keeps what was asked for, so a preference survives a build that
   cannot do it; that build presents on nearest and the log says why. */
static void ApplyPresentFilter(S32 mode) {
    if (Window_SetPresentFilter(mode))
        return;
    Log_Warn("Present filter %d is not available: %s. Using nearest.", (int)mode, g_platform.system.get_error());
    Window_SetPresentFilter(PLATFORM_FILTER_NEAREST);
}

/* LBA2_PRESENT_FILTER takes the names, or the numbers the cfg and console use. */
static S32 ParsePresentFilter(const char *text) {
    static const char *const names[] = {"nearest", "linear", "pixelart"};
    S32 i;

    for (i = PLATFORM_FILTER_NEAREST; i <= PLATFORM_FILTER_PIXELART; i++) {
        const bool isNumber = (text[0] == '0' + i AND text[1] == '\0');
        if (isNumber OR !strcasecmp(text, names[i]))
            return i;
    }
    return -1;
}

/* A runtime RenderQuality write (the `quality` cvar, or any future surface that
   goes through Settings_Apply) must reach the live backend now, not at the
   next boot: the GPU renderer holds its own copy of the scale and rebuilds its
   target on change. From the next frame, as `renderer` and for its reason (a
   command off the control socket runs inside the present, and a renderer that
   can make no target stops there). The boot path applies its own value
   separately, since no backend exists when the settings table is first read. */
static void ApplyRenderQuality(S32 quality) {
    /* (a 3 is the 4x tier, as GpuRenderer_SetRenderQuality applies it: stored
       as 4, so the cfg and the cvar say what the target is) */
    if (quality == 3)
        RenderQuality = 4;
    Renderer_AskQuality();
}

/* A setting that changes how the GPU renderer draws the scene (its sampling,
   which layers it draws, the far ground's detail): outdoors a still camera's
   frames repaint the terrain already drawn, so the next one is drawn whole. */
static void ApplyGpuPicture(S32 value) {
    (void)value;
    Renderer_Redraw();
}

/* The boot and display settings, declared once. Row order is the cfg's key
 * order, which is user-visible: lba2.cfg is rewritten in this order.
 *
 * Some of these can be forced for one run, by a flag, an environment variable or
 * a renderer that could not start, and must not be left behind for the next: the
 * stored column keeps what the cfg held and the writer persists that instead.
 * Language is not here because it is written as a name rather than a number; its
 * override is still handled by hand below. */
static const T_SETTING BootSettings[] = {
    {"Shadow", NULL, NULL, &Shadow, SETTING_RAW, 3, SETTING_MIN_NONE, SETTING_MAX_NONE, NULL, NULL, NULL},
    {"AllCameras", NULL, NULL, &AllCameras, SETTING_RAW, TRUE, SETTING_MIN_NONE, SETTING_MAX_NONE, NULL, NULL, NULL},
    /* User-facing name: "Auto camera" (menu/docs); the legacy spelling is read
       so an existing cfg keeps working. The camera module owns its cvar. */
    {"FollowCamera", "AutoCameraCenter", NULL, &FollowCamera, SETTING_OR_DEFAULT, FALSE, 0, 1, &FollowCameraChoice,
     LiveFollowCamera, NULL},
    /* (Auto in a car the default since 2026-10-27, the user: "Let's have the camera for Story mode, and in LBAAssembler to default to
       'Auto camera in a car'"; and once for a cfg written before -- ReadConfigFile) */
    {"AutoCameraInCar", NULL, NULL, &FollowCameraInCar, SETTING_OR_DEFAULT, TRUE, 0, 1, NULL, NULL, NULL},
    {"DetailLevel", NULL, NULL, &DetailLevel, SETTING_CLAMP, MAX_DETAIL_LEVEL, 0, MAX_DETAIL_LEVEL, NULL, NULL, NULL},
    {"FullScreen", NULL, NULL, &VideoFullScreen, SETTING_OR_DEFAULT, TRUE, 0, 1, NULL, NULL, NULL},
    /* The pictures shown with dialogue (IMAGE_LOAD.H, #429), apart from the movies'
       FullScreen above, which is the 1997 game's. */
    {"PictureSize", NULL, "gfx_picture_size", &PictureSize, SETTING_OR_DEFAULT, 1, 0, 1, NULL, NULL, NULL, NULL,
     "Size of the pictures shown with dialogue: 0 original size (640x480, centred), 1 fit to screen"},
    {"DisplayFullScreen", NULL, NULL, &DisplayFullScreen, SETTING_OR_DEFAULT, TRUE, 0, 1, NULL, NULL, NULL},
    /* The renderer, a GpuRendererBackendId value (0 = software). The live value
       is the one that runs, GpuRenderer_ActiveBackend. Boot reads the player's
       choice before InitGraphics via Renderer_LoadBootChoice. A boot that cannot
       start it draws in software for that run and keeps the choice: the stored
       column holds it and is what is written, so the next start tries it again (a
       driver update may have fixed it). LBA2_GPU_RENDERER's renderer is as
       little a choice. Setting the row during the run is one, to Software after
       a fallback too, which the source column tells from never touching it (our
       upstream pull request #1027, for their issue #898). A runtime switch that
       cannot start records software, which is then what the display shows. The
       runtime switch goes through Renderer_ApplyChoice, which owns this global. */
    {"Renderer", NULL, NULL, &DisplayRenderer, SETTING_OR_DEFAULT, GPU_RENDERER_BACKEND_NONE,
     0, GPU_RENDERER_BACKEND_COUNT - 1, &StoredRenderer, ForcedRenderer, NULL, &SourceRenderer},
    /* The GPU CLUT/overlay sampling flag (the Display submenu's Bilinear row).
       Boot keeps the GL renderer's original default (bilinear on); the software
       rasterizer reads the separate TextureFilter key. */
    {"GpuTexFilter", NULL, "gpu_texfilter", &DisplayTexFilter, SETTING_OR_DEFAULT, TRUE, 0, 1,
     NULL, NULL, ApplyGpuPicture, NULL,
     "Bilinear CLUT sampling on the GPU renderers (0 nearest, 1 bilinear)"},
    /* GPU render scale, the Display submenu's Quality tier. Read before
       InitGraphics by Renderer_LoadBootQuality; the settings pass below reads
       the same key into the same global, so the boot value and a runtime menu
       change agree. The cvar write reaches the live backend via the hook. */
    /* The far ground on OpenGL (Options > Display's Distance row): 0 as the software draws it, 1 level of detail -- far blocks of mixed
       ground joined where a few pixels wide (3DEXT/TERRAIN.CPP TerrainLodFar) */
    {"GpuFarDetail", NULL, "terrain_far", &TerrainLodFar, SETTING_OR_DEFAULT, FALSE, 0, 1,
     NULL, NULL, ApplyGpuPicture, NULL,
     "OpenGL's distant ground (0 = the same as software, 1 = level of detail)"},
    {"RenderQuality", NULL, "quality", &RenderQuality, SETTING_OR_DEFAULT, 1, 1, 4,
     NULL, NULL, ApplyRenderQuality, NULL,
     "GPU render scale (1 = native, 2 = 2x, 4 = 4x)"},
    /* Phased move of scene layers onto the GPU renderers (GPU_SCENE_PLAN.md).
       Off keeps today's hybrid: the interior room, sprites and the HUD draw
       through the software path and composite as the Log overlay. The cvar is
       the runtime surface until the phases read it. */
    {"GpuScene", NULL, "gpuscene", &GpuScene, SETTING_OR_DEFAULT, FALSE, 0, 1,
     NULL, NULL, ApplyGpuPicture, NULL,
     "Move scene layers to the GPU renderers (0 = software Log path, 1 = GPU)"},
    {"VSync", NULL, NULL, &DisplayVSync, SETTING_OR_DEFAULT, TRUE, 0, 1, &StoredVSync, ForcedVSync, NULL, &SourceVSync},
    {"DitherShading", NULL, "gfx_dither", &GfxDitherShading, SETTING_OR_DEFAULT, FALSE, 0, 1, NULL, NULL, NULL, NULL,
     "Ordered dither on Gouraud shade rows (softens 16-step banding)"},
    {"TextureFilter", NULL, "gfx_texfilter", &PolyTexFilter, SETTING_OR_DEFAULT, POLY_TEX_FILTER_OFF,
     POLY_TEX_FILTER_OFF, POLY_TEX_FILTER_BILINEAR, &StoredTexFilter, ForcedTexFilter, NULL, &SourceTexFilter,
     "Texture filtering: 0 off, 1 horizontal, 2 bilinear"},
    {"PresentFilter", NULL, "gfx_presentfilter", &DisplayPresentFilter, SETTING_OR_DEFAULT, PLATFORM_FILTER_NEAREST,
     PLATFORM_FILTER_NEAREST, PLATFORM_FILTER_PIXELART, &StoredPresentFilter, ForcedPresentFilter, ApplyPresentFilter,
     &SourcePresentFilter, "Filter stretching the frame to the window: 0 nearest, 1 linear, 2 pixelart"},
    {"FixedTimestep", NULL, NULL, &FixedTimestep, SETTING_OR_DEFAULT, 16, 0, 100,
     &StoredFixedTimestep, ForcedFixedTimestep, NULL, &SourceFixedTimestep},
    /* The game in the background: paused, as the original was, or kept playing (Options; FOCUS_PAUSE.CPP) */
    {"PauseOnFocusLoss", NULL, "pause_on_focus_loss", &PauseOnFocusLoss, SETTING_OR_DEFAULT, TRUE, 0, 1,
     NULL, NULL, FocusPause_Apply, NULL,
     "While the window is in the background: 1 the game pauses, 0 it keeps playing"},
    /* Outside, a circle round Twinsen cuts away the scenery that hides him -- the race track over him (CUTAWAY.CPP) */
    {"Cutaway", NULL, "cutaway", &CutawayOn, SETTING_OR_DEFAULT, TRUE, 0, 1,
     NULL, NULL, Cutaway_Apply, NULL,
     "Outside, the scenery hiding Twinsen cut away round him: 1 on, 0 off"},
    {"CutawayShare", NULL, "cutaway_share", &CutawayShare, SETTING_CLAMP, 75, CUTAWAY_SHARE_LEAST, 100,
     NULL, NULL, NULL, NULL,
     "How much of Twinsen the scenery must hide before it is cut away round him, percent (5-100)"},
    /* Scenes walked back into resumed as they were left (SCENEKEEP.CPP; the first in Options, Advanced) */
    {"SceneKeep", NULL, "scene_keep", &SceneKeep, SETTING_OR_DEFAULT, 0, 0, SCENE_KEEP_MAX,
     NULL, NULL, NULL, NULL,
     "Outdoor scenes kept as they were left: 0 none (the original), 1 the scene just left, up to 4"},
    {"SceneKeepIndoors", NULL, "scene_keep_indoors", &SceneKeepIndoors, SETTING_TRUTHY, 0, 0, 1,
     NULL, NULL, NULL, NULL,
     "With scene_keep on, scenes left or entered through a door are kept too: rooms, and the street outside"},
    /* The original's bugs that speedruns use, fixed or not (EXTRA.H; Options, Advanced) */
    {"ExploitFixes", NULL, "fix_exploits", &ExploitFixes, SETTING_TRUTHY, 1, 0, 1, NULL, NULL, NULL, NULL,
     "Fix retail exploits: 0 no (tricks speedruns use, such as the magic overflow, work as in the original), 1 yes"},
    /* The exterior view's height of world: the frame's lines, or the 1997 game's 480 at any size (EXTFOV.H) */
    {"ExteriorFov", NULL, "gfx_fov", &ExteriorFov, SETTING_TRUTHY, 0, 0, 1, NULL, NULL, NULL, NULL,
     "Exterior view: 1 the original's height of world at any resolution, 0 taller frames see more"},
    /* The interior view's scale: the 1997 pixels, or the 1997 height of room at any size (ISOVIEW.H) */
    {"InteriorView", NULL, "gfx_iso_view", &InteriorView, SETTING_OR_DEFAULT, 0, 0, 2, NULL, NULL, NULL, NULL,
     "Interior view: 1 the original's height of room at any resolution, 2 the same in whole steps, 0 taller frames see more"},
};
#define BOOT_SETTING_COUNT ((S32)(sizeof(BootSettings) / sizeof(BootSettings[0])))

/* The mouse's camera preferences. Read by the manual camera path in EXTFUNC.CPP,
 * which has no module of its own to own them yet.
 *
 * The console clamps to the same ranges the cfg does. Two of them are
 * load-bearing: cam_mouse_div divides the pointer's motion, and at 100 or
 * above cam_glide's tail never decays. */
static const T_SETTING MouseSettings[] = {
    {"MouseCamera", NULL, "cam_mouse", &FlagMouseCamera, SETTING_TRUTHY, TRUE, 0, 1, NULL, NULL, NULL, NULL,
     "Mouse camera enable"},
    {"MouseCameraDrag", NULL, "cam_mouse_drag", &FlagMouseCameraDrag, SETTING_TRUTHY, TRUE, 0, 1,
     NULL, NULL, NULL, NULL, "Mouse camera: 1=right-drag, 0=free orbit"},
    {"MouseSensitivityX", NULL, "cam_mouse_x", &MouseCameraSensX, SETTING_CLAMP, MOUSE_CAM_SENS_DEFAULT, 1, 10,
     NULL, NULL, NULL, NULL, "Mouse orbit sensitivity (1-10)"},
    {"MouseSensitivityY", NULL, "cam_mouse_y", &MouseCameraSensY, SETTING_CLAMP, MOUSE_CAM_SENS_DEFAULT, 1, 10,
     NULL, NULL, NULL, NULL, "Mouse elevation sensitivity (1-10)"},
    {"MouseInvertY", NULL, "cam_mouse_invert", &MouseCameraInvertY, SETTING_TRUTHY, FALSE, 0, 1,
     NULL, NULL, NULL, NULL, "Invert mouse elevation"},
    {"MouseCameraDivisor", NULL, "cam_mouse_div", &MouseCameraDivisor, SETTING_CLAMP, MOUSE_CAM_DIVISOR_DEFAULT, 1, 16,
     NULL, NULL, NULL, NULL, "Mouse pixel-to-angle divisor (1-16, lower = faster)"},
    {"ManualCameraSmoothing", NULL, "cam_smooth", &ManualCameraSmoothing, SETTING_CLAMP, MOUSE_CAM_SMOOTHING_DEFAULT,
     1, 16, NULL, NULL, NULL, NULL, "Manual orbit lerp divisor (1 = snap, higher = laggier)"},
    {"FollowCamOrbitGlide", NULL, "cam_glide", &FollowCamOrbitGlide, SETTING_CLAMP, FOLLOW_CAM_ORBIT_GLIDE_DEFAULT, 0,
     FOLLOW_CAM_ORBIT_GLIDE_MAX, NULL, NULL, NULL, NULL,
     "Stick orbit follow-through: % of orbit speed kept per frame after release (0 = stop dead)"},
};
#define MOUSE_SETTING_COUNT ((S32)(sizeof(MouseSettings) / sizeof(MouseSettings[0])))

/* The right stick's camera preferences and the stick deadzone. The pad's
 * bindings stay with INPUT.CPP, which reads and writes them straight after
 * these. The deadzone's ceiling is load-bearing too: JOYSTICK.CPP narrows it to
 * S16. */
static const T_SETTING GamepadSettings[] = {
    {"GamepadDeadzone", NULL, "pad_deadzone", &JoystickDeadzone, SETTING_CLAMP, 8000, 0, 32767,
     NULL, NULL, NULL, NULL, "Gamepad stick deadzone (SDL units 0-32767)"},
    {"GamepadCameraAnalog", NULL, "cam_stick_analog", &GamepadCameraAnalog, SETTING_TRUTHY, TRUE, 0, 1,
     NULL, NULL, NULL, NULL, "Analog right-stick camera in Auto cam"},
    {"GamepadCameraSensX", NULL, "cam_stick_x", &GamepadCameraSensX, SETTING_CLAMP, GAMEPAD_CAM_SENS_DEFAULT, 1, 10,
     NULL, NULL, NULL, NULL, "Right-stick orbit sensitivity (1-10)"},
    {"GamepadCameraSensY", NULL, "cam_stick_y", &GamepadCameraSensY, SETTING_CLAMP, GAMEPAD_CAM_SENS_DEFAULT, 1, 10,
     NULL, NULL, NULL, NULL, "Right-stick elevation sensitivity (1-10)"},
    {"GamepadCameraInvertY", NULL, "cam_stick_invert", &GamepadCameraInvertY, SETTING_TRUTHY, FALSE, 0, 1,
     NULL, NULL, NULL, NULL, "Invert right-stick elevation"},
    {"GamepadCamMaxBeta", NULL, "cam_stick_max_x", &GamepadCamMaxBeta, SETTING_CLAMP, GAMEPAD_CAM_BETA_MAX_DEFAULT,
     1, 200, NULL, NULL, NULL, NULL, "Right-stick orbit speed ceiling (units/frame at sens 10)"},
    {"GamepadCamMaxAlpha", NULL, "cam_stick_max_y", &GamepadCamMaxAlpha, SETTING_CLAMP, GAMEPAD_CAM_ALPHA_MAX_DEFAULT,
     1, 100, NULL, NULL, NULL, NULL, "Right-stick elevation speed ceiling (units/frame at sens 10)"},
};
#define GAMEPAD_SETTING_COUNT ((S32)(sizeof(GamepadSettings) / sizeof(GamepadSettings[0])))

void ConfigFile_RegisterCvars(void) {
    Settings_RegisterCvars(BootSettings, BOOT_SETTING_COUNT);
    Settings_RegisterCvars(MouseSettings, MOUSE_SETTING_COUNT);
    Settings_RegisterCvars(GamepadSettings, GAMEPAD_SETTING_COUNT);
}

const T_SETTING *ConfigFile_Setting(const char *key) {
    S32 i;

    for (i = 0; i < BOOT_SETTING_COUNT; i++) {
        if (BootSettings[i].key != NULL AND !strcmp(BootSettings[i].key, key))
            return &BootSettings[i];
    }
    return NULL;
}

void ConfigFile_MarkVSyncSetThisRun(void) {
    Settings_MarkSetThisRun(&SourceVSync);
}

void ConfigFile_MarkFixedTimestepSetThisRun(void) {
    Settings_MarkSetThisRun(&SourceFixedTimestep);
}

void ConfigFile_MarkRendererSetThisRun(void) {
    Settings_MarkSetThisRun(&SourceRenderer);
}

/* F11 / Alt+Enter: only in the race game (its RACEGAME.TXT): the editor's Play has the engine's window inside its own, and its F11 is the
   editor's full screen */
static void HotkeyFullscreen(void) {
    if (RaceGame_On()) ToggleDisplayFullscreen();
}

void ToggleDisplayFullscreen(void) {
    if (!Window_SupportsWindowedMode()) return;
    DisplayFullScreen ^= 1;
    SetWindowFullscreen(DisplayFullScreen != FALSE);
    WriteConfigValue("DisplayFullScreen", DisplayFullScreen);
    Log_Info("[display] %s", DisplayFullScreen ? "full screen" : "a window");
}

void ReadConfigFile(void) {
    const char *ptr;

    ReadInputConfig();    // Lit Config Clavier dans LBA2.CFG
    Settings_ReadConfig(GamepadSettings, GAMEPAD_SETTING_COUNT);
    ReadGamepadConfig();  // Lit Config Gamepad dans LBA2.CFG
    ReadVolumeSettings(); // Lit Volumes dans LBA2.CFG

    Version_US = DefFileBufferReadValue("Version_US");
    NumVersion = (U8)DefFileBufferReadValue("CompressSave");

    if (NumVersion)
        NumVersion = SAVE_COMPRESS;

    NumVersion |= NUM_VERSION;

    // LastSave
    ptr = DefFileBufferReadString("LastSave");
    if (ptr AND strcmp(ptr, ""))
        strcpy(PlayerName, ptr);

    Settings_ReadConfig(BootSettings, BOOT_SETTING_COUNT);

    /* The settings above are values; these are the side effects taking them. */
    if (Res_PlacedInWindow())
        DisplayFullScreen = FALSE;
    SetWindowFullscreen(DisplayFullScreen != FALSE);
    FocusPause_Apply(PauseOnFocusLoss);
    /* F11 / Alt+Enter switch between full screen and a window from anywhere, kept as the Display menu's toggle keeps it */
    if (Window_SupportsWindowedMode()) Keyboard_ToggleFullscreen = HotkeyFullscreen;
    /* The race game's window back at the size the player left it (its picture fitted to it: RES_SWITCH.CPP Res_ApplyWindowFit) */
    Res_RestoreWindowSize();

    /* InitAdeline started the renderer already. The row says the one that runs; what
       lba2.cfg asked for is in its stored column. */
    BootRenderer = (S32)GpuRenderer_ActiveBackend();
    DisplayRenderer = BootRenderer;

    /* An explicit request for this run beats the stored preference, the same
       precedence the resolution and the language use. */
    EnvTexFilter = -1;
    {
        const char *env = getenv("LBA2_TEXFILTER");
        if (env != NULL) {
            const S32 v = (S32)atoi(env);
            if (v >= POLY_TEX_FILTER_OFF && v <= POLY_TEX_FILTER_BILINEAR) {
                PolyTexFilter = v;
                EnvTexFilter = v;
            }
        }
    }

    EnvPresentFilter = -1;
    {
        const char *env = getenv("LBA2_PRESENT_FILTER");
        if (env != NULL) {
            const S32 mode = ParsePresentFilter(env);
            if (mode >= 0) {
                DisplayPresentFilter = mode;
                EnvPresentFilter = mode;
            } else {
                Log_Warn("LBA2_PRESENT_FILTER=%s is not a present filter; expected nearest, linear or pixelart.", env);
            }
        }
    }

    if (Control_HasVSync())
        DisplayVSync = (S32)Control_GetVSync();

    /* Renderer exists by now (SetWindowFullscreen above operates on the same
       window/renderer pair), so this applies the saved choice immediately.
       Unlike fullscreen there's no visible boot-flash to avoid, so no early
       Res_LoadBoot* pre-read is needed. */
    Window_SetVSync(DisplayVSync);
    ApplyPresentFilter(DisplayPresentFilter);

    /* Console toggle scancode (SDL scancode integer); invalid values fall back to F12 in console module. */
    Console_SetToggleScancode(DefFileBufferReadValueDefault("ConsoleToggleKey", K_F12));

    ptr = DefFileBufferReadStringDefault("FlagDisplayText", "ON");

    if (ptr AND !strcasecmp(ptr, "OFF"))
        FlagDisplayText = 0;
    else
        FlagDisplayText = 1; // default
    StoredDisplayText = FlagDisplayText;

    // version distributeur
    /* Read so that absent and an explicit 0 stay distinguishable. They mean the
       same to every consumer, and different things to a reader: a store build
       ships no key at all, which is ordinary, while a written 0 is somebody
       choosing no publisher. */
    {
        S32 declaredVersion = UNKNOWN_VERSION;
        const bool declared = (DefFileBufferReadValue2("Version", &declaredVersion) != 0);
        Distrib_SetDeclared(declared);

        /* What the assets say, independently of what anyone wrote down. One
           FileSize, and no read: it goes through OpenRead, so a bank inside a
           mounted disc image is sized from its directory record exactly as a
           loose file is sized with lseek. */
        char ressPath[ADELINE_MAX_PATH];
        GetResPath(ressPath, ADELINE_MAX_PATH, RESS_HQR_NAME);
        Distrib_SetMaster(Distrib_MasterFromRessSize(FileSize(ressPath)));

        bool showSplash = false;
        Distrib_Resolve(declared, declaredVersion, Distrib_GetMaster(), &DistribVersion,
                        &showSplash);

        /* Last say to whoever wrote a config, in either direction: an install
           can suppress the splash its own declaration implies, and a player can
           ask for one their install never declared. Read only, never written,
           so the default keeps deriving from whether a release was declared
           rather than freezing one install's answer into a profile that may be
           pointed at another tomorrow. */
        S32 splashChoice;
        if (DefFileBufferReadValue2("ShowDistribLogo", &splashChoice)) {
            showSplash = (splashChoice != 0);
        }
        Distrib_SetShowSplash(showSplash);
    }

    FlagMenuMouse = DefFileBufferReadValueDefault("MenuMouse", TRUE);
    if (FlagMenuMouse != 0)
        FlagMenuMouse = TRUE;
    else
        FlagMenuMouse = FALSE;

    /* (keep the cursor in the window: 0 never, 1 fullscreen, 2 always -- upstream c383bcb5, MOUSE_CAPTURE.CPP) */
    MouseConfine = DefFileBufferReadValueDefault("MouseConfine", MOUSE_CONFINE_DEFAULT);
    if (MouseConfine < MOUSE_CONFINE_NEVER || MouseConfine > MOUSE_CONFINE_ALWAYS)
        MouseConfine = MOUSE_CONFINE_DEFAULT;
    Settings_ReadConfig(MouseSettings, MOUSE_SETTING_COUNT);

    FollowCam_ReadConfig();

    /* "Auto camera in a car" the default (2026-10-27): a cfg from before held AutoCameraInCar 0 only because the option was new and its
       default was written out; turned on once -- CameraDefaults marks it done, so a camera chosen after is kept */
    if (DefFileBufferReadValueDefault("CameraDefaults", 0) < 1) {
        FollowCameraInCar = TRUE;
        WriteConfigValue("AutoCameraInCar", 1);
        WriteConfigValue("CameraDefaults", 1);
        Log_Info("[camera] Auto camera in a car: the default, set once");
    }
}

/*──────────────────────────────────────────────────────────────────────────*/
/* The config a run reads from is the file it owns with the one beside the game
   data stacked underneath. Writes refuse while that layer is attached, because
   rewriting a layered buffer would fold the install's keys into the player's
   file, where they would outlive the install they came from.

   So a write is three steps, not one: detach by re-reading the owned file
   alone, write, then stack the game data's config back. Anything persisting a
   setting goes through OpenOwnedConfig / RestackDataConfig or through
   WriteConfigValue below; reaching for DefFileBufferWrite* directly gets a
   refusal, and callers that do not check for one report success while storing
   nothing. */

#define OWNED_CONFIG_SIZE (640 * 480 + RECOVER_AREA)

/* Where the owned file is read to. The 1997 game used ScreenAux, which holds the
   picture a menu opened in play puts back (BackupScreen, RestoreScreen): a page's row
   that saved its setting left the config's text along the top of it. */
static U8 OwnedConfigFile[OWNED_CONFIG_SIZE];

/* CaptureConfig's own buffer, for its one call; NULL otherwise. */
static void *OwnedConfigBuffer = NULL;

static void OpenOwnedConfig(void) {
    DefFileBufferInit(PathConfigFile, OwnedConfigBuffer ? OwnedConfigBuffer : (void *)OwnedConfigFile, OWNED_CONFIG_SIZE);
}

static void RestackDataConfig(void) {
    char dataCfg[ADELINE_MAX_PATH];
    GetDefaultCfgPath(dataCfg, ADELINE_MAX_PATH, CFG_NAME);
    DefFileBufferAppendFile(dataCfg);
}

/* The config read again from the config directory as it now is (a player
   switch: Directories_SwitchUserDir): a folder with no config of its own gets a
   copy of `seed`'s first, then the owned file is stacked over the game data's
   and its settings applied, as at boot.

   That includes what boot reads outside ReadConfigFile: the resolution, the
   renderer and its quality (before the window exists), the language and the
   voices (InitLanguage). Left as the previous folder had them, they are written
   into this folder's config at the next write, over its own. */
S32 ReloadConfigFile(const char *seed) {
    S32 rebuilt;

    GetCfgPath(PathConfigFile, ADELINE_MAX_PATH, CFG_NAME);
    if (!ExistsFileOrDir(PathConfigFile) && seed != NULL && seed[0] != '\0') {
        char from[ADELINE_MAX_PATH];
        snprintf(from, sizeof(from), "%s/%s", seed, CFG_NAME);
        if (FILE *in = fopen(from, "rb")) {
            if (FILE *out = fopen(PathConfigFile, "wb")) {
                char buf[4096];
                size_t n;
                while ((n = fread(buf, 1, sizeof(buf), in)) > 0) fwrite(buf, 1, n, out);
                fclose(out);
            }
            fclose(in);
        }
    }
    /* Both read the owned file on their own, so they go before the config is opened. */
    rebuilt = Res_ReloadDimensions() ? TRUE : FALSE;
    {
        const GpuRendererBackendId want = Renderer_LoadBootChoice();
        if (want != GpuRenderer_ActiveBackend()) {
            Renderer_ApplyChoice(want);
            rebuilt = TRUE;
        }
    }
    OpenOwnedConfig();
    RestackDataConfig();
    ReadConfigFile();
    ApplyRenderQuality(RenderQuality);
    InitLanguage();
    ConfigFile_NoteBootLanguage(Language);
    if (Control_HasLanguage())
        Language = Control_GetLanguage();
    /* The text bank loaded, and its voices, are in the languages it was loaded in. */
    if (LastFileInit >= 0)
        ReloadMultiTextFile(LastFileInit);
    /* The console's scripts come from the folder of the player who is playing. */
    {
        char scripts[ADELINE_MAX_PATH];
        GetCfgPath(scripts, ADELINE_MAX_PATH, "");
        Console_ScriptSetDirectory(scripts);
    }
    Log_Info("[config] read again from %s", PathConfigFile);
    return rebuilt;
}

S32 WriteConfigValue(const char *ident, S32 value) {
    OpenOwnedConfig();
    const S32 ok = DefFileBufferWriteValue(ident, value);
    RestackDataConfig();
    return ok;
}

/* The owned file alone, left open on its own: the first two of the three
   steps. `batch` 0 is for a capture (CONFIG_OVERLAY.H), whose writes the filter
   drops, so there is nothing to commit and no temp file to make. */
static void WriteOwnedConfigBody(S32 batch) {
    OpenOwnedConfig();

    // Batch the whole save into one fsync + atomic rename. Without this, each of
    // the ~30 writes below would fsync + rename on its own, which is noticeably
    // slow on a settings change. If a batch can't start, the writes fall back to
    // the per-call atomic path and still persist correctly.
    S32 batched = batch ? DefFileBufferBeginBatch() : FALSE;

    WriteInputConfig();    // Sauve Config Clavier dans LBA2.CFG
    Settings_WriteConfig(GamepadSettings, GAMEPAD_SETTING_COUNT);
    WriteGamepadConfig();  // Sauve Config Gamepad dans LBA2.CFG
    WriteVolumeSettings(); // Sauve volumes dans LBA2.CFG

    DefFileBufferWriteString(
        "Language", GetLanguageName(Settings_ValueToPersist(Language, StoredLanguage, ForcedLanguage())));
#ifdef CDROM
    DefFileBufferWriteString("LanguageCD", VoiceLanguageConfigName(LanguageCD));
    DefFileBufferWriteString("VoiceLanguage", VoiceLanguageConfigName(VoiceLanguage));
#endif

    DefFileBufferWriteString("LastSave", PlayerName);

    Settings_WriteConfig(BootSettings, BOOT_SETTING_COUNT);
    DefFileBufferWriteValue("ConsoleToggleKey", Console_GetToggleScancode());
    /* Render resolution. Read at boot by Res_LoadBootDimensions (CLI > cfg >
       auto-detect > compile-time default), but only two of those four are a
       preference to keep: the cfg's own value, and a resolution the player
       picked during the run. The other two are left out, so an auto-detected
       size re-derives from the display each launch instead of freezing into the
       cfg, and a --resolution run leaves whatever the config already held. */
    if (Res_ResolutionShouldPersist()) {
        U32 baseW = 0, baseH = 0;
        Res_BaseDimensions(&baseW, &baseH);
        DefFileBufferWriteValue("ResolutionX", (S32)baseW);
        DefFileBufferWriteValue("ResolutionY", (S32)baseH);
    }
    /* the race game's window size, as the player left it (Res_RestoreWindowSize puts it back) */
    Res_WriteWindowSize();

    if (FlagSpeak)
        StoredDisplayText = FlagDisplayText;
    if (StoredDisplayText)
        DefFileBufferWriteString("FlagDisplayText", "ON");
    else
        DefFileBufferWriteString("FlagDisplayText", "OFF");

    DefFileBufferWriteValue("MenuMouse", FlagMenuMouse);
    DefFileBufferWriteValue("MouseConfine", MouseConfine);
    Settings_WriteConfig(MouseSettings, MOUSE_SETTING_COUNT);
    FollowCam_WriteConfig();

    if (batched) {
        DefFileBufferEndBatch();
    }
}

/* What a full write would put in the file, recorded and not written. In a buffer of
   its own and with the reader's state put back, as this runs around every command of
   autoexec.cfg, with the config the boot assembled still open. Returns FALSE
   when there was no memory for it. */
static S32 CaptureConfig(S32 which) {
    void *buffer = malloc(OWNED_CONFIG_SIZE);
    T_DEFFILE_STATE saved;

    if (!buffer)
        return FALSE;
    DefFileBufferSaveState(&saved);
    OwnedConfigBuffer = buffer;
    ConfigOverlay_CaptureBegin(which);
    WriteOwnedConfigBody(FALSE);
    ConfigOverlay_CaptureEnd();
    OwnedConfigBuffer = NULL;
    DefFileBufferRestoreState(&saved);
    free(buffer);
    return TRUE;
}

/* The run whose command is being folded, for the messages: autoexec.cfg, or a
   `runonly` typed. */
static char OverlayLabel[64] = "autoexec.cfg";

static void ReportOverlay(const char *key, const char *kept, const char *now) {
    if (now == NULL)
        Console_Print("%s: %s does not fit among the %d settings held back; lba2.cfg will save it", OverlayLabel,
                      key, CONFIG_OVERLAY_MAX_KEYS);
    else if (kept == NULL)
        Console_Print("%s: %s %s is for this run only; not saved to lba2.cfg", OverlayLabel, key, now);
    else
        Console_Print("%s: %s %s is for this run only; lba2.cfg keeps %s", OverlayLabel, key, now, kept);
}

/* Set between the two halves of a command from a run-only script: its writes are
   being dropped and its changes are not folded yet. */
static S32 OverlayLineOpen = FALSE;
static S32 OverlayLineCaptured = FALSE;
/* What overflows once (a key or value past the limits) overflows on every line
   after it, so it is said once a run. */
static S32 OverlayOverflowSaid = FALSE;

static void OverlayLineBegin(void) {
    OverlayLineCaptured = CaptureConfig(0);
    ConfigOverlay_Suppress(1);
    OverlayLineOpen = TRUE;
}

static void OverlayLineEnd(void) {
    ConfigOverlay_Suppress(0);
    OverlayLineOpen = FALSE;
    if (!OverlayLineCaptured || !CaptureConfig(1)) {
        Console_Print("%s: no memory to hold its settings back; lba2.cfg may save them", OverlayLabel);
        return;
    }
    ConfigOverlay_Fold(ReportOverlay);
    if (ConfigOverlay_CaptureOverflowed() && !OverlayOverflowSaid) {
        OverlayOverflowSaid = TRUE;
        Console_Print("%s: lba2.cfg holds more than %d keys or one too long; a setting past them may be saved",
                      OverlayLabel, CONFIG_OVERLAY_MAX_CAPTURE);
    }
}

void ConfigFile_RunOnlyBegin(const char *label) {
    snprintf(OverlayLabel, sizeof OverlayLabel, "%s", label ? label : "runonly");
    OverlayLineBegin();
}

void ConfigFile_RunOnlyEnd(void) {
    if (OverlayLineOpen)
        OverlayLineEnd();
}

static void ScriptLineHook(int flags, int phase, const char *label) {
    if (!(flags & CONSOLE_SCRIPT_OVERLAY))
        return;
    if (phase == 0)
        ConfigFile_RunOnlyBegin(label);
    else
        ConfigFile_RunOnlyEnd();
}

void ConfigFile_InstallScriptOverlay(void) {
    DefFileBufferSetWriteFilter(ConfigOverlay_Filter);
    Console_ScriptSetLineHook(ScriptLineHook);
}

/* A full write in the middle of such a command (`exit` ends the game from inside
   it; a menu it opened saves) would otherwise be dropped whole. Fold what the
   command changed so far, write with that held back, and open the command again. */
static void WriteOwnedConfigFolded(void) {
    const S32 open = OverlayLineOpen;
    if (open)
        OverlayLineEnd();
    WriteOwnedConfigBody(TRUE);
    if (open)
        OverlayLineBegin();
}

/*──────────────────────────────────────────────────────────────────────────*/
void WriteConfigFile(void) {
    WriteOwnedConfigFolded();
    /* Reads after this point see what the boot assembled, which matters because
       this is also called mid-run: the options menu and a resolution switch. */
    RestackDataConfig();
}

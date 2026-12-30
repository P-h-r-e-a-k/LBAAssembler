#include "C_EXTERN.H"
#include "CONTROL.H"

#include "DIRECTORIES.H"
#include "BOOT_EXIT.H"

#include "IMAGE_LOAD.H"
#include "VIDEO_FIT.H"
#include "RES_SWITCH.H" /* Res_ApplyWindowFit: the window resized while a film plays */
#include "BOOT_EXIT.H"

#include <string.h>

/* PlayAllAcf fades between cutscenes whatever the video backend is, so the audio
   module's header belongs outside the backend guard below. */
#include "AMBIANCE.H"
#include <SYSTEM/LOG.H>
#include <stdio.h>
#ifdef _WIN32
/* The CD drives, for the movie bank on an LBA2 CD (Acf_FindOnDisc): kernel32's own three, declared here rather than windows.h and
   its macros in the engine's sources */
extern "C" __declspec(dllimport) unsigned long __stdcall GetLogicalDrives(void);
extern "C" __declspec(dllimport) unsigned int __stdcall GetDriveTypeA(const char *root);
extern "C" __declspec(dllimport) unsigned long __stdcall GetFileAttributesA(const char *path);
#define ACF_DRIVE_CDROM 5                  /* DRIVE_CDROM */
#define ACF_NO_FILE 0xFFFFFFFFul           /* INVALID_FILE_ATTRIBUTES */
#endif

/* TheEndCheckFile is called from PlayAllAcf with the MVIDEO_BACKEND=null builds
   too, so the exit-path header must not be locked behind the SMACKER guard. */
#include "BOOT_EXIT.H"

#ifdef USE_MVIDEO_SMACKER
#include "VIDEO_SOURCE.H"
#include "FILM_FILE.H" /* a film in a file of its own, MPEG-1 */
#include "INPUT.H"
#include "MESSAGE.H"
#include <AIL/VIDEO_AUDIO.H>
#include <AIL/VIDEO_AUDIO_RESAMPLE.H>
#include <FILEIO/SAVEPNG.H>
#include <SYSTEM/LOG.H>
#include <SYSTEM/WINDOW.H> // AppActive
#include <GPU/GPURENDERER.H> // the 2D layer opaque while a film plays

static int videoLogEnabled = 0;

void VideoLogEnable(int enable) {
    videoLogEnabled = (enable != 0) ? 1 : 0;
}

int VideoLogIsEnabled(void) {
    return videoLogEnabled;
}

#include <SVGA/DIRTYBOX.H>
#include <SVGA/SCREEN.H>
#include <SVGA/VIDEO.H>
#include <SYSTEM/KEYBOARD_KEYS.H>
#include <SYSTEM/LOGPRINT.H>
#include <SYSTEM/TIMER.H>
#include <PLATFORM/PLATFORM.H>
#include <stdio.h>
#include <string.h>
#include "CONSOLE/CONSOLE.H"
#include "FOCUS_PAUSE.H" // FocusPause_Stopped: the player's choice for the background
#endif

char PathAcf[ADELINE_MAX_PATH];

char *ListAcf;
char *EndListAcf;

/* PlayAcf plays the film named and no other (PlayAllAcf's replay of the films seen). */
static S32 AcfExactName = FALSE;

/* Harness one-shot screenshot — see Video_RequestCapture() in PLAYACF.H.
   When the path is non-empty, PlayAcf's playback loop fires SavePNG on the
   first composited frame and exits cleanly via the fin_play label. Stored
   at file scope unconditionally so the Video_RequestCapture symbol is
   available even in null-video-backend builds (where it's a no-op). */
static char s_video_capture_path[ADELINE_MAX_PATH] = "";

void Video_RequestCapture(const char *path) {
    if (!path || !path[0]) {
        s_video_capture_path[0] = '\0';
        return;
    }
    strncpy(s_video_capture_path, path, ADELINE_MAX_PATH - 1);
    s_video_capture_path[ADELINE_MAX_PATH - 1] = '\0';
}

#ifdef LBA_EDITOR
#define SIZE_BUFFER_SMACK 1000000L
U8 *BufferSmack;
#else
U8 *BufferSmack; // initialisé dans MEM.CPP
#endif

//---------------------------------------------------------------------------

/***************************************************************************\
|*									   *|
|*				INITS					   *|
|*									   *|
\***************************************************************************/

//---------------------------------------------------------------------------
/* The movie bank read from the LBA2 CD in a drive (PathAcf one of its paths): looked for again before a cinematic when it isn't
   there, and a cinematic it can't read skipped rather than the game ended (the CD taken out). */
static S32 AcfOnDisc = FALSE;

S32 Acf_FindOnDisc(char *out, U32 size) {
#ifdef _WIN32
    static const char *const where[] = {"LBA2\\VIDEO\\VIDEO.HQR", "VIDEO\\VIDEO.HQR"};
    const unsigned long drives = GetLogicalDrives();
    for (int d = 0; d < 26; d++) {
        if (!(drives & (1u << d)))
            continue;
        char root[4] = {(char)('A' + d), ':', '\\', 0};
        if (GetDriveTypeA(root) != ACF_DRIVE_CDROM)
            continue;
        for (int i = 0; i < (int)(sizeof(where) / sizeof(where[0])); i++) {
            char path[ADELINE_MAX_PATH];
            snprintf(path, sizeof(path), "%s%s", root, where[i]);
            if (GetFileAttributesA(path) != ACF_NO_FILE) {
                snprintf(out, size, "%s", path);
                return TRUE;
            }
        }
    }
#else
    (void)out;
    (void)size;
#endif
    return FALSE;
}

void InitAcf(void) {
    char tmpFilePath[ADELINE_MAX_PATH];

    GetMoviePath(PathAcf, ADELINE_MAX_PATH, VIDEO_HQR_NAME);
    /* (no video/ installed and none in a mounted image: the LBA2 CD's, read from the drive as each cinematic plays; with no CD in a
       drive, the game runs and its cinematics are looked for again as each one comes -- the user, 2026-10-30, "support cinematics
       being streamed from disc if they're not installed and not available on our install to copy") */
    if (!ExistsFileOrDir(PathAcf)) {
        if (Acf_FindOnDisc(PathAcf, ADELINE_MAX_PATH)) {
            AcfOnDisc = TRUE;
            Log_Info("[VIDEO] no %s installed: the cinematics read from the LBA2 CD, %s", VIDEO_HQR_NAME, PathAcf);
        } else {
            Log_Warn("no %s installed and no LBA2 CD in a drive: the cinematics are looked for on the CD as each one comes", VIDEO_HQR_NAME);
            PathAcf[0] = '\0';
            AcfOnDisc = TRUE;
        }
    }

    GetResPath(tmpFilePath, ADELINE_MAX_PATH, RESS_HQR_NAME);
    ListAcf = (char *)LoadMalloc_HQR(tmpFilePath, RESS_ACFLIST);
    if (!ListAcf) {
        TheEndCheckFile(tmpFilePath);
    }

    EndListAcf = ListAcf + LoadMallocFileSize;

#ifdef LBA_EDITOR
    // dispo Screen,ScreenAux,BufSpeak
    SmackRegisterMemory(Screen, (ModeDesiredX * ModeDesiredY + RECOVER_AREA) * 3);

    BufferSmack = (U8 *)Malloc(SIZE_BUFFER_SMACK);
    if (!BufferSmack)
        TheEnd(NOT_ENOUGH_MEM, "BufferSmack (InitAcf())");

    SmackRegisterMemory((void *)BufferSmack, SIZE_BUFFER_SMACK);
#else
    // TODO: Check if still useful when movie playback implemented
    // SmackRegisterMemory( MainBuffer, SizeOfMemAllocated ) ;
#endif
}

//---------------------------------------------------------------------------

char *PtrAcf;

/* The list's next name into `name`, which has room for a DOS one (12 characters and the 0); NULL at the list's end. EndListAcf is the
   byte after its last: read on from there, as the 1997 code did, a name the list doesn't have -- any film in a file of its own --
   ended in whatever lay behind the list, copied whole over the caller's `getname` and past it (a crash one time in some, 2026-12-26). */
char *GetAcfName(char *name) {
    char *ptr = name;

    while (PtrAcf < EndListAcf && *PtrAcf <= 32) /* saute cr/lf espace */
        PtrAcf++;

    if (PtrAcf >= EndListAcf)
        return 0L;

    for (; PtrAcf < EndListAcf && *PtrAcf > 32; PtrAcf++) {
        if (ptr - name < 12)
            *ptr++ = *PtrAcf;
    }

    *ptr++ = 0;
    return name;
}

//---------------------------------------------------------------------------
void ResetAcfList(void) {
    PtrAcf = ListAcf;
}

//---------------------------------------------------------------------------
// TODO: New implementation was not tested yet
S32 GetNumAcf(const char *name) {
    S32 n = 0;

    const char *nameDotAt = strchr(name, '.');
    const size_t nameNoDotLen = (nameDotAt)
                                    ? (nameDotAt - name)
                                    : strlen(name);

    char getname[15];
    PtrAcf = ListAcf;
    while (GetAcfName(getname)) {
        const char *getNameDotAt = strchr(getname, '.');
        const size_t getNameNoDotLen = (getNameDotAt)
                                           ? (getNameDotAt - getname)
                                           : strlen(getname);

        const bool sameLen = (nameNoDotLen == getNameNoDotLen);
        if (sameLen && !strncasecmp(name, getname, nameNoDotLen)) {
            return n;
        }

        n++;
    }

    return -1;
}

//---------------------------------------------------------------------------
/* Films outside the movie bank: <name>.mpg in the bank's folder, or else <name>.smk (a name with or without its extension). The bank's list
   (RESS_ACFLIST) and its FLAG_ACF bits know nothing of them: they are played when asked for by name and not replayed by
   PlayAllAcf. */
S32 Acf_LooseFilm(const char *name, char *out, U32 size) {
    if (!name || !name[0] || !out || size < 16)
        return FALSE;
    char file[32];
    const char *dot = strchr(name, '.');
    const size_t len = dot ? (size_t)(dot - name) : strlen(name);
    if (len == 0 || len > 12)
        return FALSE;
    for (size_t i = 0; i < len; i++) {
        const char c = name[i];
        if (c == '/' || c == '\\' || c == ':')
            return FALSE;
        file[i] = (c >= 'a' && c <= 'z') ? (char)(c - 'a' + 'A') : c;
    }
    static const char *const kinds[2] = {".MPG", ".SMK"};
    for (S32 k = 0; k < 2; k++) {
        memcpy(file + len, kinds[k], 5);
        GetMoviePath(out, (U16)size, file);
        if (ExistsFileOrDir(out))
            return TRUE;
    }
    return FALSE;
}

//---------------------------------------------------------------------------

void PlayAllAcf(void) {
    S32 firsttime = TRUE;
    S32 n = 0;
    S32 var = FLAG_ACF;
    char getname[13];

    if (!ListAcf || !EndListAcf || ListAcf >= EndListAcf)
        return;

    PtrAcf = ListAcf;

#if defined(LBA_EDITOR) || defined(CDROM)
    FadeOutVolumeMusic();
#endif

    while (GetAcfName(getname)) {
#ifdef LBA_EDITOR
        if ((ListVarGame[var].Value & (1 << n))
#else
        if ((ListVarGame[var] & (1 << n))
#endif
                AND(strncasecmp(getname, "INTRO", 5))) // on ne rejoue pas l'intro
        {
            if (!FlagFade) {
                if (firsttime) {
                    FadeToBlackAndSamples(PtrPal);
                    firsttime = FALSE;
                } else
                    FadeToBlack(PtrPal);
            }

            FlagFade = TRUE;

            /* (the films seen, by their own names: no other film in a crossing's place -- PlayAcf) */
            AcfExactName = TRUE;
            PlayAcf(getname);
            AcfExactName = FALSE;
            //			if( PlayAcf( getname ) == K_ESC )	break ;
        }

        n++;

        if (n >= 16) {
            var++;
            n = 0;
        }
    }

#if defined(LBA_EDITOR) || defined(CDROM)
    FadeInVolumeMusic();
#endif

    FirstTime = AFF_ALL_FLIP;
}

//---------------------------------------------------------------------------

//extern	void	CopyFrameDoubleXY( U8 *ptrsrc ) ;

/***************************************************************************\
|*									   *|
|*				MAIN					   *|
|*									   *|
\***************************************************************************/

#ifdef USE_MVIDEO_SMACKER
/* Decode one Smacker frame (320×200 source) and nearest-neighbour upscale it
   into a dstW×dstH rectangle whose top-left is destOrigin inside the host
   buffer (Log), with row stride destStride. PlayAcf sizes and positions that
   rectangle once (Video_ComputeCineRect) and pre-clears the framebuffer, so
   this only paints the video rect: everything outside it (letterbox/pillarbox
   bands, sidebars) stays black without a per-frame re-clear.

   Vertical: one divide per destination row picks the source row. Horizontal:
   a Bresenham-style accumulator advances the source column without a divide
   per pixel; this runs every video frame, so the per-pixel divide the
   image-load stretch can afford would be wasteful here. Both axes use the
   floor mapping floor(d*src/dst); at the legacy 2x (dstW=640, dstH=400) that
   duplicates every source pixel/row exactly, byte-identical to the old fixed
   2× loop. */
static void ReadNextVideoFrame(smk smkObject, U8 *destOrigin, U32 destStride, S32 dstW, S32 dstH, U8 **pal) {
    const S32 srcW = 320;
    const S32 srcH = 200;
    U8 *frame = (U8 *)smk_get_video(smkObject);
    *pal = (U8 *)smk_get_palette(smkObject);

    for (S32 dy = 0; dy < dstH; dy++) {
        const S32 srcY = (dy * srcH) / dstH;
        const U8 *sourceRow = frame + srcY * srcW;
        U8 *targetRow = destOrigin + (U32)dy * destStride;
        S32 srcX = 0;
        S32 acc = 0;
        for (S32 dx = 0; dx < dstW; dx++) {
            targetRow[dx] = sourceRow[srcX];
            acc += srcW;
            while (acc >= dstW) {
                acc -= dstW;
                srcX++;
            }
        }
    }
}

/* Where a film's picture goes in Log, for the render size it was worked out
   at. The size can change while the film plays (the `resolution` console verb,
   the race game's window resized: RES_SWITCH.CPP), and a switch makes Log anew,
   so nothing here outlives one: the picture is laid out again for another Log
   too, as the size can be back where it was (upstream PR #971, noctonca's). */
typedef struct {
    U32 screenW, screenH;
    S32 dstW, dstH;
    U8 *origin;
    U8 *log;
} T_FILM_RECT;

/* Cinematic framing: size and place the video rectangle once for a render
   size, then paint the whole Log black so every band outside that rectangle
   (letterbox/pillarbox, sidebars at widths > 640) starts and stays black, and
   the per-frame blit only touches the video rect. The frame is written directly
   into Log at the centred origin with proper Log row-stride; no intermediate
   malloc'd buffer / CopyBlock (which assumes equal src/dst stride and would
   smear at any width > 640).

   VideoFullScreen selects the policy (see Video_ComputeCineRect): 0 = legacy
   centred letterbox (fixed 2x -> 640x400), 1 = scale the 320x200 source up
   uniformly to fill the frame without distortion. Both collapse to the
   identical 640x400 layout at 640x480.

   TRUE when it was laid out (again): the frame showing is then to be drawn. */
static S32 LayOutFilm(T_FILM_RECT *rect) {
    if (rect->log == (U8 *)Log && rect->screenW == ModeDesiredX && rect->screenH == ModeDesiredY)
        return FALSE;

    S32 x0, y0;
    rect->screenW = ModeDesiredX;
    rect->screenH = ModeDesiredY;
    Video_ComputeCineRect((S32)ModeDesiredX, (S32)ModeDesiredY, VideoFullScreen,
                          &rect->dstW, &rect->dstH, &x0, &y0);
    memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
    rect->origin = (U8 *)Log + (size_t)y0 * (size_t)ModeDesiredX + (size_t)x0;
    rect->log = (U8 *)Log;
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);
    return TRUE;
}

/* The film's current frame into Log, and its palette. */
static void DrawFilmFrame(smk smkObject, const T_FILM_RECT *rect, U8 **pal) {
    ReadNextVideoFrame(smkObject, rect->origin, rect->screenW, rect->dstW, rect->dstH, pal);
    if (*pal) {
        // The video is on screen with its own palette; clear FlagBlackPal so
        // the engine state matches (SetBlackPal at entry left it TRUE). The
        // tail FadeToBlack() below early-returns when FlagBlackPal is set, so
        // without this the video would cut, not fade, at its end.
        FlagBlackPal = FALSE;
        PaletteSync(*pal);
    }
}

/* A movie's sound track mixes music, effects and speech, and plays at the
   sound-effect volume scaled by the master volume, as the 1997 code set it for
   Smacker: SmackVolumePan with BoundRegleTrois(0, MasterVolume, 127, SampleVolume). */
static void ApplyVideoVolume(void) {
    const S32 volume = BoundRegleTrois(0, MasterVolume, 127, SampleVolume);
    ChangeVolumeVideoAudio(volume);
    if (VideoLogIsEnabled())
        Log_Info("[VIDEO] volume %d (effects %d, master %d)", (int)volume, (int)SampleVolume, (int)MasterVolume);
}

/* Push current frame's audio for requested tracks; mix if numTracks > 1. Resample to stream rate with duration-correct resampling. */
static void PushCurrentFrameVideoAudio(smk smkObject, const int *tracksToPlay, int numTracks, const U8 *a_d, const unsigned long *a_r, const U8 *a_c, double usf) {
    if (numTracks <= 0)
        return;
    const unsigned long kMaxFrameBytes = 128 * 1024;
    static U8 mixBuf[128 * 1024];
    unsigned long sizeBytes[7];
    const unsigned char *chunk[7];
    int first = tracksToPlay[0];
    unsigned long targetRate = a_r[first];
    if (targetRate == 0)
        return;
    int chans = (a_c[first] >= 2) ? 2 : 1;
    int is16 = (a_d[first] == 16) ? 1 : 0;
    /* Bytes per frame at stream rate (fallback when a frame has no audio) */
    double frameSec = (usf > 0.0) ? (usf / 1e6) : (1.0 / 30.0);
    unsigned long expectedBytes = (unsigned long)((double)targetRate * frameSec * (double)chans * (is16 ? 2.0 : 1.0));
    if (expectedBytes > kMaxFrameBytes)
        expectedBytes = kMaxFrameBytes;

    unsigned long maxSize = 0;
    for (int i = 0; i < numTracks; i++) {
        int t = tracksToPlay[i];
        sizeBytes[i] = smk_get_audio_size(smkObject, (unsigned char)t);
        chunk[i] = smk_get_audio(smkObject, (unsigned char)t);
        if (chunk[i] && sizeBytes[i] > 0) {
            unsigned long srcRate = GetEffectiveTrackRate(t, a_r, a_c, targetRate);
            unsigned long effectiveBytes = (srcRate == targetRate) ? sizeBytes[i] : (unsigned long)((double)sizeBytes[i] * (double)targetRate / (double)srcRate);
            if (effectiveBytes > maxSize)
                maxSize = effectiveBytes;
        }
    }
    /* Use chunk-based size so we push actual data; fall back to expected size if frame is silent */
    if (maxSize == 0)
        maxSize = expectedBytes;
    if (maxSize == 0)
        return;
    if (maxSize > kMaxFrameBytes)
        maxSize = kMaxFrameBytes;

    unsigned long mixSamples = maxSize / (is16 ? 2u : 1u);

    memset(mixBuf, is16 ? 0 : 128, (size_t)maxSize);
    int numAdded = 0;
    for (int i = 0; i < numTracks; i++) {
        if (!chunk[i] || sizeBytes[i] == 0)
            continue;
        ResampleAndAddToMix(GetEffectiveTrackRate(tracksToPlay[i], a_r, a_c, targetRate), targetRate, chunk[i], sizeBytes[i], mixBuf, mixSamples, is16);
        numAdded++;
    }
    /* Scale mix when multiple tracks were added to avoid clipping distortion (grain). Use rounding to reduce ticking from truncation. */
    if (numAdded > 1) {
        int half = numAdded / 2;
        if (is16) {
            short *mix = (short *)mixBuf;
            for (unsigned long j = 0; j < mixSamples; j++) {
                int s = (int)mix[j];
                s = (s + (s >= 0 ? half : -half)) / numAdded;
                if (s > 32767)
                    s = 32767;
                if (s < -32768)
                    s = -32768;
                mix[j] = (short)s;
            }
        } else {
            U8 *mix = mixBuf;
            for (unsigned long j = 0; j < mixSamples; j++) {
                int s = (int)(mix[j]) - 128;
                s = (s + (s >= 0 ? half : -half)) / numAdded + 128;
                if (s < 0)
                    s = 0;
                if (s > 255)
                    s = 255;
                mix[j] = (U8)s;
            }
        }
    }
    PushVideoAudio(mixBuf, (U32)maxSize);
}
/* ---- A film in a file of its own, MPEG-1 (FILM_FILE.H): true colour, any size. Its picture is painted over the whole of the window's
   frame as it is presented (SetFramePainter), on every renderer; Log stays black under it. ---- */

static struct {
    U32 *pixels; /* the picture at the size it is shown, dstW x dstH */
    size_t room;
    U32 screenW, screenH; /* the render size it was laid out for */
    S32 x0, y0, dstW, dstH;
    double cutX, cutY;
} s_film;

/* The frame: the picture where it was laid out, black round it. The palette is the fade's (FadeToBlack): white's level is how much of
   the picture's light is left. */
static void PaintFilm(U32 *frame, U32 pitch, U32 width, U32 height, const U8 *palette_rgb) {
    const U32 light = palette_rgb ? palette_rgb[255 * 3] : 255;
    const S32 there = s_film.pixels && width == s_film.screenW && height == s_film.screenH;
    for (U32 y = 0; y < height; y++) {
        U32 *row = (U32 *)((U8 *)frame + (size_t)y * pitch);
        const S32 line = (S32)y - s_film.y0;
        if (!there || line < 0 || line >= s_film.dstH || light == 0) {
            for (U32 x = 0; x < width; x++)
                row[x] = 0xFF000000u;
            continue;
        }
        const U32 *from = s_film.pixels + (size_t)line * s_film.dstW;
        U32 *to = row + s_film.x0;
        for (S32 x = 0; x < s_film.x0; x++)
            row[x] = 0xFF000000u;
        for (U32 x = (U32)(s_film.x0 + s_film.dstW); x < width; x++)
            row[x] = 0xFF000000u;
        if (light >= 255) {
            memcpy(to, from, (size_t)s_film.dstW * sizeof(U32));
            continue;
        }
        for (S32 x = 0; x < s_film.dstW; x++) {
            const U32 c = from[x];
            to[x] = 0xFF000000u | ((((c & 0xFF00FFu) * light) >> 8) & 0xFF00FFu) | ((((c & 0x00FF00u) * light) >> 8) & 0x00FF00u);
        }
    }
}

/* Lay the film out for the render size there is now; TRUE when that is another than before (the picture is then to be drawn again). */
static S32 LayOutFilmFile(const T_FILM *film) {
    if (s_film.pixels && s_film.screenW == ModeDesiredX && s_film.screenH == ModeDesiredY)
        return FALSE;
    s_film.screenW = ModeDesiredX;
    s_film.screenH = ModeDesiredY;
    Video_ComputeFilmRect((S32)ModeDesiredX, (S32)ModeDesiredY, Film_Width(film), Film_Height(film), VideoFullScreen,
                          &s_film.dstW, &s_film.dstH, &s_film.x0, &s_film.y0, &s_film.cutX, &s_film.cutY);
    const size_t need = (size_t)s_film.dstW * (size_t)s_film.dstH;
    if (need > s_film.room) {
        free(s_film.pixels);
        s_film.pixels = (U32 *)malloc(need * sizeof(U32));
        s_film.room = s_film.pixels ? need : 0;
    }
    memset(Log, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
    GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);
    return TRUE;
}

static void DrawFilmFile(const T_FILM_PICTURE *picture) {
    if (!s_film.pixels || !FilmPicture_Draw(picture, s_film.pixels, s_film.dstW, s_film.dstW, s_film.dstH, s_film.cutX, s_film.cutY))
        Log_Error("Film: out of memory for a picture of %dx%d", (int)s_film.dstW, (int)s_film.dstH);
}

static void ShowFilmFile(void) {
    BoxStaticAdd(0, 0, (S32)(ModeDesiredX - 1), (S32)(ModeDesiredY - 1));
    BoxUpdate();
}

/* The sound of the film at <path> in the voices' language, where people speak in it: <NAME>_EN.MP2, _FR and so on beside it (ListLanguage's
   names), music, effects and talk together. The voices' own language, or else LanguageCD's, the recorded one behind it, or else English.
   FALSE: the film has none, or the player chose no voices -- the film's own sound, in which nobody speaks. */
static S32 FilmTalk(const char *path, char *out, U32 size) {
    extern const char *ListLanguage[];
    const size_t len = strlen(path) - 4; /* (less its .MPG) */
    const S32 languages[3] = {VoiceLanguage, LanguageCD, 0};
    if (!FlagSpeak || len + 8 > size)
        return FALSE;
    for (S32 i = 0; i < 3; i++) {
        if (languages[i] < 0 || languages[i] >= NB_LANGUAGES)
            continue;
        snprintf(out, size, "%.*s_%.2s.MP2", (int)len, path, ListLanguage[languages[i]]);
        if (ExistsFileOrDir(out))
            return TRUE;
    }
    return FALSE;
}

/* Play the film at <path> to its end, or till the player stops it. What is on the screen before and after is PlayAcf's contract. */
static void PlayFilmFile(const char *name, const char *path) {
    char talk[ADELINE_MAX_PATH];
    const S32 spoken = FilmTalk(path, talk, sizeof(talk));
    T_FILM *film = Film_Open(path, spoken ? talk : NULL);
    if (!film) {
        Log_Warn("[VIDEO] PlayAcf: '%s' can't be read from %s: skipped", name, path);
        return;
    }
    StopMusic();
    HQ_PauseSamples();

    SetBlackPal();
    BoxReset();
    Cls();
    BoxUpdate();
    InitWaitNoKey();
    InitWaitNoInput(I_JOY | I_FIRE | I_MENUS);

    S32 opaque[4];
    GpuRenderer_GetOverlayOpaqueRect(&opaque[0], &opaque[1], &opaque[2], &opaque[3]);
    const S32 wholeOpaque = opaque[0] <= 0 && opaque[1] <= 0 && opaque[2] >= (S32)ModeDesiredX - 1 && opaque[3] >= (S32)ModeDesiredY - 1;

    /* (the palette a film leaves to the fades: PaintFilm) */
    U8 white[768];
    memset(white, 255, sizeof(white));
    white[0] = white[1] = white[2] = 0;
    memset(&s_film, 0, sizeof(s_film));
    LayOutFilmFile(film);
    SetFramePainter(PaintFilm);

    const double rate = Film_Rate(film);
    const S32 soundRate = Film_SoundRate(film);
    S32 sound = soundRate > 0 && StartVideoAudio(soundRate, 2, TRUE);
    if (sound)
        ApplyVideoVolume();
    S32 soundLeft = sound; /* there is more of it to read */
    double soundTo = 0.0;  /* read as far as this, in seconds of the film */
    if (VideoLogIsEnabled())
        Log_Info("[VIDEO] PlayAcf: playing '%s', %dx%d, %.2f pictures a second, sound %d%s%s, from %s", name, (int)Film_Width(film),
                 (int)Film_Height(film), rate, (int)soundRate, spoken ? " out of " : "", spoken ? talk : "", path);

    U32 start = 0, freezeStart = 0;
    S32 frozen = FALSE, everFocused = FALSE, stop = FALSE;
    U32 late = 0;
    T_FILM_PICTURE picture;
    for (U32 n = 0; !stop && Film_NextPicture(film, &picture); n++) {
        /* (the sound a second and a half ahead of the picture, before it starts and all along) */
        while (soundLeft && soundTo < n / rate + 1.5) {
            static S16 pairs[FILM_SOUND_PAIRS * 2];
            soundLeft = Film_NextSound(film, pairs);
            if (soundLeft) {
                PushVideoAudio(pairs, (U32)sizeof(pairs));
                soundTo += (double)FILM_SOUND_PAIRS / soundRate;
            }
        }
        const U32 nextDue = (U32)((n + 1) * 1000.0 / rate);
        /* A picture already past its time is not drawn: the film keeps up with its sound on a slow machine. */
        const S32 skipped = n > 0 && Timer_ClockSource() - start >= nextDue && !s_video_capture_path[0];
        if (skipped) {
            late++;
        } else {
            LayOutFilmFile(film);
            DrawFilmFile(&picture);
            if (n == 0) {
                /* (FadeToBlack at the end needs to know a picture is showing: SetBlackPal above left FlagBlackPal set) */
                FlagBlackPal = FALSE;
                PaletteSync(white);
            }
            ShowFilmFile();
        }
        if (s_video_capture_path[0] && n >= 25u) {
            if (U32 *shown = PaintedFrame()) {
                SavePNGRGB(s_video_capture_path, shown, (S32)ModeDesiredX, (S32)ModeDesiredY);
                free(shown);
            }
            s_video_capture_path[0] = '\0';
            break;
        }
        if (n == 0) {
            if (sound)
                ResumeVideoAudio();
            start = Timer_ClockSource();
        }
        for (;;) {
            MyGetInput();
            ManageTime();
            if (MyKey == K_ESC || (Input & I_MENUS)) {
                stop = TRUE;
                break;
            }
            /* (the render size changed: the picture showing, at the new one) */
            Res_ApplyWindowFit();
            if (LayOutFilmFile(film)) {
                DrawFilmFile(&picture);
                ShowFilmFile();
            }
            if (AppActive)
                everFocused = TRUE;
            /* Held while the console is open or the window is in the background, as PlayAcf holds the game's own films: its schedule moved
               on by as long. */
            if (Console_IsOpen() || (everFocused && FocusPause_Stopped())) {
                if (!frozen) {
                    if (sound)
                        PauseVideoAudio();
                    freezeStart = Timer_ClockSource();
                    frozen = TRUE;
                }
                ShowFilmFile();
                continue;
            }
            if (frozen) {
                start += Timer_ClockSource() - freezeStart;
                if (sound) {
                    ApplyVideoVolume(); /* (a volume written in the console meanwhile) */
                    ResumeVideoAudio();
                }
                frozen = FALSE;
            }
            if (Timer_ClockSource() - start >= nextDue)
                break;
            /* (a pinned clock moves only by the steps minted here: PlayAcf's own loop) */
            if (Timer_FixedDtActive())
                Timer_FixedDtPumpPolled();
            else
                g_platform.system.delay_ms(1);
        }
    }
    if (late > 0)
        Log_Info("[VIDEO] '%s': %u pictures not shown, past their time", name, (unsigned)late);
    StopVideoAudio();
    Film_Close(film);

    /* The picture out to black, and the screen left black (PlayAcf's contract). */
    FadeToBlack(white);
    SetFramePainter(NULL);
    free(s_film.pixels);
    memset(&s_film, 0, sizeof(s_film));
    Cls();
    BoxStaticFullflip();
    SetBlackPal();
    if (wholeOpaque)
        GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);
    else
        GpuRenderer_SetOverlayOpaqueRect(opaque[0], opaque[1], opaque[2], opaque[3]);
    FirstTime = AFF_ALL_FLIP;
    HQ_ResumeSamples();
    InitWaitNoKey();
    InitWaitNoInput(I_MENUS);
}
#endif

//---------------------------------------------------------------------------

static int s_playacf_playing = 0;

S32 Acf_IsPlaying(void) {
    return s_playacf_playing;
}

S32 PlayAcf(const char *name) {
    if (Control_IsVerbose())
        fprintf(stderr, "[control] modal: PlayAcf '%s' -- cutscene, blocks --exit\n", name);
#ifdef USE_MVIDEO_SMACKER
    {
        if (s_playacf_playing) {
            /* Re-entry guard: avoid same video starting repeatedly (e.g. track/life script every frame). */
            return 0;
        }
        s_playacf_playing = 1;

        /* (a ferry crossing's film: one of the ferry's own in its place, its departure film left out -- RACEMOD.CPP RaceMod_FerryFilm) */
        if (!AcfExactName) {
            extern const char *RaceMod_FerryFilm(const char *name);
            extern const char *RaceMod_StoryFilm(const char *name);
            const char *own = RaceMod_FerryFilm(name);
            if (own == name)
                own = RaceMod_StoryFilm(name); /* (another of the story's own in its place) */
            /* (none: the game's film left out, counted as seen all the same) */
            if (own == NULL) {
                const S32 asked = GetNumAcf(name);
                if (asked >= 0)
                    ListVarGame[FLAG_ACF + (asked / 16)] |= (S16)(1 << (asked & 15));
                s_playacf_playing = 0;
                return 0;
            }
            if (own != name) {
                /* (the game's film counts as seen, as its scripts and the films' replay expect) */
                const S32 asked = GetNumAcf(name);
                if (asked >= 0)
                    ListVarGame[FLAG_ACF + (asked / 16)] |= (S16)(1 << (asked & 15));
                name = own;
            }
        }

        S32 n = GetNumAcf(name);
        /* (a name the bank's list doesn't have: a film in a file of its own, Acf_LooseFilm) */
        char loosePath[ADELINE_MAX_PATH];
        loosePath[0] = '\0';
        if (n == -1 AND !Acf_LooseFilm(name, loosePath, ADELINE_MAX_PATH)) {
            loosePath[0] = '\0';
            if (VideoLogIsEnabled())
                Log_Info("[VIDEO] PlayAcf: video name '%s' not found in ACF list", name);
            s_playacf_playing = 0;
            return 0;
        }

        if (n >= 0)
            ListVarGame[FLAG_ACF + (n / 16)] |= (S16)(1 << (n & 15));

        /* (the movie bank on the LBA2 CD: put in since the game started, perhaps) */
        if (!loosePath[0] AND !PathAcf[0] AND AcfOnDisc AND Acf_FindOnDisc(PathAcf, ADELINE_MAX_PATH))
            Log_Info("[VIDEO] the cinematics read from the LBA2 CD, %s", PathAcf);
        if (!loosePath[0] AND !PathAcf[0]) {
            /* No movie bank installed (InitAcf() leaves the path empty when
               there is no video/). The flag above is already set, so scripts
               see the cutscene the way they would one the player skipped. */
            if (VideoLogIsEnabled())
                Log_Info("[VIDEO] PlayAcf: no movie bank, skipping '%s'", name);
            s_playacf_playing = 0;
            return 0;
        }

        const size_t pathLen = strlen(loosePath);
        if (pathLen > 4 && !strcasecmp(loosePath + pathLen - 4, ".MPG")) {
            PlayFilmFile(name, loosePath);
            s_playacf_playing = 0;
            return MyKey;
        }

        StopMusic();
        HQ_PauseSamples();

        smk smkObject = loosePath[0] ? Video_OpenFile(loosePath) : Video_OpenSource(PathAcf, n);
        if (!smkObject AND loosePath[0]) {
            /* (a film file that can't be read: skipped, the game goes on) */
            Log_Warn("[VIDEO] PlayAcf: '%s' can't be read from %s: skipped", name, loosePath);
            HQ_ResumeSamples();
            s_playacf_playing = 0;
            return 0;
        }
        if (!smkObject AND AcfOnDisc) {
            /* (the CD taken out, or another in the drive: skipped, as with no movie bank, and looked for again next time) */
            Log_Warn("[VIDEO] PlayAcf: '%s' can't be read from %s (the LBA2 CD taken out?): skipped", name, PathAcf);
            PathAcf[0] = '\0';
            HQ_ResumeSamples();
            s_playacf_playing = 0;
            return 0;
        }
        if (!smkObject) {
            if (VideoLogIsEnabled())
                Log_Info("[VIDEO] PlayAcf: video source failed for index %d", (int)n);
            TheEnd(PROGRAM_OK, MessageNoCD);
        }

        SetBlackPal();
        BoxReset();
        Cls();
        BoxUpdate();
        InitWaitNoKey();
        InitWaitNoInput(I_JOY | I_FIRE | I_MENUS);

        /* (OpenGL: the film is the 2D layer, Log, whole -- and that layer's palette index 0 is see-through over the GPU's 3D picture
           during play: the black bands round the film and its own darkest pixels showed the scene the film started over, coloured
           through the film's palette, its road's perspective a skewed shape -- the user, 2026-11-26, "Watching a cutscene with OpenGL
           turned on looks terrible". Opaque over the whole window while it plays, as the holomap is; what a menu had pinned put back.) */
        S32 filmOpaque[4];
        GpuRenderer_GetOverlayOpaqueRect(&filmOpaque[0], &filmOpaque[1], &filmOpaque[2], &filmOpaque[3]);
        const S32 wholeOpaque = filmOpaque[0] <= 0 && filmOpaque[1] <= 0 && filmOpaque[2] >= (S32)ModeDesiredX - 1 && filmOpaque[3] >= (S32)ModeDesiredY - 1;
        GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);

        unsigned long w = 0, h = 0;
        unsigned long f = 0;
        double usf = 0.0;
        smk_info_all(smkObject, NULL, &f, &usf);
        smk_info_video(smkObject, &w, &h, NULL);
        if (w != 320 || h != 200) {
            smk_close(smkObject);
            TheEnd(PROGRAM_FAIL, "Unsupported video format (320x200 only)");
        }

        U8 a_t = 0, a_c[7] = {0}, a_d[7] = {0};
        unsigned long a_r[7] = {0};
        smk_info_audio(smkObject, &a_t, a_c, a_d, a_r);

        S32 smackflags = SMK_AUDIO_TRACK_0;
        /* .smk uses track 0 = music, tracks 1/2/3 = FR/DE/EN voice; we mix all requested tracks into one stream so intro has both music and voice.
           Tracks 4/5/6 = SP/IT/PO, the languages LBA2 was not voiced in: a film of our own has them, and one without the voices' own
           track (retail's INTRO) speaks LanguageCD's, the recorded language behind it. */
        static const S32 voiceTrack[NB_LANGUAGES] = {3, 1, 2, 4, 5, 6}; // in TabLanguage's order
        S32 voice = VoiceLanguage;
        if (!strncasecmp(name, "INTRO", 5) && FlagSpeak) {
            if (voice < 0 || voice >= NB_LANGUAGES || !(a_t & (1 << voiceTrack[voice])))
                voice = (LanguageCD >= 0 && LanguageCD < NB_LANGUAGES) ? LanguageCD : 0;
            smackflags |= 1 << voiceTrack[voice];
        }

        int tracksToPlay[7];
        int numTracks = 0;
        for (int i = 0; i < 7; i++) {
            if ((a_t & (1 << i)) && (smackflags & (1 << i)))
                tracksToPlay[numTracks++] = i;
        }
        if (numTracks > 0) {
            int first = tracksToPlay[0];
            S32 chans = (a_c[first] >= 2) ? 2 : 1;
            S32 is16 = (a_d[first] == 16) ? 1 : 0;
            if (!StartVideoAudio((S32)(U32)a_r[first], chans, is16)) {
                /* non-fatal: continue without video audio */
                numTracks = 0;
            } else {
                ApplyVideoVolume();
            }
        }

        if (VideoLogIsEnabled()) {
            if (!strncasecmp(name, "INTRO", 5) && numTracks > 0) {
                if (numTracks > 1) {
                    Log_Info("[VIDEO] PlayAcf: playing '%s' index %d from %s (LanguageCD=%d, voice=%s track %d)",
                             name, (int)n, PathAcf, LanguageCD, GetLanguageName(voice), tracksToPlay[1]);
                } else {
                    Log_Info("[VIDEO] PlayAcf: playing '%s' index %d from %s (LanguageCD=%d, voice=off)",
                             name, (int)n, PathAcf, LanguageCD);
                }
            } else {
                Log_Info("[VIDEO] PlayAcf: playing '%s' index %d from %s", name, (int)n, loosePath[0] ? loosePath : PathAcf);
            }
        }

        smk_enable_all(smkObject, SMK_VIDEO_TRACK | a_t);
        bool decodeOk = smk_first(smkObject) != SMK_ERROR;

        /* Frame interval in ms from file (usf = microseconds per frame) for accurate pacing */
        U32 frameMs = (U32)(usf / 1000.0);
        if (frameMs == 0)
            frameMs = 67; /* ~15 fps */

        /* Pre-fill audio buffer before starting playback (like lba2-classic-ida's SoLoud deque).
     * Stream is created paused; we fill it then resume so the device never underruns.
     * Formula: ~2s for long videos (60+ fps), ~1s for medium (30+), ~0.5s for short; avoids
     * underrun at start while not delaying playback too much on brief clips. */
        unsigned long prebufFrames = 0;
        if (decodeOk && numTracks > 0 && f > 8u) {
            prebufFrames = (f > 60u) ? 30u : (f > 30u) ? 25u
                                         : (f > 15u)   ? 15u
                                                       : (unsigned long)(f / 2);
            if (prebufFrames > f)
                prebufFrames = f;
            for (unsigned long p = 0; p < prebufFrames; p++) {
                PushCurrentFrameVideoAudio(smkObject, tracksToPlay, numTracks, a_d, a_r, a_c, usf);
                if (smk_next(smkObject) == SMK_ERROR) {
                    decodeOk = false;
                    break;
                }
            }
            if (decodeOk)
                decodeOk = smk_first(smkObject) != SMK_ERROR;
            if (decodeOk)
                ResumeVideoAudio();
        } else if (decodeOk && numTracks > 0) {
            ResumeVideoAudio();
        }

        T_FILM_RECT rect = {0, 0, 0, 0, NULL, NULL};
        LayOutFilm(&rect);

        U8 *pal = NULL;
        U32 videoStartTicks = 0;
        int videoFrozen = 0; // console open or focus lost -> hold the frame
        int everFocused = 0; // set once the window is focused; a never-focused run
                             // (e.g. a headless capture) then never freezes
        U32 freezeStart = 0; // clock reading when the freeze began
        if (!decodeOk) {
            Log_Error("Video '%s': unable to read initial frames", name);
            if (AcfOnDisc)
                PathAcf[0] = '\0';
            goto fin_play;
        }
        for (unsigned long c = 0; c < f; c++) {
            /* Push this frame's audio (skip for c < prebufFrames, already in stream from pre-fill) */
            if (numTracks > 0 && c >= prebufFrames) {
                PushCurrentFrameVideoAudio(smkObject, tracksToPlay, numTracks, a_d, a_r, a_c, usf);
            }

            LayOutFilm(&rect);
            DrawFilmFrame(smkObject, &rect, &pal);

            /* Harness one-shot capture — saves a composited frame past the
               cinematic's initial fade-in (frame 0 is uniformly black for the
               INTRO smk; we pick a later frame so the golden is meaningful
               regardless of whether audio init / pre-fill is enabled). The PNG is
               written here from Log, so the fade-to-black at fin_play doesn't
               affect it. */
            if (s_video_capture_path[0] && c >= 25u) {
                SavePNG(s_video_capture_path, Log, (S32)ModeDesiredX,
                        (S32)ModeDesiredY, pal ? pal : PtrPal);
                s_video_capture_path[0] = '\0';
                goto fin_play;
            }
            BoxStaticAdd(0, 0, (S32)(ModeDesiredX - 1), (S32)(ModeDesiredY - 1));
            BoxUpdate();

            /* Pace each frame against whatever clock is timing this run
               (Timer_ClockSource): the host clock in an ordinary session, and the
               pinned virtual clock under --fixed-dt or a session recording. An
               ordinary session reads g_platform.system.ticks_ms either way and is unchanged.

               Under a pinned clock the distinction is what makes a video replay. This
               wait polls input every iteration, so how long it runs decides how much
               of a recorded input stream the video consumes, and it is also the only
               thing moving the clock across the video. Measured against the wall,
               neither is the same twice: the same session recorded twice held 888
               ticks over 35328 polls and 859 over 35264, and each replay diverged on
               the tick the video started with 1.8 and 1.3 seconds of clock drift.
               Measured against the pinned clock both are arithmetic. */
            if (c == 0)
                videoStartTicks = Timer_ClockSource();
            U32 now = Timer_ClockSource();
            U32 nextAt = videoStartTicks + (c + 1) * frameMs;
            for (;;) {
                MyGetInput();
                ManageTime();
                if (MyKey == K_ESC || (Input & I_MENUS))
                    goto fin_play;
                /* The render size changed, by the present just made (a switch asked
                   for in the console waits for one) or by the window now: Log is a
                   new one, so the frame showing is drawn into it, at its size. */
                Res_ApplyWindowFit();
                if (LayOutFilm(&rect)) {
                    if (VideoLogIsEnabled())
                        Log_Info("[VIDEO] laid out again for %ux%u", (unsigned)rect.screenW, (unsigned)rect.screenH);
                    DrawFilmFrame(smkObject, &rect, &pal);
                    BoxStaticAdd(0, 0, (S32)(ModeDesiredX - 1), (S32)(ModeDesiredY - 1));
                    BoxUpdate();
                }
                if (AppActive)
                    everFocused = 1;
                /* Freeze the cinematic while the console is open or the window has
                   lost focus and the player has the game pause there (only once it was
                   focused: a never-focused window such as a headless capture keeps
                   playing rather than freezing at frame 0). Hold the current frame and
                   pause its audio. The frame schedule
                   is a deadline on a clock that keeps running while the frame is
                   held, so re-base it on resume, otherwise playback fast-forwards to
                   catch up and the (paused, then resumed) audio lags the video. */
                if (Console_IsOpen() || (everFocused && FocusPause_Stopped())) {
                    if (!videoFrozen) {
                        if (numTracks > 0)
                            PauseVideoAudio();
                        if (VideoLogIsEnabled())
                            Log_Info("[VIDEO] frozen (console open or unfocused)");
                        freezeStart = Timer_ClockSource();
                        videoFrozen = 1;
                    }
                    BoxStaticAdd(0, 0, (S32)(ModeDesiredX - 1), (S32)(ModeDesiredY - 1));
                    BoxUpdate();
                    continue;
                }
                if (videoFrozen) {
                    U32 pausedMs = Timer_ClockSource() - freezeStart;
                    videoStartTicks += pausedMs; // shift the whole schedule forward
                    nextAt += pausedMs;
                    if (numTracks > 0) {
                        /* A volume written in the console while the movie was frozen. */
                        ApplyVideoVolume();
                        ResumeVideoAudio();
                    }
                    if (VideoLogIsEnabled())
                        Log_Info("[VIDEO] resumed (rebased +%u ms)", (unsigned)pausedMs);
                    videoFrozen = 0;
                }
                now = Timer_ClockSource();
                if (now >= nextAt)
                    break;
                /* Nothing else moves a pinned clock in here: the tick advance is in
                   MainLoop, which this loop is not, and the frame was presented before
                   the wait rather than inside it. So the wait mints the step it is
                   waiting out, or the deadline above never arrives. The polled form,
                   because this loop takes a fresh reading every iteration; the other
                   one would mint a second step and sleep out the real time it stands
                   for (LIB386/H/SYSTEM/TIMER.H).

                   The sleep is the alternative rather than a companion. It is what
                   makes an unpinned wait cheap; under a pinned clock the pacing funnel
                   already decides whether a minted step costs wall time (a player's
                   recording pays for it, a batch replay does not), so sleeping here
                   would charge for the same step twice. */
                if (Timer_FixedDtActive())
                    Timer_FixedDtPumpPolled();
                else
                    g_platform.system.delay_ms(1); /* avoid busy-spin, re-check input each time */
            }

            if (smk_next(smkObject) == SMK_ERROR) {
                Log_Error("Video '%s': unable to read frame %lu", name, c + 1);
                if (AcfOnDisc)
                    PathAcf[0] = '\0'; /* (the CD taken out mid-film: looked for again before the next one) */
                goto fin_play;
            }
        }

    fin_play:
        StopVideoAudio();

        /* `pal` points into the smk struct (smk_get_palette returns an inline member),
           so copy it out before smk_close frees that struct -- FadeToBlack below reads
           all 768 bytes. Fall back to PtrPal if the first frame never decoded. */
        U8 lastFramePal[768];
        memcpy(lastFramePal, pal ? pal : PtrPal, sizeof(lastFramePal));

        smk_close(smkObject);

        /* Original contract: fade the video out to black and leave the screen black,
           so the scene load stays hidden and the caller's fade-in (FlagFade) reveals
           the next scene. The port used to restore the pre-video scene bright here
           ("so we don't leave a black screen"), which un-blacked the screen under
           every LM_PLAY_ACF / TM_PLAY_ACF / menu-FMV caller and flashed the scene one
           frame before the fade-in (#404). */
        FadeToBlack(lastFramePal);
        Cls();
        BoxStaticFullflip();
        SetBlackPal();

        if (wholeOpaque)
            GpuRenderer_SetOverlayOpaqueRect(0, 0, (S32)ModeDesiredX, (S32)ModeDesiredY);
        else
            GpuRenderer_SetOverlayOpaqueRect(filmOpaque[0], filmOpaque[1], filmOpaque[2], filmOpaque[3]);
        FirstTime = AFF_ALL_FLIP;

        HQ_ResumeSamples();
        InitWaitNoKey();
        InitWaitNoInput(I_MENUS);
        s_playacf_playing = 0;
        return MyKey;
    }
#else
    fprintf(stderr, "PlayAcf: '%s' skipped (video backend is null; build with -DMVIDEO_BACKEND=smacker for video)\n", name);
    return 0;
#endif
}

//---------------------------------------------------------------------------

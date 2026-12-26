#pragma once

#include <SYSTEM/ADELINE_TYPES.H>
#include <SYSTEM/LIMITS.H>
#include <PLATFORM/PLATFORM.H>

// -----------------------------------------------------------------------------
#ifdef __cplusplus
extern "C" {
#endif

// --- Public state ------------------------------------------------------------
extern void *Phys;
extern U32 ModeResX;                          ///< X resolution for Phys
extern U32 ModeResY;                          ///< Y resolution for Phys
extern U32 TabOffPhysLine[ADELINE_MAX_Y_RES]; ///< Line offsets for Phys

// --- Initialization ----------------------------------------------------------
bool InitVideo();
void EndVideo();

// --- Interface ---------------------------------------------------------------
bool CreateVideoSurface(U32 resX, U32 resY);

/** Free the Phys buffer and palette without taking the platform video
 *  subsystem down — paired with CreateVideoSurface for the runtime resolution
 *  switcher (docs/RUNTIME_RESOLUTION.md). EndVideo() is still the lifetime
 *  teardown called from EndAdeline. */
void DestroyVideoSurface();

/** Resize the Phys buffer in place (free + re-malloc at newW * newH) and
 *  recompute TabOffPhysLine. Palette stays. Used by the runtime resolution
 *  switcher; pairs with WINDOW.H ResizeWindowSurface. Returns true on
 *  success. */
bool ResizeVideoSurface(U32 newW, U32 newH);
U32 VideoSurfacePitch();
void LockVideoSurface();
void UnlockVideoSurface();
void WaitVideoSync();
void SetVideoPalette(const U8 src[], S32 startIdx, S32 count);
void SetVideoPaletteCol(S32 colorIdx, U8 r, U8 g, U8 b);
void SetVideoPaletteSync(const U8 src[]);
void CopyVideoArea(void *dst, const void *src, const U32 tabOffDst[],
                   const T_BOX *area);

/** The present shows the whole of Log, so a destination prepared in Log ahead
 *  of a zoom shows round the zoom's rectangle. Between KeepShownFrame(TRUE) and
 *  (FALSE) each present leaves its picture in Phys, and CopyShownFrame puts the
 *  one last shown back in `dst` (a screen of ModeDesiredX * ModeDesiredY) for
 *  the rectangle to grow over. The holomap's island zoom uses them. */
void KeepShownFrame(S32 on);
void CopyShownFrame(void *dst);

void HandleEventsVideo(const PlatformEvent *event);

/** Optional overlay: called after Log→ARGB conversion, before present. pitch = row stride in bytes; palette_rgb = 256*3 bytes (R,G,B per entry). */
typedef void (*PrePresentFn)(U32 *frameBuffer, U32 pitch, U32 width, U32 height, const U8 *palette_rgb);
void SetPrePresentCallback(PrePresentFn fn);

/** Paints the whole frame itself, in true colour, in Log's place: a film's picture (SOURCES/PLAYACF.CPP). The console and the other
 *  overlays draw on top as ever. It gets the palette the frame is shown with, which a film leaves to the fades (FadeToBlack): all
 *  white but for index 0, so any colour's level is how far the fade has gone. NULL: Log is the picture again. */
void SetFramePainter(PrePresentFn fn);
/** The painter's frame as a screenshot takes it, 0x00RRGGBB, ModeDesiredX x ModeDesiredY; the caller frees it. NULL with no painter. */
U32 *PaintedFrame(void);

/** Optional overlay rendered after the main pre-present callback. Used by the
 *  touch virtual gamepad overlay on Android so it draws on top of the console
 *  overlay. Same signature as PrePresentFn. */
void SetOverlayPrePresentCallback(PrePresentFn fn);

/** TRUE when this pre-present callback will read or write the ARGB frame
 *  buffer this frame (console open, PPM screenshot pending, touch overlay
 *  up). When every registered query returns FALSE and a GPU backend owns the
 *  present, PresentFrame skips the CPU Log→ARGB conversion and hands Log's
 *  palette indices straight to the renderer (R8 present). Control_ServiceListen
 *  ignores the buffer and needs no query. Unregistered queries count as FALSE. */
typedef S32 (*PrePresentNeedsArgbFn)(void);
void SetPrePresentNeedsArgb(PrePresentNeedsArgbFn fn);
void SetOverlayPrePresentNeedsArgb(PrePresentNeedsArgbFn fn);

/** Optional timing taps around the present path (palette LUT scan + texture upload + GL submit + vsync wait).
    Both callbacks must be set together (or both NULL); called at most once per UnlockVideoSurface. */
typedef void (*PresentTimingFn)(void);
void SetPresentTimingCallbacks(PresentTimingFn begin, PresentTimingFn end);

/** Optional hook called once per actual present, strictly before PresentFrame()
 *  takes any texture lock -- before SetPresentTimingCallbacks' own `begin`, let
 *  alone PrePresentFn (which runs deep inside PresentFrame, after the lock is
 *  already held). The right place for anything that must run outside that lock
 *  window: SOURCES/CONSOLE/CONSOLE_CMD.CPP's deferred resolution-switch handling
 *  (Console_ApplyPendingResSwitch) is the motivating, and so far only, use. */
void SetPreFrameCallback(PresentTimingFn fn);

// -----------------------------------------------------------------------------
#define Palette(Pal) SetVideoPalette(Pal, 0, 256)
#define PalOne(col, r, g, b) SetVideoPaletteCol(col, r, g, b)

// =============================================================================
#ifdef __cplusplus
}
#endif

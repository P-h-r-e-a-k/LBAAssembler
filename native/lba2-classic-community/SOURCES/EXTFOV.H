#ifndef EXTFOV_H
#define EXTFOV_H

#include <SYSTEM/ADELINE_TYPES.H>

/* The exterior view at any framebuffer height.
 *
 * The exterior projection has one focal, ChampX / ChampZ = 600 (3DEXT/VAR_EXT.CPP),
 * at every resolution, so a pixel covers the same piece of the world at 1080
 * lines as at 480, and a taller frame shows more world rather than more detail:
 * at 1920x1080 the view is 116 by 84 degrees against the original's 56 by 44,
 * the extra height spent on sky and distant cube edges, and the hero a smaller
 * part of the frame.
 *
 * ExteriorFov keeps the original's vertical view instead. On, the focal follows
 * the height, 600 * h / 480, so the frame shows the 1997 height of world and
 * only the width grows with the aspect ratio; detail grows with the resolution,
 * 2.25 times at 1080 lines. The near clip, moved in with the height so the
 * ground a taller frustum reached was not culled, is back at CLIP_NEAR with it,
 * the Auto camera's recompose for tall frames (cam_hd) reads the height of world
 * shown, 480 lines of it, and stands down, and the classic camera's off-screen
 * margins and the sprites' hot spots, in 1997 pixels, follow the focal. Off by
 * default: off is byte-identical to the engine without the setting. At 480 lines
 * it changes nothing either way.
 *
 * Not in the race-track mode's car: its cameras are composed for the fixed focal
 * (RaceMod_KeepsView), so the view goes back to it as Twinsen gets in and to the
 * setting's once he is out and the race's own end is over.
 *
 * The original reads what is on screen (the lightning spell strikes the enemies
 * drawn, a life script tests a drawn actor, the classic camera snaps on the
 * hero's projected position), so the view is game state at any height but 480,
 * with the setting as without it. Sprites follow the focal like the geometry
 * around them (CalculeScaleFactorSprite in EXTFUNC.CPP); particle dots, rain and
 * snow, text and the HUD, drawn in pixels, stay as they are. */

#define EXTFOV_BASE_H 480

/* 0: the fixed focal. 1: the focal follows the height; the vertical view is the original's. */
extern S32 ExteriorFov;

/* The arithmetic, over plain values and free of engine state, so the host test
 * in tests/extfov covers it without booting anything. */

/* The focal for a frame h lines tall. */
static inline S32 ExtFov_Focal(S32 lock, S32 focal, S32 h) {
    return lock ? focal * h / EXTFOV_BASE_H : focal;
}

/* The near clip for a frame h lines tall. Without the lock a taller frustum
 * reaches the ground nearer the camera, and the terrain culls whole cells within
 * the near plane (MaskVisible in 3DEXT/TERRAIN.CPP), so the plane moves in with
 * the height to stay where it was on screen; with the lock the frustum is the
 * original's and so is the plane. Exact at 480 and below either way. */
static inline S32 ExtFov_NearClip(S32 lock, S32 clipNear, S32 h) {
    if (lock || h <= EXTFOV_BASE_H)
        return clipNear;
    return clipNear * EXTFOV_BASE_H / h;
}

/* The height of world a frame h lines tall shows, in the original's lines: what
 * the Auto camera composes for. */
static inline S32 ExtFov_ViewHeight(S32 lock, S32 h) {
    return lock ? EXTFOV_BASE_H : h;
}

/* px, a distance in 1997 pixels, in this frame's pixels: under the lock a world
 * distance spans h / 480 times as many of them. */
static inline S32 ExtFov_Pixels(S32 lock, S32 px, S32 h) {
    return lock ? px * h / EXTFOV_BASE_H : px;
}

/* The same for the live framebuffer. ExtFov_FocalNow is Init3DExtView's: it notes
 * the view it is asked for as the one set. */
extern S32 ExtFov_FocalNow(S32 focal);
extern S32 ExtFov_NearClipNow(S32 clipNear);
extern S32 ExtFov_ViewHeightNow(void);

/* A pixel distance of the exterior's picture (the classic camera's margins, a
 * sprite's hot spot) in this frame's pixels. */
extern S32 ExtFov_PixelsNow(S32 px);

/* Whether the view last set is not the one wanted now: the setting changed, or
 * Twinsen got into the race game's car or out of it. */
extern S32 ExtFov_Stale(void);

/* The projection set again when it is stale, once per MainLoop frame before the
 * scene is drawn, outside any modal that owns the projection for its own 3D, and
 * the frame redrawn on it. In an interior the change waits for the next exterior,
 * which reads the setting on entry. Defined in EXTFUNC.CPP beside Init3DExtView. */
extern void ExtFov_ApplyPending(void);

#endif /* EXTFOV_H */

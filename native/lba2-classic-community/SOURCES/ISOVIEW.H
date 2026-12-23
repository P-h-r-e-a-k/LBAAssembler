#ifndef ISOVIEW_H
#define ISOVIEW_H

#include <SYSTEM/ADELINE_TYPES.H>

/* The interior view at any framebuffer height.
 *
 * An interior is drawn at one pixel scale at every resolution: a brick is 48
 * pixels wide at 480 lines and at 1080, so a taller frame shows more of the
 * room, and more black around it, rather than a larger room. InteriorView keeps
 * the original's view instead: the iso view is scaled by h / 480 (IsoScale,
 * CAMERA.H), so the frame shows the 1997 height of room. 3D models are drawn at
 * the new size with the detail it gives; bricks and sprites are the 1997 pixel
 * art, stretched.
 *
 *   0  the 1997 pixel scale (a taller frame shows more room), the default
 *   1  scale by h / 480, the 1997 view at any height
 *   2  scale by whole steps of 480 lines (2 at 1080), each 1997 pixel a square
 *      of whole pixels, the view a little wider than 1997's
 *
 * The software room, which the GPU renderers show too while GpuScene is off (the
 * default). Under GpuScene the room is drawn by the GPU, which does not take the
 * scale, and the view stays at the 1997 scale. So it does in the race-track mode's
 * car driven indoors, as the exterior view does (EXTFOV.H). At 480 lines and below
 * every value is the original. */

#define ISOVIEW_BASE_H 480

extern S32 InteriorView;

/* The arithmetic, over plain values, for the host test. The scale for a frame
 * h lines tall, in ISO_SCALE_ONE units (256 = 1.0). */
static inline S32 IsoView_Scale(S32 mode, S32 h) {
    if (h <= ISOVIEW_BASE_H)
        return 256;
    if (mode == 1)
        return (S32)(((long)h * 256) / ISOVIEW_BASE_H);
    if (mode == 2)
        return (h / ISOVIEW_BASE_H) * 256;
    return 256;
}

/* The scale for the live frame and renderer: the one Init3DView sets. */
extern S32 IsoView_ScaleNow(void);

/* The view set again when the scale it should have is not the one it has -- the
 * setting changed, GpuScene or the renderer switched, Twinsen in or out of the car
 * -- once per MainLoop frame before the scene is drawn, outside any modal, and the
 * room redrawn on it. An exterior reads the setting on the next interior. Defined
 * in GAMEMENU.CPP beside Init3DView. */
extern void IsoView_ApplyPending(void);

#endif /* ISOVIEW_H */

#include "ISOVIEW.H"

#include "RACEMOD.H"         /* RaceMod_KeepsView: the race game's car keeps the 1997 pixel scale */
#include <GPU/GPURENDERER.H> /* GpuRenderer_IsActive: the GPU's room does not take the scale */
#include <GL/RENDER_GL.H>    /* GpuScene */
#include <SVGA/SCREEN.H>     /* ModeDesiredY, the frame the view is set for */

/* See ISOVIEW.H. */

S32 InteriorView = 0;

S32 IsoView_ScaleNow(void) {
    if (InteriorView && (RaceMod_KeepsView() || (GpuScene && GpuRenderer_IsActive())))
        return 256;
    return IsoView_Scale(InteriorView, (S32)ModeDesiredY);
}

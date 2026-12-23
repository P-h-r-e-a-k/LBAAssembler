#include "EXTFOV.H"

#include "RACEMOD.H"     /* RaceMod_KeepsView: the race game's car keeps the fixed focal */
#include <SVGA/SCREEN.H> /* ModeDesiredY, the frame the projection is set for */

/* See EXTFOV.H. */

S32 ExteriorFov = 0;

/* The lock the live exterior projection was last set with. The console can change
   the setting inside a modal that owns the projection for its own 3D, the holomap
   or an inventory icon, so a change only makes the view stale; MainLoop sets it. */
static S32 s_applied = 0;

static S32 LockNow(void) {
    return ExteriorFov && !RaceMod_KeepsView();
}

S32 ExtFov_Stale(void) {
    return LockNow() != s_applied;
}

S32 ExtFov_FocalNow(S32 focal) {
    s_applied = LockNow();
    return ExtFov_Focal(s_applied, focal, (S32)ModeDesiredY);
}

/* The rest go by the view as it is set, not as it is wanted: the frame between the
   two is still drawn, and still reads its screen positions, on the old one. */
S32 ExtFov_NearClipNow(S32 clipNear) {
    return ExtFov_NearClip(s_applied, clipNear, (S32)ModeDesiredY);
}

S32 ExtFov_ViewHeightNow(void) {
    return ExtFov_ViewHeight(s_applied, (S32)ModeDesiredY);
}

S32 ExtFov_PixelsNow(S32 px) {
    return ExtFov_Pixels(s_applied, px, (S32)ModeDesiredY);
}

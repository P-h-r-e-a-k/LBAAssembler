#include "CUTAWAY.H"

#include "C_EXTERN.H"

#include <3D/CAMERA.H>
#include <3D/DATAMAT.H>
#include <3D/LROT3D.H>
#include <OBJECT/AFF_OBJ.H>
#include <POLYGON/POLY.H>
#include <SVGA/SCREEN.H>
#include <SYSTEM/LOG.H>
#include <SYSTEM/TIMER.H>

#include <math.h>
#include <string.h>

S32 CutawayOn = TRUE;
S32 CutawayShare = 75;
S32 CutawaySize = 100;
S32 CutawayTest = 0;

#define CUT_GIVE 20              // the circle, open at CutawayShare percent of him hidden, closes this much under it (a third of it at least)
#define CUT_WHOLE 97             // all of him hidden: a point on two polygons' joint may be in neither
#define CUT_CLOSE_AFTER 300      // ms that little of him hidden before it closes
#define CUT_OPEN_MS 180          // how long it takes to open
#define CUT_SHUT_MS 250          // and to close
#define CUT_REACH 1.3            // its radius, times his height (in the world, at his distance)
#define CUT_REACH_LEAST 1500     // and at least this, world units (a car's as a man's)
#define CUT_FRONT 200            // what is cut is at least this much nearer the camera than his nearest
#define CUT_WAIST 0.5            // a polygon is cut that rises this much of his height over his feet
#define CUT_WAIST_LEAST 400      // (and at least this, world units)
#define CUT_EDGE 0.8             // the cut is whole out to this much of the radius; dithered from there to it

static S32 s_hidden = 0;   // the scenery hides him (with the hysteresis above)
static double s_open = 0;  // how far the circle is open, 0..1
static U32 s_seenAt = 0;   // when he was last hidden
static U32 s_lastTime = 0; // the last frame's TimerRefHR
static S32 s_counted = 0;  // the grid was set last frame: its count means something

void Cutaway_Apply(S32 on) {
    CutawayOn = on ? TRUE : FALSE;
    if (!CutawayOn) {
        s_hidden = 0;
        s_open = 0;
        Fill_Cut.R = 0;
    }
    Log_Info("[cutaway] the circle round Twinsen when the scenery hides him: %s, from %d%% of him", CutawayOn ? "on" : "off", (int)CutawayShare);
}

void Cutaway_Toggle(void) { Cutaway_Apply(!CutawayOn); }

S32 Cutaway_StepShare(S32 dir) {
    S32 share = CutawayShare - CutawayShare % CUTAWAY_SHARE_STEP; // (one given in lba2.cfg or the console: to the steps' own numbers)
    if (dir > 0 || share == CutawayShare) share += dir > 0 ? CUTAWAY_SHARE_STEP : -CUTAWAY_SHARE_STEP;
    if (share < CUTAWAY_SHARE_LEAST || share > 100) return 0;
    CutawayShare = share;
    if (!CutawayOn) Cutaway_Apply(TRUE);
    return 1;
}

// A world point's place on the screen and depth (as the bodies' are projected: AFF_OBJ.CPP ClipFill); 0 behind the near plane.
static S32 ScreenPoint(S32 x, S32 y, S32 z, double *sx, double *sy, double *depth) {
    LongWorldRotatePoint(x, y, z);
    const double cx = (double)X0 - CameraXr, cy = (double)Y0 - CameraYr, cz = (double)CameraZr - Z0;
    if (cz < NearClip) return 0;
    const double factor = FRatioX / cz;
    *sx = XCentre + cx * factor;
    *sy = YCentre + cy * factor * FRatioY;
    *depth = cz;
    return 1;
}

static U16 DepthZ(double z) {
    const double d = z * (double)Fill_ZBuffer_Factor / 65536.0;
    return (U16)(d < 0 ? 0 : d > 0xFFFF ? 0xFFFF : d);
}

static void NoCut(void) {
    Fill_Cut.R = 0;
    Fill_Cut.BoxX0 = 0;
    Fill_Cut.BoxX1 = -1;
    ObjCutaway = 0;
    s_counted = 0;
}

// A film's picture of something far from him -- the Moon's pads and scanners as the station comes on again, seen from the other end of the
// base (CAM_FOLLOW on a helper of the scene's; the story's 2026-12-28): he is behind half the island there, and the circle opened on
// nothing in the middle of it. Not one that has him in it, on somebody near him.
#define CUT_FILM_FAR 12000.0
static S32 FilmElsewhere(const T_OBJET *hero) {
    if (NumObjFollow == NUM_PERSO || NumObjFollow >= NbObjets) return FALSE;
    const T_OBJET *at = &ListObjet[NumObjFollow];
    const double dx = at->Obj.X - hero->Obj.X, dy = at->Obj.Y - hero->Obj.Y, dz = at->Obj.Z - hero->Obj.Z;
    return dx * dx + dy * dy + dz * dz > CUT_FILM_FAR * CUT_FILM_FAR;
}

void Cutaway_FrameBegin(void) {
    const U32 now = TimerRefHR;
    const U32 dt = now - s_lastTime > 1000 ? 0 : now - s_lastTime;
    s_lastTime = now;

    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (!CutawayOn || CubeMode != CUBE_EXTERIEUR || TypeProj != TYPE_3D || (hero->Flags & INVISIBLE) || (hero->WorkFlags & OBJ_DEAD) || FilmElsewhere(hero)) {
        s_hidden = 0;
        s_open = 0;
        NoCut();
        return;
    }

    // What the last frame saw of him: hidden, the circle opens; seen for a moment, it closes.
    if (s_counted) {
        S32 seen = 0;
        for (S32 gy = 0; gy < FILL_CUT_GRID_Y; gy++)
            for (S32 gx = 0; gx < FILL_CUT_GRID_X; gx++) seen += Fill_CutSeen[gy][gx];
        seen = seen * 100 / (FILL_CUT_GRID_X * FILL_CUT_GRID_Y); // (percent of him)
        const S32 open = CutawayShare < CUT_WHOLE ? CutawayShare : CUT_WHOLE;
        const S32 close = open - CUT_GIVE > open / 3 ? open - CUT_GIVE : open / 3;
        if (seen >= open || CutawayTest) {
            if (!s_hidden)
                Log_Info("[cutaway] Twinsen hidden by the scenery (%d%% of him, at (%d,%d,%d), %u ms): the circle opens",
                         (int)seen, (int)hero->Obj.X, (int)hero->Obj.Y, (int)hero->Obj.Z, (unsigned)now);
            s_hidden = 1;
            s_seenAt = now;
        } else if (s_hidden && seen <= close && now - s_seenAt >= CUT_CLOSE_AFTER && !CutawayTest) {
            s_hidden = 0;
            Log_Info("[cutaway] Twinsen in view again (%d%% of him hidden, %u ms): the circle closes", (int)seen, (unsigned)now);
        } else if (seen > close) {
            s_seenAt = s_hidden ? now : s_seenAt;
        }
    }
    s_open += s_hidden ? (double)dt / CUT_OPEN_MS : -(double)dt / CUT_SHUT_MS;
    if (s_open < 0) s_open = 0;
    if (s_open > 1) s_open = 1;

    // His box on the screen: his ZV's corners (no smaller than a man's), the nearest's depth.
    S32 x0 = hero->XMin, x1 = hero->XMax, y0 = hero->YMin, y1 = hero->YMax, z0 = hero->ZMin, z1 = hero->ZMax;
    if (x1 - x0 < 400) { x0 = -200; x1 = 200; }
    if (z1 - z0 < 400) { z0 = -200; z1 = 200; }
    if (y1 - y0 < 1000) y1 = y0 + 1000;
    double bx0 = 1e9, by0 = 1e9, bx1 = -1e9, by1 = -1e9, nearest = 1e9;
    for (S32 c = 0; c < 8; c++) {
        double sx, sy, d;
        if (!ScreenPoint(hero->Obj.X + ((c & 1) ? x1 : x0), hero->Obj.Y + ((c & 2) ? y1 : y0), hero->Obj.Z + ((c & 4) ? z1 : z0), &sx, &sy, &d)) {
            NoCut(); // (the camera at him)
            return;
        }
        if (sx < bx0) bx0 = sx;
        if (sx > bx1) bx1 = sx;
        if (sy < by0) by0 = sy;
        if (sy > by1) by1 = sy;
        if (d < nearest) nearest = d;
    }
    double mx, my, md;
    if (!ScreenPoint(hero->Obj.X, hero->Obj.Y + (y0 + y1) / 2, hero->Obj.Z, &mx, &my, &md)) {
        NoCut();
        return;
    }
    // (his box mostly off the screen: no more than the screen)
    const double w = ModeDesiredX, h = ModeDesiredY;
    if (bx1 < 0 || by1 < 0 || bx0 >= w || by0 >= h) {
        NoCut();
        return;
    }
    Fill_Cut.BoxX0 = (S32)floor(bx0 < 0 ? 0 : bx0);
    Fill_Cut.BoxY0 = (S32)floor(by0 < 0 ? 0 : by0);
    Fill_Cut.BoxX1 = (S32)ceil(bx1 >= w ? w - 1 : bx1);
    Fill_Cut.BoxY1 = (S32)ceil(by1 >= h ? h - 1 : by1);
    Fill_Cut.Z = DepthZ(nearest - CUT_FRONT);

    // The circle: round his middle, CUT_REACH his height (at his distance) at its fullest, grown and shrunk smoothly.
    const double tall = y1 - y0;
    double reach = CUT_REACH * tall;
    if (reach < CUT_REACH_LEAST) reach = CUT_REACH_LEAST;
    reach *= CutawaySize / 100.0;
    double r = reach * FRatioX / md;
    if (r < h * 0.1) r = h * 0.1;
    if (r > h * 0.45) r = h * 0.45;
    const double ease = s_open * s_open * (3 - 2 * s_open);
    Fill_Cut.X = (S32)floor(mx + 0.5);
    Fill_Cut.Y = (S32)floor(my + 0.5);
    Fill_Cut.R = (S32)floor(r * ease + 0.5);
    Fill_Cut.Inner = (S32)floor(r * ease * CUT_EDGE + 0.5);

    // The scenery marked from here on: his feet from the camera along the world's axes (MatriceWorld turned back), as AFF_OBJ.CPP's
    // ObjCutPolygon puts a polygon's corners.
    LongWorldRotatePoint(hero->Obj.X, hero->Obj.Y, hero->Obj.Z);
    const double cx = (double)X0 - CameraXr, cy = (double)Y0 - CameraYr, cz = (double)Z0 - CameraZr;
    const TYPE_MAT *m = &MatriceWorld;
    ObjCutHeroX = (float)(m->F.M11 * cx + m->F.M21 * cy + m->F.M31 * cz);
    ObjCutHeroY = (float)(m->F.M12 * cx + m->F.M22 * cy + m->F.M32 * cz);
    ObjCutHeroZ = (float)(m->F.M13 * cx + m->F.M23 * cy + m->F.M33 * cz);
    ObjCutOver = (float)(CUT_WAIST * tall > CUT_WAIST_LEAST ? CUT_WAIST * tall : CUT_WAIST_LEAST);
    memset(Fill_CutSeen, 0, sizeof(Fill_CutSeen));
    ObjCutaway = 1;
    s_counted = 1;
}

void Cutaway_FrameEnd(void) {
    ObjCutaway = 0;
    Fill_CutPoly = 0;
}

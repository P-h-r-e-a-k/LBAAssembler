#ifndef CUTAWAY_H
#define CUTAWAY_H

#include <SYSTEM/ADELINE_TYPES.H>

/* (LBA Assembler's own, 2026-12-22) The cut-away round Twinsen outside: when the scenery between the camera and him hides him -- the
 * race track's raised road and its gantries, mostly -- a circle round him on the screen cuts it away, so he is seen through it; when
 * nothing hides him, nothing changes. Only outside (AffGrilleExt), never in a house.
 *
 * Each frame the scenery's polygons that rise over his waist and aren't the ground he is on are marked cuttable as they are drawn
 * (LIB386 AFF_OBJ.CPP ObjCutPolygon); those of them in front of him mark the points they cover of a grid over his box on the screen
 * (POLY.CPP Fill_CutSee). With CutawayShare percent of them covered the circle opens -- over a fifth of a second -- and within it what
 * of such a polygon is nearer the camera than he is is left out (POLY.CPP Fill_CutFill in software, the shader on OpenGL), its edge
 * dithered; with a good deal more of him in view again for a moment, it closes. lba2.cfg Cutaway (1, the default; 0 off) and
 * CutawayShare (75), console cutaway and cutaway_share; Options > Camera has one row for both; cutaway_size the circle's size in
 * percent. */

/* The choice (its settings row, CONFIG_FILE.CPP: set it through that so the hook below runs) and the circle's size, percent. */
extern S32 CutawayOn;
/* How much of him must be hidden before the circle opens, percent, CUTAWAY_SHARE_LEAST to 100 (the user, 2026-12-27: "let's have it only
 * active when Twinsen is obscured by a certain percentage. Let's add this in as a slider, but default it to 75%"). */
#define CUTAWAY_SHARE_LEAST 5
#define CUTAWAY_SHARE_STEP 5
extern S32 CutawayShare;
extern S32 CutawaySize;
/* (console cutaway_test 1: the circle open whatever hides him or not -- for tests: what it cuts, and what it never does) */
extern S32 CutawayTest;

/* The settings row's hook: the choice logged, the circle shut when it is turned off. */
void Cutaway_Apply(S32 on);

/* The Camera page's row (GAMEMENU.CPP): Enter turns the circle on or off; left and right move the share by a step, the circle on.
 * Cutaway_StepShare: whether there was a step left to take that way. */
void Cutaway_Toggle(void);
S32 Cutaway_StepShare(S32 dir);

/* AffGrilleExt, the camera set: this frame's circle from what the last one saw, the scenery marked from here on. */
void Cutaway_FrameBegin(void);
/* AffGrilleExt, the scenery and the ground drawn: nothing after it is marked (the actors are never cut). */
void Cutaway_FrameEnd(void);

#endif

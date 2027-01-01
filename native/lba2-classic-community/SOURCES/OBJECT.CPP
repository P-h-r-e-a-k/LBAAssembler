#include "C_EXTERN.H"
#include "MAPPACK.H"
#include "RES_SWITCH.H"
#include <POLYGON/POLYFILT.H>

#include <GPU/GPURENDERER.H> // GpuRenderer_BeginFrame: per-frame filter latch
#include <GL/RENDER_GL.H>    // GpuScene

#include "DEMO_SEED.H"
#include "FOLLOWCAM.H" /* FollowCamera: camera zones re-aim the Auto camera */
#include "FOLLOWCAM_CFG.H"
#include <math.h> /* sqrt, fabs: DrawTurnedExtra */
#include "RECORD.H"    /* Record_SeedHook: the boot scene load's seed on a replay */
#include "SAVEGAME.H"
#include "SAVEWRITER.H"
#include "SCENEKEEP.H"
#include "ZONE_GEOM.H" // ZonePointInBox -- single source of truth for the zone box test

#include <SYSTEM/LOG.H> // cubetrace
#include <SDL3/SDL_timer.h> // ChangeCube's times

#include <stdio.h>

#include "INPUT.H"
#include "RACESKATE.H" /* RaceSkate_Dir: the skate park's board turns him itself */
#include "RACESTEAM.H" /* RaceSteam_Zone: the refinery's steam pushes back */
#include "RACEGLIDE.H" /* RaceGlide_Dir: Beacon Head's clockwork wings turn him in flight */
#include "RACEAIM.H" /* RaceAim_Pose, RaceAim_HasView: free aim with the laser pistol */
#ifdef ENABLE_POLY_RECORDING
#include <SNAPSHOT/POLY_RECORDING.H>
#endif

#include <SVGA/SCREEN.H>
#include <SVGA/VIDEO.H>
#include <SYSTEM/HQFILE.H>
#include <SYSTEM/KEYBOARD_KEYS.H>
#include <stdint.h>
#include "AMBIANCE.H"
#include "PERSO.H" /* SceneFreeze_NewScene */

extern S32 FlagAnimWhoSpeak; // MESSAGE.CPP

// Opaque world-sprite GPU attempt (GpuScene). Returns TRUE when the quad
// landed in the FBO and Log's opaque footprint was punched; FALSE leaves
// the caller on AffGraph / ScaleSprite. Interior stamps iso brick-grid depth;
// exterior re-rotates the world point and uses the same GET_ZO the terrain
// tiles carry. Raw sprites at a scale factor take DrawScaleSprite, whose
// walk reproduces ScaleSprite's sampling before the quad depth-tests.
// Outdoors also without GpuScene, in a scene frame the GPU draws (GpuOverlay_LiveScene): there the 3D is in the FBO and a sprite
// drawn into Log stayed over everything the GPU drew after it -- a car passing in front of a dropped kash -- where the software's
// later draws cover it. In the FBO it is depth-tested against the ground and drawn over in the scene's own order.
static S32 GpuWorldSpritesOn(void) {
    return GpuScene OR (CubeMode == CUBE_EXTERIEUR AND GpuOverlay_LiveScene());
}

static S32 TryGpuWorldSprite(S32 xp, S32 yp, S32 sprite, S32 xw, S32 yw,
                             S32 zw) {
    const void *bank;
    S32 rawFormat;
    U16 zo;

    if (!GpuWorldSpritesOn() || !GpuRenderer_IsActive()) {
        return 0;
    }
    if (sprite >= 100) {
        bank = HQR_Get(HQRPtrSprite, sprite);
        rawFormat = 0;
    } else {
        bank = HQR_Get(HQRPtrSpriteRaw, sprite);
        rawFormat = 1;
    }
    if (bank == NULL) {
        return 0;
    }
    if (CubeMode == CUBE_INTERIEUR) {
        zo = GpuRenderer_IsoWorldZO(xw / SIZE_BRICK_XZ, yw / SIZE_BRICK_Y,
                                    zw / SIZE_BRICK_XZ);
    } else {
        LongWorldRotatePoint(xw, yw, zw);
        zo = GET_ZO(CameraZr - Z0);
    }
    if (rawFormat && ScaleFactorSprite != DEF_SCALE_FACTOR) {
        return GpuRenderer_DrawScaleSprite(xp, yp, ScaleFactorSprite,
                                           ScaleFactorSprite, zo, bank);
    }
    return GpuRenderer_DrawSprite(0, xp, yp, zo, bank, rawFormat);
}

// Same attempt for an Anim3DS frame: one RLE graph at index 0 of the HQR
// entry (AffGraph(0, ...) shape), always at DEF_SCALE_FACTOR.
static S32 TryGpuAnim3DSprite(S32 xp, S32 yp, S32 num, S32 xw, S32 yw,
                              S32 zw) {
    const void *bank;
    U16 zo;

    if (!GpuWorldSpritesOn() || !GpuRenderer_IsActive()) {
        return 0;
    }
    bank = GetPtrAnim3DS(num);
    if (bank == NULL) {
        return 0;
    }
    if (CubeMode == CUBE_INTERIEUR) {
        zo = GpuRenderer_IsoWorldZO(xw / SIZE_BRICK_XZ, yw / SIZE_BRICK_Y,
                                    zw / SIZE_BRICK_XZ);
    } else {
        LongWorldRotatePoint(xw, yw, zw);
        zo = GET_ZO(CameraZr - Z0);
    }
    return GpuRenderer_DrawSprite(0, xp, yp, zo, bank, 0);
}

// TYPE_EXTRA opaque raw sprite (EXTRA_TRANSPARENT: TryGpuBlendBank below):
// DrawSprite at 1:1 and DrawScaleSprite under CalculeScaleFactorSprite's factor.
// (`bank`: the sprite's own bank, its sprite 0 drawn -- the HQR's, or a copy made of it: mirrored (MirroredRawSprite) or laid on its
// side (TurnedRawSprite), each made once and kept, so the GPU's sprite cache, keyed by the bank's address, holds them as well;
// `factorx`/`factory`: the scale across and down, unequal for a sprite laid on its side)
static S32 TryGpuExtraBank(S32 xp, S32 yp, const void *bank, S32 factorx, S32 factory, S32 xw, S32 yw,
                           S32 zw) {
    U16 zo;

    if (!GpuWorldSpritesOn() || !GpuRenderer_IsActive()) {
        return 0;
    }
    if (bank == NULL) {
        return 0;
    }
    if (CubeMode == CUBE_INTERIEUR) {
        zo = GpuRenderer_IsoWorldZO(xw / SIZE_BRICK_XZ, yw / SIZE_BRICK_Y,
                                    zw / SIZE_BRICK_XZ);
    } else {
        LongWorldRotatePoint(xw, yw, zw);
        zo = GET_ZO(CameraZr - Z0);
    }
    if (factorx != DEF_SCALE_FACTOR || factory != DEF_SCALE_FACTOR) {
        return GpuRenderer_DrawScaleSprite(xp, yp, factorx, factory, zo, bank);
    }
    return GpuRenderer_DrawSprite(0, xp, yp, zo, bank, 1);
}

// Blend-sprite GPU attempt (GpuScene phase 3). Returns TRUE when the table
// compose landed in the FBO (Screen* published) and ScaleSpriteTransp must
// not run; FALSE leaves the caller on ScaleSpriteTransp. Unlike the opaque
// path the scaled walk is supported, so no scale gate: CalculeScaleFactorSprite
// essentially always leaves extras scaled. No world Z: ScaleSpriteTransp
// composes unconditionally and this hook must match.
// Also without GpuScene, in any scene frame the GPU draws (GpuOverlay_LiveScene):
// there the 3D is in the FBO and Log is see-through over it, so a sprite
// blended into Log read index 0 -- black -- for the scene under it (the
// protection spell's sparkles, the magic ball: dark), and Log, over the whole
// frame, kept it over what was drawn after it (the race's car).
// (`bank`: as TryGpuExtraBank's -- the HQR's, or its mirrored or turned copy; the compose walks it each time, nothing cached)
static S32 TryGpuBlendBank(S32 xp, S32 yp, const void *bank, S32 factorx, S32 factory,
                           const void *transPal) {
    if (!(GpuScene OR GpuOverlay_LiveScene()) || !GpuRenderer_IsActive()) {
        return 0;
    }
    if (bank == NULL) {
        return 0;
    }
    return GpuRenderer_DrawBlendSprite(xp, yp, factorx, factory, bank,
                                       transPal);
}

//#########################################################################
// Memorisation de l'anim et de la frame en cours au moment d'un changement
// de cube pour reprendre exactement a la même anim/frame dans le cube de
// destination pour un changement de cube plus smooth

U16 MemoAnim; /* anim en cours */
U8 MemoFlagAnim;
S32 MemoFrame;
static U32 MemoFoot; /* the foot his run is on (LEFT_JUMP or RIGHT_JUMP), kept over a scene change */
S32 FlagReinit = FALSE;
S32 MemoMove; // pour le buggy

S32 TestNumObjFollow = TRUE;

extern S16 NumDecorsCol; // EXTFUNC.CPP

//#########################################################################

S32 Nxw, Nyw, Nzw;
S32 SaveNxw, SaveNyw, SaveNzw;
S32 OldX, OldY, OldZ;
U8 AnimNumObj;
T_OBJET *APtObj;

S32 LastJoyFlag = FALSE;
S32 Jumping = FALSE;
S32 Pushing = FALSE;
S32 LastMyJoy = 0;
S32 LastMyFire = 0;

S32 Col1;

extern S32 MagicBallFlags;

S32 BetaUsedObj = 0;

S32 PersoFlashTimer = 0;

S32 ShadowYHero;
// (the scene change under way came from the console's `cube`: its palette shown even outside to outside -- CONSOLE_CMD.CPP cmd_cube)
S32 ConsoleCubeJump = FALSE;

T_COMPORTEMENT ListComportement[MAX_COMPORTEMENTS] = {
    {0, -1, NULL, CF_STANDARD},   // Normal
    {0, -1, NULL, CF_STANDARD},   // Sportif
    {0, -1, NULL, CF_STANDARD},   // Agressif
    {0, -1, NULL, CF_STANDARD},   // Discret
    {1, -1, NULL, CF_COMPORTEMENT // Protopack
                      | CF_INVENTORY | CF_WALK_ON_CODES_JEU | CF_WEAPON | CF_HOLOMAP | CF_SHIELD},
    {2, -1, NULL, CF_HOLOMAP},    // Double
    {3, -1, NULL, CF_COMPORTEMENT // Conque
                      | CF_INVENTORY | CF_WEAPON | CF_HOLOMAP | CF_SHIELD},
    {4, -1, NULL, CF_COMPORTEMENT // ScaphIntNorm
                      | CF_WEAPON | CF_HOLOMAP},
    {1, -1, NULL, CF_COMPORTEMENT | CF_INVENTORY | CF_WALK_ON_CODES_JEU | CF_WEAPON | CF_HOLOMAP | CF_SHIELD},
    {4, -1, NULL, CF_COMPORTEMENT // ScaphIntSpor
                      | CF_WEAPON | CF_HOLOMAP},
    {5, -1, NULL, CF_COMPORTEMENT // ScapExtNorm
                      | CF_WEAPON | CF_HOLOMAP},
    {5, -1, NULL, CF_COMPORTEMENT // ScaphExtSpor
                      | CF_WEAPON | CF_HOLOMAP},
    {6, -1, NULL, CF_COMPORTEMENT // Buggy
                      | CF_HOLOMAP | CF_WEAPON},
    {7, -1, NULL, CF_HOLOMAP}, // Squelette
    {0, -1, NULL, CF_COMPORTEMENT // Velo (the race mod's bike: F1-F4 or the behaviour menu's own get him off it)
                      | CF_INVENTORY | CF_HOLOMAP},
};

char DefSysText[4][MULTI_TEXT_MAX] = {
    "Normal",
    "Sportif",
    "Aggressif",
    "Discret"};

extern S32 XMap, YMap, ZMap;
extern S16 M_XMin, M_XMax, M_YMin, M_YMax, M_ZMin, M_ZMax;
extern U8 *SearchPtrAnimAction;
static S32 DrawTurnedExtra(T_EXTRA *e, S32 num); // (an extra with EXTRA_SCALE_TURNED: below, by MirroredRawSprite)

/*══════════════════════════════════════════════════════════════════════════*/
#define HashLine(x0, y0, x1, y1, coul, ep) Line(x0, y0, x1, y1, coul)

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
S32 DrawCube(S32 xw0, S32 yw0, S32 zw0,
             S32 xw1, S32 yw1, S32 zw1,
             S32 type)

/*
	type zone :

	1 --> zone selectionnee (tracee en gras)
	2 --> zone giver
	4 --> zone echelle
	8 --> trace en pointilles (zones echelles)
      512 --> zone hit
     1024 --> zone message NORD
     2048 --> zone message SUD
     4096 --> zone message EST
     8192 --> zone message OUEST
*/
{
    S32 x0, y0, x1, y1, x2, y2, x3, y3, x4, y4, x5, y5, x6, y6, x7, y7;
    S32 coul = 11;
    S32 coul1 = 13;

    ClearScreenMinMax();

    LongProjectPoint(xw0, yw0, zw0);
    AdjustScreenMinMax();
    x0 = Xp;
    y0 = Yp;
    LongProjectPoint(xw1, yw0, zw0);
    AdjustScreenMinMax();
    x1 = Xp;
    y1 = Yp;
    LongProjectPoint(xw1, yw0, zw1);
    AdjustScreenMinMax();
    x2 = Xp;
    y2 = Yp;
    LongProjectPoint(xw0, yw0, zw1);
    AdjustScreenMinMax();
    x3 = Xp;
    y3 = Yp;
    LongProjectPoint(xw0, yw1, zw0);
    AdjustScreenMinMax();
    x4 = Xp;
    y4 = Yp;
    LongProjectPoint(xw1, yw1, zw0);
    AdjustScreenMinMax();
    x5 = Xp;
    y5 = Yp;
    LongProjectPoint(xw1, yw1, zw1);
    AdjustScreenMinMax();
    x6 = Xp;
    y6 = Yp;
    LongProjectPoint(xw0, yw1, zw1);
    AdjustScreenMinMax();
    x7 = Xp;
    y7 = Yp;

    if (type & 16)
        coul = coul1 = LBAWHITE;

    ScreenXMax++; // pour afficher la zone selectionnee

    SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
    if (ClipXMin <= ClipXMax
                        AND ClipYMin <= ClipYMax) {
        if (type & 1) // selected : on epaissit le trait
        {
            coul =
                coul1 = LBAWHITE;

            if (type & 8) {
                HashLine(x0 + 1, y0, x1 + 1, y1, (type & 1024) ? 12 : coul, 4);
                HashLine(x1 + 1, y1, x2 + 1, y2, (type & 4096) ? 12 : coul, 4);
                HashLine(x2 + 1, y2, x3 + 1, y3, (type & 2048) ? 12 : coul, 4);
                HashLine(x3 + 1, y3, x0 + 1, y0, (type & 8192) ? 12 : coul, 4);

                HashLine(x0 + 1, y0, x4 + 1, y4, (type & 1024 OR type & 8192) ? 12 : coul1, 4);
                HashLine(x1 + 1, y1, x5 + 1, y5, (type & 1024 OR type & 4096) ? 12 : coul1, 4);
                HashLine(x2 + 1, y2, x6 + 1, y6, (type & 2048 OR type & 4096) ? 12 : coul1, 4);
                HashLine(x3 + 1, y3, x7 + 1, y7, (type & 2048 OR type & 8192) ? 12 : coul1, 4);

                HashLine(x4 + 1, y4, x5 + 1, y5, (type & 1024) ? 12 : coul1, 4);
                HashLine(x5 + 1, y5, x6 + 1, y6, (type & 4096) ? 12 : coul1, 4);
                HashLine(x6 + 1, y6, x7 + 1, y7, (type & 2048) ? 12 : coul1, 4);
                HashLine(x7 + 1, y7, x4 + 1, y4, (type & 8192) ? 12 : coul1, 4);
            } else {
                Line(x0 + 1, y0, x1 + 1, y1, (type & 1024) ? 12 : coul);
                Line(x1 + 1, y1, x2 + 1, y2, (type & 4096) ? 12 : coul);
                Line(x2 + 1, y2, x3 + 1, y3, (type & 2048) ? 12 : coul);
                Line(x3 + 1, y3, x0 + 1, y0, (type & 8192) ? 12 : coul);

                Line(x0 + 1, y0, x4 + 1, y4, (type & 1024 OR type & 8192) ? 12 : coul1);
                Line(x1 + 1, y1, x5 + 1, y5, (type & 1024 OR type & 4096) ? 12 : coul1);
                Line(x2 + 1, y2, x6 + 1, y6, (type & 2048 OR type & 4096) ? 12 : coul1);
                Line(x3 + 1, y3, x7 + 1, y7, (type & 2048 OR type & 8192) ? 12 : coul1);

                Line(x4 + 1, y4, x5 + 1, y5, (type & 1024) ? 12 : coul1);
                Line(x5 + 1, y5, x6 + 1, y6, (type & 4096) ? 12 : coul1);
                Line(x6 + 1, y6, x7 + 1, y7, (type & 2048) ? 12 : coul1);
                Line(x7 + 1, y7, x4 + 1, y4, (type & 8192) ? 12 : coul1);
            }
        }

        if (type & 8) {
            HashLine(x0, y0, x1, y1, (type & 1024) ? 12 : coul, 4);
            HashLine(x1, y1, x2, y2, (type & 4096) ? 12 : coul, 4);
            HashLine(x2, y2, x3, y3, (type & 2048) ? 12 : coul, 4);
            HashLine(x3, y3, x0, y0, (type & 8192) ? 12 : coul, 4);

            HashLine(x0, y0, x4, y4, (type & 1024 OR type & 8192) ? 12 : coul1, 4);
            HashLine(x1, y1, x5, y5, (type & 1024 OR type & 4096) ? 12 : coul1, 4);
            HashLine(x2, y2, x6, y6, (type & 2048 OR type & 4096) ? 12 : coul1, 4);
            HashLine(x3, y3, x7, y7, (type & 2048 OR type & 8192) ? 12 : coul1, 4);

            HashLine(x4, y4, x5, y5, (type & 1024) ? 12 : coul1, 4);
            HashLine(x5, y5, x6, y6, (type & 4096) ? 12 : coul1, 4);
            HashLine(x6, y6, x7, y7, (type & 2048) ? 12 : coul1, 4);
            HashLine(x7, y7, x4, y4, (type & 8192) ? 12 : coul1, 4);
        } else {
            Line(x0, y0, x1, y1, (type & 1024) ? 12 : coul);
            Line(x1, y1, x2, y2, (type & 4096) ? 12 : coul);
            Line(x2, y2, x3, y3, (type & 2048) ? 12 : coul);
            Line(x3, y3, x0, y0, (type & 8192) ? 12 : coul);

            Line(x0, y0, x4, y4, (type & 1024 OR type & 8192) ? 12 : coul1);
            Line(x1, y1, x5, y5, (type & 1024 OR type & 4096) ? 12 : coul1);
            Line(x2, y2, x6, y6, (type & 2048 OR type & 4096) ? 12 : coul1);
            Line(x3, y3, x7, y7, (type & 2048 OR type & 8192) ? 12 : coul1);

            Line(x4, y4, x5, y5, (type & 1024) ? 12 : coul1);
            Line(x5, y5, x6, y6, (type & 4096) ? 12 : coul1);
            Line(x6, y6, x7, y7, (type & 2048) ? 12 : coul1);
            Line(x7, y7, x4, y4, (type & 8192) ? 12 : coul1);
        }

        if (type & 2) {
            if (type & 8) {
                if (type & 1) // selected : on epaissit le trait
                {
                    HashLine(x0 + 1, (y0 + y4) / 2, x1 + 1, (y1 + y5) / 2, coul, 4);
                    HashLine(x1 + 1, (y1 + y5) / 2, x2 + 1, (y2 + y6) / 2, coul, 4);
                    HashLine(x2 + 1, (y2 + y6) / 2, x3 + 1, (y3 + y7) / 2, coul, 4);
                    HashLine(x3 + 1, (y3 + y7) / 2, x0 + 1, (y0 + y4) / 2, coul, 4);
                }

                HashLine(x0, (y0 + y4) / 2, x1, (y1 + y5) / 2, coul, 4);
                HashLine(x1, (y1 + y5) / 2, x2, (y2 + y6) / 2, coul, 4);
                HashLine(x2, (y2 + y6) / 2, x3, (y3 + y7) / 2, coul, 4);
                HashLine(x3, (y3 + y7) / 2, x0, (y0 + y4) / 2, coul, 4);
            } else {
                Line(x0, (y0 + y4) / 2, x1, (y1 + y5) / 2, coul);
                Line(x1, (y1 + y5) / 2, x2, (y2 + y6) / 2, coul);
                Line(x2, (y2 + y6) / 2, x3, (y3 + y7) / 2, coul);
                Line(x3, (y3 + y7) / 2, x0, (y0 + y4) / 2, coul);
            }
        }

        if (type & 4) {
            Line((x0 + x1) / 2, (y0 + y1) / 2, (x3 + x2) / 2, (y3 + y2) / 2, coul);
            Line((x0 + x3) / 2, (y0 + y3) / 2, (x1 + x2) / 2, (y1 + y2) / 2, coul);
            Line((x0 + x2) / 2, (y0 + y2) / 2, (x4 + x6) / 2, (y4 + y6) / 2, coul);
        }

        if (type & 512) // zone Hit
        {
            coul = 14;

            if (type & 1) // selected
            {
                if (type & 8) // pointilles
                {
                    HashLine(x0 + 1, y0, x6 + 1, y6, coul, 4);
                    HashLine(x1 + 1, y1, x7 + 1, y7, coul, 4);
                    HashLine(x3 + 1, y3, x5 + 1, y5, coul, 4);
                    HashLine(x2 + 1, y2, x4 + 1, y4, coul, 4);
                } else {
                    Line(x0 + 1, y0, x6 + 1, y6, coul);
                    Line(x1 + 1, y1, x7 + 1, y7, coul);
                    Line(x3 + 1, y3, x5 + 1, y5, coul);
                    Line(x2 + 1, y2, x4 + 1, y4, coul);
                }
            }

            if (type & 8) // pointilles
            {
                HashLine(x0, y0, x6, y6, coul, 4);
                HashLine(x1, y1, x7, y7, coul, 4);
                HashLine(x3, y3, x5, y5, coul, 4);
                HashLine(x2, y2, x4, y4, coul, 4);
            } else {
                Line(x0, y0, x6, y6, coul);
                Line(x1, y1, x7, y7, coul);
                Line(x3, y3, x5, y5, coul);
                Line(x2, y2, x4, y4, coul);
            }
        }

        //		if( FlagInfos & INFO_VISU_BOX )
        {
            Rect(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax, 11);
        }

        return 1;
    }

    return 0;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/

void DrawZonesDec() {
    S32 n;
    T_ZONE *ptrz;
    S32 xw, yw, zw;
    S32 type;

    xw = StartXCube * SIZE_BRICK_XZ;
    yw = StartYCube * SIZE_BRICK_Y;
    zw = StartZCube * SIZE_BRICK_XZ;

    ptrz = ListZone;
    for (n = 0; n < NbZones; n++, ptrz++) {
        switch (ptrz->Type) {
        case 4: // zone giver
            type = 4;
            break;

        case 5: // zone message
            type = (ptrz->Info2 << 10);
            break;

        case 6: // zone echelle
            type = 2 + (ptrz->Info1 == 0) * 8;
            break;

        case 8: // zone hit
            type = 512 + (ptrz->Info1 == 0) * 8;
            break;

        default:
            type = 0;
        }

        if (DrawCube(ptrz->X0 - xw, ptrz->Y0 - yw, ptrz->Z0 - zw,
                     ptrz->X1 - xw, ptrz->Y1 - yw, ptrz->Z1 - zw,
                     type)) {
            CoulText(11, -1);
            BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
        }
    }

    UnsetClip();
}
/*══════════════════════════════════════════════════════════════════════════*/
void InitSysText(void) {
    S32 n;

    InitDial(0);

    // Charge les chaines des 4 premiers comportements (Normal...Discret)
    for (n = 0; n < 4; n++) {
        GetMultiText(n + START_TEXT_COMPORTEMENT, DefSysText[n]);
    }
}

/*══════════════════════════════════════════════════════════════════════════*/
/*══════════════════════════════════════════════════════════════════════════*
		   █▀▀▀█ █▀▀█      █ █▀▀▀▀ █▀▀▀▀ ▀▀█▀▀ ██▀▀▀
		   ██  █ ██▀▀█ ▄▄  █ ██▀▀  ██      ██  ▀▀▀▀█
		   ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀   ▀▀  ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

// Passer tout ca en DEFINE !!!!!!!!!! Impossible, ce sont des pointeurs
// de fonctions (sauf peut-etre GivePtrObjFix et GivePtrSample

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
void *GivePtrAnim(S32 index) {
    return (HQR_Get(HQR_Anims, index));
}
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
void *GivePtrBody(S32 index) {
    return (HQR_Get(HQR_Bodys, index));
}
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀

/*══════════════════════════════════════════════════════════════════════════*/

void InitObject(U8 numobj) {
    T_OBJET *ptrobj;

    ptrobj = &ListObjet[numobj];

    memset(ptrobj, 0, sizeof(T_OBJET)); // Optimize Code

    ObjectClear(&(ptrobj->Obj)); // init structure 3D: TRES
                                 // IMPORTANT, A NE PAS VIRER !!!!

    ptrobj->GenBody = GEN_BODY_NORMAL;
    ptrobj->GenAnim = GEN_ANIM_RIEN;

    ptrobj->Obj.Y = SIZE_BRICK_Y;

    ptrobj->SRot = 51200 / 40;

    ptrobj->Move = NO_MOVE;

    ptrobj->ObjCol = -1;
    ptrobj->CarryBy = -1;

    ptrobj->ZoneSce = -1;

    ptrobj->LifePoint = MAX_LIFE_POINTS;
    ptrobj->Armure = 0;
    ptrobj->HitBy = 255;

    ptrobj->Obj.Body.Num = -1;
    ptrobj->Obj.Anim.Num = -1;

    InitBoundAngleMove(&ptrobj->BoundAngle, 0, 0, 0);

    ptrobj->OffsetTrack = -1;

    ptrobj->AnimDial = GEN_ANIM_PARLE;
    ptrobj->SampleAlways = 0;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

// An actor's loop (its SampleAlways: a car's engine in its animation, a machine's hum) stopped by its own voice, and let go. Not by the
// sample's number: that stops the first voice of it the mixer finds -- Twinsen's car's engine, or another car's -- and leaves this one
// playing. A handle with no voice behind it (HQ_3D_MixSample's sample << 8, the loop too far off to be heard) stops nothing.
void StopObjectLoop(U8 numobj) {
    T_OBJET *ptrobj = &ListObjet[numobj];
    if ((ptrobj->SampleAlways & 0xFF000000) AND ptrobj->SampleAlways != 0xFFFFFFFF)
        HQ_StopOneSample(ptrobj->SampleAlways);
    ptrobj->SampleAlways = 0;
}

void StartInitObj(U8 numobj) {
    T_OBJET *ptrobj;

    ptrobj = &ListObjet[numobj];
    const U32 loopBefore = ptrobj->SampleAlways;

    if (ptrobj->Flags & SPRITE_3D) {
        if (ptrobj->HitForce != 0)
            ptrobj->WorkFlags |= OK_HIT;

        ptrobj->Obj.Body.Num = -1;
        InitSprite(ptrobj->Sprite, ptrobj);

        // vitesse de deplacement en mm/s
        InitMove(&ptrobj->BoundAngle.Move, 0);

        if (ptrobj->Flags & SPRITE_CLIP) {
            ptrobj->Obj.LastAnimStepX = ptrobj->Obj.X;
            ptrobj->Obj.LastAnimStepY = ptrobj->Obj.Y;
            ptrobj->Obj.LastAnimStepZ = ptrobj->Obj.Z;
        }

        if (ptrobj->Flags & ANIM_3DS) {
            ptrobj->Coord.A3DS.Deb = ptrobj->Sprite;                          // Frame Start
            ptrobj->Coord.A3DS.Fin = ListAnim3DS[ptrobj->Coord.A3DS.Num].Fin; // Frame End
            ptrobj->SizeSHit = (S16)ptrobj->Info3;                            // NbFps
        }
    } else {
        ptrobj->Obj.Body.Num = -1;
        InitBody(ptrobj->GenBody, numobj);

        ptrobj->Obj.Anim.Num = -1;
        ptrobj->FlagAnim = 0;
        InitAnim(ptrobj->GenAnim, ANIM_REPEAT, numobj);

        // vitesse de rotation
        InitBoundAngleMove(&ptrobj->BoundAngle,
                           0,
                           ptrobj->Obj.Beta,
                           ptrobj->Obj.Beta);
    }

    /*	if( !(ptrobj->Flags&SPRITE_3D)
	AND ptrobj->Move!=MOVE_WAGON	// cf TM_SPEED
	AND ptrobj->SRot )
	{
		ptrobj->SRot = (S16)(51200 / (S32)ptrobj->SRot) ; // 1024*1000/20
	}
*/
    if (ptrobj->Move == MOVE_CIRCLE OR ptrobj->Move == MOVE_CIRCLE2) {
        S32 x, z;

        x = ListBrickTrack[ptrobj->Info3].X;
        z = ListBrickTrack[ptrobj->Info3].Z;

        ptrobj->Info = Distance2D(x, z, ptrobj->Obj.X, ptrobj->Obj.Z);  // Distance entre le drapeau
                                                                        // et l'objet
        ptrobj->Info1 = GetAngle2D(x, z, ptrobj->Obj.X, ptrobj->Obj.Z); // Angle d'origine
        ptrobj->Info2 = 0;
    }

    if (ptrobj->Move == MOVE_WAGON OR ptrobj->Move == MOVE_BUGGY_MANUAL) {
        ptrobj->WorkFlags |= MANUAL_INTER_FRAME;
    }

    /*	if( CubeMode==CUBE_EXTERIEUR )
	{
		ptrobj->Flags |= OBJ_ZBUFFER ;
	}
*/
    ptrobj->OffsetTrack = -1;
    ptrobj->LabelTrack = -1;
    ptrobj->OffsetLife = 0;

    ptrobj->AnimDial = GEN_ANIM_PARLE;
    // (a loop its first animation's first frame has just started, above -- a car's engine, FICHE.CPP F_SAMPLE_REPEAT -- kept: its own,
    // panned with it and stopped with it. Cleared, as the game did, it played on held by no one, as loud as it began, for good: under
    // Twinsen's car's engine as he drove, and alone once he got out -- the user, 2026-12-20, "Twinsen's car engine sound doesn't always
    // stop playing when he gets out of the car". What it held before is cleared still: a saved game's handle, or another scene's.)
    if (ptrobj->SampleAlways == loopBefore)
        ptrobj->SampleAlways = 0;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

/* The Meca-Penguin's countdown, which belongs to Twinsen: a scene that starts
   or is kept (SceneKeep_Leave) does not carry it. */
void ForgetMecaPingouinCounter(void) {
    // Faut-il le laisser ?
    // Cela sert a virer le compteur du pingouin si on meurt
    // pendant qu'il est actif
    if (ListObjet[NUM_PINGOUIN].Info1 != -1) // Num Incrust Diplay
    {
        ListIncrustDisp[ListObjet[NUM_PINGOUIN].Info1].Num = -1;
        ListObjet[NUM_PINGOUIN].Info1 = -1;
    }
}

void StartInitAllObjs() {
    U8 n;

    ForgetMecaPingouinCounter();

    for (n = 1; n < NbObjets; n++) {
        StartInitObj(n);
    }

    RestartMecaPingouin();

    AnimateTexture = FALSE; // Désactivé à chaque changement de cube
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void RestartMecaPingouin() {
    T_OBJET *ptrobj = &ListObjet[NUM_PINGOUIN];

    PingouinActif = FALSE;

    ptrobj->WorkFlags |= OBJ_DEAD;
    ptrobj->Obj.Body.Num = -1;
    ptrobj->ZoneSce = -1;
    *(U32 *)(&ptrobj->Info) = TimerRefHR + 30 * 1000;

    // init zv pingouin en dur (je sais, c un peu crade, mais c 1 rustine
    // de fin de projet !!!!!!)
    ptrobj->XMin = -143;
    ptrobj->YMin = 0;
    ptrobj->ZMin = -143;
    ptrobj->XMax = 143;
    ptrobj->YMax = 537;
    ptrobj->ZMax = 143;

    ptrobj->LifePoint = 0;
    ptrobj->Flags |= CHECK_CODE_JEU;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/

void LoadFicPerso() {
    S32 n;
    T_COMPORTEMENT *ptrcomp = &ListComportement[MAX_COMPORTEMENTS - 1];
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];

    // on parcours en decroissant pour que Twinsen se retrouve
    // initialisé en mode Normal

    for (n = MAX_COMPORTEMENTS - 1; n >= 0; n--, ptrcomp--) {
        // (the bike's entity isn't the game's: his own till SetComportement puts the race mod's in -- RACEMOD.CPP bike=)
        ptrobj->PtrFile3D = LoadFile3D(n == C_VELO ? C_NORMAL : n);

        ptrcomp->PtrFile3d = ptrobj->PtrFile3D;
        ptrcomp->AnimRien = SearchAnim(GEN_ANIM_RIEN, NUM_PERSO);
    }

    ptrobj->PtrAnimAction = SearchPtrAnimAction;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

void InitPerso() {
    T_OBJET *ptrobj;

    InitObject(NUM_PERSO);

    ptrobj = &ListObjet[NUM_PERSO];

    ptrobj->GenBody = GEN_BODY_NORMAL;

    ptrobj->LifePoint = START_LIFE_POINTS;

    ptrobj->CoulObj = COUL_PERSO; /* bleu twinsen */

    //NextAnim tjrs a "rien"
    ptrobj->NextGenAnim = GEN_ANIM_RIEN;
    ptrobj->AnimDial = GEN_ANIM_PARLE;

    NbGoldPieces = 0;
    NbLittleKeys = 0;
    MagicPoint = 0;
    MagicBall = -1;
    NbCloverBox = NB_CLOVER_BOX_DEFAULT;
    ListVarGame[FLAG_CLOVER] = NB_CLOVER_DEFAULT;
    Weapon = FLAG_BALLE_MAGIQUE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void UseOneClover(void) {
    S32 x, y, z, beta;
    S32 nu;
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];
    S16 memoclover;

    SaveTimer();
    // Penser a restarter les samples d'ambiance et les samples Always
    HQ_StopSample();
    RestartRainSample = TRUE;

    memoclover = ListVarGame[FLAG_CLOVER];

    // Restore Valide Pos
    if (!ValidePos) {
        ClearScene();

        if (ValideCube != NumCube) {
            NewCube = ValideCube;
            ChangeCube();
        }

        RestartValidePos();

        // (put back where he last stood, no cutscene on, he is the player's again: the valid place is taken frame by frame, and one taken
        // after a script stopped his moves -- a lift's NO_MOVE as it took him, him running on off it into the sea -- came back with them
        // stopped, and nothing gave them back: the user, 2026-11-16, Citadel's harbour, "I now have no control over him since he respawned")
        if (ptrobj->Move == NO_MOVE AND !CinemaMode AND ptrobj->LifePoint > 0) {
            Log_Info("[clover] Twinsen put back at (%d,%d,%d) in scene %d with no move: the controls his again", (int)ptrobj->Obj.X, (int)ptrobj->Obj.Y, (int)ptrobj->Obj.Z, (int)NumCube);
            ptrobj->Move = MOVE_MANUAL;
            ClearRealAngle(ptrobj);
        }
    } else {
        ClearFoudre();

        x = ptrobj->Obj.X;
        y = ptrobj->Obj.Y;
        z = ptrobj->Obj.Z;
        beta = ptrobj->Obj.Beta;

        SetAnim(NUM_PERSO, GEN_ANIM_RIEN);

        ptrobj->Obj.X = x;
        ptrobj->Obj.Y = y;
        ptrobj->Obj.Z = z;
        ptrobj->Obj.Beta = beta;

        SetComportement(Comportement);
    }

    ListVarGame[FLAG_CLOVER] = (S16)(memoclover - 1);
    ptrobj->LifePoint = MAX_LIFE_POINTS;
    MagicPoint = (U8)(MagicLevel * 20);

    TimerProto = 0;

    FlagWater = FALSE;

    nu = ptrobj->CarryBy;

    // on recentre Twinsen sur le pseudo sur lequel il se trouvait à la
    // dernière pos valide s'il n'était pas porté par un objet scénarique
    // ou un objet du decors pour qu'il ne reprenne pas en équilibre
    if (nu == -1) {
        // se positionne au coin 0,0 de la brick
        x = (ptrobj->Obj.X / SIZE_BRICK_XZ) * SIZE_BRICK_XZ;
        z = (ptrobj->Obj.Z / SIZE_BRICK_XZ) * SIZE_BRICK_XZ;

        // regarde sur quel type de pseudo on se trouve
        if (CubeMode == CUBE_EXTERIEUR) {
            S32 col1, col2;
            S32 dx = x >> 9; // div512
            S32 dz = z >> 9; // div512

            IndexMapPolyTested = dz * 64 * 2 + dx * 2;

            col1 = MapPolyGround[IndexMapPolyTested].CodeJeu;
            if (col1 == CJ_FOOT_WATER)
                col1 = 0;
            col1 |= MapPolyGround[IndexMapPolyTested].Col;

            col2 = MapPolyGround[IndexMapPolyTested + 1].CodeJeu;
            if (col2 == CJ_FOOT_WATER)
                col2 = 0;
            col2 |= MapPolyGround[IndexMapPolyTested + 1].Col;

            if (col1 OR col2) {
                if (MapPolyGround[IndexMapPolyTested].Sens) {
                    if (col1) {
                        x += (SIZE_BRICK_XZ - SIZE_BRICK_XZ / 4);
                        z += (SIZE_BRICK_XZ - SIZE_BRICK_XZ / 4);
                    } else {
                        x += (SIZE_BRICK_XZ / 4);
                        z += (SIZE_BRICK_XZ / 4);
                    }
                } else {
                    if (col1) {
                        x += (SIZE_BRICK_XZ - SIZE_BRICK_XZ / 4);
                        z += (SIZE_BRICK_XZ / 4);
                    } else {
                        x += (SIZE_BRICK_XZ / 4);
                        z += (SIZE_BRICK_XZ - SIZE_BRICK_XZ / 4);
                    }
                }
            } else {
                x += (SIZE_BRICK_XZ / 2);
                z += (SIZE_BRICK_XZ / 2);
            }

            // reajuste altitude au cas ou l'on soit sur un penché
            // (on a race-track mod's raised road, the road's own height: the ground under it may be the sea)
            RaceMod_FloorFor(ptrobj->Obj.Y); RaceMod_FloorForFoot();      // (on foot: the raised road his floor a step up only, as he walks -- RACEMOD.CPP)
            y = CalculAltitudeObjet(x, z, -1);
        } else {
            x += (SIZE_BRICK_XZ / 2);
            z += (SIZE_BRICK_XZ / 2);

            // reajuste altitude au cas ou l'on soit sur un penché
            GetShadow(x, ptrobj->Obj.Y, z);
            y = ShadowY;

            // pour reajuster les recouvrements pendant le GamePaused()
            ptrobj->Col = WorldColBrick(x, y, z);
        }

        Nxw = x;
        Nyw = y;
        Nzw = z;

        PtrReajustPos(PtrWorldColBrick(Nxw, Nyw, Nzw));
        RaceMod_FloorForNothing();

        ptrobj->Obj.X = Nxw;
        ptrobj->Obj.Y = Nyw;
        ptrobj->Obj.Z = Nzw;
    } else {
        if (nu & CARRY_BY_DECORS) {
            if (CubeMode == CUBE_EXTERIEUR) {
                // je suis porté par un objet du decors
                T_DECORS *decors;

                nu &= ~(CARRY_BY_DECORS);
                decors = &ListDecors[nu];

                // recentre Twinsen au bord de l'objet
                if (ptrobj->Obj.X + ptrobj->XMin < decors->XMin) {
                    ptrobj->Obj.X = decors->XMin - ptrobj->XMin;
                } else if (ptrobj->Obj.X + ptrobj->XMax > decors->XMax) {
                    ptrobj->Obj.X = decors->XMax - ptrobj->XMax;
                }

                if (ptrobj->Obj.Z + ptrobj->ZMin < decors->ZMin) {
                    ptrobj->Obj.Z = decors->ZMin - ptrobj->ZMin;
                } else if (ptrobj->Obj.Z + ptrobj->ZMax > decors->ZMax) {
                    ptrobj->Obj.Z = decors->ZMax - ptrobj->ZMax;
                }

                ptrobj->Obj.Y = decors->YMax + 1;
            }
        } else {
            // je suis porté par un objet scénarique
            T_OBJET *ptrobjt = &ListObjet[nu];

            // recentre Twinsen au milieu de l'objet
            ptrobj->Obj.X = ptrobjt->Obj.X;
            ptrobj->Obj.Z = ptrobjt->Obj.Z;
        }
    }

    ListBuggy[0].Speed = 0;
    MagicBall = -1;
    StartYFalling = 0;

    //	CameraCenter( 1 ) ;
    AffScene(AFF_ALL_FLIP);
    GamePaused(PAUSE_CLOVER);
    RestoreTimer();

    // to reinit ?
    GetDeltaMove(&RealFalling);
    GetDeltaMove(&RealShifting);
    GetDeltaMove(&SampleAlwaysMove);
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void SetComportement(U8 comportement) {
    U8 memogenbody;
    U16 memogenanim;
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];
    // (the race mod's no_suit=: the spacesuit's behaviours his own -- RACEMOD.CPP)
    extern S32 RaceMod_SuitFor(S32 comportement);
    comportement = (U8)RaceMod_SuitFor(comportement);

    if (comportement >= MAX_COMPORTEMENTS)
        return;
    // (the bike: its entity the race mod's -- none, and he stays on foot)
    if (comportement == C_VELO) {
        extern S32 RaceMod_BikeEntity(void);
        const S32 bike = RaceMod_BikeEntity();
        if (bike < 0)
            comportement = C_NORMAL;
        else
            ListComportement[C_VELO].PtrFile3d = LoadFile3D(bike);
    }

    switch (Comportement) // test ancien comportement
    {
    case C_PROTOPACK:
    case C_JETPACK:
        if (IsSamplePlaying(SAMPLE_PROTOPACK)) {
            HQ_StopOneSample(SAMPLE_PROTOPACK);
            ptrobj->SampleAlways = 0;
        }
        break;

    case C_BUGGY:
        // modifie MenuComportement de la conque
        ListMenuComp[3].Next = 0; // branche sur comp Normal
        // modifie MenuComportement Normal
        ListMenuComp[0].Previous = 3; // branche sur comp Conque
        break;
    }

    // Blindage Buggy lorsqu'appelée de MenuComportement
    if (ptrobj->Move == MOVE_BUGGY OR ptrobj->Move == MOVE_BUGGY_MANUAL) {
        // modifie MenuComportement de la conque
        ListMenuComp[3].Next = 0; // branche sur comp Normal
        // modifie MenuComportement Normal
        ListMenuComp[0].Previous = 3; // branche sur comp Conque
    }

    // ATTENTION: Changement d'arme traité au cas par cas
    switch (comportement) {
    case C_NORMAL:
    case C_SPORTIF:
    case C_AGRESSIF:
    case C_DISCRET:
        switch (Weapon) {
        case FLAG_SCAPHANDRE:
        case FLAG_CONQUE:
            Weapon = FLAG_BALLE_MAGIQUE;
            break;
        }
        break;

    case C_PROTOPACK:
    case C_JETPACK:
        ptrobj->GenBody = GEN_BODY_TUNIQUE;
        // Toujours la Balle Magique en ProtoPack/JetPack
        Weapon = FLAG_BALLE_MAGIQUE;
        break;

    case C_SCAPH_INT_NORM:
    case C_SCAPH_INT_SPOR:
    case C_SCAPH_EXT_NORM:
    case C_SCAPH_EXT_SPOR:
        ptrobj->GenBody = GEN_BODY_TUNIQUE;
        Weapon = FLAG_SCAPHANDRE;
        break;

    case C_CONQUE:
        ptrobj->GenBody = GEN_BODY_TUNIQUE;
        Weapon = FLAG_CONQUE;
        break;

    case C_BUGGY:
        ptrobj->GenBody = GEN_BODY_TUNIQUE;
        // modifie MenuComportement de la conque
        ListMenuComp[3].Next = 6; // branche sur comp Buggy
        // modifie MenuComportement Normal
        ListMenuComp[0].Previous = 6; // branche sur comp Buggy
        Weapon = FLAG_BALLE_MAGIQUE;
        break;

    case C_SKELETON:
        if (ProtectActif) {
            ToggleSortProtection();
        }
        break;
    }

    Comportement = comportement;
    PtrComportement = &ListComportement[comportement];

    ptrobj->PtrFile3D = PtrComportement->PtrFile3d;
    if (comportement == C_VELO)
        PtrComportement->AnimRien = SearchAnim(GEN_ANIM_RIEN, NUM_PERSO);

    memogenbody = ptrobj->GenBody;
    ptrobj->GenBody = NO_BODY;
    ptrobj->Obj.Body.Num = -1;

    // ATTENTION: répare un bug lorsqu'on change de cube en NO_BODY
    // mais cela peut avoir des effets secondaires, donc méfie Garçon !
    ptrobj->Obj.NextBody.Num = -1;

    InitBody(memogenbody, NUM_PERSO);

    memogenanim = ptrobj->GenAnim;

    ptrobj->GenAnim = NO_ANIM;

    // Est-ce un changement  de cube ?
    if (FlagReinit == 0) {
        // Test seulement en version jeu pour ne pas ecraser une
        // anim en SET_DIR Free lors d'un chargement d'une
        // sauvegarde
        if (!FlagLoadGame /*OR ptrobj->Move==MOVE_MANUAL*/) {
            ptrobj->FlagAnim = 0;
            InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, NUM_PERSO);
            ObjectSetFrame(&(ptrobj->Obj), 0);
        } else {
            InitAnim(memogenanim, ptrobj->FlagAnim, NUM_PERSO);
        }
    } else {
        // oui, alors on reprend à la frame memorisée juste
        // avant le changement de cube
        ptrobj->FlagAnim = 0;
        InitAnim(MemoAnim, MemoFlagAnim, NUM_PERSO);
        ClearExtra();
        ObjectSetFrame(&(ptrobj->Obj), MemoFrame);

        // InitAnim clears the foot the run is on, and the run sets one at three of its frames only: until the next, up to 0.4 s
        // into the new scene, a jump would be the one from a stand (upstream #746; the 1997 game's fault too)
        ptrobj->WorkFlags |= MemoFoot;
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
// reinitialise tout perso sans toucher à sa position

void RestartPerso() {
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];

    ptrobj->Move = MOVE_MANUAL;

    if (FlagReinit == 0)
        ptrobj->WorkFlags = 0;

    ptrobj->Flags = OBJ_FALLABLE + CHECK_ZONE + CHECK_OBJ_COL + CHECK_BRICK_COL + CHECK_CODE_JEU;

    ptrobj->Armure = 0;

    ptrobj->OffsetTrack = -1;
    ptrobj->LabelTrack = -1;
    ptrobj->OffsetLife = 0;
    ptrobj->ZoneSce = -1;

    ptrobj->Obj.LastOfsFrame = 0; // Force init anim
    ptrobj->GenAnim = 255;        // Sure is not same !
    ptrobj->Obj.Anim.Num = 255;   // Sure is not same !

    //	ptrobj->Obj.Beta = ValideBeta ;

    InitMove(&ptrobj->BoundAngle.Move, 0);

    SetComportement(SaveComportement);
    //	SetComportement( Comportement ) ;

    //NextAnim tjrs a "rien"
    ptrobj->NextGenAnim = GEN_ANIM_RIEN;
    ptrobj->AnimDial = GEN_ANIM_PARLE;

    if (MemoMove == MOVE_BUGGY_MANUAL OR MemoMove == MOVE_BUGGY) {
        ptrobj->Move = (U8)MemoMove;
        SetComportement(C_BUGGY);

        if (MemoMove == MOVE_BUGGY_MANUAL) {
            ptrobj->WorkFlags |= MANUAL_INTER_FRAME;
        }
    } else
        ptrobj->SampleAlways = 0;

    ptrobj->CarryBy = -1;

    FlagWater = FALSE;
    Pushing = FALSE;
    TimerProto = 0;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
/*	Call Every Change Cube	    */
#define ClearVarsCube() memset(ListVarCube, 0, MAX_VARS_CUBE)

/*══════════════════════════════════════════════════════════════════════════*
	  █▀▀▀▀ █▀▀▀▀ █▀▀▀█ █▀▀▀▀       ██▀▀▀ █▀▀▀▀ █▀▀▀▀ ██▄ █ █▀▀▀▀
	  ██ ▀█ ██▀▀  ██▀█▀ ██▀▀        ▀▀▀▀█ ██    ██▀▀  ██▀██ ██▀▀
	  ▀▀▀▀▀ ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void ClearFoudre(void) {
    S32 n;
    T_INCRUST_DISP *ptrdisp = ListIncrustDisp;

    for (n = 0; n < MAX_INCRUST_DISP; n++, ptrdisp++) {
        // au cas où on serait en palette eclair
        if (ptrdisp->Num != -1 AND(ptrdisp->Type & 0xFF) == INCRUST_ECLAIR) {
            ptrdisp->Num = -1;
            Palette(PtrPal);
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void ClearScene(void) {
    S32 n;
    T_INCRUST_DISP *ptrdisp = ListIncrustDisp;

    ClearExtra();
    ClearVarsCube();
    ClearAmbiance();

    ClearFoudre();
    for (n = 0; n < MAX_INCRUST_DISP; n++, ptrdisp++) {
        ptrdisp->Num = -1;
    }

    //	FlagPalettePcx = FALSE ;

    ClearDial();

    FlagRain = FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀

// Clean HQR si 2/3 de la place occupée
#define CleanHQR(hqr)                                \
    if (hqr && (hqr->FreeSize < (hqr->MaxSize / 3))) \
    HQR_Reset_Ressource(hqr)

void ClearHQRs(void) {
    CleanHQR(HQR_Anims);
    CleanHQR(HQR_Bodys);
    CleanHQR(HQR_ObjFix);

    if ((Sample_Driver_Enabled)
            AND(HQR_Samples)
                AND((HQR_Samples->FreeSize < (HQR_Samples->MaxSize / 2)) OR(PLAY_THE_END))) {
        HQ_StopSample();
        HQR_Reset_Ressource(HQR_Samples);
    }

    CleanHQR(HQRPtrAnim3DS);
    CleanHQR(HQRPtrSprite);
    CleanHQR(HQRPtrSpriteRaw);
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
void InitLoadedGame() {
    U8 nu;
    T_OBJET *ptrobj = ListObjet;

    if (ptrobj->GenBody == 255) {
        InitBody(NO_BODY, NUM_PERSO);
    } else {
        S32 frame = ptrobj->Obj.LastFrame;
        U32 foot = ptrobj->WorkFlags & (LEFT_JUMP | RIGHT_JUMP);

        SetComportement(Comportement);

        if (frame == -1)
            frame = 1;
        ObjectSetFrame(&(ptrobj->Obj), frame);

        // a save made in a run has the foot it is on, which InitAnim clears, but not Jumping, which DoDir arms at a run's first
        // frame only: every jump would be the one from a stand until he stops (upstream #746)
        if (ptrobj->GenAnim == GEN_ANIM_MARCHE) {
            ptrobj->WorkFlags &= ~(LEFT_JUMP | RIGHT_JUMP);
            ptrobj->WorkFlags |= foot;
            Jumping = 1024;
        }
    }

    PtrComportement = &ListComportement[Comportement];
    ptrobj->PtrFile3D = PtrComportement->PtrFile3d;

    // ajuste CarryBy pour Twinsen
    if ((ptrobj->CarryBy != -1)
            AND !(ptrobj->CarryBy & CARRY_BY_DECORS)) {
        nu = (U8)ptrobj->CarryBy;
        ptrobj->PtrZoneRail = (T_ZONE *)(uintptr_t)(U32)Distance2D(ListObjet[nu].Obj.X, ListObjet[nu].Obj.Z,
                                                                   ptrobj->Obj.X, ptrobj->Obj.Z);
    }

    InitLoadedObjs();

    switch (ListObjet[NUM_PERSO].Move) {
    case MOVE_BUGGY:
    case MOVE_BUGGY_MANUAL:
        PtrDoAnim(NUM_PERSO);
        break;
    }
}

/* Every object but the hero, as LoadContexte left them: their 3D files, bodies
   and animations found again, and what carries them. After a load
   (InitLoadedGame), and after a scene kept as it was left (SceneKeep_Resume). */
void InitLoadedObjs(void) {
    S32 x, y, z;
    U8 n, nu;
    T_OBJ_3D *ptr3d;
    T_OBJET *ptrobj = &ListObjet[1];

    for (n = 1; n < NbObjets; n++, ptrobj++) {
        // ajuste CarryBy
        if ((ptrobj->CarryBy != -1)
                AND !(ptrobj->CarryBy & CARRY_BY_DECORS)) {
            nu = (U8)ptrobj->CarryBy;
            ptrobj->PtrZoneRail = (T_ZONE *)(uintptr_t)(U32)Distance2D(ListObjet[nu].Obj.X, ListObjet[nu].Obj.Z,
                                                                       ptrobj->Obj.X, ptrobj->Obj.Z);
        }

        if (!(ptrobj->Flags & SPRITE_3D)) {
            ptr3d = &ptrobj->Obj;

            ptrobj->PtrFile3D = LoadFile3D(ptrobj->IndexFile3D);

            if (ptr3d->Body.Num != -1) {
                ptr3d->Body.Num = -1;         // pour forcer l'init
                InitBody(ptrobj->GenBody, n); // pour retrouver la ZV

                ptr3d->Anim.Num = SearchAnim(ptrobj->GenAnim, n);
                if (ptr3d->Anim.Num == -1) {
                    ptr3d->Anim.Num = SearchAnim(GEN_ANIM_RIEN, n);
                }
                ptrobj->PtrAnimAction = SearchPtrAnimAction;

                // on se blinde les fesses pour etre sûr de recalculer la frame
                ptr3d->Status |= FLAG_BODY;

                if (ptr3d->LastOfsIsPtr) {
                    ptr3d->LastFrame = ptr3d->NextFrame;
                    ptr3d->LastOfsFrame = ptr3d->NextOfsFrame;
                    ptr3d->LastOfsIsPtr = FALSE;
                }

                x = ptr3d->X;
                y = ptr3d->Y;
                z = ptr3d->Z;

                // pour passer outre le moteur
                // (vu qu'on va d'abord passer par le AffScene)
                ObjectSetInterDep(ptr3d);

                ptr3d->X = x;
                ptr3d->Y = y;
                ptr3d->Z = z;
            }
        } else {
            // c'est un sprite
            if (ptrobj->Obj.Body.Num != -1) {
                ptrobj->Obj.Body.Num = -1; // pour forcer l'init
                InitSprite(ptrobj->Sprite, ptrobj);
            }
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void LoadFile3dObjects() {
    U8 n;
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];

    // Init body Twinsen
    // Attention: Dangereux si Twinsen en body Special
    ptrobj->Obj.Body.Num = -1;
    InitBody(GEN_BODY_TUNIQUE, NUM_PERSO);

    ptrobj->GenAnim = GEN_ANIM_RIEN;
    SetComportement(Comportement);

    ptrobj = &ListObjet[1];

    for (n = 1; n < NbObjets; n++, ptrobj++) {
        if (!(ptrobj->Flags & SPRITE_3D)) {
            ptrobj->PtrFile3D = LoadFile3D(ptrobj->IndexFile3D);
        }

        StartInitObj(n);
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
// need: NewCube

// FlagChgCube == 1 : zone de chg cube recupere pos relative
// FlagChgCube == 2 : instruction chg cube positionne sur saved StartPos

// A cut-scene with a destination cube skipped by the menu key (ResetCinemaMode) goes there with no FlagChgCube -- the scene's own start,
// as a new game's -- so the arrival's autosave and the race game's story save (AffScene) never ran: a ferry's crossing skipped from
// Otringal to Celebration Island left both at Otringal, and the story's Continue after a game over there went back to Otringal (the user,
// 2026-11-28). The destination asked for, and whether this change arrived in it (not a load): it saves as any other scene change.
static S32 CinemaSkipCube = -1;
static S32 CinemaSkipArrived = 0;

// How long a change of scene takes, and what in it: a line in the log for each (the user, 2026-12-27, of the Desert's 56 and 61: "there seems
// to be a noticeable pause when switching cubes here") -- its parts of a millisecond and more, then its first frames, drawn (PERSO.CPP).
static U64 s_cubeFrom = 0, s_cubeMark = 0;
static char s_cubeParts[256];
static S32 s_cubeWas = -1, s_cubeFrames = -1;
static double CubeMs(U64 from, U64 to) { return (double)(to - from) * 1000.0 / (double)SDL_GetPerformanceFrequency(); }
static void CubePart(const char *what) {
    const U64 now = SDL_GetPerformanceCounter();
    const double ms = CubeMs(s_cubeMark, now);
    const size_t at = strlen(s_cubeParts);
    if (ms >= 1) snprintf(s_cubeParts + at, sizeof s_cubeParts - at, "%s%s %.0f", at ? ", " : "", what, ms);
    s_cubeMark = now;
}
// (each frame shown: the first ones after a change of scene, and what the change took)
void ChangeCube_FrameShown(void) {
    if (s_cubeFrames < 0) return;
    CubePart(s_cubeFrames == 0 ? "| first frames" : "+");
    if (++s_cubeFrames < 3) return;
    s_cubeFrames = -1;
    Log_Info("[cube] scene %d -> %d: %.0f ms to its third frame (%s)", (int)s_cubeWas, (int)NumCube, CubeMs(s_cubeFrom, s_cubeMark), s_cubeParts);
}

void ChangeCube() {
    T_OBJET *ptrobj = &ListObjet[NUM_PERSO];
    S32 oldcube;
    S32 flagload;
    S32 resume;

    RaceAim_Drop(); // (out of the laser pistol's free aim, the view as it was before it: RACEAIM.CPP)
    APtObj = ptrobj;
    s_cubeFrom = s_cubeMark = SDL_GetPerformanceCounter();
    s_cubeParts[0] = 0;
    s_cubeWas = NumCube;
    s_cubeFrames = 0;

    // (in his car, out of an outside scene: where the car stood, for getting out of it in a room with no car of its own -- BUGGY.CPP; by a
    // door, GereZoneChangeCube has said it already, before turning him)
    if (FlagChgCube != 1)
        BuggyLeavingScene();

    MemoMove = ptrobj->Move;
    LastCubeMode = CubeMode;
    // (the velodrome's hall, an outside scene of its own, is a room to whoever goes in or out of it: a door, its fade with it -- RACEHALL.INC)
    extern S32 RaceMod_HallScene(S32 scene);
    const S32 hallLeft = RaceMod_HallScene(NumCube), hallIn = RaceMod_HallScene(NewCube);
    if (hallLeft OR hallIn) LastCubeMode = CUBE_INTERIEUR;

    oldcube = NumCube;
    NumCube = NewCube;

    // cubetrace: log the cube-to-cube flow as it happens, so a playthrough (or the demo reel)
    // traces out the game's progression map. `-1` old cube is a fresh load/new game.
    if (DbgCubeTrace)
        Log_Info("[cube] island %d: %d -> %d%s", (int)Island, (int)oldcube, (int)NumCube,
                 FlagLoadGame ? " (load)" : "");

    // reinitialisation du générateur de nombres aléatoires.
    // Retail seeds from TimerRefHR (a wall-clock interval). In the attract reel
    // (DemoSlide), that made each cube reseed from a host-speed-dependent value,
    // so the scripted demo's RNG-driven wanderers (most visibly the Desert
    // Island bat) branched differently per host -- the bug PR #249 tried to fix
    // by zeroing TimerRefHR in BeginDemoSlide() (works only under --fixed-dt;
    // ManageTime inside FadeToBlack banks the clock right back in for the
    // SHIFT+D / idle-attract path, and later cube transitions keep diverging).
    // Demo_RngSeed swaps the source to NewCube while DemoSlide -- canonical per
    // cube, deterministic on every host. Normal play unchanged. See issue #176.
    {
        /* On the --load path TimerRefHR here is boot-elapsed wall time, because LoadGame
           installs the savegame's clock further down this function. A replay therefore
           cannot reach this line on the reading the recording reached it on, and asks the
           recorder for the seed instead. Outside a replay this changes nothing. */
        U32 seed = Demo_RngSeed(DemoSlide, TimerRefHR, NewCube);
        Record_SeedHook(&seed);
        Rnd_Seed(seed);
    }

    if (FlagChgCube)
        SaveTimer();
    //	if( !FlagLoadGame )	SaveTimer() ;

    // Indique que l'on doit reprendre l'anim à la frame où elle en est
    // après avoir changé de cube

    // Pourquoi ce test ????????????
    //	if( FlagReajustPosTwinsen )
    FlagReinit = FlagChgCube;
    //	else	FlagReinit = FALSE ;

    if (FlagReinit) {
        // Mémorise anim et frame à restaurer après le changement
        // de cube
        MemoAnim = ptrobj->GenAnim;
        MemoFlagAnim = ptrobj->FlagAnim;
        MemoFrame = ptrobj->Obj.LastFrame;
        MemoFoot = ptrobj->WorkFlags & (LEFT_JUMP | RIGHT_JUMP);

        if (MemoFrame < ptrobj->Obj.NbFrames - 2)
            MemoFrame++;

        if (MemoFrame >= ptrobj->Obj.NbFrames - 1) {
            MemoFrame = ptrobj->Obj.LoopFrame;
        }
    }

    // clear
    //	HQ_StopSample() ;

    //	FreeGrille() ;

    /* scene_keep (#538): the scene left through a zone is kept, before its
       loops are stopped and it is cleared; off, this does nothing. */
    SceneKeep_Leave(oldcube);

    // (but the scene's actors' loops, each by its own voice: the next scene's actors are read over these (LoadScene, InitObject) with no
    // word to the mixer, and a car's engine went on where it stood, held by no one, for good -- heard as Twinsen's car's engine once he
    // got out, the user, 2026-12-20. His own goes on into the next scene with him.)
    for (S32 n = 1; n < NbObjets; n++)
        StopObjectLoop((U8)n);
    ClearScene();

    // perso reinit

    ptrobj->Move = MOVE_MANUAL;
    ptrobj->ZoneSce = -1;
    ptrobj->OffsetLife = 0;
    ptrobj->OffsetTrack = -17;
    ptrobj->LabelTrack = -1;

    ManageSystem(); // for streaming

    // lance usine
    // (the palette the screen shows before the scene's own is chosen -- ChoicePalette, in LoadScene: a scene drawn in colours of its own
    // next door to its island's, the same island's number, changes it with no fade below)
    const S32 palBefore = LastIdxPalette;
    CubePart("leaving");
    LoadScene(NewCube);
    CubePart("scene");
    // (the race mod's actors past the cube's edges, put there: RACEMOD.CPP cube_shift_marks)
    { extern void RaceMod_ScenePastEdge(void); RaceMod_ScenePastEdge(); }

    /* CubeMode is only known once the scene header is parsed, and the buffers
       resized here have to be in place before InitGrille fills them below. */
    Res_ApplySceneRenderSize();

    ManageSystem(); // for streaming

    if (LastCubeMode != CubeMode
                            OR PLAY_THE_END) {
        ClearHQRs();
    }

    CubePart("size");
    InitDial(START_FILE_ISLAND + Island); // Pas Mini
    CubePart("texts");

    ManageSystem(); // for streaming

    // (an inside scene: its island's race file, where another island's or none is loaded -- RACEMOD.CPP RaceMod_IslandInside; an outside
    // scene's is chosen in InitGrilleExt)
    if (CubeMode == CUBE_INTERIEUR) { extern void RaceMod_IslandInside(S32 island); RaceMod_IslandInside(Island); }

    // load gri

    PtrInitGrille(NewCube); /*	HQR	*/
    CubePart("ground");
    // (the scene's zones -- and points -- a weather's island file has elsewhere: RACEMOD.CPP zone_dy=, now its file and race file are read)
    { extern void RaceMod_SceneZones(void); RaceMod_SceneZones(); }

    /* A scene kept as it was left comes back instead of starting afresh:
       its objects are not initialised here, SceneKeep_Resume below puts
       them back. Always FALSE with scene_keep off. */
    resume = SceneKeep_Arrive();

    ManageSystem(); // for streaming

    if (!FlagLoadGame) {
        if (FlagChgCube == 1) {
            SceneStartX = NewPosX;
            SceneStartY = NewPosY;
            SceneStartZ = NewPosZ;
        }

        if (FlagChgCube == 2 OR FlagChgCube == 0) {
            SceneStartX = CubeStartX;
            SceneStartY = CubeStartY;
            SceneStartZ = CubeStartZ;
        }

        if (FlagChgCube != 3) {
            ptrobj->Obj.X = SceneStartX;
            ptrobj->Obj.Y = SceneStartY;
            ptrobj->Obj.Z = SceneStartZ;
        }

        StartYFalling = 0; // init falling Y when fall
        FlagClimbing = FALSE;
        PtrZoneClimb = NULL;
    }

    SetLightVector(AlphaLight, BetaLight, 0);

    SaveComportement = Comportement;
    //	ValideBeta = ptrobj->Obj.Beta ;

    extern S32 RaceMod_OnFoot(void);
    if (FlagReajustPosTwinsen
            AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                AND(ptrobj->CarryBy == -1 OR !(ptrobj->CarryBy & CARRY_BY_DECORS))) {
        // Recale Twinsen pour eviter de rentrer dans une collision
        if (CubeMode == CUBE_EXTERIEUR) {
            ShadowX = SceneStartX;
            // (a scene that starts on a race-track mod's raised road starts on it, not on the ground under it)
            RaceMod_FloorFor(SceneStartY); RaceMod_FloorForFoot();      // (on foot: the raised road his floor a step up only, as he walks -- RACEMOD.CPP)
            // (a race-track mod's Twinsen out of his car exploring -- on_foot=, RACEMOD.CPP: from the height he came in at, onto the top of
            // the floor he is in there; from the ground he went through the temple's floors into the sea under them)
            ShadowY = RaceMod_OnFoot() ? SceneStartY : CalculAltitudeObjet(SceneStartX, SceneStartZ, 0);
            ShadowZ = SceneStartZ;
        } else
            GetShadow(SceneStartX, SceneStartY, SceneStartZ);

        Nxw = ShadowX;
        Nyw = ShadowY;
        Nzw = ShadowZ;

        PtrReajustPos(PtrWorldColBrick(Nxw, Nyw, Nzw));
        RaceMod_FloorForNothing();

        ptrobj->Obj.X = Nxw;
        ptrobj->Obj.Y = Nyw;
        ptrobj->Obj.Z = Nzw;
    } else {
        ptrobj->Obj.X = SceneStartX;
        ptrobj->Obj.Y = SceneStartY;
        ptrobj->Obj.Z = SceneStartZ;
    }
    // (... and onto the floor he came in inside, carried by the decor or not: RACEMOD.CPP RaceMod_FootArrive)
    { extern void RaceMod_FootArrive(void); RaceMod_FootArrive(); }

    RestartPerso();

    if (!FlagLoadGame) {
        CubePart("start");
        if (!resume)
            StartInitAllObjs();
        CubePart("actors");

        if (!FlagDrawHorizon
                    OR CubeMode +
                LastCubeMode !=
            2) {
            FlagFade = TRUE;
        } else if (FlagBlackPal AND !FlagFade) {
            FlagPal = TRUE;
        } else if (ConsoleCubeJump AND !FlagFade) {
            // (a console `cube` jump, outside to outside: no fade, so the screen kept the island before's palette -- the test
            // harness's storm Citadel was shown in the normal one, OpenGL's pictures with it, the software's saved with PtrPal,
            // 2026-11-21. The game's own changes of island pass through a fade. Synced at once: through FlagPal, which AffScene takes
            // up after it has presented, the new scene's first frame was still in the old colours, 2026-12-24)
            PaletteSync(PtrPal);
        } else if (LastIdxPalette != palBefore AND !FlagFade) {
            // (a door between two outside scenes of one island whose palettes differ -- ISLANDS.TXT's palette lines: the Elevator
            // Platform's lift up into the cloud over it, scene 406, LBA Assembler's Heaven -- no fade either, so the screen kept the
            // platform's colours: the cloud olive, its sky teal, 2026-12-12; synced at once, as above)
            PaletteSync(PtrPal);
        }
    }
    ConsoleCubeJump = FALSE;

    ManageSystem(); // for streaming

    NbLittleKeys = 0;
    MagicBall = -1;
    LastJoyFlag = TRUE;
    FirstTime = AFF_ALL_FLIP;
    CameraZone = FALSE;
    CameraZoneNow = CameraZoneLet = -1;
    CameraZoneArrive = TRUE;
    /* A new scene is a cut for the interior follow, however it was entered. A door places the
       camera below with CameraCenter(0), which keeps the follow's state, so without this a room
       that opens inside a camera zone glided in from the room just left. */
    FollowCamIsoGlideReset();
    NewCube = -1;

    SamplePlayed = 2 + 4 + 8; // joue le premier sample en 1er
    TimerNextAmbiance = 0;

    // (into the velodrome's hall, the view in from its door, behind him; out of it, the one he went in with as near as can be: the door, from
    // in front of him)
    if (FlagChgCube == 1 AND hallLeft AND !hallIn AND !FollowCamera AND CubeMode == CUBE_EXTERIEUR) {
        AddBetaCam = 2048;
        CameraCenter(2);
    } else if (FlagChgCube == 2 OR FlagChgCube == 0 OR hallIn) {
        /* cam_scene_carry: the Auto camera arrives behind the hero with the
         * player's pitch, and his pan when both scenes are outdoors, instead
         * of being recentred. */
        if (!FollowCamCarryIntoScene())
            CameraCenter(1);
    } else {
        StartXCube = ListObjet[NumObjFollow].Obj.X / SIZE_BRICK_XZ;
        StartYCube = (ListObjet[NumObjFollow].Obj.Y + SIZE_BRICK_Y) / SIZE_BRICK_Y;
        StartZCube = ListObjet[NumObjFollow].Obj.Z / SIZE_BRICK_XZ;

        /* Two outdoor scenes joined by a zone are one walk as far as the camera
         * is concerned, and that case is left exactly as it was. Coming out of
         * an interior is an arrival, which cam_scene_carry has the Auto camera
         * take. */
        if (LastCubeMode == CUBE_EXTERIEUR OR !FollowCamCarryIntoScene())
            FollowCamWalkIntoScene();
    }

    SetLightVector(AlphaLight, BetaLight, 0);

    if (StopLastMusic)
        StopMusic();

    if (CubeJingle == 255) {
        NextMusic = -1; // Coupe Empilage du cube précédent
    }

    RazListPartFlow();

    // determine quelle est la monnaie courante
    if (MONEY_ZLITOS)
        TabInv[FLAG_MONEY].IdObj3D = 1;
    else
        TabInv[FLAG_MONEY].IdObj3D = 0;

    NumBuggy &= ~(BUGGY_PRESENT);

    if (FlagLoadGame) {
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS)
        if ((NumVersion & MASK_NUM_VERSION) != NUM_VERSION) {
            Message("Warning: Sauvegarde trop ancienne. Je vais tenter de la charger, mais méfie !!", TRUE);

            flagload = LoadGameOldVersion();
            //			flagload = FALSE ;	// en essai
        } else
            flagload = LoadGame();
#else
        flagload = LoadGame();
#endif

        /* Issue #62 harness: surface flagload before any post-load step that might
         * crash, so the driver script always sees the load outcome. */
        if (SaveLoadTestMode) {
            fprintf(stdout, "SAVE_LOAD_TEST: stage=after_loadgame flagload=%d numcube=%d\n",
                    (int)flagload, (int)NumCube);
            fflush(stdout);
        }

        if (flagload == LOADGAME_ERR_CONTEXT) {
            /* The objects may be half the save's and half the scene's, with
               neither set up: load the scene again, as if it were walked into.
               LoadGameCheck turns nearly every such file away before this. */
            Log_Error("save: \"%s\" could not be loaded; scene %d starts afresh", GamePathname, (int)NumCube);
            FlagLoadGame = FALSE;
            FlagChgCube = 0;
            NewCube = NumCube;
            ChangeCube();
            return;
        }

        if (!flagload)
            InitLoadedGame();
        else {
            LoadFile3dObjects();
        }

        CheckProtoPack();

        NewCube = -1;
    } else {
        /* After RazListPartFlow and the buggy's flag above, which would
           undo what it puts back, and before the Protective spell is cast
           again below. */
        if (resume)
            SceneKeep_Resume();

        RestoreTimer();

        // Si le Sort de protection était actif, on le réactive
        if (ProtectActif) {
            ProtectActif = 0; // vu que la fonction s'appelle Toggle....
            ToggleSortProtection();
        }
    }

    if (MemoMove == MOVE_BUGGY_MANUAL OR MemoMove == MOVE_BUGGY) {
        ptrobj->Move = (U8)MemoMove;
        SetComportement(C_BUGGY);

        if (MemoMove == MOVE_BUGGY_MANUAL) {
            ptrobj->WorkFlags |= MANUAL_INTER_FRAME;
        }
    }

    ManageSystem(); // for streaming

    // Ok, changement de cube terminé
    FlagReinit = 0;

    LastValidePos = ValidePos = FALSE;
    ptrobj->CarryBy = -1;

    // (a skipped cut-scene's destination reached: saved as a scene change -- CinemaSkipCube)
    if (CinemaSkipCube >= 0) {
        CinemaSkipArrived = (NumCube == CinemaSkipCube AND !FlagLoadGame);
        CinemaSkipCube = -1;
    }

#ifndef LBA2_RENDERER_HOST // (the editor's renderer has no game loop to freeze: PERSO.CPP is not in it)
    SceneFreeze_NewScene();
#endif
    CubePart("rest");
}

/*══════════════════════════════════════════════════════════════════════════*
	  █▀▀▀▀ █▀▀▀█ █     █      █    ██▀▀▀  █    █▀▀▀█ ██▄ █ ██▀▀▀
	  ██    ██  █ ██    ██     ██   ▀▀▀▀█  ██   ██  █ ██▀██ ▀▀▀▀█
	  ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀▀  ▀▀   ▀▀▀▀▀  ▀▀   ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void InitHitExtraPof(S32 x, S32 y, S32 z, S32 hitforce) {
    S32 nb = 0;

    while (hitforce >= 1 AND nb < MAX_HIT_POFS) // on limite à 5 étoiles
    {
        // Beta drawn before alpha, as the 1997 build draws them; inside the
        // argument list the order is the compiler's choice.
        const S32 rnd_beta = MyRnd((1024 * MUL_ANGLE));
        const S32 rnd_alpha = MyRnd((256 * MUL_ANGLE));
        InitExtraPof(x, y, z, 0,
                     rnd_alpha + (128 * MUL_ANGLE),
                     rnd_beta,
                     50, 20,
                     POF_CHOC_SCALE, POF_CHOC_SCALE, 0, POF_CHOC_TIMER, POF_CHOC_DUREE);

        hitforce -= 5;
        nb++;
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void HitObj(U8 numhitter, U8 num, S32 hitforce, S32 beta) {
    S32 memo;
    T_OBJET *ptrobjt;

    ptrobjt = &ListObjet[num];

    // a race-track mod's opponent hit by Twinsen (his magic ball from the car): stopped as the race's own balls stop it (RACEMOD.CPP)
    { extern S32 RaceMod_OpponentStruck(U8 num, U8 hitter); if (RaceMod_OpponentStruck(num, numhitter)) return; }
    // a clockwork hen of the Francos' barley field hit by anything: it bursts (RACEHENS.CPP)
    if (RaceHens_Struck(num)) return;
    // ... and Twinsen's race car flying a jump: its hit animation would end the flight in the air (RACEMOD.CPP RaceMod_InFlight)
    if (num == NUM_PERSO AND RaceMod_InFlight())
        return;

    if (ptrobjt->Flags & NO_CHOC)
        return;
    if (ptrobjt->LifePoint <= 0)
        return;
    if (ptrobjt->WorkFlags & FRAME_SHIELD)
        return;
    if (num == NUM_PERSO AND GodMode) // GOD cheat: ignore combat damage
        return;

    // SENDELL cheat: Twinsen one-shots anything he can legitimately hit
    // (NO_CHOC / already-dead targets are already filtered out above).
    if (OnePunch AND numhitter == NUM_PERSO AND num != NUM_PERSO) {
        ptrobjt->HitBy = numhitter;
        ptrobjt->LifePoint = 0;
        return;
    }

    // Blindage MécaPingouin lorsque Twinsen est en automatique
    if (num == NUM_PERSO AND numhitter == NUM_PERSO AND ptrobjt->Move == NO_MOVE) {
        return;
    }

    ptrobjt->HitBy = numhitter;

    if (ptrobjt->Armure <= hitforce
                               AND ptrobjt->Armure < 51) {
        hitforce -= ptrobjt->Armure;
        const S32 raceCar = num == NUM_PERSO && RaceMod_CarHit(); // a race-track mod's car is stopped dead instead (RACEMOD.CPP)

        if ((ptrobjt->GenAnim == GEN_ANIM_CHOC)
                OR(ptrobjt->GenAnim == GEN_ANIM_CHOC2)) {
            memo = ptrobjt->Obj.LastFrame;
            ptrobjt->Obj.LastFrame = 1 - 1;

            if (ptrobjt->PtrAnimAction != 0) {
                GereAnimAction(ptrobjt, num);
            }
            ptrobjt->Obj.LastFrame = memo;
        } else {
            if ((beta != -1)
                    AND !(ptrobjt->WorkFlags & TRACK_MASTER_ROT)) {
                InitBoundAngleMove(&ptrobjt->BoundAngle,
                                   0,
                                   beta,
                                   beta);
            }

            if (!(Rnd_Next() & 1))
                InitAnim(GEN_ANIM_CHOC, ANIM_ALL_THEN, num);
            else
                InitAnim(GEN_ANIM_CHOC2, ANIM_ALL_THEN, num);
        }

        /* effet special choc */
        /* etoile */
        InitHitExtraPof(ptrobjt->Obj.X,
                        ptrobjt->Obj.Y + ptrobjt->YMax + 1,
                        ptrobjt->Obj.Z,
                        hitforce);

        if (num == NUM_PERSO) {
            LastJoyFlag = TRUE;
        }

        if (raceCar) hitforce = 0;
        ptrobjt->LifePoint -= hitforce;

        /* attention dans l'outil LifePoint est un word
		si ca devient un U8 pas de signe */
        if (ptrobjt->LifePoint < 0)
            ptrobjt->LifePoint = 0;
    } else {
        if (ptrobjt->GenAnim == GEN_ANIM_ENCAISSE) {
            memo = ptrobjt->Obj.LastFrame;
            ptrobjt->Obj.LastFrame = 1 - 1;

            if (ptrobjt->PtrAnimAction != 0) {
                GereAnimAction(ptrobjt, num);
            }
            ptrobjt->Obj.LastFrame = memo;
        } else {
            InitAnim(GEN_ANIM_ENCAISSE, ANIM_ALL_THEN, num);
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void FoudroieObj(U8 numhitter, U8 num, S32 armure) {
    S32 memo;
    T_OBJET *ptrobjt;

    ptrobjt = &ListObjet[num];

    if (ptrobjt->Flags & NO_CHOC)
        return;
    if (ptrobjt->LifePoint <= 0)
        return;
    if (num == NUM_PERSO AND GodMode) // GOD cheat: ignore combat damage
        return;
    // a race-track mod's race: lightning stops Twinsen's car as a land mine does, and kills no one (RACEMOD.CPP)
    if (num == NUM_PERSO AND RaceMod_NoHarm()) {
        RaceMod_CarHit();
        InitHitExtraPof(ptrobjt->Obj.X, ptrobjt->Obj.Y + ptrobjt->YMax + 1, ptrobjt->Obj.Z, armure);
        return;
    }

    ptrobjt->HitBy = numhitter;

    if (ptrobjt->Armure <= armure
                               AND ptrobjt->Armure < 51) {
        /* effet special choc */
        /* etoile */
        InitHitExtraPof(ptrobjt->Obj.X,
                        ptrobjt->Obj.Y + ptrobjt->YMax + 1,
                        ptrobjt->Obj.Z,
                        armure);

        ptrobjt->LifePoint = 0;
    } else {
        if (ptrobjt->GenAnim == GEN_ANIM_ENCAISSE) {
            memo = ptrobjt->Obj.LastFrame;
            ptrobjt->Obj.LastFrame = 1 - 1;
            if (ptrobjt->PtrAnimAction != 0) {
                GereAnimAction(ptrobjt, num);
            }
            ptrobjt->Obj.LastFrame = memo;
        } else {
            InitAnim(GEN_ANIM_ENCAISSE, ANIM_ALL_THEN, num);
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

S32 CheckZvOnZv(U8 numobj, U8 numobjt) {
    T_OBJET *ptrobj;
    T_OBJET *ptrobjt;
    S32 x0, y0, z0, x1, y1, z1;
    S32 xt0, yt0, zt0, xt1, yt1, zt1;

    ptrobj = &ListObjet[numobj];

    x0 = Nxw + ptrobj->XMin;
    x1 = Nxw + ptrobj->XMax;
    y0 = Nyw + ptrobj->YMin;
    y1 = Nyw + ptrobj->YMax;
    z0 = Nzw + ptrobj->ZMin;
    z1 = Nzw + ptrobj->ZMax;

    ptrobjt = &ListObjet[numobjt];

    xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
    xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
    yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
    yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
    zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
    zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

    if (x0<xt1
               AND x1>
            xt0
                AND y0 <= (yt1 + 1)
                              AND y0 > (yt1 - SIZE_BRICK_Y)
                                           AND y1 > yt0
                                                        AND z0<zt1
                                                                   AND z1>
                                                            zt0) {
        return TRUE;
    }

    return FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

/* The last place Twinsen stood on a floor of this indoor scene, and his way back to it
   from the scene's bottom: nothing there stops his fall or ends it, he hung there,
   falling, for good. (See PushedIntoWall below; whatever else puts him through a wall.) */
static S32 StoodCube = -1, StoodX, StoodY, StoodZ;

static void FellOutOfRoom() {
    extern S32 RaceMod_Active(void);
    T_OBJET *hero = &ListObjet[NUM_PERSO];

    if (CubeMode != CUBE_INTERIEUR OR Comportement == C_BUGGY OR !(hero->Flags & CHECK_BRICK_COL))
        return;

    if (!(hero->WorkFlags & (FALLING | ANIM_MASTER_GRAVITY)) AND hero->CarryBy == -1 AND Nyw > 0
            AND WorldColBrick(Nxw, Nyw - 1, Nzw) AND WorldColBrickFull(Nxw, Nyw, Nzw, hero->YMax) != 1) {
        StoodCube = NumCube;
        StoodX = Nxw;
        StoodY = Nyw;
        StoodZ = Nzw;
        return;
    }

    if ((hero->WorkFlags & FALLING) AND Nyw <= 0 AND StoodCube == NumCube AND RaceMod_Active()) {
        Log_Info("[hero] fell to the bottom of scene %d at (%d,%d): back at (%d,%d,%d), where he last stood",
                 (int)NumCube, (int)Nxw, (int)Nzw, (int)StoodX, (int)StoodY, (int)StoodZ);
        Nxw = StoodX;
        Nyw = StoodY;
        Nzw = StoodZ;
        hero->WorkFlags &= ~FALLING;
        StartYFalling = 0;
        InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, NUM_PERSO);
    }
}

/* Twinsen on foot indoors, pushed out of an actor's box: not into a wall -- on that
   side he stays where he was, in the box's way until it is past him. The way out is the
   shorter one, whatever is there, and the walls are looked at before the second push of
   a step (him in the air), not after it: in the corner of a lift's shaft he was put
   into the wall behind it as the lift came down, and fell to the bottom of the scene
   inside it -- the user, 2026-12-30, the refinery's boiler house: "Twinsen is currently
   stuck, we should prevent this". */
static void PushedIntoWall(S32 coin) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];

    if (CubeMode != CUBE_INTERIEUR OR Comportement == C_BUGGY OR !(hero->Flags & CHECK_BRICK_COL))
        return;

    if (WorldColBrickFull(Nxw, OldY, Nzw, hero->YMax) != 1
            OR WorldColBrickFull(OldX, OldY, OldZ, hero->YMax) == 1)
        return;

    if (coin < 2)
        Nxw = OldX;
    else
        Nzw = OldZ;
}

S32 CheckObjCol(U8 numobj) {
    S32 flagy;
    S32 angle, angle2;
    T_OBJET *ptrobj;
    T_OBJET *ptrobjt;
    S32 x0, y0, z0, x1, y1, z1;
    S32 xt0, yt0, zt0, xt1, yt1, zt1;
    S32 dx, dz;
    U8 n;

    ptrobj = &ListObjet[numobj];
    /*
	x0 = Nxw + ptrobj->XMin ;
	x1 = Nxw + ptrobj->XMax ;
*/
    y0 = Nyw + ptrobj->YMin;
    y1 = Nyw + ptrobj->YMax;

    /*	z0 = Nzw + ptrobj->ZMin ;
	z1 = Nzw + ptrobj->ZMax ;
*/
    ptrobjt = ListObjet;

    ptrobj->ObjCol = 255;

    for (n = 0; n < NbObjets; n++, ptrobjt++) {
        // Je sais c'est pas optimisé mais c'est necessaire si l'une ou
        // l'autre des coordonnees a ete modifiée dans la boucle pour
        // un objet précedent !
    test_obj_zv:
        flagy = FALSE;

        x0 = Nxw + ptrobj->XMin;
        x1 = Nxw + ptrobj->XMax;
        z0 = Nzw + ptrobj->ZMin;
        z1 = Nzw + ptrobj->ZMax;

        if ((n != numobj)
                AND(ptrobjt->Obj.Body.Num != -1)
            //		AND (!(ptrobj->Flags&INVISIBLE))
            AND(ptrobjt->CarryBy != numobj)
                AND !(numobj == NUM_PERSO AND RaceMod_BikeThrough(n))   /* on the bike on the velodrome's boards, its riders: the bike's own brush with them (RACEBIKE.INC) */
                AND !RaceMod_FerryHull(numobj, n) /* the car ferry's hull, him or his car on its deck (car_ferry=) */
                AND !RaceMod_NoCollide(n)         /* a race-track mod's mushrooms, penguins and oil slicks (RACEMOD.CPP) */
                AND !(numobj == NUM_PERSO AND (RaceMod_JetGhost() OR RaceMod_Seated() OR RaceMod_LedWalk()))) {   /* ... and its super jet-pack, through everything; Twinsen seated, held on his seat; led by a script's walk */
            xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
            xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
            yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
            yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
            zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
            zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

            if (x0<xt1
                       AND x1>
                    xt0
                        AND y0<yt1
                                   AND y1>
                            yt0
                                AND z0<zt1
                                           AND z1>
                                    zt0) {
                if (numobj == NUM_PERSO AND RaceMod_CarThrough(n))
                    continue;

                ptrobj->ObjCol = n;

                // On ne veut pas ejecter un wagon des rails
                // Mais on veut connaitre ses collisions !!!
                // (je sais, je suis capricieux)
                if (ptrobj->Move == MOVE_WAGON
                                        AND !(ListObjet[n].Flags & SPRITE_3D))
                    return n;

                if (ptrobjt->Flags & OBJ_CARRIER) {
                    if ((y0 <= (yt1 + 1)) // CheckZvOnZv( numobj, n )
                        AND(y0 > (yt1 - SIZE_BRICK_Y /*/2*/))) {
                        // je marche sur un transporteur */
                        Nyw = yt1 - ptrobj->YMin + 1;

                        if (ptrobj->CarryBy != n AND ptrobj->Move != MOVE_WAGON) // Ne peut pas être porté !!!!
                        // ne devrait jamais arriver ici
                        {
                            // Attention, on mémorise le beta de l'objet qui nous porte
                            ptrobj->OldBeta = (GetAngle2D(ptrobjt->Obj.X, ptrobjt->Obj.Z, Nxw, Nzw) - ptrobjt->Obj.Beta) & 4095;

                            ptrobj->PtrZoneRail = (T_ZONE *)(uintptr_t)(U32)Distance2D(ptrobjt->Obj.X, ptrobjt->Obj.Z, Nxw, Nzw);
                            ptrobj->CarryBy = n;
                        }
                        continue;
                    }
                } else {                  // je marche sur quelqu'un
                    if ((y0 <= (yt1 + 1)) // CheckZvOnZv( numobj, n )
                        AND(y0 > (yt1 - SIZE_BRICK_Y))
                            AND !(ptrobjt->Flags & SPRITE_3D)
                                AND(ptrobjt->GenAnim != GEN_ANIM_CHOC)
                                    AND(ptrobjt->GenAnim != GEN_ANIM_CHOC2)
                                        AND(ptrobjt->GenAnim != GEN_ANIM_ENCAISSE)) {
                        HitObj(numobj, n, 1, -1);
                        flagy = TRUE;
                    }
                }

                angle2 = angle = GetAngle2D(Nxw, Nzw,
                                            ptrobjt->Obj.X, ptrobjt->Obj.Z);

                // test obj pushable
                if ((ptrobjt->Flags & PUSHABLE)
                        AND !(ptrobj->Flags & PUSHABLE)                              // protect reaction en chaine
                    AND(!IsBuggyPresent() OR n != NUM_BUGGY OR numobj != NUM_PERSO)) // Twinsen ne peut pas pousser le buggy
                {
                    if (numobj == NUM_PERSO) {
                        if (abs(ptrobj->Obj.Beta - angle2) > 2048) {
                            angle2 -= MAX_ANGLE;
                        }

                        if (abs(ptrobj->Obj.Beta - angle2) <= 1024) {
                            Pushing = n;
                        }
                    }

                    ptrobjt->Coord.Push.PushY = 0;

                    if (ptrobjt->Flags & MINI_ZV) { // magouille boxxle align pos
                        if (angle >= (128 * MUL_ANGLE) AND angle < (384 * MUL_ANGLE))
                            if (ptrobj->Obj.Beta >= (128 * MUL_ANGLE) AND ptrobj->Obj.Beta < (384 * MUL_ANGLE))
                                ptrobjt->Coord.Push.PushX = SIZE_BRICK_XZ / 8;
                        if (angle >= (384 * MUL_ANGLE) AND angle < (640 * MUL_ANGLE))
                            if (ptrobj->Obj.Beta >= (384 * MUL_ANGLE) AND ptrobj->Obj.Beta < (640 * MUL_ANGLE))
                                ptrobjt->Coord.Push.PushZ = -SIZE_BRICK_XZ / 8;
                        if (angle >= (640 * MUL_ANGLE) AND angle < (896 * MUL_ANGLE))
                            if (ptrobj->Obj.Beta >= (640 * MUL_ANGLE) AND ptrobj->Obj.Beta < (896 * MUL_ANGLE))
                                ptrobjt->Coord.Push.PushX = -SIZE_BRICK_XZ / 8;
                        if (angle >= (896 * MUL_ANGLE) OR angle < (128 * MUL_ANGLE))
                            if (ptrobj->Obj.Beta >= (896 * MUL_ANGLE) OR ptrobj->Obj.Beta < (128 * MUL_ANGLE))
                                ptrobjt->Coord.Push.PushZ = SIZE_BRICK_XZ / 8;
                    } else { // induit deplacement avant reajustement ?

                        ptrobjt->Coord.Push.PushX = Nxw - ptrobj->OldPosX;
                        ptrobjt->Coord.Push.PushZ = Nzw - ptrobj->OldPosZ;
                    }
                }

                // joli mais ne fonctionne qu'avec
                // des ZV carres

                // donc rustine tempo
                //			if( ptrobjt->XMax-ptrobjt->XMin ==
                //			    ptrobjt->ZMax-ptrobjt->ZMin )

                /*
			if( (ptrobjt->XMax-ptrobjt->XMin ==
			    ptrobjt->ZMax-ptrobjt->ZMin )
			    AND
			    (ptrobj->XMax-ptrobj->XMin ==
			    ptrobj->ZMax-ptrobj->ZMin) )
			{   // si ZV carre


				if( angle >= 128 AND angle < 384 )
					Nxw = xt0 - ptrobj->XMax ;
				if( angle >= 384 AND angle < 640 )
					Nzw = zt1 - ptrobj->ZMin ;
				if( angle >= 640 AND angle < 896 )
					Nxw = xt1 - ptrobj->XMin ;
				if( angle >= 896 OR  angle < 128 )
					Nzw = zt0 - ptrobj->ZMax ;
			}
			else
			{
				if( !(ptrobj->WorkFlags & FALLING) ) // gloups
				{
					// refuse pos
					Nxw = OldX ;
					Nyw = OldY ;
					Nzw = OldZ ;
				}
			}
*/
                //  --> pour les collisions avec des objets dont la ZV n'est pas
                //	   carree.

                // on ne recale pas si l'objet est un carrier
                // (cf bug des plaques qui tombent sur Twinsen)
                if (ptrobj->Flags & OBJ_CARRIER AND flagy) {
                    Nxw = OldX;
                    Nyw = OldY;
                    Nzw = OldZ;
                } else {
                    S32 oldx, oldz;
                    S32 nbrecal = 0;
                    S32 coin;

                    oldx = Nxw;
                    oldz = Nzw;

                    dx = ade_min(abs(xt1 - x0), abs(x1 - xt0));
                    dz = ade_min(abs(zt1 - z0), abs(z1 - zt0));

                    if (dx < dz) {
                        if (x0 < xt0 OR Nxw <= ptrobjt->Obj.X)
                            coin = 0;
                        else
                            coin = 1;
                    } else {
                        if (z0 < zt0 OR Nzw <= ptrobjt->Obj.Z)
                            coin = 2;
                        else
                            coin = 3;
                    }

                    /* The way out is told by the object's origin, the length by the
                       nearer of the box's two sides: for a box narrower than he is, or
                       to one side of its origin, they are not the same side, and he was
                       pushed further in, held there for good -- the user, 2026-12-26, the
                       farm's stairway: "I have control but he won't move from where he
                       is", astride the 64 wide stop at the handrail's foot. On foot,
                       pushed out by the side the length is for (a few units between
                       the two sides are no matter: in the very middle of a lift he
                       goes out by the side he always has). */
                    if (numobj == NUM_PERSO AND Comportement != C_BUGGY AND !flagy) {
                        if (coin == 0 AND x1 - dx > xt0 + 16)
                            coin = 1;
                        else if (coin == 1 AND x0 + dx < xt1 - 16)
                            coin = 0;
                        else if (coin == 2 AND z1 - dz > zt0 + 16)
                            coin = 3;
                        else if (coin == 3 AND z0 + dz < zt1 - 16)
                            coin = 2;
                    }

                test_next_coin:
                    switch (coin) {
                    case 0:
                        Nxw -= dx;
                        break;

                    case 1:
                        Nxw += dx;
                        break;

                    case 2:
                        Nzw -= dz;
                        break;

                    case 3:
                        Nzw += dz;
                        break;
                    }

                    if (numobj == NUM_PERSO AND !flagy)
                        PushedIntoWall(coin);

                    if (flagy) // je suis rentré par dessus
                    {
                        if (PtrWorldColBrick(Nxw, Nyw, Nzw) != 0) {
                            if (nbrecal < 3) {
                                Nxw = oldx;
                                Nzw = oldz;

                                coin++;
                                if (coin > 3)
                                    coin = 0;
                                nbrecal++;

                                goto test_next_coin;
                            }
                        } else
                            goto test_obj_zv; // pos acceptée, on reteste cet objet
                    }
                }
            }
        }

        if (numobj == NUM_PERSO AND Pushing AND Pushing == n) {
            angle = GetAngle2D(Nxw, Nzw,
                               ptrobjt->Obj.X, ptrobjt->Obj.Z);

            if (abs(ptrobj->Obj.Beta - angle) > 2048)
                angle -= MAX_ANGLE;

            /*	old way
			if( abs(ptrobj->Obj.Beta-angle) > (1024+512)
			OR (Distance2D(Nxw, Nzw, ptrobjt->Obj.X, ptrobjt->Obj.Z)>(ptrobjt->XMax+ptrobj->XMax+256) )
			) // on n'est plus face a l'objet
			{
				Pushing = 1000 ;	// passe en anim rien
			}
*/
            if (abs(ptrobj->Obj.Beta - angle) > 1024) // on n'est plus face a l'objet
            {
                Pushing = 1000; // passe en anim rien
            }
        }
    }

    // test deplace la ZV plus en avant si frappe

    if (ptrobj->WorkFlags & OK_HIT) {
        Rotate(0, 200, ptrobj->Obj.Beta);

        x0 = Nxw + ptrobj->XMin + X0;
        x1 = Nxw + ptrobj->XMax + X0;
        // deja fait
        //		y0 = Nyw + ptrobj->YMin ;
        //		y1 = Nyw + ptrobj->YMax ;
        z0 = Nzw + ptrobj->ZMin + Z0;
        z1 = Nzw + ptrobj->ZMax + Z0;

        ptrobjt = ListObjet;

        for (n = 0; n < NbObjets; n++, ptrobjt++) {
            if ((n != numobj)
                    AND(ptrobjt->Obj.Body.Num != -1)
                        AND(!(ptrobjt->Flags & INVISIBLE))
                            AND(ptrobjt->CarryBy != numobj) AND !RaceMod_WalkOver(n)) {
                xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
                xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
                yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
                yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
                zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
                zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

                if (x0<xt1
                           AND x1>
                        xt0
                            AND y0<yt1
                                       AND y1>
                                yt0
                                    AND z0<zt1
                                               AND z1>
                                        zt0) {
                    HitObj(numobj, n, ptrobj->HitForce, ptrobj->Obj.Beta + (512 * MUL_ANGLE));
                    ptrobj->WorkFlags &= ~OK_HIT;
                }
            }
        }
    }

    if (ptrobj->WorkFlags & OK_SUPER_HIT) // le 09/01/95
    {
        x0 = ptrobj->Coord.SHit.SHitX - ptrobj->SizeSHit;
        x1 = ptrobj->Coord.SHit.SHitX + ptrobj->SizeSHit;
        y0 = ptrobj->Coord.SHit.SHitY - ptrobj->SizeSHit;
        y1 = ptrobj->Coord.SHit.SHitY + ptrobj->SizeSHit;
        z0 = ptrobj->Coord.SHit.SHitZ - ptrobj->SizeSHit;
        z1 = ptrobj->Coord.SHit.SHitZ + ptrobj->SizeSHit;

        ptrobjt = ListObjet;

        for (n = 0; n < NbObjets; n++, ptrobjt++) {
            if ((n != numobj)
                    AND(ptrobjt->Obj.Body.Num != -1)
                        AND(!(ptrobjt->Flags & INVISIBLE))
                            AND(ptrobjt->CarryBy != numobj) AND !RaceMod_WalkOver(n)) {
                xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
                xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
                yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
                yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
                zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
                zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

                if (x0<xt1
                           AND x1>
                        xt0
                            AND y0<yt1
                                       AND y1>
                                yt0
                                    AND z0<zt1
                                               AND z1>
                                        zt0) {
                    HitObj(numobj, n, ptrobj->HitForce, ptrobj->Obj.Beta + (512 * MUL_ANGLE));
                    ptrobj->WorkFlags &= ~OK_SUPER_HIT;
                    ptrobj->WorkFlags |= WAIT_SUPER_HIT;
                }
            }
        }
    }

    return ptrobj->ObjCol;
}

/*──────────────────────────────────────────────────────────────────────────*/

U8 IsObjCol(U8 numobj) {
    T_OBJET *ptrobj;
    T_OBJET *ptrobjt;
    S32 x0, y0, z0, x1, y1, z1;
    S32 xt0, yt0, zt0, xt1, yt1, zt1;
    U8 n;

    ptrobj = &ListObjet[numobj];

    x0 = Nxw + ptrobj->XMin;
    x1 = Nxw + ptrobj->XMax;
    y0 = Nyw + ptrobj->YMin;
    y1 = Nyw + ptrobj->YMax;
    z0 = Nzw + ptrobj->ZMin;
    z1 = Nzw + ptrobj->ZMax;

    ptrobjt = ListObjet;

    // (a race-track mod's super jet-pack: Twinsen's car on it runs into nothing -- RACEMOD.CPP RaceMod_JetGhost)
    if (numobj == NUM_PERSO AND RaceMod_JetGhost())
        return 0;

    for (n = 0; n < NbObjets; n++, ptrobjt++) {
        if ((n != numobj)
                AND(ptrobjt->Obj.Body.Num != -1)
                    AND(ptrobjt->CarryBy != numobj) AND !RaceMod_WalkOver(n)) {
            xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
            xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
            yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
            yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
            zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
            zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

            if (x0<xt1
                       AND x1>
                    xt0
                        AND y0<yt1
                                   AND y1>
                            yt0
                                AND z0<zt1
                                           AND z1>
                                    zt0) {
                return TRUE;
            }
        }
    }

    return FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

void CheckCarrier(U8 numobj) {
    U8 n;

    if (ListObjet[numobj].Flags & OBJ_CARRIER) {
        T_OBJET *ptrobj = ListObjet;

        for (n = 0; n < NbObjets; n++, ptrobj++) {
            if (ptrobj->CarryBy == numobj) {
                ptrobj->CarryBy = -1;
            }
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

S32 CheckValidObjPos(U8 numobj, U8 owner) {
    T_ZONE *ptrz;
    T_OBJET *ptrobj;
    T_OBJET *ptrobjt;
    S32 x0, y0, z0, x1, y1, z1;
    S32 xt0, yt0, zt0, xt1, yt1, zt1;
    U8 n, cj;

    ptrobj = &ListObjet[numobj];

    if ((ptrobj->Obj.X < DEMI_BRICK_XZ) OR(ptrobj->Obj.X > SIZE_BRICK_XZ * 64 - DEMI_BRICK_XZ - 1))
        return FALSE;
    //	if( (ptrobj->Obj.Y<DEMI_BRICK_Y)  OR (ptrobj->Obj.Y>SIZE_BRICK_Y*64-DEMI_BRICK_Y-1) )	return FALSE ;
    if ((ptrobj->Obj.Z < DEMI_BRICK_XZ) OR(ptrobj->Obj.Z > SIZE_BRICK_XZ * 64 - DEMI_BRICK_XZ - 1))
        return FALSE;

    x0 = ptrobj->Obj.X + ptrobj->XMin;
    x1 = ptrobj->Obj.X + ptrobj->XMax;
    y0 = ptrobj->Obj.Y + ptrobj->YMin;
    y1 = ptrobj->Obj.Y + ptrobj->YMax;
    z0 = ptrobj->Obj.Z + ptrobj->ZMin;
    z1 = ptrobj->Obj.Z + ptrobj->ZMax;

    // test decors + terrain

    if (CubeMode == CUBE_INTERIEUR) {
        // check point chaud
        if (WorldColBrickFull(ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z, ptrobj->YMax))
            return FALSE;

        // check zv
        if (WorldColBrickFull(x0, y0, z0, ptrobj->YMax))
            return FALSE;
        if (WorldColBrickFull(x1, y0, z0, ptrobj->YMax))
            return FALSE;
        if (WorldColBrickFull(x1, y0, z1, ptrobj->YMax))
            return FALSE;
        if (WorldColBrickFull(x0, y0, z1, ptrobj->YMax))
            return FALSE;
    } else {
        S32 col;
        S32 dx = ptrobj->Obj.X >> 9; // div512
        S32 dz = ptrobj->Obj.Z >> 9; // div512

        // check point chaud
        if (WorldColBrickExt(ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z) == 1)
            return FALSE;

        // check zv
        if (WorldColBrickExt(x0, y0, z0) == 1)
            return FALSE;
        if (WorldColBrickExt(x1, y0, z0) == 1)
            return FALSE;
        if (WorldColBrickExt(x1, y0, z1) == 1)
            return FALSE;
        if (WorldColBrickExt(x0, y0, z1) == 1)
            return FALSE;

        // teste ZV dans ZV des objets du decors
        // (every one of them: the one the last place tried was refused for is skipped otherwise -- cf WorldColBrickDecors() -- and the next
        // place, a step round and in the same wall, taken: Twinsen out of his car inside Otringal's balustrade, unable to walk)
        NumDecorsCol = -1;
        if (WorldColBrickDecors(x0, y0, z0, x1, y1, z1) == 1)
            return FALSE;

        NumDecorsCol = -1;

        ReajustPosDecors(x0, z0, x1, z1,
                         CalculAltitudeObjet(ptrobj->Obj.X, ptrobj->Obj.Z, 0),
                         y0);

        if (NumDecorsCol == -1) {
            IndexMapPolyTested = dz * 64 * 2 + dx * 2 + GiveTriangle(ptrobj->Obj.X, ptrobj->Obj.Z);

            col = MapPolyGround[IndexMapPolyTested].CodeJeu;
            if (col == CJ_FOOT_WATER)
                col = 0;
            col |= MapPolyGround[IndexMapPolyTested].Col;

            // (a race-track mod's raised road over it is what he stands on, whatever the ground under it is, as where he walks -- RACEMOD.CPP
            // RaisedCol: beside a car on Otringal's palace road no place was free, and he was left in the last one tried, the balustrade)
            if (col) {
                extern S32 (*TerrainColHook)(S32 x, S32 z, S32 col);
                RaceMod_FloorFor(ptrobj->Obj.Y);
                if (TerrainColHook != NULL && !TerrainColHook(ptrobj->Obj.X, ptrobj->Obj.Z, 1))
                    col = 0;
                RaceMod_FloorForNothing();
            }

            if (col)
                return FALSE;
        }
    }

    // test liste des objets

    ptrobjt = ListObjet;
    for (n = 0; n < NbObjets; n++, ptrobjt++) {
        if ((n != numobj) AND(n != owner)
                AND(ptrobjt->Obj.Body.Num != -1)
                    AND(!(ptrobjt->Flags & INVISIBLE))
                        AND(ptrobjt->CarryBy != numobj) AND !RaceMod_WalkOver(n)) {
            xt0 = ptrobjt->Obj.X + ptrobjt->XMin;
            xt1 = ptrobjt->Obj.X + ptrobjt->XMax;
            yt0 = ptrobjt->Obj.Y + ptrobjt->YMin;
            yt1 = ptrobjt->Obj.Y + ptrobjt->YMax;
            zt0 = ptrobjt->Obj.Z + ptrobjt->ZMin;
            zt1 = ptrobjt->Obj.Z + ptrobjt->ZMax;

            if (x0<xt1
                       AND x1>
                    xt0
                        AND y0<yt1
                                   AND y1>
                            yt0
                                AND z0<zt1
                                           AND z1>
                                    zt0) { // collision pos refusée
                return FALSE;
            }
        }
    }

    x0 = ptrobj->Obj.X;
    y0 = ptrobj->Obj.Y;
    z0 = ptrobj->Obj.Z;

    PtrGetShadow(x0, y0, z0);

    // teste code jeu
    cj = PtrWorldCodeBrick(x0, ShadowY - 1, z0);

    switch (cj >> 4) {
    case CJ_LAVE:
    case CJ_GAZ:
    case CJ_WATER:
    case CJ_ANIMATED_GAZ:
    case CJ_ANIMATED_LAVE:
    case CJ_ELECTRIC:
    case CJ_POS_INVALID:
        return FALSE;
    }

    // check diff altitude
    //	PtrGetShadow( x0, y0, z0 ) ;

    if (ShadowY - y0 > 256)
        return FALSE;

    // test zones
    ptrz = ListZone;

    for (n = 0; n < NbZones; n++, ptrz++) {
        if (ZonePointInBox(x0, y0, z0, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1)) {
            switch (ptrz->Type) {
            case 0: // ChangeCube
                if (numobj == NUM_PERSO) {
                    return FALSE;
                }
                break;

            case 8:           // Hit
                return FALSE; // ce serait salaud...
            }
        }
    }

    return TRUE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀

#define START_AROUND_BETA 1024
#define END_AROUND_BETA 3072
#define STEP_AROUND_BETA 128 // 16 pos testees

// positionne l'objet objtopos autour de l'objet objsrc

void PosObjetAroundAnother(U8 numsrc, U8 numtopos) {
    T_OBJET *objsrc;
    T_OBJET *objtopos;
    S32 xb, zb;
    S32 beta, dist, dist2;
    S32 step;

    objsrc = &ListObjet[numsrc];
    objtopos = &ListObjet[numtopos];

    xb = objsrc->Obj.X;
    zb = objsrc->Obj.Z;

    objtopos->Obj.Y = objsrc->Obj.Y;

    dist = ade_max(objsrc->XMin, objsrc->XMax);
    dist = ade_max(dist, objsrc->ZMin);
    dist = ade_max(dist, objsrc->ZMax);

    dist2 = ade_max(objtopos->XMin, objtopos->XMax);
    dist2 = ade_max(dist2, objtopos->ZMin);
    dist2 = ade_max(dist2, objtopos->ZMax);

    dist += dist / 2 + dist2 + dist2 / 2;

    beta = (objsrc->Obj.Beta + START_AROUND_BETA) & 4095;

    // (a race-track mod's road is high over the ground: a place past its edge is free as well, and he fell to the ground under it, his car
    // still up on the road -- the user, 2027-01-01, at the end of the race on the Island of the Francos. One whose floor is about as high
    // as where the other stands, then; with none of those, the first free one, as ever)
    S32 first = FALSE, xfirst = 0, zfirst = 0;

    for (step = 0; step < (4096 / STEP_AROUND_BETA); step++, beta += STEP_AROUND_BETA) {
        beta &= 4095;
        Rotate(0, dist, beta);

        objtopos->Obj.X = xb + X0;
        objtopos->Obj.Z = zb + Z0;

        if (CheckValidObjPos(numtopos, numsrc)) {
            // accepte position
            if (!RaceMod_FloorNear(numtopos)) {
                if (!first) {
                    first = TRUE;
                    xfirst = objtopos->Obj.X;
                    zfirst = objtopos->Obj.Z;
                }
                continue;
            }
            first = FALSE;
            break;
        }
    }

    if (first) {
        objtopos->Obj.X = xfirst;
        objtopos->Obj.Z = zfirst;
    }

    objtopos->Obj.Beta = GetAngle2D(xb, zb, objtopos->Obj.X, objtopos->Obj.Z) & 4095;
}

/*══════════════════════════════════════════════════════════════════════════*
			 █▀▀█  █▀▀▀█ █▀▀▀▄ █  ▄▀
			 ██▀▀█ ██  █ ██  █ ██▀
			 ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀  ▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
U8 ChoiceHeroBody(U8 genbody) {
    /* peut-etre dangereux d'enlever ca
	if( genbody>8 )	// c'est un body special
	{
		return genbody ;
	}
*/

    if (genbody != GEN_BODY_TUNIQUE)
        return genbody;

    if (ListVarGame[FLAG_TUNIQUE] == 0) {
        return GEN_BODY_NORMAL;
    } else {
        // est-on en mage ?
        if (TabInv[FLAG_TUNIQUE].IdObj3D == 0) {
            switch (Weapon) {
            case FLAG_SARBACANE:
                // est-on en Sarbatron ?
                if (TabInv[FLAG_SARBACANE].IdObj3D)
                    return GEN_BODY_SARBATRON;
                else
                    return GEN_BODY_SARBACANE;

            case FLAG_PISTOLASER:
                return GEN_BODY_PISTOLASER;

            case FLAG_GANT:
                return GEN_BODY_GANT;

            case FLAG_SABRE:
                return GEN_BODY_SABRE;

            default:
                return GEN_BODY_TUNIQUE;
            }
        } else {
            switch (Weapon) {
            case FLAG_SARBACANE:
                return GEN_BODY_MAGE_SARBACANE;

            default:
                return GEN_BODY_MAGE;
            }
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
// An actor whose entity has neither the body asked for nor a normal one (0) is drawn as nothing while its scripts run on: said in the
// log, once a scene for each actor and body -- the user, 2026-12-15, "a report of the hairdryer salesman being invisible, but still
// responding if Twinsen talks to him ... unfortunately I don't have log files"
static void NoBodySaid(U8 numobj, U8 gen) {
    static S32 saidCube[MAX_OBJETS];        // the scene it was said in, + 1
    static U8 saidGen[MAX_OBJETS];
    if (numobj >= MAX_OBJETS || (saidCube[numobj] == NumCube + 1 && saidGen[numobj] == gen)) return;
    saidCube[numobj] = NumCube + 1;
    saidGen[numobj] = gen;
    Log_Warn("[body] scene %d, actor %d (entity %d): its entity has no body %d, nor a normal body (0) -- drawn as nothing, its scripts "
             "running on (the game's files: install it again)", (int)NumCube, (int)numobj, (int)ListObjet[numobj].IndexFile3D, (int)gen);
}

void InitBody(U8 gennewbody,
              U8 numobj) {
    S32 newbody;
    T_OBJET *ptrobj;

    ptrobj = &ListObjet[numobj];

    if (ptrobj->Flags & SPRITE_3D)
        return;

    if (numobj == NUM_PERSO)
        gennewbody = ChoiceHeroBody(gennewbody);

    if (gennewbody != NO_BODY) {
        newbody = SearchBody(gennewbody, numobj);

        if (newbody == -1) {
            // protect au cas où ...
            newbody = SearchBody(GEN_BODY_NORMAL, numobj);
            if (newbody == -1) NoBodySaid(numobj, gennewbody);
        }
    } else {
        newbody = -1;
    }

    if (newbody != -1) {
        if (newbody != ptrobj->Obj.Body.Num) {
            // force init si c'est la premiere boucle scenarique
            if (FirstLoop)
                ptrobj->Obj.Body.Num = -1;

            ObjectInitBody(&ptrobj->Obj, (void *)(uintptr_t)(U32)newbody);

            ptrobj->GenBody = gennewbody;
        }

        // Pour pouvoir changer de zv avec un même body
        if (M_XMin == -32000) {
            InitBodyZV(ptrobj);
        } else {
            ptrobj->XMin = M_XMin;
            ptrobj->XMax = M_XMax;
            ptrobj->YMin = M_YMin;
            ptrobj->YMax = M_YMax;
            ptrobj->ZMin = M_ZMin;
            ptrobj->ZMax = M_ZMax;
        }
    } else {
        ptrobj->GenBody = NO_BODY;

        // Pour forcer le champ NextBody à -1
        ObjectInitBody(&ptrobj->Obj, (void *)-1);
        ptrobj->Obj.Body.Num = -1;

        ptrobj->YMin = 0;
        ptrobj->YMax = 0;
        ptrobj->XMin = 0;
        ptrobj->XMax = 0;
        ptrobj->ZMin = 0;
        ptrobj->ZMax = 0;
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

void InitSprite(S32 newsprite,
                T_OBJET *ptrobj) {
    S16 *ptr;

    ptrobj->Sprite = (S16)newsprite;

    if (!(ptrobj->Flags & SPRITE_3D))
        return;

    if (newsprite != -1 AND newsprite != ptrobj->Obj.Body.Num) {
        ptrobj->Obj.Body.Num = newsprite;

        if (ptrobj->Flags & ANIM_3DS)
            ptr = &PtrZvAnim3DS[newsprite * 8 + 2];
        else {
            if (newsprite >= 100)
                ptr = &PtrZvExtra[newsprite * 8 + 2];
            else
                ptr = &PtrZvExtraRaw[newsprite * 8 + 2];
        }

        ptrobj->XMin = *ptr++;
        ptrobj->XMax = *ptr++;
        ptrobj->YMin = *ptr++;
        ptrobj->YMax = *ptr++;
        ptrobj->ZMin = *ptr++;
        ptrobj->ZMax = *ptr++;
    }
}

/*══════════════════════════════════════════════════════════════════════════*
			 █▀▀▀█ ██▄ █  █    █▄ ▄█ ██▀▀▀
			 ██▀▀█ ██▀██  ██   ██▀ █ ▀▀▀▀█
			 ▀▀  ▀ ▀▀  ▀  ▀▀   ▀▀  ▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void SetAnim(U8 numobj, U16 anim) {
    T_OBJ_3D *obj = &ListObjet[numobj].Obj;
    S32 x, y, z, beta;
    U8 body;

    body = ListObjet[numobj].GenBody;
    ListObjet[numobj].GenBody = 255;
    ListObjet[numobj].GenAnim = 255;
    ListObjet[numobj].FlagAnim = 0;

    x = obj->X;
    y = obj->Y;
    z = obj->Z;
    beta = obj->Beta;

    ObjectClear(obj);
    InitBody(body, numobj);
    InitAnim(anim, ANIM_REPEAT, numobj);

    obj->X = x;
    obj->Y = y;
    obj->Z = z;
    obj->Beta = beta;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
S32 InitAnim(U16 gennewanim,
             U8 flag,
             U8 numobj) {
    S32 newanim;
    T_OBJET *ptrobj = &ListObjet[numobj];

    if (ptrobj->Flags & SPRITE_3D)
        return FALSE; // -1 ;

    newanim = SearchAnim(gennewanim, numobj);
    if (newanim == -1) {
        newanim = SearchAnim(GEN_ANIM_RIEN, numobj);
        gennewanim = GEN_ANIM_RIEN;
    }

    // Anim a ne jamais interrompre, même par une ANIM_ALL_THEN
    // Sert ici uniquement pour la mort de Twinsen (PERSO.C)
    if (ptrobj->FlagAnim == ANIM_FINAL)
        return FALSE;

    if ((gennewanim == ptrobj->GenAnim)
            AND(ptrobj->Obj.Anim.Num != -1)) {
        return TRUE;
    }

    switch (flag) {
    case ANIM_REPEAT:
        if (numobj != NUM_PERSO) {
            ptrobj->NextGenAnim = gennewanim;
        } else
            ptrobj->NextGenAnim = GEN_ANIM_RIEN;
        // y'a pas de break, c'est normal !!!
    case ANIM_THEN:
        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
            ptrobj->FlagAnim = flag;
        } else
            return (FALSE);
        break;

    case ANIM_FINAL:
    case ANIM_ALL_THEN:
        ptrobj->FlagAnim = flag;
        break;

    case ANIM_TEMPO:
        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
            ptrobj->FlagAnim = ANIM_REPEAT;
        } else
            return (FALSE);
        break;
    }

    ObjectInitAnim(&ptrobj->Obj, (void *)(uintptr_t)(U32)newanim);

    ptrobj->GenAnim = gennewanim;

    extern void RaceMod_AnimSet(S32 numobj);
    RaceMod_AnimSet(numobj);

    ptrobj->PtrAnimAction = SearchPtrAnimAction;

    ptrobj->WorkFlags &= ~(OK_HIT | OK_SUPER_HIT | ANIM_END | FRAME_SHIELD | OK_RENVOIE | LEFT_JUMP | RIGHT_JUMP | WAIT_SUPER_HIT);

    ptrobj->WorkFlags |= NEW_FRAME;

    // gere actions premiere frame
    if (ptrobj->PtrAnimAction != 0) {
        S32 frame = ptrobj->Obj.LastFrame;
        ptrobj->Obj.LastFrame = -1;

        GereAnimAction(ptrobj, numobj);

        ptrobj->Obj.LastFrame = frame;
    }

    return TRUE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
/* gestion anim */

void ReajustPos(U8 col) {
    S32 xw, yw, zw;
    S32 coly = 0;

    if (col <= 1)
        return; //  - optimisation puisque on ne
    // se sert pas de la collision 1 ici

    xw = XMap * SIZE_BRICK_XZ; /* coin superieur gauche de la brick */
    yw = YMap * SIZE_BRICK_Y;
    zw = ZMap * SIZE_BRICK_XZ;

    switch (col) /* collision complexes */
    {
    case 6:
        if (Nxw - xw < Nzw - zw)
            col = 3;
        else
            col = 2;
        break;

    case 7:
        if (Nxw - xw < Nzw - zw)
            col = 5;
        else
            col = 4;
        break;

    case 10:
        if (Nxw - xw < Nzw - zw)
            col = 2;
        else
            col = 3;
        break;

    case 11:
        if (Nxw - xw < Nzw - zw)
            col = 4;
        else
            col = 5;
        break;

    case 8:
        if (SIZE_BRICK_XZ - (Nxw - xw) > Nzw - zw)
            col = 4;
        else
            col = 2;
        break;

    case 9:
        if (SIZE_BRICK_XZ - (Nxw - xw) > Nzw - zw)
            col = 5;
        else
            col = 3;
        break;

    case 12:
        if (SIZE_BRICK_XZ - (Nxw - xw) > Nzw - zw)
            col = 2;
        else
            col = 4;
        break;

    case 13:
        if (SIZE_BRICK_XZ - (Nxw - xw) > Nzw - zw)
            col = 3;
        else
            col = 5;
        break;
    }

    switch (col) /* collision de base */
    {
    case 2:
        coly = yw + BoundRegleTrois(0, SIZE_BRICK_Y, SIZE_BRICK_XZ, Nxw - xw);
        break;

    case 3:
        coly = yw + BoundRegleTrois(0, SIZE_BRICK_Y, SIZE_BRICK_XZ, Nzw - zw);
        break;

    case 4:
        coly = yw + BoundRegleTrois(SIZE_BRICK_Y, 0, SIZE_BRICK_XZ, Nzw - zw);
        break;

    case 5:
        coly = yw + BoundRegleTrois(SIZE_BRICK_Y, 0, SIZE_BRICK_XZ, Nxw - xw);
        break;
    }

    if (coly) // le 09/02/95
    {
        if (Nyw > coly) // on se trouve au-dessus de la pente de la brick
        {
            if (!(APtObj->WorkFlags & ANIM_MASTER_GRAVITY)) {
                Nyw = coly;
            }
        } else {
            Nyw = coly;
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void ReceptionObj() {
    if (AnimNumObj == NUM_PERSO) {
        if (APtObj->WorkFlags & SKATING)
            return;

        if ((CubeMode == CUBE_EXTERIEUR)
                AND GiveTerrainCol(Nxw, Nzw)
                    AND(APtObj->CarryBy == -1)) {
            InitSkating();
            StartYFalling = 0;
            APtObj->WorkFlags &= ~FALLING;
            return;
        }

        // (a race-track mod's race: no fall kills or hurts Twinsen in his car -- it stops a moment, as on a land mine: RACEMOD.CPP; and
        // off the raised road where its rail lets go -- rail_open=, the Temple of Bu's spiral drop -- he lands as from a step)
        if (RaceMod_SoftLanding()) {
            InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, NUM_PERSO);
        } else if (StartYFalling - Nyw >= 16 * SIZE_BRICK_Y AND !RaceMod_NoHarm()) { // trop haut mort directe
            InitHitExtraPof(APtObj->Obj.X,
                            APtObj->Obj.Y + APtObj->YMax + 1,
                            APtObj->Obj.Z,
                            APtObj->LifePoint);

            APtObj->LifePoint = 0;
            InitAnim(GEN_ANIM_RECEPTION_2, ANIM_ALL_THEN, NUM_PERSO);
        } else if (StartYFalling - Nyw >= 8 * SIZE_BRICK_Y) { // se fait mal
            InitHitExtraPof(APtObj->Obj.X,
                            APtObj->Obj.Y + APtObj->YMax + 1,
                            APtObj->Obj.Z,
                            5);

            if (RaceMod_NoHarm()) RaceMod_CarHit();
            else APtObj->LifePoint -= 5;
            InitAnim(GEN_ANIM_RECEPTION_2, ANIM_ALL_THEN, NUM_PERSO);
        } else if (StartYFalling - Nyw > 1) { // reception normale
            InitAnim(GEN_ANIM_RECEPTION, ANIM_ALL_THEN, NUM_PERSO);
        } else {
            InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, NUM_PERSO);
        }

        StartYFalling = 0;
    } else {
        InitAnim(GEN_ANIM_RECEPTION, ANIM_ALL_THEN, AnimNumObj);
    }
    APtObj->WorkFlags &= ~FALLING;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
// Twinsen's car driven indoors (drive_in=, RACEMOD.CPP), a corner of its box: in a solid brick with a slope over it within two layers --
// the support under an incline's slope ahead, not a wall. Its box reaches two bricks before its middle, and an incline rises a layer a
// brick: at the foot of one its nose's corners were in the supports at its wheels' height while its middle was still on the flat, and it
// could never start up (the Temple of Bu's minecart inclines, 2026-11-23). Let through, the middle comes to the slope and rides up it
// (ReajustPos), as Twinsen walks up.
// And at its top: the car's middle on the slope still, its nose at the floor it comes up to -- a solid brick, clear over it within two
// layers -- the lip at the incline's top, let through too.
S32 CarInclineFoot(S32 nx, S32 ny, S32 nz) {
    const S32 x = Nxw + nx, y = Nyw + ny, z = Nzw + nz;
    if (x < 0 OR z < 0 OR x > 64 * SIZE_BRICK_XZ - 1 OR z > 64 * SIZE_BRICK_XZ - 1)
        return FALSE;
    const S32 onSlope = WorldColBrick(Nxw, Nyw, Nzw) >= 2;
    if (WorldColBrick(x, y, z) != 1)
        return FALSE;
    for (S32 k = 1; k <= 2; k++) {
        const U8 c = WorldColBrick(x, y + k * SIZE_BRICK_Y, z);
        if (c >= 2)
            return TRUE;
        if (c == 0)
            return onSlope;
    }
    return FALSE;
}

void DoCornerReajust(S32 nx, S32 ny, S32 nz) {
    S32 recalx = FALSE;
    S32 recalz = FALSE;
    U8 orgcol;

    orgcol = WorldColBrick(Nxw, Nyw, Nzw);

    Nxw += nx;
    Nyw += ny;
    Nzw += nz;

    if ((Nxw >= 0) AND(Nzw >= 0)
            AND(Nxw <= 64 * SIZE_BRICK_XZ - 1) AND(Nzw <= 64 * SIZE_BRICK_XZ - 1)) {
        //		if( orgcol!=1 )	// fait dans ReajustPos
        {
            ReajustPos(orgcol);
        }

        if (WorldColBrick(Nxw, Nyw, Nzw) == 1) {
            Col1 = TRUE;

            // choix de la méthode de recalage pour faire glisser l'Objet

            if (WorldColBrick(Nxw, Nyw, OldZ + nz) == 1) {
                if (WorldColBrick(OldX + nx, Nyw, Nzw) != 1) {
                    recalx = TRUE;
                } else {
                    if (WorldColBrick(OldX + nx, Nyw, OldZ + nz) != 1) {
                        recalx = TRUE;
                        recalz = TRUE;
                    }
                }
            } else {
                if (WorldColBrick(OldX + nx, Nyw, Nzw) != 1) {
                    if (WorldColBrick(OldX + nx, Nyw, OldZ + nz) == 1) {
                        recalx = TRUE;
                        recalz = TRUE;
                    }
                } else {
                    recalz = TRUE;
                }
            }

            // fait glisser l'Objet en le recalant en X ou/et en Z suivant
            // le cas. On le recale désormais par rapport à Nxw,Nzw et non
            // plus par rapport à OldX,OldZ pour le cas d'un Body ayant une
            // demi ZV plus grande qu'un pseudo

            if (recalx) {
                // Recale l'Objet contre le mur en X
                if (OldX > Nxw) {
                    //					SaveNxw = (OldX/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->XMin ;
                    SaveNxw = (Nxw / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->XMin;
                } else {
                    //					SaveNxw = (OldX/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->XMax - 1 ;
                    SaveNxw = (Nxw / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->XMax - 1;
                }
            }

            if (recalz) {
                // Recale l'Objet contre le mur en Z
                if (OldZ > Nzw) {
                    //					SaveNzw = (OldZ/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->ZMin ;
                    SaveNzw = (Nzw / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->ZMin;
                } else {
                    //					SaveNzw = (OldZ/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->ZMax - 1 ;
                    SaveNzw = (Nzw / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->ZMax - 1;
                }
            }
        }
    }

    Nxw = SaveNxw;
    Nyw = SaveNyw;
    Nzw = SaveNzw;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
// Pour Twinsen, on reajuste par rapport à OldX,OldY,OldZ car on est sûr que
// sa demi-ZV ne dépasse jamais la taille d'un pseudo
S32 DoCornerReajustTwinsen(S32 nx, S32 ny, S32 nz) {
    S32 validepos = TRUE;
    U8 orgcol;

    orgcol = WorldColBrick(Nxw, Nyw, Nzw);

    Nxw += nx;
    Nyw += ny;
    Nzw += nz;

    if ((Nxw >= 0) AND(Nzw >= 0)
            AND(Nxw <= 64 * SIZE_BRICK_XZ - 1) AND(Nzw <= 64 * SIZE_BRICK_XZ - 1)) {
        ReajustPos(orgcol);

        if (WorldColBrickFull(Nxw, Nyw, Nzw, APtObj->YMax) == 1) {
            Col1 = TRUE;

            if (WorldColBrickFull(Nxw, Nyw, OldZ + nz, APtObj->YMax) == 1) {
                if (WorldColBrickFull(OldX + nx, Nyw, Nzw, APtObj->YMax) != 1) {
                    // Recale Twinsen contre le mur en X
                    if (OldX > Nxw) {
                        SaveNxw = (OldX / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->XMin;
                    } else {
                        SaveNxw = (OldX / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->XMax - 1;
                    }
                } else {
                    if (WorldColBrickFull(OldX + nx, Nyw, OldZ + nz, APtObj->YMax) != 1) {
                        // Recale Twinsen contre le mur en X
                        if (OldX > Nxw) {
                            SaveNxw = (OldX / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->XMin;
                        } else {
                            SaveNxw = (OldX / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->XMax - 1;
                        }

                        // Recale Twinsen contre le mur en Z
                        if (OldZ > Nzw) {
                            SaveNzw = (OldZ / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->ZMin;
                        } else {
                            SaveNzw = (OldZ / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->ZMax - 1;
                        }
                    } else
                        validepos = FALSE;
                }
            } else {
                // Recale Twinsen contre le mur en Z
                if (OldZ > Nzw) {
                    SaveNzw = (OldZ / SIZE_BRICK_XZ) * SIZE_BRICK_XZ - APtObj->ZMin;
                } else {
                    SaveNzw = (OldZ / SIZE_BRICK_XZ + 1) * SIZE_BRICK_XZ - APtObj->ZMax - 1;
                }
            }
        }
    }

    Nxw = SaveNxw;
    Nyw = SaveNyw;
    Nzw = SaveNzw;

    return validepos;
}

/*
void    DoCornerReajustTwinsen( S32 nx, S32 ny, S32 nz )
{
	S32	recalx = FALSE ;
	S32	recalz = FALSE ;
	U8	orgcol  ;

	orgcol = WorldColBrick( Nxw, Nyw, Nzw ) ;

	Nxw += nx ;
	Nyw += ny ;
	Nzw += nz ;

	if (( Nxw >= 0 ) AND ( Nzw >= 0 )
	AND ( Nxw <= 64*SIZE_BRICK_XZ-1 ) AND ( Nzw <= 64*SIZE_BRICK_XZ-1 ))
	{
		ReajustPos( orgcol ) ;

		if( WorldColBrickFull( Nxw, Nyw, Nzw, APtObj->YMax ) == 1 )
		{
			Col1 = TRUE ;

			// choix de la méthode de recalage pour faire glisser l'Objet

			if( WorldColBrickFull( Nxw, Nyw, OldZ+nz, APtObj->YMax  ) == 1 )
			{
				if( WorldColBrickFull( OldX+nx, Nyw, Nzw, APtObj->YMax ) != 1 )
				{
					recalx = TRUE ;
				}
				else
				{
					if( WorldColBrickFull( OldX+nx, Nyw, OldZ+nz, APtObj->YMax ) != 1 )
					{
						recalx = TRUE ;
						recalz = TRUE ;
					}
				}
			}
			else
			{
				if( WorldColBrickFull( OldX+nx, Nyw, Nzw, APtObj->YMax ) != 1 )
				{
					if( WorldColBrickFull( OldX+nx, Nyw, OldZ+nz, APtObj->YMax ) == 1 )
					{
						recalx = TRUE ;
						recalz = TRUE ;
					}
				}
				else
				{
					recalz = TRUE ;
				}
			}

			// fait glisser l'Objet en le recalant en X ou/et en Z suivant
			// le cas. On le recale désormais par rapport à Nxw,Nzw et non
			// plus par rapport à OldX,OldZ pour le cas d'un Body ayant une
			// demi ZV plus grande qu'un pseudo

			if( recalx )
			{
				// Recale Twinsen contre le mur en X
				if( OldX>Nxw )
				{
//					SaveNxw = (OldX/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->XMin ;
					SaveNxw = (Nxw/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->XMin ;
				}
				else
				{
//					SaveNxw = (OldX/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->XMax - 1 ;
					SaveNxw = (Nxw/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->XMax - 1 ;
				}
			}

			if( recalz )
			{
				// Recale Twinsen contre le mur en Z
				if( OldZ>Nzw )
				{
//					SaveNzw = (OldZ/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->ZMin ;
					SaveNzw = (Nzw/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->ZMin ;
				}
				else
				{
// 					SaveNzw = (OldZ/SIZE_BRICK_XZ+1)*SIZE_BRICK_XZ - APtObj->ZMax - 1 ;
					SaveNzw = (Nzw/SIZE_BRICK_XZ)*SIZE_BRICK_XZ - APtObj->ZMax - 1 ;
				}
			}
		}
	}

	Nxw = SaveNxw ;
	Nyw = SaveNyw ;
	Nzw = SaveNzw ;
}
*/
//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
S32 CheckCarryBy(U8 numobj) {
    S32 validepos = TRUE;
    S16 nu = APtObj->CarryBy;

    if (nu != -1) {
        if (!(nu & CARRY_BY_DECORS)) {
            S32 flagrot = FALSE;
            T_OBJET *ptrobjc = &ListObjet[nu];

            if ((CubeMode == CUBE_EXTERIEUR)
                    AND CalculAltitudeObjet(Nxw, Nzw, APtObj->CodeJeu >> 4) > (ptrobjc->Obj.Y + ptrobjc->YMax)) {
                APtObj->CarryBy = -1;
                return TRUE;
            }

            // ATTENTION, on remet a jour l'angle et la distance
            // d'origine de l'objet qui nous porte gentillement

            if (Nxw != APtObj->Obj.X OR Nzw != APtObj->Obj.Z) {
                if (APtObj->Move != MOVE_WAGON) // Ne peut pas être porté !!!!
                // car on se sert du champ PtrZoneRail
                {
                    // Attention, on mémorise le beta de l'objet qui nous porte
                    APtObj->OldBeta = (GetAngle2D(ptrobjc->Obj.X, ptrobjc->Obj.Z, Nxw, Nzw) - ptrobjc->Obj.Beta) & 4095;

                    APtObj->PtrZoneRail = (T_ZONE *)(uintptr_t)(U32)Distance2D(ptrobjc->Obj.X, ptrobjc->Obj.Z, Nxw, Nzw);
                }
            }

            Nxw -= ptrobjc->OldPosX;
            Nyw -= ptrobjc->OldPosY;
            Nzw -= ptrobjc->OldPosZ;

            if (!(ptrobjc->Flags & SPRITE_3D)
                     AND ptrobjc->Obj.Beta != ptrobjc->OldBeta
                                                      AND abs(ptrobjc->Obj.Beta - ptrobjc->OldBeta) <= (256 * MUL_ANGLE)) // l'objet porteur tourne
            {
                S32 dangle;

                dangle = (ptrobjc->Obj.Beta + APtObj->OldBeta);

                // Est-ce plus rapide qu'un Rotate() ?
                LongRotate(0, (U64)APtObj->PtrZoneRail, dangle);

                Nxw = X0;
                Nzw = Z0;

                flagrot = TRUE;

                APtObj->Obj.Beta += (ptrobjc->Obj.Beta - ptrobjc->OldBeta);
                APtObj->Obj.Beta &= 4095;

                if (APtObj->Move != MOVE_MANUAL AND APtObj->Move != MOVE_WAGON) {
                    //					RestartMove( &APtObj->BoundAngle.Move ) ;
                    ClearRealAngle(APtObj); // cf T sur Wagon en DemoSlide
                }
            }

            Nxw += ptrobjc->Obj.X;
            Nyw += ptrobjc->Obj.Y;
            Nzw += ptrobjc->Obj.Z;

            if (flagrot) {
                // Protection pour ne pas sortir de la ZV de l'objet transporteur
                if ((Nxw + APtObj->XMax) <= (ptrobjc->Obj.X + ptrobjc->XMin)) {
                    Nxw = ptrobjc->Obj.X + ptrobjc->XMin + 1 - APtObj->XMax;
                }

                if ((Nxw + APtObj->XMin) >= (ptrobjc->Obj.X + ptrobjc->XMax)) {
                    Nxw = ptrobjc->Obj.X + ptrobjc->XMax - 1 - APtObj->XMin;
                }

                if ((Nzw + APtObj->ZMax) <= (ptrobjc->Obj.Z + ptrobjc->ZMin)) {
                    Nzw = ptrobjc->Obj.Z + ptrobjc->ZMin + 1 - APtObj->ZMax;
                }

                if ((Nzw + APtObj->ZMin) >= (ptrobjc->Obj.Z + ptrobjc->ZMax)) {
                    Nzw = ptrobjc->Obj.Z + ptrobjc->ZMax - 1 - APtObj->ZMin;
                }

                if (ptrobjc->Flags & POS_INVALIDE) // POS_INVALID
                {
                    validepos = FALSE;
                }
            } else if (!CheckZvOnZv(numobj, (U8)nu)) {
                APtObj->CarryBy = -1;
            } else if (ptrobjc->Flags & POS_INVALIDE) // POS_INVALID
            {
                validepos = FALSE;
            }
        } else {
            T_DECORS *ptrd = &ListDecors[nu & (~CARRY_BY_DECORS)];

            if (!TestZVDecorsZV(ptrd,
                                Nxw + APtObj->XMin, Nyw + APtObj->YMin - 1, Nzw + APtObj->ZMin,
                                Nxw + APtObj->XMax, Nyw + APtObj->YMax - 1, Nzw + APtObj->ZMax)) {
                APtObj->CarryBy = -1;
            }
        }
    }

    return validepos;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

S32 GereCodesJeu(U8 numobj) {
    S32 validepos = TRUE;

    // (the hoverboard over the water backed off a shore, or in its ollie: RACEMOD.CPP RaceMod_BoardSafe)
    extern S32 RaceMod_BoardSafe(const T_OBJET *o);
    if (numobj == NUM_PERSO AND(APtObj->Flags & CHECK_CODE_JEU) AND APtObj->GenAnim != GEN_ANIM_MARCHE AND RaceMod_BoardSafe(APtObj)) {
        const S32 cj = PtrWorldCodeBrick(Nxw, Nyw - 1, Nzw) >> 4;
        if (cj == CJ_WATER OR cj == CJ_ANIMATED_WATER OR cj == CJ_LAVE OR cj == CJ_ANIMATED_LAVE OR cj == CJ_GAZ OR cj == CJ_ANIMATED_GAZ OR cj == CJ_ELECTRIC) {
            APtObj->Flags &= ~(OBJ_IN_WATER);
            return FALSE;
        }
    }

    // ATTENTION : le flag OPT_CODES_JEU lorsqu'il est
    // positionne ne gere plus les codes jeux

    if ((APtObj->Flags & CHECK_CODE_JEU)
            AND((numobj != NUM_PERSO)
                    OR !(PtrComportement->Flags & CF_WALK_ON_CODES_JEU)
                        OR(APtObj->GenAnim != GEN_ANIM_MARCHE))) {
        if (APtObj->WorkFlags & DONT_PICK_CODE_JEU) {
            // Magouille Tapis Roulant
            CodeJeu = APtObj->CodeJeu;
        } else {
            CodeJeu = PtrWorldCodeBrick(Nxw, Nyw - 1, Nzw);

            if ((APtObj->Flags & SPRITE_3D)
                    AND !(CodeJeu >> 4)
                        AND(APtObj->CodeJeu >> 4)) {
                S32 oldcodejeu = APtObj->CodeJeu >> 4;

                if ((PtrWorldCodeBrick(Nxw + APtObj->XMin, Nyw - 1, Nzw + APtObj->ZMin) >> 4) != oldcodejeu AND(PtrWorldCodeBrick(Nxw + APtObj->XMin, Nyw - 1, Nzw + APtObj->ZMax) >> 4) != oldcodejeu AND(PtrWorldCodeBrick(Nxw + APtObj->XMax, Nyw - 1, Nzw + APtObj->ZMin) >> 4) != oldcodejeu AND(PtrWorldCodeBrick(Nxw + APtObj->XMax, Nyw - 1, Nzw + APtObj->ZMax) >> 4) != oldcodejeu)
                // si aucun coin == old code jeu
                {
                    APtObj->CodeJeu = CodeJeu;
                } else {
                    // on met à jour seulement le sample
                    APtObj->CodeJeu &= 0xF0; // ecrase ancien sample
                    APtObj->CodeJeu |= (U8)(CodeJeu & 0x0F);
                }
            } else {
                APtObj->CodeJeu = CodeJeu;
            }
        }

        APtObj->Flags &= ~(OBJ_IN_WATER);

        switch (APtObj->CodeJeu >> 4) {
        case CJ_LAVE:  // Rajouter un effet ?
        case CJ_GAZ:   // Rajouter un effet ?
        case CJ_WATER: // eau
        case CJ_ANIMATED_GAZ:
        case CJ_ANIMATED_WATER:
        case CJ_ANIMATED_LAVE:
            switch (numobj) {
            case NUM_PERSO:
                // (a race-track mod's car: put back on the road instead, RACEMOD.CPP RaceMod_Rescue)
                // (the Imperial Hotel's pool: Twinsen swims in it, he does not drown -- RACEMOD.CPP pool=)
                { extern S32 RaceMod_PoolSwims(void); if (RaceMod_PoolSwims()) break; }
                // (a hovercraft hired: driven over the sea, held on it -- RACEMOD.CPP hovercraft=)
                { extern S32 RaceMod_HoverSea(void); if (RaceMod_HoverSea()) break; }
                if (RaceMod_Rescue()) break;
                validepos = FALSE;

                if (!FlagWater) {
                    switch (APtObj->CodeJeu >> 4) {
                    case CJ_LAVE:
                    case CJ_ANIMATED_LAVE:
                        InitBody(GEN_BODY_FEU, NUM_PERSO);
                        InitAnim(GEN_ANIM_FEU, ANIM_FINAL, NUM_PERSO);
                        break;

                    case CJ_GAZ:
                    case CJ_ANIMATED_GAZ:
                        InitAnim(GEN_ANIM_GAZ, ANIM_FINAL, NUM_PERSO);
                        break;

                    default:
                        if (ModeLabyrinthe) {
                            InitBody(GEN_BODY_LABYRINTHE, NUM_PERSO);
                            InitAnim(GEN_ANIM_LABYRINTHE, ANIM_FINAL, NUM_PERSO);
                        } else
                            InitAnim(GEN_ANIM_NOYADE, ANIM_FINAL, NUM_PERSO);
                    }

                    ClearRealAngle(APtObj);

                    // init clipping Y noyade
                    if (CubeMode == CUBE_INTERIEUR) {
                        LongProjectPoint(Nxw, Nyw, Nzw);
                        FlagWater = Yp;
                    } else {
                        APtObj->Flags |= OBJ_IN_WATER;
                        FlagWater = TRUE;
                    }
                } else if (CubeMode == CUBE_EXTERIEUR) {
                    APtObj->Flags |= OBJ_IN_WATER;
                }

                APtObj->Move = NO_MOVE;
                APtObj->LifePoint = -1;
                APtObj->Flags |= NO_SHADOW;
                break;

            case NUM_PINGOUIN:
                ExplodeMecaPingouin();
                break;

            default: // tout objet meurt dans l'eau
                HQ_3D_MixSample(SAMPLE_DEAD, 0x1000, 2000, 1,
                                Nxw, Nyw, Nzw);
                // 'explosion' de l'objet

                if ((APtObj->OptionFlags & EXTRA_MASK)
                        AND !(APtObj->OptionFlags & EXTRA_GIVE_NOTHING)) {
                    GiveExtraBonus(APtObj);
                }
                APtObj->LifePoint = 0;
            }
            break;

        case CJ_FOOT_WATER:
            if (Nyw < -10) {
                APtObj->Flags |= OBJ_IN_WATER;
            }
            break;

        case CJ_ELECTRIC: // mort (rails en montee par ex.)
            // correction bug rail penchée touchée même sur charriot
            if (APtObj->CarryBy != -1)
                break;

            if (numobj == NUM_PERSO) {
                validepos = FALSE;

                if (APtObj->GenAnim == GEN_ANIM_CHOC OR APtObj->GenAnim == GEN_ANIM_CHOC2 OR APtObj->GenAnim == GEN_ANIM_SAUTE OR APtObj->GenAnim == GEN_ANIM_SAUTE_DROIT OR APtObj->GenAnim == GEN_ANIM_SAUTE_GAUCHE)
                    break;

                HQ_3D_MixSample(SAMPLE_DEAD, 0x1000, 2000, 1,
                                Nxw, Nyw, Nzw);

                HitObj(numobj, numobj, 1, APtObj->Obj.Beta);
            } else // tout objet
            {
                HQ_3D_MixSample(SAMPLE_DEAD, 0x1000, 2000, 1,
                                Nxw, Nyw, Nzw);
                // 'explosion' de l'objet
                HitObj(numobj, numobj, 1, APtObj->Obj.Beta);
            }
            break;

        case CJ_ESCALATOR_OUEST: // Tapis roulant OUEST
            if (!IsSamplePlaying(SAMPLE_ESCALATOR)) {
                HQ_MixSample(SAMPLE_ESCALATOR,
                             0x1000, 0, 1,
                             64, VOLUME_ESCALATOR);
            }

            Nxw -= StepShifting;

            // ATTENTION: Le Beta des sprites est forcé !!!
            if (APtObj->Flags & SPRITE_3D)
                APtObj->Obj.Beta = 3072;
            break;

        case CJ_ESCALATOR_EST: // Tapis roulant EST
            if (!IsSamplePlaying(SAMPLE_ESCALATOR)) {
                HQ_MixSample(SAMPLE_ESCALATOR,
                             0x1000, 0, 1,
                             64, VOLUME_ESCALATOR);
            }

            Nxw += StepShifting;

            // ATTENTION: Le Beta des sprites est forcé !!!
            if (APtObj->Flags & SPRITE_3D)
                APtObj->Obj.Beta = 1024;
            break;

        case CJ_ESCALATOR_NORD: // Tapis roulant NORD
            if (!IsSamplePlaying(SAMPLE_ESCALATOR)) {
                HQ_MixSample(SAMPLE_ESCALATOR,
                             0x1000, 0, 1,
                             64, VOLUME_ESCALATOR);
            }

            Nzw -= StepShifting;

            // ATTENTION: Le Beta des sprites est forcé !!!
            if (APtObj->Flags & SPRITE_3D)
                APtObj->Obj.Beta = 2048;
            break;

        case CJ_ESCALATOR_SUD: // Tapis roulant SUD
            if (!IsSamplePlaying(SAMPLE_ESCALATOR)) {
                HQ_MixSample(SAMPLE_ESCALATOR,
                             0x1000, 0, 1,
                             64, VOLUME_ESCALATOR);
            }

            Nzw += StepShifting;

            // ATTENTION: Le Beta des sprites est forcé !!!
            if (APtObj->Flags & SPRITE_3D)
                APtObj->Obj.Beta = 0;
            break;

        case CJ_POS_INVALID: // Position non valide pour la mort
            // si on est dans un penché sur un objet CARRIER
            if (numobj == NUM_PERSO AND APtObj->CarryBy == -1) {
                validepos = FALSE;
            }
            break;
        }
    } else
        APtObj->CodeJeu = 0;

    return validepos;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

// A race-track jump's flight flown at the car's speed: around the hero's ObjectSetInterDep (RACEMOD.CPP, RACEMOD.H).
extern void RaceMod_JumpClock(T_OBJ_3D *obj, S32 genAnim, S32 move);
extern void RaceMod_JumpClockAfter(T_OBJ_3D *obj, S32 flag);

void GereObjAnim(U8 numobj) {
    S32 numanim;

    if (APtObj->Obj.Anim.Num != -1) {
        if (numobj == NUM_PERSO) RaceMod_JumpClock(&APtObj->Obj, APtObj->GenAnim, APtObj->Move); // a race-track jump flown at the car's speed (RACEMOD.CPP)
        S32 flag = ObjectSetInterDep(&APtObj->Obj);
        if (numobj == NUM_PERSO) RaceMod_JumpClockAfter(&APtObj->Obj, flag);

        if (APtObj->Obj.Master & 1)
            APtObj->WorkFlags |= ANIM_MASTER_ROT;
        else
            APtObj->WorkFlags &= ~ANIM_MASTER_ROT;

        if (APtObj->Obj.Master & 2)
            APtObj->WorkFlags |= ANIM_MASTER_GRAVITY;
        else
            APtObj->WorkFlags &= ~ANIM_MASTER_GRAVITY;
        // (LBRA's hoverboard flown backward: its height held, as the forward flight's frames hold it -- RACEMOD.CPP RaceMod_HoverBack)
        if (numobj == NUM_PERSO) {
            extern S32 RaceMod_HoverBackHeld(const T_OBJET *o);
            if (RaceMod_HoverBackHeld(APtObj)) APtObj->WorkFlags |= ANIM_MASTER_GRAVITY;
        }

        Nxw = APtObj->Obj.X;
        Nyw = APtObj->Obj.Y;
        Nzw = APtObj->Obj.Z;

        // (... and hovering where it is, no way held over water, lava or spikes: RaceMod_BoardSteer, asked by DoDir)
        if (numobj == NUM_PERSO) {
            extern S32 RaceMod_BoardOnTheSpot(void);
            if (RaceMod_BoardOnTheSpot()) {
                Nxw = OldX;
                Nzw = OldZ;
            }
        }

        APtObj->Obj.X = OldX;
        APtObj->Obj.Y = OldY;
        APtObj->Obj.Z = OldZ;

        APtObj->WorkFlags &= ~(ANIM_END + NEW_FRAME);

        // Grosse Rustine pour les echelles
        if ((numobj == NUM_PERSO)
                AND PtrZoneClimb
                    AND(APtObj->GenAnim == GEN_ANIM_ECHELLE)
                        AND(Nyw > APtObj->Info3)) {
            // Info3: Haut de la zone echelle
            Nyw = APtObj->Info3;
        }

        if (flag & FLAG_FRAME) // Nouvelle frame
        {
            /*-----------------------------------------------------------------*/
            /* si nouvelle frame */
            APtObj->WorkFlags &= ~(FRAME_SHIELD);
            APtObj->WorkFlags |= NEW_FRAME;

            /*-----------------------------------------------------------------*/
            /* gestion des actions déclenchées par des anims/frames */

            if (APtObj->PtrAnimAction != 0) {
                GereAnimAction(APtObj, numobj);
            }

            /*-----------------------------------------------------------------*/
            /* frame suivante test fin anim */

            if (flag & FLAG_LAST_FRAME) {
                APtObj->WorkFlags &= ~(OK_HIT | OK_SUPER_HIT | OK_RENVOIE | LEFT_JUMP | RIGHT_JUMP | WAIT_SUPER_HIT);

                if (APtObj->FlagAnim != ANIM_REPEAT) {
                    Jumping = FALSE;

                    APtObj->GenAnim = APtObj->NextGenAnim;
                    numanim = SearchAnim(APtObj->GenAnim, numobj);
                    if (numanim == -1) {
                        APtObj->GenAnim = GEN_ANIM_RIEN;
                        numanim = SearchAnim(GEN_ANIM_RIEN, numobj);
                    }
                    ObjectInitAnim(&APtObj->Obj, (void *)(uintptr_t)(U32)numanim);

                    APtObj->PtrAnimAction = SearchPtrAnimAction;

                    APtObj->FlagAnim = ANIM_REPEAT;
                    APtObj->HitForce = 0;
                }

                // gere actions premiere frame
                if (APtObj->PtrAnimAction != 0) {
                    S32 frame = APtObj->Obj.LastFrame;
                    APtObj->Obj.LastFrame = -1;

                    GereAnimAction(APtObj, numobj);

                    APtObj->Obj.LastFrame = frame;
                }

                APtObj->WorkFlags |= ANIM_END;
            }
            /*-----------------------------------------------------------------*/
        } /* new frame */
    }
    /* if anim != -1 */
    else {
        // Au cas ou ce soit un objet avec body mais sans anim,
        // comme par exemple (mais vraiment un exemple au hasard,
        // hein) les WAGONS !!!!! (ca faisait un petit bug)
        Nxw = APtObj->Obj.X;
        Nyw = APtObj->Obj.Y;
        Nzw = APtObj->Obj.Z;
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
static void DoAnimSprite3D() {
    S32 flag, n;

    if (APtObj->HitForce != 0)
        APtObj->WorkFlags |= OK_HIT;

    /* gestion anim pour sprite */

    Nxw = APtObj->Obj.X;
    Nyw = APtObj->Obj.Y;
    Nzw = APtObj->Obj.Z;

    if (!(APtObj->WorkFlags & FALLING)) {
        if (APtObj->SRot != 0) /* vitesse deplacement */
        {
            n = GetDeltaMove(&APtObj->BoundAngle.Move);

            Rotate(n, 0, APtObj->Obj.Alpha); /* alpha */
            Nyw = APtObj->Obj.Y - Z0;
            Rotate(0, X0, APtObj->Obj.Beta);
            Nxw = APtObj->Obj.X + X0;
            Nzw = APtObj->Obj.Z + Z0;

            if (APtObj->WorkFlags & AUTO_STOP_DOOR) {
                // c'est obligatoirement un sprite_clip
                if (APtObj->DoorWidth) {
                    // distance ouverture max
                    if (Distance2D(Nxw, Nzw,
                                   APtObj->Obj.LastAnimStepX,
                                   APtObj->Obj.LastAnimStepZ) >= APtObj->DoorWidth) {
                        // recalage violent
                        switch (APtObj->Obj.Beta) {
                        case (768 * MUL_ANGLE): // left
                            Nxw = APtObj->Obj.LastAnimStepX - APtObj->DoorWidth;
                            break;
                        case (256 * MUL_ANGLE): // right
                            Nxw = APtObj->Obj.LastAnimStepX + APtObj->DoorWidth;
                            break;
                        case (512 * MUL_ANGLE): // up
                            Nzw = APtObj->Obj.LastAnimStepZ - APtObj->DoorWidth;
                            break;
                        case (0 * MUL_ANGLE): // down
                            Nzw = APtObj->Obj.LastAnimStepZ + APtObj->DoorWidth;
                            break;
                        }
                        APtObj->WorkFlags &= ~AUTO_STOP_DOOR;
                        APtObj->SRot = 0;
                    }
                }
                // DoorWidth
                else {
                    // je me ferme
                    flag = FALSE;

                    switch (APtObj->Obj.Beta) {
                    case (768 * MUL_ANGLE): // left
                        if (Nxw >= APtObj->Obj.LastAnimStepX)
                            flag = TRUE;
                        break;
                    case (256 * MUL_ANGLE): // right
                        if (Nxw <= APtObj->Obj.LastAnimStepX)
                            flag = TRUE;
                        break;
                    case (512 * MUL_ANGLE): // up
                        if (Nzw >= APtObj->Obj.LastAnimStepZ)
                            flag = TRUE;
                        break;
                    case (0 * MUL_ANGLE): // down
                        if (Nzw <= APtObj->Obj.LastAnimStepZ)
                            flag = TRUE;
                        break;
                    }

                    // attention si porte decalée
                    if (flag) {
                        // position d'origine

                        Nxw = APtObj->Obj.LastAnimStepX;
                        Nyw = APtObj->Obj.LastAnimStepY;
                        Nzw = APtObj->Obj.LastAnimStepZ;

                        APtObj->WorkFlags &= ~AUTO_STOP_DOOR;
                        APtObj->SRot = 0;
                    }
                }
            }
            // auto stop door
        }
        // SRot != 0

        if (APtObj->Flags & PUSHABLE) {
            Nxw += APtObj->Coord.Push.PushX;
            Nyw += APtObj->Coord.Push.PushY;
            Nzw += APtObj->Coord.Push.PushZ;

            APtObj->Coord.Push.PushX = 0;
            APtObj->Coord.Push.PushY = 0;
            APtObj->Coord.Push.PushZ = 0;
        }
    } //	!Falling

    // Gestion des Animations 3DS
    //
    // ptrobj->Coord.A3DS.Num : Num Anim 3DS dans ListAnim3DS
    // ptrobj->Coord.A3DS.Deb : Frame Start (dans le .HQR)
    // ptrobj->Coord.A3DS.Fin : Frame End   (dans le .HQR)
    // ptrobj->SizeSHit : NbFps
    // ptrobj->PtrFile3D: (U32)TimerRefHR de début d'anim

    if ((APtObj->Flags & ANIM_3DS)
            AND(APtObj->SizeSHit > 0)) {
        S32 newsprite;

        if (APtObj->Coord.A3DS.Fin >= APtObj->Coord.A3DS.Deb) {
            // on joue l'anim en avant
            newsprite = BoundRegleTrois(
                APtObj->Coord.A3DS.Deb,                                                            // start
                APtObj->Coord.A3DS.Fin + 1,                                                        // end
                ((APtObj->Coord.A3DS.Fin - APtObj->Coord.A3DS.Deb + 1) * 1000) / APtObj->SizeSHit, // TotalTime
                TimerRefHR - (U64)APtObj->PtrFile3D);

            if (newsprite > APtObj->Coord.A3DS.Fin) {
                newsprite = APtObj->Coord.A3DS.Deb;
                APtObj->PtrFile3D = (U8 *)(uintptr_t)(U32)TimerRefHR;
            }
        } else {
            // on joue l'anim en arriere
            newsprite = BoundRegleTrois(
                APtObj->Coord.A3DS.Deb,                                                            // start
                APtObj->Coord.A3DS.Fin - 1,                                                        // end
                ((APtObj->Coord.A3DS.Deb - APtObj->Coord.A3DS.Fin + 1) * 1000) / APtObj->SizeSHit, // TotalTime
                TimerRefHR - (U64)APtObj->PtrFile3D);

            if (newsprite < APtObj->Coord.A3DS.Fin) {
                newsprite = APtObj->Coord.A3DS.Deb;
                APtObj->PtrFile3D = (U8 *)(uintptr_t)(U32)TimerRefHR;
            }
        }

        if (newsprite != APtObj->Sprite) {
            InitSprite(newsprite, APtObj);
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

/* A step into a wall on a slope or a stairway goes along the wall: its X alone,
   else its Z alone (our upstream pull request #1045, for their issue #818). DoAnim's
   own slide wants the cell beside the wall empty, which a slope's never is. Off a
   slope, a step that slide takes is left to it. */
static void SlideAlongWallOnSlope(void) {
    U8 colx, colz;

    if (WorldColBrick(Nxw, Nyw, Nzw) != 1)
        return;

    colx = WorldColBrick(Nxw, Nyw, OldZ);
    colz = WorldColBrick(OldX, Nyw, Nzw);

    if ((colx == 0 OR colz == 0)
            AND WorldColBrick(OldX, OldY, OldZ) <= 1 AND WorldColBrick(OldX, OldY - 1, OldZ) <= 1)
        return;

    if (colx != 1)
        Nzw = OldZ;
    else if (colz != 1)
        Nxw = OldX;
}

/*──────────────────────────────────────────────────────────────────────────*/

void DoAnim(U8 numobj) {
    T_OBJET *ptrobj;
    U8 col;
    S32 validepos = TRUE;

    APtObj = ptrobj = &ListObjet[(AnimNumObj = numobj)];

    if (APtObj->Obj.Body.Num == -1)
        return;

    OldX = APtObj->OldPosX;
    OldY = APtObj->OldPosY;
    OldZ = APtObj->OldPosZ;

    if (numobj == NUM_PERSO) {
        LastValidePos = ValidePos;
        ValidePos = TRUE; // considère par défaut qu'on
    } else
        validepos = FALSE;

    /*──────────────────────────────────────────────────────────────────────────*/
    /* gestion DEP OBJET SPRITE */

    if (APtObj->Flags & SPRITE_3D)
        DoAnimSprite3D();

    /*──────────────────────────────────────────────────────────────────────────*/
    /* gestion anim/DEP OBJET 3D */

    else /* pas SPRITE_3D donc obj articulés (Avez Vous Donc Une Ame? ;)*/
    {
        GereObjAnim(numobj);

        // on the bike the bike's own ride moves him (RACEMOD.CPP's RACEBIKE.INC), not his animation's step
        if (numobj == NUM_PERSO) RaceMod_BikeMove(OldX, OldY, OldZ, &Nxw, &Nyw, &Nzw);

        // Twinsen's car driven indoors (drive_in=, RACEMOD.CPP): its move, as outside (EXTFUNC.CPP DoAnimExt) -- the game's own never
        // let it into a room, and here it stood still, its engine running
        if (APtObj->Move == MOVE_BUGGY_MANUAL)
            DoAnimBuggy(APtObj);
    }

    /*──────────────────────────────────────────────────────────────────────────*/
    // Gestion des WAGONS

    if (APtObj->Move == MOVE_WAGON)
        DoAnimWagon();

    /*──────────────────────────────────────────────────────────────────────────*/
    // pour tous obj/sprite 3d

    // je suis porte par un CARRIER / par quelqu'un ?
    if (!CheckCarryBy(numobj)) {
        validepos = FALSE;
    }

    /*──────────────────────────────────────────────────────────────────────────*/
    // je tombe

    if (APtObj->WorkFlags & FALLING) {
        /* gestion chute avec proportion sur y */
        Nxw = OldX;
        Nyw = OldY + StepFalling;
        Nzw = OldZ;

        validepos = FALSE;
    }

    /*──────────────────────────────────────────────────────────────────────────*/
    /* test CodeJeu Water, Electric And Roller  */

    //------------- Gestion des CodeJeu

    if (!GereCodesJeu(numobj))
        validepos = FALSE;

    /*──────────────────────────────────────────────────────────────────────────*/
    /* test/reajuste pos */
    // ?	APtObj->ObjCol = -1 ;

    if (APtObj->Flags & CHECK_BRICK_COL) {
        S32 memox, memoy, memoz;

        YMap = 0;

        /* reajuste le nyw (nouvelle pos) par rapport à la col en cours	*/

        if ((col = WorldColBrick(OldX, OldY, OldZ)) != 0) {
            if (col == 1) {
#if defined(DEBUG_TOOLS) || defined(TEST_TOOLS)
                if (!(APtObj->Flags & CHECK_ONLY_FLOOR)) {
                    Message("currentpos dans col 1 ?", FALSE);
                    GraphPrintf(TRUE, 0, 0, "NumObj:%d", numobj);
                }
#endif

                Nyw = (Nyw / SIZE_BRICK_Y) * SIZE_BRICK_Y + SIZE_BRICK_Y;

                APtObj->Obj.Y = Nyw; // essai rejette perso
            } else {
                if (APtObj->Move != MOVE_WAGON OR !APtObj->Info)
                    ReajustPos(col);
            }
        }

        if (APtObj->Flags & CHECK_OBJ_COL) {
            CheckObjCol(numobj);
        }

        /*		if( numobj==NUM_PERSO )
		{
			CheckDartCol( NUM_PERSO ) ;
		}
*/
        //  - Optimisation en inversant l'ordre des 2 tests
        if (APtObj->WorkFlags & FALLING) {
            if (APtObj->CarryBy != -1) {
                ReceptionObj();
            }
        }

        /* Not in a jump: its landing dips into the floor, which the test below refuses. */
        if (numobj == NUM_PERSO AND !(APtObj->WorkFlags & ANIM_MASTER_GRAVITY) AND APtObj->Move != MOVE_BUGGY_MANUAL) {
            SlideAlongWallOnSlope();
        }

        // ■■■■■■■■■ 4 coins test la col de la nouvelle pos + size zv

        memox = SaveNxw = Nxw;
        memoy = SaveNyw = Nyw;
        memoz = SaveNzw = Nzw;

        Col1 = 0;

        // (Twinsen's car driven indoors, drive_in= (RACEMOD.CPP): the corners as any object's whose box is bigger than a brick -- Twinsen's own
        // test puts him back against the brick by where he was, his half-box never a brick wide; the car's is two, and at the foot of an
        // incline its nose's corners in the slope bounced it back where it came from: the Temple of Bu's minecart inclines, 2026-11-23)
        const S32 carIndoors = APtObj->Move == MOVE_BUGGY_MANUAL AND CubeMode == CUBE_INTERIEUR;
        if ((AnimNumObj == NUM_PERSO) AND((ptrobj->Flags & COL_BASSE) == 0) AND !carIndoors) {
            if (!DoCornerReajustTwinsen(APtObj->XMin, APtObj->YMin, APtObj->ZMin))
                validepos = FALSE;
            if (!DoCornerReajustTwinsen(APtObj->XMax, APtObj->YMin, APtObj->ZMin))
                validepos = FALSE;
            if (!DoCornerReajustTwinsen(APtObj->XMax, APtObj->YMin, APtObj->ZMax))
                validepos = FALSE;
            if (!DoCornerReajustTwinsen(APtObj->XMin, APtObj->YMin, APtObj->ZMax))
                validepos = FALSE;

            //			col = WorldColBrickFull( Nxw, Nyw, Nzw, APtObj->YMax ) ;
        } else {
            // Pour que des objets ayant une ZV de plus d'un
            // pseudo en X ou en Z puissent monter dans les
            // penches
            if (!(APtObj->Flags & CHECK_ONLY_FLOOR)) {
                // (the indoor car: a corner at the foot of an incline -- CarInclineFoot -- not held back by its supports)
                if (!(carIndoors AND CarInclineFoot(APtObj->XMin, APtObj->YMin, APtObj->ZMin))) DoCornerReajust(APtObj->XMin, APtObj->YMin, APtObj->ZMin);
                if (!(carIndoors AND CarInclineFoot(APtObj->XMax, APtObj->YMin, APtObj->ZMin))) DoCornerReajust(APtObj->XMax, APtObj->YMin, APtObj->ZMin);
                if (!(carIndoors AND CarInclineFoot(APtObj->XMax, APtObj->YMin, APtObj->ZMax))) DoCornerReajust(APtObj->XMax, APtObj->YMin, APtObj->ZMax);
                if (!(carIndoors AND CarInclineFoot(APtObj->XMin, APtObj->YMin, APtObj->ZMax))) DoCornerReajust(APtObj->XMin, APtObj->YMin, APtObj->ZMax);
            }

            //			col = WorldColBrick( Nxw, Nyw, Nzw ) ;
        }

        //************** ATTENTION: test de blindage collis avec objs
        if (memox != Nxw OR memoy != Nyw OR memoz != Nzw) {
            // houullla !!!!!!!!!
            // on s'est fait recaler par le decors, vérifie qu'on
            // n'a pas été éjecter dans un objet sce

            if (IsObjCol(numobj)) {
                // tant pis, on restore l'ancienne pos, et toc!
                Nxw = OldX;
                Nyw = OldY;
                Nzw = OldZ;
            }
        }
        //**************

        col = WorldColBrick(Nxw, Nyw, Nzw);

        // ■■■■■■■■■	test la col de la nouvelle pos reelle

        APtObj->Col = col;

        if (col != 0) {
            if (col == 1) {
                if (APtObj->WorkFlags & FALLING) {
                    ReceptionObj();
                    Nyw = YMap * SIZE_BRICK_Y + SIZE_BRICK_Y;
                } else {
                    // fait glisser
                    //■■■■■■■■		// regarde de dep X puis Z par rapport à old pos

                    // WorldColBrickFull() pour Twinsen ?
                    if (WorldColBrick(Nxw, Nyw, OldZ) != 0) {
                        if (WorldColBrick(OldX, Nyw, Nzw) != 0) {
                            // Cas particulier
                            // Pour virer bug peintre dans 0_EGOUT2.SCE
                            // Objet etant en ANIM_MASTER_GRAVITY, ayant le flag
                            // BRICK_COL mais pas le flag OBJ_FALLABLE alors
                            // que son anim boucle sur une frame ayant une
                            // translation en Y (plonge)
                            if (!(ptrobj->Flags & OBJ_FALLABLE) AND ptrobj->WorkFlags & ANIM_MASTER_GRAVITY) {
                                // ReceptionObj( ) ; // Faut-il le mettre ?
                                Nyw = YMap * SIZE_BRICK_Y + SIZE_BRICK_Y;
                            } else {
                                validepos = FALSE;
                                goto findoanim; /* pos pas acceptee */
                            }
                        } else {
                            Nxw = OldX;
                        }
                    } else {
                        Nzw = OldZ;
                    }
                }
            } else {
                if (APtObj->WorkFlags & FALLING) {
                    ReceptionObj();
                }

                // correction bug chariot dans descente twinsen touche col penchée
                if (APtObj->CarryBy == -1) {
                    if (APtObj->Move != MOVE_WAGON OR !APtObj->Info)
                        ReajustPos(col);
                }
            }

            APtObj->WorkFlags &= ~FALLING;
        } else /* col == 0 */
        {
            /* si sous les pieds != cube plein: susceptible de tomber ou reajuste y */

            /* (Twinsen seated by a script -- RACEMOD.CPP RaceMod_Seated -- stays at his seat's height: not pushed out of the fitting
               under him, CheckObjCol, it holds him up no more) */
            if ((APtObj->Flags & OBJ_FALLABLE) AND(APtObj->CarryBy == -1) AND !(numobj == NUM_PERSO AND RaceMod_Seated())) {
                col = WorldColBrick(Nxw, Nyw - 1, Nzw);
                if (col) {
                    if (APtObj->WorkFlags & FALLING) {
                        ReceptionObj();
                    }

                    ReajustPos(col);
                } else {
                    // Nouvelle methode a remettre en place (le 30/05/95)
                    validepos = FALSE;

                    if (!(APtObj->WorkFlags & ANIM_MASTER_GRAVITY)) {
                        if (!(APtObj->WorkFlags & FALLING)) {
                            Nyw -= DEMI_BRICK_Y; // Magouille pour checkobjcol
                            CheckObjCol(numobj);
                            if (ptrobj->ObjCol == 255)
                                Nyw += DEMI_BRICK_Y; // Magouille pour checkobjcol
                        }

                        if (ptrobj->ObjCol == 255) {
                            if (APtObj->Move == MOVE_WAGON) {
                                if (!APtObj->Info)
                                    APtObj->WorkFlags |= FALLING;
                            } else {
                                if (APtObj->Flags & SPRITE_3D) {
                                    if (WorldColBrick(Nxw + APtObj->XMin, Nyw - 1, Nzw + APtObj->ZMin) != 1 AND WorldColBrick(Nxw + APtObj->XMin, Nyw - 1, Nzw + APtObj->ZMax) != 1 AND WorldColBrick(Nxw + APtObj->XMax, Nyw - 1, Nzw + APtObj->ZMin) != 1 AND WorldColBrick(Nxw + APtObj->XMax, Nyw - 1, Nzw + APtObj->ZMax) != 1) {
                                        APtObj->WorkFlags |= FALLING;
                                    }
                                } else // obj 3D
                                {
                                    if (!WorldColBrick(Nxw, Nyw - SIZE_BRICK_Y / 2, Nzw)) {
                                        if (numobj != NUM_PERSO OR
                                            //									!FlagClimbing )
                                            !FlagClimbing) {
                                            if (APtObj->GenAnim != GEN_ANIM_ARRIMAGE) {
                                                InitAnim(GEN_ANIM_TOMBE, ANIM_TEMPO, numobj);
                                                APtObj->WorkFlags |= FALLING;
                                                PtrZoneClimb = NULL;

                                                if ((numobj == NUM_PERSO)
                                                        AND(!StartYFalling)) {
                                                    StartYFalling = Nyw;
                                                }
                                            }
                                        }
                                    } else {
                                        Nyw = YMap * SIZE_BRICK_Y + SIZE_BRICK_Y;

                                        // Bug Plaque ejectee quand on saute
                                        // dessus
                                        CheckObjCol(numobj);
                                    }
                                }
                            }
                        } else if (APtObj->WorkFlags & FALLING) {
                            ReceptionObj();
                        }
                    }
                }
            }
        }

        if (YMap == -1) {
            APtObj->LifePoint = 0; // bye bye
            validepos = FALSE;
        }
        //-------------
    } else /* ! Flags & CHECK_BRICK_COL */
    {
        if (APtObj->Flags & CHECK_OBJ_COL) {
            CheckObjCol(numobj);
        }
    }

    if (Col1)
        APtObj->Col |= 128;

    /* protege sortie du cube */
    // (but not the race mod's actors put past the cube's edges: RACEMOD.CPP cube_shift_marks)
    extern S32 RaceMod_PastEdge(S32 num);
    S32 pastEdge;
    pastEdge = RaceMod_PastEdge(numobj);

    if (Nxw < DEMI_BRICK_XZ AND !pastEdge)
        Nxw = DEMI_BRICK_XZ;
    if (Nzw < DEMI_BRICK_XZ AND !pastEdge)
        Nzw = DEMI_BRICK_XZ;

    // mettre a jour test a 0

    // Grosse Magouille Cage de la fin
    // (nor a body carried by its track below the floor -- a carrier's goto_point_3d, GERETRAK.CPP: the secret ballroom's stone in the
    // Dark Monk's temple sinks into the floor, drawn under the bricks in front of it as anything below them is; LBA Assembler's
    // Ballroom.BallroomDoor. No retail track puts a point under a floor)
    if (Nyw < 0 AND !(APtObj->Flags & OBJ_ZBUFFER)
            AND !(APtObj->Move == MOVE_TRACK AND (APtObj->Flags & OBJ_CARRIER) AND !(APtObj->Flags & SPRITE_3D)))
        Nyw = 0;

    if (numobj == NUM_PERSO)
        FellOutOfRoom();

    // a mettre en commentaire ????
    // peut-etre pour les objets sortants du cube
    if (Nxw > 64 * SIZE_BRICK_XZ - DEMI_BRICK_XZ AND !pastEdge)
        Nxw = 64 * SIZE_BRICK_XZ - DEMI_BRICK_XZ;
    if (Nzw > 64 * SIZE_BRICK_XZ - DEMI_BRICK_XZ AND !pastEdge)
        Nzw = 64 * SIZE_BRICK_XZ - DEMI_BRICK_XZ;

    /* ok enregistre position */

    APtObj->Obj.X = Nxw;
    APtObj->Obj.Y = Nyw;
    APtObj->Obj.Z = Nzw;

findoanim:

    if (numobj == NUM_PERSO) {
        S16 nu = APtObj->CarryBy;

        if (!LastValidePos AND APtObj->LifePoint <= 0) {
            validepos = FALSE;
        }

        // pour le protopack
        if (Comportement == C_PROTOPACK AND APtObj->GenAnim == GEN_ANIM_MARCHE) {
            validepos = FALSE;
        }

        // blindage Carriers
        if ((nu != -1)
                AND !(nu & CARRY_BY_DECORS)
                    AND(ListObjet[nu].Flags & POS_INVALIDE)) // POS_INVALID
        {
            validepos = FALSE;
        }

        if (validepos) {
#ifdef DEBUG_TOOLS
            if (CheckKey(K_U))
                Message("ValidePos", FALSE);
#endif
            // sauve etat heros pour le prochain SaveValidePos()
            memcpy(&ValideHero, ptrobj, sizeof(T_OBJET));

            ValideHero.Obj.X = OldX;
            ValideHero.Obj.Y = OldY;
            ValideHero.Obj.Z = OldZ;

            if (FirstSave) // on vient de changer de cube
            {
                SaveValidePos();
            }
        } else {
            ValidePos = FALSE;

            if (LastValidePos
                    AND !FirstSave        // on vient de changer de cube
                        AND !FlagChgCube) // on ne sauve pas le contexte
                                          // si l'autosave n'a pas encore
                                          // été faite
            {
                SaveValidePos();
            }
        }

        FirstSave = FALSE;
    }
}

/*══════════════════════════════════════════════════════════════════════════*
			    █▄ ▄█ █▀▀▀█ █   █ █▀▀▀▀
			    ██▀ █ ██  █ ██ ▄▀ ██▀▀
			    ▀▀  ▀ ▀▀▀▀▀ ▀▀▀   ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void ManualRealAngle(T_OBJET *ptrobj) {
    if (Input & I_LEFT)
        ChangeSpeedMove(&ptrobj->BoundAngle.Move, 1024);
    else if (Input & I_RIGHT)
        ChangeSpeedMove(&ptrobj->BoundAngle.Move, -1024);
    else
        ChangeSpeedMove(&ptrobj->BoundAngle.Move, 0);

    if ((Jumping & 1023)
            OR(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
        RestartMove(&ptrobj->BoundAngle.Move);
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/

void ClearRealAngle(T_OBJET *ptrobj) {
    InitBoundAngleMove(&ptrobj->BoundAngle,
                       0,
                       ptrobj->Obj.Beta,
                       ptrobj->Obj.Beta);
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*══════════════════════════════════════════════════════════════════════════*/
void ThrowMecaPingouin(void) {
    T_OBJET *ptrobj = &ListObjet[NUM_PINGOUIN];

    if (PingouinActif)
        return;

    ptrobj->ObjCol = 255;
    ptrobj->LifePoint = MAX_LIFE_POINTS;

    Rotate(0, MECA_PINGOUIN_DISTANCE, ListObjet[NUM_PERSO].Obj.Beta);

    ptrobj->Obj.X = ListObjet[NUM_PERSO].Obj.X + X0;
    ptrobj->Obj.Y = ListObjet[NUM_PERSO].Obj.Y + 1;
    ptrobj->Obj.Z = ListObjet[NUM_PERSO].Obj.Z + Z0;

    ptrobj->CodeJeu = 0;

    ptrobj->Obj.Beta = ListObjet[NUM_PERSO].Obj.Beta;

    if (CheckValidObjPos(NUM_PINGOUIN, NUM_PERSO)) {
        /*		if( CubeMode==CUBE_EXTERIEUR )
		{
			GetShadowExt( ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z ) ;
			ptrobj->Obj.Y = ShadowY+1 ;
		}
*/
        ptrobj->WorkFlags &= ~OBJ_DEAD;
        ptrobj->CarryBy = 0; // pour le forcer à tomber si nécessaire

        ptrobj->GenBody = NO_BODY;
        InitBody(GEN_BODY_NORMAL, NUM_PINGOUIN);
        InitAnim(GEN_ANIM_MARCHE, ANIM_REPEAT, NUM_PINGOUIN);

        ClearRealAngle(ptrobj);

        PtrProjectPoint(ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z);
        RestoreTimer();
        *(U32 *)(&ptrobj->Info) = TimerRefHR + 5 * 1000;

        ptrobj->Info1 = InitIncrustDisp(INCRUST_NUM,
                                        5,
                                        Xp, Yp,
                                        158, (NUM_PINGOUIN << 8) + 2, 1);

        SaveTimer();
        ListVarGame[FLAG_MECA_PINGOUIN]--; // un de moins
        PingouinActif = TRUE;
    } else {
        // sample bip-bip
        PingouinActif = FALSE;

        if (!IsSamplePlaying(SAMPLE_PINGOUIN_ACTIF)) {
            HQ_3D_MixSample(SAMPLE_PINGOUIN_ACTIF, 0x1000, 0, 1,
                            ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z);
        }
    }
}

/*══════════════════════════════════════════════════════════════════════════*/
void ExplodeMecaPingouin(void) {
    S32 x, y, z;
    S32 beta;
    T_OBJET *ptrobj = &ListObjet[NUM_PINGOUIN];
    U8 n;
    U8 hitforce;

    x = ptrobj->Obj.X;
    y = ptrobj->Obj.Y;
    z = ptrobj->Obj.Z;

    beta = ptrobj->Obj.Beta;

    if (ptrobj->Info1 != -1) // Num Incrust Diplay
    {
        ListIncrustDisp[ptrobj->Info1].Num = -1;
        ptrobj->Info1 = -1;
    }

    ptrobj->LifePoint = 0;
    ptrobj->Obj.Body.Num = -1;
    ptrobj->ObjCol = 255;
    PingouinActif = FALSE;

    DoImpact(IMPACT_PINGOUIN,
             ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z,
             NUM_PERSO);

    ptrobj = ListObjet;

    for (n = 0; n < NbObjets; n++, ptrobj++) {
        if (n != NUM_PINGOUIN AND ptrobj->LifePoint > 0 AND ptrobj->Obj.Body.Num != -1) {
            if (Distance3D(x, y, z, ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z) < 2000) {
                hitforce = MagicBallHitForce[MagicLevel];

                if (hitforce > ptrobj->Armure) {
                    hitforce = (U8)(ptrobj->Armure + (hitforce - ptrobj->Armure) * 3);
                }

                HitObj(NUM_PERSO, n, hitforce, beta);
            }
        }
    }
}

/*══════════════════════════════════════════════════════════════════════════*/
/*══════════════════════════════════════════════════════════════════════════*/
/* T_OBJET.	Info		Info1		Info2		Info3

FOLLOW								num obj
FOLLOW_2	etat		label1/label2	distance	num obj


		NumTrack	OffsetTrack

TRACK
TRACK_ATTACK

*/
/*══════════════════════════════════════════════════════════════════════════*/

// Valeur récupérée dans Animit pour l'anim marche du SuperJetPack
#define HEIGHT_JETPACK 543

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void DoDir(U8 numobj) {
    T_OBJET *ptrobj;
    S32 info3;
    S32 angle;

    ptrobj = &ListObjet[numobj];

    if (ptrobj->Obj.Body.Num == -1)
        return;

    // (the hoverboard, no way held over what he can't stand on: it hovers where it is -- RACEMOD.CPP)
    if (numobj == NUM_PERSO) {
        extern void RaceMod_BoardSteer(T_OBJET * o);
        RaceMod_BoardSteer(ptrobj);
    }

    /*-------------------------------------------------------------------------*/
    if (ptrobj->WorkFlags & FALLING
                                    AND ptrobj->GenAnim != GEN_ANIM_ARRIMAGE) {
        if (ptrobj->Move == MOVE_MANUAL) {
            ManualRealAngle(ptrobj);
            LastMyJoy = (Input & I_JOY);
        }
        return;
    }

    if (ptrobj->WorkFlags & SKATING) {
        ptrobj->Obj.Beta = GetBoundAngleMove(&ptrobj->BoundAngle) & 4095;
    }

    // a dupliquer dans les case ??? (pour eviter les tests !)
    if (!(ptrobj->Flags & SPRITE_3D) AND ptrobj->Move != MOVE_WAGON AND ptrobj->Move != MOVE_MANUAL AND ptrobj->Move != MOVE_BUGGY_MANUAL) {
        if (ptrobj->WorkFlags & ANIM_MASTER_ROT) {
            RestartMove(&ptrobj->BoundAngle.Move);
        } else {
            ptrobj->Obj.Beta = GetBoundAngleMove(&ptrobj->BoundAngle) & 4095;
        }
    }

    switch (ptrobj->Move) {
        /*-------------------------------------------------------------------------*/
    case MOVE_MANUAL:

        if ((Input & I_ACTION_ALWAYS)
                AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                    AND(ptrobj->FlagAnim != ANIM_ALL_THEN)) {
            ActionNormal = TRUE;
        } else if (!DemoSlide)
            ActionNormal = FALSE;

        // in the Wannies' skate park the Hoverboard's own frame turns and moves him (RACESKATE.CPP): none of the behaviour's walking
        if (numobj == NUM_PERSO AND RaceSkate_Dir()) {
            if (!RaceSkate_MayAct()) ActionNormal = FALSE;   // (Action in the air and at the coping: the board's grabs and stalls)
            LastInput = Input;
            LastMyJoy = (Input & I_JOY);
            LastMyFire = (Input & I_FIRE);
            break;
        }
        // on Beacon Head's launch deck and in flight the clockwork wings have him (RACEGLIDE.CPP): Action flaps, no talking or searching
        if (numobj == NUM_PERSO AND RaceGlide_Dir()) {
            ActionNormal = FALSE;
            LastInput = Input;
            LastMyJoy = (Input & I_JOY);
            LastMyFire = (Input & I_FIRE);
            break;
        }

        if (numobj == NUM_PERSO) /* protection anim speciales */
        {
            switch (Comportement) {
            case C_SPORTIF:
            case C_SCAPH_INT_SPOR: // Scaphandre Sportif Interieur
            case C_SCAPH_EXT_SPOR: // Scaphandre Sportif Exterieur
                if (!Jumping
                         AND ptrobj->GenAnim == GEN_ANIM_MARCHE AND ptrobj->Obj.LastFrame == 1 - 1) {
                    Jumping = 1024;
                }

                if (Input & I_ACTION_M
                                AND !Pushing
                                    AND !FlagClimbing) {
                    LastJoyFlag = FALSE;

                    if (Jumping & 1024) {
                        if (ptrobj->GenAnim == GEN_ANIM_MARCHE) {
                            // determine pied d'appel
                            if (ptrobj->WorkFlags & LEFT_JUMP)
                                Jumping = DO_LEFT_JUMP;
                            else if (ptrobj->WorkFlags & RIGHT_JUMP)
                                Jumping = DO_RIGHT_JUMP;
                            else
                                Jumping = DO_NORMAL_JUMP;
                        }
                    }

                    if (!Jumping) {
                        Jumping = DO_NORMAL_JUMP;
                    }

                    switch (Jumping) {
                    case DO_NORMAL_JUMP:
                        InitAnim(GEN_ANIM_SAUTE, ANIM_THEN, numobj);
                        break;

                    case DO_LEFT_JUMP:
                        InitAnim(GEN_ANIM_SAUTE_GAUCHE, ANIM_THEN, numobj);
                        break;

                    case DO_RIGHT_JUMP:
                        InitAnim(GEN_ANIM_SAUTE_DROIT, ANIM_THEN, numobj);
                        break;
                    }
                }
                break;

            case C_AGRESSIF:
                if (Input & I_ACTION_M) {
                    LastJoyFlag = TRUE;
                    /* essai control direction pendant combat */
                    ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                    ptrobj->Obj.Beta &= 4095;
                    //	Ici, il y a un bug, le IF qui suit empeche de retirer au hasard une
                    //	nouvelle anim. Resultat, Twinsen combat toujours avec le meme coup...
                    if ((LastInput & I_ACTION_M)
                            AND(ptrobj->GenAnim != GEN_ANIM_RIEN))
                        break;

                    switch (MyRnd(3)) {
                    case 0:
                        InitAnim(GEN_ANIM_COUP_1, ANIM_THEN, numobj);
                        break;
                    case 1:
                        InitAnim(GEN_ANIM_COUP_2, ANIM_THEN, numobj);
                        break;
                    case 2:
                        InitAnim(GEN_ANIM_COUP_3, ANIM_THEN, numobj);
                        break;
                    }
                }
                break;

            case C_DISCRET:
                if (Input & I_ACTION_M) {
                    InitAnim(GEN_ANIM_CACHE, ANIM_TEMPO, numobj);
                    /* Upstream #423 (our PR #990): crouched, the hero turns as he does while he fights or aims. The turn below stands
                       down while I_ACTION_M is held, but ManualRealAngle goes on adding it up, and a sum left there went into the next
                       turn he made, all in one step. */
                    if ((Input & (I_LEFT | I_RIGHT))
                            AND !(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                        ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                        ptrobj->Obj.Beta &= 4095;
                    }
                }
                break;

            // ATTENTION: laisser le 'case C_JETPACK:' juste avant le 'default:'
            case C_JETPACK:
                //			if( Input&I_UP )
                {
                    // (the hoverboard flying keeps its height over a floating stone it is over or near and above -- RACEMOD.CPP
                    // RaceMod_JetFloor: the island's ground alone is under ShadowYHero)
                    { extern S32 RaceMod_JetFloor(S32 floor); ShadowYHero = RaceMod_JetFloor(ShadowYHero); }
                    S32 ydec = ShadowYHero;

                    if (CubeMode == CUBE_EXTERIEUR) {
                        ydec = ReajustPosDecors(ptrobj->Obj.X + ptrobj->XMin,
                                                ptrobj->Obj.Z + ptrobj->ZMin,
                                                ptrobj->Obj.X + ptrobj->XMax,
                                                ptrobj->Obj.Z + ptrobj->ZMax,
                                                ydec,
                                                ptrobj->Obj.Y);
                    }

                    ptrobj->WorkFlags |= FLY_JETPACK;

                    if (TimerRefHR < TimerProto) {
                        Input |= I_UP;
                    }

                    // (LBRA's hoverboard flown backward keeps the flight's height too -- RACEMOD.CPP RaceMod_HoverBack)
                    extern S32 RaceMod_HoverBack(T_OBJET * o, U32 input, S32 ydec, S32 shadowY, S32 height);
                    const S32 hoverBack = RaceMod_HoverBack(ptrobj, Input, ydec, ShadowYHero, HEIGHT_JETPACK);

                    // en train de voler
                    if (Input & I_UP) {
                        if (ptrobj->GenAnim == GEN_ANIM_MARCHE
                                                           AND ptrobj->Obj.LastFrame +
                                                       1 >
                                                   4 - 1) {
                            if (ydec - ShadowYHero <= HEIGHT_JETPACK
                                                          AND !ptrobj->Col) {
                                // tester point de derrière
                                if ((ptrobj->Obj.Y - ShadowYHero) > (HEIGHT_JETPACK + SIZE_BRICK_Y / 2)) {
                                    InitAnim(GEN_ANIM_ARRIMAGE, ANIM_REPEAT, numobj);
                                } else if ((ptrobj->Obj.Y - ShadowYHero) > (HEIGHT_JETPACK - SIZE_BRICK_Y / 2)) {
                                    ptrobj->Obj.Y = ShadowYHero + HEIGHT_JETPACK;
                                }
                            }
                        } else if (ptrobj->GenAnim == GEN_ANIM_ARRIMAGE) {
                            if ((ptrobj->Obj.Y - ShadowYHero) < (HEIGHT_JETPACK /*-SIZE_BRICK_Y/2*/)
                                                                    OR ptrobj->Col) {
                                if (!ptrobj->Col)
                                    ptrobj->Obj.Y = ShadowYHero + HEIGHT_JETPACK;
                                InitAnim(GEN_ANIM_MARCHE, ANIM_REPEAT, numobj);
                                ObjectSetFrame(&(ptrobj->Obj), 3);
                            }
                        }
                    } else if (!hoverBack) {
                        ptrobj->WorkFlags |= CHECK_FALLING;

                        if (ptrobj->GenAnim == GEN_ANIM_ARRIMAGE) {
                            InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                        }
                    }
                }

            case C_PROTOPACK:
                if (TimerRefHR < TimerProto) {
                    Input |= I_UP;
                }

                // On peut pas démarrer en jetpack
                // si on est dans l'eau
                if (/*ptrobj->GenAnim!=GEN_ANIM_MARCHE
			AND*/
                    (ptrobj->CodeJeu >> 4) == CJ_FOOT_WATER
                                                      AND ptrobj->Obj.Y <= -300) {
                    Input &= ~(I_UP);
                }

            default:
                if ((Input & I_ACTION_M)
                        AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                            AND(ptrobj->FlagAnim != ANIM_ALL_THEN)
                                AND ActionNormal != 2) // Anti-rebond avec Buggy
                {
                    ActionNormal = TRUE;
                }
                break;
            }

            // lance balle magique ou autre arme

            if ((Comportement != C_PROTOPACK AND Comportement != C_JETPACK)
                    OR ptrobj->GenAnim != GEN_ANIM_MARCHE) {
                if ((Input & I_THROW)
                        AND(PtrComportement->Flags & CF_WEAPON)) {
                    S32 flagattack = FALSE;

                    switch (Weapon) {
                    case FLAG_BALLE_MAGIQUE: // balle magique
                        if (MagicBallFlags & MAGIC_BALL_LACHEE) {
                            // Si la balle est deja lancee et qu'on
                            // appuie sur la touche <ALT> apres l'avoir
                            // lachee, cela fait revenir la balle
                            MagicBallFlags = MAGIC_BALL_RAPPELEE;
                        } else {
                            if (ListVarGame[FLAG_BALLE_MAGIQUE] == 1) {
                                if (MagicBall == -1) {
                                    InitAnim(GEN_ANIM_LANCE, ANIM_THEN, numobj);
                                    MagicBallFlags = MAGIC_BALL_LANCEE;
                                }
                                LastJoyFlag = TRUE;
                                flagattack = TRUE;
                                /* control direction pendant visée */
                                if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                                    ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                                    ptrobj->Obj.Beta &= 4095;
                                }
                            }
                        }
                        break;

                    case FLAG_SABRE:
                        if (ptrobj->GenBody != GEN_BODY_SABRE) {
                            InitBody(GEN_BODY_SABRE, NUM_PERSO);
                        }

                        // anim frappe rapide
                        InitAnim(GEN_ANIM_SABRE, ANIM_THEN, NUM_PERSO);

                        LastJoyFlag = TRUE;
                        flagattack = TRUE;
                        // control direction pendant visée
                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;

                    case FLAG_DART: // Flechettes
                        if (ListVarGame[FLAG_DART] > 0) {
                            InitAnim(GEN_ANIM_DART, ANIM_THEN, numobj);
                            LastJoyFlag = TRUE;
                            flagattack = TRUE;
                            /* control direction pendant visée */
                            if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                                ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                                ptrobj->Obj.Beta &= 4095;
                            }
                        } else if (ptrobj->GenAnim == GEN_ANIM_RIEN) {
                            // Repasse en balle magique
                            if (ListVarGame[FLAG_BALLE_MAGIQUE]) {
                                Weapon = FLAG_BALLE_MAGIQUE;
                            }
                        }
                        break;

                    case FLAG_CONQUE: // Lancement de coeurs
                        InitAnim(GEN_ANIM_LANCE, ANIM_REPEAT, numobj);

                        flagattack = TRUE;

                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;

                    case FLAG_SARBACANE:
                        // A-t-on le Sarbatron ?
                        if (TabInv[FLAG_SARBACANE].IdObj3D == 0) // non
                            InitAnim(GEN_ANIM_SARBACANE, ANIM_REPEAT, numobj);
                        else
                            InitAnim(GEN_ANIM_SARBATRON, ANIM_REPEAT, numobj);
                        flagattack = TRUE;

                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;

                    case FLAG_GANT:
                        InitAnim(ChoiceAnimGant(), ANIM_THEN, numobj);

                        flagattack = TRUE;

                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;

                    case FLAG_PISTOLASER:
                        InitAnim(GEN_ANIM_PISTOLASER, ANIM_THEN, numobj);

                        flagattack = TRUE;

                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;

                    case FLAG_SCAPHANDRE: // Rayons laser de la combinaison
                        InitAnim(GEN_ANIM_LANCE, ANIM_THEN, numobj);

                        flagattack = TRUE;

                        if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                            ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                            ptrobj->Obj.Beta &= 4095;
                        }
                        break;
                    } // fin switch

                    if (!flagattack) {
                        InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                    }
                } else {
                    if (MagicBallFlags & MAGIC_BALL_LANCEE) {
                        // On a laché la touche <ALT>, se tenir pret a
                        // ramener la balle si le joueur reappuie sur la
                        // touche <ALT>.
                        MagicBallFlags = MAGIC_BALL_LACHEE;
                    }

                    if (LastInput & I_THROW) {
                        if (numobj == NUM_PERSO && ptrobj->GenAnim != GEN_ANIM_RIEN)
                            DbgHeroActionResets++;
                        InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                    }

                    //				AnimGant = FALSE ;
                }
            } // fin test protopack
        }
        /* endif numperso */
        else {
            if ((Input & I_ACTION_M)
                    AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)) {
                ActionNormal = TRUE;
            }
        }

        // SuperJetPack
        if (ptrobj->GenAnim == GEN_ANIM_ARRIMAGE
                                   OR ptrobj->WorkFlags &
            SKATING) {
            /* Upstream #748 (our PR #893, ported by hand): coming down to its float
               height, the Super Jetpack -- LBRA's hoverboard off Twinsun -- turns as it
               does flying level. Its descent anim is ANIM_MASTER_ROT, which the turn
               below defers to, but it turns the hero nowhere: so the turn is made here
               whatever that flag says. ManualRealAngle sets the speed and, the flag
               being set, restarts the move, so each frame turns by one frame's worth. */
            if (ptrobj->GenAnim == GEN_ANIM_ARRIMAGE) {
                if (Input & (I_LEFT | I_RIGHT)) {
                    ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                    ptrobj->Obj.Beta &= 4095;
                }
                ManualRealAngle(ptrobj);
            }
            return;
        }

        if (Jumping
                AND(ptrobj->GenAnim == GEN_ANIM_RIEN OR ptrobj->GenAnim == GEN_ANIM_RECEPTION OR ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
            Jumping = FALSE;
        }

        // on the bike the arrows are the bike's (RACEMOD.CPP's RACEBIKE.INC: pedals, brake, steering): none of the behaviour's walking
        // or turning -- Action, the weapon and the rest above stay the game's
        if (numobj == NUM_PERSO AND RaceMod_BikeDir(Input)) {
            LastInput = Input;
            LastMyJoy = (Input & I_JOY);
            LastMyFire = (Input & I_FIRE);
            break;
        }

        if ((Input & I_ESQUIVE)
                AND(Input & (I_LEFT | I_RIGHT))) {
            // Magouille pour que les esquives interrompent les armes
            Input &= ~(I_FIRE);
        }

        if (!(Input & I_FIRE) OR ActionNormal) {
            S32 test_down;

            if (Input & (I_UP | I_DOWN)) {
                if (Jumping & 1023 AND LastMyJoy & (I_UP | I_DOWN)
                    //			AND !PtrZoneClimb )
                    AND !FlagClimbing) {
                    // skip pour ne pas interrompre un saut
                    // si le joueur n'a pas relacher Up et Down
                    // avant de reappuyer dessus

                    ManualRealAngle(ptrobj);
                    LastMyJoy = (Input & I_JOY);
                    LastMyFire = (Input & I_FIRE);
                    break;
                } else {
                    LastJoyFlag = FALSE;

                    if (!(Jumping & 1024)) {
                        // Seulement si on n'est pas en amorce
                        // de saut en course
                        Jumping = FALSE;
                    }
                }
            }

            if ((LastJoyFlag)
                    AND(((Input & I_JOY) != LastMyJoy)
                            OR((Input & I_FIRE) != LastMyFire))) {
                if (numobj == NUM_PERSO && ptrobj->GenAnim != GEN_ANIM_RIEN)
                    DbgHeroActionResets++;
                InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                Pushing = FALSE;
            }

            if ((FlagClimbing)
                    AND((Input & I_JOY) != LastMyJoy)) {
                InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                Pushing = FALSE;
            }

            LastJoyFlag = FALSE;

            // Pushing contient le numero de l'objet que l'on pousse
            // Donc 1000 est une valeur impossible qui sert de flag d'init
            // anim rien
            if (Pushing == 1000) {
                InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, numobj);
                Pushing = FALSE;
            }

            if (Input & I_UP) {
                test_down = FALSE;

                if (Pushing) {
                    InitAnim(GEN_ANIM_POUSSE, ANIM_TEMPO, numobj);
                    LastJoyFlag = TRUE;
                } else if (FlagClimbing != CLIMBING_UP) {
                    if (Input & I_ESQUIVE) {
                        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
                            InitAnim(GEN_ANIM_ESQUIVE_AVANT, ANIM_ALL_THEN, numobj);
                        }
                    } else
                        InitAnim(GEN_ANIM_MARCHE, ANIM_REPEAT, numobj);

                    // on était en train de descendre
                    if (PtrZoneClimb) {
                        FlagClimbing = CLIMBING_UP;
                        test_down = TRUE;
                    }
                    LastJoyFlag = TRUE;
                }
            } else
                test_down = TRUE;

            if (test_down AND(Input & I_DOWN)) {
                if (FlagClimbing != CLIMBING_DOWN AND ptrobj->GenAnim != GEN_ANIM_ECHDESC) // Descente d'échelle ?
                {
                    if (Input & I_ESQUIVE) {
                        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
                            InitAnim(GEN_ANIM_ESQUIVE_ARRIERE, ANIM_ALL_THEN, numobj);
                        }
                    } else
                        InitAnim(GEN_ANIM_RECULE, ANIM_REPEAT, numobj);

                    // on etait en train de monter
                    if (PtrZoneClimb)
                        FlagClimbing = CLIMBING_DOWN;
                    LastJoyFlag = TRUE;
                }
            }

            if ((Input & I_LEFT) AND !(Jumping & 1023)) {
                LastJoyFlag = TRUE;

                if (ptrobj->GenAnim == GEN_ANIM_RIEN) {
                    if (Input & I_ESQUIVE) {
                        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
                            InitAnim(GEN_ANIM_ESQUIVE_GAUCHE, ANIM_ALL_THEN, numobj);
                        }
                    } else
                        InitAnim(GEN_ANIM_GAUCHE, ANIM_REPEAT, numobj);
                } else {
                    if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                        ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                        ptrobj->Obj.Beta &= 4095;
                    }
                }
            } else if ((Input & I_RIGHT) AND !(Jumping & 1023)) {
                LastJoyFlag = TRUE;

                if (ptrobj->GenAnim == GEN_ANIM_RIEN) {
                    if (Input & I_ESQUIVE) {
                        if (ptrobj->FlagAnim != ANIM_ALL_THEN) {
                            InitAnim(GEN_ANIM_ESQUIVE_DROITE, ANIM_ALL_THEN, numobj);
                        }
                    } else
                        InitAnim(GEN_ANIM_DROITE, ANIM_REPEAT, numobj);
                } else {
                    if (!(ptrobj->WorkFlags & ANIM_MASTER_ROT)) {
                        ptrobj->Obj.Beta += GetDeltaMove(&ptrobj->BoundAngle.Move);
                        ptrobj->Obj.Beta &= 4095;
                    }
                }
            }
        }

        ManualRealAngle(ptrobj);
        LastInput = Input;
        LastMyJoy = (Input & I_JOY);
        LastMyFire = (Input & I_FIRE);
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_BUGGY_MANUAL:
        if ((Input & I_ACTION_M)
                AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)) {
            ActionNormal = 2; // Action Buggy pour en descendre
            InitWaitNoInput(I_ACTION);
            // (outside, the car's own actor's script lets him out on the action key; a room he drove into, drive_in=, has no car of its
            // own, so the engine does: out, and the car back outside where it stood -- BUGGY.CPP LeaveBuggy)
            if (CubeMode == CUBE_INTERIEUR AND !IsBuggyPresent() AND !(ptrobj->WorkFlags & FALLING) AND NewCube == -1) {
                ActionNormal = FALSE;
                ptrobj->Move = MOVE_MANUAL;
                LeaveBuggy(C_NORMAL);
                break;
            }
        } else {
            if ((Input & I_ACTION_ALWAYS)
                    AND !(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                        AND ActionNormal != 2) // Anti-rebond avec Buggy
            {
                ActionNormal = TRUE;
            } else
                ActionNormal = FALSE;
        }

        MoveBuggy(ptrobj);
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_BUGGY:
        ListBuggy[0].LastTimer = TimerRefHR;
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_FOLLOW:
        info3 = ptrobj->Info3; /* num obj to follow */

        angle = GetAngle2D(ptrobj->Obj.X,
                           ptrobj->Obj.Z,
                           ListObjet[info3].Obj.X,
                           ListObjet[info3].Obj.Z);

        angle &= 4095;

        if (ptrobj->Flags & SPRITE_3D
                                OR !ptrobj->SRot) // Pour qu'un objet s'oriente
                                                  // violement vers un autre
        {
            ptrobj->Obj.Beta = angle;
        } else {
            if (!(ptrobj->WorkFlags & TRACK_MASTER_ROT)) // cf TM_ANGLE_RND
            {
                ChangeSpeedBoundAngleMove(&ptrobj->BoundAngle,
                                          ptrobj->SRot,
                                          angle);
            }
        }
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_PINGOUIN:
        // pour etre sur de ne pas etre interrompu par le moteur
        InitAnim(GEN_ANIM_MARCHE, ANIM_REPEAT, NUM_PINGOUIN);

        if (!(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)) {
            if (ptrobj->Col & 128                           // collision decors
                                  OR ptrobj->ObjCol != 255) // collision objet
            {
                ptrobj->Col = 0;
                ExplodeMecaPingouin();
            }

            if (TimerRefHR >= ptrobj->Info) {
                ExplodeMecaPingouin();
            }
        }
        break;

        /*-------------------------------------------------------------------------*/
        /*	case MOVE_FOLLOW_2:
		break ;

	case MOVE_TRACK_ATTACK:
		break ;
*/
        /*-------------------------------------------------------------------------*/
    case MOVE_TRACK:
        if (ptrobj->OffsetTrack == -1)
            ptrobj->OffsetTrack = 0;
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_SAME_XZ:
        info3 = ptrobj->Info3; /* num obj to follow */
        ptrobj->Obj.X = ListObjet[info3].Obj.X;
        ptrobj->Obj.Z = ListObjet[info3].Obj.Z;
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_SAME_XZ_BETA:
        info3 = ptrobj->Info3; /* num obj to follow */
        ptrobj->Obj.X = ListObjet[info3].Obj.X;
        ptrobj->Obj.Z = ListObjet[info3].Obj.Z;
        ptrobj->Obj.Beta = ListObjet[info3].Obj.Beta;
        ClearRealAngle(ptrobj);
        break;

        /*-------------------------------------------------------------------------*/
    // dedié aux wagons
    case MOVE_WAGON:
        DoDirWagon(ptrobj);
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_CIRCLE: // Rotation autour d'un drapeau
                      // en orientant le beta de l'objet sur la
                      // tangeante du cercle
        if (ptrobj->SRot) {
            S32 angle;
            S32 x, z;

            // init du timer
            if (!ptrobj->Info2)
                ptrobj->Info2 = TimerRefHR;

            x = ListBrickTrack[ptrobj->Info3].X;
            z = ListBrickTrack[ptrobj->Info3].Z;

            angle = (((TimerRefHR - ptrobj->Info2) * 320) / ptrobj->SRot) + ptrobj->Info1;
            Rotate(0, ptrobj->Info, angle);
            ptrobj->Obj.X = x + X0;
            ptrobj->Obj.Z = z + Z0;
            ptrobj->Obj.Beta = (1024 + angle) & 4095;
        }
        break;

        /*-------------------------------------------------------------------------*/
    case MOVE_CIRCLE2: // Rotation autour d'un drapeau
                       // en orientant le beta de l'objet face
                       // au drapeau
        if (ptrobj->SRot) {
            S32 angle;
            S32 x, z;

            // init du timer
            if (!ptrobj->Info2)
                ptrobj->Info2 = TimerRefHR;

            x = ListBrickTrack[ptrobj->Info3].X;
            z = ListBrickTrack[ptrobj->Info3].Z;

            angle = (((TimerRefHR - ptrobj->Info2) * 320) / ptrobj->SRot) + ptrobj->Info1;

            Rotate(0, ptrobj->Info, angle);
            ptrobj->Obj.X = x + X0;
            ptrobj->Obj.Z = z + Z0;
            ptrobj->Obj.Beta = (2048 + angle) & 4095;
        }
        break;
    }
    /*──────────────────────────────────────────────────────────────────────────*/
}

/*══════════════════════════════════════════════════════════════════════════*
		   █▀▀▀▄  █    ██▀▀▀ █▀▀▀█ █     █▀▀▀█ █  ▄▀
		   ██  █  ██   ▀▀▀▀█ ██▀▀▀ ██    ██▀▀█ ██▀
		   ▀▀▀▀   ▀▀   ▀▀▀▀▀ ▀▀    ▀▀▀▀▀ ▀▀  ▀ ▀▀
 *══════════════════════════════════════════════════════════════════════════*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void DrawZV(T_OBJET *ptrobj) {
    if (DrawCube(ptrobj->XMin + ptrobj->Obj.X,
                 ptrobj->YMin + ptrobj->Obj.Y,
                 ptrobj->ZMin + ptrobj->Obj.Z,
                 ptrobj->XMax + ptrobj->Obj.X,
                 ptrobj->YMax + ptrobj->Obj.Y,
                 ptrobj->ZMax + ptrobj->Obj.Z,
                 (ptrobj->WorkFlags & FRAME_SHIELD) ? 8 : 0)) {
        BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
    }

    UnsetClip();
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
// appelée si le joueur appuie sur <ESC> pendant une scene automatique
// si CinemaMode>1 (Cube de destination)
void ResetCinemaMode(void) {
    ListVarGame[FLAG_ESC] = 1; // previent scenar

    if (CinemaMode > 1) // Cube de destination
    {
        NumCube = -1; // pour forcer le changement de cube
        NewCube = CinemaMode;
        CinemaSkipCube = CinemaMode;
        CinemaMode = FALSE;

        if (!FlagFade)
            FadeToBlackAndSamples(PtrPal);
        FlagFade = TRUE;
    }
}

/*──────────────────────────────────────────────────────────────────────────*/
static U8 PrevCinemaMode = FALSE; // #354: previous-frame CinemaMode, to detect the retract start

/* The bars' colour. Under the GPU renderer palette index 0 in the 2D layer is the
   present's see-through hole onto the 3D picture, so COUL_CINEMA's bars showed the
   scene through them wherever the 3D is the GPU's (outside); there the darkest other
   entry of the palette in use stands in for it (the game's palettes have a second
   black). The software path keeps COUL_CINEMA. */
static S32 CinemaColour(void) {
    if (!GpuRenderer_IsActive()) return COUL_CINEMA;
    const U8 *pal = PtrPalCurrent ? PtrPalCurrent : PtrPal;
    if (!pal) return COUL_CINEMA;
    S32 best = COUL_CINEMA, bestSum = 0x7FFFFFFF;
    for (S32 i = 1; i < 256; i++) {
        const S32 s = pal[i * 3] + pal[i * 3 + 1] + pal[i * 3 + 2];
        if (s < bestSum) { bestSum = s; best = i; }
    }
    return best;
}

void FixeCinemaMode(S32 flagflip) {
    const S32 coulCinema = CinemaColour();
    // #354: re-arm the letterbox out-ramp whenever the cutscene ends. LM_CINEMA_MODE 0
    // re-arms it (DebCycleCinema/LastYCinema/TimerCinema/DureeCycleCinema), but
    // ResetCinemaMode and the abrupt clears do not, leaving TimerCinema stale so the
    // retract snaps to 0 in a single frame instead of sliding. Detect CinemaMode
    // dropping to 0 with bars still up and restart the ramp from the current position,
    // mirroring the slide-in.
    if (!CinemaMode AND PrevCinemaMode AND ClipWindowYMin > 0) {
        DebCycleCinema = ClipWindowYMin;
        LastYCinema = ClipWindowYMin;
        TimerCinema = TimerRefHR;
        DureeCycleCinema = BoundRegleTrois(1, 500, 39, ClipWindowYMin);
    }
    PrevCinemaMode = CinemaMode;

    if (CinemaMode) {
        if (ClipWindowYMin < 40) {
            // Scrolle vers l'interieur
            if (flagflip) {
                S32 ymin = BoundRegleTrois(DebCycleCinema, 40, DureeCycleCinema, TimerRefHR - TimerCinema);

                SetClipWindow(ClipWindowXMin,
                              ymin,
                              ClipWindowXMax,
                              (S32)ModeDesiredY - 1 - ymin);
            }

            if (ClipWindowYMin > 0) {
                MemoClipWindow();
                UnsetClipWindow();

                Box(0, 0, (S32)ModeDesiredX - 1, MemoClipWindowYMin - 1, coulCinema);
                Box(0, MemoClipWindowYMax + 1, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1, coulCinema);

                if (flagflip) {
                    BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, MemoClipWindowYMin - 1);
                    BoxStaticAdd(0, MemoClipWindowYMax + 1, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
                }

                RestoreClipWindow();
            }
        } else if (!flagflip) // changement de caméra
        {
            MemoClipWindow();
            UnsetClipWindow();

            Box(0, 0, (S32)ModeDesiredX - 1, MemoClipWindowYMin - 1, coulCinema);
            Box(0, MemoClipWindowYMax + 1, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1, coulCinema);

            RestoreClipWindow();
        }
    } else {
        // Scrolle vers l'exterieur
        if (ClipWindowYMin > 0) {
            LastYCinema = ClipWindowYMin;

            if (flagflip) {
                S32 ymin = BoundRegleTrois(DebCycleCinema, 0, DureeCycleCinema, TimerRefHR - TimerCinema);

                SetClipWindow(ClipWindowXMin,
                              ymin,
                              ClipWindowXMax,
                              (S32)ModeDesiredY - 1 - ymin);
            }

            MemoClipWindow();
            UnsetClipWindow();

            if (MemoClipWindowYMin > 0) {
                Box(0, 0, (S32)ModeDesiredX - 1, MemoClipWindowYMin - 1, coulCinema);
                Box(0, MemoClipWindowYMax + 1, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1, coulCinema);
            }

            if (flagflip) {
                BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, 39);
                BoxStaticAdd(0, (S32)ModeDesiredY - 41, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);
            }

            RestoreClipWindow();
        } else if (ClipWindowYMin != LastYCinema) {
            // derniere bande à effacer
            if (flagflip) {
                MemoClipWindow();
                UnsetClipWindow();

                BoxStaticAdd(0, 0, (S32)ModeDesiredX - 1, 39);
                BoxStaticAdd(0, (S32)ModeDesiredY - 41, (S32)ModeDesiredX - 1, (S32)ModeDesiredY - 1);

                RestoreClipWindow();
            }

            LastYCinema = ClipWindowYMin;
        }
    }
}

/*──────────────────────────────────────────────────────────────────────────*/
void RestoreCinemaMode(void) {
    if (!CinemaMode
            AND(ClipWindowYMin > 0 OR ClipWindowYMin != LastYCinema)) {
        // restore Log
        CopyBlock(0, ClipWindowYMin, (S32)ModeDesiredX - 1, 39, Screen, 0, ClipWindowYMin, Log);
        CopyBlock(0, (S32)ModeDesiredY - 41, (S32)ModeDesiredX - 1, ClipWindowYMax, Screen, 0, (S32)ModeDesiredY - 41, Log);
    }
}

/*──────────────────────────────────────────────────────────────────────────*/
static S32 FlagFlip = 0;
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
void AfficheShadow(T_SORT *pt, S32 beta) {
    if (PtrProjectShadow(pt, beta)) {
        if (ClipXMin <= ClipXMax
                            AND ClipYMin <= ClipYMax) {
            S32 xmin, xmax, zmin, zmax;
            S32 yw /*= pt->Yw*/;

            DrawShadow();

            yw = pt->Yw;

            // Magouille pour eviter de se faire recouvrir
            // dans les penchés en Interieur
            /*			if( CubeMode==CUBE_INTERIEUR )
			{
				if( WorldColBrick( pt->Xw, yw, pt->Zw ) > 1 )
					yw += SIZE_BRICK_Y ;
			}
*/
            xmin = pt->XMin - pt->Xw;
            xmax = pt->XMax - pt->Xw;
            zmin = pt->ZMin - pt->Zw;
            zmax = pt->ZMax - pt->Zw;

            DrawRecover(pt->Xw, yw, pt->Zw,
                        pt->YMax - yw,
                        ade_max((xmax - xmin) / 2, (zmax - zmin) / 2));
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
/* A room's sprite (a door, a goodie) at the interior view's scale (ISOVIEW.H).
   PtrAffGraph at ISO_SCALE_ONE; it is not scaled itself because the HUD, the
   inventory and the menus draw through it too. */
static void AffSpriteIso(S32 xp, S32 yp, S32 sprite) {
    if (IsoScale == ISO_SCALE_ONE) {
        PtrAffGraph(xp, yp, sprite);
    } else if (sprite >= 100) {
        AffGraphIso(0, xp, yp, HQR_Get(HQRPtrSprite, sprite));
    } else {
        S32 f = ISO_PX(ScaleFactorSprite);
        ScaleSprite(0, xp, yp, f, f, HQR_Get(HQRPtrSpriteRaw, sprite));
    }
}

/* The window a SPRITE_CLIP object is drawn in (a door's opening), in 1997 pixels
   from the room's origin, at the interior view's scale. The max edges are
   inclusive: the last screen pixel of that 1997 one. */
static void SetSpriteClip(const T_OBJET *ptrobj) {
    SetClip(ISO_PX(ptrobj->Info) + XpOrgw, ISO_PX(ptrobj->Info1) + YpOrgw,
            ISO_PX(ptrobj->Info2 + 1) - 1 + XpOrgw, ISO_PX(ptrobj->Info3 + 1) - 1 + YpOrgw);
}

S32 AffOneObject(T_SORT *pt) {
    T_OBJET *ptrobj;
    T_EXTRA *ptrextra;
    T_DART *ptrd;
    S32 aff;
    S32 numobj, typeobj;
    S32 num;
    S32 memoy;
    S32 memoymax;

    numobj = pt->NumObj;
    typeobj = numobj & ~1023;
    numobj &= 1023;

    ptrobj = &ListObjet[numobj];

    UnsetClip();

    switch (typeobj) {
    /*------------------------------------------------------------------------*/
    case TYPE_OBJ_3D:
        if (CubeMode == CUBE_EXTERIEUR) {
            if (ptrobj->Flags & (OBJ_ZBUFFER | OBJ_IN_WATER))
                Switch_Fillers(FILL_POLY_FOG_NZW);

            SetCLUT(PalLevel +
                    16 * BoundRegleTrois(0, 15,
                                         ClipZFar - StartZFog,
                                         pt->Z - StartZFog));
        }

        if (ptrobj->WorkFlags & DRAW_SHADOW) {
            S32 nu = ptrobj->CarryBy;

            memoymax = pt->YMax;
            memoy = pt->Yw;
            pt->YMax = memoy;

            if ((nu != -1)
                    AND !(nu & CARRY_BY_DECORS)) {
                pt->Yw = ListObjet[nu].Obj.Y + ListObjet[nu].YMax;
            }

            AfficheShadow(pt, ptrobj->Obj.Beta);
            ptrobj->WorkFlags &= ~(DRAW_SHADOW);

            pt->Yw = memoy;
            pt->YMax = memoymax;

            UnsetClip();
        }

        if (!(ptrobj->WorkFlags & MANUAL_INTER_FRAME)) {
            ObjectSetInterFrame(&ptrobj->Obj);
        }

        if (FlagWater AND(numobj == NUM_PERSO)
                AND CubeMode == CUBE_INTERIEUR
                                    AND !ModeLabyrinthe) {
            SetClip(0, 0, ModeDesiredX - 1, FlagWater);
        }
        // (treading water in a pool whose water is bricks, he is drawn above the water's line only -- RACEMOD.CPP pool=, RaceMod_PoolWaterline)
        if (numobj == NUM_PERSO AND CubeMode == CUBE_INTERIEUR) {
            extern S32 RaceMod_PoolWaterline(S32 *y);
            S32 surface;
            if (RaceMod_PoolWaterline(&surface)) {
                LongProjectPoint(ptrobj->Obj.X, surface, ptrobj->Obj.Z);
                SetClip(0, 0, ModeDesiredX - 1, Yp);
            }
        }

        /* Exterior bodies open the 3D pass so they batch into the offscreen
           target at render-scaled resolution; with GpuScene, interior bodies
           join them (the room already lives in the FBO). Menu/holomap/credits
           callers of ObjectDisplay never open it and keep the software Log
           path. */
        if (GpuRenderer_IsActive() AND(CubeMode == CUBE_EXTERIEUR OR(GpuScene AND CubeMode == CUBE_INTERIEUR))) {
            GpuRenderer_Begin3DPass();
        }
        // (on the Hoverboard in the skate park he is posed by what the board does -- RACESKATE.CPP -- and his frame put back after)
        if (numobj == NUM_PERSO) RaceSkate_Pose(&ptrobj->Obj, TRUE);
        // (and on the bike by what the bike does -- RACEMOD.CPP's RACEBIKE.INC)
        if (numobj == NUM_PERSO) RaceMod_BikePose(&ptrobj->Obj, TRUE);
        // (and his car by the trick it does over a jump -- RACEMOD.CPP's RACETRICK.INC)
        if (numobj == NUM_PERSO) RaceMod_TrickPose(&ptrobj->Obj, TRUE);
        // (and in free aim with the laser pistol held out at what he aims at -- RACEAIM.CPP)
        if (numobj == NUM_PERSO) RaceAim_Pose(&ptrobj->Obj, TRUE);
        aff = ObjectDisplay(&ptrobj->Obj);
        if (numobj == NUM_PERSO) RaceAim_Pose(&ptrobj->Obj, FALSE);
        if (numobj == NUM_PERSO) RaceMod_TrickPose(&ptrobj->Obj, FALSE);
        if (numobj == NUM_PERSO) RaceMod_BikePose(&ptrobj->Obj, FALSE);
        if (numobj == NUM_PERSO) RaceSkate_Pose(&ptrobj->Obj, FALSE);
        // (Twinsen's arms again over the duvet he reaches over -- RACEMOD.CPP pull=)
        if (aff) RaceMod_DrawOver(numobj);
        if (GpuRenderer_IsActive() AND(CubeMode == CUBE_EXTERIEUR OR(GpuScene AND CubeMode == CUBE_INTERIEUR))) {
            GpuRenderer_End3DPass();
        }

        if (aff) /* objet pas tout clippé */
        {
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                S32 yw = ptrobj->Obj.Y;
                // (in a pool whose water is bricks: the bricks in front of someone at the surface -- RACEMOD.CPP RaceMod_PoolRecoverY)
                if (numobj == NUM_PERSO AND CubeMode == CUBE_INTERIEUR) {
                    extern S32 RaceMod_PoolRecoverY(S32 *y);
                    RaceMod_PoolRecoverY(&yw);
                }

                // Magouille pour eviter de se faire recouvrir
                // dans les penchés en Interieur
                /*				if( CubeMode==CUBE_INTERIEUR )
				{
//					AND (ptrobj->Col&127) > 1 )
					if( WorldColBrick(ptrobj->Obj.X,yw,ptrobj->Obj.Z) > 1 )
					{
						yw+=SIZE_BRICK_Y ;
					}
				}
*/
                ptrobj->WorkFlags |= WAS_DRAWN;

                // ATTENTION: un objet en OBJ_ZBUFFER ne peut faire
                // recaler la camera automatiquement !!!!!!

                if (ptrobj->Flags & (OBJ_ZBUFFER | OBJ_IN_WATER)) {
                    // grosse magouille cage de la fin
                    if (CubeMode == CUBE_INTERIEUR) {
                        DrawOverBrickCage((ptrobj->Obj.X + ptrobj->XMax) / SIZE_BRICK_XZ,
                                          (ptrobj->Obj.Y) / SIZE_BRICK_Y,
                                          (ptrobj->Obj.Z + ptrobj->ZMax) / SIZE_BRICK_XZ);
                    }

                    BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
                } else if (RaceMod_NoRecover(numobj)) {
                    // (a prop drawn whole into the background, no brick over it: RACEMOD.CPP no_recover=; or Twinsen lying in a bed of
                    // bricks, bed_scene=. Its box still restored from the background next frame, as DrawRecover would have it: one
                    // that moves -- Twinsen lying down -- left his head's sweep painted behind the pillow, 2026-11-26)
                    BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
                } else {
                    // (and a round prop in the background in front of it: RACEMOD.CPP occluder=)
                    RaceMod_Occlude(numobj);
                    if (DrawRecover(ptrobj->Obj.X, yw, ptrobj->Obj.Z, ptrobj->YMax,
                                    ade_max((ptrobj->XMax - ptrobj->XMin) / 2, (ptrobj->ZMax - ptrobj->ZMin) / 2))) {
                        // Objet complètement masqué
                        if (numobj == NumObjFollow)
                            FollowCamNoteHidden(1);

                        /* cam_obstruct: while the Auto camera's own clearance is
                         * still raising the view over what hides him, it is told
                         * to hurry and the recentre is left out.
                         *
                         * Neither while a blend runs (cam_shot_blend_ms,
                         * cam_center_blend_ms): the view drawn is on its way
                         * between two others for a fraction of a second, and
                         * where it passes is no reason to put the camera
                         * anywhere. Tested before the clearance, which would
                         * learn a floor from it. */
                        if (numobj == NumObjFollow
                                          AND TestNumObjFollow // protec boucle infinie
                                              AND !CameraZone
                                                  AND !RaceAim_HasView()
                                                      AND !FollowCamBlending()
                                                          AND !FollowCamObstructHidden()) {
                            TestNumObjFollow = FALSE;
                            FollowCamNoteHidden(3);
                            {
                                /* A recentre the engine makes because it lost
                                 * sight of the hero, not one the player asked
                                 * for. It resets the pitch on screen as it
                                 * always has, but it is not a statement of where
                                 * the player wants the camera to rest, so what
                                 * the Auto camera remembers as its own pitch is
                                 * put back. */
                                S32 ownPitch = FollowCamOwnPitch();
                                CameraCenter(1);
                                if (ownPitch >= 0)
                                    FollowCamNoteOwnPitch(ownPitch);
                            }
                            return TRUE;
                        }
                    } else if (numobj == NumObjFollow) {
                        TestNumObjFollow = TRUE;
                        FollowCamObstructSeen();
                    }
                    // (behind the Casino ring's table: its canvas drawn again over the table's bricks just pasted -- RACEMOD.CPP)
                    RaceMod_RedrawOver(numobj);
                    // (climbing into a bed of bricks: what of him is over it drawn again over its bricks -- RACEMOD.CPP climb=)
                    if (RaceMod_ClimbsOver(numobj)) {
                        const S32 pass = GpuRenderer_IsActive() AND(CubeMode == CUBE_EXTERIEUR OR(GpuScene AND CubeMode == CUBE_INTERIEUR));
                        if (pass) GpuRenderer_Begin3DPass();
                        RaceMod_DrawClimbOver(numobj);
                        if (pass) GpuRenderer_End3DPass();
                    }
                }

                if ((ptrobj->Flags & OBJ_BACKGROUND)
                        AND((FlagFlip == AFF_ALL_FLIP)
                                OR(FlagFlip == AFF_ALL_NO_FLIP))) {
                    CopyBlock(ClipXMin, ClipYMin, ClipXMax, ClipYMax, Log,
                              ClipXMin, ClipYMin, Screen);
                }

                if (DrawZVObjets) {
                    DrawZV(ptrobj);
                }
            }
        }

        // attend d'avoir été affiché pour connaitre les coordonnées
        // d'un de ses points
        if (ptrobj->WorkFlags & WAIT_COORD) {
            // nécessaire 1 seule frame
            ptrobj->WorkFlags &= ~(WAIT_COORD);

            num = ptrobj->Coord.A3DS.Num; // num extra

            if (num != -1) {
                ptrextra = &ListExtra[num];

                num = ptrextra->PosX; // ptrextra->PosX contient le numéro de point

                // recupere coord dans anim
                LongWorldInverseRotatePoint(Obj_ListRotatedPoints[num].X,
                                            Obj_ListRotatedPoints[num].Y,
                                            Obj_ListRotatedPoints[num].Z);

                ptrextra->U.Org.X = ptrextra->PosX = ptrobj->Obj.X + X0;
                ptrextra->U.Org.Y = ptrextra->PosY = ptrobj->Obj.Y + Y0;
                ptrextra->U.Org.Z = ptrextra->PosZ = ptrobj->Obj.Z + Z0;
            }
        }

        if (CubeMode == CUBE_EXTERIEUR
                            AND ptrobj->Flags &
            (OBJ_ZBUFFER | OBJ_IN_WATER)) {
            Switch_Fillers(FILL_POLY_FOG);
        }
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_OBJ_SPRITE:
        num = ptrobj->Obj.Body.Num;

        if (ptrobj->WorkFlags & DRAW_SHADOW) {
            S32 nu = ptrobj->CarryBy;

            memoymax = pt->YMax;
            memoy = pt->Yw;
            pt->YMax = memoy;

            if ((nu != -1)
                    AND !(nu & CARRY_BY_DECORS)) {
                pt->Yw = ListObjet[nu].Obj.Y + ListObjet[nu].YMax;
            }

            if (CubeMode == CUBE_EXTERIEUR) {
                SetCLUT(PalLevel +
                        16 * BoundRegleTrois(0, 15,
                                             ClipZFar - StartZFog,
                                             pt->Z - StartZFog));
            }

            AfficheShadow(pt, ptrobj->Obj.Beta);
            ptrobj->WorkFlags &= ~(DRAW_SHADOW);

            pt->Yw = memoy;
            pt->YMax = memoymax;

            UnsetClip();
        }

        ClearScreenMinMax();

        PtrProjectSprite(ptrobj->Obj.X,
                         ptrobj->Obj.Y,
                         ptrobj->Obj.Z, num);

        if (ptrobj->Flags & SPRITE_CLIP) {
            SetSpriteClip(ptrobj);

            // A remplacer par une fonction de preClipping des
            // sprites
            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                if (!TryGpuWorldSprite(SpriteX, SpriteY, num, ptrobj->Obj.X,
                                       ptrobj->Obj.Y, ptrobj->Obj.Z)) {
                    AffSpriteIso(SpriteX, SpriteY, num);
                }
                UnsetClip();
                SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            }
        } else {
            if (!TryGpuWorldSprite(SpriteX, SpriteY, num, ptrobj->Obj.X,
                                   ptrobj->Obj.Y, ptrobj->Obj.Z)) {
                AffSpriteIso(SpriteX, SpriteY, num);
            }
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
        }

        if (ClipXMin <= ClipXMax
                            AND ClipYMin <= ClipYMax) {
            ptrobj->WorkFlags |= WAS_DRAWN;

            if (ptrobj->Flags & SPRITE_CLIP) {
                DrawRecover3(ptrobj->Obj.LastAnimStepX,
                             ptrobj->Obj.LastAnimStepY,
                             ptrobj->Obj.LastAnimStepZ,
                             ptrobj->YMax,
                             ade_max((ptrobj->XMax - ptrobj->XMin) / 2, (ptrobj->ZMax - ptrobj->ZMin) / 2));
            } else {
                // grosse magouille cage de la fin
                if (ptrobj->Flags & (OBJ_ZBUFFER | OBJ_IN_WATER)) {
                    DrawOverBrickCage((ptrobj->Obj.X + ptrobj->XMax) / SIZE_BRICK_XZ,
                                      (ptrobj->Obj.Y) / SIZE_BRICK_Y,
                                      (ptrobj->Obj.Z + ptrobj->ZMax) / SIZE_BRICK_XZ);

                    BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
                } else {
                    DrawRecover3(ptrobj->Obj.X + ptrobj->XMax,
                                 ptrobj->Obj.Y,
                                 ptrobj->Obj.Z + ptrobj->ZMax,
                                 ptrobj->YMax,
                                 ade_max((ptrobj->XMax - ptrobj->XMin) / 2, (ptrobj->ZMax - ptrobj->ZMin) / 2));
                }
            }

            if ((ptrobj->Flags & OBJ_BACKGROUND)
                    AND((FlagFlip == AFF_ALL_FLIP)
                            OR(FlagFlip == AFF_ALL_NO_FLIP))) {
                CopyBlock(ClipXMin, ClipYMin, ClipXMax, ClipYMax, Log,
                          ClipXMin, ClipYMin, Screen);
            }
            if (DrawZVObjets) {
                DrawZV(ptrobj);
            }
        }
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_OBJ_ANIM_3DS:
        num = ptrobj->Obj.Body.Num;

        if (ptrobj->WorkFlags & DRAW_SHADOW) {
            S32 nu = ptrobj->CarryBy;

            memoymax = pt->YMax;
            memoy = pt->Yw;
            pt->YMax = memoy;

            if ((nu != -1)
                    AND !(nu & CARRY_BY_DECORS)) {
                pt->Yw = ListObjet[nu].Obj.Y + ListObjet[nu].YMax;
            }

            if (CubeMode == CUBE_EXTERIEUR) {
                SetCLUT(PalLevel +
                        16 * BoundRegleTrois(0, 15,
                                             ClipZFar - StartZFog,
                                             pt->Z - StartZFog));
            }

            AfficheShadow(pt, ptrobj->Obj.Beta);
            ptrobj->WorkFlags &= ~(DRAW_SHADOW);

            pt->Yw = memoy;
            pt->YMax = memoymax;

            UnsetClip();
        }

        PtrProjectPoint(ptrobj->Obj.X,
                        ptrobj->Obj.Y,
                        ptrobj->Obj.Z);

        ScaleFactorSprite = DEF_SCALE_FACTOR;

        SpriteX = Xp + ISO_PX(PtrZvAnim3DS[num * 8 + 0]); /* at the interior view's scale */
        SpriteY = Yp + ISO_PX(PtrZvAnim3DS[num * 8 + 1]);

        if (ptrobj->Flags & SPRITE_CLIP) {
            SetSpriteClip(ptrobj);

            // A remplacer par une fonction de preClipping des
            // sprites
            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                if (!TryGpuAnim3DSprite(SpriteX, SpriteY, num, ptrobj->Obj.X,
                                        ptrobj->Obj.Y, ptrobj->Obj.Z)) {
                    AffGraphIso(0, SpriteX, SpriteY, GetPtrAnim3DS(num));
                }
            }
        } else {
            if (!TryGpuAnim3DSprite(SpriteX, SpriteY, num, ptrobj->Obj.X,
                                    ptrobj->Obj.Y, ptrobj->Obj.Z)) {
                AffGraphIso(0, SpriteX, SpriteY, GetPtrAnim3DS(num));
            }
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
        }

        if (ClipXMin <= ClipXMax
                            AND ClipYMin <= ClipYMax) {
            ptrobj->WorkFlags |= WAS_DRAWN;

            if (ptrobj->Flags & SPRITE_CLIP) {
                DrawRecover3(ptrobj->Obj.LastAnimStepX,
                             ptrobj->Obj.LastAnimStepY,
                             ptrobj->Obj.LastAnimStepZ,
                             ptrobj->YMax,
                             ade_max((ptrobj->XMax - ptrobj->XMin) / 2, (ptrobj->ZMax - ptrobj->ZMin) / 2));
            } else {
                DrawRecover3(ptrobj->Obj.X + ptrobj->XMax,
                             ptrobj->Obj.Y,
                             ptrobj->Obj.Z + ptrobj->ZMax,
                             ptrobj->YMax,
                             ade_max((ptrobj->XMax - ptrobj->XMin) / 2, (ptrobj->ZMax - ptrobj->ZMin) / 2));
            }

            if ((ptrobj->Flags & OBJ_BACKGROUND)
                    AND((FlagFlip == AFF_ALL_FLIP)
                            OR(FlagFlip == AFF_ALL_NO_FLIP))) {
                CopyBlock(ClipXMin, ClipYMin, ClipXMax, ClipYMax, Log,
                          ClipXMin, ClipYMin, Screen);
            }
            if (DrawZVObjets) {
                DrawZV(ptrobj);
            }
        }
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_SHADOW:
        if (CubeMode == CUBE_EXTERIEUR) {
            SetCLUT(PalLevel +
                    16 * BoundRegleTrois(0, 15,
                                         ClipZFar - StartZFog,
                                         pt->Z - StartZFog));
        }

        AfficheShadow(pt, numobj << 2);
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_EXTRA:
        ptrextra = &ListExtra[numobj];

        PtrProjectPoint(ptrextra->PosX, ptrextra->PosY, ptrextra->PosZ);

        num = ptrextra->Sprite;
        if (num & 32768) /// effet spécial
        {
            AffSpecial(numobj);
        } else if (ptrextra->Scale > 0 AND (ptrextra->Scale & EXTRA_SCALE_TURNED) AND DrawTurnedExtra(ptrextra, num)) {
            // (drawn laid on its side: DrawTurnedExtra -- a scale of its own with the flag; the game's -1, its sprites' own size, has every
            // bit set, and every sprite thrown at it -- Twinsen's magic ball among them -- was drawn laid on its side, 2026-10-07..08)
        } else // sprite
        {
            SpriteX = Xp + PtrViewPixels(PtrZvExtraRaw[num * 8 + 0]); // Add Hot Spot
            SpriteY = Yp + PtrViewPixels(PtrZvExtraRaw[num * 8 + 1]);

            // Toujours des sprites Raw
            // (the flag is taken off a scale of its own only: -1, the sprite's own size, has every bit set, and without that one it was no
            // longer -1 -- indoors the magic ball and what is dropped were drawn at 0.84 of their size)
            CalculeScaleFactorSprite(ptrextra->PosX, ptrextra->PosY, ptrextra->PosZ,
                                     ptrextra->Scale > 0 ? (ptrextra->Scale & ~EXTRA_SCALE_TURNED) : ptrextra->Scale);

            /* An interior's fixed-size extras (Scale -1: the magic ball, items
               dropped) get the 1997 size from CalculeScaleFactorSprite: grow them
               with the interior view (ISOVIEW.H). The others are sized by
               projecting two points, through the scaled projector, so they have
               grown already. */
            if (CubeMode == CUBE_INTERIEUR AND ptrextra->Scale == -1)
                ScaleFactorSprite = ISO_PX(ScaleFactorSprite);

            void *bank = HQR_Get(HQRPtrSpriteRaw, num);
            if (ptrextra->Flags & EXTRA_MIRROR) {
                // (mirrored about the extra's place: its rows' pixels the other way round, its left edge where its right one was)
                void *mirrored = MirroredRawSprite(num, bank);
                if (mirrored) {
                    const U8 *head = (const U8 *)bank + *(const U32 *)bank;
                    const S32 w = head[0], hot = (S8)head[2];
                    SpriteX = Xp - PtrViewPixels(PtrZvExtraRaw[num * 8 + 0]) - (S32)(((S64)(2 * hot + w) * ScaleFactorSprite) >> 16);
                    bank = mirrored;
                }
            }
            if (ptrextra->Flags & EXTRA_TRANSPARENT) {
                /* (a mirrored sprite too: its copy's bank -- drawn into Log over the GPU's frame it was blended with Log's
                   see-through index 0, dark, and lay over what was drawn after it) */
                if (!TryGpuBlendBank(SpriteX, SpriteY, bank, ScaleFactorSprite, ScaleFactorSprite, PtrTransPal)) {
                    ScaleSpriteTransp(0, SpriteX, SpriteY,
                                      ScaleFactorSprite, ScaleFactorSprite,
                                      bank,
                                      PtrTransPal);
                }
            } else if (!TryGpuExtraBank(SpriteX, SpriteY, bank, ScaleFactorSprite, ScaleFactorSprite,
                                        ptrextra->PosX, ptrextra->PosY,
                                        ptrextra->PosZ)) {
                ScaleSprite(0, SpriteX, SpriteY,
                            ScaleFactorSprite, ScaleFactorSprite,
                            bank);
            }
        }

        SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
        if (ClipXMin <= ClipXMax
                            AND ClipYMin <= ClipYMax) {
            S32 xmin, ymin, zmin, xmax, ymax, zmax;
            S32 yw = ptrextra->PosY;

            // Magouille pour eviter de se faire recouvrir
            // dans les penchés en Interieur
            if (CubeMode == CUBE_INTERIEUR) {
                if (WorldColBrick(ptrextra->PosX, yw, ptrextra->PosZ) > 1)
                    yw += SIZE_BRICK_Y;
            }

            GetExtraZV(ptrextra, &xmin, &ymin, &zmin, &xmax, &ymax, &zmax);

            DrawRecover3(ptrextra->PosX,
                         yw,
                         ptrextra->PosZ,
                         ymax,
                         ade_max((xmax - xmin) / 2, (zmax - zmin) / 2));
        }
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_FLOW: {
        S_PART_FLOW *ptrf = &ListPartFlow[numobj];

        if (AffParticleFlow(ptrf)) {
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);

            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                S32 xw = ptrf->OrgX;
                S32 yw = ptrf->OrgY;
                S32 zw = ptrf->OrgZ;

                // Magouille pour eviter de se faire recouvrir
                // dans les penchés en Interieur
                if (CubeMode == CUBE_INTERIEUR) {
                    xw += ptrf->XMax;
                    zw += ptrf->ZMax;
                    yw += ptrf->YMin;

                    if (WorldColBrick(pt->Xw, yw, pt->Zw) > 1)
                        yw += SIZE_BRICK_Y;
                }

                DrawRecover(xw, yw, zw, ptrf->YMax,
                            ade_max((ptrf->XMax - ptrf->XMin) / 2, (ptrf->ZMax - ptrf->ZMin) / 2));
            }
        }
    } break;

    /*------------------------------------------------------------------------*/
    // Flechettes
    case TYPE_DART:
        ptrd = &ListDart[numobj];

        if (GpuRenderer_IsActive() AND(CubeMode == CUBE_EXTERIEUR OR(GpuScene AND CubeMode == CUBE_INTERIEUR))) {
            GpuRenderer_Begin3DPass();
        }
        aff = BodyDisplay_AlphaBeta(ptrd->PosX, ptrd->PosY, ptrd->PosZ,
                                    ptrd->Alpha, ptrd->Beta, 0,
                                    (U8 *)GivePtrObjFix(ptrd->Body));
        if (GpuRenderer_IsActive() AND(CubeMode == CUBE_EXTERIEUR OR(GpuScene AND CubeMode == CUBE_INTERIEUR))) {
            GpuRenderer_End3DPass();
        }

        if (aff) {
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                S32 yw = ptrd->PosY;

                // Magouille pour eviter de se faire recouvrir
                // dans les penchés en Interieur
                if (CubeMode == CUBE_INTERIEUR) {
                    if (WorldColBrick(ptrd->PosX, yw, ptrd->PosZ) > 1)
                        yw += SIZE_BRICK_Y;
                }

                DrawRecover(ptrd->PosX + ptrd->XMax, yw, ptrd->PosZ + ptrd->ZMax, ptrd->YMax,
                            ade_max((ptrd->XMax - ptrd->XMin) / 2, (ptrd->ZMax - ptrd->ZMin) / 2));
            }
        }
        break;

    /*------------------------------------------------------------------------*/
    case TYPE_LABY:
        AffOneBrick((S16)pt->Xw, (S16)pt->Yw, (S16)pt->Zw);
        break;

        /*------------------------------------------------------------------------*/
    } /* end switch typeobj */
    UnsetClip();

    return FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀

void AffNbFps(void) {
    if (DebugFps) {
        MemoClipWindow(); // au cas ou il y ait le cinema Mode
        UnsetClipWindow();

        CoulText(LBAWHITE, 0);
        // Pin to the bottom-left corner at any render height. The glyph cell is
        // 8 px tall (GraphPrintf), so ModeDesiredY - 8 sits flush with the
        // bottom edge; the original hardcoded 472 only matched 480-tall modes
        // and floated mid-screen at taller resolutions.
        GraphPrintf(FALSE, 0, ModeDesiredY - 8, "%d ", NbFramePerSecond);

        RestoreClipWindow();
        UnsetClip();
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
/*──────────────────────────────────────────────────────────────────────────*/
/* Scene knockout, the scene list and the staging (OBJECT.H). */

static U8 s_hideObj[MAX_OBJETS];
static U8 s_hideExtra[MAX_EXTRAS];
static U8 s_hideFlow[MAX_FLOWS];
static U8 s_hideAll[SCENE_HIDE_KINDS]; /* a whole kind, or shadows / rain */

#define SCENE_LIST_MAX (MAX_OBJETS + MAX_EXTRAS + MAX_FLOWS) /* each at most once a frame */
static struct {
    U8 Kind; /* SCENE_HIDE_OBJ, _EXTRA or _FLOW */
    S16 Num;
} s_sceneList[SCENE_LIST_MAX];
static S32 s_sceneListCount = 0;

static U8 *SceneHide_Slot(S32 kind, S32 n) {
    if (kind == SCENE_HIDE_OBJ AND n >= 0 AND n < MAX_OBJETS)
        return &s_hideObj[n];
    if (kind == SCENE_HIDE_EXTRA AND n >= 0 AND n < MAX_EXTRAS)
        return &s_hideExtra[n];
    if (kind == SCENE_HIDE_FLOW AND n >= 0 AND n < MAX_FLOWS)
        return &s_hideFlow[n];
    return NULL;
}

S32 SceneHide_Set(S32 kind, S32 n, S32 on) {
    U8 *slot;

    if (kind < 0 OR kind >= SCENE_HIDE_KINDS)
        return FALSE;
    if (n == -1) {
        s_hideAll[kind] = on ? 1 : 0;
        return TRUE;
    }
    slot = SceneHide_Slot(kind, n);
    if (!slot)
        return FALSE;
    if (!on AND s_hideAll[kind]) {
        /* One part shown again out of a hidden kind: the rest stay hidden. */
        S32 i;
        for (i = 0; SceneHide_Slot(kind, i); i++)
            *SceneHide_Slot(kind, i) = 1;
        s_hideAll[kind] = 0;
    }
    *slot = on ? 1 : 0;
    return TRUE;
}

S32 SceneHide_Is(S32 kind, S32 n) {
    const U8 *slot;

    if (kind < 0 OR kind >= SCENE_HIDE_KINDS)
        return FALSE;
    if (s_hideAll[kind])
        return TRUE;
    slot = SceneHide_Slot(kind, n);
    return slot ? *slot : FALSE;
}

void SceneHide_Clear(void) {
    memset(s_hideObj, 0, sizeof(s_hideObj));
    memset(s_hideExtra, 0, sizeof(s_hideExtra));
    memset(s_hideFlow, 0, sizeof(s_hideFlow));
    memset(s_hideAll, 0, sizeof(s_hideAll));
}

static void SceneList_Note(S32 kind, S32 n) {
    if (s_sceneListCount < SCENE_LIST_MAX) {
        s_sceneList[s_sceneListCount].Kind = (U8)kind;
        s_sceneList[s_sceneListCount].Num = (S16)n;
        s_sceneListCount++;
    }
}

S32 SceneList_Count(void) {
    return s_sceneListCount;
}

void SceneList_Describe(S32 i, char *buf, S32 size) {
    S32 n;

    if (size <= 0)
        return;
    buf[0] = '\0';
    if (i < 0 OR i >= s_sceneListCount)
        return;
    n = s_sceneList[i].Num;
    if (s_sceneList[i].Kind == SCENE_HIDE_OBJ) {
        const T_OBJET *o = &ListObjet[n];
        snprintf(buf, (size_t)size, "obj %d body=%d pos=(%d,%d,%d)%s%s", (int)n,
                 (int)o->Obj.Body.Num, (int)o->Obj.X, (int)o->Obj.Y, (int)o->Obj.Z,
                 (o->Flags & OBJ_IN_WATER) ? " in-water" : "",
                 (o->Flags & SPRITE_3D) ? " sprite" : "");
    } else if (s_sceneList[i].Kind == SCENE_HIDE_EXTRA) {
        const T_EXTRA *e = &ListExtra[n];
        snprintf(buf, (size_t)size, "extra %d sprite=%d pos=(%d,%d,%d)", (int)n, (int)e->Sprite,
                 (int)e->PosX, (int)e->PosY, (int)e->PosZ);
    } else {
        const S_PART_FLOW *f = &ListPartFlow[n];
        snprintf(buf, (size_t)size, "flow %d dots=%d owner=%d org=(%d,%d,%d)", (int)n,
                 (int)f->NbDot, (int)f->Owner, (int)f->OrgX, (int)f->OrgY, (int)f->OrgZ);
    }
}

S32 SceneStage_Flow(S32 num, S32 x, S32 y, S32 z, S32 beta, S32 owner, S32 age) {
    S_PART_FLOW *ptrf;

    if (num < 0 OR num >= FlowCount() OR TabPartFlow[num].NbDot <= 0)
        return -1;
    ptrf = GetFirstFlowDispo();
    if (!ptrf OR !CreateParticleFlow(0, owner, 0, x, y, z, beta, num))
        return -1;
    /* CreateParticleFlow leaves Owner alone unless the flow waits for
       coordinates; the listing shows the object it is put on. */
    ptrf->Owner = owner;
    /* Dots move by TimerRefHR - FlowTimerStart, and only the simulation steps
       them: start the flow `age` ms ago and step it once, so a frozen frame
       shows it in flight. */
    ptrf->FlowTimerStart = TimerRefHR - (U32)(age > 0 ? age : 0);
    if (!AnimParticleFlow(ptrf))
        return -2; /* every dot has landed: the step frees the slot */
    return (S32)(ptrf - ListPartFlow);
}

void SceneStage_FromCamera(S32 *x, S32 *z, S32 behind, S32 aside) {
    /* Along the ground, from where the camera stands: behind a body from this
       view whatever way the camera faces. Aside is square to that, to the
       right on screen. */
    S32 dx = *x - CameraX;
    S32 dz = *z - CameraZ;
    S32 d = (S32)Distance2D(CameraX, CameraZ, *x, *z);

    if (d <= 0)
        return;
    *x += (S32)(((S64)dx * behind - (S64)dz * aside) / d);
    *z += (S32)(((S64)dz * behind + (S64)dx * aside) / d);
}

S32 SceneStage_Extra(S32 sprite, S32 x, S32 y, S32 z) {
    /* An animated sprite from `sprite` to itself, which holds the one sprite
       until its time runs out; no hit force, so it touches nothing. */
    HQR_GET_CALLBACK *memoerrorfunc;
    U8 *ptr;

    if (sprite < 0 OR sprite > 32767) /* bit 15 marks a special extra */
        return -1;
    /* A number past the bank's end would make HQR_Get's error call end the
       game (ErrorHQRGet); ask with it off, as HQ_MixSample does. */
    memoerrorfunc = HQRGetErrorFunc;
    HQRGetErrorFunc = NULL;
    ptr = GetPtrSprite(sprite);
    HQRGetErrorFunc = memoerrorfunc;
    if (!ptr)
        return -1;
    return InitExtraAnimSprite(0, x, y, z, (S16)sprite, (S16)sprite, 30000, -1, FALSE, 0);
}

/*──────────────────────────────────────────────────────────────────────────*/

// (race mod) A line said over its speaker's head (INCRUST_TEXT), kept on the screen: broken at its spaces to the screen's width and moved
// in from the edges. The game draws it as one line centred on the speaker, cut wherever that runs off -- the tannoy in the Temple of Bu's
// yard has a tower for a speaker, off the screen for most of the yard. Outside, a line wholly off the screen stays off it: a speaker the
// view has left behind. Returns 1 when it has drawn the line.
#define SAY_PITCH 34                                // (from one line of it to the next)
#define SAY_LINES 6
#define SAY_WIDEST 760
extern S32 RaceMod_Active(void);
static S32 AffSayLines(S32 cx, S32 cy, S32 ink, const char *text) {
    const S32 room = ClipWindowXMax - ClipWindowXMin - 16, most = room < SAY_WIDEST ? room : SAY_WIDEST;
    char lines[SAY_LINES][256];
    S32 nb = 0, wide = 0;
    while (*text == ' ') text++;
    while (*text && nb < SAY_LINES) {
        // the longest run of whole words that fits (one word wider than the screen goes alone)
        size_t take = 0, at = 0;
        const size_t len = strlen(text);
        while (at < len) {
            size_t end = at;
            while (end < len && text[end] == ' ') end++;
            while (end < len && text[end] != ' ') end++;
            memcpy(lines[nb], text, end);
            lines[nb][end] = 0;
            if (take && nb < SAY_LINES - 1 && SizeFont(lines[nb]) > most) break;
            take = at = end;
        }
        lines[nb][take] = 0;
        const S32 w = SizeFont(lines[nb]) + 1;
        if (w > wide) wide = w;
        nb++;
        text += take;
        while (*text == ' ') text++;
    }
    if (!nb) return 0;
    // (its last line where the game's one line goes, the others above it)
    S32 y = cy - 24 - (nb - 1) * SAY_PITCH;
    const S32 high = (nb - 1) * SAY_PITCH + 48;
    if (CubeMode == CUBE_EXTERIEUR && (cx + wide / 2 < ClipWindowXMin || cx - wide / 2 > ClipWindowXMax || y + high < ClipWindowYMin || y > ClipWindowYMax)) return 0;
    if (cx + wide / 2 > ClipWindowXMax - 8) cx = ClipWindowXMax - 8 - wide / 2;
    if (cx - wide / 2 < ClipWindowXMin + 8) cx = ClipWindowXMin + 8 + wide / 2;
    if (y + high > ClipWindowYMax - 4) y = ClipWindowYMax - 4 - high;
    if (y < ClipWindowYMin) y = ClipWindowYMin;
    for (S32 k = 0; k < nb; k++, y += SAY_PITCH) {
        const S32 w = SizeFont(lines[k]) + 1, x = cx - w / 2;
        SetClip(x, y, x + w + 2, y + 48);
        if (ClipXMin > ClipXMax || ClipYMin > ClipYMax) continue;
        ColorFont(0);
        if (!TryGpuIncrustText(x + 2, y + 4, lines[k])) Font(x + 2, y + 4, lines[k]);
        ColorFont(ink);
        if (!TryGpuIncrustText(x, y, lines[k])) Font(x, y, lines[k]);
        BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
    }
    return 1;
}

void AffScene(S32 flagflip) {
    /* Before anything rasterizes: the blend tables have to match the palette
       this frame draws with, and turning the filter on must not let a frame
       sample tables that were never built. */
    Poly_EnsureBlendLUT();
    { extern void RaceMod_Frame(void); RaceMod_Frame(); }                /* a race-track mod's opponent, put where it has got to (RACEMOD.CPP) */
    // (Twinsen sitting down or getting up is drawn on his way between the floor and the seat: his own place back however the drawing ends)
    extern void RaceMod_SeatDrawn(void);
    struct SeatDrawn {
        ~SeatDrawn() { RaceMod_SeatDrawn(); }
    } seatDrawn;

    /* Frame boundary: latch the texture filter for the batches this frame
       enqueues (GpuRenderer_ClearFBO is called by RefreshGrille). */
    GpuRenderer_BeginFrame();
    /* (the HUD over the GPU renderer's frame -- FLOW_A.CPP: a scene frame again, a menu's plate of the frozen frame given up, and while
       it is drawn the HUD's shading darkens the GPU's frame) */
    {
        extern S32 GpuSceneDrawing;
        extern void GpuOverlay_Unplate(void);
        extern void GpuOverlay_SceneFrame(S32 speaking);
        // (a dialogue's window kept opaque over the GPU's frame only while it speaks -- FLOW_A.CPP)
        GpuOverlay_SceneFrame(FlagAnimWhoSpeak);
        GpuOverlay_Unplate();
        GpuSceneDrawing = 1;
        // (the inventory's or the behaviour menu's software plate of the ground, built into Screen for the modal (EXTFUNC.CPP
        // AffGrilleExt_BuildScreenPlate), emptied once the modal is done: outside it the GPU's exterior frame wants Screen empty -- the
        // object pass's recover (ZBufBoxOverWrite2) copies Screen over each body's box where the ground is nearer, and kept, the menu's
        // picture of the ground came back in boxes round the actors, from wherever the menu had been opened: the user's picture,
        // 2026-11-25, "boxes around characters with OpenGL", boxes of brown ground round Zoe and Twinsen in the cut scene after Raph)
        extern S32 GpuScreenPlateStale;
        if (GpuScreenPlateStale AND GpuRenderer_IsActive() AND CubeMode == CUBE_EXTERIEUR AND !GpuRenderer_IsOverlayOpaque() AND Screen) {
            memset(Screen, 0, (size_t)ModeDesiredX * (size_t)ModeDesiredY);
            GpuScreenPlateStale = 0;
        }
    }

    S32 n, c, cmpt;
    S32 dx, dy;
    T_OBJET *ptrobj;
    T_EXTRA *ptrextra;
    T_INCRUST_DISP *ptrdisp;
    S_PART_FLOW *ptrflow;
    T_DART *ptrd;
    U8 *changepal = NULL;

    S32 x, y, z;
    S32 num;
    S32 oldxporg;
    S32 oldyporg;

    S32 txmin, tymin, tzmin, txmax, tymax, tzmax;
    S32 typeobj;

    char string[256];
/*------------------------------------------------------------------------*/
startaffscene:

#ifdef ENABLE_POLY_RECORDING
    // Polygon call recording (Alt+F9) — start recording before ANY rendering
    // (terrain + objects). Must be before RefreshGrille/DrawAnimatedPolys.
    static char polyrec_pending_name[ADELINE_MAX_PATH] = {0};
    if (SnapshotRequested) {
        static int polyrec_counter = 0;
        if (SnapshotName && SnapshotName[0]) {
            // Control harness --polyrec: caller chose the output path.
            snprintf(polyrec_pending_name, sizeof(polyrec_pending_name), "%s", SnapshotName);
        } else {
            snprintf(polyrec_pending_name, sizeof(polyrec_pending_name), "polyrec_%04d.lba2polyrec", polyrec_counter++);
        }
        polyrec_start(polyrec_pending_name);
        // Provide RGB palette for PPM output
        {
            U8 *active_pal = PtrPalCurrent ? PtrPalCurrent : PalettePcx;
            if (active_pal)
                polyrec_set_rgb_palette(active_pal);
        }
        SnapshotRequested = 0;
    } else {
        polyrec_pending_name[0] = 0;
    }
#endif

    FlagFlip = flagflip; //	Beurk, cf AffOneObject()

#ifdef ENABLE_POLY_RECORDING
    // When recording, force a full redraw (terrain + objects) so the recording
    // captures all polygon calls. Without this, AFF_OBJETS_* modes skip terrain
    // rendering (it was drawn in a previous frame) and the recording misses it.
    if (polyrec_pending_name[0] && flagflip != AFF_ALL_NO_FLIP && flagflip != AFF_ALL_FLIP) {
        flagflip = AFF_ALL_NO_FLIP;
    }
#endif

    oldxporg = XpOrgw;
    oldyporg = YpOrgw;

    /*------------------------------------------------------------------------*/

    UnsetClip();

    /* BoxClean restores Screen→Log by default. Under GpuScene the interior
       room lives in the FBO, so Log's dirty regions must clear to 0 for the
       present to show the room through — and Screen may hold the plate a 2D
       modal rebuilt on demand, which the default restore would paste over
       the FBO bodies. Set every AffScene so mid-dialog BoxClean callers
       inherit the rule; flag off / exterior restore the default and stay
       byte-identical. */
    if (GpuRenderer_IsSceneInterior())
        SetBoxOneClean(DefaultBoxOneClear);
    else
        SetBoxOneClean(NULL);

    switch (flagflip) {
    case AFF_OBJETS_FLIP:
        //			BoxClean() ;
    case AFF_OBJETS_NO_FLIP:
        BoxClean(); // ATTENTION: rajouté le 30/05/97
        if (!FlagAnimWhoSpeak) {
            RestoreCinemaMode(); // Scrolle les bandes noires
            if (CubeMode == CUBE_EXTERIEUR) {
                /* Scrub the offscreen target back to the terrain captured at
                   the end of the terrain pass before the flagged-body pass
                   draws, erasing the previous frame's shadow spans the paused
                   target kept (BoxClean only restores Log). This runs before
                   DrawAnimatedPolys so that frame's NZW polys paint over the
                   restored terrain, exactly as the software BoxClean +
                   DrawAnimatedPolys sequence does on Log. */
                if (GpuRenderer_IsActive())
                    GpuRenderer_RestoreTerrain();
                DrawAnimatedPolys();
            } else if (GpuScene AND GpuRenderer_IsActive()) {
                /* Interior with GpuScene: bodies batch into the FBO the same
                   way, so the previous frame's body paint has to be scrubbed
                   before this frame's flagged-body pass draws. No
                   DrawAnimatedPolys — that path is exterior terrain NZW. */
                GpuRenderer_RestoreTerrain();
            }
        } else if (GpuRenderer_IsActive() AND (CubeMode == CUBE_EXTERIEUR OR GpuScene)) {
            /* A speaker's animation in a dialogue redraws the bodies too (AffScene's object pass, its boxes cleaned on Log), so the
               offscreen target starts again from the terrain as well: kept, each step's pose was drawn over the last ones -- the
               speaker smeared, a necklace's lines thick blobs (Zoe's, scene 42's cut scene). The animated polys go back on with it
               (the restore took them off the target; the software keeps the last frame's on Log, still). */
            GpuRenderer_RestoreTerrain();
            if (CubeMode == CUBE_EXTERIEUR)
                DrawAnimatedPolys();
        }
        break;

    case AFF_ALL_FLIP:
        // Pour ecraser MemoClipWindowYMin qui est
        // testé plus loin
        if (!FlagAnimWhoSpeak)
            MemoClipWindow();

        if (!CinemaMode AND ClipWindowYMin > 0) {
            MemoClipWindow();
            UnsetClipWindow();
        }

        if (!KeepImpactRain)
            ClearImpactRain();

    case AFF_ALL_NO_FLIP:
        LockTimer();
        BoxReset();
        Cls();

        /* The interior follow's pan moves only on a frame like this one, which redraws the bricks. */
        FollowCamIsoBricksRedrawn();
        RefreshGrille();

        ChangeIncrustPos(oldxporg, oldyporg, XpOrgw, YpOrgw);
        //			HQ_ChangeBalanceSamples( oldxporg, oldyporg ) ;

        /* The front-wall re-blit pastes wall pixels out of Screen (CopyMask),
           so Screen has to hold the composited room. With the room batched
           into the FBO, Cls left Log empty and mirroring it would hand
           DrawOverBrick zeros to paint over the body; the software plate pass
           rebuilds the same composite the software path would have in Screen.
           The 2D modals that shade through Screen rebuild it on demand. */
        if (GpuRenderer_IsSceneInterior())
            AffGrille_BuildScreenPlate();
        else
            CopyScreen(Log, Screen);

        /* The GPU backend draws the exterior terrain into its own target, so
           its depth is read back for the object pass's ZBufBoxOverWrite2 test;
           hidden pixels become colour 0, which the present composite blends
           transparent over the same target's terrain. Interior cubes keep
           PtrZBuffer's backing store for BufCube/BufferBrick and draw through
           DrawOverBrick instead — no readback — but with GpuScene the room
           (and the bodies that follow) live in the FBO, so the room is
           snapshotted for AFF_OBJETS the same way exterior terrain is. */
        if (GpuRenderer_IsActive() AND CubeMode == CUBE_EXTERIEUR) {
            GpuRenderer_ReadbackDepthBuffer();
            /* Static-camera frames (AFF_OBJETS) redraw the flagged objects but
               never the terrain, so the offscreen target would keep each
               frame's shadows and washed animated polys and smear them into
               trails. Pin the clean terrain here; the AFF_OBJETS head restores
               it before the flagged-body pass. */
            GpuRenderer_SnapshotTerrain();
        } else if (GpuScene AND GpuRenderer_IsActive() AND CubeMode == CUBE_INTERIEUR) {
            /* Pin the clean room after RefreshGrille painted it and before the
               object pass draws bodies; AFF_OBJETS restores it so each static
               frame starts from the room, not the previous frame's bodies. */
            GpuRenderer_SnapshotTerrain();
        }

        if (flagflip == AFF_ALL_FLIP
                                AND !CinemaMode AND MemoClipWindowYMin > 0) {
            RestoreClipWindow();
            UnsetClip();
        }
        break;
    }

    /*------------------------------------------------------------------------*/

    // Peut-etre faut-il le mettre avant l'affichage de la scene s'il y
    // a des textures animées dans le decors (Ouppppps! J'espère que non !)
    if (AnimateTexture OR ProtectActif)
        DoTextureAnimation();

    /*------------------------------------------------------------------------*/
    /* objets scenarique 3D ou sprite */

    BaseReset();

    if (CubeMode == CUBE_EXTERIEUR) {
        Switch_Fillers(FILL_POLY_FOG);
        PtrCLUTGouraud = PtrCLUTFog;
    }

    NbTriObj = 0;
    s_sceneListCount = 0;

    /*------------------------------------------------------------------------*/

    ptrobj = ListObjet;

    /*------------------------------------------------------------------------*/
    for (n = 0; n < NbObjets; n++, ptrobj++) {
        ptrobj->WorkFlags &= ~WAS_DRAWN;

        if ((ptrobj->Flags & OBJ_BACKGROUND)
                AND((flagflip == AFF_OBJETS_FLIP)
                        OR(flagflip == AFF_OBJETS_NO_FLIP))) {
            // rustine: renseigne qd meme moteur presence sprite
            // pour obj_back si dans l'écran
            //
            // WAS_DRAWN is what LM_BACKGROUND / TM_BACKGROUND OFF reads to decide it must
            // force a full redraw: the object is baked into the decor while flagged, so
            // without that redraw the baked copy is never erased and a ghost stays behind.
            PtrProjectPoint(ptrobj->Obj.X, ptrobj->Obj.Y, ptrobj->Obj.Z);
            if ((Xp > VIEW_X0) AND(Xp < VIEW_X1) AND(Yp > VIEW_Y0) AND(Yp < VIEW_Y1)) {
                ptrobj->WorkFlags |= WAS_DRAWN;
            }

            /* The bake on the AFF_ALL frame copies this object into Screen, and
               BoxClean puts Screen back into Log, which is what keeps an object
               that these frames skip visible afterwards. GpuRenderer_IsSceneInterior
               is the mark where BoxClean clears Log instead (the room lives in the
               FBO and Screen may hold a modal plate), so there nothing restores
               the baked copy and the object has to be drawn like any other. */
            if (!GpuRenderer_IsSceneInterior()) {
                continue;
            }
        }

        if ((ptrobj->Obj.Body.Num == -1)
                OR(ptrobj->Flags & INVISIBLE))
            continue;

        if (SceneHide_Is(SCENE_HIDE_OBJ, n))
            continue; /* `hide obj`: the object and its shadow */
        if (RaceMod_HallNear(n))
            continue; /* a rider right in front of the view on the bike (RACEHALL.INC) */

        x = ptrobj->Obj.X;
        y = ptrobj->Obj.Y;
        z = ptrobj->Obj.Z;

        // (a race-track mod keeps its mushrooms, penguins, oil slicks and spare cars out of sight at Y -20000, RACEMOD.CPP: drawn, each
        // put its shadow on the ground above it -- three dots of a mushroom row on a road whose mushrooms weren't there)
        if (y <= RACE_OUT_OF_SIGHT_Y)
            continue;

        if (ptrobj->Flags & CHECK_CODE_JEU
                                    AND y > 256) {
            if (ModeLabyrinthe) {
                txmin = (x / SIZE_BRICK_XZ) * SIZE_BRICK_XZ + DEMI_BRICK_XZ - 768;
                txmax = txmin + 1536;
                tymin = (y / SIZE_BRICK_Y) * SIZE_BRICK_Y - 1;
                tymax = tymin + 1;
                tzmin = (z / SIZE_BRICK_XZ) * SIZE_BRICK_XZ + DEMI_BRICK_XZ - 768;
                tzmax = tzmin + 1536;

                TreeInsert((S16)(n | TYPE_LABY),
                           x, y, z,
                           txmin, tymin, tzmin,
                           txmax, tymax, tzmax);
                //					    x-1024, y-768, z-1024,
                //					    x+1024, y, z+1024 ) ;
            }
        }

        // Perso Clignotant (Pause ou Mort)
        if (n == NUM_PERSO AND PersoFlashTimer) {
            if ((TimerRefHR & 0xFF) < 85) // aff 2/3 eff 1/3
            {
                continue;
            } else {
                if (!IsSamplePlaying(SAMPLE_FLASH_PERSO)) {
                    HQ_MixSample(SAMPLE_FLASH_PERSO,
                                 0x1000, 0, // frequence, decalage
                                 1, 64, VOLUME_FLASH_PERSO);
                }
            }
        }

        // preclip derriere camera (toujours fait !)
        if (!PtrProjectPoint(x, y, z))
            continue;

        txmin = x + ptrobj->XMin;
        tymin = y + ptrobj->YMin;
        tzmin = z + ptrobj->ZMin;
        txmax = x + ptrobj->XMax;
        tymax = y + ptrobj->YMax;
        tzmax = z + ptrobj->ZMax;

        if (ptrobj->Flags & SPRITE_3D) {
            if (ptrobj->Flags & ANIM_3DS)
                typeobj = TYPE_OBJ_ANIM_3DS;
            else
                typeobj = TYPE_OBJ_SPRITE;
        } else
            typeobj = TYPE_OBJ_3D;

        if (ptrobj->Flags & NO_PRE_CLIP) {
            typeobj |= SORT_NO_PRECLIP;
        }

        TreeInsert((S16)(n | typeobj), x, y, z,
                   txmin, tymin, tzmin, txmax, tymax, tzmax);
        SceneList_Note(SCENE_HIDE_OBJ, n);

        if (Shadow AND !SceneHide_Is(SCENE_HIDE_SHADOW, -1)) {
            if (!(ptrobj->Flags & NO_SHADOW)) {
                if ((ptrobj->CarryBy != -1)
                        OR((ptrobj->CodeJeu >> 4) == CJ_FOOT_WATER)) {
                    ptrobj->WorkFlags |= DRAW_SHADOW;
                    continue;
                } else {
                    PtrGetShadow(x, y, z);

                    if (n == NUM_PERSO)
                        ShadowYHero = ShadowY;

                    if (x == ShadowX AND y == ShadowY AND z == ShadowZ) {
                        ptrobj->WorkFlags |= DRAW_SHADOW;
                        continue;
                    }
                }

                typeobj = ((ptrobj->Obj.Beta & 4095) >> 2) | TYPE_SHADOW;

                if (ptrobj->Flags & NO_PRE_CLIP) {
                    typeobj |= SORT_NO_PRECLIP;
                }

                TreeInsert((S16)typeobj,
                           ShadowX, ShadowY, ShadowZ,
                           txmin, ShadowY, tzmin, txmax, ShadowY, tzmax);
            }
        }
    }

    /*------------------------------------------------------------------------*/
    /* objet temporaires (throw, bonus...) */

    ptrextra = ListExtra;
    for (n = 0; n < MAX_EXTRAS; n++, ptrextra++) {
        if (ptrextra->Sprite == -1)
            continue;

        if (ptrextra->Flags & EXTRA_TIME_IN) {
            S32 timein = 35 * 20;

            // pas de gestion pendant un message
            if (FlagAnimWhoSpeak)
                continue;

            if (ListObjet[NUM_PERSO].Move == MOVE_BUGGY_MANUAL) {
                timein = 70 * 20;
            }

            if ((TimerRefHR - ptrextra->Timer) > timein) {
                ptrextra->Timer = TimerRefHR;
                ptrextra->Flags &= ~EXTRA_TIME_IN;

                HQ_3D_MixSample(SAMPLE_BONUS, 0x1000, 0, 1,
                                ptrextra->PosX, ptrextra->PosY, ptrextra->PosZ);
            }
            continue;
        }

        if (ptrextra->Flags & EXTRA_WAIT) {
            // pas de gestion pendant un message
            if (FlagAnimWhoSpeak)
                continue;

            if (TimerRefHR > ptrextra->Timer) {
                if (ptrextra->Flags & EXTRA_TRAINEE
                                              AND MagicBall != -1)
                    ptrextra->Timer = ListExtra[MagicBall].Timer;
                else
                    ptrextra->Timer = TimerRefHR;

                ptrextra->Flags &= ~(EXTRA_WAIT);
            }
            continue;
        }

        if (ptrextra->Flags & EXTRA_TIME_OUT) {
            if (!FlagAnimWhoSpeak) {
                /* fait clignoter aff */
                if (ptrextra->Flags & EXTRA_FLASH) {
                    if (TimerRefHR >= ptrextra->Timer + ptrextra->TimeOut - 50 * 20 * 3) {
                        if (((TimerRefHR + ptrextra->Timer) / 20) & 8)
                            continue;
                    }
                }
            } else if (TimerRefHR >= ptrextra->Timer + ptrextra->TimeOut - 50 * 20 * 3)
                continue;
        }

        if (ptrextra->Flags & EXTRA_ANIM_SPRITE) {
            // pas de gestion pendant un message
            if (FlagAnimWhoSpeak)
                continue;

            ptrextra->Sprite = (S16)BoundRegleTrois(
                ptrextra->Body,    // start
                ptrextra->Divers,  // end
                ptrextra->TimeOut, // TotalTime
                TimerRefHR - ptrextra->Timer);

            if (ptrextra->Sprite >= ptrextra->Divers) {
                ptrextra->Sprite = -1; // fini
                continue;
            }
        }

        if (ptrextra->Flags & EXTRA_CLIGNOTE) {
            // pas de gestion pendant un message
            if (FlagAnimWhoSpeak)
                continue;
            if ((TimerRefHR & 0xFF) < 100)
                continue;
        }

        x = ptrextra->PosX;
        y = ptrextra->PosY;
        z = ptrextra->PosZ;

        // preclip
        if (!PtrProjectPoint(x, y, z))
            continue;

        if (SceneHide_Is(SCENE_HIDE_EXTRA, n))
            continue; /* `hide extra`: the extra and its shadow */

        if ((U16)ptrextra->Sprite == 0x8004u) // Dalle labyrinthe
        {
            TreeInsert((S16)(n | TYPE_LABY),
                       x, y, z,
                       x - 1024, y - 768, z - 1024,
                       x + 1024, y, z + 1024);
        } else {
            GetExtraZV(ptrextra, &txmin, &tymin, &tzmin,
                       &txmax, &tymax, &tzmax);

            txmin += ptrextra->PosX;
            tymin += ptrextra->PosY;
            tzmin += ptrextra->PosZ;
            txmax += ptrextra->PosX;
            tymax += ptrextra->PosY;
            tzmax += ptrextra->PosZ;

            TreeInsert((S16)(n | TYPE_EXTRA),
                       x, y, z,
                       txmin, tymin, tzmin,
                       txmax, tymax, tzmax);
        }

        SceneList_Note(SCENE_HIDE_EXTRA, n);

        /* les effets n'ont pas d'ombres */
        if ((Shadow >= 2) AND !SceneHide_Is(SCENE_HIDE_SHADOW, -1) AND(!(ptrextra->Sprite & 32768) OR((ptrextra->Sprite & 32767) == 3))
                AND !(ptrextra->Flags & EXTRA_WAIT_NO_COL)
                    AND(ptrextra->Flags & EXTRA_FLY)
                        AND !(ptrextra->Flags & EXTRA_NO_SHADOW)) {
            PtrGetShadow(x, y, z);

            if ((x != ShadowX OR y != ShadowY OR z != ShadowZ)) {
                TreeInsert((S16)(0 | TYPE_SHADOW), ShadowX, ShadowY, ShadowZ,
                           txmin, ShadowY, tzmin, txmax, ShadowY + 1, tzmax);
            }
        }
    }

    /*------------------------------------------------------------------------*/
    /* Flechettes */
    ptrd = ListDart;

    for (n = 0; n < MAX_DARTS; n++, ptrd++) {
        if ((ptrd->NumCube != NumCube)
                OR(ptrd->Flags & DART_TAKEN))
            continue;

        x = ptrd->PosX;
        y = ptrd->PosY;
        z = ptrd->PosZ;

        // preclip
        if (!PtrProjectPoint(x, y, z))
            continue;

        txmin = x + ptrd->XMin;
        tymin = y + ptrd->YMin;
        tzmin = z + ptrd->ZMin;
        txmax = x + ptrd->XMax;
        tymax = y + ptrd->YMax;
        tzmax = z + ptrd->ZMax;

        TreeInsert((S16)(n | TYPE_DART),
                   x, y, z,
                   txmin, tymin, tzmin, txmax, tymax, tzmax);

        if (ModeLabyrinthe) {
            TreeInsert((S16)(n | TYPE_LABY), x, y, z,
                       x - 1024, y - 768, z - 1024, x + 1024, y, z + 1024);
        }
    }

    /*------------------------------------------------------------------------*/
    // Insertion des flows de pixels
    ptrflow = ListPartFlow;
    for (n = 0; n < MAX_FLOWS; n++, ptrflow++) {
        if (!ptrflow->NbDot)
            continue;

        if (SceneHide_Is(SCENE_HIDE_FLOW, n))
            continue; /* `hide flow` */

        x = ptrflow->OrgX;
        y = ptrflow->OrgY;
        z = ptrflow->OrgZ;

        // preclip
        if (!PtrProjectPoint(x, y, z))
            continue;

        TreeInsert((S16)(n | TYPE_FLOW),
                   x, y, z,
                   x + ptrflow->XMin, y + ptrflow->YMin, z + ptrflow->ZMin,
                   x + ptrflow->XMax, y + ptrflow->YMax / 2, z + ptrflow->ZMax);
        SceneList_Note(SCENE_HIDE_FLOW, n);
    }
    /*------------------------------------------------------------------------*/
    //				 boucle aff all objs
    //----------------------------------------------------------------------------

    // Init Textures
    PtrMap = ObjPtrMap = BufferTexture;
    RepMask = 0xFFFF;

    if (BaseSort()) {
        // NumObjFollow masqué on
        // doit redessiner la camera
        if (flagflip == AFF_ALL_FLIP OR flagflip == AFF_ALL_NO_FLIP) {
            // Car il y a un LockTimer() just après
            UnlockTimer();
        }

        flagflip = AFF_ALL_FLIP;
        goto startaffscene;
    }

    /*------------------------------------------------------------------------*/
    if (CubeMode == CUBE_EXTERIEUR) {
        // (not through the race mod's telescope: its drops are strewn round the view's target 30,000 units across, so the lens's narrow
        // far view caught only a stray few -- long streaks and single splash strokes over the Wizard and the cow, read as glitches: the
        // user, 2026-11-30, "there appears to be a line passing through the wizard". RACEMOD.CPP lens=)
        extern S32 RaceMod_LensOn(void);
        if (RAIN_FALLS AND RainEnable AND !RaceMod_LensOn() AND !SceneHide_Is(SCENE_HIDE_RAIN, -1))
            AffRain();
        if (SnowFalls() AND !SceneHide_Is(SCENE_HIDE_RAIN, -1))
            AffSnow();

        SetCLUT(PalLevel);
        Switch_Fillers(FILL_POLY_TEXTURES);
    }

    /*------------------------------------------------------------------------*/
    // special incrust disp

    ptrdisp = ListIncrustDisp;
    for (n = 0; n < MAX_INCRUST_DISP; n++, ptrdisp++) {
        if (ptrdisp->Num == -1)
            continue;

        switch (ptrdisp->Move & 0xFF) {
        case 0: // wait nb sec and die
            // pas de gestion pendant un message
            if (!FlagAnimWhoSpeak) {
                if (TimerRefHR > ptrdisp->TimerEnd) {
                    if ((ptrdisp->Type & 0xFF) == INCRUST_ECLAIR
                                                      AND ptrdisp->Info) {
                        changepal = PtrPal;
                    } else if ((ptrdisp->Type & 0xFF) == INCRUST_PLUIE) {
                        FlagRain = FALSE;

                        if (CubeMode == CUBE_INTERIEUR OR TEMPETE_FINIE) {
                            if (IsSamplePlaying(SAMPLE_RAIN))
                                HQ_StopOneSample(SAMPLE_RAIN);
                        }
                    }

                    ptrdisp->Num = -1;
                    continue;
                }
            }
            break;

        case 1:                         // follow obj coor for nb sec and die
            num = ptrdisp->Info & 0xFF; // skip couleur

            PtrProjectPoint(ListObjet[num].Obj.X,
                            ListObjet[num].Obj.Y + ListObjet[num].YMax,
                            ListObjet[num].Obj.Z);

            ptrdisp->X = (S16)Xp;
            ptrdisp->Y = (S16)Yp;

            // pas de gestion pendant un message
            if (!FlagAnimWhoSpeak) {
                if (TimerRefHR > ptrdisp->TimerEnd) {
                    ptrdisp->Num = -1;
                    continue;
                }
            }
            break;

        case 2: // decremente compteur, follow obj coor for nb sec and die
            num = (ptrdisp->Move & 0xFF00) >> 8;

            PtrProjectPoint(ListObjet[num].Obj.X,
                            ListObjet[num].Obj.Y + ListObjet[num].YMax,
                            ListObjet[num].Obj.Z);

            ptrdisp->X = (S16)Xp;
            ptrdisp->Y = (S16)Yp;

            // pas de gestion pendant un message
            if (!FlagAnimWhoSpeak) {
                if (TimerRefHR >= ptrdisp->TimerEnd) {
                    ptrdisp->Num--;
                    ptrdisp->TimerEnd = TimerRefHR + 1000;
                    continue;
                }
            }
            break;
        }

        UnsetClip();

        switch (ptrdisp->Type & 0xFF) {
        case INCRUST_NUM:

            strcpy(string, Itoa(ptrdisp->Num));
            dx = SizeFont(string);
            dy = 48;

            ScreenXMin = ptrdisp->X - dx / 2;
            ScreenYMin = ptrdisp->Y - dy / 2;

            if (ptrdisp->Type & INCRUST_YCLIP) {
                ScreenYMin += ClipWindowYMin;
            }

            ScreenXMax = ScreenXMin + dx;
            ScreenYMax = ScreenYMin + dy;

            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            ColorFont(ptrdisp->Info);
            if (!TryGpuIncrustText(ScreenXMin, ScreenYMin, string)) {
                Font(ScreenXMin, ScreenYMin, string);
            }

            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            }
            break;

        case INCRUST_TEXT: // SAY_MESSAGE

            if (FlagDisplayText) {
                GetMultiText(ptrdisp->Num, string);
                if (RaceMod_Active() AND AffSayLines(ptrdisp->X, ptrdisp->Y, ((ptrdisp->Info & 0xFF00) >> 8) * 16 + 14, string))
                    break;
                dx = SizeFont(string) + 1; // because /2
                dy = 48;

                ScreenXMin = ptrdisp->X - dx / 2;

                // tient compte du cinema mode
                ScreenYMin = ptrdisp->Y - dy / 2;
                if (ScreenYMin < ClipWindowYMin)
                    ScreenYMin = ClipWindowYMin;

                ScreenXMax = ScreenXMin + dx;
                ScreenYMax = ScreenYMin + dy;

                SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);

                if (ClipXMin <= ClipXMax
                                    AND ClipYMin <= ClipYMax) {
                    S32 x, y;

                    x = ScreenXMin;
                    y = ScreenYMin;

                    ColorFont(0);
                    if (!TryGpuIncrustText(x + 2, y + 4, string)) {
                        Font(x + 2, y + 4, string);
                    }
                    ColorFont(((ptrdisp->Info & 0xFF00) >> 8) * 16 + 14);
                    if (!TryGpuIncrustText(x, y, string)) {
                        Font(x, y, string);
                    }
                    BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
                }
            } else {            // Speak Only
                DrawBulle(num); // num positionné plus haut dans
                                // gestion deplacement incrust
            }
            break;

        case INCRUST_SYS_TEXT: // Changement de Comportement

            strcpy(string, DefSysText[ptrdisp->Num]);
            dx = SizeFont(string) + 1; // because /2
            dy = 48;

            ScreenXMin = ptrdisp->X;
            ScreenYMin = ptrdisp->Y;
            ScreenXMax = ScreenXMin + dx;
            ScreenYMax = ScreenYMin + dy;

            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);

            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                S32 x, y;

                x = ScreenXMin;
                y = ScreenYMin;

                ColorFont(BLACK);
                if (!TryGpuIncrustText(x + 2, y + 4, string)) {
                    Font(x + 2, y + 4, string);
                }
                ColorFont(ptrdisp->Info);
                if (!TryGpuIncrustText(x, y, string)) {
                    Font(x, y, string);
                }
                BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            }
            break;

        case INCRUST_SPRITE:
            if (ptrdisp->Num >= 100) {
                SpriteX = ptrdisp->X + PtrZvExtra[ptrdisp->Num * 8 + 0];
                SpriteY = ptrdisp->Y + PtrZvExtra[ptrdisp->Num * 8 + 1];
            } else {
                SpriteX = ptrdisp->X + PtrZvExtraRaw[ptrdisp->Num * 8 + 0];
                SpriteY = ptrdisp->Y + PtrZvExtraRaw[ptrdisp->Num * 8 + 1];
            }

            if (ptrdisp->Type & INCRUST_YCLIP) {
                SpriteY += ClipWindowYMin;
            }

            ScaleFactorSprite = DEF_SCALE_FACTOR;
            if (!TryGpuIncrustSprite(SpriteX, SpriteY, ptrdisp->Num)) {
                PtrAffGraph(SpriteX, SpriteY, ptrdisp->Num);
            }
            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);

            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            }
            break;

        case INCRUST_CMPT:
            // pas de gestion pendant un message
            if (!FlagAnimWhoSpeak) {
                cmpt = ptrdisp->TimerEnd - TimerRefHR;
                c = BoundRegleTrois(ptrdisp->Info, ptrdisp->Num, 1000 * 2, cmpt - 1000);
                ptrdisp->Y = (S16)c;
            } else
                c = ptrdisp->Y;

            strcpy(string, Itoa(c));
            dx = SizeFont(string);
            dy = 48;

            ScreenXMin = ptrdisp->X;

            // ATTENTION: Grosse Magouille: les compteurs sont tjs affichés
            // en y=20, ceci permet d'utiliser le Y pour memoriser la
            // valeur courante du compteur (cf FlagAnimWhoSpeak)
            ScreenYMin = 20 - dy / 2;

            if (ptrdisp->Type & INCRUST_YCLIP) {
                ScreenYMin += ClipWindowYMin;
            }

            ScreenXMax = ScreenXMin + dx;
            ScreenYMax = ScreenYMin + dy;

            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            ColorFont(155);
            if (!TryGpuIncrustText(ScreenXMin, ScreenYMin, string)) {
                Font(ScreenXMin, ScreenYMin, string);
            }

            if (ClipXMin <= ClipXMax
                                AND ClipYMin <= ClipYMax) {
                BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            }
            break;

        case INCRUST_INVENTORY:
        case INCRUST_OBJ: {
            U8 *ptr3do;

            ScreenXMin = ptrdisp->X;
            ScreenYMin = ptrdisp->Y;

            if (ptrdisp->Type & INCRUST_YCLIP) {
                ScreenYMin += ClipWindowYMin;
            }

            ScreenXMax = ScreenXMin + 59;
            ScreenYMax = ScreenYMin + 59;

            SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
            BackupAngles(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            Box(ClipXMin, ClipYMin, ClipXMax, ClipYMax, GpuOverlay_Ink(0)); // (OpenGL in play: index 0 is see-through -- FLOW_A.CPP)

            ptr3do = (U8 *)GivePtrObjFix(ptrdisp->Num);

            // Anim les textures si elles ne le sont pas dans la boucle
            if (!AnimateTexture)
                DoTextureAnimation();

            SaveCamera();

            SetProjection(30 + ClipXMin, 30 + ClipYMin, 128, 200, 200);
            SetLightVector(OBJ_ALPHA_LIGHT, OBJ_BETA_LIGHT, 0);
            SetFollowCamera(0, 0, 0, 60 * MUL_ANGLE, 0, 0, 16000);
            BetaUsedObj = TimerRefHR * 80 / 20; // environ 1 tr/s (4096/50 = 81)
            BodyDisplay(0, 0, 0, 0, BetaUsedObj, 0, ptr3do);

            DrawCadre(ClipXMin, ClipYMin, ClipXMax, ClipYMax, ALL_ANGLES);
            RestoreAngles(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
            BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);

            PtrInit3DView();
            if (CubeMode == CUBE_INTERIEUR)
                CameraCenter(0);

            RestoreCamera();
            SetLightVector(AlphaLight, BetaLight, 0);
        } break;

        case INCRUST_ECLAIR:
            // pas de gestion pendant un message
            if (!FlagAnimWhoSpeak) {
                /* The original flips the palette on every call, so the strobe
                   would run at the frame rate: 120 a second on a 120 Hz display,
                   faster still with vsync off. With a fixed step it flips at
                   most once per step, which is what a 60 fps frame shows and
                   leaves one present per step unchanged. Kept per slot, as two
                   flashes can run at once (a script's and the spell's). Stored
                   as step + 1, so the zeroed array means no flip yet. */
                static U32 eclairStep[MAX_INCRUST_DISP];
                const U32 step = (FixedTimestep > 0) ? TimerRefHR / (U32)FixedTimestep + 1 : 0;

                if ((TimerRefHR & 0xFF) > 100 AND(FixedTimestep <= 0 OR step != eclairStep[n])) {
                    eclairStep[n] = step;

                    if (ptrdisp->Info) {
                        changepal = PtrPal;
                    } else {
                        changepal = PtrPalEclair;
                    }

                    ptrdisp->Info ^= 1;
                }
            } else {
                // on est dans un message, c'est plus joli de remettre
                // la palette normale
                changepal = PtrPal;
            }
            break;
        }
    }

    /*------------------------------------------------------------------------*/
    { extern void EditorOverlay_Draw(void); EditorOverlay_Draw(); }      /* the level editor's zone boxes and actor paths (EDITOR_OVERLAY.CPP) */
    { extern void RaceMod_Draw(void); RaceMod_Draw(); }                  /* a race-track mod's gear, speed and lap times (RACEMOD.CPP) */
    //DrawZonesDec()	;

    //	if ( FlagNoFlip )	return	;//	Cf DoFoundObj()

    /* flip boxes */

    UnsetClip();

    // incrust logo demo
#ifndef DEMO
    if (DemoSlide)
#endif
    {
        S32 num = 11;
        S32 x = (S32)ModeDesiredX - 1 - 103;

#ifndef DEMO
        switch (DistribVersion) {
        case ACTIVISION_VERSION:
        case ACTIVISION_SUD_VERSION:
        case VIRGIN_VERSION:
        case VIRGIN_ASIA_VERSION:
            num = 16; // Logo Americain
            x = (S32)ModeDesiredX - 1 - 110;
            break;
        }
#endif
        if (CubeMode == CUBE_EXTERIEUR AND TEMPETE_ACTIVE)
            num++;

        MemoClipWindow();
        UnsetClipWindow();

        AffGraph(0, x, 11, HQR_Get(HQRPtrSprite, num));
        BoxStaticAdd(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);

#ifdef DEMO
        num = 16;
        if (CubeMode == CUBE_EXTERIEUR AND TEMPETE_ACTIVE)
            num++;

        AffGraph(0, (S32)ModeDesiredX - 1 - 110, 75, HQR_Get(HQRPtrSprite, num));
#else
        // a cause du CinemaMode
        BoxStaticAdd(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
#endif

        RestoreClipWindow();
    }

    /*-------------------------------------------------------------------------*/

    UnsetClip();

    switch (flagflip) {
    case AFF_OBJETS_FLIP:
        if (!FlagAnimWhoSpeak)
            FixeCinemaMode(TRUE); // Scrolle les bandes noires
        AffNbFps();
        BoxBlit();
        break;

    case AFF_ALL_FLIP:
        // #354: while the letterbox is retracting (cutscene ended, bars still up),
        // animate it here too (TRUE) instead of only redrawing (FALSE). Camera work
        // (auto-cam FollowCamera lerp back behind the hero, edge-snap recenter) forces
        // AFF_ALL_FLIP every frame while it moves; the retract otherwise only animates
        // in AFF_OBJETS_FLIP, so the bars stick until the camera settles then snap.
        // Restricted to the retract so the active-cutscene redraw (FALSE, the
        // "changement de caméra" branch) is untouched.
        // The slide-in the same way: outside, a camera that keeps moving -- the auto camera
        // following the hero -- makes every frame AFF_ALL_FLIP, and the bars, only ever
        // redrawn here at their current size, never came in at all.
        if ((!CinemaMode AND ClipWindowYMin > 0) OR (CinemaMode AND ClipWindowYMin < 40))
            FixeCinemaMode(TRUE); // Scrolle les bandes noires
        else
            FixeCinemaMode(FALSE); // Scrolle les bandes noires
        AffNbFps();
        BoxBlit();
        UnlockTimer();
        break;

    case AFF_ALL_NO_FLIP:
        AffNbFps();
        UnlockTimer();
        break;
    }

    if (FlagChgCube OR CinemaSkipArrived) {
        // Autosave on every scene (cube) transition, as the retail game did --
        // a fresh autosave.lba checkpoint so a crash or quit-without-saving
        // doesn't drop the player back to a much older current.lba. Skipped for
        // the phantom cube (a transient cutscene/holomap cube, never a save
        // point). Genuine transitions only: FlagChgCube is set by zone
        // crossings, Life-script CHANGE_CUBE, and the phantom teleport -- never
        // by console warps or menu loads, so those don't clobber the autosave.
        if (NumCube != NUM_CUBE_PHANTOM) {
            // (both written by a thread of their own, the game going on: SAVEWRITER.H)
            CubePart("| drawn");
            SaveWriter_Collect(TRUE);
            AutoSaveGame();
            // ... and the race game's Story Mode its own place, story.lba, the file its Continue resumes after a game over (RACEGAME.CPP)
            { extern void RaceGame_SceneEntered(void); RaceGame_SceneEntered(); }
            SaveWriter_Collect(FALSE);
            CubePart("saves");
        }

        FlagChgCube = 0;
        CinemaSkipArrived = 0;
    }
    // (a race-track mod's lift asked for its scene change inside this frame: its flag back, RACEMOD.CPP)
    { extern void RaceMod_ArmCubeChange(void); RaceMod_ArmCubeChange(); }

    if (changepal)
        PaletteSync(changepal);

    if (FlagPal) {
        PaletteSync(PtrPal);
        FlagPal = FALSE;
    }

    // (a race-track mod's scene whose opening has to run first: its fade in held a few frames, the picture black -- RACEMOD.CPP late_fade=)
    extern S32 RaceMod_HoldFade(void);
    if (FlagFade && RaceMod_HoldFade()) {
    } else if (FlagFade) {
        // (from white: a dream's end, RACEMOD.CPP wake_flight= -- held white till its opening has run, RaceMod_Story fading it in)
        if (RaceMod_FadeFromWhite()) FadePal(255, 255, 255, PtrPal, 0);
        else FadeToPalAndSamples(PtrPal);
        FlagFade = FALSE;
    } else if (FlagLoadGame)
        PaletteSync(PtrPal);

    if (!FlagAnimWhoSpeak) {
        switch (FlagRestoreCD) {
        case 3: // fadein but wait one bcl
        case 4: // resume but wait one bcl
            FlagRestoreCD -= 2;
            break;

        case 1: // fadein
            FadeInVolumeMusic();
            FlagRestoreCD = 0;
            break;

        case 2: // resume
            ResumeMusic(TRUE);
            FlagRestoreCD = 0;
            break;
        }
    }

    { extern S32 GpuSceneDrawing; GpuSceneDrawing = 0; }

#ifdef ENABLE_POLY_RECORDING
    // Polygon call recording — stop recording and write file
    if (polyrec_pending_name[0]) {
        polyrec_stop();
    }
#endif
}
/*══════════════════════════════════════════════════════════════════════════*
		▀▀▀█▀ █▀▀▀█ ██▄ █ █▀▀▀▀       █▀▀▀▄ █▀▀▀▀ █▀▀▀▀
		 ▄█   ██  █ ██▀██ ██▀▀        ██  █ ██▀▀  ██
		▀▀▀▀▀ ▀▀▀▀▀ ▀▀  ▀ ▀▀▀▀▀ ▀▀▀▀▀ ▀▀▀▀  ▀▀▀▀▀ ▀▀▀▀▀
 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/
/*══════════════════════════════════════════════════════════════════════════*/

// Would the standing view of a room's camera zone have him within the classic camera's margin of the picture's edge, or out of it? (the view
// is the cell in Info0-2 in the middle; a cell along x or z is 24 pixels across and 12 down, a layer 15 up, at the view's scale)
static S32 ZoneViewLosesHim(const T_ZONE *ptrz, const T_OBJET *ptrobj) {
    const S32 dx = ptrobj->Obj.X - ptrz->Info0 * SIZE_BRICK_XZ;
    const S32 dz = ptrobj->Obj.Z - ptrz->Info2 * SIZE_BRICK_XZ;
    const S32 dy = ptrobj->Obj.Y - ptrz->Info1 * SIZE_BRICK_Y;
    const S32 across = PtrViewPixels((dx - dz) * 24 / SIZE_BRICK_XZ);
    const S32 down = PtrViewPixels((dx + dz) * 12 / SIZE_BRICK_XZ - dy * 15 / SIZE_BRICK_Y);
    // (the margins PERSO.CPP's classic view keeps, the wider of its two each way)
    return abs(across) > (ClipWindowXMax - ClipWindowXMin) / 2 - PtrViewPixels(100)
        OR abs(down) > (ClipWindowYMax - ClipWindowYMin) / 2 - PtrViewPixels(80);
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void SetZoneCamera(T_ZONE *ptrz) {
    S32 info0, info1, info2;

    info0 = ptrz->Info0;
    info1 = ptrz->Info1;
    info2 = ptrz->Info2;

    // signale pos forcée
    CameraZone = TRUE;
    FlagCameraForcee = TRUE;

    if (CubeMode == CUBE_INTERIEUR) {
        if (StartXCube != info0 OR StartYCube != info1 OR StartZCube != info2) {
            /* A new shot, from another zone's or from the follow's: with the interior follow on,
               the view glides into it from what is on screen (cam_shot_blend_ms). Does nothing
               with the follow off. */
            FollowCamIsoShotTookView();

            StartXCube = info0;
            StartYCube = info1;
            StartZCube = info2;

            CameraCenter(0);
            FirstTime = AFF_ALL_FLIP;
        }
    } else {
        if (StartXCube != info0 OR StartYCube != info1 OR StartZCube != info2 OR SaveAlphaCam != AlphaCam OR SaveBetaCam != BetaCam OR SaveGammaCam != GammaCam OR SaveVueDistance != VueDistance) {
            StartXCube = info0;
            StartYCube = info1;
            StartZCube = info2;

            /* Before the shot's own angles go in: what the Auto camera has to
             * remember, if it is going to give anything back, is what these are
             * about to replace. Does nothing unless cam_zone_return or
             * cam_zone_anchor is on. */
            if (FollowCamera) {
                FollowCamLendToShot(ptrz->Info4);
                /* And the view on screen, which a blend into the shot starts
                 * from (cam_shot_blend_ms). */
                FollowCamShotTookView();
            }

            AlphaCam = ptrz->Info3;
            BetaCam = ptrz->Info4;
            GammaCam = ptrz->Info5;
            VueDistance = ptrz->Info6;

            /* Tell the Auto camera the shot has taken the view, or it takes it
             * straight back. Most camera zones re-aim once on entry and then latch,
             * leaving the angle where they put it, which is what the classic camera
             * shows. The Auto camera derives its own target from the hero's facing
             * and never learns of this write, so it reads the authored angle as
             * catch-up owed and lerps out of the shot over the next second. */
            if (FollowCamera) {
                FollowCamAdoptAngle();
                FollowCamObstructShotFired();
                FollowCamNoteShotAim(info0 * SIZE_BRICK_XZ, info1 * SIZE_BRICK_Y, info2 * SIZE_BRICK_XZ);
            }

            SaveCamera();

            CameraCenter(0);
            FirstTime = AFF_ALL_FLIP;
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void GereZoneMessage(T_OBJET *ptrobj, T_ZONE *ptrz) {
    if (ActionNormal == 1) {
        S32 angle;
        S32 angle1;
        S32 flagmess = 0;
        S32 x, z;

        x = ptrobj->Obj.X;
        z = ptrobj->Obj.Z;

        switch (ptrz->Info2) {
        case 1: // zone message NORD
            angle = GetAngle2D(x, z, ptrz->X0, ptrz->Z0);
            angle1 = GetAngle2D(x, z, ptrz->X1, ptrz->Z0);

            if (ptrobj->Obj.Beta >= angle1 AND ptrobj->Obj.Beta <= angle)
                flagmess = 1;

            break;

        case 2: // zone message SUD
            angle = GetAngle2D(x, z, ptrz->X0, ptrz->Z1);
            angle1 = GetAngle2D(x, z, ptrz->X1, ptrz->Z1);

            if (ptrobj->Obj.Beta >= angle OR ptrobj->Obj.Beta <= angle1)
                flagmess = 1;

            break;

        case 4: // zone message EST
            angle = GetAngle2D(x, z, ptrz->X1, ptrz->Z0);
            angle1 = GetAngle2D(x, z, ptrz->X1, ptrz->Z1);

            if (ptrobj->Obj.Beta >= angle1 AND ptrobj->Obj.Beta <= angle)
                flagmess = 1;

            break;

        case 8: // zone message OUEST
            angle1 = GetAngle2D(x, z, ptrz->X0, ptrz->Z0);
            angle = GetAngle2D(x, z, ptrz->X0, ptrz->Z1);

            if (ptrobj->Obj.Beta >= angle1 AND ptrobj->Obj.Beta <= angle)
                flagmess = 1;

            break;
        }

        if (flagmess) {
            if (ptrz->Info1) // camera associee
            {
                S32 i;
                T_ZONE *ptrzc = ListZone; // zone camera

                for (i = 0; i < NbZones; i++, ptrzc++) {
                    if (ptrzc->Type == 1 AND ptrzc->Num == ptrz->Info1)
                        break;
                }

                if (i < NbZones) {
                    SetZoneCamera(ptrzc);
                    /* The frame drawn here is the one the message is shown
                     * over, and nothing moves until it is closed: a blend into
                     * the shot would hold its first instant, the view before
                     * the shot, for as long as the sign is read. */
                    if (FollowCamera)
                        FollowCamShotAtOnce();
                    FlagCameraForcee = TRUE;
                    AffScene(AFF_ALL_FLIP);
                }
            }

#ifdef CDROM
            NumObjSpeak = NUM_PERSO;
#endif
            NumObjDial = NUM_PERSO;

            // au cas ou l'on soit appelé pendant un eclair
            Palette(PtrPal);

            Dial(ptrz->Num, TRUE);
        }
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
// A raw sprite (SPRIRAW.HQR, a bank of one) mirrored left to right, made the first time it is asked for and kept: for an extra with
// EXTRA_MIRROR (the race-track mode's steam jets, 2026-10-07 -- the Gazogem factory's jet blows one way only, to the screen's right).
#define MAX_MIRRORED_SPRITES 1024
static U8 *MirroredSprites[MAX_MIRRORED_SPRITES];
void *MirroredRawSprite(S32 num, void *bank) {
    if (num < 0 || num >= MAX_MIRRORED_SPRITES || !bank) return NULL;
    if (MirroredSprites[num]) return MirroredSprites[num];
    const U32 at = *(const U32 *)bank;
    const U8 *head = (const U8 *)bank + at;
    const S32 w = head[0], h = head[1];
    const U32 size = at + 4 + (U32)(w * h);
    U8 *copy = (U8 *)malloc(size);
    if (!copy) return NULL;
    memcpy(copy, bank, size);
    U8 *pixels = copy + at + 4;
    for (S32 y = 0; y < h; y++)
        for (S32 x = 0; x < w / 2; x++) {
            const U8 t = pixels[y * w + x];
            pixels[y * w + x] = pixels[y * w + w - 1 - x];
            pixels[y * w + w - 1 - x] = t;
        }
    MirroredSprites[num] = copy;
    return copy;
}

// A raw sprite laid on its side, made the first time it is asked for and kept: its bottom (its root, where its hot spot is) to the left
// and its top to the right -- or, `left`, its bottom to the right and its top to the left -- its right side up either way (steam rises).
// Its hot spot 0, 0: DrawTurnedExtra places it.
static U8 *TurnedSprites[2][MAX_MIRRORED_SPRITES];
void *TurnedRawSprite(S32 num, void *bank, S32 left) {
    left = left ? 1 : 0;
    if (num < 0 || num >= MAX_MIRRORED_SPRITES || !bank) return NULL;
    if (TurnedSprites[left][num]) return TurnedSprites[left][num];
    const U32 at = *(const U32 *)bank;
    const U8 *head = (const U8 *)bank + at;
    const S32 w = head[0], h = head[1];
    const U8 *src = head + 4;
    U8 *copy = (U8 *)malloc(4 + 4 + (U32)(w * h));
    if (!copy) return NULL;
    *(U32 *)copy = 4;
    U8 *out = copy + 4;
    out[0] = (U8)h; out[1] = (U8)w; out[2] = 0; out[3] = 0;
    U8 *pixels = out + 4;
    for (S32 y = 0; y < w; y++)          // (its rows: the sprite's columns, its right one first)
        for (S32 x = 0; x < h; x++)      // (its columns: the sprite's rows, from its bottom -- or, left, from its top)
            pixels[y * h + x] = src[(left ? x : h - 1 - x) * w + (w - 1 - y)];
    TurnedSprites[left][num] = copy;
    return copy;
}

// An extra with EXTRA_SCALE_TURNED drawn: its sprite laid on its side (TurnedRawSprite), its root on the extra's place, as thick as its
// Scale makes it there, and as long as the way to Pos + V is on the screen for a sprite of that size seen side on -- shorter where the way
// runs towards the camera or away from it -- to the screen's left or right as that way goes. FALSE when it couldn't be (drawn as usual).
static S32 DrawTurnedExtra(T_EXTRA *e, S32 num) {
    const S32 vx = e->Vx, vy = e->Vy, vz = e->Vz;
    const double v = sqrt((double)vx * vx + (double)vy * vy + (double)vz * vz);
    if (v < 1) return FALSE;
    if (!PtrProjectPoint(e->PosX, e->PosY, e->PosZ)) return FALSE;
    const S32 x0 = Xp, y0 = Yp;
    if (!PtrProjectPoint(e->PosX + vx, e->PosY + vy, e->PosZ + vz)) return FALSE;
    const S32 x1 = Xp;
    const S32 scale = e->Scale & ~EXTRA_SCALE_TURNED;
    CalculeScaleFactorSprite(e->PosX, e->PosY, e->PosZ, scale);
    void *bank = HQR_Get(HQRPtrSpriteRaw, num);
    const S32 left = x1 < x0;
    U8 *turned = (U8 *)TurnedRawSprite(num, bank, left);
    if (!turned) return FALSE;
    const U8 *head = (const U8 *)bank + *(const U32 *)bank;
    const S32 w = head[0], h = head[1], root = w - 1 + (S8)head[2];   // (the root's row: its hot spot's column, counted from the right)
    // (the screen's pixels for 1000 units up there, as CalculeScaleFactorSprite had them; the way's, side on, the same per unit)
    const double up = (double)ScaleFactorSprite * (scale > 0 ? scale : 70) / DEF_SCALE_FACTOR;
    const double side = fabs((double)(x1 - x0)) * 1000.0 / v;
    if (up <= 0) return FALSE;
    const S32 fy = ScaleFactorSprite;
    const S32 fx = (S32)(fy * (side / up));
    if (fx <= 0 || fy <= 0) return FALSE;
    const S32 length = (S32)(((S64)h * fx) >> 16);
    SpriteX = left ? x0 - length : x0;
    SpriteY = y0 - (S32)(((S64)root * fy) >> 16);
    // (on the GPU's frame outdoors as the other extras: in Log a transparent one -- the race's steam jets across the road -- was blended
    // with Log's see-through index 0, dark, and lay over the cars passing in front of it)
    if (e->Flags & EXTRA_TRANSPARENT) {
        if (!TryGpuBlendBank(SpriteX, SpriteY, turned, fx, fy, PtrTransPal))
            ScaleSpriteTransp(0, SpriteX, SpriteY, fx, fy, turned, PtrTransPal);
    } else if (!TryGpuExtraBank(SpriteX, SpriteY, turned, fx, fy, e->PosX, e->PosY, e->PosZ)) {
        ScaleSprite(0, SpriteX, SpriteY, fx, fy, turned);
    }
    return TRUE;
}

// (whether a door zone's scene is an outside one: RACEMOD.CPP's hovercraft leaves the boat at a door into a room)
S32 RaceMod_ZoneOutside(S32 num) { return (CubeArrowFlags(num) & 4) != 0; }

S32 GereZoneChangeCube(T_OBJET *ptrobj, T_ZONE *ptrz) {
    // (a race-track mod's car: not straight back into the scene it has just come from -- RACEMOD.CPP RaceMod_CubeChangeAllowed)
    { extern S32 RaceMod_CubeChangeAllowed(S32 scene); if (!RaceMod_CubeChangeAllowed(ptrz->Num)) return FALSE; }
    // (nor, racing, through any door into a scene off the island's own cubes -- RACEMOD.CPP RaceMod_CarKeptOut)
    { extern S32 RaceMod_CarKeptOut(S32 scene, const char *how); if (RaceMod_CarKeptOut(ptrz->Num, "a door")) return FALSE; }
    // (nor through a door whose lift or wall is gone from this weather's island file -- RACEMOD.CPP RaceMod_DoorShut)
    { extern S32 RaceMod_DoorShut(const T_ZONE *zn); if (RaceMod_DoorShut(ptrz)) return FALSE; }
    // (nor, arm in arm with Zoe, any way but the one they are going -- RACEMOD.CPP RaceMod_ArmShut)
    if (ptrobj == &ListObjet[NUM_PERSO] AND RaceMod_ArmShut(MapPack_ZoneScene(NumCube, ptrz->Num), TRUE)) return FALSE;
    // (the car through a door into an outside scene only, as the game had it -- or into an inside one listed by drive_in=, RACEMOD.CPP
    // RaceMod_DriveIn: the user, 2026-11-15, "allow driving in inside scenes")
    extern S32 RaceMod_DriveIn(S32 scene);
    if (((ptrobj->Move != MOVE_BUGGY_MANUAL AND ptrobj->Move != MOVE_BUGGY)
             OR(CubeArrowFlags(ptrz->Num) & 4) // Exterieur
             OR RaceMod_DriveIn(MapPack_ZoneScene(NumCube, ptrz->Num)))
        AND(ptrz->Info7 & ZONE_ON)) {
        // protection meurt dans un autre cube
        if (ptrobj->LifePoint > 0) {
            S32 newbeta;
            S32 flagx = TRUE;
            S32 flagz = TRUE;
            S32 x, y, z;

            x = ptrobj->Obj.X;
            y = ptrobj->Obj.Y;
            z = ptrobj->Obj.Z;

            // Pour les zones ChangeCube en extérieur
            // on attend de rentrer en collision avec
            // la porte

            if (ptrz->Info5 & ZONE_TEST_BRICK) {
                Rotate(ptrobj->XMin, ptrobj->ZMin, ptrobj->Obj.Beta + (896 * MUL_ANGLE) + (512 * MUL_ANGLE));
                X0 += x;
                Z0 += z;

                NumDecorsCol = -1; // cf WorldColBrickDecors()

                if ((X0 < 0) OR(Z0 < 0)
                        OR(X0 > 64 * SIZE_BRICK_XZ - 1) OR(Z0 > 64 * SIZE_BRICK_XZ - 1)
                            OR(WorldColBrickDecors(X0 + ptrobj->XMin, y + ptrobj->YMin, Z0 + ptrobj->ZMin,
                                                   X0 + ptrobj->XMax, y + ptrobj->YMax, Z0 + ptrobj->ZMax) == 0)) {
                    return FALSE;
                }
            } else if (CubeMode == CUBE_EXTERIEUR
                                       AND(CubeArrowFlags(ptrz->Num) & 4)) {
                if (ptrz->Info2 == (32768 - 1024)) // ZONE_NORD
                {
                    if (!FlagHeroOutZ)
                        return FALSE;
                    NewPosZ = 32768 - DEMI_BRICK_XZ;
                    flagz = FALSE;
                    FlagHeroOutZ = FALSE;
                }

                if (ptrz->Info2 == 512) // ZONE_SUD
                {
                    if (!FlagHeroOutZ)
                        return FALSE;
                    NewPosZ = DEMI_BRICK_XZ;
                    flagz = FALSE;
                    FlagHeroOutZ = FALSE;
                }

                if (ptrz->Info0 == (32768 - 1024)) // ZONE_OUEST
                {
                    if (!FlagHeroOutX)
                        return FALSE;
                    NewPosX = 32768 - DEMI_BRICK_XZ;
                    flagx = FALSE;
                    FlagHeroOutX = FALSE;
                }

                if (ptrz->Info0 == 512) // ZONE_EST
                {
                    if (!FlagHeroOutX)
                        return FALSE;
                    NewPosX = DEMI_BRICK_XZ;
                    flagx = FALSE;
                    FlagHeroOutX = FALSE;
                }
            }

            // (a zone of an LBA Assembler map's scene into the map's own scene k names it 30000 + k: MAPPACK.CPP)
            NewCube = MapPack_ZoneScene(NumCube, ptrz->Num);
            NewPosY = y - ptrz->Y0 + ptrz->Info1;
            newbeta = (-ptrz->Info3 * 1024) & 4095;

            LongRotate(x - ptrz->X0, z - ptrz->Z0, newbeta);
            const S32 rx = X0, rz = Z0;

            if (ptrobj == &ListObjet[NUM_PERSO])
                BuggyLeavingScene();
            X0 = rx;
            Z0 = rz;

            if (flagx)
                NewPosX = ptrz->Info0 + X0;
            if (flagz)
                NewPosZ = ptrz->Info2 + Z0;

            /* On foot (EXTFUNC.CPP OnFootOverEdges): the scene over the edge lies
               beside this one, and he keeps his place in the world. The zone's own
               arrival is half a brick in, and on eight of the edges up to a brick to
               the side. */
            if ((!flagx OR !flagz)AND(flagx OR HeroOutX >= 0) AND(flagz OR HeroOutZ >= 0)) {
                NewPosX = flagx ? x : HeroOutX;
                NewPosY = y;
                NewPosZ = flagz ? z : HeroOutZ;
            }

            ptrobj->Obj.Beta += newbeta;
            ptrobj->Obj.Beta &= 4095;

            if (ptrz->Info6 & ZONE_DONT_REAJUST_POS_TWINSEN)
                FlagReajustPosTwinsen = FALSE;
            else
                FlagReajustPosTwinsen = TRUE;

            // (out elsewhere in this weather's island file -- RACEMOD.CPP RaceMod_DoorTo)
            { extern void RaceMod_DoorTo(const T_ZONE *zn); RaceMod_DoorTo(ptrz); }
            // (a door at an angle: exactly out, facing out of it -- RACEGLIDE.CPP glide_door)
            { extern void RaceGlide_DoorTo(T_OBJET *obj, const T_ZONE *zn); RaceGlide_DoorTo(ptrobj, ptrz); }
            FlagChgCube = 1;
            SceneKeep_Zone(NewCube); /* a zone crossed: SCENEKEEP.H */
            return TRUE;
        }
    }

    return FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void CheckZoneSce(T_OBJET *ptrobj, U8 numobj) {
    S32 n;
    T_ZONE *ptrz;
    S32 x, y, z;
    S32 foundcamera = FALSE;
    S32 nearshot = FALSE;

    x = ptrobj->Obj.X;
    y = ptrobj->Obj.Y;
    z = ptrobj->Obj.Z;

    if (y < 0)
        y = 0; // on ne teste pas les zones sous l'eau !

    ptrz = ListZone;

    ptrobj->ZoneSce = -1;
    ptrobj->WorkFlags &= ~(DONT_PICK_CODE_JEU);

    if (ptrobj->Move == MOVE_WAGON)
        ptrobj->PtrZoneRail = 0;

    if (numobj == NUM_PERSO) {
        FlagClimbing = FALSE;
        PtrZoneClimb = NULL;
    }

    for (n = 0; n < NbZones; n++, ptrz++) {
        // bug resolu en testant les x1 et z1 avec '<' et non
        // '<=' car on se retrouvait dans 2 zones en même temps !!!
        if (ZonePointInBox(x, y, z, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1)) {
            // si type test angle

            switch (ptrz->Type) {
            case 0: // change cube perso
                if (numobj == NUM_PERSO AND !FirstLoop) {
                    if (GereZoneChangeCube(ptrobj, ptrz)) {
#ifdef DEMO
                        // Grosse Rustine pour la demo
                        switch (NumCube) {
                        case 183:
                        case 184:
                            if (NewCube < 183 OR NewCube > 184) {
                                NewDemoSave++;
                            }
                            break;

                        case 125:
                            NewDemoSave++;
                            break;

                        default:
                            if (NewCube < 42 OR NewCube > 50) {
                                NewDemoSave++;
                            }
                        }
#endif
                        return;
                    }
                }
                break;

            case 1: // set pos camera
                if (!foundcamera) {
                    if ((numobj == NumObjFollow)
                            AND(ptrz->Info7 & ZONE_ON)) {
                        /* cam_zone_skip: a shot that only latches is passed over
                         * while the player steers under the Auto camera, which has
                         * a view of its own to keep. It is not latched either, so
                         * it fires if a script takes the hero over inside the box.
                         * It still counts as found, and shadows the camera zones
                         * after it in the list as it does when it fires. At the
                         * wheel too (MOVE_BUGGY_MANUAL): the quay's own shot at
                         * Citadel's port, aimed back over a car turning its corner
                         * for the ferry, whipped the view 130 degrees round and
                         * back. */
                        S32 steering = FollowCamZoneSkip AND FollowCamera AND !CinemaMode
                                       AND(ptrobj->Move == MOVE_MANUAL OR ptrobj->Move == MOVE_BUGGY_MANUAL);

                        /* cam_zone_release: so is one Center camera took the
                         * view back from, of either kind, and it counts as
                         * found for the same reason. */
                        S32 released = FollowCamShotReleased(ptrz->Info7);

                        // (the race game, inside: the view starts on Twinsen in every scene he comes into, whatever standing
                        // view the room has where he comes in, and stays with him until he is out of that camera zone -- the
                        // user, 2026-12-31: "when changing zone the camera focus wasn't always on Twinsen causing him to be
                        // barely visible at times. It should always focus on Twinsen when he enters a scene". And a standing
                        // view he has walked to the edge of goes to him the same way: a zone may be wider than its picture.
                        // A cut scene keeps its shots, and the boxing ring its view of the whole ring)
                        extern S32 RaceMod_Active(void);
                        extern S32 RaceMod_RingScene(void);
                        if (CubeMode == CUBE_INTERIEUR AND !CinemaMode AND RaceMod_Active() AND !RaceMod_RingScene()
                                AND CameraZoneLet != ptrz - ListZone
                                    AND(CameraZoneArrive OR ZoneViewLosesHim(ptrz, ptrobj))) {
                            CameraZoneNow = CameraZoneLet = (S32)(ptrz - ListZone);
                            const S32 hx = ptrobj->Obj.X / SIZE_BRICK_XZ;
                            const S32 hy = (ptrobj->Obj.Y + SIZE_BRICK_Y) / SIZE_BRICK_Y;
                            const S32 hz = ptrobj->Obj.Z / SIZE_BRICK_XZ;
                            if (StartXCube != hx OR StartYCube != hy OR StartZCube != hz) {
                                StartXCube = hx;
                                StartYCube = hy;
                                StartZCube = hz;
                                CameraCenter(0);
                                FirstTime = AFF_ALL_FLIP;
                            }
                        }
                        if (((ptrz->Info7 & ZONE_OBLIGATOIRE)
                                 OR(CubeMode == CUBE_INTERIEUR)
                                     OR(!(ptrz->Info7 & ZONE_ACTIVE) AND AllCameras AND !steering))
                            AND !(CameraZoneLet == ptrz - ListZone AND CubeMode == CUBE_INTERIEUR AND !CinemaMode)
                                AND !released AND !RaceAim_HasView()) {
                            CameraZoneNow = (S32)(ptrz - ListZone);
                            SetZoneCamera(ptrz);
                            ptrz->Info7 &= ~(ZONE_RELEASED);
                            ptrz->Info7 |= ZONE_ACTIVE;
                            if (ptrz->Info7 & ZONE_OBLIGATOIRE)
                                FollowCamNoteHeldShot();
                        }

                        /* He is standing in the box of a shot that has fired.
                         * CameraZone says so only on the frames the shot is
                         * applied, which for a zone that fires once is the
                         * first one; this says it for as long as he stays. A
                         * zone left unfired because scenario cameras are off
                         * never becomes active, so it does not count. Nor does
                         * a released one: the view there is the Auto camera's. */
                        if ((ptrz->Info7 & ZONE_ACTIVE) AND !released)
                            FollowCamInShotBox = TRUE;

                        foundcamera = TRUE;
                    }
                }
                break;

            case 2: // zone scenarique
                ptrobj->ZoneSce = ptrz->Num;
                break;

            case 4: // zone giver
                if (numobj == NUM_PERSO) {
                    if (ActionNormal == 1) {
                        InitAnim(GEN_ANIM_ACTION, ANIM_ALL_THEN, NUM_PERSO);
                        ZoneGiveExtraBonus(ptrz);
                        ActionNormal = FALSE;
                    }
                }
                break;

            case 5: // zone message
                if (numobj == NUM_PERSO) {
                    GereZoneMessage(ptrobj, ptrz);
                }
                break;

            case 6: // echelle
                if (ptrz->Info1 AND(numobj == NUM_PERSO)
                        AND(PtrComportement->Flags & CF_CLIMB)) {
                    PtrZoneClimb = ptrz;

                    if ((Input & I_UP
                                     OR(ptrobj->GenAnim == GEN_ANIM_MARCHE)
                                         OR(ptrobj->GenAnim == GEN_ANIM_ECHELLE)
                                             OR(ptrobj->GenAnim == GEN_ANIM_MONTE))
                            AND ptrobj->FlagAnim != ANIM_ALL_THEN) {
                        // Blindage pour ne pas pouvoir monter sur
                        // les montants en haut des echelles
                        if (y <= ptrz->Y1 - 256) {
                            Rotate(ptrobj->XMin, ptrobj->ZMin, ptrobj->Obj.Beta + (896 * MUL_ANGLE) + (512 * MUL_ANGLE));
                            X0 += Nxw;
                            Z0 += Nzw;
                            S32 wall = (X0 >= 0) AND(Z0 >= 0) AND(X0 <= 64 * SIZE_BRICK_XZ - 1) AND(Z0 <= 64 * SIZE_BRICK_XZ - 1)
                                       AND(PtrWorldColBrick(X0, y + 256, Z0) != 0);
                            // (and a race-track mod's ladder -- one of its own, up a wall the ground stops him short of, Celebration Island's temple:
                            // the probe at his box's corner, turned, missed the wall walking straight at it and he stood at its foot -- the wall
                            // straight ahead of him, near enough, does as well -- as near as he hangs on its way down: Up there turns him back up
                            // it, where he was dropped short of the wall)
                            extern S32 RaceMod_Active(void);
                            if (!wall AND RaceMod_Active()) {
                                Rotate(0, 450, ptrobj->Obj.Beta);
                                X0 += Nxw;
                                Z0 += Nzw;
                                wall = (X0 >= 0) AND(Z0 >= 0) AND(X0 <= 64 * SIZE_BRICK_XZ - 1) AND(Z0 <= 64 * SIZE_BRICK_XZ - 1)
                                       AND(PtrWorldColBrick(X0, y + 256, Z0) != 0);
                            }

                            if (wall) {
                                FlagClimbing = CLIMBING_UP;
                                ptrobj->WorkFlags &= ~(FALLING);
                                StartYFalling = 0;

                                if (y >= ptrz->Y1 - DELTAY_ANIM_ECHELLE) {
                                    ptrobj->Info3 = ptrz->Y1; // limite à ne pas depasser
                                    InitAnim(GEN_ANIM_ECHELLE, ANIM_ALL_THEN, NUM_PERSO);
                                } else {
                                    InitAnim(GEN_ANIM_MONTE, ANIM_REPEAT, NUM_PERSO);
                                }
                            } else if (!(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                                            AND(PtrWorldColBrick(x, y - 2, z) == 0)
                                                AND ptrobj->CarryBy == -1) {
                                InitAnim(GEN_ANIM_TOMBE, ANIM_TEMPO, NUM_PERSO);
                                ptrobj->WorkFlags |= FALLING;
                                if (!StartYFalling)
                                    StartYFalling = Nyw;
                            }
                        } else if (!(ptrobj->WorkFlags & ANIM_MASTER_GRAVITY)
                                        AND(PtrWorldColBrick(x, y - 2, z) == 0)
                                            AND ptrobj->CarryBy == -1) {
                            InitAnim(GEN_ANIM_TOMBE, ANIM_TEMPO, NUM_PERSO);
                            ptrobj->WorkFlags |= FALLING;
                            if (!StartYFalling)
                                StartYFalling = Nyw;
                        }
                    } else if ((Input & I_DOWN)
                                   OR(ptrobj->GenAnim == GEN_ANIM_RECULE)
                                       OR(ptrobj->GenAnim == GEN_ANIM_ECHDESC)
                                           OR(ptrobj->GenAnim == GEN_ANIM_DESCEND)) {
                        Rotate(10, 10, ptrobj->Obj.Beta + (896 * MUL_ANGLE) + (512 * MUL_ANGLE));
                        X0 += Nxw;
                        Z0 += Nzw;

                        if ((X0 >= 0) AND(Z0 >= 0)
                                AND(X0 <= 64 * SIZE_BRICK_XZ - 1) AND(Z0 <= 64 * SIZE_BRICK_XZ - 1)) {
                            S32 col;

                            if (CubeMode == CUBE_INTERIEUR)
                                col = PtrWorldColBrick(x, y - 128, z);
                            else {
                                // Trouver une autre méthode car c'est un pneu
                                // crade !

                                if (PtrWorldColBrick(X0, y, Z0))
                                    col = PtrWorldColBrick(x, y - 128, z);
                                else
                                    col = PtrWorldColBrick(X0, y - 128, Z0);
                            }

                            if (col == 0) {
                                // voir si faut le mettre aussi en exterieur
                                if (CubeMode == CUBE_INTERIEUR) {
                                    Rotate(ptrobj->XMin + 1, ptrobj->ZMin + 1, ptrobj->Obj.Beta + (896 * MUL_ANGLE) + (512 * MUL_ANGLE));
                                    X0 += Nxw;
                                    Z0 += Nzw;
                                    col = PtrWorldColBrick(X0, y - 128, Z0);
                                } else
                                    col = 1;

                                if (col) {
                                    ptrobj->WorkFlags &= ~(FALLING);
                                    FlagClimbing = CLIMBING_DOWN;
                                    StartYFalling = 0;

                                    if (y <= ptrz->Y1 - DELTAY_ANIM_ECHELLE) {
                                        InitAnim(GEN_ANIM_DESCEND, ANIM_REPEAT, NUM_PERSO);
                                    } else {
                                        InitAnim(GEN_ANIM_ECHDESC, ANIM_ALL_THEN, NUM_PERSO);
                                    }
                                }
                            } else {
                                if (ptrobj->GenAnim == GEN_ANIM_DESCEND OR ptrobj->GenAnim == GEN_ANIM_ECHDESC) {
                                    InitAnim(GEN_ANIM_TOMBE, ANIM_TEMPO, NUM_PERSO);
                                    ptrobj->WorkFlags |= FALLING;
                                    if (!StartYFalling)
                                        StartYFalling = Nyw;
                                }
                            }
                        }
                    }
                }
                break;

            case 7: // Escalator
                if (ptrz->Info1
                        AND ptrobj->CarryBy == -1) {
                    switch (ptrz->Info2) {
                    case 1: // Tapis roulant NORD
                        ptrobj->CodeJeu = CJ_ESCALATOR_NORD << 4;
                        ptrobj->WorkFlags |= DONT_PICK_CODE_JEU;
                        break;

                    case 2: // Tapis roulant SUD
                        ptrobj->CodeJeu = CJ_ESCALATOR_SUD << 4;
                        ptrobj->WorkFlags |= DONT_PICK_CODE_JEU;
                        break;

                    case 4: // Tapis roulant EST
                        ptrobj->CodeJeu = CJ_ESCALATOR_EST << 4;
                        ptrobj->WorkFlags |= DONT_PICK_CODE_JEU;
                        break;

                    case 8: // Tapis roulant OUEST
                        ptrobj->CodeJeu = CJ_ESCALATOR_OUEST << 4;
                        ptrobj->WorkFlags |= DONT_PICK_CODE_JEU;
                        break;
                    }
                }
                break;

            case 8: // zone hit
                // (a jet of the Francos' refinery: it blows him back the way he came and never kills -- RACESTEAM.CPP)
                if (RaceSteam_Zone(numobj, ptrz)) break;
                if (!ptrz->Info3 AND ptrz->Info1) {
                    if (ptrobj->LifePoint > 0)
                        HitObj(numobj, numobj, ptrz->Info1, ptrobj->Obj.Beta);

                    ptrz->Info3 = ptrz->Info2 * 5 * 20 + TimerRefHR;
                } else {
                    if (TimerRefHR >= ptrz->Info3)
                        ptrz->Info3 = 0;
                }
                break;

            case 9: // zone Rail
                if (ptrobj->Move == MOVE_WAGON)
                    ptrobj->PtrZoneRail = ptrz;
                break;
            }
        } else {
            switch (ptrz->Type) {
            case 1: // zone camera
                if (numobj == NumObjFollow) {
                    S32 near_box = ZonePointUnderOrOverBox(x, y, z, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1, FOLLOW_CAM_SHOT_REACH);

                    /* A shot Center camera took the view back from stays
                     * released while he is only just under or over its box:
                     * ground that dips there is not the way out of it. */
                    if (!(near_box AND FollowCamShotReleased(ptrz->Info7))) {
                        ptrz->Info7 &= ~(ZONE_ACTIVE);
                        if (near_box AND(ptrz->Info7 & ZONE_ON) AND(ptrz->Info7 & ZONE_OBLIGATOIRE))
                            nearshot = TRUE;
                    }
                }
                break;
            }
        }
    }

    if (numobj == NumObjFollow) {
        FollowCamNearShotBox = nearshot AND !foundcamera;
        CameraZoneArrive = FALSE;
        // (out of the camera zone Enter took the view from: its view is on again when he comes back)
        if (!foundcamera) CameraZoneNow = CameraZoneLet = -1;
        else if (CameraZoneNow != CameraZoneLet AND CameraZone) CameraZoneLet = -1;
    }
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
// Twinsen's car at a door into an inside scene it may go into (drive_in=, RACEMOD.CPP RaceMod_DriveIn): the door taken when the car's nose
// (its tail, reversing) is in the door's zone -- the game takes a door when the hero's middle is in it, and the car's long body stops at the
// door's wall before its middle gets there. Taken as from the nearest place in the zone to the car's middle (GereZoneChangeCube: the way in
// put where that place puts it; the zone's wait for the door's wall, ZONE_TEST_BRICK, not waited for -- the nose is already at it).
// (up a slope to the door the car's middle is still under the zone's floor with its nose in it -- the Wannies' lift hall, 2026-12-30, 50 to
// 150 under it: a zone counts from this far below)
#define BUGGY_DOOR_RISE 384
static S32 BuggyDoorY(S32 y, const T_ZONE *ptrz) {
    return y < ptrz->Y0 AND y + BUGGY_DOOR_RISE >= ptrz->Y0 ? ptrz->Y0 : y;
}
void CheckBuggyDriveIn(T_OBJET *ptrobj) {
    extern S32 RaceMod_DriveIn(S32 scene);
    if (NewCube != -1 OR (ptrobj->WorkFlags & FALLING))
        return;
    // (indoors only in a room the car may be in: the game's own scenes as they were)
    if (CubeMode == CUBE_INTERIEUR AND !RaceMod_DriveIn(NumCube))
        return;
    // (half a brick past the nose: the game's doorways are made for Twinsen on foot, and the car -- wider than most -- stops at the door's
    // wall before its nose is over the threshold; driven at it, not stood still)
    if (ListBuggy[0].Speed > 0)
        Rotate(0, ptrobj->ZMax + DEMI_BRICK_XZ, ptrobj->Obj.Beta);
    else if (ListBuggy[0].Speed < 0)
        Rotate(0, ptrobj->ZMin - DEMI_BRICK_XZ, ptrobj->Obj.Beta);
    else
        Rotate(0, ptrobj->ZMax, ptrobj->Obj.Beta);
    const S32 x = ptrobj->Obj.X + X0, y = ptrobj->Obj.Y, z = ptrobj->Obj.Z + Z0;
    // (not straight back out of the door the car came in by, its tail in it as it arrives: a scene's doors taken by the nose only once it
    // has been in none of them)
    static S32 armedCube = -1;
    T_ZONE *ptrz = ListZone;
    S32 inAny = FALSE;
    for (S32 n = 0; n < NbZones; n++, ptrz++)
        inAny |= ptrz->Type == 0 AND ZonePointInBox(x, BuggyDoorY(y, ptrz), z, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1);
    if (armedCube != (S32)NumCube) {
        if (!inAny) armedCube = NumCube;
        return;
    }
    if (!ListBuggy[0].Speed)
        return;
    ptrz = ListZone;
    for (S32 n = 0; n < NbZones; n++, ptrz++) {
        if (ptrz->Type != 0 OR !(ptrz->Info7 & ZONE_ON))
            continue;
        if (!ZonePointInBox(x, BuggyDoorY(y, ptrz), z, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1))
            continue;
        const S32 scene = MapPack_ZoneScene(NumCube, ptrz->Num);
        // (out of a room the car is in by its nose too, into an outside scene -- outside, the game's own way: the car's middle)
        const S32 outside = (CubeArrowFlags(ptrz->Num) & 4) != 0;
        if (outside ? CubeMode == CUBE_EXTERIEUR : !RaceMod_DriveIn(scene))
            continue;
        const S32 ox = ptrobj->Obj.X, oy = ptrobj->Obj.Y, oz = ptrobj->Obj.Z;
        const S32 info5 = ptrz->Info5;
        ptrobj->Obj.X = ox < ptrz->X0 ? ptrz->X0 : ox >= ptrz->X1 ? ptrz->X1 - 1 : ox;
        ptrobj->Obj.Z = oz < ptrz->Z0 ? ptrz->Z0 : oz >= ptrz->Z1 ? ptrz->Z1 - 1 : oz;
        ptrobj->Obj.Y = BuggyDoorY(oy, ptrz);
        ptrz->Info5 &= ~ZONE_TEST_BRICK;
        const S32 taken = GereZoneChangeCube(ptrobj, ptrz);
        ptrz->Info5 = info5;
        ptrobj->Obj.X = ox;
        ptrobj->Obj.Z = oz;
        ptrobj->Obj.Y = oy;
        if (taken) {
            armedCube = -1;
            Log_Info("[buggy] the car's %s at the door into scene %d: driven through", ListBuggy[0].Speed >= 0 ? "nose" : "tail", (int)scene);
            return;
        }
    }
}

void CheckBuggyZoneGiver(T_OBJET *ptrobj) {
    S32 n;
    T_ZONE *ptrz;
    S32 x, y, z;

    // teste les zones giver pour le buggy au point devant le buggy
    Rotate(0, ptrobj->ZMax, ptrobj->Obj.Beta);

    x = ptrobj->Obj.X + X0;
    y = ptrobj->Obj.Y;
    z = ptrobj->Obj.Z + Z0;

    ptrz = ListZone;

    for (n = 0; n < NbZones; n++, ptrz++) {
        // on ne test que les zones giver et les zones messages
        if (ptrz->Type != 4 AND ptrz->Type != 5)
            continue;

        // bug resolu en testant les x1 et z1 avec '<' et non
        // '<=' car on se retrouvait dans 2 zones en même temps !!!
        if (ZonePointInBox(x, y, z, ptrz->X0, ptrz->Y0, ptrz->Z0, ptrz->X1, ptrz->Y1, ptrz->Z1)) {
            switch (ptrz->Type) {
            case 4: // Giver
                if (ActionNormal == 1 /*AND !ptrz->Info2*/) {
                    InitAnim(GEN_ANIM_ACTION, ANIM_ALL_THEN, NUM_PERSO);
                    ZoneGiveExtraBonus(ptrz);
                    ActionNormal = FALSE;
                }
                break;

            case 5: // Message
                GereZoneMessage(ptrobj, ptrz);
                break;
            }
        }
    }
}

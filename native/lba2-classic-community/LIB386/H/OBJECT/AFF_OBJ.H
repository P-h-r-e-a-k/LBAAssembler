#pragma once

#include <SYSTEM/ADELINE_TYPES.H>
#include <ANIM/LIBINIT.H>

// -----------------------------------------------------------------------------
#ifdef __cplusplus
extern "C" {
#endif

// -----------------------------------------------------------------------------
#pragma pack(push, 1)
typedef struct {
    S16 Type;
    S16 Alpha;
    S16 Beta;
    S16 Gamma;
} T_GROUP_INFO;
#pragma pack(pop)

#pragma pack(push, 1)
typedef union {
    void *Ptr;
    S32 Num;
} T_PTR_NUM;
#pragma pack(pop)

#pragma pack(push, 1)
typedef struct {
    S32 X; // world coor
    S32 Y;
    S32 Z;

    S32 Alpha; // local angles
    S32 Beta;
    S32 Gamma;

    T_PTR_NUM Body;
    ; // ->.O3D
    T_PTR_NUM NextBody;
    ;               // ->.O3D
    T_PTR_NUM Anim; // ->.A3D

    void *Texture;     //
    void *NextTexture; //

    U32 LastOfsIsPtr;

    S32 LastFrame;
    PTR_U32 LastOfsFrame;
    U32 LastTimer; // last TimerRef
    U32 LastNbGroups;

    S32 NextFrame;
    PTR_U32 NextOfsFrame;
    U32 NextTimer; // TimerRef when frame reached
    U32 NextNbGroups;

    S32 LoopFrame;
    U32 LoopOfsFrame;

    U32 NbFrames;

    S32 LastAnimStepX;
    S32 LastAnimStepY;
    S32 LastAnimStepZ;

    S32 LastAnimStepAlpha;
    S32 LastAnimStepBeta;
    S32 LastAnimStepGamma;

    U32 Interpolator; // lib internal

    U32 Time; // TimerRef last modif

    U32 Status; // BitField FLAG_*

    U32 Master; // BitField ANIM_MASTER_ROT

    U32 NbGroups;

    T_GROUP_INFO CurrentFrame[30];
} T_OBJ_3D;
#pragma pack(pop)

#pragma pack(push, 1)
typedef struct {
    S16 X;
    S16 Y;
    S16 Z;
    S16 Group;
} T_OBJ_POINT;
#pragma pack(pop)

#pragma pack(push, 1)
typedef struct {
    S32 Info;
    S16 SizeHeader;
    S16 Dummy;
    S32 XMin;
    S32 XMax;
    S32 YMin;
    S32 YMax;
    S32 ZMin;
    S32 ZMax;
    S32 NbGroupes;
    S32 OffGroupes;
    S32 NbPoints;
    S32 OffPoints;
    S32 NbNormales;
    S32 OffNormales;
    S32 NbNormFaces;
    S32 OffNormFaces;
    S32 NbPolys;
    S32 OffPolys;
    S32 NbLines;
    S32 OffLines;
    S32 NbSpheres;
    S32 OffSpheres;
    S32 NbTextures;
    S32 OffTextures;
} T_BODY_HEADER;
#pragma pack(pop)

// -----------------------------------------------------------------------------
#define TYPE_ROTATE 0
#define TYPE_TRANSLATE 1
#define MASK_OBJECT_VERSION (0xff) //; Dans Obj_Info
#define MASK_OBJECT_ANIMATED (1 << 8)
#define MASK_OBJECT_NO_SORT (1 << 9)
#define MASK_OBJECT_TRANSPARENT (1 << 10)
#define MASK_OBJECT_CLOSE (1 << 11) // (LBA Assembler, no retail body has it: drawn close to the camera, see AFF_OBJ.CPP ClipFill)
#define CLOSE_NEAR 400              // (how close: its polygons cut that far in front of the camera, not at NearClip)

// -----------------------------------------------------------------------------
extern U8 *ObjPtrMap; // Ptr on the current texture page
extern T_OBJ_POINT Obj_ListRotatedPoints[];

extern Func_TransNumPtr *TransFctBody; // Pointer to a conversion fct that converts a body number into its address

// -----------------------------------------------------------------------------
/// The bodies drawn while this is set are fogged by depth, not one level each (LBA Assembler, 2026-10-18; DECORS.CPP sets it for its
/// drawn-only decors): each polygon whose corners are all in one fog band has that band (exactly what fogging each pixel would give
/// it), one that spans bands -- the solid, flat and textured types -- is fogged pixel by pixel (POLY.H Fill_FogPerPixel), any other
/// type by its corners' mean depth. Only with the fog Z-buffered fillers (FILL_POLY_FOG_ZBUFFER); the CLUT's palette row is kept.
extern S32 ObjFogByDepth;

/// Only the polygons, lines and spheres whose first point is of one of these groups of the body -- bit g its group g -- are drawn; 0,
/// all of them (LBA Assembler, 2026-12-14). A part of a body drawn again over what was drawn after the body: Twinsen's arms over
/// the duvet he reaches over, his legs under it (RACEMOD.CPP pull=).
extern U32 ObjOnlyGroups;

/// Only what of the body stands wholly between the camera and a box is drawn (LBA Assembler, 2026-12-25): the box in the body's own
/// axes, from its origin -- X0 to X1, Z0 to Z1, no higher than Y1 -- and Sides, those of its sides the camera is past: OBJ_PAST_X0,
/// OBJ_PAST_X1, OBJ_PAST_Y1, OBJ_PAST_Z0, OBJ_PAST_Z1. A polygon with all its points past one such side is in front of everything in the
/// box, whatever the depth of either: a car ferry's wheelhouse, drawn again over the car on its deck (RACEMOD.CPP RaceMod_DrawOver).
/// 0 Sides: the whole body, as always.
#define OBJ_PAST_X0 1
#define OBJ_PAST_X1 2
#define OBJ_PAST_Y1 4
#define OBJ_PAST_Z0 8
#define OBJ_PAST_Z1 16
typedef struct {
    U32 Sides;
    S32 X0, X1, Y1, Z0, Z1;
} T_OBJ_PAST;
extern T_OBJ_PAST ObjPast;

/// A group of a body turned round its own z axis (LBA Assembler, 2026-12-26): in the body numbered Body (BODY.HQR's; -1: none)
/// group Group stands at Angle (4096 a turn) where it hangs, whatever the animation does with it -- the hydroglider's fan, its angle the
/// engine's (RACEMOD.CPP HoverFan).
typedef struct {
    S32 Body;
    S32 Group;
    S32 Angle;
} T_OBJ_SPIN;
extern T_OBJ_SPIN ObjSpin;

/// The cut-away round the hero (POLY.H Fill_Cut; SOURCES/CUTAWAY.CPP -- LBA Assembler, 2026-12-22): while this is set, each polygon of
/// the bodies drawn is marked cuttable (Fill_CutPoly) when it rises more than ObjCutOver over the hero's feet -- ObjCutHeroX/Y/Z, from
/// the camera, along the world's axes -- and isn't ground he is on: a polygon facing up (a road, a floor, a ramp) only where its plane
/// passes over him by as much. SOURCES/CUTAWAY.CPP sets it from the scenery to the actors (AffGrilleExt).
extern S32 ObjCutaway;
extern float ObjCutHeroX, ObjCutHeroY, ObjCutHeroZ;
extern float ObjCutOver;

extern S32 ObjectDisplay(T_OBJ_3D *obj);
extern S32 BodyDisplay(S32 x, S32 y, S32 z, S32 alpha, S32 beta, S32 gamma,
                       void *obj);
extern S32 BodyDisplay_AlphaBeta(S32 x, S32 y, S32 z, S32 alpha, S32 beta,
                                 S32 gamma, void *obj);

// The size in bytes of a polygon of a body, from the type its block is headed by
static inline S32 ObjectPolySize(U16 type) {
    if (type & (1 << 14)) // environment mapped
        return 16;
    if ((type & 0xFF) <= 7) // flat, gouraud, dither and the like
        return 12;
    return (type & (1 << 15)) ? 32 : 24; // textured quad or triangle
}

// =============================================================================
#ifdef __cplusplus
}
#endif

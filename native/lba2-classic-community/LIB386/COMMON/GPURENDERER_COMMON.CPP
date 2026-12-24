//──────────────────────────────────────────────────────────────────────────
// GPU renderer: driver-agnostic common layer
//──────────────────────────────────────────────────────────────────────────
// Implements the engine-facing API (GPU/GPURENDERER.H) on top of one backend
// vtable (GPU/GPURENDERER_BACKEND.H). Everything that does not need a specific
// GPU API lives here: polygon-type dispatch and GpuDrawParams resolution,
// vertex packing, batch flush triggers, the frame composite and the readback
// post-process (Y-flip, aZ inverse, SSAA downscale, ARGB→palette-index).
//
// The logic mirrors LIB386/GL/RENDER_GL.CPP, the reference driver. Semantics
// that are behaviour-visible in the game must not drift: poly-mode mapping,
// depth-test rules, and the SW fallbacks (body polys outside the engine's 3D
// pass, NZW polys before the first terrain pass, menu plasma type-8 with
// RepMask 0x3F3F).
//──────────────────────────────────────────────────────────────────────────
#ifdef USE_GPURENDERER

#include <GPU/GPURENDERER.H>
#include <GPU/GPURENDERER_BACKEND.H>
#include <GPU/GPUSPRITE_DECODE.H>
#include <GPU/GPUBLEND_WALK.H>
#include <GPU/GPUPRESENT_DIRTY.H>
#include <POLYGON/POLY.H>
#include <SVGA/CLIP.H>
#include <SVGA/FONT.H> /* PtrFont / ColMask walk behind GpuRenderer_DrawHudText */
#include <SVGA/SCREEN.H>
#include <SVGA/SCREENXY.H>
#include <SVGA/SDL.H> /* SetGpuPresentHooks: the present seam SDL.CPP exposes */
#include <SYSTEM/LOG.H>

#include <stdlib.h>
#include <string.h>

//──────────────────────────────────────────────────────────────────────────
// Engine globals the renderer reads (defined in game / SVGA code, same set
// the GL driver referenced). See the batch/enqueue section for why each is
// read at the moment it is.
//──────────────────────────────────────────────────────────────────────────
extern "C" {
extern PTR_U8 PtrCLUTFog;      /* 256×256 CLUT fog table (SetCLUT target)  */
extern PTR_U8 PtrCLUTGouraud;  /* current CLUT block within PtrCLUTFog      */
extern PTR_U8 PtrMap;          /* current 256×256 atlas page                */
extern S32 RepMask;            /* texture repeat mask (per polygon)         */
extern U8 Fill_Flag_ZBuffer;   /* Z-buffered fill active (terrain passes)   */
extern U8 Fill_Flag_NZW;       /* "no Z write" path (animated polys)        */
extern U8 Fill_Flag_3DPass;    /* engine 3D pass open (body draw in AffScene) */
extern U32 Fill_Fog_Factor;    /* fog-smooth scale (POLY_TEXTURE_Z_FOG)     */
extern U32 Fill_ScaledFogNear; /* fog-smooth near plane (type 24)           */
extern S32 AtlasTextureDirty;  /* in-place atlas mutation (same pointer)    */
extern U8 *ObjPtrMap;          /* the current object's texture page (AFF_OBJ: PtrMap = ObjPtrMap + offset) */
extern U32 AtlasTextureGeneration; /* bumped at each AtlasTextureDirty: the atlas slots compared again (Common_AtlasSlot) */
extern S32 DisplayTexFilter;   /* bilinear toggle, read once per frame      */
extern S32 GpuScene;           /* scene layers onto the GPU (GPU_SCENE_PLAN) */
extern U16 *PtrZBuffer;        /* readback targets (SW Z-buffer / Log)      */
extern void *Screen;
extern const U32 *GL_GetPaletteLUT(void);
}

//──────────────────────────────────────────────────────────────────────────
// Backend table. Built from the symbols the two backend libraries export.
//──────────────────────────────────────────────────────────────────────────
typedef struct BackendSlot {
    GpuRendererBackendId id;
    const GpuRendererBackend *backend;
} BackendSlot;

static const BackendSlot s_backends[] = {
    {GPU_RENDERER_BACKEND_OPENGL, &GpuRendererBackendGL},
    {GPU_RENDERER_BACKEND_SDL3GPU, &GpuRendererBackendSDL3GPU},
};
static const U32 s_backendCount =
    (U32)(sizeof(s_backends) / sizeof(s_backends[0]));

static const GpuRendererBackend *Common_TableLookup(GpuRendererBackendId id) {
    for (U32 i = 0; i < s_backendCount; i++) {
        if (s_backends[i].id == id) {
            return s_backends[i].backend;
        }
    }
    return NULL;
}

//──────────────────────────────────────────────────────────────────────────
// Renderer state
//──────────────────────────────────────────────────────────────────────────
static const GpuRendererBackend *s_backend = NULL;
static GpuRendererBackendId s_backendId = GPU_RENDERER_BACKEND_NONE;
static S32 s_active = 0;
static S32 s_vsyncWanted = 1; /* present pacing, default on */
static U32 s_resX = 0;        /* present surface size (engine pixel space) */
static U32 s_resY = 0;
static U32 s_renderQuality = 1; /* 1 = native, 2 = 2x, 4 = 4x */

/* Persistent FBO-has-terrain flag (see ClearFBO/BeginFrame). */
static S32 s_fboHasTerrain = 0;

/* Interior sibling of the terrain flag: set when a GpuScene brick quad
   actually lands in the target this frame (or is still there from the last
   full redraw — like the terrain flag, it is not cleared on AFF_OBJETS
   frames). The intake accepts non-Z body / NZW polys when either half is
   set: exterior needs terrain depth, interior needs room colour. */
static S32 s_fboHasRoom = 0;

/* Scene space (CubeMode) for draw-param resolution: set beside the scene
   clear index at the terrain pass. Interior bricks write iso depth; body
   and NZW batches under that mark force no-depth because TYPE_ISO leaves
   Pt_ZO untouched and would otherwise GEQUAL-test garbage against the
   brick-written depth. Not a frame-content flag: ClearFBO does not reset
   it. */
static S32 s_sceneInterior = 0;

/* One-shot software-plate mode (GpuRenderer_SetSoftwarePolys): while set,
   RenderTriangleList yields every poly to the software rasterizer so a
   caller can rebuild Log with palette indices. Reset on Init/Shutdown so a
   failed plate pass cannot leave the hook dead. */
static S32 s_forceSoftwarePolys = 0;

/* The persistent terrain target holds a post-terrain-pass copy of the FBO
   (see SnapshotTerrain/RestoreTerrain). Valid only once a snapshot landed,
   and the restore is a no-op before that so the first AFF_OBJETS frame of a
   scene cannot composite stale geometry. */
static S32 s_terrainValid = 0;

/* Modal full-2D UI frames (inventory when opened mid-game): within the
   modal's region the Log overlay owns the frame, so palette index 0 there
   presents as the software path's opaque black instead of a window onto the
   offscreen 3D target. Outside the region the normal transparent rule holds,
   so the frozen 3D scene still shows around the modal. */
static S32 s_overlayOpaqueX0 = 0;
static S32 s_overlayOpaqueY0 = 0;
static S32 s_overlayOpaqueX1 = 0;
static S32 s_overlayOpaqueY1 = 0;

/* ── Batch buffer ──────────────────────────────────────────────────────── */

static const U32 BATCH_MAX_VERTS = 4096;
static U8 s_batchVerts[BATCH_MAX_VERTS * sizeof(GpuVertex)];
static U32 s_batchVertCount = 0;
static U32 s_batchTriCount = 0;

/* Batch start state (captured per enqueue; flush-trigger comparisons and
   uniform resolution read the copy, never live globals). */
static U32 s_currentTypePoly = 0;
static U32 s_currentColorPoly = 0;
static const void *s_batchAtlas = NULL;
static float s_batchCLUTBaseRow = 0.0f;
static float s_batchScaledFogNear = 0.0f;
static float s_batchFogRowScale = 0.0f;
static const void *s_batchCLUTGouraud = NULL;
static U8 s_batchZBuffer = 0;
static U8 s_batchNZW = 0;
static U8 s_batch3DPass = 0;
static S32 s_batchClipX0 = 0;
static S32 s_batchClipY0 = 0;
static S32 s_batchClipX1 = 0;
static S32 s_batchClipY1 = 0;
static U8 s_batchBlend = 0; /* a triangle-list batch's TRANS/TRAME blending (its polygons' other state is per vertex) */
static U8 s_batchPersp = 0; /* ... and its perspective-correct texturing (types 16-24) */

static S32 s_bilinearCLUT = 0; /* bilinear CLUT sampling flag for 3D */

/* Scene clear colour as a palette index (exterior FogCoul). Resolved to
   0xRRGGBB from paletteLUT at ClearFBO so the offscreen gaps match the
   software Cls fill; interior passes 0, which is also the SW ClearColor
   default after ClsTerrainZBuf resets it. */
static U8 s_sceneClearIndex = 0;

/* ── Scene-shadow span buffer ───────────────────────────────────────────── */
/* Shadows are flat black quads, one 2-triangle strip per scanline span. The
   level is the engine's ShadowLevel (0..15): the SW ShadeBoxBlk darkens a
   pixel through the CLUT row (15 - level)*256 of the current gouraud block,
   so the equivalent alpha is that same row averaged against the palette,
   falling back to level/15 when the table is unavailable. Spans depth-test
   against the FBO the terrain left behind (ground aZ is at-or-farther than
   the shadow's own plane; nearer terrain — a risen ridge between camera and
   object — culls it). Kept apart from the polygon batch so a shadow can be
   drawn mid-frame without disturbing the batch's captured CLUT/type state. */
#define SHADOW_MAX_VERTS 4096
#define SHADOW_LEVEL_DIVISOR 15.0f
static GpuVertex s_shadowVerts[SHADOW_MAX_VERTS];
static U32 s_shadowVertCount = 0;
static float s_shadowAlpha = 0.0f;
static float s_shadowTint = -1.0f;  /* -1 black; else the palette index the spans are tinted to (TintBegin) */
static S32 s_shadowPlaneAZ = 32768; /* clip-Z of the shadow's ground plane */
static S32 s_shadowDepthTest = 1;   /* 0 = interior flat (no FBO depth)    */
static S32 s_shadowActive = 0;

/* Uploaded-pointer tracking. */
static const void *s_uploadedAtlas = NULL;
/* The CLUT and the palette: uploaded at the first polygon of each frame, not at every polygon. A texture upload while the frame's
   earlier draws still sample it makes the driver copy or wait, and Polar Island's frame has thousands of polygons: 71 ms a frame
   at 848x480 against software's 7.5 (2026-11-18, LBA Assembler). The fog table changes between scenes and the palette between
   frames, so one upload a frame keeps both current. Reset by BeginFrame, Present and Shutdown. */
static S32 s_clutUploadedThisFrame = 0;
static const void *s_uploadedCLUT = NULL;
static S32 s_paletteCheckedThisFrame = 0;
static S32 s_paletteUploadedValid = 0;
static U32 s_uploadedPalette[256];
/* The palette the target's picture was last drawn with (each batch drawn: the palette uploaded for it), for the present's fix
   when the palette has changed since -- a fade over a frame nobody draws again (GpuRendererBackend.SetSceneDrawnPalette) */
static U32 s_drawnPalette[256];
static S32 s_drawnPaletteValid = 0;

/* ── Interior brick atlas (GpuScene phase 1) ────────────────────────────── */
/* One RG8 page (R = palette index, G = valid; AffGraph RLE skip leaves
   G = 0 so the shader discards and the FBO keeps whatever was there).
   Packed lazily on the first DrawBrick while the flag is on, so a flag-off
   build never touches the bank. Sentinel typePoly: outside 0..24 so the
   poly intake never sees it, and Common_BuildDrawParams maps it to
   polyMode 7. */
#define GPU_BRICK_TYPE 0x7FFF
#define GPU_BRICK_ATLAS_W 2048
#define GPU_BRICK_ATLAS_H 2048

typedef struct GpuBrickRect {
    U16 x, y, w, h;
} GpuBrickRect;

static const void *s_brickBank = NULL;
static U32 s_brickCount = 0;
static U8 *s_brickAtlasData = NULL; /* RG8, GPU_BRICK_ATLAS_W*H*2      */
static GpuBrickRect *s_brickRects = NULL;
static S32 s_brickPackValid = 0; /* atlas+rects match s_brickBank     */
static S32 s_brickPackFailed = 0; /* this bank doesn't fit the page (or there was no memory): not tried again */
static const void *s_uploadedBrickAtlas = NULL;

/* ── Opaque world-sprite atlas (GpuScene phase 3) ───────────────────────── */
/* Separate RG8 page from the brick atlas: a live frame holds both a room
   and its sprites. Entries are packed on first use and cached by
   (bank, index, format); a full page or a cache eviction lands the pending
   batch first (so already-submitted quads still sample the old page), then
   clears the page. Sentinel typePoly sits beside GPU_BRICK_TYPE so poly
   mode 7 can distinguish the two pages through GpuDrawParams.spriteAtlas. */
#define GPU_SPRITE_TYPE 0x7FFE
#define GPU_SPRITE_ATLAS_W 2048
#define GPU_SPRITE_ATLAS_H 2048
#define GPU_SPRITE_CACHE_MAX 256

typedef struct GpuSpriteCacheEntry {
    const void *bank;
    S32 idx;
    S32 rawFormat;
    GpuBrickRect rect;
    U16 w;
    U16 h;
} GpuSpriteCacheEntry;

static U8 *s_spriteAtlasData = NULL;
static GpuSpriteCacheEntry s_spriteCache[GPU_SPRITE_CACHE_MAX];
static U32 s_spriteCacheCount = 0;
static U32 s_spritePenX = 0;
static U32 s_spritePenY = 0;
static U32 s_spriteRowH = 0;
static S32 s_spriteAtlasDirty = 0;
static const void *s_uploadedSpriteAtlas = NULL;
/* The page's contents, numbered: Common_ResetSpriteAtlas clears the page and moves to the next number, and a one-colour cell
   (Common_InkCell) lives as long as the page it was packed into. */
static U32 s_spriteAtlasGen = 1;
static GpuBrickRect s_inkCell[256];
static U32 s_inkCellGen[256];

/* ── Screen-space mapping ───────────────────────────────────────────────── */

static float s_screenScale[2] = {0.0f, 0.0f};

static void Common_UpdateScreenScale(void) {
    s_screenScale[0] = 2.0f / (float)s_resX;
    s_screenScale[1] = 2.0f / (float)s_resY;
}

//──────────────────────────────────────────────────────────────────────────
// Front texture uploads. Upload tracking lives here (not in the backend) so
// the backend's TexUpdate* slots stay dumb "copy from this pointer" calls,
// and the decision of *when* the data changed is engine-knowledge, not
// driver-knowledge.
//──────────────────────────────────────────────────────────────────────────
static void Common_UploadAtlas(const void *page) {
    if (page == NULL) {
        return;
    }
    if (AtlasTextureDirty) {
        s_uploadedAtlas = NULL;
        AtlasTextureDirty = 0;
        AtlasTextureGeneration++; /* (the atlas slots: each compared again at its next use) */
    }
    if (s_uploadedAtlas != page) {
        s_backend->TexUpdateAtlas(page);
        s_uploadedAtlas = page;
    }
}

/* The atlas slots (a backend with AtlasSlots): which page each holds, its texture-animation generation and a copy of what was
   uploaded (compared when the animation flags the atlas, so an unchanged page stays), least recently used given up first. */
#define COMMON_ATLAS_SLOTS_MAX 16
static const void *s_slotPage[COMMON_ATLAS_SLOTS_MAX];
static U32 s_slotGeneration[COMMON_ATLAS_SLOTS_MAX];
static U32 s_slotUse[COMMON_ATLAS_SLOTS_MAX];
static U8 *s_slotCopy[COMMON_ATLAS_SLOTS_MAX];
static U32 s_slotClock = 0;

static U8 Common_AtlasSlot(const U8 *page, S32 slots) {
    if (AtlasTextureDirty) {
        AtlasTextureDirty = 0;
        AtlasTextureGeneration++;
        s_uploadedAtlas = NULL;
    }
    if (slots > COMMON_ATLAS_SLOTS_MAX) {
        slots = COMMON_ATLAS_SLOTS_MAX;
    }
    S32 hit = -1, lru = 0;
    for (S32 i = 0; i < slots; i++) {
        if (s_slotPage[i] == (const void *)page) {
            hit = i;
            break;
        }
        if (s_slotUse[i] < s_slotUse[lru]) {
            lru = i;
        }
    }
    const S32 use = hit >= 0 ? hit : lru;
    s_slotUse[use] = ++s_slotClock;
    if (hit >= 0 && s_slotGeneration[use] == AtlasTextureGeneration) {
        return (U8)use;
    }
    if (s_slotCopy[use] == NULL) {
        s_slotCopy[use] = (U8 *)malloc(256 * 256);
    }
    if (hit >= 0 && s_slotCopy[use] != NULL && memcmp(s_slotCopy[use], page, 256 * 256) == 0) {
        s_slotGeneration[use] = AtlasTextureGeneration; /* (the animation changed another page) */
        return (U8)use;
    }
    GpuRenderer_FlushBatch(); /* (the batch so far may sample the slot) */
    s_backend->TexUpdateAtlasSlot(page, (U32)use);
    if (s_slotCopy[use] != NULL) {
        memcpy(s_slotCopy[use], page, 256 * 256);
    }
    s_slotPage[use] = page;
    s_slotGeneration[use] = AtlasTextureGeneration;
    return (U8)use;
}

static void Common_UploadCLUT(void) {
    /* The game edits the fog table in place between scenes (same PtrCLUTFog pointer, different data): uploaded at the frame's first
       polygon, and again whenever the table's pointer changes. */
    if (PtrCLUTFog != NULL && (!s_clutUploadedThisFrame || s_uploadedCLUT != (const void *)PtrCLUTFog)) {
        s_backend->TexUpdateCLUT(PtrCLUTFog);
        s_uploadedCLUT = PtrCLUTFog;
        s_clutUploadedThisFrame = 1;
    }
}

static void Common_UploadPalette(void) {
    if (s_paletteCheckedThisFrame) {
        return;
    }
    s_paletteCheckedThisFrame = 1;
    const U32 *lut = GL_GetPaletteLUT();
    if (lut != NULL && (!s_paletteUploadedValid || memcmp(lut, s_uploadedPalette, sizeof(s_uploadedPalette)) != 0)) {
        s_backend->TexUpdatePalette(lut);
        memcpy(s_uploadedPalette, lut, sizeof(s_uploadedPalette));
        s_paletteUploadedValid = 1;
    }
}

/* The next polygon uploads the CLUT and checks the palette again: a new frame, or the textures made again. */
static void Common_UploadsNextFrame(void) {
    s_clutUploadedThisFrame = 0;
    s_paletteCheckedThisFrame = 0;
}

//──────────────────────────────────────────────────────────────────────────
// Brick atlas pack + upload (GpuScene phase 1).
//──────────────────────────────────────────────────────────────────────────
// Decodes one AffGraph brick (header + RLE lines) into the RG8 page at
// (ox, oy). RLE skip (op 0) leaves G = 0; literals and runs write G = 1.
static void Common_DecodeBrick(const U8 *data, U8 *atlas, U32 atlasW, S32 ox,
                               S32 oy) {
    const U8 deltaX = data[0];
    const U8 nbLine = data[1];
    const U8 *graphics = data + 4;
    S32 line;

    for (line = 0; line < (S32)nbLine; line++) {
        U8 nbBlock = *graphics++;
        S32 x = 0;
        U8 j;

        for (j = 0; j < nbBlock; j++) {
            U8 control = *graphics;
            U8 opCode = (U8)(control >> 6);
            U32 counter = (U32)(control & 0x3F);
            U8 *px = atlas + ((U32)(oy + line) * atlasW + (U32)(ox + x)) * 2;

            if (opCode == 0) {
                graphics++;
                x += (S32)counter + 1; /* skip: leave valid = 0 */
            } else {
                counter++; /* one more, same as AffGraph */
                if (opCode == 1) {
                    graphics++;
                    while (counter > 0) {
                        px[0] = *graphics++;
                        px[1] = 1;
                        x++;
                        px += 2;
                        counter--;
                    }
                } else {
                    U8 color = graphics[1];
                    graphics += 2;
                    while (counter > 0) {
                        px[0] = color;
                        px[1] = 1;
                        x++;
                        px += 2;
                        counter--;
                    }
                }
            }
        }
        if (x > (S32)deltaX) {
            break; /* malformed bank: stop decoding this brick */
        }
    }
}

// Shelf-packs every brick in the bank into the fixed RG8 page. Returns
// FALSE on overflow or an empty bank (caller falls back to software).
static S32 Common_PackBrickBank(void) {
    const U32 *offsets;
    U32 i;
    U32 penX = 0, penY = 0, rowH = 0;

    if (s_brickBank == NULL) {
        return FALSE;
    }
    offsets = (const U32 *)s_brickBank;
    s_brickCount = offsets[0] / 4;
    if (s_brickCount == 0) {
        return FALSE;
    }
    s_brickCount--; /* last offset points at end-of-file, not a brick */

    if (s_brickAtlasData == NULL) {
        s_brickAtlasData = (U8 *)malloc(GPU_BRICK_ATLAS_W *
                                        GPU_BRICK_ATLAS_H * 2);
        s_brickRects =
            (GpuBrickRect *)malloc(s_brickCount * sizeof(GpuBrickRect));
        if (s_brickAtlasData == NULL || s_brickRects == NULL) {
            free(s_brickAtlasData);
            free(s_brickRects);
            s_brickAtlasData = NULL;
            s_brickRects = NULL;
            s_brickPackValid = 0;
            return FALSE;
        }
    } else {
        GpuBrickRect *grown = (GpuBrickRect *)realloc(
            s_brickRects, s_brickCount * sizeof(GpuBrickRect));
        if (grown == NULL) {
            s_brickPackValid = 0;
            return FALSE;
        }
        s_brickRects = grown;
    }

    memset(s_brickAtlasData, 0, GPU_BRICK_ATLAS_W * GPU_BRICK_ATLAS_H * 2);

    for (i = 0; i < s_brickCount; i++) {
        const U8 *data = (const U8 *)s_brickBank + offsets[i];
        U32 w = data[0];
        U32 h = data[1];

        if (w == 0 || h == 0 || penX + w > GPU_BRICK_ATLAS_W) {
            penX = 0;
            penY += rowH;
            rowH = 0;
        }
        if (penY + h > GPU_BRICK_ATLAS_H) {
            Log_Error("[GPU] brick atlas overflow packing %u bricks", (unsigned)s_brickCount);
            s_brickPackValid = 0;
            return FALSE;
        }
        Common_DecodeBrick(data, s_brickAtlasData, GPU_BRICK_ATLAS_W,
                           (S32)penX, (S32)penY);
        s_brickRects[i].x = (U16)penX;
        s_brickRects[i].y = (U16)penY;
        s_brickRects[i].w = (U16)w;
        s_brickRects[i].h = (U16)h;
        penX += w;
        if (h > rowH) {
            rowH = h;
        }
    }

    s_brickPackValid = 1;
    s_uploadedBrickAtlas = NULL; /* force a backend re-upload */
    return TRUE;
}

static void Common_UploadBricks(void) {
    if (!s_brickPackValid || s_brickAtlasData == NULL) {
        return;
    }
    if (s_uploadedBrickAtlas != (const void *)s_brickAtlasData) {
        s_backend->TexUpdateBricks(s_brickAtlasData, GPU_BRICK_ATLAS_W,
                                   GPU_BRICK_ATLAS_H);
        s_uploadedBrickAtlas = s_brickAtlasData;
    }
}

static void Common_UploadSprites(void) {
    if (s_spriteAtlasData == NULL) {
        return;
    }
    if (s_spriteAtlasDirty ||
        s_uploadedSpriteAtlas != (const void *)s_spriteAtlasData) {
        s_backend->TexUpdateSprites(s_spriteAtlasData, GPU_SPRITE_ATLAS_W,
                                    GPU_SPRITE_ATLAS_H);
        s_uploadedSpriteAtlas = s_spriteAtlasData;
        s_spriteAtlasDirty = 0;
    }
}

// Lands any batch still sampling the current sprite page, then clears the
// page and its cache so packing can start over. Must run before the memset:
// pending quads still reference the old texels.
static void Common_ResetSpriteAtlas(void) {
    GpuRenderer_FlushBatch();
    s_spriteAtlasGen++;
    if (s_spriteAtlasData == NULL) {
        s_spriteAtlasData = (U8 *)malloc(GPU_SPRITE_ATLAS_W *
                                         GPU_SPRITE_ATLAS_H * 2);
        if (s_spriteAtlasData == NULL) {
            s_spriteCacheCount = 0;
            s_spriteAtlasDirty = 0;
            return;
        }
    }
    memset(s_spriteAtlasData, 0, GPU_SPRITE_ATLAS_W * GPU_SPRITE_ATLAS_H * 2);
    s_spriteCacheCount = 0;
    s_spritePenX = 0;
    s_spritePenY = 0;
    s_spriteRowH = 0;
    s_spriteAtlasDirty = 1;
    s_uploadedSpriteAtlas = NULL;
}

// Reserves a w x h shelf slot at the current pen without committing it:
// allocates the page, wraps the pen to the next row, resets a full page,
// and reports the slot in outRect. The caller fills the slot (decode or a
// walked copy) and then Common_ShelfCommit advances the pen — a failed fill
// leaves the slot free for the retry, the same as before the split.
static S32 Common_ShelfReserve(U32 w, U32 h, GpuBrickRect *outRect) {
    if (s_spriteAtlasData == NULL) {
        Common_ResetSpriteAtlas();
        if (s_spriteAtlasData == NULL) {
            return FALSE;
        }
    }
    if (s_spritePenX + w > GPU_SPRITE_ATLAS_W) {
        s_spritePenX = 0;
        s_spritePenY += s_spriteRowH;
        s_spriteRowH = 0;
    }
    if (s_spritePenY + h > GPU_SPRITE_ATLAS_H) {
        Common_ResetSpriteAtlas();
        if (s_spriteAtlasData == NULL) {
            return FALSE;
        }
        if (w > GPU_SPRITE_ATLAS_W || h > GPU_SPRITE_ATLAS_H) {
            return FALSE;
        }
    }
    outRect->x = (U16)s_spritePenX;
    outRect->y = (U16)s_spritePenY;
    return TRUE;
}

static void Common_ShelfCommit(U32 w, U32 h) {
    s_spritePenX += w;
    if (h > s_spriteRowH) {
        s_spriteRowH = h;
    }
    s_spriteAtlasDirty = 1;
}

/* A 2x2 cell of one palette index (index 0 see-through), packed once a page and shared by every flow dot and run of that colour
   (GpuRenderer_DrawFlowDot, GpuRenderer_DrawRun). A new cell dirties the page and Common_UploadSprites sends the whole page
   (8 MB), so a cell a dot or a run sent it once each: a handbrake slide's tyre smoke, thousands of runs, took 60-140 ms a frame. */
static S32 Common_InkCell(U8 coul, GpuBrickRect *outRect) {
    S32 row;
    if (s_spriteAtlasData != NULL && s_inkCellGen[coul] == s_spriteAtlasGen) {
        *outRect = s_inkCell[coul];
        return TRUE;
    }
    if (!Common_ShelfReserve(2, 2, outRect)) {
        return FALSE;
    }
    for (row = 0; row < 2; row++) {
        U8 *dstRow = s_spriteAtlasData + (((U32)outRect->y + (U32)row) * GPU_SPRITE_ATLAS_W + (U32)outRect->x) * 2;
        S32 col;
        for (col = 0; col < 2; col++) {
            dstRow[col * 2] = coul;
            dstRow[col * 2 + 1] = (coul != 0) ? 1 : 0;
        }
    }
    Common_ShelfCommit(2, 2);
    s_inkCell[coul] = *outRect;
    s_inkCellGen[coul] = s_spriteAtlasGen;
    return TRUE;
}

// Shelf-packs one sprite into the page, or returns the cached rect. The
// caller holds a bank whose sprite at `idx` is a single AffGraph or
// ScaleSprite entry (header at bank[idx] offset). Returns FALSE on a
// missing/oversized entry or when the page cannot hold it (software
// fallback). On a full page the pending batch is landed and the page is
// cleared before the retry.
static S32 Common_PackSprite(const void *bank, S32 idx, S32 rawFormat,
                             GpuBrickRect *outRect, U32 *outW, U32 *outH) {
    const U32 *offsets = (const U32 *)bank;
    const U8 *data;
    U32 dataMax;
    U32 w;
    U32 h;
    U32 i;
    GpuBrickRect rect;
    GpuSpriteCacheEntry *grown;

    if (bank == NULL || idx < 0) {
        return FALSE;
    }

    for (i = 0; i < s_spriteCacheCount; i++) {
        if (s_spriteCache[i].bank == bank && s_spriteCache[i].idx == idx &&
            s_spriteCache[i].rawFormat == rawFormat) {
            *outRect = s_spriteCache[i].rect;
            *outW = s_spriteCache[i].w;
            *outH = s_spriteCache[i].h;
            return TRUE;
        }
    }

    data = (const U8 *)bank + offsets[idx];
    w = data[0];
    h = data[1];
    if (w == 0 || h == 0 || w > GPU_SPRITE_ATLAS_W || h > GPU_SPRITE_ATLAS_H) {
        return FALSE;
    }
    if (rawFormat) {
        dataMax = 4u + w * h;
    } else {
        /* RLE body length is unknown up front; bound the decode by the
           remaining page row so a corrupt stream cannot walk off the bank
           into adjacent HQR memory. The decode itself also checks end. */
        dataMax = GPU_SPRITE_ATLAS_W; /* generous; decode stops on overrun */
    }

    /* Eviction before Reserve so the returned slot sits on the fresh page. */
    if (s_spriteCacheCount >= GPU_SPRITE_CACHE_MAX) {
        Common_ResetSpriteAtlas();
        if (s_spriteAtlasData == NULL) {
            return FALSE;
        }
    }
    if (!Common_ShelfReserve(w, h, &rect)) {
        return FALSE;
    }

    if (!GpuSprite_Decode(rawFormat, data, dataMax, s_spriteAtlasData,
                          GPU_SPRITE_ATLAS_W, (S32)rect.x, (S32)rect.y)) {
        return FALSE;
    }

    grown = s_spriteCache;
    /* Fixed array: eviction already reset the page when the cap is hit. */
    grown = &s_spriteCache[s_spriteCacheCount++];
    grown->bank = bank;
    grown->idx = idx;
    grown->rawFormat = rawFormat;
    grown->rect = rect;
    grown->w = (U16)w;
    grown->h = (U16)h;

    Common_ShelfCommit(w, h);
    *outRect = grown->rect;
    *outW = w;
    *outH = h;
    Log_Debug("[GPU] packed sprite bank=%p idx=%d raw=%d %ux%u at %u,%u",
              bank, (int)idx, (int)rawFormat, (unsigned)w, (unsigned)h,
              (unsigned)grown->rect.x, (unsigned)grown->rect.y);
    return TRUE;
}

// Punches the clipped sprite footprint in Log to palette index 0 so the
// present composite shows the FBO quad through the overlay hole. Only
// opaque atlas texels (G = 1) are punched: transparent ones must keep
// whatever earlier Log content the software blit would have left alone.
static void Common_PunchSpriteLog(const GpuBrickRect *rect, S32 x0, S32 y0,
                                  S32 cx0, S32 cy0, S32 cx1, S32 cy1) {
    S32 y;

    if (Log == NULL || s_spriteAtlasData == NULL || TabOffLine == NULL) {
        return;
    }
    for (y = cy0; y <= cy1; y++) {
        U8 *logRow = (U8 *)Log + TabOffLine[y];
        S32 x;
        for (x = cx0; x <= cx1; x++) {
            U32 ax = (U32)rect->x + (U32)(x - x0);
            U32 ay = (U32)rect->y + (U32)(y - y0);
            if (s_spriteAtlasData[(ay * GPU_SPRITE_ATLAS_W + ax) * 2 + 1] !=
                0) {
                logRow[x] = 0;
            }
        }
    }
}

//──────────────────────────────────────────────────────────────────────────
// GpuDrawParams resolution — the flush-time state translation. This is the
// poly-mode / alpha / depth contract of the reference driver; see
// GPURENDERER_BACKEND.H for the field semantics.
//──────────────────────────────────────────────────────────────────────────
static void Common_BuildDrawParams(GpuDrawParams *out) {
    memset(out, 0, sizeof *out);
    out->flatRow = -1.0f;
    /* (the cut-away round the hero: the circle its marked polygons leave out -- POLY.H Fill_Cut; GpuVertex.Slot bit 7) */
    if (Fill_Cut.R > 0) {
        out->cut[0] = (float)Fill_Cut.X;
        out->cut[1] = (float)Fill_Cut.Y;
        out->cut[2] = (float)Fill_Cut.R;
        out->cut[3] = (float)Fill_Cut.Z;
        out->cutInner = (float)Fill_Cut.Inner;
    }
    out->clipX0 = s_batchClipX0;
    out->clipY0 = s_batchClipY0;
    out->clipX1 = s_batchClipX1;
    out->clipY1 = s_batchClipY1;

    /* Brick quad (GpuScene): nearest atlas sample, palette LUT, no light.
       Bilinear is forced off regardless of the player's filter. Interior
       bricks additionally write iso GEQUAL depth so the nearer brick wins
       regardless of grid draw order and later sprites can test against the
       nearest room surface; exterior never draws brick quads, so without
       the interior mark keep the plain no-depth batch. */
    if (s_currentTypePoly == GPU_BRICK_TYPE) {
        out->polyMode = 7;
        out->bilinear = 0;
        out->spriteAtlas = 0;
        out->depthTest = s_sceneInterior ? 1 : 0;
        out->depthWrite = out->depthTest;
        out->screenScale[0] = s_screenScale[0];
        out->screenScale[1] = s_screenScale[1];
        return;
    }

    /* Opaque world-sprite quad (GpuScene phase 3): same mode-7 fragment
       path as bricks but bound to the sprite page. Interior AffGraph never
       Z-tests: iso screen overlap puts nearer floor tiles under a standing
       sprite, so GEQUAL against brick depth would reject the quad while
       the Log punch already fired — a hole with no FBO pixels. Front-wall
       occlusion is DrawRecover3's re-blit into Log (same as software).
       Exterior still GEQUAL-tests terrain (mirror of ZBufBoxOverWrite2)
       with no depth-write so later blends are not consumed. */
    if (s_currentTypePoly == GPU_SPRITE_TYPE) {
        out->polyMode = 7;
        out->bilinear = 0;
        out->spriteAtlas = 1;
        out->depthTest = s_sceneInterior ? 0 : 1;
        out->depthWrite = 0;
        out->screenScale[0] = s_screenScale[0];
        out->screenScale[1] = s_screenScale[1];
        return;
    }

    /* Poly mode + flat colour + alpha mode. */
    if (s_currentTypePoly < POLY_TEXTURE) {
        if (s_currentTypePoly <= 1) {
            out->polyMode = 1; /* SOLID / FLAT */
            out->flatColor = (float)(s_currentColorPoly & 0xFF);
        } else if (s_currentTypePoly == 2) {
            out->polyMode = 1; /* TRANS → flat colour + blending */
            out->alphaMode = 1;
            out->flatColor = (float)(s_currentColorPoly & 0xFF);
        } else if (s_currentTypePoly == 3) {
            out->polyMode = 1; /* TRAME → flat colour + stipple */
            out->alphaMode = 2;
            out->flatColor = (float)(s_currentColorPoly & 0xFF);
        } else if (s_currentTypePoly <= 5) {
            out->polyMode = 2; /* GOURAUD / DITHER */
            out->flatColor = (float)(s_currentColorPoly & 0xFF);
        } else {
            out->polyMode = 3; /* GOURAUD_TABLE / DITHER_TABLE */
            out->flatColor = (float)(s_currentColorPoly & 0xFF);
        }
    } else if (s_currentTypePoly == POLY_TEXTURE ||
               s_currentTypePoly == POLY_TEXTURE_INCRUST) {
        /* Type 8 / 12: the SW filler writes the texel as a palette index
           directly (no CLUT lookup); the shader replicates that. */
        out->polyMode = 4;
    } else if (s_currentTypePoly == POLY_TEXTURE_Z_FOG) {
        /* Type 24: per-pixel Z→CLUT-row fog; shader replicates it. */
        out->polyMode = 5;
    } else {
        out->polyMode = 0; /* textured (CLUT-based) */
    }
    /* (blend, perspective and depth below come from the batch's type, which every polygon of the batch shares: RenderTriangleList
       breaks a batch on them. Mode, colour, chroma key, flat row and alpha mode travel in the vertices.) */
    const S32 perVertex = (s_currentTypePoly <= POLY_TEXTURE_Z_FOG) ? 1 : 0;

    /* Perspective correctness only for Z-textured types (16-24); type 25 is
       a Z-marker polygon, not textured. */
    out->perspCorrect =
        (s_currentTypePoly >= POLY_TEXTURE_Z &&
         s_currentTypePoly <= POLY_TEXTURE_Z_FOG)
            ? 1
            : 0;

    /* Chroma key: only INCRUST types (12-15, 20-23; bit 2 of the type)
       discard palette index 0. */
    if (s_currentTypePoly >= POLY_TEXTURE &&
        s_currentTypePoly <= POLY_TEXTURE_Z_FOG) {
        out->chromaKey = (s_currentTypePoly & 4) ? 1 : 0;
    }

    /* Blending for TRANS/TRAME (alphaMode 1/2). INCRUST chroma-keying is a
       discard, not blending, so Z-write stays enabled there. TRANS is a
       tint (2: the target times twice the fragment -- the software keeps the
       pixel's brightness, its low nibble, and takes the polygon's colour
       band); TRAME the alpha blend (1), its kept pixels opaque. */
    out->blend = out->alphaMode == 1 ? 2 : out->alphaMode == 2 ? 1 : 0;

    out->clutBaseRow = s_batchCLUTBaseRow;
    out->scaledFogNear = s_batchScaledFogNear;
    out->fogRowScale = s_batchFogRowScale;
    out->bilinear = s_bilinearCLUT;

    /* SW parity: Filler_TextureFlat (types 9/13) reads the CLUT only at the
       batch base row, and Filler_TextureZFlat (17/21) at base + the poly's
       colour byte — neither ever looks at Pt_Light, so a light-derived row
       repaints them with fog steps the software path never applies and with
       rows that sweep as the interpolated vertex light moves. Pin those
       rows; mode 0 keeps the light-derived row for every other textured
       type. LBA2_GPU_FLAT_PARITY=0 restores the light-derived row for all
       types (A/B comparison against the pre-parity GPU output). */
    if (out->polyMode == 0) {
        static S32 sFlatParity = -1;
        if (sFlatParity < 0) {
            const char *env = getenv("LBA2_GPU_FLAT_PARITY");
            sFlatParity = (env != NULL && env[0] == '0') ? 0 : 1;
        }
        if (sFlatParity) {
            if (s_currentTypePoly == POLY_TEXTURE_FLAT ||
                s_currentTypePoly == POLY_TEXTURE_INCRUST_FLAT) {
                /* (Z-buffered / NZW: Jmp_TextureFlatZBuf's row is base + the colour) */
                out->flatRow = (s_batchZBuffer || s_batchNZW) ? out->clutBaseRow + (float)(s_currentColorPoly & 0xFF)
                                                              : out->clutBaseRow;
            } else if (s_currentTypePoly == POLY_TEXTURE_Z_FLAT ||
                       s_currentTypePoly == POLY_TEXTURE_Z_INCRUST_FLAT) {
                out->flatRow =
                    out->clutBaseRow + (float)(s_currentColorPoly & 0xFF);
            }
        }
    }

    /* Depth rules (see the reference driver's flush for the reasoning):
       - types 0-24 depth-test GEQUAL, the mirror of the SW fillers'
         per-pixel `PtrZBuffer[offset] >= zInt` test: a batch occluded by
         closer geometry is skipped, so NZW body polys do not overpaint
         terrain nearer to the camera (and show through walls).
       - Z-write: types 16-24 always, types 0-15 only when the batch ran
         under a Z-buffered filler (terrain); suppressed for NZW and for
         blended (TRANS/TRAME) batches; types 0-15 without a Z-buffered
         filler Z-test only (matches SW ZBufBoxOverWrite2). NZW never
         writes depth, so coplanar polys compare only against the stored
         terrain depth and cannot fight one another. 3D-pass batches
         (bodies) test only: the software filler they run under writes no
         Z, and depth must stay terrain-owned or a shadow span's
         ground-plane GEQUAL culls against body depth that outlives the
         frame that wrote it. */
    if (s_currentTypePoly <= POLY_TEXTURE_Z_FOG) {
        if (s_sceneInterior) {
            /* Interior bodies leave Pt_ZO alone (TYPE_ISO) and NZW reuses
               the same untouched field: against brick-written depth that is
               garbage. Force no depth so front-wall Log re-blits remain the
               only occlusion, matching the software order. */
            out->depthTest = 0;
            out->depthWrite = 0;
        } else {
            out->depthTest = 1; /* GEQUAL */
            if (s_batchZBuffer || s_currentTypePoly >= POLY_TEXTURE_Z) {
                out->depthWrite =
                    (!s_batchNZW && !out->blend && !s_batch3DPass) ? 1 : 0;
            } else {
                out->depthWrite = 0;
            }
        }
    } else {
        out->depthTest = 0;
        out->depthWrite = 0;
    }

    out->screenScale[0] = s_screenScale[0];
    out->screenScale[1] = s_screenScale[1];
    if (perVertex) {
        out->polyMode = GPU_POLYMODE_PER_VERTEX;
    }
}
//──────────────────────────────────────────────────────────────────────────
void GpuRenderer_FlushBatch(void) {
    if (!s_active || s_batchVertCount == 0) {
        return;
    }

    GpuDrawParams params;
    Common_BuildDrawParams(&params);
    s_backend->DrawTriangles((const GpuVertex *)s_batchVerts,
                             s_batchVertCount, &params);
    if (s_paletteUploadedValid) {
        memcpy(s_drawnPalette, s_uploadedPalette, sizeof(s_drawnPalette));
        s_drawnPaletteValid = 1;
    }

    s_batchVertCount = 0;
    s_batchTriCount = 0;
}

//──────────────────────────────────────────────────────────────────────────
// The engine's 3D pass (see GpuRenderer_Begin3DPass in GPU/GPURENDERER.H).
//──────────────────────────────────────────────────────────────────────────
void GpuRenderer_Begin3DPass(void) {
    if (!s_active) {
        return;
    }
    Fill_Poly_Set3DPass(1);
}

void GpuRenderer_End3DPass(void) {
    if (!s_active) {
        return;
    }
    Fill_Poly_Set3DPass(0);
}

//──────────────────────────────────────────────────────────────────────────
// Scene-shadow spans (see GpuRenderer_ShadowBegin in GPU/GPURENDERER.H).
//──────────────────────────────────────────────────────────────────────────
/* Shadow alpha derived from the exact CLUT row ShadeBoxBlk uses, so both fill
   paths agree per palette and per fog level. Pairs the row's target index to
   its source colour through the present LUT and averages the luminance loss:
   a row that dims a colour to 85% yields alpha 0.15. Falls back to the
   linear level/15 model when the table chain is unavailable. */
static float Common_ShadowAlpha(S32 level) {
    const U32 *lut;
    const U8 *row;
    S32 c;
    U32 count = 0;
    double ratioSum = 0.0;

    if (PtrCLUTGouraud == NULL) {
        return (float)level / SHADOW_LEVEL_DIVISOR;
    }
    lut = GL_GetPaletteLUT();
    if (lut == NULL) {
        return (float)level / SHADOW_LEVEL_DIVISOR;
    }
    level = (level < 0) ? 0 : ((level > SHADOW_LEVEL_DIVISOR) ? 15 : level);
    row = PtrCLUTGouraud + (S32)((SHADOW_LEVEL_DIVISOR - (float)level) * 256.0f);
    for (c = 0; c < 256; c++) {
        U32 src = lut[c];
        U32 dst = lut[row[c]];
        double lumSrc = (double)(src >> 16 & 0xFF) * 0.299 +
                        (double)(src >> 8 & 0xFF) * 0.587 +
                        (double)(src & 0xFF) * 0.114;
        if (lumSrc < 0.5) {
            continue; /* index 0 / transparent: no ratio to take */
        }
        ratioSum += 1.0 - ((double)(dst >> 16 & 0xFF) * 0.299 +
                           (double)(dst >> 8 & 0xFF) * 0.587 +
                           (double)(dst & 0xFF) * 0.114) /
                              lumSrc;
        count++;
    }
    if (count == 0) {
        return (float)level / SHADOW_LEVEL_DIVISOR;
    }
    ratioSum /= (double)count;
    if (ratioSum < 0.0) {
        ratioSum = 0.0;
    } else if (ratioSum > 1.0) {
        ratioSum = 1.0;
    }
    return (float)ratioSum;
}

static void Common_ShadowVertex(GpuVertex *v, S32 x, S32 y) {
    v->XE = (S16)x;
    v->YE = (S16)y;
    v->MapU = 0;
    v->MapV = 0;
    v->Light = 0;
    /* Ground-plane clip-Z, in the same GET_ZO space the terrain tiles carry:
       spans pass the GEQUAL depth test where the stored surface is at-or-
       farther, and are culled where nearer terrain already owns the pixel. */
    v->ZO = (U16)s_shadowPlaneAZ;
    v->RepMask = 0;
}

/* Draws the accumulated spans and resets the buffer. One flat-black quad per
   span: vertex pairs at x0 and x1+1 so the rasterizer covers pixel columns
   x0..x1 inclusive. Depth-tests (GEQUAL) against the FBO the terrain left
   behind so a risen ridge or wall in front of the shadow culls it, mirroring
   the SW DrawRecover occlusion; depth-write stays off so later blends are not
   consumed. */
static void Common_FlushShadowSpans(void) {
    GpuDrawParams params;

    if (!s_active || s_shadowVertCount == 0) {
        s_shadowVertCount = 0;
        return;
    }

    memset(&params, 0, sizeof params);
    params.polyMode = 6;
    params.alphaMode = 0;
    params.flatColor = s_shadowAlpha;
    params.flatRow = s_shadowTint; /* (mode 6: the tint's palette index, -1 black) */
    params.blend = 1;
    params.depthTest = s_shadowDepthTest;
    params.depthWrite = 0;
    params.screenScale[0] = s_screenScale[0];
    params.screenScale[1] = s_screenScale[1];
    params.clipX0 = ClipXMin;
    params.clipY0 = ClipYMin;
    params.clipX1 = ClipXMax;
    params.clipY1 = ClipYMax;

    s_backend->DrawTriangles((const GpuVertex *)s_shadowVerts,
                             s_shadowVertCount, &params);
    s_shadowVertCount = 0;
}

void GpuRenderer_ShadowBegin(S32 level, S32 zPlane) {
    if (!s_active) {
        return;
    }
    /* Land the pending polygons first so the shadow composites over them. */
    GpuRenderer_FlushBatch();
    s_shadowVertCount = 0;
    s_shadowAlpha = Common_ShadowAlpha(level);
    s_shadowTint = -1.0f;
    s_shadowPlaneAZ = zPlane;
    s_shadowDepthTest = 1;
    s_shadowActive = 1;
}

void GpuRenderer_ShadowBeginFlat(S32 level) {
    if (!s_active) {
        return;
    }
    GpuRenderer_FlushBatch();
    s_shadowVertCount = 0;
    s_shadowAlpha = Common_ShadowAlpha(level);
    s_shadowTint = -1.0f;
    s_shadowPlaneAZ = 0;
    s_shadowDepthTest = 0; /* interior FBO has no terrain depth to test */
    s_shadowActive = 1;
}

/* Spans of a palette colour over the frame, `alpha256` of 256 of it (0-256): what a 2D effect blending Log's own pixels towards a colour
   -- the race's ghost over the screen, its web, its passage's black -- does to the GPU's frame, where Log is see-through. No depth test. */
void GpuRenderer_TintBegin(U8 colour, S32 alpha256) {
    if (!s_active) {
        return;
    }
    GpuRenderer_FlushBatch();
    s_shadowVertCount = 0;
    s_shadowAlpha = (float)(alpha256 < 0 ? 0 : alpha256 > 256 ? 256 : alpha256) / 256.0f;
    s_shadowTint = (float)colour;
    s_shadowPlaneAZ = 0;
    s_shadowDepthTest = 0;
    s_shadowActive = 1;
}

void GpuRenderer_ShadowSpan(S32 x0, S32 y, S32 x1) {
    GpuVertex *v;
    S32 x0c;
    S32 x1c;

    if (!s_shadowActive) {
        return;
    }
    if (y < 0 || y >= (S32)s_resY) {
        return;
    }
    if (x0 > x1) {
        S32 t = x0;
        x0 = x1;
        x1 = t;
    }
    x0c = (x0 < 0) ? 0 : x0;
    x1c = (x1 >= (S32)s_resX) ? (S32)s_resX - 1 : x1;
    if (x0c > x1c) {
        return;
    }

    if (s_shadowVertCount + 6 > SHADOW_MAX_VERTS) {
        Common_FlushShadowSpans();
    }

    v = &s_shadowVerts[s_shadowVertCount];
    Common_ShadowVertex(&v[0], x0c, y);
    Common_ShadowVertex(&v[1], x1c + 1, y);
    Common_ShadowVertex(&v[2], x1c + 1, y + 1);
    Common_ShadowVertex(&v[3], x0c, y);
    Common_ShadowVertex(&v[4], x1c + 1, y + 1);
    Common_ShadowVertex(&v[5], x0c, y + 1);
    s_shadowVertCount += 6;
}

void GpuRenderer_ShadowEnd(void) {
    if (!s_shadowActive) {
        return;
    }
    s_shadowActive = 0;
    Common_FlushShadowSpans();
}

//──────────────────────────────────────────────────────────────────────────
// Interior brick grid (see GpuRenderer_SetBrickBank / DrawBrick).
//──────────────────────────────────────────────────────────────────────────
void GpuRenderer_SetBrickBank(const void *bank) {
    /* Packed again for the same pointer too: InitGrille loads each cube's
       bricks into the same buffer. */
    s_brickBank = bank;
    s_brickCount = 0;
    s_brickPackValid = 0;
    s_brickPackFailed = 0;
    s_uploadedBrickAtlas = NULL;
}

/* Pack the brick, clip its rect to the live window and enqueue the quad. The
   unclipped rect goes to ScreenXMin/Max: AffOneBrick accumulates those bounds
   after AffBrickBlockOnly returns. */
static S32 Common_SubmitBrickQuad(S32 brickIdx, S32 x, S32 y, U16 zo) {
    const U32 *offsets;
    const U8 *data;
    S32 hotX, hotY, deltaX, nbLine;
    S32 x0, y0, x1, y1, cx0, cy0, cx1, cy1;
    S32 u0, v0, u1, v1;
    const GpuBrickRect *rect;
    GpuVertex *v;

    if (!s_active || !GpuScene || s_brickBank == NULL) {
        return 0;
    }
    if (brickIdx < 0) {
        return 0;
    }
    if (!s_brickPackValid) {
        /* A bank that doesn't fit isn't tried again at every brick: software
           draws the room until the next bank. */
        if (s_brickPackFailed || !Common_PackBrickBank()) {
            s_brickPackFailed = 1;
            return 0;
        }
    }
    if ((U32)brickIdx >= s_brickCount) {
        return 0;
    }

    offsets = (const U32 *)s_brickBank;
    data = (const U8 *)s_brickBank + offsets[brickIdx];
    deltaX = data[0];
    nbLine = data[1];
    hotX = (S8)data[2];
    hotY = (S8)data[3];
    rect = &s_brickRects[brickIdx];

    x0 = x + hotX;
    y0 = y + hotY;
    x1 = x0 + deltaX - 1;
    y1 = y0 + nbLine - 1;
    ScreenXMin = x0;
    ScreenYMin = y0;
    ScreenXMax = x1;
    ScreenYMax = y1;

    cx0 = (x0 < ClipXMin) ? ClipXMin : x0;
    cy0 = (y0 < ClipYMin) ? ClipYMin : y0;
    cx1 = (x1 > ClipXMax) ? ClipXMax : x1;
    cy1 = (y1 > ClipYMax) ? ClipYMax : y1;
    if (cx0 > cx1 || cy0 > cy1) {
        return 1; /* fully clipped: consumed, nothing visible */
    }

    Common_UploadPalette();
    Common_UploadBricks();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_BRICK_TYPE ||
            s_batchAtlas != (const void *)s_brickAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_BRICK_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_brickAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    /* Brick geometry is already vertex-clipped to Clip* above; keep the
       scissor at the live window so a mid-frame clip change still reaps. */
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    /* Integer UV shift for the clipped window: left edge of pixel cx0 is
       at local (cx0 - x0), which sits at atlas rect.x + (cx0 - x0). */
    u0 = (S32)rect->x + (cx0 - x0);
    v0 = (S32)rect->y + (cy0 - y0);
    u1 = (S32)rect->x + (cx1 - x0 + 1);
    v1 = (S32)rect->y + (cy1 - y0 + 1);

    if (s_batchVertCount + 6 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
    /* Two triangles, pixel centers at integer+0.5 land on texel centers
       when MapU runs rect.x → rect.x+w across the brick's width. */
    v[0].XE = (S16)cx0;
    v[0].YE = (S16)cy0;
    v[0].MapU = (U16)u0;
    v[0].MapV = (U16)v0;
    v[1].XE = (S16)(cx1 + 1);
    v[1].YE = (S16)cy0;
    v[1].MapU = (U16)u1;
    v[1].MapV = (U16)v0;
    v[2].XE = (S16)(cx1 + 1);
    v[2].YE = (S16)(cy1 + 1);
    v[2].MapU = (U16)u1;
    v[2].MapV = (U16)v1;
    v[3].XE = (S16)cx0;
    v[3].YE = (S16)cy0;
    v[3].MapU = (U16)u0;
    v[3].MapV = (U16)v0;
    v[4].XE = (S16)(cx1 + 1);
    v[4].YE = (S16)(cy1 + 1);
    v[4].MapU = (U16)u1;
    v[4].MapV = (U16)v1;
    v[5].XE = (S16)cx0;
    v[5].YE = (S16)(cy1 + 1);
    v[5].MapU = (U16)u0;
    v[5].MapV = (U16)v1;
    {
        U32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = zo;
            v[k].RepMask = 0;
        }
    }
    s_batchVertCount += 6;
    s_batchTriCount += 2;
    /* Room colour is now in the target: the body/NZW intake may use the
       interior half of the FBO-content gate this frame. */
    s_fboHasRoom = 1;
    return 1;
}

S32 GpuRenderer_DrawBrick(S32 brickIdx, S32 x, S32 y, U16 zo) {
    return Common_SubmitBrickQuad(brickIdx, x, y, zo);
}

//──────────────────────────────────────────────────────────────────────────
// Opaque world sprites (see GpuRenderer_DrawSprite).
//──────────────────────────────────────────────────────────────────────────
S32 GpuRenderer_DrawSprite(S32 spriteIdx, S32 x, S32 y, U16 zo,
                           const void *bank, S32 rawFormat) {
    GpuBrickRect rect;
    U32 sw = 0;
    U32 sh = 0;
    S32 hotX, hotY, deltaX, nbLine;
    S32 x0, y0, x1, y1, cx0, cy0, cx1, cy1;
    S32 u0, v0, u1, v1;
    GpuVertex *v;
    const U8 *data;

    if (!s_active || bank == NULL) { /* (GpuScene: the caller's gate, OBJECT.CPP GpuWorldSpritesOn) */
        return 0;
    }
    if (spriteIdx < 0) {
        return 0;
    }
    if (!Common_PackSprite(bank, spriteIdx, rawFormat, &rect, &sw, &sh)) {
        return 0;
    }

    data = (const U8 *)bank + ((const U32 *)bank)[spriteIdx];
    deltaX = data[0];
    nbLine = data[1];
    hotX = (S8)data[2];
    hotY = (S8)data[3];

    /* Same unclipped ScreenX* publication AffGraph / DrawBrick perform so
       the caller's SetClip(ScreenXMin, ...) after the blit sees the full
       sprite bounds. */
    x0 = ScreenXMin = x + hotX;
    y0 = ScreenYMin = y + hotY;
    x1 = ScreenXMax = x0 + deltaX - 1;
    y1 = ScreenYMax = y0 + nbLine - 1;

    cx0 = (x0 < ClipXMin) ? ClipXMin : x0;
    cy0 = (y0 < ClipYMin) ? ClipYMin : y0;
    cx1 = (x1 > ClipXMax) ? ClipXMax : x1;
    cy1 = (y1 > ClipYMax) ? ClipYMax : y1;
    if (cx0 > cx1 || cy0 > cy1) {
        return 1; /* fully clipped: consumed, nothing visible */
    }

    Common_UploadPalette();
    Common_UploadSprites();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_SPRITE_TYPE ||
            s_batchAtlas != (const void *)s_spriteAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_SPRITE_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_spriteAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    u0 = (S32)rect.x + (cx0 - x0);
    v0 = (S32)rect.y + (cy0 - y0);
    u1 = (S32)rect.x + (cx1 - x0 + 1);
    v1 = (S32)rect.y + (cy1 - y0 + 1);

    if (s_batchVertCount + 6 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
    v[0].XE = (S16)cx0;
    v[0].YE = (S16)cy0;
    v[0].MapU = (U16)u0;
    v[0].MapV = (U16)v0;
    v[1].XE = (S16)(cx1 + 1);
    v[1].YE = (S16)cy0;
    v[1].MapU = (U16)u1;
    v[1].MapV = (U16)v0;
    v[2].XE = (S16)(cx1 + 1);
    v[2].YE = (S16)(cy1 + 1);
    v[2].MapU = (U16)u1;
    v[2].MapV = (U16)v1;
    v[3].XE = (S16)cx0;
    v[3].YE = (S16)cy0;
    v[3].MapU = (U16)u0;
    v[3].MapV = (U16)v0;
    v[4].XE = (S16)(cx1 + 1);
    v[4].YE = (S16)(cy1 + 1);
    v[4].MapU = (U16)u1;
    v[4].MapV = (U16)v1;
    v[5].XE = (S16)cx0;
    v[5].YE = (S16)(cy1 + 1);
    v[5].MapU = (U16)u0;
    v[5].MapV = (U16)v1;
    {
        U32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = zo;
            v[k].RepMask = 0;
        }
    }
    s_batchVertCount += 6;
    s_batchTriCount += 2;

    Common_PunchSpriteLog(&rect, x0, y0, cx0, cy0, cx1, cy1);
    return 1;
}

//──────────────────────────────────────────────────────────────────────────
// Scaled opaque world sprites (see GpuRenderer_DrawScaleSprite).
//──────────────────────────────────────────────────────────────────────────
S32 GpuRenderer_DrawScaleSprite(S32 x, S32 y, S32 factorx, S32 factory,
                                U16 zo, const void *bank) {
    static U8 *s_scaleWalkIdx = NULL;
    static U32 s_scaleWalkBytes = 0;
    GpuBlendBounds b;
    GpuBrickRect rect;
    GpuVertex *v;
    U32 need;
    U32 rectW;
    U32 rectH;
    S32 walkOk;
    S32 row;

    if (!s_active || bank == NULL || Log == NULL || /* (GpuScene: the caller's gate) */
        TabOffLine == NULL) {
        return 0;
    }

    need = s_resX * s_resY;
    if (s_scaleWalkBytes < need) {
        free(s_scaleWalkIdx);
        s_scaleWalkIdx = (U8 *)malloc(need);
        s_scaleWalkBytes = s_scaleWalkIdx ? need : 0;
    }
    if (s_scaleWalkIdx == NULL) {
        return 0;
    }

    /* The walk is ScaleSprite itself (the blend walk mirrors it line for
       line), so the packed texels and the published Screen* bounds are what
       the software blitter would have produced for this factor and clip. */
    walkOk = GpuBlend_Walk(0, x, y, factorx, factory, bank, ClipXMin,
                           ClipYMin, ClipXMax, ClipYMax, s_scaleWalkIdx,
                           s_resX, &b);
    ScreenXMin = b.xMin;
    ScreenYMin = b.yMin;
    ScreenXMax = b.xMax;
    ScreenYMax = b.yMax;
    if (!walkOk) {
        return 1; /* sentinels: software would draw nothing either */
    }

    rectW = (U32)(b.xMax - b.xMin);
    rectH = (U32)(b.yMax - b.yMin);
    if (rectW == 0 || rectH == 0) {
        return 1;
    }
    if (!Common_ShelfReserve(rectW, rectH, &rect)) {
        return 0; /* Screen* stay valid: software re-walks and publishes */
    }
    for (row = 0; row < (S32)rectH; row++) {
        const U8 *srcRow =
            s_scaleWalkIdx + (U32)(b.yMin + row) * s_resX + (U32)b.xMin;
        U8 *dstRow = s_spriteAtlasData +
                     (((U32)rect.y + (U32)row) * GPU_SPRITE_ATLAS_W +
                      (U32)rect.x) *
                         2;
        S32 col;
        for (col = 0; col < (S32)rectW; col++) {
            U8 px = srcRow[col];
            dstRow[col * 2] = px;
            dstRow[col * 2 + 1] = (px != 0) ? 1 : 0;
        }
    }
    Common_ShelfCommit(rectW, rectH);

    Common_UploadPalette();
    Common_UploadSprites();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_SPRITE_TYPE ||
            s_batchAtlas != (const void *)s_spriteAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_SPRITE_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_spriteAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    if (s_batchVertCount + 6 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
    v[0].XE = (S16)b.xMin;
    v[0].YE = (S16)b.yMin;
    v[0].MapU = (U16)rect.x;
    v[0].MapV = (U16)rect.y;
    v[1].XE = (S16)b.xMax;
    v[1].YE = (S16)b.yMin;
    v[1].MapU = (U16)(rect.x + rectW);
    v[1].MapV = (U16)rect.y;
    v[2].XE = (S16)b.xMax;
    v[2].YE = (S16)b.yMax;
    v[2].MapU = (U16)(rect.x + rectW);
    v[2].MapV = (U16)(rect.y + rectH);
    v[3].XE = (S16)b.xMin;
    v[3].YE = (S16)b.yMin;
    v[3].MapU = (U16)rect.x;
    v[3].MapV = (U16)rect.y;
    v[4].XE = (S16)b.xMax;
    v[4].YE = (S16)b.yMax;
    v[4].MapU = (U16)(rect.x + rectW);
    v[4].MapV = (U16)(rect.y + rectH);
    v[5].XE = (S16)b.xMin;
    v[5].YE = (S16)b.yMax;
    v[5].MapU = (U16)rect.x;
    v[5].MapV = (U16)(rect.y + rectH);
    {
        U32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = zo;
            v[k].RepMask = 0;
        }
    }
    s_batchVertCount += 6;
    s_batchTriCount += 2;

    /* Punch only the texels the walk wrote non-zero: software leaves Log
       alone where ScaleSprite skipped a transparent source texel, and index
       0 is the present's transparent hole that shows the FBO quad. */
    for (row = 0; row < (S32)rectH; row++) {
        const U8 *srcRow =
            s_scaleWalkIdx + (U32)(b.yMin + row) * s_resX + (U32)b.xMin;
        U8 *logRow = (U8 *)Log + TabOffLine[b.yMin + row];
        S32 col;
        for (col = 0; col < (S32)rectW; col++) {
            if (srcRow[col] != 0) {
                logRow[b.xMin + col] = 0;
            }
        }
    }

    Log_Debug("[GPU] scaled sprite %ux%u at %d,%d f=%d,%d",
              (unsigned)rectW, (unsigned)rectH, (int)b.xMin, (int)b.yMin,
              (int)factorx, (int)factory);
    return 1;
}

//──────────────────────────────────────────────────────────────────────────
// Flow particles (GpuScene phase 3): BoxFlow's 2x2 dot as quads.
//──────────────────────────────────────────────────────────────────────────
// Each displayed flow dot becomes one sprite-page rect (R = dot colour,
// G = colour != 0) and two quads — one per row — in the sprite batch, so
// exterior terrain occlusion is the batch's GEQUAL test against each row's
// interpolated depth instead of DrawRecover's later ZBufBoxOverWrite2 sweep
// over the flow's bounding box. The rows are separate uniform-ZO quads
// because the fragment shader interpolates depth across a quad while the
// software test is row-constant. The clipped 2x2 footprint in Log is
// punched unconditionally: BoxFlow wrote all four texels even at colour 0,
// and index 0 is the present's hole either way.
S32 GpuRenderer_DrawFlowDot(S32 x, S32 y, U8 coul, U16 zoTop, U16 zoBot) {
    GpuBrickRect rect;
    GpuVertex *v;
    S32 row;

    if (!s_active || Log == NULL || TabOffLine == NULL) { /* (GpuScene: the caller's gate, FLOW.CPP AffParticleFlow) */
        return 0;
    }
    /* BoxFlow's own clip test: a dot it would not touch is consumed here
       too, so the caller does not fall back for nothing. */
    if (x >= ClipXMax || x < ClipXMin || y >= ClipYMax || y < ClipYMin) {
        return 1;
    }
    if (!Common_InkCell(coul, &rect)) {
        return 0;
    }

    Common_UploadPalette();
    Common_UploadSprites();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_SPRITE_TYPE ||
            s_batchAtlas != (const void *)s_spriteAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_SPRITE_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_spriteAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    if (s_batchVertCount + 12 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    for (row = 0; row < 2; row++) {
        S32 y0 = y + row;
        S32 y1 = y0 + 1;
        U16 zo = row ? zoBot : zoTop;

        v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
        v[0].XE = (S16)x;
        v[0].YE = (S16)y0;
        v[0].MapU = (U16)rect.x;
        v[0].MapV = (U16)(rect.y + row);
        v[1].XE = (S16)(x + 2);
        v[1].YE = (S16)y0;
        v[1].MapU = (U16)(rect.x + 2);
        v[1].MapV = (U16)(rect.y + row);
        v[2].XE = (S16)(x + 2);
        v[2].YE = (S16)y1;
        v[2].MapU = (U16)(rect.x + 2);
        v[2].MapV = (U16)(rect.y + row + 1);
        v[3] = v[0];
        v[4] = v[2];
        v[5].XE = (S16)x;
        v[5].YE = (S16)y1;
        v[5].MapU = (U16)rect.x;
        v[5].MapV = (U16)(rect.y + row + 1);
        {
            U32 k;
            for (k = 0; k < 6; k++) {
                v[k].Light = 0;
                v[k].ZO = zo;
                v[k].RepMask = 0;
            }
        }
        s_batchVertCount += 6;
        s_batchTriCount += 2;
    }

    for (row = 0; row < 2; row++) {
        U8 *logRow = (U8 *)Log + TabOffLine[y + row];
        logRow[x] = 0;
        logRow[x + 1] = 0;
    }

    return 1;
}

/* A run of one colour on row y, x0 to x1 inclusive, at depth zo, through the sprite batch as DrawFlowDot's dots: an extra's 2D
   lines laid on the scene's frame (POF.CPP: a "pof"'s star) -- the index as it is (no fog: the software's Line() draws it so),
   depth-tested against what the GPU drew before it and covered by what it draws after. Its Log pixels punched to 0 (the caller
   drew them there in software first). FALSE: nothing drawn, Log's kept. */
S32 GpuRenderer_DrawRun(S32 x0, S32 x1, S32 y, U8 coul, U16 zo) {
    GpuBrickRect rect;
    GpuVertex *v;
    S32 x;

    if (!s_active || Log == NULL || TabOffLine == NULL || coul == 0 || x1 < x0) {
        return 0;
    }
    if (y < 0 || y >= (S32)s_resY || x0 < 0 || x1 >= (S32)s_resX) {
        return 0;
    }
    if (!Common_InkCell(coul, &rect)) {
        return 0;
    }

    Common_UploadPalette();
    Common_UploadSprites();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_SPRITE_TYPE ||
            s_batchAtlas != (const void *)s_spriteAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_SPRITE_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_spriteAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    if (s_batchVertCount + 6 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    /* (one texel across the whole run: its texture coordinate stays within the cell's first texel) */
    v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
    v[0].XE = (S16)x0;
    v[0].YE = (S16)y;
    v[0].MapU = (U16)rect.x;
    v[0].MapV = (U16)rect.y;
    v[1].XE = (S16)(x1 + 1);
    v[1].YE = (S16)y;
    v[1].MapU = (U16)(rect.x + 1);
    v[1].MapV = (U16)rect.y;
    v[2].XE = (S16)(x1 + 1);
    v[2].YE = (S16)(y + 1);
    v[2].MapU = (U16)(rect.x + 1);
    v[2].MapV = (U16)(rect.y + 1);
    v[3] = v[0];
    v[4] = v[2];
    v[5].XE = (S16)x0;
    v[5].YE = (S16)(y + 1);
    v[5].MapU = (U16)rect.x;
    v[5].MapV = (U16)(rect.y + 1);
    {
        U32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = zo;
            v[k].RepMask = 0;
        }
    }
    s_batchVertCount += 6;
    s_batchTriCount += 2;

    {
        U8 *logRow = (U8 *)Log + TabOffLine[y];
        for (x = x0; x <= x1; x++)
            logRow[x] = 0;
    }
    return 1;
}

/* The blend sprites' compose over a rect of source indices (x1, y1 exclusive; `src` its top left, `srcPitch` a row): each
   source index other than 0 through `transPal` (row = source, column = destination) over the scene under it -- Log's index
   where Log has one, else the FBO's (its alpha) -- into the FBO, Log punched to 0 there. FALSE: nothing drawn (the caller
   draws in software). */
static S32 Common_BlendCompose(S32 xMin, S32 yMin, S32 xMax, S32 yMax, const U8 *src,
                               U32 srcPitch, const void *transPal) {
    static U8 *s_packRg = NULL;
    static U32 s_packRgBytes = 0;
    GpuDrawParams params;
    GpuVertex v[6];
    U32 rectW;
    U32 rectH;
    U32 rectBytes;
    S32 row;
    S32 col;

    rectW = (U32)(xMax - xMin);
    rectH = (U32)(yMax - yMin);
    rectBytes = rectW * rectH * 2;
    if (s_packRgBytes < rectBytes) {
        free(s_packRg);
        s_packRg = (U8 *)malloc(rectBytes);
        s_packRgBytes = s_packRg ? rectBytes : 0;
    }
    if (s_packRg == NULL) {
        return 0; /* (a sprite's Screen* stay valid: software re-walks and publishes) */
    }

    for (row = 0; row < (S32)rectH; row++) {
        const U8 *idxRow =
            src + (U32)row * srcPitch;
        U8 *rgRow = s_packRg + (U32)row * rectW * 2;
        const U8 *logRow = (const U8 *)Log + TabOffLine[yMin + row];
        for (col = 0; col < (S32)rectW; col++) {
            rgRow[col * 2] = idxRow[col];
            rgRow[col * 2 + 1] = logRow[xMin + col];
        }
    }

    /* Prior draws must reach the target before the copy reads the rect. */
    GpuRenderer_FlushBatch();

    s_backend->TexUpdateTransPal(transPal);
    s_backend->TexUpdateBlendLog(s_packRg, rectW, rectH);
    if (!s_backend->TargetCopyColorRect((U32)xMin, (U32)yMin, rectW,
                                        rectH)) {
        return 0;
    }

    /* Punch only texels the sprite writes (source != 0): software leaves
       Log alone where the walk skips, and index 0 is the present's
       transparent hole that lets the FBO result show through. */
    for (row = 0; row < (S32)rectH; row++) {
        const U8 *rgRow = s_packRg + (U32)row * rectW * 2;
        U8 *logRow = (U8 *)Log + TabOffLine[yMin + row];
        for (col = 0; col < (S32)rectW; col++) {
            if (rgRow[col * 2] != 0) {
                logRow[xMin + col] = 0;
            }
        }
    }

    memset(&params, 0, sizeof params);
    params.polyMode = 8;
    params.bilinear = 0;
    params.depthTest = 0;
    params.depthWrite = 0;
    params.blend = 0; /* opaque replace: colour and alpha both carry the
                         composed index, which is what chains sprites */
    params.screenScale[0] = s_screenScale[0];
    params.screenScale[1] = s_screenScale[1];
    params.clipX0 = xMin;
    params.clipY0 = yMin;
    params.clipX1 = xMax - 1;
    params.clipY1 = yMax - 1;
    /* Both pages are rect-sized and hold rect-local pixel rows, so the
       shader's (px + 0.5) / size lands on the right texel directly. */
    params.blendLogW = (float)rectW;
    params.blendLogH = (float)rectH;
    params.blendDstW = (float)rectW;
    params.blendDstH = (float)rectH;

    /* Quad with GpuRenderer_DrawSprite's winding; MapU/MapV are local rect
       pixel coordinates so floor(vTexCoord) is the packed rect position. */
    v[0].XE = (S16)xMin;
    v[0].YE = (S16)yMin;
    v[0].MapU = 0;
    v[0].MapV = 0;
    v[1].XE = (S16)xMax;
    v[1].YE = (S16)yMin;
    v[1].MapU = (U16)rectW;
    v[1].MapV = 0;
    v[2].XE = (S16)xMax;
    v[2].YE = (S16)yMax;
    v[2].MapU = (U16)rectW;
    v[2].MapV = (U16)rectH;
    v[3].XE = (S16)xMin;
    v[3].YE = (S16)yMin;
    v[3].MapU = 0;
    v[3].MapV = 0;
    v[4].XE = (S16)xMax;
    v[4].YE = (S16)yMax;
    v[4].MapU = (U16)rectW;
    v[4].MapV = (U16)rectH;
    v[5].XE = (S16)xMin;
    v[5].YE = (S16)yMax;
    v[5].MapU = 0;
    v[5].MapV = (U16)rectH;
    {
        S32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = 0;
            v[k].RepMask = 0;
        }
    }
    s_backend->DrawTriangles(v, 6, &params);
    return 1;
}

//──────────────────────────────────────────────────────────────────────────
// Blend sprites (GpuScene phase 3): ScaleSpriteTransp's transpTable compose
// on the GPU.
//──────────────────────────────────────────────────────────────────────────
// GpuBlend_Walk mirrors the software walk (host-tested byte for byte) and
// emits each texel's source index into a screen-strided buffer, 0 where the
// sprite skips. The pack below captures the live Log index beside it; the
// backend then uploads source/Log pages, copies the scene colour rect (its
// alpha byte = the destination palette index) and draws a quad whose shader
// performs the table lookup. The Log footprint is punched to index 0 only
// after that copy succeeds, so the present shows the FBO result through the
// overlay hole — the same hole Common_PunchSpriteLog opens for opaque
// sprites — and a failed copy falls back to software with Log untouched.
// No depth test or write: ScaleSpriteTransp composes into Log
// unconditionally, and DrawRecover3 never follows a blend sprite (its
// sentinel bounds leave ClipXMin > ClipXMax after the caller's SetClip).
S32 GpuRenderer_DrawBlendSprite(S32 x, S32 y, S32 factorx, S32 factory,
                                const void *bank, const void *transPal) {
    static U8 *s_walkIdx = NULL;
    static U32 s_walkIdxBytes = 0;
    GpuBlendBounds b;
    U32 need;
    S32 walkOk;

    /* (no GpuScene gate: the caller's -- a scene frame drawn on the GPU, its
       3D in the FBO, the room's bricks in it or in Log alike, as the Log
       index read beside each texel stands for the destination where Log
       has one) */
    if (!s_active || bank == NULL || transPal == NULL ||
        Log == NULL || TabOffLine == NULL) {
        return 0;
    }
    if (s_backend->TexUpdateTransPal == NULL ||
        s_backend->TexUpdateBlendLog == NULL ||
        s_backend->TargetCopyColorRect == NULL) {
        return 0;
    }

    need = s_resX * s_resY;
    if (s_walkIdxBytes < need) {
        free(s_walkIdx);
        s_walkIdx = (U8 *)malloc(need);
        s_walkIdxBytes = s_walkIdx ? need : 0;
    }
    if (s_walkIdx == NULL) {
        return 0;
    }

    walkOk = GpuBlend_Walk(0, x, y, factorx, factory, bank, ClipXMin,
                           ClipYMin, ClipXMax, ClipYMax, s_walkIdx, s_resX,
                           &b);
    /* Publish ScaleSpriteTransp's Screen* bounds either way: the caller's
       SetClip and its sentinel-gated DrawRecover3 read them after either
       blitter has run. */
    ScreenXMin = b.xMin;
    ScreenYMin = b.yMin;
    ScreenXMax = b.xMax;
    ScreenYMax = b.yMax;
    if (!walkOk) {
        return 1; /* sentinels: software would draw nothing either */
    }

    return Common_BlendCompose(b.xMin, b.yMin, b.xMax, b.yMax,
                               s_walkIdx + (U32)b.yMin * s_resX + (U32)b.xMin,
                               s_resX, transPal);
}

/* A rect of palette indices blended over the frame through a 256x256 table (Common_BlendCompose): an effect drawn in
   software whose pixels are each mixed with the scene under them -- the race's ghost car. x1, y1 exclusive; clipped to
   the screen. FALSE when the GPU can't: the caller mixes in Log. */
S32 GpuRenderer_BlendIndices(S32 x0, S32 y0, S32 x1, S32 y1, const U8 *src, U32 pitch, const void *table) {
    if (!s_active || src == NULL || table == NULL || Log == NULL || TabOffLine == NULL) {
        return 0;
    }
    if (s_backend->TexUpdateTransPal == NULL || s_backend->TexUpdateBlendLog == NULL ||
        s_backend->TargetCopyColorRect == NULL) {
        return 0;
    }
    if (x0 < 0) { src += -x0; x0 = 0; }
    if (y0 < 0) { src += (U32)(-y0) * pitch; y0 = 0; }
    if (x1 > (S32)s_resX) x1 = (S32)s_resX;
    if (y1 > (S32)s_resY) y1 = (S32)s_resY;
    if (x0 >= x1 || y0 >= y1) {
        return 1;
    }
    return Common_BlendCompose(x0, y0, x1, y1, src, pitch, table);
}

//──────────────────────────────────────────────────────────────────────────
// HUD/incrust text: Font()'s glyph run as one sprite-page quad.
//──────────────────────────────────────────────────────────────────────────
// Font draws last, over the finished scene, straight into Log — so the quad
// takes the sprite batch's no-write depth rules at ZO 0: exterior GEQUAL
// always passes at the nearest depth, interior takes no test. The walk,
// glyph RLE, clip handling and Screen* publication mirror Font / AffMask /
// ClippingMask pixel for pixel, so the punched Log hole plus the FBO glyph
// composite to what the software run left in Log. Declines while a modal
// overlay rect is pinned: the present's opaque-black rule inside that rect
// would surface the punch as black instead of the glyph.
S32 GpuRenderer_DrawHudText(S32 x, S32 y, const char *str) {
    GpuBrickRect rect;
    const U8 *font;
    const U8 *s;
    S32 cursor;
    S32 ux0 = 0, uy0 = 0, ux1 = 0, uy1 = 0;
    S32 cx0, cy0, cx1, cy1;
    S32 pubX0 = 0, pubY0 = 0, pubX1 = 0, pubY1 = 0;
    S32 anyPub = 0;
    S32 have = 0;
    S32 rectW, rectH;
    S32 u0, v0, u1, v1;
    GpuVertex *v;
    U32 row;

    if (!s_active || !GpuScene || str == NULL || PtrFont == NULL ||
        Log == NULL || TabOffLine == NULL) {
        return 0;
    }
    if (s_overlayOpaqueX1 > s_overlayOpaqueX0 &&
        s_overlayOpaqueY1 > s_overlayOpaqueY0) {
        return 0;
    }

    font = (const U8 *)PtrFont;

    /* Pass 1 mirrors Font()'s cursor walk (advance only): ink bounds for
       the quad, plus the Screen* publication the last AffMask /
       ClippingMask call would leave behind. */
    cursor = x;
    for (s = (const U8 *)str; *s != 0; s++) {
        U8 c = *s;
        const U8 *data;
        S32 gx, gy, gw, gh;

        if (c == 32) {
            cursor += InterSpace;
            continue;
        }
        data = font + ((const U32 *)font)[c];
        gx = cursor + data[2];
        gy = y + data[3];
        gw = data[0];
        gh = data[1];
        cursor += InterLeave + gw;
        if (gw == 0 || gh == 0) {
            continue;
        }
        if (!have) {
            ux0 = gx;
            uy0 = gy;
            ux1 = gx + gw - 1;
            uy1 = gy + gh - 1;
            have = 1;
        } else {
            if (gx < ux0) {
                ux0 = gx;
            }
            if (gy < uy0) {
                uy0 = gy;
            }
            if (gx + gw - 1 > ux1) {
                ux1 = gx + gw - 1;
            }
            if (gy + gh - 1 > uy1) {
                uy1 = gy + gh - 1;
            }
        }

        /* AffMask publishes the unclipped glyph rect, ClippingMask the
           clipped one, and a fully outside glyph returns before touching
           Screen* — so only a visible glyph replaces the publication, which
           is what this mirrors. */
        if (gx > ClipXMax || gy > ClipYMax ||
            gx + gw - 1 < ClipXMin || gy + gh - 1 < ClipYMin) {
            /* fully outside: Screen* stays as the previous glyph left it */
        } else if (gx < ClipXMin || gy < ClipYMin ||
                   gx + gw - 1 > ClipXMax || gy + gh - 1 > ClipYMax) {
            pubX0 = (gx < ClipXMin) ? ClipXMin : gx;
            pubY0 = (gy < ClipYMin) ? ClipYMin : gy;
            pubX1 = (gx + gw - 1 > ClipXMax) ? ClipXMax : gx + gw - 1;
            pubY1 = (gy + gh - 1 > ClipYMax) ? ClipYMax : gy + gh - 1;
            anyPub = 1;
        } else {
            pubX0 = gx;
            pubY0 = gy;
            pubX1 = gx + gw - 1;
            pubY1 = gy + gh - 1;
            anyPub = 1;
        }
    }

    if (!have) {
        return 1; /* spaces only: Font draws nothing and publishes nothing */
    }

    cx0 = (ux0 < ClipXMin) ? ClipXMin : ux0;
    cy0 = (uy0 < ClipYMin) ? ClipYMin : uy0;
    cx1 = (ux1 > ClipXMax) ? ClipXMax : ux1;
    cy1 = (uy1 > ClipYMax) ? ClipYMax : uy1;
    if (cx0 > cx1 || cy0 > cy1) {
        if (anyPub) {
            ScreenXMin = pubX0;
            ScreenYMin = pubY0;
            ScreenXMax = pubX1;
            ScreenYMax = pubY1;
        }
        return 1; /* every glyph outside the window: AffMask drew nothing */
    }

    rectW = ux1 - ux0 + 1;
    rectH = uy1 - uy0 + 1;
    if (!Common_ShelfReserve((U32)rectW, (U32)rectH, &rect)) {
        return 0;
    }

    /* A shelf slot is zeroed by the page reset; zero it again so a slot a
       later failure left half-written can never leak stray G = 1 texels. */
    for (row = 0; row < (U32)rectH; row++) {
        memset(s_spriteAtlasData +
                   (((U32)rect.y + row) * GPU_SPRITE_ATLAS_W + rect.x) * 2,
               0, (U32)rectW * 2);
    }

    /* Pass 2: AffMask's per-line RLE decoded into the slot as R = colour,
       G = 1 — the exact run of pixels software writes into Log. */
    cursor = x;
    for (s = (const U8 *)str; *s != 0; s++) {
        U8 c = *s;
        const U8 *data;
        const U8 *gfx;
        S32 gx, gy, gw, gh, i;

        if (c == 32) {
            cursor += InterSpace;
            continue;
        }
        data = font + ((const U32 *)font)[c];
        gx = cursor + data[2];
        gy = y + data[3];
        gw = data[0];
        gh = data[1];
        cursor += InterLeave + gw;
        if (gw == 0 || gh == 0) {
            continue;
        }
        gfx = data + 4;
        for (i = 0; i < gh; i++) {
            U8 nbBlock = gfx[0];
            S32 px = 0;

            gfx++;
            while (nbBlock > 0) {
                U8 toJump = gfx[0];

                px += toJump;
                nbBlock--;
                if (nbBlock == 0) {
                    gfx++;
                    break;
                }
                {
                    U8 toWrite = gfx[1];
                    S32 k;

                    gfx += 2;
                    for (k = 0; k < toWrite; k++, px++) {
                        if (px >= 0 && px < gw) {
                            U8 *texel =
                                s_spriteAtlasData +
                                (((U32)rect.y + (U32)(gy + i - uy0)) *
                                     GPU_SPRITE_ATLAS_W +
                                 (U32)rect.x + (U32)(gx + px - ux0)) *
                                    2;
                            texel[0] = ColMask;
                            texel[1] = 1;
                        }
                    }
                }
                nbBlock--;
            }
        }
    }
    Common_ShelfCommit((U32)rectW, (U32)rectH);

    Common_UploadPalette();
    Common_UploadSprites();

    if (s_batchVertCount > 0) {
        if (s_currentTypePoly != (U32)GPU_SPRITE_TYPE ||
            s_batchAtlas != (const void *)s_spriteAtlasData ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }
    s_currentTypePoly = (U32)GPU_SPRITE_TYPE;
    s_currentColorPoly = 0;
    s_batchAtlas = (const void *)s_spriteAtlasData;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    u0 = (S32)rect.x + (cx0 - ux0);
    v0 = (S32)rect.y + (cy0 - uy0);
    u1 = (S32)rect.x + (cx1 - ux0 + 1);
    v1 = (S32)rect.y + (cy1 - uy0 + 1);

    if (s_batchVertCount + 6 > BATCH_MAX_VERTS) {
        GpuRenderer_FlushBatch();
    }
    v = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
    v[0].XE = (S16)cx0;
    v[0].YE = (S16)cy0;
    v[0].MapU = (U16)u0;
    v[0].MapV = (U16)v0;
    v[1].XE = (S16)(cx1 + 1);
    v[1].YE = (S16)cy0;
    v[1].MapU = (U16)u1;
    v[1].MapV = (U16)v0;
    v[2].XE = (S16)(cx1 + 1);
    v[2].YE = (S16)(cy1 + 1);
    v[2].MapU = (U16)u1;
    v[2].MapV = (U16)v1;
    v[3].XE = (S16)cx0;
    v[3].YE = (S16)cy0;
    v[3].MapU = (U16)u0;
    v[3].MapV = (U16)v0;
    v[4].XE = (S16)(cx1 + 1);
    v[4].YE = (S16)(cy1 + 1);
    v[4].MapU = (U16)u1;
    v[4].MapV = (U16)v1;
    v[5].XE = (S16)cx0;
    v[5].YE = (S16)(cy1 + 1);
    v[5].MapU = (U16)u0;
    v[5].MapV = (U16)v1;
    {
        U32 k;
        for (k = 0; k < 6; k++) {
            v[k].Light = 0;
            v[k].ZO = 0;
            v[k].RepMask = 0;
        }
    }
    s_batchVertCount += 6;
    s_batchTriCount += 2;

    if (anyPub) {
        ScreenXMin = pubX0;
        ScreenYMin = pubY0;
        ScreenXMax = pubX1;
        ScreenYMax = pubY1;
    }
    Common_PunchSpriteLog(&rect, ux0, uy0, cx0, cy0, cx1, cy1);
    return 1;
}

/* A polygon's own state for a GPU_POLYMODE_PER_VERTEX batch: what Common_BuildDrawParams would make of its type and colour. */
static void Common_PolyState(S32 type, S32 color, U8 *mode, U8 *flags) {
    S32 m, alpha = 0, rowKind = 0;
    if (type <= 1) {
        m = 1;
    } else if (type == 2) {
        m = 1;
        alpha = 1;
    } else if (type == 3) {
        m = 1;
        alpha = 2;
    } else if (type <= 5) {
        m = 2;
    } else if (type <= 7) {
        m = 3;
    } else if (type == POLY_TEXTURE || type == POLY_TEXTURE_INCRUST) {
        m = 4;
    } else if (type == POLY_TEXTURE_Z_FOG) {
        m = 5;
    } else {
        m = 0;
        static S32 sFlatParity = -1; /* (LBA2_GPU_FLAT_PARITY=0: the light-derived row for all, as Common_BuildDrawParams) */
        if (sFlatParity < 0) {
            const char *env = getenv("LBA2_GPU_FLAT_PARITY");
            sFlatParity = (env != NULL && env[0] == '0') ? 0 : 1;
        }
        if (sFlatParity) {
            if (type == POLY_TEXTURE_FLAT || type == POLY_TEXTURE_INCRUST_FLAT) {
                /* (the Z-buffered and NZW fillers' row is base + the colour: Jmp_TextureFlatZBuf, the ground's flat-lit cells) */
                rowKind = (Fill_Flag_ZBuffer || Fill_Flag_NZW) ? 2 : 1;
            } else if (type == POLY_TEXTURE_Z_FLAT || type == POLY_TEXTURE_Z_INCRUST_FLAT) {
                rowKind = 2;
            }
        }
    }
    const S32 chroma = (type >= POLY_TEXTURE && type <= POLY_TEXTURE_Z_FOG && (type & 4)) ? 1 : 0;
    /* The dithered Gouraud types, as the software's fillers dither them: 5 and 7 in every filler bank, the textured 11 and 15 only
       in the plain and fog banks (Z-buffered and NZW take the plain Gouraud texture fillers), 19 and 23 never (Jmp_TextureZGouraud).
       Their rows carry the light's fraction from pixel to pixel, so a slope of light comes out smooth; GL rounded each pixel's light
       to a row and drew hard bands -- the trees, and the ground's darker footprint under a decor (a Citadel planter's, 2026-11-21). */
    const S32 dither = (type == 5 || type == 7 ||
                        ((type == POLY_TEXTURE_DITHER || type == POLY_TEXTURE_INCRUST_DITHER) && !Fill_Flag_ZBuffer && !Fill_Flag_NZW))
                           ? 1 : 0;
    (void)color;
    *mode = (U8)m;
    *flags = (U8)(chroma | (rowKind << 1) | (alpha << 3) | (dither << 6));
}

static void Common_PackVertex(GpuVertex *dst, const Struc_Point *src,
                              U16 repMask) {
    /* XE, YE, MapU, MapV, Light, ZO are the first 12 bytes of both records;
       Pt_W (S32) is engine-side only and never travels. */
    memcpy(dst, src, 12);
    dst->RepMask = repMask;
}

/* GpuVertex.Half of a ground triangle whose texture coordinates are t (U V, three times), in the box they span: with a square corner on
   one of the box's (the ground's own stand a few hundredths of a texel off it), the half that corner's in. 0, the whole box, for any
   other triangle -- a road's, its picture running on over the next cell at an angle -- and for one under a texel wide. */
static U16 Common_GroundHalf(const U16 *t, U16 uMin, U16 vMin, U16 uMax, U16 vMax) {
    const S32 slack = 48; /* 8.8 fixed point: 3/16 of a texel */
    if (uMax - uMin < 256 || vMax - vMin < 256) return 0;
    for (S32 c = 0; c < 3; c++) {
        const U16 *p = t + 2 * c, *a = t + 2 * ((c + 1) % 3), *b = t + 2 * ((c + 2) % 3);
        if ((abs(p[0] - a[0]) <= slack && abs(p[1] - b[1]) <= slack) || (abs(p[0] - b[0]) <= slack && abs(p[1] - a[1]) <= slack)) {
            /* (left out: the corner across from p's) */
            return (U16)(1 + (p[0] - uMin < uMax - p[0] ? 1 : 0) + (p[1] - vMin < vMax - p[1] ? 2 : 0));
        }
    }
    return 0;
}

//──────────────────────────────────────────────────────────────────────────
// Polygon intake. A polygon is handed here by the Fill_Poly intercept; the
// return value tells the caller whether the GPU path took it (TRUE) or it
// must rasterize itself (FALSE = SW fallback).
//──────────────────────────────────────────────────────────────────────────
S32 GpuRenderer_RenderTriangleList(S32 typePoly, S32 colorPoly,
                                   S32 nbPoints, Struc_Point *ptrPoints) {
    if (!s_active || s_forceSoftwarePolys) {
        return 0;
    }

    /* Types 0-7 and 8-24 are handled; anything else falls back to SW. */
    if (typePoly >= 0 && typePoly <= 7) {
        /* SOLID/FLAT/TRANS/TRAME/GOURAUD/DITHER (+_TABLE), all handled. */
    } else if (typePoly < POLY_TEXTURE || typePoly > POLY_TEXTURE_Z_FOG) {
        return 0;
    }

    /* Non-Z-buffered body polys join the FBO only while the engine holds the
       3D pass open around AffScene's object display (GpuRenderer_Begin3DPass):
       there they carry the GEQUAL depth-test and no depth-write that types
       0-15 already resolve to, at the target's render-scaled resolution.
       Outside the pass — menus' spinning models, holomap, credits — they
       rasterize into the Log, which the present composites over the target,
       and ShadeBoxBlk keeps real pixels to darken there. Terrain in the
       target is what exterior bodies depth-test against; interior bodies
       with GpuScene need only the room colour half of the same gate
       (s_fboHasRoom), since front-wall re-blits still land in the Log. */
    if (!Fill_Flag_ZBuffer) {
        if (!Fill_Flag_3DPass || !(s_fboHasTerrain || s_fboHasRoom)) {
            return 0;
        }
    }

    /* NZW animated polys (flowers, water) take the GPU batch only once the
       FBO holds valid scene content — exterior terrain depth, or interior
       room colour under GpuScene — so they depth-test against it; before
       that (menus, modal loops) they follow the SW path. */
    if (Fill_Flag_NZW && !(s_fboHasTerrain || s_fboHasRoom)) {
        return 0;
    }

    if (nbPoints < 3) {
        return 0;
    }
    /* Menu plasma/fire bars reuse POLY_TEXTURE (type 8) with RepMask
       0x3F3F but belong to the 2D overlay, not the 3D FBO. Let the SW
       rasterizer place them. */
    if (typePoly == POLY_TEXTURE && (RepMask & 0xFFFF) == 0x3F3F) {
        return 0;
    }

    /* A textured polygon wound the other way round on the screen is
       taken and drawn as nothing, as the SW fillers draw it: Draw_Triangle
       walks its left edge to the next corner and its right edge to the one
       after, and wound the other way the left edge lies right of the right
       one on every row, so no span is filled. The sky's plane (DrawSky) is
       wound to face down: seen from above it -- Island of the Francos, the
       Mosquibees' and Volcano's tracks, the camera higher than the island's
       Sky_Y -- the SW draws none of it, and drawn here it covered the
       ground. (Types 0-7 are left alone: a body's spheres and lines come
       here as flat polygons wound either way, Fill_Poly_GpuOnly, and a
       body's own polygons are culled by TestVisible before they come.) */
    if (typePoly >= POLY_TEXTURE) {
        S64 twiceArea = 0;
        for (S32 i = 0; i < nbPoints; i++) {
            const Struc_Point *p = &ptrPoints[i];
            const Struc_Point *q = &ptrPoints[i + 1 < nbPoints ? i + 1 : 0];
            twiceArea += (S64)p->Pt_XE * q->Pt_YE - (S64)q->Pt_XE * p->Pt_YE;
        }
        if (twiceArea > 0) {
            return 1;
        }
    }

    /* The texture's page: an object polygon's PtrMap is its page plus the polygon's texture window (AFF_OBJ.CPP's ObjPtrMap +
       offset), so the page is uploaded once and the window travels in the vertices. Anything else samples from PtrMap itself. */
    const U8 *atlasPage = NULL;
    U16 texOffset = 0;
    if (typePoly >= POLY_TEXTURE && PtrMap != NULL) {
        const U8 *map = (const U8 *)PtrMap;
        const U8 *obj = ObjPtrMap;
        if (obj != NULL && map > obj && map < obj + 256 * 256) {
            atlasPage = obj;
            texOffset = (U16)(map - obj);
        } else {
            atlasPage = map;
        }
    }
    /* (TRANS and TRAME blend differently -- Common_BuildDrawParams -- so they don't share a batch) */
    const U8 polyBlend = typePoly == 2 ? 2 : typePoly == 3 ? 1 : 0;
    const S32 atlasSlots = (s_backend->AtlasSlots != NULL && s_backend->TexUpdateAtlasSlot != NULL) ? (S32)s_backend->AtlasSlots() : 0;
    const U8 polyPersp = (typePoly >= POLY_TEXTURE_Z && typePoly <= POLY_TEXTURE_Z_FOG) ? 1 : 0;
    /* (the CLUT row in the vertices -- GpuVertex.ClutRow: a terrain tile's new fog row doesn't end the batch) */
    const S32 rowPerVertex = s_backend->PerVertexClutRow != NULL && s_backend->PerVertexClutRow();
    U16 polyClutRow = 0;
    if (PtrCLUTFog != NULL && PtrCLUTGouraud != NULL) {
        polyClutRow = (U16)(((const U8 *)PtrCLUTGouraud - (const U8 *)PtrCLUTFog) / 256);
    }

    /* Flush on any change that alters GL state: a brick or sprite batch
       before, blending, perspective, the atlas page, the CLUT fog row,
       Z-buffer mode, 3D-pass mode, or the software clip window (the
       backends scissor to it). The polygon's type, colour and texture
       window travel in its vertices (GPU_POLYMODE_PER_VERTEX). SetCLUT
       runs per terrain tile with a different fog distance, so a tile
       boundary must flush or neighbouring tiles would render at the
       wrong brightness. */
    if (s_batchVertCount > 0) {
        if (s_currentTypePoly > POLY_TEXTURE_Z_FOG ||
            s_batchBlend != polyBlend || s_batchPersp != polyPersp ||
            (atlasSlots <= 1 && atlasPage != NULL && s_batchAtlas != (const void *)atlasPage) ||
            (!rowPerVertex && s_batchCLUTGouraud != (const void *)PtrCLUTGouraud) ||
            s_batchZBuffer != Fill_Flag_ZBuffer ||
            s_batchNZW != Fill_Flag_NZW ||
            s_batch3DPass != Fill_Flag_3DPass ||
            s_batchClipX0 != ClipXMin || s_batchClipY0 != ClipYMin ||
            s_batchClipX1 != ClipXMax || s_batchClipY1 != ClipYMax) {
            GpuRenderer_FlushBatch();
        }
    }

    /* Capture state at batch start. */
    s_currentTypePoly = (U32)typePoly;
    s_currentColorPoly = (U32)colorPoly;
    s_batchBlend = polyBlend;
    s_batchPersp = polyPersp;
    if (atlasPage != NULL) {
        s_batchAtlas = (const void *)atlasPage;
    }
    s_batchCLUTGouraud = (const void *)PtrCLUTGouraud;
    s_batchZBuffer = Fill_Flag_ZBuffer;
    s_batchNZW = Fill_Flag_NZW;
    s_batch3DPass = Fill_Flag_3DPass;
    s_batchClipX0 = ClipXMin;
    s_batchClipY0 = ClipYMin;
    s_batchClipX1 = ClipXMax;
    s_batchClipY1 = ClipYMax;

    /* CLUT base row: SetCLUT(fog) per terrain tile sets PtrCLUTGouraud
       within PtrCLUTFog; the batch captured on a CLUT change keeps the row
       it started with so per-tile fog brightness stays consistent. */
    s_batchCLUTBaseRow = 0.0f;
    if (PtrCLUTFog != NULL && PtrCLUTGouraud != NULL) {
        s_batchCLUTBaseRow = (float)(((const U8 *)PtrCLUTGouraud -
                                      (const U8 *)PtrCLUTFog) /
                                     256);
    }

    /* Fog-smooth constants: SetFog runs once per scene load, stable across
       the whole batch. */
    s_batchScaledFogNear = (float)Fill_ScaledFogNear;
    s_batchFogRowScale = (float)((double)Fill_Fog_Factor / 65536.0);

    /* Textures. CLUT and palette upload every batch (fog table and palette
       mutate in place); the atlas only when its page changed. */
    Common_UploadCLUT();
    U8 atlasSlot = 0;
    if (atlasPage != NULL) {
        if (atlasSlots > 1) {
            atlasSlot = Common_AtlasSlot(atlasPage, atlasSlots); /* (an upload into a slot flushes the batch first) */
        } else {
            Common_UploadAtlas(atlasPage);
        }
    }
    Common_UploadPalette();

    /* Fan the polygon into the batch. The repeat mask travels per-vertex so
       a flush mid-batch does not smear one poly's mask over another. */
    const U16 polyRepMask = (U16)(RepMask & 0xFFFF);
    U8 polyMode, polyFlags;
    Common_PolyState(typePoly, colorPoly, &polyMode, &polyFlags);
    /* The fog fillers' palette row (Fill_Flag_Fog: exterior bodies, decors, the terrain's objects): the solid, flat and trame types
       take their colour through the current CLUT row -- Fill_Logical_Palette, PalLevel + 16 * the fog level (Jmp_SolidFog,
       Jmp_TrameFog and their Z-buffered and NZW kin) -- and the Gouraud types each pixel's (Filler_GouraudFog, Filler_DitherFog). GL drew
       the palette's own colours: the storm's darker Citadel came out bright in its flat and Gouraud parts (a white banner, the
       kerbs, Twinsen's shirt) and far bodies stood unfogged. The flat ones' colour is looked up here; the Gouraud ones carry the row in
       their texture window, unused by them, and flag bit 5 (the shader looks each pixel up); so do the texel-is-index ones (types 8
       and 12, Filler_TextureFog), in their light, which they have no use for. */
    U8 polyFlat = (U8)(colorPoly & 0xFF);
    U16 polyTexOffset = texOffset;
    S32 polyLightRow = -1;
    if (Fill_Flag_Fog && PtrTruePal != NULL && PtrCLUTFog != NULL) {
        const U16 truePalRow = (U16)(((const U8 *)PtrTruePal - (const U8 *)PtrCLUTFog) >> 8);
        // (a body's polygon across fog bands -- Fill_FogPerPixel, AFF_OBJ.CPP ObjFogPolygon: the software fogs it pixel by pixel by its
        // depth and sets no row for it, so PtrTruePal was still the polygon before's, and GL drew the whole polygon in that one's band --
        // a long decor's faces fogged in patches. Its palette row alone, marked 0x100, with flag bit 5: the shader adds each pixel's band
        // from its depth, as POLY.CPP's Fill_FogBandOf has it)
        if (Fill_FogPerPixel && (typePoly == 0 || typePoly == 1 || typePoly == POLY_TEXTURE || typePoly == POLY_TEXTURE_INCRUST)) {
            const U16 marked = (U16)(0x100 | (truePalRow & 0x0F));
            polyFlags |= 0x20;
            if (typePoly <= 1) polyTexOffset = marked;
            else polyLightRow = marked;
        } else if (typePoly == 0 || typePoly == 1 || typePoly == 3) {
            polyFlat = Fill_Logical_Palette[polyFlat];
        } else if (typePoly == 4 || typePoly == 5) {
            polyFlags |= 0x20;
            polyTexOffset = truePalRow;
        } else if (typePoly == POLY_TEXTURE || typePoly == POLY_TEXTURE_INCRUST || typePoly == POLY_TEXTURE_Z || typePoly == POLY_TEXTURE_Z_INCRUST) {
            // (16 and 20 too, the perspective ones: the fog banks' Filler_TextureZFog / Filler_TextureZFogZBuf write each texel through
            // Fill_Logical_Palette as 8 and 12's do -- GL drew them as a lit texture, row 0 from their light of 0, the darkest: the
            // Citadel shops' door windows' glass navy where the software has the scene's own teal, the user, 2026-11-30: "The background
            // colour of the shop doors on Citadel island is changing colour noticably at the top as Twinsen moves". Drawn now as the
            // texel-is-index ones are, through the current row.)
            if (typePoly == POLY_TEXTURE_Z || typePoly == POLY_TEXTURE_Z_INCRUST) polyMode = 4;
            polyFlags |= 0x20;
            polyLightRow = truePalRow;
        }
    }
    /* The dithered types' corners have their light kept from row 1 to just under 14, as the software's fillers keep it
       (Calc_DitherXSlopeFPU, Calc_TextureDitherXSlopeFPU, in every filler bank). From a corner at 0 the dither drew the row under the
       ramp's darkest too: a face of colour 0x2F, its ramp from 0x30, came out dotted with 0x2F, the ramp before's brightest. */
    const S32 saturateLight = typePoly == 5 || typePoly == 7 || typePoly == POLY_TEXTURE_DITHER || typePoly == POLY_TEXTURE_INCRUST_DITHER;
    // (the polygon's texture coordinates' box: the bilinear filter keeps to it -- GpuVertex.UMin. A ground triangle's is the triangle's
    // own, whole where the camera's near plane cut it, and the half of the box it fills with it)
    U16 uMin = 0xFFFF, vMin = 0xFFFF, uMax = 0, vMax = 0, half = 0;
    const U16 *ground = (typePoly >= POLY_TEXTURE && typePoly <= POLY_TEXTURE_Z_FOG) ? Fill_GroundTex : NULL;
    for (S32 i = 0; i < (ground != NULL ? 3 : nbPoints); i++) {
        const U16 u = ground != NULL ? ground[2 * i] : (U16)ptrPoints[i].Pt_MapU;
        const U16 v = ground != NULL ? ground[2 * i + 1] : (U16)ptrPoints[i].Pt_MapV;
        if (u < uMin) uMin = u;
        if (u > uMax) uMax = u;
        if (v < vMin) vMin = v;
        if (v > vMax) vMax = v;
    }
    if (ground != NULL) half = Common_GroundHalf(ground, uMin, vMin, uMax, vMax);
    for (S32 i = 1; i < nbPoints - 1; i++) {
        if (s_batchVertCount + 3 > BATCH_MAX_VERTS) {
            GpuRenderer_FlushBatch();
        }
        GpuVertex *dst = (GpuVertex *)(s_batchVerts + s_batchVertCount * sizeof(GpuVertex));
        Common_PackVertex(dst + 0, &ptrPoints[0], polyRepMask);
        Common_PackVertex(dst + 1, &ptrPoints[i], polyRepMask);
        Common_PackVertex(dst + 2, &ptrPoints[i + 1], polyRepMask);
        for (S32 k = 0; k < 3; k++) {
            dst[k].TexOffset = polyTexOffset;
            if (polyLightRow >= 0) {
                dst[k].Light = (U16)polyLightRow;
            } else if (saturateLight) {
                dst[k].Light = dst[k].Light < 256 ? 256 : dst[k].Light >= 14 * 256 ? 14 * 256 - 1 : dst[k].Light;
            }
            dst[k].Mode = (U8)(polyMode | (Fill_Flag_OnPixels ? GPU_MODE_ON_PIXELS : 0));
            dst[k].Flat = polyFlat;
            dst[k].Flags = polyFlags;
            dst[k].Slot = (U8)(atlasSlot | (Fill_CutHere ? 0x80 : 0)); // (bit 7: the cut-away's -- POLY.H Fill_CutHere)
            dst[k].UMin = uMin; dst[k].VMin = vMin; dst[k].UMax = uMax; dst[k].VMax = vMax;
            dst[k].Half = half;
            dst[k].ClutRow = polyClutRow;
        }
        s_batchVertCount += 3;
        s_batchTriCount++;
    }

    return 1; /* handled */
}

//──────────────────────────────────────────────────────────────────────────
// Frame control
//──────────────────────────────────────────────────────────────────────────
void GpuRenderer_BeginFrame(void) {
    /* Read the texture filter once per frame so a mid-frame FlushBatch uses
       the correct bilinear/nearest mode for every batch. */
    s_bilinearCLUT = DisplayTexFilter;
    Common_UploadsNextFrame();
}

void GpuRenderer_SetSceneClearIndex(U8 index) {
    s_sceneClearIndex = index;
}

void GpuRenderer_SetSceneInterior(S32 interior) {
    interior = interior ? 1 : 0;
    if (s_sceneInterior == interior) {
        return;
    }
    /* Mid-batch param resolution would flip brick/body depth rules; land
       anything already enqueued under the old mark first. */
    if (s_active) {
        GpuRenderer_FlushBatch();
    }
    s_sceneInterior = interior;
}

S32 GpuRenderer_IsSceneInterior(void) {
    /* GpuScene is sticky in SetSceneInterior even with the flag off, so the
       query has to re-check it: the Screen-plate / clear-not-restore rule is
       only true when the room is actually batched into the FBO. A bank that
       doesn't fit the brick page has the room drawn into the Log, which that
       rule's clears would wipe. */
    return (s_active && GpuScene && s_sceneInterior && !s_brickPackFailed) ? TRUE : FALSE;
}

void GpuRenderer_SetSoftwarePolys(S32 enabled) {
    s_forceSoftwarePolys = enabled ? 1 : 0;
}

S32 GpuRenderer_GetSoftwarePolys(void) {
    return s_forceSoftwarePolys;
}

void GpuRenderer_ClearFBO(void) {
    if (!s_active) {
        return;
    }
    /* Land anything batched since the last present (a camera-cut restart
       re-enters here mid-frame) so the clear wipes it: flushing after the
       clear would draw that stale batch over the fresh target. */
    GpuRenderer_FlushBatch();
    {
        /* Software Cls fills with a palette index; the FBO clear must show
           the same RGB so sky gaps under the horizon match ClsTerrainZBuf. */
        const U32 *lut = GL_GetPaletteLUT();
        U32 rgb = 0;
        if (lut != NULL) {
            rgb = lut[s_sceneClearIndex] & 0x00FFFFFF;
        }
        /* (the top byte the clear's palette index -- the target's alpha: outdoors FogCoul, as the software Cls fills Log; the
           original game's outdoor scenes start in a fade from black, so the sky was cleared black and a restore or a fade's
           recolouring by index 0 kept it so, 2026-11-28) */
        rgb |= (U32)s_sceneClearIndex << 24;
        s_backend->TargetBindClear(rgb);
    }
    /* The FBO now holds valid terrain depth for the rest of the frame (and
       stays valid across frames on no-terrain frames — ClearFBO runs at the
       start of the terrain pass only). The clear also wipes room colour, so
       the interior intake half drops until the next brick quad lands. */
    s_fboHasTerrain = 1;
    s_fboHasRoom = 0;
}

void GpuRenderer_SetOverlayOpaqueRect(S32 x0, S32 y0, S32 x1, S32 y1) {
    s_overlayOpaqueX0 = x0;
    s_overlayOpaqueY0 = y0;
    s_overlayOpaqueX1 = x1;
    s_overlayOpaqueY1 = y1;
}

void GpuRenderer_GetOverlayOpaqueRect(S32 *x0, S32 *y0, S32 *x1, S32 *y1) {
    *x0 = s_overlayOpaqueX0;
    *y0 = s_overlayOpaqueY0;
    *x1 = s_overlayOpaqueX1;
    *y1 = s_overlayOpaqueY1;
}

S32 GpuRenderer_IsOverlayOpaque(void) {
    /* Same test the present shader runs on uOpaqueRect. */
    return s_overlayOpaqueX1 > s_overlayOpaqueX0 &&
           s_overlayOpaqueY1 > s_overlayOpaqueY0;
}

S32 GpuRenderer_InOverlayOpaque(S32 x, S32 y) {
    /* The present shader's own test for one pixel (x1, y1 exclusive). */
    return GpuRenderer_IsOverlayOpaque() && x >= s_overlayOpaqueX0 && x < s_overlayOpaqueX1 &&
           y >= s_overlayOpaqueY0 && y < s_overlayOpaqueY1;
}

/* Overlay upload rect state (GPUPRESENT_DIRTY.H): last frame's nonzero
   bounds and the surface size they belong to. A size the plan has not seen
   is what drops the history. */
static GpuPresentRect s_presentDirtyPrev = {0, 0, 0, 0};
static U32 s_presentDirtyW = 0;
static U32 s_presentDirtyH = 0;

void GpuRenderer_Present(const void *pixels, U32 pitch, U32 width,
                         U32 height, S32 filterLinear, S32 indexed) {
    Common_UploadsNextFrame();
    if (!s_active || pixels == NULL) {
        return;
    }

    /* The overlay sampler filter is the player's Bilinear toggle, the same
       DisplayTexFilter the CLUT sampling reads at BeginFrame — not the seam's
       filterLinear argument, whose only caller passes FALSE (the svg layer
       must not reference renderer-owned state). Bilinear here smooths the Log
       layer — bodies, sprites, HUD — wherever the present scales it. R8's
       bilinear is four index taps + four LUT lookups + mix, so it averages
       the resolved colours rather than the index values and matches hardware
       bilinear on the converted ARGB. */
    filterLinear = DisplayTexFilter;

    /* Flush any 3D geometry batched during the frame into the offscreen
       target before the composite reads it. */
    GpuRenderer_FlushBatch();

    /* The R8 path resolves colour in the present shader through the palette
       LUT, so the upload must see this frame's palette — batch draws update
       it mid-frame, a pure-2D frame might not have run one. The ARGB path
       already baked colour in with paletteLUT on the CPU. */
    if (indexed) {
        Common_UploadPalette();
    }

    /* Modal full-2D UI region is a shader uniform, not a CPU patch: the
       software present's opaque-black-on-alpha-0 rule applies per sampled
       texel for both the ARGB and R8 uploads, so neither staging buffer is
       rewritten before upload. */
    const S32 ox0 = s_overlayOpaqueX0;
    const S32 oy0 = s_overlayOpaqueY0;
    const S32 ox1 = s_overlayOpaqueX1;
    const S32 oy1 = s_overlayOpaqueY1;

    /* The 2D overlay (Log buffer: ARGB staging, or raw indices on R8) is the
       topmost layer. Under GpuScene the indexed upload shrinks to the region
       the Log carries: this frame's nonzero bounds unioned last frame's, so
       content that vanished is rewritten with this frame's zeros instead of
       ghosting on screen (GPUPRESENT_DIRTY.H). The ARGB staging uploads
       whole — the pre-present callbacks write into it outside anything the
       Log shows — as does every frame while the flag is off. A size the
       plan has not seen drops the history; the backend recreated its
       texture for the new size and uploads everything anyway. */
    GpuPresentRect uploadRect;
    if (indexed && GpuScene) {
        GpuPresentRect bounds;
        GpuPresentRect remember;
        const S32 sizeChanged =
            (s_presentDirtyW != width || s_presentDirtyH != height);

        GpuPresent_DirtyBounds((const U8 *)pixels, pitch, width, height,
                               &bounds);
        GpuPresent_PlanUpload(&bounds, &s_presentDirtyPrev, sizeChanged,
                              &uploadRect, &remember);
        s_presentDirtyPrev = remember;
        s_presentDirtyW = width;
        s_presentDirtyH = height;
    } else {
        GpuPresent_RectFull(&uploadRect, (S32)width, (S32)height);
    }
    s_backend->TexUpdatePresent(pixels, pitch, width, height, uploadRect.x,
                                uploadRect.y, uploadRect.w, uploadRect.h,
                                filterLinear, indexed);

    /* ClearBackbuffer: window-level clear + letterbox viewport setup.
       DrawPresentQuad: 0 = offscreen colour into the window, then
       1 = the 2D overlay on top. The backend presents inside the last
       call (swap / submit). */
    /* (the target's picture under a palette changed since it was drawn -- a fade: the present moves each pixel by its index's
       change, SetSceneDrawnPalette; this frame's palette uploaded for it whichever path the overlay takes) */
    if (s_backend->SetSceneDrawnPalette != NULL) {
        Common_UploadPalette();
        const U32 *lut = GL_GetPaletteLUT();
        const S32 changed = s_drawnPaletteValid && lut != NULL && memcmp(lut, s_drawnPalette, sizeof(s_drawnPalette)) != 0;
        s_backend->SetSceneDrawnPalette(changed ? (const void *)s_drawnPalette : NULL);    }

    s_backend->ClearBackbuffer();
    s_backend->DrawPresentQuad(0, filterLinear, 0, 0, 0, 0);
    s_backend->DrawPresentQuad(1, filterLinear, ox0, oy0, ox1, oy1);
}

// Refills PtrZBuffer from the GPU depth target (converted to the engine's aZ
// space) so the object pass's ZBufBoxOverWrite2 tests against the terrain the
// GPU drew. A backend without depth readback leaves the software Z-buffer.
//──────────────────────────────────────────────────────────────────────────
void GpuRenderer_ReadbackDepthBuffer(void) {
    if (!s_active || PtrZBuffer == NULL) {
        return;
    }

    /* Flush pending geometry so the target holds the latest depth. */
    GpuRenderer_FlushBatch();

    const U32 fboW = s_backend->TargetWidth();
    const U32 fboH = s_backend->TargetHeight();
    if (fboW == 0 || fboH == 0) {
        return;
    }

    // (a target larger than the engine's picture -- render quality 2 or 4: each block's nearest sample on the GPU, the engine's size
    // read back -- the backend's TargetReadDepthDown; else the whole target, shrunk below)

    if ((fboW != s_resX || fboH != s_resY) && s_backend->TargetReadDepthDown != NULL) {
        static U16 *s_downBuf = NULL;
        static U32 s_downSize = 0;
        if (s_downSize < s_resX * s_resY) {
            free(s_downBuf);
            s_downBuf = (U16 *)malloc((size_t)s_resX * s_resY * sizeof(U16));
            s_downSize = s_downBuf ? s_resX * s_resY : 0;
        }
        if (s_downBuf != NULL && s_backend->TargetReadDepthDown(s_downBuf, s_resX, s_resY)) {
            for (U32 sy = 0; sy < s_resY; sy++) {
                const U16 *srcRow = s_downBuf + (s_resY - 1 - sy) * s_resX;
                U16 *dstRow = PtrZBuffer + sy * s_resX;
                for (U32 sx = 0; sx < s_resX; sx++) dstRow[sx] = (U16)(65535u - srcRow[sx]);
            }
            return;
        }
    }

    const U32 totalPixels = fboW * fboH;
    static U16 *s_depthBuf = NULL;
    static U32 s_depthBufSize = 0;
    if (s_depthBufSize < totalPixels) {
        free(s_depthBuf);
        s_depthBuf = (U16 *)malloc(totalPixels * sizeof(U16));
        s_depthBufSize = s_depthBuf ? totalPixels : 0;
    }
    if (s_depthBuf == NULL) {
        return;
    }

    if (!s_backend->TargetReadDepth(s_depthBuf, fboW, fboH)) {
        return; /* backend without depth readback: software Z-buffer stays */
    }

    const U32 scrW = s_resX;
    const U32 scrH = s_resY;

    /* The GL vertex shader outputs Z = 1.0 - 2*aZ/65535; the viewport
       transform stores depth = 1 - aZ/65535, read back as 16 bits:
       gl_depth_16 = 65535 - aZ. Inverse: aZ = 65535 - gl_depth_16.
       Cleared depth 0 maps to aZ 65535, as large as any value, so
       ZBufBoxOverWrite2 always keeps shadows there. */
    if (fboW == scrW && fboH == scrH) {
        for (U32 sy = 0; sy < scrH; sy++) {
            const U16 *srcRow = s_depthBuf + (scrH - 1 - sy) * scrW;
            U16 *dstRow = PtrZBuffer + sy * scrW;
            for (U32 sx = 0; sx < scrW; sx++) {
                U32 glDepth = srcRow[sx];
                dstRow[sx] = (U16)(65535u - glDepth);
            }
        }
    } else {
        /* SSAA: downsample, keeping the closest (minimum aZ) sample per
           screen-pixel block. */
        const U32 scaleX = fboW / scrW;
        const U32 scaleY = fboH / scrH;
        for (U32 sy = 0; sy < scrH; sy++) {
            U16 *dstRow = PtrZBuffer + sy * scrW;
            for (U32 sx = 0; sx < scrW; sx++) {
                U16 minAZ = 0xFFFF;
                const U32 fx0 = sx * scaleX;
                const U32 fy0 = (fboH - 1 - sy * scaleY) - scaleY + 1;
                for (U32 fy = fy0; fy < fy0 + scaleY; fy++) {
                    const U16 *srcRow = s_depthBuf + fy * fboW;
                    for (U32 fx = fx0; fx < fx0 + scaleX; fx++) {
                        U32 glDepth = srcRow[fx];
                        U16 az = (U16)(65535u - glDepth);
                        if (az < minAZ) {
                            minAZ = az;
                        }
                    }
                }
                dstRow[sx] = minAZ;
            }
        }
    }
}

//──────────────────────────────────────────────────────────────────────────
// Colour readback of the offscreen target into a top-down 0x00RRGGBB buffer
// (see GpuRenderer_ReadbackPresented in GPU/GPURENDERER.H). Used by --screenshot
// so a GPU run captures the 3D the player sees, not only the Log overlay.
// `index` (may be NULL): each pixel's palette index as the target keeps it in
// its alpha (TargetReadColor's top byte), 0 where the backend keeps none.
//──────────────────────────────────────────────────────────────────────────
static S32 Common_ReadbackPresented(void *rgb, U8 *index, U32 width, U32 height);
S32 GpuRenderer_ReadbackPresented(void *rgb, U32 width, U32 height) {
    return Common_ReadbackPresented(rgb, NULL, width, height);
}
S32 GpuRenderer_ReadbackPresentedIndexed(void *rgb, U8 *index, U32 width, U32 height) {
    return Common_ReadbackPresented(rgb, index, width, height);
}
static S32 Common_ReadbackPresented(void *rgb, U8 *index, U32 width, U32 height) {
    if (!s_active || rgb == NULL || width == 0 || height == 0) {
        return FALSE;
    }

    GpuRenderer_FlushBatch();

    const U32 fboW = s_backend->TargetWidth();
    const U32 fboH = s_backend->TargetHeight();
    if (fboW == 0 || fboH == 0) {
        return FALSE;
    }

    const U32 totalPixels = fboW * fboH;
    static U32 *s_colorBuf = NULL;
    static U32 s_colorBufSize = 0;
    if (s_colorBufSize < totalPixels) {
        free(s_colorBuf);
        s_colorBuf = (U32 *)malloc(totalPixels * sizeof(U32));
        s_colorBufSize = s_colorBuf ? totalPixels : 0;
    }
    if (s_colorBuf == NULL) {
        return FALSE;
    }

    if (!s_backend->TargetReadColor(s_colorBuf, fboW, fboH)) {
        return FALSE;
    }

    /* (a palette changed since the target was drawn -- a fade: the colours as the present shows them, each pixel moved by its
       index's change between the two palettes, SetSceneDrawnPalette; a screenshot or a recording taken mid-fade had the target as
       drawn) */
    {
        const U32 *lutNow = GL_GetPaletteLUT();
        if (s_backend->SetSceneDrawnPalette != NULL && s_drawnPaletteValid && lutNow != NULL &&
            memcmp(lutNow, s_drawnPalette, sizeof(s_drawnPalette)) != 0) {
            for (U32 i = 0; i < totalPixels; i++) {
                const U32 p = s_colorBuf[i];
                const U32 now = lutNow[p >> 24], was = s_drawnPalette[p >> 24];
                U32 out = p & 0xFF000000u;
                for (S32 sh = 0; sh <= 16; sh += 8) {
                    S32 c = (S32)((p >> sh) & 0xFF) + (S32)((now >> sh) & 0xFF) - (S32)((was >> sh) & 0xFF);
                    c = c < 0 ? 0 : (c > 255 ? 255 : c);
                    out |= (U32)c << sh;
                }
                s_colorBuf[i] = out;
            }
        }
    }

    U32 *dst = (U32 *)rgb;
    if (fboW == width && fboH == height) {
        /* Backend rows are bottom-up; flip to top-down. */
        for (U32 sy = 0; sy < height; sy++) {
            const U32 *srcRow = s_colorBuf + (fboH - 1 - sy) * fboW;
            U32 *dstRow = dst + sy * width;
            for (U32 sx = 0; sx < width; sx++) {
                dstRow[sx] = srcRow[sx] & 0x00FFFFFFu;
            }
            if (index != NULL) {
                U8 *idxRow = index + sy * width;
                for (U32 sx = 0; sx < width; sx++) {
                    idxRow[sx] = (U8)(srcRow[sx] >> 24);
                }
            }
        }
    } else {
        /* SSAA: box-downsample each screen-pixel block (matches the present
           path's linear filter closely enough for harness comparison). */
        const U32 scaleX = fboW / width;
        const U32 scaleY = fboH / height;
        if (scaleX == 0 || scaleY == 0) {
            return FALSE;
        }
        for (U32 sy = 0; sy < height; sy++) {
            U32 *dstRow = dst + sy * width;
            /* Bottom-up source row block for this top-down screen row. */
            const U32 fyBase = (fboH - 1 - sy * scaleY) - scaleY + 1;
            for (U32 sx = 0; sx < width; sx++) {
                U32 r = 0, g = 0, b = 0, n = 0;
                const U32 fx0 = sx * scaleX;
                for (U32 fy = fyBase; fy < fyBase + scaleY; fy++) {
                    const U32 *srcRow = s_colorBuf + fy * fboW;
                    for (U32 fx = fx0; fx < fx0 + scaleX; fx++) {
                        const U32 p = srcRow[fx];
                        r += (p >> 16) & 0xFF;
                        g += (p >> 8) & 0xFF;
                        b += p & 0xFF;
                        n++;
                    }
                }
                if (n == 0) {
                    n = 1;
                }
                dstRow[sx] = ((r / n) << 16) | ((g / n) << 8) | (b / n);
                if (index != NULL) {
                    /* (the block's top-left sample's: one drawn pixel's index, not an average of several) */
                    index[sy * width + sx] = (U8)(s_colorBuf[(fyBase + scaleY - 1) * fboW + fx0] >> 24);
                }
            }
        }
    }
    return TRUE;
}

//──────────────────────────────────────────────────────────────────────────
// Terrain snapshot/restore (see GpuRenderer_SnapshotTerrain in
// GPU/GPURENDERER.H). End of the exterior terrain pass: the common layer pins
// a copy of the target it just drew so a later AFF_OBJETS frame can scrub the
// shadow/body paint the paused target would otherwise smear. Restore repaints
// that terrain before the batch queued ahead of it, so this frame's animated
// polys land on top of the scrubbed terrain exactly as BoxClean +
// DrawAnimatedPolys do on Log.
//──────────────────────────────────────────────────────────────────────────
/* (the palette the stored terrain was drawn with: a restore under another -- a fade -- recolours it, RestoreTerrain) */
static U32 s_terrainPalette[256];
static S32 s_terrainPaletteValid = 0;

void GpuRenderer_SnapshotTerrain(void) {
    if (!s_active) {
        return;
    }
    /* Land the terrain tiles still in the batch so the target holds the whole
       pass before it is copied. */
    GpuRenderer_FlushBatch();
    s_terrainValid = s_backend->TargetSnapshotTerrain() ? 1 : 0;
    s_terrainPaletteValid = s_paletteUploadedValid;
    if (s_paletteUploadedValid) {
        memcpy(s_terrainPalette, s_uploadedPalette, sizeof(s_terrainPalette));
    }
}

void GpuRenderer_RestoreTerrain(void) {
    if (!s_active || !s_terrainValid) {
        return;
    }
    /* Composite the stored terrain first, then land whatever the AFF_OBJETS
       head already queued (that frame's animated polys): the FLUSH comes after
       so those polys draw over the scrubbed terrain, not under it.
       In this frame's palette: outdoors with a still camera (the game's classic camera) the terrain is drawn once, as the scene
       starts -- its fade from black has the palette black then -- and every later frame repaints that copy; as drawn, the original
       game's outdoor scenes stayed black on OpenGL, the actors alone in colour (LBRA's camera draws the ground again every frame:
       the comparison against the original game, 2026-11-28). Recoloured, each pixel by its index's change since. */
    Common_UploadPalette();
    if (s_backend->TargetRestoreTerrainFrom != NULL && s_terrainPaletteValid && s_paletteUploadedValid &&
        memcmp(s_terrainPalette, s_uploadedPalette, sizeof(s_terrainPalette)) != 0) {
        s_backend->TargetRestoreTerrainFrom(s_terrainPalette);
    } else {
        s_backend->TargetRestoreTerrain();
    }
    GpuRenderer_FlushBatch();
}

//──────────────────────────────────────────────────────────────────────────
// Lifecycle
//──────────────────────────────────────────────────────────────────────────
/* The render target at the quality asked for, or the highest one under it the GPU can make: a target too large for it (a high render
   quality in a large window: quality 4 in full screen at 1920x1080 is 7680x4320) failed to be made, and the frames went on with none
   -- a black picture, or worse, a player's GL crash at quality 4 (LBRA #33). Quality kept at the one made, said in the log.
   FALSE when not even 1x can be made: Init fails then, and a new size or quality stops the renderer (Common_NoTarget). */
static S32 Common_TargetCreateFit(const GpuRendererBackend *be, U32 w, U32 h) {
    /* (LBA2_GPU_TARGET_LIMIT=<pixels>: a GPU that can make nothing larger -- the fallback's test) */
    static double s_limit = -1;
    if (s_limit < 0) {
        const char *e = getenv("LBA2_GPU_TARGET_LIMIT");
        s_limit = e ? atof(e) : 0;
    }
    for (U32 q = s_renderQuality ? s_renderQuality : 1; q >= 1; q = q == 4 ? 2 : q - 1) {
        if (s_limit > 0 && (double)w * q * h * q > s_limit) continue;
        if (be->TargetCreate(w * q, h * q)) {
            if (q != s_renderQuality) {
                Log_Warn("[GPU] the render target at quality %u (%ux%u) couldn't be made: quality %u (%ux%u)", s_renderQuality,
                         w * s_renderQuality, h * s_renderQuality, q, w * q, h * q);
                s_renderQuality = q;
            }
            return TRUE;
        }
        be->TargetDestroy();
    }
    return FALSE;
}

S32 GpuRenderer_Init(GpuRendererBackendId backend, U32 resX, U32 resY) {
    /* NONE is the software rasterizer, which this layer never runs. */
    if (backend == GPU_RENDERER_BACKEND_NONE ||
        backend >= GPU_RENDERER_BACKEND_COUNT) {
        return FALSE;
    }

    if (s_active) {
        GpuRenderer_Shutdown();
    }

    const GpuRendererBackend *be = Common_TableLookup(backend);
    if (be == NULL) {
        Log_Warn("[GPU] backend %d not built into this binary", (int)backend);
        return FALSE;
    }

    if (!be->CreateContext(resX, resY)) {
        Log_Warn("[GPU] backend '%s' CreateContext failed", be->identifier);
        return FALSE;
    }

    s_backend = be;
    s_backendId = backend;
    s_resX = resX;
    s_resY = resY;
    s_renderQuality = 1;
    Common_UpdateScreenScale();
    s_active = 1;
    s_fboHasTerrain = 0;
    s_fboHasRoom = 0;
    s_sceneInterior = 0;
    s_forceSoftwarePolys = 0;
    /* Context recreate: the backend's brick/sprite textures are gone. */
    s_uploadedBrickAtlas = NULL;
    s_uploadedSpriteAtlas = NULL;
    s_spriteAtlasDirty = 1;
    GpuPresent_RectEmpty(&s_presentDirtyPrev);
    s_presentDirtyW = 0;
    s_presentDirtyH = 0;

    if (!Common_TargetCreateFit(be, resX, resY)) {
        Log_Warn("[GPU] backend '%s' TargetCreate failed", be->identifier);
        GpuRenderer_Shutdown();
        return FALSE;
    }

    /* Wire the engine seams to this renderer once the backend is live. The
       present seam (SDL.CPP) and the polygon fill seam (POLY.CPP) stay NULL
       on the software path, which the ASM equivalence tests link without any
       GPU dependency — GpuRenderer_Init is what the tests never reach. */
    SetGpuPresentHooks(GpuRenderer_Present, GpuRenderer_IsActive);
    Fill_Poly_SetHook(GpuRenderer_RenderTriangleList);
    Fill_Poly_Set3DPass(0);

    /* Registers the pacing setter and replays the value chosen before init
       (the config reaches Window_SetVSync before the renderer exists). */
    SetGpuVSyncHook(GpuRenderer_SetVSync);

    Log_Info("[GPU] renderer active: %s (%ux%u)", be->identifier, resX, resY);
    return TRUE;
}

void GpuRenderer_Shutdown(void) {
    if (!s_active) {
        return;
    }

    /* Drop the seams first so a torn-down renderer never drives a frame. */
    SetGpuPresentHooks(NULL, NULL);
    SetGpuVSyncHook(NULL);
    Fill_Poly_SetHook(NULL);
    Fill_Poly_Set3DPass(0);

    s_backend->TargetDestroy();
    s_backend->DestroyContext();
    s_backend = NULL;
    s_backendId = GPU_RENDERER_BACKEND_NONE;
    s_active = 0;
    s_fboHasTerrain = 0;
    s_fboHasRoom = 0;
    s_sceneInterior = 0;
    s_terrainValid = 0;
    s_batchVertCount = 0;
    s_batchTriCount = 0;
    s_batchCLUTBaseRow = 0.0f;
    s_batchScaledFogNear = 0.0f;
    s_batchFogRowScale = 0.0f;
    s_batchCLUTGouraud = NULL;
    s_batchZBuffer = 0;
    s_batchNZW = 0;
    s_batch3DPass = 0;
    s_uploadedAtlas = NULL;
    s_uploadedBrickAtlas = NULL;
    s_uploadedSpriteAtlas = NULL;
    s_spriteAtlasDirty = 1;
    memset(s_slotPage, 0, sizeof s_slotPage); /* (the backend's textures go with it) */
    Common_UploadsNextFrame();
    s_uploadedCLUT = NULL;
    s_paletteUploadedValid = 0;
    GpuPresent_RectEmpty(&s_presentDirtyPrev);
    s_presentDirtyW = 0;
    s_presentDirtyH = 0;
    s_batchClipX0 = 0;
    s_batchClipY0 = 0;
    s_batchClipX1 = 0;
    s_batchClipY1 = 0;
    /* The packed page is CPU-side and survives a context recreate only if
       re-uploaded; drop the upload marker so Init re-sends it. The pack
        itself stays valid — the bank did not change. */
    s_resX = 0;
    s_resY = 0;
}

/* No target at any quality: the renderer stops, as a failed Init's does (frames drawn into none came out black). The caller sees it
   inactive (GpuRenderer_IsActive) and gives the window back to the software (RENDER_SWITCH.CPP Renderer_StillOn): it has to be made
   again, and this layer doesn't know its size. */
static void Common_NoTarget(void) {
    Log_Error("[GPU] no %ux%u target: the renderer stops, software draws", s_resX, s_resY);
    GpuRenderer_Shutdown();
}

void GpuRenderer_Resize(U32 resX, U32 resY) {
    if (!s_active) {
        return;
    }

    s_resX = resX;
    s_resY = resY;
    Common_UpdateScreenScale();

    /* A different present size invalidates whatever terrain depth the target
       held, and the terrain target is recreated alongside. */
    s_fboHasTerrain = 0;
    s_fboHasRoom = 0;
    s_terrainValid = 0;

    s_backend->TargetDestroy();
    if (!Common_TargetCreateFit(s_backend, resX, resY)) {
        Common_NoTarget();
    }
}

void GpuRenderer_SetRenderQuality(U32 quality) {
    if (quality == 0) {
        quality = 1;
    }
    /* The tiers are 1x, 2x and 4x: a 3, stored or typed, is the 4x tier, on
       every path that applies it (boot, a renderer switch, the cvar). */
    if (quality >= 3) {
        quality = 4;
    }
    if (s_renderQuality == quality) {
        return;
    }
    Log_Info("[GPU] render quality %u -> %u (target %ux%u)", s_renderQuality,
             quality, s_resX * quality, s_resY * quality);
    s_renderQuality = quality;
    if (!s_active) {
        return;
    }

    /* A new render scale rebuilds the target; terrain depth is lost. */
    s_fboHasTerrain = 0;
    s_fboHasRoom = 0;
    s_terrainValid = 0;
    s_backend->TargetDestroy();
    if (!Common_TargetCreateFit(s_backend, s_resX, s_resY)) {
        Common_NoTarget();
    }
}

void GpuRenderer_SetVSync(S32 enabled) {
    s_vsyncWanted = enabled ? 1 : 0;
    if (s_active) {
        s_backend->SetVSync(s_vsyncWanted);
    }
}

//──────────────────────────────────────────────────────────────────────────
// Queries
//──────────────────────────────────────────────────────────────────────────
S32 GpuRenderer_IsActive(void) {
    return s_active ? TRUE : FALSE;
}

GpuRendererBackendId GpuRenderer_ActiveBackend(void) {
    return s_active ? s_backendId : GPU_RENDERER_BACKEND_NONE;
}

const char *GpuRenderer_BackendName(GpuRendererBackendId id) {
    switch (id) {
    case GPU_RENDERER_BACKEND_OPENGL:
        return "opengl";
    case GPU_RENDERER_BACKEND_SDL3GPU:
        return "sdl3gpu";
    default:
        return "none";
    }
}

#else /* !USE_GPURENDERER */

/* Stubs when the GPU renderer libraries are compiled out. */

#include <GPU/GPURENDERER.H>
#include <SYSTEM/ADELINE_TYPES.H>

S32 GpuRenderer_Init(GpuRendererBackendId backend, U32 resX, U32 resY) {
    (void)backend;
    (void)resX;
    (void)resY;
    return FALSE;
}
void GpuRenderer_Shutdown(void) {}
void GpuRenderer_Resize(U32 resX, U32 resY) {
    (void)resX;
    (void)resY;
}
S32 GpuRenderer_IsActive(void) { return FALSE; }
GpuRendererBackendId GpuRenderer_ActiveBackend(void) {
    return GPU_RENDERER_BACKEND_NONE;
}
const char *GpuRenderer_BackendName(GpuRendererBackendId id) {
    (void)id;
    return "none";
}
void GpuRenderer_BeginFrame(void) {}
void GpuRenderer_ClearFBO(void) {}
void GpuRenderer_SetSceneClearIndex(U8 index) { (void)index; }
void GpuRenderer_SetSceneInterior(S32 interior) { (void)interior; }
S32 GpuRenderer_IsSceneInterior(void) { return FALSE; }
void GpuRenderer_SetSoftwarePolys(S32 enabled) { (void)enabled; }
S32 GpuRenderer_GetSoftwarePolys(void) { return FALSE; }
void GpuRenderer_FlushBatch(void) {}
void GpuRenderer_Present(const void *pixels, U32 pitch, U32 width,
                         U32 height, S32 filterLinear, S32 indexed) {
    (void)pixels;
    (void)pitch;
    (void)width;
    (void)height;
    (void)filterLinear;
    (void)indexed;
}
S32 GpuRenderer_RenderTriangleList(S32 typePoly, S32 colorPoly,
                                   S32 nbPoints, Struc_Point *ptrPoints) {
    (void)typePoly;
    (void)colorPoly;
    (void)nbPoints;
    (void)ptrPoints;
    return 0;
}
void GpuRenderer_SetRenderQuality(U32 quality) { (void)quality; }
void GpuRenderer_ReadbackDepthBuffer(void) {}
S32 GpuRenderer_ReadbackPresented(void *rgb, U32 width, U32 height) {
    (void)rgb;
    (void)width;
    (void)height;
    return FALSE;
}
S32 GpuRenderer_ReadbackPresentedIndexed(void *rgb, U8 *index, U32 width, U32 height) {
    (void)rgb;
    (void)index;
    (void)width;
    (void)height;
    return FALSE;
}
void GpuRenderer_SetVSync(S32 enabled) { (void)enabled; }
void GpuRenderer_GetOverlayOpaqueRect(S32 *x0, S32 *y0, S32 *x1, S32 *y1) { *x0 = *y0 = *x1 = *y1 = 0; }
void GpuRenderer_SetOverlayOpaqueRect(S32 x0, S32 y0, S32 x1, S32 y1) {
    (void)x0;
    (void)y0;
    (void)x1;
    (void)y1;
}
void GpuRenderer_ShadowBegin(S32 level, S32 zPlane) {
    (void)level;
    (void)zPlane;
}
void GpuRenderer_ShadowBeginFlat(S32 level) { (void)level; }
void GpuRenderer_TintBegin(U8 colour, S32 alpha256) {
    (void)colour;
    (void)alpha256;
}
S32 GpuRenderer_BlendIndices(S32 x0, S32 y0, S32 x1, S32 y1, const U8 *src, U32 pitch, const void *table) {
    (void)x0;
    (void)y0;
    (void)x1;
    (void)y1;
    (void)src;
    (void)pitch;
    (void)table;
    return 0;
}
void GpuRenderer_ShadowSpan(S32 x0, S32 y, S32 x1) {
    (void)x0;
    (void)y;
    (void)x1;
}
void GpuRenderer_ShadowEnd(void) {}
void GpuRenderer_SetBrickBank(const void *bank) { (void)bank; }
S32 GpuRenderer_DrawBrick(S32 brickIdx, S32 x, S32 y, U16 zo) {
    (void)brickIdx;
    (void)x;
    (void)y;
    (void)zo;
    return 0;
}
S32 GpuRenderer_DrawSprite(S32 spriteIdx, S32 x, S32 y, U16 zo,
                           const void *bank, S32 rawFormat) {
    (void)spriteIdx;
    (void)x;
    (void)y;
    (void)zo;
    (void)bank;
    (void)rawFormat;
    return 0;
}
S32 GpuRenderer_DrawScaleSprite(S32 x, S32 y, S32 factorx, S32 factory,
                                U16 zo, const void *bank) {
    (void)x;
    (void)y;
    (void)factorx;
    (void)factory;
    (void)zo;
    (void)bank;
    return 0;
}
S32 GpuRenderer_DrawFlowDot(S32 x, S32 y, U8 coul, U16 zoTop, U16 zoBot) {
    (void)x;
    (void)y;
    (void)coul;
    (void)zoTop;
    (void)zoBot;
    return 0;
}
S32 GpuRenderer_DrawRun(S32 x0, S32 x1, S32 y, U8 coul, U16 zo) {
    (void)x0;
    (void)x1;
    (void)y;
    (void)coul;
    (void)zo;
    return 0;
}
S32 GpuRenderer_DrawHudText(S32 x, S32 y, const char *str) {
    (void)x;
    (void)y;
    (void)str;
    return 0;
}
S32 GpuRenderer_IsOverlayOpaque(void) { return 0; }
S32 GpuRenderer_InOverlayOpaque(S32 x, S32 y) {
    (void)x;
    (void)y;
    return 0;
}
void GpuRenderer_SnapshotTerrain(void) {}
void GpuRenderer_RestoreTerrain(void) {}
void GpuRenderer_Begin3DPass(void) {}
void GpuRenderer_End3DPass(void) {}

#endif /* USE_GPURENDERER */
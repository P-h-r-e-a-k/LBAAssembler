//──────────────────────────────────────────────────────────────────────────
// GPU renderer: OpenGL / GLES 2.0 backend
//──────────────────────────────────────────────────────────────────────────
// Implements the GPU/GPURENDERER_BACKEND vtable (GpuRendererBackendGL) on the
// GL API. This file is pure drawing: it binds the FBO, uploads the batch,
// sets shader state and draws, plus the window composite. Every behavioural
// decision — polygon-type dispatch, GpuDrawParams resolution, batch flush
// triggers, texture-upload timing, the frame sequence and the readback
// post-process — lives in the common layer (LIB386/COMMON) and arrives here
// precomputed. That layer also owns the SW fallbacks; a triangle reaching
// DrawTriangles is by definition taking the GL path.
//──────────────────────────────────────────────────────────────────────────
#include <GL/RENDER_GL.H>

#include <SYSTEM/LOG.H>
#include <SYSTEM/WINDOW.H>
#include <SYSTEM/CRASH.H>
#include <GPU/GPURENDERER_BACKEND.H>
#include <PLATFORM/LETTERBOX.H>

#include <stdarg.h>
#include <stdio.h>

/* ── Renderer state shared with the engine (C linkage) ─────────────────────
   Owned by the GL renderer even in software builds (gly is always built, as
   stubs when GPURENDERER is off) so every consumer links against one
   definition. DisplayTexFilter selects bilinear CLUT/overlay sampling in GL
   mode; RenderQuality is the FBO supersample factor; GpuScene gates the
   phased move of scene layers off the software Log path (both GPU backends
   read it, like the two above); AtlasTextureDirty is raised by
   DoTextureAnimation when the 256x256 atlas page is mutated in place. */
extern "C" {
S32 DisplayTexFilter = TRUE; /* bilinear by default in GL mode */
S32 RenderQuality = 1;       /* native resolution by default */
S32 GpuScene = 0;            /* hybrid Log path until phases enable layers */
S32 AtlasTextureDirty = 0;
/* Raised by GPURENDERER_COMMON each time AtlasTextureDirty is seen: an atlas slot filled in an earlier generation is compared
   with its page again at its next use, and uploaded again if the page changed (Common_AtlasSlot). */
U32 AtlasTextureGeneration = 0;
}

#ifdef USE_GPURENDERER

/* ── GL headers ───────────────────────────────────────────────────────────
   The GL dialect is a build decision: CMake defines USE_GLES2 for Android
   (this file never names a platform, per CODESTYLE "Layers"). USE_GLES2 picks
   the SDL GLES2 header set, otherwise the desktop SDL_opengl.h. */
#ifdef USE_GLES2
#include <SDL3/SDL_opengles2.h>
#else
#ifndef LBA2_GL_LOADER
#define GL_GLEXT_PROTOTYPES
#endif
#include <SDL3/SDL_opengl.h>
#endif

#include <SDL3/SDL.h>

/* LBA2_GL_LOADER (CMake, where the system's GL library exports only GL 1.1 -- Windows' opengl32): the entry points past 1.1 are taken
   from the context at its creation (GL_LoadEntryPoints, SDL_GL_GetProcAddress), each name below a pointer of the same name's type */
#ifdef LBA2_GL_LOADER
#define LBA2_GL_ENTRY_POINTS(X) \
    X(PFNGLACTIVETEXTUREPROC, glActiveTexture) \
    X(PFNGLATTACHSHADERPROC, glAttachShader) \
    X(PFNGLBINDBUFFERPROC, glBindBuffer) \
    X(PFNGLBINDFRAMEBUFFERPROC, glBindFramebuffer) \
    X(PFNGLBINDRENDERBUFFERPROC, glBindRenderbuffer) \
    X(PFNGLBLENDFUNCSEPARATEPROC, glBlendFuncSeparate) \
    X(PFNGLBUFFERDATAPROC, glBufferData) \
    X(PFNGLBUFFERSUBDATAPROC, glBufferSubData) \
    X(PFNGLCHECKFRAMEBUFFERSTATUSPROC, glCheckFramebufferStatus) \
    X(PFNGLCOMPILESHADERPROC, glCompileShader) \
    X(PFNGLCREATEPROGRAMPROC, glCreateProgram) \
    X(PFNGLCREATESHADERPROC, glCreateShader) \
    X(PFNGLDELETEBUFFERSPROC, glDeleteBuffers) \
    X(PFNGLDELETEFRAMEBUFFERSPROC, glDeleteFramebuffers) \
    X(PFNGLDELETEPROGRAMPROC, glDeleteProgram) \
    X(PFNGLDELETERENDERBUFFERSPROC, glDeleteRenderbuffers) \
    X(PFNGLDELETESHADERPROC, glDeleteShader) \
    X(PFNGLDISABLEVERTEXATTRIBARRAYPROC, glDisableVertexAttribArray) \
    X(PFNGLENABLEVERTEXATTRIBARRAYPROC, glEnableVertexAttribArray) \
    X(PFNGLFRAMEBUFFERRENDERBUFFERPROC, glFramebufferRenderbuffer) \
    X(PFNGLFRAMEBUFFERTEXTURE2DPROC, glFramebufferTexture2D) \
    X(PFNGLGENBUFFERSPROC, glGenBuffers) \
    X(PFNGLGENFRAMEBUFFERSPROC, glGenFramebuffers) \
    X(PFNGLGENRENDERBUFFERSPROC, glGenRenderbuffers) \
    X(PFNGLGETATTRIBLOCATIONPROC, glGetAttribLocation) \
    X(PFNGLGETPROGRAMINFOLOGPROC, glGetProgramInfoLog) \
    X(PFNGLGETPROGRAMIVPROC, glGetProgramiv) \
    X(PFNGLGETSHADERINFOLOGPROC, glGetShaderInfoLog) \
    X(PFNGLGETSHADERIVPROC, glGetShaderiv) \
    X(PFNGLGETUNIFORMLOCATIONPROC, glGetUniformLocation) \
    X(PFNGLLINKPROGRAMPROC, glLinkProgram) \
    X(PFNGLRENDERBUFFERSTORAGEPROC, glRenderbufferStorage) \
    X(PFNGLSHADERSOURCEPROC, glShaderSource) \
    X(PFNGLUNIFORM1FPROC, glUniform1f) \
    X(PFNGLUNIFORM1IPROC, glUniform1i) \
    X(PFNGLUNIFORM2FPROC, glUniform2f) \
    X(PFNGLUNIFORM4FPROC, glUniform4f) \
    X(PFNGLUSEPROGRAMPROC, glUseProgram) \
    X(PFNGLVERTEXATTRIBPOINTERPROC, glVertexAttribPointer)
#define LBA2_GL_DECLARE(type, name) static type lba2_##name = NULL;
LBA2_GL_ENTRY_POINTS(LBA2_GL_DECLARE)
#undef LBA2_GL_DECLARE
static S32 GL_LoadEntryPoints(void) {
    S32 missing = 0;
#define LBA2_GL_LOAD(type, name)                                          \
    lba2_##name = (type)SDL_GL_GetProcAddress(#name);                     \
    if (lba2_##name == NULL) {                                            \
        Log_Warn("[GL] the driver has no %s", #name);                    \
        missing++;                                                        \
    }
    LBA2_GL_ENTRY_POINTS(LBA2_GL_LOAD)
#undef LBA2_GL_LOAD
    return missing == 0;
}
#define glActiveTexture lba2_glActiveTexture
#define glAttachShader lba2_glAttachShader
#define glBindBuffer lba2_glBindBuffer
#define glBindFramebuffer lba2_glBindFramebuffer
#define glBindRenderbuffer lba2_glBindRenderbuffer
#define glBlendFuncSeparate lba2_glBlendFuncSeparate
#define glBufferData lba2_glBufferData
#define glBufferSubData lba2_glBufferSubData
#define glCheckFramebufferStatus lba2_glCheckFramebufferStatus
#define glCompileShader lba2_glCompileShader
#define glCreateProgram lba2_glCreateProgram
#define glCreateShader lba2_glCreateShader
#define glDeleteBuffers lba2_glDeleteBuffers
#define glDeleteFramebuffers lba2_glDeleteFramebuffers
#define glDeleteProgram lba2_glDeleteProgram
#define glDeleteRenderbuffers lba2_glDeleteRenderbuffers
#define glDeleteShader lba2_glDeleteShader
#define glDisableVertexAttribArray lba2_glDisableVertexAttribArray
#define glEnableVertexAttribArray lba2_glEnableVertexAttribArray
#define glFramebufferRenderbuffer lba2_glFramebufferRenderbuffer
#define glFramebufferTexture2D lba2_glFramebufferTexture2D
#define glGenBuffers lba2_glGenBuffers
#define glGenFramebuffers lba2_glGenFramebuffers
#define glGenRenderbuffers lba2_glGenRenderbuffers
#define glGetAttribLocation lba2_glGetAttribLocation
#define glGetProgramInfoLog lba2_glGetProgramInfoLog
#define glGetProgramiv lba2_glGetProgramiv
#define glGetShaderInfoLog lba2_glGetShaderInfoLog
#define glGetShaderiv lba2_glGetShaderiv
#define glGetUniformLocation lba2_glGetUniformLocation
#define glLinkProgram lba2_glLinkProgram
#define glRenderbufferStorage lba2_glRenderbufferStorage
#define glShaderSource lba2_glShaderSource
#define glUniform1f lba2_glUniform1f
#define glUniform1i lba2_glUniform1i
#define glUniform2f lba2_glUniform2f
#define glUniform4f lba2_glUniform4f
#define glUseProgram lba2_glUseProgram
#define glVertexAttribPointer lba2_glVertexAttribPointer
#endif
#include <math.h>
#include <stdlib.h>
#include <string.h>

/* paletteLUT builds 0xAARRGGBB which in little-endian memory is
   [B, G, R, A] — use GL_BGRA to match the byte layout. */
#ifdef GL_BGRA
#define FMT_BGRA GL_BGRA
#else
#define FMT_BGRA 0x80E1 /* GL_BGRA_EXT */
#endif

/* ── Dialect capability probes ────────────────────────────────────────────
   GLES 2.0 core has no unpack row stride (it arrives with
   GL_EXT_unpack_subimage, under the *_EXT token) and no BGRA texel source
   (GL_EXT_texture_format_BGRA8888). Desktop GL has both outright, so it
   never probes: the flags stay 1 and every upload below takes the same path
   it always did. A GLES driver missing either gets the CPU-side upload
   instead of a dropped frame — probed once per context. */
static S32 s_capsBgra = 1;      /* BGRA texel sources accepted as-is */
static S32 s_capsRowLength = 1; /* unpack row stride expressible */

#ifdef USE_GLES2
#define UNPACK_ROW_LENGTH GL_UNPACK_ROW_LENGTH_EXT
#else
#define UNPACK_ROW_LENGTH GL_UNPACK_ROW_LENGTH
#endif

/* Source format for a texture whose engine-side bytes are BGRA: native on a
   driver with the extension, GL_RGBA for one that only takes RGBA (the
   callers then swizzle — see SwizzleBGRAtoRGBA). With no data at allocation
   time this only has to be a format the context accepts. */
static GLenum BgraSrcFormat(void) {
    return s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA;
}

/* 0xAARRGGBB is [B, G, R, A] in memory; GL_RGBA reads that as B and R
   swapped. Rewrites a caller-owned copy — never engine palette state. */
static void SwizzleBGRAtoRGBA(U32 *pixels, U32 count) {
    U32 i;
    for (i = 0; i < count; i++) {
        const U32 v = pixels[i];
        pixels[i] = (v & 0xFF00FF00u) | ((v & 0x000000FFu) << 16) |
                    ((v & 0x00FF0000u) >> 16);
    }
}

/* ── Shader sources (GL 2.1 / GLES 2.0 compatible) ─────────────────────── */

#ifdef USE_GLES2
#define GLSL_VERT_HEADER "#version 100\n"
/* Highp where the fragment stage offers it — mediump is fp16 on real mobile
   GPUs, and fp16 atlas coordinates quantise to whole texels at this atlas
   size. Drivers without highp still get a working mediump shader. */
#define GLSL_FRAG_HEADER                  \
    "#version 100\n"                      \
    "#ifdef GL_FRAGMENT_PRECISION_HIGH\n" \
    "precision highp float;\n"            \
    "#else\n"                             \
    "precision mediump float;\n"          \
    "#endif\n"
#else
#define GLSL_VERT_HEADER "#version 110\n"
#define GLSL_FRAG_HEADER "#version 110\n"
#endif

/* ── Present shader (2D overlay quad) ───────────────────────────────────── */

static const char *s_vertSrc =
    GLSL_VERT_HEADER
    "attribute vec2 aPos;\n"
    "attribute vec2 aTexCoord;\n"
    "varying vec2 vTexCoord;\n"
    "void main() {\n"
    "    gl_Position = vec4(aPos, 0.0, 1.0);\n"
    "    vTexCoord = aTexCoord;\n"
    "}\n";

/* (the target's picture at render quality 2 or 4 -- larger than the window's pixels: each window pixel the mean of the target's samples
   under it, up to 4x4, its footprint from the texture coordinate's derivatives (any window size); one bilinear tap mixed only the 4
   middle samples of a 4x4 block and left 12 out. Desktop only: GLES 2.0 has no derivatives without an extension) */
#ifdef USE_GLES2
#define GLSL_SCENE_BOX ""
#else
#define GLSL_SCENE_BOX \
    "        if (uSceneBox != 0) {\n" \
    "            vec2 fp = abs(vec2(dFdx(vTexCoord.x), dFdy(vTexCoord.y))) * uSceneSize;\n" \
    "            if (fp.x > 1.5 || fp.y > 1.5) {\n" \
    "                vec2 n = clamp(floor(fp + 0.5), 1.0, 4.0);\n" \
    "                vec2 origin = vTexCoord * uSceneSize - fp * 0.5;\n" \
    "                vec3 sum = vec3(0.0);\n" \
    "                float cnt = 0.0;\n" \
    "                for (int j = 0; j < 4; j++) {\n" \
    "                    for (int i = 0; i < 4; i++) {\n" \
    "                        if (float(i) < n.x && float(j) < n.y) {\n" \
    "                            sum += texture2D(uTex, (origin + (vec2(float(i), float(j)) + 0.5) * fp / n) / uSceneSize).rgb;\n" \
    "                            cnt += 1.0;\n" \
    "                        }\n" \
    "                    }\n" \
    "                }\n" \
    "                color.rgb = sum / cnt;\n" \
    "            }\n" \
    "        }\n"
#endif

/* Present composite: samples the FBO colour (ARGB path) or the Log overlay
   (either format) and, on the R8 path, resolves colour through the palette
   LUT. uIndexed/uLinear/uOpaqueRect/uSize mirror present.frag.glsl so both
   backends implement the same modal-rect and bilinear rules. */
static const char *s_fragSrc =
    GLSL_FRAG_HEADER
    "uniform sampler2D uTex;\n"
    "uniform sampler2D uPalette;\n"
    "uniform int uIndexed;\n"
    "uniform int uLinear;\n"
    "uniform vec4 uOpaqueRect;\n" /* x0, y0, x1, y1 — x1<=x0 inactive */
    "uniform vec2 uSize;\n"
    /* (the target's picture, a palette changed since it was drawn -- a fade: each pixel moved by its index's change between the
       palette it was drawn with, uDrawnPal, and this frame's, uPalette; the index from the target's alpha at the texel's centre,
       uSceneSize its size -- GpuRendererBackend.SetSceneDrawnPalette) */
    "uniform sampler2D uDrawnPal;\n"
    "uniform int uSceneFix;\n"
    "uniform vec2 uSceneSize;\n"
    "uniform int uSceneBox;\n"
    "varying vec2 vTexCoord;\n"
    "vec4 paletteLookup(float idx) {\n"
    "    return texture2D(uPalette, vec2((idx + 0.5) / 256.0, 0.5));\n"
    "}\n"
    /* One texel of the R8 index page, resolved through the LUT, then the
       modal full-2D UI rule (patch-then-filter: each source texel is fixed
       up before the four-tap mix, matching a CPU patch of ARGB staging
       before hardware bilinear). */
    "vec4 indexedTexel(vec2 p) {\n"
    "    p = clamp(p, vec2(0.0), uSize - 1.0);\n"
    "    float idx = texture2D(uTex, (p + 0.5) / uSize).r * 255.0;\n"
    "    vec4 color = paletteLookup(idx);\n"
    "    if (uOpaqueRect.z > uOpaqueRect.x && uOpaqueRect.w > uOpaqueRect.y &&\n"
    "        p.x >= uOpaqueRect.x && p.x < uOpaqueRect.z &&\n"
    "        p.y >= uOpaqueRect.y && p.y < uOpaqueRect.w && color.a == 0.0)\n"
    "        return vec4(0.0, 0.0, 0.0, 1.0);\n"
    "    return color;\n"
    "}\n"
    "void main() {\n"
    "    vec4 color;\n"
    "    if (uIndexed == 0) {\n"
    "        color = texture2D(uTex, vTexCoord);\n"
    GLSL_SCENE_BOX
    "        if (uSceneFix != 0) {\n"
    "            float idx = floor(texture2D(uTex, (floor(vTexCoord * uSceneSize) + 0.5) / uSceneSize).a * 255.0 + 0.5);\n"
    "            vec2 pu = vec2((idx + 0.5) / 256.0, 0.5);\n"
    "            color.rgb = clamp(color.rgb + texture2D(uPalette, pu).rgb - texture2D(uDrawnPal, pu).rgb, 0.0, 1.0);\n"
    "        }\n"
    "        vec2 pixel = vTexCoord * uSize;\n"
    "        if (uOpaqueRect.z > uOpaqueRect.x && uOpaqueRect.w > uOpaqueRect.y &&\n"
    "            pixel.x >= uOpaqueRect.x && pixel.x < uOpaqueRect.z &&\n"
    "            pixel.y >= uOpaqueRect.y && pixel.y < uOpaqueRect.w && color.a == 0.0)\n"
    "            color = vec4(0.0, 0.0, 0.0, 1.0);\n"
    "    } else if (uLinear != 0) {\n"
    "        vec2 texel = vTexCoord * uSize - 0.5;\n"
    "        vec2 base = floor(texel);\n"
    "        vec2 f = texel - base;\n"
    "        vec4 c00 = indexedTexel(base);\n"
    "        vec4 c10 = indexedTexel(base + vec2(1.0, 0.0));\n"
    "        vec4 c01 = indexedTexel(base + vec2(0.0, 1.0));\n"
    "        vec4 c11 = indexedTexel(base + vec2(1.0, 1.0));\n"
    "        color = mix(mix(c00, c10, f.x), mix(c01, c11, f.x), f.y);\n"
    "    } else {\n"
    "        color = indexedTexel(floor(vTexCoord * uSize));\n"
    "    }\n"
    "    gl_FragColor = color;\n"
    "}\n";

/* ── CLUT shader (3D Gouraud-textured polygons) ─────────────────────────── */
/* Replicates the SW CLUT pipeline:
   1. Sample atlas  → 8-bit palette index (texel)
   2. CLUT lookup   → texel lit by gouraud intensity
   3. Palette lookup → ARGB color
   The CLUT is the full 64 KB fog table (256×256). SetCLUT selects a
   16-row block within it, but the gouraud value's high byte indexes
   into the correct rows directly. */

static const char *s_clutVertSrc =
    GLSL_VERT_HEADER
    "attribute vec2 aPos;\n"
    "attribute vec2 aTexCoord;\n"
    "attribute float aLight;\n"
    "attribute float aZ;\n"
    "attribute float aRepMask;\n"
    "attribute float aTexOffset;\n" /* GPU_POLYMODE_PER_VERTEX: the polygon's texture window, mode, colour and flags */
    "attribute float aMode;\n"
    "attribute float aFlat;\n"
    "attribute float aFlags;\n"
    "attribute float aSlot;\n"
    "attribute vec4 aUVBox;\n"
    "attribute vec2 aRowHalf;\n"    /* GPU_POLYMODE_PER_VERTEX: the polygon's CLUT base row and its box's half (GpuVertex.ClutRow, Half) */
    "uniform vec2 uScreenScale;\n" /* 2.0/resX, 2.0/resY */
    "uniform float uRowShift;\n" /* engine rows a polygon is drawn further down: GL_DrawTriangles */
    /* Perspective-correct interpolation: the SW rasterizer
       (POLYTZF/POLYTEXZ, Z-textured types 16-24) interpolates
       MapU/MapV/ZBuf over W = 1/Z.  w=1.0 in clip space makes varyings
       interpolate affinely in screen space, so premultiply by 1/Z here
       and divide in the fragment shader.  aZ is GET_ZO(Z0) (proportional
       to Z0); the constant of proportionality cancels in the fragment
       division.  uPerspCorrect selects the corrected pair; otherwise the
       raw affine varyings are used (types 8-15, SW POLYTEXT/POLYGTEX). */
    "varying vec2 vTexCoord;\n"
    "varying vec2 vTexCoordOverW;\n"
    "varying float vInvW;\n"
    "varying float vLight;\n"
    "varying float vRepMask;\n"
    "varying float vZ;\n"
    "varying float vZOverW;\n"
    "varying float vTexOffset;\n"
    "varying float vMode;\n"
    "varying float vFlat;\n"
    "varying float vFlags;\n"
    "varying float vSlot;\n"
    "varying vec4 vUVBox;\n"
    "varying vec2 vRowHalf;\n"
    "varying vec2 vEng;\n" /* (the engine pixel: the cut-away's circle) */
    "void main() {\n"
    "    vTexOffset = aTexOffset;\n"
    "    vRowHalf = aRowHalf;\n"
    "    float onPixels = step(127.5, aMode);\n" /* GPU_MODE_ON_PIXELS */
    "    vEng = vec2(aPos.x, aPos.y + uRowShift * (1.0 - onPixels));\n"
    "    vMode = aMode - 128.0 * onPixels;\n"
    "    vFlat = aFlat;\n"
    "    vFlags = aFlags;\n"
    "    vSlot = aSlot;\n"
    "    vUVBox = aUVBox / 256.0;\n"
    "    float cx = vEng.x * uScreenScale.x - 1.0;\n"
    "    float cy = 1.0 - vEng.y * uScreenScale.y;\n"
    /* Window depth = 1 - aZ/65535: the whole range, one 16-bit step per Z unit, as the software Z-buffer compares them (the
       upper half alone put two Z units in each step). */
    "    gl_Position = vec4(cx, cy, 1.0 - 2.0 * aZ / 65535.0, 1.0);\n"
    "    float invW = 1.0 / max(aZ, 1.0);\n"
    "    vTexCoord = aTexCoord;\n"
    "    vTexCoordOverW = aTexCoord * invW;\n"
    "    vInvW = invW;\n"
    "    vLight = aLight;\n"
    "    vRepMask = aRepMask;\n"
    "    vZ = aZ;\n"
    "    vZOverW = aZ * invW;\n"
    "}\n";

static const char *s_clutFragSrc =
    GLSL_FRAG_HEADER
    "uniform sampler2D uAtlas;\n"       /* 256×256 LUMINANCE */
    "uniform sampler2D uCLUT;\n"        /* 256×256 LUMINANCE (fog table) */
    "uniform sampler2D uPalette;\n"     /* 256×1 BGRA (scene palette, alpha = index) */
    "uniform sampler2D uBlendSrcLog;\n" /* LUMINANCE_ALPHA: .r = walked source index, .a = Log index */
    "uniform sampler2D uBlendDst;\n"    /* per-sprite FBO rect copy, A = destination index */
    "uniform sampler2D uTransDst;\n"    /* the whole target before a TRANS batch, A = the index under each pixel */
    "uniform vec2 uTransDstSize;\n"     /* its size in target pixels */
    "uniform sampler2D uTransPal;\n"    /* 256×256 LUMINANCE blend table: row = source, column = destination */
    "uniform int uPolyMode;\n"          /* 0=texture 1=flat 2=gouraud 3=gouraudTable 4=textureNoCLUT 5=fogSmooth 6=sceneShadow 7=brickQuad 8=blendSprite */
    "uniform float uFlatColor;\n"       /* palette index (mode 1) / CLUT column (mode 3) */
    "uniform float uCLUTBaseRow;\n"     /* CLUT row offset for gouraud table (mode 3) */
    "uniform float uFlatRow;\n"         /* mode 0: >= 0 pins the CLUT row, -1 = light-derived */
    "uniform float uScaledFogNear;\n"   /* Fill_ScaledFogNear (fog-smooth distance, mode 5) */
    "uniform float uFogRowScale;\n"     /* Fill_Fog_Factor / 65536 (fog-smooth distance, mode 5) */
    "uniform int uAlphaMode;\n"         /* 0=opaque 1=TRANS(semi) 2=TRAME(stipple) */
    "uniform int uBilinear;\n"          /* 0=nearest 1=bilinear CLUT sampling */
    "uniform int uChromaKey;\n"         /* 0=no chroma key 1=discard index 0 */
    "uniform int uPerspCorrect;\n"      /* 1=perspective-correct UV/Z (types 16-24) */
    "uniform vec2 uBrickSize;\n"        /* brick atlas page size (mode 7) */
    "uniform float uBlendLogW;\n"       /* blend page width in pixels (mode 8) */
    "uniform float uBlendLogH;\n"       /* blend page height in pixels (mode 8) */
    "uniform float uBlendDstW;\n"       /* dst rect width in pixels (mode 8) */
    "uniform float uBlendDstH;\n"       /* dst rect height in pixels (mode 8) */
    "uniform float uBlendRectH;\n"      /* the blend rect's height in engine pixels (mode 8: the dst page's flip) */
    "varying vec2 vTexCoord;\n"
    "varying vec2 vTexCoordOverW;\n"
    "varying float vInvW;\n"
    "varying float vLight;\n"
    "varying float vRepMask;\n"
    "varying float vZ;\n"
    "varying float vZOverW;\n"
    "varying float vTexOffset;\n"
    "varying float vMode;\n"
    "varying float vFlat;\n"
    "varying float vFlags;\n"
    "varying float vSlot;\n"
    "varying vec4 vUVBox;\n"
    "varying vec2 vRowHalf;\n"
    "varying vec2 vEng;\n"
    /* The cut-away round the hero (GpuDrawParams.cut): a polygon marked cuttable (GpuVertex.Slot bit 7) leaves out its fragments
       inside the circle -- middle xy, radius z, engine pixels -- nearer than its depth w; from uCutInner out only every other one, as
       the software's POLY.CPP Fill_CutFill puts back */
    "uniform vec4 uCut;\n"
    "uniform float uCutInner;\n"
    "uniform float uAtlasSlots;\n"    /* the atlas texture's page slots, stacked: 256 x 256*uAtlasSlots */
    "uniform int uPerVertex;\n"        /* 1 = GPU_POLYMODE_PER_VERTEX: mode, colour, flags and texture window from the vertex */
    /* The texel of a wrapped window position p in the atlas page: the
       window starts at off (column, row) and runs on as linear memory, as
       the software sampler's PtrMap[offset + mask] does. */
    /* A page texel's place in the atlas texture: its slot's rows. */
    "vec2 atlasPageUV(vec2 t, float slot) {\n"
    "    return vec2((t.x + 0.5) / 256.0, (t.y + slot * 256.0 + 0.5) / (256.0 * uAtlasSlots));\n"
    "}\n"
    "vec2 atlasTexel(vec2 p, vec2 off) {\n"
    "    float x = p.x + off.x;\n"
    "    float carry = floor(x / 256.0);\n"
    "    return vec2(x - carry * 256.0, p.y + off.y + carry);\n"
    "}\n"
    /* Look up a palette index through the CLUT, returning the final RGBA
       color.  `palIdx` is the raw atlas texel (palette index) and
       `gouraudRow` the CLUT row selected by the gouraud intensity. */
    /* A 4x4 ordered dither's threshold at this pixel, 0.5/16 .. 15.5/16 (mean 0.5): the dithered Gouraud types' row is
       floor(light row + it), whose mean is the light row itself -- as the software's fillers, carrying the light's fraction from
       pixel to pixel, give (GpuVertex.Flags bit 6). */
    "float bayer2(vec2 p) {\n"
    "    float x = mod(p.x, 2.0);\n"
    "    float y = mod(p.y, 2.0);\n"
    "    return 2.0 * abs(x - y) + y;\n"
    "}\n"
    "float ditherAt(vec2 frag) {\n"
    "    vec2 f = floor(frag);\n"
    "    return (4.0 * bayer2(f) + bayer2(floor(f / 2.0)) + 0.5) / 16.0;\n"
    "}\n"
    "vec4 clutLookup(float palIdx, float gouraudRow) {\n"
    "    vec2 cuv = vec2((palIdx + 0.5) / 256.0,\n"
    "                     (gouraudRow + 0.5) / 256.0);\n"
    "    float lit = texture2D(uCLUT, cuv).r * 255.0;\n"
    "    return texture2D(uPalette, vec2((lit + 0.5) / 256.0, 0.5));\n"
    "}\n"
    /* Whether any of the texel at t is in the half of its box a ground triangle fills: from the corner the half has whole, the texel's
       nearest point's share of the box's width and of its height come to less than one. */
    "bool inHalf(vec2 t) {\n"
    "    float corner = vRowHalf.y - 1.0;\n" /* the corner left out: + 1 at UMax, + 2 at VMax */
    "    vec2 size = vUVBox.zw - vUVBox.xy;\n"
    "    vec2 low = max(t - vUVBox.xy, 0.0) / size;\n"
    "    vec2 high = max(vUVBox.zw - t - 1.0, 0.0) / size;\n"
    "    return (mod(corner, 2.0) > 0.5 ? low.x : high.x) + (corner > 1.5 ? low.y : high.y) < 1.0;\n"
    "}\n"
    /* Bilinear CLUT sampling: sample 4 atlas texels, CLUT each one, then
       interpolate the resulting RGBA colors.  This avoids the artifact
       where hardware bilinear on palette indices produces garbage colors. */
    "vec4 bilinearCLUT(vec2 tc, float widthMask, float heightMask,\n"
    "                   float gouraudRow, vec2 off, int chromaKey, float slot) {\n"
    "    float u = mod(tc.x, widthMask + 1.0);\n"
    "    float v = mod(tc.y, heightMask + 1.0);\n"
    "    float iu = floor(u);\n"
    "    float iv = floor(v);\n"
    "    float fu = u - iu;\n"
    "    float fv = v - iv;\n"
    "    float iu1 = iu + 1.0;\n"
    "    float iv1 = iv + 1.0;\n"
    /* (a polygon's second texel kept within its own texture coordinates, its last column and row (GpuVertex.UMin..VMax, per-vertex
       batches): two halves of a panel mapped to different parts of a texture smoothed in each other's neighbours -- a seam down the
       middle, s049's cabinet, 2026-11-28; on the raw coordinates, before the window's wrap. The ground's triangles, a line along every
       cell's edge from the next cell's picture, Polar's ice slabs, 2026-11-21) */
    "    if (uPerVertex != 0 && vUVBox.z >= vUVBox.x) {\n"
    "        if (floor(tc.x) + 1.0 > max(ceil(vUVBox.z) - 1.0, floor(vUVBox.x))) iu1 = iu;\n"
    "        if (floor(tc.y) + 1.0 > max(ceil(vUVBox.w) - 1.0, floor(vUVBox.y))) iv1 = iv;\n"
    "    }\n"
    "    /* Wrap each of the 4 texel positions */\n"
    "    vec2 p00 = vec2(mod(iu, widthMask + 1.0),\n"
    "                     mod(iv, heightMask + 1.0));\n"
    "    vec2 p10 = vec2(mod(iu1, widthMask + 1.0),\n"
    "                     mod(iv, heightMask + 1.0));\n"
    "    vec2 p01 = vec2(mod(iu, widthMask + 1.0),\n"
    "                     mod(iv1, heightMask + 1.0));\n"
    "    vec2 p11 = vec2(mod(iu1, widthMask + 1.0),\n"
    "                     mod(iv1, heightMask + 1.0));\n"
    "    /* Sample atlas → CLUT → palette for each texel */\n"
    "    float t00 = texture2D(uAtlas, atlasPageUV(atlasTexel(p00, off), slot)).r * 255.0;\n"
    "    float t10 = texture2D(uAtlas, atlasPageUV(atlasTexel(p10, off), slot)).r * 255.0;\n"
    "    float t01 = texture2D(uAtlas, atlasPageUV(atlasTexel(p01, off), slot)).r * 255.0;\n"
    "    float t11 = texture2D(uAtlas, atlasPageUV(atlasTexel(p11, off), slot)).r * 255.0;\n"
    /* Chroma key: discard if nearest texel (p00) is index 0.
       Matches SW nearest-neighbor behaviour for INCRUST types. */
    "    if (chromaKey != 0 && t00 < 0.5) discard;\n"
    "    vec4 c00 = clutLookup(t00, gouraudRow);\n"
    "    vec4 c10 = clutLookup(t10, gouraudRow);\n"
    "    vec4 c01 = clutLookup(t01, gouraudRow);\n"
    "    vec4 c11 = clutLookup(t11, gouraudRow);\n"
    /* (a cut-out's see-through neighbours -- index 0, black through the CLUT -- take the nearest texel's colour: their black smoothed
       into the edge drew a dark fringe round leaves and railings that the software, drawing the edge hard, never has) */
    "    if (chromaKey != 0) {\n"
    "        if (t10 < 0.5) c10 = c00;\n"
    "        if (t01 < 0.5) c01 = c00;\n"
    "        if (t11 < 0.5) c11 = c00;\n"
    "    }\n"
    /* (a ground triangle's picture is half of its box (vRowHalf.y, GpuVertex.Half), and what is past the diagonal isn't its own: such a
       texel takes the nearest one's colour, and the one across from it the two beside it's -- near-black dots at the corners of the
       desert's cells, upstream #960, 2026-12-24) */
    "    if (uPerVertex != 0 && vRowHalf.y > 0.5) {\n"
    "        bool in10 = inHalf(vec2(iu1, iv));\n"
    "        bool in01 = inHalf(vec2(iu, iv1));\n"
    "        if (!in10) c10 = c00;\n"
    "        if (!in01) c01 = c00;\n"
    "        if (!inHalf(vec2(iu1, iv1))) c11 = 0.5 * (c10 + c01);\n"
    "    }\n"
    /* (the colour smoothed, its alpha -- the palette index the target keeps, read under a TRANS polygon -- one texel's whole) */
    "    vec4 m = mix(mix(c00, c10, fu), mix(c01, c11, fu), fv);\n"
    "    m.a = c00.a;\n"
    "    return m;\n"
    "}\n"
    "void main() {\n"
    "    vec4 color;\n"
    "    float alphaOverride = 0.0;\n"
    "    float clutBase = uPerVertex != 0 ? vRowHalf.x : uCLUTBaseRow;\n" /* (the polygon's own in per-vertex batches: GpuVertex.ClutRow) */
    "    int polyMode = uPolyMode;\n"
    "    float flatColor = uFlatColor;\n"
    "    float flatRow = uFlatRow;\n"
    "    int chromaKey = uChromaKey;\n"
    "    int alphaMode = uAlphaMode;\n"
    "    vec2 texOff = vec2(0.0, 0.0);\n"
    "    float slot = 0.0;\n"
    "    float lightAdd = 0.0;\n" /* (added to the light row before its floor: 0 the plain types' rounding, ditherAt the dithered) */
    "    float fogRow = -1.0;\n"
    "    if (uPerVertex != 0) {\n"
    "        polyMode = int(floor(vMode + 0.5));\n"
    "        flatColor = floor(vFlat + 0.5);\n"
    "        float fl = floor(vFlags + 0.5);\n"
    "        chromaKey = int(mod(fl, 2.0));\n"
    "        float rowKind = mod(floor(fl / 2.0), 4.0);\n"
    "        flatRow = rowKind < 0.5 ? -1.0 : (rowKind < 1.5 ? clutBase : clutBase + flatColor);\n"
    "        alphaMode = int(mod(floor(fl / 8.0), 4.0));\n"
    "        float to = floor(vTexOffset + 0.5);\n"
    "        texOff = vec2(mod(to, 256.0), floor(to / 256.0));\n"
    "        slot = floor(vSlot + 0.5);\n"
    "        if (slot > 127.5) {\n"
    "            slot -= 128.0;\n"
    "            vec2 px = floor(vEng);\n"
    "            vec2 d = px - uCut.xy;\n"
    "            float dd = dot(d, d);\n"
    "            if (uCut.z > 0.0 && dd <= uCut.z * uCut.z && vZ < uCut.w &&\n"
    "                (dd <= uCutInner * uCutInner || mod(px.x + px.y, 2.0) < 0.5)) discard;\n"
    "        }\n"
    /* bit 5: a Gouraud or texel-is-index polygon of the fog fillers -- each pixel's palette index through the current CLUT row, which
       a Gouraud one carries in its texture window, a texel-is-index one (types 8/12, no light of their own) in its light
       (GpuRenderer_RenderTriangleList); bit 6: a dithered Gouraud type (Common_PolyState) */
    "        if (mod(floor(fl / 32.0), 2.0) > 0.5) fogRow = polyMode == 4 ? floor(vLight + 0.5) : to;\n"
    /* (a row marked 0x100: a polygon across fog bands, fogged by each pixel's depth -- its palette row plus 16 times the band of its
       Z-buffer value, quantised as the software's Fill_FogBandOf: (zbuf >> 6 << 6) + 32, 15 * (z - near) / (far - near)) */
    "        if (fogRow > 255.5) {\n"
    "            float zq = floor(vZ / 64.0) * 64.0 + 32.0;\n"
    "            fogRow = mod(fogRow, 16.0) + 16.0 * clamp(floor(15.0 * (zq - uScaledFogNear) / max(65536.0 - uScaledFogNear, 1.0)), 0.0, 15.0);\n"
    "        }\n"
    "        if (mod(floor(fl / 64.0), 2.0) > 0.5) lightAdd = ditherAt(gl_FragCoord.xy);\n"
    "    }\n"
    "    float lightRow = floor((vLight + 128.0) / 256.0 + lightAdd);\n"
    /* Select perspective-corrected or affine texture varyings.
       uPerspCorrect is 1 for Z-textured types (16-24), where the SW
       rasterizer divides MapU/MapV by W = 1/Z; types 8-15
       (SW POLYTEXT/POLYGTEX) interpolate affinely. The Z-buffer value
       is affine in every SW filler (Fill_ZBuf_XSlope steps it across
       the span), so vZ is never corrected. */
    "    vec2 tc = mix(vTexCoord, vTexCoordOverW / vInvW, float(uPerspCorrect));\n"
    "    if (polyMode == 0) {\n"
    /* Textured: atlas → CLUT → palette */
    "        tc = tc / 256.0;\n"
    "        float widthMask = mod(vRepMask, 256.0);\n"
    "        float heightMask = floor(vRepMask / 256.0);\n"
    /* SW init: Fill_CurGouraudMin = (Pt_Light << 8) + 0x8000.
        The +128 (0x80) rounding bias shifts the CLUT row by 1 in some
        cases — same bias applied in polyMode 2. */
    "        float gouraudRow = lightRow + clutBase;\n"
    /* SW flat-textured fillers (Filler_TextureFlat / Filler_TextureZFlat)
       index the CLUT at the batch base row and never read Pt_Light, so
       flatRow >= 0 pins the row for those types. */
    "        if (flatRow >= 0.0) {\n"
    "            gouraudRow = flatRow;\n"
    "        }\n"
    "        if (uBilinear != 0) {\n"
    "            color = bilinearCLUT(tc, widthMask, heightMask, gouraudRow, texOff, chromaKey, slot);\n"
    "        } else {\n"
    "            float wrappedU = mod(tc.x, widthMask + 1.0);\n"
    "            float wrappedV = mod(tc.y, heightMask + 1.0);\n"
    "            vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);\n"
    "                                /* (the window offset) */\n"
    "            float texel = texture2D(uAtlas, atlasUV).r * 255.0;\n"
    /* Chroma key: atlas texel 0 = transparent (skipped by SW rasterizer
       at the Log buffer level).  Discard before CLUT so the fog table
       cannot remap index 0 to an opaque value.
       Only INCRUST types (12-15, 20-23) have chroma key; non-INCRUST
       types (8-11, 16-19, 24) write all texels including index 0. */
    "            if (chromaKey != 0 && texel < 0.5) discard;\n"
    "            color = clutLookup(texel, gouraudRow);\n"
    "        }\n"
    "    } else if (polyMode == 1) {\n"
    /* Flat solid: single palette color */
    "        float palIdx = flatColor;\n"
    /* (a fog filler's flat colour pixel by pixel through its row -- a polygon across fog bands; any other's was looked up already) */
    "        if (fogRow >= 0.0) palIdx = texture2D(uCLUT, vec2((palIdx + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;\n"
    "        color = texture2D(uPalette,\n"
    "                 vec2((palIdx + 0.5) / 256.0, 0.5));\n"
    "    } else if (polyMode == 2) {\n"
    /* Gouraud (types 4/5): palette = (color + (light+128)/256).
       SW init: Fill_CurGouraudMin = (Pt_Light << 8) + 0x8000 + (color << 16).
       The +0x8000 rounding bias means the palette index is
       (color + (Pt_Light + 128) / 256), not (color + Pt_Light / 256). */
    "        float palIdx = mod(flatColor + lightRow, 256.0);\n"
    /* (the fog fillers' Gouraud: the index through the current CLUT row, Fill_Logical_Palette -- Filler_GouraudFog) */
    "        if (fogRow >= 0.0) {\n"
    "            palIdx = texture2D(uCLUT, vec2((palIdx + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;\n"
    "            palIdx = floor(palIdx + 0.5);\n"
    "        }\n"
    "        color = texture2D(uPalette,\n"
    "                 vec2((palIdx + 0.5) / 256.0, 0.5));\n"
    "    } else if (polyMode == 4) {\n"
    /* Texture without CLUT (types 8 and 12):
       SW Filler_Texture / Filler_TextureChromaKey writes texel as palette
       index directly (*line = texel).  No CLUT lookup — the atlas texel
       IS the palette index.  Chroma key controlled by chromaKey. */
    "        tc = tc / 256.0;\n"
    "        float widthMask = mod(vRepMask, 256.0);\n"
    "        float heightMask = floor(vRepMask / 256.0);\n"
    "        float wrappedU = mod(tc.x, widthMask + 1.0);\n"
    "        float wrappedV = mod(tc.y, heightMask + 1.0);\n"
    "        vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);\n"
    "                            /* (the window offset) */\n"
    "        float palIdx = texture2D(uAtlas, atlasUV).r * 255.0;\n"
    /* Chroma key: atlas texel 0 = transparent.
       Only INCRUST types have chroma key. */
    "        if (chromaKey != 0 && palIdx < 0.5) discard;\n"
    /* (the fog fillers' texel through the current CLUT row, Fill_Logical_Palette -- Filler_TextureFog) */
    "        if (fogRow >= 0.0) {\n"
    "            palIdx = texture2D(uCLUT, vec2((floor(palIdx + 0.5) + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;\n"
    "            palIdx = floor(palIdx + 0.5);\n"
    "        }\n"
    "        color = texture2D(uPalette,\n"
    "                 vec2((palIdx + 0.5) / 256.0, 0.5));\n"
    "    } else if (polyMode == 5) {\n"
    /* Texture Z Fog Smooth (type 24, e.g. sea/sky):
       SW Filler_TextureZFogSmoothZBuf / ...NZW use a fixed CLUT base
       (PtrCLUTFog + 12*256) plus a per-pixel distance-based fog row,
       IGNORING Pt_Light entirely.  Replicating the SW math:
       zBufVal = interpolated Pt_ZO (the batch aZ), affine across the
                 screen as the SW Z-buffer is: on a sky or sea quad that
                 runs to the horizon a perspective-correct Z is far
                 nearer over most of it, and the fog would thin to clouds
                 where the SW fills the fog colour
       fogDist = max(zBufVal - Fill_ScaledFogNear, 0)
       fogRow  = (fogDist * Fill_Fog_Factor) >> 8, masked & 0xF000
       CLUT index = PtrCLUTFog + 12*256 + fogRow + texel
       As a CLUT row: (12*256 + fogRow)/256 = 12 + fogRow/256, where
       fogRow/256 = ((fogDist * Fill_Fog_Factor) >> 16) & 0xF0.
       uFogRowScale = Fill_Fog_Factor / 65536, so
        floor(zDist * uFogRowScale) = (fogDist * Fill_Fog_Factor) >> 16. */
    "        tc = tc / 256.0;\n"
    "        float widthMask = mod(vRepMask, 256.0);\n"
    "        float heightMask = floor(vRepMask / 256.0);\n"
    "        float wrappedU = mod(tc.x, widthMask + 1.0);\n"
    "        float wrappedV = mod(tc.y, heightMask + 1.0);\n"
    "        vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);\n"
    "                            /* (the window offset) */\n"
    "        float texel = texture2D(uAtlas, atlasUV).r * 255.0;\n"
    /* Chroma key: type 24 is non-INCRUST (bit 2 clear), so index 0 is
       written unconditionally — no discard here. */
    "        float fogDist = max(vZ - uScaledFogNear, 0.0);\n"
    "        float fogRow16 = floor(fogDist * uFogRowScale);\n"
    "        float clutRow = 12.0 + floor(mod(fogRow16, 256.0) / 16.0) * 16.0;\n"
    "        color = clutLookup(texel, clutRow);\n"
    "    } else if (polyMode == 6) {\n"
    /* Scene shadow span: flat black alpha-blended at flatColor alpha. The
       alpha is the CLUT row's average luminance loss (see Common_ShadowAlpha),
       so blending shadow * (1 - alpha) matches the ShadeBoxBlk darkening. */
    /* (flatRow >= 0: a tint's spans, GpuRenderer_TintBegin -- that palette colour at the alpha, not black) */
    "        color = flatRow >= 0.0 ? vec4(texture2D(uPalette, vec2((flatRow + 0.5) / 256.0, 0.5)).rgb, flatColor)\n"
    "                               : vec4(0.0, 0.0, 0.0, flatColor);\n"
    "    } else if (polyMode == 7) {\n"
    /* Brick atlas: R = palette index, G = valid (AffGraph RLE skip).
       NEAREST only; MapU/MapV are absolute texel coords. LUMINANCE_ALPHA
       packs index in .r and valid in .a. The valid byte is 0 or 1 (not
       0 or 255), so after UNORM normalize the flag is 0.0 or 1/255 —
       compare against half a step, not 0.5, or every brick discards. */
    "        vec2 uv = vTexCoord / uBrickSize;\n"
    "        vec2 t = texture2D(uAtlas, uv).ra;\n"
    "        if (t.y < (0.5 / 255.0)) discard;\n"
    "        color = texture2D(uPalette, vec2((t.x * 255.0 + 0.5) / 256.0, 0.5));\n"
    "    } else if (polyMode == 8) {\n"
    /* Blend sprite (EXTRA_TRANSPARENT): integer ScaleSpriteTransp
       equivalent. vTexCoord is the local rect pixel coordinate; the CPU
       walk put the sampled source index (.r) and the live Log index (.a)
       in uBlendSrcLog, the scene's pre-draw destination index sits in
       uBlendDst.a (Log wins where the software path read Log), and
       uTransPal is the 64 KB transpTable (row = source, column =
       destination). Palette index 0 is skipped by the software walk —
       discard reproduces that. The result color's alpha carries the
       result index so a chained blend sprite sees it as destination. */
    "        vec2 px = floor(vTexCoord);\n"
    "        vec2 sl = texture2D(uBlendSrcLog,\n"
    "                            (px + 0.5) / vec2(uBlendLogW, uBlendLogH)).ra;\n"
    "        float srcIdx = floor(sl.x * 255.0 + 0.5);\n"
    "        if (srcIdx < 0.5) discard;\n"
    "        float logIdx = floor(sl.y * 255.0 + 0.5);\n"
    /* (uBlendDst's rows bottom-up from its corner, as GL_TargetCopyColorRect copies them, in a page that may be larger than the rect:
       the rect's row py at uBlendRectH - py up it) */
    "        vec2 dq = vec2((px.x + 0.5) / uBlendDstW, (uBlendRectH - (px.y + 0.5)) / uBlendDstH);\n"
    "        float dstIdx = floor(texture2D(uBlendDst, dq)\n"
    "                              .a * 255.0 + 0.5);\n"
    "        if (logIdx >= 0.5) dstIdx = logIdx;\n"
    "        float result = floor(texture2D(uTransPal,\n"
    "                                       vec2((dstIdx + 0.5) / 256.0,\n"
    "                                            (srcIdx + 0.5) / 256.0))\n"
    "                                 .r * 255.0 + 0.5);\n"
    "        color = texture2D(uPalette, vec2((result + 0.5) / 256.0, 0.5));\n"
    "        color.a = result / 255.0;\n"
    "    } else {\n"
    /* Gouraud table (types 6/7): CLUT lookup, color = column.
       Same +128 rounding bias as polyMode 0 (and the same dither, type 7). */
    "        float gouraudRow = lightRow + clutBase;\n"
    "        vec2 clutUV = vec2((flatColor + 0.5) / 256.0,\n"
    "                           (gouraudRow + 0.5) / 256.0);\n"
    "        float palIdx = texture2D(uCLUT, clutUV).r * 255.0;\n"
    "        color = texture2D(uPalette,\n"
    "                 vec2((palIdx + 0.5) / 256.0, 0.5));\n"
    "    }\n"
    /* TRAME stipple: discard every other fragment (50% coverage) */
    "    if (alphaMode == 2) {\n"
    "        if (mod(floor(gl_FragCoord.x) + floor(gl_FragCoord.y), 2.0) < 1.0)\n"
    "            discard;\n"
    "    }\n"
    /* TRANS (blend 2, written whole): the index under the pixel -- the target's alpha, from the copy the backend made -- its low
       nibble in the polygon's colour band, as the software's Filler_Transparent. (TRAME's kept pixels are drawn unblended, opaque as
       the software's, their alpha the palette's: their own index.) */
    "    if (alphaMode == 1) {\n"
    "        float under = floor(texture2D(uTransDst, gl_FragCoord.xy / uTransDstSize).a * 255.0 + 0.5);\n"
    "        float res = mod(under, 16.0) + floor(flatColor / 16.0) * 16.0;\n"
    "        color = texture2D(uPalette, vec2((res + 0.5) / 256.0, 0.5));\n"
    "    }\n"
    "    gl_FragColor = color;\n"
    "}\n";

/* ── GL state — present shader ──────────────────────────────────────────── */

static GLuint s_program = 0;
static GLuint s_vbo = 0;
static GLuint s_fboVbo = 0;         /* non-flipped UV quad for FBO→screen draw */
static GLuint s_overlayTex = 0;     /* present texture (Log: ARGB or R8 indices) */
static S32 s_overlayIndexed = 0;    /* format of s_overlayTex (recreate on switch) */
static S32 s_overlayFullUpload = 0; /* fresh texture: contents undefined */
static GLint s_uTexLoc = -1;
static GLint s_uPaletteLoc = -1;
static GLint s_uIndexedLoc = -1;
static GLint s_uLinearLoc = -1;
static GLint s_uOpaqueRectLoc = -1;
static GLint s_uSizeLoc = -1;
static GLint s_uDrawnPalLoc = -1;  /* the scene palette fix (SetSceneDrawnPalette) */
static GLint s_uSceneFixLoc = -1;
static GLint s_uSceneSizeLoc = -1;
static GLuint s_terrainPalTex = 0;  /* (the palette the stored terrain was drawn with: GL_TargetRestoreTerrainFrom) */
static GLint s_uSceneBoxLoc = -1;   /* (the scene's box filter at render quality 2 and 4: GLSL_SCENE_BOX) */
static GLuint s_drawnPalTex = 0;    /* 256x1: the palette the target was drawn with, while this frame's differs */
static S32 s_sceneFix = 0;
static GLint s_aPosLoc = -1;
static GLint s_aTexCoordLoc = -1;
static U32 s_texWidth = 0; /* present surface size (engine pixel space) */
static U32 s_texHeight = 0;
static S32 s_initialized = 0;

/* ── GL state — CLUT shader ─────────────────────────────────────────────── */

static GLuint s_clutProgram = 0;
static GLint s_clut_aPos = -1;
static GLint s_clut_aTexCoord = -1;
static GLint s_clut_aLight = -1;
static GLint s_clut_aZ = -1;
static GLint s_clut_aRepMask = -1;
static GLint s_clut_aTexOffset = -1;
static GLint s_clut_aMode = -1;
static GLint s_clut_aFlat = -1;
static GLint s_clut_aFlags = -1;
static GLint s_clut_aSlot = -1;
static GLint s_clut_aUVBox = -1;
static GLint s_clut_aRowHalf = -1; /* (the polygon's CLUT base row and its box's half: GpuVertex.ClutRow, Half) */
static GLint s_clut_uAtlasSlots = -1;
static GLint s_clut_uPerVertex = -1;
static GLint s_clut_uAtlas = -1;
static GLint s_clut_uCLUT = -1;
static GLint s_clut_uPalette = -1;
static GLint s_clut_uScreenScale = -1;
static GLint s_clut_uRowShift = -1;
static GLint s_clut_uPolyMode = -1;
static GLint s_clut_uFlatColor = -1;
static GLint s_clut_uCLUTBaseRow = -1;
static GLint s_clut_uFlatRow = -1;
static GLint s_clut_uCut = -1;      /* (the cut-away's circle: GpuDrawParams.cut) */
static GLint s_clut_uCutInner = -1;
static GLint s_clut_uScaledFogNear = -1;
static GLint s_clut_uFogRowScale = -1;
static GLint s_clut_uAlphaMode = -1;
static GLint s_clut_uBilinear = -1;
static GLint s_clut_uChromaKey = -1;
static GLint s_clut_uPerspCorrect = -1;
static GLint s_clut_uBrickSize = -1;
static GLint s_clut_uBlendSrcLog = -1;
static GLint s_clut_uBlendDst = -1;
static GLint s_clut_uTransPal = -1;
static GLint s_clut_uBlendLogW = -1;
static GLint s_clut_uBlendLogH = -1;
static GLint s_clut_uBlendDstW = -1;
static GLint s_clut_uBlendDstH = -1;
static GLint s_clut_uBlendRectH = -1;

/* ── GL state — textures ────────────────────────────────────────────────── */

static GLuint s_atlasTex = 0;       /* the atlas: s_atlasSlots pages of 256×256 LUMINANCE stacked, 256 x 256*slots */
/* Pages stacked in one texture, so a batch spans pages: Polar Island's frame goes back and forth between the ground's page and its
   decor objects' pages cube after cube, and with one page each switch ended a batch and wrote the texture again (2026-11-18,
   LBA Assembler). The common layer keeps which page is in which slot (Common_AtlasSlot). */
#define GL_ATLAS_SLOTS_MAX 16
#define GL_ATLAS_BYTES (256 * 256)
static U32 s_atlasSlots = 1;
static U8 s_atlasStage[GL_ATLAS_BYTES];
extern "C" U8 *ObjPtrMap; /* LIB386/OBJECT/AFF_OBJ.CPP: the current object's texture page */
static GLuint s_clutTex = 0;        /* 256×256 LUMINANCE (full fog table) */
static GLuint s_paletteTex = 0;     /* 256×1 BGRA, alpha 0xFF except index 0 (present) */
static GLuint s_clutPaletteTex = 0; /* 256×1 BGRA, alpha = palette index (scene FBO) */
static GLuint s_brickTex = 0;       /* brick atlas, LUMINANCE_ALPHA (GpuScene) */
static U32 s_brickTexW = 0;
static U32 s_brickTexH = 0;
static GLuint s_spriteTex = 0; /* sprite atlas, LUMINANCE_ALPHA (GpuScene) */
static U32 s_spriteTexW = 0;
static U32 s_spriteTexH = 0;
static GLuint s_transPalTex = 0; /* 256×256 LUMINANCE blend table (mode 8) */
static GLuint s_blendLogTex = 0; /* full-screen LUMINANCE_ALPHA src/Log (mode 8) */
static U32 s_blendLogW = 0;
static U32 s_blendLogH = 0;
static GLuint s_blendDstTex = 0; /* full-screen BGRA dst rect copy (mode 8) */
static GLuint s_transDstTex = 0; /* the whole target copied before a TRANS batch: its alpha the index under each pixel */
static U32 s_transDstW = 0, s_transDstH = 0;
static GLint s_clut_uTransDst = -1;
static GLint s_clut_uTransDstSize = -1;
static U32 s_blendDstW = 0;
static U32 s_blendDstH = 0;
static U32 s_blendDstScale = 1; /* the target's supersample at the last copy */
static U8 *s_blendReadback = NULL; /* rect staging for TargetCopyColorRect */
static U32 s_blendReadbackBytes = 0;
static U8 *s_uploadScratch = NULL; /* repacked present rows (GLES drivers
                                      without a row stride or BGRA source) */
static U32 s_uploadScratchBytes = 0;

/* ── GL state — batch VBO ───────────────────────────────────────────────── */

static const U32 BATCH_MAX_VERTS = 4096; /* matches the common-layer budget */
static GLuint s_batchVBO = 0;

/* ── GL state — FBO (offscreen target for 3D, SSAA-scaled) ──────────────── */
static GLuint s_fbo = 0;
static GLuint s_fboColorTex = 0;
static GLuint s_fboDepthRbo = 0;
static U32 s_fboWidth = 0;
static U32 s_fboHeight = 0;

/* Terrain snapshot (see GpuRenderer_SnapshotTerrain/RestoreTerrain): colour +
   depth textures the size of the FBO. The colour is copied back over the FBO
   at the head of each AFF_OBJETS exterior frame so the static camera scrubs
   the previous frame's shadow/animated-poly paint; the depth texture keeps the
   stored copy a faithful post-terrain-pass state, even though restore never
   reads it back (the FBO's own depth is unwritten between the two calls). */
static GLuint s_terrainColorTex = 0;
static GLuint s_terrainDepthTex = 0;

/* ── Fullscreen quad: position (x,y) + texcoord (u,v) ───────────────────── */

/* 2D overlay quad — V is flipped because glTexSubImage2D uploads row 0
   (game Y=0, top of screen) at texture V=0 (bottom in OpenGL). Flipping V
   here maps game Y=0 → screen top. */
static const GLfloat s_quadVerts[] = {
    /* pos       texcoord */
    -1.0f, -1.0f, 0.0f, 1.0f, /* bottom-left  (flip Y: texcoord 1.0) */
    1.0f, -1.0f, 1.0f, 1.0f,  /* bottom-right */
    -1.0f, 1.0f, 0.0f, 0.0f,  /* top-left      (flip Y: texcoord 0.0) */
    1.0f, 1.0f, 1.0f, 0.0f,   /* top-right */
};

/* FBO quad — V is NOT flipped. The CLUT vertex shader already maps game
   Y=0 → FBO top (clip Y=+1), so V=1.0 at screen top samples the FBO
   correctly without an extra flip. */
static const GLfloat s_fboQuadVerts[] = {
    /* pos       texcoord */
    -1.0f, -1.0f, 0.0f, 0.0f, /* bottom-left  (V=0.0 = FBO bottom) */
    1.0f, -1.0f, 1.0f, 0.0f,  /* bottom-right */
    -1.0f, 1.0f, 0.0f, 1.0f,  /* top-left      (V=1.0 = FBO top) */
    1.0f, 1.0f, 1.0f, 1.0f,   /* top-right */
};

/* ── Shader helpers ─────────────────────────────────────────────────────── */

static GLuint CompileShader(GLenum type, const char *src) {
    GLuint shader = glCreateShader(type);
    if (shader == 0) {
        Log_Warn("[GL] glCreateShader failed (%s)",
                 type == GL_VERTEX_SHADER ? "vertex" : "fragment");
        return 0;
    }
    glShaderSource(shader, 1, &src, NULL);
    glCompileShader(shader);

    GLint ok = 0;
    glGetShaderiv(shader, GL_COMPILE_STATUS, &ok);
    if (!ok) {
        /* The driver is the only one who knows which line of this dialect's
           source it rejected; without the log a failed context looks like a
           bare "CreateContext failed". */
        char info[512];
        info[0] = '\0';
        glGetShaderInfoLog(shader, sizeof(info), NULL, info);
        Log_Warn("[GL] %s shader compile failed: %s",
                 type == GL_VERTEX_SHADER ? "vertex" : "fragment", info);
        glDeleteShader(shader);
        return 0;
    }
    return shader;
}

static GLuint LinkProgram(GLuint vert, GLuint frag) {
    GLuint prog = glCreateProgram();
    if (prog == 0) {
        return 0;
    }
    glAttachShader(prog, vert);
    glAttachShader(prog, frag);
    glLinkProgram(prog);

    GLint ok = 0;
    glGetProgramiv(prog, GL_LINK_STATUS, &ok);
    if (!ok) {
        char info[512];
        info[0] = '\0';
        glGetProgramInfoLog(prog, sizeof(info), NULL, info);
        Log_Warn("[GL] program link failed: %s", info);
        glDeleteProgram(prog);
        return 0;
    }
    return prog;
}

/* ── FBO helpers (SSAA) ─────────────────────────────────────────────────── */

static void GL_DestroyFBO(void) {
    if (s_terrainColorTex) {
        glDeleteTextures(1, &s_terrainColorTex);
        s_terrainColorTex = 0;
    }
    if (s_terrainDepthTex) {
        glDeleteTextures(1, &s_terrainDepthTex);
        s_terrainDepthTex = 0;
    }
    if (s_fbo) {
        glDeleteFramebuffers(1, &s_fbo);
        s_fbo = 0;
    }
    if (s_fboColorTex) {
        glDeleteTextures(1, &s_fboColorTex);
        s_fboColorTex = 0;
    }
    if (s_fboDepthRbo) {
        glDeleteRenderbuffers(1, &s_fboDepthRbo);
        s_fboDepthRbo = 0;
    }
    s_fboWidth = 0;
    s_fboHeight = 0;
}

static void GL_CreateFBO(U32 width, U32 height) {
    GL_DestroyFBO();

    /* Color texture attachment */
    glGenTextures(1, &s_fboColorTex);
    glBindTexture(GL_TEXTURE_2D, s_fboColorTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)width, (GLsizei)height, 0,
                 GL_RGBA, GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);

    /* Depth renderbuffer attachment */
    glGenRenderbuffers(1, &s_fboDepthRbo);
    glBindRenderbuffer(GL_RENDERBUFFER, s_fboDepthRbo);
    /* (16 bits, one step per Z unit over the whole range: see the CLUT vertex shader. 24 bits read back as 16 cost the driver a
       conversion of every pixel, about 2 ms a frame at 848x480.) */
    glRenderbufferStorage(GL_RENDERBUFFER, GL_DEPTH_COMPONENT16,
                          (GLsizei)width, (GLsizei)height);
    glBindRenderbuffer(GL_RENDERBUFFER, 0);

    /* Framebuffer object */
    glGenFramebuffers(1, &s_fbo);
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glFramebufferTexture2D(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D,
                           s_fboColorTex, 0);
    glFramebufferRenderbuffer(GL_FRAMEBUFFER, GL_DEPTH_ATTACHMENT,
                              GL_RENDERBUFFER, s_fboDepthRbo);

    GLenum status = glCheckFramebufferStatus(GL_FRAMEBUFFER);
    if (status != GL_FRAMEBUFFER_COMPLETE) {
        GL_DestroyFBO();
        glBindFramebuffer(GL_FRAMEBUFFER, 0);
        return;
    }

    glBindFramebuffer(GL_FRAMEBUFFER, 0);
    s_fboWidth = width;
    s_fboHeight = height;

    /* Terrain snapshot textures at the FBO size. The depth texture needs
       depth-texture support (GL 2.0 core on desktop, GL_OES_depth_texture on
       GLES — universal on Android); a device without it fails the depth copy
       only, which costs the stored depth, never the colour restore. */
    glGenTextures(1, &s_terrainColorTex);
    glBindTexture(GL_TEXTURE_2D, s_terrainColorTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)width, (GLsizei)height, 0,
                 GL_RGBA, GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);

#ifndef USE_GLES2
    /* GLES 2.0 has no depth copy — glCopyTexSubImage2D reads the colour
       attachment there — so a depth texture would be allocated and never
       written. Nothing samples it (restore paints colour only), so the
       dialect simply skips it; the s_terrainDepthTex test in the snapshot
       keeps the copy out. */
    glGenTextures(1, &s_terrainDepthTex);
    glBindTexture(GL_TEXTURE_2D, s_terrainDepthTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_DEPTH_COMPONENT16, (GLsizei)width,
                 (GLsizei)height, 0, GL_DEPTH_COMPONENT, GL_UNSIGNED_INT, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);
#endif
}

/* ── Context lifecycle ──────────────────────────────────────────────────── */

/* Whole-token search of the context's extension string: a bare strstr would
   report GL_FOO_bar when asked for GL_FOO. (Both dialects: the GLES probes
   below, and the driver's debug output in the diagnostics at the end.) */
static S32 GL_ExtensionPresent(const char *name) {
    const char *exts = (const char *)glGetString(GL_EXTENSIONS);
    const size_t len = strlen(name);
    const char *p = exts;

    if (p == NULL || len == 0) {
        return 0;
    }
    while (*p != '\0') {
        while (*p == ' ') {
            p++;
        }
        if (strncmp(p, name, len) == 0 && (p[len] == ' ' || p[len] == '\0')) {
            return 1;
        }
        while (*p != '\0' && *p != ' ') {
            p++;
        }
    }
    return 0;
}

static S32 GL_CreateContext(U32 resX, U32 resY) {
    if (s_initialized) {
        return TRUE;
    }

    if (!Window_CreateGLContext()) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
#ifdef LBA2_GL_LOADER
    if (!GL_LoadEntryPoints()) {
        Log_Warn("[GL] OpenGL 2.0 entry points missing: the GL renderer can't start");
        Window_DestroyGLContext();
        return FALSE;
    }
#endif

    Log_Info("[GL] Initializing renderer (%ux%u)...", resX, resY);

#ifdef USE_GLES2
    /* Probed with the context current, before the first upload consults them.
       Both features have a CPU-side substitute below; the log says which one
       this driver will run. */
    s_capsBgra = GL_ExtensionPresent("GL_EXT_texture_format_BGRA8888");
    s_capsRowLength = GL_ExtensionPresent("GL_EXT_unpack_subimage");
    Log_Info("[GL] GLES 2.0 dialect: BGRA sources %s, row-stride uploads %s",
             s_capsBgra ? "native" : "CPU swizzle",
             s_capsRowLength ? "native" : "CPU repack");
    Log_Info("[GL] GLES 2.0 dialect: no depth readback (glReadPixels takes "
             "colour only) and no terrain depth snapshot (glCopyTexSubImage2D "
             "reads colour only)");
#endif

    /* ── Compile present shader ── */
    GLuint vert = CompileShader(GL_VERTEX_SHADER, s_vertSrc);
    GLuint frag = CompileShader(GL_FRAGMENT_SHADER, s_fragSrc);
    if (vert == 0 || frag == 0) {
        return FALSE;
    }

    s_program = LinkProgram(vert, frag);
    glDeleteShader(vert);
    glDeleteShader(frag);
    if (s_program == 0) {
        return FALSE;
    }

    s_uTexLoc = glGetUniformLocation(s_program, "uTex");
    s_uPaletteLoc = glGetUniformLocation(s_program, "uPalette");
    s_uIndexedLoc = glGetUniformLocation(s_program, "uIndexed");
    s_uLinearLoc = glGetUniformLocation(s_program, "uLinear");
    s_uOpaqueRectLoc = glGetUniformLocation(s_program, "uOpaqueRect");
    s_uSizeLoc = glGetUniformLocation(s_program, "uSize");
    s_uDrawnPalLoc = glGetUniformLocation(s_program, "uDrawnPal");
    s_uSceneFixLoc = glGetUniformLocation(s_program, "uSceneFix");
    s_uSceneSizeLoc = glGetUniformLocation(s_program, "uSceneSize");
    s_uSceneBoxLoc = glGetUniformLocation(s_program, "uSceneBox");
    s_aPosLoc = glGetAttribLocation(s_program, "aPos");
    s_aTexCoordLoc = glGetAttribLocation(s_program, "aTexCoord");

    /* ── Compile CLUT shader ── */
    GLuint clutVert = CompileShader(GL_VERTEX_SHADER, s_clutVertSrc);
    GLuint clutFrag = CompileShader(GL_FRAGMENT_SHADER, s_clutFragSrc);
    if (clutVert == 0 || clutFrag == 0) {
        return FALSE;
    }

    s_clutProgram = LinkProgram(clutVert, clutFrag);
    glDeleteShader(clutVert);
    glDeleteShader(clutFrag);
    if (s_clutProgram == 0) {
        return FALSE;
    }

    s_clut_aPos = glGetAttribLocation(s_clutProgram, "aPos");
    s_clut_aTexCoord = glGetAttribLocation(s_clutProgram, "aTexCoord");
    s_clut_aLight = glGetAttribLocation(s_clutProgram, "aLight");
    s_clut_aZ = glGetAttribLocation(s_clutProgram, "aZ");
    s_clut_aRepMask = glGetAttribLocation(s_clutProgram, "aRepMask");
    s_clut_aTexOffset = glGetAttribLocation(s_clutProgram, "aTexOffset");
    s_clut_aMode = glGetAttribLocation(s_clutProgram, "aMode");
    s_clut_aFlat = glGetAttribLocation(s_clutProgram, "aFlat");
    s_clut_aFlags = glGetAttribLocation(s_clutProgram, "aFlags");
    s_clut_aSlot = glGetAttribLocation(s_clutProgram, "aSlot");
    s_clut_aUVBox = glGetAttribLocation(s_clutProgram, "aUVBox");
    s_clut_aRowHalf = glGetAttribLocation(s_clutProgram, "aRowHalf");
    s_clut_uAtlasSlots = glGetUniformLocation(s_clutProgram, "uAtlasSlots");
    s_clut_uPerVertex = glGetUniformLocation(s_clutProgram, "uPerVertex");
    s_clut_uPerspCorrect = glGetUniformLocation(s_clutProgram, "uPerspCorrect");
    s_clut_uAtlas = glGetUniformLocation(s_clutProgram, "uAtlas");
    s_clut_uCLUT = glGetUniformLocation(s_clutProgram, "uCLUT");
    s_clut_uPalette = glGetUniformLocation(s_clutProgram, "uPalette");
    s_clut_uScreenScale = glGetUniformLocation(s_clutProgram, "uScreenScale");
    s_clut_uRowShift = glGetUniformLocation(s_clutProgram, "uRowShift");
    s_clut_uPolyMode = glGetUniformLocation(s_clutProgram, "uPolyMode");
    s_clut_uFlatColor = glGetUniformLocation(s_clutProgram, "uFlatColor");
    s_clut_uCLUTBaseRow = glGetUniformLocation(s_clutProgram, "uCLUTBaseRow");
    s_clut_uFlatRow = glGetUniformLocation(s_clutProgram, "uFlatRow");
    s_clut_uCut = glGetUniformLocation(s_clutProgram, "uCut");
    s_clut_uCutInner = glGetUniformLocation(s_clutProgram, "uCutInner");
    s_clut_uScaledFogNear = glGetUniformLocation(s_clutProgram, "uScaledFogNear");
    s_clut_uFogRowScale = glGetUniformLocation(s_clutProgram, "uFogRowScale");
    s_clut_uAlphaMode = glGetUniformLocation(s_clutProgram, "uAlphaMode");
    s_clut_uBilinear = glGetUniformLocation(s_clutProgram, "uBilinear");
    s_clut_uChromaKey = glGetUniformLocation(s_clutProgram, "uChromaKey");
    s_clut_uBrickSize = glGetUniformLocation(s_clutProgram, "uBrickSize");
    s_clut_uBlendSrcLog = glGetUniformLocation(s_clutProgram, "uBlendSrcLog");
    s_clut_uBlendDst = glGetUniformLocation(s_clutProgram, "uBlendDst");
    s_clut_uTransDst = glGetUniformLocation(s_clutProgram, "uTransDst");
    s_clut_uTransDstSize = glGetUniformLocation(s_clutProgram, "uTransDstSize");
    s_clut_uTransPal = glGetUniformLocation(s_clutProgram, "uTransPal");
    s_clut_uBlendLogW = glGetUniformLocation(s_clutProgram, "uBlendLogW");
    s_clut_uBlendLogH = glGetUniformLocation(s_clutProgram, "uBlendLogH");
    s_clut_uBlendDstW = glGetUniformLocation(s_clutProgram, "uBlendDstW");
    s_clut_uBlendDstH = glGetUniformLocation(s_clutProgram, "uBlendDstH");
    s_clut_uBlendRectH = glGetUniformLocation(s_clutProgram, "uBlendRectH");

    Log_Info("[GL] CLUT shader compiled OK (aPos=%d aTexCoord=%d aLight=%d "
             "aZ=%d aRepMask=%d uAtlas=%d uCLUT=%d uPalette=%d uScreenScale=%d).",
             s_clut_aPos, s_clut_aTexCoord, s_clut_aLight, s_clut_aZ,
             s_clut_aRepMask,
             s_clut_uAtlas, s_clut_uCLUT, s_clut_uPalette,
             s_clut_uScreenScale);

    /* ── Create VBOs ── */
    /* Present quad VBO (static) — flipped UVs for 2D overlay */
    glGenBuffers(1, &s_vbo);
    glBindBuffer(GL_ARRAY_BUFFER, s_vbo);
    glBufferData(GL_ARRAY_BUFFER, sizeof(s_quadVerts), s_quadVerts,
                 GL_STATIC_DRAW);
    glBindBuffer(GL_ARRAY_BUFFER, 0);

    /* FBO quad VBO (static) — non-flipped UVs for FBO→screen */
    glGenBuffers(1, &s_fboVbo);
    glBindBuffer(GL_ARRAY_BUFFER, s_fboVbo);
    glBufferData(GL_ARRAY_BUFFER, sizeof(s_fboQuadVerts), s_fboQuadVerts,
                 GL_STATIC_DRAW);
    glBindBuffer(GL_ARRAY_BUFFER, 0);

    /* Batch VBO for 3D triangles (dynamic) */
    glGenBuffers(1, &s_batchVBO);
    glBindBuffer(GL_ARRAY_BUFFER, s_batchVBO);
    glBufferData(GL_ARRAY_BUFFER, BATCH_MAX_VERTS * sizeof(GpuVertex), NULL, GL_DYNAMIC_DRAW);
    glBindBuffer(GL_ARRAY_BUFFER, 0);

    /* ── Create fixed-role textures ── */
    /* Atlas texture: the page slots stacked (256 x 256*slots, 8-bit LUMINANCE), as many as the driver's largest texture allows */
    {
        GLint maxSize = 0;
        glGetIntegerv(GL_MAX_TEXTURE_SIZE, &maxSize);
        s_atlasSlots = (U32)(maxSize / 256);
        if (s_atlasSlots > GL_ATLAS_SLOTS_MAX) {
            s_atlasSlots = GL_ATLAS_SLOTS_MAX;
        }
        if (s_atlasSlots < 1) {
            s_atlasSlots = 1;
        }
    }
    glGenTextures(1, &s_atlasTex);
    glBindTexture(GL_TEXTURE_2D, s_atlasTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE, 256, (GLsizei)(256 * s_atlasSlots), 0, GL_LUMINANCE,
                 GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);
    Log_Info("[GL] atlas: %u page slots", s_atlasSlots);

    /* CLUT texture (256×256, 8-bit LUMINANCE — full fog table) */
    glGenTextures(1, &s_clutTex);
    glBindTexture(GL_TEXTURE_2D, s_clutTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE, 256, 256, 0, GL_LUMINANCE,
                 GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);

    /* Palette texture (256×1, BGRA — paletteLUT). Present overlay: alpha
       0xFF except index 0 (the Log transparency hole). */
    glGenTextures(1, &s_paletteTex);
    glBindTexture(GL_TEXTURE_2D, s_paletteTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, 256, 1, 0, BgraSrcFormat(),
                 GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);

    /* Scene palette (256×1, BGRA — alpha byte = palette index). The clut
       program resolves every opaque mode through this copy so the FBO's
       alpha channel carries the destination index mode 8 blends against;
       present keeps the copy above because its overlay blend treats
       alpha 0 as the Log transparency hole. */
    glGenTextures(1, &s_clutPaletteTex);
    glBindTexture(GL_TEXTURE_2D, s_clutPaletteTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, 256, 1, 0, BgraSrcFormat(),
                 GL_UNSIGNED_BYTE, NULL);
    glBindTexture(GL_TEXTURE_2D, 0);

    /* TransPal blend table (256×256 LUMINANCE): created on first upload. */

    /* Brick atlas: created on first TexUpdateBricks (size varies). */

    /* Present texture: allocated on first upload, at the present size. */

    /* GL state */
    glViewport(0, 0, (GLsizei)resX, (GLsizei)resY);
    glDisable(GL_DEPTH_TEST);
    glDisable(GL_BLEND);

    /* Clear to black so the window is never transparent/garbage before the
       first Present call.  Depth clear to 0.0 matches GL_GEQUAL convention
       (closer objects have higher depth values). */
    glClearColor(0.0f, 0.0f, 0.0f, 1.0f);
#ifdef USE_GLES2
    glClearDepthf(0.0f);
#else
    glClearDepth(0.0);
#endif
    glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
    Window_GL_SwapWindow();

    s_texWidth = resX;
    s_texHeight = resY;
    s_initialized = 1;
    Log_Info("[GL] Renderer initialized OK.");
    return TRUE;
}

static void GL_ReadDepthDownShutdown(void);   /* (the engine-size depth readback's objects, below) */
static void GL_DestroyContext(void) {
    if (!s_initialized) {
        return;
    }
    /* (the deletes below in the renderer's own context: with SDL's renderer context current they would free its objects of the
       same names instead) */
    if (!Window_GLMakeCurrent()) {
        Log_Warn("[GL] shutting down without the renderer's context current");
    }

    if (s_overlayTex) {
        glDeleteTextures(1, &s_overlayTex);
        s_overlayTex = 0;
    }
    s_overlayIndexed = 0;
    if (s_atlasTex) {
        glDeleteTextures(1, &s_atlasTex);
        s_atlasTex = 0;
    }
    if (s_clutTex) {
        glDeleteTextures(1, &s_clutTex);
        s_clutTex = 0;
    }
    if (s_paletteTex) {
        glDeleteTextures(1, &s_paletteTex);
        if (s_drawnPalTex) {
            glDeleteTextures(1, &s_drawnPalTex);
            s_drawnPalTex = 0;
        }
        if (s_terrainPalTex) {
            glDeleteTextures(1, &s_terrainPalTex);
            s_terrainPalTex = 0;
        }
        s_sceneFix = 0;
        s_paletteTex = 0;
    }
    if (s_clutPaletteTex) {
        glDeleteTextures(1, &s_clutPaletteTex);
        s_clutPaletteTex = 0;
    }
    if (s_transPalTex) {
        glDeleteTextures(1, &s_transPalTex);
        s_transPalTex = 0;
    }
    if (s_blendLogTex) {
        glDeleteTextures(1, &s_blendLogTex);
        s_blendLogTex = 0;
        s_blendLogW = 0;
        s_blendLogH = 0;
    }
    if (s_transDstTex) {
        glDeleteTextures(1, &s_transDstTex);
        s_transDstTex = 0;
        s_transDstW = 0;
        s_transDstH = 0;
    }
    if (s_blendDstTex) {
        glDeleteTextures(1, &s_blendDstTex);
        s_blendDstTex = 0;
        s_blendDstW = 0;
        s_blendDstH = 0;
    }
    if (s_blendReadback) {
        free(s_blendReadback);
        s_blendReadback = NULL;
        s_blendReadbackBytes = 0;
    }
    if (s_brickTex) {
        glDeleteTextures(1, &s_brickTex);
        s_brickTex = 0;
        s_brickTexW = 0;
        s_brickTexH = 0;
    }
    if (s_spriteTex) {
        glDeleteTextures(1, &s_spriteTex);
        s_spriteTex = 0;
        s_spriteTexW = 0;
        s_spriteTexH = 0;
    }
    if (s_vbo) {
        glDeleteBuffers(1, &s_vbo);
        s_vbo = 0;
    }
    if (s_fboVbo) {
        glDeleteBuffers(1, &s_fboVbo);
        s_fboVbo = 0;
    }
    if (s_batchVBO) {
        glDeleteBuffers(1, &s_batchVBO);
        s_batchVBO = 0;
    }
    if (s_program) {
        glDeleteProgram(s_program);
        s_program = 0;
    }
    if (s_clutProgram) {
        glDeleteProgram(s_clutProgram);
        s_clutProgram = 0;
    }
    GL_ReadDepthDownShutdown();

    GL_DestroyFBO();

    Window_DestroyGLContext();
    s_initialized = 0;
    s_texWidth = 0;
    s_texHeight = 0;
    Log_Info("[GL] Renderer shut down.");
}

/* ── Offscreen target (FBO) ─────────────────────────────────────────────── */

/* (each of these with the renderer's own context current, as every other operation: called after a software frame, SDL's renderer
   context was the current one, and the first palette upload went into it -- texture 3 there, GL_INVALID_VALUE, 2026-11-19, found by
   the diagnostics below; into a texture of SDL's own of that name with room, it would have overwritten it) */
static S32 GL_TargetCreate(U32 width, U32 height) {
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
    GL_CreateFBO(width, height);
    return (s_fbo != 0) ? TRUE : FALSE;
}

static void GL_TargetDestroy(void) {
    if (!Window_GLMakeCurrent()) {
        return;
    }
    GL_DestroyFBO();
}

static S32 GL_TargetIsValid(void) {
    return (s_fbo != 0) ? TRUE : FALSE;
}

static void GL_TargetBindClear(U32 rgb) {
    if (!s_initialized) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }

    if (s_fbo) {
        glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
        glViewport(0, 0, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    } else {
        glViewport(0, 0, (GLsizei)s_texWidth, (GLsizei)s_texHeight);
    }

    /* Scene clear RGB (exterior FogCoul): sky gaps outside the drawn
       horizon must match the software Cls fill, not black. Alpha: the top
       byte, the clear's palette index (outdoors FogCoul -- the software Cls
       fills Log with it; interiors 0) -- the index a blend over the sky
       meets, and the one a fade's or a terrain restore's recolouring moves
       the sky by (it was 0: a sky cleared while the palette was black
       stayed black, 2026-11-28). */
    glClearColor((float)((rgb >> 16) & 0xFF) / 255.0f,
                 (float)((rgb >> 8) & 0xFF) / 255.0f,
                 (float)(rgb & 0xFF) / 255.0f,
                 (float)((rgb >> 24) & 0xFF) / 255.0f);
    /* Depth clear to 0.0 matches GL_GEQUAL (closer objects higher). */
#ifdef USE_GLES2
    glClearDepthf(0.0f);
#else
    glClearDepth(0.0);
#endif
    glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
}

static U32 GL_TargetWidth(void) {
    return s_fboWidth;
}

static U32 GL_TargetHeight(void) {
    return s_fboHeight;
}

/* Raw depth readback. Rows come back bottom-up; the common layer flips them
   and applies the aZ inverse. Readable whenever the FBO has a depth buffer,
   so the result is FALSE only when there is none to read — or, on GLES, when
   the API has no depth readback to give. */
static S32 GL_TargetReadDepth(void *depthDst, U32 width, U32 height) {
#ifdef USE_GLES2
    /* GLES 2.0's glReadPixels accepts colour formats only. */
    (void)depthDst;
    (void)width;
    (void)height;
    return FALSE;
#else
    if (!s_initialized || !s_fbo || depthDst == NULL) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glReadPixels(0, 0, (GLsizei)width, (GLsizei)height, GL_DEPTH_COMPONENT,
                 GL_UNSIGNED_SHORT, depthDst);
    return TRUE;
#endif
}

/* The depth read back at the engine's size (render quality 2 or 4, 2026-11-28): the target's depth copied into a texture, a pass at
   the engine's size keeping each block's nearest sample (the greatest window depth: the least Z the common layer's shrink kept) packed
   in a colour's red and green, and that read back -- the whole target was read and shrunk on the CPU, 5.5 ms a frame at quality 4 and
   640x480 (four times that at 1280x720). Desktop only: GLES 2.0 copies no depth. */
#ifndef USE_GLES2
static GLuint s_rbProgram = 0, s_rbFbo = 0, s_rbColorTex = 0, s_rbDepthTex = 0;
static S32 s_rbFailed = 0;
static U32 s_rbW = 0, s_rbH = 0, s_rbSrcW = 0, s_rbSrcH = 0;
static GLint s_rb_aPos = -1, s_rb_uDepth = -1, s_rb_uSrcSize = -1, s_rb_uScale = -1;
static U8 *s_rbPixels = NULL;
static size_t s_rbPixelsSize = 0;
static const char *s_rbVertSrc =
    GLSL_VERT_HEADER
    "attribute vec2 aPos;\n"
    "void main() { gl_Position = vec4(aPos, 0.0, 1.0); }\n";
static const char *s_rbFragSrc =
    GLSL_FRAG_HEADER
    "uniform sampler2D uDepth;\n"
    "uniform vec2 uSrcSize;\n"
    "uniform float uScale;\n"
    "void main() {\n"
    "    vec2 base = floor(gl_FragCoord.xy) * uScale;\n"
    "    float best = 0.0;\n"
    "    for (int j = 0; j < 4; j++) {\n"
    "        for (int i = 0; i < 4; i++) {\n"
    "            if (float(i) < uScale && float(j) < uScale) {\n"
    "                best = max(best, texture2D(uDepth, (base + vec2(float(i), float(j)) + 0.5) / uSrcSize).r);\n"
    "            }\n"
    "        }\n"
    "    }\n"
    "    float d = floor(best * 65535.0 + 0.5);\n"
    "    gl_FragColor = vec4(floor(d / 256.0) / 255.0, mod(d, 256.0) / 255.0, 0.0, 1.0);\n"
    "}\n";

static void GL_ReadDepthDownFree(void) {
    if (s_rbFbo) { glDeleteFramebuffers(1, &s_rbFbo); s_rbFbo = 0; }
    if (s_rbColorTex) { glDeleteTextures(1, &s_rbColorTex); s_rbColorTex = 0; }
    if (s_rbDepthTex) { glDeleteTextures(1, &s_rbDepthTex); s_rbDepthTex = 0; }
    s_rbW = s_rbH = s_rbSrcW = s_rbSrcH = 0;
}
#endif
/* (with the context: its objects go with it -- a renderer switched away and back makes them again) */
static void GL_ReadDepthDownShutdown(void) {
#ifndef USE_GLES2
    GL_ReadDepthDownFree();
    if (s_rbProgram) {
        glDeleteProgram(s_rbProgram);
        s_rbProgram = 0;
    }
    s_rbFailed = 0;
#endif
}

static S32 GL_TargetReadDepthDown(void *depthDst, U32 width, U32 height) {
#ifdef USE_GLES2
    (void)depthDst;
    (void)width;
    (void)height;
    return FALSE;
#else
    if (!s_initialized || !s_fbo || !s_fboVbo || depthDst == NULL || width == 0 || height == 0 || s_rbFailed) {
        return FALSE;
    }
    const U32 scale = s_fboWidth / width;
    if (scale < 2 || scale > 4 || s_fboWidth != width * scale || s_fboHeight != height * scale) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
    if (!s_rbProgram) {
        GLuint vert = CompileShader(GL_VERTEX_SHADER, s_rbVertSrc);
        GLuint frag = CompileShader(GL_FRAGMENT_SHADER, s_rbFragSrc);
        if (vert && frag) s_rbProgram = LinkProgram(vert, frag);
        if (vert) glDeleteShader(vert);
        if (frag) glDeleteShader(frag);
        if (!s_rbProgram) {
            s_rbFailed = 1;
            Log_Warn("[GL] the depth read back at the engine's size: no program -- the whole target is read instead");
            return FALSE;
        }
        s_rb_aPos = glGetAttribLocation(s_rbProgram, "aPos");
        s_rb_uDepth = glGetUniformLocation(s_rbProgram, "uDepth");
        s_rb_uSrcSize = glGetUniformLocation(s_rbProgram, "uSrcSize");
        s_rb_uScale = glGetUniformLocation(s_rbProgram, "uScale");
    }
    if (s_rbW != width || s_rbH != height || s_rbSrcW != s_fboWidth || s_rbSrcH != s_fboHeight) {
        GL_ReadDepthDownFree();
        glGenTextures(1, &s_rbDepthTex);
        glBindTexture(GL_TEXTURE_2D, s_rbDepthTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
        glTexImage2D(GL_TEXTURE_2D, 0, GL_DEPTH_COMPONENT16, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight, 0, GL_DEPTH_COMPONENT,
                     GL_UNSIGNED_INT, NULL);
        glGenTextures(1, &s_rbColorTex);
        glBindTexture(GL_TEXTURE_2D, s_rbColorTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)width, (GLsizei)height, 0, GL_RGBA, GL_UNSIGNED_BYTE, NULL);
        glBindTexture(GL_TEXTURE_2D, 0);
        glGenFramebuffers(1, &s_rbFbo);
        glBindFramebuffer(GL_FRAMEBUFFER, s_rbFbo);
        glFramebufferTexture2D(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D, s_rbColorTex, 0);
        const GLenum status = glCheckFramebufferStatus(GL_FRAMEBUFFER);
        glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
        if (status != GL_FRAMEBUFFER_COMPLETE) {
            GL_ReadDepthDownFree();
            s_rbFailed = 1;
            Log_Warn("[GL] the depth read back at the engine's size: its framebuffer is incomplete (0x%x) -- the whole target is read instead",
                     (unsigned)status);
            return FALSE;
        }
        s_rbW = width;
        s_rbH = height;
        s_rbSrcW = s_fboWidth;
        s_rbSrcH = s_fboHeight;
        Log_Info("[GL] the depth read back at the engine's size: %ux%u from %ux%u", (unsigned)width, (unsigned)height,
                 (unsigned)s_fboWidth, (unsigned)s_fboHeight);
    }
    const size_t need = (size_t)width * height * 4;
    if (s_rbPixelsSize < need) {
        free(s_rbPixels);
        s_rbPixels = (U8 *)malloc(need);
        s_rbPixelsSize = s_rbPixels ? need : 0;
        if (!s_rbPixels) return FALSE;
    }

    const GLboolean scissor = glIsEnabled(GL_SCISSOR_TEST);
    /* the target's depth into the texture */
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glActiveTexture(GL_TEXTURE0);
    glBindTexture(GL_TEXTURE_2D, s_rbDepthTex);
    glCopyTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 0, 0, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    /* each block's nearest, at the engine's size */
    glBindFramebuffer(GL_FRAMEBUFFER, s_rbFbo);
    glViewport(0, 0, (GLsizei)width, (GLsizei)height);
    glDisable(GL_SCISSOR_TEST);
    glDisable(GL_BLEND);
    glDisable(GL_DEPTH_TEST);
    glDepthMask(GL_FALSE);
    glUseProgram(s_rbProgram);
    glUniform1i(s_rb_uDepth, 0);
    glUniform2f(s_rb_uSrcSize, (GLfloat)s_fboWidth, (GLfloat)s_fboHeight);
    glUniform1f(s_rb_uScale, (GLfloat)scale);
    glBindBuffer(GL_ARRAY_BUFFER, s_fboVbo);
    glEnableVertexAttribArray((GLuint)s_rb_aPos);
    glVertexAttribPointer((GLuint)s_rb_aPos, 2, GL_FLOAT, GL_FALSE, 4 * sizeof(GLfloat), (const void *)0);
    glDrawArrays(GL_TRIANGLE_STRIP, 0, 4);
    glDisableVertexAttribArray((GLuint)s_rb_aPos);
    glBindBuffer(GL_ARRAY_BUFFER, 0);
    glPixelStorei(GL_PACK_ALIGNMENT, 4);
    glReadPixels(0, 0, (GLsizei)width, (GLsizei)height, GL_RGBA, GL_UNSIGNED_BYTE, s_rbPixels);
    /* (the state as the target's own passes leave it -- GL_TargetRestoreTerrain's) */
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glViewport(0, 0, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    if (scissor) glEnable(GL_SCISSOR_TEST);
    glBindTexture(GL_TEXTURE_2D, 0);
    glUseProgram(0);
    glDepthMask(GL_TRUE);

    U16 *dst = (U16 *)depthDst;
    const U8 *p = s_rbPixels;
    for (size_t k = 0, n = (size_t)width * height; k < n; k++, p += 4)
        dst[k] = (U16)((p[0] << 8) | p[1]);
    return TRUE;
#endif
}

/* Raw colour readback: U32 0x00RRGGBB, bottom-up (GL origin). The common
   layer flips to top-down and box-downsamples when SSAA is on. */
static S32 GL_TargetReadColor(void *colorDst, U32 width, U32 height) {
    if (!s_initialized || !s_fbo || colorDst == NULL) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    /* GL_RGBA bytes are R,G,B,A; swizzle into 0xAARRGGBB per pixel, the
       alpha the palette index the scene palette wrote (GL_TexUpdatePalette's
       scene copy). GL bottom-up rows already match the TargetReadColor contract. */
    static U8 *s_rgbaScratch = NULL;
    static U32 s_rgbaScratchBytes = 0;
    const U32 need = width * height * 4;
    if (s_rgbaScratchBytes < need) {
        free(s_rgbaScratch);
        s_rgbaScratch = (U8 *)malloc(need);
        s_rgbaScratchBytes = s_rgbaScratch ? need : 0;
    }
    if (s_rgbaScratch == NULL) {
        return FALSE;
    }
    glReadPixels(0, 0, (GLsizei)width, (GLsizei)height, GL_RGBA,
                 GL_UNSIGNED_BYTE, s_rgbaScratch);
    const U32 count = width * height;
    U32 *dst = (U32 *)colorDst;
    for (U32 i = 0; i < count; i++) {
        const U8 *p = s_rgbaScratch + i * 4;
        dst[i] = ((U32)p[3] << 24) | ((U32)p[0] << 16) | ((U32)p[1] << 8) | (U32)p[2];
    }
    return TRUE;
}

/* Copies the offscreen target into the persistent terrain target. Both are
   glCopyTexSubImage2D reads from the bound main FBO, so no intermediate quad
   or second framebuffer is needed. */
static S32 GL_TargetSnapshotTerrain(void) {
    if (!s_initialized || !s_fbo || !s_terrainColorTex) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }

    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    /* 16-bit depth rows need a 1-byte unpack alignment (and colour is 4 bytes
       anyway); restore the default after the pair of copies. */
    glPixelStorei(GL_UNPACK_ALIGNMENT, 1);
    glBindTexture(GL_TEXTURE_2D, s_terrainColorTex);
    glCopyTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 0, 0,
                        (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    /* Absent when the dialect has no depth copy (see GL_CreateFBO): the
       colour restore below is the one that scrubs the frame. */
    if (s_terrainDepthTex) {
        glBindTexture(GL_TEXTURE_2D, s_terrainDepthTex);
        glCopyTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 0, 0,
                            (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    }
    glPixelStorei(GL_UNPACK_ALIGNMENT, 4);
    glBindTexture(GL_TEXTURE_2D, 0);
    return TRUE;
}

/* Repaints the stored terrain colour over the whole offscreen target with the
   pass-through present program. Depth stays the FBO's own — nothing writes it
   between the snapshot and this call — so the coming shadow spans still
   depth-test against the terrain. */
static void GL_TargetRestoreTerrainFrom(const void *drawnArgb);
static void GL_TargetRestoreTerrain(void) {
    GL_TargetRestoreTerrainFrom(NULL);
}

/* ... recoloured from `drawnArgb`, the palette the terrain was drawn with, to this frame's (s_paletteTex): the present program's scene
   fix (each pixel by its index's change -- the target's alpha), as the present moves a picture nobody drew again through a fade. Every
   other uniform of the present program set too: the overlay's present had left its own (its opaque rect, its filter). */
static void GL_TargetRestoreTerrainFrom(const void *drawnArgb) {
    if (!s_initialized || !s_fbo || !s_terrainColorTex) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }
    if (drawnArgb != NULL) {
        if (!s_terrainPalTex) {
            glGenTextures(1, &s_terrainPalTex);
            glBindTexture(GL_TEXTURE_2D, s_terrainPalTex);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
            glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, 256, 1, 0, BgraSrcFormat(), GL_UNSIGNED_BYTE, NULL);
        }
        U32 copy[256];
        memcpy(copy, drawnArgb, sizeof(copy));
        if (!s_capsBgra) {
            SwizzleBGRAtoRGBA(copy, 256);
        }
        glBindTexture(GL_TEXTURE_2D, s_terrainPalTex);
        glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 1, s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA, GL_UNSIGNED_BYTE, copy);
        glBindTexture(GL_TEXTURE_2D, 0);
    }

    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glViewport(0, 0, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    glDisable(GL_BLEND);
    glDisable(GL_DEPTH_TEST);
    glDepthMask(GL_FALSE);

    /* Same non-flipped FBO quad the composite uses, so the stored rows land
       exactly where the terrain drew them. */
    glUseProgram(s_program);
    glActiveTexture(GL_TEXTURE0);
    glBindTexture(GL_TEXTURE_2D, s_terrainColorTex);
    glUniform1i(s_uTexLoc, 0);
    glActiveTexture(GL_TEXTURE1);
    glBindTexture(GL_TEXTURE_2D, s_paletteTex);
    glUniform1i(s_uPaletteLoc, 1);
    glUniform1i(s_uIndexedLoc, 0); /* terrain colour is already ARGB */
    glUniform1i(s_uLinearLoc, 0);
    glUniform4f(s_uOpaqueRectLoc, 0.0f, 0.0f, 0.0f, 0.0f);
    glUniform1i(s_uSceneBoxLoc, 0);
    glUniform2f(s_uSceneSizeLoc, (float)s_fboWidth, (float)s_fboHeight);
    glUniform1i(s_uSceneFixLoc, drawnArgb != NULL ? 1 : 0);
    if (drawnArgb != NULL) {
        glActiveTexture(GL_TEXTURE2);
        glBindTexture(GL_TEXTURE_2D, s_terrainPalTex);
        glUniform1i(s_uDrawnPalLoc, 2);
        glActiveTexture(GL_TEXTURE0);
    }

    glBindBuffer(GL_ARRAY_BUFFER, s_fboVbo);
    glEnableVertexAttribArray(s_aPosLoc);
    glVertexAttribPointer(s_aPosLoc, 2, GL_FLOAT, GL_FALSE,
                          4 * sizeof(GLfloat), (const void *)0);
    glEnableVertexAttribArray(s_aTexCoordLoc);
    glVertexAttribPointer(s_aTexCoordLoc, 2, GL_FLOAT, GL_FALSE,
                          4 * sizeof(GLfloat),
                          (const void *)(2 * sizeof(GLfloat)));

    glDrawArrays(GL_TRIANGLE_STRIP, 0, 4);

    glDisableVertexAttribArray(s_aPosLoc);
    glDisableVertexAttribArray(s_aTexCoordLoc);
    glBindBuffer(GL_ARRAY_BUFFER, 0);
    glBindTexture(GL_TEXTURE_2D, 0);
    glUseProgram(0);
    glDepthMask(GL_TRUE);
}

/* Present pacing for the GL swapchain (the backend shares SDL's window, so
   the interval belongs to the context GL_MakeCurrent selected). */
static void GL_SetVSync(S32 enabled) {
    if (Window_GLMakeCurrent()) {
        SDL_GL_SetSwapInterval(enabled ? 1 : 0);
    }
}

/* ── Fixed-role texture uploads ────────────────────────────────────────────
   Dumb "copy from this pointer" slots: the common layer decides when the
   data changed and calls them.  Atlas refeeds on PtrMap change (tracked by
   COMMON), CLUT/palette reupload whenever a batch starts — the game edits
   the fog table and palette in place. */

static void GL_TexUpdateAtlasSlot(const void *lum, U32 slot) {
    if (lum == NULL || slot >= s_atlasSlots || !Window_GLMakeCurrent()) {
        return;
    }
    /* An object polygon's PtrMap is its page plus the polygon's texture offset: 256x256 from there runs past the page by the
       offset, and reading it crashed (Polar Island's decor, 2026-11-18). The common layer passes the page itself now; should a
       pointer inside the current object's page still come, what is left of the page is taken and the rest zeroed. */
    const U8 *src = (const U8 *)lum;
    const U8 *base = ObjPtrMap;
    if (base != NULL && src > base && src < base + GL_ATLAS_BYTES) {
        const size_t have = (size_t)(base + GL_ATLAS_BYTES - src);
        memcpy(s_atlasStage, src, have);
        memset(s_atlasStage + have, 0, GL_ATLAS_BYTES - have);
        src = s_atlasStage;
    }
    glBindTexture(GL_TEXTURE_2D, s_atlasTex);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, (GLint)(slot * 256), 256, 256, GL_LUMINANCE,
                    GL_UNSIGNED_BYTE, src);
    glBindTexture(GL_TEXTURE_2D, 0);
}

static U32 GL_AtlasSlots(void) {
    return s_atlasSlots;
}

/* (one page: slot 0, which the vertices of a backend without slots name) */
static void GL_TexUpdateAtlas(const void *lum) {
    GL_TexUpdateAtlasSlot(lum, 0);
}

static void GL_TexUpdateCLUT(const void *lum) {
    if (lum == NULL || !Window_GLMakeCurrent()) {
        return;
    }
    /* Upload the full 64 KB fog table (256×256) once. SetCLUT selects a
       16-row block within it; the gouraud value's high byte indexes into
       the correct rows directly via the shader. */
    glBindTexture(GL_TEXTURE_2D, s_clutTex);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 256, GL_LUMINANCE,
                    GL_UNSIGNED_BYTE, lum);
    glBindTexture(GL_TEXTURE_2D, 0);
}

static void GL_TexUpdatePalette(const void *argb) {
    const U32 *lut;
    U32 paletteCopy[256];
    U32 sceneCopy[256];
    S32 i;

    if (argb == NULL || !Window_GLMakeCurrent()) {
        return;
    }
    /* Present copy: alpha 0xFF everywhere except palette index 0 (the
       transparent colour in the Log buffer — sprites/UI use colour 0 as
       chroma key, and the overlay's blend lets the scene show through
       those pixels). Scene copy: the alpha byte carries the palette index,
       which is how the FBO records the destination index for mode 8. */
    lut = (const U32 *)argb;
    memcpy(paletteCopy, lut, sizeof(paletteCopy));
    paletteCopy[0] &= 0x00FFFFFF; /* alpha → 0 */
    for (i = 0; i < 256; i++) {
        sceneCopy[i] = (lut[i] & 0x00FFFFFFu) | ((U32)i << 24);
    }

    /* A driver without the BGRA extension reads RGBA instead: swap the two
       colour bytes in the copies above (never in the engine's LUT). */
    if (!s_capsBgra) {
        SwizzleBGRAtoRGBA(paletteCopy, 256);
        SwizzleBGRAtoRGBA(sceneCopy, 256);
    }
    glBindTexture(GL_TEXTURE_2D, s_paletteTex);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 1,
                    s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA,
                    GL_UNSIGNED_BYTE, paletteCopy);
    glBindTexture(GL_TEXTURE_2D, s_clutPaletteTex);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 1,
                    s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA,
                    GL_UNSIGNED_BYTE, sceneCopy);
    glBindTexture(GL_TEXTURE_2D, 0);
}

/* The palette the target's picture was drawn with, while this frame's differs (GpuRendererBackend.SetSceneDrawnPalette): the
   present's scene quad moves each pixel by its index's change between the two. The software fades its picture by fading the
   palette; the target holds finished colours, and over a frame nobody drew again -- a fade to black leaving an outdoor scene, the
   fade in of the next one, drawn while the palette was black -- OpenGL held the picture and cut to black, or stayed black and cut
   to the picture (2026-11-26). NULL: the target as drawn. */
static void GL_SetSceneDrawnPalette(const void *argb) {
    if (argb == NULL) {
        s_sceneFix = 0;
        return;
    }
    if (!Window_GLMakeCurrent()) {
        s_sceneFix = 0;
        return;
    }
    if (!s_drawnPalTex) {
        glGenTextures(1, &s_drawnPalTex);
        glBindTexture(GL_TEXTURE_2D, s_drawnPalTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, 256, 1, 0, BgraSrcFormat(), GL_UNSIGNED_BYTE, NULL);
    }
    U32 copy[256];
    memcpy(copy, argb, sizeof(copy));
    if (!s_capsBgra) {
        SwizzleBGRAtoRGBA(copy, 256);
    }
    glBindTexture(GL_TEXTURE_2D, s_drawnPalTex);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 1, s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA, GL_UNSIGNED_BYTE, copy);
    glBindTexture(GL_TEXTURE_2D, 0);
    s_sceneFix = 1;
}

/* Brick atlas: LUMINANCE_ALPHA, byte0 = palette index, byte1 = valid.
   Created/resized on size change; NEAREST + CLAMP so mode 7's absolute
   texel UVs never bleed across shelf-pack gutters. */
static void GL_TexUpdateBricks(const void *rg, U32 width, U32 height) {
    if (rg == NULL || width == 0 || height == 0) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        Log_Warn("[GL] TexUpdateBricks: no context");
        return;
    }
    if (s_brickTex == 0) {
        glGenTextures(1, &s_brickTex);
    }
    glBindTexture(GL_TEXTURE_2D, s_brickTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    if (s_brickTexW != width || s_brickTexH != height) {
        glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE_ALPHA, (GLsizei)width,
                     (GLsizei)height, 0, GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE,
                     rg);
        s_brickTexW = width;
        s_brickTexH = height;
    } else {
        glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, (GLsizei)width,
                        (GLsizei)height, GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE,
                        rg);
    }
    glBindTexture(GL_TEXTURE_2D, 0);
}

/* Sprite atlas: same LUMINANCE_ALPHA layout as the brick page, separate
   texture so a frame can hold both a room and its sprites. */
static void GL_TexUpdateSprites(const void *rg, U32 width, U32 height) {
    if (rg == NULL || width == 0 || height == 0) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        Log_Warn("[GL] TexUpdateSprites: no context");
        return;
    }
    if (s_spriteTex == 0) {
        glGenTextures(1, &s_spriteTex);
    }
    glBindTexture(GL_TEXTURE_2D, s_spriteTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    if (s_spriteTexW != width || s_spriteTexH != height) {
        glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE_ALPHA, (GLsizei)width,
                     (GLsizei)height, 0, GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE,
                     rg);
        s_spriteTexW = width;
        s_spriteTexH = height;
    } else {
        glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, (GLsizei)width,
                        (GLsizei)height, GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE,
                        rg);
    }
    glBindTexture(GL_TEXTURE_2D, 0);
}

/* Blend table (mode 8): the 64 KB transpTable as a 256×256 LUMINANCE page,
   row = source index, column = destination index. */
static void GL_TexUpdateTransPal(const void *lum) {
    /* (the table a frame's blend sprites share, each of them handing it in:
       uploaded only when it is not the one the texture already holds) */
    static U8 s_transPalKept[256 * 256];
    static GLuint s_transPalKeptTex = 0;
    if (lum == NULL) {
        return;
    }
    if (s_transPalTex != 0 && s_transPalKeptTex == s_transPalTex &&
        memcmp(s_transPalKept, lum, sizeof s_transPalKept) == 0) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        Log_Warn("[GL] TexUpdateTransPal: no context");
        return;
    }
    memcpy(s_transPalKept, lum, sizeof s_transPalKept);
    if (s_transPalTex == 0) {
        glGenTextures(1, &s_transPalTex);
        glBindTexture(GL_TEXTURE_2D, s_transPalTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
        glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE, 256, 256, 0,
                     GL_LUMINANCE, GL_UNSIGNED_BYTE, lum);
    } else {
        glBindTexture(GL_TEXTURE_2D, s_transPalTex);
        glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, 256, 256, GL_LUMINANCE,
                        GL_UNSIGNED_BYTE, lum);
    }
    s_transPalKeptTex = s_transPalTex;
    glBindTexture(GL_TEXTURE_2D, 0);
}

/* Blend source/Log page (mode 8): LUMINANCE_ALPHA rect at (0,0) — byte0 =
   walked source index (.r), byte1 = Log index (.a). The page is the rect
   size, which is also what GpuDrawParams.blendLogW/H carries, so the
   shader's (px + 0.5) / blendLog lands on texel px for every sprite. */
static void GL_TexUpdateBlendLog(const void *rg, U32 width, U32 height) {
    if (rg == NULL || width == 0 || height == 0) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        Log_Warn("[GL] TexUpdateBlendLog: no context");
        return;
    }
    if (s_blendLogTex == 0) {
        glGenTextures(1, &s_blendLogTex);
    }
    glBindTexture(GL_TEXTURE_2D, s_blendLogTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    /* (grown, never shrunk: a frame's blend sprites -- the protection
       spell's sixteen sparkles, each its own size -- reallocated it each;
       the rect sits at its corner, the shader normalises by the page) */
    if (width > s_blendLogW || height > s_blendLogH) {
        const U32 w = width > s_blendLogW ? width : s_blendLogW;
        const U32 h = height > s_blendLogH ? height : s_blendLogH;
        glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE_ALPHA, (GLsizei)w,
                     (GLsizei)h, 0, GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE,
                     NULL);
        s_blendLogW = w;
        s_blendLogH = h;
    }
    /* Rows are width*2 bytes; an odd width is not 4-byte aligned, so the
       default unpack stride would shift every row after the first. */
    glPixelStorei(GL_UNPACK_ALIGNMENT, 1);
    glTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, (GLsizei)width, (GLsizei)height,
                    GL_LUMINANCE_ALPHA, GL_UNSIGNED_BYTE, rg);
    glPixelStorei(GL_UNPACK_ALIGNMENT, 4);
    glBindTexture(GL_TEXTURE_2D, 0);
}

/* Blend destination rect (mode 8): copy the offscreen colour rect (engine
   coordinates, top-down) to (0,0) of the dst page on the GPU. GL
   framebuffer rows run bottom-up, so the rect is copied from the flipped
   origin and the page's rows stay bottom-up: the mode-8 shader samples it
   with its v flipped. A copy, not a read back to the CPU: a frame's blend
   sprites (the protection spell's sixteen sparkles, a magic ball and its
   trail) each copy, and a read back waits for the GPU every time. The
   SSAA scale between the present surface and the FBO is applied to both
   the source rect and the flip origin; the shader normalises by engine
   pixels and lands on each block's centre texel. */
static S32 GL_TargetCopyColorRect(U32 x, U32 y, U32 width, U32 height) {
    U32 scale, needW, needH;

    if (!s_initialized || !s_fbo || width == 0 || height == 0) {
        return FALSE;
    }
    if (!Window_GLMakeCurrent()) {
        return FALSE;
    }
    scale = (s_texWidth != 0) ? (s_fboWidth / s_texWidth) : 1;
    if (scale == 0) {
        scale = 1;
    }
    if (x * scale + width * scale > s_fboWidth ||
        y * scale + height * scale > s_fboHeight) {
        return FALSE;
    }

    needW = width * scale;
    needH = height * scale;
    if (s_blendDstTex == 0) {
        glGenTextures(1, &s_blendDstTex);
    }
    glBindTexture(GL_TEXTURE_2D, s_blendDstTex);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
    if (needW > s_blendDstW || needH > s_blendDstH) { /* (grown only, as the log page) */
        const U32 w = needW > s_blendDstW ? needW : s_blendDstW;
        const U32 h = needH > s_blendDstH ? needH : s_blendDstH;
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)w, (GLsizei)h, 0,
                     GL_RGBA, GL_UNSIGNED_BYTE, NULL);
        s_blendDstW = w;
        s_blendDstH = h;
    }
    s_blendDstScale = scale;

    /* (page row 0 = the rect's bottom engine row) */
    glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
    glCopyTexSubImage2D(GL_TEXTURE_2D, 0, 0, 0, (GLint)(x * scale),
                        (GLint)(s_fboHeight - ((y + height) * scale)),
                        (GLsizei)needW, (GLsizei)needH);
    glBindFramebuffer(GL_FRAMEBUFFER, 0);
    glBindTexture(GL_TEXTURE_2D, 0);
    return TRUE;
}

static void GL_TexUpdatePresent(const void *pixels, U32 pitch, U32 width,
                                U32 height, S32 rectX, S32 rectY, S32 rectW,
                                S32 rectH, S32 linear, S32 indexed) {
    if (pixels == NULL) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }

    /* Allocate the overlay texture at the present size (it changes on
       video-mode switches); a new size or a format switch recreates. The R8
       path stores raw palette indices (1 byte/pixel); the ARGB path keeps the
       console/touch staging surface. Always NEAREST on the index page so a
       texel fetch is one LUT input — bilinear is four taps in the shader. */
    if (s_overlayTex == 0 || s_texWidth != width || s_texHeight != height ||
        s_overlayIndexed != indexed) {
        if (s_overlayTex == 0) {
            glGenTextures(1, &s_overlayTex);
        } else {
            glBindTexture(GL_TEXTURE_2D, s_overlayTex);
            glDeleteTextures(1, &s_overlayTex);
            glGenTextures(1, &s_overlayTex);
        }
        glBindTexture(GL_TEXTURE_2D, s_overlayTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
        if (indexed) {
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER,
                            GL_NEAREST);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER,
                            GL_NEAREST);
            glTexImage2D(GL_TEXTURE_2D, 0, GL_LUMINANCE, (GLsizei)width,
                         (GLsizei)height, 0, GL_LUMINANCE, GL_UNSIGNED_BYTE,
                         NULL);
        } else {
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER,
                            linear ? GL_LINEAR : GL_NEAREST);
            glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER,
                            linear ? GL_LINEAR : GL_NEAREST);
            glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)width,
                         (GLsizei)height, 0, BgraSrcFormat(),
                         GL_UNSIGNED_BYTE, NULL);
        }
        s_texWidth = width;
        s_texHeight = height;
        s_overlayIndexed = indexed;
        /* glTexImage2D's NULL data left the contents undefined: this call
           uploads the full surface whatever rect the caller planned. */
        s_overlayFullUpload = 1;
    } else {
        glBindTexture(GL_TEXTURE_2D, s_overlayTex);
    }

    /* ARGB: hardware bilinear on the converted pixels. R8: NEAREST always —
       the shader's four-tap path replaces it when DisplayTexFilter is on. */
    if (!indexed) {
        GLenum filter = linear ? GL_LINEAR : GL_NEAREST;
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, filter);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, filter);
    }

    if (s_overlayFullUpload) {
        rectX = 0;
        rectY = 0;
        rectW = (S32)width;
        rectH = (S32)height;
        s_overlayFullUpload = 0;
    }

    if (rectW > 0 && rectH > 0) {
        /* Rows of the source are pitch apart and the rect's x origin is
           arbitrary, so no row start is guaranteed 4-byte aligned: upload
           byte-aligned and restore the GL default afterwards (same pairing
           the atlas uploads use). */
        const U32 bpp = indexed ? 1u : 4u;
        const U8 *src =
            (const U8 *)pixels + (size_t)rectY * pitch + (size_t)rectX * bpp;
        const U32 rowBytes = (U32)rectW * bpp;
        const U32 rows = (U32)rectH;
        const GLenum format =
            indexed ? (GLenum)GL_LUMINANCE
                    : (s_capsBgra ? (GLenum)FMT_BGRA : (GLenum)GL_RGBA);
        GLint rowLength = (GLint)(pitch / bpp);

        glPixelStorei(GL_UNPACK_ALIGNMENT, 1);
        if (!s_capsRowLength || (!indexed && !s_capsBgra)) {
            /* No row stride to express, or a BGRA source the driver will not
               take: repack the rect tight (and swap R/B) into one buffer and
               upload that — one glTexSubImage2D either way. */
            const U32 need = rowBytes * rows;
            U32 row;
            if (s_uploadScratchBytes < need) {
                free(s_uploadScratch);
                s_uploadScratch = (U8 *)malloc(need);
                s_uploadScratchBytes = s_uploadScratch ? need : 0;
            }
            if (s_uploadScratch == NULL) {
                rowLength = -1; /* nothing to upload; state still restored */
            } else {
                for (row = 0; row < rows; row++) {
                    const U8 *srow = src + (size_t)row * pitch;
                    U8 *drow = s_uploadScratch + (size_t)row * rowBytes;
                    if (!indexed && !s_capsBgra) {
                        /* The format chosen for this upload is GL_RGBA, so
                           the copy is where the B and R bytes trade places;
                           a BGRA-capable driver only loses the stride and
                           keeps the source layout. */
                        U32 x;
                        for (x = 0; x + 3 < rowBytes; x += 4) {
                            drow[x + 0] = srow[x + 2];
                            drow[x + 1] = srow[x + 1];
                            drow[x + 2] = srow[x + 0];
                            drow[x + 3] = srow[x + 3];
                        }
                    } else {
                        memcpy(drow, srow, rowBytes);
                    }
                }
                src = s_uploadScratch;
                rowLength = 0;
            }
        }
        if (rowLength > 0) {
            glPixelStorei(UNPACK_ROW_LENGTH, rowLength);
        }
        if (rowLength >= 0) {
            glTexSubImage2D(GL_TEXTURE_2D, 0, rectX, rectY, rectW, rectH,
                            format, GL_UNSIGNED_BYTE, src);
        }
        if (rowLength > 0) {
            glPixelStorei(UNPACK_ROW_LENGTH, 0);
        }
        glPixelStorei(GL_UNPACK_ALIGNMENT, 4);
    }

    glBindTexture(GL_TEXTURE_2D, 0);
}

/* ── 3D triangles ─────────────────────────────────────────────────────────
   Draws one pre-resolved batch.  The common layer already picked the polygon
   mode, colour, depth rules and screen scale; this function only translates
   GpuDrawParams into uniforms and draws the packed vertices. */

static void GL_DrawTriangles(const GpuVertex *verts, U32 vertexCount,
                             const GpuDrawParams *params) {
    if (vertexCount == 0 || s_clutProgram == 0) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }

    /* Draw into the offscreen target (the common layer cleared it); without
       a valid FBO (broken setup) fall back to the default framebuffer. */
    if (s_fbo) {
        glBindFramebuffer(GL_FRAMEBUFFER, s_fbo);
        glViewport(0, 0, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight);
    } else {
        glBindFramebuffer(GL_FRAMEBUFFER, 0);
        glViewport(0, 0, (GLsizei)s_texWidth, (GLsizei)s_texHeight);
    }

    /* Upload batch vertices to VBO. The buffer's storage given anew each batch (glBufferData, not glBufferSubData into the one the
       batch before may still be drawing from): the driver hands out fresh memory instead of waiting or copying round it -- a frame at
       1280x800, 100-odd batches, 14.9 -> 14.5 ms (2026-11-28) */
    glBindBuffer(GL_ARRAY_BUFFER, s_batchVBO);
    glBufferData(GL_ARRAY_BUFFER, vertexCount * sizeof(GpuVertex), verts, GL_STREAM_DRAW);

    glUseProgram(s_clutProgram);

    /* Map GpuDrawParams onto the CLUT shader uniforms. */
    glUniform2f(s_clut_uScreenScale, params->screenScale[0],
                params->screenScale[1]);
    /* A polygon half a row down: the software fillers take each row's
       edges, texture and depth at the row's top (Fill_CurXMin and the rest
       stepped once a row from the top corner, 0.5 added only across), where
       GL samples a pixel at its centre -- every sloped edge and texture
       came out half a row off the software's (scene sweep, 51 pictures:
       85.8% of pixels within 8 of the software's -> 92.4%). Sprites,
       bricks, spans and blend quads are on the pixel grid already, and so
       are a body's lines, which the vertex shader leaves where they are
       (GPU_MODE_ON_PIXELS). A 256th of a row less: half a row puts
       a level edge exactly through pixel centres, and GL gives a centre on
       an edge to the polygon above it (the window's rows run up), where the
       software's picture mostly has the one below, whose top row it is, as
       SDL3 GPU's has (scenes 42, 46 and 48: 75.5, 52.6 and 50.9% of pixels
       as the software's -> 76.8, 53.1 and 51.3%). */
    {
        const int poly = params->polyMode <= 5 ||
                         params->polyMode == GPU_POLYMODE_PER_VERTEX;
        glUniform1f(s_clut_uRowShift, poly ? 0.5f - 1.0f / 256.0f : 0.0f);
    }
    glUniform1i(s_clut_uPolyMode, params->polyMode);
    glUniform1i(s_clut_uPerVertex, params->polyMode == GPU_POLYMODE_PER_VERTEX ? 1 : 0);
    glUniform1f(s_clut_uAtlasSlots, (float)s_atlasSlots);
    glUniform1f(s_clut_uFlatColor, params->flatColor);
    glUniform1i(s_clut_uAlphaMode, params->alphaMode);
    glUniform1i(s_clut_uBilinear, params->bilinear);
    glUniform1i(s_clut_uPerspCorrect, params->perspCorrect);
    glUniform1i(s_clut_uChromaKey, params->chromaKey);
    glUniform1f(s_clut_uCLUTBaseRow, params->clutBaseRow);
    glUniform1f(s_clut_uFlatRow, params->flatRow);
    if (s_clut_uCut >= 0) glUniform4f(s_clut_uCut, params->cut[0], params->cut[1], params->cut[2], params->cut[3]);
    if (s_clut_uCutInner >= 0) glUniform1f(s_clut_uCutInner, params->cutInner);
    glUniform1f(s_clut_uScaledFogNear, params->scaledFogNear);
    glUniform1f(s_clut_uFogRowScale, params->fogRowScale);
    if (params->polyMode == 7) {
        if (params->spriteAtlas) {
            glUniform2f(s_clut_uBrickSize, (float)s_spriteTexW,
                        (float)s_spriteTexH);
        } else {
            glUniform2f(s_clut_uBrickSize, (float)s_brickTexW,
                        (float)s_brickTexH);
        }
    }
    if (params->polyMode == 8) {
        /* (the pages as allocated -- grown, the rect at their corner -- in
           engine pixels; the rect's own height for the dst page's flip) */
        glUniform1f(s_clut_uBlendLogW, (float)s_blendLogW);
        glUniform1f(s_clut_uBlendLogH, (float)s_blendLogH);
        glUniform1f(s_clut_uBlendDstW, (float)s_blendDstW / (float)s_blendDstScale);
        glUniform1f(s_clut_uBlendDstH, (float)s_blendDstH / (float)s_blendDstScale);
        glUniform1f(s_clut_uBlendRectH, params->blendDstH);
    }

    /* Shadow and tint spans alpha-blend; everything else is opaque.
       INCRUST chroma-keying is a shader discard, not blending, so Z-write
       stays enabled there (the common layer already resolved that).
       The alpha channel of the target carries the destination palette
       index (the scene palette's alpha byte), so the alpha equation must
       keep it: dst alpha = dst alpha, regardless of the fragment's own. */
    if (params->blend == 2) {
        /* TRANS, as the software's Filler_Transparent: each pixel the target's
           palette index's low nibble -- its brightness -- in the polygon's
           colour band (a car's blue glass over the scene, not half its
           brightest blue; a Moon lamp's brown glass over the teal ground). The
           target's index is its alpha byte; the shader reads it from a copy of
           the target made here, on the GPU (alphaMode 1), and writes the
           result whole. */
        glDisable(GL_BLEND);
        if (s_fbo && s_fboWidth > 0 && s_fboHeight > 0) {
            glActiveTexture(GL_TEXTURE6);
            if (s_transDstTex == 0) {
                glGenTextures(1, &s_transDstTex);
            }
            glBindTexture(GL_TEXTURE_2D, s_transDstTex);
            if (s_transDstW != s_fboWidth || s_transDstH != s_fboHeight) {
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_CLAMP_TO_EDGE);
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_CLAMP_TO_EDGE);
                glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA, (GLsizei)s_fboWidth, (GLsizei)s_fboHeight, 0, GL_RGBA,
                             GL_UNSIGNED_BYTE, NULL);
                s_transDstW = s_fboWidth;
                s_transDstH = s_fboHeight;
            }
            {
                /* (only the batch's own box, in target pixels -- engine pixels times the render scale, rows from the bottom -- to the
                   same place in the copy, so the shader samples it by its fragment's position) */
                S32 x0 = 0x7FFFFFFF, y0 = 0x7FFFFFFF, x1 = -0x7FFFFFFF, y1 = -0x7FFFFFFF;
                for (U32 v = 0; v < vertexCount; v++) {
                    if (verts[v].XE < x0) x0 = verts[v].XE;
                    if (verts[v].XE > x1) x1 = verts[v].XE;
                    if (verts[v].YE < y0) y0 = verts[v].YE;
                    if (verts[v].YE > y1) y1 = verts[v].YE;
                }
                const S32 scale = (s_texWidth != 0 && s_fboWidth / s_texWidth > 0) ? (S32)(s_fboWidth / s_texWidth) : 1;
                S32 fx0 = (x0 - 1) * scale, fx1 = (x1 + 2) * scale;
                S32 fy0 = (S32)s_fboHeight - (y1 + 2) * scale, fy1 = (S32)s_fboHeight - (y0 - 1) * scale;
                if (fx0 < 0) fx0 = 0;
                if (fy0 < 0) fy0 = 0;
                if (fx1 > (S32)s_fboWidth) fx1 = (S32)s_fboWidth;
                if (fy1 > (S32)s_fboHeight) fy1 = (S32)s_fboHeight;
                if (fx1 > fx0 && fy1 > fy0) {
                    glCopyTexSubImage2D(GL_TEXTURE_2D, 0, fx0, fy0, fx0, fy0, fx1 - fx0, fy1 - fy0);
                }
            }
            glUniform1i(s_clut_uTransDst, 6);
            glUniform2f(s_clut_uTransDstSize, (float)s_fboWidth, (float)s_fboHeight);
            glActiveTexture(GL_TEXTURE0);
        }
    } else if (params->blend && params->alphaMode != 2) {
        glEnable(GL_BLEND);
        glBlendFuncSeparate(GL_SRC_ALPHA, GL_ONE_MINUS_SRC_ALPHA, GL_ZERO,
                            GL_ONE);
    } else {
        /* (opaque, and TRAME, whose kept pixels are: each writes its own palette index into the alpha) */
        glDisable(GL_BLEND);
    }

    /* Bind textures to units 0/1/2. Mode 7 samples the brick or sprite
       RG8 page through uAtlas; every other mode samples the 256×256 page.
       Mode 8 additionally binds its three lookup pages on units 3/4/5
       (LUMINANCE_ALPHA src/Log, BGRA dst rect, LUMINANCE table). */
    glActiveTexture(GL_TEXTURE0);
    if (params->polyMode == 7) {
        glBindTexture(GL_TEXTURE_2D,
                      params->spriteAtlas ? s_spriteTex : s_brickTex);
    } else {
        glBindTexture(GL_TEXTURE_2D, s_atlasTex);
    }
    glUniform1i(s_clut_uAtlas, 0);

    glActiveTexture(GL_TEXTURE1);
    glBindTexture(GL_TEXTURE_2D, s_clutTex);
    glUniform1i(s_clut_uCLUT, 1);

    glActiveTexture(GL_TEXTURE2);
    glBindTexture(GL_TEXTURE_2D, s_clutPaletteTex);
    glUniform1i(s_clut_uPalette, 2);

    if (params->polyMode == 8) {
        glActiveTexture(GL_TEXTURE3);
        glBindTexture(GL_TEXTURE_2D, s_blendLogTex);
        glUniform1i(s_clut_uBlendSrcLog, 3);
        glActiveTexture(GL_TEXTURE4);
        glBindTexture(GL_TEXTURE_2D, s_blendDstTex);
        glUniform1i(s_clut_uBlendDst, 4);
        glActiveTexture(GL_TEXTURE5);
        glBindTexture(GL_TEXTURE_2D, s_transPalTex);
        glUniform1i(s_clut_uTransPal, 5);
    }

    glActiveTexture(GL_TEXTURE0); /* restore default */

    /* Set up vertex attributes (14 bytes per vertex) */
    /* aPos: 2 × GL_SHORT, stride=14, offset=0 */
    glEnableVertexAttribArray(s_clut_aPos);
    glVertexAttribPointer(s_clut_aPos, 2, GL_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex),
                          (const void *)0);

    /* aTexCoord: 2 × GL_UNSIGNED_SHORT, stride=14, offset=4 */
    glEnableVertexAttribArray(s_clut_aTexCoord);
    glVertexAttribPointer(s_clut_aTexCoord, 2, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex),
                          (const void *)4);

    /* aLight: 1 × GL_UNSIGNED_SHORT, stride=14, offset=8 */
    glEnableVertexAttribArray(s_clut_aLight);
    glVertexAttribPointer(s_clut_aLight, 1, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex),
                          (const void *)8);

    /* aZ: 1 × GL_UNSIGNED_SHORT, stride=14, offset=10 */
    glEnableVertexAttribArray(s_clut_aZ);
    glVertexAttribPointer(s_clut_aZ, 1, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex),
                          (const void *)10);

    /* aRepMask: 1 × GL_UNSIGNED_SHORT, stride=14, offset=12 */
    glEnableVertexAttribArray(s_clut_aRepMask);
    glVertexAttribPointer(s_clut_aRepMask, 1, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex),
                          (const void *)12);

    /* The per-vertex state (GPU_POLYMODE_PER_VERTEX): TexOffset at 14, Mode/Flat/Flags at 16/17/18 */
    if (s_clut_aTexOffset >= 0) {
        glEnableVertexAttribArray(s_clut_aTexOffset);
        glVertexAttribPointer(s_clut_aTexOffset, 1, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)14);
    }
    if (s_clut_aMode >= 0) {
        glEnableVertexAttribArray(s_clut_aMode);
        glVertexAttribPointer(s_clut_aMode, 1, GL_UNSIGNED_BYTE, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)16);
    }
    if (s_clut_aFlat >= 0) {
        glEnableVertexAttribArray(s_clut_aFlat);
        glVertexAttribPointer(s_clut_aFlat, 1, GL_UNSIGNED_BYTE, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)17);
    }
    if (s_clut_aFlags >= 0) {
        glEnableVertexAttribArray(s_clut_aFlags);
        glVertexAttribPointer(s_clut_aFlags, 1, GL_UNSIGNED_BYTE, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)18);
    }
    if (s_clut_aSlot >= 0) {
        glEnableVertexAttribArray(s_clut_aSlot);
        glVertexAttribPointer(s_clut_aSlot, 1, GL_UNSIGNED_BYTE, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)19);
    }
    if (s_clut_aUVBox >= 0) {
        glEnableVertexAttribArray(s_clut_aUVBox);
        glVertexAttribPointer(s_clut_aUVBox, 4, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)20);
    }
    if (s_clut_aRowHalf >= 0) {
        glEnableVertexAttribArray(s_clut_aRowHalf);
        glVertexAttribPointer(s_clut_aRowHalf, 2, GL_UNSIGNED_SHORT, GL_FALSE, (GLsizei)sizeof(GpuVertex), (const void *)28);
    }

    /* Depth rules resolved by the common layer (see Common_BuildDrawParams):
       GEQUAL for the terrain/bodies, ALWAYS for NZW coplanar animated polys,
       and no Z-write for test-only or blended batches. */
    switch (params->depthTest) {
    case 1:
        glEnable(GL_DEPTH_TEST);
        glDepthFunc(GL_GEQUAL);
        break;
    case 2:
        glEnable(GL_DEPTH_TEST);
        glDepthFunc(GL_ALWAYS);
        break;
    default:
        glDisable(GL_DEPTH_TEST);
        break;
    }
    glDepthMask(params->depthWrite ? GL_TRUE : GL_FALSE);

    /* Scissor to the software Fill_Poly clip window (engine pixels mapped
       through screenScale into target pixels). GL's origin is bottom-left,
       so the rect's top-down engine Y is flipped against the target height.
       The mapped edges are not integers (screenScale is a float ratio), and
       a truncated edge loses the top or right pixel row of the clip window —
       visible as the topmost row of every clip-scissored batch never
       drawing.
       Floor the low edge and ceil the high edge so the scissor covers the
       whole window; the rasterizer still bounds the draw to the quad. */
    {
        const float engW = 2.0f / params->screenScale[0];
        const float engH = 2.0f / params->screenScale[1];
        const float sx = (float)s_fboWidth / engW;
        const float sy = (float)s_fboHeight / engH;
        const float devX0 = floorf((float)params->clipX0 * sx);
        const float devX1 = ceilf((float)(params->clipX1 + 1) * sx);
        const float devY0 = floorf((float)s_fboHeight -
                                   (float)(params->clipY1 + 1) * sy);
        const float devY1 = ceilf((float)s_fboHeight -
                                  (float)params->clipY0 * sy);
        glEnable(GL_SCISSOR_TEST);
        if (devX1 <= devX0 || devY1 <= devY0) {
            glScissor(0, 0, 0, 0);
        } else {
            glScissor((GLint)devX0, (GLint)devY0, (GLsizei)(devX1 - devX0),
                      (GLsizei)(devY1 - devY0));
        }
    }

    /* Draw all batched triangles */
    glDrawArrays(GL_TRIANGLES, 0, (GLsizei)vertexCount);

    /* Restore depth state so subsequent batches set their own */
    glDepthMask(GL_TRUE);
    glDisable(GL_DEPTH_TEST);

    /* Clean up */
    glDisableVertexAttribArray(s_clut_aPos);
    glDisableVertexAttribArray(s_clut_aTexCoord);
    glDisableVertexAttribArray(s_clut_aLight);
    glDisableVertexAttribArray(s_clut_aZ);
    glDisableVertexAttribArray(s_clut_aRepMask);
    if (s_clut_aTexOffset >= 0) glDisableVertexAttribArray(s_clut_aTexOffset);
    if (s_clut_aMode >= 0) glDisableVertexAttribArray(s_clut_aMode);
    if (s_clut_aFlat >= 0) glDisableVertexAttribArray(s_clut_aFlat);
    if (s_clut_aFlags >= 0) glDisableVertexAttribArray(s_clut_aFlags);
    if (s_clut_aSlot >= 0) glDisableVertexAttribArray(s_clut_aSlot);
    if (s_clut_aUVBox >= 0) glDisableVertexAttribArray(s_clut_aUVBox);
    if (s_clut_aRowHalf >= 0) glDisableVertexAttribArray(s_clut_aRowHalf);
    glBindBuffer(GL_ARRAY_BUFFER, 0);
    glUseProgram(0);
}

/* ── Window composite ──────────────────────────────────────────────────────
   The common layer sequences one host frame as:
       FlushBatch → TexUpdatePresent → ClearBackbuffer
                   → DrawPresentQuad(0) [offscreen colour]
                   → DrawPresentQuad(1) [2D overlay + swap]
   ClearBackbuffer sets the letterbox viewport that both quad draws use. */

static void GL_ClearBackbuffer(void) {
    if (!s_initialized) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }

    /* Switch back to the default framebuffer and drop depth state.
       Scissor only governs the offscreen 3D pass; the present quads draw
       the whole letterbox content. */
    glBindFramebuffer(GL_FRAMEBUFFER, 0);
    glDisable(GL_DEPTH_TEST);
    glDisable(GL_SCISSOR_TEST);

    /* The frame keeps its aspect in the window, centred with black bars, in the
       rectangle the mouse is mapped back through (LIB386/SYSTEM/WINDOW.CPP
       WindowToSurfaceCoords). In pixels, which a high-density display makes
       more than the window's points. */
    SDL_Window *win = Window_GetSDLWindow();
    int winW = 0, winH = 0;
    if (!win || !SDL_GetWindowSizeInPixels(win, &winW, &winH) || winW <= 0 || winH <= 0) {
        winW = (int)s_texWidth;
        winH = (int)s_texHeight;
    }
    const PlatformRect box = Platform_Letterbox((U32)winW, (U32)winH, s_texWidth, s_texHeight);

    /* Clear the default framebuffer to black (for letterbox bars). */
    glViewport(0, 0, winW, winH);
    glClearColor(0.0f, 0.0f, 0.0f, 1.0f);
    glClear(GL_COLOR_BUFFER_BIT);

    glViewport(box.x, box.y, box.w, box.h);
}

static void GL_DrawPresentQuad(S32 which, S32 linear, S32 opaqueX0,
                               S32 opaqueY0, S32 opaqueX1, S32 opaqueY1) {
    if (!s_initialized) {
        return;
    }
    if (!Window_GLMakeCurrent()) {
        return;
    }

    /* The FBO source is always LINEAR, matching the reference driver. The
       overlay's effective filter was applied at TexUpdatePresent (ARGB) or
       is selected by uLinear (R8 four-tap path). */
    (void)linear;

    if (which == 0) {
        /* Offscreen target colour → window. The letterbox viewport set by
            ClearBackbuffer stays active. */
        if (!s_fbo) {
            return;
        }
        glDisable(GL_BLEND);
        glUseProgram(s_program);
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, s_fboColorTex);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
        glUniform1i(s_uTexLoc, 0);
        glActiveTexture(GL_TEXTURE1);
        glBindTexture(GL_TEXTURE_2D, s_paletteTex);
        glUniform1i(s_uPaletteLoc, 1);
        glUniform1i(s_uIndexedLoc, 0);
        glUniform1i(s_uLinearLoc, 0);
        glUniform4f(s_uOpaqueRectLoc, 0.0f, 0.0f, 0.0f, 0.0f);
        glUniform2f(s_uSizeLoc, (float)s_texWidth, (float)s_texHeight);
        /* (a palette changed since the target was drawn: GL_SetSceneDrawnPalette) */
        glUniform1i(s_uSceneFixLoc, (s_sceneFix && s_drawnPalTex) ? 1 : 0);
        glUniform2f(s_uSceneSizeLoc, (float)s_fboWidth, (float)s_fboHeight);
        /* (the target larger than the engine's picture -- render quality 2 or 4: each window pixel the mean of the samples under it) */
        glUniform1i(s_uSceneBoxLoc, s_fboWidth > s_texWidth ? 1 : 0);
        if (s_sceneFix && s_drawnPalTex) {
            glActiveTexture(GL_TEXTURE2);
            glBindTexture(GL_TEXTURE_2D, s_drawnPalTex);
            glUniform1i(s_uDrawnPalLoc, 2);
            glActiveTexture(GL_TEXTURE0);
        }

        glBindBuffer(GL_ARRAY_BUFFER, s_fboVbo);
        glEnableVertexAttribArray(s_aPosLoc);
        glVertexAttribPointer(s_aPosLoc, 2, GL_FLOAT, GL_FALSE,
                              4 * sizeof(GLfloat), (const void *)0);
        glEnableVertexAttribArray(s_aTexCoordLoc);
        glVertexAttribPointer(s_aTexCoordLoc, 2, GL_FLOAT, GL_FALSE,
                              4 * sizeof(GLfloat),
                              (const void *)(2 * sizeof(GLfloat)));

        glDrawArrays(GL_TRIANGLE_STRIP, 0, 4);

        glDisableVertexAttribArray(s_aPosLoc);
        glDisableVertexAttribArray(s_aTexCoordLoc);
        glBindBuffer(GL_ARRAY_BUFFER, 0);
        glUseProgram(0);
    } else {
        /* 2D overlay (Log as ARGB staging, or raw indices on R8 resolved
           through uPalette). Alpha blending lets palette index 0 (alpha=0)
           be transparent so the 3D scene shows through underneath; inside
           uOpaqueRect it presents opaque black like the software present.
           Swap inside this call. */
        glEnable(GL_BLEND);
        glBlendFunc(GL_SRC_ALPHA, GL_ONE_MINUS_SRC_ALPHA);

        glUseProgram(s_program);
        glActiveTexture(GL_TEXTURE0);
        glBindTexture(GL_TEXTURE_2D, s_overlayTex);
        glUniform1i(s_uTexLoc, 0);
        glActiveTexture(GL_TEXTURE1);
        glBindTexture(GL_TEXTURE_2D, s_paletteTex);
        glUniform1i(s_uPaletteLoc, 1);
        glUniform1i(s_uIndexedLoc, s_overlayIndexed);
        glUniform1i(s_uLinearLoc, linear);
        glUniform4f(s_uOpaqueRectLoc, (float)opaqueX0, (float)opaqueY0,
                    (float)opaqueX1, (float)opaqueY1);
        glUniform1i(s_uSceneFixLoc, 0);
        glUniform2f(s_uSizeLoc, (float)s_texWidth, (float)s_texHeight);

        glBindBuffer(GL_ARRAY_BUFFER, s_vbo);
        glEnableVertexAttribArray(s_aPosLoc);
        glVertexAttribPointer(s_aPosLoc, 2, GL_FLOAT, GL_FALSE,
                              4 * sizeof(GLfloat), (const void *)0);
        glEnableVertexAttribArray(s_aTexCoordLoc);
        glVertexAttribPointer(s_aTexCoordLoc, 2, GL_FLOAT, GL_FALSE,
                              4 * sizeof(GLfloat),
                              (const void *)(2 * sizeof(GLfloat)));

        glDrawArrays(GL_TRIANGLE_STRIP, 0, 4);

        glDisableVertexAttribArray(s_aPosLoc);
        glDisableVertexAttribArray(s_aTexCoordLoc);
        glBindBuffer(GL_ARRAY_BUFFER, 0);
        glUseProgram(0);
        glBindTexture(GL_TEXTURE_2D, 0);
        glDisable(GL_BLEND);

        Window_GL_SwapWindow();
    }
}

/* ── Diagnostics: what a crash report needs to pinpoint a GL fault ─────────
   (2026-11-18: "make sure we've got extensive logging code that would pinpoint any crash that's OpenGL related")
   Every backend operation goes through a wrapper below (the vtable names the wrappers), which
   - puts the operation, its frame, its time and its sizes on a trail of the last GL_TRAIL_SLOTS operations -- the crash block
     (SYSTEM/CRASH.H, Crash_AddTrail) prints it oldest first, so its last line is the operation the fault came in or after, and
     the state's gl_in_op says which (1: inside it);
   - checks glGetError once a frame (at the composite's clear), after each upload, readback and target change (rare, or already
     a sync point), and after every operation with LBA2_GL_DEBUG=1 -- each error logged with the operation it followed;
   - logs the driver at each context start (vendor, renderer, version, GLSL, limits, the context, the window) and keeps it for
     the crash block (trail gl_info);
   - takes the driver's own messages (KHR_debug / ARB_debug_output, where the driver has it): errors and warnings logged once a
     frame from the main thread and put on the trail as they come (a driver may call from its own thread: the trails' slots are
     claimed atomically); with LBA2_GL_DEBUG=1 also its low-severity ones, delivered synchronously;
   - LBA2_GL_TEST_CRASH=<frame>: a deliberate fault inside the draw wrapper at that GL frame, to check what a report shows;
     LBA2_GL_TEST_ERROR=<frame>: a deliberate GL error (an enum no GL has) at that frame, to check the driver's messages and the
     error checks reach the log. */
enum { GL_TRAIL_SLOTS = 256, GL_TRAIL_SIZE = 128, GL_DRIVER_SLOTS = 32, GL_DRIVER_SIZE = 256, GL_INFO_SIZE = 480 };
static char s_trail[GL_TRAIL_SLOTS][GL_TRAIL_SIZE];
static SDL_AtomicInt s_trailHead;
static char s_driverTrail[GL_DRIVER_SLOTS][GL_DRIVER_SIZE];
static SDL_AtomicInt s_driverHead;
static S32 s_driverLogged = 0;
static U32 s_driverMessages = 0;
static char s_glInfo[GL_INFO_SIZE];
static const U32 s_glInfoCount = 1;
static U32 s_glActive = 0;   /* a context is up */
static U32 s_glFrame = 0;    /* composites since the first context */
static U32 s_glInOp = 0;     /* inside a backend operation */
static U32 s_glErrors = 0;   /* glGetError results so far */
static U32 s_glLastError = 0;
static U32 s_glContexts = 0; /* contexts started */
static S32 s_glDebug = 0;
static U32 s_glTestCrash = 0;
static U32 s_glTestError = 0; /* LBA2_GL_TEST_ERROR */
static SDL_GLContext s_ourContext = NULL; /* the renderer's context, as it started */
static U32 s_glWrongContext = 0;          /* operations that ended with another context current */

static void GL_Trail(const char *format, ...) {
    const U32 n = (U32)SDL_AddAtomicInt(&s_trailHead, 1);
    char *slot = s_trail[n % GL_TRAIL_SLOTS];
    int at = snprintf(slot, GL_TRAIL_SIZE, "f%u t%u ", s_glFrame, (U32)SDL_GetTicks());
    va_list args;
    if (at < 0 || at >= GL_TRAIL_SIZE) {
        at = 0;
    }
    va_start(args, format);
    vsnprintf(slot + at, (size_t)(GL_TRAIL_SIZE - at), format, args);
    va_end(args);
}

static const char *GL_ErrorName(GLenum error) {
    switch (error) {
    case GL_INVALID_ENUM:
        return "GL_INVALID_ENUM";
    case GL_INVALID_VALUE:
        return "GL_INVALID_VALUE";
    case GL_INVALID_OPERATION:
        return "GL_INVALID_OPERATION";
    case GL_OUT_OF_MEMORY:
        return "GL_OUT_OF_MEMORY";
    case 0x0506:
        return "GL_INVALID_FRAMEBUFFER_OPERATION";
    case 0x0503:
        return "GL_STACK_OVERFLOW";
    case 0x0504:
        return "GL_STACK_UNDERFLOW";
    default:
        return "unknown";
    }
}

/* glGetError until clear (8 at most: a context lost keeps answering), each logged -- the first 50, then one in 1000 */
static void GL_CheckErrors(const char *after) {
    S32 i;
    if (!s_initialized) {
        return;
    }
    for (i = 0; i < 8; i++) {
        const GLenum error = glGetError();
        if (error == GL_NO_ERROR) {
            return;
        }
        s_glErrors++;
        s_glLastError = (U32)error;
        GL_Trail("ERROR 0x%04x %s after %s", (U32)error, GL_ErrorName(error), after);
        if (s_glErrors <= 50 || s_glErrors % 1000 == 0) {
            Log_Warn("[GL] error 0x%04x %s after %s (frame %u, %u errors so far)", (U32)error, GL_ErrorName(error), after,
                     s_glFrame, s_glErrors);
        }
    }
}

/* An operation that ends with another context current did (or would have done) its GL work in that one -- SDL's renderer's,
   after a software frame: the first palette upload did, 2026-11-19. Logged, the first 20, then one in 1000. */
static void GL_CheckContext(const char *after) {
    if (s_ourContext == NULL || SDL_GL_GetCurrentContext() == s_ourContext) {
        return;
    }
    s_glWrongContext++;
    GL_Trail("WRONG CONTEXT current after %s", after);
    if (s_glWrongContext <= 20 || s_glWrongContext % 1000 == 0) {
        Log_Warn("[GL] another GL context was current after %s (frame %u, %u times so far)", after, s_glFrame, s_glWrongContext);
    }
}

/* The driver's debug output (KHR_debug, GL 4.3, or ARB_debug_output): its own types and values, so this builds against any
   header set */
#if defined(_WIN32)
#define LBA2_GL_CALLBACK __stdcall
#else
#define LBA2_GL_CALLBACK
#endif
typedef void(LBA2_GL_CALLBACK *Lba2GlDebugProc)(GLenum source, GLenum type, GLuint id, GLenum severity, GLsizei length,
                                                 const GLchar *message, const void *user);
typedef void(LBA2_GL_CALLBACK *Lba2GlDebugMessageCallback)(Lba2GlDebugProc callback, const void *user);
enum {
    LBA2_GL_DEBUG_OUTPUT = 0x92E0,
    LBA2_GL_DEBUG_OUTPUT_SYNCHRONOUS = 0x8242,
    LBA2_GL_DEBUG_SEVERITY_HIGH = 0x9146,
    LBA2_GL_DEBUG_SEVERITY_MEDIUM = 0x9147,
    LBA2_GL_DEBUG_SEVERITY_LOW = 0x9148,
    LBA2_GL_DEBUG_TYPE_ERROR = 0x824C,
    LBA2_GL_DEBUG_TYPE_UNDEFINED_BEHAVIOR = 0x824E,
    LBA2_GL_DEBUG_TYPE_PERFORMANCE = 0x8250
};

static const char *GL_SeverityName(GLenum severity) {
    return severity == LBA2_GL_DEBUG_SEVERITY_HIGH ? "high" : severity == LBA2_GL_DEBUG_SEVERITY_MEDIUM ? "medium" : severity == LBA2_GL_DEBUG_SEVERITY_LOW ? "low" : "note";
}

static const char *GL_MessageTypeName(GLenum type) {
    return type == LBA2_GL_DEBUG_TYPE_ERROR ? "error" : type == LBA2_GL_DEBUG_TYPE_UNDEFINED_BEHAVIOR ? "undefined behaviour" : type == LBA2_GL_DEBUG_TYPE_PERFORMANCE ? "performance" : "other";
}

static void LBA2_GL_CALLBACK GL_DriverMessage(GLenum source, GLenum type, GLuint id, GLenum severity, GLsizei length,
                                              const GLchar *message, const void *user) {
    U32 n;
    (void)source;
    (void)length;
    (void)user;
    if (severity != LBA2_GL_DEBUG_SEVERITY_HIGH && severity != LBA2_GL_DEBUG_SEVERITY_MEDIUM &&
        !(s_glDebug && severity == LBA2_GL_DEBUG_SEVERITY_LOW)) {
        return;
    }
    /* (performance notes only with LBA2_GL_DEBUG: NVIDIA's "pixel transfer is synchronized with 3D rendering", 131154, comes
       every frame from the depth readback the common layer asks for -- known, and it would push the operations off the trail) */
    if (type == LBA2_GL_DEBUG_TYPE_PERFORMANCE && !s_glDebug) {
        return;
    }
    n = (U32)SDL_AddAtomicInt(&s_driverHead, 1);
    snprintf(s_driverTrail[n % GL_DRIVER_SLOTS], GL_DRIVER_SIZE, "f%u %s %s id %u: %s", s_glFrame, GL_SeverityName(severity),
             GL_MessageTypeName(type), (U32)id, message ? message : "");
    GL_Trail("DRIVER %s %s id %u: %.56s", GL_SeverityName(severity), GL_MessageTypeName(type), (U32)id, message ? message : "");
}

/* The driver's messages since the last time, into the log (main thread; the first 100, then one in 1000) */
static void GL_LogDriverMessages(void) {
    const S32 head = SDL_GetAtomicInt(&s_driverHead);
    if (head - s_driverLogged > GL_DRIVER_SLOTS) {
        Log_Warn("[GL] %d driver messages came too fast to log", head - s_driverLogged - GL_DRIVER_SLOTS);
        s_driverLogged = head - GL_DRIVER_SLOTS;
    }
    for (; s_driverLogged < head; s_driverLogged++) {
        s_driverMessages++;
        if (s_driverMessages <= 100 || s_driverMessages % 1000 == 0) {
            Log_Warn("[GL] driver: %s", s_driverTrail[(U32)s_driverLogged % GL_DRIVER_SLOTS]);
        }
    }
}

static void GL_StartDebugOutput(char *said, size_t size) {
    static const char *const names[] = {"glDebugMessageCallback", "glDebugMessageCallbackKHR", "glDebugMessageCallbackARB"};
    const S32 khr = GL_ExtensionPresent("GL_KHR_debug");
    const S32 arb = GL_ExtensionPresent("GL_ARB_debug_output");
    size_t i;
    snprintf(said, size, "none (the driver has neither KHR_debug nor ARB_debug_output)");
    for (i = 0; i < sizeof(names) / sizeof(names[0]); i++) {
        Lba2GlDebugMessageCallback install = (Lba2GlDebugMessageCallback)SDL_GL_GetProcAddress(names[i]);
        if (install == NULL || (i < 2 && !khr && !arb) || (i == 2 && !arb)) {
            continue;
        }
        install(GL_DriverMessage, NULL);
        if (i < 2) {
            glEnable(LBA2_GL_DEBUG_OUTPUT); /* (KHR: off by default in a context that isn't a debug one) */
        }
        if (s_glDebug) {
            glEnable(LBA2_GL_DEBUG_OUTPUT_SYNCHRONOUS);
        }
        snprintf(said, size, "%s%s", names[i], s_glDebug ? ", synchronous, low severity too" : "");
        break;
    }
    while (glGetError() != GL_NO_ERROR) {
    }
}

static void GL_DiagStart(U32 resX, U32 resY) {
    const char *vendor = (const char *)glGetString(GL_VENDOR);
    const char *renderer = (const char *)glGetString(GL_RENDERER);
    const char *version = (const char *)glGetString(GL_VERSION);
    const char *glsl = (const char *)glGetString(GL_SHADING_LANGUAGE_VERSION);
    const char *debugEnv = SDL_getenv("LBA2_GL_DEBUG");
    const char *crashEnv = SDL_getenv("LBA2_GL_TEST_CRASH");
    const char *errorEnv = SDL_getenv("LBA2_GL_TEST_ERROR");
    GLint maxTexture = 0, viewport[2] = {0, 0};
    int major = 0, minor = 0, profile = 0, flags = 0, pixelW = 0, pixelH = 0;
    char debugOutput[96];
    SDL_Window *win = Window_GetSDLWindow();
    s_glDebug = debugEnv != NULL && debugEnv[0] != '\0' && debugEnv[0] != '0';
    s_glTestCrash = crashEnv != NULL ? (U32)strtoul(crashEnv, NULL, 10) : 0;
    s_glTestError = errorEnv != NULL ? (U32)strtoul(errorEnv, NULL, 10) : 0;
    glGetIntegerv(GL_MAX_TEXTURE_SIZE, &maxTexture);
    glGetIntegerv(GL_MAX_VIEWPORT_DIMS, viewport);
    SDL_GL_GetAttribute(SDL_GL_CONTEXT_MAJOR_VERSION, &major);
    SDL_GL_GetAttribute(SDL_GL_CONTEXT_MINOR_VERSION, &minor);
    SDL_GL_GetAttribute(SDL_GL_CONTEXT_PROFILE_MASK, &profile);
    SDL_GL_GetAttribute(SDL_GL_CONTEXT_FLAGS, &flags);
    if (win) {
        SDL_GetWindowSizeInPixels(win, &pixelW, &pixelH);
    }
    GL_StartDebugOutput(debugOutput, sizeof(debugOutput));
    s_ourContext = SDL_GL_GetCurrentContext();
    s_glContexts++;
    Log_Info("[GL] driver: %s | %s | OpenGL %s | GLSL %s", vendor ? vendor : "?", renderer ? renderer : "?",
             version ? version : "?", glsl ? glsl : "?");
    Log_Info("[GL] context %u: asked %d.%d, profile mask %d, flags 0x%x; max texture %d, max viewport %dx%d; window %dx%d px, "
             "engine %ux%u, %u atlas slots",
             s_glContexts, major, minor, profile, flags, (int)maxTexture, (int)viewport[0], (int)viewport[1], pixelW, pixelH,
             resX, resY, s_atlasSlots);
    Log_Info("[GL] diagnostics: trail of the last %d operations kept for a crash report; driver messages: %s; glGetError %s%s",
             GL_TRAIL_SLOTS, debugOutput, s_glDebug ? "after every operation (LBA2_GL_DEBUG)" : "once a frame and after uploads",
             s_glTestCrash ? " -- LBA2_GL_TEST_CRASH set: a deliberate fault at that frame" : "");
    snprintf(s_glInfo, sizeof(s_glInfo), "%s | %s | OpenGL %s | GLSL %s | max texture %d | window %dx%d px | engine %ux%u | context %u",
             vendor ? vendor : "?", renderer ? renderer : "?", version ? version : "?", glsl ? glsl : "?", (int)maxTexture,
             pixelW, pixelH, resX, resY, s_glContexts);
    if (s_glContexts == 1) {
        Crash_AddState("gl_active", &s_glActive, sizeof(s_glActive), 0);
        Crash_AddState("gl_frame", &s_glFrame, sizeof(s_glFrame), 0);
        Crash_AddState("gl_in_op", &s_glInOp, sizeof(s_glInOp), 0);
        Crash_AddState("gl_errors", &s_glErrors, sizeof(s_glErrors), 0);
        Crash_AddState("gl_last_error", &s_glLastError, sizeof(s_glLastError), 0);
        Crash_AddState("gl_wrong_context", &s_glWrongContext, sizeof(s_glWrongContext), 0);
        Crash_AddTrail("gl_info", s_glInfo, GL_INFO_SIZE, 1, &s_glInfoCount);
        Crash_AddTrail("gl_driver", &s_driverTrail[0][0], GL_DRIVER_SIZE, GL_DRIVER_SLOTS, (const volatile U32 *)&s_driverHead.value);
        Crash_AddTrail("gl", &s_trail[0][0], GL_TRAIL_SIZE, GL_TRAIL_SLOTS, (const volatile U32 *)&s_trailHead.value);
    }
}

/* The wrappers: the trail before, the check after (always: `check`; with LBA2_GL_DEBUG: every one) */
#define GL_OP_BEGIN(...)    \
    do {                    \
        GL_Trail(__VA_ARGS__); \
        s_glInOp = 1;       \
    } while (0)
#define GL_OP_END(name, check)              \
    do {                                    \
        s_glInOp = 0;                       \
        GL_CheckContext(name);              \
        if ((check) || s_glDebug) {         \
            GL_CheckErrors(name);           \
        }                                   \
    } while (0)

static S32 D_CreateContext(U32 resX, U32 resY) {
    const S32 was = s_initialized;
    S32 ok;
    GL_OP_BEGIN("CreateContext %ux%u", resX, resY);
    ok = GL_CreateContext(resX, resY);
    s_glInOp = 0;
    if (ok && !was) {
        s_glActive = 1;
        GL_DiagStart(resX, resY);
        GL_CheckErrors("CreateContext");
    } else if (!ok) {
        GL_Trail("CreateContext failed");
        Log_Warn("[GL] the context could not be created (%ux%u): see the [GL] lines above", resX, resY);
    }
    return ok;
}
static void D_DestroyContext(void) {
    GL_OP_BEGIN("DestroyContext");
    GL_LogDriverMessages();
    GL_DestroyContext();
    s_glActive = 0;
    s_glInOp = 0;
    s_ourContext = NULL;
}
static S32 D_TargetCreate(U32 width, U32 height) {
    S32 ok;
    GL_OP_BEGIN("TargetCreate %ux%u", width, height);
    ok = GL_TargetCreate(width, height);
    GL_OP_END("TargetCreate", 1);
    if (!ok) {
        Log_Warn("[GL] the offscreen target (%ux%u) could not be created", width, height);
    }
    return ok;
}
static void D_TargetDestroy(void) {
    GL_OP_BEGIN("TargetDestroy");
    GL_TargetDestroy();
    GL_OP_END("TargetDestroy", 1);
}
static void D_TargetBindClear(U32 rgb) {
    GL_OP_BEGIN("TargetBindClear 0x%06x", rgb);
    GL_TargetBindClear(rgb);
    GL_OP_END("TargetBindClear", 0);
}
static void D_TargetRestoreTerrainFrom(const void *drawnArgb) {
    GL_OP_BEGIN("TargetRestoreTerrainFrom");
    GL_TargetRestoreTerrainFrom(drawnArgb);
    GL_OP_END("TargetRestoreTerrainFrom", 0);
}

/* (the CLUT shader reads GpuVertex.ClutRow in per-vertex batches: aRowHalf) */
static S32 GL_PerVertexClutRow(void) { return 1; }

static S32 D_TargetReadDepthDown(void *dst, U32 width, U32 height) {
    S32 ok;
    GL_OP_BEGIN("TargetReadDepthDown %ux%u", width, height);
    ok = GL_TargetReadDepthDown(dst, width, height);
    GL_OP_END("TargetReadDepthDown", 1);
    return ok;
}
static S32 D_TargetReadDepth(void *dst, U32 width, U32 height) {
    S32 ok;
    GL_OP_BEGIN("TargetReadDepth %ux%u", width, height);
    ok = GL_TargetReadDepth(dst, width, height);
    GL_OP_END("TargetReadDepth", 1); /* (glReadPixels has waited for the GPU already) */
    return ok;
}
static S32 D_TargetReadColor(void *dst, U32 width, U32 height) {
    S32 ok;
    GL_OP_BEGIN("TargetReadColor %ux%u", width, height);
    ok = GL_TargetReadColor(dst, width, height);
    GL_OP_END("TargetReadColor", 1);
    return ok;
}
static S32 D_TargetSnapshotTerrain(void) {
    S32 ok;
    GL_OP_BEGIN("TargetSnapshotTerrain");
    ok = GL_TargetSnapshotTerrain();
    GL_OP_END("TargetSnapshotTerrain", 0);
    return ok;
}
static void D_TargetRestoreTerrain(void) {
    GL_OP_BEGIN("TargetRestoreTerrain");
    GL_TargetRestoreTerrain();
    GL_OP_END("TargetRestoreTerrain", 0);
}
static void D_SetVSync(S32 enabled) {
    GL_OP_BEGIN("SetVSync %d", enabled);
    GL_SetVSync(enabled);
    GL_OP_END("SetVSync", 1);
}
static void D_TexUpdatePresent(const void *pixels, U32 pitch, U32 width, U32 height, S32 rectX, S32 rectY, S32 rectW, S32 rectH,
                               S32 linear, S32 indexed) {
    GL_OP_BEGIN("TexUpdatePresent %ux%u pitch %u rect %d,%d %dx%d%s%s", width, height, pitch, rectX, rectY, rectW, rectH,
                linear ? " linear" : "", indexed ? " indexed" : "");
    GL_TexUpdatePresent(pixels, pitch, width, height, rectX, rectY, rectW, rectH, linear, indexed);
    GL_OP_END("TexUpdatePresent", 0);
}
static void D_TexUpdateAtlas(const void *lum) {
    GL_OP_BEGIN("TexUpdateAtlas");
    GL_TexUpdateAtlas(lum);
    GL_OP_END("TexUpdateAtlas", 0);   /* (FRAME_CHECKED: below) */
}
static void D_TexUpdateCLUT(const void *lum) {
    GL_OP_BEGIN("TexUpdateCLUT");
    GL_TexUpdateCLUT(lum);
    GL_OP_END("TexUpdateCLUT", 0);    /* (FRAME_CHECKED) */
}
static void D_TexUpdatePalette(const void *argb) {
    GL_OP_BEGIN("TexUpdatePalette");
    GL_TexUpdatePalette(argb);
    GL_OP_END("TexUpdatePalette", 1);
}
static void D_TexUpdateBricks(const void *rg, U32 width, U32 height) {
    GL_OP_BEGIN("TexUpdateBricks %ux%u", width, height);
    GL_TexUpdateBricks(rg, width, height);
    GL_OP_END("TexUpdateBricks", 0);  /* (FRAME_CHECKED) */
}
static void D_TexUpdateSprites(const void *rg, U32 width, U32 height) {
    GL_OP_BEGIN("TexUpdateSprites %ux%u", width, height);
    GL_TexUpdateSprites(rg, width, height);
    GL_OP_END("TexUpdateSprites", 0); /* (FRAME_CHECKED) */
}
static void D_TexUpdateTransPal(const void *lum) {
    GL_OP_BEGIN("TexUpdateTransPal");
    GL_TexUpdateTransPal(lum);
    GL_OP_END("TexUpdateTransPal", 1);
}
static void D_TexUpdateBlendLog(const void *rg, U32 width, U32 height) {
    GL_OP_BEGIN("TexUpdateBlendLog %ux%u", width, height);
    GL_TexUpdateBlendLog(rg, width, height);
    GL_OP_END("TexUpdateBlendLog", 0);
}
static S32 D_TargetCopyColorRect(U32 x, U32 y, U32 width, U32 height) {
    S32 ok;
    GL_OP_BEGIN("TargetCopyColorRect %u,%u %ux%u", x, y, width, height);
    ok = GL_TargetCopyColorRect(x, y, width, height);
    GL_OP_END("TargetCopyColorRect", 0);
    return ok;
}
static void D_DrawTriangles(const GpuVertex *verts, U32 vertexCount, const GpuDrawParams *params) {
    GL_OP_BEGIN("DrawTriangles %u verts, mode %d alpha %d blend %d depth %d/%d sprites %d clip %d,%d-%d,%d", vertexCount,
                params ? params->polyMode : -1, params ? params->alphaMode : -1, params ? params->blend : -1,
                params ? params->depthTest : -1, params ? params->depthWrite : -1, params ? params->spriteAtlas : -1,
                params ? params->clipX0 : 0, params ? params->clipY0 : 0, params ? params->clipX1 : 0, params ? params->clipY1 : 0);
    if (s_glTestCrash != 0 && s_glFrame >= s_glTestCrash) {
        volatile U32 *nowhere = NULL;
        GL_Trail("DrawTriangles (TEST CRASH: LBA2_GL_TEST_CRASH=%u, a deliberate fault)", s_glTestCrash);
        Log_Warn("[GL] LBA2_GL_TEST_CRASH=%u: a deliberate fault in DrawTriangles now (frame %u)", s_glTestCrash, s_glFrame);
        *nowhere = 0xDEAD;
    }
    GL_DrawTriangles(verts, vertexCount, params);
    GL_OP_END("DrawTriangles", 0);
}
/* (a frame's composite starts here: the frame's count, its errors and the driver's messages)
   FRAME_CHECKED: the uploads made every frame -- the CLUT, the atlas pages (an animated texture's again each frame), the brick and
   sprite pages -- are checked here, with the frame's drawing, not each on its own: glGetError waits for NVIDIA's driver thread
   (threaded optimisation), and those waits were about a millisecond of an outdoor frame at 1280x800 (2026-11-28). An error is still
   logged (as after "the frame's drawing") and the trail still has the operations in order; LBA2_GL_DEBUG checks after each again. */
static void D_ClearBackbuffer(void) {
    s_glFrame++;
    GL_CheckErrors("the frame's drawing");
    GL_LogDriverMessages();
    GL_OP_BEGIN("ClearBackbuffer");
    GL_ClearBackbuffer();
    if (s_glTestError != 0 && s_glFrame == s_glTestError) {
        Log_Warn("[GL] LBA2_GL_TEST_ERROR=%u: a deliberate GL error now (glEnable of an enum no GL has)", s_glTestError);
        glEnable((GLenum)0xBAD1);
    }
    GL_OP_END("ClearBackbuffer", s_glTestError != 0 && s_glFrame == s_glTestError);
}
static void D_DrawPresentQuad(S32 which, S32 linear, S32 opaqueX0, S32 opaqueY0, S32 opaqueX1, S32 opaqueY1) {
    GL_OP_BEGIN("DrawPresentQuad %s%s", which == 0 ? "scene" : "overlay", linear ? " linear" : "");
    GL_DrawPresentQuad(which, linear, opaqueX0, opaqueY0, opaqueX1, opaqueY1);
    GL_OP_END("DrawPresentQuad", 0);
}
static void D_TexUpdateAtlasSlot(const void *lum, U32 slot) {
    GL_OP_BEGIN("TexUpdateAtlasSlot %u", slot);
    GL_TexUpdateAtlasSlot(lum, slot);
    GL_OP_END("TexUpdateAtlasSlot", 0); /* (FRAME_CHECKED) */
}

/* ── Backend vtable ─────────────────────────────────────────────────────── */
/* (the operations through the diagnostics' wrappers above; the queries straight) */

const GpuRendererBackend GpuRendererBackendGL = {
    "opengl",
    D_CreateContext,
    D_DestroyContext,
    D_TargetCreate,
    D_TargetDestroy,
    GL_TargetIsValid,
    D_TargetBindClear,
    GL_TargetWidth,
    GL_TargetHeight,
    D_TargetReadDepth,
    D_TargetReadColor,
    D_TargetSnapshotTerrain,
    D_TargetRestoreTerrain,
    D_SetVSync,
    D_TexUpdatePresent,
    D_TexUpdateAtlas,
    D_TexUpdateCLUT,
    D_TexUpdatePalette,
    D_TexUpdateBricks,
    D_TexUpdateSprites,
    D_TexUpdateTransPal,
    D_TexUpdateBlendLog,
    D_TargetCopyColorRect,
    D_DrawTriangles,
    D_ClearBackbuffer,
    D_DrawPresentQuad,
    GL_AtlasSlots,
    D_TexUpdateAtlasSlot,
    GL_SetSceneDrawnPalette,
    D_TargetReadDepthDown,
    GL_PerVertexClutRow,
    D_TargetRestoreTerrainFrom,
    NULL, /* DriverTitle: OpenGL is the backend's own name */
};

#endif /* USE_GPURENDERER */
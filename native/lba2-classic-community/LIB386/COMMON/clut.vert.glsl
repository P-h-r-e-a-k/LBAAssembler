##ifdef GL_ES
#version 100
##endif
##ifdef GL_CORE
#version 110
##endif
##ifdef SDL3GPU
#version 450
/* GpuVertex as it is (RENDER_SDL3GPU.CPP S3_CreateClutPipeline): its fields in pairs and fours, whole numbers */
layout(location = 0) in ivec2 aPosXY;
layout(location = 1) in uvec2 aTexUV;
layout(location = 2) in uvec2 aLightZ;     /* Light, ZO */
layout(location = 3) in uvec2 aRepTex;     /* RepMask, TexOffset */
layout(location = 4) in uvec4 aModeFlat;   /* Mode, Flat, Flags, Slot */
layout(location = 5) in uvec4 aBox;        /* the texture coordinates' box */
layout(location = 6) in uvec2 aRowHalf;    /* ClutRow, Half */
/* uRowShift: how far down a polygon goes, but one with GPU_MODE_ON_PIXELS (Mode's bit 7) */
layout(std140, set = 1, binding = 0) uniform ScreenParams { vec2 uScreenScale; float uRowShift; float uPadScreen; };
layout(location = 0) out vec2 vTexCoord;
layout(location = 1) out vec2 vTexCoordOverW;
layout(location = 2) out float vInvW;
layout(location = 3) out float vLight;
layout(location = 4) out float vRepMask;
layout(location = 5) out float vZ;
layout(location = 6) out float vZOverW;
layout(location = 7) flat out float vTexOffset;
layout(location = 8) flat out float vMode;
layout(location = 9) flat out float vFlat;
layout(location = 10) flat out float vFlags;
layout(location = 11) flat out float vSlot;
layout(location = 12) flat out vec4 vUVBox;
layout(location = 13) flat out vec2 vRowHalf; /* the CLUT's base row, and the half of its box a ground triangle fills */
layout(location = 14) out vec2 vEng; /* the engine pixel: the cut-away's circle */
void main() {
    vec2 aPos = vec2(aPosXY) + vec2(0.0, aModeFlat.x >= 128u ? 0.0 : uRowShift);
    vec2 aTexCoord = vec2(aTexUV);
    float aZ = float(aLightZ.y);
    float cx = aPos.x * uScreenScale.x - 1.0;
    float cy = 1.0 - aPos.y * uScreenScale.y;
    gl_Position = vec4(cx, cy, 1.0 - aZ / 65535.0, 1.0);
    float invW = 1.0 / max(aZ, 1.0);
    vTexCoord = aTexCoord;
    vTexCoordOverW = aTexCoord * invW;
    vInvW = invW;
    vLight = float(aLightZ.x);
    vRepMask = float(aRepTex.x);
    vZ = aZ;
    vZOverW = aZ * invW;
    vTexOffset = float(aRepTex.y);
    vMode = float(aModeFlat.x & 127u);
    vFlat = float(aModeFlat.y);
    vFlags = float(aModeFlat.z);
    vSlot = float(aModeFlat.w);
    vUVBox = vec4(aBox) / 256.0;
    vRowHalf = vec2(aRowHalf);
    vEng = aPos;
}
##else
attribute vec2 aPos;
attribute vec2 aTexCoord;
attribute float aLight;
attribute float aZ;
attribute float aRepMask;
uniform vec2 uScreenScale; /* 2.0/resX, 2.0/resY */
/* Perspective-correct interpolation: the SW rasterizer
   (POLYTZF/POLYTEXZ, Z-textured types 16-24) interpolates
   MapU/MapV/ZBuf over W = 1/Z.  w=1.0 in clip space makes varyings
   interpolate affinely in screen space, so premultiply by 1/Z here
   and divide in the fragment shader.  aZ is GET_ZO(Z0) (proportional
   to Z0); the constant of proportionality cancels in the fragment
   division.  uPerspCorrect selects the corrected pair; otherwise the
   raw affine varyings are used (types 8-15, SW POLYTEXT/POLYGTEX). */
varying vec2 vTexCoord;
varying vec2 vTexCoordOverW;
varying float vInvW;
varying float vLight;
varying float vRepMask;
varying float vZ;
varying float vZOverW;
void main() {
    float cx = aPos.x * uScreenScale.x - 1.0;
    float cy = 1.0 - aPos.y * uScreenScale.y;
    gl_Position = vec4(cx, cy, 1.0 - aZ / 65535.0, 1.0);
    float invW = 1.0 / max(aZ, 1.0);
    vTexCoord = aTexCoord;
    vTexCoordOverW = aTexCoord * invW;
    vInvW = invW;
    vLight = aLight;
    vRepMask = aRepMask;
    vZ = aZ;
    vZOverW = aZ * invW;
}
##endif
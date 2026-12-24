##ifdef GL_ES
#version 100
precision mediump float;
##endif
##ifdef GL_CORE
#version 110
##endif
##ifdef SDL3GPU
#version 450
/* Replicates the SW CLUT pipeline:
   1. Sample atlas  → 8-bit palette index (texel)
   2. CLUT lookup   → texel lit by gouraud intensity
   3. Palette lookup → ARGB color
   The CLUT is the full 64 KB fog table (256×256). SetCLUT selects a
   16-row block within it, but the gouraud value's high byte indexes
   into the correct rows directly. The GL backend's shader (RENDER_GL.CPP
   s_clutFragSrc) is the reference: GPU_POLYMODE_PER_VERTEX batches carry
   each polygon's mode, colour, flags and texture window in its vertices. */
layout(set = 2, binding = 0) uniform sampler2D uAtlas;   /* 256×256 LUMINANCE */
layout(set = 2, binding = 1) uniform sampler2D uCLUT;    /* 256×256 LUMINANCE (fog table) */
layout(set = 2, binding = 2) uniform sampler2D uPalette; /* 256×1 ARGB (paletteLUT) */
layout(set = 2, binding = 3) uniform sampler2D uBlendSrcLog; /* full-screen RG8: R = walked source index, G = Log index */
layout(set = 2, binding = 4) uniform sampler2D uBlendDst;    /* per-sprite FBO rect copy, A = destination index */
layout(set = 2, binding = 5) uniform sampler2D uTransPal;    /* 256×256 R8 blend table: row = source, column = destination */
layout(set = 2, binding = 6) uniform sampler2D uTransDst;    /* the target before a TRANS batch, A = the index under each pixel */
layout(std140, set = 3, binding = 0) uniform GpuParams {
    int   uPolyMode;      /* 0=texture 1=flat 2=gouraud 3=gouraudTable
                             4=textureNoCLUT 5=fogSmooth 6=sceneShadow
                             7=brickQuad 8=blendSprite 9=per vertex */
    int   uAlphaMode;     /* 0=opaque 1=TRANS(semi) 2=TRAME(stipple) */
    float uFlatColor;     /* palette index (mode 1) / CLUT column (mode 3) */
    int   uBilinear;      /* 0=nearest 1=bilinear CLUT sampling */
    int   uPerspCorrect;  /* 1=perspective-correct UV/Z (types 16-24) */
    int   uChromaKey;     /* 0=off 1=discard palette index 0 (INCRUST) */
    float uCLUTBaseRow;   /* CLUT row offset for gouraud table (mode 3) */
    float uScaledFogNear; /* Fill_ScaledFogNear (fog-smooth distance, mode 5) */
    float uFogRowScale;   /* Fill_Fog_Factor / 65536 (fog-smooth, mode 5) */
    float uBrickW;        /* brick atlas width (mode 7) */
    float uBrickH;        /* brick atlas height (mode 7) */
    float uBrickPad;
    float uBlendLogW;     /* blend page width in pixels (mode 8) */
    float uBlendLogH;     /* blend page height in pixels (mode 8) */
    float uBlendDstW;     /* dst rect width in pixels (mode 8) */
    float uBlendDstH;     /* dst rect height in pixels (mode 8) */
    float uFlatRow;       /* mode 0: >= 0 pins the CLUT row, -1 = light-derived */
    int   uPerVertex;     /* 1 = GPU_POLYMODE_PER_VERTEX: mode, colour, flags and texture window from the vertex */
    float uAtlasSlots;    /* the atlas texture's page slots, stacked: 256 x 256*uAtlasSlots */
    float uCutInner;      /* the cut-away: every pixel cut within this, every other one out to uCut.z */
    vec4  uCut;           /* the cut-away round the hero: middle xy, radius z (engine pixels), depth w */
    vec2  uTransDstSize;  /* TRANS: uTransDst's size in target pixels; 0: no copy */
    float uTargetH;   /* the target's height: the dither's and TRAME's rows counted from its foot, as GL's window counts them */
    float uTransPad;
};
layout(location = 0) in vec2 vTexCoord;
layout(location = 1) in vec2 vTexCoordOverW;
layout(location = 2) in float vInvW;
layout(location = 3) in float vLight;
layout(location = 4) in float vRepMask;
layout(location = 5) in float vZ;
layout(location = 6) in float vZOverW;
layout(location = 7) flat in float vTexOffset;
layout(location = 8) flat in float vMode;
layout(location = 9) flat in float vFlat;
layout(location = 10) flat in float vFlags;
layout(location = 11) flat in float vSlot;
layout(location = 12) flat in vec4 vUVBox;
layout(location = 13) flat in vec2 vRowHalf;
layout(location = 14) in vec2 vEng;
layout(location = 0) out vec4 FragColor;

/* A page texel's place in the atlas texture: its slot's rows. */
vec2 atlasPageUV(vec2 t, float slot) {
    return vec2((t.x + 0.5) / 256.0, (t.y + slot * 256.0 + 0.5) / (256.0 * uAtlasSlots));
}
/* The texel of a wrapped window position p in the atlas page: the window starts at off (column, row) and runs on as linear memory,
   as the software sampler's PtrMap[offset + mask] does. */
vec2 atlasTexel(vec2 p, vec2 off) {
    float x = p.x + off.x;
    float carry = floor(x / 256.0);
    return vec2(x - carry * 256.0, p.y + off.y + carry);
}
/* A 4x4 ordered dither's threshold at this pixel, 0.5/16 .. 15.5/16 (mean 0.5): the dithered Gouraud types' row is floor(light row +
   it), whose mean is the light row itself, as the software's fillers give (GpuVertex.Flags bit 6). */
float bayer2(vec2 p) {
    float x = mod(p.x, 2.0);
    float y = mod(p.y, 2.0);
    return 2.0 * abs(x - y) + y;
}
float ditherAt(vec2 frag) {
    vec2 f = floor(frag);
    return (4.0 * bayer2(f) + bayer2(floor(f / 2.0)) + 0.5) / 16.0;
}
/* Look up a palette index through the CLUT, returning the final RGBA
   color.  `palIdx` is the raw atlas texel (palette index) and
   `gouraudRow` the CLUT row selected by the gouraud intensity. */
vec4 clutLookup(float palIdx, float gouraudRow) {
    vec2 cuv = vec2((palIdx + 0.5) / 256.0,
                    (gouraudRow + 0.5) / 256.0);
    float lit = texture(uCLUT, cuv).r * 255.0;
    return texture(uPalette, vec2((lit + 0.5) / 256.0, 0.5));
}
/* Whether any of the texel at t is in the half of its box a ground triangle fills (GpuVertex.Half): from the corner the half has whole,
   the texel's nearest point's share of the box's width and of its height come to less than one. */
bool inHalf(vec2 t) {
    float corner = vRowHalf.y - 1.0; /* the corner left out: + 1 at UMax, + 2 at VMax */
    vec2 size = vUVBox.zw - vUVBox.xy;
    vec2 low = max(t - vUVBox.xy, 0.0) / size;
    vec2 high = max(vUVBox.zw - t - 1.0, 0.0) / size;
    return (mod(corner, 2.0) > 0.5 ? low.x : high.x) + (corner > 1.5 ? low.y : high.y) < 1.0;
}
/* Bilinear CLUT sampling: sample 4 atlas texels, CLUT each one, then
   interpolate the resulting RGBA colors.  This avoids the artifact
   where hardware bilinear on palette indices produces garbage colors. */
vec4 bilinearCLUT(vec2 tc, float widthMask, float heightMask,
                  float gouraudRow, vec2 off, int chromaKey, float slot) {
    float u = mod(tc.x, widthMask + 1.0);
    float v = mod(tc.y, heightMask + 1.0);
    float iu = floor(u);
    float iv = floor(v);
    float fu = u - iu;
    float fv = v - iv;
    float iu1 = iu + 1.0;
    float iv1 = iv + 1.0;
    /* (a polygon's second texel kept within its own texture coordinates, its last column and row: GpuVertex.UMin..VMax) */
    if (uPerVertex != 0 && vUVBox.z >= vUVBox.x) {
        if (floor(tc.x) + 1.0 > max(ceil(vUVBox.z) - 1.0, floor(vUVBox.x))) iu1 = iu;
        if (floor(tc.y) + 1.0 > max(ceil(vUVBox.w) - 1.0, floor(vUVBox.y))) iv1 = iv;
    }
    /* Wrap each of the 4 texel positions */
    vec2 p00 = vec2(mod(iu, widthMask + 1.0), mod(iv, heightMask + 1.0));
    vec2 p10 = vec2(mod(iu1, widthMask + 1.0), mod(iv, heightMask + 1.0));
    vec2 p01 = vec2(mod(iu, widthMask + 1.0), mod(iv1, heightMask + 1.0));
    vec2 p11 = vec2(mod(iu1, widthMask + 1.0), mod(iv1, heightMask + 1.0));
    /* Sample atlas → CLUT → palette for each texel */
    float t00 = texture(uAtlas, atlasPageUV(atlasTexel(p00, off), slot)).r * 255.0;
    float t10 = texture(uAtlas, atlasPageUV(atlasTexel(p10, off), slot)).r * 255.0;
    float t01 = texture(uAtlas, atlasPageUV(atlasTexel(p01, off), slot)).r * 255.0;
    float t11 = texture(uAtlas, atlasPageUV(atlasTexel(p11, off), slot)).r * 255.0;
    /* Chroma key: discard if nearest texel (p00) is index 0.
       Matches SW nearest-neighbor behaviour for INCRUST types. */
    if (chromaKey != 0 && t00 < 0.5) discard;
    vec4 c00 = clutLookup(t00, gouraudRow);
    vec4 c10 = clutLookup(t10, gouraudRow);
    vec4 c01 = clutLookup(t01, gouraudRow);
    vec4 c11 = clutLookup(t11, gouraudRow);
    /* (a cut-out's see-through neighbours take the nearest texel's colour: no dark fringe round leaves and railings) */
    if (chromaKey != 0) {
        if (t10 < 0.5) c10 = c00;
        if (t01 < 0.5) c01 = c00;
        if (t11 < 0.5) c11 = c00;
    }
    /* (a ground triangle's picture is half of its box, and what is past the diagonal isn't its own: such a texel takes the nearest one's
       colour, and the one across from it the two beside it's) */
    if (uPerVertex != 0 && vRowHalf.y > 0.5) {
        bool in10 = inHalf(vec2(iu1, iv));
        bool in01 = inHalf(vec2(iu, iv1));
        if (!in10) c10 = c00;
        if (!in01) c01 = c00;
        if (!inHalf(vec2(iu1, iv1))) c11 = 0.5 * (c10 + c01);
    }
    /* (the colour smoothed, its alpha -- the palette index the target keeps -- one texel's whole) */
    vec4 m = mix(mix(c00, c10, fu), mix(c01, c11, fu), fv);
    m.a = c00.a;
    return m;
}
void main() {
    vec4 color;
    float clutBase = uPerVertex != 0 ? vRowHalf.x : uCLUTBaseRow;
    int polyMode = uPolyMode;
    float flatColor = uFlatColor;
    float flatRow = uFlatRow;
    int chromaKey = uChromaKey;
    int alphaMode = uAlphaMode;
    vec2 texOff = vec2(0.0, 0.0);
    float slot = 0.0;
    float lightAdd = 0.0; /* (added to the light row before its floor: 0 the plain types' rounding, ditherAt the dithered) */
    float fogRow = -1.0;
    if (uPerVertex != 0) {
        polyMode = int(floor(vMode + 0.5));
        flatColor = floor(vFlat + 0.5);
        float fl = floor(vFlags + 0.5);
        chromaKey = int(mod(fl, 2.0));
        float rowKind = mod(floor(fl / 2.0), 4.0);
        flatRow = rowKind < 0.5 ? -1.0 : (rowKind < 1.5 ? clutBase : clutBase + flatColor);
        alphaMode = int(mod(floor(fl / 8.0), 4.0));
        float to = floor(vTexOffset + 0.5);
        texOff = vec2(mod(to, 256.0), floor(to / 256.0));
        slot = floor(vSlot + 0.5);
        /* (bit 7 of the slot: scenery the cut-away round the hero cuts -- inside the circle, nearer than him, left out; from
           uCutInner out only every other pixel) */
        if (slot > 127.5) {
            slot -= 128.0;
            vec2 px = floor(vEng);
            vec2 d = px - uCut.xy;
            float dd = dot(d, d);
            if (uCut.z > 0.0 && dd <= uCut.z * uCut.z && vZ < uCut.w &&
                (dd <= uCutInner * uCutInner || mod(px.x + px.y, 2.0) < 0.5)) discard;
        }
        /* bit 5: a Gouraud or texel-is-index polygon of the fog fillers -- each pixel's palette index through the current CLUT row,
           which a Gouraud one carries in its texture window, a texel-is-index one in its light; bit 6: a dithered Gouraud type */
        if (mod(floor(fl / 32.0), 2.0) > 0.5) fogRow = polyMode == 4 ? floor(vLight + 0.5) : to;
        /* (a row marked 0x100: a polygon across fog bands, fogged by each pixel's depth, as the software's Fill_FogBandOf) */
        if (fogRow > 255.5) {
            float zq = floor(vZ / 64.0) * 64.0 + 32.0;
            fogRow = mod(fogRow, 16.0) + 16.0 * clamp(floor(15.0 * (zq - uScaledFogNear) / max(65536.0 - uScaledFogNear, 1.0)), 0.0, 15.0);
        }
        if (mod(floor(fl / 64.0), 2.0) > 0.5) lightAdd = ditherAt(vec2(gl_FragCoord.x, uTargetH - gl_FragCoord.y));
    }
    float lightRow = floor((vLight + 128.0) / 256.0 + lightAdd);
    /* Select perspective-corrected or affine texture varyings.
       uPerspCorrect is 1 for Z-textured types (16-24), where the SW
       rasterizer divides MapU/MapV by W = 1/Z; types 8-15
       (SW POLYTEXT/POLYGTEX) interpolate affinely. The Z-buffer value
       is affine in every SW filler, so vZ is never corrected. */
    vec2 tc = mix(vTexCoord, vTexCoordOverW / vInvW, float(uPerspCorrect));
    if (polyMode == 0) {
        /* Textured: atlas → CLUT → palette. SW init: Fill_CurGouraudMin = (Pt_Light << 8) + 0x8000: the +128 rounding bias. */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        float gouraudRow = lightRow + clutBase;
        /* SW flat-textured fillers index the CLUT at the batch base row and never read Pt_Light: flatRow >= 0 pins the row */
        if (flatRow >= 0.0) {
            gouraudRow = flatRow;
        }
        if (uBilinear != 0) {
            color = bilinearCLUT(tc, widthMask, heightMask, gouraudRow, texOff, chromaKey, slot);
        } else {
            float wrappedU = mod(tc.x, widthMask + 1.0);
            float wrappedV = mod(tc.y, heightMask + 1.0);
            vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);
            float texel = texture(uAtlas, atlasUV).r * 255.0;
            /* Chroma key: atlas texel 0 = transparent, discarded before the CLUT (INCRUST types only) */
            if (chromaKey != 0 && texel < 0.5) discard;
            color = clutLookup(texel, gouraudRow);
        }
    } else if (polyMode == 1) {
        /* Flat solid: single palette color (a fog filler's through its row, pixel by pixel) */
        float palIdx = flatColor;
        if (fogRow >= 0.0) palIdx = texture(uCLUT, vec2((palIdx + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;
        color = texture(uPalette, vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (polyMode == 2) {
        /* Gouraud (types 4/5): palette = (color + (light+128)/256) */
        float palIdx = mod(flatColor + lightRow, 256.0);
        /* (the fog fillers' Gouraud: the index through the current CLUT row -- Filler_GouraudFog) */
        if (fogRow >= 0.0) {
            palIdx = texture(uCLUT, vec2((palIdx + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;
            palIdx = floor(palIdx + 0.5);
        }
        color = texture(uPalette, vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (polyMode == 4) {
        /* Texture without CLUT (types 8 and 12): the atlas texel IS the palette index */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        float wrappedU = mod(tc.x, widthMask + 1.0);
        float wrappedV = mod(tc.y, heightMask + 1.0);
        vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);
        float palIdx = texture(uAtlas, atlasUV).r * 255.0;
        if (chromaKey != 0 && palIdx < 0.5) discard;
        /* (the fog fillers' texel through the current CLUT row -- Filler_TextureFog) */
        if (fogRow >= 0.0) {
            palIdx = texture(uCLUT, vec2((floor(palIdx + 0.5) + 0.5) / 256.0, (fogRow + 0.5) / 256.0)).r * 255.0;
            palIdx = floor(palIdx + 0.5);
        }
        color = texture(uPalette, vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (polyMode == 5) {
        /* Texture Z Fog Smooth (type 24, e.g. sea/sky): a fixed CLUT base (12 rows in) plus a per-pixel distance-based fog row,
           Pt_Light ignored -- fogRow/256 = ((fogDist * Fill_Fog_Factor) >> 16) & 0xF0, uFogRowScale = Fill_Fog_Factor / 65536 */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        float wrappedU = mod(tc.x, widthMask + 1.0);
        float wrappedV = mod(tc.y, heightMask + 1.0);
        vec2 atlasUV = atlasPageUV(atlasTexel(vec2(floor(wrappedU), floor(wrappedV)), texOff), slot);
        float texel = texture(uAtlas, atlasUV).r * 255.0;
        float fogDist = max(vZ - uScaledFogNear, 0.0);
        float fogRow16 = floor(fogDist * uFogRowScale);
        float clutRow = 12.0 + floor(mod(fogRow16, 256.0) / 16.0) * 16.0;
        color = clutLookup(texel, clutRow);
    } else if (polyMode == 6) {
        /* Scene shadow span: flat black at flatColor alpha; flatRow >= 0: a tint's spans, that palette colour at the alpha */
        color = flatRow >= 0.0 ? vec4(texture(uPalette, vec2((flatRow + 0.5) / 256.0, 0.5)).rgb, flatColor)
                               : vec4(0.0, 0.0, 0.0, flatColor);
    } else if (polyMode == 7) {
        /* Brick or sprite atlas (GpuScene): R8G8 page, R = palette index,
            G = valid. The valid byte is 0 or 1 (not 0 or 255), so after
            UNORM normalize the flag is 0.0 or 1/255 — compare against half
            a step, not 0.5, or every brick discards. */
        vec2 uv = vTexCoord / vec2(uBrickW, uBrickH);
        vec2 t = texture(uAtlas, uv).rg;
        if (t.y < (0.5 / 255.0)) discard;
        color = texture(uPalette, vec2((t.x * 255.0 + 0.5) / 256.0, 0.5));
    } else if (polyMode == 8) {
        /* Blend sprite (EXTRA_TRANSPARENT): integer ScaleSpriteTransp
            equivalent. vTexCoord is the local rect pixel coordinate; the CPU
            walk put the sampled source index (R) and the live Log index (G)
            in uBlendSrcLog, the scene's pre-draw destination index sits in
            uBlendDst.a (Log wins where the software path read Log), and
            uTransPal is the 64 KB transpTable (row = source, column =
            destination). Palette index 0 is skipped by the software walk —
            discard reproduces that. The result color's alpha carries the
            result index so a chained blend sprite sees it as destination. */
        vec2 px = floor(vTexCoord);
        vec4 sl = texture(uBlendSrcLog,
                          (px + 0.5) / vec2(uBlendLogW, uBlendLogH));
        float srcIdx = floor(sl.r * 255.0 + 0.5);
        if (srcIdx < 0.5) discard;
        float logIdx = floor(sl.g * 255.0 + 0.5);
        float dstIdx = floor(texture(uBlendDst,
                                     (px + 0.5) / vec2(uBlendDstW, uBlendDstH))
                                .a * 255.0 + 0.5);
        if (logIdx >= 0.5) dstIdx = logIdx;
        float result = floor(texture(uTransPal,
                                     vec2((dstIdx + 0.5) / 256.0,
                                          (srcIdx + 0.5) / 256.0))
                                 .r * 255.0 + 0.5);
        color = texture(uPalette, vec2((result + 0.5) / 256.0, 0.5));
        color.a = result / 255.0;
    } else {
        /* Gouraud table (types 6/7): CLUT lookup, color = column (the same rounding and dither as mode 0) */
        float gouraudRow = lightRow + clutBase;
        vec2 clutUV = vec2((flatColor + 0.5) / 256.0,
                           (gouraudRow + 0.5) / 256.0);
        float palIdx = texture(uCLUT, clutUV).r * 255.0;
        color = texture(uPalette, vec2((palIdx + 0.5) / 256.0, 0.5));
    }
    /* TRAME stipple: discard every other fragment (50% coverage), the kept ones opaque as the software's are -- drawn unblended, their
       alpha the palette's: their own index, which a blend over them reads */
    if (alphaMode == 2) {
        if (mod(floor(gl_FragCoord.x) + floor(uTargetH - gl_FragCoord.y), 2.0) < 1.0)
            discard;
    }
    /* TRANS: the index under the pixel -- the target's alpha, from the copy the backend made -- its low nibble in the polygon's colour
       band, as the software's Filler_Transparent, written whole; without the copy, half over what is under it */
    if (alphaMode == 1) {
        if (uTransDstSize.x > 0.0) {
            float under = floor(texture(uTransDst, gl_FragCoord.xy / uTransDstSize).a * 255.0 + 0.5);
            float res = mod(under, 16.0) + floor(flatColor / 16.0) * 16.0;
            color = texture(uPalette, vec2((res + 0.5) / 256.0, 0.5));
        } else {
            color.a = 0.5;
        }
    }
    FragColor = color;
}
##else
/* Replicates the SW CLUT pipeline:
   1. Sample atlas  → 8-bit palette index (texel)
   2. CLUT lookup   → texel lit by gouraud intensity
   3. Palette lookup → ARGB color
   The CLUT is the full 64 KB fog table (256×256). SetCLUT selects a
   16-row block within it, but the gouraud value's high byte indexes
   into the correct rows directly. */
uniform sampler2D uAtlas;   /* 256×256 LUMINANCE */
uniform sampler2D uCLUT;    /* 256×256 LUMINANCE (fog table) */
uniform sampler2D uPalette; /* 256×1 BGRA (paletteLUT) */
uniform sampler2D uBlendSrcLog; /* full-screen RG8: R = walked source index, G = Log index */
uniform sampler2D uBlendDst;    /* per-sprite FBO rect copy, A = destination index */
uniform sampler2D uTransPal;    /* 256×256 R8 blend table: row = source, column = destination */
uniform int uPolyMode;      /* 0=texture 1=flat 2=gouraud 3=gouraudTable
                               4=textureNoCLUT 5=fogSmooth 6=sceneShadow
                               7=brickQuad 8=blendSprite */
uniform float uFlatColor;   /* palette index (mode 1) / CLUT column (mode 3) */
uniform float uCLUTBaseRow; /* CLUT row offset for gouraud table (mode 3) */
uniform float uScaledFogNear; /* Fill_ScaledFogNear (fog-smooth distance, mode 5) */
uniform float uFogRowScale;   /* Fill_Fog_Factor / 65536 (fog-smooth distance, mode 5) */
uniform float uBrickW;      /* brick atlas width (mode 7) */
uniform float uBrickH;      /* brick atlas height (mode 7) */
uniform float uBlendLogW;   /* blend page width in pixels (mode 8) */
uniform float uBlendLogH;   /* blend page height in pixels (mode 8) */
uniform float uBlendDstW;   /* dst rect width in pixels (mode 8) */
uniform float uBlendDstH;   /* dst rect height in pixels (mode 8) */
uniform int uAlphaMode;     /* 0=opaque 1=TRANS(semi) 2=TRAME(stipple) */
uniform int uBilinear;      /* 0=nearest 1=bilinear CLUT sampling */
uniform int uChromaKey;     /* 0=no chroma key 1=discard index 0 */
uniform int uPerspCorrect;  /* 1=perspective-correct UV/Z (types 16-24) */
varying vec2 vTexCoord;
varying vec2 vTexCoordOverW;
varying float vInvW;
varying float vLight;
varying float vRepMask;
varying float vZ;
varying float vZOverW;
/* Look up a palette index through the CLUT, returning the final RGBA
   color.  `palIdx` is the raw atlas texel (palette index) and
   `gouraudRow` the CLUT row selected by the gouraud intensity. */
vec4 clutLookup(float palIdx, float gouraudRow) {
    vec2 cuv = vec2((palIdx + 0.5) / 256.0,
                    (gouraudRow + 0.5) / 256.0);
    float lit = texture2D(uCLUT, cuv).r * 255.0;
    return texture2D(uPalette, vec2((lit + 0.5) / 256.0, 0.5));
}
/* Bilinear CLUT sampling: sample 4 atlas texels, CLUT each one, then
   interpolate the resulting RGBA colors.  This avoids the artifact
   where hardware bilinear on palette indices produces garbage colors. */
vec4 bilinearCLUT(vec2 tc, float widthMask, float heightMask,
                  float gouraudRow) {
    float u = mod(tc.x, widthMask + 1.0);
    float v = mod(tc.y, heightMask + 1.0);
    float iu = floor(u);
    float iv = floor(v);
    float fu = u - iu;
    float fv = v - iv;
    /* Wrap each of the 4 texel positions */
    vec2 p00 = vec2(mod(iu, widthMask + 1.0),
                    mod(iv, heightMask + 1.0));
    vec2 p10 = vec2(mod(iu + 1.0, widthMask + 1.0),
                    mod(iv, heightMask + 1.0));
    vec2 p01 = vec2(mod(iu, widthMask + 1.0),
                    mod(iv + 1.0, heightMask + 1.0));
    vec2 p11 = vec2(mod(iu + 1.0, widthMask + 1.0),
                    mod(iv + 1.0, heightMask + 1.0));
    /* Sample atlas → CLUT → palette for each texel */
    float t00 = texture2D(uAtlas, (p00 + 0.5) / 256.0).r * 255.0;
    float t10 = texture2D(uAtlas, (p10 + 0.5) / 256.0).r * 255.0;
    float t01 = texture2D(uAtlas, (p01 + 0.5) / 256.0).r * 255.0;
    float t11 = texture2D(uAtlas, (p11 + 0.5) / 256.0).r * 255.0;
    /* Chroma key: discard if nearest texel (p00) is index 0.
       Matches SW nearest-neighbor behaviour for INCRUST types. */
    if (uChromaKey != 0 && t00 < 0.5) discard;
    vec4 c00 = clutLookup(t00, gouraudRow);
    vec4 c10 = clutLookup(t10, gouraudRow);
    vec4 c01 = clutLookup(t01, gouraudRow);
    vec4 c11 = clutLookup(t11, gouraudRow);
    return mix(mix(c00, c10, fu), mix(c01, c11, fu), fv);
}
void main() {
    vec4 color;
    float alphaOverride = 0.0;
    /* Select perspective-corrected or affine texture varyings.
       uPerspCorrect is 1 for Z-textured types (16-24), where the SW
       rasterizer divides MapU/MapV by W = 1/Z; types 8-15
       (SW POLYTEXT/POLYGTEX) interpolate affinely. The Z-buffer value
       is affine in every SW filler (Fill_ZBuf_XSlope steps it across
       the span), so vZ is never corrected. */
    vec2 tc = mix(vTexCoord, vTexCoordOverW / vInvW, float(uPerspCorrect));
    if (uPolyMode == 0) {
        /* Textured: atlas → CLUT → palette */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        /* SW init: Fill_CurGouraudMin = (Pt_Light << 8) + 0x8000.
           The +128 (0x80) rounding bias shifts the CLUT row by 1 in some
           cases — same bias applied in polyMode 2. */
        float gouraudRow = floor((vLight + 128.0) / 256.0) + uCLUTBaseRow;
        if (uBilinear != 0) {
            color = bilinearCLUT(tc, widthMask, heightMask, gouraudRow);
        } else {
            float wrappedU = mod(tc.x, widthMask + 1.0);
            float wrappedV = mod(tc.y, heightMask + 1.0);
            vec2 atlasUV = vec2((floor(wrappedU) + 0.5) / 256.0,
                                (floor(wrappedV) + 0.5) / 256.0);
            float texel = texture2D(uAtlas, atlasUV).r * 255.0;
            /* Chroma key: atlas texel 0 = transparent (skipped by SW rasterizer
               at the Log buffer level).  Discard before CLUT so the fog table
               cannot remap index 0 to an opaque value.
               Only INCRUST types (12-15, 20-23) have chroma key; non-INCRUST
               types (8-11, 16-19, 24) write all texels including index 0. */
            if (uChromaKey != 0 && texel < 0.5) discard;
            color = clutLookup(texel, gouraudRow);
        }
    } else if (uPolyMode == 1) {
        /* Flat solid: single palette color */
        float palIdx = uFlatColor;
        color = texture2D(uPalette,
                 vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (uPolyMode == 2) {
        /* Gouraud (types 4/5): palette = (color + (light+128)/256).
           SW init: Fill_CurGouraudMin = (Pt_Light << 8) + 0x8000 + (color << 16).
           The +0x8000 rounding bias means the palette index is
           (color + (Pt_Light + 128) / 256), not (color + Pt_Light / 256). */
        float palIdx = mod(uFlatColor + floor((vLight + 128.0) / 256.0), 256.0);
        color = texture2D(uPalette,
                 vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (uPolyMode == 4) {
        /* Texture without CLUT (types 8 and 12):
           SW Filler_Texture / Filler_TextureChromaKey writes texel as palette
           index directly (*line = texel).  No CLUT lookup — the atlas texel
           IS the palette index.  Chroma key controlled by uChromaKey. */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        float wrappedU = mod(tc.x, widthMask + 1.0);
        float wrappedV = mod(tc.y, heightMask + 1.0);
        vec2 atlasUV = vec2((floor(wrappedU) + 0.5) / 256.0,
                            (floor(wrappedV) + 0.5) / 256.0);
        float palIdx = texture2D(uAtlas, atlasUV).r * 255.0;
        /* Chroma key: atlas texel 0 = transparent.
           Only INCRUST types have chroma key. */
        if (uChromaKey != 0 && palIdx < 0.5) discard;
        color = texture2D(uPalette,
                 vec2((palIdx + 0.5) / 256.0, 0.5));
    } else if (uPolyMode == 5) {
        /* Texture Z Fog Smooth (type 24, e.g. sea/sky):
           SW Filler_TextureZFogSmoothZBuf / ...NZW use a fixed CLUT base
           (PtrCLUTFog + 12*256) plus a per-pixel distance-based fog row,
           IGNORING Pt_Light entirely.  Replicating the SW math:
           zBufVal = interpolated Pt_ZO (the batch aZ)
           fogDist = max(zBufVal - Fill_ScaledFogNear, 0)
           fogRow  = (fogDist * Fill_Fog_Factor) >> 8, masked & 0xF000
           CLUT index = PtrCLUTFog + 12*256 + fogRow + texel
           As a CLUT row: (12*256 + fogRow)/256 = 12 + fogRow/256, where
           fogRow/256 = ((fogDist * Fill_Fog_Factor) >> 16) & 0xF0.
           uFogRowScale = Fill_Fog_Factor / 65536, so
           floor(zDist * uFogRowScale) = (fogDist * Fill_Fog_Factor) >> 16. */
        tc = tc / 256.0;
        float widthMask = mod(vRepMask, 256.0);
        float heightMask = floor(vRepMask / 256.0);
        float wrappedU = mod(tc.x, widthMask + 1.0);
        float wrappedV = mod(tc.y, heightMask + 1.0);
        vec2 atlasUV = vec2((floor(wrappedU) + 0.5) / 256.0,
                            (floor(wrappedV) + 0.5) / 256.0);
        float texel = texture2D(uAtlas, atlasUV).r * 255.0;
        /* Chroma key: type 24 is non-INCRUST (bit 2 clear), so index 0 is
           written unconditionally — no discard here. */
        float fogDist = max(vZ - uScaledFogNear, 0.0);
        float fogRow16 = floor(fogDist * uFogRowScale);
        float clutRow = 12.0 + floor(mod(fogRow16, 256.0) / 16.0) * 16.0;
        color = clutLookup(texel, clutRow);
    } else if (uPolyMode == 6) {
        /* Scene shadow span: flat black at uFlatColor alpha. The SW path
            darkens Log through PtrCLUGouraud to (15 - level)/15; alpha =
            level/15 under the alpha blend reproduces that as dst*(1-alpha). */
        color = vec4(0.0, 0.0, 0.0, uFlatColor);
    } else if (uPolyMode == 7) {
        /* Brick or sprite atlas (GpuScene): R8G8 page, R = palette index,
            G = valid. AffGraph RLE skips and raw color-0 leave G = 0 so the
            fragment is discarded and the FBO keeps whatever was there. The
            backend binds the brick or sprite page and feeds its size as
            uBrickSize. NEAREST only. The valid byte is 0 or 1 (not 0 or
            255), so after UNORM normalize the flag is 0.0 or 1/255 —
            compare against half a step, not 0.5, or every brick discards. */
        vec2 uv = vTexCoord / vec2(uBrickW, uBrickH);
        vec2 t = texture2D(uAtlas, uv).rg;
        if (t.y < (0.5 / 255.0)) discard;
        color = texture2D(uPalette, vec2((t.x * 255.0 + 0.5) / 256.0, 0.5));
    } else if (uPolyMode == 8) {
        /* Blend sprite (EXTRA_TRANSPARENT): integer ScaleSpriteTransp
            equivalent. vTexCoord is the local rect pixel coordinate; the CPU
            walk put the sampled source index (R) and the live Log index (G)
            in uBlendSrcLog, the scene's pre-draw destination index sits in
            uBlendDst.a (Log wins where the software path read Log), and
            uTransPal is the 64 KB transpTable (row = source, column =
            destination). Palette index 0 is skipped by the software walk —
            discard reproduces that. The result color's alpha carries the
            result index so a chained blend sprite sees it as destination. */
        vec2 px = floor(vTexCoord);
        vec2 sl = texture2D(uBlendSrcLog,
                            (px + 0.5) / vec2(uBlendLogW, uBlendLogH)).ra;
        float srcIdx = floor(sl.x * 255.0 + 0.5);
        if (srcIdx < 0.5) discard;
        float logIdx = floor(sl.y * 255.0 + 0.5);
        float dstIdx = floor(texture2D(uBlendDst,
                                       (px + 0.5) / vec2(uBlendDstW, uBlendDstH))
                              .a * 255.0 + 0.5);
        if (logIdx >= 0.5) dstIdx = logIdx;
        float result = floor(texture2D(uTransPal,
                                       vec2((dstIdx + 0.5) / 256.0,
                                            (srcIdx + 0.5) / 256.0))
                                 .r * 255.0 + 0.5);
        color = texture2D(uPalette, vec2((result + 0.5) / 256.0, 0.5));
        color.a = result / 255.0;
    } else {
        /* Gouraud table (types 6/7): CLUT lookup, color = column.
            Same +128 rounding bias as polyMode 0. */
        float gouraudRow = floor((vLight + 128.0) / 256.0) + uCLUTBaseRow;
        vec2 clutUV = vec2((uFlatColor + 0.5) / 256.0,
                           (gouraudRow + 0.5) / 256.0);
        float palIdx = texture2D(uCLUT, clutUV).r * 255.0;
        color = texture2D(uPalette,
                 vec2((palIdx + 0.5) / 256.0, 0.5));
    }
    /* TRAME stipple: discard every other fragment (50% coverage) */
    if (uAlphaMode == 2) {
        if (mod(floor(gl_FragCoord.x) + floor(gl_FragCoord.y), 2.0) < 1.0)
            discard;
    }
    if (uAlphaMode > 0) {
        color.a = 0.5;
    }
    gl_FragColor = color;
}
##endif
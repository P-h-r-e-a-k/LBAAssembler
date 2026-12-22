##ifdef SDL3GPU
#version 450
/* The depth read back at the engine's size (GpuRendererBackend.TargetReadDepthDown, RENDER_SDL3GPU.CPP): each pixel the nearest
   depth -- the largest, depth 1 - aZ/65535 -- of the target's uScale x uScale block under it (render quality 2 or 4), into a
   16-bit colour target that is read back instead of the whole target. RENDER_GL.CPP s_rbFragSrc is the GL backend's. */
layout(set = 2, binding = 0) uniform sampler2D uDepth;
layout(std140, set = 3, binding = 0) uniform DepthDownParams {
    float uSrcW;  /* the target's size */
    float uSrcH;
    float uScale; /* target pixels per engine pixel, 2 to 4 */
    float uPad;
};
layout(location = 0) in vec2 vTexCoord;
layout(location = 0) out vec4 FragColor;
void main() {
    vec2 base = floor(gl_FragCoord.xy) * uScale;
    float best = 0.0;
    for (int j = 0; j < 4; j++) {
        for (int i = 0; i < 4; i++) {
            if (float(i) < uScale && float(j) < uScale) {
                best = max(best, texture(uDepth, (base + vec2(float(i), float(j)) + 0.5) / vec2(uSrcW, uSrcH)).r);
            }
        }
    }
    FragColor = vec4(best, 0.0, 0.0, 1.0);
}
##endif

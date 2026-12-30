/* The ferry film's renderer: a small ray tracer for one frame.
 *
 *   render <frame.scn> <out.ppm>
 *
 * A frame's scene (written by scene.py, see its write_scene) holds: the camera, the sun and sky, the sea (its time, its foam
 * sources), a table of materials, a list of rounded solids -- signed distance fields, blended smoothly within a group, so a
 * character is one soft skin and not a set of boxes -- and triangle files (.tri: the game's islands, written by Export/, and
 * the hard-edged models the scene builds).
 *
 * What it draws: the solids by sphere tracing, the triangles through a bounding volume hierarchy, a sea of moving waves with
 * the sky and the models mirrored in it, what is under its surface seen dimly through it, foam where the scene says (wakes,
 * a post standing in the water), a sky with a sun and clouds, the sun's soft shadows, the sky's light with ambient occlusion,
 * haze with distance. Linear light, a filmic curve, sRGB out; ss x ss samples a pixel.
 *
 * Built with: gcc -O3 -march=native -ffast-math -fopenmp render.c -o render.exe -lm
 */
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>

typedef struct { float x, y, z; } V;
static inline V v3(float x, float y, float z) { V r = {x, y, z}; return r; }
static inline V add(V a, V b) { return v3(a.x + b.x, a.y + b.y, a.z + b.z); }
static inline V sub(V a, V b) { return v3(a.x - b.x, a.y - b.y, a.z - b.z); }
static inline V mul(V a, float s) { return v3(a.x * s, a.y * s, a.z * s); }
static inline V mulv(V a, V b) { return v3(a.x * b.x, a.y * b.y, a.z * b.z); }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { return v3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
static inline float len(V a) { return sqrtf(dot(a, a)); }
static inline V norm(V a) { float l = len(a); return l > 1e-20f ? mul(a, 1.0f / l) : v3(0, 1, 0); }
static inline V mix3(V a, V b, float t) { return add(mul(a, 1 - t), mul(b, t)); }
static inline float clampf(float x, float a, float b) { return x < a ? a : x > b ? b : x; }
static inline float mixf(float a, float b, float t) { return a + (b - a) * t; }
static inline float smooth(float a, float b, float x) { float t = clampf((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
static inline V reflectv(V d, V n) { return sub(d, mul(n, 2 * dot(d, n))); }

/* ---- the scene ---- */
#define MAT_SKIN 1     /* soft, wrapped light and a warm rim */
#define MAT_PRELIT 2   /* the colour already carries its light (the islands' baked ground) */
#define MAT_GLOW 4     /* lit by nothing: its colour as it is */
#define MAT_BARE 8     /* casts no shadow: a whisker's, soft-edged, is a broad dark stripe on whatever stands beside it */
typedef struct { float r, g, b, spec, shin, flags, refl, pad; } Mat;
typedef struct { int type, group, mat, op; float k, scale; float p[8]; float inv[12]; float fwd[12]; } Prim;
typedef struct { V lo, hi; int first, count;  int bare; } Group;   /* bare: casts no shadow (every solid of it MAT_BARE) */
typedef struct { float ax, az, bx, bz, r0, r1, strength, freq; } Foam;
typedef struct {
    int w, h, ss;
    V eye, target, up; float fov;
    float time;
    V sunDir, sunCol, zenith, horizon, fogCol; float fogDensity, cloudCover, cloudSpeed;
    int sea; float waveAmp, waveScale, seaDrift[2];
    V seaDeep, seaScatter;
    float exposure, fade;
} Head;
static Head S;
/* A night's additions (an SCN2 file; an SCN1 file has none of them): the storm's sky -- its cloud deck lit from below by a town and
 * from within by lightning, a gap that opens in it, the stars and the lights seen through the gap, bolts of lightning -- lamps
 * (point lights, their soft shadows), and light added to the ambient (a flash). */
typedef struct {
    int night;
    float cover, churn, scale, speed;          /* the deck: how much of the sky it covers, how much it swirls, its size, its drift */
    V cloudDark, cloudLit, townGlow;           /* its unlit colour, lit by the sky above (its tops), the town's glow under it */
    V flashDir, flashCol; float flashSpread;   /* the light inside the clouds: where, its colour (0: none), its spread (radians) */
    V gapDir; float gapSize, gapOpen;          /* the gap: its middle, its angular radius, how open (0..1) */
    float stars; V ambAdd;                     /* the stars' brightness through it; light added to every surface's ambient */
    float pad[4];
} Night;
static Night N;
typedef struct { V pos, col; float radius, range; int shadow; float clear; } Lamp;   /* clear: nothing nearer it than this shades (its own glass) */
typedef struct { V dir, col; float size, halo; } SkyLight;
typedef struct { V dir; float width; V col; float pad; } BoltPt;   /* a bolt: a run of points; width < 0 ends it */
static Lamp *lamps; static int nLamps;
static SkyLight *skyLights; static int nSkyLights;
static BoltPt *bolt; static int nBolt;
static Mat *mats; static int nMats;
static Prim *prims; static int nPrims;
static Group *groups; static int nGroups;
static __thread int shadowRay;         /* a light's ray: the groups too fine to shade anything (whiskers: bare) aren't there for it */
static Foam *foams; static int nFoams;

/* ---- triangles ---- */
typedef struct { V a, e1, e2; V na, nb, nc; float ua, va, ub, vb, uc, vc; V ca, cb, cc; int tex; int flags; float spec, shin; } Tri;
typedef struct { int w, h; unsigned char *rgba; unsigned char r, g, b; } Tex;
typedef struct { V lo, hi; int left, right, first, count; } Node;
static Tri *tris; static int nTris, capTris;
static Tex *texs; static int nTexs;
static Node *nodes; static int nNodes;
static int *triIdx;

static inline V xf(const float *m, V p) {
    return v3(m[0] * p.x + m[1] * p.y + m[2] * p.z + m[3], m[4] * p.x + m[5] * p.y + m[6] * p.z + m[7], m[8] * p.x + m[9] * p.y + m[10] * p.z + m[11]);
}
static inline V xfd(const float *m, V p) {
    return v3(m[0] * p.x + m[1] * p.y + m[2] * p.z, m[4] * p.x + m[5] * p.y + m[6] * p.z, m[8] * p.x + m[9] * p.y + m[10] * p.z);
}

static void loadTri(const char *path, const float *m, float smoothCos, int flags, float spec, float shin, float gain) {
    FILE *f = fopen(path, "rb");
    if (!f) { fprintf(stderr, "no %s\n", path); exit(1); }
    char magic[4]; int nm; fread(magic, 1, 4, f); fread(&nm, 4, 1, f);
    int texBase = nTexs;
    texs = realloc(texs, sizeof(Tex) * (nTexs + nm));
    for (int i = 0; i < nm; i++) {
        Tex *t = &texs[nTexs++];
        fread(&t->r, 1, 1, f); fread(&t->g, 1, 1, f); fread(&t->b, 1, 1, f); fread(&t->w, 4, 1, f); fread(&t->h, 4, 1, f);
        t->rgba = NULL;
        if (t->w > 0 && t->h > 0) { t->rgba = malloc((size_t)t->w * t->h * 4); fread(t->rgba, 4, (size_t)t->w * t->h, f); }
    }
    int n; fread(&n, 4, 1, f);
    if (nTris + n > capTris) { capTris = (nTris + n) * 2; tris = realloc(tris, sizeof(Tri) * capTris); }
    int first = nTris;
    V *pos = malloc(sizeof(V) * 3 * n);
    for (int i = 0; i < n; i++) {
        int mat; float c[3][8];
        fread(&mat, 4, 1, f); fread(c, 4, 24, f);
        Tri *t = &tris[nTris];
        V p[3];
        for (int k = 0; k < 3; k++) p[k] = xf(m, v3(c[k][0], c[k][1], c[k][2]));
        V fn = cross(sub(p[1], p[0]), sub(p[2], p[0]));
        if (dot(fn, fn) < 1e-24f) continue;
        t->a = p[0]; t->e1 = sub(p[1], p[0]); t->e2 = sub(p[2], p[0]);
        fn = norm(fn); t->na = t->nb = t->nc = fn;
        t->ua = c[0][3]; t->va = c[0][4]; t->ub = c[1][3]; t->vb = c[1][4]; t->uc = c[2][3]; t->vc = c[2][4];
        t->ca = mul(v3(c[0][5], c[0][6], c[0][7]), gain); t->cb = mul(v3(c[1][5], c[1][6], c[1][7]), gain); t->cc = mul(v3(c[2][5], c[2][6], c[2][7]), gain);
        t->tex = texBase + mat; t->flags = flags; t->spec = spec; t->shin = shin;
        pos[(nTris - first) * 3] = p[0]; pos[(nTris - first) * 3 + 1] = p[1]; pos[(nTris - first) * 3 + 2] = p[2];
        nTris++;
    }
    fclose(f);
    /* smooth normals: corners at one place whose faces lie within the angle share a normal (a hash of the places) */
    int nc = (nTris - first) * 3;
    if (smoothCos < 0.9999f && nc > 0) {
        int hs = 1; while (hs < nc * 2) hs <<= 1;
        int *head = malloc(sizeof(int) * hs), *next = malloc(sizeof(int) * nc);
        for (int i = 0; i < hs; i++) head[i] = -1;
        float q = 1e-3f * fmaxf(1e-6f, len(sub(pos[0], pos[nc - 1])) > 0 ? 1.0f : 1.0f);
        #define HASHP(p) ((unsigned)((int)floorf((p).x / q + 0.5f) * 73856093 ^ (int)floorf((p).y / q + 0.5f) * 19349663 ^ (int)floorf((p).z / q + 0.5f) * 83492791) & (hs - 1))
        for (int i = 0; i < nc; i++) { unsigned h = HASHP(pos[i]); next[i] = head[h]; head[h] = i; }
        V *out = malloc(sizeof(V) * nc);
        for (int i = 0; i < nc; i++) {
            Tri *t = &tris[first + i / 3];
            V fn = norm(cross(t->e1, t->e2)), sum = v3(0, 0, 0);
            for (int j = head[HASHP(pos[i])]; j >= 0; j = next[j]) {
                if (len(sub(pos[j], pos[i])) > q) continue;
                Tri *u = &tris[first + j / 3];
                V c = cross(u->e1, u->e2); V un = norm(c);
                if (dot(un, fn) >= smoothCos) sum = add(sum, c);   /* weighted by area */
            }
            out[i] = norm(sum);
        }
        for (int i = 0; i < nc; i += 3) { Tri *t = &tris[first + i / 3]; t->na = out[i]; t->nb = out[i + 1]; t->nc = out[i + 2]; }
        free(out); free(head); free(next);
    }
    free(pos);
}

static inline void triBox(const Tri *t, V *lo, V *hi) {
    V b = add(t->a, t->e1), c = add(t->a, t->e2);
    *lo = v3(fminf(t->a.x, fminf(b.x, c.x)), fminf(t->a.y, fminf(b.y, c.y)), fminf(t->a.z, fminf(b.z, c.z)));
    *hi = v3(fmaxf(t->a.x, fmaxf(b.x, c.x)), fmaxf(t->a.y, fmaxf(b.y, c.y)), fmaxf(t->a.z, fmaxf(b.z, c.z)));
}
static V *centroids;
static int buildNode(int first, int count) {
    int id = nNodes++;
    Node *n = &nodes[id];
    V lo = v3(1e30f, 1e30f, 1e30f), hi = v3(-1e30f, -1e30f, -1e30f), clo = lo, chi = hi;
    for (int i = first; i < first + count; i++) {
        V a, b; triBox(&tris[triIdx[i]], &a, &b);
        lo = v3(fminf(lo.x, a.x), fminf(lo.y, a.y), fminf(lo.z, a.z)); hi = v3(fmaxf(hi.x, b.x), fmaxf(hi.y, b.y), fmaxf(hi.z, b.z));
        V c = centroids[triIdx[i]];
        clo = v3(fminf(clo.x, c.x), fminf(clo.y, c.y), fminf(clo.z, c.z)); chi = v3(fmaxf(chi.x, c.x), fmaxf(chi.y, c.y), fmaxf(chi.z, c.z));
    }
    n->lo = lo; n->hi = hi; n->first = first; n->count = count; n->left = n->right = -1;
    if (count <= 4) return id;
    V e = sub(chi, clo);
    int axis = e.x > e.y ? (e.x > e.z ? 0 : 2) : (e.y > e.z ? 1 : 2);
    float mid = axis == 0 ? (clo.x + chi.x) / 2 : axis == 1 ? (clo.y + chi.y) / 2 : (clo.z + chi.z) / 2;
    int i = first, j = first + count - 1;
    while (i <= j) {
        V c = centroids[triIdx[i]];
        float v = axis == 0 ? c.x : axis == 1 ? c.y : c.z;
        if (v < mid) i++; else { int t = triIdx[i]; triIdx[i] = triIdx[j]; triIdx[j] = t; j--; }
    }
    int nl = i - first;
    if (nl == 0 || nl == count) nl = count / 2;
    int l = buildNode(first, nl), r = buildNode(first + nl, count - nl);
    nodes[id].left = l; nodes[id].right = r; nodes[id].count = 0;
    return id;
}
static void buildBvh(void) {
    if (!nTris) return;
    nodes = malloc(sizeof(Node) * nTris * 2); triIdx = malloc(sizeof(int) * nTris); centroids = malloc(sizeof(V) * nTris);
    for (int i = 0; i < nTris; i++) { triIdx[i] = i; centroids[i] = add(tris[i].a, mul(add(tris[i].e1, tris[i].e2), 1.0f / 3)); }
    buildNode(0, nTris);
}
static inline int boxHit(V lo, V hi, V ro, V inv, float tmax, float *tn) {
    float t0 = (lo.x - ro.x) * inv.x, t1 = (hi.x - ro.x) * inv.x; if (t0 > t1) { float t = t0; t0 = t1; t1 = t; }
    float a0 = (lo.y - ro.y) * inv.y, a1 = (hi.y - ro.y) * inv.y; if (a0 > a1) { float t = a0; a0 = a1; a1 = t; }
    float b0 = (lo.z - ro.z) * inv.z, b1 = (hi.z - ro.z) * inv.z; if (b0 > b1) { float t = b0; b0 = b1; b1 = t; }
    float tmin = fmaxf(fmaxf(t0, a0), fmaxf(b0, 0)), tx = fminf(fminf(t1, a1), fminf(b1, tmax));
    if (tn) *tn = tmin;
    return tmin <= tx;
}
static inline float boxExit(V lo, V hi, V ro, V inv) {
    float t0 = (lo.x - ro.x) * inv.x, t1 = (hi.x - ro.x) * inv.x; if (t0 > t1) t1 = t0;
    float a0 = (lo.y - ro.y) * inv.y, a1 = (hi.y - ro.y) * inv.y; if (a0 > a1) a1 = a0;
    float b0 = (lo.z - ro.z) * inv.z, b1 = (hi.z - ro.z) * inv.z; if (b0 > b1) b1 = b0;
    return fminf(t1, fminf(a1, b1));
}
/* the nearest triangle along a ray (anyHit: whether there is one at all); u, v its barycentrics */
/* (anyHit 2: any but a mesh that gives light -- a lamp that stands for such a mesh's light is not shaded by it) */
static int meshHit(V ro, V rd, float tmax, float *tOut, float *uOut, float *vOut, int anyHit) {
    if (!nTris) return -1;
    V inv = v3(1.0f / (fabsf(rd.x) > 1e-12f ? rd.x : 1e-12f), 1.0f / (fabsf(rd.y) > 1e-12f ? rd.y : 1e-12f), 1.0f / (fabsf(rd.z) > 1e-12f ? rd.z : 1e-12f));
    int stack[64], sp = 0, best = -1;
    stack[sp++] = 0;
    while (sp) {
        const Node *n = &nodes[stack[--sp]];
        if (!boxHit(n->lo, n->hi, ro, inv, tmax, NULL)) continue;
        if (n->left < 0) {
            for (int i = n->first; i < n->first + n->count; i++) {
                const Tri *t = &tris[triIdx[i]];
                if (anyHit == 2 && (t->flags & MAT_GLOW)) continue;
                V p = cross(rd, t->e2); float det = dot(t->e1, p);
                if (fabsf(det) < 1e-12f) continue;
                float id = 1.0f / det; V s = sub(ro, t->a);
                float u = dot(s, p) * id; if (u < 0 || u > 1) continue;
                V q = cross(s, t->e1); float v = dot(rd, q) * id; if (v < 0 || u + v > 1) continue;
                float tt = dot(t->e2, q) * id;
                if (tt > 1e-4f && tt < tmax) { tmax = tt; best = triIdx[i]; *uOut = u; *vOut = v; if (anyHit) { *tOut = tt; return best; } }
            }
        } else { stack[sp++] = n->left; stack[sp++] = n->right; }
    }
    *tOut = tmax;
    return best;
}

/* ---- noise ---- */
static inline float hash2(int x, int y) {
    uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
    return (h & 0xFFFFFF) / 16777215.0f;
}
static inline float hash3(int x, int y, int z) {
    uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + (uint32_t)z * 2147483647u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
    return (h & 0xFFFFFF) / 16777215.0f;
}
static float noise2(float x, float y) {
    float fx = floorf(x), fy = floorf(y); int ix = (int)fx, iy = (int)fy; x -= fx; y -= fy;
    float u = x * x * (3 - 2 * x), v = y * y * (3 - 2 * y);
    return mixf(mixf(hash2(ix, iy), hash2(ix + 1, iy), u), mixf(hash2(ix, iy + 1), hash2(ix + 1, iy + 1), u), v);
}
static float noise3(float x, float y, float z) {
    float fx = floorf(x), fy = floorf(y), fz = floorf(z); int ix = (int)fx, iy = (int)fy, iz = (int)fz; x -= fx; y -= fy; z -= fz;
    float u = x * x * (3 - 2 * x), v = y * y * (3 - 2 * y), w = z * z * (3 - 2 * z);
    float a = mixf(mixf(hash3(ix, iy, iz), hash3(ix + 1, iy, iz), u), mixf(hash3(ix, iy + 1, iz), hash3(ix + 1, iy + 1, iz), u), v);
    float b = mixf(mixf(hash3(ix, iy, iz + 1), hash3(ix + 1, iy, iz + 1), u), mixf(hash3(ix, iy + 1, iz + 1), hash3(ix + 1, iy + 1, iz + 1), u), v);
    return mixf(a, b, w);
}
static float fbm2(float x, float y, int oct) {
    float s = 0, a = 0.5f;
    for (int i = 0; i < oct; i++) { s += a * noise2(x, y); float nx = 1.6f * x + 1.2f * y, ny = -1.2f * x + 1.6f * y; x = nx + 3.1f; y = ny + 1.7f; a *= 0.5f; }
    return s;
}
static float fbm3(float x, float y, float z, int oct) {
    float s = 0, a = 0.5f;
    for (int i = 0; i < oct; i++) { s += a * noise3(x, y, z); float nx = 1.6f * x + 1.2f * y, ny = -1.2f * x + 1.6f * y; x = nx + 3.1f; y = ny + 1.7f; z = z * 1.9f + 5.3f; a *= 0.5f; }
    return s;
}

/* ---- the solids ---- */
enum { P_SPHERE, P_RCONE, P_BOX, P_TORUS, P_CYL, P_ELLIPSOID, P_CCONE, P_RBOX };
enum { OP_UNION, OP_SUB, OP_PAINT };
static inline float primDist(const Prim *pr, V pw) {
    V p = xf(pr->inv, pw);
    const float *P = pr->p;
    float d;
    switch (pr->type) {
    case P_SPHERE: d = len(p) - P[0]; break;
    case P_RCONE: {   /* from the origin (radius P0) up y to P2 (radius P1) */
        float qx = sqrtf(p.x * p.x + p.z * p.z), h = P[2], b = (P[0] - P[1]) / h, a = sqrtf(fmaxf(0, 1 - b * b)), k = qx * -b + p.y * a;
        if (k < 0) d = sqrtf(qx * qx + p.y * p.y) - P[0];
        else if (k > a * h) d = sqrtf(qx * qx + (p.y - h) * (p.y - h)) - P[1];
        else d = qx * a + p.y * b - P[0];
    } break;
    case P_BOX: {
        float r = P[3], qx = fabsf(p.x) - P[0] + r, qy = fabsf(p.y) - P[1] + r, qz = fabsf(p.z) - P[2] + r;
        float ox = fmaxf(qx, 0), oy = fmaxf(qy, 0), oz = fmaxf(qz, 0);
        d = sqrtf(ox * ox + oy * oy + oz * oz) + fminf(fmaxf(qx, fmaxf(qy, qz)), 0) - r;
    } break;
    case P_TORUS: { float q = sqrtf(p.x * p.x + p.z * p.z) - P[0]; d = sqrtf(q * q + p.y * p.y) - P[1]; } break;
    case P_CYL: {
        float r = P[2], dx = sqrtf(p.x * p.x + p.z * p.z) - P[0] + r, dy = fabsf(p.y) - P[1] + r;
        float ox = fmaxf(dx, 0), oy = fmaxf(dy, 0);
        d = fminf(fmaxf(dx, dy), 0) + sqrtf(ox * ox + oy * oy) - r;
    } break;
    case P_ELLIPSOID: {
        float k0 = sqrtf(p.x * p.x / (P[0] * P[0]) + p.y * p.y / (P[1] * P[1]) + p.z * p.z / (P[2] * P[2]));
        float k1 = sqrtf(p.x * p.x / (P[0] * P[0] * P[0] * P[0]) + p.y * p.y / (P[1] * P[1] * P[1] * P[1]) + p.z * p.z / (P[2] * P[2] * P[2] * P[2]));
        d = k1 > 1e-9f ? k0 * (k0 - 1) / k1 : -fminf(P[0], fminf(P[1], P[2]));
    } break;
    case P_RBOX: {   /* a box whose plan (x, z) has corners rounded by P3, its edges by P4 */
        float R = P[3], r = P[4];
        float qx = fabsf(p.x) - P[0] + R, qz = fabsf(p.z) - P[2] + R;
        float ox = fmaxf(qx, 0), oz = fmaxf(qz, 0);
        float d2 = sqrtf(ox * ox + oz * oz) + fminf(fmaxf(qx, qz), 0) - R + r, dy = fabsf(p.y) - P[1] + r;
        float a = fmaxf(d2, 0), b = fmaxf(dy, 0);
        d = fminf(fmaxf(d2, dy), 0) + sqrtf(a * a + b * b) - r;
    } break;
    default: {   /* P_CCONE: y from -h to h, radius P0 at the bottom, P1 at the top, rounded by P3 */
        float h = P[2], r1 = P[0], r2 = P[1], rr = P[3];
        float qx = sqrtf(p.x * p.x + p.z * p.z), qy = p.y;
        float k1x = r2, k1y = h, k2x = r2 - r1, k2y = 2 * h;
        float cax = qx - fminf(qx, qy < 0 ? r1 : r2), cay = fabsf(qy) - h;
        float tt = clampf(((k1x - qx) * k2x + (k1y - qy) * k2y) / (k2x * k2x + k2y * k2y), 0, 1);
        float cbx = qx - k1x + k2x * tt, cby = qy - k1y + k2y * tt;
        float s = (cbx < 0 && cay < 0) ? -1 : 1;
        d = s * sqrtf(fminf(cax * cax + cay * cay, cbx * cbx + cby * cby)) - rr;
    } break;
    }
    return d * pr->scale;
}
typedef struct { float r, g, b, spec, shin, skin, refl, glow; } Surf;
static inline void surfOf(int mat, Surf *s) {
    const Mat *m = &mats[mat];
    int fl = (int)m->flags;
    s->r = m->r; s->g = m->g; s->b = m->b; s->spec = m->spec; s->shin = m->shin; s->skin = (fl & MAT_SKIN) ? 1 : 0; s->refl = m->refl; s->glow = (fl & MAT_GLOW) ? 1 : 0;
}
static inline void surfMix(Surf *a, const Surf *b, float t) {
    a->r = mixf(a->r, b->r, t); a->g = mixf(a->g, b->g, t); a->b = mixf(a->b, b->b, t); a->spec = mixf(a->spec, b->spec, t);
    a->shin = mixf(a->shin, b->shin, t); a->skin = mixf(a->skin, b->skin, t); a->refl = mixf(a->refl, b->refl, t); a->glow = mixf(a->glow, b->glow, t);
}
static inline float boxDist(V lo, V hi, V p) {
    float dx = fmaxf(fmaxf(lo.x - p.x, p.x - hi.x), 0), dy = fmaxf(fmaxf(lo.y - p.y, p.y - hi.y), 0), dz = fmaxf(fmaxf(lo.z - p.z, p.z - hi.z), 0);
    return sqrtf(dx * dx + dy * dy + dz * dz);
}
/* Each solid's own box, and how much of the distance to it its field is sure to give (a solid stretched more one way than
 * another, an ellipsoid: their fields are short of the true distance). A solid whose box is further off than its blend
 * reaches changes nothing in its group's field or colour there, and is passed over: the picture is the same to the bit. */
typedef struct { V lo, hi; float sure; V q[3]; int nq; float depth; } PBox;   /* (q, depth: see buildGrid) */
static PBox *pbox;
/* a group's field at a place (idx: only these of its solids, in their order -- a grid cell's list; NULL: all n of them) */
static float groupDistL(const Group *g, const int *idx, int n, V p, Surf *surf) {
    float d = 1e9f;
    Surf s; memset(&s, 0, sizeof s);
    for (int j = 0; j < n; j++) {
        int i = idx ? idx[j] : g->first + j;
        const Prim *pr = &prims[i];
        /* (paint is no part of the field: asked for the distance alone, a jumper's thousands of flecks cost a test each) */
        if (pr->op == OP_PAINT && !surf) continue;
        const PBox *pb = &pbox[i];
        float far = boxDist(pb->lo, pb->hi, p) * pb->sure;
        if (pr->op == OP_PAINT) {
            if (far >= fmaxf(pr->k, 1e-5f)) continue;
            float di = primDist(pr, p), k = fmaxf(pr->k, 1e-5f);
            float t = 1 - smooth(-k, k, di);
            if (t > 0) { Surf o; surfOf(pr->mat, &o); surfMix(&s, &o, t); }
            continue;
        }
        if (far <= 0) ;                 /* (inside its box: no telling) */
        else if (pr->op == OP_SUB) { if (d + far >= fmaxf(pr->k, 0)) continue; }
        else if (d < 1e8f && far >= d + fmaxf(pr->k, 0)) continue;
        float di = primDist(pr, p);
        if (pr->op == OP_SUB) {
            float k = pr->k;
            if (k > 1e-6f) {
                float h = clampf(0.5f - 0.5f * (d + di) / k, 0, 1);
                d = mixf(d, -di, h) + k * h * (1 - h);
                if (surf && h > 0) { Surf o; surfOf(pr->mat, &o); surfMix(&s, &o, h); }
            } else if (-di > d) { d = -di; if (surf) surfOf(pr->mat, &s); }
            continue;
        }
        float k = pr->k;
        if (d > 1e8f) { d = di; if (surf) surfOf(pr->mat, &s); }
        else if (k > 1e-6f) {
            float h = clampf(0.5f + 0.5f * (d - di) / k, 0, 1);
            d = mixf(d, di, h) - k * h * (1 - h);
            if (surf && h > 0) { Surf o; surfOf(pr->mat, &o); surfMix(&s, &o, h); }
        } else if (di < d) { d = di; if (surf) surfOf(pr->mat, &s); }
    }
    if (surf) *surf = s;
    return d;
}
static float groupDist(const Group *g, V p, Surf *surf) { return groupDistL(g, NULL, g->count, p, surf); }
/* A grid over the solids: each cell lists the groups whose boxes come within GRID_R of it, and of each larger group the
 * solids that can matter anywhere in the cell. The rest are those groupDistL would pass over at every place in it: the
 * group's field there is at most the distance to a point inside a solid already taken (q: a few such points of each; an
 * ellipsoid's estimate too is under the distance to its middle), and theirs at least their boxes' distance from the cell. A
 * cut can only raise the field, by no more than its own depth. So the lists change no picture. */
#define GRID_R 0.10f
#define GRID_MIN 8          /* (a group of fewer solids than this is asked whole) */
static V gridLo; static float gridInv; static int gridN[3]; static int *gridCell, *gridList, *gridPrims;
static int cellPrims(const Group *G, V a, V b, int *out) {
    int n = 0, first = 1; float D = 1e30f;
    V mid = mul(add(a, b), 0.5f), hf = mul(sub(b, a), 0.5f);
    for (int i = G->first; i < G->first + G->count; i++) {
        const Prim *pr = &prims[i]; const PBox *pb = &pbox[i];
        float dx = fmaxf(fmaxf(pb->lo.x - b.x, a.x - pb->hi.x), 0), dy = fmaxf(fmaxf(pb->lo.y - b.y, a.y - pb->hi.y), 0), dz = fmaxf(fmaxf(pb->lo.z - b.z, a.z - pb->hi.z), 0);
        float far = sqrtf(dx * dx + dy * dy + dz * dz) * pb->sure;
        if (pr->op == OP_PAINT) { if (far < fmaxf(pr->k, 1e-5f) + 1e-6f) out[n++] = i; continue; }
        if (pr->op == OP_SUB) { out[n++] = i; if (D < 1e29f) D = fmaxf(D, pb->depth) + fmaxf(pr->k, 0) * 0.25f + 1e-5f; continue; }
        if (!first && far > 0 && far >= D + fmaxf(pr->k, 0) + 1e-5f) continue;
        out[n++] = i; first = 0;
        for (int k = 0; k < pb->nq; k++) {      /* the furthest the cell is from a point inside it */
            V q = pb->q[k];
            float ex = fabsf(q.x - mid.x) + hf.x, ey = fabsf(q.y - mid.y) + hf.y, ez = fabsf(q.z - mid.z) + hf.z;
            float u = sqrtf(ex * ex + ey * ey + ez * ez) + 1e-5f;
            if (u < D) D = u;
        }
    }
    return n;
}
static void buildGrid(void) {
    if (nGroups < 12) return;
    V lo = v3(1e30f, 1e30f, 1e30f), hi = v3(-1e30f, -1e30f, -1e30f);
    for (int g = 0; g < nGroups; g++) {
        if (groups[g].lo.x > groups[g].hi.x) continue;
        lo = v3(fminf(lo.x, groups[g].lo.x), fminf(lo.y, groups[g].lo.y), fminf(lo.z, groups[g].lo.z));
        hi = v3(fmaxf(hi.x, groups[g].hi.x), fmaxf(hi.y, groups[g].hi.y), fmaxf(hi.z, groups[g].hi.z));
    }
    if (lo.x > hi.x) return;
    float cell = 0.05f;
    V e = sub(hi, lo);
    while ((e.x / cell + 1) * (e.y / cell + 1) * (e.z / cell + 1) > 2.0e6f) cell *= 1.26f;
    gridLo = lo; gridInv = 1.0f / cell;
    gridN[0] = (int)(e.x / cell) + 1; gridN[1] = (int)(e.y / cell) + 1; gridN[2] = (int)(e.z / cell) + 1;
    size_t nc = (size_t)gridN[0] * gridN[1] * gridN[2];
    int *cells = malloc(sizeof(int) * 2 * nc);
    int NZ = gridN[2], maxG = 0;
    for (int g = 0; g < nGroups; g++) if (groups[g].count > maxG) maxG = groups[g].count;
    /* (a slab of cells to a thread, each with lists of its own, put end to end afterwards) */
    int **sl = calloc(NZ, sizeof(int *)), **sp = calloc(NZ, sizeof(int *));
    size_t *nl = calloc(NZ + 1, sizeof(size_t)), *np = calloc(NZ + 1, sizeof(size_t));
    #pragma omp parallel for schedule(dynamic, 1)
    for (int z = 0; z < NZ; z++) {
        size_t capl = 4096, capp = 16384, ul = 0, up = 0;
        int *list = malloc(sizeof(int) * capl), *pl = malloc(sizeof(int) * capp);
        for (int y = 0; y < gridN[1]; y++) for (int x = 0; x < gridN[0]; x++) {
            V a = v3(lo.x + x * cell, lo.y + y * cell, lo.z + z * cell), b = v3(a.x + cell, a.y + cell, a.z + cell);
            size_t at = ((size_t)z * gridN[1] + y) * gridN[0] + x;
            cells[2 * at] = (int)(ul / 3);
            if (ul + 3 * (size_t)nGroups > capl) { capl = capl * 2 + 3 * (size_t)nGroups; list = realloc(list, sizeof(int) * capl); }
            for (int g = 0; g < nGroups; g++) {
                const Group *G = &groups[g];
                float dx = fmaxf(fmaxf(G->lo.x - b.x, a.x - G->hi.x), 0), dy = fmaxf(fmaxf(G->lo.y - b.y, a.y - G->hi.y), 0), dz = fmaxf(fmaxf(G->lo.z - b.z, a.z - G->hi.z), 0);
                if (dx * dx + dy * dy + dz * dz > (GRID_R + 0.001f) * (GRID_R + 0.001f)) continue;
                list[ul] = g; list[ul + 1] = 0; list[ul + 2] = -1;
                if (G->count >= GRID_MIN) {
                    if (up + (size_t)maxG > capp) { capp = capp * 2 + maxG; pl = realloc(pl, sizeof(int) * capp); }
                    int n = cellPrims(G, a, b, pl + up);
                    list[ul + 1] = (int)up; list[ul + 2] = n; up += n;
                }
                ul += 3;
            }
            cells[2 * at + 1] = (int)(ul / 3) - cells[2 * at];
        }
        sl[z] = list; sp[z] = pl; nl[z + 1] = ul; np[z + 1] = up;
    }
    for (int z = 0; z < NZ; z++) { nl[z + 1] += nl[z]; np[z + 1] += np[z]; }
    if (np[NZ] > 0x7fffffffu || nl[NZ] > 0x7fffffffu) { free(cells); return; }      /* (too many for the lists: no grid) */
    int *list = malloc(sizeof(int) * (nl[NZ] + 3)), *pl = malloc(sizeof(int) * (np[NZ] + 1));
    for (int z = 0; z < NZ; z++) {
        size_t n = nl[z + 1] - nl[z];
        for (size_t i = 0; i < n; i += 3) { list[nl[z] + i] = sl[z][i]; list[nl[z] + i + 1] = sl[z][i + 1] + (int)np[z]; list[nl[z] + i + 2] = sl[z][i + 2]; }
        memcpy(pl + np[z], sp[z], sizeof(int) * (np[z + 1] - np[z]));
        size_t per = (size_t)gridN[0] * gridN[1];
        for (size_t c = (size_t)z * per; c < (size_t)(z + 1) * per; c++) cells[2 * c] += (int)(nl[z] / 3);
        free(sl[z]); free(sp[z]);
    }
    free(sl); free(sp); free(nl); free(np);
    gridCell = cells; gridList = list; gridPrims = pl;
}
/* And a coarser one over the groups' boxes, for the places further from the solids in scenes of many groups (a flock of gulls): each cell lists the groups that can be the
 * nearest to a place in it -- those whose box is no farther from the cell than the solids are from its middle, and its
 * half width (and half as much again, for the solids whose distance is only near enough). map() asks only those; the
 * distance it finds is the one the whole list gives. */
#define FAR_MAX 28
static int farN[3], *farStart, *farList, farOn;
static V farLo, farHi, farCell;
static float map(V p, Surf *surf);
static void buildFar(void) {
    if (nGroups < 16 || getenv("FILM_NOGRID")) return;
    V lo = v3(1e30f, 1e30f, 1e30f), hi = v3(-1e30f, -1e30f, -1e30f);
    for (int g = 0; g < nGroups; g++) {
        if (groups[g].lo.x > groups[g].hi.x) continue;
        lo = v3(fminf(lo.x, groups[g].lo.x), fminf(lo.y, groups[g].lo.y), fminf(lo.z, groups[g].lo.z));
        hi = v3(fmaxf(hi.x, groups[g].hi.x), fmaxf(hi.y, groups[g].hi.y), fmaxf(hi.z, groups[g].hi.z));
    }
    if (lo.x > hi.x) return;
    lo = sub(lo, v3(0.3f, 0.3f, 0.3f)); hi = add(hi, v3(0.3f, 0.3f, 0.3f));
    V e = sub(hi, lo);
    float cell = fmaxf(e.x, fmaxf(e.y, e.z)) / FAR_MAX;
    farN[0] = (int)ceilf(e.x / cell); farN[1] = (int)ceilf(e.y / cell); farN[2] = (int)ceilf(e.z / cell);
    for (int a = 0; a < 3; a++) if (farN[a] < 1) farN[a] = 1;
    farLo = lo; farHi = hi; farCell = v3(e.x / farN[0], e.y / farN[1], e.z / farN[2]);
    int nc = farN[0] * farN[1] * farN[2], cap = nc * 8, n = 0;
    farStart = malloc(sizeof(int) * (nc + 1)); farList = malloc(sizeof(int) * cap);
    float *reach = malloc(sizeof(float) * nc), half = 0.5f * len(farCell);
    #pragma omp parallel for schedule(dynamic, 64)
    for (int c = 0; c < nc; c++) {
        int ix = c % farN[0], iy = (c / farN[0]) % farN[1], iz = c / (farN[0] * farN[1]);
        V mid = v3(lo.x + (ix + 0.5f) * farCell.x, lo.y + (iy + 0.5f) * farCell.y, lo.z + (iz + 0.5f) * farCell.z);
        shadowRay = 1;      /* (without the bare ones the nearest is further off: the lists must do for a light's ray too) */
        reach[c] = (fmaxf(map(mid, NULL), 0) + half) * 1.5f + 0.02f;
        shadowRay = 0;
    }
    for (int c = 0; c < nc; c++) {
        int ix = c % farN[0], iy = (c / farN[0]) % farN[1], iz = c / (farN[0] * farN[1]);
        V clo = v3(lo.x + ix * farCell.x, lo.y + iy * farCell.y, lo.z + iz * farCell.z), chi = add(clo, farCell);
        farStart[c] = n;
        for (int g = 0; g < nGroups; g++) {
            const Group *G = &groups[g];
            if (G->lo.x > G->hi.x) continue;
            float ax = fmaxf(0, fmaxf(G->lo.x - chi.x, clo.x - G->hi.x)), ay = fmaxf(0, fmaxf(G->lo.y - chi.y, clo.y - G->hi.y)), az = fmaxf(0, fmaxf(G->lo.z - chi.z, clo.z - G->hi.z));
            if (sqrtf(ax * ax + ay * ay + az * az) > reach[c]) continue;
            if (n == cap) { cap *= 2; farList = realloc(farList, sizeof(int) * cap); }
            farList[n++] = g;
        }
    }
    farStart[nc] = n;
    free(reach);
    farOn = 1;
    if (getenv("FILM_SAY")) fprintf(stderr, "grid: %d x %d x %d, %.1f of %d groups a cell\n", farN[0], farN[1], farN[2], (double)n / nc, nGroups);
}
static float map(V p, Surf *surf) {
    float best = 1e9f; int bg = -1;
    /* (near the solids, only the groups the place's cell lists: no other is nearer than GRID_R, so if what they give is
       nearer than that, it is what all of them would have given) */
    if (gridCell && p.x > gridLo.x && p.y > gridLo.y && p.z > gridLo.z) {
        int cx = (int)((p.x - gridLo.x) * gridInv), cy = (int)((p.y - gridLo.y) * gridInv), cz = (int)((p.z - gridLo.z) * gridInv);
        if (cx < gridN[0] && cy < gridN[1] && cz < gridN[2]) {
            const int *c = &gridCell[2 * ((cz * gridN[1] + cy) * gridN[0] + cx)];
            const int *L = &gridList[3 * c[0]], *bl = NULL; int n = c[1];
            for (int j = 0; j < n; j++, L += 3) {
                int g = L[0];
                if (shadowRay && groups[g].bare) continue;
                float bd = boxDist(groups[g].lo, groups[g].hi, p);
                if (bd > best) continue;
                float d = L[2] < 0 ? groupDist(&groups[g], p, NULL) : groupDistL(&groups[g], gridPrims + L[1], L[2], p, NULL);
                if (bd > 0.05f && d < bd) d = bd;
                if (d < best) { best = d; bg = g; bl = L; }
            }
            if (best <= GRID_R) {
                if (surf) { if (bl[2] < 0) groupDist(&groups[bg], p, surf); else groupDistL(&groups[bg], gridPrims + bl[1], bl[2], p, surf); }
                return best;
            }
            best = 1e9f; bg = -1;
        }
    }
    if (farOn && p.x >= farLo.x && p.y >= farLo.y && p.z >= farLo.z && p.x < farHi.x && p.y < farHi.y && p.z < farHi.z) {
        int ix = (int)((p.x - farLo.x) / farCell.x), iy = (int)((p.y - farLo.y) / farCell.y), iz = (int)((p.z - farLo.z) / farCell.z);
        if (ix >= farN[0]) ix = farN[0] - 1;
        if (iy >= farN[1]) iy = farN[1] - 1;
        if (iz >= farN[2]) iz = farN[2] - 1;
        int c = ix + farN[0] * (iy + farN[1] * iz);
        for (int i = farStart[c]; i < farStart[c + 1]; i++) {
            int g = farList[i];
            if (shadowRay && groups[g].bare) continue;
            float bd = boxDist(groups[g].lo, groups[g].hi, p);
            if (bd > best) continue;
            float d = groupDist(&groups[g], p, NULL);
            if (bd > 0.05f && d < bd) d = bd;
            if (d < best) { best = d; bg = g; }
        }
        if (surf && bg >= 0) groupDist(&groups[bg], p, surf);
        return best;
    }
    for (int g = 0; g < nGroups; g++) {
        if (shadowRay && groups[g].bare) continue;
        float bd = boxDist(groups[g].lo, groups[g].hi, p);
        if (bd > best) continue;
        float d = groupDist(&groups[g], p, NULL);
        /* (outside a group's box its distance is at least the box's: a blend's bulge never reaches past it) */
        if (bd > 0.05f && d < bd) d = bd;
        if (d < best) { best = d; bg = g; }
    }
    if (surf && bg >= 0) groupDist(&groups[bg], p, surf);
    return best;
}
static V mapNormal(V p, float e) {
    float a = map(v3(p.x + e, p.y - e, p.z - e), NULL), b = map(v3(p.x - e, p.y - e, p.z + e), NULL);
    float c = map(v3(p.x - e, p.y + e, p.z - e), NULL), d = map(v3(p.x + e, p.y + e, p.z + e), NULL);
    return norm(v3(a - b - c + d, -a - b + c + d, -a + b - c + d));
}
/* the solids along a ray: the distance to the first, or -1 */
static float sdfHit(V ro, V rd, float tmax) {
    if (!nGroups) return -1;
    V inv = v3(1.0f / (fabsf(rd.x) > 1e-12f ? rd.x : 1e-12f), 1.0f / (fabsf(rd.y) > 1e-12f ? rd.y : 1e-12f), 1.0f / (fabsf(rd.z) > 1e-12f ? rd.z : 1e-12f));
    float t0 = 1e30f, t1 = -1;
    for (int g = 0; g < nGroups; g++) {
        float tn;
        if (boxHit(groups[g].lo, groups[g].hi, ro, inv, tmax, &tn)) {
            if (tn < t0) t0 = tn;
            float tx = boxExit(groups[g].lo, groups[g].hi, ro, inv); if (tx > t1) t1 = tx;
        }
    }
    if (t1 < 0) return -1;
    if (t1 > tmax) t1 = tmax;
    float t = t0 > 1e-3f ? t0 : 1e-3f;
    for (int i = 0; i < 220 && t < t1; i++) {
        float d = map(add(ro, mul(rd, t)), NULL);
        if (d < 0.00035f * t + 0.00008f) return t;
        t += d * 0.92f;
    }
    return -1;
}
static int smoothSun = 0;            /* FERRYFILM_SMOOTH_SUN=1: the sun's shadow searched out as a lamp's of `shadow` 2 is (sdfShadowTo): no teeth or
                                         stripes along its edge on a face the light grazes. Off, every film is as it was */
static int smoothLampShadow = 0;      /* FERRYFILM_SMOOTH_SHADOW=1: see sdfShadowTo. Off, every film is as it was */
static float sdfShadowTo(V ro, V rd, float k, float tmax, float lampDist, float lampSize) {
    if (!nGroups) return 1;
    V inv = v3(1.0f / (fabsf(rd.x) > 1e-12f ? rd.x : 1e-12f), 1.0f / (fabsf(rd.y) > 1e-12f ? rd.y : 1e-12f), 1.0f / (fabsf(rd.z) > 1e-12f ? rd.z : 1e-12f));
    float t1 = -1;
    for (int g = 0; g < nGroups; g++)
        if (boxHit(groups[g].lo, groups[g].hi, ro, inv, tmax, NULL)) { float tx = boxExit(groups[g].lo, groups[g].hi, ro, inv); if (tx > t1) t1 = tx; }
    if (t1 < 0) return 1;
    if (t1 > tmax) t1 = tmax;
    float res = 1, t = 0.012f;
    if (k < 0) {
        /* (a lamp whose `shadow` is 2) the penumbra a lamp of its own size casts, as below, and without rings or grain. The
           plain estimate hangs on where the steps happen to fall: beside a solid they straddle the nearest point, and at
           the ray's end (a lamp inside its lantern) the last of them stops short by a different amount at every pixel. Here
           the nearest point between the steps is searched out wherever they pass one that matters, and the last step is
           taken at the ray's end itself. */
        float ks = lampDist / fmaxf(lampSize, 1e-4f);
        float pt = -1, ph = 0, ppt = -1, pph = 0;
        t = tmax > 1e20f ? 0.004f : 0.010f;        /* (the sun's: from nearer the surface, in finer steps, for a lid just over an eye) */
        for (int i = 0; i < 200; i++) {
            if (t > t1) t = t1;
            float h = map(add(ro, mul(rd, t)), NULL);
            if (h < 0.0004f) return 0;
            res = fminf(res, h * ks / fmaxf(t, 0.01f));
            if (ppt >= 0 && ph <= pph && ph <= h && ph * ks / fmaxf(pt, 0.01f) < 1.5f) {
                float a = ppt, b = t, x1 = b - 0.618f * (b - a), x2 = a + 0.618f * (b - a);
                float f1 = map(add(ro, mul(rd, x1)), NULL), f2 = map(add(ro, mul(rd, x2)), NULL);
                for (int j = 0; j < 5; j++) {
                    if (f1 < f2) { b = x2; x2 = x1; f2 = f1; x1 = b - 0.618f * (b - a); f1 = map(add(ro, mul(rd, x1)), NULL); }
                    else { a = x1; x1 = x2; f1 = f2; x2 = a + 0.618f * (b - a); f2 = map(add(ro, mul(rd, x2)), NULL); }
                }
                if (f1 < 0.0004f || f2 < 0.0004f) return 0;
                res = fminf(res, fminf(f1 * ks / fmaxf(x1, 0.01f), f2 * ks / fmaxf(x2, 0.01f)));
            }
            if (res < 0.002f) return 0;
            if (t >= t1) break;
            ppt = pt; pph = ph; pt = t; ph = h;
            t += clampf(h * 0.8f, tmax > 1e20f ? 0.0015f : 0.004f, 0.25f);
        }
        res = clampf(res, 0, 1);
        return res * res * (3 - 2 * res);
    }
    if (smoothLampShadow && lampSize > 0) {
        /* (FERRYFILM_SMOOTH_SHADOW=1) the penumbra a lamp of its own size casts: what stands h clear of the ray, t from the
           surface and lampDist - t from the lamp, hides h * lampDist / (lampSize * t) of it. The plain estimate takes
           no account of the lamp's nearness: a shade round a lamp dims everything it lights, and by the distance at the
           ray's last sample, whose place changes from pixel to pixel -- rings of shadow over the whole pool of light */
        /* (the steps' places are shifted by a number of the ray's own, so that what is left of the rings is grain, which
           the samples of a pixel average, and not contour lines) */
        float jit = 0.75f + 0.5f * hash3((int)(ro.x * 8192.0f), (int)(ro.y * 8192.0f) + 17, (int)(ro.z * 8192.0f) + 59);
        t *= jit;
        for (int i = 0; i < 400 && t < t1; i++) {       /* (in finer steps: the penumbra is narrow) */
            float h = map(add(ro, mul(rd, t)), NULL);
            if (h < 0.0004f) return 0;
            res = fminf(res, h * lampDist / (lampSize * t));
            t += clampf(h * 0.25f * jit, 0.003f, 0.3f);
        }
        return clampf(res, 0, 1);
    }
    for (int i = 0; i < 90 && t < t1; i++) {
        float h = map(add(ro, mul(rd, t)), NULL);
        if (h < 0.0004f) return 0;
        res = fminf(res, k * h / t);
        t += clampf(h, 0.006f, 0.6f);
    }
    return clampf(res, 0, 1);
}
static float sdfShadow(V ro, V rd, float k) {
    if (!nGroups) return 1;
    V inv = v3(1.0f / (fabsf(rd.x) > 1e-12f ? rd.x : 1e-12f), 1.0f / (fabsf(rd.y) > 1e-12f ? rd.y : 1e-12f), 1.0f / (fabsf(rd.z) > 1e-12f ? rd.z : 1e-12f));
    float t1 = -1;
    for (int g = 0; g < nGroups; g++)
        if (boxHit(groups[g].lo, groups[g].hi, ro, inv, 1e30f, NULL)) { float tx = boxExit(groups[g].lo, groups[g].hi, ro, inv); if (tx > t1) t1 = tx; }
    if (t1 < 0) return 1;
    float res = 1, t = 0.012f;
    for (int i = 0; i < 90 && t < t1; i++) {
        float h = map(add(ro, mul(rd, t)), NULL);
        if (h < 0.0004f) return 0;
        res = fminf(res, k * h / t);
        t += clampf(h, 0.006f, 0.6f);
    }
    return clampf(res, 0, 1);
}

/* ---- the night's sky (SCN2) ---- */
/* The storm's deck: its density at a direction (a plane over the eye, swirled round the gap's middle as it churns, its edges
 * warped as it drifts), and how much of the sky it hides there (out: its relief, 0 its shadowed side .. 1 its lit). */
static float deckAt(V rd, float *alpha, float *relief) {
    float y = fmaxf(rd.y, 0);
    float s = 1.0f / (y + 0.10f);
    float u = rd.x * s * N.scale, v = rd.z * s * N.scale;
    float gs = 1.0f / (fmaxf(N.gapDir.y, 0) + 0.10f);
    float gu = N.gapDir.x * gs * N.scale, gv = N.gapDir.z * gs * N.scale;
    float du = u - gu, dv = v - gv, r = sqrtf(du * du + dv * dv);
    float an = N.churn * expf(-r * 0.45f), ca = cosf(an), sa = sinf(an);
    u = gu + du * ca - dv * sa; v = gv + du * sa + dv * ca;
    float t = S.time * N.speed;
    float w1 = fbm2(u * 0.6f + t, v * 0.6f, 3), w2 = fbm2(u * 0.6f + 5.2f, v * 0.6f - t, 3);
    float uu = u + 1.6f * w1 + t * 1.3f, vv = v + 1.6f * w2;
    float d = fbm2(uu, vv, 5);
    float d2 = fbm2(uu + 0.09f, vv - 0.12f, 4);
    float gd = len(sub(rd, N.gapDir));
    float gap = N.gapOpen * expf(-(gd * gd) / (N.gapSize * N.gapSize + 1e-6f));
    float cover = N.cover - gap * 0.95f;
    float lo = 1 - cover;
    float a = smooth(lo - 0.06f, lo + 0.22f, d);
    a *= smooth(-0.03f, 0.08f, rd.y);
    if (alpha) *alpha = a;
    if (relief) *relief = clampf(0.5f + (d - d2) * 4.5f, 0, 1);
    return d;
}
static V nightSky(V rd, int clouds) {
    float y = rd.y;
    V c = mix3(S.horizon, S.zenith, powf(fmaxf(y, 0), 0.5f));
    float fl = N.flashCol.x + N.flashCol.y + N.flashCol.z;
    float fd = fl > 0 ? len(sub(rd, N.flashDir)) : 9;
    float fgl = fl > 0 ? expf(-fd * fd / (N.flashSpread * N.flashSpread + 1e-6f)) : 0;
    /* above the deck: stars, and the lights gliding there */
    if (N.stars > 0 && y > 0.04f) {
        float az = atan2f(rd.x, rd.z), el = asinf(clampf(y, -1, 1));
        float cs = 0.011f;
        int ix = (int)floorf(az / cs), iy = (int)floorf(el / cs);
        float h = hash2(ix + 7919, iy + 104729);
        if (S.h < 600) {            /* (a small picture: dots of one size, as the first cut had them) */
            if (h > 0.93f) {
                float jx = (ix + 0.2f + 0.6f * hash2(ix, iy)) * cs, jy = (iy + 0.2f + 0.6f * hash2(iy, ix + 3)) * cs;
                float dx = (az - jx) * cosf(el), dy = el - jy, d = sqrtf(dx * dx + dy * dy);
                float b = (h - 0.93f) / 0.07f;
                c = add(c, mul(v3(0.85f, 0.9f, 1.0f), N.stars * b * b * expf(-d * d / (0.0016f * 0.0016f))));
            }
        } else if (h > 0.62f) {
            /* a large picture: many faint small stars and a few bright ones, each its own size and tint; none smaller than
               a pixel (it would come and go as the camera moves): a smaller one is that much fainter */
            float jx = (ix + 0.2f + 0.6f * hash2(ix, iy)) * cs, jy = (iy + 0.2f + 0.6f * hash2(iy, ix + 3)) * cs;
            float dx = (az - jx) * cosf(el), dy = el - jy, d2 = dx * dx + dy * dy;
            float b = (h - 0.62f) / 0.38f; b = b * b * b;
            float r = 0.00028f + 0.00085f * b, px = 1.7f * tanf(S.fov * 0.5f * 3.14159265f / 180) / S.h;
            float dim = 1;
            if (r < px) { dim = (r * r) / (px * px); r = px; }
            if (d2 < r * r * 16) {
                float tint = hash2(ix + 31, iy + 577);
                V sc = mix3(v3(1.0f, 0.86f, 0.72f), v3(0.74f, 0.84f, 1.0f), smooth(0.15f, 0.6f, tint));
                c = add(c, mul(sc, N.stars * (0.10f + 1.5f * b) * dim * expf(-d2 / (r * r))));
            }
        }
    }
    for (int i = 0; i < nSkyLights; i++) {
        const SkyLight *L = &skyLights[i];
        float d = len(sub(rd, L->dir));
        float core = 1 - smooth(L->size * 0.55f, L->size, d);
        float halo = expf(-d / (L->size * L->halo + 1e-6f));
        c = add(c, mul(L->col, core * 2.2f + halo * 0.45f + 0.25f * expf(-d * d / (L->size * L->size * 30))));
    }
    if (clouds && y > -0.03f) {
        float a, relief;
        deckAt(rd, &a, &relief);
        if (a > 0) {
            V cc = mix3(N.cloudDark, N.cloudLit, relief);
            float low = 1 - clampf(y * 2.2f, 0, 1);
            cc = add(cc, mul(N.townGlow, low * low * (0.45f + 0.55f * (1 - relief))));
            if (fgl > 0) cc = add(cc, mul(N.flashCol, fgl * (0.25f + 0.75f * relief)));
            c = mix3(c, cc, a);
        }
    }
    if (fgl > 0) c = add(c, mul(N.flashCol, 0.12f * fgl));
    /* rain's haze toward the horizon (and below it, what the sea reflects of it) */
    float hz = 1 - smooth(0.0f, 0.22f, fmaxf(y, 0));
    c = mix3(c, add(S.fogCol, mul(N.flashCol, 0.08f)), hz * 0.85f);
    /* the bolts, in front of all of it (the brightest of a bolt's pieces at each place, not their sum: where two of them
       meet, their glows would add up to a bead at every joint) */
    float bv = 0; V bc = v3(0, 0, 0);
    for (int i = 0; i + 1 < nBolt; i++) {
        const BoltPt *a = &bolt[i], *b = &bolt[i + 1];
        if (a->width < 0 || b->width < 0) continue;
        V ab = sub(b->dir, a->dir); float l2 = dot(ab, ab);
        float t = l2 > 1e-12f ? clampf(dot(sub(rd, a->dir), ab) / l2, 0, 1) : 0;
        float d = len(sub(rd, add(a->dir, mul(ab, t))));
        float w = mixf(a->width, b->width, t);
        if (d > w * 90) continue;
        float core = 1 - smooth(w * 0.35f, w, d);
        float v = core * 3.0f + (0.5f * expf(-d / (w * 5)) + 0.12f * expf(-d / (w * 22))) * (1 - smooth(w * 45, w * 90, d));
        if (v > bv) { bv = v; bc = a->col; }
    }
    if (bv > 0) c = add(c, mul(bc, bv));
    return c;
}

/* ---- sky ---- */
/* (clouds: 0 none, 1 as they are, 2 as a sea in motion mirrors them -- soft, and none near the horizon, where they lie so close behind one
 * another that every ripple drew them as a nest of thin rings, like oil on the water) */
static V skyCol(V rd, int clouds) {
    if (N.night) return nightSky(rd, clouds);
    float y = fmaxf(rd.y, 0);
    V c = mix3(S.horizon, S.zenith, powf(y, 0.45f));
    float sd = fmaxf(dot(rd, S.sunDir), 0);
    c = add(c, mul(S.sunCol, 0.25f * powf(sd, 8) + 0.6f * powf(sd, 64) + 12.0f * powf(sd, 1800)));
    if (clouds && rd.y > 0.012f && S.cloudCover > 0) {
        float s = 1.0f / (rd.y + 0.06f);
        float u = rd.x * s * 0.55f + S.time * S.cloudSpeed, v = rd.z * s * 0.55f + S.time * S.cloudSpeed * 0.4f;
        float d = fbm2(u, v, clouds == 2 ? 2 : 5), lo = 1 - S.cloudCover;
        float a = clouds == 2 ? 0.7f * smooth(lo - 0.12f, lo + 0.45f, d) * smooth(0.10f, 0.45f, rd.y) : smooth(lo, lo + 0.22f, d);
        if (a > 0) {
            /* lit from the sun's side: the density a step toward it tells the cloud's thick from its edge */
            float d2 = fbm2(u + S.sunDir.x * 0.25f, v + S.sunDir.z * 0.25f, 4);
            float lit = clampf(0.62f + (d - d2) * 3.2f, 0.25f, 1.0f);
            V cc = mix3(mul(add(S.zenith, S.horizon), 0.42f), add(mul(S.sunCol, 0.55f), mul(S.horizon, 0.55f)), lit);
            a *= smooth(0.012f, 0.14f, rd.y) * 0.92f;
            c = mix3(c, cc, a);
        }
    }
    return c;
}

/* ---- the sea ---- */
#define NWAVES 7
static const float waveDir[NWAVES] = {0.35f, -0.55f, 1.25f, -1.6f, 0.9f, 2.4f, -0.2f};
static const float waveLen[NWAVES] = {7.5f, 4.6f, 2.9f, 1.9f, 1.25f, 0.8f, 11.0f};
static const float waveAmp[NWAVES] = {0.070f, 0.050f, 0.032f, 0.020f, 0.013f, 0.008f, 0.060f};
/* the water's height at a place, and (out) its slope; `detail` 0..1 fades the small waves with distance */
static float seaH(float x, float z, float detail, float *dx, float *dz) {
    float h = 0, gx = 0, gz = 0;
    float sc = S.waveScale;
    x += S.seaDrift[0]; z += S.seaDrift[1];
    for (int i = 0; i < NWAVES; i++) {
        float fade = i < 2 || i == 6 ? 1 : detail;
        if (fade <= 0) continue;
        float L = waveLen[i] * sc, k = 6.2831853f / L, c = sqrtf(9.81f * 0.35f / k);
        float cx = cosf(waveDir[i]), cz = sinf(waveDir[i]);
        float ph = k * (x * cx + z * cz) - k * c * S.time + i * 1.7f;
        float a = waveAmp[i] * sc * S.waveAmp * fade;
        /* a sharpened crest: sin mixed with its square */
        float s = sinf(ph), co = cosf(ph);
        float w = 0.5f + 0.5f * s;
        h += a * (2 * w * w - 0.5f);
        float dw = a * 2 * w * co * k;
        gx += dw * cx; gz += dw * cz;
    }
    if (dx) { *dx = gx; *dz = gz; }
    return h;
}
/* The slope of the water a pixel sees at p, t away along rd: a wave shorter than the pixel's own patch of sea (long and narrow, seen
 * at a slant) isn't in it -- sampled, it came out as streaks along the horizon -- and `lost` is how steep on the whole the waves left
 * out are, for the mirror they make together. */
static float pixAng = 0.0006f;
static void seaSlope(V p, V rd, float t, float *dx, float *dz, float *lost) {
    float gx = 0, gz = 0, var = 0, sc = S.waveScale;
    float x = p.x + S.seaDrift[0], z = p.z + S.seaDrift[1];
    float hl = sqrtf(rd.x * rd.x + rd.z * rd.z) + 1e-9f, vx = rd.x / hl, vz = rd.z / hl, iy = 1.0f / fmaxf(fabsf(rd.y), 1e-3f);
    for (int i = 0; i < NWAVES; i++) {
        float L = waveLen[i] * sc, k = 6.2831853f / L, c = sqrtf(9.81f * 0.35f / k);
        float cx = cosf(waveDir[i]), cz = sinf(waveDir[i]), al = cx * vx + cz * vz;
        float foot = t * pixAng * sqrtf(al * al * iy * iy + 1 - al * al) + 1e-9f;
        float fade = smooth(1.2f, 3.6f, L / foot), a = waveAmp[i] * sc * S.waveAmp;
        var += (1 - fade * fade) * a * a * k * k * 0.31f;
        if (fade <= 0) continue;
        float ph = k * (x * cx + z * cz) - k * c * S.time + i * 1.7f;
        float w = 0.5f + 0.5f * sinf(ph), dw = a * fade * 2 * w * cosf(ph) * k;
        gx += dw * cx; gz += dw * cz;
    }
    *dx = gx; *dz = gz; *lost = sqrtf(var);
}
static float foamAt(float x, float z, float *shadowless) {
    float f = 0;
    for (int i = 0; i < nFoams; i++) {
        const Foam *fo = &foams[i];
        float ex = fo->bx - fo->ax, ez = fo->bz - fo->az, l2 = ex * ex + ez * ez;
        float t = l2 > 1e-9f ? clampf(((x - fo->ax) * ex + (z - fo->az) * ez) / l2, 0, 1) : 0;
        float px = x - (fo->ax + ex * t), pz = z - (fo->az + ez * t), d = sqrtf(px * px + pz * pz);
        float r = mixf(fo->r0, fo->r1, t);
        if (d > r) continue;
        float edge = 1 - d / r;
        /* broken water: patches of a moving noise, thick along the middle, thinning to streaks at the edge and with age */
        float n = fbm3((x + S.seaDrift[0]) * fo->freq, (z + S.seaDrift[1]) * fo->freq, S.time * 0.9f + i * 3.3f, 4) / 0.94f;
        float n2 = fbm3((x + S.seaDrift[0]) * fo->freq * 3.7f + 9.1f, (z + S.seaDrift[1]) * fo->freq * 3.7f, S.time * 1.6f, 3) / 0.875f;
        float s = fo->strength * (1 - 0.6f * t);
        float th = 0.80f - 0.50f * sqrtf(edge) * fminf(s, 1.2f);
        float v = smooth(th, th + 0.10f, n * 0.5f + n2 * 0.5f);
        f = fmaxf(f, v * (0.55f + 0.45f * edge) * fminf(1, s * 1.2f) * smooth(0, 0.2f, edge));
    }
    (void)shadowless;
    return f;
}

typedef struct { float t; V p, n; Surf s; int prelit; } Hit;
static void triSurf(int ti, float u, float v, Hit *h) {
    const Tri *t = &tris[ti];
    float w = 1 - u - v;
    h->n = norm(add(add(mul(t->na, w), mul(t->nb, u)), mul(t->nc, v)));
    V c = add(add(mul(t->ca, w), mul(t->cb, u)), mul(t->cc, v));
    const Tex *tx = &texs[t->tex];
    V a = v3(tx->r / 255.0f, tx->g / 255.0f, tx->b / 255.0f);
    if (tx->rgba) {
        float uu = t->ua * w + t->ub * u + t->uc * v, vv = t->va * w + t->vb * u + t->vc * v;
        uu -= floorf(uu); vv -= floorf(vv);
        float fx = uu * tx->w - 0.5f, fy = vv * tx->h - 0.5f;
        int x0 = (int)floorf(fx), y0 = (int)floorf(fy); float ax = fx - x0, ay = fy - y0;
        V acc = v3(0, 0, 0);
        for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) {
            int xx = ((x0 + i) % tx->w + tx->w) % tx->w, yy = ((y0 + j) % tx->h + tx->h) % tx->h;
            const unsigned char *px = &tx->rgba[((size_t)yy * tx->w + xx) * 4];
            float wgt = (i ? ax : 1 - ax) * (j ? ay : 1 - ay);
            acc = add(acc, mul(v3(px[0] / 255.0f, px[1] / 255.0f, px[2] / 255.0f), wgt));
        }
        a = acc;
    }
    /* sRGB to linear, near enough */
    a = v3(powf(a.x, 2.2f), powf(a.y, 2.2f), powf(a.z, 2.2f));
    a = mulv(a, c);
    memset(&h->s, 0, sizeof h->s);
    h->s.r = a.x; h->s.g = a.y; h->s.b = a.z; h->s.spec = t->spec; h->s.shin = t->shin;
    h->prelit = (t->flags & MAT_PRELIT) != 0;
    h->s.glow = (t->flags & MAT_GLOW) ? 1 : 0;   /* (a mesh that gives light: its colour as it is) */
}
/* the nearest model along a ray (not the sea) */
static int traceObjects(V ro, V rd, float tmax, Hit *h) {
    float ts = sdfHit(ro, rd, tmax);
    if (ts > 0 && ts < tmax) tmax = ts;
    float tm, u, v; int ti = meshHit(ro, rd, tmax, &tm, &u, &v, 0);
    if (ti >= 0) {
        h->t = tm; h->p = add(ro, mul(rd, tm)); triSurf(ti, u, v, h);
        if (dot(h->n, rd) > 0) h->n = mul(h->n, -1);
        return 1;
    }
    if (ts > 0) {
        h->t = ts; h->p = add(ro, mul(rd, ts)); h->n = mapNormal(h->p, 0.0006f + 0.0004f * ts); map(h->p, &h->s); h->prelit = 0;
        return 1;
    }
    return 0;
}
static float shadowAt(V p, V n) {
    V ro = add(p, mul(n, 0.004f));
    float tm, u, v;
    if (meshHit(ro, S.sunDir, 1e30f, &tm, &u, &v, 1) >= 0) return 0;
    shadowRay = 1;
    float sh = smoothSun ? sdfShadowTo(ro, S.sunDir, -1, 1e30f, 14, 1) : sdfShadow(ro, S.sunDir, 14);
    shadowRay = 0;
    return sh;
}
static float aoAt(V p, V n) {
    if (!nGroups) return 1;
    float occ = 0, w = 1;
    for (int i = 1; i <= 5; i++) {
        float hh = 0.018f * i * i * 0.6f + 0.01f;
        float d = map(add(p, mul(n, hh)), NULL);
        occ += (hh - d) * w; w *= 0.62f;
    }
    return clampf(1 - 2.2f * occ, 0.15f, 1);
}
static V fog(V col, float t, V rd) {
    float f = 1 - expf(-t * S.fogDensity);
    V fc = mix3(S.fogCol, skyCol(v3(rd.x, 0.02f, rd.z), 0), 0.5f);
    return mix3(col, fc, f);
}
/* the lamps' light at a surface: each its own falloff (range: where it is down to half), its soft shadow (full shading only) */
static V lampsAt(const Hit *h, V rd, V alb, int full) {
    V acc = v3(0, 0, 0);
    V n = h->n;
    for (int i = 0; i < nLamps; i++) {
        const Lamp *L = &lamps[i];
        V Ld = sub(L->pos, h->p); float d2 = dot(Ld, Ld), d = sqrtf(d2);
        if (d > L->range * 12) continue;
        V l = mul(Ld, 1.0f / fmaxf(d, 1e-5f));
        float ndl = dot(n, l);
        float wrap = h->prelit ? 0 : h->s.skin * 0.35f;
        float diff = clampf((ndl + wrap) / (1 + wrap), 0, 1);
        if (diff <= 0) continue;
        float att = 1.0f / (1 + d2 / (L->range * L->range));
        att *= 1 - smooth(L->range * 8, L->range * 12, d);      /* (its reach ends in nothing, not in a line across a far wall) */
        float sh = 1;
        if (L->shadow && full) {
            V ro = add(h->p, mul(n, 0.004f));
            float tm, u, v, reach = fmaxf(0.0f, d - fmaxf(L->radius, L->clear));
            if (meshHit(ro, l, reach, &tm, &u, &v, 2) >= 0) sh = 0;
            else {
                shadowRay = 1;
                sh = sdfShadowTo(ro, l, L->shadow == 2 ? -1 : 10, reach, d, L->radius);
                shadowRay = 0;
            }
        }
        if (sh <= 0) continue;
        V c = mul(mulv(alb, L->col), diff * att * sh * (h->prelit ? 0.8f : 1.0f));
        if (!h->prelit) {
            V hv = norm(sub(l, rd));
            float sp = powf(fmaxf(dot(n, hv), 0), fmaxf(h->s.shin, 1)) * h->s.spec * (ndl > 0);
            c = add(c, mul(L->col, sp * att * sh));
        }
        acc = add(acc, c);
    }
    return acc;
}
static V shadeHitBase(const Hit *h, V rd, int full, V alb, V n, float ndl, float sh, float ao, V skyUp, V amb) {
    V col;
    if (h->prelit) {
        col = mulv(alb, add(mul(S.sunCol, 0.55f * (0.35f + 0.65f * fmaxf(ndl, 0) * sh)), mul(amb, 0.9f)));
    } else {
        float wrap = h->s.skin * 0.35f;
        float diff = clampf((ndl + wrap) / (1 + wrap), 0, 1);
        V sunL = mul(S.sunCol, diff * sh);
        /* skin lets a little red through where the light turns away */
        if (h->s.skin > 0) sunL = add(sunL, mul(v3(0.25f, 0.06f, 0.03f), h->s.skin * sh * smooth(-0.35f, 0.15f, ndl) * (1 - smooth(0.0f, 0.5f, ndl))));
        col = mulv(alb, add(sunL, mul(amb, 0.75f * ao)));
        /* the sun's light back off the deck and the sea, from below */
        col = add(col, mulv(alb, mul(S.sunCol, 0.10f * ao * clampf(-n.y * 0.5f + 0.5f, 0, 1))));
        V hv = norm(sub(S.sunDir, rd));
        float sp = powf(fmaxf(dot(n, hv), 0), fmaxf(h->s.shin, 1)) * h->s.spec * sh * (ndl > 0);
        col = add(col, mul(S.sunCol, sp));
        float fr = powf(1 - fmaxf(dot(n, mul(rd, -1)), 0), 3.0f);
        /* the sky's sheen off a surface seen edge-on -- where the sky is to be seen that way: a nose's edge against the
           hand laid by it, a finger's against the brow, had a thin pale line of it (what stands within a centimetre
           the way the light would come, a little off the surface so that its own curve doesn't count) */
        float open = 1;      /* (skin only: there it shows, and the rest is as it was) */
        if (nGroups && h->s.skin > 0 && fr > 0.02f) {
            V rr = reflectv(rd, n);
            float d = 0.012f, off = d * 0.4f;
            open = mixf(1, clampf(map(add(h->p, add(mul(n, off), mul(rr, d))), NULL) / off, 0, 1), h->s.skin);
        }
        col = add(col, mul(skyUp, open * fr * (0.10f + 0.5f * h->s.spec) * ao * (0.4f + 0.6f * clampf(n.y + 0.6f, 0, 1))));
        if (h->s.refl > 0.01f && full) {
            V rr = reflectv(rd, n);
            col = mix3(col, skyCol(rr, 1), h->s.refl * (0.25f + 0.75f * fr));
        }
    }
    return col;
}
static V shadeHit(const Hit *h, V rd, int full) {
    V alb = v3(h->s.r, h->s.g, h->s.b);
    if (h->s.glow > 0.5f) return alb;
    V n = h->n;
    float ndl = dot(n, S.sunDir);
    float sh = ndl > -0.3f ? shadowAt(h->p, n) : 0;
    float ao = full ? aoAt(h->p, n) : 1;
    V skyUp = mul(add(S.zenith, S.horizon), 0.5f), ground = mulv(v3(0.10f, 0.16f, 0.17f), S.sunCol);
    V amb = add(mix3(ground, skyUp, 0.5f + 0.5f * n.y), N.ambAdd);
    if (nLamps) {
        V lc = lampsAt(h, rd, alb, full);
        V base = shadeHitBase(h, rd, full, alb, n, ndl, sh, ao, skyUp, amb);
        return add(base, lc);
    }
    return shadeHitBase(h, rd, full, alb, n, ndl, sh, ao, skyUp, amb);
}
static V seaShade(V ro, V rd, float t, float detail) {
    V p = add(ro, mul(rd, t));
    float gx, gz, lost;
    seaSlope(p, rd, t, &gx, &gz, &lost);
    /* ripples: a little noise in the slope, lost with distance */
    float rip = detail * 0.10f * S.waveAmp * smooth(0.5f, 2.0f, 0.32f / (t * pixAng / fmaxf(fabsf(rd.y), 1e-3f)));
    float e = 0.07f;
    float px = p.x + S.seaDrift[0], pz = p.z + S.seaDrift[1];
    float n0 = fbm3(px * 3.1f, pz * 3.1f, S.time * 1.3f, 3);
    gx += (fbm3((px + e) * 3.1f, pz * 3.1f, S.time * 1.3f, 3) - n0) / e * rip;
    gz += (fbm3(px * 3.1f, (pz + e) * 3.1f, S.time * 1.3f, 3) - n0) / e * rip;
    V n = norm(v3(-gx, 1, -gz));
    /* (the waves left out turn their faces to the eye more than away from it: a steeper look into the water, a higher sky in it) */
    float cosi = fminf(fmaxf(dot(n, mul(rd, -1)), 0.0f) + 0.8f * lost, 1.0f);
    float F = 0.02f + 0.98f * powf(1 - cosi, 5);
    /* far off, the waves' slopes average out: a rougher, duller mirror */
    F = mixf(F, fminf(F, 0.55f), 1 - detail);
    V rr = reflectv(rd, n);
    /* (a ray the wave throws down meets another wave: it is taken to see the sky's foot, a little dimmer the steeper it goes. Turned
       back up into the sky, it drew the pale horizon as a line round every such place) */
    float ry = rr.y + 1.6f * lost;
    rr.y = 0.03f + 0.5f * (ry + sqrtf(ry * ry + 0.0036f)); rr = norm(rr);
    V refl = mul(skyCol(rr, 2), 1 - 0.45f * smooth(0.05f, 0.7f, -ry));
    Hit rh;
    /* (what stands by the water, in it: for a few metres -- further off the ripples broke a hull, its stripe and its rails into a web of
       thin lines all over the sea before it, like oil) */
    if (traceObjects(add(p, mul(n, 0.01f)), rr, 14, &rh)) refl = mix3(refl, fog(shadeHit(&rh, rr, 0), rh.t, rr), 0.6f * expf(-rh.t * 0.4f) * (1 - smooth(9, 14, rh.t)));
    float sh = shadowAt(p, v3(0, 1, 0));
    float crest = clampf(seaH(p.x, p.z, detail, NULL, NULL) / (0.12f * S.waveScale * S.waveAmp + 1e-6f) * 0.5f + 0.5f, 0, 1);
    V body = add(mul(S.seaDeep, 0.55f + 0.45f * sh), mul(S.seaScatter, (0.25f + 0.75f * crest * crest) * (0.35f + 0.65f * sh)));
    body = mulv(body, add(mul(S.sunCol, 0.8f), mul(S.zenith, 0.5f)));
    /* what stands under the surface, seen through it: dimmer and greener the deeper it lies */
    V rf = norm(add(mul(rd, 0.75f), mul(n, -0.25f * (1 + cosi))));
    Hit uh;
    if (traceObjects(add(p, mul(rf, 0.005f)), rf, 3.0f, &uh)) {
        V uc = shadeHit(&uh, rf, 0);
        float depth = uh.t;
        V att = v3(expf(-depth * 1.9f), expf(-depth * 0.75f), expf(-depth * 0.85f));
        body = add(mulv(uc, mul(att, 0.8f)), mulv(body, v3(1 - att.x, 1 - att.y, 1 - att.z)));
    }
    V col = mix3(body, refl, F);
    float sd = fmaxf(dot(rr, S.sunDir), 0);
    col = add(col, mul(S.sunCol, sh * (2.5f * powf(sd, 220) + 0.25f * powf(sd, 24))));
    /* white horses on the steepest crests, and the scene's foam */
    float foam = foamAt(p.x, p.z, NULL);
    float steep = sqrtf(gx * gx + gz * gz);
    float wc = smooth(0.55f, 0.95f, crest) * smooth(0.16f, 0.34f, steep) * smooth(0.45f, 0.7f, fbm3(px * 1.7f, pz * 1.7f, S.time * 0.6f, 3)) * detail;
    foam = fmaxf(foam, wc * 0.8f);
    if (foam > 0) {
        V fc = mulv(v3(0.93f, 0.96f, 0.97f), add(mul(S.sunCol, 0.75f * (0.3f + 0.7f * sh)), mul(S.zenith, 0.45f)));
        col = mix3(col, fc, clampf(foam, 0, 1));
    }
    return col;
}
static V radiance(V ro, V rd, float *depth) {
    Hit h; int hit = traceObjects(ro, rd, 1e30f, &h);
    float tobj = hit ? h.t : 1e30f;
    if (depth) *depth = hit ? h.t : 1e9f;
    /* the sea: its waves marched near the eye, lower and lower further out, a plane with their slopes beyond */
#define SEA_AT(t) (ro.y + rd.y * (t) - seaH(ro.x + rd.x * (t), ro.z + rd.z * (t), 1, NULL, NULL) * (1 - smooth(far0, near, (t))))
    if (S.sea && rd.y < -1e-5f) {
        float A = 0.26f * S.waveScale * S.waveAmp + 0.01f;
        float t0 = (ro.y - A) / -rd.y, t1 = (ro.y + A) / -rd.y, tp = ro.y / -rd.y;
        if (t0 < 0) t0 = 0;
        if (t0 < tobj) {
            float ts = -1;
            float near = 190.0f * S.waveScale, far0 = 60.0f * S.waveScale;
            if (t0 < near) {
                int steps = 56; float dt = (t1 - t0) / steps, tprev = t0;
                for (int i = 1; i <= steps; i++) {
                    float t = t0 + dt * i;
                    float hh = SEA_AT(t);
                    if (hh < 0) {
                        float a = tprev, b = t;
                        for (int k = 0; k < 7; k++) { float m = 0.5f * (a + b); float hm = SEA_AT(m); if (hm < 0) b = m; else a = m; }
                        ts = 0.5f * (a + b); break;
                    }
                    tprev = t;
                }
                if (ts < 0) ts = t1;
            } else ts = tp;
            if (ts < tobj) {
                if (depth) *depth = ts;
                float detail = 1 - smooth(18.0f * S.waveScale, 140.0f * S.waveScale, ts);
                return fog(seaShade(ro, rd, ts, detail), ts, rd);
            }
        }
    }
    if (hit) return fog(shadeHit(&h, rd, 1), h.t, rd);
    return skyCol(rd, 1);
}

static V tonemap(V c) {
    c = mul(c, S.exposure);
    /* a filmic curve (Hejl's), which carries the sRGB step with it */
    float o[3] = {c.x, c.y, c.z};
    for (int i = 0; i < 3; i++) { float x = fmaxf(0, o[i] - 0.004f); o[i] = (x * (6.2f * x + 0.5f)) / (x * (6.2f * x + 1.7f) + 0.06f); }
    return mul(v3(o[0], o[1], o[2]), S.fade);
}

static void primBounds(const Prim *pr, V *lo, V *hi) {
    float ex, ey, ez, cy = 0;
    const float *P = pr->p;
    switch (pr->type) {
    case P_SPHERE: ex = ey = ez = P[0]; break;
    case P_RCONE: { float r = fmaxf(P[0], P[1]); ex = ez = r; ey = P[2] / 2 + r; cy = P[2] / 2; } break;
    case P_BOX: case P_RBOX: ex = P[0]; ey = P[1]; ez = P[2]; break;
    case P_TORUS: ex = ez = P[0] + P[1]; ey = P[1]; break;
    case P_CYL: ex = ez = P[0]; ey = P[1]; break;
    case P_ELLIPSOID: ex = P[0]; ey = P[1]; ez = P[2]; break;
    default: ex = ez = fmaxf(P[0], P[1]) + P[3]; ey = P[2] + P[3]; break;
    }
    const float *m = pr->fwd;
    V c = xf(m, v3(0, cy, 0));
    float wx = fabsf(m[0]) * ex + fabsf(m[1]) * ey + fabsf(m[2]) * ez, wy = fabsf(m[4]) * ex + fabsf(m[5]) * ey + fabsf(m[6]) * ez, wz = fabsf(m[8]) * ex + fabsf(m[9]) * ey + fabsf(m[10]) * ez;
    float pad = pr->k * 0.5f + 0.002f;
    *lo = v3(c.x - wx - pad, c.y - wy - pad, c.z - wz - pad); *hi = v3(c.x + wx + pad, c.y + wy + pad, c.z + wz + pad);
}

int main(int argc, char **argv) {
    if (argc < 3) { fprintf(stderr, "render <frame.scn> <out.ppm> [out.depth]\n"); return 2; }
    { const char *e = getenv("FERRYFILM_SMOOTH_SUN"); smoothSun = e && e[0] == '1'; }
    { const char *e = getenv("FERRYFILM_SMOOTH_SHADOW"); smoothLampShadow = e && e[0] == '1'; }
    FILE *f = fopen(argv[1], "rb");
    if (!f) { perror(argv[1]); return 1; }
    char magic[4]; fread(magic, 1, 4, f);
    int v2 = !memcmp(magic, "SCN2", 4);
    if (memcmp(magic, "SCN1", 4) && !v2) { fprintf(stderr, "not a scene\n"); return 1; }
    fread(&S, sizeof S, 1, f);
    if (v2) fread(&N, sizeof N, 1, f);
    fread(&nMats, 4, 1, f); mats = malloc(sizeof(Mat) * (nMats + 1)); fread(mats, sizeof(Mat), nMats, f);
    fread(&nPrims, 4, 1, f); prims = malloc(sizeof(Prim) * (nPrims + 1)); fread(prims, sizeof(Prim), nPrims, f);
    fread(&nFoams, 4, 1, f); foams = malloc(sizeof(Foam) * (nFoams + 1)); fread(foams, sizeof(Foam), nFoams, f);
    int nMeshes; fread(&nMeshes, 4, 1, f);
    for (int i = 0; i < nMeshes; i++) {
        int pl; char path[1024]; float m[12], smoothCos, spec, shin, gain; int flags;
        fread(&pl, 4, 1, f); fread(path, 1, pl, f); path[pl] = 0;
        fread(m, 4, 12, f); fread(&smoothCos, 4, 1, f); fread(&flags, 4, 1, f); fread(&spec, 4, 1, f); fread(&shin, 4, 1, f); fread(&gain, 4, 1, f);
        loadTri(path, m, smoothCos, flags, spec, shin, gain);
    }
    if (v2) {
        fread(&nLamps, 4, 1, f); lamps = malloc(sizeof(Lamp) * (nLamps + 1)); fread(lamps, sizeof(Lamp), nLamps, f);
        fread(&nSkyLights, 4, 1, f); skyLights = malloc(sizeof(SkyLight) * (nSkyLights + 1)); fread(skyLights, sizeof(SkyLight), nSkyLights, f);
        fread(&nBolt, 4, 1, f); bolt = malloc(sizeof(BoltPt) * (nBolt + 1)); fread(bolt, sizeof(BoltPt), nBolt, f);
        N.flashDir = norm(N.flashDir); N.gapDir = norm(N.gapDir);
        for (int i = 0; i < nSkyLights; i++) skyLights[i].dir = norm(skyLights[i].dir);
        for (int i = 0; i < nBolt; i++) bolt[i].dir = norm(bolt[i].dir);
    }
    fclose(f);
    buildBvh();
    /* the groups: runs of solids with one group number, in the file's order */
    groups = malloc(sizeof(Group) * (nPrims + 1));
    pbox = malloc(sizeof(PBox) * (nPrims + 1));
    for (int i = 0; i < nPrims; i++) {
        V lo, hi; primBounds(&prims[i], &lo, &hi);
        {   /* its box without the blend's margin; its field gives at least `sure` of the distance to that */
            const Prim *pr = &prims[i]; const float *m = pr->fwd;
            float pad = pr->k * 0.5f + 0.002f, big = 0;
            for (int c = 0; c < 3; c++) big = fmaxf(big, sqrtf(m[c] * m[c] + m[c + 4] * m[c + 4] + m[c + 8] * m[c + 8]));
            float sure = pr->scale / fmaxf(big, 1e-9f);
            if (pr->type == P_ELLIPSOID) sure *= fminf(pr->p[0], fminf(pr->p[1], pr->p[2])) / fmaxf(pr->p[0], fmaxf(pr->p[1], pr->p[2]));
            pbox[i].lo = v3(lo.x + pad, lo.y + pad, lo.z + pad); pbox[i].hi = v3(hi.x - pad, hi.y - pad, hi.z - pad);
            pbox[i].sure = clampf(sure, 0, 1) * 0.98f;
            /* points inside it (the furthest the field can be at a place is the distance to one), and the most
               a cut by it can raise a field (no more than its box's half-diagonal) */
            const float *P = pr->p; PBox *pb = &pbox[i];
            V q[3]; int nq = 1; q[0] = v3(0, 0, 0);
            switch (pr->type) {
            case P_RCONE: q[1] = v3(0, P[2], 0); q[2] = v3(0, P[2] * 0.5f, 0); nq = 3; break;
            case P_CYL: q[1] = v3(0, P[1] * 0.8f, 0); q[2] = v3(0, -P[1] * 0.8f, 0); nq = 3; break;
            case P_CCONE: q[1] = v3(0, P[2] * 0.8f, 0); q[2] = v3(0, -P[2] * 0.8f, 0); nq = 3; break;
            case P_TORUS: q[0] = v3(P[0], 0, 0); q[1] = v3(-P[0], 0, 0); q[2] = v3(0, 0, P[0]); nq = 3; break;
            default: break;
            }
            for (int c = 0; c < nq; c++) pb->q[c] = xf(m, q[c]);
            pb->nq = nq;
            pb->depth = 0.5f * len(sub(pb->hi, pb->lo));
        }
        if (prims[i].op != OP_UNION) { /* a cut or a coat of paint adds no bulk */ lo = v3(1e30f, 1e30f, 1e30f); hi = v3(-1e30f, -1e30f, -1e30f); }
        if (nGroups && prims[i].group == prims[groups[nGroups - 1].first].group) {
            Group *g = &groups[nGroups - 1]; g->count++;
            g->lo = v3(fminf(g->lo.x, lo.x), fminf(g->lo.y, lo.y), fminf(g->lo.z, lo.z)); g->hi = v3(fmaxf(g->hi.x, hi.x), fmaxf(g->hi.y, hi.y), fmaxf(g->hi.z, hi.z));
        } else { Group *g = &groups[nGroups++]; g->first = i; g->count = 1; g->lo = lo; g->hi = hi; }
    }
    for (int g = 0; g < nGroups; g++) {
        groups[g].bare = 1;
        for (int i = 0; i < groups[g].count; i++) if (!((int)mats[prims[groups[g].first + i].mat].flags & MAT_BARE)) groups[g].bare = 0;
    }
    buildGrid(); buildFar();
    S.sunDir = norm(S.sunDir);
    int W = S.w, H = S.h, ss = S.ss;
    V fw = norm(sub(S.target, S.eye)), rt = norm(cross(fw, S.up)), up = cross(rt, fw);
    float th = tanf(S.fov * 0.5f * 3.14159265f / 180), aspect = (float)W / H * (S.w * 5 == S.h * 8 ? 1.0f : 1.0f);
    pixAng = 2 * th / H * 0.8f;
    unsigned char *img = malloc((size_t)W * H * 3);
    float *dep = argc > 3 ? malloc(sizeof(float) * (size_t)W * H) : NULL;
    /* FILM_ADAPTIVE=<step> (0.03: a film for a large screen): each pixel gets one ray through its middle first, and the whole
       ss x ss only where it or a pixel beside it differs from the next by more than the step -- outlines, small detail, far
       waves. Without it every pixel gets them all. */
    const char *ad = getenv("FILM_ADAPTIVE");
    float adaptive = ad ? (float)atof(ad) : 0;
    float *one = adaptive > 0 && ss > 1 ? malloc(sizeof(float) * 3 * (size_t)W * H) : NULL;
    unsigned char *fine = one ? calloc((size_t)W * H, 1) : NULL;
    if (one) {
        #pragma omp parallel for schedule(dynamic, 2)
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            float u = ((x + 0.5f) / W * 2 - 1) * th * aspect, v = (1 - (y + 0.5f) / H * 2) * th;
            float dd;
            V c = tonemap(radiance(S.eye, norm(add(fw, add(mul(rt, u), mul(up, v)))), &dd));
            size_t at = (size_t)y * W + x;
            if (dep) dep[at] = dd;
            one[at * 3] = clampf(c.x, 0, 1); one[at * 3 + 1] = clampf(c.y, 0, 1); one[at * 3 + 2] = clampf(c.z, 0, 1);
        }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            size_t at = (size_t)y * W + x;
            for (int k = 0; k < 4; k++) {   /* (right, below left, below, below right: each pair of neighbours once) */
                int x1 = x + (k == 0 ? 1 : k - 2), y1 = y + (k > 0);
                if (x1 < 0 || x1 >= W || y1 >= H) continue;
                size_t b = (size_t)y1 * W + x1;
                if (fabsf(one[at * 3] - one[b * 3]) > adaptive || fabsf(one[at * 3 + 1] - one[b * 3 + 1]) > adaptive || fabsf(one[at * 3 + 2] - one[b * 3 + 2]) > adaptive)
                    fine[at] = fine[b] = 1;
            }
        }
    }
    #pragma omp parallel for schedule(dynamic, 2)
    for (int y = 0; y < H; y++) {
        for (int x = 0; x < W; x++) {
            V acc = v3(0, 0, 0);
            if (one && !fine[(size_t)y * W + x]) {
                const float *c = &one[((size_t)y * W + x) * 3];
                acc = v3(c[0], c[1], c[2]);
            } else {
                for (int sy = 0; sy < ss; sy++) for (int sx = 0; sx < ss; sx++) {
                    if (one && (ss & 1) && sx == ss / 2 && sy == ss / 2) {      /* (the middle one is the ray it has had) */
                        const float *c = &one[((size_t)y * W + x) * 3];
                        acc = add(acc, v3(c[0], c[1], c[2]));
                        continue;
                    }
                    float jx = (sx + 0.5f + (hash3(x, y, sx + sy * 7) - 0.5f) * 0.6f) / ss, jy = (sy + 0.5f + (hash3(y, x, 31 + sx + sy * 7) - 0.5f) * 0.6f) / ss;
                    float u = ((x + jx) / W * 2 - 1) * th * aspect, v = (1 - (y + jy) / H * 2) * th;
                    V rd = norm(add(fw, add(mul(rt, u), mul(up, v))));
                    float dd;
                    V c = tonemap(radiance(S.eye, rd, &dd));
                    if (dep && !one && sx == ss / 2 && sy == ss / 2) dep[(size_t)y * W + x] = dd;
                    acc = add(acc, v3(clampf(c.x, 0, 1), clampf(c.y, 0, 1), clampf(c.z, 0, 1)));
                }
                acc = mul(acc, 1.0f / (ss * ss));
            }
            unsigned char *o = &img[((size_t)y * W + x) * 3];
            o[0] = (unsigned char)(acc.x * 255 + 0.5f); o[1] = (unsigned char)(acc.y * 255 + 0.5f); o[2] = (unsigned char)(acc.z * 255 + 0.5f);
        }
    }
    if (getenv("FILM_SAY") && fine) { size_t n = 0; for (size_t i = 0; i < (size_t)W * H; i++) n += fine[i]; fprintf(stderr, "fine: %.1f%%\n", 100.0 * n / ((size_t)W * H)); }
    FILE *o = fopen(argv[2], "wb");
    fprintf(o, "P6\n%d %d\n255\n", W, H); fwrite(img, 3, (size_t)W * H, o); fclose(o);
    /* the depth: how far each pixel's middle ray went (1e9: the sky), float32 rows */
    if (dep) { FILE *d = fopen(argv[3], "wb"); fwrite(dep, sizeof(float), (size_t)W * H, d); fclose(d); }
    return 0;
}

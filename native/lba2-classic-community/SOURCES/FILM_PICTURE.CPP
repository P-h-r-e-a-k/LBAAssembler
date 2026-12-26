#include "FILM_PICTURE.H"

#include <math.h>
#include <stdlib.h>
#include <string.h>

/* The weights of an axis: for each pixel out, <taps> source pixels from first[i] on, their weights adding up to 1 << WEIGHT_BITS. */
#define WEIGHT_BITS 14
#define KEPT_BITS 6 /* the fraction kept between the two passes */

typedef struct {
    int taps;
    int *first;
    int *weight; /* taps a pixel */
    int inOrder; /* one source pixel each, one after another: nothing to blend */
} T_AXIS;

static void FreeAxis(T_AXIS *axis) {
    free(axis->first);
    free(axis->weight);
    axis->first = NULL;
    axis->weight = NULL;
}

/* <dst> pixels over <span> source pixels from <from> on, of a line of <src>. */
static int MakeAxis(T_AXIS *axis, int src, int dst, double from, double span) {
    const double step = span / dst;
    const double radius = step > 1.0 ? step : 1.0;
    const int most = (int)ceil(radius) * 2 + 1;
    double *share = (double *)malloc(sizeof(double) * (size_t)most);
    axis->first = (int *)malloc(sizeof(int) * (size_t)dst);
    axis->weight = (int *)calloc((size_t)dst * (size_t)most, sizeof(int));
    if (!share || !axis->first || !axis->weight) {
        free(share);
        FreeAxis(axis);
        return 0;
    }
    int widest = 1;
    for (int i = 0; i < dst; i++) {
        const double at = from + (i + 0.5) * step - 0.5;
        const int low = (int)floor(at - radius) + 1;
        int first = -1, n = 0;
        double sum = 0.0;
        for (int k = 0; k < most; k++) {
            const double w = 1.0 - fabs(low + k - at) / radius;
            if (w <= 1e-6) {
                if (n > 0)
                    break;
                continue;
            }
            /* (past the line's end: its last pixel again) */
            int source = low + k;
            source = source < 0 ? 0 : source >= src ? src - 1
                                                    : source;
            if (n > 0 && source == first + n - 1) {
                share[n - 1] += w;
            } else {
                if (n == 0)
                    first = source;
                share[n++] = w;
            }
            sum += w;
        }
        int left = 1 << WEIGHT_BITS, heaviest = 0;
        int *weight = axis->weight + (size_t)i * most;
        for (int k = 0; k < n; k++) {
            weight[k] = (int)(share[k] / sum * (1 << WEIGHT_BITS) + 0.5);
            left -= weight[k];
            if (weight[k] > weight[heaviest])
                heaviest = k;
        }
        weight[heaviest] += left; /* (rounding: the whole is exactly 1, or a flat colour would change) */
        axis->first[i] = first;
        if (n > widest)
            widest = n;
    }
    free(share);
    axis->taps = widest;
    axis->inOrder = widest == 1;
    for (int i = 0; i < dst; i++) {
        /* (closed up to the widest; a pixel whose spare weights would read past the line starts that much earlier) */
        const int *was = axis->weight + (size_t)i * most;
        int *now = axis->weight + (size_t)i * widest;
        if (now != was)
            memmove(now, was, sizeof(int) * (size_t)widest);
        const int over = axis->first[i] + widest - src;
        if (over > 0) {
            for (int k = widest - 1; k >= 0; k--)
                now[k] = k >= over ? now[k - over] : 0;
            axis->first[i] -= over;
        }
        if (axis->first[i] != axis->first[0] + i)
            axis->inOrder = 0;
    }
    return 1;
}

/* One row of a plane at the size out, KEPT_BITS kept in <blend> between the passes. */
static void DrawRow(const T_FILM_PLANE *plane, const T_AXIS *across, const T_AXIS *down, int row, int dstW,
                    unsigned int *blend, unsigned char *out) {
    const int from = across->first[0], to = across->first[dstW - 1] + across->taps;
    const unsigned char *top = plane->data + (size_t)down->first[row] * plane->stride;
    if (down->taps == 1) {
        if (across->inOrder) {
            memcpy(out, top + from, (size_t)dstW);
            return;
        }
        for (int x = from; x < to; x++)
            blend[x] = (unsigned int)top[x] << KEPT_BITS;
    } else {
        const int *weight = down->weight + (size_t)row * down->taps;
        memset(blend + from, 0, sizeof(blend[0]) * (size_t)(to - from));
        for (int k = 0; k < down->taps; k++) {
            const unsigned int w = (unsigned int)weight[k];
            const unsigned char *line = top + (size_t)k * plane->stride;
            if (w == 0)
                continue;
            for (int x = from; x < to; x++)
                blend[x] += w * line[x];
        }
        for (int x = from; x < to; x++)
            blend[x] >>= WEIGHT_BITS - KEPT_BITS;
    }
    if (across->taps == 1) {
        for (int x = 0; x < dstW; x++)
            out[x] = (unsigned char)((blend[across->first[x]] + (1u << (KEPT_BITS - 1))) >> KEPT_BITS);
        return;
    }
    if (across->taps == 2) {
        for (int x = 0; x < dstW; x++) {
            const unsigned int *b = blend + across->first[x];
            const int *w = across->weight + (size_t)x * 2;
            out[x] = (unsigned char)((b[0] * (unsigned int)w[0] + b[1] * (unsigned int)w[1] + (1u << (WEIGHT_BITS + KEPT_BITS - 1))) >> (WEIGHT_BITS + KEPT_BITS));
        }
        return;
    }
    for (int x = 0; x < dstW; x++) {
        const unsigned int *b = blend + across->first[x];
        const int *w = across->weight + (size_t)x * across->taps;
        unsigned int sum = 1u << (WEIGHT_BITS + KEPT_BITS - 1);
        for (int k = 0; k < across->taps; k++)
            sum += b[k] * (unsigned int)w[k];
        out[x] = (unsigned char)(sum >> (WEIGHT_BITS + KEPT_BITS));
    }
}

/* Y, Cb, Cr to R, G, B: BT.601 at video levels, what MPEG-1 is. */
static int s_luma[256], s_redCr[256], s_greenCr[256], s_greenCb[256], s_blueCb[256];
static unsigned char s_clamp[1024]; /* -384 .. 639 */

static void MakeColours(void) {
    if (s_clamp[1023])
        return;
    for (int i = 0; i < 256; i++) {
        s_luma[i] = (int)floor((i - 16) * 255.0 / 219.0 * 65536.0 + 0.5) + 32768;
        s_redCr[i] = (int)floor((i - 128) * 1.402 * 255.0 / 224.0 * 65536.0 + 0.5);
        s_greenCr[i] = (int)floor((i - 128) * -0.714136 * 255.0 / 224.0 * 65536.0 + 0.5);
        s_greenCb[i] = (int)floor((i - 128) * -0.344136 * 255.0 / 224.0 * 65536.0 + 0.5);
        s_blueCb[i] = (int)floor((i - 128) * 1.772 * 255.0 / 224.0 * 65536.0 + 0.5);
    }
    for (int i = 0; i < 1024; i++) {
        const int v = i - 384;
        s_clamp[i] = (unsigned char)(v < 0 ? 0 : v > 255 ? 255
                                                         : v);
    }
}

int FilmPicture_Draw(const T_FILM_PICTURE *picture, unsigned int *out, int pitch, int dstW, int dstH, double cutX, double cutY) {
    const T_FILM_PLANE *plane[3];
    T_AXIS across[2], down[2]; /* Y's, and the two colour planes' */
    memset(across, 0, sizeof(across));
    memset(down, 0, sizeof(down));
    plane[0] = &picture->y;
    plane[1] = &picture->cb;
    plane[2] = &picture->cr;
    if (dstW <= 0 || dstH <= 0)
        return 1;
    MakeColours();

    int ok = 1;
    for (int k = 0; k < 2 && ok; k++) {
        /* (a colour plane covers the picture with half the pixels, an odd edge's last one standing half outside) */
        const double wide = picture->width / (k ? 2.0 : 1.0), high = picture->height / (k ? 2.0 : 1.0);
        ok = MakeAxis(&across[k], plane[k]->width, dstW, wide * cutX, wide * (1.0 - 2.0 * cutX)) &&
             MakeAxis(&down[k], plane[k]->height, dstH, high * cutY, high * (1.0 - 2.0 * cutY));
    }
    const size_t line = (size_t)(plane[0]->width > dstW ? plane[0]->width : dstW) + 16;
    unsigned int *blend = ok ? (unsigned int *)malloc(line * sizeof(unsigned int)) : NULL;
    unsigned char *rows = ok ? (unsigned char *)malloc((size_t)dstW * 3) : NULL;
    ok = ok && blend && rows;
    for (int y = 0; y < dstH && ok; y++) {
        for (int k = 0; k < 3; k++)
            DrawRow(plane[k], &across[k > 0], &down[k > 0], y, dstW, blend, rows + (size_t)k * dstW);
        const unsigned char *luma = rows, *cb = rows + dstW, *cr = rows + (size_t)dstW * 2;
        const unsigned char *clamp = s_clamp + 384;
        unsigned int *to = out + (size_t)y * pitch;
        for (int x = 0; x < dstW; x++) {
            const int l = s_luma[luma[x]];
            const unsigned int r = clamp[(l + s_redCr[cr[x]]) >> 16];
            const unsigned int g = clamp[(l + s_greenCb[cb[x]] + s_greenCr[cr[x]]) >> 16];
            const unsigned int b = clamp[(l + s_blueCb[cb[x]]) >> 16];
            to[x] = 0xFF000000u | (r << 16) | (g << 8) | b;
        }
    }
    free(blend);
    free(rows);
    for (int k = 0; k < 2; k++) {
        FreeAxis(&across[k]);
        FreeAxis(&down[k]);
    }
    return ok;
}

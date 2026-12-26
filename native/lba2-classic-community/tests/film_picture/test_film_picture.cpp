/* Host test for a film's picture put on the screen (SOURCES/FILM_PICTURE.CPP): MPEG-1's planes to pixels at any size. */

#include "FILM_PICTURE.H"

#include <cstdio>
#include <cstdlib>
#include <vector>

static int failures = 0;
#define CHECK(cond, ...)              \
    do {                              \
        if (!(cond)) {                \
            std::printf("FAIL ");     \
            std::printf(__VA_ARGS__); \
            std::printf("\n");        \
            failures++;               \
        }                             \
    } while (0)

struct Picture {
    std::vector<unsigned char> y, cb, cr;
    T_FILM_PICTURE view;
    int stride;
    Picture(int w, int h) : stride((w + 15) / 16 * 16) {
        const int rows = (h + 15) / 16 * 16;
        y.assign((size_t)stride * rows, 255); /* (what lies outside the picture is white: any of it showing is a fault) */
        cb.assign((size_t)stride / 2 * rows / 2, 128);
        cr.assign((size_t)stride / 2 * rows / 2, 128);
        view.width = w;
        view.height = h;
        view.y.data = &y[0];
        view.y.stride = stride;
        view.y.width = w;
        view.y.height = h;
        view.cb.data = &cb[0];
        view.cr.data = &cr[0];
        view.cb.stride = view.cr.stride = stride / 2;
        view.cb.width = view.cr.width = (w + 1) / 2;
        view.cb.height = view.cr.height = (h + 1) / 2;
    }
    void fill(int luma, int b, int r) {
        for (int j = 0; j < view.height; j++)
            for (int i = 0; i < view.width; i++)
                y[(size_t)j * stride + i] = (unsigned char)luma;
        for (size_t i = 0; i < cb.size(); i++) {
            cb[i] = (unsigned char)b;
            cr[i] = (unsigned char)r;
        }
    }
};

static int red(unsigned int c) { return (int)(c >> 16) & 255; }
static int green(unsigned int c) { return (int)(c >> 8) & 255; }
static int blue(unsigned int c) { return (int)c & 255; }

/* A flat colour is that colour at every size, edges included, and nothing is written past the rectangle. */
static void testFlat(void) {
    static const int sizes[][2] = {{40, 24}, {80, 48}, {33, 17}, {20, 12}, {7, 5}, {1, 1}, {640, 360}};
    static const int colours[][6] = {
        /* Y, Cb, Cr -> R, G, B */
        {16, 128, 128, 0, 0, 0},
        {235, 128, 128, 255, 255, 255},
        {126, 128, 128, 128, 128, 128},
        {81, 90, 240, 254, 0, 0},
        {145, 54, 34, 0, 255, 1},
        {41, 240, 110, 0, 0, 255},
    };
    Picture p(40, 24);
    for (size_t c = 0; c < sizeof(colours) / sizeof(colours[0]); c++) {
        p.fill(colours[c][0], colours[c][1], colours[c][2]);
        for (size_t s = 0; s < sizeof(sizes) / sizeof(sizes[0]); s++) {
            const int w = sizes[s][0], h = sizes[s][1], pitch = w + 3;
            std::vector<unsigned int> out((size_t)pitch * h, 0x12345678u);
            CHECK(FilmPicture_Draw(&p.view, &out[0], pitch, w, h, 0.0, 0.0), "flat: refused");
            for (int j = 0; j < h; j++) {
                for (int i = 0; i < pitch; i++) {
                    const unsigned int v = out[(size_t)j * pitch + i];
                    if (i >= w) {
                        CHECK(v == 0x12345678u, "flat %dx%d: written past the row at %d,%d", w, h, i, j);
                        continue;
                    }
                    if (abs(red(v) - colours[c][3]) > 2 || abs(green(v) - colours[c][4]) > 2 || abs(blue(v) - colours[c][5]) > 2 || (v >> 24) != 255) {
                        CHECK(false, "flat %dx%d colour %d at %d,%d: %08x", w, h, (int)c, i, j, v);
                        return;
                    }
                }
            }
        }
    }
}

/* At its own size every pixel is its own; cut, it is the middle of the picture. */
static void testOwnSize(void) {
    Picture p(48, 32);
    p.fill(16, 128, 128);
    for (int j = 0; j < 32; j++)
        for (int i = 0; i < 48; i++)
            p.y[(size_t)j * p.stride + i] = (unsigned char)(16 + (i * 7 + j * 13) % 220);
    std::vector<unsigned int> whole(48 * 32), middle(24 * 32);
    FilmPicture_Draw(&p.view, &whole[0], 48, 48, 32, 0.0, 0.0);
    for (int j = 0; j < 32; j++)
        for (int i = 0; i < 48; i++) {
            const int want = ((i * 7 + j * 13) % 220) * 255 / 219;
            const int got = green(whole[(size_t)j * 48 + i]);
            CHECK(abs(got - want) <= 1, "own size at %d,%d: %d, want %d", i, j, got, want);
        }
    FilmPicture_Draw(&p.view, &middle[0], 24, 24, 32, 0.25, 0.0);
    for (int j = 0; j < 32; j++)
        for (int i = 0; i < 24; i++)
            CHECK(middle[(size_t)j * 24 + i] == whole[(size_t)j * 48 + i + 12], "cut at %d,%d", i, j);
}

/* Larger, a slope stays a slope; smaller, fine detail is averaged and not picked. */
static void testScaled(void) {
    Picture p(64, 16);
    p.fill(16, 128, 128);
    for (int j = 0; j < 16; j++)
        for (int i = 0; i < 64; i++)
            p.y[(size_t)j * p.stride + i] = (unsigned char)(16 + i * 3);
    std::vector<unsigned int> up(200 * 50);
    FilmPicture_Draw(&p.view, &up[0], 200, 200, 50, 0.0, 0.0);
    for (int i = 1; i < 200; i++) {
        const int step = green(up[25 * 200 + i]) - green(up[25 * 200 + i - 1]);
        CHECK(step >= 0 && step <= 3, "enlarged slope at %d: a step of %d", i, step);
    }
    for (int j = 0; j < 16; j++)
        for (int i = 0; i < 64; i++)
            p.y[(size_t)j * p.stride + i] = (unsigned char)((i + j) & 1 ? 235 : 16);
    std::vector<unsigned int> down(16 * 4);
    FilmPicture_Draw(&p.view, &down[0], 16, 16, 4, 0.0, 0.0);
    for (int i = 0; i < 16 * 4; i++)
        CHECK(abs(green(down[i]) - 127) <= 8, "a chequer made smaller: %d at %d", green(down[i]), i);
}

int main() {
    testFlat();
    testOwnSize();
    testScaled();
    if (failures) {
        std::printf("test_film_picture: %d check(s) FAILED\n", failures);
        return 1;
    }
    std::printf("test_film_picture: ok\n");
    return 0;
}

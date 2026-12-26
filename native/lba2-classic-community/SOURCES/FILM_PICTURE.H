#ifndef FILM_PICTURE_H
#define FILM_PICTURE_H

/* A decoded film picture put on the screen: its three planes (Y at the picture's size, Cb and Cr at half of it) drawn to a rectangle
   of 0xFFRRGGBB pixels of any size, smoothly both ways -- a triangle as wide as the step between two screen pixels, so a larger
   picture is averaged down and a smaller one blended up. At the picture's own size every pixel is its own.

   No engine headers here: tests/film_picture builds it alone. */

typedef struct {
    const unsigned char *data;
    int stride;        /* bytes from a row to the next */
    int width, height; /* the part of the plane the picture fills */
} T_FILM_PLANE;

typedef struct {
    int width, height; /* the picture's */
    T_FILM_PLANE y, cb, cr;
} T_FILM_PICTURE;

/* Draw into <out> (<pitch> pixels from a row to the next, <dstW> x <dstH>) the picture less <cutX> of its width at each side and
   <cutY> of its height above and below (0..0.5). FALSE when out of memory. */
int FilmPicture_Draw(const T_FILM_PICTURE *picture, unsigned int *out, int pitch, int dstW, int dstH, double cutX, double cutY);

#endif // FILM_PICTURE_H

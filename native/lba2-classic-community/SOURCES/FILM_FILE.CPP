#include "FILM_FILE.H"

#include <SYSTEM/FILES.H>
#include <SYSTEM/LOG.H>
#include <stdlib.h>
#include <string.h>

#include <pl_mpeg.h>

struct T_FILM {
    S32 file;
    plm_t *decoder;
    U8 block[65536];
};

static void ReadMore(plm_buffer_t *buffer, void *user) {
    T_FILM *film = (T_FILM *)user;
    const S32 n = Read(film->file, film->block, sizeof(film->block));
    if (n > 0 && (U32)n <= sizeof(film->block))
        plm_buffer_write(buffer, film->block, (size_t)n);
    else
        plm_buffer_signal_end(buffer);
}

T_FILM *Film_Open(const char *path) {
    T_FILM *film = (T_FILM *)calloc(1, sizeof(T_FILM));
    if (!film)
        return NULL;
    film->file = OpenRead(path);
    if (!film->file) {
        free(film);
        return NULL;
    }
    plm_buffer_t *buffer = plm_buffer_create_with_capacity(sizeof(film->block) * 4);
    plm_buffer_set_load_callback(buffer, ReadMore, film);
    film->decoder = plm_create_with_buffer(buffer, TRUE);
    if (!film->decoder || !plm_has_headers(film->decoder) || Film_Width(film) < 16 || Film_Height(film) < 16 || Film_Rate(film) <= 0.0) {
        Log_Error("Film %s: no MPEG-1 film in it", path);
        Film_Close(film);
        return NULL;
    }
    return film;
}

void Film_Close(T_FILM *film) {
    if (!film)
        return;
    if (film->decoder)
        plm_destroy(film->decoder);
    Close(film->file);
    free(film);
}

S32 Film_Width(const T_FILM *film) { return plm_get_width(film->decoder); }
S32 Film_Height(const T_FILM *film) { return plm_get_height(film->decoder); }
double Film_Rate(const T_FILM *film) { return plm_get_framerate(film->decoder); }
S32 Film_SoundRate(const T_FILM *film) {
    return plm_get_num_audio_streams(film->decoder) > 0 ? plm_get_samplerate(film->decoder) : 0;
}

static T_FILM_PLANE Plane(const plm_plane_t *plane, unsigned int width, unsigned int height) {
    /* (the planes are whole blocks of 16 pixels, the picture's own size inside them) */
    T_FILM_PLANE out;
    out.data = plane->data;
    out.stride = (int)plane->width;
    out.width = (int)width;
    out.height = (int)height;
    return out;
}

S32 Film_NextPicture(T_FILM *film, T_FILM_PICTURE *picture) {
    const plm_frame_t *frame = plm_decode_video(film->decoder);
    if (!frame)
        return FALSE;
    picture->width = (int)frame->width;
    picture->height = (int)frame->height;
    picture->y = Plane(&frame->y, frame->width, frame->height);
    picture->cb = Plane(&frame->cb, (frame->width + 1) / 2, (frame->height + 1) / 2);
    picture->cr = Plane(&frame->cr, (frame->width + 1) / 2, (frame->height + 1) / 2);
    return TRUE;
}

S32 Film_NextSound(T_FILM *film, S16 *pairs) {
    const plm_samples_t *samples = plm_decode_audio(film->decoder);
    if (!samples)
        return FALSE;
    for (U32 i = 0; i < FILM_SOUND_PAIRS * 2; i++) {
        const float v = samples->interleaved[i] * 32767.0f;
        pairs[i] = (S16)(v < -32768.0f ? -32768.0f : v > 32767.0f ? 32767.0f
                                                                  : v);
    }
    return TRUE;
}

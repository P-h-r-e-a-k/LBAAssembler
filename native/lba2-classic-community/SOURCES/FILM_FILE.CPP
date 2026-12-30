#include "FILM_FILE.H"

#include <SYSTEM/FILES.H>
#include <SYSTEM/LOG.H>
#include <stdlib.h>
#include <string.h>

#include <pl_mpeg.h>

struct T_FILM_READER {
    S32 file;
    U8 block[65536];
};

struct T_FILM {
    T_FILM_READER picture; /* the film's file, its own sound in it */
    T_FILM_READER talk;    /* the file its sound is read from instead */
    plm_t *decoder;
    plm_audio_t *sound; /* `talk`'s; NULL: the film's own is heard */
};

static void ReadMore(plm_buffer_t *buffer, void *user) {
    T_FILM_READER *from = (T_FILM_READER *)user;
    const S32 n = Read(from->file, from->block, sizeof(from->block));
    if (n > 0 && (U32)n <= sizeof(from->block))
        plm_buffer_write(buffer, from->block, (size_t)n);
    else
        plm_buffer_signal_end(buffer);
}

/* The file open and a buffer that reads on in it; NULL: it can't be read. */
static plm_buffer_t *OpenReader(T_FILM_READER *from, const char *path) {
    from->file = OpenRead(path);
    if (!from->file)
        return NULL;
    plm_buffer_t *buffer = plm_buffer_create_with_capacity(sizeof(from->block) * 4);
    plm_buffer_set_load_callback(buffer, ReadMore, from);
    return buffer;
}

static void OpenSound(T_FILM *film, const char *path) {
    plm_buffer_t *buffer = OpenReader(&film->talk, path);
    if (buffer) {
        ReadMore(buffer, &film->talk); /* (the decoder looks for its first header in what is there) */
        film->sound = plm_audio_create_with_buffer(buffer, TRUE);
        if (plm_audio_has_header(film->sound)) {
            plm_set_audio_enabled(film->decoder, FALSE); /* (the film's own is left out as its pictures are read) */
            return;
        }
        plm_audio_destroy(film->sound);
        film->sound = NULL;
    }
    Log_Warn("Film sound %s: can't be read, the film's own is heard", path);
}

T_FILM *Film_Open(const char *path, const char *sound) {
    T_FILM *film = (T_FILM *)calloc(1, sizeof(T_FILM));
    if (!film)
        return NULL;
    plm_buffer_t *buffer = OpenReader(&film->picture, path);
    if (!buffer) {
        free(film);
        return NULL;
    }
    film->decoder = plm_create_with_buffer(buffer, TRUE);
    if (!film->decoder || !plm_has_headers(film->decoder) || Film_Width(film) < 16 || Film_Height(film) < 16 || Film_Rate(film) <= 0.0) {
        Log_Error("Film %s: no MPEG-1 film in it", path);
        Film_Close(film);
        return NULL;
    }
    if (sound)
        OpenSound(film, sound);
    return film;
}

void Film_Close(T_FILM *film) {
    if (!film)
        return;
    if (film->decoder)
        plm_destroy(film->decoder);
    if (film->sound)
        plm_audio_destroy(film->sound);
    Close(film->picture.file);
    if (film->talk.file)
        Close(film->talk.file);
    free(film);
}

S32 Film_Width(const T_FILM *film) { return plm_get_width(film->decoder); }
S32 Film_Height(const T_FILM *film) { return plm_get_height(film->decoder); }
double Film_Rate(const T_FILM *film) { return plm_get_framerate(film->decoder); }
S32 Film_SoundRate(T_FILM *film) {
    if (film->sound)
        return plm_audio_get_samplerate(film->sound);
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
    const plm_samples_t *samples = film->sound ? plm_audio_decode(film->sound) : plm_decode_audio(film->decoder);
    if (!samples)
        return FALSE;
    for (U32 i = 0; i < FILM_SOUND_PAIRS * 2; i++) {
        const float v = samples->interleaved[i] * 32767.0f;
        pairs[i] = (S16)(v < -32768.0f ? -32768.0f : v > 32767.0f ? 32767.0f
                                                                  : v);
    }
    return TRUE;
}

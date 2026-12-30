/* Host test for a film in a file of its own (SOURCES/FILM_FILE.CPP): its pictures, its sound, and a sound from another file in its place.
   film.mpg is a second at 25 pictures a second with a 440 Hz tone at 44100; talk.mp2 a second of 880 Hz at 48000 (both by ffmpeg). */

#include "FILM_FILE.H"

#include <cstdio>
#include <cstdlib>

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

static void Play(const char *what, const char *sound, S32 rate, double tone) {
    T_FILM *film = Film_Open(FILM_FIXTURES "film.mpg", sound);
    CHECK(film, "%s: the film isn't opened", what);
    if (!film)
        return;
    CHECK(Film_Width(film) == 64 && Film_Height(film) == 48, "%s: %dx%d", what, (int)Film_Width(film), (int)Film_Height(film));
    CHECK(Film_SoundRate(film) == rate, "%s: sound at %d, not %d", what, (int)Film_SoundRate(film), (int)rate);

    /* Read as the game does, the sound ahead of the pictures. */
    static S16 pairs[FILM_SOUND_PAIRS * 2];
    long heard = 0, rises = 0;
    int pictures = 0, last = 0, more = 1;
    T_FILM_PICTURE picture;
    while (Film_NextPicture(film, &picture)) {
        pictures++;
        while (more && heard < (long)((pictures / 25.0 + 0.5) * rate)) {
            more = Film_NextSound(film, pairs);
            for (int i = 0; more && i < FILM_SOUND_PAIRS; i++) {
                const int v = pairs[i * 2];
                if (v > -500 && v < 500)
                    continue; /* (the coder's hiss before and after the tone) */
                if (last < 0 && v > 0)
                    rises++;
                last = v;
            }
            heard += more ? FILM_SOUND_PAIRS : 0;
        }
    }
    CHECK(pictures == 25, "%s: %d pictures", what, pictures);
    CHECK(heard > rate * 9 / 10 && heard < rate * 12 / 10, "%s: %ld of sound", what, heard);
    CHECK(rises > tone * 0.95 && rises < tone * 1.05, "%s: a tone of %ld, not %.0f", what, rises, tone);
    Film_Close(film);
}

int main() {
    Play("its own sound", NULL, 44100, 440.0);
    Play("another file's sound", FILM_FIXTURES "talk.mp2", 48000, 880.0);
    Play("a sound that isn't there", FILM_FIXTURES "none.mp2", 44100, 440.0);
    Play("a sound that is none", FILM_FIXTURES "CMakeLists.txt", 44100, 440.0);
    CHECK(!Film_Open(FILM_FIXTURES "none.mpg", NULL), "a film that isn't there is opened");
    CHECK(!Film_Open(FILM_FIXTURES "CMakeLists.txt", FILM_FIXTURES "talk.mp2"), "a film that is none is opened");
    if (failures == 0)
        std::printf("test_film_file: all passed\n");
    return failures ? EXIT_FAILURE : EXIT_SUCCESS;
}

/* Dumps a Smacker film's frames (8-bit picture + palette each) and its audio tracks, with the engine's own libsmacker.
   smkdump <film.smk | archive.hqr> <hqr index or -1> <out.raw> [out.pcm] [step]
   out.raw: header "SMKD" w h frames usf(double) then per kept frame: 768 palette bytes, w*h pixels. out.pcm: track 0; the other tracks go beside it, out.pcm.1 to out.pcm.6. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "smacker.h"
int main(int argc, char **argv) {
    if (argc < 4) { fprintf(stderr, "usage\n"); return 2; }
    FILE *f = fopen(argv[1], "rb");
    if (!f) { perror(argv[1]); return 1; }
    int index = atoi(argv[2]);
    unsigned size;
    if (index >= 0) {
        unsigned off; fseek(f, index * 4, SEEK_SET); fread(&off, 4, 1, f);
        fseek(f, off, SEEK_SET); unsigned hdr[2]; unsigned short m; fread(hdr, 4, 2, f); fread(&m, 2, 1, f);
        if (m) { fprintf(stderr, "compressed entry\n"); return 1; }
        size = hdr[0];
    } else { fseek(f, 0, SEEK_END); size = ftell(f); fseek(f, 0, SEEK_SET); }
    unsigned char *buf = malloc(size); fread(buf, 1, size, f); fclose(f);
    smk s = smk_open_memory(buf, size);
    if (!s) { fprintf(stderr, "smk_open failed\n"); return 1; }
    unsigned long w, h, frames; double usf;
    smk_info_all(s, NULL, &frames, &usf); smk_info_video(s, &w, &h, NULL);
    unsigned char at, ac[7], ad[7]; unsigned long ar[7];
    smk_info_audio(s, &at, ac, ad, ar);
    printf("%lux%lu %lu frames usf %.1f audio mask %d ch %d depth %d rate %lu\n", w, h, frames, usf, at, ac[0], ad[0], ar[0]);
    smk_enable_all(s, SMK_VIDEO_TRACK | at);
    int step = argc > 5 ? atoi(argv[5]) : 1;
    FILE *o = fopen(argv[3], "wb"), *p[7] = {0};
    for (int t = 0; t < 7 && argc > 4 && argv[4][0] != '-'; t++) {
        char name[1024];
        snprintf(name, sizeof name, t ? "%s.%d" : "%s", argv[4], t);
        if (!t || (at & (1 << t))) p[t] = fopen(name, "wb");
    }
    int iw = w, ih = h, kept = (frames + step - 1) / step;
    fwrite("SMKD", 1, 4, o); fwrite(&iw, 4, 1, o); fwrite(&ih, 4, 1, o); fwrite(&kept, 4, 1, o); fwrite(&usf, 8, 1, o);
    if (smk_first(s) == SMK_ERROR) { fprintf(stderr, "first failed\n"); return 1; }
    for (unsigned long c = 0; c < frames; c++) {
        if (c % step == 0) { fwrite(smk_get_palette(s), 1, 768, o); fwrite(smk_get_video(s), 1, w * h, o); }
        for (int t = 0; t < 7; t++) if (p[t] && (at & (1 << t))) fwrite(smk_get_audio(s, t), 1, smk_get_audio_size(s, t), p[t]);
        if (c + 1 < frames && smk_next(s) == SMK_ERROR) { fprintf(stderr, "frame %lu failed\n", c + 1); return 1; }
    }
    fclose(o); for (int t = 0; t < 7; t++) if (p[t]) fclose(p[t]);
    smk_close(s);
    return 0;
}

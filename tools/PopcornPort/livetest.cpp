// The port through its C interface, as the engine drives it: 14.268 ms steps, the sound pulled each step, written as a WAV
#include "POPAPI.H"
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <string>
#include <vector>
int main(int argc, char **argv) {
    if (argc < 6) { fprintf(stderr, "livetest exe script ms out.wav scores.hsc\n"); return 2; }
    // (the scores kept in scores.hsc, copied first from POPCORN.HSC beside the program)
    std::string hsc = argv[1];
    hsc = hsc.substr(0, hsc.find_last_of("/\\") + 1) + "POPCORN.HSC";
    if (!PopApi_Open(argv[1], argv[5], hsc.c_str())) { fprintf(stderr, "open failed\n"); return 1; }
    printf("script events %d\n", PopApi_Script(argv[2]));
    const int ms = atoi(argv[3]);
    std::vector<short> pcm;
    double owed = 0;
    while (PopApi_Time() < (long long)ms * 1000000 && !PopApi_Finished()) {
        PopApi_Run(14268);
        owed += 44100 * 0.014268;
        const int n = (int)owed;
        owed -= n;
        size_t at = pcm.size();
        pcm.resize(at + n);
        PopApi_Audio(pcm.data() + at, n, 44100);
    }
    printf("time %.1f s finished %d code %d\n", PopApi_Time() / 1e9, PopApi_Finished(), PopApi_ExitCode());
    PopApi_Close();
    FILE *f = fopen(argv[4], "wb");
    const unsigned data = (unsigned)pcm.size() * 2, rate = 44100, byteRate = 88200;
    fwrite("RIFF", 1, 4, f); unsigned v = 36 + data; fwrite(&v, 4, 1, f); fwrite("WAVEfmt ", 1, 8, f);
    v = 16; fwrite(&v, 4, 1, f); unsigned short s = 1; fwrite(&s, 2, 1, f); fwrite(&s, 2, 1, f);
    fwrite(&rate, 4, 1, f); fwrite(&byteRate, 4, 1, f); s = 2; fwrite(&s, 2, 1, f); s = 16; fwrite(&s, 2, 1, f);
    fwrite("data", 1, 4, f); fwrite(&data, 4, 1, f); fwrite(pcm.data(), 2, pcm.size(), f); fclose(f);
    int peak = 0; for (short x : pcm) peak = abs(x) > peak ? abs(x) : peak;
    printf("samples %zu peak %d\n", pcm.size(), peak);
    return 0;
}

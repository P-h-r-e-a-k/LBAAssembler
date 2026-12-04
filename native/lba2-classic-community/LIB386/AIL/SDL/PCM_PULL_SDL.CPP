#include <AIL/PCM_PULL.H>
#include "AUDIO_DEVICE.H"
#include <SYSTEM/CRASH.H>

struct PcmPull {
    AILAudioStream *stream;
    PcmPullFill fill;
    void *user;
};

static void SDLCALL PcmPullCallback(void *userdata, AILAudioStream *stream, int additional, int total) {
    (void)total;
    /* SDL's audio thread has no alternate signal stack of its own. */
    Crash_PrepareThread();
    PcmPull *pull = (PcmPull *)userdata;
    S16 buffer[1024];
    for (int samples = additional / 2; samples > 0;) {
        const int n = samples < 1024 ? samples : 1024;
        pull->fill(pull->user, buffer, n);
        AILAudio_Put(stream, buffer, n * 2);
        samples -= n;
    }
}

void *StartPcmPull(S32 freq, PcmPullFill fill, void *user) {
    if (!fill || freq <= 0 || !AILAudio_Initialized())
        return NULL;
    PcmPull *pull = (PcmPull *)SDL_calloc(1, sizeof(PcmPull));
    if (!pull)
        return NULL;
    pull->fill = fill;
    pull->user = user;
    SDL_AudioSpec spec;
    SDL_zero(spec);
    spec.freq = freq;
    spec.format = AIL_AUDIO_S16;
    spec.channels = 1;
    pull->stream = AILAudio_Open(&spec, PcmPullCallback, pull);
    if (!pull->stream) {
        SDL_free(pull);
        return NULL;
    }
    return pull;
}

void PcmPullGain(void *stream, float gain) {
    if (stream)
        AILAudio_Gain(((PcmPull *)stream)->stream, gain);
}

void PcmPullResume(void *stream) {
    if (stream)
        AILAudio_Resume(((PcmPull *)stream)->stream);
}

void PcmPullPause(void *stream) {
    if (stream)
        AILAudio_Pause(((PcmPull *)stream)->stream);
}

void StopPcmPull(void *stream) {
    if (!stream)
        return;
    PcmPull *pull = (PcmPull *)stream;
    AILAudio_Destroy(pull->stream);
    SDL_free(pull);
}

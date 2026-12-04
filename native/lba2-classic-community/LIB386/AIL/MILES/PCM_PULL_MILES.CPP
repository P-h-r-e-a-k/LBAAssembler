#include <AIL/PCM_PULL.H>

void *StartPcmPull(S32 freq, PcmPullFill fill, void *user) {
    (void)freq;
    (void)fill;
    (void)user;
    return 0;
}

void PcmPullGain(void *stream, float gain) {
    (void)stream;
    (void)gain;
}

void PcmPullResume(void *stream) { (void)stream; }

void PcmPullPause(void *stream) { (void)stream; }

void StopPcmPull(void *stream) { (void)stream; }

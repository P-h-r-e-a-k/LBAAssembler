//--------------------------------------------------------------------------
#ifndef LIB_AIL_PCM_PULL
#define LIB_AIL_PCM_PULL

//--------------------------------------------------------------------------
#include <SYSTEM/ADELINE_TYPES.H>

//--------------------------------------------------------------------------
#ifdef __cplusplus
extern "C" {
#endif

// A mono 16-bit PCM stream that the mixer pulls from <fill> on the audio thread, as it needs it (a synthesiser's
// output, say). <fill> must write exactly <samples> samples. The stream opens paused.
typedef void (*PcmPullFill)(void *user, S16 *out, S32 samples);

// Returns NULL when there is no sound (no device, or the null backend).
void *StartPcmPull(S32 freq, PcmPullFill fill, void *user);
void PcmPullGain(void *stream, float gain);
void PcmPullResume(void *stream);
void PcmPullPause(void *stream);
// Stops the stream; <fill> is never called again once this returns.
void StopPcmPull(void *stream);

//--------------------------------------------------------------------------
#ifdef __cplusplus
}
#endif

#endif
